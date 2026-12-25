using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

// A native, articulated WPF drawing. Local origin is the centre of the face.
sealed partial class Sixteen : FrameworkElement {
    public int style=8;
    public double listening;
    public double gazeX,gazeY,focus,earAim,noseDip,anticipate,settle,kick,brace,swipe,followThrough;
    public double crouch,launch,land,wind,goalX=249,goalY=254,faceTurn;
    public double t, lookX,lookY,blink,smug,joy,rest,lick,step,pounce,protest,play;

    public double toyX, toyY, side=1;
    public Point Face;


    DrawingContext c;
    string ink {get{return Pencil?"#896D5D":"#3C3741";}}
    double line {get{return Pencil?.87:1.52;}}
    static Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
    static Dictionary<string,Geometry> paths=new Dictionary<string,Geometry>();
    static Color Col(string s){return (Color)ColorConverter.ConvertFromString(s);}
    static Brush B(string s){
        if(s==null)return null;
        Brush b;if(brushes.TryGetValue(s,out b))return b;
        string[] v=s.Split('/');
        if(v.Length==1)b=new SolidColorBrush(Col(s));
        else {var f=new LinearGradientBrush();f.StartPoint=new Point(.35,0);f.EndPoint=new Point(.55,1);for(int i=0;i<v.Length;i++)f.GradientStops.Add(new GradientStop(Col(v[i]),i/(double)(v.Length-1))); b=f;}
        b.Freeze();brushes.Add(s,b);return b;
    }
    // Common outlines are immutable. Do not retain arbitrary animated widths.
    static readonly Dictionary<KeyValuePair<string,double>,Pen> strokes=new Dictionary<KeyValuePair<string,double>,Pen>();
    static Pen P(string s,double w){
        if(s==null)return null;
        var key=new KeyValuePair<string,double>(s,w);Pen p;
        if(strokes.TryGetValue(key,out p))return p;
        p=new Pen(B(s),w){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        p.Freeze();if(strokes.Count<768)strokes.Add(key,p);return p;
    }
    static Geometry G(string d){Geometry g;if(!paths.TryGetValue(d,out g)){g=Geometry.Parse(d);g.Freeze();paths[d]=g;}return g;}
    void A(string d,string f=null,string s=null,double w=1){c.DrawGeometry(B(f),P(s,w),G(d));}
    void O(double x,double y,double rx,double ry,string f,string s=null,double w=1){c.DrawEllipse(B(f),P(s,w),new Point(x,y),rx,ry);}
    void L(double x,double y,double a,double b,string s,double w){c.DrawLine(P(s,w),new Point(x,y),new Point(a,b));}
    void T(double x,double y){c.PushTransform(new TranslateTransform(x,y));}
    void R(double r,double x=0,double y=0){c.PushTransform(new RotateTransform(r,x,y));}
    void S(double x,double y){c.PushTransform(new ScaleTransform(x,y));}
    void Pop(int n=1){while(n-->0)c.Pop();}
    static double Sin(double v){return Math.Sin(v);}
    static double Clamp01(double v){return Math.Max(0,Math.Min(1,v));}
    string fur {get{return Pencil?"#999895/#838284/#737277/#64646A":"#929295/#807F83/#706F75";}}
    string white {get{return Pencil?"#FFFEF7/#FCF8EF/#EDE5DB":"#FFFCF1/#FFF8E8/#F4E9D7";}}
    // The ear turns away from us as it flattens. Keep its base under the
    // crown instead of rotating the inner corner up through the forehead.
    void EarPose(int side,double angle){
        angle-=listening*(side<0?14:9);
        if(side==touchSide)angle+=17*earTap;
        double fold=Clamp01(protest),up=1-fold;
        double a=angle*Math.PI/180,cs=Math.Cos(a)*up,sn=Sin(a)*up;
        double tuck=Math.Max(0,angle-10)*.34;
        if(fold<.00001 && tuck==0){R(angle);return;}
        double tip=.69+side*.031+.026*Sin(t*4.3+side)-.002*angle;
        c.PushTransform(new MatrixTransform(cs+.91*fold,sn+.12*fold,
            -sn-.37*fold,cs+tip*fold,-1.6*fold,tuck*up+1.6*fold));
    }
    void EarOpening(){
        // Foreshorten towards the leading rim, leaving more outer fur visible.
        double f=Clamp01(protest);
        c.PushTransform(new MatrixTransform(1, -.33*f, 0, 1-.40*f, 0, -8*f));
        c.PushOpacity(1-.24*f);
    }
    public double lift,turn,tilt,walk,stretch,swat,groom,hunt;
    void Curve(Point a,Point b,Point d,Point e,string col,double w){
        var g=new StreamGeometry();using(var q=g.Open()){q.BeginFigure(a,false,false);q.BezierTo(b,d,e,true,false);}c.DrawGeometry(null,P(col,w),g);
    }
    void Toy(){
        if(hunt>.005){c.PushOpacity(hunt);T(goalX,goalY);S(Math.Cos(t*3.6)>0?1:-1,1);
            A("M-12 0 C-35 5 -34 -19 -45 -8",null,"#C4727A",2.5);
            A("M-15 3 Q-19 -13 -4 -13 Q9 -13 19 2 Q14 8 -7 7 Q-15 7 -15 3Z","#AA8E7C/#846E68",ink,2);
            O(1,-11,6,6,"#F2B1AC",ink,2);O(10,-3,2,2,ink);O(18,1,2.4,2.4,"#F78A98");Pop(3);}
    }
    // The string, feather and bell move together. The handle swings out on
    // either side of the face; the head and the grasping limb occlude it.
    void ToyWand(){
        if(fish>.01){c.PushOpacity(fish);T(174+3*Sin(t*7),145+4*Sin(t*10));R(33+6*Sin(t*7));FishToy();Pop(3);return;}
        if(play<=.005 || featherGame)return;
        double side=2*Clamp01((toyX-91)/72)-1;
        // Sweep below the chin on a side change instead of pointing
        // the stick into the muzzle. Foreshorten near a window edge.
        double angle=180-148*(2*Clamp01((toyX-124)/154+.5)-1)+4*Sin(t*4);
        angle+=(10-angle)*Clamp01(roll*1.6);
        double dx=Sin(angle*Math.PI/180),dy=-Math.Cos(angle*Math.PI/180);
        double length=Math.Min(61,Math.Min((dx<0?toyX-6:314-toyX)/Math.Max(.01,Math.Abs(dx)),
            (dy<0?toyY-6:282-toyY)/Math.Max(.01,Math.Abs(dy))));
        c.PushOpacity(play);T(toyX,toyY);R(angle);S(1,length/61);
        A("M0 0 Q7 -15 0 -29",null,"#9E756A",1.65);
        A("M0 -29 L0 -61",null,ink,6);A("M0 -29 L0 -61",null,"#E69C68",3.4);Pop(2);
        Plume(11*Sin(t*7)-11*side*(1-roll));Pop(2);
    }
    void Plume(double angle){
        R(angle);
        A("M0 0 Q-29 5 -20 34 Q-4 30 0 0Z","#FC98A2/#DA4066","#A14960",1.8);
        A("M0 0 Q-6 28 11 35 Q21 13 0 0Z","#9BD3B9/#4EA690","#377B72",1.5);
        A("M0 0 Q-12 8 -16 27 M0 0 C-21 17 6 19 -8 38",null,"#FFE6A5",2.2);O(0,0,6,6,"#FFDC77",ink,2);O(-1,-2,2,2,"#FFFFDD");Pop();
    }
    void Draw(){
        double x,y; Pose(out x,out y);
        
        if(joy>.15 && !Pencil){for(int i=0;i<2;i++){double f=(t*1.1+i*.5)%1; c.PushOpacity(Clamp01(joy*1.4)*Sin(f*Math.PI));T(x+76+10*Sin(4*f),Math.Max(18,y-20-f*51));S(.65+f*.42,.65+f*.42);A("M0 9 C-26 -5 -9 -20 0 -9 C9 -20 26 -6 0 9Z","#FF879C/#EA526C","#FFF3E9",2);Pop(3);}}
        if(rest>.1){for(int i=0;i<3;i++){double f=(t*.42+i/3.0)%1;c.PushOpacity(rest*Sin(f*Math.PI));T(x-15+f*40,Math.Max(18,y-86-f*62));S(.5+f*.65,.5+f*.65);R(6*Sin(6*f));string z="M-6 -8 L6 -8 L-6 7 L6 7";A(z,null,"#FFFAE8",6);A(z,null,"#807392",3);Pop(4);}}
        if(protest>.02){c.PushOpacity(protest);T(223,64);R(14+Sin(t*22)*9);L(0,-9,0,6,"#F17459",7);O(0,15,3.6,3.6,"#F17459");Pop(3);}
    }
    public void IconDrawing(DrawingContext dc){c=dc;T(80,87);Head();Pop();c=null;}
    public double pace=1,tuckPaw;
    public void Paint(DrawingContext dc){
        c=dc;if(mirror){T(320,0);S(-1,1);}
        if(offended>.001){
            double k=(offended<.5?1-offended*2:offended*2-1);
            T(150,0);S(.65+.35*k,1);T(-150,0);
            if(offended>.5)TurnAway();else Draw();Pop(3);
        }else Draw();
        if(mirror)Pop(2);c=null;
    }
    public Sixteen(){Width=320;Height=288;RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);}
    internal Action sampleDraw;
    protected override void OnRender(DrawingContext dc){Paint(dc);drawn++;if(sampleDraw!=null)sampleDraw();}
}

