using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Sixteen {
    bool Pencil {get{return style==8;}}
    bool Cel {get{return style==7;}}
    static BitmapSource sketch,paper;
    static BitmapSource Pigment(bool head){
        var b=head?sketch:paper;if(b!=null)return b;
        using(var st=Assembly.GetExecutingAssembly().GetManifestResourceStream(head?"sketch.png":"paper.png")){
            var raw=BitmapFrame.Create(st,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            b=new FormatConvertedBitmap(raw,PixelFormats.Pbgra32,null,0);b.Freeze();
        }
        if(head)sketch=b;else paper=b;return b;
    }
    void Tooth(Rect bounds,double opacity){
        if(!Pencil)return;
        c.PushOpacity(opacity*.61);c.DrawImage(Pigment(false),bounds);Pop();
    }
    Geometry BrushEarRim(){
        if(protest<.00001)return G("M-20 -9 Q-13 -13 -1 -26 C6 -33 15 -39 17 -38 C20 -37 20 -21 18 -10 Q17 1 13 13 L-17 3Z");
        // Round the folded tip and bow out the cartilage at the cheek. The
        // same moving curve clips the inner tufts and the pencil texture.
        double f=.64*Clamp01(protest);
        var rim=new StreamGeometry();
        using(var path=rim.Open()){
            path.BeginFigure(Pt(-20,-9),true,true);
            path.QuadraticBezierTo(Pt(-13-3*f,-13-7*f),Pt(-1-2*f,-26-3*f),true,false);
            path.BezierTo(Pt(6-3*f,-33-2*f),Pt(15-5*f,-39-2*f),Pt(17-1.6*f,-38),true,false);
            path.BezierTo(Pt(20+2*f,-37+3*f),Pt(20+4*f,-21-2*f),Pt(18+3*f,-10),true,false);
            path.QuadraticBezierTo(Pt(17+3*f,1),Pt(13,13),true,false);
            path.LineTo(Pt(-17,3),true,false);
        }
        return rim;
    }
    Geometry RoundedPinna(double amount){
        double a=EaseIn(amount);var g=new StreamGeometry();
        using(var q=g.Open()){
            q.BeginFigure(Pt(-20,-9),true,true);
            q.QuadraticBezierTo(Pt(-13,-13),Pt(-1,-26),true,false);
            q.BezierTo(Pt(6-a,-33-3*a),Pt(15-2*a,-39-2*a),Pt(17+a,-38+a),true,false);
            q.BezierTo(Pt(20+3*a,-37+6*a),Pt(20+2*a,-21),Pt(18,-10),true,false);
            q.QuadraticBezierTo(Pt(17,1),Pt(13,13),true,false);q.LineTo(Pt(-17,3),true,false);
        }return g;
    }
    // Both roots move around the skull. The near ear overlaps the crown;
    // the far one foreshortens and is occluded by the forehead.
    void BrushEar(int side,bool foreground=false){
        double e=EarYaw(side)*side,near=Clamp01(-e),away=Clamp01(e);
        Point root=EarBase(side);
        S(side,1);T(root.X,root.Y);
        // Foreshortening and ear opening are independent: turning away
        // exposes the back of the pinna, not a smaller copy of the front.
        S(1-.34*away-.038*near,1-.30*away-.135*away*away+.054*near);
        double flick=Math.Pow(Math.Max(0,Sin(1.63*t+side*2.7)),54)*14;
        double swivel=-22*near+away*(7+13*Clamp01(pitch))-6*shock;
        double listen=side*(side<0?aimL:aimR);

        EarPose(side,swivel+flick+(side<0?earL:earR)+side*.8+listen*(listen>0?12:3)+17*doubtful*(side<0?1:.08)+14*rest+joy*(24*(1-near)+5*away)-2*curious-4*hunt+7*lazy);
        if(foreground){
            c.PushOpacity(EaseIn((near-.12)/.43));c.PushOpacityMask(earFade);
        }
        var rim=near>.01 && protest<.01?RoundedPinna(near):BrushEarRim();
        c.DrawGeometry(B(fur),P(ink,line),rim);c.PushClip(rim);
        c.PushTransform(new MatrixTransform(1-.10*near-.24*away,.06*near,-.065*near,1,-2*near,0));
        EarOpening();
        A("M-13 -10 Q1 -25 16 -34 Q19 -20 12 3 L-8 -3Z",Cel?"#9E6964/#CF8678/#F4BA9D":"#885D51/#C48C78/#E9B697");
        A("M-12 -9 Q2 -25 16 -34 Q10 -24 9 -15 L15 -18 Q12 -10 1 -3Z",Cel?"#794F52":"#916056");
        A("M-15 -6 Q-5 -15 5 -19 L2 -15 Q10 -19 15 -19 Q8 -17 4 -12 L13 -14 Q10 -10 2 -7 L12 -8 L4 -3Z",Cel?"#FAE2C8":"#EFD0B5");
        A("M-9 -9 Q-3 -18 13 -25 M-5 -10 Q4 -18 16 -18 M-4 -9 Q4 -13 14 -11 M-1 -6 L12 -7",null,"#DBFFECD0",.68);
        Pop(3);
        if(near>.001){
            c.PushClip(rim);c.PushOpacity(Clamp01(near*1.32));
            A("M-17 -5 L-8 -16 Q6 -30 16 -37 Q11 -26 12 -12 L15 -15 L10 -5 L15 -7 L9 2 H-16Z","#8F6555/#674942/#44383B");
            A("M-14 -4 Q-7 -14 11 -24 L5 -18 Q10 -21 15 -20 L5 -14 L10 -14 Q3 -8 0 -5 L7 -7 L1 0Z","#9BC3AC95");
            A("M-11 -7 L3 -18 M-6 -6 Q3 -15 10 -16 M-3 -5 L9 -11 M3 -3 L12 -6",null,"#DDD7C0A8",.67);
            Pop(2);
        }
        if(protest>.001){
            c.PushOpacity(Clamp01(protest));
            A("M-8 -23 Q2 -37 15 -37 Q3 -32 -8 -19Z","#4FF6D7BC");
            A("M19 -28 Q21 -11 9 -9 L12 -13 Q8 -10 3 -12 Q19 -14 19 -28Z","#63544348");
            Pop();
        }
        if(Pencil){Tooth(new Rect(-43,-58,83,90),1);A("M14 -35 Q3 -28 -5 -18 M16 -30 Q10 -28 0 -19 M16 -26 Q7 -24 2 -19 M16 -21 Q11 -22 5 -18 M16 -37 L15 -39 M18 -32 L19 -35",null,"#ADFFD8AC",.61);}
        if(away>.001){c.PushOpacity(away);c.DrawGeometry(B("#45514253"),null,rim);Pop();}
        if(foreground)Pop(2);Pop(5);
    }
    static readonly Brush earFade=new LinearGradientBrush(Colors.White,Colors.Transparent,90){MappingMode=BrushMappingMode.Absolute,StartPoint=new Point(0,-9),EndPoint=new Point(0,5)};
    // The bridge and nose travel at different depths during a sideways glance.
    double HeadShift {get{return profile*25.4+(1-SideView)*(.8*lookX+1.5*turn+1.1*faceTurn);}}
    double HeadRise {get{return lookY*.74-joy*2.6-lift*1.1+1.7*protest+pitch*5.3-Depth*1.3;}}
    double SnoutShift {get{return profile*(10.5+5.1*Depth)+turn*(1-SideView);}}
    double MuzzleRise {get{return HeadRise-1.4*joy-1.7*Depth;}}
    void BrushEye(int side){
        // Independent lids close on a shared arc. The inner corner remains lower than the outer canthus.
        double far=Clamp01(side*turn*curious),near=Clamp01(-side*turn*curious);
        double away=Clamp01(profile*side),hide=EaseIn((away-.55)/.29);
        if(hide>.9999)return;
        S(side,1);T(20.3-far*1.1-(side*profile<0?10.8:5.55)*Depth+hide*6.2,away*.8);
        S((1-.09*far+.024*near)*(1-.26*away-.15*Depth)*(1-.34*hide),1-.13*away-.07*Math.Abs(pitch)-.16*hide);
        c.PushOpacity(1-EaseIn((hide-.39)/.61));
        double sleepy=Clamp01(lazy+.56*loaf),content=Clamp01(joy*1.35);
        double intent=Clamp01(.12*curious+.55*react+.75*play+.25*wind);
        double cross=Clamp01(.74*smug*(1-lazy)+.74*protest+.35*hunt+.3*doubtful);
        double shut=Clamp01(Math.Max(blink*(1-wink*(side<0?.93:0)), Math.Max(rest*1.24,Math.Max(joy*(.995+.04*side*turn),lick*.72))));
        double open=Clamp01(1-.66*smug-.15*doubtful*(side<0?1:.12)-.47*sleepy-.34*protest+.14*hunt+.12*intent-.17*curious-.074*far)*(1-shut);
        double baseY=2.3+2.6*sleepy+.81*doubtful*side+.47*joy*Sin(t*3);
        double liftOuter=(1-shut)*(2.8+1.4*cross-2*sleepy-1.6*intent);
        double curve=4.4*shut+1.5*rest-4.1*content;
        Point a=Pt(-10.2,baseY+(1-shut)*(3.1-1.5*intent)),b=Pt(10.2,baseY-liftOuter-1);
        double top=baseY+curve-(14.8+intent*2.3)*open;
        Point h=Pt(-9.1,top+2.8*cross+1.8*sleepy),k=Pt(7.5,top-1.65*open+1.2*cross+1.9*sleepy);
        Point l=Pt(10.3,baseY+curve+open*(9.5+intent)),m=Pt(-4.6,baseY+curve+open*(10.5+intent));
        // On contact, eyelids settle to a soft oblique slit, not a symbol-like smile.
        if(content>0){
            double w=content*shut,mid=.38*side*turn;
            a+=w*(Pt(-9.6,2.1+mid)-a); b+=w*(Pt(10.3,.46)-b);
            h+=w*(Pt(-5.4,2.8-9*open)-h); k+=w*(Pt(5,2.72-8.8*open)-k);
            l+=w*(Pt(5,3.05+9*open)-l);m+=w*(Pt(-5,3.2+9.1*open)-m);
        }
        if(open>.057){
            var g=new StreamGeometry();using(var f=g.Open()){
                f.BeginFigure(a,true,true);f.BezierTo(h,k,b,true,false);f.BezierTo(l,m,a,true,false);}
            c.DrawGeometry(B(Pencil?"#562F20/#A0582E/#C77839/#F3B960":"#643832/#AE5127/#D88130/#FAC366"),P(dark,Pencil?1.13:1.55),g);c.PushClip(g);
            double px=side*gazeX*(3.1-.78*curious)-.12,py=gazeY*2.15-.46+2.5*(1-open)+.69*curious;
            double pupil=arousal*1.08+(Cel?4.75:4.42)+.45*focus+intent*1.55+2.24*hunt-1.32*smug*(1-hunt)-.6*protest;
            if(!Pencil){A("M-10 -7 Q-5 -1 0 -2 Q7 -2 12 -5 L12 -12 H-12Z","#57341F2E");A("M-8 5 Q-2 10 7 5 Q3 12 -8 9Z","#FFBD57");}
            else {for(int j=0;j<39;j++){
                double r=2*j*Math.PI/39,dx=Math.Cos(r),dy=Sin(r);L(dx*9.5,dy*9.3,dx*(6+Sin(11*j)),dy*6.8,j%3==0?"#87FFCB78":"#5E834122",.44);}
                Tooth(new Rect(-27,-27,54,54),.85);}
            O(px,py,pupil,6.14+intent*1.63+1.2*hunt,"#1B1C26/#30252A");
            O(px+side*.45,py-3.1,pupil*.74,1.52,"#39557784");O(px-2.46*side,py-2.4,Cel?1.48:1.06,Cel?1.5:1.04,"#FFFDF1");
            if(Cel)O(px+side*3.45,py+3.57,.82,.79,"#FFF5B8");Pop();
            c.PushOpacity(open);Curve(a,Pt(-10.45,6.6),Pt(-10.4,7.2),Pt(-10.8,8.35),dark,1.08);Pop();
        }
        Curve(a,h,k,b,dark,(Cel?1.91:1.53)-.14*shut);
        if(content>.1){c.PushOpacity(.28*content);Curve(a+new Vector(1,1.85),h+new Vector(1,2.2),k+new Vector(-1,1.6),b+new Vector(-1,1),"#F6E2C7",.72);Pop();}
        if(Cel){c.PushOpacity(open);Curve(b,Pt(11,b.Y+.1),Pt(12.1,b.Y-.8),Pt(13,b.Y-2.4),dark,1.16);Pop();}
        else if(Pencil){Curve(a+new Vector(.5,-.4),h+new Vector(.4,-1.7),k+new Vector(-.6,.4),b+new Vector(.7,-.85),"#8F583D34",.63);}
        Pop(4);
    }
    void BrushFace(){
        BrushEar(-1);BrushEar(1);
        // A flatter crown, upright temples, cheek break and broad, short chin.
        const string jaw="M46 -21 C46 -11 49 -6 48 4 L49 3 L48 11 L50 9 Q49 17 42 23 L43 23 C39 28 34 31 27 34 L28 35 Q21 39 15 41 Q9 44 1 44.6 Q-9 44.8 -16 41 L-28 35 L-27 34 Q-39 29 -43 22 L-42 23 Q-49 17 -50 9 L-48 11 L-48 3 L-47 4 Q-48 -8 -46 -21";
        const string crown=" Q-38 -37 -21 -41 Q-16 -42 -8 -42 L-9 -43.65 Q-4 -42 4 -42 L3 -42.85 Q9 -42 20 -42 Q36 -39 46 -21Z";
        string face=jaw+crown;
        var shell=HeadShape(face,true);c.DrawGeometry(B(fur),null,shell);c.PushClip(shell);
        if(Cel){
            A("M-46 -7 Q-42 -19 -36 -22 L-37 -18 Q-31 -26 -24 -28 L-26 -24 Q-10 -35 7 -34 L2 -36 Q22 -34 39 -26 L34 -36 L-9 -58 L-43 -38Z","#98999D");
            A("M-57 -8 Q-46 -6 -37 9 L-40 2 Q-34 7 -26 10 L-30 6 Q-12 15 13 11 Q28 6 36 -6 L34 0 Q44 -10 44 -26 L58 -35 L59 54 L-60 53Z","#686774");
        }else{
            A("M-46 -25 Q-25 -53 20 -40 Q-8 -43 -23 -25 L-23 -28 Q-33 -15 -45 -5Z","#36FFD8AC");
            A("M28 -40 Q58 6 21 29 L16 46 L60 42 L61 -32Z","#4165545D");
        }
        double dx=HeadShift,dy=HeadRise;
        T(dx,dy);
        for(int i=-1;i<=1;i+=2){S(i,1);
            A("M4 -44 Q7 -37 6 -29 Q11 -36 12 -44 M17 -44 L16 -31 L24 -42 M52 -13 Q46 -5 35 -6 Q42 -2 53 -4 M52 1 L36 6 L54 8 M50 10 L33 14 L47 16Z",Cel?"#5053596A":"#4B55444A");
            if(Pencil){A("M-1 -41 L4 -25 L6 -32 L8 -22 L13 -39 M42 -12 Q38 -8 34 -3 L51 -9 L56 -16Z","#1C63454A");
                A("M12 -22 L16 -31 M13 -21 L19 -30 M16 -20 L18 -23 M21 -22 L24 -26 M28 -15 L34 -24 M32 -12 L37 -16 M37 -9 L45 -14 M37 3 L47 1 M35 7 L42 6 M33 8 L36 9 M28 11 L36 15 M32 15 L42 21",null,"#3DFFDFBB",.56);
                O(32,13,7.6,3.8,"#12F18B67");}
            A("M7 -10 Q10 -19 22 -21 L19 -19 Q27 -19 32 -14 Q20 -21 7 -10Z",Cel?"#2E686C7A":"#5D715659");
            A("M11 -16 L15 -22 M15 -17 L20 -23 M34 -13 L42 -18 M35 10 L44 9 M35 13 L41 13",null,"#54EEDAC0",.61);Pop();}
        const string blaze="M-90 42 Q-58 30 -35 22 L-37 24 Q-23 21 -20 13 L-20 16 Q-15 10 -12 9 L-12 11 Q-9 5 -8 -3 L-8 -1 L-5 -10 L-5 -6 Q-2 -10 -3 -20 L-1 -14 L0 -18 Q0 -11 4 -7 L4 -10 Q8 -6 9 4 L10 2 L11 10 L13 9 L18 14 L18 12 Q23 19 29 20 L28 18 Q58 30 90 42 L95 61 L-95 61Z";
        // The white nose stripe follows the bridge. The white cheeks expand
        // on the near side, ending under the ear instead of a vertical cut.
        T(SnoutShift*.67,-Depth);S(1-.09*Depth,1);A(blaze,white);
        A("M-89 44 Q-43 28 -22 29 L-24 31 Q-17 33 -11 30 Q1 36 11 31 L10 33 Q22 35 33 29 L31 32 Q51 29 89 44 L90 60 H-90Z",Cel?"#F0E2D3":"#4ABA876F");
        Pop(2);ChinPatch();
        if(Pencil){A("M-42 23 L-34 20 M-39 25 L-31 22 M-32 25 L-25 20 M-26 24 L-21 17 M-24 24 L-20 19 M-16 16 L-12 10 M-10 10 L-8 3 M-7 0 L-5 -9 M-2 -7 L-3 -17 M0 -10 L1 -15 M3 -5 L4 -9 M8 5 L7 -3 M11 10 L10 4 M20 17 L18 11 M25 21 L22 15 M30 23 L25 17 M36 24 L30 19 M41 24 L37 21 M5 39 L8 44 M-5 39 L-8 42 M-1 40 L-1 45",null,"#B7FFF2D6",.71);}
        Pop();if(Pencil){c.PushOpacity(.88);c.DrawImage(Pigment(true),new Rect(-60,-60,120,120));Pop();}Pop();
        // Keep the near cheek and blush inside the silhouette on a three-quarter turn.
        c.PushClip(shell);T(HeadShift+SnoutShift,MuzzleRise);
        for(int i=-1;i<=1;i+=2){S(i,1);
            A("M0 24 C6 15 19 16 24 24 Q32 35 13 38.6 Q5 39 0 33Z",Cel?"#FFFCED/#FFF8E9/#F8EEDD":"#42FFFBDE/#79FFFCED/#51E6BD96");
            Pop();}
        Pop(2);
        // On her right cheek, the grey chin curves up behind the whisker pad.
        double patch=EaseIn(((mirror?-profile:profile)-.18)/.72);
        if(patch>.001){c.PushClip(shell);c.PushOpacity(patch);S(mirror?-1:1,1);
            A("M-11 28 Q-6 31 2 31 L0 29 Q9 33 14 33 L13 32 Q23 36 28 34 Q25 39 29 44 L22 48 Q9 45 1 41 L3 41 Q-7 37 -11 28Z",Cel?"#676472":"#70676A");
            A("M-8 30 L-4 34 M-3 33 L0 36 M5 35 L8 38 M12 36 L16 38",null,"#80F2D4B4",.58);Pop(3);}
        c.DrawGeometry(null,P(ink,line),HeadShape(jaw,false));T(-profile*3,0);S(1-.19*Depth,1);A("M-22 -41 Q-16 -42 -8 -42 L-9 -43.65 Q-4 -42 4 -42 L3 -42.85 Q9 -42 21 -42",null,ink,line*.91);Pop(2);
        if(Pencil){c.PushOpacity(1-EaseIn(SideView*2.7));A("M-46.3 -19 Q-48 -4 -47.8 2 M-48 7 Q-50 13 -43 19 M-41 25 L-35 30 M-27 36 Q-15 41 -10 45 M-8 45 Q-3 47 7 46 M15 42 L25 37 M34 31 Q39 29 43 25 M46 21 L50 13 M49 2 L47 -14",null,"#AA73564C",.52);Pop();}
        if(EarYaw(-1)>.12)BrushEar(-1,true);if(EarYaw(1)<-.12)BrushEar(1,true);
        c.PushClip(shell);T(dx,dy);BrushEye(-1);BrushEye(1);Pop(2);
        T(dx,dy);T(SnoutShift,MuzzleRise-HeadRise);
        for(int i=-1;i<=1;i+=2){S(i,1);

            S(1-.81*Depth*(i*profile>0?1:.04),1);
            for(int j=0;j<3;j++)O(10+j*3.65,26+(j%2)*2.1,.55,.49,"#B99F8E");
            double s=3*dream*Sin(t*21+i)+6*joy+4*hunt-4*protest;
            for(int j=0;j<(Pencil?5:3);j++){
                Curve(Pt(14+j*.8,24+1.36*j),Pt(30,23+2*j),Pt(54,21+4.4*j-s),Pt(66-2*j,15+8.8*j-s),Pencil?"#E3FFF6DC":"#FFF9E6",(Pencil?.62:.91)-.05*j);}
            double corners=2.35-.98*joy-.2*curious+2.2*protest+.77*smug+.4*hunt;
            Curve(Pt(0,32.15),Pt(1.5,34.2),Pt(3.65,34.4+corners*.52),Pt(5.65-.4*joy,32.98+corners),Pencil?"#835746":"#644441",Cel?1.24:.94);Pop(2);}
        S(1-.33*Depth,1);L(0,24,0,32.4,"#9D5A49",1.15);
        A("M-8.1 21 Q-4 22.8 -3 21 L6.9 21 Q6 23.7 3.5 24 L.4 28.1 Q-2 27.1 -3.4 24 Q-6 23 -8.1 21Z","#E5987E/#B56355");
        A("M-8 21 Q-6 22 -4.3 22 Q-4.4 19.5 -1 20.45 Q1 21.3 2 20.1 Q5 20 4.2 22 Q6 23 7.8 21 Q7 23 4 23.6 Q2.5 24.7 1.5 24.3 L.4 26.4 L-.7 25.2 L-2 25.5 L-2.7 23.8 Q-6 23.5 -8 21Z",dark);
        if(lick>.07||yawn>.05){T(.5,32);S(.85,Math.Max(lick,yawn));A("M-4 2 Q-1 0 4 2 C5 9 -6 9 -4 2Z","#F6A199","#AC6360",.85);Pop(2);}Pop(3);
    }
}
