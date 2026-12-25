using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Only read a scalar peak for QQ Music on active render endpoints. No capture,
// no microphone and no inference of pause from a silent or muted passage.
static class QQMeter {
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevices {
        void EnumAudioEndpoints(int flow,uint mask,out ICollection devices);
    }
    [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICollection {
        void GetCount(out uint count);void Item(uint index,out IDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevice {
        void Activate(ref Guid id,uint context,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)] out object instance);
    }
    [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IManager {
        void GetAudioSessionControl();void GetSimpleAudioVolume();void GetSessionEnumerator(out ISessions sessions);
    }
    [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessions {
        void GetCount(out int count);void GetSession(int index,[MarshalAs(UnmanagedType.IUnknown)]out object session);
    }
    [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISession2 {
        void GetState(out int state);void GetDisplayName();void SetDisplayName();void GetIconPath();void SetIconPath();
        void GetGroupingParam();void SetGroupingParam();void RegisterAudioSessionNotification();void UnregisterAudioSessionNotification();
        void GetSessionIdentifier();void GetSessionInstanceIdentifier();void GetProcessId(out int pid);
    }
    [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMeter { void GetPeakValue(out float level); }
    static void Release(object o){if(o!=null)Marshal.ReleaseComObject(o);}
    public static bool Audible(HashSet<int> ids){
        IDevices api=null;ICollection endpoints=null;
        try{
            api=(IDevices)new Enumerator();api.EnumAudioEndpoints(0,1,out endpoints);
            uint count;endpoints.GetCount(out count);
            for(uint i=0;i<count;i++){
                IDevice device=null;object manager=null;ISessions sessions=null;
                try{
                    endpoints.Item(i,out device);Guid id=typeof(IManager).GUID;device.Activate(ref id,23,IntPtr.Zero,out manager);
                    ((IManager)manager).GetSessionEnumerator(out sessions);int n;sessions.GetCount(out n);
                    for(int j=0;j<n;j++){
                        object session=null;
                        try{
                            sessions.GetSession(j,out session);var control=session as ISession2;if(control==null)continue;
                            int pid,state;control.GetProcessId(out pid);if(!ids.Contains(pid))continue;
                            control.GetState(out state);var meter=session as IMeter;if(state!=1 || meter==null)continue;
                            float level;meter.GetPeakValue(out level);if(level>0.00001f)return true;
                        }catch(COMException){}finally{Release(session);}
                    }
                }catch(COMException){}finally{Release(sessions);Release(manager);Release(device);}
            }
        }catch(COMException){}finally{Release(endpoints);Release(api);}
        return false;
    }
}

