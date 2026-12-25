using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Media.Control;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Status=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

// A sample contains state and commands for the same session. No titles are persisted.
sealed class MusicSource {
    public string Id, Name, State, Title="";
    public bool Playing, Current, Fallback, Paused, ConnectedQQ;
    public Func<Task<bool>> Previous, Toggle, Next;
    public string Caption(bool showTitle){return showTitle && !String.IsNullOrWhiteSpace(Title)?Title:State;}
    public static MusicSource Pick(List<MusicSource> sources,string id){
        if(id!=null)return sources.Find(x=>x.Id==id);
        return sources.Find(x=>x.Current && x.Playing) ?? sources.Find(x=>x.Playing) ?? sources.Find(x=>x.Current) ?? sources.FirstOrDefault();
    }
}
sealed class MusicReader {
    Manager manager;
    DateTime retryAt, lastPeak=DateTime.MinValue;
    // System32 provides split winmd files. Use the native completion callback rather
    // than the SDK-only Windows.winmd extension methods. Never wait on the dispatcher.
    static async Task<T> Result<T>(IAsyncOperation<T> operation){
        var done=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        operation.Completed=(op,state)=>{try{done.TrySetResult(op.GetResults());}catch(Exception e){done.TrySetException(e);}};
        if(await Task.WhenAny(done.Task,Task.Delay(2200))!=done.Task){
            try{operation.Cancel();}catch(Exception){} throw new TimeoutException();
        }
        return await done.Task;
    }
    static bool QQ(string id){return id.IndexOf("qqmusic",StringComparison.OrdinalIgnoreCase)>=0 || id.Contains("QQ音乐");}
    static string AppName(string id){
        if(QQ(id))return "QQ 音乐";
        string name=id.Split('!')[0].Split('_')[0].Split('\\').Last();
        if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
        return String.IsNullOrWhiteSpace(name)?"系统播放器":name;
    }
    static async Task ReadTitle(GlobalSystemMediaTransportControlsSession session,MusicSource row){
        try{
            var meta=await Result(session.TryGetMediaPropertiesAsync());
            if(meta!=null && !String.IsNullOrWhiteSpace(meta.Title))row.Title=(meta.Title+(String.IsNullOrWhiteSpace(meta.Artist)?"":" · "+meta.Artist)).Replace('\n',' ').Replace('\r',' ').Trim();
        }catch(Exception){ /* Some players supply only transport state. */ }
    }
    async Task ReadWindows(List<MusicSource> list,bool titles){
        if(DateTime.UtcNow<retryAt)return;
        if(manager==null)manager=await Result(Manager.RequestAsync());
        var current=manager.GetCurrentSession();var sessions=manager.GetSessions();
        var counts=new Dictionary<string,int>();var metadata=new List<Task>();
        foreach(var session in sessions){
            try{
                var info=session.GetPlaybackInfo();if(info==null || info.PlaybackStatus==Status.Closed)continue;
                string app=session.SourceAppUserModelId??"";
                int n;counts.TryGetValue(app,out n);counts[app]=++n;
                var row=new MusicSource{Id=app+"#"+n,Name=AppName(app)+(n>1?" · "+n:""),Current=Object.Equals(session,current),
                    Playing=info.PlaybackStatus==Status.Playing,Paused=info.PlaybackStatus==Status.Paused};
                row.State=row.Playing?"正在播放":row.Paused?"已暂停":info.PlaybackStatus==Status.Stopped?"已停止":info.PlaybackStatus==Status.Changing?"切换中":"已连接";
                row.ConnectedQQ=QQ(app) && info.PlaybackStatus==Status.Opened;
                var c=info.Controls;
                if(c!=null){
                    if(c.IsPreviousEnabled)row.Previous=()=>Result(session.TrySkipPreviousAsync());
                    if(c.IsNextEnabled)row.Next=()=>Result(session.TrySkipNextAsync());
                    if(row.ConnectedQQ && c.IsPlayPauseToggleEnabled)row.Toggle=()=>Result(session.TryTogglePlayPauseAsync());
                    else if(row.Playing && c.IsPauseEnabled)row.Toggle=()=>Result(session.TryPauseAsync());
                    else if(!row.Playing && c.IsPlayEnabled)row.Toggle=()=>Result(session.TryPlayAsync());
                    else if(c.IsPlayPauseToggleEnabled)row.Toggle=()=>Result(session.TryTogglePlayPauseAsync());
                }
                list.Add(row);
                if(titles)metadata.Add(ReadTitle(session,row));
            }catch(Exception e){Debug.WriteLine(e.Message);}
        }
        await Task.WhenAll(metadata);
        if(current!=null && !list.Any(s=>s.Current)){
            var match=list.Find(s=>s.Id==current.SourceAppUserModelId+"#1");if(match!=null)match.Current=true;
        }
    }
    public async Task<List<MusicSource>> Read(bool titles){
        var list=new List<MusicSource>();
        try{await ReadWindows(list,titles);}catch(Exception e){Debug.WriteLine(e.Message);manager=null;retryAt=DateTime.UtcNow.AddSeconds(12);}
        // Some QQ versions publish metadata and buttons but leave status at Opened.
        // Keep the session for commands; supplement only the ambiguous state.
        var connected=list.Find(x=>x.ConnectedQQ);
        if(connected!=null || !list.Any(x=>QQ(x.Id))){
            var ids=new HashSet<int>();string caption="";
            foreach(string name in new[]{"QQMusic","QQMusicPlayer","QQMusicExternal"}){
                foreach(var p in Process.GetProcessesByName(name))using(p)try{
                    ids.Add(p.Id);
                    if(connected==null && titles && name=="QQMusic" && !String.IsNullOrWhiteSpace(p.MainWindowTitle))caption=p.MainWindowTitle.Trim();
                }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
            if(ids.Count>0){
                try{if(QQMeter.Audible(ids))lastPeak=DateTime.UtcNow;}catch(InvalidCastException){ /* driver does not expose the meter */ }
                bool output=(DateTime.UtcNow-lastPeak).TotalSeconds<3.5;
                if(connected!=null){
                    if(output){connected.Playing=true;connected.State="有声音输出";}
                    return list;
                }
                if(caption.Replace(" ","")=="QQ音乐")caption="";
                list.Add(new MusicSource{Id="qq:keys",Name="QQ 音乐",Fallback=true,Playing=output,
                    State=output?"有声音输出":"播放状态未知",Title=caption==""?"":"窗口："+caption});
            }else lastPeak=DateTime.MinValue;
        }
        return list;
    }
}
