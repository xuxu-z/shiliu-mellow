using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Controls.Primitives;

sealed partial class Companion {
    Window alarm;
    Border clockCard;
    TextBlock clockRead,phaseCaption,clockAction;
    Button clockButton;
    RotateTransform wobble;
    double ringAt=-100,replyAt=-100;
    bool finishedFocus,alarmPending,ending,alarmBusy;
    bool nowRinging {get{return clock.Elapsed.TotalSeconds-ringAt<1.62;}}
    bool paused {get{return timerPhase==TimerPhase.PausedFocus || timerPhase==TimerPhase.PausedBreak || timerPhase==TimerPhase.PausedLongBreak;}}
    string Remaining(){
        TimeSpan left=paused?pausedRemaining:timerDeadline-DateTime.Now;
        int secs=timerPhase==TimerPhase.Off?0:(int)Math.Ceiling(Math.Max(0,left.TotalSeconds));
        return (secs/60).ToString("00")+":"+(secs%60).ToString("00");
    }
    string PhaseName(){
        if(timerPhase==TimerPhase.Off)return finishedFocus?"专注结束":"休息结束";
        if(timerPhase==TimerPhase.Focus || timerPhase==TimerPhase.PausedFocus)return "专注";
        return timerPhase==TimerPhase.Break || timerPhase==TimerPhase.PausedBreak?"短休息":"长休息";
    }
    void InitExtras(){
        Loaded+=delegate{SyncAlarm();};
        IsVisibleChanged+=delegate{if(!IsVisible)HideExtras();else if(IsLoaded)SyncAlarm();};
        Closing+=delegate{ending=true;if(alarm!=null)alarm.Close();if(packet!=null)packet.Close();};
    }
    void HideExtras(){
        if(ending)return;StopSnack();if(alarm!=null)alarm.Hide();alarmPending=false;pet.shock=0;
    }
    static DrawingImage ClockFace(){
        var g=new DrawingGroup();using(var d=g.Open()){
            var outline=new Pen(PaintColor("#754239"),1.9){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            var coral=PaintColor("#E9785F");
            d.DrawLine(outline,new Point(12,34),new Point(8,40));d.DrawLine(outline,new Point(31,34),new Point(35,40));
            d.DrawGeometry(coral,outline,Geometry.Parse("M2 14 C-1 5 7 -1 15 4 Z M28 4 C36 -1 44 6 41 14Z"));
            d.DrawEllipse(coral,outline,new Point(21.5,22),17.8,17.8);d.DrawEllipse(PaintColor("#FFFAE8"),null,new Point(21.5,22),14.6,14.6);
            for(int i=0;i<12;i++){double a=i*Math.PI/6;d.DrawEllipse(PaintColor("#A47656"),null,new Point(21.5+12*Math.Cos(a),22+12*Math.Sin(a)),.8,.8);}
            d.DrawLine(outline,new Point(21.5,22),new Point(16,18));d.DrawLine(outline,new Point(21.5,22),new Point(25,13));d.DrawEllipse(coral,null,new Point(21.5,22),2,2);
        }var img=new DrawingImage(g);img.Freeze();return img;
    }
    Border MakeClock(){
        wobble=new RotateTransform();
        var icon=new Image{Source=ClockFace(),Height=39,Width=42,RenderTransformOrigin=new Point(.5,.78),RenderTransform=wobble};
        clockRead=Label("25:00",17,"#49312E",true);clockRead.FontFamily=new FontFamily("Consolas");
        phaseCaption=Label("专注",11,"#9A5140",true);
        var stack=new StackPanel{Width=71,VerticalAlignment=VerticalAlignment.Center};stack.Children.Add(phaseCaption);stack.Children.Add(clockRead);
        clockAction=Label("暂停",12,"#FFFDF5",true);
        clockButton=new Button{Content=clockAction,Width=49,Height=30,Cursor=Cursors.Hand,Background=PaintColor("#AF503D"),Template=ButtonSkin("#803C33")};
        clockButton.Click+=delegate{if(previewAlarm && timerPhase==TimerPhase.Off)EndTimer();else if(timerPhase==TimerPhase.Off && finishedFocus)StartBreak(rounds>0 && rounds%4==0);else ToggleTimer();};
        var stop=new Button{Content=Label("×",17,Muted),Width=20,Height=29,Template=ordinary,Cursor=Cursors.Hand,Background=Brushes.Transparent,ToolTip="结束计时 / 收起闹钟"};stop.Click+=delegate{EndTimer();};
        var row=Row(icon,stack,clockButton,Gap(stop,3));row.HorizontalAlignment=HorizontalAlignment.Center;
        return new Border{Width=206,Height=56,CornerRadius=new CornerRadius(21),Child=row,Background=PaintColor("#FFF7E9"),BorderBrush=PaintColor("#E6B59C"),BorderThickness=new Thickness(1.4)};
    }
    void PaintClock(){
        clockRead.Text=Remaining();phaseCaption.Text=previewAlarm && timerPhase==TimerPhase.Off?"试响":paused?"已暂停":PhaseName();
        string action=previewAlarm && timerPhase==TimerPhase.Off?"收起":timerPhase==TimerPhase.Off?(finishedFocus?"休息":"专注"):paused?"继续":"暂停";
        clockAction.Text=action;clockButton.ToolTip=action;System.Windows.Automation.AutomationProperties.SetName(clockButton,action);
        clockButton.Background=PaintColor(paused || timerPhase==TimerPhase.Off?"#377868":"#AF503D");
    }
    static Rect WindowRect(Window w){return new Rect(w.Left,w.Top,w.Width,w.Height);}
    Rect SafeClockPlace(Rect area){
        Rect cat=WindowRect(this);if(OnSeat)cat.Union(WindowRect(strip));
        const double w=206,h=56;double best=double.MaxValue;Rect choice=Rect.Empty;
        // Try both sides, then above, then free slots around the work area.
        Action<double,double> candidate=(x,y)=>{
            var box=new Rect(Math.Max(area.Left,Math.Min(x,area.Right-w)),Math.Max(area.Top,Math.Min(y,area.Bottom-h)),w,h);
            double score=(new Point(box.Left+w*.5,box.Top+h*.5)-new Point(cat.Left+cat.Width*.5,cat.Bottom-h*.5)).Length;
            if(cat.IntersectsWith(box))score+=50000;
            foreach(var r in rooms)if(r!=null && r.IsVisible && WindowRect(r).IntersectsWith(box))score+=5000;
            foreach(var r in new Window[]{mouse,rack,packet})if(r!=null && r.IsVisible && WindowRect(r).IntersectsWith(box))score+=5000;
            if(score<best){best=score;choice=box;}
        };
        candidate(cat.Left-w-8,cat.Bottom-h-5);candidate(cat.Right+8,cat.Bottom-h-5);candidate(cat.Left+(cat.Width-w)/2,cat.Top-h-8);
        if(best>4000)for(double y=area.Bottom-h;y>area.Top-h;y-=h+6)for(double x=area.Left;x<area.Right;x+=w/2)candidate(x,y);
        return choice;
    }
    void SyncAlarm(){
        if(ending || alarmBusy)return;
        if(deskMode || !IsVisible || !IsLoaded || muted || timerPhase==TimerPhase.Off && clock.Elapsed.TotalSeconds-ringAt>(previewAlarm?4:14)){if(alarm!=null && alarm.IsVisible)alarm.Hide();return;}
        alarmBusy=true;try{
            if(alarm==null){
                clockCard=MakeClock();alarm=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Width=206,Height=56,AllowsTransparency=true,Background=Brushes.Transparent,Content=clockCard,Owner=this,ShowActivated=false,ShowInTaskbar=false,FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI")};
                alarm.SourceInitialized+=delegate{HwndSource.FromHwnd(new WindowInteropHelper(alarm).Handle).AddHook(NoSeatActivation);};
            }
            PaintClock();alarm.Topmost=Topmost;
            // Do not tow a clock around during a chase or move it under a click.
            Rect area=Area();bool rehome=!alarm.IsVisible || !area.Contains(WindowRect(alarm));
            if(!alarm.IsMouseOver && (rehome || (!world.Active && !dragging && !snacking && pet.walk<.04))){
                var spot=SafeClockPlace(area);alarm.Left=spot.Left;alarm.Top=spot.Top;
            }
            bool overlaps=WindowRect(alarm).IntersectsWith(WindowRect(this));
            alarm.Opacity=overlaps && !nowRinging && !alarm.IsMouseOver?.34:1;
            if(!alarm.IsVisible)alarm.Show();
        }finally{alarmBusy=false;}
    }
    void AlarmMotion(double now){
        if(wobble==null)return;
        double elapsed=now-ringAt;
        if(wobble.Angle!=0 || elapsed<1.62)wobble.Angle=elapsed<1.62?Math.Sin(elapsed*54)*19*(1-elapsed/1.62):0;
        if(alarmPending && elapsed>(previewAlarm?4:10))alarmPending=false;
        if(alarmPending && alarm!=null && alarm.IsVisible && elapsed>.12 && !world.Active && !snacking && !pressed.HasValue && !dragging && !brain.Touching && !popup.IsOpen && docking<0 && pet.walk<.05 && pet.nest+pet.board+pet.box+pet.hanging+pet.pillow<.05 && (CanSit() || brain.Asleep)){
            alarmPending=false;replyAt=now;pet.alarmSide=alarm.Left+103<Left+Width/2?-1:1;
            brain.Start(Act.Alert,1.79);
        }
        double t=now-replyAt;pet.shock=t<.09?t/.09:t<1.12?Math.Pow(1-(t-.09)/1.03,2):0;
    }
    bool previewAlarm;
    void TryAlarm(){
        popup.IsOpen=false;previewAlarm=true;alarmPending=true;ringAt=clock.Elapsed.TotalSeconds;SyncAlarm();
    }
    void DueAlarm(){
        if(paused || timerPhase==TimerPhase.Off || DateTime.Now<timerDeadline)return;
        previewAlarm=false;finishedFocus=timerPhase==TimerPhase.Focus;
        if(finishedFocus){AddDay(focusByDay,Math.Max(1,focusMinutes));rounds++;AddDay(roundsByDay,1);}
        else AddDay(breaksByDay,timerPhase==TimerPhase.Break?breakMinutes:longBreakMinutes);
        timerPhase=TimerPhase.Off;pausedRemaining=TimeSpan.Zero;
        if(IsVisible && !muted){ringAt=clock.Elapsed.TotalSeconds;alarmPending=true;Tip(finishedFocus?"专注结束啦，休息一下吗？":"休息结束。想开始下一轮时再来叫我。");}
        SaveFeatures();if(timerLabel!=null)TimerPage();
    }
    void ChangeTimer(){
        previewAlarm=false;ringAt=replyAt=-100;alarmPending=false;pet.shock=0;if(wobble!=null)wobble.Angle=0;
        SaveFeatures();SyncAlarm();if(timerLabel!=null)TimerPage();
    }
    void ToggleTimer(){
        if(timerPhase==TimerPhase.Off){
            timerPhase=TimerPhase.Focus;timerDeadline=DateTime.Now.AddMinutes(focusMinutes);
            if(!world.Active && !snacking && !pressed.HasValue && !brain.Touching && CanSit() && story.Count==0)brain.Start(Act.Loaf,6);
        }else if(!paused){
            if(timerDeadline<=DateTime.Now){DueAlarm();SyncAlarm();return;}
            pausedRemaining=timerDeadline-DateTime.Now;
            timerPhase=timerPhase==TimerPhase.Focus?TimerPhase.PausedFocus:timerPhase==TimerPhase.Break?TimerPhase.PausedBreak:TimerPhase.PausedLongBreak;
        }else{
            timerDeadline=DateTime.Now+pausedRemaining;
            timerPhase=timerPhase==TimerPhase.PausedFocus?TimerPhase.Focus:timerPhase==TimerPhase.PausedBreak?TimerPhase.Break:TimerPhase.LongBreak;
        }
        ChangeTimer();
    }
    void EndTimer(){timerPhase=TimerPhase.Off;pausedRemaining=TimeSpan.Zero;ChangeTimer();}
    void StartBreak(bool longer){timerPhase=longer?TimerPhase.LongBreak:TimerPhase.Break;timerDeadline=DateTime.Now.AddMinutes(longer?longBreakMinutes:breakMinutes);ChangeTimer();}
}

