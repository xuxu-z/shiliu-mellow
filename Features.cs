using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

enum TimerPhase { Off, Focus, Break, LongBreak, PausedFocus, PausedBreak, PausedLongBreak }
sealed class LocalReminder { public DateTime Due; public string Title; public int Repeat; }
sealed partial class Companion {
    const int VK_MEDIA_NEXT_TRACK=0xB0,VK_MEDIA_PREV_TRACK=0xB1,VK_MEDIA_PLAY_PAUSE=0xB3,KEYEVENTF_KEYUP=2;
    [DllImport("user32.dll")] static extern void keybd_event(byte vk,byte scan,uint flags,UIntPtr extra);
    TimerPhase timerPhase=TimerPhase.Off;
    DateTime timerDeadline=DateTime.MinValue;
    TimeSpan pausedRemaining=TimeSpan.Zero;
    int focusMinutes=25,breakMinutes=5,longBreakMinutes=15,rounds;
    readonly List<LocalReminder> reminders=new List<LocalReminder>();
    readonly Dictionary<string,int> focusByDay=new Dictionary<string,int>(),roundsByDay=new Dictionary<string,int>(),breaksByDay=new Dictionary<string,int>();
    string featureStore;
    bool musicReacts=true;
    bool musicTitles=true,musicButtons=true,musicStrip=true;
    TextBlock timerLabel;
    void LoadFeatures(string folder){
        featureStore=Path.Combine(folder,"十六工作小助手.txt");
        try{if(!File.Exists(featureStore))return;foreach(string line in File.ReadAllLines(featureStore,Encoding.UTF8)){
            string[] p=line.Split('\t');if(p.Length<2)continue;
            if(p[0]=="timer"&&p.Length>=6){int v;DateTime d;if(int.TryParse(p[1],out v))timerPhase=(TimerPhase)Math.Max(0,Math.Min(6,v));if(DateTime.TryParse(p[2],out d))timerDeadline=d;if(int.TryParse(p[3],out v))rounds=Math.Max(0,v);if(int.TryParse(p[4],out v))focusMinutes=Math.Max(1,Math.Min(180,v));if(int.TryParse(p[5],out v))breakMinutes=Math.Max(1,Math.Min(60,v));if(p.Length>6&&int.TryParse(p[6],out v))longBreakMinutes=Math.Max(1,Math.Min(120,v));double secs;if(p.Length>7&&double.TryParse(p[7],out secs))pausedRemaining=TimeSpan.FromSeconds(Math.Max(0,secs));}
            else if(p[0]=="flavor"){int f;if(int.TryParse(p[1],out f) && f>=0 && f<flavors.Length)favoriteTaste=f;}
            else if(p[0]=="desk")ReadDesk(p);
            else if(p[0]=="video")ReadVideo(p);
            else if(p[0]=="music" && p.Length>=5){musicReacts=p[1]!="0";musicTitles=p[2]!="0";musicButtons=p[3]!="0";musicStrip=p[4]!="0";}
            else if(p[0]=="day"&&p.Length>=5){int a,b,c;if(int.TryParse(p[2],out a)&&int.TryParse(p[3],out b)&&int.TryParse(p[4],out c)){focusByDay[p[1]]=a;roundsByDay[p[1]]=b;breaksByDay[p[1]]=c;}}
            else if(p[0]=="rem"&&p.Length>=4){DateTime due;int repeat;if(DateTime.TryParse(p[1],out due)&&int.TryParse(p[2],out repeat))reminders.Add(new LocalReminder{Due=due,Repeat=repeat,Title=Encoding.UTF8.GetString(Convert.FromBase64String(p[3]))});}
        }}catch{}
        // Recover a timer that elapsed while the computer or app was closed without replaying stale alerts.
        if(timerPhase==TimerPhase.Focus||timerPhase==TimerPhase.Break||timerPhase==TimerPhase.LongBreak){if(timerDeadline<=DateTime.Now){timerPhase=TimerPhase.Off;Tip("上次计时已结束；你可以从工作与提醒重新开始。");}}
    }
    void SaveFeatures(){if(String.IsNullOrEmpty(featureStore))return;try{var lines=new List<string>();lines.Add(String.Join("\t",new[]{"timer",((int)timerPhase).ToString(),timerDeadline.ToString("o"),rounds.ToString(),focusMinutes.ToString(),breakMinutes.ToString(),longBreakMinutes.ToString(),pausedRemaining.TotalSeconds.ToString("0")}));
        lines.Add(DeskRecord());lines.Add(VideoRecord());lines.Add("flavor\t"+favoriteTaste);
        lines.Add(String.Join("\t",new[]{"music",musicReacts?"1":"0",musicTitles?"1":"0",musicButtons?"1":"0",musicStrip?"1":"0"}));
        foreach(string day in focusByDay.Keys.OrderBy(x=>x))lines.Add(String.Join("\t",new[]{"day",day,focusByDay[day].ToString(),roundsByDay.ContainsKey(day)?roundsByDay[day].ToString():"0",breaksByDay.ContainsKey(day)?breaksByDay[day].ToString():"0"}));
        foreach(var r in reminders)lines.Add(String.Join("\t",new[]{"rem",r.Due.ToString("o"),r.Repeat.ToString(),Convert.ToBase64String(Encoding.UTF8.GetBytes(r.Title??""))}));
        string temp=featureStore+".new";File.WriteAllLines(temp,lines,Encoding.UTF8);if(File.Exists(featureStore))File.Replace(temp,featureStore,null);else File.Move(temp,featureStore);savedFish=rhythm.Fish;
    }catch{Tip("工作小助手数据无法保存，请检查桌宠目录权限。");}}
    void FeatureTick(double dt){
        RefreshMusic();
        DueAlarm();SyncAlarm();FlushFish();
        if(timerLabel!=null)timerLabel.Text=TimerText();
        for(int i=reminders.Count-1;i>=0;i--)if(reminders[i].Due<=DateTime.Now){var r=reminders[i];Tip("提醒："+r.Title);if(r.Repeat==1){do{r.Due=r.Due.AddDays(1);}while(r.Due<=DateTime.Now);}else if(r.Repeat==2){do{r.Due=r.Due.AddDays(1);}while(r.Due<=DateTime.Now||r.Due.DayOfWeek==DayOfWeek.Saturday||r.Due.DayOfWeek==DayOfWeek.Sunday);}else if(r.Repeat==3){do{r.Due=r.Due.AddDays(7);}while(r.Due<=DateTime.Now);}else reminders.RemoveAt(i);SaveFeatures();}
    }
    static void AddDay(Dictionary<string,int> map,int amount){string k=DateTime.Today.ToString("yyyy-MM-dd");map[k]=(map.ContainsKey(k)?map[k]:0)+amount;}
    string TimerText(){return timerPhase==TimerPhase.Off?"未开始":PhaseName()+(paused?"已暂停":"中")+" · "+Remaining();}
    void RemindersPage(){var page=Page("本地提醒");page.Children.Add(Gap(Label("只在本机保存，不读取聊天或其他应用通知。",11.5,Muted),2,5,0,6));page.Children.Add(Btn("＋ 新建提醒",Label("＋ 新建提醒",13,Accent),34,AddReminder,Peach));var list=new StackPanel();foreach(var r in reminders.OrderBy(x=>x.Due).Take(5)){string title=r.Title;list.Children.Add(Gap(Btn(title+" · "+r.Due.ToString("MM/dd HH:mm"),Label(title+"\n"+r.Due.ToString("MM/dd HH:mm"),12),43,delegate{reminders.Remove(r);SaveFeatures();RemindersPage();},Neutral,"点击删除"),0,3));}page.Children.Add(new ScrollViewer{Content=list,Height=165,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});}
    void AddReminder(){var win=new Window{Title="新增本地提醒",Width=330,Height=220,WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=this,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Background=System.Windows.Media.Brushes.White};var panel=new StackPanel{Margin=new Thickness(16)};var title=new TextBox{Text="喝水 / 起来活动一下",Margin=new Thickness(0,5,0,8),Height=28};var when=new TextBox{Text=DateTime.Now.AddMinutes(30).ToString("yyyy-MM-dd HH:mm"),Margin=new Thickness(0,0,0,8),Height=28};var repeat=new ComboBox{Height=28,ItemsSource=new string[]{"仅一次","每天","工作日","每周"},SelectedIndex=0};panel.Children.Add(new TextBlock{Text="提醒内容（保存在本地）"});panel.Children.Add(title);panel.Children.Add(new TextBlock{Text="时间（yyyy-MM-dd HH:mm）"});panel.Children.Add(when);panel.Children.Add(repeat);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};var ok=new Button{Content="保存",Width=70,Margin=new Thickness(4)};var cancel=new Button{Content="取消",Width=70,Margin=new Thickness(4)};buttons.Children.Add(ok);buttons.Children.Add(cancel);panel.Children.Add(buttons);win.Content=panel;ok.Click+=delegate{DateTime due;if(title.Text.Trim().Length==0||!DateTime.TryParse(when.Text,out due)||due<=DateTime.Now){MessageBox.Show(win,"请填写未来的有效时间。",petName);return;}reminders.Add(new LocalReminder{Title=title.Text.Trim(),Due=due,Repeat=repeat.SelectedIndex});SaveFeatures();win.DialogResult=true;};cancel.Click+=delegate{win.DialogResult=false;};if(win.ShowDialog()==true)RemindersPage();}
    void WorkRecordPage(){var page=Page("本周工作记录");int total=0,totalRounds=0,totalBreak=0;for(int i=0;i<7;i++){string day=DateTime.Today.AddDays(-i).ToString("yyyy-MM-dd");int f=focusByDay.ContainsKey(day)?focusByDay[day]:0,r=roundsByDay.ContainsKey(day)?roundsByDay[day]:0,b=breaksByDay.ContainsKey(day)?breaksByDay[day]:0;total+=f;totalRounds+=r;totalBreak+=b;page.Children.Add(Gap(Label(DateTime.Today.AddDays(-i).ToString("MM/dd")+"   专注 "+f+" 分钟   完成 "+r+" 轮   休息 "+b+" 分钟",12.5,TextInk),1,5));}page.Children.Add(Rule());page.Children.Add(Label("近 7 天："+total+" 分钟 · "+totalRounds+" 轮 · 休息 "+totalBreak+" 分钟",12,Accent,true));page.Children.Add(Gap(Btn("导出 CSV",Label("导出 CSV",12),30,ExportWork,Neutral),0,8));page.Children.Add(Gap(Btn("清空工作记录",Label("清空",12,Muted),28,delegate{focusByDay.Clear();roundsByDay.Clear();breaksByDay.Clear();SaveFeatures();WorkRecordPage();},Neutral),0,4));}
    void ExportWork(){var d=new SaveFileDialog{Filter="CSV 文件|*.csv",FileName=petName+"工作记录.csv"};if(d.ShowDialog()!=true)return;var lines=new List<string>{"日期,专注分钟,完成轮数,休息分钟"};foreach(string day in focusByDay.Keys.Union(roundsByDay.Keys).Union(breaksByDay.Keys).OrderBy(x=>x))lines.Add(day+","+(focusByDay.ContainsKey(day)?focusByDay[day]:0)+","+(roundsByDay.ContainsKey(day)?roundsByDay[day]:0)+","+(breaksByDay.ContainsKey(day)?breaksByDay[day]:0));File.WriteAllLines(d.FileName,lines,Encoding.UTF8);}
    void WorkToolsPage(){var add=Choices("工作与提醒");add("番茄钟 · "+TimerText(),delegate{TimerPage();});add("本地提醒 · "+reminders.Count,RemindersPage);add("工作记录",WorkRecordPage);add("音乐控制",MusicPage);}
    void TimerPage(){var page=Page("番茄钟");timerLabel=Gap(Label(TimerText(),20,Accent,true),0,7,0,6);page.Children.Add(timerLabel);page.Children.Add(Btn(timerPhase==TimerPhase.Off?"开始专注":(timerPhase==TimerPhase.PausedFocus||timerPhase==TimerPhase.PausedBreak||timerPhase==TimerPhase.PausedLongBreak)?"继续":"暂停",Label(timerPhase==TimerPhase.Off?"开始专注":(timerPhase==TimerPhase.PausedFocus||timerPhase==TimerPhase.PausedBreak||timerPhase==TimerPhase.PausedLongBreak)?"继续":"暂停",14,Accent),34,ToggleTimer,Peach));page.Children.Add(Btn("开始短休息",Label("开始短休息",13),30,delegate{StartBreak(false);},Neutral));page.Children.Add(Btn("开始长休息",Label("开始长休息",13),30,delegate{StartBreak(true);},Neutral));page.Children.Add(Btn("结束计时",Label("结束计时",12,Muted),27,EndTimer,Neutral));page.Children.Add(Rule());page.Children.Add(Label("专注 "+focusMinutes+" 分 · 短休 "+breakMinutes+" 分 · 长休 "+longBreakMinutes+" 分",11.5,Muted));var presets=new UniformGrid{Columns=3};foreach(int f in new[]{25,45,50}){int x=f;presets.Children.Add(Btn(x+" 分",Label(x+" 分",11.5),26,delegate{if(timerPhase==TimerPhase.Focus || timerPhase==TimerPhase.PausedFocus){Tip("请先结束本轮专注再调整时长");return;}focusMinutes=x;SaveFeatures();TimerPage();},Neutral));}page.Children.Add(presets);page.Children.Add(Gap(Btn("试响",Label("试响  ·  看看她的反应",12,"#326C59"),27,TryAlarm,"#E4F1E9"),0,4));}
}
