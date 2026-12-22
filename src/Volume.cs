using System;
using System.Runtime.InteropServices;

namespace PulseIsland
{
    internal sealed class OutputVolume : IDisposable
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class Enumerator { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        private interface IDevices
        {
            void EnumAudioEndpoints(int flow, uint mask, out IntPtr list);
            void GetDefaultAudioEndpoint(int flow, int role, out IDevice endpoint);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        private interface IDevice
        {
            void Activate(ref Guid iid, uint context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object api);
            void OpenPropertyStore(int mode, out IntPtr props);
            void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        private interface IEndpoint
        {
            void RegisterControlChangeNotify(IntPtr callback);
            void UnregisterControlChangeNotify(IntPtr callback);
            void GetChannelCount(out uint channels);
            void SetMasterVolumeLevel(float db, ref Guid context);
            void SetMasterVolumeLevelScalar(float value, ref Guid context);
            void GetMasterVolumeLevel(out float db);
            void GetMasterVolumeLevelScalar(out float value);
            void SetChannelVolumeLevel(uint channel, float db, ref Guid context);
            void SetChannelVolumeLevelScalar(uint channel, float value, ref Guid context);
            void GetChannelVolumeLevel(uint channel, out float db);
            void GetChannelVolumeLevelScalar(uint channel, out float value);
            void SetMute([MarshalAs(UnmanagedType.Bool)] bool value, ref Guid context);
            void GetMute([MarshalAs(UnmanagedType.Bool)] out bool value);
        }

        private IDevices enumerator;
        private IEndpoint endpoint;
        private string deviceId;
        private double checkedAt = -99;
        private Guid context = Guid.NewGuid();
        public bool Available { get { return endpoint != null; } }
        public double Value { get; private set; }
        public bool Muted { get; private set; }

        public void Update()
        {
            try
            {
                if (Runtime.Now - checkedAt > 1.5)
                {
                    checkedAt = Runtime.Now;
                    if (enumerator == null) enumerator = (IDevices)new Enumerator();
                    IDevice device;
                    enumerator.GetDefaultAudioEndpoint(0, 1, out device);
                    try
                    {
                        string id;
                        device.GetId(out id);
                        if (id != deviceId || endpoint == null)
                        {
                            ReleaseEndpoint();
                            Guid iid = typeof(IEndpoint).GUID;
                            object api;
                            device.Activate(ref iid, 23, IntPtr.Zero, out api);
                            endpoint = (IEndpoint)api;
                            deviceId = id;
                        }
                    }
                    finally { Marshal.ReleaseComObject(device); }
                }
                if (endpoint == null) return;
                float scalar;
                bool mute;
                endpoint.GetMasterVolumeLevelScalar(out scalar);
                endpoint.GetMute(out mute);
                Value = scalar;
                Muted = mute;
            }
            catch { ReleaseEndpoint(); }
        }

        public void Set(double value)
        {
            if (endpoint == null) return;
            try
            {
                endpoint.SetMasterVolumeLevelScalar((float)Runtime.Limit(value), ref context);
                if (Muted && value > 0) endpoint.SetMute(false, ref context);
                Update();
            }
            catch { ReleaseEndpoint(); }
        }

        public void ToggleMute()
        {
            if (endpoint == null) return;
            try { endpoint.SetMute(!Muted, ref context); Update(); }
            catch { ReleaseEndpoint(); }
        }

        private void ReleaseEndpoint()
        {
            if (endpoint != null) Marshal.ReleaseComObject(endpoint);
            endpoint = null;
        }

        public void Dispose()
        {
            ReleaseEndpoint();
            if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            enumerator = null;
        }
    }
}
