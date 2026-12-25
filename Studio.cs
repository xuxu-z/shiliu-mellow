using System;
using System.Windows;
using System.Windows.Media;

sealed partial class Motion {
    public double baseline;
    public bool Asleep {get{return action==Act.BellySleep||action==Act.Dream||action==Act.Nap||action==Act.Curl||action==Act.Flat||action==Act.Mask||action==Act.Nest||action==Act.Cushion;}}
    void StudioTick(double dt,ref double gait){
        var p=pet;
        // Lower the stride before reversing the rig. The chest stays between the feet.
        if(p.facing!=p.side){if(p.walk<.07)p.facing=p.side;else gait=0;}
        p.swivel=Smooth(p.swivel,p.facing==p.side?0:1,dt,11);
        p.rakeTime=action==Act.Scratch?Math.Max(0,age-.55):p.rakeTime;
        p.dig=Smooth(p.dig,action==Act.Scratch?Ease((age-.37)/.38)*Ease((duration-age)/.46):0,dt,13);
        p.press=Smooth(p.press,action==Act.Knead?Sin(age*5.4):0,dt,24);
        p.flat=Smooth(p.flat,action==Act.Flat||action==Act.Cushion?1:0,dt,4);
        p.sprawl=Smooth(p.sprawl,action==Act.Flat?1:0,dt,4);
        p.mask=Smooth(p.mask,action==Act.Mask?Ease((age-.48)*1.8):0,dt,7);
        p.pillow=Smooth(p.pillow,action==Act.Cushion||action==Act.Knead?1:0,dt,7);
        p.dipBox=Smooth(p.dipBox,action==Act.PeekBox?Key(age%4.5,0,0,.7,0,1.3,1,2.4,1,2.8,.24,3.3,.44,3.66,0):0,dt,12);
        p.wipe=Smooth(p.wipe,action==Act.Groom?1:0,dt,8);
        p.spring=Smooth(p.spring,action==Act.Vault?Key(age,0,0,.28,.08,.56,1,.76,1,1.1,0):0,dt,17);
        p.snuggle=Smooth(p.snuggle,action==Act.Nuzzle?Sin(age*4.6)*Ease(age*3):0,dt,10);
    }
}
sealed partial class Sixteen {
    public double edgeGrip,pullUp,sprawl,facing=1,knead,press,flat,mask,nest,pillow,board,rakeTime,dig,dipBox,wipe,hanging,spring,snuggle;
    void Pull(int i,double x,double y,double weight){v[i]+=(x-v[i])*weight;v[i+1]+=(y-v[i+1])*weight;}
    void Articulate(ref double x,ref double y,ref double angle){
        double relax=flat*loaf;
        if(hanging>.01)y+=hanging*(12-10*pullUp);
        if(mask>.01){y-=mask*4;angle+=mask*5;}
        x+=10*snuggle+relax*12;y+=relax*42+dipBox*97+5*knead+9*spring;
        angle+=relax*14+snuggle*5+mask*7;v[54]+=relax*13;
        for(int i=29;i<=33;i+=4){
            double sign=i==29?-1:1,up=Math.Max(0,press*sign);
            v[i]+=knead*(sign*3+press*3);v[i+1]+=knead*(5-up*6);
            v[i+2]+=knead*(sign*3-up*5);v[i+3]-=pillow*5+knead*up*17;
            Pull(i,113+sign*19,225,sprawl);Pull(i+2,75+sign*23,248+sign*4,sprawl);
            Pull(i+2,148+sign*66,88,hanging);
            v[i+3]-=spring*(21+sign*6);
            if(edgeGrip>0){
                double grip=EaseIn((1-pullUp)*6),shift=Sin(Math.PI*pullUp);
                Pull(i+2,148+sign*(66-5*pullUp+3*shift),edgeGrip-2-2*shift*(1+sign*Sin(10*t)),grip);
                v[i+1]+=pullUp*24*grip;
            }
        }
        Pull(29,128,231,mask);Pull(31,83+1.6*Sin(2*t),211,mask);
        if(wipe>.001){v[31]-=wipe*swipe*6;v[32]-=wipe*swipe*9;}
        for(int i=37;i<=41;i+=4)v[i+3]-=spring*30;
        AdjustForm(ref x,ref y,ref angle);
        // The dream twitch happens after RollTargets. Preserve separations on the final frame too.
        if(roll>=.5){
            v[43]=Math.Min(301,Math.Max(v[43],v[39]+34));v[39]=Math.Min(v[39],v[43]-34);
            v[35]=Math.Min(v[35],v[39]-34);v[31]=Math.Min(v[31],v[35]-34);
        }
        // Thigh and wrist travel are limited in local coordinates; preserve the
        // far-side overlap in a walk but keep the two planted forepaws apart.
        if(cross<.05 && walk<.08 && roll<.02 && groom<.08 && hunt<.08 && curl<.1 && board<.1 && mask<.1 && reach<.05){
            double d=Math.Max(0,32-(v[35]-v[31]))*.5;v[31]-=d;v[35]+=d;
        }
        for(int i=29;i<=41;i+=4){
            Vector arm=Pt(i+2)-Pt(i);double limit=i<37?106:111;
            if(arm.Length>limit && roll<.02 && hunt<.02){var tip=Pt(i)+arm*(limit/arm.Length);Pull(i+2,tip.X,tip.Y,1);}
            v[i+2]=Math.Max(19,Math.Min(301,v[i+2]));v[i+3]=Math.Min(260,v[i+3]);
        }
    }
    bool InCarton {get{return box>.4 && box>nest+board+pillow;}}
    void Furnish(bool front){
        if(!front && pillow>.005){
            c.PushOpacity(PropAlpha(pillow,1));A("M39 238 C49 223 249 222 274 233 Q309 241 282 267 C254 280 57 280 36 267 Q20 251 39 238Z","#FCE0C0/#D58F76",ink,1.5);
            A("M36 252 C84 271 253 267 285 249",null,"#FFE7CB",3);Pop();
        }
        if(nest>.003)Bed(front);
        if(board>.003 && !front)ScratchBoard();
        if(box>.003)Carton(front);
    }
}
