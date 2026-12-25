using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.IO;
using System.Collections.Generic;

static partial class Test {
    public static void Film(){
        Directory.CreateDirectory("work/turn");
        var sheet=new DrawingVisual();
        using(var dc=sheet.RenderOpen()){
            dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,1400,640));
            for(int i=0;i<10;i++){
                var m=new Motion();m.Start(Act.Watch,8);for(int j=0;j<24;j++)m.Tick(1.0/60,new Point(145,115));
                var p=m.pet;p.style=i<5?8:7;p.profile=new[]{.0,.45,.63,.82,.97}[i%5];p.leftTrack=p.rightTrack=p.gazeX=p.profile;
                dc.PushTransform(new TranslateTransform(i%5*280,i/5*320));dc.PushClip(new RectangleGeometry(new Rect(0,0,280,320)));
                dc.PushTransform(new ScaleTransform(2.5,2.5));dc.PushTransform(new TranslateTransform(-67,-21));p.Paint(dc);dc.Pop();dc.Pop();dc.Pop();dc.Pop();
            }
        }Save(sheet,1400,640,"work/face-detail.png");
        // Verify continuous head and independent ear roots at several update rates.
        foreach(int hz in new[]{20,30,60,120}){
            var turn=new Motion();turn.Start(Act.Listen,4.2);double min=0,max=0,prev=0;
            for(int i=0;i<4*hz;i++){
                turn.Tick(1.0/hz,new Point(132,108));var a=turn.pet.profile;
                min=Math.Min(min,a);max=Math.Max(max,a);
                if(Math.Abs(prev-a)>1.93/hz)throw new Exception("Head snapped");prev=a;
            }
            if(min>-.6 || max<.6 || Math.Abs(prev)>.14)throw new Exception("Incomplete head turn");
        }
        var movie=new Motion();movie.Start(Act.Listen,4.2);
        var rub=new Motion();rub.Start(Act.Rub,2.75);Directory.CreateDirectory("work/scritch");
        for(int j=0;j<120;j++){
            if(j==82)rub.Start(Act.Watch,3);
            for(int k=0;k<2;k++)rub.Tick(1.0/60,new Point(135,115));
            var u=new DrawingVisual();using(var dc=u.RenderOpen()){
                dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,480,432));dc.PushTransform(new ScaleTransform(1.5,1.5));rub.pet.Paint(dc);dc.Pop();
            }Save(u,480,432,"work/scritch/"+j+".png");
            for(int k=0;k<2;k++)movie.Tick(1.0/60,new Point(132,108));
            var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,480,432));dc.PushTransform(new ScaleTransform(1.5,1.5));movie.pet.Paint(dc);dc.Pop();
            }Save(v,480,432,"work/turn/"+j+".png");
        }
    }
    public static void PortraitSheet(){
        var v=new DrawingVisual();using(var dc=v.RenderOpen()){
            dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,1280,864));
            for(int i=0;i<12;i++){
                var m=new Motion();var p=m.pet;p.style=i>=8?7:8;p.side=i==1?-1:1;
                m.Start(new Act[]{Act.Watch,Act.Walk,Act.Run,Act.Listen,Act.Watch,Act.Rub,Act.Chest,Act.Watch,Act.SideSit,Act.Walk,Act.Watch,Act.Watch}[i],5);
                if(i==7 || i==10 || i==11){p.taste=i%4;p.holdSnack=i==11?.57:1;p.packetStart=new Point(154,152);p.portion=.87;p.packetAngle=i==10?-12:5;p.nibble=.86;}
                for(int j=0;j<100;j++)m.Tick(1.0/60,new Point(135,115));
                if(i==4){p.profile=-.57;p.pitch=.78;}
                dc.PushTransform(new TranslateTransform((i%4)*320,i/4*288));p.Paint(dc);dc.Pop();
            }
        }Save(v,1280,864,"work/portraits.png");
    }
}
sealed partial class Companion {
    void ExtraChecks(){
        ShowHome();Press("喂猫条");Snapshot("flavors");
        ShowHome();Press("更多动作");Press("喂食与猫条");Press("换最爱口味");if(favoriteTaste!=1)throw new Exception("Taste selector");
        Press("换最爱口味");Press("换最爱口味");Press("换最爱口味");
        TimerPage();Press("试响");if(timerPhase!=TimerPhase.Off || rounds!=0)throw new Exception("Preview modified timer");EndTimer();Snapshot("clock-page");ToggleTimer();Snapshot("clock-start");
        pausedRemaining=TimeSpan.FromSeconds(95);timerPhase=TimerPhase.PausedFocus;
        if(Remaining()!="01:35")throw new Exception("Incorrect paused minutes");
        var b=MakeClock();PaintClock();b.Measure(new Size(206,56));b.Arrange(new Rect(0,0,206,56));b.UpdateLayout();
        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(412,112,192,192,PixelFormats.Pbgra32);bmp.Render(b);
        var outp=new System.Windows.Media.Imaging.PngBitmapEncoder();outp.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var f=File.Create("work/alarm.png"))outp.Save(f);
        EndTimer();seatDismissed=true;source=new MusicSource{Id="mock",Playing=true,Name="示例播放器",State="播放中"};MusicPage();Snapshot("music-back");seatDismissed=false;source=null;
        Test.PortraitSheet();
    }
    void ExtrasSmoke(){
        testing=true;hover=false;
        var timer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(340)};int s=0;
        var log=new List<string>();
        Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);log.Add(label);};
        var track=new MusicSource{Id="mock",Playing=true,Name="模拟播放器",Title="座位测试"};
        timer.Tick+=delegate{try{
            s++;
            if(s==1){ApplyMusic(new List<MusicSource>{track});check(OnSeat,"playing");
                double x=strip.Left,y=strip.Top;
                foreach(var a in seatActs){brain.Start(a,2);UpdateStrip();check(OnSeat && strip.Top==y && strip.Left==x,"seat "+a);}
                for(int i=0;i<100;i++){Next(new Point());UpdateStrip();if(!OnSeat || world.Active || !CanSit())throw new Exception("Escaped seat "+brain.action);}
                OpenPanel();Press("工作与提醒");Press("番茄钟 · 未开始");Press("开始专注");popup.IsOpen=false;
            }
            if(s==2){track.Playing=false;track.Paused=true;ApplyMusic(new List<MusicSource>{track});check(OnSeat,"paused music stays");track.Playing=true;track.Paused=false;ApplyMusic(new List<MusicSource>{track});check(OnSeat && alarm.IsVisible && !WindowRect(alarm).IntersectsWith(WindowRect(strip)),"clock with seat");clockButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(paused && clockAction.Text=="继续","pause");}
            if(s==3){clockButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(timerPhase==TimerPhase.Focus,"resume");timerDeadline=DateTime.Now.AddSeconds(-1);FeatureTick(1);FeatureTick(1);check(nowRinging && rounds==1 && OnSeat,"single alarm");}
            if(s==4){check(pet.shock>0 && OnSeat && wobble.Angle!=0,"startle on seat");clockButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(timerPhase==TimerPhase.Break,"start rest");
                OpenPanel();Press("喂猫条");Press("金枪鱼");check(!OnSeat && snacking && alarm.IsVisible,"manual food priority");}
            if(s==5){check(packet.IsVisible || gripped,"tube on screen");
                for(int i=0;i<230 && !gripped;i++){SnackTick(.016,new Point(Left+148*zoom,Top+116*zoom));brain.Tick(.016,new Point(148,116));}
                check(gripped && !packet.IsVisible,"grip handoff");timerDeadline=DateTime.Now.AddSeconds(-1);FeatureTick(1);}
            if(s==7){check(pet.holdSnack>.7 && pet.shock==0 && alarmPending,"no interruption while feeding");}
            if(s==8){double h=brain.hunger;for(int i=0;i<390 && snacking;i++){SnackTick(.02,new Point(Left+145,Top+172));brain.Tick(.02,new Point(145,172));}
                check(!snacking && brain.hunger<h && !OnSeat && brain.action==Act.NoseLick,"ate and recovered");EndTimer();OpenPanel();Press("音乐");Press("回到音乐座");}
            if(s==9){check(OnSeat && !alarm.IsVisible,"manual return");OpenPanel();Press("抓老鼠");check(!OnSeat && world.Active,"manual chase");ToggleTimer();check(world.Active && alarm.IsVisible,"timer keeps chase");}
            if(s==11){check(!OnSeat && world.Active,"seat stays dismissed");EndTimer();
                StopWorld();brain.Start(Act.Watch,10);ApplyMusic(new List<MusicSource>());ApplyMusic(new List<MusicSource>{track});check(seatDismissed && !OnSeat,"metadata gap");
                OpenPanel();Press("工作与提醒");Press("番茄钟 · 未开始");Press("试响");check(nowRinging && timerPhase==TimerPhase.Off && alarm.IsVisible && rounds==1,"try alarm");EndTimer();File.WriteAllLines("work/extras.log",log);timer.Stop();Close();}
        }catch(Exception e){timer.Stop();File.WriteAllText("work/extras.log",s+" "+e);Application.Current.Shutdown(1);}};timer.Start();
    }
}
