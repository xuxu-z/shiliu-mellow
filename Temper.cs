using System;
using System.Windows;
using System.Windows.Media;

enum Spot { None, Ear, Brow, Cheek, Chin, Nose, Paw, Back, Tail, Belly }
sealed partial class Motion {
    // Short-term mood above a learned baseline. Small signals fade over seconds, not at the next pose change.
    public double bond,grudge,energy=1,excitement,idle,wake;

    public Spot contact;
    double zoneTravel,zoneDelay;
    Spot lastZone;
    public void Remember(double dt){
        idle+=dt;wake=Math.Max(0,wake-dt);
        grudge=Math.Max(0,grudge-dt*.017);bond=Math.Max(baseline,bond-dt*.004);
        bool play=action==Act.Wand || action==Act.Roll || action==Act.Bunny || action==Act.Ambush || action==Act.Chase;
        bool sleeping=Asleep;
        energy=Unit(energy+dt*(sleeping?.065:play?-.039:action==Act.Walk?-.009:.002));
        excitement=Unit(excitement+dt*(play?.19:sleeping?-.3:-.044));
        if(Touching && quiet<.2){idle=0;bond=Unit(bond+dt*.19);grudge=Math.Max(0,grudge-dt*.17);}
        if(action==Act.Lift || (action==Act.Wand && follow))idle=0;
        if(sleeping)wake=3.7;
        pet.shiver=Smooth(pet.shiver,action==Act.Tail?1:0,dt,10);
        pet.arch=Smooth(pet.arch,action==Act.Arch?1:0,dt,7);
        pet.offended=Smooth(pet.offended,action==Act.Sulk?1:0,dt,8);
        pet.hug=Smooth(pet.hug,action==Act.Bunny?1:0,dt,9);
        pet.earTap=Smooth(pet.earTap,action==Act.Flick?Key(age,0,0,.1,1,.21,.08,.32,.82,.52,0):0,dt,26);
    }
    public void ReleaseLift(){
        landing=.65;
        grudge=Unit(grudge+.55);idle=0;bond=Unit(bond-.12);
        if(grudge>.82)Start(Act.Sulk,3.8);else Start(Act.Squint,2.2);
    }
    public void TouchAt(Spot spot,Point q){
        idle=0;contact=spot;zoneTravel=0;zoneDelay=.56;
        pet.touchSide=q.X<pet.Face.X?-1:1;
        if(Asleep && pet.t-lastSleepTap>1.8){lastSleepTap=pet.t;dreamTouch=1;return;}
        if(Asleep){Start(Act.Drowsy,1.14);wake=4;return;}
        if(action==Act.Sulk){grudge*=.6;Start(Act.Squint,1.2);return;}
        if(spot==Spot.Tail && q.X<246){tailRoot=1;Start(Act.Arch,1.7);return;}
        switch(spot){
            case Spot.Ear:Start(Act.Flick,1.03);break;
            case Spot.Nose:Start(Act.Boop,.96);break;
            case Spot.Paw:pet.touchSide=q.X<127?-1:1;Start(Act.Paw,1.24);break;
            case Spot.Back:Start(Act.Arch,1.89);bond=Unit(bond+.11);break;
            case Spot.Tail:Start(Act.Tail,1.68);grudge=Unit(grudge+.12);break;
            case Spot.Belly:Start(Act.Bunny,2.86,true);break;
            default:Touch(spot==Spot.Chin);break;
        }
    }
    void Zone(double dt,Point q,double travel,bool enabled){
        zoneDelay-=dt;
        if(!enabled || !Ready || zoneDelay>0 || swingTime<.62){zoneTravel=0;return;}
        Spot z=pet.Part(q);
        if(lastZone!=z)zoneTravel=0;lastZone=z;
        if(z==Spot.Ear && q.Y>pet.Face.Y-42){zoneTravel=0;return;}
        if(z==Spot.Ear || z==Spot.Back || z==Spot.Tail || z==Spot.Paw || z==Spot.Belly){
            zoneTravel=travel<1050*dt?Math.Max(0,zoneTravel+Math.Min(travel,270*dt)-dt*18):0;
            if(zoneTravel>(z==Spot.Belly?48:24))TouchAt(z,q);
        }
    }
    public void Tap(Point q){
        lead=q.X<126?-1:1;locked=new Point(Bound(q.X,30,236),Bound(q.Y,124,231));
        committed=true;checkedHit=caught=false;swingTime=0;cooldown=.9;tease=0;
    }
}

sealed partial class Sixteen {
    public double arch,shiver,earTap,touchSide=1,offended,hug,bite;
    public bool carrying,soliciting;
    static readonly DrawingGroup gift=GiftImage();
    static DrawingGroup GiftImage(){var g=new DrawingGroup();using(var dc=g.Open())MouseSprite.DrawMouse(dc,1);g.Freeze();return g;}
    public bool worldHunt,mirror;

    double headAngle,headScale=1;
    public Point Mouth {get{
        double r=headAngle*Math.PI/180,dx=HeadShift+SnoutShift,dy=33+MuzzleRise;
        return Face+new Vector((dx*Math.Cos(r)-dy*Sin(r))*headScale,(dx*Sin(r)+dy*Math.Cos(r))*headScale);
    }}
    public Spot Part(Point q){
        if(mirror)q.X=320-q.X;
        Vector d=q-Face;double r=headAngle*Math.PI/180;
        double x=(d.X*Math.Cos(r)+d.Y*Sin(r))/headScale,y=(d.Y*Math.Cos(r)-d.X*Sin(r))/headScale;
        if(y< -27 && y> -77){
            for(int side=-1;side<=1;side+=2){Point root=EarBase(side);
                if(y<=root.Y-1 && Math.Abs(x*side-root.X-6)<22)return Spot.Ear;}
        }
        if(Math.Abs(x-HeadShift-SnoutShift)<10 && Math.Abs(y-23-MuzzleRise)<7)return Spot.Nose;
        if(Math.Abs(x-.78*(HeadShift+SnoutShift))<39-13*SideView && y-MuzzleRise>27 && y-MuzzleRise<68)return Spot.Chin;
        if(Math.Abs(x)<53 && y>=-43 && y<=31)return Math.Abs(x)>19 && y>1?Spot.Cheek:Spot.Brow;
        if((q-Pt(31)).Length<22 || (q-Pt(35)).Length<22)return Spot.Paw;
        if(roll>.5 && (q-Pt(53)).Length<65)return Spot.Belly;
        for(int i=7;i<=Steps;i++)if(widths[i]>0 && (q-tailPath[i]).Length<widths[i]+4)return Spot.Tail;
        if(q.X>153 && q.X<244 && q.Y>104 && q.Y<188)return Spot.Back;
        if(q.X>147 && q.X<229 && q.Y>=188 && q.Y<246)return Spot.Belly;
        return Spot.None;
    }
    void DrawGift(){
        if(!carrying)return;
        Point u=Mouth;T(u.X,u.Y+10);R(6*Sin(2*step)*walk);c.DrawDrawing(gift);Pop(2);
    }
    void TurnAway(){
        // A separate rear silhouette, including the backs of both ears.
        O(160,265,101,8,"#18372A40");
        T(145+4*Sin(t*2),100);R(3*Sin(3*t));
        for(int i=-1;i<=1;i+=2){S(i,1);T(32,-26);R(15+5*Sin(4*t+i));
            A("M-20 -6 Q-2 -29 15 -38 C24 -41 21 -10 15 13Z",fur,ink,line);
            A("M0 -19 Q8 -29 16 -34 L11 -23 L9 -25 L6 -18Z","#38FFE4CD");Pop(3);}
        const string nape="M-48 3 Q-50 -40 0 -43 Q49 -41 49 1 L51 12 L48 10 Q44 34 8 43 Q-38 39 -48 12 L-51 14Z";
        A(nape,fur,ink,line);c.PushClip(G(nape));Tooth(new Rect(-60,-60,120,125),.95);Pop();
        A("M-21 -31 L-16 -23 M-12 -35 L-7 -26 M10 -36 L6 -25 M18 -33 L14 -24 M-41 -1 L-32 6 M33 8 L42 1",null,"#49706161",3);Pop(2);
        const string rump="M112 123 Q92 148 90 177 C62 202 63 254 109 261 Q154 270 207 258 C237 252 239 203 207 176 Q191 142 175 122 Q143 142 112 123Z";
        A(rump,fur,ink,line);c.PushClip(G(rump));Tooth(new Rect(57,96,189,190),.94);Pop();
        A("M89 217 Q87 192 108 185 M204 195 Q219 203 216 226 M118 144 L126 149 L125 144 L136 151 M117 159 L127 166 M172 149 L181 144",null,"#72665557",1.55);
        Point a=Pt(158,223),b=Pt(209,265),d=Pt(279,266),e=Pt(267+11*Sin(5*t),191+19*Sin(7*t));
        Curve(a,b,d,e,ink,30+line);Curve(a,b,d,e,fur,29);
        Curve(a+new Vector(0,-5),b+new Vector(0,-6),d+new Vector(-7,0),e+new Vector(-4,1),"#3BF6E1CC",4);
        if(t%2.1<.73)A("M201 82 L214 75 M203 91 L220 89",null,"#F39272",3);
    }
}
