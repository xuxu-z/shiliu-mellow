using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Automation;
using Forms=System.Windows.Forms;

// Only window bounds, screen bounds and icon rectangles are used. No input injection.
static partial class Desktop {
    [StructLayout(LayoutKind.Sequential)] struct Box {public int l,t,r,b;}
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box rect);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flag);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder b,int n);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out Box rect,int size);
    static bool App(IntPtr h){
        if(h==IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h) || h==GetShellWindow())return false;
        var s=new System.Text.StringBuilder(128);GetClassName(h,s,128);
        switch(s.ToString()){case "WorkerW":case "Progman":case "Shell_TrayWnd":case "Shell_SecondaryTrayWnd":case "#32768":return false;}return true;
    }
    static Rect Frame(IntPtr h){
        Box b;if(!GetWindowRect(h,out b))return Rect.Empty;
        Box v;try{if(DwmGetWindowAttribute(h,9,out v,16)==0)b=v;}catch(DllNotFoundException){}
        return b.r>b.l && b.b>b.t?new Rect(b.l,b.t,b.r-b.l,b.b-b.t):Rect.Empty;
    }
    [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
    public static bool Full(IntPtr own){
        var h=GetForegroundWindow();if(h==own || !App(h) || IsZoomed(h))return false;
        var r=Frame(h);var a=Forms.Screen.FromHandle(h).Bounds;
        return !r.IsEmpty && r.Left<=a.Left+1 && r.Top<=a.Top+1 && r.Right>=a.Right-1 && r.Bottom>=a.Bottom-1;
    }
    static Rect Logical(Rect r,Matrix mat){return new Rect(mat.Transform(r.TopLeft),mat.Transform(r.BottomRight));}
    public static Point? Icon(Matrix mat,Rect area,double scale){
        var shell=GetShellWindow();IntPtr view=FindWindowEx(shell,IntPtr.Zero,"SHELLDLL_DefView",null);
        IntPtr worker=IntPtr.Zero;
        for(int i=0;i<40 && view==IntPtr.Zero;i++){
            worker=FindWindowEx(IntPtr.Zero,worker,"WorkerW",null);if(worker==IntPtr.Zero)break;
            view=FindWindowEx(worker,IntPtr.Zero,"SHELLDLL_DefView",null);
        }
        if(view==IntPtr.Zero)return null;
        IntPtr list=FindWindowEx(view,IntPtr.Zero,"SysListView32",null);
        if(list==IntPtr.Zero || !IsWindowVisible(list))return null;
        try{
            var parent=AutomationElement.FromHandle(list);
            var items=parent.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem));
            for(int i=0;i<Math.Min(120,items.Count);i++){
                Rect b=items[i].Current.BoundingRectangle;if(b.IsEmpty)continue;
                var pt=new System.Drawing.Point((int)(b.Left+b.Width/2),(int)(b.Top+b.Height*.34));
                if(WindowFromPoint(pt)!=list)continue;
                Point q=mat.Transform(new Point(pt.X,pt.Y));if(!area.Contains(q))continue;
                if(q.Y-area.Top<122*scale || area.Bottom-q.Y<57*scale || q.X-area.Left<26*scale || area.Right-q.X<77*scale)continue;
                return new Point(q.X/scale,q.Y/scale);
            }
        }catch(Exception){return null;}return null;
    }
}

// The prey is its own small, nonactivating, click-through window.
sealed class MouseSprite:Window {
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int n,int v);
    readonly Image prey;
    readonly Image lure=new Image{Stretch=Stretch.Fill};
    public MouseSprite(){
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ShowActivated=false;ShowInTaskbar=false;
        IsHitTestVisible=false;ResizeMode=ResizeMode.NoResize;Focusable=false;
        SourceInitialized+=delegate{var h=new WindowInteropHelper(this).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x08000020);};
        var image=new DrawingImage();var g=new DrawingGroup();using(var dc=g.Open())DrawMouse(dc,1);image.Drawing=g;image.Freeze();
        prey=new Image{Source=image,Stretch=Stretch.Fill};Content=prey;
    }
    public static void DrawMouse(DrawingContext dc,double direction){
        var outline=new Pen(Brushes.SaddleBrown,1.3);
        dc.PushTransform(new ScaleTransform(direction,1));
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(-38,-22,76,40));
        dc.DrawGeometry(null,new Pen(Brushes.LightCoral,2),Geometry.Parse("M-12 1 C-25 10 -26 -10 -36 -3"));
        dc.DrawGeometry(new LinearGradientBrush(Color.FromRgb(193,165,146),Color.FromRgb(125,96,88),90),outline,Geometry.Parse("M-14 4 C-19 -7 -7 -15 5 -10 Q11 -7 17 1 Q13 9 -8 7Z"));
        dc.DrawEllipse(Brushes.LightPink,outline,new Point(2,-10),5.7,5.7);dc.DrawEllipse(Brushes.Black,null,new Point(10,-4),1.9,2);
        dc.DrawEllipse(Brushes.Salmon,null,new Point(17,1),2.2,2.2);dc.Pop();
    }
    public void Place(World w,double z){
        if(w.ExternalFeather || w.LureVisible){
            var group=new DrawingGroup();using(var dc=group.Open()){
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(-48,-92,96,120));
                w.Cat.DrawFeather(dc,new Point(),w.heading,w.Cat.featherTime);
            }
            var sprite=new DrawingImage(group);sprite.Freeze();lure.Source=sprite;
            if(Content!=lure)Content=lure;
            Width=96*z;Height=120*z;Left=(w.plume.X-48)*z;Top=(w.plume.Y-92)*z;Opacity=1;
            if(!IsVisible)Show();return;
        }
        if(Content!=prey)Content=prey;
        Width=76*z;Height=40*z;Left=(w.preyX-38)*z;Top=(w.preyY-22)*z;
        Opacity=w.opacity;var im=(Image)Content;im.RenderTransformOrigin=new Point(.5,.5);
        var scale=im.RenderTransform as ScaleTransform;if(scale==null || scale.ScaleX!=w.mouseDir)im.RenderTransform=new ScaleTransform(w.mouseDir,1);if(!IsVisible)Show();
    }
}

sealed partial class Companion {
    World world;MouseSprite mouse;
    EdgePlan stage;CatRack rack;
    double StageScale {get{return stage==null?zoom:stage.scale;}}
    double originalLeft,originalTop,nextTrack;
    void ReleaseStage(bool reset){
        if(stage==null)return;
        if(rack!=null && rack.IsVisible)rack.Hide();
        double center=Left+Width*.5,bottom=Top+Height;stage=null;
        Width=320*zoom;Height=288*zoom;
        Left=reset?originalLeft:center-Width*.5;Top=reset?originalTop:bottom-Height;Clamp();
    }
    void TrackStage(double now){
        if(stage==null || stage.Stand || !world.OnWindow || now<nextTrack)return;
        nextTrack=now+.10;
        var updated=Desktop.Pick(new WindowInteropHelper(this).Handle,Device,Area(),stage.scale,stage.action,
            (stage.edge.Left+stage.edge.Width*.5)*stage.scale,stage.handle);
        if(updated==null){ambush=world.waitLure=false;world.ReturnFromEdge();nextTrack=now+2;return;}
        if(updated.scale!=stage.scale){
            // Adapt to a window dragged upward or resized. The saved user zoom never changes.
            var room=EdgePlan.Units(Area(),updated.scale);
            world.ResizeStage(room,stage.scale/updated.scale);
            Width=320*updated.scale;Height=288*updated.scale;
        }
        if(updated.edge!=stage.edge || updated.scale!=stage.scale)world.MoveEdge(updated.edge);
        stage=updated;
    }
    int iconTicket;bool lookingForIcon;
    double checkAt,nextVisit=22,nextScene=48;bool muted,settleByHand,testing;
    bool cling=true,outings=true,quietMode=true,animals=true;
    Matrix Device{get{return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;}}
    void InitWorld(){
        world=new World(brain);
        Closing+=delegate{if(rack!=null){rack.Close();rack=null;}if(mouse!=null){mouse.Close();mouse=null;}};
    }
    void Tip(string text){if(tray!=null)tray.ShowBalloonTip(2100,petName,text,Forms.ToolTipIcon.Info);}
    void StopWorld(bool reset=false){
        hopping=ambush=false;docking=-1;pet.water=false;iconTicket++;if(world==null)return;
        if(world.Active){world.Cancel();Left=world.x*StageScale;Top=world.y*StageScale;}
        ReleaseStage(reset);
        pet.Clip=null;pet.RenderTransform=Transform.Identity;if(mouse!=null)mouse.Hide();
    }
    bool Go(Scene s,bool manual,bool forceRack=false){
        StowSeat();StopWorld();var area=Area();var r=EdgePlan.Units(area,zoom);
        if(s==Scene.Ledge || s==Scene.Hide || s==Scene.Vault || s==Scene.Hang || s==Scene.Climb){
            var own=new WindowInteropHelper(this).Handle;double center=Left+Width*.5;
            if(!manual && s==Scene.Vault && Math.Max(ledges[0],Math.Max(ledges[1],ledges[2]))>0){
                int fav=ledges[1]>ledges[0]?1:0;if(ledges[2]>ledges[fav])fav=2;center=area.Left+area.Width*(fav+.5)/3;
            }
            stage=forceRack?null:Desktop.Pick(own,Device,area,zoom,s,center,IntPtr.Zero);
            if(stage==null){
                if(!manual)return false;
                stage=EdgePlan.Rack(area,zoom,s,center);
                if(rack==null)rack=new CatRack();rack.Place(stage,own);
            }
            originalLeft=Left;originalTop=Top;double floor=Top+Height;
            Width=320*stage.scale;Height=288*stage.scale;Left=originalLeft+160*zoom-Width*.5;Top=floor-Height;Clamp();
            r=EdgePlan.Units(area,stage.scale);world.window=stage.edge;nextTrack=0;
        }else if(r.Width<326 || r.Height<280){if(manual)Tip("请先把"+petName+"调小一点，给她留出活动空间。");return false;}
        if(s==Scene.Icon){
            if(lookingForIcon)return false;
            // Explorer can be busy. Do not block the animation or retain a stale target.
            int ticket=iconTicket;var mat=Device;double z=zoom;lookingForIcon=true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                Point? iconAt=Desktop.Icon(mat,area,z);
                Dispatcher.BeginInvoke(new Action(delegate{
                    lookingForIcon=false;
                    if(ticket!=iconTicket || !IsVisible || muted || pressed.HasValue || z!=zoom || Area()!=area)return;
                    if(!iconAt.HasValue){if(manual)Tip("请先露出桌面上的图标，再试一次。");return;}
                    StowSeat();world.icon=iconAt.Value;world.Begin(Scene.Icon,Left/z,Top/z,r,world.icon,false);
                }));
            });
            brain.Start(Act.Listen,2);return true;
        }
        var pos=Forms.Cursor.Position;Point q=Device.Transform(new Point(pos.X,pos.Y));
        double unit=StageScale;world.Begin(s,Left/unit,Top/unit,r,new Point(q.X/unit,q.Y/unit),rnd.Next(4)==0);
        RecordGame(s,manual);
        if(s!=Scene.Visit && s!=Scene.Sprint)nextScene=pet.t+61;
        nextVisit=pet.t+(nature==1?28:nature==2?72:42)-13*brain.bond;return true;
    }
    bool Quiet(double now){
        if(testing || pressed.HasValue)return muted;
        TrackStage(now);
        if(now<checkAt)return muted;checkAt=now+.65;
        bool hide=quietMode && Desktop.Full(new WindowInteropHelper(this).Handle);
        if(hide!=muted){muted=hide;SyncRhythm();UpdateStrip();
            if(hide){HideExtras();foreach(var piece in rooms)if(piece!=null)piece.Hide();StopWorld();Opacity=0;IsHitTestVisible=false;SetRendering(false);loop.Start();}
            else{Opacity=1;IsHitTestVisible=true;ResumeFrames();}
        }
        if(!hide && world.Active){
            Rect bounds=Area();var local=EdgePlan.Units(bounds,StageScale);
            if(world.scene!=Scene.Across && local!=world.room){StopWorld();Clamp();}
        }
        return hide;
    }
    void LifeTick(double dt,Point q){
        if(!world.Active){if(pet.hunt<.005)pet.worldHunt=false;return;}
        double unit=StageScale;
        bool onFloor=world.floorClimb;TryHop();
        Point position=WorldPosition(dt,new Point(Left/unit+q.X,Top/unit+q.Y));
        PositionAt(position.X*unit,position.Y*unit);
        if(ambush && world.LureStrike){EndAmbush();return;}
        if(!world.Active)ReleaseStage(!onFloor);
        if(world.clipX<320)pet.RenderTransform=new TranslateTransform(320-world.clipX,0);
        else if(pet.RenderTransform!=Transform.Identity)pet.RenderTransform=Transform.Identity;
        pet.Clip=world.clip<288 || world.clipX<320?new RectangleGeometry(new Rect(0,0,world.clipX,world.clip)):null;
        if(world.mouse || world.ExternalFeather || world.LureVisible){if(mouse==null)mouse=new MouseSprite{Owner=this};mouse.Place(world,unit);}else if(mouse!=null)mouse.Hide();
    }
    bool Routine(){
        if(!auto || !roam || testing || brain.grudge>.53)return false;
        if(cling && pet.t>=nextVisit && brain.idle>15-8*brain.bond && brain.energy>.24){
            nextVisit=pet.t+42;return Go(brain.excitement>.52?Scene.Sprint:rnd.Next(2)==0?Scene.Nuzzle:Scene.Visit,false);
        }
        if(pet.t>=nextScene && (outings || animals)){
            nextScene=pet.t+58;
            if(animals && (!outings || rnd.Next(2)==0))return Go(Scene.Notice,false);
            Scene[] options={Scene.Ledge,Scene.Hide,Scene.Perch,Scene.Peek,Scene.Icon,Scene.Vault,Scene.Climb,Scene.Hang};
            return Go(options[rnd.Next(options.Length)],false) || Go(Scene.Peek,false);
        }return false;
    }
}
