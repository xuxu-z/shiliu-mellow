using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

sealed partial class Companion {
    readonly MusicReader musicReader=new MusicReader();
    List<MusicSource> players=new List<MusicSource>();
    MusicSource source;
    string chosenPlayer, musicMessage;
    bool systemKeys, readingMusic, sendingMusic, closingMusic;
    double messageUntil, listenAt=-60, nextListen;
    Window strip;
    Border stripFrame;
    const double StripWidth=280, StripHeight=84;
    // Only undo a lift we applied ourselves, never a drag or scene movement.
    double seatLift, liftedTop;
    double sitAfter;
    Rect lastAnchor=Rect.Empty;
    bool HoldingStrip {get{return stripFrame!=null && (stripFrame.IsMouseOver || stripFrame.IsMouseCaptureWithin);}}
    TextBlock sourceLabel, musicHint, modeLabel;
    MusicView musicPanel, stripView;
    sealed class MusicView {
        public FrameworkElement Root;
        public TextBlock Title, Detail, ToggleText;
        public Button Open;
        public RotateTransform Record;
        public Button[] Actions;
        public UniformGrid Transport;
    }
    void InitMusic(){
        Loaded+=delegate{RefreshMusic();};
        IsVisibleChanged+=delegate{if(!IsVisible)UpdateStrip();else if(IsLoaded)RefreshMusic();};
        Closing+=delegate{closingMusic=true;if(strip!=null)strip.Close();};
    }
    async void RefreshMusic(){
        if((!live && !musicSmoke) || readingMusic || closingMusic || !IsVisible || muted)return;
        if(!musicStrip && !musicReacts && !(popup.IsOpen && musicPanel!=null))return;
        readingMusic=true;
        try{
            bool titles=musicTitles;
            var rows=await Task.Run(()=>musicReader.Read(titles));
            if(!closingMusic && IsVisible && !muted){if(titles!=musicTitles)foreach(var row in rows)row.Title="";ApplyMusic(rows);}
        }catch(Exception e){
            System.Diagnostics.Debug.WriteLine(e.Message);
            if(!closingMusic){ApplyMusic(new List<MusicSource>());MusicFeedback("读取失败 · 仍可用系统媒体键");}
        }finally{readingMusic=false;}
    }
    void ApplyMusic(List<MusicSource> rows){
        players=rows;var next=MusicSource.Pick(rows,chosenPlayer);
        if(next==null && chosenPlayer!=null){chosenPlayer=null;next=MusicSource.Pick(rows,null);MusicFeedback("播放器已关闭 · 已改为跟随系统");}
        bool same=source!=null && next!=null && next.Id==source.Id;
        double now=clock.Elapsed.TotalSeconds;
        if(next!=null && next.Playing){
            if((!same || !source.Playing) && CanListen() && now>=nextListen){listenAt=now;nextListen=now+12;}
        }else{
            listenAt=-60;
        }
        // Activity and media availability are separate. A momentary metadata
        // gap must not cancel a manual leave or steal focus back from a game.
        if(next!=null && lastPlayer!=null && next.Id!=lastPlayer && !SameQQ(lastPlayer,next.Id))seatDismissed=false;
        if(next!=null)lastPlayer=next.Id;
        if(next==null || !same && !SameQQ(source==null?null:source.Id,next.Id))seatHeld=false;
        source=next;UpdateMusicPanel();UpdateStrip();
    }
    bool CanListen(){return musicReacts && timerPhase!=TimerPhase.Focus && !muted && !pressed.HasValue && !brain.Asleep && !brain.Touching && !world.Active;}
    void MusicPose(double now){
        if(strip!=null && strip.IsVisible && stripView!=null && source!=null && source.Playing && musicReacts && timerPhase!=TimerPhase.Focus)
            stripView.Record.Angle=(now*42)%360;
        double t=now-listenAt;
        if(t<0 || t>2.6 || !CanListen()){pet.listening=0;return;}
        pet.listening=Math.Min(1,Math.Min(t/.32,(2.6-t)/.75))*(.87+.13*Math.Cos(6*t));
    }
    void MusicFeedback(string text){
        musicMessage=text;messageUntil=clock.Elapsed.TotalSeconds+3.5;UpdateMusicPanel();UpdateStrip();
    }
    void NextPlayer(){
        if(players.Count==0){RefreshMusic();return;}
        int index=chosenPlayer==null?0:players.FindIndex(p=>p.Id==chosenPlayer)+1;
        chosenPlayer=index<players.Count?players[index].Id:null;
        messageUntil=0;ApplyMusic(players);
    }
    async void SendMusic(int index){
        if(sendingMusic)return;
        var target=source;
        if(systemKeys || target==null || target.Fallback){
            byte key=(byte)(index==0?VK_MEDIA_PREV_TRACK:index==1?VK_MEDIA_PLAY_PAUSE:VK_MEDIA_NEXT_TRACK);
            keybd_event(key,0,0,UIntPtr.Zero);keybd_event(key,0,KEYEVENTF_KEYUP,UIntPtr.Zero);
            MusicFeedback("已发送系统媒体键 · 由系统分配");RefreshMusic();return;
        }
        var command=index==0?target.Previous:index==1?target.Toggle:target.Next;
        if(command==null){MusicFeedback("播放器不支持此操作");return;}
        sendingMusic=true;UpdateMusicPanel();UpdateStrip();
        try{
            bool accepted=await Task.Run(command);
            if(!closingMusic && !accepted)MusicFeedback("播放器未接受操作");
        }catch(Exception){if(!closingMusic)MusicFeedback("播放器未响应 · 请重试");}
        finally{sendingMusic=false;if(!closingMusic){UpdateMusicPanel();UpdateStrip();RefreshMusic();}}
    }
    // The floating window never registers buttons in the right-click menu's navigation map.
    Button MusicButton(FrameworkElement child,string name,Action run,string bg){
        var button=new Button{Content=child,Template=bg==Peach?selected:ordinary,Background=PaintColor(bg),Cursor=Cursors.Hand,Height=31,ToolTip=name};
        AutomationProperties.SetName(button,name);button.Click+=delegate{run();};return button;
    }
    MusicView CreateMusicView(bool mini){
        var v=new MusicView();var body=new StackPanel();v.Root=body;
        var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        v.Title=Label("",mini?12.5:13.5,TextInk,true);v.Detail=Label("",11,"#366756");
        foreach(var label in new[]{v.Title,v.Detail}){label.HorizontalAlignment=HorizontalAlignment.Stretch;label.TextTrimming=TextTrimming.CharacterEllipsis;lines.Children.Add(label);}
        var grid=new UniformGrid{Columns=3};v.Transport=grid;
        if(mini){
            v.Title.TextAlignment=v.Detail.TextAlignment=TextAlignment.Center;
            v.Open=MusicButton(lines,"打开音乐小面板",OpenMusic,"Transparent");v.Open.Height=39;
            body.Children.Add(v.Open);body.Children.Add(grid);
        }else{
            var disc=new Border{Width=35,Height=35,CornerRadius=new CornerRadius(18),Background=PaintColor("#DAEDE4"),Child=Symbol("music",20,"#366B5D")};
            var title=new DockPanel();DockPanel.SetDock(disc,System.Windows.Controls.Dock.Left);title.Children.Add(Gap(disc,4,0,10));title.Children.Add(lines);
            body.Children.Add(new Border{Background=PaintColor("#EEF5EF"),CornerRadius=new CornerRadius(12),Padding=new Thickness(6,8,10,8),Child=title});
            body.Children.Add(Gap(grid,0,5));
        }
        v.Actions=new Button[3];string[] names={"上一首","播放 / 暂停","下一首"};
        for(int i=0;i<3;i++){
            int k=i;var label=Label(names[i],mini?11:12,i==1?Accent:TextInk,i==1);if(i==1)v.ToggleText=label;
            var b=MusicButton(label,names[i],delegate{SendMusic(k);},i==1?Peach:Neutral);
            if(mini)b.Height=21;
            grid.Children.Add(Gap(b,mini?1:2,0,mini?1:2));v.Actions[i]=b;
        }
        return v;
    }
    void OpenMusic(){MusicPage();popup.IsOpen=true;}
    static void SetTransport(MusicView v,bool show){
        v.Transport.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        if(v.Open==null)return;
        v.Open.Height=show?18:39;
        v.Detail.Visibility=show?Visibility.Collapsed:Visibility.Visible;
    }
    void PaintMusic(MusicView v,bool mini){
        var s=source;bool global=systemKeys || s==null || s.Fallback;
        string title=s==null?"暂无媒体会话":s.Caption(musicTitles);
        string detail=s==null?"打开播放器后自动识别":s.Name+(title==s.State?"":"  ·  "+s.State)+(global?"  ·  系统键":"");
        v.Title.Text=title;v.Title.ToolTip=title;v.Detail.Text=mini && clock.Elapsed.TotalSeconds<messageUntil?musicMessage:detail;
        v.Detail.ToolTip=v.Detail.Text;
        SetTransport(v,musicButtons && (!mini || HoldingStrip));
        if(mini && HoldingStrip && clock.Elapsed.TotalSeconds<messageUntil)v.Title.Text=musicMessage;
        v.ToggleText.Text=global || s.ConnectedQQ?(mini?"播放/暂停":"播放 / 暂停"):s.Playing?"暂停":"播放";
        for(int i=0;i<3;i++){
            bool supported=global || (i==0?s.Previous:i==1?s.Toggle:s.Next)!=null;
            var b=v.Actions[i];b.IsEnabled=supported && !sendingMusic;b.Opacity=supported?1:.4;
            string action=((TextBlock)b.Content).Text;
            b.ToolTip=supported?(global?"系统媒体键 · ":"")+action:"播放器不支持"+action;
            AutomationProperties.SetName(b,action);ToolTipService.SetShowOnDisabled(b,true);
        }
    }
    void MusicPage(){
        var page=Page("音乐控制");musicPanel=CreateMusicView(false);page.Children.Add(musicPanel.Root);
        sourceLabel=Label("",12,TextInk,true);sourceLabel.MaxWidth=161;sourceLabel.TextTrimming=TextTrimming.CharacterEllipsis;
        var selector=Btn("切换播放器",Gap(Sides(sourceLabel,Symbol("next",15),30),10,0,9),31,NextPlayer,Neutral,"点击轮换播放器，再次轮换可返回跟随系统");
        modeLabel=Label("",11.5,Accent,true);
        var mode=Btn("控制方式",modeLabel,31,delegate{systemKeys=!systemKeys;UpdateMusicPanel();UpdateStrip();},Peach,"切换会话控制 / 全局系统媒体键");
        mode.Width=86;var routing=new DockPanel();DockPanel.SetDock(mode,System.Windows.Controls.Dock.Right);
        routing.Children.Add(Gap(mode,5));routing.Children.Add(selector);page.Children.Add(Gap(routing,2,7,2));
        musicHint=Label("",11,Muted);musicHint.TextTrimming=TextTrimming.CharacterEllipsis;page.Children.Add(Gap(musicHint,0,5,0,3));
        page.Children.Add(Rule());var options=new UniformGrid{Columns=2};page.Children.Add(options);
        Action<string,bool,Action> option=(name,on,toggle)=>{
            var label=Label(name+"  ·  "+(on?"开":"关"),12,on?"#346B59":Muted);
            options.Children.Add(Gap(Btn(name,label,30,delegate{toggle();SaveFeatures();MusicPage();UpdateStrip();},on?"#E6F1EB":Neutral),2,2,2,2));
        };
        option("桌面状态条",musicStrip,delegate{musicStrip=!musicStrip;seatDismissed=seatHeld=false;});option("音乐互动",musicReacts,delegate{musicReacts=!musicReacts;});
        option("歌曲信息",musicTitles,delegate{musicTitles=!musicTitles;if(!musicTitles)foreach(var row in players)row.Title="";});option("控制按钮",musicButtons,delegate{musicButtons=!musicButtons;});
        if(!deskMode && seatDismissed && musicStrip && source!=null){
            page.Children.Add(Gap(Btn("回到音乐座",Label("回到音乐座",12.5,"#346B59",true),28,delegate{
                PrepareCommand();seatDismissed=false;seatHeld=source!=null;sitAfter=0;brain.Start(Act.Watch,3);popup.IsOpen=false;UpdateStrip();
            },"#E6F1EB"),2,4,2));
        }
        UpdateMusicPanel();RefreshMusic();
    }
    void UpdateMusicPanel(){
        if(musicPanel==null)return;PaintMusic(musicPanel,false);
        bool canTarget=source!=null && !source.Fallback;
        modeLabel.Text=systemKeys || !canTarget?"系统媒体键":"会话控制";
        controls["控制方式"].IsEnabled=canTarget;
        sourceLabel.Text=(chosenPlayer==null?"跟随系统":"指定 · "+source.Name)+"    /    "+players.Count+" 个播放器";
        sourceLabel.ToolTip=sourceLabel.Text;
        musicHint.Text=!deskMode && seatDismissed && musicStrip && source!=null?"已离座 · 也可从下方回到音乐座":clock.Elapsed.TotalSeconds<messageUntil?musicMessage:source==null?"可先使用系统媒体键，播放后自动刷新":source.Fallback?"QQ 未提供媒体会话 · 按键由系统分配":systemKeys?"全局媒体键可能控制其他播放器":source.ConnectedQQ?"QQ 未明确播放状态 · 有声音时显示输出":players.Count>1?"点上方切换播放器 · 灰色按钮表示不支持":deskMode?"点击同桌底栏打开控制 · 灰色表示不支持":"播放时悬停状态条可控制 · 灰色表示不支持";
    }
    Border StripFrame(){
        stripView=CreateMusicView(true);
        var surface=new Grid{Background=new ImageBrush(new Sixteen().MusicSeat())};
        stripView.Record=new RotateTransform();
        var groove=new System.Windows.Shapes.Path{Data=Geometry.Parse("M14 48 Q16 41 22 39 M31 63 Q36 61 38 55"),
            Stroke=PaintColor("#B1D3CA"),StrokeThickness=1.2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            RenderTransform=stripView.Record,IsHitTestVisible=false};
        stripView.Record.CenterX=26;stripView.Record.CenterY=51;surface.Children.Add(groove);
        surface.Children.Add(Gap(stripView.Root,50,33,50,12));
        var frame=new Border{Width=StripWidth,Height=StripHeight,Child=surface,Cursor=Cursors.Hand};
        frame.MouseLeftButtonUp+=(o,e)=>{if(!e.Handled){OpenMusic();e.Handled=true;}};
        return frame;
    }
    void PlaceBehindPet(){
        BehindCat(new WindowInteropHelper(strip).Handle,new WindowInteropHelper(this).Handle,0,0,0,0,0x13);
    }
    void CreateStrip(){
        stripFrame=StripFrame();lastAnchor=Rect.Empty;
        strip=new Window{Title=petName+" · 音乐",Width=StripWidth,Height=StripHeight,WindowStyle=WindowStyle.None,
            ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,
            ShowActivated=false,Topmost=Topmost,FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"),Content=new Viewbox{Child=stripFrame}};
        strip.SourceInitialized+=delegate{
            // Keep the paws in front of the cushion, including during transport clicks.
            HwndSource.FromHwnd(new WindowInteropHelper(strip).Handle).AddHook(NoSeatActivation);
        };
        stripFrame.MouseEnter+=delegate{if(stripView!=null)PaintMusic(stripView,true);};
        stripFrame.MouseLeave+=delegate{if(stripView!=null && strip.IsVisible)PaintMusic(stripView,true);};
        strip.Closed+=delegate{strip=null;stripView=null;stripFrame=null;};
    }
    static IntPtr NoSeatActivation(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==0x21){handled=true;return new IntPtr(3);} // WM_MOUSEACTIVATE: MA_NOACTIVATE
        return IntPtr.Zero;
    }
    // An open QQ process or session is not evidence of playback. Its commands
    // remain available in the menu even when the seat is absent.
    string lastPlayer;
    static bool SameQQ(string a,string b){return a!=null && b!=null && (a=="qq:keys" || a.IndexOf("qqmusic",StringComparison.OrdinalIgnoreCase)>=0) && (b=="qq:keys" || b.IndexOf("qqmusic",StringComparison.OrdinalIgnoreCase)>=0);}
    bool seatDismissed,seatHeld;
    bool OnSeat {get{return strip!=null && strip.IsVisible;}}
    bool ShowStrip(){return musicStrip && !seatDismissed && source!=null && (source.Playing || seatHeld);}
    void LeaveMusic(){
        if(OnSeat || seatHeld || (source!=null && source.Playing && musicStrip))seatDismissed=true;
        seatHeld=false;
        StowSeat();
    }
    void PrepareCommand(){
        LeaveMusic();StopSnack();Interrupt();StopWorld();
    }
    static readonly Act[] seatActs={Act.Listen,Act.Squint,Act.Wash,Act.Chest,Act.Cross,Act.SideSit,Act.NoseLick,Act.Drowsy,Act.Loaf,Act.Yawn,Act.ScratchEar,Act.Watch};
    void QuietPose(){
        if(!auto){brain.Start(Act.Watch,4);return;}
        Act a=seatActs[rnd.Next(seatActs.Length)];
        if(timerPhase==TimerPhase.Focus || brain.energy<.22)a=rnd.Next(3)==0?Act.Drowsy:Act.Loaf;
        if(a==brain.action)a=brain.action==Act.Watch?Act.Listen:Act.Watch;
        brain.Start(a,a==Act.Loaf?9:a==Act.Wash?4.6:a==Act.Yawn?2.4:a==Act.NoseLick?1.3:2.6+2*rnd.NextDouble());
    }
    bool CanSit(){
        if(snacking || world.Active || stage!=null || docking>=0 || dragging || pet.walk>.04 || pet.nest+pet.pillow+pet.board+pet.box>.04)return false;
        switch(brain.action){
            case Act.Watch:case Act.Squint:case Act.Listen:case Act.Drowsy:case Act.Alert:
            case Act.Rub:case Act.Pat:case Act.Ask:case Act.Boop:case Act.Flick:case Act.Paw:
            case Act.Wash:case Act.Loaf:case Act.ScratchEar:case Act.Chest:case Act.SideSit:case Act.Yawn:case Act.Cross:case Act.NoseLick:return true;
            default:return false;
        }
    }
    // The cream cushion meets the paws at local y=267; the dial starts below the shadow.
    static Rect StripPosition(Rect area,Rect cat,bool beside,out double lift,int preferredSide=0){
        double scale=cat.Width/320;
        double z=Math.Min(Math.Max(.90,scale),Math.Min(area.Width/StripWidth,area.Height/StripHeight));
        double w=StripWidth*z,h=StripHeight*z;
        double x=cat.Left+(cat.Width-w)*.5,y=cat.Top+267*scale-19*z;
        lift=Math.Max(0,y+h-area.Bottom);
        if(beside || cat.Top-lift<area.Top){
            lift=0;
            double left=cat.Left-area.Left,right=area.Right-cat.Right;
            z=Math.Min(z,Math.Max(.9,Math.Min(1,(Math.Max(left,right)-4)/StripWidth)));
            w=StripWidth*z;h=StripHeight*z;
            // Keep the same side during a chase until it runs out of room.
            bool useLeft=preferredSide<0 && left>=w+3?true:preferredSide>0 && right>=w+3?false:left>right;
            x=useLeft?cat.Left-w-3:cat.Right+3;
            y=cat.Bottom-h-8*scale;
            if(Math.Max(left,right)<w+3){
                x=cat.Left+(cat.Width-w)*.5;
                y=cat.Top-area.Top>area.Bottom-cat.Bottom?cat.Top-h-3:cat.Bottom+3;
            }
        }
        return new Rect(Math.Max(area.Left,Math.Min(area.Right-w,x)),Math.Max(area.Top,Math.Min(area.Bottom-h,y-lift)),w,h);
    }
    void ReleaseSeat(){
        if(seatLift>0 && Math.Abs(Top-liftedTop)<=1 && !world.Active && !dragging)Top=lastAnchor.Top;
        seatLift=0;lastAnchor=Rect.Empty;
    }
    void StowSeat(){
        bool outer=positioning;positioning=true;
        try{if(strip!=null && strip.IsVisible)strip.Hide();ReleaseSeat();}
        finally{positioning=outer;}
    }
    // A seat is placed once, never translated along the cat's path. Wait until
    // both the pose and screen position have settled before placing another.
    void SeatTick(double now){
        if(closingMusic || positioning)return;
        positioning=true;
        try{UpdateSeat(now);}finally{positioning=false;}
    }
    void UpdateSeat(double now){
        if(deskMode || !IsVisible || muted || !ShowStrip()){
            if(!lastAnchor.IsEmpty || strip!=null && strip.IsVisible)StowSeat();
            return;
        }
        bool seated=strip!=null && strip.IsVisible;
        bool moved=seated && (Math.Abs(Left-lastAnchor.Left)>1 || Math.Abs(Top-liftedTop)>1 || Math.Abs(Width-lastAnchor.Width)>.1);
        // Only acquisition needs a seated pose. Once acquired the director keeps
        // the cat local; grooming, gestures and changes of expression keep the seat.
        if(seated && !moved && !dragging && !world.Active && !snacking && stage==null && docking<0 && brain.action!=Act.Walk && brain.action!=Act.Run && brain.action!=Act.Lift)return;
        if(!CanSit() || moved){
            sitAfter=now+2.5;
            if(seated)StowSeat();
            return;
        }
        if(seated || pressed.HasValue || now<sitAfter)return;
        // Do not re-seat during a chain of short poses between two chases.
        if(sitAfter>0 && brain.age<.45)return;
        sitAfter=0;
        var cat=new Rect(Left,Top,Width,Height);double lift;
        var seat=StripPosition(Area(),cat,false,out lift);
        if(strip==null)CreateStrip();
        seatHeld=true;Interrupt();lastAnchor=cat;seatLift=lift;
        if(lift>0)Top=cat.Top-lift;
        liftedTop=Top;
        strip.Width=seat.Width;strip.Height=seat.Height;strip.Left=seat.Left;strip.Top=seat.Top;
        PaintMusic(stripView,true);strip.Topmost=Topmost;strip.Show();PlaceBehindPet();
    }
    void UpdateStrip(){
        if(closingMusic)return;
        SeatTick(clock.Elapsed.TotalSeconds);
        if(strip==null || !strip.IsVisible)return;
        PaintMusic(stripView,true);
        if(strip.Topmost!=Topmost){strip.Topmost=Topmost;PlaceBehindPet();}
    }
}
