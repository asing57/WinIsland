// WinIsland - microphone mute (system-wide) and input level, through Windows Core Audio.
using System;
using System.Runtime.InteropServices;

namespace WinIsland
{
    /// <summary>
    /// Mutes/unmutes the default microphone for every app at once (the same switch as Windows Sound settings),
    /// and reads its input level so the island can warn "you're muted" when you talk. Never records audio.
    /// Use from the UI thread only.
    /// </summary>
    static class MicControl
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumeratorCom { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate([MarshalAs(UnmanagedType.LPStruct)] Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig] int OpenPropertyStore(int stgmAccess, out IntPtr ppProperties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr p);
            int UnregisterControlChangeNotify(IntPtr p);
            int GetChannelCount(out uint count);
            int SetMasterVolumeLevel(float db, IntPtr ctx);
            int SetMasterVolumeLevelScalar(float level, IntPtr ctx);
            int GetMasterVolumeLevel(out float db);
            int GetMasterVolumeLevelScalar(out float level);
            int SetChannelVolumeLevel(uint ch, float db, IntPtr ctx);
            int SetChannelVolumeLevelScalar(uint ch, float level, IntPtr ctx);
            int GetChannelVolumeLevel(uint ch, out float db);
            int GetChannelVolumeLevelScalar(uint ch, out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr ctx);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float pfPeak);
        }

        const int eCapture = 1, eConsole = 0, eCommunications = 2, CLSCTX_ALL = 23;

        static IAudioEndpointVolume volConsole, volComms;
        static IAudioMeterInformation meter;
        static DateTime retryAfter = DateTime.MinValue, acquiredAt = DateTime.MinValue;

        /// <summary>True when a microphone exists and can be controlled.</summary>
        public static bool Available { get { return Acquire(); } }

        /// <summary>Muted state of the default microphone, or null when there is none.</summary>
        public static bool? IsMuted()
        {
            if (!Acquire()) return null;
            try
            {
                bool m;
                if (volConsole.GetMute(out m) != 0) { Fail(); return null; }
                return m;
            }
            catch { Fail(); return null; }
        }

        /// <summary>Sets the mute state on the default and the default communications microphone. Returns the new state, or null.</summary>
        public static bool? SetMuted(bool mute)
        {
            if (!Acquire()) return null;
            try
            {
                if (volConsole.SetMute(mute, IntPtr.Zero) != 0) { Fail(); return null; }
                if (volComms != null && !ReferenceEquals(volComms, volConsole)) volComms.SetMute(mute, IntPtr.Zero);
                return IsMuted();
            }
            catch (Exception ex) { Log.Error("Mic mute", ex); Fail(); return null; }
        }

        public static bool? Toggle()
        {
            bool? cur = IsMuted();
            if (!cur.HasValue) return null;
            return SetMuted(!cur.Value);
        }

        /// <summary>0..1 input peak, or -1 when unavailable.</summary>
        public static float InputPeak()
        {
            if (!Acquire() || meter == null) return -1f;
            try { float p; return meter.GetPeakValue(out p) == 0 ? p : -1f; }
            catch { Fail(); return -1f; }
        }

        /// <summary>Forget the cached device (call after audio devices change).</summary>
        public static void Reset() { volConsole = null; volComms = null; meter = null; retryAfter = DateTime.MinValue; }

        static bool Acquire()
        {
            if (volConsole != null)
            {
                if ((DateTime.UtcNow - acquiredAt).TotalSeconds < 30) return true;
                Reset();   // re-check every 30 s in case a headset was plugged in
            }
            if (DateTime.UtcNow < retryAfter) return false;
            try
            {
                IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                IMMDevice dev;
                if (en.GetDefaultAudioEndpoint(eCapture, eConsole, out dev) != 0 || dev == null) { Fail(); return false; }
                object o;
                if (dev.Activate(typeof(IAudioEndpointVolume).GUID, CLSCTX_ALL, IntPtr.Zero, out o) != 0 || o == null) { Fail(); return false; }
                volConsole = (IAudioEndpointVolume)o;
                if (dev.Activate(typeof(IAudioMeterInformation).GUID, CLSCTX_ALL, IntPtr.Zero, out o) == 0 && o != null) meter = (IAudioMeterInformation)o;
                string idConsole; dev.GetId(out idConsole);

                IMMDevice comms;
                if (en.GetDefaultAudioEndpoint(eCapture, eCommunications, out comms) == 0 && comms != null)
                {
                    string idComms; comms.GetId(out idComms);
                    if (idComms != idConsole && comms.Activate(typeof(IAudioEndpointVolume).GUID, CLSCTX_ALL, IntPtr.Zero, out o) == 0 && o != null)
                        volComms = (IAudioEndpointVolume)o;
                }
                acquiredAt = DateTime.UtcNow;
                return true;
            }
            catch { Fail(); return false; }
        }

        static void Fail() { volConsole = null; volComms = null; meter = null; retryAfter = DateTime.UtcNow.AddSeconds(10); }
    }

    /// <summary>Pure logic for the "you're talking while muted" hint, so it can be unit-tested.</summary>
    sealed class MutedTalkDetector
    {
        int loudTicks;
        DateTime lastWarn = DateTime.MinValue;

        /// <summary>Feed one sample per second. Returns true when the user should be warned.</summary>
        public bool Sample(bool inCall, bool muted, float inputPeak, DateTime nowUtc)
        {
            if (!inCall || !muted || inputPeak < 0f) { loudTicks = 0; return false; }
            if (inputPeak > 0.08f) loudTicks++; else loudTicks = 0;
            if (loudTicks >= 2 && (nowUtc - lastWarn).TotalSeconds >= 45)
            {
                lastWarn = nowUtc; loudTicks = 0;
                return true;
            }
            return false;
        }
    }
}
