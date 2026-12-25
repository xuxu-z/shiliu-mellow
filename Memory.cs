using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Text;

sealed partial class Companion {
    string store;bool live,saveError,sound,keepDiary=true,clockMode=true;
    int nature,volume=1,pets,games,days,minutes;bool playing;double elapsed,saveAt,voiceAt,napTime;
    string day="",recording="";
    readonly List<string> journal=new List<string>();
    readonly int[] favorites=new int[7];
    readonly MediaPlayer player=new MediaPlayer();
    Act lastAct=Act.Watch;Scene lastScene;double lastStroke=-30;
    string VoicePath {get{return recording.Length==0?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"纸箱原声.wav"):recording;}}
    void InitMemory(string folder){
        live=true;store=Path.Combine(folder,"十六的记忆.txt");LoadFeatures(folder);
        try{
            if(File.Exists(store)){
                var lines=File.ReadAllLines(store,Encoding.UTF8);
                var data=new Dictionary<string,string>();foreach(var line in lines){int k=line.IndexOf('=');if(k<0)continue;string val=line.Substring(k+1);if(line.StartsWith("note=")){journal.Add(val);continue;}data[line.Substring(0,k)]=val;}
                Func<string,int,int> get=(key,def)=>{int i;return data.ContainsKey(key)&&int.TryParse(data[key],out i)&&i>=0?i:def;};
                string savedName;if(data.TryGetValue("petName",out savedName) && ValidName(savedName))petName=savedName.Trim();
                day=data.ContainsKey("day")?data["day"]:"";days=get("days",0);pets=get("pets",0);games=get("games",0);minutes=get("minutes",0);
                LoadDaily(get);for(int i=0;i<favorites.Length;i++)favorites[i]=get("toy"+i,0);
                pet.style=get("style",8)==7?7:8;nature=Math.Min(2,get("nature",0));volume=Math.Min(2,get("volume",1));
                var zooms=new[]{65,85,100,125,150,200};int percent=get("zoom",100);if(zooms.Contains(percent))Zoom(percent*.01);
                int flags=get("flags",1023);hover=(flags&1)!=0;auto=(flags&2)!=0;roam=(flags&4)!=0;cling=(flags&8)!=0;animals=(flags&16)!=0;outings=(flags&32)!=0;quietMode=(flags&64)!=0;Topmost=(flags&128)!=0;
                keepDiary=(flags&256)!=0;clockMode=(flags&512)!=0;sound=(flags&1024)!=0;
                recording=data.ContainsKey("voice")?data["voice"]:"";
                if(!File.Exists(VoicePath))sound=false;
                brain.energy=Math.Min(1,get("energy",100)*.01+Math.Min(.86,Math.Max(0,(DateTime.UtcNow-File.GetLastWriteTimeUtc(store)).TotalMinutes/90)));
            }
        }catch(IOException){saveError=true;}catch(UnauthorizedAccessException){saveError=true;}
        RefreshName();
        player.MediaEnded+=delegate{playing=false;};
        player.MediaFailed+=delegate{playing=false;sound=false;Tip("录音无法播放，请重新选择音频文件。");};
        starts++;hours[DateTime.Now.Hour]++;DayChange();Learn();brain.bond=brain.baseline;
        Closing+=delegate{SaveFeatures();SaveMemory();player.Close();};popup.Closed+=delegate{SaveMemory();};
    }
    void Learn(){brain.baseline=Math.Min(.55,.012*days+.009*pets+.004*games);}
    void DayChange(){string now=DateTime.Now.ToString("yyyy-MM-dd");if(now==day)return;caughtToday=secondsToday=0;days++;day=now;Note("又见面啦，今天也陪着你。");}
    void Note(string line){if(!keepDiary)return;journal.Insert(0,DateTime.Now.ToString("MM/dd HH:mm ")+line);if(journal.Count>180)journal.RemoveRange(180,journal.Count-180);}
    void SaveMemory(){
        if(!live)return;int flags=(hover?1:0)|(auto?2:0)|(roam?4:0)|(cling?8:0)|(animals?16:0)|(outings?32:0)|(quietMode?64:0)|(Topmost?128:0)|(keepDiary?256:0)|(clockMode?512:0)|(sound?1024:0);
        var lines=new List<string>{"petName="+petName,"day="+day,"days="+days,"pets="+pets,"games="+games,"minutes="+minutes,"style="+pet.style,"zoom="+Math.Round(100*zoom),"flags="+flags,"nature="+nature,"volume="+volume,"voice="+recording,"energy="+Math.Round(100*brain.energy)};
        SaveDaily(lines);for(int i=0;i<favorites.Length;i++)lines.Add("toy"+i+"="+favorites[i]);foreach(var line in journal)lines.Add("note="+line);
        try{string temp=store+".new";File.WriteAllLines(temp,lines,Encoding.UTF8);if(File.Exists(store))File.Replace(temp,store,null);else File.Move(temp,store);saveError=false;}
        catch(IOException){saveError=true;}catch(UnauthorizedAccessException){saveError=true;}
    }
    void Voice(bool preview){
        if(!preview && (!sound || pet.t<voiceAt))return;
        if(!File.Exists(VoicePath)){if(preview)Tip("请先导入"+petName+"的短录音。");return;}
        try{player.Close();player.Volume=new[]{.2,.46,.78}[volume];player.Open(new Uri(VoicePath,UriKind.Absolute));player.Play();playing=true;voiceAt=pet.t+50;}
        catch(Exception){sound=false;Tip("请换一段有效的录音。");}
    }
    void ImportVoice(){
        var dialog=new Microsoft.Win32.OpenFileDialog{Title="选择"+petName+"的短录音",Filter="录音文件|*.wav;*.mp3;*.m4a",CheckFileExists=true};
        if(dialog.ShowDialog()==true){recording=dialog.FileName;sound=false;SaveMemory();Voice(true);}OpenPanel();ShowPersonal();
    }
    void RememberLife(double dt){
        if(!live)return;
        if(playing && player.Position.TotalSeconds>5){player.Stop();playing=false;}
        History(dt);elapsed+=dt;if(elapsed>=60){elapsed-=60;minutes++;DayChange();}
        if(pet.t>=saveAt){SaveMemory();saveAt=pet.t+30;}
        var a=brain.action;var s=world.scene;
        if(a!=lastAct){
            if((a==Act.Pat || a==Act.Rub || a==Act.Arch) && pet.t-lastStroke>3){pets++;Learn();lastStroke=pet.t;Note(a==Act.Rub?"挠了下巴，舒服得眯起眼。":"被你摸了摸。");}
            if(a==Act.Knead)Note("在软垫上踩了踩奶。");
            if(a==Act.Nuzzle){Voice(false);Note("凑过来蹭了蹭你的鼠标。");}
            if(a==Act.Lift)Note("被抱起来了，还是更喜欢摸摸。");
            if(a==Act.Wand && s==Scene.None){games++;if(brain.follow){favorites[0]++;wandRounds++;}Note("坐着拍了一会儿羽毛。");}
            lastAct=a;
        }
        if(s!=lastScene){
            if(s==Scene.Drop){Note("把抓到的小老鼠叼回来了。");Voice(false);}
            if(s==Scene.Beckon)Voice(false);
            if(s==Scene.Hug)Note("抓住了羽毛，抱紧了蹬蹬腿。");
            lastScene=s;
        }
        if(brain.Asleep){napTime+=dt;if(napTime>=4 && napTime-dt<4)Note(a==Act.Nest?"钻进猫窝睡着了。":"找了个舒服的姿势睡着了。");}else napTime=0;
    }
    int Favorite {get{return Array.IndexOf(favorites,favorites.Max());}}
    void RecordGame(Scene s,bool manual){
        if(!live)return;
        if(s==Scene.Notice){games++;Note("发现一只小老鼠！");return;}
        if(s==Scene.Pong || s==Scene.Butterfly || s==Scene.Cord){games++;if(manual)favorites[s==Scene.Pong?3:s==Scene.Butterfly?4:5]++;Learn();return;}
        if(s!=Scene.Feather&&s!=Scene.Laser&&s!=Scene.Yarn)return;
        if(s==Scene.Feather)wandRounds++;
        int i=s==Scene.Feather?0:s==Scene.Laser?1:2;games++;if(manual)favorites[i]++;Learn();Note("玩起了"+new[]{"逗猫棒","激光点","毛线球"}[i]+"。");
    }
    bool OwnPlan(){
        int h=DateTime.Now.Hour;bool night=clockMode && (h>=23 || h<7);
        if(brain.action==Act.Eat){brain.Start(Act.Groom,5.1);return true;}
        if(brain.action==Act.Knead){brain.Start(Act.Cushion,night?58:18);return true;}
        if(brain.action!=Act.Watch)return false;
        if(brain.wake<=0 && (brain.energy<.28 || rnd.NextDouble()<(night?.64:nature==2?.27:.09))){
            var beds=new[]{Act.Flat,Act.Mask,Act.Nest,Act.Knead,Act.Curl,Act.Nap};var bed=beds[rnd.Next(beds.Length)];
            brain.Start(bed,bed==Act.Knead?6:night?rnd.Next(45,96):rnd.Next(18,38));return true;
        }
        if(brain.grudge>.48){brain.Start(Act.Squint,3);return true;}
        if(!night && roam && cling && brain.idle>10 && pet.t>nextVisit && rnd.NextDouble()<(nature==1?.88:.51)+.3*brain.baseline)return Go(Scene.Nuzzle,false);
        if(!night && brain.energy>.55 && pet.t>=nextScene && favorites.Max()>0 && rnd.NextDouble()<.55){
            if(Favorite==6){brain.Start(Act.Fish,5);nextScene=pet.t+75;return true;}
            if(Favorite>=3 && Favorite<=4 && roam)return Go(Favorite==3?Scene.Pong:Scene.Butterfly,false);
            if(Favorite==2 && roam)return Go(Scene.Yarn,false);
            if(Favorite==0){nextScene=pet.t+75;brain.Start(Act.Wand,4.7);return true;}
            if(Favorite==1){nextScene=pet.t+75;brain.Start(Act.Ambush,6.4);return true;}
        }
        if(rnd.NextDouble()<.26){var a=new[]{Act.Groom,Act.Scratch,Act.PeekBox,Act.Knead,Act.Wash};brain.Start(a[rnd.Next(a.Length)],5.2);return true;}
        return false;
    }
    void Diary(){
        var page=Page("陪伴日记");var data=new UniformGrid{Columns=3};
        foreach(string value in new[]{days+" 天",pets+" 次摸摸",games+" 次玩耍"})data.Children.Add(Label(value,13,Accent,true));
        page.Children.Add(new Border{CornerRadius=new CornerRadius(10),Background=PaintColor(Peach),Height=36,Child=data});
        string state=brain.Asleep?"睡得正香":brain.grudge>.48?"有点小脾气":brain.energy<.27?"犯困了":brain.excitement>.48?"玩得正开心":"想和你待一会儿";
        string favorite=favorites.Max()==0?"": "  ·  常玩"+new[]{"逗猫棒","激光点","毛线球","乒乓球","蝴蝶","小绳子","小鱼抱枕"}[Favorite];
        page.Children.Add(Gap(Label(saveError?"无法保存，请移到可写目录":state+favorite,12.5,Muted),0,8,0,6));
        var notes=new StackPanel();foreach(string entry in journal){var txt=Label(entry,12,TextInk);txt.TextWrapping=TextWrapping.Wrap;txt.HorizontalAlignment=HorizontalAlignment.Left;notes.Children.Add(Gap(txt,4,5,3,5));}
        if(journal.Count==0)notes.Children.Add(Label("还没有记录",13,Muted));
        page.Children.Add(new ScrollViewer{Content=notes,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Height=176});
    }
    void ShowPersonal(){
        var page=Page("陪伴偏好");
        Action<string[],int,Action<int>> options=(names,index,assign)=>{
            var row=new UniformGrid{Columns=names.Length};for(int i=0;i<names.Length;i++){int k=i;bool on=i==index;
                row.Children.Add(Gap(Btn(names[i],Label(names[i],13,on?Accent:Muted,on),32,delegate{assign(k);ShowPersonal();},on?Peach:Neutral),2,0,2));}
            page.Children.Add(Gap(row,0,4,0,5));};
        options(new[]{"自然","更黏人","爱睡觉"},nature,k=>nature=k);
        var toggles=new UniformGrid{Columns=2};page.Children.Add(toggles);
        Action<string,bool,Action> toggle=(name,on,set)=>toggles.Children.Add(Gap(Btn(name,Label(name+(on?" · 开":" · 关"),13,on?"#316F61":Muted),31,delegate{set();ShowPersonal();},on?"#E3F0E9":Neutral),2,0,2));
        toggle("昼夜作息",clockMode,delegate{clockMode=!clockMode;});toggle("记录日记",keepDiary,delegate{keepDiary=!keepDiary;});
        page.Children.Add(Gap(Rule(),4,10,4,8));
        page.Children.Add(Label(recording.Length==0?"纸箱片段 · 叫声来源待确认":"已选择自己的录音",13,Muted));
        var voice=new UniformGrid{Columns=3};page.Children.Add(Gap(voice,0,7,0,3));
        voice.Children.Add(Gap(Btn("试听",Label("试听",13),31,delegate{Voice(true);},Neutral),2,0,2));
        voice.Children.Add(Gap(Btn("导入",Label("导入",13),31,Run(ImportVoice),Neutral),2,0,2));
        voice.Children.Add(Gap(Btn("叫声",Label(sound?"叫声 · 开":"叫声 · 关",13),31,delegate{if(File.Exists(VoicePath)){sound=!sound;if(!sound){player.Stop();playing=false;}}else Tip("请先导入录音。");ShowPersonal();},sound?"#E3F0E9":Neutral),2,0,2));
        options(new[]{"轻声","适中","响亮"},volume,k=>volume=k);
        page.Children.Add(Btn("返回设置",Label("返回偏好设置",13,Accent),30,ShowPrefs));
    }
}
