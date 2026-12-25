using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

sealed partial class Sixteen {
    // The asymmetric coat moves in forearm coordinates, even on a bent arm.
    void Sleeve(Point a,Point e,Vector curve,double patch){
        Vector d=e-a;Point mid=a+d*.60+curve*.72;
        T(mid.X,mid.Y);R(Math.Atan2(d.Y,d.X)*180/Math.PI-90);S(1,Math.Max(.3,d.Length/76));
        if(patch>.001){c.PushOpacity(patch);
            A("M-21 -14 Q-12 -23 -6 -19 L-6 -22 Q5 -20 11 -16 L10 -20 Q18 -18 20 -11 L19 12 Q9 18 2 17 L4 13 Q-3 18 -9 16 L-8 20 L-21 13Z",fur);Pop();}
        if(patch<.999){c.PushOpacity(1-patch);
            // White chest fur runs along the inner seam of a raised sleeve.
            double lift=Math.Max(reach,swat)*Clamp01((d.X+10)/36);
            var seam=new LinearGradientBrush(Colors.Transparent,Colors.White,0);
            seam.MappingMode=BrushMappingMode.Absolute;
            seam.StartPoint=Pt(-39+36*lift,0);seam.EndPoint=Pt(-21+35*lift,0);
            c.PushOpacityMask(seam);
            A("M-28 -102 H28 L27 -32 Q12 -24 6 -29 L7 -26 Q-4 -28 -9 -24 L-8 -27 L-27 -20Z",fur);Pop(2);}
        Pop(3);
    }
    void RollTargets(){
        if(roll<=.001)return;
        double close=followThrough,arc=Sin(Math.PI*roll);
        double x=Math.Max(161,Math.Min(176,toyX)),y=Math.Max(108,Math.Min(136,toyY));
        double left=x-27+5*close,right=Math.Min(186,x+26-15*close);
        double high=y+34-21*close,low=y+56-29*close;
        high=Math.Min(157,high);low=Math.Min(178,low);
        // Clear the cheek on the way up; curl inwards only at the top.
        v[29]+=roll*10;v[30]+=roll*4;
        v[33]-=roll*7;v[34]+=roll*4;
        v[31]+=roll*(left-142)-arc*19;
        v[32]+=roll*(high-134)-arc*37;
        v[35]+=roll*(right-183)+arc*22;
        v[36]+=roll*(low-154);
        // The knees compress alternately. Neither hind paw enters the
        // grasp, even with the mouse all the way past the right edge.
        v[39]+=roll*(2-2*kick)+arc*13;
        v[40]+=roll*(9-20*kick-5*close);
        v[43]+=roll*(4+2*kick)+arc*29;
        v[44]+=roll*(6+21*kick-6*close);
        // Preserve clearance during a change of action, not just at keyframes.
        double clear=Clamp01((roll-.12)/.28);
        // During the turn out of a stalking pose, fold the hind legs under
        // the hip first instead of pushing both wrists back across the face.
        double tuck=Clamp01(hunt*3)*clear;
        v[39]+=tuck*Math.Max(0,211-v[39]);v[43]+=tuck*Math.Max(0,249-v[43]);
        v[35]+=tuck*(179-v[35]);v[31]+=tuck*(143-v[31]);
        v[35]-=clear*Math.Max(0,v[35]+35-v[39]);
        v[31]-=clear*Math.Max(0,v[31]+33-v[35]);
        v[43]+=clear*Math.Max(0,v[39]+36-v[43]);
        v[38]+=roll*4*close;v[42]+=roll*3*close;
    }

    internal void CheckPawClearance(int frame){
        if(roll<.5)return;
        int[] tips={31,35,39,43};
        for(int i=1;i<tips.Length;i++){
            double dx=v[tips[i]]-v[tips[i-1]];
            if(!(dx>=32.99))throw new Exception("Paw separation at frame "+frame+": "+dx);
        }
    }

    // A single tapered silhouette runs from upper arm/thigh to wrist.
    // The projected elbow is independent of the paw, so a held feather
    // doesn't make the limb rotate like a straight rod.
    void FlexLeg(int index,bool rear,bool far,double amount){
        Point a=Pt(index),e=Pt(index+2);
        Vector d=e-a;double len=d.Length;
        if(len<.01)return;
        Vector u=d/len,n=new Vector(-u.Y,u.X);
        double bend=rear?(far?10:11):roll>.001?(far?-13:26):(index==29?-1:1)*(-13);
        bend*=amount*Math.Min(1,len/48);
        double w=rear?(far?18:23):15.5,tip=rear?10.6:10;
        Point elbow=a+d*.53+n*bend;
        Vector wrist=e-elbow;wrist.Normalize();Vector cross=new Vector(-wrist.Y,wrist.X);
        Point b=a+n*w,h=a-n*w;
        var outline=new StreamGeometry();
        using(var path=outline.Open()){
            path.BeginFigure(b,true,true);
            path.BezierTo(b+d*.38+n*bend,elbow+n*(w*.82)+d*.08,e+cross*tip,true,true);
            path.LineTo(e-cross*tip,false,false);
            path.BezierTo(elbow-n*(w*.8)+d*.05,h+d*.35+n*bend,h,true,true);
            path.BezierTo(h-u*w,b-u*w,b,false,true);
        }
        bool dark=far && rear;
        string coat=rear?(dark?"#887B7A/#655963":fur):far && roll>.34?"#F7EDDE/#DBCBBD":white;
        // Merge the open end into the coat. The paw remains fully opaque.
        // Fill first: a translucent shoulder mask must never expose the toy.
        c.DrawGeometry(B(coat),null,outline);
        bool fade=!far;
        if(fade){
            var mask=new LinearGradientBrush(Colors.Transparent,Colors.White,0);
            mask.MappingMode=BrushMappingMode.Absolute;
            mask.StartPoint=a-u*(rear?11:4);mask.EndPoint=a+u*Math.Min(len*.53,rear?21:15);
            c.PushOpacityMask(mask);
        }
        c.DrawGeometry(null,P(ink,line*.93),outline);
        if(fade)Pop();
        c.PushClip(outline);
        if(rear){
            // A continuous sock, not a second oval paw on a folded ankle.
            T(e.X,e.Y);R(Math.Atan2(-wrist.X,wrist.Y)*180/Math.PI);
            S(1,.54+.46*amount);
            A("M-22 -8 Q-9 -21 0 -18 L-2 -15 Q5 -17 22 -12 L22 8 L-22 8Z",far?"#E7D7CA":white);
            Pop(3);
        }
        else {
            double patch=index==29?1-roll:roll;
            Sleeve(a,e,elbow-(a+d*.53),mirror?1-patch:patch);
        }
        Curve(b,elbow+n*(w*.7),e+cross*8,e+cross*5,"#26916A60",4);
        if(Pencil)Tooth(CoatRegion(),.85);
        Pop();
        // Resting feet keep their floor contact; a flexing paw presents
        // a foreshortened sole with all pads clipped to its own contour.
        double open=Clamp01((amount-.12)/.58);
        T(e.X,e.Y);R(Math.Atan2(-wrist.X,wrist.Y)*180/Math.PI);
        double size=rear?1.06:far?.91:1;
        S(size,size*(1+.1*open));
        const string mitten="M-10 -4 C-17 -2 -17 9 -11 12 Q-8 15 -4 14 Q1 17 6 14 C15 14 19 3 10 -4";
        A(mitten,far && roll>.34?"#FFF6EA/#E5D4C7":white,ink,line*.91);
        c.PushClip(G("M-10 -4 Q0 -13 10 -4 C19 3 15 14 6 14 Q1 17 -4 14 Q-8 15 -11 12 C-17 9 -17 -2 -10 -4Z"));
        if(Pencil)Tooth(new Rect(-72,-72,145,145),.65);
        if(!far){
            c.PushOpacity(open);
            A("M-6 2 Q-6 -1 -3 -2 Q0 -6 3 -2 Q8 0 6 3 Q4 5 0 4 Q-5 6 -6 2Z","#D88487");
            O(-8,7,2.7,3.1,"#E99896");O(-1,9,2.8,3.2,"#E58C90");O(6.5,7.7,2.7,3,"#845F69");Pop();
        }else A("M-5 14 L-5 10 M6 14 L5 10",null,"#B5978E",1.1);
        Pop(4);
    }
}

static partial class Test {
    public static void Paws(){
        Directory.CreateDirectory("work/paws");
        var m=new Motion();const double dt=.02;
        for(int i=0;i<345;i++){
            if(i==0 || i==84 || i==322)m.Start(Act.Watch,3);
            if(i==12)m.TouchAt(Spot.Belly,new Point(182,208));
            if(i==105)m.Start(Act.Wand,6,true);
            if(i==191)m.Start(Act.Wand,6);
            if(i==231)m.Start(Act.Roll,7);
            for(int j=0;j<2;j++){
                double f=i+j*.5;
                Point mouse=i<84?new Point(170+94*Math.Sin(f*.12),156+64*Math.Cos(f*.16)):
                    i<105?new Point(150,90):new Point(150+109*Math.Cos((f-110)*.097),146+59*Math.Sin(f*.17));
                m.Sense(dt,mouse,false,false);m.Tick(dt,mouse);
            }
            var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                dc.PushTransform(new ScaleTransform(2,2));m.pet.Paint(dc);dc.Pop();}
            m.pet.CheckPawClearance(i);
            Save(v,640,576,"work/paws/"+i+".png");
        }
    }
}
