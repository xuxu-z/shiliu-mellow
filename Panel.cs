using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Collections.Generic;
using System.Windows.Automation;
using System.Windows.Documents;

sealed partial class Companion {
    readonly Popup popup=new Popup();
    readonly Border card=new Border();
    readonly Dictionary<string,Button> controls=new Dictionary<string,Button>();
    readonly Dictionary<int,ImageSource> covers=new Dictionary<int,ImageSource>();
    readonly Dictionary<int,ImageSource> faces=new Dictionary<int,ImageSource>();
    const string TextInk="#403936",Muted="#756A63",Accent="#99482F",Peach="#FBE6D9",Paper="#FFFCF7",Neutral="#F5F0E9";
    const int CardWidth=328,CardHeight=330;
    static SolidColorBrush PaintColor(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
    static TextBlock Label(string s,double size=14,string color=TextInk,bool bold=false){
        return new TextBlock{Text=s,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            Foreground=PaintColor(color),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
    }
    static StackPanel Row(params UIElement[] children){
        var r=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(var child in children)r.Children.Add(child);return r;
    }
    static T Gap<T>(T item,double left,double top=0,double right=0,double bottom=0) where T:FrameworkElement{
        item.Margin=new Thickness(left,top,right,bottom);return item;
    }
    static Grid Sides(FrameworkElement left,FrameworkElement right,double height){
        var grid=new Grid{Height=height};left.HorizontalAlignment=HorizontalAlignment.Left;right.HorizontalAlignment=HorizontalAlignment.Right;
        grid.Children.Add(left);grid.Children.Add(right);return grid;
    }
    static Border Rule(){return Gap(new Border{Height=1,Background=PaintColor("#EBE4DB")},5,4,5,4);}
    // Draw the small symbols in a common 24-unit coordinate system; no icon font dependency.
    static Image Symbol(string key,double size=18,string color=Muted){
        var g=new DrawingGroup();using(var d=g.Open()){
            d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,24,24));
            var pen=new Pen(PaintColor(color),1.75){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            Action<string> stroke=s=>d.DrawGeometry(null,pen,Geometry.Parse(s));
            Action<double,double,double,double,string> dot=(x,y,w,h,fill)=>d.DrawEllipse(PaintColor(fill),null,new Point(x,y),w,h);
            switch(key){
                case "clock":d.DrawEllipse(null,pen,new Point(12,12),9,9);stroke("M12 6V12L16 14");break;
                case "book":stroke("M6 3H19Q21 3 21 5V19Q21 21 19 21H6Q3 21 3 18V6Q3 3 6 3Z M8 3V21M12 8H17 M12 12H15");break;
                case "music":stroke("M9 17V6L20 3V14 M9 9L20 6");dot(5.8,17.5,4,3.2,color);dot(16.7,14.5,4,3.2,color);break;
                case "edit":stroke("M4 16L16 4Q18 2 21 6L9 19L3 21Z M14 6L18 10");break;
                case "close":stroke("M6 6L18 18 M6 18L18 6");break;
                case "next":stroke("M9 5L16 12L9 19");break;
                case "back":stroke("M14 5L7 12L14 19");break;
                case "actions":
                    d.DrawGeometry(null,pen,Geometry.Parse("M6 16 Q12 6 18 16 C21 22 16 22 12 20 C8 22 3 22 6 16Z"));
                    foreach(var p in new[]{new Point(4,10),new Point(9,6),new Point(15,6),new Point(20,10)})d.DrawEllipse(null,pen,p,1.55,2.1);break;
                case "album":d.DrawRoundedRectangle(null,pen,new Rect(2.5,4,19,16),3,3);stroke("M3 16 L8 11L13 16L16 13L21 18");dot(15.6,8.5,1.8,1.8,color);break;
                case "settings":stroke("M3 7H6 M12 7H21 M3 17H12 M18 17H21");d.DrawEllipse(null,pen,new Point(9,7),2.8,2.8);d.DrawEllipse(null,pen,new Point(15,17),2.8,2.8);break;
                case "home":stroke("M2 11L12 3L22 11 M5 10V20H10V14H14V20H19V10");break;
                case "hide":stroke("M3 3L21 21 M5 6Q3 8 1.8 12Q7 22 16 18 M9 5.5Q17 4 22 12L19 16 M9 9A4 4 0 0 0 15 15");break;
                case "exit":stroke("M12 2V11 M6.5 5A9 9 0 1 0 17.5 5");break;
                case "heart":d.DrawGeometry(PaintColor("#E77E6B"),pen,Geometry.Parse("M12 21C9 18 2 14 2 8.5C2 3 9 1 12 6.5C15 1 22 3 22 8.5C22 14 15 18 12 21Z"));stroke("M5.5 9Q5.5 7 7 7");break;
                case "wand":d.DrawGeometry(PaintColor("#73A899"),pen,Geometry.Parse("M6 18C4 8 11 3 21 2L19 9L15 10L18 11Q16 17 6 18Z"));stroke("M2 22L15 8 M9 15V10");break;
                case "mouse":stroke("M16 16C25 21 24 11 20.5 11");d.DrawGeometry(PaintColor("#AAA0C3"),pen,Geometry.Parse("M2 16Q4 10 11 8C20 6 22 19 14 19H6Q1 19 2 16Z"));d.DrawEllipse(PaintColor("#DCD3E9"),pen,new Point(10,8),3.7,3.8);dot(6.5,14,1,1,color);dot(2,17,1.25,1.25,color);break;
                case "moon":d.DrawGeometry(PaintColor("#F2BB56"),pen,Geometry.Parse("M11 2.5A10 10 0 1 0 21.5 15Q8 17 11 2.5Z"));stroke("M17 3V9 M14 6H20");break;
            }
        }g.Freeze();return new Image{Source=new DrawingImage(g),Width=size,Height=size};
    }
    Image Avatar(int art,double size){
        if(!faces.ContainsKey(art)){
            var cat=new Sixteen{style=art};var v=new DrawingVisual();using(var d=v.RenderOpen()){
                d.PushTransform(new TranslateTransform(-16,-4));cat.IconDrawing(d);d.Pop();}
            var bitmap=new RenderTargetBitmap(128,128,96,96,PixelFormats.Pbgra32);bitmap.Render(v);bitmap.Freeze();faces[art]=bitmap;
        }
        var im=new Image{Source=faces[art],Width=size,Height=size};RenderOptions.SetBitmapScalingMode(im,BitmapScalingMode.HighQuality);return im;
    }
    static ControlTemplate ButtonSkin(string hoverColor){
        var shell=new FrameworkElementFactory(typeof(Border));shell.Name="shell";
        shell.SetValue(Border.CornerRadiusProperty,new CornerRadius(9));
        shell.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
        shell.AppendChild(content);var t=new ControlTemplate(typeof(Button)){VisualTree=shell};
        var over=new Trigger{Property=IsMouseOverProperty,Value=true};over.Setters.Add(new Setter(Border.BackgroundProperty,PaintColor(hoverColor),"shell"));t.Triggers.Add(over);
        var down=new Trigger{Property=ButtonBase.IsPressedProperty,Value=true};down.Setters.Add(new Setter(Border.BackgroundProperty,PaintColor("#F2D4C1"),"shell"));t.Triggers.Add(down);
        return t;
    }
    readonly ControlTemplate ordinary=ButtonSkin("#F2EBE1"),selected=ButtonSkin("#F9DBCA");
    Button Btn(string name,FrameworkElement child,double h,Action action,string bg="Transparent",string tip=null){
        var b=new Button{Content=child,Height=h,Background=PaintColor(bg),Cursor=Cursors.Hand,Template=bg==Peach?selected:ordinary};
        if(tip!=null)b.ToolTip=tip;AutomationProperties.SetName(b,name);controls.Add(name,b);b.Click+=delegate{action();};return b;
    }
    Action Run(Action task){return delegate{popup.IsOpen=false;PrepareCommand();task();};}
    Action Play(Act act,double seconds,bool follow=false){return Run(delegate{brain.Start(act,seconds,follow);});}
    Action SceneAction(Scene scene){return Run(delegate{Go(scene,true);});}
    Button Quick(string name,string icon,string bg,string ink,Action run,string tip){
        var row=Row(Symbol(icon,16,ink),Gap(Label(name,12.5,ink,true),4));row.HorizontalAlignment=HorizontalAlignment.Center;
        return Gap(Btn(name,row,35,run,bg,tip),2,0,2);
    }
    Button Entry(string name,string caption,string icon,string ink,string tint,Action open){
        var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var title=Label(name,14,TextInk,true);title.HorizontalAlignment=HorizontalAlignment.Left;
        var sub=Label(caption,11,Muted);sub.HorizontalAlignment=HorizontalAlignment.Left;sub.MaxWidth=98;sub.TextTrimming=TextTrimming.CharacterEllipsis;
        copy.Children.Add(title);copy.Children.Add(Gap(sub,0,3));
        var badge=new Border{Width=31,Height=31,CornerRadius=new CornerRadius(11),Background=PaintColor(tint),Child=Symbol(icon,19,ink)};
        return Gap(Btn(name,Gap(Row(badge,Gap(copy,8)),9),64,open,"#F7F3EC",caption),3,3,3,3);
    }
    Button ToolPage(string name,string icon,Action action,string tip){
        var row=Row(Symbol(icon,16),Gap(Label(name,12,Muted),3));row.HorizontalAlignment=HorizontalAlignment.Center;
        return Btn(name,row,35,action,"Transparent",tip);
    }
    StackPanel Page(string title,bool root=false){
        performanceReadout=null;musicPanel=null;timerLabel=null;controls.Clear();var page=new StackPanel();card.Child=page;
        var close=Btn("关闭",Symbol("close",18),32,delegate{popup.IsOpen=false;},"Transparent","关闭面板  Esc");close.Width=32;
        if(title==null){
            var diary=ToolPage("日记","book",Diary,"查看陪伴日记");diary.Width=60;
            var prefs=ToolPage("偏好设置","settings",ShowPrefs,"画风、大小与陪伴偏好");prefs.Width=83;
            page.Children.Add(Sides(NameButton(),Row(diary,prefs,Gap(close,4)),50));
        }else{
            var back=Btn("返回",Symbol("back",19),32,ShowHome,"Transparent","返回首页");back.Width=32;
            if(root)back.Visibility=Visibility.Hidden;
            var bar=Sides(back,close,42);var heading=Label(title,16,TextInk,true);heading.MaxWidth=230;heading.TextTrimming=TextTrimming.CharacterEllipsis;bar.Children.Add(heading);page.Children.Add(bar);
        }
        return page;
    }
    void SleepInNest(){
        Interrupt();StowSeat();
        if(docking==0 && !world.Active && brain.action==Act.Nest){brain.duration=brain.age+90;return;}
        StopWorld();
        if(placed[0] && !furnitureHidden && rooms[0]!=null && rooms[0].IsVisible){UseRoom(0);return;}
        brain.Start(Act.Nest,90);
    }
    void ShowHome(){
        if(deskMode){DeskMenu();return;}
        var page=Page(null);var quick=new UniformGrid{Columns=4};page.Children.Add(Gap(quick,0,10,0,9));
        quick.Children.Add(Quick("挠下巴","heart","#FCE4DE","#A65045",Play(Act.Rub,2.75),"挠挠"+petName+"的下巴"));
        quick.Children.Add(Quick("逗猫棒","wand","#E1EFE8","#376E62",Run(Wand),"追着逗猫棒跑 · 也可以双击"+petName));
        quick.Children.Add(Quick("抓老鼠","mouse","#EEE8F6","#685783",SceneAction(Scene.Notice),"追捕小老鼠，叼回来给你"));
        quick.Children.Add(Quick("睡觉","moon","#FDF0CF","#896023",Run(SleepInNest),"到猫窝里睡觉"));
        var entries=new UniformGrid{Columns=2};page.Children.Add(Gap(entries,0,0,0,5));
        entries.Children.Add(Entry("更多动作","日常 · 玩耍 · 桌面","actions",Accent,"#F9DFD0",delegate{ShowMoves(0);}));
        entries.Children.Add(Entry("生活","档案 · 家具 · 玩具","home","#855E36","#FAE8C6",LifePage));
        entries.Children.Add(Entry("音乐","播放器与音乐座","music","#336C5C","#D6EAE0",MusicPage));
        entries.Children.Add(Entry("工作与提醒","专注 · 提醒 · 记录","clock","#695889","#E8E2F3",WorkToolsPage));
        page.Children.Add(Rule());var foot=new UniformGrid{Columns=5};page.Children.Add(foot);
        foot.Children.Add(Btn("猫娘同桌",Label("猫娘同桌",12,"#356D73",true),32,delegate{SwitchAvatar(true);},"#DDF0EE"));
        var album=Btn("实拍相册",Row(Symbol("album",15),Gap(Label("相册",12,Muted),3)),35,ShowAlbum,"Transparent","回放实拍片段");
        if(!HasClips()){album.IsEnabled=false;album.Opacity=.45;album.ToolTip="未找到实拍相册";ToolTipService.SetShowOnDisabled(album,true);}
        foot.Children.Add(Btn(snacking?"收起猫条":"喂猫条",Label(snacking?"收起猫条":"喂猫条",12,Muted),35,snacking?(Action)CancelSnack:FoodPage,"Transparent","喂食与口味"));
        foot.Children.Add(album);
        foot.Children.Add(ToolPage("回家","home",Run(delegate{StopWorld();Home();brain.Start(Act.Watch,3);}),"停下来，回到右下角"));
        foot.Children.Add(ToolPage("退出","exit",Run(Close),"退出"+petName));
    }
    void ShowMoves(int tab){
        var page=Page("更多动作");var tabs=new UniformGrid{Columns=4};page.Children.Add(new Border{Background=PaintColor(Neutral),CornerRadius=new CornerRadius(12),Child=tabs,Padding=new Thickness(2,3,2,3)});
        var names=new[]{"日常","玩耍","桌面","小窝"};for(int i=0;i<names.Length;i++){
            int k=i;bool on=i==tab;tabs.Children.Add(Gap(Btn(names[i],Label(names[i],13.5,on?Accent:Muted,on),30,delegate{ShowMoves(k);},on?Paper:"Transparent"),2,0,2));}
        string[] groups={"起居与休息","神态与小动作","逗猫与玩具","追逐与伏击","桌面漫游","窗沿与攀爬","撒娇与玩闹","安睡与布置"};
        UniformGrid grid=null;int count=0;
        Action<string,Action> add=(name,action)=>{
            if(count%6==0){
                var heading=Label(groups[tab*2+count/6],12,count==0?Accent:"#346E60",true);
                heading.HorizontalAlignment=HorizontalAlignment.Left;page.Children.Add(Gap(heading,6,9,0,3));
                grid=new UniformGrid{Columns=3,Rows=2};page.Children.Add(grid);
            }
            bool nav=name=="喂食与猫条" || name=="更多日常" || name=="玩具篮" || name=="摆放家具" || name==petName+"的生活";
            var label=Label(name==petName+"的生活"?"生活主页":name,13,nav?"#346E60":TextInk,nav);label.MaxWidth=nav?72:90;label.TextTrimming=TextTrimming.CharacterEllipsis;
            var row=Row(label);if(nav)row.Children.Add(Gap(Symbol("next",12,"#346E60"),3));row.HorizontalAlignment=HorizontalAlignment.Center;
            grid.Children.Add(Gap(Btn(name,row,34,action,nav?"#E1EFE8":"#F7F3EC",name),2,2,2,2));count++;
        };
        if(tab==0){
            add("伸懒腰",Play(Act.Stretch,2.5));add("舔爪洗脸",Play(Act.Wash,5));add("揣手手",Play(Act.Loaf,12));add("喂食与猫条",FoodPage);
            add("蜷起来睡",Play(Act.Curl,45));add("睡梦抓鼠",Play(Act.Dream,13));
            add("眯眼打量",Play(Act.Squint,4));add("歪头听动静",Play(Act.Listen,3.8));add("竖耳盯住你",Play(Act.Alert,3.5));add("困得吐舌",Play(Act.Yawn,2.4));
            add("慢慢眨眼",Play(Act.Drowsy,5));add("更多日常",ActionPage);
        }else if(tab==1){
            add("追逗猫棒",Run(Wand));add("原地拍逗猫棒",Play(Act.Wand,10,true));add("翻肚皮抱棒",Play(Act.Roll,7));
            add("激光笔",SceneAction(Scene.Laser));add("毛线球",SceneAction(Scene.Yarn));add("玩具篮",ToyPage);
            add("埋伏小老鼠",Play(Act.Ambush,6.4));add("守在洞口",Play(Act.Catch,6));add("追捕并叼回",SceneAction(Scene.Notice));add("追着鼠标跑",SceneAction(Scene.Sprint));
            add("突然跑酷",Run(StartSprint));add("钻进纸箱",Play(Act.Box,9));
        }else if(tab==2){
            add("来找我讨摸",SceneAction(Scene.Visit));add("散步一圈",Run(Stroll));add("趴在任务栏",SceneAction(Scene.Perch));add("拨桌面图标",SceneAction(Scene.Icon));
            add("躲在窗口后",SceneAction(Scene.Hide));add("从屏幕边探头",SceneAction(Scene.Peek));add("沿窗口散步",SceneAction(Scene.Ledge));add("跳上窗口",SceneAction(Scene.Vault));
            add("攀爬窗沿",SceneAction(Scene.Climb));add("悬挂窗沿",SceneAction(Scene.Hang));
            add("爬猫爬架",Run(delegate{Go(Scene.Climb,true,true);}));add("架上散步",Run(delegate{Go(Scene.Ledge,true,true);}));
        }else{
            add("蹭蹭鼠标",SceneAction(Scene.Nuzzle));add("踩奶",Play(Act.Knead,7));add("擦耳洗脸",Play(Act.Groom,5.08));add("横板磨爪",Play(Act.Scratch,6));
            add("纸箱捉迷藏",Play(Act.PeekBox,9));add("伸爪讨摸",SceneAction(Scene.Visit));
            add("猫窝小睡",Run(SleepInNest));add("软垫趴睡",Play(Act.Cushion,60));add("摊平趴睡",Play(Act.Flat,60));
            add("捂脸睡",Play(Act.Mask,60));add("摆放家具",FurniturePage);add(petName+"的生活",LifePage);
        }
    }
    static bool HasClips(){for(int i=0;i<MemoryClip.Titles.Length;i++)if(File.Exists(MemoryClip.PathFor(i)))return true;return false;}
    ImageSource Cover(int id){
        if(covers.ContainsKey(id))return covers[id];
        try{using(var r=new BinaryReader(File.OpenRead(MemoryClip.PathFor(id)))){
            r.ReadDouble();r.ReadInt32();int size=r.ReadInt32();if(size<=0||size>2000000)return null;
            using(var stream=new MemoryStream(r.ReadBytes(size))){var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
                image.StreamSource=stream;image.DecodePixelWidth=78;image.EndInit();image.Freeze();covers[id]=image;return image;}
        }}catch(IOException){return null;}catch(NotSupportedException){return null;}catch(UnauthorizedAccessException){return null;}catch(FileFormatException){return null;}
    }
    void ShowAlbum(){
        var page=Page("实拍相册");var grid=new UniformGrid{Columns=2};page.Children.Add(Gap(grid,0,4));
        foreach(int id in new[]{7,8,9,10,11,0,1,2,3,4,5,6}){
            if(!File.Exists(MemoryClip.PathFor(id)))continue;
            int k=id;var title=MemoryClip.Titles[id];var pic=new Border{Background=new ImageBrush(Cover(id)){Stretch=Stretch.UniformToFill},Width=33,Height=30,CornerRadius=new CornerRadius(6)};
            grid.Children.Add(Btn(title,Gap(Row(pic,Gap(Label(title,12.5),7)),5),41,delegate{popup.IsOpen=false;Replay(k);}));
        }
    }
    void ShowPrefs(){
        var page=Page("偏好设置");var styles=new UniformGrid{Columns=2};page.Children.Add(Gap(styles,0,4));
        foreach(int art in new[]{8,7}){
            int id=art;string name=id==8?"细腻彩铅绘本":"日系手绘动画";bool on=pet.style==id;
            var row=Row(Avatar(id,29),Gap(Label(name,13,on?Accent:TextInk,on),4));row.HorizontalAlignment=HorizontalAlignment.Center;
            styles.Children.Add(Gap(Btn(name,row,42,delegate{pet.style=id;pet.InvalidateVisual();ShowPrefs();},on?Peach:Neutral),2,0,2));
        }
        var sizes=new UniformGrid{Columns=6};page.Children.Add(Gap(sizes,0,8,0,5));
        foreach(double scale in new[]{.65,.85,1,1.25,1.5,2}){
            double z=scale;string name=(100*z).ToString("0")+"%";bool on=zoom==z;
            sizes.Children.Add(Gap(Btn(name,Label(name,12,on?Accent:Muted,on),28,delegate{Zoom(z);ShowPrefs();},on?Peach:"Transparent","桌宠大小 · "+name),1,0,1));
        }
        page.Children.Add(Rule());var opts=new UniformGrid{Columns=2};page.Children.Add(opts);
        Action<string,bool,Action> toggle=(name,on,change)=>{
            var sw=new Border{Width=29,Height=17,CornerRadius=new CornerRadius(9),Background=PaintColor(on?"#548B78":"#C5BEB6"),
                Child=new Border{Width=13,Height=13,Margin=new Thickness(2),HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left,CornerRadius=new CornerRadius(7),Background=Brushes.White}};
            var b=Btn(name,Gap(Sides(Label(name,13),sw,30),7,0,7),31,delegate{change();ShowPrefs();});
            AutomationProperties.SetName(b,name+(on?"，已开启":"，已关闭"));opts.Children.Add(b);
        };
        toggle("鼠标轻抚",hover,delegate{hover=!hover;});toggle("自主活动",auto,delegate{auto=!auto;brain.Start(Act.Watch,2);});
        toggle("桌面散步",roam,delegate{roam=!roam;if(!roam)brain.Start(Act.Watch,2);});toggle("主动找我",cling,delegate{cling=!cling;});
        toggle("偶尔抓鼠",animals,delegate{animals=!animals;});toggle("探索窗口",outings,delegate{outings=!outings;});
        toggle("保持置顶",Topmost,delegate{Topmost=!Topmost;});toggle("全屏隐藏",quietMode,delegate{quietMode=!quietMode;});
        var links=new UniformGrid{Columns=2};page.Children.Add(Gap(links,0,4));
        links.Children.Add(Gap(Btn("陪伴偏好",Label("性格、作息与叫声",12.5,Accent),32,ShowPersonal,Neutral),2,0,2));
        links.Children.Add(Gap(Btn("画面与性能",Label("画面与性能  ›",13,"#346E60",true),32,PerformancePage,"#E1EFE8"),2,0,2));
    }
    void InitPanel(){
        card.Width=CardWidth;card.Height=CardHeight;card.Background=PaintColor(Paper);card.BorderBrush=PaintColor("#E4D9CD");card.BorderThickness=new Thickness(1);
        card.Padding=new Thickness(11,7,11,7);card.CornerRadius=new CornerRadius(18);card.UseLayoutRounding=true;
        TextElement.SetFontFamily(card,new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"));
        TextOptions.SetTextFormattingMode(card,TextFormattingMode.Display);
        var frame=new Border{Padding=new Thickness(12),Child=card,Focusable=true};
        card.Effect=new DropShadowEffect{BlurRadius=15,ShadowDepth=3,Direction=270,Opacity=.20,Color=Color.FromRgb(64,45,33)};
        popup.PlacementTarget=this;popup.Placement=PlacementMode.Custom;popup.AllowsTransparency=true;popup.StaysOpen=false;popup.Child=frame;
        popup.CustomPopupPlacementCallback=(size,target,offset)=>{
            double y=(target.Height-size.Height)/2;
            return new[]{new CustomPopupPlacement(new Point(target.Width-12,y),PopupPrimaryAxis.Vertical),new CustomPopupPlacement(new Point(12-size.Width,y),PopupPrimaryAxis.Vertical)};
        };
        popup.Opened+=delegate{frame.Focus();};
        frame.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){popup.IsOpen=false;e.Handled=true;}};
        KeyboardNavigation.SetTabNavigation(frame,KeyboardNavigationMode.Cycle);
        MouseRightButtonUp+=(s,e)=>{if(!pressed.HasValue && !deskPress.HasValue){OpenPanel();e.Handled=true;}};
        IsVisibleChanged+=delegate{if(!IsVisible)popup.IsOpen=false;};Closing+=delegate{popup.IsOpen=false;};
    }
    void OpenPanel(){ShowHome();popup.IsOpen=true;}
}

