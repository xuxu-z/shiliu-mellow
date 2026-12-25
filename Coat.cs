using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Motion {
    // One slow blink per visit. Never interpret a stroke or game as eye contact.
    double gazeHold,gazeAway=1,gazeReply=-9;
    bool answered;
    void EyeContact(double dt,Point q,bool enabled,double speed){
        var d=q-pet.Face;
        bool close=enabled && (action==Act.Watch || action==Act.Squint || action==Act.Listen || action==Act.Alert)
            && Math.Abs(d.X)<35 && d.Y> -26 && d.Y<13 && pet.reach<.1;
        gazeAway=close?0:gazeAway+dt;
        if(gazeAway>.6)answered=false;
        gazeHold=close && speed<90?gazeHold+dt:0;
        if(!answered && gazeHold>.78 && pet.t-gazeReply>4){
            answered=true;gazeReply=pet.t;idle=0;duration=Math.Max(duration,age+1.5);
            nextBlink=pet.t+3;blinkAt=-2;
        }
    }
    void AnswerLook(){
        double u=pet.t-gazeReply;
        if(u>1.5 || !(action==Act.Watch || action==Act.Squint || action==Act.Listen || action==Act.Alert))return;
        pet.blink=Math.Max(pet.blink,Key(u,0,0,.4,.98,.69,1,1.31,0));
        pet.replyTilt=Key(u,0,0,.48,1,1.45,0);
        pet.tailHello=Key(u,0,0,.24,.8,.67,1,1.5,0);
    }
}
sealed partial class Sixteen {
    public double tailHello,replyTilt;
    static Point Bez(Point a,Point b,Point d,Point e,double u){
        double z=1-u;return a+(b-a)*(3*z*z*u)+(d-a)*(3*z*u*u)+(e-a)*(u*u*u);
    }
    // A few strokes, grouped along the lay of short fur. Draw once in local coordinates.
    static BitmapSource Fibres(int seed,int clumps,bool pale){
        var g=new DrawingGroup();var rng=new Random(seed);
        using(var dc=g.Open()){
            for(int i=0;i<clumps;i++){
                double x=rng.NextDouble()*130-65,y=rng.NextDouble()*130-65;
                double theta=(pale?1.54-.009*x:.64+.008*x+.001*y)+rng.NextDouble()*.8-.4;
                Vector axis=new Vector(Math.Cos(theta),Sin(theta)),n=new Vector(-axis.Y,axis.X);
                Point root=new Point(x,y);
                int hairs=2+rng.Next(4);bool light=rng.Next(2)==0;
                for(int j=0;j<hairs;j++){
                    Point a=root+axis*(rng.NextDouble()*5)+n*(j*1.09);
                    double len=2+rng.NextDouble()*6;
                    Point e=a+axis*len+n*(.4-j*.22);
                    var strand=new StreamGeometry();using(var q=strand.Open()){
                        q.BeginFigure(a,true,true);q.QuadraticBezierTo(a+axis*(len*.55)+n*(.5+rng.NextDouble()),e,false,false);
                        q.QuadraticBezierTo(a+axis*(len*.5)-n*.25,a,false,false);
                    }
                    dc.DrawGeometry(B(pale?(light?"#9CFFFFFF":"#29926A50"):(light?"#36F8F1D8":"#36363146")),null,strand);
                }
            }
        }g.Freeze();
        var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){
            dc.PushTransform(new MatrixTransform(2,0,0,2,150,150));dc.DrawDrawing(g);dc.Pop();
        }
        var tex=new RenderTargetBitmap(300,300,96,96,PixelFormats.Pbgra32);tex.Render(visual);tex.Freeze();return tex;
    }
    static readonly Lazy<BitmapSource> FlankFur=new Lazy<BitmapSource>(()=>Fibres(16,355,false));
    static readonly Lazy<BitmapSource> BibFur=new Lazy<BitmapSource>(()=>Fibres(160,232,true));
    void FurAt(Point at,double angle,double sx,double sy,bool pale,double alpha){
        if(!fineFur)return;
        c.PushOpacity(Clamp01(alpha));T(at.X,at.Y);R(angle);S(sx,sy);c.DrawImage((pale?BibFur:FlankFur).Value,new Rect(-75,-75,150,150));Pop(4);
    }
    void ModelNeck(ref double x,ref double y,double amount){
        // Keep the original resting jaw/shoulder overlap. Extend only while leaning up.
        double lean=amount*joy*lift;
        y-=Math.Min(2,Math.Max(0,y-86))*lean;
        v[6]+=5*lean;v[25]+=3*lean;v[53]+=lean*(x-v[53])*.22;
    }
    void CoatBody(){
        Point hip=Pt(41),chest=Pt(53);Vector dir=hip-chest;
        double side=dir.X<0?-1:1;
        double angle=Math.Atan2(dir.Y,Math.Max(30,Math.Abs(dir.X)))*180/Math.PI;
        T(hip.X,hip.Y);S(side,1);R(angle*.45);
        A("M-75 -48 Q-42 -61 -22 -39 C-11 -28 6 -29 18 -8 Q-6 -23 -27 -22 L-22 -19 Q-36 -23 -43 -19 Q-58 -19 -75 -48Z","#1BEFE5CB/#05FFF3DE");
        A("M-47 32 C-49 14 -42 -10 -23 -20 Q-10 -27 4 -20 L-3 -19 Q-19 -19 -26 -8 L-23 -10 Q-36 1 -37 18 L-36 15 Q-38 28 -28 38Z","#253D3549/#045B5166");Pop(3);
        FurAt(hip+new Vector(-side*13,-18),angle*side*.54,side*1.14,1.12,false,Pencil?.86:.73);
        double back=EaseIn((Math.Abs(dir.X)-60)/28);
        if(back>.001)FurAt(chest+new Vector(side*4,-21),angle*side*.7,side*.8,.92,false,.52*back);
    }
    void GuardHairs(double upright){
        if(!fineFur)return;
        double opacity=Clamp01(upright+board+knead+weights[1]+nest+stretch+walk);
        if(opacity<.05)return;
        // Follow the actual spine spline; no free-floating hairs on turns.
        c.PushOpacity(opacity);
        for(int j=0;j<11;j++){
            double u=.31+.054*j+.012*Sin(j*2.5);
            Point p=Bez(Pt(3),Pt(5),Pt(7),Pt(9),u);
            Vector dir=Bez(Pt(3),Pt(5),Pt(7),Pt(9),u+.01)-p;
            if(dir.Length<.1)continue;dir.Normalize();Vector n=new Vector(dir.Y,-dir.X);
            for(int k=0;k<3;k++){
                Point a=p+dir*(1.5*k)-n*(1.6+.6*k);
                Point tip=a+dir*(5+1.8*Sin(4*j+k))+n*(3.5+1.7*Sin(j*2.3+k));
                Curve(a,a+dir*2,a+dir*3+n*2,tip,k==0?"#AC776F73":"#9A999192",k==0?.89:.72);
            }
        }Pop();
    }
    void Throat(double upright,Geometry body){
        if(upright<.01)return;
        c.PushClip(body);T(v[53],v[54]);c.PushOpacity(upright);
        c.PushClip(G("M-30 -41 Q-5 -54 22 -41 Q39 -14 30 16 Q21 35 1 43 Q-38 25 -30 -41Z"));
        FurAt(Pt(0,0),0,.57,.72,true,Pencil?.35:.63);
        A("M-19 -9 Q-15 0 -7 2 L-9 -1 Q-5 3 0 4 M17 -11 Q16 -5 11 0 M-25 8 L-21 13 M12 13 L9 18 M-8 22 L-5 25",null,"#61B69C81",.85);Pop(4);
    }    // The outline and mouse hit area share one animated centreline.
    const int Steps=36;
    readonly Point[] tailPath=new Point[Steps+1];
    readonly Vector[] normals=new Vector[Steps+1];
    readonly double[] widths=new double[Steps+1];
    StreamGeometry TailHull(double margin){
        var g=new StreamGeometry{FillRule=FillRule.Nonzero};
        using(var q=g.Open()){
            for(int i=0;i<=Steps;i++){
                Point p=tailPath[i];double r=widths[i]+margin;
                if(i>0){
                    Point prev=tailPath[i-1];Vector dir=p-prev;
                    if(dir.Length<.02)continue;
                    dir.Normalize();Vector n=new Vector(-dir.Y,dir.X);double s=widths[i-1]+margin;
                    q.BeginFigure(prev+n*s,true,true);q.LineTo(prev-n*s,false,false);
                    q.LineTo(p-n*r,false,false);q.LineTo(p+n*r,false,false);
                }
                Vector off=new Vector(r,0);var size=new Size(r,r);
                q.BeginFigure(p+off,true,true);q.ArcTo(p-off,size,0,false,SweepDirection.Clockwise,false,false);
                q.ArcTo(p+off,size,0,false,SweepDirection.Clockwise,false,false);
            }
        }return g;
    }
    static double TailAngle(double u,double a,double b,double c,double d,double e){
        double z=u*4;
        if(z<1)return a+(b-a)*z;
        if(z<2)return b+(c-b)*(z-1);
        if(z<3)return c+(d-c)*(z-2);
        return d+(e-d)*(z-3);
    }
    internal double TailLength {
        get {double length=0;for(int i=1;i<=Steps;i++)length+=(tailPath[i]-tailPath[i-1]).Length;return length;}
    }
    void Train(){
        Point a=Pt(45),b=Pt(47),d=Pt(49),e=Pt(51);
        double hush=Clamp01(rest+nest+curl),alert=Clamp01(play+hunt+anticipate+reach+wind);
        double happy=Clamp01(joy+arch+tailHello*.75),upright=weights[0]+weights[11];
        double sweep=(1-hush)*(.62*Sin(t*1.51)+.38*Sin(t*2.39+.65));
        e.Y-=rush*17;e.X+=facing*12*creep;d.Y+=creep*23;
        double flick=(1-hush)*Math.Pow(Math.Max(0,Sin(t*1.36-.4)),6)*Sin(t*10.4)+hush*.23*Math.Pow(Math.Max(0,Sin(t*.92)),8)*Sin(t*6);
        double tip=11*flick+shiver*24*Sin(t*12)+alert*11*Sin(t*10.6)+walk*6*Sin(step-.8);
        if(tailPhysics){
            d.X+=tailMid*(1-hush);e.X+=tailEnd*(1-hush);
            e.Y+=Math.Abs(tailEnd-tailMid)*.8*(1-hush);
        }
        b.X+=5*sweep;b.Y-=walk*7*Sin(step);
        d.X+=9*sweep+walk*8*Sin(step-.67);d.Y-=15*sweep+13*alert;
        e.X+=10*sweep+tip*.75;
        e.Y+=8*sweep+tip-11*anticipate+6*settle-13*reach;
        // Rotate equal-length links in the seated pose. The last joints follow
        // the base with a delay, rather than stretching a spline to lift the tip.
        double seated=EaseIn((upright-.48)/.52);
        double low=(1-happy)*(1-alert)*(1-shiver)*EaseIn(.5-.64*Math.Cos(t*.86));
        double lift=Clamp01(happy+alert*.42);
        Point joint=a;
        for(int i=0;i<=Steps;i++){
            double u=(double)i/Steps;
            Point p=Bez(a,b,d,e,u);double flow=(1-hush)*Sin(2.14*t-u*4.4)*u*u;
            p.X+=flow*5+u*u*Sin(3.2*t-u*3)*6*happy;
            p.Y+=Math.Sin(Math.PI*u)*u*(8*sweep+tip*.55);
            if(seated>0 && i>0){
                double f=(i-.5)/Steps;
                double wave=Sin(t*2.15+.62*Sin(t*.71)+arousal*.9-3.6*f)+.42*Sin(t*3.1-4.9*f);
                double bend=TailAngle(f,28+11*low-25*lift,-4+8*low-49*lift,
                    -63+19*low-17*lift,-108-36*low+17*lift,-152-58*low+34*lift);
                bend+=wave*(3+f*f*10)+f*f*(flick*29+shiver*47*Sin(t*12-4*f)+alert*17*Sin(t*10-3*f));
                if(tailPhysics)bend+=f*(tailMid+(tailEnd-tailMid)*f)*(1-hush);
                double rad=bend*Math.PI/180;
                double segment=151.2/Steps;
                double dx=Math.Cos(rad)*segment,dy=Sin(rad)*segment;
                if(joint.X+dx>301){dx=301-joint.X;dy=-Math.Sqrt(Math.Max(0,segment*segment-dx*dx));}
                if(joint.Y+dy>269){dy=269-joint.Y;dx=Math.Sqrt(Math.Max(0,segment*segment-dy*dy));}
                joint+=new Vector(dx,dy);
                p+=(joint-p)*seated;
            }
            p.X=Math.Max(19,Math.Min(301,p.X));p.Y=Math.Max(20,Math.Min(269,p.Y));
            if(move==Act.TailWash || move==Act.TailPlay || move==Act.SideSit){
                bool wrap=move==Act.SideSit;
                Point tipAt=wrap?Pt(109,251):move==Act.TailPlay?Pt(218+Sin(7*t)*14,183+16*Sin(7*t+.6)):Pt(152,192+3*Sin(7*t));
                Point curve=Bez(a,wrap?Pt(274,268):Pt(312,258),wrap?Pt(149,265):Pt(280,153),tipAt,u);
                p+=(curve-p)*beat;
            }
            tailPath[i]=p;widths[i]=15.8-4.9*u+1.4*Sin(Math.PI*u)+.7*shiver;
        }
        Vector last=new Vector(0,1);
        for(int i=0;i<=Steps;i++){
            Vector v0=tailPath[Math.Min(Steps,i+1)]-tailPath[Math.Max(0,i-1)];
            if(v0.Length>.15){v0.Normalize();last=new Vector(-v0.Y,v0.X);}normals[i]=last;
        }
        // Union of round tapered spans. Sharp turns cannot invert the inner outline.
        var shape=TailHull(0);
        c.DrawGeometry(B(ink),null,TailHull(line));
        c.DrawGeometry(B(fur),null,shape);c.PushClip(shape);
        double length=TailLength;
        double fromEnd=length;
        int mark=0;
        for(int i=1;i<=Steps;i++){
            double span=(tailPath[i]-tailPath[i-1]).Length;
            fromEnd-=span;
            Point p=tailPath[i];Vector n=normals[i],f=new Vector(n.Y,-n.X);double w=widths[i];
            while(mark<4 && fromEnd<=62-mark*17){
                double target=62-17*mark;mark++;
                if(span<.01 || length-target<8)continue;
                double mix=Clamp01((target-fromEnd)/span);
                p+=(tailPath[i-1]-p)*mix;n+= (normals[i-1]-n)*mix;
                if(n.Length<.1)continue;n.Normalize();f=new Vector(n.Y,-n.X);
                c.PushOpacity(EaseIn((length-target-8)/19));
                Curve(p-n*w-f*3,p-n*4+f*3,p+n*4+f*3,p+n*w-f*2,"#4D463F4C",6.2);
                Curve(p-n*w-f*5,p-n*4,p+n*6,p+n*w-f*4,"#26FFECD3",1.1);
                Pop();
            }
        }
        var hairs=new StreamGeometry();using(var q=hairs.Open()){
        for(int i=2;i<=Steps;i++){
            Point p=tailPath[i];Vector n=normals[i],f=new Vector(n.Y,-n.X);double w=widths[i];
            if((p-tailPath[i-1]).Length<.4)continue;
            for(int j=-3;j<=3;j++){
                Point root=p+n*(j*3.35+1.9*Sin(i+j*3));Point end=root+f*(3.7+2*Sin(3*i+j))+n*(.6*j);
                q.BeginFigure(root,false,false);q.LineTo(end,true,false);
            }
        }}
        c.DrawGeometry(null,P("#2CFCEED7",.72),hairs);
        if(Pencil)Tooth(new Rect(0,0,320,288),.78);Pop();
    }
}
