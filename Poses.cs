using System;
using System.Windows;
using System.Windows.Media;

// All poses share an ordered silhouette. Interpolating the control points keeps
// the shoulders, hips, spine and paw contacts connected through a pose change.
sealed partial class Sixteen {
    public double curl,yawn,roll,loaf,eat,box;
    public readonly double[] weights={1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0};
    readonly double[] v=new double[58];
    // Head (x y angle), outline (4 cubic segments), two forelegs, two hind legs,
    // tail (root, control points and tip), white bib (center, radii, angle).
    static readonly double[][] shapes={
        new double[]{120,92,4, 99,112, 149,97,208,125,222,179, 234,211,253,256,214,259, 169,263,118,242,100,197, 89,177,92,137,99,112,
            111,176,105,251, 151,172,146,253, 201,214,185,248, 202,210,185,248, 211,239,279,283,310,184,260,158, 129,158,38,51,-6},
        // Side sleeper: cheek lies on the outstretched, spotted foreleg.
        new double[]{88,210,-28, 72,201, 99,148,199,140,249,177, 278,199,285,249,247,257, 208,267,123,261,92,250, 75,245,61,218,72,201,
            131,238,53,248, 151,227,114,254, 220,223,196,244, 226,207,193,247, 248,212,303,268,211,269,164,259, 136,224,57,36,5},
        // Curled around her own tail.
        new double[]{128,207,32, 75,167, 110,113,221,121,249,177, 280,234,232,269,174,265, 106,267,58,250,58,211, 57,191,63,179,75,167,
            106,225,130,248, 143,222,162,247, 216,212,168,243, 226,199,167,243, 248,204,280,274,99,285,84,222, 118,219,53,35,23},
        // Long stretch, hips high and paws reaching well past the nose.
        new double[]{102,199,-9, 94,175, 149,176,172,112,222,118, 276,124,273,188,240,197, 203,202,149,244,108,231, 83,222,72,187,94,175,
            112,211,39,246, 144,210,81,254, 217,163,194,247, 237,161,241,251, 241,153,302,135,245,45,279,68, 119,211,40,26,-4},
        // Stalk, before the short pounce.
        new double[]{172,185,8, 57,180, 84,132,172,159,193,186, 212,213,193,249,169,255, 135,266,60,267,46,237, 38,220,43,199,57,180,
            137,219,161,250, 172,220,196,253, 83,227,105,247, 77,221,101,250, 61,222,5,217,64,148,32,131, 158,224,43,34,6},
        // Belly up, rear feet kick while forepaws hold the ribbon.
        new double[]{90,201,-54, 72,220, 97,168,174,157,224,177, 270,190,270,249,222,257, 171,269,120,267,95,254, 81,247,69,238,72,220,
            134,194,142,134, 146,222,183,154, 218,198,219,131, 227,224,259,155, 231,227,268,277,299,233,287,199, 156,209,66,38,-9},
        // Loaf: both paws disappear under the brisket.
        new double[]{106,162,-4, 79,164, 137,143,223,144,250,191, 273,230,255,260,208,262, 152,266,81,272,65,242, 55,222,64,182,79,164,
            94,221,98,245, 143,222,126,245, 206,210,192,242, 202,210,184,242, 240,209,297,267,195,270,163,256, 114,222,52,40,-5},
        // Four-foot walking profile, mirrored for the other direction.
        new double[]{80,134,-5, 77,144, 117,112,198,117,229,139, 253,156,247,199,215,206, 172,199,106,218,86,198, 73,189,65,158,77,144,
            94,171,87,244, 121,172,118,253, 199,166,199,242, 221,164,228,253, 234,157,279,148,244,60,279,67, 106,176,37,45,-12},
        // Crouch down to the bowl.
        new double[]{91,200,-4, 93,164, 132,130,199,109,235,147, 270,186,241,222,203,214, 169,207,123,232,101,214, 82,200,75,177,93,164,
            118,192,111,251, 147,190,149,252, 212,178,200,248, 228,173,236,251, 233,169,275,157,264,89,286,101, 117,205,37,36,-8},
        // Perch in the cardboard box.
        new double[]{142,114,-4, 97,141, 131,115,224,118,241,172, 253,205,238,238,212,244, 152,250,86,242,84,213, 80,185,83,159,97,141,
            107,166,96,189, 190,163,199,189, 204,220,198,239, 205,226,197,237, 218,198,279,185,292,130,263,106, 146,177,45,49,3},
        // Grooming: sloping shoulders and a raised left paw.
        new double[]{109,127,-19, 88,144, 114,107,187,107,212,158, 233,198,258,259,203,260, 148,262,108,241,97,213, 82,179,87,160,88,144,
            110,199,119,163, 147,182,142,254, 210,213,177,250, 205,218,176,250, 216,233,290,264,292,219,260,204, 122,179,39,43,-12},
        // Leaning into a chin scratch.
        new double[]{132,91,0, 104,109, 155,88,200,134,216,176, 242,224,236,258,199,259, 142,261,103,242,98,199, 92,168,99,133,104,109,
            113,175,108,252, 150,179,156,253, 193,220,183,247, 197,206,186,249, 221,233,269,266,304,195,255,118, 133,154,37,54,1},
        // Held up: toes dangle and the hind legs try to find the floor.
        new double[]{144,91,-6, 117,108, 147,93,192,116,197,149, 213,210,207,228,165,227, 126,227,108,206,104,166, 102,142,110,115,117,108,
            118,147,107,216, 175,144,187,210, 139,199,128,251, 178,198,173,252, 188,198,240,269,285,251,268,216, 145,158,42,56,0},
        // Floor scratch: weight travels back from the shoulders into high, planted haunches.
        new double[]{106,154,-8, 107,157, 145,153,181,108,224,110, 265,112,278,150,247,181, 219,195,170,205,136,208, 112,210,90,183,107,157,
            113,181,47,218, 145,182,87,233, 213,158,202,244, 237,159,247,251, 247,136,287,119,255,41,293,50, 124,184,39,34,11},
        // Long, supported sleep: cheek on one foreleg, hind feet and tail tucked along the bolster.
        new double[]{94,172,-17, 91,165, 126,123,208,126,246,155, 282,183,267,223,236,226, 190,233,133,229,105,217, 82,205,76,184,91,165,
            125,203,53,209, 147,205,92,222, 220,190,191,213, 232,185,209,219, 247,183,299,236,223,236,175,225, 125,202,45,34,7},
        // Kneading: two staggered front paws on the cushion, hind paws behind the ribcage.
        new double[]{102,113,-4, 92,133, 129,107,212,119,239,140, 269,166,261,218,224,219, 190,220,160,197,127,201, 98,201,79,159,92,133,
            102,176,77,235, 144,173,133,243, 206,161,199,238, 233,173,235,243, 239,157,307,167,245,65,283,66, 121,165,41,46,-7},
        // Window grip: long torso between the forelimbs; hips and feet hang below it.
        new double[]{148,104,0, 110,116, 121,92,175,94,189,128, 200,164,203,191,174,205, 151,216,118,207,110,187, 104,166,103,135,110,116,
            115,149,82,88, 182,149,214,88, 125,181,113,254, 172,181,185,254, 170,192,209,231,246,236,262,200, 148,148,35,47,2}
    };
    Point Pt(int i){return new Point(v[i],v[i+1]);}
    static Point Pt(double x,double y){return new Point(x,y);}
    static readonly Brush thighFade=ThighFade();
    static Brush ThighFade(){
        var mask=new LinearGradientBrush(Colors.Transparent,Colors.White,90);
        mask.GradientStops.Insert(1,new GradientStop(Colors.Transparent,.08));mask.GradientStops.Insert(2,new GradientStop(Colors.White,.32));mask.Freeze();return mask;
    }
    void Limb(int idx,bool spotted,bool rear,double pads,double swing,bool far=false){
        Point a=Pt(idx),e=Pt(idx+2);Vector unit=e-a;if(unit.Length<.3)return;unit.Normalize();Vector n=new Vector(-unit.Y,unit.X);
        double w=(rear?20:15.5)-walk*1.4,tip=(rear?11.5:10.3)-walk*.8;Point b=a+(e-a)*.48+n*swing;
        var g=new StreamGeometry();using(var q=g.Open()){
            q.BeginFigure(a+n*w,true,true);q.QuadraticBezierTo(b+n*(w-1),e+n*tip,true,false);q.LineTo(e-n*tip,false,false);q.QuadraticBezierTo(b-n*(w-1),a-n*w,true,false);q.QuadraticBezierTo(a-unit*w*1.35,a+n*w,false,false);
        }
        // Fade the top of the near thigh into the flank, not the foot or the floor.
        bool blend=rear&&!far&&walk>.26;
        if(blend)c.PushOpacityMask(thighFade);
        c.DrawGeometry(B(far?(rear?"#777382/#666574":"#E5DAD5/#CBBFC2"):rear?fur:white),null,g);
        var seam=new LinearGradientBrush(Colors.Transparent,Colors.White,0){MappingMode=BrushMappingMode.Absolute,StartPoint=a-unit*3,EndPoint=a+unit*Math.Min(21,(e-a).Length*.45)};
        c.PushOpacityMask(seam);c.DrawGeometry(null,P(ink,line*.9),g);Pop();c.PushClip(g);
        if(!rear){
            // Right forearm: white elbow, long grey island, white toes.
            // Left forearm: grey shoulder, long uninterrupted white sock.
            bool patch=walk>.26 ? (idx==33)==((facing<0)!=mirror) : mirror?!spotted:spotted;
            Sleeve(a,e,n*swing*.5,patch?1:0);
        }
        if(rear){
            O(e.X,e.Y,17,18,far?"#D6CED0":white);
            if(walk>.1 || stretch>.1){T(a.X,a.Y);R(Math.Atan2(unit.Y,unit.X)*180/Math.PI-90);S((walk>.1 && side>0)?-1:1,1);
                A("M-25 3 Q-12 9 -10 15 L-11 13 Q-10 22 -17 30 L-23 30Z",white);Pop(3);}
        }
        if(!far)FurAt(b,Math.Atan2(unit.Y,unit.X)*180/Math.PI-(rear?42:90),.46,.75,!rear,.64);
        if(Pencil)Tooth(CoatRegion(),.85);
        if(!far){Curve(a+n*(w*.64),b+n*(w*.65),e+n*8,e+n*5,"#23A47F82",4);}
        Pop();
        if(blend)Pop();
        Foot(e,unit,pads,far);
    }
    void Foot(Point e,Vector unit,double pads,bool far){
        T(e.X,e.Y);double rot=Math.Atan2(unit.Y,unit.X)*180/Math.PI-90;
        rot*=1-.54*Clamp01(rest+stretch+walk+hunt);R(rot);double load=walk*Clamp01((e.Y-(far?237:247))/5);
        S(1-walk*.12+.045*load,1+.17*pads-walk*.12-.055*load);
        A("M-10 -3 Q-20 2 -15 11 Q-12 15 -5 14 Q2 17 8 14 Q18 13 15 5 Q15 1 10 -3",far?"#E4D9D4/#CCC1C0":white,ink,line*.94);
        A("M-8 14 Q-10 10 -7 8 M2 15 Q0 11 3 9",null,"#B49C97",1.25);
        if(Pencil){c.PushClip(G("M-10 -3 Q-20 2 -15 11 Q-12 15 -5 14 Q2 17 8 14 Q18 13 15 5 Q15 1 10 -3Z"));Tooth(new Rect(-78,-78,154,154),.67);Pop();}
        if(pads>.02){c.PushOpacity(Clamp01(pads));O(0,1,13,12,"#FFF7E8");O(-8-2*tuckPaw,-4,3.3,3.6,"#745762");O(0,-7-1.6*tuckPaw,3.2,3.8,"#F19A9A");O(8+2*tuckPaw,-4,3.3,3.6,"#F3A59D");O(0,4,6.7,5,"#E29394");Pop();}Pop(3);
    }
    void Props(){
        if(eat>.01){c.PushOpacity(eat);T(89,249);O(0,13,52,8,"#252E2633");A("M-43 -3 Q-46 19 -28 19 L29 19 Q44 19 44 -3Z","#A0D4C9/#70AEA6",ink,2);O(0,-3,44,9,"#FFFBF0",ink,2);O(0,-3,38,6,water?"#78C9DA":"#986340");if(water)A("M-22 -4 Q-13 -2 -5 -4 M5 -1 L13 -2",null,"#EDFFFF",1.5);else for(int i=0;i<12;i++)O(-32+i*5.5,-4+2*Sin(i*8),3.2,2.6,"#CD925F");O(0,9,5,4,"#FFF6D4");for(int j=-1;j<=1;j++)O(j*5,3+Math.Abs(j),2,2,"#FFF6D4");Pop(2);}
    }

    static readonly Brush softShade=Shade();
    static Brush Shade(){var b=new RadialGradientBrush(Color.FromArgb(85,71,54,54),Color.FromArgb(0,96,70,60));b.Freeze();return b;}
    // Project every white layer onto the same grain. No separate inset texture patch.
    Rect CoatRegion(){return new Rect(v[53]-150,v[54]-152,320,323);}
    static readonly Brush BrisketFade=Fade();
    static Brush Fade(){var b=new LinearGradientBrush(Colors.Transparent,Colors.White,90);b.GradientStops.Add(new GradientStop(Colors.White,.46));b.Freeze();return b;}
    static readonly double[] TurnFront={
        158,114,0, 112,141, 119,103,198,103,208,142, 223,197,204,219,176,224,
        145,233,113,221,109,194, 106,179,106,158,112,141,
        137,175,134,249, 183,175,186,251, 131,181,118,223, 188,181,201,224,
        162,193,215,164,203,107,184,67, 159,169,40,47,0};
    void Pose(out double x,out double y){
        Array.Clear(v,0,v.Length);for(int j=0;j<weights.Length;j++)for(int k=0;k<v.Length;k++)v[k]+=weights[j]*shapes[j][k];
        double run=gallop;
        double breath=Sin(t*(rest>.5?1.8:2.55)),wriggle=protest*Sin(t*16),stride=Sin(step),trot=walk*Math.Abs(stride);
        
        double pivot=0;
        if(facing>0 && weights[7]>.0001){
            // Mirror only the gait key, reversing spline direction to retain the winding.
            var g=shapes[7];double w=weights[7];
            v[0]+=w*(320-2*g[0]);
            for(int i=3;i<=27;i+=2){int j=3+(6-(i-3)+24)%24;v[i]+=w*(320-g[j]-g[i]);v[i+1]+=w*(g[j+1]-g[i+1]);}
            for(int i=29;i<=53;i+=2)v[i]+=w*(320-2*g[i]);v[2]-=2*w*g[2];v[57]-=2*w*g[57];
            // Opposite side views meet in a front-facing weight transfer, not a collapsed profile.
            pivot=EaseIn(2*Math.Min(w,weights[0]+weights[1]+weights[3]+weights[6]+weights[8]+board+nest+knead));
            for(int i=0;i<v.Length;i++)v[i]+=(TurnFront[i]-v[i])*pivot;
        }

        double sit=weights[0],petting=weights[11];
        x=v[0]+turn*14+lookX*6+25*pounce+5*wriggle+3*roll*Sin(t*6)-9*anticipate+6*settle+6*swat-5*brace+run*4;
        y=v[1]+noseDip+4-11*lift+3*smug+groom*(4*lick)+2*lookY-5*trot+breath*1.25+protest*5+10*pounce+eat*6*Sin(7*t)-10*yawn-4*box*Sin(t*4)-run*(2.5+3*Math.Max(0,Sin(step)));
        double angle=v[2]+replyTilt*5+lookX*5+settle*4-3*anticipate+tilt*15-smug*4+2*Sin(step)*walk+roll*7*Sin(5*t)+groom*6*Sin(t*5)+box*7*Sin(t*3)-run*4;
        x+=launch*23-crouch*8; y+=-launch*43+land*2; angle-=launch*10; x+=26*bite;y+=(208-y)*bite; y=Math.Max(y,83);Face=new Point(x,y);
        // The rib cage trails the head; the hind feet stay anchored through a strike.
        for(int k=3;k<=27;k+=2){double chest=Clamp01(1-Math.Abs(v[k]-v[0])/120);v[k]+=chest*(-6*anticipate+5*swat+turn*6);v[k+1]+=chest*(5*anticipate-5*pounce+2*settle);}
        v[53]+=13*pounce+turn*6+5*swat-5*anticipate;v[54]+=3*anticipate-3*swat;
        v[33]+=14*pounce-6*anticipate+6*swat; v[34]-=5*swat;
        v[45]+=hunt*4*anticipate*Sin(t*20);v[46]-=5*anticipate;
        v[7]-=brace*6;v[8]-=brace*10;v[10]-=brace*11;v[15]+=brace*6;v[16]-=brace*5;
        v[6]-=arch*20;v[8]-=arch*44;v[10]-=arch*18;v[46]-=arch*15;
        c.PushOpacity(Clamp01(1-nest-hanging-weights[12]));O(160,265,114+rest*16,9,"#18372A40");O(161,266,82,6,"#18372A40");Pop();
        Furnish(false);
        for(int i=4;i<=28;i+=2)v[i]+=(breath*2-4*trot)*Clamp01((260-v[i])/88);
        for(int i=3;i<=27;i+=2)v[i]+=14*pounce*Clamp01((v[i]-50)/90);
        // Four independent contacts. At speed the hind pair pushes off together
        // just before the forelegs reach. No sign flips at half-cycle boundaries.
        double stance=.59-.22*run;
        for(int i=29;i<=41;i+=4){
            bool rear=i>=37;
            double normal=i==29?0:i==33?.5:i==37?.65:.15;
            double fast=i==29?0:i==33?.11:i==37?.5:.61;
            double phase=step/(2*Math.PI)+normal+(fast-normal)*run;phase-=Math.Floor(phase);
            double swing=Clamp01((phase-stance)/(1-stance));
            double track=stance*.5-phase+EaseIn(swing);
            double arc=Sin(swing*Math.PI);arc*=arc;
            double weight=walk*(1-pivot);
            v[i+2]+=facing*weight*72*Stride*track;
            v[i+3]-=weight*(15+5*rush-6*creep+(rear?16:10)*run)*arc;
            v[i+1]+=weight*(3.1+3*run)*Sin(phase*2*Math.PI);
            if(rear)v[i]+=facing*run*7*Sin(phase*2*Math.PI);
        }
        v[31]+=7*wriggle-12*brace;v[32]-=9*wriggle+protest*9+stretch*3;
        v[53]+=facing*run*6;v[54]-=run*(3+2*Math.Abs(stride));
        v[35]+=swat*(toyX-v[35]-10)+pounce*51-7*wriggle-11*brace-6*anticipate+4*settle;
        v[36]+=swat*(toyY+15-v[36])-protest*7+9*wriggle-pounce*4-13*anticipate-14*settle-10*Sin(Math.PI*swat);
        // Reach constraint: the paw can miss a high bait instead of stretching through the face.
        if(swat>.01){
            double lean=swat*Clamp01((toyX-200)/58);
            v[33]+=lean*11;v[34]-=lean*5;v[53]+=lean*5;
            x+=lean*5;Face=new Point(x,y);
            double rx=v[35]-v[33],ry=v[36]-v[34],len=Math.Sqrt(rx*rx+ry*ry);if(len>99){v[35]=v[33]+rx*99/len;v[36]=v[34]+ry*99/len;}}
        v[31]-=weights[1]*8*Sin(t*1.8);v[32]+=weights[1]*2*Sin(t*2.7);
        v[32]=Math.Min(253,v[32]);v[36]=Math.Min(254,v[36]);
        if(groom>.01){v[31]+=groom*(4*Sin(t*3)-1)-31*swipe;v[32]+=groom*(9-6*lick)-59*swipe;}
        if(hunt>.001){v[31]+=hunt*pounce*18;v[32]-=hunt*pounce*6;}
        v[36]=Math.Min(254,v[36]);
        // Lower the chest, coil the rear, then leave the ground and land on both paws.
        double wiggle=wind*Sin(t*23);
        for(int i=3;i<=27;i+=2){double frontness=Clamp01((v[i]-45)/125);v[i]+=launch*(18+frontness*11)+land*18+wiggle*4*(1-frontness);v[i+1]+=crouch*(14*frontness-6)-launch*(26+frontness*16)+land*3;}
        v[45]+=launch*19+land*18;v[46]-=launch*22;v[51]+=wiggle*8;v[52]+=crouch*36-19*launch;
        v[53]+=launch*23+land*14;v[54]-=launch*32;
        v[41]+=launch*12+land*14;v[42]-=launch*27;
        for(int i=29;i<=33;i+=4){v[i]+=launch*28+land*12;v[i+1]-=launch*35;v[i+2]+=launch*(i==29?46:36)+land*(i==29?24:0);v[i+3]-=launch*(i==29?37:30);}
        int tapping=touchSide<0?31:35;
        v[tapping]+=touchSide*17*tuckPaw;v[tapping+1]-=49*tuckPaw;
        Reach();
        // Move the lifting shoulder with the reach so its grey cap meets the back.
        if(roll<.001 && !mirror)v[33]+=13*Math.Max(swat,reachSide>0?reach:0);
        RollTargets();
        Physical(ref x,ref y,ref angle,breath);
        Articulate(ref x,ref y,ref angle);
        double upright=Clamp01(sit+petting)*(1-pivot);
        ModelNeck(ref x,ref y,upright);PortraitPose(ref x,ref y,ref angle);SnackBody(ref x,ref y,ref angle);Face=Pt(x,y);
        // Hand off a limb as a unit: an outgoing rig must never paint a second paw.
        bool inBox=InCarton, washing=!inBox && groom>.48;
        bool hooked=!inBox && !washing && hanging>.42 && hanging>=board+nest+knead+walk;
        bool walking=!hooked && !inBox && !washing && weights[7]>.26;
        bool grounded=!hooked && !walking && !inBox && !washing && mask<.4 && CustomArms;
        bool flipped=!hooked && !walking && !inBox && !washing && !grounded && roll>.001 && roll>=board+nest+knead;
        int raised=flipped?33:reach>.001?(reachSide<0?29:33):swat>.001?33:0;
        bool wrapTail=(move==Act.TailWash || move==Act.SideSit || move==Act.TailPlay) && beat>.08;
        if(!wrapTail && curl<.99){c.PushOpacity(1-Clamp01(2*curl-.5));Train();Pop();}
        double feet=walk+stretch+eat+weights[12]+roll+hanging;
        double hideBody=PropAlpha(box,1.85);
        if(hideBody>0)c.PushClip(new RectangleGeometry(new Rect(0,0,320,186+94*(1-hideBody))));
        bool standing=!walking && !flipped && board+knead>.08 && board+knead>=Math.Max(nest,feet);
        bool sleeping=!standing && !walking && !flipped && nest>.08 && nest>=feet;
        FormLegs(true,standing,sleeping,grounded);
        if(flipped){
            // Far hock stays behind the silhouette as the hip rolls over.
            if(roll>.05){c.PushOpacity(Clamp01((roll-.05)*5)*Clamp01(1-2*hunt));FlexLeg(37,true,true,roll);Pop();}
            if(roll>.49)FlexLeg(29,false,true,roll);
        }else if(hooked){ClimbingLeg(37);ClimbingLeg(41);}
        else if(!standing && !sleeping && feet>.03){c.PushOpacity(Clamp01(feet*1.6));Limb(37,false,true,roll,.8+9*walk,walking);if(!walking || pivot>=.5)Limb(41,false,true,roll,-6-10*stretch);Pop();}
        if(holdSnack>.001){c.PushOpacity(EaseIn(holdSnack*2));Limb(37,false,true,0,5);Limb(41,false,true,0,-4);Pop();}
        if(move==Act.Rear && beat>.01){c.PushOpacity(beat);O(129,251,26,12,white,ink,line);Pop();}
        if(walking && pivot<.5)Limb(29,false,false,0,-3,true);
        if(hooked && edgeGrip<155){HangingArm(29);HangingArm(33);}
        var body=new StreamGeometry();using(var q=body.Open()){q.BeginFigure(Pt(3),true,true);for(int i=5;i<29;i+=6)q.BezierTo(Pt(i),Pt(i+2),Pt(i+4),true,false);}
        c.DrawGeometry(B(fur),P(ink,line),body);c.PushClip(body);
        O(v[41]+6,v[42]+10,50,45,"#23625B6D");
        if(Cel){T(v[41],v[42]);A("M-53 76 Q40 17 -18 -49 L-8 -44 L-12 -54 Q10 -47 16 -34 L16 -42 Q51 -9 58 59 L17 90Z","#4F433D52");Pop();}
        CoatBody();
        // The narrow white strip follows the underside, not the whole flank.
        double underside=Clamp01(walk+stretch+eat+weights[1]+hunt+board+nest+knead);
        if(underside>.002){
            c.PushOpacity(underside);
            Point chest=Pt(53),hip=Pt(41);Vector axis=hip-chest;
            T(chest.X,chest.Y);R(Math.Atan2(axis.Y,axis.X)*180/Math.PI);S(axis.Length/105,hip.X<chest.X?-1:1);
            A("M-5 9 Q29 13 43 23 L42 19 Q54 25 61 24 L58 21 Q75 25 87 18 L86 21 Q102 17 106 11 Q100 23 119 42 L123 68 H-15Z",white);
            Pop(4);
        }
        T(v[53]+side*walk*7,v[54]-3*trot);R(v[57]);S((v[55]-9*walk)/45,v[56]/50);
        A("M-39 -68 Q-3 -34 26 -41 L24 -38 Q31 -37 36 -39 L34 -35 C39 -31 50 -18 44 2 L48 0 Q46 23 30 35 L31 31 Q18 45 4 48 L6 44 L-4 51 L-10 45 Q-38 39 -44 11 L-45 16 Q-53 -12 -39 -68Z",white);
        A("M-25 16 L-22 22 M-19 24 L-12 30 M-5 32 L-2 37 M6 35 L10 31 M24 15 L22 23",null,"#B3D6C6BA",1.1);Pop(4);
        if(Pencil){c.PushClip(body);Tooth(CoatRegion(),.85);Pop();}
        GuardHairs(upright);
        if(walking && pivot<.5){Limb(41,false,true,0,-12*side);}
        double hind=Clamp01(sit+petting+groom+weights[1]+loaf+hunt)*Clamp01(1-2*(knead+board+nest+box+hanging))*Clamp01(1-weights[7]*3.5);
        if(flipped){
            hind*=1-Clamp01(roll*6);if(roll>.025){c.PushOpacity(Clamp01((roll-.025)*6)*Clamp01(1-2*hunt));FlexLeg(41,true,false,roll);Pop();}
        }
        hind*=1-EaseIn(holdSnack*2);if(!standing && !sleeping && hind>.01){c.PushOpacity(hind);T(v[41],Math.Min(218,v[42]+6)-5*launch);S(1-2*Clamp01(hunt),1);
            A("M-20 28 C-44 4 -14 -29 14 -14",null,"#796E76",line*.91);
            const string hock="M-1 32 C-14 29 -41 22 -44 35 Q-47 46 -21 44 Q-6 44 1 43 L6 40 Q10 37 10 34";
            c.PushOpacity(move==Act.ScratchEar?1-beat:1);A(hock,white,ink,line*.91);
            if(Pencil){c.PushClip(G(hock));Tooth(new Rect(-92,-48,168,174),.6);Pop();}Pop(4);}
        if(hooked && edgeGrip>=155){HangingArm(29);HangingArm(33);}
        FormLegs(false,standing,sleeping,grounded);
        if(hunt>.005 && !worldHunt)Toy();
        if(wrapTail && move!=Act.SideSit)Train();
        if(inlineFeather)DrawFeather(c,featherLocal,featherSide,featherTime);
        bool front=inBox || washing || hooked || grounded;
        if(front || walking)raised=0;
        double show=Clamp01(1-loaf*1.2*(1-sprawl)-curl);
        if(washing)Limb(33,false,false,0,3);
        if(holdSnack>.001)show*=1-EaseIn(holdSnack*4);
        if(!front && show>.01){
            c.PushOpacity(show);
            if(flipped){if(roll<=.49)FlexLeg(29,false,true,roll);}
            else if(move==Act.Rear)FlexLeg(29,false,false,beat);
            else if((!walking || pivot>=.5) && raised!=29 && mask<.4)Limb(29,true,false,Math.Max(protest*.8,tuckPaw*(touchSide<0?.85:0)),-2);
            if(raised!=33 && (move==Act.Air || move==Act.TailPlay || move==Act.Rear || move==Act.LowTap))FlexLeg(33,false,false,beat);
            else if(raised!=33)Limb(33,walking,false,Math.Max(protest*.65,tuckPaw*(touchSide>0?.85:0)),2+side*walk*5);
            Pop();
        }
        if(sit+petting+groom>.01){c.PushOpacity(Clamp01((sit+petting+groom)*1.3));c.PushOpacityMask(BrisketFade);T(v[53],v[54]);S(.91,1);
            const string chest="M-33 -22 C-41 -1 -43 21 -26 33 L-25 30 Q-13 44 0 46 L-2 41 L6 44 Q25 35 31 25 L32 28 Q46 9 35 -17Z";
            A(chest,white);
            if(Pencil){c.PushClip(G(chest));S(1/.91,1);T(-v[53],-v[54]);Tooth(CoatRegion(),.85);Pop(3);}
            A("M-25 22 Q-26 25 -21 29 M-13 31 L-9 36 L-9 32 M6 35 L10 30 M25 25 L28 19 M-6 14 L-2 20 L1 16 M12 20 L14 17",null,"#B2D3BAA6",1.07);Pop(4);}
        Throat(upright,body);
        c.PushClip(body);c.DrawEllipse(softShade,null,Pt(x+4,y+35),60,28);Pop();

        // Keep the toy visible in front of a resting leg. The whole
        // grasping limb, including its wrist, crosses to the near plane.
        bool grasp=flipped || Math.Max(reach,swat)>.38;
        if(grasp)ToyWand();
        if(raised!=0 && show>.01){
            c.PushOpacity(show);
            FlexLeg(raised,false,false,flipped?roll:Math.Max(swat,reach));
            Pop();
        }
        if(!grasp)ToyWand();
        
        T(x,y);R(angle);double hs=.95*(1-.09*walk-.055*rest-.075*stretch-.072*board-.035*knead-.045*hanging);S(hs*(1-.025*doubtful),hs*(1+.012*breath));headScale=hs;headAngle=angle;Head();Pop(3);if(hideBody>0)Pop();
        if(holdSnack>.001)SnackGrip(x,y);
        if(hooked)HookPaws();
        if(washing)FlexLeg(29,false,false,.12+.12*swipe);
        if(mask>=.4 && !front && !flipped && !walking && raised!=29)FlexLeg(29,false,false,.1);
        Furnish(true);
        if(!wrapTail && curl>.01){c.PushOpacity(Clamp01(curl*2-.5));Train();Pop();}
        if(eat>.01 && box<=.01)Props();
        if(wrapTail && move==Act.SideSit)Train();
        EarScratch();DrawGift();Feedback(x,y);

    }
}


