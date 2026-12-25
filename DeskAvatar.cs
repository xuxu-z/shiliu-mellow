using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Host owns time, settings, media and persistence. An avatar only consumes snapshots
// and returns user intents. No Windows handles, file paths or key data in this contract.
enum DeskAction { Drag, Head, Kitten, Tail, Timer, Fish, Music, Work, Voice, Lamp, Screen, Plant, Menu }
struct DeskFrame {
    public double Time, Delta, Idle, BeatAge;
    public DeskBeat Beat;
    public long Fish;
    public Point Cursor;
    public DeskAction Touch;
    public bool ActiveMusic, ReactMusic, Focus, Alarm, Paused, Sound, Lamp, Speech;
    public string Timer, Music, Name;
}
interface IDeskAvatar {
    FrameworkElement View {get;}
    long Drawn {get;}
    DeskAction Pick(Point local);
    void Advance(DeskFrame frame);
    void Reply(DeskAction action,string line);
    void Reset();
}
sealed class DeskAvatar:FrameworkElement,IDeskAvatar {
    public FrameworkElement View {get{return this;}}
    public long Drawn {get;private set;}
    const double Offset=50;
    struct Layer {public BitmapSource Image;public Rect Box;}
    readonly Dictionary<string,Layer> art=new Dictionary<string,Layer>();
    readonly Dictionary<string,FormattedText> labels=new Dictionary<string,FormattedText>();
    readonly Typeface font=new Typeface(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
    static SolidColorBrush Ink(string s){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));b.Freeze();return b;}
    static readonly Brush text=Ink("#375970"),paper=Ink("#F8FDFE"),mint=Ink("#D9F2F3"),coral=Ink("#BB594F"),gold=Ink("#FFC055"),dark=Ink("#373041"),pink=Ink("#FFADAB"),blue=Ink("#84BBD0"),white=Brushes.White;
    static Pen Round(Brush brush,double size){var p=new Pen(brush,size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};p.Freeze();return p;}
    static readonly Pen border=new Pen(blue,2.3), outer=Round(Ink("#373344"),16), inner=Round(Ink("#393644"),12), band=new Pen(Ink("#292738"),13), ribbon=new Pen(coral,18);
    static readonly Geometry bubbleTail=Geometry.Parse("M448 46 Q451 56 438 63 Q459 60 462 46");
    static readonly Geometry lightMask=Geometry.Parse("M375 94 L432 91 Q451 90 448 117 L445 135 Q444 142 429 141 L374 141 Z M380 148 L438 144 Q457 143 454 171 L447 202 H384 Z M430 44 Q460 51 488 83 Q458 82 430 44 Z");
    static readonly Geometry heart=Geometry.Parse("M0 4C-15 -6 -6 -13 0 -7C6 -13 15 -6 0 4Z");
    static readonly Brush glow=new RadialGradientBrush(Color.FromArgb(130,255,227,149),Color.FromArgb(0,255,237,159));
    DeskFrame f;double mouseReach,mouseSlide,gaze,doze,typing,joy,catJoy,ear,replySince=-100,nextBlink=2.8,blinkAt=-8,blinkCounter;
    DeskAction reaction;string line="";bool wasAway,wasAlarm;
    public DeskAvatar(){Width=572;Height=536;Cursor=Cursors.Hand;
        foreach(var n in new[]{"desk","arm","leg","ear0","ear1","head0","head1","head2","hand0","hand1","cat"}){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("desk."+n+".png")){
                if(stream==null)throw new InvalidOperationException("Missing desk layer: "+n);
                var b=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                var img=new FormatConvertedBitmap(b,PixelFormats.Pbgra32,null,0);int w=img.PixelWidth,h=img.PixelHeight;
                var data=new byte[w*h*4];img.CopyPixels(data,w*4,0);int l=w,t=h,r=0,bot=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(data[(y*w+x)*4+3]!=0){l=Math.Min(x,l);t=Math.Min(t,y);r=Math.Max(r,x);bot=Math.Max(bot,y);}
                var crop=new CroppedBitmap(img,new Int32Rect(l,t,r-l+1,bot-t+1));crop.Freeze();
                art[n]=new Layer{Image=crop,Box=new Rect(l*.5,t*.5,crop.PixelWidth*.5,crop.PixelHeight*.5)};
            }
        }
    }
    public void Reset(){line="";replySince=-100;nextBlink=-1;blinkAt=-8;wasAway=wasAlarm=false;mouseReach=mouseSlide=joy=catJoy=typing=gaze=ear=doze=0;}
    public DeskAction Pick(Point p){double x=p.X,y=p.Y-Offset;
        for(int i=0;i<tools.Length;i++)if(ToolBounds(i).Contains(p))return tools[i];
        if(y<0)return DeskAction.Menu;
        if(y>=162 && y<222 && x>354 && x<486 && (y>188 || x>388))return DeskAction.Kitten;
        if(y>=24 && y<=156 && x>=283 && x<=426)return DeskAction.Head;
        if(y>248 && x>350)for(int i=4;i<tail.Length;i++)if((tail[i]-new Point(x,y)).LengthSquared<196)return DeskAction.Tail;
        if(x>424 && y<215)return DeskAction.Lamp;
        if(x>98 && x<150 && y>=165 && y<=224)return DeskAction.Timer;
        if(x>143 && x<276 && y<205)return DeskAction.Screen;
        if(x<151 && y>228)return DeskAction.Plant;
        return DeskAction.Drag;
    }
    public void Reply(DeskAction action,string s){reaction=action;line=s;replySince=f.Time;}
    static double Ease(double from,double to,double dt,double rate){return from+(to-from)*(1-Math.Exp(-dt*rate));}
    public void Advance(DeskFrame frame){f=frame;double t=f.Time;
        if(f.Alarm && !wasAlarm)Reply(DeskAction.Timer,"喵！闹钟响了，伸个懒腰吧。");
        if(wasAway && f.Idle<2 && !f.Focus && !f.Alarm && t-replySince>3.75)Reply(DeskAction.Screen,"回来啦？我才没睡着呢。");
        wasAlarm=f.Alarm;wasAway=f.Idle>85;
        if(nextBlink<0)nextBlink=t+2;
        if(t>=nextBlink){blinkAt=t;nextBlink=t+2.6+1.5*(1+Math.Sin(++blinkCounter*2.76));}
        double age=t-replySince;bool pat=(age<1.75 && reaction==DeskAction.Head) || f.Touch==DeskAction.Head;
        doze=Ease(doze,f.Idle>85?1:0,f.Delta,2.8);
        gaze=Ease(gaze,Math.Max(-1,Math.Min(1,(f.Cursor.X-345)/240)),f.Delta,6);
        joy=Ease(joy,pat?1:0,f.Delta,6);catJoy=Ease(catJoy,(age<2 && reaction==DeskAction.Kitten) || f.Touch==DeskAction.Kitten?1:0,f.Delta,7);
        bool usingMouse=f.Beat==DeskBeat.Mouse && !f.Alarm;
        mouseReach=Ease(mouseReach,usingMouse?1:0,f.Delta,usingMouse?19:14);
        mouseSlide=Ease(mouseSlide,usingMouse?Math.Sin(f.BeatAge*10-1.5)*4.8:0,f.Delta,19);
        typing=Ease(typing,f.Beat==DeskBeat.Type && !f.Alarm?1:0,f.Delta,f.Beat==DeskBeat.Mouse?35:14);
        ear=Ease(ear,age<.45 || f.Alarm?1:0,f.Delta,13);InvalidateVisual();
    }
    void Sprite(DrawingContext d,string n){var layer=art[n];d.DrawImage(layer.Image,layer.Box);}
    void Caption(DrawingContext d,string slot,string s,double x,double y,double width,double size,Brush brush){
        slot+=brush==coral?"!":"";double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;FormattedText txt;if(!labels.TryGetValue(slot,out txt)||txt.Text!=s||txt.PixelsPerDip!=dpi){
            txt=new FormattedText(s,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,font,size,brush,dpi){MaxTextWidth=width,MaxLineCount=1,TextAlignment=TextAlignment.Center,Trimming=TextTrimming.CharacterEllipsis};labels[slot]=txt;
        }d.DrawText(txt,new Point(x,y-txt.Height/2));
    }
    // Equal-length links keep the tip from stretching at the extremes. The far
    // links trail the root and curl up again when the tail swings outwards.
    internal Point TipForCheck {get{return tail[24]+new Vector(0,Offset);}}
    readonly Point[] tail=new Point[25];
    static readonly Pen bellEdge=new Pen(Ink("#AB6334"),1.1);
    void Tail(DrawingContext d,double t){
        double phase=1.62*t+.27*Math.Sin(t*1.4),age=Math.Max(0,t-replySince);
        double kick=(reaction==DeskAction.Tail?.47:.13)*Math.Exp(-2.7*age)*Math.Sin(age*17);
        var g=new StreamGeometry();tail[0]=new Point(398,263);
        using(var ctx=g.Open()){
            ctx.BeginFigure(tail[0],false,false);
            for(int i=1;i<tail.Length;i++){
                double u=i/24.0,s=Math.Sin(phase-1.24*u),a=1.22-.93*u+(.09+1.55*u*u)*s+u*kick+.12*Math.Sin(4.2*u+phase);
                tail[i]=tail[i-1]+new Vector(Math.Sin(a)*6,Math.Cos(a)*6);ctx.LineTo(tail[i],true,true);
            }
        }
        d.DrawGeometry(null,outer,g);d.DrawGeometry(null,inner,g);
        for(int i=7;i<=19;i+=4)d.DrawLine(band,tail[i],tail[i+1]);
        var tip=tail[21];d.DrawLine(ribbon,tip,tail[22]);d.DrawEllipse(dark,null,tail[24],7.6,7.6);
        var bell=new Point(tip.X+3*Math.Cos(phase)+6*kick,tip.Y+10);
        d.DrawEllipse(gold,bellEdge,bell,6,6);d.DrawEllipse(white,null,new Point(bell.X-1.8,bell.Y-2),1.6,1.3);
        d.DrawEllipse(coral,null,new Point(bell.X,bell.Y+2),1.4,1.6);d.DrawLine(bellEdge,new Point(bell.X,bell.Y+2),new Point(bell.X,bell.Y+5));
    }
    void Heart(DrawingContext d,double x,double y,double a){d.PushOpacity(Math.Min(1,a));d.PushTransform(new TranslateTransform(x,y));d.DrawGeometry(coral,null,heart);d.Pop();d.Pop();}
    static readonly DeskAction[] tools={DeskAction.Timer,DeskAction.Fish,DeskAction.Music,DeskAction.Work,DeskAction.Voice};
    static readonly double[] edges={23,146,277,446,500,553};
    static Rect ToolBounds(int i){return new Rect(edges[i],493,edges[i+1]-edges[i]-5,36);}
    static readonly Brush ocean=Ink("#347491"),fishTint=Ink("#FFF1CC"),honey=Ink("#AD601D"),sky=Ink("#A6DDE8"),shell=Ink("#FAFAFE");
    static readonly Geometry fishShape=Geometry.Parse("M-14 0 Q-7 -12 6 -4 L13 -9 L11 0 L13 9 L6 4 Q-7 12 -14 0Z");
    static readonly Pen seam=Round(ocean,1.2),edge=Round(honey,1.5),glint=Round(white,1.5);
    static void DrawFish(DrawingContext d,double x,double y,double scale){
        d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(scale,scale));
        d.DrawGeometry(gold,edge,fishShape);d.DrawEllipse(honey,null,new Point(-8,-1),1.5,1.5);
        d.DrawLine(glint,new Point(-1,-3),new Point(-1,3));d.DrawLine(glint,new Point(3,-2),new Point(3,2));d.Pop();d.Pop();
    }
    void Toolbar(DrawingContext d){
        string count=f.Fish.ToString(CultureInfo.InvariantCulture);
        string[] words={f.Timer,count,f.Music,"工作",f.Sound?"有声":"静音"};
        for(int i=0;i<tools.Length;i++){
            Rect b=ToolBounds(i);bool over=b.Contains(f.Cursor);
            d.DrawRoundedRectangle(over?white:i==1?fishTint:i==2?paper:mint,border,b,10,10);
            double x=b.X+3,w=b.Width-6,size=i==2?15:16;
            if(i==1){
                double pulse=f.Beat==DeskBeat.Relax?0:Math.Max(0,1-f.BeatAge/.38);
                DrawFish(d,b.X+22,511,1+.18*pulse);x+=34;w-=37;size=Math.Min(18,129.0/Math.Max(1,count.Length));
                if(pulse>0){
                    var at=new Point(b.X+80,471+11*pulse);
                    d.PushOpacity(Math.Min(1,pulse*3));d.DrawRoundedRectangle(fishTint,edge,new Rect(at.X-19,at.Y-11,38,22),9,9);
                    Caption(d,"reward","+1",at.X-17,at.Y,34,15,honey);d.Pop();
                }
            }
            Caption(d,"bar"+i,words[i]??"",x,511,w,size,i==1?honey:i==0&&(f.Paused||f.Alarm)?coral:text);
        }
    }
    static readonly Geometry mouseShape=Geometry.Parse("M-12 3 Q-10 -7 -2 -7 Q11 -7 12 3 L10 5 H-10 Z");
    static readonly Geometry wrist=Geometry.Parse("M281 204 Q293 204 304 211 L309 214 H287 Z");
    static readonly Brush skin=Ink("#E9A68F");
    void Hands(DrawingContext d,double t){
        // The mouse is on the figure's right (viewer left); the second hand rests.
        double reach=mouseReach,slide=mouseSlide*reach;
        double press=f.Beat==DeskBeat.Mouse?Math.Max(0,1-Math.Abs(f.BeatAge-.16)/.10):0;
        d.PushTransform(new TranslateTransform(241+slide,215+press));
        d.DrawGeometry(shell,seam,mouseShape);d.DrawLine(seam,new Point(-6,-5),new Point(-4,0));
        d.DrawEllipse(sky,seam,new Point(-6,-5),2,1);d.DrawLine(seam,new Point(-11,2),new Point(11,2));d.Pop();
        if(reach>.001){
            d.PushOpacity(Math.Min(1,reach*3));
            d.DrawGeometry(skin,null,wrist);
            d.DrawLine(armPen,new Point(294,209),new Point(281-30*reach+slide,208));d.Pop();
        }
        for(int i=0;i<2;i++){
            double beat=.5+.5*Math.Sin(24*t+i*Math.PI);
            double lift=f.Beat==DeskBeat.Mouse?0:typing*beat*(1-reach);
            d.PushTransform(new TranslateTransform(i==0?-30*reach+slide:0,i==0?(-2+press)*reach:0));
            d.PushTransform(new RotateTransform(lift*(i==0?12:9),i==0?288:362,205));
            Sprite(d,i==0?"hand0":"hand1");d.Pop();d.Pop();
        }
    }
    static readonly Pen armPen=Round(skin,10);
    protected override void OnRender(DrawingContext d){Drawn++;double t=f.Time,age=t-replySince;
        bool excited=age<2.5 && reaction==DeskAction.Tail,away=doze>.45;
        double nod=f.ReactMusic && f.ActiveMusic && !f.Focus?Math.Sin(5*t)*1.6:0;
        d.PushTransform(new TranslateTransform(0,Offset));Sprite(d,"desk");Tail(d,t);Sprite(d,"arm");Sprite(d,"leg");
        if(f.Lamp){
            // Confine light to the chair and lamp so the clear space stays click-through.
            d.PushClip(lightMask);d.DrawEllipse(glow,null,new Point(413,121),94,94);d.Pop();
        }
        else{d.PushTransform(new RotateTransform(36,459,60));d.DrawEllipse(blue,null,new Point(459,60),12,7);d.Pop();}
        if(f.Alarm)d.DrawEllipse(glow,null,new Point(121,201),46+13*Math.Sin(24*t),46);
        double tilt=1.4*Math.Sin(t*1.8)+gaze*2.9+joy*5+nod+doze*6-typing*4.5-mouseReach*2;
        d.PushTransform(new TranslateTransform(gaze*1.6-typing*3+mouseSlide*.35,typing*2.1+1.5*Math.Sin(2.25*t)-joy*2+doze*4-(f.Alarm?5:0)));
        d.PushTransform(new RotateTransform(tilt,348,147));
        for(int i=0;i<2;i++){
            double flick=11*Math.Pow(Math.Max(0,Math.Sin(2.3*t+i*2)),24)*Math.Sin(24*t);
            d.PushTransform(new RotateTransform((i==0?-1:1)*(joy*10+ear*12+flick)+gaze*3,i==0?324:369,i==0?74:71));Sprite(d,i==0?"ear0":"ear1");d.Pop();
        }
        bool closed=away || joy>.38 || t-blinkAt<.145;
        Sprite(d,closed?"head2":excited||f.Idle>32||t-blinkAt<.23?"head1":"head0");
        if(age<1.65 && !closed && f.Speech && line!=""){double h=1.6+2.5*Math.Abs(Math.Sin(13*t));d.DrawEllipse(coral,null,new Point(343,132),3.6,h);d.DrawEllipse(pink,null,new Point(343,133),2.45,h*.57);}
        d.Pop();d.Pop();
        Hands(d,t);
        d.PushTransform(new ScaleTransform(1,1+.021*Math.Sin(t*2.7)+.065*catJoy,420,220));Sprite(d,"cat");d.Pop();
        if(catJoy>.04)Heart(d,440,158-catJoy*13,catJoy);if(joy>.04)Heart(d,285,90-joy*14,joy);
        d.Pop();Toolbar(d);
        if(f.Speech && line!="" && age<3.75){d.PushOpacity(Math.Max(0,Math.Min(1,Math.Min(age*9,(3.75-age)*4))));
            d.DrawRoundedRectangle(paper,border,new Rect(98,5,393,42),20,20);d.DrawGeometry(paper,border,bubbleTail);Caption(d,"speech",line,110,26,369,16,text);d.Pop();}
    }
}
