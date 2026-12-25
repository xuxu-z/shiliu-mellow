using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Collections.Generic;
using Forms=System.Windows.Forms;
sealed partial class Sixteen {
    public bool water,emptyProp;
    public DrawingImage Item(int id){
        var g=new DrawingGroup();using(var dc=g.Open()){
            c=dc;dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,id==1?480:320,id==1?206:288));
            switch(id){
            case 0:nest=1;Bed(false);Bed(true);break;
            case 1:CatRack.Draw(dc);break;
            case 2:board=1;v[31]=58;v[35]=89;ScratchBoard();break;
            case 3:case 4:eat=1;water=id==4;Props();break;
            case 5:emptyProp=true;box=1;Carton(false);Carton(true);break;
            case 6:pillow=1;Furnish(false);break;
            case 7:T(146,203);Yarn();Pop();T(179,190);R(-30);FishToy();Pop(2);
                A("M90 208 H226 L214 257 Q212 267 201 267 H115 Q105 267 103 258Z","#F3CC90/#CD8859","#905637",1.7);
                for(int i=1;i<11;i++)L(94+i*11.4,214,106+i*9.5,262,"#A86947",1.1);
                for(int i=1;i<5;i++)L(92+2*i,210+10*i,224-2*i,210+10*i,"#FFE0AA",2.3);
                A("M88 202 H228 Q233 206 228 213 H88 Q83 208 88 202Z","#87BFA5","#497869",1.6);break;
            }c=null;
        }g.Freeze();return new DrawingImage(g);
    }
}
sealed partial class Companion {
    static readonly string[] pieces={"猫窝","猫爬架","猫抓板","饭碗","水碗","纸箱","小毯子","玩具篮"};
    readonly Window[] rooms=new Window[8];readonly bool[] placed=new bool[8];readonly Point?[] anchors=new Point?[8];
    int movingRoom=-1,docking=-1;bool hopping,closingRoom,ambush;double lastSync;bool furnitureHidden;
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SetWindowPos")]
    static extern bool BehindCat(IntPtr window,IntPtr cat,int x,int y,int w,int h,uint flags);
    void InitRoom(){
        IsVisibleChanged+=delegate{if(!IsVisible)foreach(var w in rooms)if(w!=null)w.Hide();};
        Closing+=delegate{closingRoom=true;foreach(var w in rooms)if(w!=null)w.Close();};
    }
    void SaveFurniture(List<string> lines){
        lines.Add("hidden="+(furnitureHidden?1:0));for(int i=0;i<8;i++)if(placed[i]){
            lines.Add("put"+i+"=1");if(anchors[i].HasValue){var p=anchors[i].Value;lines.Add("fx"+i+"="+(50000+(int)p.X));lines.Add("fy"+i+"="+(50000+(int)p.Y));}}
    }
    void ReadFurniture(Func<string,int,int> get){furnitureHidden=get("hidden",0)>0;for(int i=0;i<8;i++){
        placed[i]=get("put"+i,0)==1;int x=get("fx"+i,0),y=get("fy"+i,0);if(x>0 && y>0)anchors[i]=new Point(x-50000,y-50000);}}
    void FurniturePage(){var add=Choices("摆放家具 · 拖动移位");for(int i=0;i<8;i++){
        int k=i;add((placed[i]?"✓  ":"＋  ")+pieces[i],delegate{placed[k]=!placed[k];furnitureHidden=false;lastSync=0;SyncFurniture();FurniturePage();});}
        add(furnitureHidden?"显示家具":"隐藏家具",delegate{furnitureHidden=!furnitureHidden;lastSync=0;SyncFurniture();FurniturePage();});
        add("让"+petName+"去玩",Run(delegate{if(!VisitFurniture())Tip("请先摆放一件家具。");}));
        add("重新排列",delegate{Array.Clear(anchors,0,8);lastSync=0;SyncFurniture();});add("返回生活",LifePage);}
    void FitRoom(Window w,Rect a,Point p){w.Left=Math.Max(a.Left,Math.Min(a.Right-w.Width,p.X));w.Top=Math.Max(a.Top,Math.Min(a.Bottom-w.Height,p.Y));}
    Window NewRoom(int k){
        var b=new Sixteen{style=pet.style};var image=new Image{Source=b.Item(k),Stretch=Stretch.Fill};
        var w=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowActivated=false,ShowInTaskbar=false,Focusable=false,Topmost=Topmost,ResizeMode=ResizeMode.NoResize,Background=null,Title=petName+" · "+pieces[k],Cursor=Cursors.Hand};
        // Only the art itself is interactive, not its transparent layout rectangle.
        Rect[] hit={new Rect(6,96,308,184),new Rect(16,0,448,205),new Rect(8,211,179,56),new Rect(43,228,93,42),new Rect(43,228,93,42),new Rect(16,120,271,151),new Rect(25,224,270,54),new Rect(86,166,146,101)};
        var canvas=new Canvas{Width=k==1?480:320,Height=k==1?206:288,Clip=new RectangleGeometry(hit[k])};image.Width=canvas.Width;image.Height=canvas.Height;canvas.Children.Add(image);w.Content=new Viewbox{Child=canvas};
        w.Closed+=delegate{if(rooms[k]==w){rooms[k]=null;if(!closingRoom)placed[k]=false;}};
        w.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2){PrepareCommand();UseRoom(k);return;}if(e.LeftButton==MouseButtonState.Pressed){try{movingRoom=k;w.DragMove();}catch(InvalidOperationException){return;}finally{movingRoom=-1;}FitRoom(w,Area(),new Point(w.Left,w.Top));anchors[k]=new Point(w.Left,w.Top);SaveMemory();}};
        w.MouseRightButtonUp+=delegate{placed[k]=false;w.Hide();SaveMemory();};return w;
    }
    void SyncFurniture(){
        if(clock.Elapsed.TotalSeconds<lastSync)return;lastSync=clock.Elapsed.TotalSeconds+.18;
        if(docking>=0 && !world.Active && brain.action!=world.arrival){docking=-1;pet.water=false;}
        if(!Array.Exists(placed,z=>z) && !Array.Exists(rooms,z=>z!=null))return;
        Rect a=Area();for(int i=0;i<8;i++){
            var w=rooms[i];if(deskMode || !placed[i] || furnitureHidden || muted || !IsVisible || i==docking && world.scene!=Scene.Dock){if(w!=null && w.IsVisible)w.Hide();continue;}
            if(w==null)rooms[i]=w=NewRoom(i);if(w.IsMouseCaptured || movingRoom==i)continue;
            w.Topmost=Topmost;w.Width=zoom*(i==1?480:320);w.Height=zoom*(i==1?206:288);
            FitRoom(w,a,anchors[i]??new Point(a.Left+(a.Width-w.Width)*(i%4)/3,a.Bottom-w.Height-(i/4)*Math.Min(286*zoom,a.Height/2)));
            if(!w.IsVisible){w.Show();BehindCat(new WindowInteropHelper(w).Handle,new WindowInteropHelper(this).Handle,0,0,0,0,0x13);}
        }
    }
    void Dock(Point at,Act use){StowSeat();StopWorld();world.arrival=use;world.Begin(Scene.Dock,Left/zoom,Top/zoom,EdgePlan.Units(Area(),zoom),new Point(at.X/zoom,at.Y/zoom),false);}
    bool VisitFurniture(){var ids=new List<int>();for(int i=0;i<8;i++)if(placed[i] && rooms[i]!=null && rooms[i].IsVisible)ids.Add(i);
        if(ids.Count==0)return false;UseRoom(ids.Contains(0)&&brain.energy<.35?0:ids.Contains(3)&&brain.hunger>.62?3:ids[rnd.Next(ids.Count)]);return true;}
    void UseRoom(int k){
        var w=rooms[k];if(w==null || !w.IsVisible)return;roomAt=pet.t+90;StowSeat();StopWorld();
        if(k==1){var area=Area();if(w.Top-area.Top<268*zoom){Tip("请把猫爬架往下拖，给"+petName+"留一点头顶空间。");return;}
            stage=new EdgePlan{action=Scene.Climb,scale=zoom,edge=new Rect(w.Left/zoom,w.Top/zoom,480,206)};
            originalLeft=Left;originalTop=Top;world.window=stage.edge;world.Begin(Scene.Climb,Left/zoom,Top/zoom,EdgePlan.Units(area,zoom),new Point(),false);return;}
        Act[] a={Act.Nest,Act.Hang,Act.Scratch,Act.Eat,Act.Eat,Act.PeekBox,Act.Cushion,Act.Fish};Dock(new Point(w.Left,w.Top),a[k]);docking=k;pet.water=k==4;
    }
    void Rail(bool next){if(Go(Scene.Vault,true)){world.rail=!next;hopping=next;}}
    void WindowHunt(){if(Go(Scene.Hide,true)){ambush=true;world.waitLure=true;}}
    void EndAmbush(){
        double foot=Top+Height,center=Left+Width*.5;ambush=false;
        StopWorld();Left=center-Width*.5;Top=foot-Height;Clamp();Wand();
    }
    void TryHop(){
        if(!hopping || stage==null || world.scene!=Scene.EdgeRest || world.time<.9)return;
        hopping=false;var own=new WindowInteropHelper(this).Handle;
        var other=stage.Stand?null:Desktop.Pick(own,Device,Area(),stage.scale,Scene.Vault,Left,IntPtr.Zero,stage.handle);
        if(other==null || other.scale!=stage.scale){Tip("需要两扇上沿露出、大小合适的窗口。");return;}
        stage=other;world.OtherEdge(other.edge);
    }
    void ClimbScreen(){StowSeat();StopWorld();var a=Area();double z=Math.Min(zoom,Math.Min(a.Height/480,a.Width/322));originalLeft=Left;originalTop=Top;
        stage=new EdgePlan{scale=z,action=Scene.Climb,edge=new Rect(Left/z,a.Bottom/z,320,197)};Width=320*z;Height=288*z;
        world.window=stage.edge;world.Begin(Scene.Climb,Left/z,Top/z,EdgePlan.Units(a,z),new Point(),false);world.floorClimb=true;}
    void CrossScreen(){
        var screens=Forms.Screen.AllScreens;if(screens.Length<2){Tip("当前只有一个显示器。");return;}
        StowSeat();StopWorld();var here=Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle);var dest=screens[(Array.IndexOf(screens,here)+1)%screens.Length].WorkingArea;
        var a=Area();var b=new Rect(Device.Transform(new Point(dest.Left,dest.Top)),Device.Transform(new Point(dest.Right,dest.Bottom)));
        double start=Left,top=Top,end=b.Left+(b.Width-Width)*.5,floor=b.Bottom-Height;
        pet.side=end<Left?-1:1;brain.Start(Act.Walk,120);world.Cross(start,top,end,floor,zoom,a,b);
    }
}
sealed partial class World {
    public void Cross(double left,double top,double end,double floor,double z,Rect a,Rect b){a.Union(b);Begin(Scene.Across,left/z,top/z,EdgePlan.Units(a,z),new Point(),false);Goal(end/z,floor/z);Walk(Scene.Across,198);}
}
