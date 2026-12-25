using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

sealed partial class Companion {
    // Exercise the live Viewbox, host frame clock and secondary windows without loading a save.
    void DeskSmoke(){
        testing=true;hover=false;office=false;preferDesk=true;sound=false;
        int step=0;var log=new List<string>();var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(420)};
        Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);log.Add(label);};
        var track=new MusicSource{Id="mock",Playing=true,Name="模拟播放器",Title="同桌测试"};
        timer.Tick+=delegate{try{
            step++;
            if(step==1){
                check(inputBeats.Active,"input registered");
                check(deskMode && desk.Drawn>1 && desk.View.IsVisible && !pet.IsVisible,"startup and render");
                var pt=new Point(345,150);check(desk.Pick(desk.View.PointFromScreen(desk.View.PointToScreen(pt)))==DeskAction.Head,"screen hit");
                ApplyMusic(new List<MusicSource>{track});DeskCommand(DeskAction.Timer);
                check(!OnSeat && timerPhase==TimerPhase.Focus && (alarm==null || !alarm.IsVisible),"no duplicate strip or alarm");
                placed[0]=true;OpenPanel();Press("切回猫咪");
            }
            if(step==3){
                check(!inputBeats.Active,"input released in cat mode");
                check(!deskMode && pet.IsVisible && timerPhase==TimerPhase.Focus && alarm.IsVisible && rooms[0].IsVisible,"cat, clock and furniture restored");
                check(OnSeat,"music seat restored");OpenPanel();Press("猫娘同桌");
            }
            if(step==4){
                check(inputBeats.Active,"input restored");
                OpenPanel();Press("键鼠互动");check(!inputBeats.Active && !rhythm.Enabled,"disabled");
                Press("键鼠互动");check(inputBeats.Active && rhythm.Enabled,"re-enabled");popup.IsOpen=false;
                Hide();check(!inputBeats.Active,"input released while hidden");Show();check(inputBeats.Active,"input restored on show");
                check(!rooms[0].IsVisible && !alarm.IsVisible && !OnSeat && source==track,"no orphan windows");
                DeskCommand(DeskAction.Music);check(popup.IsOpen && musicPanel!=null,"music popup");popup.IsOpen=false;
                DeskCommand(DeskAction.Work);check(popup.IsOpen && controls.ContainsKey("工作记录"),"work popup");popup.IsOpen=false;
                timerDeadline=DateTime.Now.AddSeconds(-1);DueAlarm();DueAlarm();check(OfferBreak && rounds==1,"live single expiry");
                DeskCommand(DeskAction.Timer);check(timerPhase==TimerPhase.Break,"rest");
            }
            if(step==5){timer.Stop();File.WriteAllLines("work/desk-smoke.log",log);Close();}
        }catch(Exception e){timer.Stop();File.WriteAllText("work/desk-smoke.log",step+" "+e);Application.Current.Shutdown(1);}};
        Loaded+=delegate{timer.Start();};
    }
    // Runs off-screen. No tray, media session, user memory or working timer file.
    void CheckDesk(bool preview){
        var catSize=new Size(Width,Height);sound=false;
        ReadDesk("desk\t1\t85\t1\t1".Split('\t'));
        if(!rhythm.Enabled || rhythm.Fish!=0)throw new Exception("Legacy record");
        if(!inputBeats.Press(3,0,3)||inputBeats.Press(3,0,3)||!inputBeats.Press(3,2,3)||inputBeats.Press(3,1,3)||!inputBeats.Press(3,0,3))throw new Exception("Repeat or overlap");
        if(inputBeats.Press(3,1,3) || !inputBeats.Press(3,0,3))throw new Exception("Re-press lost");
        if(DeskInput.Clicks(0xC00)!=0 || DeskInput.Clicks(0x2AA)!=0 || DeskInput.Clicks(0x155)!=5 || DeskInput.Clicks(0)!=0)throw new Exception("Mouse flags");
        rhythm.Earn(DeskBeat.Type,1,1);if(rhythm.At(1.25)!=DeskBeat.Type)throw new Exception("Typing mode");
        rhythm.Earn(DeskBeat.Mouse,2,1.3);if(rhythm.At(1.31)!=DeskBeat.Mouse || rhythm.At(2.4)!=DeskBeat.Relax || rhythm.Fish!=3)throw new Exception("Mouse and relax");
        rhythm.Enabled=false;rhythm.Earn(DeskBeat.Mouse,1,3);if(rhythm.Fish!=3)throw new Exception("Opt out");rhythm.Enabled=true;rhythm.Rest();
        ShowHome();Snapshot("desk-entry");Press("猫娘同桌");ShowHome();Snapshot("desk-menu");
        if(!deskMode || !preferDesk || !deskBox.IsEnabled || deskBox.Visibility!=Visibility.Visible || world.Active)throw new Exception("Mode not activated");
        var points=new Dictionary<DeskAction,Point>{
            {DeskAction.Head,new Point(331,145)},{DeskAction.Kitten,new Point(422,248)},
            {DeskAction.Lamp,new Point(470,97)},
            {DeskAction.Timer,new Point(135,511)},{DeskAction.Fish,new Point(202,511)},{DeskAction.Music,new Point(332,511)},
            {DeskAction.Work,new Point(466,511)},{DeskAction.Voice,new Point(527,511)},
            {DeskAction.Drag,new Point(214,280)},{DeskAction.Plant,new Point(55,336)}};
        foreach(var hit in points)if(desk.Pick(hit.Value)!=hit.Key)throw new Exception("Touch: "+hit.Key);
        var qq=new MusicSource{Id="qq",Name="QQ 音乐",State="正在播放",Playing=true,Current=true,Title="午后窗台"};
        ApplyMusic(new List<MusicSource>{qq});if(source!=qq || OnSeat || !DeskData(1,.016,new Point(),0).ActiveMusic)throw new Exception("Music seat duplicated");
        DeskCommand(DeskAction.Head);DeskCommand(DeskAction.Kitten);if(pets!=1)throw new Exception("Repeated pet counting");
        DeskCommand(DeskAction.Timer);var deadline=timerDeadline;
        if(timerPhase!=TimerPhase.Focus)throw new Exception("Focus start");
        Press("切回猫咪");if(deskMode || preferDesk || timerDeadline!=deadline || Width!=catSize.Width || Height!=catSize.Height || source!=qq)throw new Exception("Shared state lost");
        ToggleTimer();var left=pausedRemaining;SwitchAvatar(true);
        if(!paused || pausedRemaining!=left || source!=qq)throw new Exception("Pause lost");
        DeskCommand(DeskAction.Timer);if(timerPhase!=TimerPhase.Focus)throw new Exception("Resume failed");
        timerDeadline=DateTime.Now.AddSeconds(-1);DueAlarm();DueAlarm();ringAt=clock.Elapsed.TotalSeconds; // Simulate the visible window alert after offscreen expiry.
        if(rounds!=1 || !OfferBreak)throw new Exception("Expiry");
        DeskCommand(DeskAction.Timer);if(timerPhase!=TimerPhase.Break)throw new Exception("Break not started");
        EndTimer();ResizeDesk(10);DeskCommand(DeskAction.Lamp);var record=DeskRecord();
        var next=new Companion();next.ReadDesk(record.Split('\t'));if(next.rhythm.Fish!=3 || !next.rhythm.Enabled || next.deskPercent!=95 || next.deskLamp || !next.preferDesk)throw new Exception("Saved settings");next.Close();
        if(preview)DeskPreview();
    }
    static void DeskPreview(){
        var avatar=new DeskAvatar();var size=new Size(572,536);avatar.Measure(size);avatar.Arrange(new Rect(size));
        var f=new DeskFrame{Delta=1.0/60,Idle=.3,Name="十六",Lamp=true,Speech=true,Timer="▶  25:00",Music="♫   音乐控制"};
        var beat=new DeskRhythm{Fish=2194};
        using(var frames=new BinaryWriter(File.Create("work/desk-frames.bin"))){
            for(int i=0;i<480;i++){
                f.Time=i/60.0;f.Cursor=i<60?new Point(185,206):i<202?new Point(340,140):i<334?new Point(410,247):new Point(474,390);
                if(i>=36 && i<136 && i%10==0)beat.Earn(DeskBeat.Type,1,f.Time);
                if(i==199 || i==223 || i==250)beat.Earn(DeskBeat.Mouse,1,f.Time);
                f.Fish=beat.Fish;f.Beat=beat.At(f.Time);f.BeatAge=f.Time-beat.Last;
                avatar.Advance(f);
                if(i==60)avatar.Reply(DeskAction.Screen,"你敲键盘，我也来帮忙！");
                if(i==202)avatar.Reply(DeskAction.Screen,"这只鼠标，也归我管啦。");
                if(i==334)avatar.Reply(DeskAction.Head,"呼噜……再挠两下嘛。");
                if(i%3!=0)continue;
                avatar.UpdateLayout();var bmp=new RenderTargetBitmap(572,536,96,96,PixelFormats.Pbgra32);bmp.Render(avatar);
                if(i==0){var tip=avatar.TipForCheck;if(avatar.Pick(tip)!=DeskAction.Tail)throw new Exception("Tail hit");}
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
                using(var stream=new MemoryStream()){encoder.Save(stream);frames.Write((int)stream.Length);frames.Write(stream.ToArray());}
            }
        }
        if(avatar.Drawn<159)throw new Exception("Missing rendered frames: "+avatar.Drawn);
    }
}

