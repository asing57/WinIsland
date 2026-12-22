// WinIsland - network speed, CPU, RAM, battery, audio level and full-screen detection.
using System;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace WinIsland
{
    sealed class SystemMonitor
    {
        public double DownBps, UpBps;
        public float Cpu;
        public uint Ram;
        public int Battery = -1;
        public bool Charging;
        public bool BatterySaver;     // Windows battery saver / energy saver is on

        // Adapter list is cached: enumerating adapters is the expensive part, reading their counters is cheap.
        NetworkInterface[] adapters;
        DateTime adaptersAt = DateTime.MinValue;
        volatile bool adaptersDirty = true;

        public SystemMonitor()
        {
            try { NetworkChange.NetworkAddressChanged += delegate { adaptersDirty = true; }; } catch { }
        }

        long lastRx = -1, lastTx = -1;
        DateTime lastNet = DateTime.MinValue;
        ulong lastIdle, lastKern, lastUser;

        // Virtual / tunnel adapters carry the same bytes as the physical adapter, so counting them would double the speed.
        static readonly string[] VirtualHints = {
            "virtual", "hyper-v", "vethernet", "vmware", "virtualbox", "loopback", "pseudo", "tap-", "tap adapter",
            "wintun", "wireguard", "openvpn", "npcap", "teredo", "isatap", "6to4", "wan miniport", "kernel debug", "container"
        };

        static bool IsVirtual(NetworkInterface ni)
        {
            string d = ((ni.Description ?? "") + " " + (ni.Name ?? "")).ToLowerInvariant();
            foreach (string h in VirtualHints) if (d.Contains(h)) return true;
            return false;
        }

        public void Sample()
        {
            SampleNetwork();
            SampleCpuRam();
            SampleBattery();
        }

        void RefreshAdapters()
        {
            System.Collections.Generic.List<NetworkInterface> phys = new System.Collections.Generic.List<NetworkInterface>();
            System.Collections.Generic.List<NetworkInterface> virt = new System.Collections.Generic.List<NetworkInterface>();
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                if (IsVirtual(ni)) virt.Add(ni); else phys.Add(ni);
            }
            if (phys.Count == 0) phys = virt;   // e.g. only a VPN adapter is up
            adapters = phys.ToArray();
            adaptersAt = DateTime.UtcNow;
            adaptersDirty = false;
            lastRx = -1;                        // the set changed: skip one sample instead of showing a false spike
        }

        void SampleNetwork()
        {
            DateTime now = DateTime.UtcNow;
            long rx = 0, tx = 0;
            try
            {
                if (adapters == null || adaptersDirty || (now - adaptersAt).TotalSeconds > 60) RefreshAdapters();
                foreach (NetworkInterface ni in adapters)
                {
                    IPInterfaceStatistics st = ni.GetIPStatistics();   // 64-bit counters
                    rx += st.BytesReceived; tx += st.BytesSent;
                }
            }
            catch { adaptersDirty = true; lastRx = -1; return; }

            if (lastRx >= 0 && lastNet != DateTime.MinValue)
            {
                double dt = (now - lastNet).TotalSeconds;
                if (dt >= 0.25 && dt < 30)
                {
                    DownBps = Math.Max(0, rx - lastRx) / dt;
                    UpBps = Math.Max(0, tx - lastTx) / dt;
                }
            }
            lastRx = rx; lastTx = tx; lastNet = now;
        }

        static ulong Ft(Native.FILETIME f) { return ((ulong)f.High << 32) | f.Low; }

        void SampleCpuRam()
        {
            Native.FILETIME idle, kern, user;
            if (Native.GetSystemTimes(out idle, out kern, out user))
            {
                ulong ci = Ft(idle), ck = Ft(kern), cu = Ft(user);
                if (lastKern > 0 && ck >= lastKern && cu >= lastUser && ci >= lastIdle)
                {
                    ulong total = (ck - lastKern) + (cu - lastUser);   // kernel time includes idle time
                    ulong idleD = ci - lastIdle;
                    if (total > 0 && idleD <= total) Cpu = (float)((total - idleD) * 100.0 / total);
                }
                lastIdle = ci; lastKern = ck; lastUser = cu;
            }
            Native.MEMORYSTATUSEX ms = new Native.MEMORYSTATUSEX();
            ms.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
            if (Native.GlobalMemoryStatusEx(ref ms)) Ram = ms.dwMemoryLoad;
        }

        void SampleBattery()
        {
            Native.SYSTEM_POWER_STATUS ps;
            if (!Native.GetSystemPowerStatus(out ps)) { Battery = -1; Charging = false; BatterySaver = false; return; }
            BatterySaver = ps.SystemStatusFlag == 1;
            if ((ps.BatteryFlag & 128) != 0 || ps.BatteryFlag == 255 || ps.BatteryLifePercent > 100) { Battery = -1; Charging = false; return; }
            Battery = ps.BatteryLifePercent;
            Charging = ps.ACLineStatus == 1;
        }

        /// <summary>True when the foreground window covers the whole monitor (game, video, slideshow).</summary>
        public static bool ForegroundIsFullscreen(IntPtr ownWindow, Screen onScreen)
        {
            try
            {
                IntPtr fg = Native.GetForegroundWindow();
                if (fg == IntPtr.Zero || fg == ownWindow || fg == Native.GetShellWindow() || fg == Native.GetDesktopWindow()) return false;
                StringBuilder cls = new StringBuilder(64);
                Native.GetClassName(fg, cls, cls.Capacity);
                string c = cls.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd") return false;
                Native.RECT r;
                if (!Native.GetWindowRect(fg, out r)) return false;
                Screen s = Screen.FromHandle(fg);
                if (onScreen != null && s.DeviceName != onScreen.DeviceName) return false;
                bool covers = r.Left <= s.Bounds.Left && r.Top <= s.Bounds.Top && r.Right >= s.Bounds.Right && r.Bottom >= s.Bounds.Bottom;
                if (!covers) return false;
                // A normal maximized window also "covers" the screen (its invisible borders overhang the edges),
                // but it keeps its title bar. True full-screen windows (games, F11, video, slideshows) drop it.
                int style = Native.GetWindowLong(fg, Native.GWL_STYLE);
                return (style & Native.WS_CAPTION) != Native.WS_CAPTION;
            }
            catch { return false; }
        }
    }

    /// <summary>Reads the default speaker's peak output level through the Windows Core Audio meter.
    /// Read-only: it never records, captures or changes audio. Must be used from one thread (the UI thread).</summary>
    static class AudioMeter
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
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float pfPeak);
        }

        static IAudioMeterInformation meter;
        static DateTime retryAfter = DateTime.MinValue;

        /// <summary>0..1 peak level, or -1 if unavailable. Re-acquires the device if the default speaker changes.</summary>
        public static float GetPeak()
        {
            if (meter == null && DateTime.UtcNow < retryAfter) return -1f;
            try
            {
                if (meter == null)
                {
                    IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                    IMMDevice dev;
                    if (en.GetDefaultAudioEndpoint(0 /*eRender*/, 1 /*eMultimedia*/, out dev) != 0 || dev == null) { Fail(); return -1f; }
                    object obj;
                    if (dev.Activate(typeof(IAudioMeterInformation).GUID, 23 /*CLSCTX_ALL*/, IntPtr.Zero, out obj) != 0 || obj == null) { Fail(); return -1f; }
                    meter = (IAudioMeterInformation)obj;
                }
                float peak;
                if (meter.GetPeakValue(out peak) != 0) { Fail(); return -1f; }
                return peak;
            }
            catch { Fail(); return -1f; }
        }

        /// <summary>Drop the cached device (e.g. after headphones are plugged in) so the next read re-acquires it.</summary>
        public static void Reset() { meter = null; retryAfter = DateTime.MinValue; }

        static void Fail() { meter = null; retryAfter = DateTime.UtcNow.AddSeconds(5); }
    }
}
