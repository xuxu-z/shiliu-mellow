using System;
using System.Windows;
using System.Windows.Media;

enum Lure { Feather, Laser, Yarn, Pong, Butterfly, Cord }
sealed partial class World {
    Vector velocity;
    double ballSpeed,ballY,ballV,airStartX,airStartY,topX,topY;
    Point priorTarget;
    public int contacts;
    public bool Acrobat {get{return scene==Scene.Vault || scene==Scene.Climb || scene==Scene.Hang;}}
    double sweepStart,sweepEnd;
    void EdgeTargets(){
        topX=Clamp(window.Left+(window.Width-320)*.5,room.Left,limitX);topY=window.Top-266;
        double span=Math.Min(440,Math.Max(0,window.Width-284));
        sweepStart=Clamp(topX-span/2,room.Left,limitX);sweepEnd=Clamp(topX+span/2,room.Left,limitX);
    }
    public void ResizeStage(Rect bounds,double ratio){
        room=bounds;
        startX=Clamp((startX+160)*ratio-160,room.Left,limitX);
        startY=Clamp((startY+288)*ratio-288,room.Top,limitY);
        airStartX=startX;airStartY=startY;
    }
    public void MoveEdge(Rect target){
        double oldX=topX,oldY=topY,oldLeft=sweepStart,oldRight=sweepEnd;
        window=target;EdgeTargets();
        if(scene==Scene.EdgeRest){
            x=Clamp(topX+(x-oldX),sweepStart,sweepEnd);y=topY;return;
        }
        if(scene==Scene.Ledge && expected==Act.Walk){
            double fraction=Clamp((x-oldLeft)/Math.Max(1,oldRight-oldLeft),0,1);
            x=Mix(sweepStart,sweepEnd,fraction);Goal(sweepEnd,topY);
        }else x=Clamp(x+topX-oldX,room.Left,limitX);
        y=Clamp(y+topY-oldY,room.Top,limitY);
    }
    void StartEdge(Scene s){
        EdgeTargets();airStartX=x;airStartY=y;Set(s,Act.Vault);
    }
    public bool rail,floorClimb,waitLure;
    public bool LureVisible{get{return waitLure && scene==Scene.Hide && expected==Act.Watch;}}
    public bool LureStrike{get{return LureVisible && (time>4.18 || (time>.68 && Math.Abs(plume.X-x-145)<160 && Math.Abs(plume.Y-window.Top)<110));}}
    public void ReturnFromEdge(){if(OnWindow)Back();}
    public void OtherEdge(Rect target){window=target;StartEdge(Scene.Vault);}
    void Land(){p.edgeGrip=p.pullUp=0;Set(Scene.EdgeRest,rail?Act.Rail:Act.Loaf);}
    bool behindEdge;
    void Back(){behindEdge=scene==Scene.Hide;airStartX=x;airStartY=y;Set(Scene.EdgeBack,Act.Vault);}
    void Flight(double targetX,double targetY,double progress,double arc){
        double u=Ease(progress);x=Mix(airStartX,targetX,u);
        y=Clamp(Mix(airStartY,targetY,u)-Math.Sin(u*Math.PI)*arc,room.Top,limitY);
    }
    void EdgeStep(double dt){
        if(floorClimb){
            if(scene==Scene.EdgeRest){if(time>1.3)Finish(Act.Wash,2.4);return;}
            double sink=Ease(time/.68);double h=Ease((time-1.05)/1.84);
            x=Clamp(startX,room.Left,limitX);y=Mix(startY,room.Bottom-88,sink)-178*h;
            clip=Clamp(room.Bottom-y,0,288);
            if(time>.32 && expected==Act.Vault){expected=Act.Hang;m.Start(expected,8);}
            if(time>=.68){p.edgeGrip=room.Bottom-y;p.pullUp=h;}
            if(h>.77 && expected==Act.Hang){expected=Act.Loaf;m.Start(expected,4);}
            if(h>=1){clip=288;Land();}return;
        }
        if(scene==Scene.EdgeBack){
            Flight(startX,startY,(time-.12)/.88,52);
            if(behindEdge)clip=Mix(Clamp(window.Top-y,0,288),288,Ease((time-.09)/.31));
            if(time>=1.04)Finish(Act.Watch,2);return;
        }
        if(scene==Scene.EdgeRest){if(rail)y=topY+19*Ease(time/.5);if(time>=(rail?8:2.6))Back();return;}
        if(scene==Scene.Hide){
            if(expected==Act.Vault){
                Flight(topX,window.Top-130,(time-.1)/.85,64);
                if(time>=.95)Set(Scene.Hide,Act.Watch);
            }else{
                double dip=Ease(time/.5)*(1-Ease((time-3.7)/.6));
                y=window.Top-130+dip*(46+19*Math.Sin(3.5*time));
                if(time>=4.3 && !waitLure){Back();return;}
            }
            // Clip only where the cat is actually behind the edge, never at take-off.
            clip=Mix(288,Clamp(window.Top-y,0,288),expected==Act.Watch?1:Ease((time-.56)/.35));
            return;
        }
        if(scene==Scene.Ledge && expected==Act.Walk){if(Travel(dt))Land();return;}
        if(scene==Scene.Vault || scene==Scene.Ledge){
            Flight(scene==Scene.Ledge?sweepStart:topX,topY,(time-.2)/.88,58);
            if(time>=1.1){if(scene==Scene.Vault)Land();else{Goal(sweepEnd,topY);Walk(Scene.Ledge,93);}}return;
        }
        double gripY=window.Top-88;
        Flight(topX,gripY,(time-.14)/.77,18);
        if(time>.40 && expected==Act.Vault){expected=Act.Hang;m.Start(expected,8);}
        double delay=scene==Scene.Hang?3.9:1.55;
        double u=Clamp((time-delay)/2.05,0,1);
        double climb=.38*Ease(u/.36)+.35*Ease((u-.39)/.32)+.27*Ease((u-.73)/.27);
        if(time>=.91){
            y=Mix(gripY,topY,climb);p.edgeGrip=window.Top-y;p.pullUp=climb;
            if(u>.77 && expected==Act.Hang){expected=Act.Loaf;m.Start(expected,4);}
            if(u>=1)Land();
        }
    }
    void BeginToy(Scene s,Point cursor){
        missCount=0;searching=false;p.lure=s==Scene.Pong?Lure.Pong:s==Scene.Butterfly?Lure.Butterfly:s==Scene.Cord?Lure.Cord:s==Scene.Laser?Lure.Laser:s==Scene.Yarn?Lure.Yarn:Lure.Feather;
        contacts=0;velocity=new Vector();ballSpeed=dir*166;ballV=-120;ballY=0;
        BeginFeather(cursor);
        if(p.lure==Lure.Yarn || p.lure==Lure.Pong)plume=SafeTarget(new Point(x+160+dir*235,room.Bottom-39));
        priorTarget=plume;
    }
    Point Guide(double dt,Point cursor){
        Point a=SafeTarget(cursor);
        bool pong=p.lure==Lure.Pong;
        if(p.lure==Lure.Butterfly){
            double angle=total*(1.17+.16*Math.Sin(.68*total));
            a=SafeTarget(new Point(room.Left+room.Width*(.5+.34*Math.Sin(angle)+.07*Math.Sin(4*total)),room.Top+room.Height*(.52+.22*Math.Cos(1.7*total)+.09*Math.Sin(4.5*total))));
        }
        if(p.lure==Lure.Cord){p.cordX+=(Clamp((cursor.X-priorTarget.X)*2,-29,29)-p.cordX)*(1-Math.Exp(-8*dt));}
        if(p.lure==Lure.Yarn || pong){
            double dx=priorTarget.X-cursor.X,dy=priorTarget.Y-cursor.Y;
            if(dx*dx+dy*dy<2401 && (cursor-previousCursor).Length>1)ballSpeed=Clamp(ballSpeed+(cursor.X-previousCursor.X)*9,-330,330);
            double next=priorTarget.X+dt*ballSpeed;
            if(next<room.Left+59||next>room.Right-59){ballSpeed*=pong?-.98:-.79;next=Clamp(next,room.Left+59,room.Right-59);}
            ballSpeed*=Math.Exp(-dt*(pong?.17:1.14));ballV+=dt*590;ballY+=ballV*dt;
            if(ballY>0){ballY=0;ballV=pong?-Math.Max(142,Math.Abs(ballV)*.91):Math.Abs(ballV)<36?0:-ballV*.42;}
            a=SafeTarget(new Point(next,room.Bottom-39+ballY));p.spin+=ballSpeed*dt*3.1;
        }
        Vector delta=a-priorTarget;priorTarget=a;
        velocity+=((delta/Math.Max(.001,dt))-velocity)*(1-Math.Exp(-dt*9));
        if(velocity.Length>420)velocity*=420/velocity.Length;
        return a;
    }
    Point Forecast(double horizon){
        Vector lead=velocity*(horizon+Math.Min(2,missCount)*.08);if(lead.Length>76)lead*=76/lead.Length;
        return SafeTarget(plume+lead);
    }
    void HugStep(Point target){
        // Transfer the same feather from the outside sprite to the two front paws.
        double u=Ease(time/.62);
        Point contact=p.FrontTip(false);double near=1-Ease((time-.11)/.46);
        double wrist=Mix(p.toyX,contact.X+3,near),height=Mix(p.toyY+21,contact.Y-4,near);
        Point aim=new Point(Mix(releasePoint.X,x+(p.mirror?320-wrist:wrist),Math.Max(u,Ease(time/.13))),Mix(releasePoint.Y,y+height,Math.Max(u,Ease(time/.13))));
        plume=aim;
        // A sharp pull breaks the grip sooner than gently teasing the toy away.
        double pull=(target-releasePoint).Length;
        if(time>2.42 || (time>.56 && pull>350) || (time>.78 && pull>190)){
            p.heartAt=p.t;releasePoint=plume;Set(Scene.FeatherRest,Act.Watch);
        }
    }
}
sealed partial class Sixteen {
    public double cordX;
    void MoreToy(double clock){
        if(lure==Lure.Pong){O(0,0,12,12,"#FFF8CD/#EE9D4F","#AE734B",1.4);O(-4,-5,3,2,"#FFFEF0");return;}
        if(lure==Lure.Butterfly){
            R(13*Sin(clock*5));
            for(int i=-1;i<=1;i+=2){S(i*(.66+.32*Sin(24*clock)),1);
                A("M0 0 C3 -23 34 -30 24 -8 Q22 -2 12 0 C24 12 3 19 0 0Z","#F6CB7A/#E98583/#9E6DA0","#654464",1.25);
                O(17,-12,4,4,"#FFF1C7");O(9,5,2,2,"#FFDF94");L(0,-5,5,-12,ink,1);Pop();}O(0,0,2.4,8,ink);Pop();return;
        }
        Point a=Pt(0,0);
        for(int i=1;i<=14;i++){double f=i/14.0;Point b=Pt(cordX*f+10*Sin(f*8-clock*5)*Sin(f*Math.PI),-76*f);Curve(a,a,b,b,i%2==0?"#D75D55":"#F7BE76",5);a=b;}
        O(0,0,8,8,"#FFAF8A/#CA5247",ink,1);L(-3,6,-6,16,"#D9594A",3);L(2,7,3,17,"#EE9170",3);
    }
    public Lure lure;public double spin;
    void Yarn(){
        R(spin);O(0,0,17,17,"#FFB8A0/#CF5573","#954761",1.55);
        c.PushClip(new EllipseGeometry(Pt(0,0),16,16));
        for(int i=-2;i<=3;i++)Curve(Pt(-20,i*5),Pt(-8,i*5-9),Pt(5,i*5-6),Pt(21,i*5+10),"#FBD0AB",1.7);
        A("M-12 -17 Q-4 -1 16 6 L8 17 Q-17 8 -19 -9Z","#ED8A85");
        for(int i=0;i<4;i++)Curve(Pt(-11-i*3,-18),Pt(-7-i*4,-5),Pt(1-i*3,3+i*2),Pt(19-i*2,8+i*4),"#FFD9B8",1.6);Pop(2);
    }
}
