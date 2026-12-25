using System;
using System.Windows;
using System.Windows.Media;
using System.IO;
sealed partial class Companion {
    internal void ExtraTest(){
        var storeDir=Path.GetFullPath("work/daily/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(storeDir);
        var a=new Companion();a.InitMemory(storeDir);a.placed[0]=true;a.anchors[0]=new Point(-603,280);a.favorites[4]=3;a.spots[4]=7;a.ledges[2]=3;a.caughtToday=4;a.secondsToday=90;a.office=true;a.SaveMemory();a.Close();
        var b=new Companion();b.InitMemory(storeDir);b.Diary();b.Profile();b.Snapshot("profileTest");
        if(b.ledges[2]!=3 || !b.placed[0] || b.anchors[0].Value.X!=-603 || !b.office || b.caughtToday!=4 || b.secondsToday!=90 || b.Favorite!=4 || b.spots[4]!=7)throw new Exception("profile readback");
        b.ResetPage();b.Press("确认清空");if(b.spots[4]!=0 || b.caughtToday!=0 || !b.placed[0])throw new Exception("reset");b.Close();
        var sim=new Motion();var w=new World(sim);var box=new Rect(-900,0,900,740);
        var cursor=new Point(-448,367);w.window=new Rect(-740,370,512,300);
        w.Begin(Scene.Hide,-550,415,box,cursor,false);w.waitLure=true;
        for(int i=0;i<50;i++){w.Update(.05,cursor);sim.Tick(.05,cursor);}
        if(!w.LureStrike || w.clip>135)throw new Exception("lure ambush");w.Cancel();
        w.Begin(Scene.Climb,-550,415,box,cursor,false);w.floorClimb=true;
        bool sink=false;for(int i=0;i<110;i++){w.Update(.05,cursor);sim.Tick(.05,cursor);sink|=w.clip<95;}
        if(!sink || w.Active || w.y!=474)throw new Exception("floor climb");
        w.Cross(-600,350,480,425,1,box,new Rect(0,0,1280,720));
        for(int i=0;i<240 && w.Active;i++){w.Update(.05,cursor);sim.Tick(.05,cursor);}
        if(w.Active || w.x!=480 || w.y!=425)throw new Exception("monitor travel");
        WakeStory();foreach(var act in new[]{Act.Yawn,Act.Stretch,Act.StretchBack,Act.Shake}){Next(new Point());if(brain.action!=act)throw new Exception("wake story "+act);}
        var m=new Motion();m.Start(Act.Lift,10);for(int j=0;j<95;j++){m.Tick(.05,new Point());if(j==28 && m.pet.protest>.01)throw new Exception("early struggle");}if(m.pet.protest<.97)throw new Exception("no protest");
        brain.Start(Act.Watch,4);LifePage();Snapshot("lifePage");Profile();Snapshot("profile");ActionPage();Snapshot("daily");ToyPage();Snapshot("toys");FurniturePage();Snapshot("room");}
}
static partial class Test {
    public static void Stories(){
        Directory.CreateDirectory("work/clips");
        foreach(int i in new[]{0,1,2,3,4,5,6,7}){
            var item=new Sixteen{style=7};var v=new DrawingVisual();using(var dc=v.RenderOpen())dc.DrawImage(item.Item(i),new Rect(0,0,i==1?480:320,i==1?206:288));Save(v,i==1?480:320,i==1?206:288,"work/clips/item"+i+".png");
        }
        foreach(Scene toy in new[]{Scene.Pong,Scene.Butterfly,Scene.Cord,Scene.Zoomies,Scene.Patrol,Scene.Retreat,Scene.Sneak,Scene.Dock}){
            var cat=new Motion();cat.pet.style=7;var world=new World(cat);world.arrival=Act.Nest;var r=new Rect(0,0,714,386);var q=new Point(503,311);
            world.Begin(toy,22,84,r,q,false);double left=1000,right=-1000;bool up=false;
            for(int i=0;i<800 && world.Active;i++){
                q=new Point(480+117*Math.Sin(i*.053),270+49*Math.Cos(.13*i));if(toy==Scene.Cord && i>150)q=new Point(400,300);
                world.Update(.05,q);Point mouse=new Point(q.X-world.x,q.Y-world.y);cat.Sense(.05,mouse,false,false);cat.Tick(.05,mouse);
                Check(world.x>=-.1 && world.x<=world.limitX+.1 && world.y>=-.1 && world.y<=world.limitY+.1,"travel "+toy);
                if(world.Feather){left=Math.Min(left,world.plume.X);right=Math.Max(right,world.plume.X);up|=world.plume.Y<r.Bottom-48;}
                var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                    dc.PushTransform(new TranslateTransform(world.x,world.y));cat.pet.Paint(dc);dc.Pop();if(world.ExternalFeather)cat.pet.DrawFeather(dc,world.plume,world.heading,cat.pet.featherTime);
                }
                if(i<82 && (toy==Scene.Pong || toy==Scene.Butterfly || toy==Scene.Cord || toy==Scene.Zoomies))Save(v,714,386,"work/clips/"+toy+i+".png");
            }
            if(toy==Scene.Butterfly || toy==Scene.Pong || toy==Scene.Cord)Check(up && right-left>82,"toy motion "+toy);
            Check(!world.Active,"cleanup "+toy);
        }
        for(int k=0;k<7;k++){
            var a=new[]{Act.Dream,Act.Fish,Act.TailPlay,Act.ScratchEar,Act.BellySleep,Act.SideSit,Act.Nuzzle}[k];var m=new Motion();m.pet.style=7;m.Start(a,3.8);
            for(int t=0;t<105;t++){if(t==76)m.Start(Act.Watch,2);m.Tick(.025,new Point(140,110));m.Tick(.025,new Point(140,110));var d=new DrawingVisual();using(var dc=d.RenderOpen())m.pet.Paint(dc);m.pet.CheckPawClearance(t);Save(d,320,288,"work/clips/"+a+t+".png");}
        }
    }
    public static void NewVersion(){Directory.CreateDirectory("work/daily");var win=new Companion();win.ExtraTest();win.Close();
        foreach(var a in new[]{Act.Watch,Act.Rub,Act.Squint,Act.Walk,Act.Nap,Act.Dream,Act.BellySleep,Act.Cross,Act.Chest,Act.HindWash,Act.TailWash,Act.SideSit,Act.ScratchEar,Act.TailPlay,Act.Shake,Act.Wake,Act.Air,Act.SideHop,Act.Fish,Act.StretchBack,Act.Rear,Act.LowTap,Act.Lift,Act.Rail}){
            foreach(int id in new[]{7,8}){var m=new Motion();m.pet.style=id;m.Start(a,6);
                for(int j=0;j<90;j++){m.Tick(.025,new Point(136,115));m.Tick(.025,new Point(136,115));
                    if(j!=25 && j!=42 && j!=70)continue;var v=new DrawingVisual();using(var d=v.RenderOpen()){d.PushTransform(new ScaleTransform(2,2));m.pet.Paint(d);d.Pop();}Save(v,640,576,"work/daily/"+id+a+j+".png");
                }
            }
        }
    }
}
