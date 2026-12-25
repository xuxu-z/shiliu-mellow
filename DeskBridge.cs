using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Forms=System.Windows.Forms;

sealed partial class Companion {
    IDeskAvatar desk;
    Viewbox deskBox;
    bool deskMode,preferDesk,deskLamp=true,deskSpeech=true;
    int deskPercent=85,deskClicks;
    Point? deskPress;
    double deskLeft,deskTop,deskLastPat=-5;
    bool deskMoving,deskStroking;
    DeskAction deskHit;
    double deskIdle,readIdleAt;
    bool OfferBreak {get{return timerPhase==TimerPhase.Off && !previewAlarm && finishedFocus && clock.Elapsed.TotalSeconds-ringAt<14;}}
    string DeskRecord(){return String.Join("\t",new[]{"desk",preferDesk?"1":"0",deskPercent.ToString(),deskLamp?"1":"0",deskSpeech?"1":"0",rhythm.Fish.ToString(),rhythm.Enabled?"1":"0"});}
    void ReadDesk(string[] p){int size;if(p.Length<5 || !Int32.TryParse(p[2],out size))return;
        preferDesk=p[1]=="1";deskPercent=Math.Max(50,Math.Min(150,size));deskLamp=p[3]=="1";deskSpeech=p[4]=="1";
        long fish;if(p.Length>5 && Int64.TryParse(p[5],out fish))savedFish=rhythm.Fish=Math.Max(0,fish);
        rhythm.Enabled=p.Length<7 || p[6]!="0";
    }
    // All view dimensions are in the adapter's own logical coordinates.
    // Create the adapter only on first use, keeping cat-only startup lightweight.
    static IDeskAvatar CreateDeskAvatar(){return new DeskAvatar();}
    void SizeDesk(){
        Rect a=Area();double floor=Top+Height,mid=Left+Width/2;
        double z=Math.Min(deskPercent*.01,Math.Min(a.Width/desk.View.Width,a.Height/desk.View.Height));
        Width=deskMode?desk.View.Width*z:320*zoom;Height=deskMode?desk.View.Height*z:288*zoom;
        PositionAt(mid-Width/2,floor-Height);Clamp();homeX=Left;
    }
    void SwitchAvatar(bool on){
        if(on==deskMode)return;
        popup.IsOpen=false;Finish();EndDeskDrag(false);StopSnack();Interrupt();StopWorld();StowSeat();
        if(desk==null){desk=CreateDeskAvatar();deskBox=new Viewbox{Child=desk.View};((Grid)Content).Children.Insert(1,deskBox);}
        deskMode=preferDesk=on;desk.Reset();readIdleAt=0;brain.Start(Act.Watch,3);brain.stealth=false;
        ((Grid)Content).Children[0].Visibility=on?Visibility.Collapsed:Visibility.Visible;
        deskBox.Visibility=on?Visibility.Visible:Visibility.Collapsed;
        alarmPending=false;lastSync=0;SizeDesk();SyncRhythm();
        if(on){foreach(var w in rooms)if(w!=null)w.Hide();
            desk.Advance(DeskData(clock.Elapsed.TotalSeconds,.016,new Point(330,140),2));
            desk.Reply(DeskAction.Screen,petName+"来陪你啦。摸摸我的耳朵？");
        }else{if(IsVisible && IsLoaded)SyncFurniture();sitAfter=clock.Elapsed.TotalSeconds+.5;}
        SyncAlarm();UpdateStrip();SaveFeatures();
    }
    DeskFrame DeskData(double now,double dt,Point cursor,double idle){
        bool music=source!=null && source.Playing;
        return new DeskFrame{Beat=rhythm.At(now),Fish=rhythm.Fish,BeatAge=now-rhythm.Last,Time=now,Delta=dt,Cursor=cursor,Idle=idle,Name=petName,Touch=deskStroking?deskHit:DeskAction.Drag,
            ActiveMusic=music,ReactMusic=musicReacts,Focus=timerPhase==TimerPhase.Focus,
            Paused=paused,Sound=sound,Lamp=deskLamp,Speech=deskSpeech,Alarm=nowRinging,
            Timer=timerPhase==TimerPhase.Off?(OfferBreak?"开始休息  ▶":nowRinging?"时间到啦":("▶  "+focusMinutes+":00")):(paused?"继续  ":"Ⅱ  "+PhaseName().Replace("休息","休")+"  ")+Remaining(),
            Music=source==null || !musicStrip?"♫   音乐控制":(music?"♫   ":source.Paused?"Ⅱ  ":"")+source.Caption(musicTitles)};
    }
    void DeskTick(double now,double dt){
        var pos=Forms.Cursor.Position;Point here=new Point(pos.X,pos.Y);
        if(deskPress.HasValue && !deskStroking){Vector diff=Device.Transform(here-deskPress.Value);
            if(diff.Length>6)deskMoving=true;
            if(deskMoving)PositionAt(deskLeft+diff.X,deskTop+diff.Y);
        }
        pet.t+=dt;RememberLife(dt);
        if(office && !testing)UpdateContext(dt,now);
        if(now>=readIdleAt){deskIdle=IdleSeconds();readIdleAt=now+.1;}
        desk.Advance(DeskData(now,dt,desk.View.PointFromScreen(here),deskIdle));
    }
    void DeskDown(MouseButtonEventArgs e){
        var deskStart=e.GetPosition(desk.View);deskPress=PointToScreen(e.GetPosition(this));deskLeft=Left;deskTop=Top;deskMoving=false;
        deskHit=desk.Pick(deskStart);deskStroking=deskHit==DeskAction.Head || deskHit==DeskAction.Kitten;
        CaptureMouse();e.Handled=true;
        if(deskStroking)DeskCommand(deskHit);
    }
    void EndDeskDrag(bool click){if(!deskPress.HasValue)return;deskPress=null;bool stroke=deskStroking;deskStroking=false;
        if(IsMouseCaptured)ReleaseMouseCapture();
        if(deskMoving){deskMoving=false;Clamp();homeX=Left;return;}
        if(click && deskMode && !stroke)DeskCommand(deskHit);
    }
    void DeskCommand(DeskAction action){
        string line="";double now=clock.Elapsed.TotalSeconds;
        switch(action){
            case DeskAction.Timer:if(OfferBreak)StartBreak(rounds>0 && rounds%4==0);else ToggleTimer();if(timerPhase==TimerPhase.Off)return;line=paused?"停一会儿，我等你。":"好啦，"+PhaseName()+"开始。";break;
            case DeskAction.Fish:line="小鱼干 × "+rhythm.Fish+(rhythm.Enabled?"，都是你攒的！":"，键鼠互动已关闭。");break;
            case DeskAction.Work:WorkToolsPage();popup.IsOpen=true;return;
            case DeskAction.Music:OpenMusic();return;
            case DeskAction.Menu:OpenPanel();return;
            case DeskAction.Voice:
                sound=!sound && System.IO.File.Exists(VoicePath);if(!sound && playing){player.Stop();playing=false;}
                line=sound?"叫声打开啦。":System.IO.File.Exists(VoicePath)?"好，我小声一点。":"先给我选一段叫声吧。";
                if(sound)Voice(true);SaveMemory();break;
            case DeskAction.Screen:line=timerPhase==TimerPhase.Off?"你写你的，我陪你敲两下。":"还剩 "+Remaining()+"，不着急。";break;
            case DeskAction.Lamp:deskLamp=!deskLamp;line=deskLamp?"给你留一盏灯。":"关灯啦，眼睛也歇一会儿吧。";SaveFeatures();break;
            case DeskAction.Kitten:line=deskClicks++%2==0?"嘘……她正梦见抓老鼠呢。":"她肯让你摸，可不肯让你抱。";break;
            case DeskAction.Head:line=new[]{"呼噜……再挠两下嘛。","这边，这边也摸摸。","只许摸，不许抱。"}[deskClicks++%3];break;
            case DeskAction.Tail:line="喂，那是我的尾巴！";break;
            case DeskAction.Plant:line="今天没咬叶子，真的。";break;
            default:line="我可没有偷懒。";break;
        }
        if((action==DeskAction.Head || action==DeskAction.Kitten)&&now-deskLastPat>2){
            deskLastPat=now;pets++;Learn();Note(action==DeskAction.Head?"同桌时摸摸头，舒服得眯起了眼。":"摸了摸趴在键盘旁的猫咪。");Voice(false);
        }
        desk.Reply(action,line);
    }
    void ResizeDesk(int amount){deskPercent=Math.Min(150,Math.Max(50,deskPercent+amount));SizeDesk();SaveFeatures();}
    void DeskMenu(){
        var page=Page("猫娘同桌 · "+petName,true);
        page.Children.Add(Gap(Btn("切回猫咪",Label("切回猫咪  ·  保留当前计时",14,Accent,true),37,delegate{SwitchAvatar(false);},Peach),2,2,2,5));
        var grid=new UniformGrid{Columns=2};page.Children.Add(grid);
        Action<string,Action> add=(name,command)=>grid.Children.Add(Gap(Btn(name,Label(name,13,TextInk),32,command,Neutral),2,2,2,2));
        add("工作与提醒",WorkToolsPage);add("音乐控制",MusicPage);
        add(deskSpeech?"对话气泡 · 开":"对话气泡 · 关",delegate{deskSpeech=!deskSpeech;SaveFeatures();DeskMenu();});
        add(deskLamp?"台灯 · 开":"台灯 · 关",delegate{deskLamp=!deskLamp;SaveFeatures();DeskMenu();});
        add("缩小  −",delegate{ResizeDesk(-10);DeskMenu();});add("放大  ＋",delegate{ResizeDesk(10);DeskMenu();});
        add("回到右下角",delegate{popup.IsOpen=false;Home();});add("退出",delegate{Close();});
        page.Children.Add(Gap(Label("大小 "+deskPercent+"%  ·  拖桌面移位，滚轮缩放",12,Muted),0,9));
        var status=!rhythm.Enabled?"关":IsVisible && !inputBeats.Active?"未连接":"开";
        page.Children.Add(Gap(Btn("键鼠互动",Label("键鼠互动 · "+status+"   |   按键 / 点击 +1 小鱼干",12,"#326C59"),29,delegate{rhythm.Enabled=!rhythm.Enabled;SyncRhythm();SaveFeatures();DeskMenu();},"#E4F1E9","只存小鱼干总数，不保存输入内容"),2,6,2,0));
    }
}
