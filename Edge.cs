using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// Screen rectangles enter in WPF DIPs. Convert to cat units exactly once, after fitting.
sealed class EdgePlan {
    public IntPtr handle;
    public Rect edge;
    public double scale;
    public Scene action;
    public bool Stand {get{return handle==IntPtr.Zero;}}
    public static Rect Units(Rect r,double z){return new Rect(r.X/z,r.Y/z,r.Width/z,r.Height/z);}
    public static double Fit(Rect area,Rect visible,Scene action,double requested){
        double above=action==Scene.Hide?130:268;
        double below=action==Scene.Hide?210:action==Scene.Hang||action==Scene.Climb?190:26;
        double width=action==Scene.Ledge?380:action==Scene.Hide?285:246;
        double z=Math.Min(requested,Math.Min(visible.Width/width,area.Width/326));
        z=Math.Min(z,Math.Min((visible.Top-area.Top)/above,(area.Bottom-visible.Top)/below));
        return z<.50?0:z;
    }
    public static EdgePlan Rack(Rect area,double requested,Scene action,double center){
        double z=Math.Min(requested,Math.Min(area.Width/498,area.Height/492));
        Rect room=Units(area,z);
        double approach=(center/z<room.Left+room.Width*.5?1:-1)*Math.Min(290,Math.Max(0,room.Width-500)*.5);
        double x=Math.Max(room.Left+8,Math.Min(center/z+approach-240,room.Right-488));
        double y=Math.Max(room.Top+276,room.Bottom-222);
        return new EdgePlan{action=action,scale=z,edge=new Rect(x,y,480,206)};
    }
}
static partial class Desktop {
    delegate bool EachWindow(IntPtr hwnd,IntPtr data);
    [DllImport("user32.dll")]static extern bool EnumWindows(EachWindow callback,IntPtr data);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int Cloaked(IntPtr h,int attr,out int value,int size);
    static bool Eligible(IntPtr h,IntPtr own){
        if(h==own || !App(h) || (GetWindowLong(h,-20)&0x08000080)!=0)return false;
        int state;try{if(Cloaked(h,14,out state,4)==0 && state!=0)return false;}catch(DllNotFoundException){}
        return true;
    }
    // Return contiguous exposed runs, not a fictional span crossing the occluder.
    internal static IEnumerable<Rect> Runs(Rect r,Func<double,bool> clear){
        int count=Math.Max(4,(int)Math.Ceiling(r.Width/24));double dx=r.Width/count;int start=-1;
        for(int i=0;i<=count;i++){
            if(i<count && clear(r.Left+(i+.5)*dx)){if(start<0)start=i;continue;}
            if(start<0)continue;
            yield return new Rect(r.Left+start*dx,r.Top,(i-start)*dx,r.Height);start=-1;
        }
    }
    public static EdgePlan Pick(IntPtr own,Matrix mat,Rect area,double requested,Scene action,double center,IntPtr track,IntPtr exclude=default(IntPtr)){
        var all=new List<IntPtr>();if(track!=IntPtr.Zero)all.Add(track);
        else EnumWindows(delegate(IntPtr h,IntPtr unused){all.Add(h);return true;},IntPtr.Zero);
        var device=mat;device.Invert();var front=GetForegroundWindow();double best=double.NegativeInfinity;EdgePlan plan=null;
        foreach(var h in all){
            if(h==exclude || !Eligible(h,own))continue;
            var actual=Frame(h);if(actual.IsEmpty)continue;
            var r=Logical(actual,mat);if(r.Top<area.Top)continue;r.Intersect(area);
            if(r.IsEmpty || r.Height<45 || EdgePlan.Fit(area,r,action,requested)==0)continue;
            foreach(var run in Runs(r,delegate(double x){
                var p=device.Transform(new Point(x,r.Top+7));
                var hit=WindowFromPoint(new System.Drawing.Point((int)Math.Round(p.X),(int)Math.Round(p.Y)));
                var root=GetAncestor(hit,2);return root==h || (root==own && track==h);
            })){
                double z=EdgePlan.Fit(area,run,action,requested);if(z==0)continue;
                // Leave a little travel margin when the top or width sets the scale.
                if(z<requested)z=Math.Max(.50,z*.94);
                double score=(front==h?1:0)+2*z/requested+Math.Min(run.Width,900)/1800-Math.Abs(run.Left+run.Width/2-center)/area.Width;
                if(score<=best)continue;
                best=score;plan=new EdgePlan{handle=h,action=action,scale=z,edge=EdgePlan.Units(run,z)};
            }
        }return plan;
    }
}

// A non-activating, click-through prop, below the pet and never attached to another app.
sealed class CatRack:Window {
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
    public CatRack(){
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;ShowActivated=false;
        Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=true;Focusable=false;IsHitTestVisible=false;
        SourceInitialized+=delegate{var h=new WindowInteropHelper(this).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x080000a0);};
        var drawing=new DrawingGroup();using(var dc=drawing.Open())Draw(dc);drawing.Freeze();
        Content=new System.Windows.Controls.Image{Source=new DrawingImage(drawing),Stretch=Stretch.Fill};
    }
    public void Place(EdgePlan plan,IntPtr cat){
        double z=plan.scale;Width=480*z;Height=206*z;Left=plan.edge.Left*z;Top=plan.edge.Top*z;
        if(!IsVisible)Show();SetWindowPos(new WindowInteropHelper(this).Handle,cat,0,0,0,0,0x13);
    }
    static Brush B(string color){return (Brush)new BrushConverter().ConvertFromString(color);}
    static void Round(DrawingContext dc,double x,double y,double w,double h,double r,string color,string border){
        dc.DrawRoundedRectangle(B(color),border==null?null:new Pen(B(border),1.6),new Rect(x,y,w,h),r,r);
    }
    public static void Draw(DrawingContext dc){
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,480,206));
        const string ink="#825F4C",pine="#47796F";
        Round(dc,23,183,434,21,10,"#C18D60",ink);Round(dc,19,177,442,16,8,"#F1C594",ink);
        Round(dc,32,178,415,5,2,"#FFE0B4",null);
        var rope=new Pen(B("#AE7E52"),1.4);var light=new Pen(B("#FFE6B7"),1.6);
        foreach(int x in new[]{65,373}){
            Round(dc,x,26,42,155,8,"#E9BC83",ink);Round(dc,x+30,30,10,148,5,"#CD9563",null);
            for(int y=42;y<=169;y+=7){dc.DrawLine(rope,new Point(x,y),new Point(x+42,y-6));dc.DrawLine(light,new Point(x+3,y+1),new Point(x+29,y-3));}
            Round(dc,x-4,164,50,16,5,"#88B6A1",pine);Round(dc,x-4,25,50,16,5,"#88B6A1",pine);
        }
        Round(dc,8,12,464,20,9,"#D49F70",ink);Round(dc,2,1,476,22,10,"#94C9B6",pine);
        Round(dc,9,4,462,5,3,"#D7F0DA",null);
        var stitch=new Pen(B("#F4F6DB"),1.25);for(int x=13;x<464;x+=11)dc.DrawLine(stitch,new Point(x,17),new Point(x+6,17));
        Round(dc,336,3,28,26,5,"#C47757",ink);var cream=B("#FFF1D8");dc.DrawEllipse(cream,null,new Point(350,19),6,4);
        for(int i=0;i<4;i++)dc.DrawEllipse(cream,null,new Point(342.5+i*5,10+Math.Abs(i-1.5)*2),1.8,2.4);
        dc.DrawLine(rope,new Point(443,31),new Point(443,86));dc.DrawEllipse(B("#E5A08B"),new Pen(B(ink),1.5),new Point(443,95),11,11);
        dc.DrawEllipse(cream,null,new Point(439,91),3,2);
    }
}
