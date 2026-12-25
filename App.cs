using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.IO;
using System.Diagnostics;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

sealed class MemoryClip : Window {
    public static readonly string[] Titles={"伸个懒腰 ①","伸个懒腰 ②","洗脸 ①","洗脸 ②","开饭 ①","开饭 ②","纸箱里的猫咪","最喜欢挠下巴","抱住逗猫棒","守株待鼠","蹭蹭手指 ①","蹭蹭手指 ②"};
    public static string PathFor(int id){string root=AppDomain.CurrentDomain.BaseDirectory;string file="media/"+id.ToString("00")+".seq";string path=Path.Combine(root,file);if(File.Exists(path))return path;string parent=Path.Combine(root,"..",file);if(File.Exists(parent))return parent;string old=Path.Combine(root,"..","..",file);return File.Exists(old)?old:Path.Combine(root,"..","..","..",file);}
    readonly Image screen=new Image();readonly Stopwatch clock=new Stopwatch();readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Input);
    BinaryReader input;long[] offsets;double fps;int showing=-1;
    readonly int clipId;
    public void SetPetName(string name){Title=name+"的相册  ·  "+Titles[clipId]+"     静音回放";}
    public MemoryClip(int id,string name="十六"){
        clipId=id;SetPetName(name);Background=Brushes.Black;Topmost=true;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;Content=screen;
        try{
            input=new BinaryReader(File.OpenRead(PathFor(id)));fps=input.ReadDouble();int n=input.ReadInt32();if(!(fps>=1 && fps<=120 && n>0 && n<10000))throw new InvalidDataException();
            offsets=new long[n];for(int j=0;j<n;j++){offsets[j]=input.BaseStream.Position;int size=input.ReadInt32();if(size<1||size>2000000)throw new InvalidDataException();input.BaseStream.Seek(size,SeekOrigin.Current);}
            Frame(0);Width=screen.Source.Width*.86+16;Height=screen.Source.Height*.86+39;
        }catch{if(input!=null)input.Close();throw;}
        timer.Interval=TimeSpan.FromMilliseconds(16);timer.Tick+=delegate{try{Frame((int)(clock.Elapsed.TotalSeconds*fps%offsets.Length));}catch{Close();}};
        Loaded+=delegate{clock.Start();timer.Start();};Closed+=delegate{timer.Stop();input.Close();};KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};
    }
    public void Frame(int n){if(n==showing)return;input.BaseStream.Position=offsets[n];byte[] data=input.ReadBytes(input.ReadInt32());using(var ms=new MemoryStream(data)){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=ms;b.EndInit();b.Freeze();screen.Source=b;}showing=n;}
}

sealed partial class Companion:Window {
    readonly Motion brain=new Motion();Sixteen pet{get{return brain.pet;}}
    readonly Random rnd=new Random();readonly DispatcherTimer loop=new DispatcherTimer(),featureLoop=new DispatcherTimer(DispatcherPriority.Input);readonly Stopwatch clock=Stopwatch.StartNew();
    bool roam=true,hover=true,auto=true;
    Forms.NotifyIcon tray;Drawing.Icon icon;MemoryClip movie;
    double last,zoom=1,homeX,pressX,pressY,blockRub,way;
    Point? pressed;bool dragging,rubbing;Act prior=Act.Watch;
    public Companion(){
        Title=petName+" · 桌面小窝";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=true;ShowActivated=false;
        Width=320;Height=288;InitPetView();pet.Cursor=Cursors.Hand;Home();
        InitWorld();InitPanel();InitRoom();InitMusic();InitExtras();InitRhythm();
        MouseLeftButtonDown+=Down;MouseLeftButtonUp+=delegate{EndDeskDrag(true);Finish();};LostMouseCapture+=delegate{EndDeskDrag(false);Finish();};
        MouseWheel+=(s,e)=>{if(deskMode && !popup.IsOpen){ResizeDesk(e.Delta>0?5:-5);e.Handled=true;}};
        loop.Interval=TimeSpan.FromMilliseconds(460);loop.Tick+=delegate{if(IsVisible && !Quiet(clock.Elapsed.TotalSeconds))ResumeFrames();};featureLoop.Interval=TimeSpan.FromSeconds(1);featureLoop.Tick+=delegate{FeatureTick(1);};
        Loaded+=delegate{InitTray();Clamp();brain.Start(Act.Watch,2.8);if(preferDesk)SwitchAvatar(true);ResumeFrames();featureLoop.Start();};
        IsVisibleChanged+=delegate{if(IsVisible)ResumeFrames();else{SetRendering(false);loop.Stop();StopWorld();}};
        Closed+=delegate{SetRendering(false);loop.Stop();featureLoop.Stop();if(movie!=null)movie.Close();if(tray!=null){tray.Visible=false;tray.Dispose();icon.Dispose();}};
    }
    void Replay(int n){if(movie!=null)movie.Close();try{movie=new MemoryClip(n,petName);movie.Closed+=delegate{movie=null;};movie.Show();}catch{MessageBox.Show("这段实拍缓存无法读取。桌宠仍可正常使用。",petName);}}
    void InitTray(){if(tray!=null)return;icon=Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);tray=new Forms.NotifyIcon{Icon=icon,Text=petName+"　·　双击找回，右键退出",Visible=true};
        tray.DoubleClick+=delegate{PrepareCommand();Show();Home();brain.Start(Act.Watch,3);};var menu=new Forms.ContextMenuStrip();recallItem=menu.Items.Add("叫"+petName+"回来",null,delegate{PrepareCommand();Show();Home();});menu.Items.Add("切换猫咪 / 猫娘同桌",null,delegate{Show();SwitchAvatar(!deskMode);});menu.Items.Add("免打扰（双击恢复）",null,delegate{QuietDesk();});menu.Items.Add("隐藏",null,delegate{Hide();});exitItem=menu.Items.Add("退出"+petName,null,delegate{Close();});tray.ContextMenuStrip=menu;}
    void Home(){StowSeat();var r=SystemParameters.WorkArea;Left=r.Right-Width-20;Top=r.Bottom-Height;Clamp();homeX=Left;}
    Rect cachedArea=Rect.Empty;double areaUntil;
    Rect Area(){
        double now=clock.Elapsed.TotalSeconds;
        if(now<areaUntil && cachedArea.Contains(Left+Width*.5,Top+Height*.5))return cachedArea;
        areaUntil=now+.20;return cachedArea=ReadArea();
    }
    Rect ReadArea(){if(!IsVisible)return SystemParameters.WorkArea;var src=PresentationSource.FromVisual(this);if(src==null)return SystemParameters.WorkArea;var mat=src.CompositionTarget.TransformFromDevice;var a=Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle).WorkingArea;return new Rect(mat.Transform(new Point(a.Left,a.Top)),mat.Transform(new Point(a.Right,a.Bottom)));}
    void PositionAt(double x,double y){if(Math.Abs(Left-x)>.001)Left=x;if(Math.Abs(Top-y)>.001)Top=y;}
    void Clamp(){var r=Area();PositionAt(Math.Max(r.Left,Math.Min(Left,r.Right-Width)),Math.Max(r.Top,Math.Min(Top,r.Bottom-Height)));}
    void Zoom(double z){
        positioning=true;
        try{StowSeat();double center=Left+Width/2,floor=Top+Height;zoom=z;Width=320*z;Height=288*z;Left=center-Width/2;Top=floor-Height;Clamp();homeX=Left;}
        finally{positioning=false;}
    }
    void Wand(){if(!Go(Scene.Feather,true))brain.Start(Act.Wand,10,true);}
    void Stroll(){
        StowSeat();
        var r=Area();way=Left+Width*.5<r.Left+r.Width*.5?1:-1;pet.side=way;
        homeX=Left;brain.Start(Act.Walk,4.8,true);
    }
    void Down(object sender,MouseButtonEventArgs e){
        if(popup.IsOpen)return;
        if(deskMode){DeskDown(e);return;}
        StopSnack();Interrupt();bool invited=world.Social;
        StopWorld();Clamp();settleByHand=invited;
        if(e.ClickCount==2){settleByHand=false;Finish();LeaveMusic();Wand();return;}
        Point q=e.GetPosition(pet);rubbing=brain.AtChin(q);pressed=PointToScreen(e.GetPosition(this));pressX=Left;pressY=Top;CaptureMouse();
        brain.TouchAt(pet.Part(q),q);
    }
    void Finish(){if(!pressed.HasValue)return;pressed=null;if(dragging){dragging=false;Clamp();homeX=Left;settleByHand=false;brain.ReleaseLift();AfterLift();blockRub=clock.Elapsed.TotalSeconds+.8;}rubbing=false;ReleaseMouseCapture();}
    void Next(Point q){
        if(OnSeat){QuietPose();return;}
        if(timerPhase==TimerPhase.Focus && story.Count==0){QuietPose();return;}
        if(ContinueDay())return;
        if(settleByHand){settleByHand=false;brain.Start(Act.Loaf,5);return;}
        if(brain.AskAgain())return;
        if(brain.action==Act.Drowsy && brain.wake>0){brain.Start(Act.Stretch,2.34);return;}
        if(prior==Act.Watch && auto && brain.action==Act.Watch){prior=Act.Squint;brain.Start(Act.Squint,2.6);return;}
        if(!auto){brain.Start(Act.Watch,3);return;}
        if(brain.Asleep){brain.Start(Act.Drowsy,1.22);return;}
        if(PlanDay())return;
        if(OwnPlan())return;
        if(brain.energy<.22 && brain.wake<=0){
            if(brain.action==Act.Loaf)brain.Start(Act.Nap,19);else brain.Start(Act.Loaf,3.8);return;
        }
        if(brain.action==Act.Wand){brain.Start(brain.follow?Act.Watch:Act.Roll,brain.follow?2:4.6);return;}
        
        if(brain.action!=Act.Watch){brain.Start(Act.Watch,1.8+rnd.NextDouble()*3);return;}
        if(Routine())return;
        Act[] pool={Act.Listen,Act.Alert,Act.Drowsy,Act.Squint,Act.Wash,Act.Stretch,Act.Nap,Act.Nap,Act.Wand,Act.Catch,Act.Walk,Act.Walk,Act.Curl,Act.Loaf,Act.Eat,Act.Box,Act.Yawn,Act.Roll,Act.Ambush,Act.Ambush};Act a;
        do{a=pool[rnd.Next(pool.Length)];}while(a==prior || (a==Act.Walk && !roam));prior=a;
        if(a==Act.Walk){var r=Area();double dir=q.X<130?-1:1;if(Left<r.Left+25||Left<homeX-210)dir=1;else if(Left+Width>r.Right-25||Left>homeX+210)dir=-1;pet.side=dir;way=dir;}
        brain.Start(a,a==Act.Nap||a==Act.Curl?rnd.Next(14,36):a==Act.Ambush?6.4:a==Act.Catch?6:a==Act.Wand?6:a==Act.Walk?2.8:a==Act.Stretch||a==Act.Yawn?2.2:rnd.Next(3,6));
    }
    void Tick(){
        double now=clock.Elapsed.TotalSeconds,dt=Math.Min(.125,now-last);last=now;if(!IsVisible || Quiet(now) || dt<=0)return;
        if(deskMode){DeskTick(now,dt);return;}
        var p=Forms.Cursor.Position;Point abs=new Point(p.X,p.Y);Point q=pet.PointFromScreen(abs);
        if(pressed.HasValue){
            Vector delta=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(abs-pressed.Value);
            if(!dragging && delta.Length>(rubbing?70:brain.Touching?42:12)*zoom){dragging=true;LeaveMusic();brain.Start(Act.Lift,99999);}
            if(dragging){PositionAt(pressX+delta.X,pressY+delta.Y);}else brain.duration=Math.Max(brain.duration,brain.age+.55);
        }
        bool social=world.Social;
        if(!snacking)brain.Sense(dt,q,pressed.HasValue && !dragging,hover && now>blockRub && !pressed.HasValue && (!world.Active || social));
        if(social && (brain.Touching || brain.action==Act.Arch))settleByHand=true;
        slowTick+=dt;
        if(slowTick>=.10){DailyTick(slowTick,now,q);slowTick=0;}
        LifeTick(dt,q);
        if(snacking)SnackTick(dt,new Point(Left+q.X*zoom,Top+q.Y*zoom));
        AlarmMotion(now);
        if(brain.action==Act.Wand && brain.energy<.15 && brain.age>3)brain.duration=0;
        if(!snacking && !pressed.HasValue && !world.Active && brain.age>brain.duration){
            Next(q);
        }
        MusicPose(now);brain.Tick(dt,q);RememberLife(dt);if(!snacking && !world.Active && brain.action==Act.Walk && (roam || brain.follow)){
            double dir=pet.facing;

            if(!brain.follow && IsMouseOver)brain.Start(Act.Watch,2);
            else {double start=Left;Left+=dir*dt*64*zoom*pet.walk;Clamp();if(!brain.follow && Math.Abs(Left-start)<.01 && pet.walk>.5)brain.Start(Act.Watch,2);}
        }
        SeatTick(now);pet.InvalidateVisual();
    }
    void DesktopSmoke(){
        testing=true;
        var r=SystemParameters.WorkArea;
        var sample=new Window{Title="Shiliu layout test",Width=Math.Min(r.Width-20,480),Height=156,Left=r.Left+12,Top=r.Top+Math.Min(303,r.Height-185),ShowActivated=false,ShowInTaskbar=false,Topmost=true,Background=Brushes.AliceBlue};
        var timer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(430)};int phase=0;
        timer.Tick+=delegate{
            try{
                phase++;
                if(phase==1){Zoom(.65);sample.Show();}
                if(phase==2){
                    var handle=new System.Windows.Interop.WindowInteropHelper(sample).Handle;
                    var own=new System.Windows.Interop.WindowInteropHelper(this).Handle;
                    var act=Scene.Hide;
                    stage=Desktop.Pick(own,Device,Area(),zoom,act,sample.Left+sample.Width/2,handle);
                    if(stage==null || stage.handle!=handle)throw new Exception("test edge unavailable: "+act);
                    originalLeft=Left;originalTop=Top;
                    world.window=stage.edge;world.Begin(act,Left/zoom,Top/zoom,EdgePlan.Units(Area(),zoom),new Point(),false);
                    sample.Left+=24;
                }
                if(phase==4){
                    OpenPanel();Press("更多动作");Press("桌面");Press("悬挂窗沿");
                    if(stage==null || stage.Stand || world.scene!=Scene.Hang)throw new Exception("menu did not locate an exposed edge");
                    bool testTarget=stage.handle==new System.Windows.Interop.WindowInteropHelper(sample).Handle;
                    File.WriteAllText("work/selection.log",testTarget?"menu chose fixture":"menu chose another visible application");
                    if(!testTarget){
                        StopWorld(true);var own=new System.Windows.Interop.WindowInteropHelper(this).Handle;
                        stage=Desktop.Pick(own,Device,Area(),zoom,Scene.Hang,0,new System.Windows.Interop.WindowInteropHelper(sample).Handle);
                        if(stage==null)throw new Exception("fixture not available");
                        world.window=stage.edge;world.Begin(Scene.Hang,Left/zoom,Top/zoom,EdgePlan.Units(Area(),zoom),new Point(),false);
                    }
                    sample.Close();
                }
                if(phase==3 || phase==5){
                    var old=world.window;nextTrack=0;TrackStage(clock.Elapsed.TotalSeconds);
                    if(phase==3 && (!world.Active || world.window.Left<old.Left+10))throw new Exception("lost moving window");
                    if(phase==5 && world.scene!=Scene.EdgeBack)throw new Exception("closed window: no return jump");
                    StopWorld();
                }
                if(phase==6)Go(Scene.Notice,false);
                if(phase==8 && (mouse==null || !mouse.IsVisible))throw new Exception("missing mouse");
                if(phase==11){StopWorld();if(mouse.IsVisible)throw new Exception("mouse still visible");Go(Scene.Peek,false);}
                if(phase==12){Go(Scene.Feather,true);}
                if(phase==13){if(!world.Feather || (world.ExternalFeather && !mouse.IsVisible))throw new Exception("missing feather");StopWorld();if(mouse.IsVisible || pet.inlineFeather)throw new Exception("feather not released");}
                if(phase==14)Go(Scene.Yarn,true);
                if(phase==15){if(!world.Feather || pet.lure!=Lure.Yarn || !mouse.IsVisible)throw new Exception("missing yarn");Go(Scene.Laser,true);}
                if(phase==16){if(!world.Feather || pet.lure!=Lure.Laser)throw new Exception("missing laser");StopWorld();OpenPanel();Press("更多动作");Press("桌面");Press("爬猫爬架");}
                if(phase==20){if(stage==null || !stage.Stand || !rack.IsVisible || !world.Acrobat)throw new Exception("rack not active");StopWorld(true);
                    if(rack.IsVisible || stage!=null || Width!=320*zoom)throw new Exception("rack cleanup");timer.Stop();Close();}
            }catch(Exception e){timer.Stop();File.WriteAllText("work/desktop_error.log",e.ToString());sample.Close();Application.Current.Shutdown(1);}
        };timer.Start();
    }
    [STAThread]public static int Main(string[] args){
        if(args.Length>0 && args[0]=="--desk-check"){
            Directory.CreateDirectory("work");
            try{var test=new Companion();test.CheckDesk(args.Length>1 && args[1]=="preview");test.Close();return 0;}
            catch(Exception e){File.WriteAllText("work/desk_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--film"){Test.Film();return 0;}
        if(args.Length>0 && args[0]=="--stories"){
            try{Test.Stories();return 0;}catch(Exception e){File.WriteAllText("work/stories_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--new"){
            try{Test.NewVersion();return 0;}catch(Exception e){File.WriteAllText("work/new_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--coat"){
            try{Test.CoatStudy();return 0;}catch(Exception e){File.WriteAllText("work/coat_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--edges"){
            try{Test.Edges();return 0;}catch(Exception e){File.WriteAllText("work/edge_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--forms"){
            try{Test.FormsSuite(args.Length>1);return 0;}catch(Exception e){File.WriteAllText("work/form_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--home"){
            try{Test.HomeSuite();TestMemory();return 0;}catch(Exception e){File.WriteAllText("work/home_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--panel"){
            try{var test=new Companion();test.CheckStyles();test.FeatureChecks();test.ExtraChecks();SmoothChecks();test.Close();TestMemory();return 0;}
            catch(Exception e){File.WriteAllText("work/panel_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--feather"){
            try{Test.Feather();return 0;}catch(Exception e){File.WriteAllText("work/feather_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--paws"){
            try{Test.Paws();return 0;}catch(Exception e){File.WriteAllText("work/paws_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--life"){
            try{Test.Life();return 0;}catch(Exception e){File.WriteAllText("work/life_error.log",e.ToString());return 1;}
        }
        if(args.Length>0 && args[0]=="--touch"){
            try{Test.Interaction();return 0;}catch(Exception e){File.WriteAllText("work/failure.log",e.ToString());return 1;}
        }
        if(args.Length>0 && (args[0]=="--check"||args[0]=="--render")){
            try{var test=new Companion();test.CheckStyles();test.Zoom(1.5);test.Zoom(.65);test.Close();Test.Render(args[0]=="--render");
                for(int j=0;j<12;j++)if(File.Exists(MemoryClip.PathFor(j))){var v=new MemoryClip(j);v.Frame(1);v.Close();}return 0;
            }catch(Exception e){File.WriteAllText("work/failure.log",e.ToString());return 1;}
        }
        return Launch(args,args.Length==0 || args.Length==1 && args[0]=="--desk");
    }
    static int RunCompanion(Application app,Companion win,string[] args){
        if(args.Length==1 && args[0]=="--desk-smoke")win.DeskSmoke();
        if(args.Length==1 && args[0]=="--extras")win.ExtrasSmoke();
        if(args.Length==1 && args[0]=="--pace")win.PaceTest();
        if(args.Length==1 && args[0]=="--music-smoke")win.MusicSmoke();
        if(args.Length==1 && args[0]=="--desktop-test")win.DesktopSmoke();
        if(args.Length==1 && args[0]=="--smoke"){
            win.PanelSmoke();
        }
        return app.Run(win);
    }
}

