using System;
using System.Windows;
using System.Windows.Media;

sealed partial class Motion {
    double yawSpeed,pitchSpeed;
    bool headMirrored;
    // Analytically integrated, critically damped joint. Velocity survives
    // action changes and reversals; no fixed number of sprite frames.
    static double Joint(double angle,ref double velocity,double goal,double dt,double rate,double limit){
        double offset=angle-goal,k=velocity+rate*offset,e=Math.Exp(-rate*dt);
        double next=goal+(offset+dt*k)*e;
        velocity=Bound((velocity-rate*k*dt)*e,-limit,limit);
        return Bound(angle+Bound(next-angle,-limit*dt,limit*dt),-1,1);
    }
    void TurnPortrait(double dt){
        var p=pet;double yaw=0,pitch=0;
        // A change of animation coordinate system must not flip the visible gaze.
        if(headMirrored!=p.mirror){
            headMirrored=p.mirror;p.profile=-p.profile;yawSpeed=-yawSpeed;
            p.gazeX=-p.gazeX;p.earAim=-p.earAim;p.lookX=-p.lookX;
            double e=p.leftTrack;p.leftTrack=-p.rightTrack;p.rightTrack=-e;double a=p.aimL;p.aimL=-p.aimR;p.aimR=-a;
        }
        switch(action){
            case Act.Walk:case Act.Run:yaw=p.side*(action==Act.Run?.88:.61);pitch=.16*p.lookY;break;
            case Act.Chase:case Act.Fetch:yaw=.85;pitch=.19;break;
            case Act.SideSit:yaw=-.64*Ease(age/.74);pitch=-.17;break;
            case Act.Watch:case Act.Alert:case Act.Ask:case Act.Listen:case Act.Squint:
                yaw=.68*p.lookX;pitch=.83*p.lookY;
                if(action==Act.Listen && !p.featherGame){yaw=.89*p.earAim;pitch=-.49*p.curious;}
                if(action==Act.Squint)yaw*=.68;
                break;
            case Act.Rub:
                // In her chin-rub clip she lifts the muzzle first, then rolls
                // onto one cheek. Avoid a phase jump at the loop boundary.
                yaw=follow?.82*lean:Key(age,0,0,.20,.06,.58,.71,.9,.63,1.2,-.16,1.32,.09,1.7,1,2.18,.99,2.73,0);
                pitch=-.82*p.lift+.29*Math.Abs(yaw);break;
            case Act.Pat:yaw=.59*p.turn;pitch=-.41*p.lift;break;
            case Act.Wash:case Act.Groom:yaw=-.47-.19*p.swipe;pitch=.47+.35*p.lick;break;
            case Act.Chest:pitch=.71;break;
            case Act.Eat:pitch=.51;yaw=-.43;break;
            case Act.TailPlay:case Act.TailWash:case Act.HindWash:yaw=.91;pitch=.45;break;
            case Act.Drowsy:pitch=.6*p.blink;break;
            case Act.Air:case Act.Rear:pitch=-.69;yaw=.4;break;
        }
        if(p.featherGame && action==Act.Watch){yaw=.97*p.earAim;pitch=.81*p.lookY;}
        if(p.sniffing && action==Act.Watch){yaw=.73*p.earAim;pitch=.88*p.lookY;}
        if(p.holdSnack>0){yaw=0;pitch=0;}
        if(p.shock>0){yaw=p.alarmSide*.59;pitch=-.36;}
        bool chase=action==Act.Run || p.featherGame;
        p.profile=Joint(p.profile,ref yawSpeed,yaw,dt,chase?9.2:action==Act.Rub?10:7.4,chase?2.9:action==Act.Rub?2.6:1.92);
        p.pitch=Joint(p.pitch,ref pitchSpeed,pitch,dt,7.9,2.1);
        // The listening ear follows first; the other catches up as the neck settles.
        double lead=Bound(p.earAim-p.profile,-.8,.8);
        double orient=(action==Act.Listen || action==Act.Alert || p.featherGame)?.96:.22;
        p.aimL=Smooth(p.aimL,lead*orient,dt,lead<0?23:11);
        p.aimR=Smooth(p.aimR,lead*orient,dt,lead>0?23:11);
        p.leftTrack=Smooth(p.leftTrack,p.profile,dt,p.profile<0?22:11);
        p.rightTrack=Smooth(p.rightTrack,p.profile,dt,p.profile>0?22:11);
    }
}
sealed partial class Sixteen {
    public double profile,pitch,shock,alarmSide,leftTrack,rightTrack,aimL,aimR;
    double EarYaw(int side){return .63*profile+.37*(side<0?leftTrack:rightTrack);}
    Point EarBase(int side){
        double e=EarYaw(side)*side,near=Clamp01(-e),away=Clamp01(e);
        // Ear bases are behind the eye plane. In her wash and chin-rub clips
        // the visible base travels IN over the temple, not both bases together.
        double down=Clamp01(pitch),up=Clamp01(-pitch);
        double lateral=32-14*near-4*near*near+3*away-14*away*away;
        return Pt(lateral,-29+near*(4+down*2)+away*(6+down*5+joy*4)+2*up);
    }
    double SideView {get{return Math.Abs(profile);}}
    double Depth {get{return SideView*SideView;}}
    void PortraitPose(ref double x,ref double y,ref double angle){
        x+=3*profile+shock*alarmSide*4;
        y=Math.Max(78,y+pitch*6-shock*9);
        angle+=pitch*profile*12-3*shock*alarmSide;
        v[53]+=profile*3;v[54]+=pitch*3-shock*5;
        v[6]-=shock*8;v[8]-=shock*7;
    }
    // The bridge recedes under the forehead while the muzzle protrudes beyond
    // the cheek. Both sides share the frontal contour at zero rotation.
    Geometry HeadShape(string front,bool closed){
        double a=Depth;if(a<.002)return G(front);
        var g=new StreamGeometry();
        using(var z=g.Open()){
            z.BeginFigure(Pt(46-10*a,-21),closed,closed);
            z.BezierTo(Pt(46-5*a,-11),Pt(49-10*a,-6),Pt(48-8*a,4),true,false);
            z.LineTo(Pt(49-8*a,3+2*a),true,false);
            z.QuadraticBezierTo(Pt(48-7*a,11-a),Pt(50-4*a,9+5*a),true,false);
            z.QuadraticBezierTo(Pt(49+a,17),Pt(42+5*a,23),true,false);
            z.LineTo(Pt(43+4*a,23),true,false);
            z.BezierTo(Pt(39+7*a,28),Pt(34+7*a,31),Pt(27+9*a,34),true,false);
            z.LineTo(Pt(28+7*a,35),true,false);
            z.QuadraticBezierTo(Pt(21+9*a,39),Pt(15+9*a,41),true,false);
            z.QuadraticBezierTo(Pt(9+9*a,44),Pt(1+7*a,44.6),true,false);
            z.QuadraticBezierTo(Pt(-9+3*a,44.8),Pt(-16+2*a,41),true,false);
            z.LineTo(Pt(-28,35),true,false);z.LineTo(Pt(-27,34),true,false);
            z.QuadraticBezierTo(Pt(-39,29),Pt(-43,22),true,false);z.LineTo(Pt(-42,23),true,false);
            z.QuadraticBezierTo(Pt(-49,17),Pt(-50,9),true,false);z.LineTo(Pt(-48,11),true,false);
            z.LineTo(Pt(-48,3),true,false);z.LineTo(Pt(-47,4),true,false);z.QuadraticBezierTo(Pt(-48,-8),Pt(-46,-21),true,false);
            if(closed){z.QuadraticBezierTo(Pt(-38,-37),Pt(-21,-41),true,false);z.QuadraticBezierTo(Pt(0,-44),Pt(20-5*a,-42),true,false);z.QuadraticBezierTo(Pt(36-6*a,-39),Pt(46-9*a,-21),true,false);}
        }
        if(profile<0)g.Transform=new ScaleTransform(-1,1);return g;
    }
}
