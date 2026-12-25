using System;
using System.Windows;
using System.Windows.Media;
using System.IO;
static partial class Test {
    public static void CoatStudy(){
        string root="work/new/"; Directory.CreateDirectory(root);
        var eye=new Motion();var gaze=new Point(121,88);eye.Start(Act.Watch,8);
        int replies=0;bool active=false;double closed=0;
        for(int j=0;j<245;j++){
            var q=j>120 && j<160?new Point(380,200):gaze;
            eye.Sense(.033,q,false,true);eye.Tick(.033,q);
            var sample=new DrawingVisual();using(var dc=sample.RenderOpen())eye.pet.Paint(dc);
            if(eye.pet.tailHello>.05 && !active)replies++;
            active=eye.pet.tailHello>.05;
            if(active)closed=Math.Max(closed,eye.pet.blink);
        }
        Check(replies==2 && closed>.98,"Eye contact/rearm "+replies);
        foreach(int id in new[]{7,8}){
            foreach(Act a in new[]{Act.Watch,Act.Squint,Act.Rub,Act.Walk,Act.Nest,Act.Scratch,Act.Ambush,Act.Ask,Act.Nap,Act.Loaf,Act.Curl,Act.Knead,Act.Hang,Act.Arch,Act.Tail,Act.PeekBox}){
                var m=new Motion();m.pet.style=id;m.Start(a,8);var q=new Point(136,115);
                for(int j=0;j<40;j++){m.Tick(.025,q);m.Tick(.025,q);
                    if(j!=25)continue;
                    var vis=new DrawingVisual();using(var dc=vis.RenderOpen()){dc.PushTransform(new ScaleTransform(2,2));m.pet.Paint(dc);dc.Pop();}
                    Save(vis,640,576,root+id+a+".png");
                }
            }
            var cat=new Motion();cat.pet.style=id;
            for(int j=0;j<166;j++){
                if(j==0 || j==136)cat.Start(Act.Watch,4);if(j==57)cat.Start(Act.Rub,3);if(j==101)cat.Start(Act.Tail,2);
                var q=j<57?new Point(121,87):new Point(178,132);
                for(int k=0;k<2;k++){cat.Sense(.025,q,false,true);cat.Tick(.025,q);}
                var v=new DrawingVisual();using(var dc=v.RenderOpen())cat.pet.Paint(dc);
                Check(Math.Abs(cat.pet.TailLength-151.2)<.01,"Tail length at "+j+": "+cat.pet.TailLength);
                Save(v,320,288,root+id+"-"+j+".png");
            }
        }
    }
}
