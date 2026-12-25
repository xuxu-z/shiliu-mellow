using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Forms=System.Windows.Forms;

sealed partial class Companion {
    const string DefaultPetName="十六";
    string petName=DefaultPetName;
    Forms.ToolStripItem recallItem,exitItem;
    Window nameWindow;
    static bool ValidName(string value){
        if(String.IsNullOrWhiteSpace(value) || value.Length>32 || value.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return false;
        return new StringInfo(value.Trim()).LengthInTextElements<=8;
    }
    Button NameButton(){
        var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var name=Label(petName,new StringInfo(petName).LengthInTextElements>3?13:17,TextInk,true);name.MaxWidth=60;name.TextTrimming=TextTrimming.CharacterEllipsis;
        name.HorizontalAlignment=HorizontalAlignment.Left;labels.Children.Add(name);
        labels.Children.Add(Row(Symbol("edit",12,Accent),Gap(Label("改名",10.5,Accent),3)));
        var button=Btn("改名",Gap(Row(Avatar(pet.style,42),Gap(labels,5)),3,0,2),47,RenamePet,"Transparent",petName+" · 点击改名");
        AutomationProperties.SetName(button,petName+"，改名");return button;
    }
    void RefreshName(){
        Title=petName+" · 桌面小窝";
        if(tray!=null){
            tray.Text=petName+"　·　双击找回，右键退出";
            recallItem.Text="叫"+petName.Replace("&","&&")+"回来";exitItem.Text="退出"+petName.Replace("&","&&");
        }
        if(strip!=null)strip.Title=petName+" · 音乐";
        if(movie!=null)movie.SetPetName(petName);
        for(int i=0;i<rooms.Length;i++)if(rooms[i]!=null)rooms[i].Title=petName+" · "+pieces[i];
    }
    bool SetPetName(string value){
        if(!ValidName(value))return false;
        string previous=petName;petName=value.Trim();SaveMemory();
        if(saveError){petName=previous;return false;}
        RefreshName();return true;
    }
    void RenamePet(){
        popup.IsOpen=false;
        if(nameWindow!=null){nameWindow.Activate();return;}
        // An activated, owned window (not a no-activate Popup) supports the Chinese IME.
        var w=new Window{Title="给猫咪改名",Width=322,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
            Owner=this,ShowInTaskbar=false,Topmost=Topmost,Background=PaintColor(Paper),FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI")};
        nameWindow=w;
        var body=new StackPanel{Margin=new Thickness(18,12,18,16)};w.Content=body;
        var title=Row(Avatar(pet.style,38),Gap(Label("以后叫我什么？",16,TextInk,true),10));body.Children.Add(title);
        var input=new TextBox{Text=petName,MaxLength=32,Height=38,Padding=new Thickness(9,0,9,0),VerticalContentAlignment=VerticalAlignment.Center,
            FontSize=16,Foreground=PaintColor(TextInk),BorderBrush=PaintColor("#D7CABE")};
        AutomationProperties.SetName(input,"猫咪名字");body.Children.Add(Gap(input,0,10));
        var hint=Label("1–8 个字，原来的记忆和记录都会保留。",11.5,Muted);hint.HorizontalAlignment=HorizontalAlignment.Left;
        body.Children.Add(Gap(hint,1,6,0,12));
        var actions=new UniformGrid{Columns=3};body.Children.Add(actions);
        Func<string,string,Button> action=(text,bg)=>{
            var b=new Button{Content=Label(text,13,bg==Peach?Accent:TextInk),Height=33,Template=bg==Peach?selected:ordinary,Background=PaintColor(bg)};
            AutomationProperties.SetName(b,text);actions.Children.Add(Gap(b,2,0,2));return b;
        };
        var reset=action("恢复十六",Neutral);var cancel=action("取消",Neutral);var save=action("保存",Peach);
        cancel.IsCancel=true;save.IsDefault=true;
        reset.Click+=delegate{input.Text=DefaultPetName;input.Focus();input.SelectAll();};
        cancel.Click+=delegate{w.Close();};
        save.Click+=delegate{
            if(!ValidName(input.Text)){hint.Text="请填 1–8 个字，不含斜杠、冒号等特殊符号。";input.Focus();return;}
            if(!SetPetName(input.Text)){hint.Text="无法保存，请检查桌宠文件夹的写入权限。";return;}
            w.Close();if(IsVisible && !muted)OpenPanel();
        };
        w.Closed+=delegate{nameWindow=null;};
        var r=Area();w.Left=Math.Max(r.Left,Math.Min(r.Right-w.Width,Left+(Width-w.Width)/2));
        w.Top=Math.Max(r.Top,Math.Min(r.Bottom-245,Top+(Height-225)/2));
        w.Loaded+=delegate{w.Top=Math.Max(r.Top,Math.Min(r.Bottom-w.ActualHeight,w.Top));input.Focus();input.SelectAll();};
        w.Show();
    }
}
