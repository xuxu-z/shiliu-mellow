using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

sealed partial class Companion {
    // Measures the actual transparent window, including the desktop movement
    // and animation pipeline. No user store, playback or input injection.
    void PaceTest(){
        testing=true;auto=hover=false;IsHitTestVisible=false;
        var phaseTimer=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromSeconds(3.9)};
        var legacy=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(33)};
        legacy.Tick+=delegate{Tick();};
        int phase=-1;double start=0;var times=new List<double>();
        string[] names={"timer33-zoomies","balanced-zoomies","high-zoomies","balanced-hunt"};
        const string output="work/desktop-pace.txt";
        File.WriteAllText(output,"65%, pencil, full companion, WPF OnRender, discard first 0.65 s\r\n");
        pet.sampleDraw=delegate{double now=clock.Elapsed.TotalSeconds;if(now-start>.65 && phase>=0)times.Add(now);};
        Action advance=delegate{
            legacy.Stop();SetRendering(false);
            if(phase>=0){
                int n=times.Count-1;
                if(n<5){File.AppendAllText(output,"Insufficient frames: "+phase);Application.Current.Shutdown(2);return;}
                var gaps=new List<double>();for(int k=1;k<=n;k++)gaps.Add(1000*(times[k]-times[k-1]));gaps.Sort();
                File.AppendAllText(output,String.Format("{0} n={1} FPS={2:F1} p95={3:F1} ms\r\n",names[phase],n+1,n/(times[n]-times[0]),gaps[(int)Math.Ceiling(n*.95)-1]));
            }
            if(++phase==names.Length){phaseTimer.Stop();pet.sampleDraw=null;Close();return;}
            times.Clear();StopWorld();Zoom(.65);Home();quality=phase==2?2:1;ceiling=phase==2?120:60;
            brain.Start(Act.Watch,2);
            world.Begin(phase==3?Scene.Notice:Scene.Zoomies,Left/zoom,Top/zoom,EdgePlan.Units(Area(),zoom),new Point(800,460),false);
            start=last=clock.Elapsed.TotalSeconds;
            if(phase==0)legacy.Start();else ResumeFrames();
        };
        phaseTimer.Tick+=delegate{advance();};Loaded+=delegate{advance();phaseTimer.Start();};
    }
    // Exercise the production fixed steps with the paw sampled at display rate,
    // not once for each physics tick. Move the lure only after a real contact.
    static void CheckPlumeCadence(int hz,List<string> results){
        var c=new Companion();var bounds=new Rect(0,0,850,405);
        var target=new Point(747,324);var pos=new Point(24,112);
        var w=c.world;double dt=1.0/hz;
        try{
            w.Begin(Scene.Feather,pos.X,pos.Y,bounds,target,false);
            int held=0;var view=new DrawingVisual();
            for(int i=0;i<16*hz && w.Active;i++){
                var local=new Point(target.X-pos.X,target.Y-pos.Y);
                c.brain.Sense(dt,local,false,false);var prior=w.scene;
                pos=c.WorldPosition(dt,target);c.brain.Tick(dt,local);
                if(!bounds.Contains(pos) || !bounds.Contains(w.plume))throw new Exception("Interpolated position out of bounds: "+hz);
                using(var dc=view.RenderOpen())c.pet.Paint(dc);
                if(w.scene!=Scene.FeatherHold || prior==Scene.FeatherHold)continue;
                if(held==0 && !c.pet.mirror && prior==Scene.FeatherJump)target=new Point(75,278);
                else if(held==1 && c.pet.mirror && prior==Scene.FeatherJump)target=new Point(457,114);
                else if(held==2 && prior==Scene.FeatherTap){results.Add(hz+" Hz right, left and high contacts at "+(i*dt).ToString("F2")+" s");return;}
                else throw new Exception("Unexpected contact at "+hz+" Hz: "+prior);
                held++;
            }
            throw new Exception("Missed feather at "+hz+" Hz: "+held+" / 3");
        }finally{c.Close();}
    }
    static void SmoothChecks(){
        var results=new List<string>();
        foreach(int hz in new[]{20,30,60,90,120}){
            CheckPlumeCadence(hz,results);
            var m=new Motion();m.Start(Act.Watch,4);double dt=1.0/hz;Point cursor=new Point(120,135);
            m.pet.Face=new Point(120,92);double latency=0;
            for(int i=0;i<hz;i++){
                cursor.X=120+22*Math.Sin(i*dt*7);
                m.Sense(dt,cursor,false,true);m.Tick(dt,cursor);
                if(m.action==Act.Rub){latency=i*dt;break;}
            }
            if(latency<.07 || latency>.31)throw new Exception("Chin input "+hz+" Hz: "+latency);
            results.Add(hz+" Hz stroke triggered at "+latency.ToString("F3")+" s");
        }
        var cat=new Motion();cat.Start(Act.Run,20);cat.pet.pace=4.9;cat.pet.side=-1;
        var visual=new DrawingVisual();var q=new Point(120,135);
        using(var dc=visual.RenderOpen()){
            for(int j=0;j<120;j++)cat.Tick(1.0/60,q);
            for(int j=0;j<8;j++){
                for(int k=0;k<3;k++)cat.Tick(1.0/60,q);
                dc.PushTransform(new TranslateTransform((j%4)*320,(j/4)*288));cat.pet.Paint(dc);dc.Pop();
            }
        }
        var img=new System.Windows.Media.Imaging.RenderTargetBitmap(1280,576,96,96,PixelFormats.Pbgra32);img.Render(visual);
        var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
        using(var f=File.Create("work/stride.png"))enc.Save(f);
        File.WriteAllLines("work/response-times.txt",results);
    }
}
