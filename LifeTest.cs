using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static partial class Test {
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Frame(Motion m,World w,string name){
        var v=new DrawingVisual();using(var dc=v.RenderOpen()){
            if(w==null)dc.PushTransform(new ScaleTransform(1.5,1.5));
            else {dc.PushTransform(new TranslateTransform(w.x+320-w.clipX,w.y));dc.PushClip(new RectangleGeometry(new Rect(0,0,w.clipX,w.clip)));}
            m.pet.Paint(dc);dc.Pop();if(w!=null){dc.Pop();if(w.mouse){dc.PushTransform(new TranslateTransform(w.preyX,w.preyY));dc.PushOpacity(w.opacity);MouseSprite.DrawMouse(dc,w.mouseDir);dc.Pop();dc.Pop();}}
        }
        if(name!=null)Save(v,w==null?480:780,w==null?432:348,"work/life/"+name+".png");
    }
    public static void Life(){
        Directory.CreateDirectory("work/life");
        const double dt=.05;var cursor=new Point(564,294);
        using(var log=new StreamWriter("work/life/log.txt")){
            foreach(var s in new[]{Scene.Visit,Scene.Sprint,Scene.Ledge,Scene.Hide,Scene.Icon,Scene.Peek,Scene.Perch,Scene.Notice}){
                int count=s==Scene.Notice?4:1;
                for(int n=0;n<count;n++){
                    if(s!=Scene.Notice)cursor=new Point(183,185);else cursor=new Point(564,294);
                    var m=new Motion();var w=new World(m);w.window=new Rect(68,287,616,270);w.icon=new Point(52,176);
                    w.Begin(s,n%2==0?428:20,63,new Rect(0,0,780,s==Scene.Hide||s==Scene.Ledge?592:348),cursor,n>=2);
                    bool see=false,gift=false,paw=false,escape=false,carry=false;
                    for(int i=0;i<1100 && w.Active;i++){
                        var q=new Point(cursor.X-w.x,cursor.Y-w.y);m.Sense(dt,q,false,w.Social);w.Update(dt,cursor);m.Tick(dt,q);
                        carry|=m.pet.carrying;see|=w.scene==Scene.Stalk;gift|=w.scene==Scene.Drop;escape|=w.scene==Scene.Escape;paw|=m.pet.reach>.82;
                        if(i%3==0 || !w.Active)log.WriteLine("{0} {1} {2} {3} {4:F1} {5:F1} {6:F1} {7:F1} {8:F2}",s,n,i,w.scene,w.x,w.y,w.preyX,w.preyY,m.pet.reach);
                        string name=s==Scene.Notice && n==0?"hunt"+i:s==Scene.Visit?"visit"+i:null;
                        Frame(m,w,name);
                    }
                    Check(!w.Active,"End "+s);
                    if(s==Scene.Notice)Check(see && (n<2?gift && carry:escape && !carry),"Hunt "+n);
                    if(s==Scene.Visit || s==Scene.Icon)Check(paw,"No paw "+s);
                }
            }
            cursor=new Point(183,185);var cat=new Motion();cat.Start(Act.Watch,2);cat.Tick(dt,cursor);Frame(cat,null,null);
            int part=0;Spot[] zones={Spot.Ear,Spot.Brow,Spot.Nose,Spot.Cheek,Spot.Chin,Spot.Paw,Spot.Back,Spot.Tail,Spot.Belly};
            foreach(var point in new[]{new Point(85,46),new Point(120,72),new Point(120,119),new Point(150,106),new Point(129,134),new Point(105,249),new Point(189,147),new Point(259,162),new Point(182,208)}){log.WriteLine(point+" "+cat.pet.Part(point));Check(cat.pet.Part(point)==zones[part++],"touch location "+point);}
            foreach(Spot z in Enum.GetValues(typeof(Spot))){
                if(z==Spot.None)continue;
                var m=new Motion();m.Start(Act.Watch,3);m.Tick(dt,cursor);Frame(m,null,null);
                Point mouse=z==Spot.Belly?new Point(182,208):new Point(147,131);
                m.TouchAt(z,mouse);
                for(int i=0;i<44;i++){
                    if(z==Spot.Cheek || z==Spot.Brow || z==Spot.Chin)mouse=new Point((z==Spot.Cheek?149:124)+11*Math.Sin(i*.39),z==Spot.Chin?135:z==Spot.Cheek?108:72);
                    m.Sense(dt,mouse,i<27,false);m.Tick(dt,mouse);Frame(m,null,z+"_"+i);
                }
            }
            var invitation=new World(cat);
            invitation.Begin(Scene.Visit,128,30,new Rect(0,0,780,348),cursor,false);
            invitation.Update(dt,cursor);Check(invitation.Social,"arrival");cat.TouchAt(Spot.Chin,cursor);invitation.Update(dt,cursor);
            Check(!invitation.Active && cat.Touching,"pet interrupts visit");
            cat.ReleaseLift();Check(cat.action==Act.Squint,"single lift");cat.ReleaseLift();Check(cat.action==Act.Sulk,"repeated lift");
            for(int i=0;i<48;i++){cat.Tick(dt,cursor);Frame(cat,null,"Sulk_"+i);}
            cat.Start(Act.Wand,34);for(int i=0;i<570;i++)cat.Tick(dt,cursor);
            Check(cat.energy<.34 && cat.excitement>.86,"play");cat.Start(Act.Nap,22);for(int i=0;i<320;i++)cat.Tick(dt,cursor);
            Check(cat.energy>.91 && cat.wake>0,"sleep");cat.TouchAt(Spot.Brow,cursor);Check(cat.Asleep,"first touch stays asleep");cat.Tick(dt,cursor);Check(cat.pet.dream>.2,"sleepy twitch");cat.TouchAt(Spot.Brow,cursor);Check(cat.action==Act.Drowsy,"wake up");
        }
    }
}
