using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed partial class Companion {
    void Press(string title){controls[title].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    void Snapshot(string file){
        var root=popup.Child;var size=new Size(CardWidth+24,CardHeight+24);
        root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
        if(card.Child.DesiredSize.Height>CardHeight-16)throw new Exception("Page overflow: "+file);
        var image=new RenderTargetBitmap((int)size.Width*2,(int)size.Height*2,192,192,PixelFormats.Pbgra32);
        image.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
        using(var stream=File.Create("work/"+file+".png"))png.Save(stream);
    }
    void CheckStyles(){
        if(pet.style!=8)throw new Exception("Default art");
        ShowHome();Press("睡觉");
        if(!brain.Asleep || brain.action!=Act.Nest || world.Active)throw new Exception("Home sleep should use nest");
        ShowHome();Press("更多动作");Press("小窝");Press("猫窝小睡");
        if(!brain.Asleep || brain.action!=Act.Nest)throw new Exception("Nest shortcut mismatch");
        ShowHome();if(!controls.ContainsKey("工作与提醒"))throw new Exception("Home feature entry missing");controls["工作与提醒"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(!controls.ContainsKey("音乐控制"))throw new Exception("Work tools entry did not open page");ShowHome();Snapshot("home");Press("更多动作");Snapshot("moves");Press("玩耍");Snapshot("play");Press("桌面");Snapshot("desktop");Press("小窝");Snapshot("den");Press("返回");Press("日记");Snapshot("diary");Press("返回");
        if(HasClips()){Press("实拍相册");Snapshot("album");Press("返回");}
        Press("偏好设置");Snapshot("prefs");Press("画面与性能");Snapshot("performance");
        Press("高流畅");Press("90 FPS");Press("显示帧率");if(ceiling!=90 || !showRate || quality!=2)throw new Exception("Performance options");
        Press("均衡");Press("显示帧率");Press("返回偏好设置");Press("陪伴偏好");Snapshot("personal");Press("返回设置");if(controls.Count!=20)throw new Exception("Unexpected settings count");
        Press("日系手绘动画");if(pet.style!=7)throw new Exception("Animation style");
        Press("85%");Press("鼠标轻抚");if(zoom!=.85||hover)throw new Exception("Settings click failed");Snapshot("prefs2");
        Press("细腻彩铅绘本");if(pet.style!=8)throw new Exception("Pencil style");
        Press("100%");Press("鼠标轻抚");Press("返回");Press("更多动作");Press("玩耍");Press("原地拍逗猫棒");
        if(brain.action!=Act.Wand||!brain.follow)throw new Exception("Stationary wand");
    }
    void FeatureChecks(){
        WorkToolsPage();if(!controls.ContainsKey("番茄钟 · "+TimerText())||!controls.ContainsKey("本地提醒 · "+reminders.Count)||!controls.ContainsKey("工作记录")||!controls.ContainsKey("音乐控制"))throw new Exception("Feature hub missing actions");
        TimerPage();ToggleTimer();if(timerPhase!=TimerPhase.Focus)throw new Exception("Pomodoro did not start");ToggleTimer();if(timerPhase!=TimerPhase.PausedFocus)throw new Exception("Pomodoro pause failed");ToggleTimer();if(timerPhase!=TimerPhase.Focus)throw new Exception("Pomodoro resume failed");EndTimer();
        WorkRecordPage();RemindersPage();MusicPage();Snapshot("music-empty");MusicChecks();
        if(card.Child.DesiredSize.Height>CardHeight-16)throw new Exception("Feature page overflow");
    }
    void MusicChecks(){
        var before=brain.action;
        Func<System.Threading.Tasks.Task<bool>> ok=()=>System.Threading.Tasks.Task.FromResult(true);
        var qq=new MusicSource{Id="qq",Name="QQ 音乐",State="正在播放",Playing=true,Current=true,Title="午后窗台  ·  示例曲目",Toggle=ok,Previous=ok,Next=ok};
        var other=new MusicSource{Id="other",Name="另一个播放器",State="已暂停",Paused=true};
        var rows=new System.Collections.Generic.List<MusicSource>{other,qq};
        ShowHome();Press("音乐");ApplyMusic(rows);Snapshot("music");
        if(!ShowStrip() || source!=qq || musicPanel.Title.Text!=qq.Title || musicPanel.ToggleText.Text!="暂停")throw new Exception("Playing state");
        MusicPose(listenAt+1);if(pet.listening<.6 || brain.action!=before)throw new Exception("Ear overlay");
        timerPhase=TimerPhase.Focus;MusicPose(listenAt+1);if(pet.listening!=0)throw new Exception("Music in focus");timerPhase=TimerPhase.Off;
        var frame=StripFrame();frame.Width=StripWidth;frame.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty,new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"));
        PaintMusic(stripView,true);StripSnapshot(frame,"music-strip");
        CheckFollow(frame);SetTransport(stripView,true);StripSnapshot(frame,"music-expanded");
        if(stripView.Root.DesiredSize.Height>StripHeight+.01)throw new Exception("Transport overflows cushion");
        Press("切换播放器");if(source!=other || musicPanel.Actions[1].IsEnabled)throw new Exception("Player capability");
        Press("控制方式");if(!musicPanel.Actions[1].IsEnabled)throw new Exception("Media key override");Press("控制方式");
        Press("切换播放器");Press("切换播放器");if(chosenPlayer!=null || source!=qq)throw new Exception("System selection");
        Press("桌面状态条");if(ShowStrip())throw new Exception("Strip still visible");Press("桌面状态条");
        Press("歌曲信息");if(musicPanel.Title.Text!="正在播放" || qq.Title!="")throw new Exception("Title privacy");Press("歌曲信息");
        Press("控制按钮");if(musicPanel.Transport.Visibility!=Visibility.Collapsed)throw new Exception("Buttons still shown");Press("控制按钮");
        var paused=new MusicSource{Id="qq",Name="QQ 音乐",Current=true,Paused=true,State="已暂停",Toggle=ok};
        ApplyMusic(new System.Collections.Generic.List<MusicSource>{paused});MusicPose(clock.Elapsed.TotalSeconds);
        if(pet.listening!=0 || ShowStrip() || musicPanel.ToggleText.Text!="播放")throw new Exception("Paused state");

        ApplyMusic(new System.Collections.Generic.List<MusicSource>{new MusicSource{Id="fallback",Name="QQ 音乐",State="播放状态未知",Fallback=true}});
        Snapshot("music-fallback");if(ShowStrip() || !musicPanel.Actions[0].IsEnabled || source.Playing)throw new Exception("Fallback");
        ApplyMusic(new System.Collections.Generic.List<MusicSource>{new MusicSource{Id="qq",Name="QQ 音乐",State="已连接",ConnectedQQ=true,Title="午后窗台 · 示例曲目",Toggle=ok,Next=ok,Previous=ok}});
        if(ShowStrip() || !musicPanel.Actions[1].IsEnabled || musicPanel.ToggleText.Text!="播放 / 暂停" || source.Playing)throw new Exception("Connected QQ state");
        Snapshot("music-connected");
        ApplyMusic(new System.Collections.Generic.List<MusicSource>());if(ShowStrip())throw new Exception("Player closed");
        stripView=null;
    }
    void CheckFollow(Border frame){
        double lift;var area=new Rect(-1440,30,1440,860);
        foreach(double scale in new[]{.65,.85,1,1.25,1.5,2})foreach(double ax in new[]{0,.5,1})foreach(double ay in new[]{0,.5,1}){
            var cat=new Rect(area.Left+(area.Width-320*scale)*ax,area.Top+(area.Height-288*scale)*ay,320*scale,288*scale);
            var bar=StripPosition(area,cat,false,out lift);
            double foot=cat.Top-lift+267*scale;
            if(!area.Contains(bar) || cat.Top-lift<area.Top || foot<bar.Top || foot>bar.Top+bar.Height*.30 ||
                Math.Abs(cat.Left+cat.Width/2-bar.Left-bar.Width/2)>24)throw new Exception("Cushion placement "+cat);
            bar=StripPosition(area,cat,true,out lift);
            if(!area.Contains(bar) || bar.IntersectsWith(cat) || lift!=0)throw new Exception("Furniture clearance "+cat);
        }
        var middle=new Rect(-880,300,320,288);
        if(StripPosition(area,middle,true,out lift,-1).Right>=middle.Left || StripPosition(area,middle,true,out lift,1).Left<=middle.Right)throw new Exception("Unstable side placement");
        foreach(bool asleep in new[]{false,true}){
            var visual=new DrawingVisual();var demo=new Motion();demo.Start(asleep?Act.Nest:Act.Watch,90);
            for(int i=0;i<(asleep?68:1);i++)demo.Tick(.04,new Point(140,100));
            if(asleep && demo.pet.nest<.95)throw new Exception("Bed not drawn");
            var bounds=new Rect(12,asleep?8:48,320,288);var view=new Rect(0,0,344,asleep?302:341);
            var seat=StripPosition(view,bounds,false,out lift);
            using(var dc=visual.RenderOpen()){
                if(!asleep)dc.DrawRectangle(new VisualBrush(frame),null,seat);
                dc.PushTransform(new TranslateTransform(bounds.X,bounds.Y-(asleep?0:lift)));demo.pet.Paint(dc);dc.Pop();
            }
            var img=new RenderTargetBitmap(688,(int)view.Height*2,192,192,PixelFormats.Pbgra32);img.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));using(var f=File.Create(asleep?"work/nest-sleep.png":"work/music-follow.png"))png.Save(f);
        }
    }
    static void StripSnapshot(Border frame,string file){
        frame.Measure(new Size(StripWidth,double.PositiveInfinity));frame.Arrange(new Rect(frame.DesiredSize));frame.UpdateLayout();
        var img=new RenderTargetBitmap((int)StripWidth*2,(int)Math.Ceiling(frame.ActualHeight*2),192,192,PixelFormats.Pbgra32);
        img.Render(frame);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));
        using(var f=File.Create("work/"+file+".png"))png.Save(f);
    }
    bool musicSmoke;
    void MusicSmoke(){
        testing=musicSmoke=true;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
        timer.Tick+=delegate{
            timer.Stop();
            try{
                MusicPage();
                bool shown=strip!=null && strip.IsVisible;
                bool bound=source!=null && musicPanel.Title.Text==source.Caption(true) && (!shown || stripView.Title.Text==musicPanel.Title.Text);
                File.WriteAllText("work/music_live.txt",source==null?"No player":String.Format("QQ={0} state={1} metadata={2} stripVisible={3} panelMatches={4} fallback={5}",source.Name=="QQ 音乐",source.State,source.Title.Length>0,shown,bound,source.Fallback));
                Application.Current.Shutdown(bound && shown==(ShowStrip() && CanSit() && clock.Elapsed.TotalSeconds>=sitAfter)?0:2);
            }catch(Exception e){File.WriteAllText("work/music_live.txt",e.GetType().Name);Application.Current.Shutdown(1);}
        };timer.Start();
    }
    void PanelSmoke(){
        testing=true;var timer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(370)};int step=0;
        timer.Tick+=delegate{
            try{
                switch(++step){
                    case 1:
                        ApplyMusic(new System.Collections.Generic.List<MusicSource>{new MusicSource{Id="demo",Name="QQ 音乐",Title="桌面状态条测试",Playing=true,State="正在播放"}});
                        if(strip==null || !strip.IsVisible)throw new Exception("Strip not shown");break;
                    case 2:
                        if(strip.ActualHeight<48 || strip.ActualWidth<StripWidth-1)throw new Exception("Floating window layout");
                        var area=Area();
                        if(Math.Abs(strip.Left+StripWidth/2-Left-Width/2)>2 || Math.Abs(strip.Top-Top-248)>2 || strip.Top+strip.Height>area.Bottom+1)throw new Exception("Seat not under pet");
                        double sx=strip.Left,sy=strip.Top;
                        brain.Start(Act.Walk,3);Left-=12;UpdateStrip();
                        if(strip.IsVisible || strip.Left!=sx || strip.Top!=sy || seatLift!=0)throw new Exception("Seat moved with walk");
                        foreach(Act a in new[]{Act.Run,Act.Lift,Act.Wand,Act.Nest,Act.Box,Act.Knead,Act.Scratch,Act.Ambush}){
                            brain.Start(a,6);sitAfter=0;UpdateStrip();if(strip.IsVisible)throw new Exception("Seat during "+a);
                        }
                        Home();brain.Start(Act.Watch,3);UpdateStrip();if(strip.IsVisible)throw new Exception("Seat cooldown");
                        sitAfter=0;UpdateStrip();double seatTop=Top;UpdateStrip();
                        if(Top!=seatTop || !strip.IsVisible)throw new Exception("Cumulative seat lift");
                        foreach(double scale in new[]{.65,.85,1.25,1.5,1.0}){
                            Zoom(scale);UpdateStrip();
                            if(strip.Top+strip.Height>area.Bottom+1 || Math.Abs(Top+267*scale-strip.Top-19*strip.Width/StripWidth)>2)throw new Exception("Seat zoom: "+scale+" cat="+Top+" seat="+strip.Top+" width="+strip.Width+" height="+strip.Height+" area="+area+" lift="+seatLift+" visible="+strip.IsVisible+" pose="+brain.action);
                        }
                        stripView.Open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if(!popup.IsOpen || musicPanel==null)throw new Exception("Open from strip");
                        ApplyMusic(new System.Collections.Generic.List<MusicSource>());
                        if(strip.IsVisible || Math.Abs(Top+Height-area.Bottom)>1)throw new Exception("Seat not removed");OpenPanel();break;
                    case 3:if(!popup.IsOpen || !card.IsVisible)throw new Exception("Panel hidden");
                        Press("工作与提醒");if(!popup.IsOpen || !controls.ContainsKey("音乐控制"))throw new Exception("Work page closed");
                        Press("返回");Press("音乐");if(!popup.IsOpen||musicPanel==null)throw new Exception("Music page closed");
                        Press("返回");Press("偏好设置");break;
                    case 4:Press("日系手绘动画");Press("85%");break;
                    case 5:if(!popup.IsOpen || pet.style!=7 || zoom!=.85)throw new Exception("Settings failed: popup="+popup.IsOpen+", style="+pet.style+", zoom="+zoom);Press("返回");break;
                    case 6:Press("更多动作");Press("玩耍");break;
                    case 7:Press("追逗猫棒");break;
                    case 8:if(popup.IsOpen||!world.Feather)throw new Exception("Wand scene failed");var sceneBeforeMenu=world.scene;OpenPanel();if(!popup.IsOpen||!world.Active||world.scene!=sceneBeforeMenu)throw new Exception("Opening panel interrupted active scene");break;
                    case 9:if(!world.Active||!popup.IsOpen)throw new Exception("Panel open stopped the existing scene");Press("抓老鼠");if(!world.Active||world.scene!=Scene.Notice)throw new Exception("Explicit hunt command did not replace scene");break;
                    case 10:if(!world.Active || popup.IsOpen)throw new Exception("Hunt failed");var huntScene=world.scene;OpenPanel();if(!popup.IsOpen||!world.Active||world.scene!=huntScene)throw new Exception("Opening panel interrupted hunt");break;
                    case 11:Press("挠下巴");break;
                    case 12:if(popup.IsOpen||brain.action!=Act.Rub)throw new Exception("Rub failed");OpenPanel();Press("生活");Press("摆放家具");Press("＋  猫窝");break;
                    case 13:if(rooms[0]==null || !rooms[0].IsVisible)throw new Exception("bed missing");Press("让十六去玩");if(!world.Active)throw new Exception("Furniture shortcut");OpenPanel();Press("睡觉");if(docking!=0 || world.arrival!=Act.Nest)throw new Exception("Not using placed bed");break;
                    case 14:if(!world.Active && brain.action!=Act.Nest)throw new Exception("bed route missing");OpenPanel();Press("生活");Press("摆放家具");Press("隐藏家具");break;
                    case 15:if(rooms[0].IsVisible)throw new Exception("bed hiding");OpenPanel();Press("睡觉");if(brain.action!=Act.Nest || world.Active)throw new Exception("Hidden bed fallback");OpenPanel();Press("改名");break;
                    case 16:
                        if(nameWindow==null || !nameWindow.IsVisible)throw new Exception("Missing rename editor");
                        var form=(StackPanel)nameWindow.Content;var buttons=(System.Windows.Controls.Primitives.UniformGrid)form.Children[3];
                        ((TextBox)form.Children[1]).Text="小汤圆";
                        ((Button)buttons.Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if(nameWindow!=null || petName!="小汤圆" || !tray.Text.StartsWith(petName) || !strip.Title.StartsWith(petName) || !popup.IsOpen)throw new Exception("Rename not applied");
                        popup.IsOpen=false;timer.Stop();Close();break;
                }
            }catch(Exception e){timer.Stop();File.WriteAllText("work/smoke_error.log",e.ToString());Application.Current.Shutdown(1);}
        };timer.Start();
    }
}
