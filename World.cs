using System;
using System.Windows;

// Positions are in logical pet units, including the independent mouse sprite.
enum Scene { None, Visit, Wait, Beckon, Snub, Leave, Sprint, Notice, Pursue, Stalk, Pickup, Carry, Drop, Escape, Perch, Ledge, Peek, Hide, Icon, Bat, Feather, FeatherRun, FeatherJump, FeatherTap, FeatherHold, FeatherMiss, FeatherRest, Hug, Laser, Yarn, Nuzzle, Vault, Climb, Hang, EdgeRest, EdgeBack, Pong, Butterfly, Cord, Zoomies, Dock, Patrol, Retreat, Sneak, HopOver, Across }
sealed partial class World {
    readonly Motion m; Sixteen p{get{return m.pet;}}
    public World(Motion brain){m=brain;}
    public Scene scene;
    public double x,y,time,preyX,preyY,mouseDir=1,opacity=1,clip=288,clipX=320;
    public bool mouse,evade,hit;
    public Rect room,window;
    public Point icon;
    public bool Active{get{return scene!=Scene.None;}}
    public bool Social{get{return scene==Scene.Wait || scene==Scene.Beckon || scene==Scene.Snub || scene==Scene.Nuzzle;}}
    public bool OnWindow{get{return scene==Scene.Ledge || scene==Scene.Hide || scene==Scene.EdgeRest || Acrobat;}}
    public double limitX{get{return Math.Max(room.Left,room.Right-320);}}
    public double limitY{get{return Math.Max(room.Top,room.Bottom-270);}}
    double startX,startY,destX,destY,dir,lockX,stalkStartX,oldMouseX,oldMouseY,total,speed;
    int legs;public Act arrival;bool patrol;
    Act expected;
    static double Clamp(double v,double lo,double hi){return Math.Max(lo,Math.Min(hi,v));}
    static double Ease(double z){z=Clamp(z,0,1);return z*z*(3-2*z);}
    static double Mix(double a,double b,double z){return a+(b-a)*z;}
    static double Move(double a,double b,double step){return a+Clamp(b-a,-step,step);}
    void Goal(double left,double top){destX=Clamp(left,room.Left,limitX);destY=Clamp(top,room.Top,limitY);}
    void Set(Scene s,Act a){
        m.stealth=m.braking=false;scene=s;p.soliciting=s==Scene.Wait || s==Scene.Beckon;time=0;expected=a;m.Start(a,120);p.pace=1;
    }
    void Walk(Scene s,double rate){Set(s,(s==Scene.Zoomies || s==Scene.Sprint || s==Scene.Pursue)?Act.Run:Act.Walk);p.side=(destX<x?-1:1)*(p.mirror?-1:1);speed=rate;p.pace=rate/64;}
    bool Travel(double dt){
        double dx=destX-x,dy=destY-y,len=Math.Sqrt(dx*dx+dy*dy);
        m.braking=len<speed*.23;
        double rate=Math.Min(speed,Math.Sqrt(len*speed*8)+24);
        if(Math.Abs(dx)>25)p.side=(dx<0?-1:1)*(p.mirror?-1:1);
        // Plant the support leg before changing direction. Do not slide a
        // left-facing profile to the right while the weight shifts.
        double drive=p.side!=p.facing && p.walk>.07?0:Math.Max(.12,p.walk);
        double step=dt*rate*drive;
        p.pace=rate/64;
        m.Travelled(Math.Min(step,len));
        if(step>=len){x=destX;y=destY;return true;}
        x+=dx/len*step;y+=dy/len*step;return false;
    }
    public int serial;
    public void Begin(Scene s,double left,double top,Rect area,Point cursor,bool dodge){
        serial++;Cancel();x=startX=left;y=startY=top;room=area;total=0;evade=dodge;hit=false;dir=x<(room.Left+limitX)*.5?1:-1;
        legs=0;patrol=s==Scene.Patrol;switch(s){
            case Scene.Patrol:Goal(x,limitY);Walk(s,120);break;
            case Scene.Zoomies:case Scene.Retreat:case Scene.Sneak:
                Goal(x+dir*(s==Scene.Retreat?220:s==Scene.Sneak?230:room.Width*.63),y);
                Walk(s,s==Scene.Zoomies?318:s==Scene.Retreat?192:62);m.stealth=s==Scene.Sneak;break;
            case Scene.Dock:Goal(cursor.X,cursor.Y);Walk(s,128);break;
            case Scene.Vault:case Scene.Climb:case Scene.Hang:StartEdge(s);break;
            case Scene.Pong:case Scene.Butterfly:case Scene.Cord:case Scene.Feather:case Scene.Laser:case Scene.Yarn:BeginToy(s,cursor);break;
            case Scene.Nuzzle:Goal(cursor.X-122,cursor.Y-119);Walk(s,139);break;
            case Scene.Visit:case Scene.Sprint:
                Goal(cursor.X-(cursor.X>x+140?205:55),cursor.Y-155);Walk(s,s==Scene.Visit?107:179);break;
            case Scene.Notice:
                p.worldHunt=true;p.mirror=dir<0;mouse=true;mouseDir=dir;
                preyX=x+160+dir*Math.Min(254,Math.Max(96,(dir>0?limitX-x:x-room.Left)*.6));
                preyY=y+251;Set(s,Act.Alert);break;
            case Scene.Perch:Goal(x,limitY);Walk(s,117);break;
            case Scene.Ledge:case Scene.Hide:StartEdge(s);break;
            case Scene.Peek:Goal(limitX,y);Walk(s,173);break;

            case Scene.Icon:Goal(icon.X-(icon.X>room.Left+215?198:52),icon.Y-169);Walk(s,148);break;
        }
    }
    public void Cancel(){
        if(!Active)return;
        if(scene==Scene.Hide || scene==Scene.Peek){x=startX;y=startY;}
        m.stealth=m.braking=false;searching=false; p.edgeGrip=p.pullUp=0;p.gripping=p.inlineFeather=p.featherGame=false;p.lure=Lure.Feather;
        p.soliciting=false;p.carrying=false;mouse=false;opacity=1;clip=288;clipX=320;p.mirror=false;p.pace=1;
        if(p.hunt<.005)p.worldHunt=false;
        if(m.action==expected)m.Start(Act.Watch,2.4);
        floorClimb=waitLure=rail=false;scene=Scene.None;
    }
    void Finish(Act a,double length){Cancel();m.Start(a,length);m.idle=0;}
    void Mouth(out double mx,out double my){Point u=p.Mouth;mx=x+(p.mirror?320-u.X:u.X);my=y+u.Y+9;}
    public void Update(double dt,Point cursor){
        if(!Active)return;
        if(m.action!=expected){Cancel();return;}
        time+=dt;total+=dt;
        if(OnWindow || scene==Scene.EdgeBack){
            if(waitLure && scene==Scene.Hide){plume=SafeTarget(cursor);heading=plume.X>x+160?1:-1;p.featherTime=total;}
            EdgeStep(dt);return;}
        if(Feather){AdvanceFeather(dt,cursor);return;}
        if(total>50){Cancel();return;}
        double mx,my;Mouth(out mx,out my);
        switch(scene){
            case Scene.Across:if(Travel(dt))Finish(Act.Watch,3);break;
            case Scene.Dock:if(Travel(dt))Finish(arrival,arrival==Act.Nest||arrival==Act.Cushion||arrival==Act.Flat?42:6);break;
            case Scene.Retreat:if(Travel(dt))Finish(Act.Sulk,3.8);break;
            case Scene.Sneak:if(Travel(dt))Finish(Act.Ambush,6.4);break;
            case Scene.Zoomies:case Scene.Patrol:
                if(Travel(dt)){
                    if(patrol && legs==0){legs++;Goal(x+dir*room.Width*.63,limitY);speed=86;break;}
                    if(++legs==(patrol?3:2)){Finish(scene==Scene.Zoomies?Act.Wash:Act.Loaf,4);break;}
                    Goal(startX,scene==Scene.Zoomies?startY:limitY);p.side=-p.side;
                }break;
            case Scene.Nuzzle:
                if(expected==Act.Walk){
                    Goal(cursor.X-122,cursor.Y-119);
                    if(Math.Abs(destX-x)>40)p.side=destX<x?-1:1;
                    if(Travel(dt) || time>6)Set(Scene.Nuzzle,Act.Boop);
                }else if(expected==Act.Boop && time>.55)Set(Scene.Nuzzle,Act.Nuzzle);
                else if(expected==Act.Nuzzle && time>2.66)Finish(Act.Ask,2.15);
                break;
            case Scene.Visit:case Scene.Sprint:
                if(time<(scene==Scene.Sprint?5.0:2.1) && (Math.Abs(cursor.X-destX-130)>130 || Math.Abs(cursor.Y-destY-155)>95)){
                    Goal(cursor.X-(cursor.X>x+140?213:52),cursor.Y-163);
                    if(Math.Abs(destX-x)>60)p.side=destX<x?-1:1;
                }
                if(Travel(dt) || time>25){Set(Scene.Wait,Act.Watch);m.idle=0;}break;
            case Scene.Wait:
                if(time>1.3){Set(Scene.Beckon,Act.Watch);m.Tap(new Point(cursor.X-x,cursor.Y-y));}break;
            case Scene.Beckon:
                if(time>1.9)Set(Scene.Snub,Act.Squint);break;
            case Scene.Snub:
                if(time>1.45 && m.boredom>.4){Finish(Act.Loaf,3);break;}
                if(time>1.45){Goal(startX,startY);if(Math.Abs(x-destX)<60)Goal(x+(x>room.Left+161?-138:138),y);Walk(Scene.Leave,93);}break;
            case Scene.Leave:if(Travel(dt))Finish(Act.Loaf,4);break;
            case Scene.Notice:case Scene.Pursue:
                // The mouse runs ahead, reverses at the work area and pauses to sniff.
                double step=(scene==Scene.Notice?90:48)*(1+.44*Math.Sin(total*7));
                preyX+=dt*step*mouseDir;preyY=y+251-5*Math.Abs(Math.Sin(total*12));
                if(preyX>=room.Right-49 || preyX<=room.Left+49){mouseDir=-mouseDir;preyX=Clamp(preyX,room.Left+50,room.Right-50);}
                Goal(preyX-160-dir*137,y);
                if(scene==Scene.Notice){if(time>.83)Walk(Scene.Pursue,158);}
                else if(Travel(dt) || time>4){
                    lockX=Clamp(preyX,room.Left+62,room.Right-62);stalkStartX=x;Set(Scene.Stalk,Act.Chase);
                }break;
            case Scene.Stalk:
                // One committed leap. The body now follows a continuous
                // approach curve all the way to the mouse instead of stopping
                // short, which also keeps the capture check deterministic.
                preyX=lockX+dir*(time<2.25?10*Math.Sin(time*5)*(1-Ease(time-1.25)):evade?-92*Ease((time-2.25)/.43):0);
                preyY=y+251-4*Math.Abs(Math.Sin(time*10));
                double foot=p.mirror?62:258;
                double landing=Clamp(lockX-foot,room.Left,limitX);
                double leapTarget=time<2.25?landing-dir*45*(1-Ease(time/2.25)):landing;
                x=Clamp(Mix(stalkStartX,leapTarget,Ease(time/2.82)),room.Left,limitX);
                // Switch the rig into the dedicated pounce beat before contact.
                // The world clock is not reset, so the chase geometry remains continuous.
                if(time>1.62 && expected==Act.Chase){expected=Act.Fetch;m.Start(Act.Fetch,1.25);}
                if(time>2.82){
                    hit=Math.Abs(preyX-(x+foot))<34;
                    if(hit){oldMouseX=preyX;oldMouseY=preyY;Set(Scene.Pickup,Act.Fetch);}
                    else {mouseDir=-dir;Set(Scene.Escape,Act.Wash);}
                }break;
            case Scene.Pickup:
                double f=Ease((time-.08)/.37);preyX=Mix(oldMouseX,mx,f);preyY=Mix(oldMouseY,my,f);
                if(time>.46){mouse=false;p.carrying=true;}
                if(time>.64){Goal(cursor.X-160-dir*56,cursor.Y-222);Walk(Scene.Carry,131);}break;
            case Scene.Carry:
                bool done=Travel(dt);Mouth(out preyX,out preyY);mouseDir=dir;
                if(done || time>9)Set(Scene.Drop,Act.Watch);break;
            case Scene.Drop:
                if(time>.5){mouse=true;p.carrying=false;}
                double drop=Ease((time-.5)/.52);preyX=Mix(mx,x+160+dir*56,drop);preyY=Mix(my,y+250,drop);
                if(time>.96 && time-dt<=.96)p.heartAt=p.t;
                opacity=1-Ease((time-2.45)/.6);if(time>3.1){m.bond=Math.Min(1,m.bond+.12);Finish(Act.Ask,1.56);}break;
            case Scene.Escape:
                preyX+=dt*mouseDir*185;preyY=y+251-4*Math.Abs(Math.Sin(time*15));opacity=1-Ease((time-.44)/.55);
                if(time>1.05)Finish(Act.Wash,2.27);break;
            case Scene.Perch:if(Travel(dt))Finish(Act.Nap,23);break;
            case Scene.Peek:
                if(expected==Act.Walk){if(Travel(dt))Set(Scene.Peek,Act.Watch);break;}
                // Slide the drawing inside a stationary window: no pixels on an adjacent monitor.
                clipX=320-Ease(time/.85)*(200+19*Math.Sin(3*time))*(1-Ease((time-3.1)/.8));
                if(time>4){Goal(startX,startY);Walk(Scene.Leave,129);}break;
            case Scene.Icon:if(Travel(dt)){Set(Scene.Bat,Act.Watch);m.Tap(new Point(icon.X-x,icon.Y-y));}break;
            case Scene.Bat:if(time>1.37)Finish(Act.Listen,2.2);break;
        }
    }
}


