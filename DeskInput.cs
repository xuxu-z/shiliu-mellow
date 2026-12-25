using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows;

// Input events become anonymous beats before reaching the scene. No text conversion,
// event history, global hooks, mouse positions or per-key statistics.
enum DeskBeat { Relax, Type, Mouse }
sealed class DeskRhythm {
    public long Fish;
    public bool Enabled=true;
    public double Last=-100;
    public DeskBeat Mode;
    public DeskBeat At(double now){return now-Last<.86?Mode:DeskBeat.Relax;}
    public void Rest(){Last=-100;Mode=DeskBeat.Relax;}
    public void Earn(DeskBeat kind,int count,double now){
        if(!Enabled || count<=0 || kind==DeskBeat.Relax)return;
        Fish+=Math.Min(Int64.MaxValue-Fish,count);Mode=kind;Last=now;
    }
}
sealed class DeskInput : IDisposable {
    [StructLayout(LayoutKind.Sequential)] struct Device {
        public ushort Page,Usage;public uint Flags;public IntPtr Target;
        public Device(ushort usage,IntPtr target){Page=1;Usage=usage;Flags=target==IntPtr.Zero?1u:0x2100u;Target=target;}
    }
    [StructLayout(LayoutKind.Sequential)] struct Header {public uint Type,Size;public IntPtr Source,Param;}
    [StructLayout(LayoutKind.Explicit,Size=24)] struct Payload {
        [FieldOffset(0)] public ushort Scan;
        [FieldOffset(2)] public ushort KeyFlags;
        [FieldOffset(4)] public ushort MouseButtons;
        [FieldOffset(6)] public ushort Fallback;
    }
    [StructLayout(LayoutKind.Sequential)] struct Packet {public Header Head;public Payload Data;}
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices([In] Device[] devices,uint count,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr input,uint command,out Packet packet,ref uint bytes,uint headerSize);
    static readonly uint packetSize=(uint)Marshal.SizeOf(typeof(Packet)),headerSize=(uint)Marshal.SizeOf(typeof(Header));
    static bool Register(IntPtr hwnd){return RegisterRawInputDevices(new[]{new Device(6,hwnd),new Device(2,hwnd)},2,(uint)Marshal.SizeOf(typeof(Device)));}
    // A transient down bit prevents the OS's auto-repeat from awarding more fish.
    // It is cleared on release, disconnect, and whenever the avatar is hidden.
    readonly bool[] held=new bool[2048];
    internal bool Press(ushort scan,ushort flags,ushort fallback){
        if(scan>=255 || fallback==255 || (scan==0 && fallback==0))return false;
        int bit=(scan==0?1024+(fallback&255):scan)+((flags&6)<<7);
        bool down=(flags&1)==0,was=held[bit];held[bit]=down;return down&&!was;
    }
    internal static int Clicks(ushort buttons){
        int count=0;for(int b=buttons&0x155;b!=0;b&=b-1)count++;return count;
    }
    HwndSource target;
    readonly Action<DeskBeat,int> reward;
    public DeskInput(Action<DeskBeat,int> earned){reward=earned;}
    public bool Active {get{return target!=null;}}
    public bool Start(HwndSource source){
        if(Active)return true;
        if(source==null || source.IsDisposed || source.Handle==IntPtr.Zero || !Register(source.Handle))return false;
        target=source;target.AddHook(OnMessage);return true;
    }
    public void Dispose(){
        if(target!=null){Register(IntPtr.Zero);if(!target.IsDisposed)target.RemoveHook(OnMessage);target=null;}
        Array.Clear(held,0,held.Length);
    }
    IntPtr OnMessage(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0xFE)Array.Clear(held,0,held.Length);
        if(msg!=0xFF || !Active)return IntPtr.Zero;
        Packet packet;uint bytes=packetSize;
        uint read=GetRawInputData(lp,0x10000003,out packet,ref bytes,headerSize);
        if(read<headerSize+8 || read>packetSize)return IntPtr.Zero;
        if(packet.Head.Type==0){int n=Clicks(packet.Data.MouseButtons);if(n>0)reward(DeskBeat.Mouse,n);}
        else if(packet.Head.Type==1 && Press(packet.Data.Scan,packet.Data.KeyFlags,packet.Data.Fallback))reward(DeskBeat.Type,1);
        // Do not consume WM_INPUT: Windows still needs its normal cleanup path.
        return IntPtr.Zero;
    }
}
sealed partial class Companion {
    readonly DeskRhythm rhythm=new DeskRhythm();
    DeskInput inputBeats;
    double nextFishSave;
    long savedFish;
    void InitRhythm(){
        inputBeats=new DeskInput(delegate(DeskBeat kind,int n){rhythm.Earn(kind,n,clock.Elapsed.TotalSeconds);});
        IsVisibleChanged+=delegate{SyncRhythm();};
        Closing+=delegate{inputBeats.Dispose();};
    }
    void SyncRhythm(){
        if(deskMode && rhythm.Enabled && IsVisible && IsLoaded && !muted && !ending){
            if(!inputBeats.Start(PresentationSource.FromVisual(this) as HwndSource))Tip("没有接收到键鼠信号，请在同桌菜单重新开启键鼠互动。");
        }else{
            inputBeats.Dispose();rhythm.Rest();
            if(deskMode && savedFish!=rhythm.Fish)SaveFeatures();
        }
    }
    void FlushFish(){
        double now=clock.Elapsed.TotalSeconds;
        if(savedFish==rhythm.Fish || now<nextFishSave)return;
        nextFishSave=now+10;SaveFeatures();
    }
}

