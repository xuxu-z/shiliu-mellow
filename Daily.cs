using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Forms=System.Windows.Forms;
sealed partial class Companion {
    readonly Queue<Action> story=new Queue<Action>();
    bool office,awayDesk,focused,afterChase,inviting,returnVisit,restNearby;
    int caughtToday,totalCatch,wandRounds,secondsToday,starts,peakHour;
    readonly int[] spots=new int[10],hours=new int[24],snooze=new int[9];
    static readonly string[] spotNames={"还在熟悉","耳尖","额头","脸颊","下巴","鼻尖","爪爪","后背","尾巴","肚皮"};
    readonly int[] ledges=new int[3];
    double nextOffice,workSpan,played,again,roomAt,mouseStill,focusCooldown,chainUntil,chainCooldown;bool chainActive;Point cursorLast;
    [StructLayout(LayoutKind.Sequential)]struct IdleInfo{public uint size,stamp;}
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref IdleInfo data);
    internal static double IdleSeconds(){var i=new IdleInfo{size=8};return GetLastInputInfo(ref i)?unchecked((uint)Environment.TickCount-i.stamp)*.001:0;}
    void Interrupt(){story.Clear();inviting=afterChase=returnVisit=restNearby=false;settleByHand=false;brain.stealth=brain.braking=false;again=pet.t+16;chainActive=false;chainUntil=pet.t;}
    void Later(Act a,double n){story.Enqueue(delegate{brain.Start(a,n);});}
    void Later(Scene s){story.Enqueue(delegate{if(!Go(s,false))brain.Start(Act.Watch,2);});}
    bool ContinueDay(){
        if(brain.Touching || brain.action==Act.Arch){story.Clear();inviting=returnVisit=restNearby=false;}
        if(story.Count>0){story.Dequeue()();return true;}
        if(chainActive){chainActive=false;if(pet.t<chainUntil)return true;}
        if(!auto)return false;
        if(restNearby && brain.action==Act.Loaf){restNearby=false;brain.Start(Act.Nap,19);return true;}
        if(office && awayDesk){brain.Start(Act.Nap,60);return true;}
        if(returnVisit && brain.action==Act.Sulk){returnVisit=false;if(cling && roam)return Go(Scene.Nuzzle,false);}
        if(afterChase && !world.Active){afterChase=false;if(brain.energy<.34){brain.Start(Act.LowTap,2.4);Later(Act.Wash,2.4);Later(Act.Dream,24);return true;}}
        if(focused){
            if(brain.action==Act.Loaf){focused=false;focusCooldown=pet.t+180;return false;}
            brain.Start(Act.Loaf,12);return true;
        }
        if(brain.action==Act.Dream){brain.Start(Act.Curl,16);return true;}
        if(brain.Asleep){WakeStory();return true;}
        return false;
    }
    void QueueChain(Act first,double firstLength,params object[] beats){
        story.Clear();brain.Start(first,firstLength);chainUntil=pet.t+firstLength;
        for(int i=0;i+1<beats.Length;i+=2){Act a=(Act)beats[i];double length=(double)beats[i+1];chainUntil+=length;Later(a,length);}
        chainActive=true;chainCooldown=chainUntil+35;
    }
    void WakeStory(){
        // Visible, staged wake-up: head/ears, front stretch, hind stretch, shake.
        QueueChain(Act.Wake,1.8,Act.Yawn,2.05,Act.Stretch,2.42,Act.StretchBack,1.5,Act.Shake,.72);
    }
    void GroomStory(){
        // Sit and groom in distinct beats; the face wash and ear scratch are
        // separated so they read as a routine instead of a repeated crouch.
        QueueChain(Act.Chest,2.9,Act.Wash,3.2,Act.HindWash,3.0,Act.ScratchEar,2.1,Act.Shake,.78,Act.NoseLick,.9);
    }
    void StartWakeRoutine(){if(!auto){auto=true;}WakeStory();}
    void StartGroomRoutine(){if(!auto){auto=true;}GroomStory();}    void StartSprint(){brain.Start(Act.Alert,.68);Later(Scene.Zoomies);}
    void AfterLift(){if(brain.grudge>.82 && roam && auto){returnVisit=true;brain.Start(Act.Shake,.68);Later(Scene.Retreat);}else if(brain.grudge<=.82){brain.Start(Act.Shake,.68);Later(Act.Squint,1.55);}}
    double nextQuietStory=46;
    bool PlanDay(){
        if(brain.action!=Act.Watch || pet.t<again || testing || focused)return false;
        if(brain.hunger<.8 && brain.energy>.34 && pet.t>=nextQuietStory && !contextBlocked && !IsWorking(workMode) && !brain.Touching && timerPhase!=TimerPhase.Focus){
            nextQuietStory=pet.t+55+rnd.Next(50);
            if(source!=null && source.Playing && musicReacts && brain.energy>.28){
                QueueChain(Act.Listen,2.1,Act.SideSit,5.5,Act.Squint,2.8);return true;
            }
            if(brain.energy>.45 && brain.comfort>.35 && rnd.Next(3)==0){
                QueueChain(Act.Cross,3.5,Act.Chest,2.2,Act.NoseLick,.92,Act.SideSit,4.6);return true;
            }
        }
        if(brain.hunger>.87){if(roam && rooms[3]!=null && rooms[3].IsVisible){UseRoom(3);return true;}brain.Start(Act.Eat,5);again=pet.t+20;return true;}
        if(brain.comfort>.77 && brain.trust>.55){brain.comfort=.43;brain.Start(Act.Knead,5.5);Later(Act.BellySleep,24);return true;}
        if(roam && pet.t>roomAt && VisitFurniture())return true;
        if(roam && outings && brain.energy<.39 && pet.t>nextScene && ledges.Max()>0 && Go(Scene.Vault,false)){world.rail=true;return true;}
        if(brain.energy<.3)return false;
        if(roam && cling && brain.boredom>.59 && brain.grudge<.45 && brain.idle>18 && pet.t>=nextVisit){
            brain.Start(Act.Groom,3.8);Later(Scene.Visit);inviting=true;again=pet.t+47;return true;
        }
        if(roam && animals && brain.drive>.83 && pet.t>=nextScene)return Go(Scene.Notice,false);
        if(brain.curiosity>.86 && roam){brain.curiosity=.1;brain.Start(Act.Listen,2.7);Later(brain.energy>.74?Scene.Zoomies:Scene.Sneak);return true;}
        if(pet.t>=chainCooldown && rnd.Next(3)==0){GroomStory();return true;}
        if(rnd.Next(4)==0){Act[] options={Act.Cross,Act.SideSit,Act.Air,Act.TailPlay,Act.TailWash};brain.Start(options[rnd.Next(options.Length)],3.7);return true;}
        return false;
    }
    void DailyTick(double dt,double now,Point q){
        if(!testing)UpdateContext(dt,now);
        DirectorTick(dt);
        SyncFurniture();
        if(OnSeat || snacking || (timerPhase==TimerPhase.Focus && !world.Active))return;
        if(world.Feather){afterChase=true;if(brain.energy<.18 && brain.age>1 && (world.scene==Scene.FeatherRun || world.scene==Scene.FeatherRest)){StopWorld();brain.Start(Act.LowTap,2);Later(Act.Wash,2.65);Later(Act.Dream,25);afterChase=false;}}
        if(world.scene==Scene.Snub && inviting){restNearby=brain.boredom>.4;inviting=false;}
        if(world.Active && world.Social && brain.Touching)Interrupt();
        if(!office || !auto || testing || pressed.HasValue || now<nextOffice)return;
        double interval=Math.Min(2,now-nextOffice+1);nextOffice=now+1;double idle=IdleSeconds();
        if(contextBlocked){
            focused=false;
            if(!world.Active && !brain.Touching && !brain.Asleep && brain.action==Act.Watch)brain.Start(Act.Loaf,10);
            return;
        }
        Point mouse=new Point(Left+q.X*zoom,Top+q.Y*zoom);
        mouseStill=(mouse-cursorLast).Length<3?mouseStill+interval:0;cursorLast=mouse;
        if(idle>90 || workMode==WorkMode.Away){if(!awayDesk && !world.Active){awayDesk=true;workSpan=0;focused=false;story.Clear();brain.Start(Act.Nap,120);}return;}
        if(awayDesk && idle<2){awayDesk=false;if(world.Active || brain.Touching)return;WakeStory();if(cling && roam)Later(Scene.Visit);return;}
        if(mouseStill<1)focused=false;
        if(world.Active || story.Count>0 || brain.Touching || brain.Asleep || brain.action==Act.Lift)return;
        if(workMode==WorkMode.LateNight && workSpan>Math.Min(LearnedFocusLimit(),1800)){brain.Start(Act.Yawn,2.2);Later(Act.Loaf,12);workSpan=0;return;}
        if(workSpan>LearnedFocusLimit()){brain.Start(Act.Stretch,2.42);Later(Act.Yawn,2.4);workSpan=0;return;}
        if(mouseStill>=26 && idle<2 && !focused && pet.t>=focusCooldown && workMode!=WorkMode.Meeting && workMode!=WorkMode.Gaming){focused=true;focusCooldown=pet.t+180;if(roam)DockCorner();else brain.Start(Act.Loaf,15);}
        if(!focused && idle>21 && idle<26 && cling && roam && pet.t>nextVisit && brain.action==Act.Watch)Go(Scene.Visit,false);
    }
    void DockCorner(){var a=Area();Dock(new Point(Left<a.Left+a.Width*.5?a.Left:a.Right-Width,a.Bottom-Height),Act.Flat);}
    void LoadDaily(Func<string,int,int> get){
        office=get("office",0)>0;totalCatch=get("mice",0);caughtToday=get("today",0);secondsToday=get("playSeconds",0);wandRounds=get("wands",0);starts=get("starts",0);
        brain.trust=Math.Min(1,get("trust",40)*.01);brain.hunger=Math.Min(1,get("hunger",19)*.01);
        workSessions=get("workSessions",0);workTotal=get("workTotal",0);learnedFocus=get("focusLimit",2700);
        for(int i=0;i<24;i++)workHours[i]=get("workHour"+i,0);
        for(int i=0;i<spots.Length;i++)spots[i]=get("spot"+i,0);
        for(int i=0;i<24;i++)hours[i]=get("hour"+i,0);
        for(int i=0;i<9;i++)snooze[i]=get("sleep"+i,0);
        for(int i=0;i<3;i++)ledges[i]=get("ledge"+i,0);
        ReadFurniture(get);
    }
    void SaveDaily(List<string> lines){
        lines.AddRange(new[]{"today="+caughtToday,"mice="+totalCatch,"wands="+wandRounds,"starts="+starts,"playSeconds="+secondsToday,"office="+(office?1:0),"trust="+Math.Round(brain.trust*100),"hunger="+Math.Round(brain.hunger*100),"workSessions="+workSessions,"workTotal="+Math.Round(workTotal),"focusLimit="+Math.Round(learnedFocus)});
        for(int i=0;i<24;i++)lines.Add("workHour"+i+"="+workHours[i]);
        for(int i=0;i<spots.Length;i++)lines.Add("spot"+i+"="+spots[i]);
        for(int i=0;i<24;i++)lines.Add("hour"+i+"="+hours[i]);
        for(int i=0;i<9;i++)lines.Add("sleep"+i+"="+snooze[i]);
        for(int i=0;i<3;i++)lines.Add("ledge"+i+"="+ledges[i]);
        SaveFurniture(lines);
    }
    void History(double dt){
        if(world.Feather || world.mouse || brain.action==Act.Fish || brain.action==Act.Wand){played+=dt;if(played>=1){played--;secondsToday++;}}
        if(world.rail && world.scene==Scene.EdgeRest && lastScene!=world.scene && stage!=null && !stage.Stand){
            double u=(world.window.Left+world.window.Width*.5-world.room.Left)/world.room.Width;
            ledges[Math.Min(2,Math.Max(0,(int)(u*3)))]++;
        }
        if(world.scene==Scene.Drop && lastScene!=world.scene){totalCatch++;caughtToday++;}
        if(brain.action!=lastAct && (brain.Touching || brain.action==Act.Arch || brain.action==Act.Paw || brain.action==Act.Tail || brain.action==Act.Boop || brain.action==Act.Flick || brain.action==Act.Bunny)){
            Spot z=brain.action==Act.Arch?Spot.Back:brain.contact;if(z!=Spot.None)spots[(int)z]++;
        }
        if(brain.Asleep && napTime<4 && napTime+dt>=4){Rect a=Area();int col=(int)(3*(Left+Width/2-a.Left)/a.Width),row=(int)(3*(Top+Height/2-a.Top)/a.Height);snooze[Math.Max(0,Math.Min(8,3*row+col))]++;}
    }
    void Profile(){
        var page=Page(petName+"的档案");int n=Array.IndexOf(spots,spots.Max()),where=Array.IndexOf(snooze,snooze.Max());peakHour=Array.IndexOf(hours,hours.Max());
        string mood=brain.Asleep?"做着好梦":brain.grudge>.48?"想自己待一会儿":brain.energy<.3?"有点困了":brain.comfort>.55?"心满意足":brain.drive>.68?"想找猎物":"在陪你";
        page.Children.Add(Gap(Row(Avatar(pet.style,48),Gap(Label(petName+"  ·  ♀  约 3 岁\n黏人，不给抱  ·  "+mood,13,TextInk,true),12)),6,2,0,6));
        string toy=favorites.Max()==0?"还在探索":new[]{"逗猫棒","激光点","毛线球","乒乓球","蝴蝶","小绳子","小鱼抱枕"}[Favorite];
        string place=snooze.Max()==0?"还在观察":new[]{"左上","上方","右上","左侧","正中","右侧","左下","下方","右下"}[where];
        foreach(string row in new[]{"常摸 · "+spotNames[n]+"     常玩 · "+toy,"睡觉 · "+place+"   常见面 · "+(starts<3?"观察中":peakHour+" 时"),"今日抓鼠 "+caughtToday+" 次    玩耍 "+secondsToday/60+" 分 "+secondsToday%60+" 秒","累计抓鼠 "+totalCatch+" 次    逗猫棒 "+wandRounds+" 局","工作节奏 · "+WorkModeName()+"   习惯 "+(workSessions==0?"观察中":workSessions+" 次"),"一起度过 "+days+" 天  ·  今天也是绝世好猫"})page.Children.Add(Gap(Label(row,13,TextInk),0,4,0,3));
        if(ledges.Max()>0)page.Children.Add(Gap(Label("常趴的窗沿 · 屏幕"+new[]{"左侧","中间","右侧"}[Array.IndexOf(ledges,ledges.Max())],12,Muted),0,1));
        var actions=new UniformGrid{Columns=2};page.Children.Add(Gap(actions,0,4));
        actions.Children.Add(Gap(Btn("改名",Label("改名",12,Accent),28,RenamePet,Peach),0,0,3));
        actions.Children.Add(Gap(Btn("清空陪伴记录",Label("清空陪伴记录",12,Muted),28,ResetPage,Neutral),3));
    }
    void ResetPage(){var page=Page("清空陪伴记录？");page.Children.Add(Gap(Label("将清除日记、互动统计和熟悉度。\n保留实拍相册、偏好和家具布局。",13),0,20,0,22));
        page.Children.Add(Btn("确认清空",Label("确认清空",13,Accent),36,delegate{
            foreach(var a in new[]{hours,snooze,spots,favorites,ledges,workHours})Array.Clear(a,0,a.Length);journal.Clear();pets=games=minutes=secondsToday=caughtToday=totalCatch=wandRounds=starts=workSessions=0;workTotal=0;learnedFocus=2700;days=1;elapsed=played=0;brain.bond=brain.baseline=0;brain.trust=.4;brain.grudge=0;SaveMemory();Profile();},Peach));
        page.Children.Add(Btn("取消",Label("取消"),36,Profile));}
    Action<string,Action> Choices(string title){var page=Page(title);var g=new UniformGrid{Columns=2,Rows=6};page.Children.Add(g);return (n,a)=>g.Children.Add(Gap(Btn(n,Label(n,13),35,a,Neutral),3,3,3,3));}
    void ActionPage(){var add=Choices(petName+"的小动作");var names=new[]{"交叉前爪","侧坐","舔胸毛","舔后腿","舔尾巴","后脚挠耳","拍空气","追尾巴","侧身小跳","露肚皮睡","睡醒伸展","伸展再散步"};
        Act[] a={Act.Cross,Act.SideSit,Act.Chest,Act.HindWash,Act.TailWash,Act.ScratchEar,Act.Air,Act.TailPlay,Act.SideHop,Act.BellySleep};
        for(int i=0;i<a.Length;i++)add(names[i],Play(a[i],i==9?45:3.75));
        add("完整起床伸展",Run(StartWakeRoutine));add("完整清洁一套",Run(StartGroomRoutine));}
    void ToyPage(){var add=Choices("玩具篮");add("乒乓球",SceneAction(Scene.Pong));add("扑蝴蝶",SceneAction(Scene.Butterfly));add("小绳子",SceneAction(Scene.Cord));add("小鱼抱枕",Run(delegate{games++;favorites[6]++;brain.Start(Act.Fish,6);}));add("贴地潜行",SceneAction(Scene.Sneak));add("双爪扑高",Play(Act.Rear,3));add("趴着拍",Play(Act.LowTap,4));add("回到玩耍",delegate{ShowMoves(1);});}
    void LifePage(){var add=Choices(petName+"的生活");add("个人档案",Profile);add("摆放家具",FurniturePage);add("更多日常",ActionPage);add("玩具篮",ToyPage);
        add(office?"办公陪伴 · 开":"办公陪伴 · 关",delegate{office=!office;focused=awayDesk=false;workSpan=0;LifePage();});add("免打扰",Run(QuietDesk));
        add("任务栏踱步",SceneAction(Scene.Patrol));add("换个屏幕",Run(CrossScreen));add("趴在窗沿",Run(delegate{Rail(false);}));add("跳到另一扇窗",Run(delegate{Rail(true);}));
        add("从边缘爬上来",Run(ClimbScreen));add("窗口伏击",Run(WindowHunt));}
    void QuietDesk(){Interrupt();StopWorld();brain.Start(Act.Watch,3);if(playing){player.Stop();playing=false;}Hide();}
}










