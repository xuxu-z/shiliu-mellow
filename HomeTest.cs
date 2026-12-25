using System;
using System.Windows;
using System.IO;
using System.Windows.Media;

sealed partial class Companion {
    static void TestMemory(){
        string dir=Path.GetFullPath("work/roundtrip"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        var a=new Companion();a.InitMemory(dir);a.nature=2;a.favoriteTaste=3;a.quality=2;a.ceiling=90;a.pet.fineFur=false;a.SaveFeatures();a.pet.style=7;a.Zoom(.85);a.cling=false;a.RecordGame(Scene.Yarn,true);a.brain.Start(Act.Rub,3);a.RememberLife(.02);
        if(a.SetPetName("   ") || a.SetPetName("昵称\n换行") || a.SetPetName("123456789") || a.petName!="十六")throw new Exception("Invalid name accepted");
        a.SwitchAvatar(true);a.rhythm.Earn(DeskBeat.Mouse,2,1);a.rhythm.Earn(DeskBeat.Type,1,2);a.ResizeDesk(10);a.ToggleTimer();a.ToggleTimer();
        if(!a.SetPetName("  小汤圆  "))throw new Exception("Rename failed");a.Close();
        var b=new Companion();b.InitMemory(dir);if(b.favoriteTaste!=3 || b.quality!=2 || b.ceiling!=90 || b.pet.fineFur || b.petName!="小汤圆" || b.saveError || b.pet.style!=7 || b.zoom!=.85 || b.cling || b.nature!=2 || b.Favorite!=2 || b.pets!=1 || b.games!=1 || b.days!=1 || b.journal.Count<3)throw new Exception("Memory lost");
        if(b.rhythm.Fish!=3 || !b.preferDesk || !b.paused || b.deskPercent!=95 || b.pausedRemaining.TotalMinutes<24)throw new Exception("Desk resume");
        b.SwitchAvatar(true);b.SwitchAvatar(false);b.EndTimer();
        b.Diary();b.Snapshot("diaryTest");b.ShowHome();b.Snapshot("renamed");
        b.Profile();if(!b.controls.ContainsKey("改名"))throw new Exception("Missing profile rename");
        if(!b.SetPetName(DefaultPetName))throw new Exception("Cannot reset name");b.Close();
        var c=new Companion();c.InitMemory(dir);if(c.rhythm.Fish!=3 || c.preferDesk || c.timerPhase!=TimerPhase.Off || c.petName!=DefaultPetName || c.pets!=1 || c.games!=1)throw new Exception("Name reset lost memory");c.Close();
    }
}
static partial class Test {
    public static void HomeSuite(){
        Directory.CreateDirectory("work/new");var cursor=new Point(405,338);double dt=1.0/30;
        using(var log=new StreamWriter("work/studio.log")){
        foreach(Act a in new[]{Act.Knead,Act.Groom,Act.Scratch,Act.Nest,Act.Cushion,Act.Flat,Act.Mask,Act.PeekBox,Act.Hang,Act.Squint,Act.Rub,Act.Walk,Act.Nuzzle,Act.Roll,Act.Wash}){
            var m=new Motion();m.Start(a,7);
            for(int i=0;i<60;i++){
                for(int n=0;n<2;n++)m.Tick(dt,new Point(161,134));
                var v=new DrawingVisual();using(var dc=v.RenderOpen())m.pet.Paint(dc);
                m.pet.CheckPawClearance(i);
                Save(v,320,288,"work/new/"+a+i+".png");
            }
        }
        foreach(Scene s in new[]{Scene.Vault,Scene.Climb,Scene.Hang,Scene.Nuzzle,Scene.Yarn,Scene.Laser,Scene.Feather}){
            var m=new Motion();var w=new World(m);w.window=new Rect(95,322,511,260);w.Begin(s,17,305,new Rect(0,0,810,594),cursor,false);bool hug=false,touch=false,landed=false;
            for(int j=0;j<970 && w.Active;j++){
                var q=new Point(cursor.X-w.x,cursor.Y-w.y);m.Sense(dt,q,false,false);w.Update(dt,cursor);m.Tick(dt,q);
                var v=new DrawingVisual();using(var dc=v.RenderOpen()){
                    dc.PushTransform(new TranslateTransform(w.x,w.y));m.pet.Paint(dc);dc.Pop();if(w.ExternalFeather)m.pet.DrawFeather(dc,w.plume,w.heading,m.pet.featherTime);}
                if((j%6==0 || s==Scene.Hang) && j<210 && s!=Scene.Vault)Save(v,810,594,"work/new/game"+s+j+".png");
                if(w.scene==Scene.Climb && m.pet.pullUp>.12 && m.pet.pullUp<.73){
                    Check(Math.Abs(w.y+m.pet.FrontTip(false).Y-w.window.Top)<13,"Lost grip");
                }
                if(w.scene==Scene.EdgeRest){Check(Math.Abs(w.y-56)<.1,"Edge landing");landed=true;}
                touch|=m.action==Act.Nuzzle;hug|=w.scene==Scene.Hug;
                Check(w.x>=0 && w.x<=w.limitX+.001 && w.y>=0 && w.y<=w.limitY+.001,"Boundary "+s);
            }
            log.WriteLine(s+" contacts="+w.contacts+" end="+w.scene);log.Flush();
            Check(!w.Active,"Still active: "+s);if(s==Scene.Nuzzle)Check(touch,"Nuzzle");
            if(s==Scene.Feather)Check(hug,"Hug");if(s==Scene.Yarn || s==Scene.Laser)Check(w.contacts>0,"Contact "+s);
            if(s==Scene.Vault || s==Scene.Climb || s==Scene.Hang)Check(landed && Math.Abs(w.y-305)<.1,"Return from edge");
        }}
    }
}
