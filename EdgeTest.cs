using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Linq;
sealed partial class Sixteen {
    public double KickDelta {get{return v[40]-v[44];}}
    public double Heel {get{return v[42];}}
    public void CheckHang(){
        if(hanging<.96 || pullUp>.74)return;
        if(v[43]-v[39]<38 || v[39]<34 || v[43]>280 || v[40]>260 || v[44]>260)throw new Exception("hind paw clearance");
        if(pullUp>.46 && ((Pt(31)-Pt(39)).Length<31 || (Pt(35)-Pt(43)).Length<31))throw new Exception("overlap "+pullUp+" "+Pt(31)+" "+Pt(39)+" "+Pt(35)+" "+Pt(43));
        if(pullUp<.01 && ((Pt(37)-Pt(39)).Length<42 || (Pt(41)-Pt(43)).Length<42))throw new Exception("short leg");
    }
}
static partial class Test {
    public static void Edges(){
        Directory.CreateDirectory("work/edge");
        var scenes=new[]{Scene.Climb,Scene.Hang,Scene.Hide,Scene.Ledge,Scene.Vault};
        var area=new Rect(-1500,-120,1400,950);
        var parts=Desktop.Runs(new Rect(-1490,182,1176,380),x=>x< -1060 || x> -840).ToArray();
        Check(parts.Length==2 && parts[0].Width>395 && parts[1].Width>480,"partial edge");
        foreach(var s in scenes)foreach(double z in new[]{.65,.85,1,1.25,1.5,2}){
            var rack=EdgePlan.Rack(area,z,s,-1410);var room=EdgePlan.Units(area,rack.scale);
            Check(room.Contains(rack.edge) && room.Top+266<=rack.edge.Top,"rack fit "+s);
            Check(EdgePlan.Fit(area,parts[0],s,z)>0,"fit "+z+s);
            Check(EdgePlan.Fit(area,area,s,z)==0,"maximized");
            var m=new Motion();var w=new World(m);w.window=rack.edge;
            w.Begin(s,room.Right-340,room.Bottom-288,room,new Point(),false);
            bool rest=false,peek=false;for(int j=0;j<320 && w.Active;j++){
                w.Update(.05,new Point());m.Tick(.05,new Point());
                if(j==21){Rect shifted=w.window;shifted.Offset(6,-4);w.MoveEdge(shifted);}
                Check(w.y>=room.Top-.1 && w.y<=w.limitY+.1 && w.x>=room.Left-.1 && w.x<=w.limitX+.1,"boundary "+s+" "+j);
                rest|=w.scene==Scene.EdgeRest;peek|=w.clip<120;
            }
            Check(!w.Active && (s==Scene.Hide?peek:rest) && Math.Abs(w.x-room.Right+340)<.01 && Math.Abs(w.y-room.Bottom+288)<.01,"return "+s);
        }
        // Replay a shrinking ledge while the paws are attached, including negative screen coordinates.
        var follow=new Motion();var ride=new World(follow);ride.window=new Rect(-1320,310,600,300);
        ride.Begin(Scene.Hang,-940,510,area,new Point(),false);
        for(int i=0;i<36;i++){ride.Update(.05,new Point());follow.Tick(.05,new Point());}
        var smaller=new Rect(-1310,66,585,320);double fit=EdgePlan.Fit(area,smaller,Scene.Hang,1);
        Check(fit>.50 && fit<1,"resize fit");ride.ResizeStage(EdgePlan.Units(area,fit),1/fit);
        ride.MoveEdge(EdgePlan.Units(smaller,fit));ride.Update(.05,new Point());
        Check(Math.Abs((ride.y+88)*fit-smaller.Top)<.1,"resized grip");
        using(var log=new StreamWriter("work/edge.log")){
            foreach(int id in new[]{7,8})foreach(var s in scenes){
                var m=new Motion();m.pet.style=id;var w=new World(m);var room=new Rect(0,0,600,520);
                w.window=new Rect(60,298,480,206);w.Begin(s,268,232,room,new Point(),false);
                double max=0,min=0,slip=0;int frame=0;
                while(w.Active && frame<240){
                    for(int t=0;t<2;t++){w.Update(.025,new Point(300,213));m.Tick(.025,new Point(151,101));}
                    var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){
                        dc.PushTransform(new TranslateTransform(w.window.X,w.window.Y));CatRack.Draw(dc);dc.Pop();
                        dc.PushTransform(new TranslateTransform(w.x,w.y));dc.PushClip(new RectangleGeometry(new Rect(0,0,320,w.clip)));
                        m.pet.Paint(dc);dc.Pop();dc.Pop();
                    }
                    if(m.pet.edgeGrip>0 && m.pet.pullUp<.73){
                        m.pet.CheckHang();max=Math.Max(max,m.pet.KickDelta);min=Math.Min(min,m.pet.KickDelta);
                        foreach(bool left in new[]{true,false})slip=Math.Max(slip,Math.Abs(w.y+m.pet.FrontTip(left).Y-w.window.Top));
                    }
                    if(id==7 || s==Scene.Climb || frame%6==0)Save(visual,600,520,"work/edge/"+id+s+frame+".png");
                    frame++;
                }
                log.WriteLine(id+" "+s+" frames="+frame+" kick="+min+".."+max+" grip="+slip);log.Flush();
                if(s==Scene.Hang || s==Scene.Climb)Check(max>24 && min< -24 && slip<10,"grip or kick");
                Check(!w.Active,"stuck");
            }
        }
    }
}
