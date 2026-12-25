using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Input;
using System.Diagnostics;
using System.IO;
using Forms=System.Windows.Forms;

enum Act { Watch, Squint, Rub, Pat, Wash, Nap, Stretch, Wand, Catch, Walk, Run, Lift, Curl, Roll, Loaf, Eat, Box, Yawn, Ambush, Listen, Drowsy, Alert, Ask, Flick, Boop, Paw, Arch, Tail, Bunny, Sulk, Chase, Fetch, Knead, Flat, Mask, Groom, Scratch, PeekBox, Nest, Cushion, Nuzzle, Hang, Vault, Dream, BellySleep, Fish, Cross, Chest, Air, Wake, Shake, ScratchEar, SideSit, TailPlay, HindWash, TailWash, SideHop, Rear, StretchBack, LowTap, Rail, NoseLick }
sealed partial class Motion {
    public readonly Sixteen pet=new Sixteen();
    public Act action;public double age,duration=3;
    public bool follow;
    double walkSide,travelled;
    bool hasTravel;
    public void Travelled(double distance){travelled+=distance;hasTravel=true;}
    double still,alert,nextBlink=2.15,blinkAt=-2,blinkSpan=.26;int blinkNo;
    Point previous=new Point(135,117);
    static readonly double[] pauses={3.16,1.6,4.27,2.89,5.02,2.26};
    static readonly double[] impacts={1.02,2.31,2.75,4.5,5.08};
    public Motion(){pet.toyX=241;pet.toyY=140;}
    public void Start(Act a,double length,bool interactive=false){action=a;age=0;duration=length;follow=interactive;if(a==Act.Walk || a==Act.Run)walkSide=pet.side;
        if(a==Act.Wand && interactive){aim=new Point(222,149);swingTime=10;cooldown=.14;tease=0;}}
    static double Unit(double v){return Math.Max(0,Math.Min(1,v));}
    static double Ease(double v){v=Unit(v);return v*v*(3-2*v);}
    static double Signed(double v){return Unit(.5+.5*v)*2-1;}
    static double Smooth(double from,double to,double dt,double speed){return from+(to-from)*(1-Math.Exp(-dt*speed));}
    static double Key(double f,params double[] pair){for(int i=2;i<pair.Length;i+=2)if(f<pair[i])return pair[i-1]+(pair[i+1]-pair[i-1])*Ease((f-pair[i-2])/(pair[i]-pair[i-2]));return pair[pair.Length-1];}
    static double Sin(double x){return Math.Sin(x);}
    public void Tick(double dt,Point pointer){
        Remember(dt);var p=pet;age+=dt;p.t+=dt;double t=p.t;
        double gx=Signed((pointer.X-137)/135),gy=Signed((pointer.Y-115)/135);
        double sq=0,happy=0,tilt=0,turn=0,lift=0,nap=0,groom=0,lick=0,walk=0,stretch=0,play=0,hunt=0,swat=0,strike=0,drag=0;
        double bx=p.toyX,by=p.toyY;
        double crouch=0,air=0,land=0,wind=0,windup=0,cool=0,grab=0,brace=0,kick=0,swipe=0,dip=0;
        double moved=(pointer-previous).Length/Math.Max(dt,.001);previous=pointer;still=moved>90?0:still+dt;
        alert=Smooth(alert,moved>210?1:0,dt,moved>210?13:1.9);
        double attention=1-.81*Ease((still-.7)/1.6);
        double glance=Ease((still-1.6)/.5)*(.44*Sin(t*1.03)+.22*Sin(t*2.2));
        if(action==Act.Watch){gx=gx*attention+glance;gy=gy*attention+.14*Sin(t*1.7);tilt=.25*glance+.27*alert*gx;}

        double surprise=0, doubt=0, sleepy=0, peek=0;
        if(action==Act.Watch){
            surprise=alert;peek=.43*alert;sleepy=.32*Ease((still-2.8)/2.8)*(.5+.5*Sin(t*2));
            tilt+=.27*alert*Sin(2*t);lift=.3*alert;
        }
        double pulse=.5+.5*Sin(age*5.4);
        switch(action){
            case Act.Cross:case Act.SideSit:sq=.34;gx=.47*Sin(age);tilt=-.2;break;
            case Act.Chest:case Act.HindWash:case Act.TailWash:
                lick=Ease(age*2)*(.5+.5*Sin(7*age));dip=29+9*lick;turn=action==Act.Chest?.18:1;tilt=action==Act.Chest?-.22:.99;gy=1;gx=turn;sq=.84;break;
            case Act.ScratchEar:tilt=.84;turn=.57;dip=14+2*Sin(18*age);sq=.88;break;
            case Act.TailPlay:turn=1;gx=1;gy=.73;peek=1;tilt=.65;break;
            case Act.SideHop:surprise=1;gx=-.8;tilt=.3;break;
            case Act.Air:case Act.Rear:case Act.LowTap:gx=.65;gy=action==Act.LowTap?.94:-.85;peek=.95;turn=.4;break;
            case Act.Shake:turn=.63*Sin(21*age);tilt=.62*Sin(21*age+.7);sq=.82;break;
            case Act.Wake:gy=.5;tilt=-.32;dip=13*(1-Ease(age/1.6));break;
            case Act.BellySleep:case Act.Dream:case Act.Rail:nap=Ease(age*1.55);gx=gy=0;break;
            case Act.StretchBack:gx=-.5;gy=.14;sq=.6;break;
            case Act.Fish:grab=.83+.16*Sin(6*age);kick=grab*Sin(14*age);gx=.76;gy=-.2;sq=.35;bx=169;by=123;break;
            case Act.Nuzzle:
                // Compressed beats from clip 11: approach, lift, cheek pass, re-offer chin.
                double frame=age*65;
                double rub=Key(frame,0,0,30,.18,54,.9,72,1,96,.6,117,.91,148,1,172,0);
                gx=Signed((pointer.X-120)/41);gy=-.2;turn=.36*gx+Key(frame,0,0,34,-.18,65,-.64,100,.68,135,.25,172,0);
                tilt=-.64*turn+.1*Sin(4*age);lift=Key(frame,0,0,46,.25,73,.94,94,.41,136,.94,154,.91,172,.26);happy=rub;dip=Key(frame,0,0,21,7,47,0,69,-4,97,2,143,-4,172,0);break;
            case Act.Knead:gx=.1;gy=.52;dip=8+4*Sin(age*10.8);happy=.68+.25*pulse;tilt=.24*Sin(age*5.4);break;
            case Act.Scratch:
                gx=-.62+.13*Sin(7*age);gy=.84;turn=-.28;peek=.16;
                sq=.18+.2*p.dig;tilt=.12*Sin(8*age);dip=3*p.dig;break;
            case Act.PeekBox:gx=Sin(age*2.7);gy=-.52;surprise=.8;peek=.65;tilt=.36*gx;break;
            case Act.Nest:case Act.Mask:case Act.Flat:case Act.Cushion:
                nap=Ease((age-.15)*1.6);gx=gy=0;dip=1.6*Sin(1.7*t);sleepy=.82;break;
            case Act.Groom:
                groom=1;sq=.64;double rinse=age%2.54;
                lick=Key(rinse,0,0,.26,1,.48,0,.71,1,.94,0);swipe=Key(rinse,0,0,.95,0,1.43,1,1.7,.95,2.42,0);
                gx=-.62;gy=.48;turn=-.48;dip=lick*6-swipe*9;tilt=-.22-.68*swipe;break;
            case Act.Hang:gx=.44*Sin(age*3);gy=-1;surprise=.88;tilt=.16*gx;break;
            case Act.Vault:gy=-1;gx=.5;peek=1;dip=Key(age,0,0,.25,17,.47,-4,.9,6,1.2,0);break;
            case Act.Flick:gx=p.touchSide;gy=-.6;turn=gx*.5;peek=.8;tilt=.43*gx;break;
            case Act.Boop:
                double recoil=Key(age,0,0,.1,1,.25,.7,.58,0);dip=-9*recoil;tilt=-.4*recoil;surprise=1-recoil;gx=0;gy=.31;break;
            case Act.Paw:gy=1;gx=.45*p.touchSide;dip=8;tilt=-.53*gx;peek=.85;break;
            case Act.Arch:happy=.87;lift=.61;turn=-.45;tilt=-.32;break;
            case Act.Tail:gx=1;gy=.56;sq=.8;doubt=.9;tilt=.43;turn=1;break;
            case Act.Sulk:turn=-.8;doubt=1;sq=.9;gx=-1;break;
            case Act.Bunny:
                double squeeze=Ease(age*2.7)*(1-Ease((age-1.95)/.8));
                gx=.7;gy=-.46;kick=squeeze*Sin(14*age);grab=squeeze;
                bx=168+Bound((pointer.X-175)*.23,-7,7);by=124+Bound((pointer.Y-152)*.31,-8,12);surprise=.8;break;
            case Act.Listen:
                peek=Key(age,0,0,.22,.85,.67,.95,1.1,.66,1.65,1,2.4,.88,3.7,0);gx=Key(age,0,0,.28,-.91,1.15,-.82,1.47,-.24,1.85,.91,2.85,.78,3.65,0);
                // Lead with the eyes; the ears and the muzzle settle a moment later.
                gy=-.33*peek;tilt=peek*p.profile*.46;turn=.64*p.profile;lift=.39*peek;break;
            case Act.Drowsy:
                sleepy=Ease(age*2);sq=.26*sleepy;dip=7*sleepy+3*Sin(age*3);tilt=-.5*sleepy;gy=.7;gx=.1;break;
            case Act.Alert:surprise=1;peek=.88;lift=.85;gx*=.51;gy=-.36;tilt=-.21;
                if(p.worldHunt){gx=.97;gy=.73;turn=.72;tilt=.3;}break;
            case Act.Squint:doubt=.94;sq=.73-.2*Ease((age-1.55)/.6);tilt=-.41+.12*Sin(age*2);gx=.29*gx+Key(age,0,0,.31,-.85,1.43,-.75,1.65,.7,3.25,.25);gy=-.1;dip=4.5;turn=.32*gx;break;
            case Act.Ask:
                // A short second nuzzle, then look back up for another stroke.
                double ask=Key(age,0,0,.38,1,.75,.73,1.3,0);
                turn=Signed((pointer.X-120)/59)*(.3+.59*ask);tilt=-turn*.65;
                lift=ask;happy=Unit(1.09*ask);peek=.74*(1-ask);gy=-.34;gx=turn;break;
            case Act.Rub:
                if(follow){
                    double warmth=Unit(affection+.18*strokeSpeed);
                    double press=1-Ease((quiet-.12)/.65);
                    turn=.92*lean+.1*Sin(t*5)*warmth;tilt=-lean*.87+.13*Sin(6*t);
                    lift=press*(.4+.54*warmth)+.12*Sin(7*t)*strokeSpeed;
                    happy=Unit(.33+.84*warmth)*(.42+.58*press);
                    gx=lean;gy=-.42*lift;break;
                }
                // Pose beats traced against the 83 frames of the chin-rub clip, at ~29.6 fps.
                double f=Math.Min(75,age*29.63);
                double sign=1;
                turn=sign*Key(f,0,0,6,.25,17,1,29,.92,40,.1,46,.18,60,.95,68,.84,75,.48);
                lift=Key(f,0,0,7,.6,19,.35,30,.24,42,1,48,.94,60,.43,69,.31,75,.65);
                tilt=sign*Key(f,0,0,10,-.18,26,.22,34,.97,44,-.13,54,-.54,64,.1,75,.54);
                happy=Key(f,0,0,9,.31,22,.59,32,.86,39,.99,46,.86,53,1,64,.77,75,.91);
                turn=.46*turn+.42*p.profile;tilt*=.63;gx=turn*.48;gy=-.23*lift;break;
            case Act.Pat:
                if(follow){
                    double relax=1-Ease((quiet-.18)/.58);
                    happy=Unit(.41+.74*affection)*(.46+.54*relax);dip=relax*(4+4*strokeSpeed);
                    turn=lean*.68;tilt=-lean*.63;gx=lean;gy=-.4;
                    if(contact==Spot.Cheek){turn=.94*p.touchSide;tilt=-.88*p.touchSide;dip=-4*relax;lift=.35;}
                    break;
                }
                happy=.88+.12*Sin(age*5);tilt=.48*Sin(age*4);lift=.3;turn=gx*.48;break;
            case Act.Curl:case Act.Nap:nap=Ease((age-.12)*1.9);gx=gy=0;dip=2.6*Sin(1.7*t);break;
            case Act.Box:gx=Sin(age*2);gy=.35;break;
            case Act.Loaf:gx*=.5;sq=.45+.25*Sin(t*2);break;
            case Act.Eat:gx=0;gy=.9;sq=.45;lick=.6+.4*Sin(t*7);break;
            case Act.Yawn:happy=Ease(age*2)*Ease((duration-age)*2);break;
            case Act.NoseLick:lick=Key(age,0,0,.18,0,.32,1,.55,.15,.72,0,.9,0);dip=-2.5*lick;gx=.04;gy=-.12;break;
            case Act.Roll:
                play=1;gx=.8;gy=-.55;double cycle=age%2.45;
                grab=Key(cycle,0,0,.36,.3,.6,1,1.75,1,2.08,.22,2.45,0);
                kick=grab*Sin(14*age);bx=172-6*grab+6*Sin(age*5.5);by=89+grab*33+6*Sin(age*6.2);break;
            case Act.Wash:
                groom=1;sq=.55;double w=age%2.2;
                lick=Ease(age*3)*Key(w,0,0,.29,1,.5,0,.78,1,1.02,0,2.2,0);
                swipe=Key(w,0,0,1,0,1.38,1,1.54,.93,2.09,0,2.2,0);
                dip=lick*5-swipe*6;tilt=-swipe*.54;gx=-.42;gy=.74;break;
            case Act.Stretch:stretch=1;sq=.8;gx=0;gy=.5;tilt=.18*Sin(age*4);
                brace=Key(age,0,0,.38,.25,1.24,1,1.65,.94,2.29,0);dip=brace*9;break;
            case Act.Wand:
                play=1;
                if(follow){
                    bx=aim.X;by=aim.Y;gx=Signed((bx-123)/83);gy=Signed((by-120)/92);
                    turn=gx*.58;tilt=-.36*gx;dip=6*p.reach;break;
                }
                bx=240+18*Sin(age*4.8);by=164+43*Sin(age*3.4);
                double beat=age%1.48;
                windup=Key(beat,0,0,.41,1,.56,0,1.48,0);
                swat=Key(beat,0,0,.4,.12,.59,1,.76,.97,1.15,.09,1.48,0);
                cool=Key(beat,0,0,.64,0,.9,1,1.32,0,1.48,0);
                gx=Signed((bx-148)/110);gy=Signed((by-120)/87);tilt=(by-143)/210;break;
            case Act.Catch:
                hunt=1;gy=.82;gx=.84;tilt=-.31;
                double h=age%6;foreach(double k in impacts){
                    double z=h-k;
                    windup=Math.Max(windup,Key(z,-.52,0,-.16,1,-.035,0));
                    strike=Math.Max(strike,Key(z,-.135,0,0,1,.105,1,.35,0));
                    cool=Math.Max(cool,Key(z,.07,0,.26,1,.52,0));
                }
                gx=.71+.25*Sin(t*3.6);dip=windup*7+strike*3;break;
            case Act.Fetch:
                // The capture beat is a real pounce: forepaws reach forward,
                // the rear pair tucks under, then both feet land before the
                // mouse is lifted. This is deliberately different from the
                // idle Catch/batting pose.
                hunt=1;gx=.87;gy=.84;turn=.6;tilt=-.34;
                double grabPhase=age;
                windup=Key(grabPhase,0,0,.10,.72,.22,1,.34,.42);
                air=Key(grabPhase,0,0,.08,0,.19,.82,.37,1,.54,.12,.64,0);
                land=Key(grabPhase,0,0,.24,0,.39,.35,.54,1,.64,1);
                strike=Key(grabPhase,0,0,.10,0,.20,.9,.39,1,.58,.35,.64,0);
                dip=12+8*air+6*land;
                break;
            case Act.Chase:
            case Act.Ambush:
                hunt=1;gy=.57;gx=.96;tilt=-.3;
                double at=action==Act.Chase?Math.Min(age*(p.featherGame?3.7:1),p.featherGame?2.89:3.54):age%6.4;
                crouch=Key(at,0,0,.7,.55,1.45,1,1.78,1,2.05,0,3.45,.7,4.5,1,4.89,0,6.4,0);
                wind=Key(at,0,0,1.18,0,1.48,1,1.82,1,2.08,0,3.72,0,4.36,1,4.73,1,4.91,0);
                // Commit to the pounce earlier, so the transition is readable before the final paw contact.
                air=Key(at,0,0,1.35,0,1.58,.78,1.86,1,2.15,.35,2.52,0,4.73,0,4.99,1,5.23,0,6.4,0);
                land=Key(at,0,0,1.86,0,2.12,.35,2.38,1,2.72,1,3.35,.25,4.79,0,5.23,1,5.99,1,6.4,0);
                sq=.53*crouch+.12*wind;gx=.79+.21*Sin(t*3.6);gy=.58+.37*air;dip=13*crouch+8*land;strike=land;break;
            case Act.Walk:
            case Act.Run:
                walk=1;
                if(follow){double delta=age-duration*.5;walk=Ease((Math.Abs(delta)-.065)/.35);p.side=delta<0?walkSide:-walkSide;}
                if(action==Act.Run){
                    // Run is not a faster copy of the walk cycle: it drives a
                    // clear four-beat gait, with a low head, forward lean and
                    // alternating hind-leg lift. The rig in Poses.cs consumes
                    // this phase through p.step/p.rush.
                    double beatRun=Sin(p.step);
                    gx=p.side*(.92+.08*beatRun);
                    gy=-.05-.13*Math.Abs(beatRun);
                    tilt=.16*beatRun-.18;
                }else{gx=p.side*walk;gy=.1;}
                break;
            case Act.Lift:drag=Ease((age-2.2)/1.2);gx=Sin(4*age)*Ease(age-1);turn=gx*.83;gy=Ease(age-.6);sq=.42*drag;surprise=1-Ease(age);break;
        }
        if(p.featherGame){
            gx=Signed((p.featherLocal.X-p.Face.X)/76);gy=Signed((p.featherLocal.Y-p.Face.Y)/92);
            if(action==Act.Watch){turn=.58*gx;tilt=-.31*gx;peek=.95;}
        }
        if(action==Act.Watch){
            sleepy=Math.Max(sleepy,Unit(wake*.29));sq+=.24*grudge;
            peek+=.28*excitement;tilt+=.22*bond*gx;
        }
        if(Ready && action!=Act.Ask && p.attend>.001){
            double a=p.attend,dx=Signed((pointer.X-120)/77),dy=Signed((pointer.Y-98)/80);
            gx+=(dx-gx)*a;gy+=(dy-gy)*a;turn+=(.7*dx-turn)*a;
            tilt+=(-dx*.39-tilt)*a;peek+=(.55-peek)*a;surprise=Math.Max(surprise,a*.7);
        }
        if(p.soliciting){
            gx=Signed((pointer.X-120)/72);gy=-.4;turn=.64*gx;peek=.82;lift=.76;
            tilt=-.36*gx+.17*Sin(3.7*age);sq=.14;
        }
        if(p.sniffing && action==Act.Watch){gx=Signed((pointer.X-141)/89);gy=Signed((pointer.Y-98)/110);peek=.9;}
        if(p.holdSnack>0){double g=p.holdSnack;gx*=1-g;gy+=(.56-gy)*g;tilt*=1-g;turn*=1-g;lick=p.nibble*g;happy=.72*g;}
        if(p.shock>.01){surprise=p.shock;peek=p.shock;gx=p.alarmSide;gy=-.4;sq*=1-p.shock;}
        if(p.reach>.001){dip+=5*p.reach;surprise=Math.Max(surprise,p.reach);}
        p.curious=Smooth(p.curious,peek,dt,9);p.doubtful=Smooth(p.doubtful,doubt,dt,7);p.lazy=Smooth(p.lazy,sleepy,dt,4);p.react=Smooth(p.react,surprise,dt,12);
        int target=action==Act.Nap?1:action==Act.Curl?2:action==Act.Stretch?3:(action==Act.Catch||action==Act.Ambush||action==Act.Chase||action==Act.Fetch)?4:(action==Act.Roll||action==Act.Bunny)?5:action==Act.Loaf?6:(action==Act.Walk||action==Act.Run)?7:action==Act.Eat?8:action==Act.Box?9:action==Act.Wash?10:action==Act.Rub?11:action==Act.Lift?12:0;
        if(action==Act.Mask||action==Act.Dream||action==Act.Rail)target=1;
        if(action==Act.Fish||action==Act.BellySleep)target=5;
        if(action==Act.StretchBack){target=7;walk=1;p.side=-1;}
        if(action==Act.LowTap)target=4;
        if(action==Act.Wake)target=6;
        if(action==Act.Scratch)target=13;
        if(action==Act.Nest)target=14;
        if(action==Act.Knead)target=15;
        if(action==Act.Hang)target=16;
        if(action==Act.Cushion || action==Act.Flat)target=6;
        if(action==Act.Groom)target=10;
        if(action==Act.PeekBox)target=9;
        if(action==Act.Vault)target=12;

        double poseSpeed=target==1||target==2?3.5:target==7&&(follow||action==Act.Run)?20:target==12?10:6;
        // Ease the onset as well as the landing of a roll. The first frame
        // must not already be a quarter of the way across the window.
        if(target==5 || p.roll>.02)poseSpeed*=.16+.84*Ease(age/.22);
        if(target>=13 || target==9 || p.board+p.nest+p.hanging+p.knead+p.box>.04)
            poseSpeed=(target==16 || target==12?10:target==14?4:6.4)*(.12+.88*Ease(age/.25));
        if(p.smoothPose && (target==7 || p.walk>.05 || target==0 && p.rest>.1))
            poseSpeed*=.35+.65*Ease(age/(target==7?.14:.21));
        StudioTick(dt,ref walk);
        double fold=(target==1||target==2||target==14||target==5 && !p.featherGame)?(1-Ease(age/(target==5?.32:.56)))*(1-p.weights[1]-p.weights[2]-p.weights[5]-p.weights[14]):0;
        fold=Unit(fold);
        for(int i=0;i<p.weights.Length;i++){
            double value=target==7?(i==7?walk:i==0?1-walk:0):i==target?1-fold:i==6?fold:0;
            p.weights[i]=Smooth(p.weights[i],value,dt,poseSpeed);
        }
        p.board=p.weights[13];p.nest=p.weights[14];p.knead=p.weights[15];p.hanging=p.weights[16];
        p.bite=Smooth(p.bite,action==Act.Fetch?1:0,dt,10);
        p.crouch=Smooth(p.crouch,crouch,dt,20);p.launch=Smooth(p.launch,air,dt,30);p.land=Smooth(p.land,land,dt,26);p.wind=Smooth(p.wind,wind,dt,20);
        p.goalX=248+20*Sin(t*3.6)*(1-p.pounce);p.goalY=254-5*Math.Abs(Sin(t*9))*(1-p.pounce);
        p.faceTurn=Smooth(p.faceTurn,walk*p.side+.64*hunt,dt,6);
        p.curl=p.weights[2];p.loaf=p.weights[6];p.eat=p.weights[8];p.roll=p.weights[5];p.box=p.weights[9];p.yawn=Smooth(p.yawn,action==Act.Yawn?happy:0,dt,9);
        if(action==Act.Yawn){happy=0;sq=p.yawn;lift=p.yawn*.6;}
        p.gazeX=Smooth(p.gazeX,gx,dt,26);p.gazeY=Smooth(p.gazeY,gy,dt,25);
        p.earAim=Smooth(p.earAim,p.gazeX,dt,10);
        p.lookX=Smooth(p.lookX,p.earAim,dt,5.8);p.lookY=Smooth(p.lookY,p.gazeY,dt,6.3);
        p.focus=Smooth(p.focus,Math.Max(alert*.6,Math.Max(hunt,play)),dt,4.8);
        p.anticipate=Smooth(p.anticipate,windup,dt,23);p.settle=Smooth(p.settle,cool,dt,15);
        p.kick=Smooth(p.kick,kick,dt,30);p.brace=Smooth(p.brace,brace,dt,10);p.swipe=Smooth(p.swipe,swipe,dt,14);
        p.noseDip=Smooth(p.noseDip,dip,dt,12);p.followThrough=Smooth(p.followThrough,grab,dt,14);
        p.toyX=Smooth(p.toyX,bx,dt,16);p.toyY=Smooth(p.toyY,by,dt,16);
        // Even a fast cursor jump must carry the feather around, not through, the face.
        if(action==Act.Wand && follow)p.toyY=Math.Max(p.toyY,WandFloor(p.toyX));
        p.play=Smooth(p.play,play,dt,9);p.hunt=Smooth(p.hunt,hunt,dt,8);p.swat=Smooth(p.swat,swat,dt,31);p.pounce=Smooth(p.pounce,strike,dt,26);
        p.groom=Smooth(p.groom,groom,dt,6);p.lick=Smooth(p.lick,lick,dt,19);p.smug=Smooth(p.smug,sq,dt,6);p.joy=Smooth(p.joy,happy,dt,9);
        tilt+=.17*p.listening;lift+=.21*p.listening;
        p.turn=Smooth(p.turn,turn,dt,12);p.tilt=Smooth(p.tilt,tilt,dt,12);p.lift=Smooth(p.lift,lift,dt,14);
        p.protest=Smooth(p.protest,drag,dt,10);p.stretch=Smooth(p.stretch,stretch,dt,4);p.rest=Smooth(p.rest,nap,dt,nap>0?2.5:5.5);
        p.walk=p.weights[7];Details(dt);
        // Integrate actual distance in a pursuit, not elapsed frames. A full
        // cycle covers exactly the same distance used for stance in Pose.
        double distance=hasTravel?travelled:dt*64*p.pace*(p.walk>.001?p.walk:1);
        if(action!=Act.StretchBack)p.step+=2*Math.PI*distance/(72*p.Stride);
        travelled=0;hasTravel=false;
        if(t>=nextBlink && hunt+play+p.reach<.3 && p.rest<.2){blinkAt=t;blinkSpan=(blinkNo%3==1?.48:.24);nextBlink=t+pauses[blinkNo++%pauses.Length];}
        double phase=(t-blinkAt)/blinkSpan;
        p.blink=Math.Max(Math.Max(p.yawn,p.stretch*.96),Math.Max(p.swipe,Key(phase,0,0,.32,1,.48,1,1,0)));
        if(action==Act.Boop)p.blink=Math.Max(p.blink,Key(age,0,0,.1,1,.22,1,.39,0));
        p.tailHello=p.replyTilt=0;AnswerLook();TurnPortrait(dt);
        p.tuckPaw=Smooth(p.tuckPaw,action==Act.Paw?Key(age,0,0,.19,1,.48,.89,.73,.28,1.12,0):0,dt,21);
        if(action==Act.Wake)p.blink=1-Ease((age-.72)/.88);
        if(action==Act.Drowsy)p.blink=Math.Max(p.blink,Key(age%3,0,0,.6,.1,1.38,1,1.93,1,2.74,0,3,0));
    }
}

static partial class Test {
    public static void Interaction(){
        Directory.CreateDirectory("work/touch");
        var m=new Motion();m.Start(Act.Watch,4);
        double dt=1.0/25;bool rub=false,ask=false,right=false,left=false,hit=false,miss=false,pat=false;
        using(var log=new StreamWriter("work/touch/trace.txt"))for(int i=0;i<240;i++){
            Point q;
            if(i<14)q=new Point(52+6*i,63);
            else if(i<36)q=new Point(129+27*Math.Sin(.29*(i-14)),63);
            else if(i<55)q=new Point(114,136);
            else if(i<102)q=new Point(131+32*Math.Sin(.35*(i-55)),138);
            else if(i<145)q=new Point(179,111);
            else if(i<166)q=new Point(209,171+22*Math.Sin((i-145)*.42));
            else if(i<192)q=new Point(47,166+18*Math.Sin((i-166)*.4));
            else if(i<209)q=new Point(211,154);
            else if(i<217)q=new Point(208,162+6*(i-209));
            else q=new Point(54,141);
            if(i==192)m.Start(Act.Wand,10,true);
            m.Sense(dt,q,false,true);
            if(m.age>m.duration && !m.AskAgain())m.Start(Act.Watch,3);
            m.Tick(dt,q);var p=m.pet;
            rub|=m.action==Act.Rub && p.joy>.92;pat|=m.action==Act.Pat;ask|=m.action==Act.Ask;
            right|=i<192 && p.reach>.88 && p.reachSide==1;left|=i<192 && p.reach>.88 && p.reachSide==-1;
            hit|= i>=192 && p.t-p.hitAt<.07;miss|=i>=217 && p.reach>.88 && p.t-p.hitAt>.5;
            var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                dc.PushTransform(new ScaleTransform(2,2));p.Paint(dc);dc.Pop();}
            Save(v,640,576,"work/touch/"+i+".png");
            log.WriteLine("{0} {1} {2} {3} {4:F2} {5:F2} {6} {7:F2}",i,(int)q.X,(int)q.Y,m.action,p.joy,p.reach,p.reachSide,p.t-p.hitAt);
        }
        if(!rub || !pat || !ask || !right || !left || !hit || !miss)throw new Exception("Touch sequence (rub/pat/ask/right/left/hit/miss): "+rub+" "+pat+" "+ask+" "+right+" "+left+" "+hit+" "+miss);
    }
    static void LiftSequence(){
        Directory.CreateDirectory("work/ears");
        var m=new Motion();m.pet.style=8;
        for(int i=0;i<96;i++){
            if(i==0 || i==80)m.Start(Act.Watch,3);
            if(i==12)m.Start(Act.Pat,1.5,true);
            if(i==15)m.Start(Act.Lift,10);
            if(i==47)m.Start(Act.Squint,2.2);
            m.Tick(1/24.0,new Point(137,115));
            var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                dc.PushTransform(new ScaleTransform(2,2));m.pet.Paint(dc);dc.Pop();}
            Save(v,640,576,"work/ears/"+i+".png");
        }
    }
    static void FaceSheet(bool full){
        Directory.CreateDirectory("work/moods");
        var acts=new[]{Act.Watch,Act.Squint,Act.Rub,Act.Listen,Act.Ambush,Act.Lift,Act.Drowsy,Act.Nap,Act.Alert,Act.Roll,Act.Wash,Act.Box};
        int[] ticks={11,31,44,21,55,25,24,58,27,42,10,37};
        for(int j=0;j<acts.Length;j++){
            var m=new Motion();m.Start(acts[j],5);for(int k=0;k<ticks[j];k++)m.Tick(1/32.0,new Point(137,115));
            foreach(int s in new[]{8,7}){
                m.pet.style=s;var view=new DrawingVisual();using(var dc=view.RenderOpen()){dc.PushTransform(new ScaleTransform(3,3));m.pet.Paint(dc);dc.Pop();}
                Save(view,960,864,"work/moods/"+s+"_"+j+".png");
                var icon=new DrawingVisual();using(var pen=icon.RenderOpen()){pen.PushTransform(new ScaleTransform(4,4));m.pet.IconDrawing(pen);pen.Pop();}
                Save(icon,640,640,"work/moods/head"+s+"_"+j+".png");
            }
        }
        if(!full)return;
        var a=new Motion();a.pet.style=8;Directory.CreateDirectory("work/film");
        for(int i=0;i<204;i++){
            if(i==0||i==178)a.Start(Act.Watch,3);if(i==18)a.Start(Act.Listen,3);if(i==85)a.Start(Act.Squint,3);if(i==118)a.Start(Act.Rub,3);
            for(int j=0;j<2;j++)a.Tick(1/48.0,new Point(135,117));
            var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                dc.PushTransform(new ScaleTransform(2,2));a.pet.Paint(dc);dc.Pop();}
            Save(v,640,576,"work/film/"+i+".png");
        }
    }
    static void Save(DrawingVisual v,int w,int h,string path){
        var rt=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);rt.Render(v);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(rt));using(var fs=File.Create(path))enc.Save(fs);
    }
    static void Portrait(Motion m,int frame){
        var v=new DrawingVisual();RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.NearestNeighbor);using(var dc=v.RenderOpen()) {dc.PushTransform(new ScaleTransform(4,4));m.pet.Paint(dc);dc.Pop();}
        var rt=new RenderTargetBitmap(1280,1152,96,96,PixelFormats.Pbgra32);rt.Render(v);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(rt));using(var fs=File.Create("work/portrait"+frame+".png"))enc.Save(fs);
    }
    public static void Render(bool full){
        FaceSheet(full);
        LiftSequence();
        var motions=new[]{new Motion(),new Motion()};
        for(int s=0;s<motions.Length;s++)motions[s].pet.style=8-s;
        var seq=new[]{Act.Squint,Act.Rub,Act.Wand,Act.Catch,Act.Wash,Act.Nap,Act.Stretch,Act.Lift,Act.Walk,Act.Watch,Act.Curl,Act.Roll,Act.Loaf,Act.Eat,Act.Box,Act.Yawn,Act.Ambush,Act.Walk,Act.Wand,Act.Roll,Act.Watch};
        int[] lengths={20,45,38,48,32,40,22,18,24,16,42,50,34,32,38,30,103,77,58,64,25};int frame=0;
        Directory.CreateDirectory("work/frames");
        for(int a=0;a<seq.Length;a++){
            foreach(var m in motions)m.Start(seq[a],a==17?4.8:10,a==17);
            for(int j=0;j<lengths[a];j++,frame++){
                foreach(var m in motions){m.Tick(1/32.0,new Point(135,117));m.Tick(1/32.0,new Point(135,117));}
                if(!full && j!=lengths[a]/2)continue;
                if(frame==295 || frame==10 || frame==42 || frame==203 || frame==324 || frame==370 || frame==234 || frame==480 || frame==412 || frame==445 || frame==167 || frame==127 || frame==117 || frame==89)Portrait(motions[0],frame);
                var v=new DrawingVisual();RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
                using(var dc=v.RenderOpen())for(int s=0;s<motions.Length;s++){dc.PushTransform(new TranslateTransform(320*s,0));motions[s].pet.Paint(dc);dc.Pop();}
                var rt=new RenderTargetBitmap(640,288,96,96,PixelFormats.Pbgra32);rt.Render(v);
                byte[] pix=new byte[640*288*4];rt.CopyPixels(pix,2560,0);
                for(int s=0;s<motions.Length;s++){int count=0;for(int y=0;y<288;y++)for(int x=0;x<320;x++)if(pix[(y*640+320*s+x)*4+3]>120)count++;if(count<10000 || count>71000)throw new Exception("Invalid render: "+seq[a]+"/"+s);}
                var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(rt));using(var fs=File.Create("work/frames/"+frame.ToString("000")+".png"))enc.Save(fs);
            }
        }
    }
}




