using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

// A deliberately small, local-only context layer. It reads window/process metadata,
// idle time and the clock; it never reads window contents or keyboard text.
enum WorkMode { Unknown, Focus, Coding, Reading, Meeting, Gaming, Browsing, Break, Away, LateNight }

sealed partial class Companion {
    WorkMode workMode=WorkMode.Unknown, lastWorkMode=WorkMode.Unknown;
    string foregroundProcess="", foregroundTitle="";
    double contextAt, contextStable, awayFor, presentFor, focusSegment, learnedFocus=2700;
    bool userPresent, contextBlocked, workSession;
    int workSessions;
    double workTotal;
    readonly int[] workHours=new int[24];

    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder text,int max);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint processId);

    static string WindowTitle(IntPtr h){
        if(h==IntPtr.Zero)return "";
        var b=new StringBuilder(256);return GetWindowText(h,b,b.Capacity)>0?b.ToString():"";
    }
    static string ProcessName(IntPtr h){
        try{
            uint id;GetWindowThreadProcessId(h,out id);if(id==0)return "";
            using(var p=Process.GetProcessById((int)id))return p.ProcessName??"";
        }catch{return "";}
    }
    static bool Has(string value,params string[] words){
        value=(value??"").ToLowerInvariant();
        foreach(var word in words)if(value.Contains(word))return true;
        return false;
    }
    static WorkMode Classify(string process,string title,bool full,bool late){
        string x=(process+" "+title).ToLowerInvariant();
        if(Has(x,"teams","zoom","腾讯会议","tencentmeeting","dingtalk","钉钉","lark","飞书","webex","skype"))return WorkMode.Meeting;
        if(Has(x,"steam","epicgameslauncher","riotclient","leagueclient","genshin","starrail","minecraft","eldenring","overwatch","valorant"))return WorkMode.Gaming;
        if(Has(x,"devenv","code","rider","idea","pycharm","clion","webstorm","studio","eclipse","notepad++","sublime","terminal","powershell","windowsterminal"))return WorkMode.Coding;
        if(Has(x,"acrobat","sumatrapdf","pdf","word","winword","libreoffice","onenote","notion","obsidian","typora") || Has(title,"论文","文档","阅读","报告","pdf"))return WorkMode.Reading;
        if(Has(x,"chrome","msedge","firefox","brave","opera","browser"))return WorkMode.Browsing;
        if(late)return WorkMode.LateNight;
        if(full)return WorkMode.Focus;
        return WorkMode.Focus;
    }
    static bool IsWorking(WorkMode mode){
        return mode==WorkMode.Focus||mode==WorkMode.Coding||mode==WorkMode.Reading||mode==WorkMode.Meeting||mode==WorkMode.Gaming||mode==WorkMode.Browsing||mode==WorkMode.LateNight;
    }
    static double Clamp(double value,double low,double high){return Math.Max(low,Math.Min(high,value));}
    static double Unit01(double value){return Clamp(value,0,1);}
    internal double LearnedFocusLimit(){return Clamp(learnedFocus,1500,5400);}
    internal bool CanProactivelyDisturb(){
        if(!office || !auto || contextBlocked || !userPresent)return false;
        if(workMode==WorkMode.Meeting || workMode==WorkMode.Gaming)return false;
        if(focused || brain.grudge>.62 || brain.energy<.24)return false;
        return true;
    }
    internal string WorkModeName(){
        switch(workMode){
            case WorkMode.Coding:return "写代码";
            case WorkMode.Reading:return "阅读";
            case WorkMode.Meeting:return "会议";
            case WorkMode.Gaming:return "游戏";
            case WorkMode.Browsing:return "浏览";
            case WorkMode.LateNight:return "深夜工作";
            case WorkMode.Away:return "暂时离开";
            case WorkMode.Break:return "休息中";
            case WorkMode.Focus:return "专注工作";
            default:return "观察中";
        }
    }
    void UpdateContext(double dt,double now){
        if(now<contextAt)return;contextAt=now+.65;
        var own=new WindowInteropHelper(this).Handle;
        var h=Desktop.GetForegroundWindow();
        bool ownWindow=h==own;
        double idle=IdleSeconds();
        bool present=idle<90;
        bool late=clockMode && (DateTime.Now.Hour>=23 || DateTime.Now.Hour<7);
        string proc=ownWindow?petName:ProcessName(h),title=ownWindow?petName:WindowTitle(h);
        WorkMode next=present?(ownWindow?WorkMode.Break:Classify(proc,title,Desktop.Full(own),late)):WorkMode.Away;
        if(next!=lastWorkMode){contextStable=0;lastWorkMode=next;}else contextStable+=.65;
        if(contextStable<1.15 && workMode!=WorkMode.Unknown)next=workMode;
        workMode=next;foregroundProcess=proc;foregroundTitle=title;
        contextBlocked=workMode==WorkMode.Meeting || workMode==WorkMode.Gaming;
        userPresent=present;
        if(present){presentFor+=.65;awayFor=0;}else{awayFor+=.65;presentFor=0;}

        bool active=office && IsWorking(workMode) && present && idle<10;
        if(active){
            focusSegment+=.65;
            if(!workSession){workSession=true;workSessions++;workHours[DateTime.Now.Hour]++;}
        }else if(workSession && (workMode==WorkMode.Away || awayFor>90)){
            if(focusSegment>=180){workTotal+=focusSegment;learnedFocus=learnedFocus*.8+focusSegment*.2;}
            focusSegment=0;workSession=false;
        }
        if(workMode==WorkMode.Away && awayFor>90)workSession=false;
        // Keep the existing per-tick work timer meaningful even when the active
        // foreground app is a browser or a document reader.
        if(active)workSpan+=.65;
    }
    void DirectorTick(double dt){
        bool active=IsWorking(workMode)&&userPresent;
        bool playing=world.Feather||world.mouse||brain.action==Act.Fish||brain.action==Act.Wand;
        // These are hidden needs: they influence choices but are never shown as
        // punishment bars. They drift slowly so an accidental frame cannot flip
        // the cat's personality.
        if(active && !playing && !brain.Asleep)brain.boredom=Unit01(brain.boredom+dt*.004);
        if(contextBlocked)brain.boredom=Unit01(brain.boredom-dt*.003);
        if(userPresent)brain.comfort=Unit01(brain.comfort+dt*(brain.Touching?.08:.001));
        if(!userPresent)brain.safety=Unit01(brain.safety-dt*.004);
        else brain.safety=Unit01(brain.safety+dt*.002);
        brain.fatigue=Unit01(1-brain.energy);
        brain.expectation=Unit01(brain.expectation+dt*(playing?.045:(active?-.006:-.002)));
    }
}

sealed partial class Motion {
    // Additional director-facing state. Existing energy/bond/grudge values remain
    // the primary signals; these three values add softer, slower tendencies.
    public double safety=.72,fatigue,expectation;
}



