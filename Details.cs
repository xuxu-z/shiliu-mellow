using System;
using System.Windows;
using System.Windows.Media;
sealed partial class Motion {
    double landing,lastSleepTap=-99,dreamTouch,tailRoot,ruffle,soft,brisk,lastBrush=-9;
    int lastDirection,reversals;
    public double boredom,drive=.34,comfort=.24,hunger=.19,trust=.4,curiosity=.36;
    public bool stealth,braking;
    void Stroke(double dt,Point q,Vector delta,double travel){
        if(travel<13.5*dt || travel>1170*dt)return;
        Spot z=pet.Part(q);
        if(z==Spot.Back || z==Spot.Tail && q.X<246 || action==Act.Arch && q.X>155 && q.Y>110){
            if(delta.X>0 && travel<360*dt)soft=Unit(soft+travel*.027);
            if(delta.X< -45*dt)ruffle=Unit(ruffle+travel*.022);
            if(z==Spot.Tail && q.X<246)tailRoot=1;
        }
        if(z!=Spot.Brow && z!=Spot.Ear)return;
        if(pet.t-lastBrush>.45)reversals=lastDirection=0;
        lastBrush=pet.t;
        if(travel/dt<158){soft=Unit(soft+.02*travel);return;}
        int dir=Math.Sign(Math.Abs(delta.X)>Math.Abs(delta.Y)?delta.X:delta.Y);
        if(lastDirection*dir<0 && ++reversals>=2){brisk=1;reversals=0;}lastDirection=dir;
    }
    void Details(double dt){
        var p=pet;double t=p.t;
        bool play=p.featherGame||p.hunt>.25||action==Act.Fish||action==Act.Air||action==Act.Wand;
        bool cuddles=Touching||action==Act.Arch||action==Act.Nuzzle;
        boredom=Unit(boredom+dt*(Asleep?-.04:play||cuddles?-.22:.011));
        comfort=Unit(comfort+dt*(cuddles?.25:action==Act.Lift?-.28:-.003));
        drive=Unit(drive+dt*(play?-.065:Asleep?.002:.007));
        hunger=Unit(hunger+dt*(action==Act.Eat?-.27:.0019));
        trust=Unit(trust+dt*(cuddles?.12:action==Act.Lift?-.11:.001));
        curiosity=Unit(curiosity+dt*(p.walk>.4?-.106:Asleep?0:.007));
        if(p.featherGame && action==Act.Walk)energy=Unit(energy-.012*dt);
        landing=Math.Max(0,landing-dt);tailRoot=Math.Max(0,tailRoot-dt*.72);
        ruffle=Math.Max(0,ruffle-dt*1.35);brisk=Math.Max(0,brisk-dt*1.45);soft=Math.Max(0,soft-dt*.77);dreamTouch=Math.Max(0,dreamTouch-dt*1.5);
        double dreamAge=age%(action==Act.Dream?4.3:12.9);
        p.dream=Smooth(p.dream,Asleep?Math.Max(dreamTouch,Key(dreamAge,0,0,1.7,0,1.88,1,2.52,.8,2.9,0)):0,dt,18);
        p.wink=action==Act.Wake?Ease(age/.5):0;
        p.earL=8*Math.Pow(Math.Max(0,Sin(t*2.39)),24)*Sin(24*t)+11*p.dream*Sin(t*23)+brisk*15+ruffle*12;
        p.earR=10*Math.Pow(Math.Max(0,Sin(t*1.32-.8)),26)*Sin(20*t)+8*dreamTouch+13*ruffle-7*brisk*Sin(22*t);
        p.arousal=Smooth(p.arousal,Unit(excitement+.7*p.react+.7*p.wind+(play?.4:0)),dt,5);
        p.jolt=brisk*Sin(23*t)+landing*Sin(26*landing);p.rump=tailRoot;
        if(ruffle>.1){p.turn+=ruffle*(1-p.turn);p.joy*=1-ruffle;p.tilt+=ruffle*(.56-p.tilt);}
        if(cuddles || Ready)p.joy=Math.Max(p.joy,.95*soft);
        p.cross=Smooth(p.cross,action==Act.Cross?1:0,dt,6);
        p.rush=Smooth(p.rush,p.walk*Ease((p.pace-1.6)/1.9),dt,10);
        double sprint=action==Act.Run?1:action==Act.Walk?Ease((p.pace-2.1)/1.2):0;
        p.gallop=Smooth(p.gallop,sprint*p.walk,dt,sprint>0?11:14);
        // Cascaded low-pass links: the tip keeps going briefly after a brake or pivot.
        double tailTarget=p.swivel*p.side*17+p.facing*(p.stop*15-p.gallop*6)+p.shiver*8*Sin(t*12);
        p.tailMid=Smooth(p.tailMid,tailTarget,dt,13);
        p.tailEnd=Smooth(p.tailEnd,p.tailMid,dt,8);
        p.creep=Smooth(p.creep,stealth?p.walk:0,dt,8);
        p.stop=Smooth(p.stop,braking?p.walk:0,dt,12);
        p.fish=Smooth(p.fish,action==Act.Fish?Ease((age-.3)/.45):0,dt,12);
        p.move=action;p.ageNow=age;p.beat=Ease(age/.42)*Ease((duration-age)/.36);
        p.drop=Sin(landing*Math.PI/.65);
    }
}
sealed partial class Sixteen {
    public double swivel,earL,earR,dream,wink,arousal,cross,rush,creep,stop,fish,ageNow,beat,jolt,rump,drop;
    public Act move;
    public bool fineFur=true,tailPhysics=true,smoothPose=true;
    public double tailMid,tailEnd,gallop;
    public double Stride{get{return 1+rush*.31-creep*.19+gallop*.61;}}
    void Physical(ref double x,ref double y,ref double angle,double breath){
        double sway=Sin(step),up=Math.Abs(sway),s=walk*(1-weights[3]);
        double down=19*creep+8*stop+8*drop;
        angle+=8*jolt+4*stop*facing; y+=down+5*creep-4*rush*up;x+=s*4*sway-5*stop*facing;
        double shoulders=s*sway*4,hips=-s*Sin(step-.53)*3;
        v[30]+=shoulders+down;v[34]+=down-shoulders;v[38]+=hips;v[42]-=hips;
        for(int i=3;i<=27;i+=2){
            double front=Clamp01(1-Math.Abs(v[i]-v[53])/100),above=Clamp01((248-v[i+1])/79);
            v[i+1]+=above*((down+shoulders)*front+(hips-rump*10)*(1-front)-2.5*rush*up);
            v[i+1]-=front*above*breath*(rest*2+.6);v[i]+=s*2.8*Sin(step+(1-front)*1.4)*above;
        }
        v[54]+=down+shoulders-1.55*breath;v[46]+=hips-rump*10;v[52]-=19*rump;
        double a=ageNow,k=beat;
        if(swivel>.01){x+=side*9*swivel;angle+=side*swivel*7;v[side<0?32:36]-=swivel*12;v[side<0?44:40]-=swivel*7;}
        if(dream>.01){v[31]+=dream*7*Sin(t*17);v[32]-=dream*6*Math.Abs(Sin(t*17));v[35]+=dream*4*Sin(t*21);v[43]+=dream*6*Sin(16*t);angle+=dream*2*Sin(t*14);}
        if(move==Act.BellySleep){v[40]+=dream*9*Sin(t*15);v[44]-=dream*9*Sin(t*15);}
        if(move==Act.Lift){v[40]-=protest*(12+12*Sin(14*t));v[44]-=protest*(12-12*Sin(14*t));v[39]+=protest*10*Sin(14*t);v[43]-=protest*10*Sin(14*t);}
        if(move==Act.Nuzzle){x+=k*10*Sin(a*4.6);y+=k*(6-9*EaseIn((a-.32)/.42));}
        if(cross>.01){Pull(31,157,243-17*Sin(Math.PI*cross),cross);Pull(35,110,254,cross);}
        if(move==Act.SideSit){v[41]+=k*15;v[43]+=k*21;v[13]+=k*18;v[15]+=k*17;x-=k*6;angle-=k*5;}
        if(featherGame && reach>.06 && targetPaw.Y<162 && move==Act.Watch){
            int other=reachSide<0?35:31;double f=EaseIn(reach*.94);
            Pull(other,other==35?192:77,151+8*Sin(t*6),f);y-=5*f;
        }
        if(move==Act.Cross){angle+=2*Sin(t*1.4);}
        if(move==Act.Rear){v[13]-=k*12;v[17]-=k*18;v[18]+=k*15;v[19]-=k*16;v[20]+=k*18;v[53]+=k*7;}
        if(move==Act.Rear || move==Act.Air || move==Act.LowTap || move==Act.TailPlay){
            double tap=.5+.5*Sin(a*7),both=move==Act.Rear?k:0;
            if(move==Act.LowTap){Pull(35,238+24*tap,245-19*tap,k);}
            else {Pull(31,65,136-28*tap,both);Pull(35,202+11*tap,move==Act.TailPlay?192+19*tap:156-45*tap,k);y-=7*both;}
        }
        if(move==Act.StretchBack){v[43]+=k*32;v[44]-=k*18;v[39]+=k*15;v[31]-=k*13;v[35]-=k*9;}
        if(move==Act.Rail){Pull(31,68,258,k);Pull(35,122,258,k);y-=k*16;}
        if(move==Act.HindWash || move==Act.TailWash){
            double back=move==Act.HindWash?1:0;
            x+=k*(19+back*24);y+=k*(14+back*9);angle-=k*(34+16*back);
            v[3]+=k*25;v[4]+=k*38;v[27]=v[3];v[28]=v[4];v[6]+=k*41;v[8]+=k*21;
            v[25]+=k*16;v[26]+=k*28;v[53]+=k*12;v[54]+=k*35;v[56]-=k*14;
            v[29]+=k*11;v[30]+=k*15;v[34]+=k*18;
        }
        if(move==Act.SideHop){double bounce=23*k*Math.Abs(Sin(5*a)),shift=k*12*Sin(5*a);x+=shift;y-=Math.Min(bounce,Math.Max(0,y-82));for(int i=4;i<=54;i+=2){v[i]-=bounce;v[i-1]+=shift;}}
        y=Math.Max(82,y);
    }
    void EarScratch(){
        if(move!=Act.ScratchEar || beat<.01)return;
        // Taper from the haunch into a folded hock. Keep the hip seam open.
        Point a=Pt(41),e=Pt(174+4*Sin(19*t),114+8*Sin(19*t));
        e=Pt(185,250)+(e-Pt(185,250))*beat;
        c.PushOpacity(beat);var shape=new StreamGeometry();using(var q=shape.Open()){
            q.BeginFigure(a+new Vector(-26,12),true,true);
            q.BezierTo(a+new Vector(-24,22),a+new Vector(17,26),a+new Vector(15,-3),true,true);
            q.BezierTo(a+new Vector(14,-17),e+new Vector(11,31),e+new Vector(8,4),true,true);
            q.LineTo(e+new Vector(-8,3),true,true);
            q.BezierTo(e+new Vector(-5,42),a+new Vector(-6,-21),a+new Vector(-14,-16),true,true);
            q.QuadraticBezierTo(a+new Vector(-27,-9),a+new Vector(-26,12),false,true);
        }
        c.DrawGeometry(B(fur),P(ink,line*.85),shape);c.PushClip(shape);FurAt(a,12,.48,.65,false,.8);Pop();
        T(e.X,e.Y);R(-13);A("M-9 5 Q-16 -5 -8 -12 Q-1 -17 7 -12 Q14 -10 10 5 Q7 12 -5 11Z",white,ink,1.3);
        A("M-4 -13 L-3 -8 M3 -13 L3 -9",null,"#B19189",1.1);Pop(3);
    }
    void FishToy(){
        A("M18 0 Q38 -20 36 -7 L34 12 Q31 17 18 2Z","#69AAA8",ink,1.4);
        O(-4,0,26,15,"#A4DBD2/#569895",ink,1.4);A("M-8 -13 Q-1 -2 -8 13 M2 -12 Q9 0 2 12",null,"#E6F3C9",3);O(-18,-3,2,2,ink);
        A("M-28 3 L-23 4 M-13 9 L-10 10",null,"#476F66",1.4);
    }
}

