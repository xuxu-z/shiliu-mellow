using System;
using System.Windows;
using System.Windows.Media;

sealed partial class Sixteen {
    // Each support has its own contact plane. Only the return stroke lifts off it.
    bool CustomArms {get{return board+nest+sprawl+weights[3]+Math.Max(0,weights[1]-mask*2)>.41 && roll<.04 && groom<.4 && box<.4 && walk<.24;}}
    static double EaseIn(double f){f=Clamp01(f);return f*f*(3-2*f);}
    void AdjustForm(ref double x,ref double y,ref double angle){
        if(board>.001){
            double beat=rakeTime*1.52+.08*Sin(2*rakeTime),strength=board*dig;
            double sway=Sin(beat*2*Math.PI),pull=-Math.Cos(4*Math.PI*(beat-.06));
            double dx=(pull*3.7+1.6*Sin(beat*2.7))*strength,dy=(3.6*pull+1.4*sway)*strength;
            x+=dx-4*strength;y+=dy;angle+=sway*3.6*strength;v[53]+=dx;v[54]+=dy;
            foreach(int i in new[]{3,5,21,23,25,27}){v[i]+=dx;v[i+1]+=dy;}
            // The two hocks absorb the pull; toes stay on the ground.
            double load=(3.6*sway+2.3*pull)*strength;
            v[37]+=load;v[38]+=load;v[42]-=load;v[41]-=load*1.1;
            v[10]-=load*.62;v[12]-=load*.7;v[46]-=load*.65;
            v[7]+=dx*.3;v[8]+=dy*.5;v[45]+=dx*.25;v[51]-=strength*(9+6*sway);
            for(int i=29;i<=33;i+=4){
                double f=beat+(i==29?0:.5);f-=Math.Floor(f);
                double stroke=f<.6?EaseIn(f/.6):1-EaseIn((f-.6)/.4);
                double up=f<.6?0:Sin(Math.PI*(f-.6)/.4);
                v[i]+=dx+strength*(stroke-.5)*8;v[i+1]+=dy-strength*up*4;
                v[i+2]+=strength*(stroke*25-9);v[i+3]-=strength*up*9;
            }
            // Stagger the tracks in depth and prevent the returning paw clipping the planted one.
            if(board>.65){v[42]=Math.Min(v[42],v[34]-20);v[35]=Math.Max(v[35],v[31]+28);v[31]=Math.Max(34,v[31]);}
        }
        if(nest>.001){
            double breathe=Sin(t*1.75)*nest;
            v[6]-=2*breathe;v[8]-=2.3*breathe;v[10]-=breathe;
            v[31]+=nest*3*Sin(t*.87);v[51]+=nest*5*Sin(t*1.09);
            y+=breathe;angle+=.9*breathe;
        }
        if(knead>.001){
            double sway=press*knead;v[53]+=5*sway;x+=5*sway;
            v[3]+=4*sway;v[27]=v[3];v[6]+=3*Math.Abs(sway);v[32]+=knead*5;v[36]+=knead*2;
        }
        if(box>.001){
            // The cat ducks behind the rim as a unit, not by compressing its spine.
            double lower=dipBox*box;
            y-=97*dipBox*(1-box);x+=lower*10;
            for(int i=4;i<=28;i+=2)v[i]+=lower*47;
            v[54]+=lower*47;v[46]+=lower*31;
            v[31]+=3*Sin(2*t)*box;v[35]+=3*Sin(2*t+.45)*box;
        }
        if(hanging>.001){
            double phase=t*5.2+pullUp*5, tilt=Sin(phase), effort=Sin(pullUp*Math.PI);
            double swing=hanging*(.7*Sin(3.4*t)+.45*tilt)*(1-.5*pullUp);
            for(int i=3;i<=27;i+=2)v[i]+=swing*10*Clamp01((v[i+1]-120)/90);
            v[53]+=3*swing;v[45]+=10*swing;v[51]+=20*swing;angle+=3*swing;
            x+=3*swing;y+=3*hanging*Sin(phase*2);
            for(int i=37;i<=41;i+=4){
                double side=i==37?-1:1, bend=EaseIn(.5+.5*side*tilt);
                v[i]+=9*swing+side*4*hanging*bend;
                v[i+1]+=hanging*(4-8*bend);
                v[i+2]+=13*swing+side*hanging*(4+17*bend+5*Sin(phase*2));
                v[i+3]-=hanging*((30+9*effort)*bend+4*effort);
                // Fold the feet between the planted forepaws as the chest clears the lip.
                double tuck=EaseIn((pullUp-.42)/.24);
                Pull(i+2,148+side*20,239-17*bend-37*EaseIn((pullUp-.66)/.19),tuck);
                v[i+1]-=tuck*10;

            }
        }
    }
    void FormLegs(bool behind,bool standing,bool sleeping,bool grounded){
        double stand=board+knead;
        if(standing){
            c.PushOpacity(EaseIn((stand-.08)/.32));
            if(behind){Limb(37,false,true,0,13,true);}else{
                // Rounded thigh, folded knee and narrow hock. The sock ends at the heel.
                T(v[41],v[42]);S(1,(v[44]-v[42])/106);
                c.PushTransform(new MatrixTransform(1,0,(v[43]-v[41]-10)*board/106,1,0,0));
                const string haunch="M19 -12 Q35 5 25 37 Q20 50 21 62 Q23 73 18 98 L17 108 H-4 Q-3 87 -9 76 C-18 60 -34 54 -31 31 Q-29 12 -11 4";
                var fade=new LinearGradientBrush(Colors.Transparent,Colors.White,90);fade.GradientStops.Add(new GradientStop(Colors.White,.36));
                c.PushOpacityMask(fade);A(haunch,fur,ink,line*.91);c.PushClip(G(haunch));
                A("M-12 76 Q-5 80 2 82 L1 79 Q10 83 21 78 L29 110 H-14Z",white);
                FurAt(new Point(0,36),28,.61,.78,false,.62);
                if(Pencil)Tooth(new Rect(-86,-40,158,156),.8);Pop(2);
                A("M-28 34 Q-29 47 -15 59 M-14 54 Q-11 60 -5 62",null,"#55716B73",1.1);Pop(3);
                T(v[41]+6+(v[43]-v[41]-10)*board,v[44]);S(1,.87);A("M-10 -7 Q-22 -6 -23 5 C-23 13 -15 15 -7 14 L7 14 Q18 12 13 -7",white,ink,line);
                A("M-16 12 Q-17 8 -14 6 M-8 14 Q-9 10 -6 8",null,"#B18E82",1.1);Pop(2);
            }Pop();
        }
        if(sleeping && !behind){
            c.PushOpacity(EaseIn(nest));T(v[41],v[42]);
            A("M9 -21 C-29 -32 -44 -7 -28 15 Q-20 23 -6 26",null,"#94645F63",line);
            A("M-9 21 C-12 17 -38 12 -44 21 Q-50 30 -38 33 C-27 36 -11 32 0 29",white,ink,line);
            A("M-40 32 Q-42 28 -38 26 M-33 34 L-32 29",null,"#B69784",1);Pop(2);
        }
        if(grounded)GroundArm(behind?29:33,behind);
    }
    void GroundArm(int index,bool far){
        Point a=Pt(index),e=Pt(index+2);Vector d=e-a;
        if(d.Length<1)return;
        double w=far?13:16;Vector n=new Vector(-d.Y,d.X);n.Normalize();
        Point elbow=a+d*.46+new Vector(8,10);
        var geo=new StreamGeometry();using(var q=geo.Open()){
            q.BeginFigure(a+n*w,true,true);q.BezierTo(elbow+n*w,e+new Vector(21,-13),e+new Vector(-3,-8),true,true);
            q.LineTo(e+new Vector(0,10),false,false);q.BezierTo(e+new Vector(21,10),elbow-n*(w*.95),a-n*w,true,true);
            q.QuadraticBezierTo(a-d*.29,a+n*w,false,false);
        }
        string color=far?"#E9DBCE/#CEBBB0":white;
        c.DrawGeometry(B(color),null,geo);c.PushClip(geo);
        Sleeve(a,e,new Vector(4,5),far?1:0);
        if(Pencil)Tooth(CoatRegion(),.85);Pop();
        var seam=new LinearGradientBrush(Colors.Transparent,Colors.White,0){MappingMode=BrushMappingMode.Absolute,StartPoint=a,EndPoint=a+d*.39};
        c.PushOpacityMask(seam);c.DrawGeometry(null,P(ink,line*.91),geo);Pop();
        T(e.X,e.Y);S(far?.9:1,far?.87:1);
        A("M5 -8 C-6 -12 -18 -9 -19 -2 Q-24 2 -19 7 Q-15 12 -8 10 Q-2 13 5 10 L9 8",color,ink,line*.94);
        A("M-19 6 Q-18 2 -13 1 M-12 10 Q-12 5 -7 4",null,"#AA9489",1.12);
        if(board>.6 && e.Y>(far?216:231))A("M-18 6 L-21 9 M-11 10 L-13 12",null,"#985E4D",1.1);
        Pop(2);
    }
    // When switching props fade out the old support before the next one appears.
    double PropAlpha(double weight,double rate){
        double other=Math.Max(0,board+box+nest+pillow-weight);
        return EaseIn((weight-other)*rate);
    }
    void ScratchBoard(){
        c.PushOpacity(PropAlpha(board,1.6));T(0,(1-board)*9);
        O(99,262,93,9,"#263C251B");
        A("M9 248 L16 215 L177 215 L185 249 L181 262 Q180 266 173 266 L18 266 Q12 266 11 261Z","#D9A870/#AD6F44","#805A42",1.5);
        A("M9 248 L16 215 Q17 212 23 212 H169 Q175 212 176 216 L185 248 Q186 252 181 252 L15 252 Q10 252 10 248Z","#F6D39B/#DCA36A","#99643D",1.4);
        A("M14 248 L20 216 H170 L179 248Z","#C18D58/#DEAB6E");
        for(int i=0;i<38;i++){
            double u=i/38.0;L(21+149*u,217,15+163*u,247,"#A66D46",1.35);L(23+149*u,217,17+163*u,247,"#F1C387",1.2);
        }
        A("M14 253 H181 L178 263 H16Z","#85B7AD/#548C83");
        for(int j=0;j<24;j++)L(21+j*6.6,257,24+j*6.6,257,"#9FE8F3DE",.85);
        A("M84 253 H110 V264 H84Z","#FBEACB");O(97,259,5,2.4,"#B06C47");A("M100 259 L104 256 V262Z","#B06C47");
        if(board>.68){O(v[31],228,19,3,"#362C1B12");O(v[35],243,20,3,"#352C1B12");}Pop(2);
    }
    void PawLabel(double x,double y,double scale){
        T(x,y);S(scale,scale);T(-160,-258);
            A("M142 245 Q159 247 178 245 L178 270 Q158 272 142 270Z","#DA946A/#BA704F","#95593F",1.2);
            O(160,260,5.6,3.8,"#FFF0D5");for(int j=0;j<4;j++)O(152.5+5*j,252+Math.Abs(j-1.5)*2,1.9,2.4,"#FFF0D5");
        Pop(3);
    }
    // A padded top, stitched front seam and leather badge from the bed.
    public DrawingImage MusicSeat(){
        var g=new DrawingGroup();using(var dc=g.Open()){
            c=dc;dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,280,84));
            O(140,76,123,7,"#372A392F");
            A("M3 36 Q4 12 33 7 C75 1 208 1 247 7 Q276 12 277 36 L275 55 Q273 78 249 79 Q140 84 31 79 Q6 77 5 55Z","#C2DFCC/#90BFAE/#578B82","#486F69",1.6);
            A("M9 27 Q11 10 38 7 Q136 -2 242 7 Q270 9 271 27 Q248 34 140 32 Q30 34 9 27Z","#FFF3DB/#F8E8CF/#D9B699","#BB9B7C",1.35);
            A("M17 21 Q20 14 35 12 M243 11 Q259 13 263 21 M36 24 L44 22 M237 22 L244 24",null,"#CEAB84",1.4);
            A("M4 32 Q6 22 18 23 C79 29 198 29 262 23 Q275 21 276 32 L275 51 Q271 76 250 78 Q137 83 30 78 Q8 75 5 51Z","#B8DCCA/#8ABCA9/#679E90","#486F69",1.5);
            A("M8 33 Q11 26 19 27 C90 33 194 33 261 27 Q270 26 272 33",null,"#E5F3DC",2.2);
            for(int j=0;j<28;j++){
                double x=18+j*8.9, y=77-(x-140)*(x-140)*.00039;
                L(x,y,x+4,y,"#D7EBD7",1.1);
            }
            // Recessed enamel dial with a little vinyl record on the left.
            dc.DrawRoundedRectangle(B("#FFF4DE/#FFF9EB"),P("#648B7D",1.15),new Rect(46,32,188,42),11,11);
            O(26,51,17,17,"#E7F1D8","#5A8075",1.2);O(26,51,14.6,14.6,"#4C6664/#34474A");
            O(26,51,11.8,11.8,null,"#738887",.7);O(26,51,9,9,null,"#738887",.6);
            O(26,51,6.4,6.4,"#F4A274");O(26,51,2,2,"#FFF1CD");
            PawLabel(254,51,.84);c=null;
        }
        g.Freeze();return new DrawingImage(g);
    }
    void Bed(bool front){
        c.PushOpacity(PropAlpha(nest,1.65));T(0,5*(1-nest));
        if(!front){
            O(160,265,141,16,"#30294037");
            A("M7 204 C1 132 64 97 155 96 C248 92 313 126 313 194 Q315 243 269 258 H48 Q11 248 7 204Z","#C2DFCC/#90BFAE/#578B82","#486F69",1.8);
            A("M14 190 C19 128 81 101 155 103 C234 98 296 126 305 181",null,"#E6F3DE",3);
            A("M24 205 C14 149 81 120 152 119 C235 115 289 140 298 202 Q268 241 150 243 Q53 244 24 205Z","#699D90/#44776E","#6A9584",1.4);
            for(int i=0;i<7;i++){
                double dx=(i-3)*39,dy=dx*dx*.0023;
                Curve(Pt(158+dx,102+dy),Pt(155+dx*.94,114+dy),Pt(153+dx*.92,119+dy),Pt(155+dx*.88,132+dy),"#73936F63",1.3);
            }
            A("M18 202 C26 172 68 152 137 153 Q285 140 301 201 Q307 253 158 258 Q14 256 18 202Z","#F8E8CF/#FFF3DB/#D9B699","#BB9B7C",1.4);
            A("M28 202 Q52 202 63 213 M282 207 Q279 211 266 209 M85 239 L103 235 M232 237 L220 234",null,"#D2AE8D",1.6);
            O(162,219,120,23,"#2D6D4636");
        }else{
            A("M7 191 Q8 175 22 174 Q31 174 36 189 C41 226 83 239 156 239 C240 239 279 230 286 184 Q289 171 301 173 Q313 175 313 193 L308 227 C300 265 246 278 158 278 C69 278 17 264 11 232Z","#B8DCCA/#8ABCA9/#679E90","#486F69",1.7);
            A("M11 193 Q14 177 23 179 C32 180 27 202 48 218 C68 238 109 245 156 245 C232 245 276 234 286 206 Q291 174 302 179 Q308 179 309 190",null,"#E5F3DC",2.7);
            for(int j=0;j<35;j++){
                double a=(j+.2)*Math.PI/35,b=a+.046;
                L(160+141*Math.Cos(a),212+56*Sin(a),160+141*Math.Cos(b),212+56*Sin(b),"#D7EBD7",1.1);
            }
            PawLabel(160,258,1);
            A("M37 232 Q44 244 59 248 M268 246 Q281 238 284 232",null,"#608D81",1.4);
        }Pop(2);
    }
    void ClimbingLeg(int i){
        Point a=Pt(i),e=Pt(i+2);double sign=i==37?-1:1;
        double fold=Clamp01((75-(e.Y-a.Y))/38);
        Point knee=a+(e-a)*.44+new Vector(sign*(12+16*fold),-5-7*fold);
        Point hock=a+(e-a)*.76+new Vector(-sign*4,5);
        var g=new StreamGeometry();using(var q=g.Open()){
            q.BeginFigure(a+new Vector(-18,0),true,true);
            q.BezierTo(knee+new Vector(-24,0),hock+new Vector(-10,1),e+new Vector(-10,0),true,false);
            q.LineTo(e+new Vector(11,0),false,false);
            q.BezierTo(hock+new Vector(10,1),knee+new Vector(24,0),a+new Vector(18,0),true,false);
            q.QuadraticBezierTo(a+new Vector(0,-25),a+new Vector(-18,0),true,false);
        }
        c.DrawGeometry(B(fur),P(ink,line),g);c.PushClip(g);
        O(e.X,e.Y+4,26,22,white);if(Pencil)Tooth(CoatRegion(),.85);Pop();
        T(e.X,e.Y);R(-sign*(7+fold*20));S(.92,.9);
        A("M-11 -7 Q-19 -3 -15 8 Q-12 15 -5 13 Q2 16 7 13 Q18 12 14 2 Q14 -4 9 -7",white,ink,line);
        A("M-7 12 Q-9 7 -6 4 M3 13 Q1 7 4 4",null,"#AE9289",1.1);Pop(3);
    }
    void HangingArm(int i){
        Point a=Pt(i),e=Pt(i+2);double sign=i==29?-1:1;
        Vector d=e-a;if(d.Length<1)return;
        Vector n=new Vector(-d.Y,d.X);n.Normalize();
        Vector flex=new Vector(sign*(10+25*Clamp01(1-d.Length/72)),3);
        Point middle=a+d*.53+flex;
        var g=new StreamGeometry();using(var q=g.Open()){
            q.BeginFigure(a-n*15,true,true);
            q.QuadraticBezierTo(middle-n*16,e-n*11,true,false);
            q.LineTo(e+n*11,false,false);
            q.QuadraticBezierTo(middle+n*16,a+n*15,true,false);
            q.QuadraticBezierTo(a-d*.21,a-n*15,true,false);
        }
        var seam=new LinearGradientBrush(Colors.Transparent,Colors.White,0){MappingMode=BrushMappingMode.Absolute,StartPoint=a-d*.07,EndPoint=a+d*.32};
        c.PushOpacityMask(seam);
        c.DrawGeometry(B(white),P(ink,line),g);c.PushClip(g);Sleeve(a,e,flex*.6,i==29?1:0);if(Pencil)Tooth(CoatRegion(),.85);Pop(2);
    }
    void HookPaws(){
        foreach(int i in new[]{31,35}){
            T(v[i],v[i+1]);R((i==31?-1:1)*(8+4*Sin(t*2.7)));
            A("M-13 6 C-19 -3 -12 -13 -4 -12 Q2 -16 8 -11 Q18 -9 14 4 C13 11 8 12 4 11 Q-3 15 -7 11 Q-13 12 -13 6Z",white,ink,line);
            A("M-7 11 Q-9 5 -6 2 M4 11 Q1 4 5 1",null,"#AA9489",1.15);Pop(2);
        }
    }
    void Carton(bool front){
        c.PushOpacity(PropAlpha(box,1.75));T(0,(1-box)*12);
        if(!front){
            O(154,265,124,10,"#29382D24");
            A("M39 184 L67 146 H236 L265 184 V221 H39Z","#A66D45/#74442C","#835335",1.6);
            A("M65 146 L45 123 L21 162 L40 184Z M236 146 L254 124 L285 159 L265 184Z","#F6D3A3","#A26A43",1.5);
        }else{
            A("M39 181 H265 L258 257 Q258 264 252 264 H53 Q46 264 46 258Z","#EBC18D/#D29962","#895A3F",1.8);
            A("M139 184 H165 V265 L160 261 L154 264 L146 261 L139 264Z","#FFDEA9");
            A("M40 181 H265 L282 204 Q283 208 278 208 H27 Q22 208 24 204Z","#FBDCAB/#EDBD81","#9E6B45",1.6);
            A("M65 225 L72 231 H82 L89 224 V239 Q77 251 65 239Z","#A36447");O(72,236,1.5,1.5,"#FCE4BC");O(82,236,1.5,1.5,"#FCE4BC");
            A("M217 242 H241 M223 238 V220 M218 225 L223 219 L228 225 M235 238 V220 M230 225 L235 219 L240 225",null,"#A86B47",1.8);
        }Pop(2);
        if(front && InCarton && !emptyProp){
            c.PushOpacity(PropAlpha(box,2.7));
            for(int i=31;i<=35;i+=4){
                T(v[i],181+(1-box)*12);O(0,15,17,4,"#354A3021");
                A("M-15 3 Q-17 -9 -9 -12 Q4 -18 13 -9 Q18 0 14 11 Q9 19 -1 16 Q-13 17 -15 3Z",white,ink,line);
                A("M-10 15 Q-12 11 -9 8 M1 16 Q-2 13 1 9",null,"#BC9A88",1.1);
                if(i==31)A("M-14 -7 Q-6 -18 11 -10 L14 -3 Q7 0 2 -3 L3 0 Q-8 -3 -14 0Z",fur);Pop();
            }Pop();
        }
    }
}

