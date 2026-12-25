using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

sealed partial class Sixteen {
    public bool featherGame,inlineFeather,gripping;
    public Point featherLocal;
    public double featherSide,featherTime;
    public Point FrontTip(bool left){return Pt(left?31:35);}
    // Shared by the small click-through sprite and the layer underneath a
    // closing paw. The origin is the catchable feather, not the handle.
    public void DrawFeather(DrawingContext dc,Point contact,double direction,double clock){
        var previous=c;c=dc;
        if(lure!=Lure.Feather){T(contact.X,contact.Y);
            if(lure==Lure.Yarn)Yarn();else if(lure!=Lure.Laser)MoreToy(clock);else{O(0,0,14,14,"#25FF3434");O(0,0,8,8,"#70FF4B32");O(0,0,4.6,4.6,"#FF1328");O(0,0,2,2,"#FFFFDD");}
            Pop();c=previous;return;}
        T(contact.X,contact.Y-21);S(direction,1);
        double sway=Sin(clock*6);
        R(29+6*sway);A("M0 0 Q7 -15 0 -29",null,"#956D68",1.8);
        A("M0 -29 L0 -64",null,ink,6);A("M0 -29 L0 -64",null,"#EDAC6F",3.6);Pop();
        Plume(9*Sin(clock*8)-6);Pop(2);c=previous;
    }
}

sealed partial class World {
    public bool Feather{get{return p.featherGame;}}
    public bool ExternalFeather{get{return Feather && !searching && !p.inlineFeather;}}
    public Point plume;
    public double heading;
    public Sixteen Cat{get{return p;}}
    Point previousCursor,lockedPlume,releasePoint;
    double quietTime,landingY;
    bool high,tapLeft,tapped,searching;
    int missCount;Vector springV;
    Point SafeTarget(Point q){
        // Keep the handle on screen and leave enough space for a high swat.
        double top=room.Top+(room.Width<540?153:125);
        double right=room.Right-58-28*Ease((room.Top+231-q.Y)/38);
        return new Point(Clamp(q.X,room.Left+58,right),Clamp(q.Y,top,room.Bottom-25));
    }
    void FaceDirection(bool flip){
        if(p.mirror!=flip){p.side=-p.side;p.mirror=flip;}
    }
    void BeginFeather(Point cursor){
        p.featherGame=true;p.worldHunt=true;p.inlineFeather=false;
        springV=new Vector();previousCursor=cursor;plume=SafeTarget(cursor);quietTime=0;
        dir=plume.X<x+160?-1:1;heading=dir;
        Set(Scene.Feather,Act.Watch);PositionPlume();
    }
    void PositionPlume(){
        double localX=plume.X-x,localY=plume.Y-y;
        p.featherLocal=new Point(p.mirror?320-localX:localX,localY);
        p.featherSide=p.mirror?-heading:heading;p.featherTime=total;
        // Never clip a feather against the borders of the cat's own window.
        p.inlineFeather=(scene==Scene.Hug || scene==Scene.FeatherJump || scene==Scene.FeatherHold || (scene==Scene.FeatherTap && tapped))
            && localX>=44 && localX<=276 && localY>=91 && localY<=266;
    }
    void ApproachGoal(){
        // Hysteresis prevents frantic left/right turns over the cat's back.
        if(plume.X<x+109)dir=-1;
        if(plume.X>x+211)dir=1;
        // If a wall rules out a landing, approach from the other side.
        double leftSpace=plume.X-room.Left,rightSpace=room.Right-plume.X;
        high=plume.Y<room.Top+229 || (leftSpace<232 && rightSpace<232);
        if(Math.Min(leftSpace,rightSpace)<(high?204:232))dir=leftSpace<rightSpace?-1:1;
        double foot=high?(dir<0?60:213):(dir<0?73:247);
        // Approach high baits from below, so they do not pass through the eyes.
        Goal(plume.X-foot-(high?0:dir*37),plume.Y-(high?71:250));
    }
    void Strike(){
        lockedPlume=Forecast(high?.38:.52);heading=dir;hit=false;
        if(high){
            FaceDirection(false);Set(Scene.FeatherTap,Act.Watch);tapped=false;
            landingY=Clamp(lockedPlume.Y-166,room.Top,limitY);
        }else{
            FaceDirection(dir<0);Set(Scene.FeatherJump,Act.Chase);
            lockX=Clamp(lockedPlume.X-(p.mirror?73:247),room.Left,limitX);
            landingY=Clamp(lockedPlume.Y-250,room.Top,limitY);
        }
    }
    Point StrikeTip(){
        Point a=p.FrontTip(high && tapLeft);
        return new Point(x+(p.mirror?320-a.X:a.X),y+a.Y);
    }
    Point GripPoint(){return StrikeTip()+new Vector(heading*10,1);}
    void ResolveStrike(){
        Point paw=StrikeTip();
        hit=(paw-plume).Length<31;
        if(hit){contacts++;missCount=0;}else missCount++;
        if(hit && p.lure==Lure.Laser){releasePoint=plume;Set(Scene.FeatherRest,Act.Alert);return;}
        if(hit && (p.lure==Lure.Yarn || p.lure==Lure.Pong)){ballSpeed=(plume.X<room.Left+room.Width*.5?1:-1)*315;ballV=-222;priorTarget=plume;Set(Scene.FeatherMiss,Act.Watch);return;}
        if(hit){
            p.gripping=true;plume=GripPoint();p.hitAt=p.t;p.hitPoint=p.FrontTip(high && tapLeft);
            m.bond=Math.Min(1,m.bond+.035);m.idle=0;
            // Do not restart the action: the paw retains its grip.
            scene=Scene.FeatherHold;time=0;
        }else{scene=Scene.FeatherMiss;time=0;}
    }
    void AdvanceFeather(double dt,Point cursor){
        if((p.lure==Lure.Feather || p.lure==Lure.Cord) && (cursor.X<room.Left-1 || cursor.X>room.Right+1 || cursor.Y<room.Top-1 || cursor.Y>room.Bottom+1) && scene!=Scene.Hug){
            if(!searching){searching=true;p.gripping=p.inlineFeather=false;Set(Scene.Feather,Act.Listen);}
            if(time>4)Finish(Act.Squint,2);return;
        }
        if(searching){searching=false;Set(Scene.Feather,Act.Alert);}
        var target=Guide(dt,cursor);
        if((cursor-previousCursor).Length>1.3){quietTime=0;previousCursor=cursor;}else quietTime+=dt;
        if(quietTime>9 && p.lure!=Lure.Butterfly && p.lure!=Lure.Pong && (scene==Scene.FeatherRest || scene==Scene.Feather || quietTime>25)){Finish(Act.Watch,2);return;}
        if((p.lure==Lure.Yarn || p.lure==Lure.Pong || p.lure==Lure.Butterfly) && total>27){Finish(Act.Wash,2.2);return;}
        if(scene==Scene.Hug){HugStep(target);PositionPlume();return;}
        if(scene!=Scene.FeatherHold){
            if(p.lure==Lure.Feather && scene==Scene.FeatherRun){
                springV+=(target-plume)*(dt*490);springV*=Math.Exp(-dt*20);
                plume=SafeTarget(plume+springV*dt+(target-plume)*(1-Math.Exp(-dt*13)));
            }else{springV=new Vector();plume+=(target-plume)*(1-Math.Exp(-dt*21));}
        }
        if(scene==Scene.Feather || scene==Scene.FeatherRun || scene==Scene.FeatherRest){
            if(plume.X>x+187)heading=1;else if(plume.X<x+111)heading=-1;
        }
        switch(scene){
            case Scene.Feather:
                if(time<(missCount>=2?.65:.23))break;
                ApproachGoal();
                if(Math.Abs(destX-x)+Math.Abs(destY-y)<32)Strike();
                else Walk(Scene.FeatherRun,236);
                break;
            case Scene.FeatherRun:
                Point actual=plume;plume=Forecast(.19);ApproachGoal();plume=actual;
                double dx=destX-x,dy=destY-y,distance=Math.Sqrt(dx*dx+dy*dy);
                if(Math.Abs(dx)>39)p.side=(dx<0?-1:1)*(p.mirror?-1:1);
                m.stealth=quietTime<.12 && velocity.Length>6 && velocity.Length<105 && distance<380;
                speed=(m.stealth?98:Clamp(172+distance*.47+velocity.Length*.27,180,398))*(.70+.3*m.energy);
                if(Travel(dt) || distance<10)Strike();
                break;
            case Scene.FeatherJump:
                // The spring is committed. A last-second escape should miss.
                double leap=Ease((time-.54)/.25);
                x=Move(x,Clamp(lockX-dir*37*(1-leap),room.Left,limitX),dt*222);
                y=Move(y,landingY,dt*164);
                if(time>=.88)ResolveStrike();
                break;
            case Scene.FeatherTap:
                y=Move(y,landingY,dt*320);
                if(!tapped && time>=.31){
                    Point q=new Point(lockedPlume.X-x,lockedPlume.Y-y);
                    tapLeft=q.X<126;m.Tap(q);tapped=true;
                }
                if(time>=.625)ResolveStrike();
                break;
            case Scene.FeatherHold:
                plume=GripPoint();
                if(time>.42 && (p.lure==Lure.Feather || p.lure==Lure.Cord) && (target-plume).Length<94){
                    p.gripping=false;releasePoint=plume;Set(Scene.Hug,Act.Roll);break;
                }
                if(time>.54 || (time>.22 && (target-plume).Length>98)){
                    p.gripping=false;p.heartAt=p.t;releasePoint=plume;Set(Scene.FeatherRest,Act.Watch);
                }break;
            case Scene.FeatherMiss:
                if(time>.26)Set(Scene.Feather,missCount>=2?Act.Alert:Act.Watch);break;
            case Scene.FeatherRest:
                if(time>.37 && ((target-releasePoint).Length>33 || p.lure==Lure.Butterfly))Set(Scene.Feather,Act.Watch);
                break;
        }
        PositionPlume();
    }
}

static partial class Test {
    static void FeatherEdges(){
        using(var log=new StreamWriter("work/edges.txt")){
            int failures=0;
            foreach(double scale in new[]{.65,1,1.5,2}){
                var r=new Rect(-1280/scale,-122/scale,1280/scale,740/scale);
                foreach(var q in new[]{r.TopLeft,r.TopRight,r.BottomLeft,r.BottomRight,
                     new Point(r.Left+193,r.Top+233),new Point(r.Right-202,r.Top+188),
                     new Point(r.Left+r.Width*.5,r.Top+137)}){
                    var m=new Motion();var w=new World(m);
                    w.Begin(Scene.Feather,r.Left+(r.Width-320)*.5,r.Top+24,r,q,false);
                    for(int i=0;i<270 && w.Active && !w.hit;i++){
                        const double dt=1.0/30;
                        var u=new Point(q.X-w.x,q.Y-w.y);m.Sense(dt,u,false,false);w.Update(dt,q);m.Tick(dt,u);
                        var view=new DrawingVisual();using(var c=view.RenderOpen())m.pet.Paint(c);
                        Check(r.Contains(w.plume),"outside monitor: "+w.plume);
                        if(w.scene==Scene.FeatherMiss)break;
                    }
                    if(!w.hit)failures++;
                    log.WriteLine("{0} {1} {2} {3} {4}",scale,q,w.scene,w.Cat.featherLocal,w.Cat.FrontTip(w.Cat.reachSide<0));
                }
            }
            Check(failures==0,"Stationary targets missed: "+failures);
        }
    }
    public static void Feather(){
        Directory.CreateDirectory("work/feather");
        var m=new Motion();var w=new World(m);
        var room=new Rect(0,0,850,405);var q=new Point(747,324);
        w.Begin(Scene.Feather,24,112,room,q,false);
        int grabs=0,misses=0;bool right=false,left=false,high=false,running=false;
        using(var log=new StreamWriter("work/feather.txt")){
            for(int i=0;i<448;i++){
                if(i==86)q=new Point(75,278);
                if(i==191)q=new Point(457,114);
                if(i==276)q=new Point(719,365);
                if(i>=276 && w.scene==Scene.FeatherJump && w.time>.56 && misses==0)q=new Point(222,312);
                for(int j=0;j<2;j++){
                    const double dt=.02;var prior=w.scene;
                    Point local=new Point(q.X-w.x,q.Y-w.y);
                    m.Sense(dt,local,false,false);w.Update(dt,q);m.Tick(dt,local);
                    Check(w.Feather && !w.mouse,"unexpected sprite at "+i);
                    Check(room.Contains(w.plume) && w.x>=room.Left && w.x<=w.limitX+.01 && w.y>=room.Top && w.y<=w.limitY+.01,"work area at "+i);
                    if(w.scene==Scene.FeatherRun)running=true;
                    if(w.scene!=prior){
                        log.WriteLine("{0} {1} {2:F1},{3:F1} -> {4:F1},{5:F1}",i,w.scene,w.x,w.y,w.plume.X,w.plume.Y);
                        if(w.scene==Scene.FeatherHold){grabs++;high|=prior==Scene.FeatherTap;left|=m.pet.mirror;right|=!m.pet.mirror && prior==Scene.FeatherJump;}
                        if(w.scene==Scene.FeatherMiss)misses++;
                    }
                }
                var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                    dc.PushTransform(new TranslateTransform(w.x,w.y));m.pet.Paint(dc);dc.Pop();
                    if(w.ExternalFeather)m.pet.DrawFeather(dc,w.plume,w.heading,m.pet.featherTime);
                }
                Save(v,850,405,"work/feather/"+i+".png");
            }
        }
        Check(running && grabs>=3 && left && right && high && misses>0,"chase: grabs="+grabs+" left="+left+" right="+right+" high="+high+" misses="+misses);
        for(int i=0;i<260 && w.Active;i++){w.Update(.05,q);m.Tick(.05,q);}
        Check(!w.Active && !m.pet.inlineFeather && !m.pet.mirror && !w.Feather,"inactivity cleanup");
        w.Begin(Scene.Feather,150,20,room,new Point(530,262),false);w.Cancel();
        Check(!w.Active && !w.ExternalFeather && !m.pet.inlineFeather,"manual cleanup");
        FeatherEdges();
    }
}
