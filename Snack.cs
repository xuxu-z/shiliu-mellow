using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;

sealed partial class Sixteen {
    public bool sniffing;
    public double holdSnack,nibble,portion,packetAngle;
    public Point packetStart;
    public int taste;
    public static readonly string[] snackColors={"#DD6457","#D08E36","#48978B","#916D9B"};
    public static DrawingImage Packet(int flavor){
        var group=new DrawingGroup();using(var dc=group.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(-15,-6,30,106));
            var artist=new Sixteen{c=dc,taste=flavor};artist.Tube(1);
        }
        var image=new DrawingImage(group);image.Freeze();return image;
    }
    void Tube(double fullness){
        string paint=snackColors[taste];
        S(1,.68+.32*fullness);
        A("M-6 11 Q-6 5 -4 4 C-7 -3 3 -5 4 1 Q7 4 5 12Z","#FAD198/#D88654","#A75D3F",1.12);
        A("M-9 7 L-4 9 L1 7 L5 9 L9 7 L10 24 Q8 55 12 95 L7 93 L2 95 L-2 93 L-7 95 L-12 94 Q-8 42 -10 19Z",paint,"#703F42",1.23);
        A("M-9 15 Q0 18 9 14 L9 51 Q1 58 -9 54Z","#FFF1D1");
        A("M-8 9 L-5 11 L-6 88 L-10 90Z","#55FFFFFF");
        O(0,35,8,9,paint);A("M-6 35 Q-1 28 3 34 L6 31 L6 39 L3 36 Q-2 42 -6 35Z","#FFF3CD");
        O(-3,35,.76,.76,ink);L(-9,89,9,89,"#99FFF2D9",1.5);L(-6,65,5,65,"#FEE2BB",1.4);L(-5,69,5,69,"#FEE2BB",1.2);Pop();
    }
    // Sitting spline -> upright chest, narrower waist, weight on the two hocks.
    static readonly double[] begging={148,79,0, 112,106, 150,81,186,101,190,155, 191,194,218,215,196,237, 178,251,121,247,111,220, 99,194,93,133,112,106,
        111,169,127,153, 182,169,167,155, 120,204,115,251, 179,204,186,251, 193,223,264,284,290,185,249,168, 147,149,44,57,0};
    void SnackBody(ref double x,ref double y,ref double angle){
        double k=holdSnack;if(k<.001)return;
        x+=(148-x)*k;y+=(80+2.3*nibble-y)*k;angle+=(1.5*Sin(t*3)-angle)*k;
        for(int i=3;i<v.Length;i++)v[i]+=(begging[i]-v[i])*k;
    }
    void SnackGrip(double x,double y){
        double k=holdSnack,raise=EaseIn(k*1.32),bend=Sin(raise*Math.PI);
        double lipY=y+29+2*nibble;
        Point tip=packetStart+(Pt(x,lipY)-packetStart)*EaseIn(k*1.45);
        double roll=packetAngle+2*Sin(t*3);
        double px=tip.X-38*Sin(roll*Math.PI/180),py=tip.Y+39-7*(1-portion);
        T(tip.X,tip.Y);R(roll);Tube(portion);Pop(2);
        c.PushOpacity(EaseIn(k*4));
        for(int j=0;j<2;j++){
            int a=j==0?29:33;double sign=j==0?-1:1;
            v[a]=x+sign*(26+10*k);v[a+1]=179+3*Sin(t*3)-k*4;
            v[a+2]=(1-raise)*(j==0?105:146)+(px+sign*22)*raise+sign*18*bend;
            v[a+3]=251+(py+sign*3-251)*raise;
            Limb(a,j==0,false,0,sign*9);
        }
        Pop();
    }
}
sealed partial class Companion {
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int SnackStyle(IntPtr h,int field);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SnackStyle(IntPtr h,int field,int style);
    Window packet;
    static readonly string[] flavors={"金枪鱼","鸡肉","三文鱼","鲜虾"};
    int favoriteTaste;
    bool snacking,gripped;
    double snackTime,biteTime,closeTime;
    void FoodPage(){
        var page=Page("喂食与猫条");
        page.Children.Add(Gap(Label(petName+"最爱「"+flavors[favoriteTaste]+"」 · 会跑得更快",13,Accent,true),0,6,0,9));
        var grid=new UniformGrid{Columns=2};page.Children.Add(grid);
        for(int i=0;i<4;i++){
            int k=i;var tube=new Image{Width=15,Height=47,Source=Sixteen.Packet(k),RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(12)};
            var title=Label(flavors[k]+(favoriteTaste==k?" ♥":""),14,TextInk,true);
            var row=Row(tube,Gap(title,12));row.HorizontalAlignment=HorizontalAlignment.Center;
            grid.Children.Add(Gap(Btn(flavors[k],row,58,Run(delegate{StartSnack(k);}),favoriteTaste==k?Peach:Neutral),3,3,3,3));
        }
        page.Children.Add(Gap(Label("移动鼠标引她靠近，停一下让她抱住。\n抓住后轻轻左右移动，右键菜单可收起。",12,Muted),0,8,0,10));
        var more=new UniformGrid{Columns=2};page.Children.Add(more);
        more.Children.Add(Gap(Btn("低头吃饭",Label("低头吃饭",13),32,Play(Act.Eat,6),Neutral),3,0,3));
        more.Children.Add(Gap(Btn("换最爱口味",Label("换最爱口味  ›",13,"#356E5F"),32,delegate{favoriteTaste=(favoriteTaste+1)%4;SaveFeatures();FoodPage();},"#E5F1E9"),3,0,3));
    }
    void StartSnack(int flavor){
        if(packet==null){
            packet=new Window{Owner=this,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,ShowActivated=false,ShowInTaskbar=false,IsHitTestVisible=false,Focusable=false};
            packet.SourceInitialized+=delegate{var h=new WindowInteropHelper(packet).Handle;SnackStyle(h,-20,SnackStyle(h,-20)|0x08000020);};
        }
        packet.Content=new Image{Source=Sixteen.Packet(flavor)};pet.taste=flavor;
        snackTime=biteTime=closeTime=0;snacking=pet.sniffing=true;gripped=false;pet.portion=1;
        brain.Start(Act.Watch,40);
    }
    void CancelSnack(){popup.IsOpen=false;StopSnack();}
    void StopSnack(){
        if(!snacking)return;
        snacking=gripped=pet.sniffing=false;pet.holdSnack=pet.nibble=pet.packetAngle=0;
        if(packet!=null && packet.IsVisible)packet.Hide();brain.Start(Act.Watch,1.6);
    }
    void SnackTick(double dt,Point pt){
        snackTime+=dt;bool fav=pet.taste==favoriteTaste;
        if(!gripped){
            if(snackTime>35){StopSnack();return;}
            Rect a=Area();double z=zoom;
            // Keep the reachable tip on-screen even when the cursor hugs an edge.
            var goal=new Point(Math.Max(a.Left,Math.Min(a.Right-Width,pt.X-148*z)),Math.Max(a.Top,Math.Min(a.Bottom-Height,pt.Y-116*z)));
            var tip=goal+new Vector(148*z,116*z);
            tip.X+=Math.Max(-65*z,Math.Min(65*z,pt.X-tip.X));tip.Y+=Math.Max(-35*z,Math.Min(72*z,pt.Y-tip.Y));
            packet.Width=30*z;packet.Height=106*z;packet.Left=tip.X-15*z;packet.Top=tip.Y-6*z;packet.Topmost=Topmost;
            if(!packet.IsVisible)packet.Show();
            if(snackTime<(fav?.34:.95) || popup.IsOpen)return;
            Vector diff=goal-new Point(Left,Top);double dist=diff.Length/z;
            if(dist>24){
                closeTime=0;if(Math.Abs(diff.X)>15*z)pet.side=diff.X<0?-1:1;
                Act gait=fav && dist>112?Act.Run:Act.Walk;
                if(brain.action!=gait)brain.Start(gait,40);
                double speed=(fav?360:168)*(.34+.66*Math.Min(1,dist/105));
                double length=Math.Min(dist,speed*dt*pet.walk);
                if(pet.facing!=pet.side)length=0;
                brain.Travelled(length);PositionAt(Left+diff.X*length/dist,Top+diff.Y*length/dist);
            }else{
                if(brain.action!=Act.Watch)brain.Start(Act.Watch,40);
                closeTime+=dt;
                if(closeTime<(fav?.24:.58) || pet.walk>.08)return;
                gripped=true;pet.packetStart=new Point((tip.X-Left)/z,(tip.Y-Top)/z);
                packet.Hide();pet.holdSnack=.01;pet.sniffing=false;
            }
            return;
        }
        biteTime+=dt;double end=fav?5.1:4.3;
        double rise=Math.Min(1,Math.Min(biteTime/.62,(end+.52-biteTime)/.52));
        rise=Math.Max(0,rise);pet.holdSnack=Math.Max(.01,rise*rise*(3-2*rise));
        if(biteTime>end)pet.packetStart=new Point(148,127);
        pet.nibble=biteTime<.54?0:.5+.5*Math.Sin(biteTime*(fav?15:11));
        pet.packetAngle+=(Math.Max(-18,Math.Min(18,(148-(pt.X-Left)/zoom)*.16))-pet.packetAngle)*(1-Math.Exp(-dt*6));
        pet.portion=Math.Max(0,1-biteTime/end);
        if(biteTime>=end+.51){StopSnack();brain.hunger=Math.Max(0,brain.hunger-.28);brain.comfort=Math.Min(1,brain.comfort+(fav?.31:.16));brain.bond=Math.Min(1,brain.bond+(fav?.03:.012));brain.Start(Act.NoseLick,1.42);}
    }
}
