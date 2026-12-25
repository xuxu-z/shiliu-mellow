using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

sealed partial class Companion {
    const string AppLock=@"Local\Shiliu.DesktopCompanion";
    // A second launch signals the existing UI, never creates a tray icon, and
    // never opens the save. Events also work while the existing UI is hidden.
    static int Launch(string[] args,bool useSave){
        bool first;
        using(var mutex=new Mutex(false,AppLock,out first)){
            if(!first){
                try{using(var wake=EventWaitHandle.OpenExisting(AppLock+(args.Length==1 && args[0]=="--desk"?".desk":".show")))wake.Set();}
                catch(WaitHandleCannotBeOpenedException){} // older build or still starting
                catch(UnauthorizedAccessException){}
                return 0;
            }
            using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,AppLock+".show"))
            using(var asDesk=new EventWaitHandle(false,EventResetMode.AutoReset,AppLock+".desk")){
                var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};var win=new Companion();
                if(useSave){win.InitMemory(SaveFolder(AppDomain.CurrentDomain.BaseDirectory));if(args.Length==1)win.preferDesk=true;}
                var show=win.Listen(wake,false);var deskRequest=win.Listen(asDesk,true);
                try{return RunCompanion(app,win,args);}finally{show.Unregister(null);deskRequest.Unregister(null);}
            }
        }
    }
    static string SaveFolder(string folder){
        // An unpacked copy sitting directly next to the main release can share
        // the release save. Never redirect a folder with a save of its own.
        var dir=new DirectoryInfo(folder);
        if(dir.Name!="十六桌面小窝" || dir.Parent==null || File.Exists(Path.Combine(folder,"十六的记忆.txt")) || File.Exists(Path.Combine(folder,"十六工作小助手.txt")))return folder;
        var parent=dir.Parent.FullName;
        return File.Exists(Path.Combine(parent,"Shiliu.exe")) && File.Exists(Path.Combine(parent,"十六的记忆.txt"))?parent:folder;
    }
    RegisteredWaitHandle Listen(WaitHandle signal,bool wantDesk){
        return ThreadPool.RegisterWaitForSingleObject(signal,delegate{
            if(Dispatcher.HasShutdownStarted)return;
            Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(delegate{
                if(ending)return;
                if(!IsVisible)Show();
                if(wantDesk && !deskMode)SwitchAvatar(true);
                if(!world.Active && !OnSeat)Clamp();
                if(deskMode)desk.Reply(DeskAction.Screen,"我在这里呀。");
            }));
        },null,Timeout.Infinite,false);
    }
}
