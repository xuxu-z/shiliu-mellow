using System;
using System.Windows;
using System.Windows.Media;
using System.IO;
sealed partial class Sixteen {
    public void CheckForm(Act a,int frame){
        if(board>.98 && dig>.84){
            if(v[31]<26 || v[35]-v[31]<26 || v[35]>128 || Math.Abs(v[39]-202)>2 || Math.Abs(v[43]-247)>2)throw new Exception("Foot track "+frame+" "+Pt(31)+" "+Pt(35)+" "+Pt(39)+" "+Pt(43));
            if(v[42]+18>=v[34] || Math.Abs(v[32]-218)>12 || Math.Abs(v[36]-233)>12)throw new Exception("Contact "+frame+" "+Pt(41)+" "+Pt(33)+" "+Pt(31)+" "+Pt(35));
        }
        if(nest>.98 && (v[31]<35 || v[35]<v[31]+25 || v[36]>230 || Face.Y<146))throw new Exception("Bed clearance "+frame);
    }
}
static partial class Test {
    public static void FormsSuite(bool all){
        Directory.CreateDirectory("work/forms");
        Directory.CreateDirectory("work/switch");
        var motion=new Motion();motion.pet.style=7;
        int step=0;
        foreach(var next in new[]{Act.Scratch,Act.Nest,Act.PeekBox,Act.Hang,Act.Watch,Act.Knead,Act.Walk,Act.Stretch,Act.Scratch,Act.Roll,Act.Wash}){
            step++;motion.Start(next,4);
            for(int j=0;j<45;j++){
                for(int n=0;n<2;n++)motion.Tick(.025,new Point(150,133));
                var visual=new DrawingVisual();using(var dc=visual.RenderOpen())motion.pet.Paint(dc);
                motion.pet.CheckForm(next,j);
                if(j<14 || j==41)Save(visual,320,288,"work/switch/"+(step==1?"Start":"")+next+j+".png");
            }
        }
        foreach(int id in new[]{8,7})foreach(var act in new[]{Act.Scratch,Act.Nest,Act.PeekBox,Act.Hang,Act.Knead,Act.Flat,Act.Mask,Act.Groom,Act.Walk,Act.Stretch}){
            var m=new Motion();m.pet.style=id;m.Start(act,6);var q=new Point(150,133);
            for(int i=0;i<136;i++){
                if(i==120)m.Start(Act.Watch,4);
                m.Tick(.025,q);m.Tick(.025,q);
                if(!all && i!=36 && i!=44 && i!=11 && i!=90 && i!=123)continue;
                var v=new DrawingVisual();using(var dc=v.RenderOpen())m.pet.Paint(dc);
                m.pet.CheckForm(act,i);
                Save(v,320,288,"work/forms/"+id+act+i+".png");
            }
        }
    }
}

