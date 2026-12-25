using System;
using System.Windows;
using System.Windows.Media;

sealed partial class Motion {
    Point lastMouse,aim,locked;
    bool sampled,committed,checkedHit,caught;
    double chinTravel,headTravel,tease,quiet,affection,strokeSpeed,lean;
    double swingTime=10,cooldown,away=10,rewardAfter;
    int lead;
    public bool Touching {get{return follow && (action==Act.Pat || action==Act.Rub);}}
    public bool AtChin(Point q){if(Math.Abs(pet.profile)>.32)return pet.Part(q)==Spot.Chin;Vector d=q-pet.Face;return Math.Abs(d.X)<45 && d.Y>=17 && d.Y<69;}
    public void Touch(bool chin){
        Start(chin?Act.Rub:Act.Pat,1.1,true);quiet=0;affection=Math.Max(.26,affection);
        headTravel=chinTravel=tease=0;
    }
    public bool AskAgain(){
        if(!Touching || affection<.53)return false;
        Start(Act.Ask,1.65);return true;
    }
    static double Bound(double value,double low,double high){return Math.Max(low,Math.Min(high,value));}
    internal static double WandFloor(double x){return 98+68*Ease((99-Math.Abs(x-124))/54);}
    bool Ready { get {return action==Act.Watch || action==Act.Squint || action==Act.Listen || action==Act.Drowsy || action==Act.Alert || action==Act.Ask || action==Act.Nuzzle || action==Act.Knead;} }
    // Input is in pet coordinates, independent of screen DPI and window scale.
    public void Sense(double dt,Point q,bool down,bool allowHover){
        var p=pet;
        Vector delta=sampled?q-lastMouse:new Vector();lastMouse=q;sampled=true;
        // Compare velocities in pet units/second; accumulate distance, not samples.
        double travel=delta.Length,speed=travel/Math.Max(.001,dt);bool stroke=speed>10.5 && speed<1230;
        Vector d=q-p.Face;bool chin=AtChin(q),head=Math.Abs(d.X)<49 && d.Y<17 && d.Y>-52;
        EyeContact(dt,q,allowHover && !down,speed);
        if((allowHover || down) && !Asleep && (Ready || Touching || action==Act.Arch))Stroke(dt,q,delta,travel);
        Zone(dt,q,travel,allowHover && !down);
        bool wand=action==Act.Wand && follow;
        if(allowHover && (Ready || Touching) && !down && swingTime>.5){
            // Require travel inside a small zone; one fast pass is not a pet.
            headTravel=head && d.Y>-42 && action!=Act.Pat && d.Y<7 && speed<1230?Math.Max(0,headTravel+Math.Min(travel,300*dt)-dt*19):0;
            chinTravel=chin && action!=Act.Rub && speed<1230?Math.Max(0,chinTravel+Math.Min(travel,300*dt)-dt*19):0;
            if(chinTravel>16 || headTravel>22){p.touchSide=q.X<p.Face.X?-1:1;contact=chinTravel>16?Spot.Chin:pet.Part(q);Touch(chinTravel>16);}
        }else headTravel=chinTravel=0;
        if(Touching){
            bool rub=action==Act.Rub;
            bool inside=Math.Abs(d.X)<62 && (rub?d.Y>3 && d.Y<91:d.Y>-68 && d.Y<38);
            bool active=down || (inside && stroke && allowHover);
            quiet=active?0:quiet+dt;
            if(active)duration=age+.72;
            strokeSpeed=Smooth(strokeSpeed,active && stroke?Unit(speed/178):0,dt,10);
            if(inside || down)lean=Smooth(lean,Signed((q.X-(rub?132:120))/39),dt,10);
            affection=Unit(affection+dt*(active?.36+strokeSpeed*1.12:-.24));
            if(affection>.86 && active && p.t>rewardAfter){p.heartAt=p.t;rewardAfter=p.t+2.3;}
        }else{
            affection=Math.Max(0,affection-dt*.42);strokeSpeed=0;
        }
        // Play in response to a moving target, not a metronome. Once the paw
        // launches it can no longer home in on a retreating cursor.
        if(!p.gripping)swingTime+=dt;
        cooldown-=dt;
        bool free=allowHover && Ready && !down;
        bool zone=free && q.Y>104 && q.Y<246 && ((q.X>22 && q.X<79)||(q.X>178 && q.X<259));
        if(wand || zone){
            if(wand){
                double x=Bound(q.X,47,260);
                double floor=WandFloor(x);
                aim=new Point(x,Bound(q.Y,floor,220));
                if(caught && swingTime<.47)aim=locked;
                if(speed>30 && q.X>-10 && q.X<330 && q.Y>0 && q.Y<300)duration=Math.Max(duration,age+3);
            }else aim=q;
            if(swingTime>.6 && cooldown<=0){
                double motion=wand?(aim-new Point(p.toyX,p.toyY)).Length*30*dt:speed<1620?travel:0;
                tease=Math.Max(0,tease+Math.Min(420*dt,motion)-dt*32);
                if(tease>(wand?13:33) || (wand && age<.25 && age>.14 && swingTime>1)){
                    lead=aim.X<126?-1:1;swingTime=0;committed=checkedHit=caught=false;
                    cooldown=wand?.68:.78;tease=0;
                    if(!wand)Start(Act.Watch,2);
                }
            }
        }else tease=0;
        if(!wand && !free && !((action==Act.Watch || action==Act.Nuzzle) && committed))swingTime=10;
        if(swingTime<.6){
            Point target=wand?new Point(p.toyX,p.toyY):q;
            if(!committed){
                locked=new Point(lead<0?Bound(target.X,27,118):Bound(target.X,137,244),Bound(target.Y,117,231));
                committed=swingTime>=.13;
            }
            if(!p.featherGame && !checkedHit && swingTime>=.28){
                checkedHit=true;
                Point shoulder=lead<0?new Point(111,176):new Point(151,172);
                caught=(target-locked).Length<24 && (target-shoulder).Length<106;
                if(caught){idle=0;p.hitAt=p.t;p.hitPoint=target;}
            }
        }
        p.reachSide=lead;p.targetPaw=locked;
        p.reach=Smooth(p.reach,Key(swingTime,0,0,.1,.09,.24,1,caught?.45:.31,1,.59,0),dt,34);
        if(p.reach<.001)p.reach=0;
        // Near a resting cat, give the mouse priority over random idle poses.
        bool near=free && Math.Abs(d.X)<147 && Math.Abs(d.Y)<157 && speed>15;
        away=near?0:away+dt;
        if(near && action==Act.Watch)duration=Math.Max(duration,age+1.15);
        p.attend=Smooth(p.attend,free?1-Ease((away-.32)/.72):0,dt,8);
    }
}

sealed partial class Sixteen {
    public double reach,attend,heartAt=-10,hitAt=-10;
    public int reachSide;
    public Point targetPaw,hitPoint;
    void Reach(){
        if(reach<=0 || roll>.001)return;
        int i=reachSide<0?29:33;
        Point a=Pt(i),home=Pt(i+2);
        Vector dir=targetPaw-a;
        if(dir.Length>94)dir*=94/dir.Length;
        if(dir.Length<15)dir=new Vector(12*reachSide,-11);
        Point e=home+reach*(a+dir-home);
        e.Y-=17*Sin(Math.PI*reach);
        e.X+=11*reachSide*Sin(Math.PI*reach);
        // Fold outwards instead of flipping the wrist through the shoulder.
        double clearance=22*reach*Clamp01(1-Math.Abs(e.Y-a.Y)/54);
        e.X+=reachSide*Math.Max(0,clearance-reachSide*(e.X-a.X))*Clamp01(reach*4);
        e.Y=Math.Max(e.Y,reach*(Motion.WandFloor(e.X)-2));
        v[i+2]=e.X;v[i+3]=e.Y;
    }
    void Feedback(double x,double y){
        double u=(t-heartAt)/.94;
        if(u>=0 && u<1 && Pencil){
            c.PushOpacity(Sin(Math.PI*u));T(x+69+5*Sin(5*u),Math.Max(18,y-25-40*u));
            S(.52+.28*u,.52+.28*u);R(-12);
            A("M0 10 C-23 -4 -10 -16 0 -7 C9 -17 22 -5 0 10Z","#FFB8A7/#EC796D","#FFF1D8",1.55);Pop(4);
        }
        double h=(t-hitAt)/.31;
        if(h>=0 && h<1){
            c.PushOpacity(1-h);T(hitPoint.X,hitPoint.Y);
            for(int j=0;j<5;j++){
                R(j*72+9);double r=12+9*h;
                L(0,r,0,r+5*(1-h),"#99543A2D",3);L(0,r,0,r+5*(1-h),"#FFE29A",1.9);Pop();
            }Pop(2);
        }
    }
}

