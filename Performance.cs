using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

sealed partial class Companion {
    int quality=1, ceiling=60;
    bool adaptive=true,sleepSaver=true,showRate,subscribed;
    double due,rateStart,rateNow,slowTick;
    int previousTarget;
    long frameBase;
    long FrameCount {get{return pet.drawn+(desk==null?0:desk.Drawn);}}
    TimeSpan presented=TimeSpan.MinValue;
    TextBlock performanceReadout;
    void SetRendering(bool on){
        if(on==subscribed)return;
        subscribed=on;
        if(on){
            presented=TimeSpan.MinValue;due=0;last=rateStart=clock.Elapsed.TotalSeconds;
            frameBase=FrameCount;CompositionTarget.Rendering+=RenderFrame;
        }else CompositionTarget.Rendering-=RenderFrame;
    }
    void ResumeFrames(){
        if(!IsVisible || !IsLoaded)return;
        if(muted){loop.Start();return;}
        loop.Stop();SetRendering(true);
    }
    int TargetHz(){
        if(deskMode)return Math.Min(ceiling,60);
        bool active=Math.Abs(pet.profile)>.19 || Math.Abs(pet.pitch)>.24 || snacking || nowRinging || pressed.HasValue || IsMouseOver || brain.Touching || world.Active || brain.age<1 || pet.walk>.02 || pet.listening>.01;
        if(!active && sleepSaver && brain.Asleep && pet.rest>.985 && pet.dream<.02)
            return Math.Min(ceiling,quality==0?10:quality==1?20:30);
        if(!adaptive)return ceiling;
        if(!active && (brain.action==Act.Watch || brain.action==Act.Loaf || brain.action==Act.Drowsy || brain.action==Act.Squint))
            return Math.Min(ceiling,quality==0?15:quality==1?30:60);
        return ceiling;
    }
    bool drawing,positioning,queued;
    double lastYield;
    void AdvanceFrame(){
        queued=false;
        if(!subscribed || drawing || positioning || !IsVisible)return;
        drawing=true;
        try{Tick();}finally{drawing=false;}
    }
    void RenderFrame(object sender,EventArgs e){
        var stamp=((RenderingEventArgs)e).RenderingTime;
        if(!subscribed || drawing || positioning || queued || stamp==presented)return;
        presented=stamp;double at=stamp.TotalSeconds;int hz=TargetHz();
        // Advance the deadline, not 'now + interval': one late render must not
        // permanently shift every following frame. Never burst after a stall.
        if(previousTarget!=hz || at-due>.1 || due-at>.11){previousTarget=hz;due=at;}
        if(at+.0004<due)return;
        due+=1.0/hz;if(due<=at)due=at+1.0/hz;
        double now=clock.Elapsed.TotalSeconds;
        if(now-rateStart>=1){
            rateNow=(FrameCount-frameBase)/(now-rateStart);frameBase=FrameCount;rateStart=now;
            RefreshReadout();if(showRate)ShowRateBadge();
        }
        // Yield to input regularly, even if drawing keeps WPF's render queue
        // continuously busy. Never queue more than one animation callback.
        if(now-lastYield>.065){
            lastYield=now;queued=true;Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(AdvanceFrame));
        }else AdvanceFrame();
    }
    void RefreshReadout(){
        if(performanceReadout!=null)performanceReadout.Text=rateNow>0?String.Format("实绘 {0:F0} FPS   ·   目标 {1} FPS   ·   平均 {2:F1} ms",rateNow,TargetHz(),1000/rateNow):"等待下一次采样…";
    }
    // Keep 120 Hz integration independent from the display's cadence. Only
    // publish one pair of interpolated desktop coordinates per drawn frame.
    const double Physics=1.0/120;
    double remainder;
    Point oldCursor,oldBody;
    int sceneId=-1;
    Point WorldPosition(double dt,Point cursor){
        if(sceneId!=world.serial){remainder=0;sceneId=world.serial;oldCursor=cursor;oldBody=new Point(world.x,world.y);}
        remainder+=dt;
        while(remainder>=Physics && world.Active){
            oldBody=new Point(world.x,world.y);remainder-=Physics;
            double t=Math.Max(0,Math.Min(1,1-remainder/Math.Max(.0001,dt)));
            world.Update(Physics,oldCursor+(cursor-oldCursor)*t);
        }
        oldCursor=cursor;
        var current=new Point(world.x,world.y);
        if(!world.Active || world.OnWindow || world.Acrobat || (current-oldBody).LengthSquared>1600)return current;
        return oldBody+(current-oldBody)*(remainder/Physics);
    }
}
sealed partial class Sixteen {public long drawn;}

sealed partial class Companion {
    readonly TextBlock fpsBadge=Label("",11,"#365C50",true);
    Border fpsBox;
    void InitPetView(){
        fpsBox=new Border{Background=PaintColor("#EBF5FFF7"),CornerRadius=new CornerRadius(8),
            Padding=new Thickness(6,2,6,2),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,
            Child=fpsBadge,IsHitTestVisible=false,Visibility=Visibility.Collapsed};
        Content=new Grid{Children={new Viewbox{Child=pet},fpsBox}};
    }
    void ShowRateBadge(){
        fpsBox.Visibility=showRate?Visibility.Visible:Visibility.Collapsed;
        if(showRate)fpsBadge.Text=rateNow>0?rateNow.ToString("F0")+" FPS":"… FPS";
    }
    string VideoRecord(){return String.Join("\t",new[]{"video",quality.ToString(),ceiling.ToString(),adaptive?"1":"0",sleepSaver?"1":"0",showRate?"1":"0",pet.fineFur?"1":"0",pet.tailPhysics?"1":"0",pet.smoothPose?"1":"0"});}
    void ReadVideo(string[] fields){
        int mode,cap;
        if(fields.Length!=9 || !int.TryParse(fields[1],out mode) || mode<0 || mode>2 || !int.TryParse(fields[2],out cap) || Array.IndexOf(new[]{30,60,90,120},cap)<0)return;
        quality=mode;ceiling=cap;adaptive=fields[3]=="1";sleepSaver=fields[4]=="1";showRate=fields[5]=="1";
        pet.fineFur=fields[6]=="1";pet.tailPhysics=fields[7]=="1";pet.smoothPose=fields[8]=="1";ShowRateBadge();
    }
    void ApplyVideo(){ShowRateBadge();SaveFeatures();PerformancePage();}
    void PerformancePage(){
        var page=Page("画面与性能");
        var modes=new UniformGrid{Columns=3};page.Children.Add(Gap(modes,0,2,0,7));
        string[] labels={"节能","均衡","高流畅"};
        for(int i=0;i<labels.Length;i++){
            int k=i;bool on=k==quality;
            modes.Children.Add(Gap(Btn(labels[k],Label(labels[k],13.5,on?Accent:Muted,on),32,delegate{
                quality=k;ceiling=k==0?30:k==1?60:120;adaptive=sleepSaver=true;ApplyVideo();},on?Peach:Neutral),2,0,2));
        }
        var caps=new UniformGrid{Columns=4};
        foreach(int value in new[]{30,60,90,120}){
            int hz=value;bool on=ceiling==hz;string name=hz+" FPS";
            caps.Children.Add(Gap(Btn(name,Label(hz.ToString(),13,on?"#316E5B":Muted,on),28,delegate{ceiling=hz;ApplyVideo();},on?"#DCEFE5":Neutral),2,0,2));
        }
        var line=new DockPanel();var caption=Gap(Label("帧率上限",13),7,0,12);DockPanel.SetDock(caption,System.Windows.Controls.Dock.Left);line.Children.Add(caption);line.Children.Add(caps);page.Children.Add(line);
        page.Children.Add(Rule());var toggles=new UniformGrid{Columns=2};page.Children.Add(toggles);
        Action<string,bool,Action> option=(title,on,change)=>{
            var mark=new Border{Width=27,Height=16,CornerRadius=new CornerRadius(8),Background=PaintColor(on?"#518D75":"#CCC4BC"),Child=new Border{Width=12,Height=12,CornerRadius=new CornerRadius(6),Margin=new Thickness(2),HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left,Background=Brushes.White}};
            var button=Btn(title,Gap(Sides(Label(title,12.5),mark,29),8,0,8),31,delegate{change();ApplyVideo();});
            System.Windows.Automation.AutomationProperties.SetName(button,title+(on?"，已开启":"，已关闭"));toggles.Children.Add(button);
        };
        option("动态帧率",adaptive,delegate{adaptive=!adaptive;});option("睡眠节能",sleepSaver,delegate{sleepSaver=!sleepSaver;});
        option("高质量毛发",pet.fineFur,delegate{pet.fineFur=!pet.fineFur;});option("尾巴惯性",pet.tailPhysics,delegate{pet.tailPhysics=!pet.tailPhysics;});
        option("平滑过渡",pet.smoothPose,delegate{pet.smoothPose=!pet.smoothPose;});option("显示帧率",showRate,delegate{showRate=!showRate;});
        performanceReadout=Label("",12,"#316E5B",true);RefreshReadout();
        page.Children.Add(Gap(new Border{CornerRadius=new CornerRadius(9),Height=32,Background=PaintColor("#E8F3EC"),Child=performanceReadout},3,6,3,3));
        page.Children.Add(Btn("返回偏好设置",Label("返回偏好设置",12.5,Accent),31,ShowPrefs));
    }
}

