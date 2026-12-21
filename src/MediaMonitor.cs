// WinIsland - background monitor for "now playing" and camera/microphone use.
// Runs on its own thread so the island never stutters while Windows answers.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace WinIsland
{
    sealed class BackgroundMonitor : IDisposable
    {
        Thread thread;
        volatile bool stopping;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly object cmdGate = new object();
        int pendingCmd = -1;

        volatile MediaSnapshot media = MediaSnapshot.Empty;
        volatile PrivacySnapshot privacy = PrivacySnapshot.None;
        volatile bool systemMedia;
        volatile bool privacyEnabled = true;

        public MediaSnapshot Media { get { return media; } }
        public PrivacySnapshot Privacy { get { return privacy; } }
        /// <summary>True when the Windows media-session integration is working (full build on Windows 10 1809+).</summary>
        public bool SystemMediaAvailable { get { return systemMedia; } }
        public bool PrivacyEnabled { set { privacyEnabled = value; } }

        public void Start()
        {
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "WinIsland.Monitor";
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        /// <summary>Asks the active media app to skip back (0), play/pause (1) or skip forward (2).
        /// Returns false if the system media session is unavailable, in which case the caller sends media keys.</summary>
        public bool SendCommand(int cmd)
        {
            if (!systemMedia) return false;
            lock (cmdGate) pendingCmd = cmd;
            wake.Set();
            return true;
        }

        public void PollNow() { wake.Set(); }

        void Loop()
        {
            MediaSessionBridge bridge = null;
            try { bridge = MediaSessionBridge.TryCreate(); }
            catch (Exception ex) { Log.Error("Media session unavailable, using window titles", ex); }
            systemMedia = bridge != null;

            while (!stopping)
            {
                try
                {
                    int cmd;
                    lock (cmdGate) { cmd = pendingCmd; pendingCmd = -1; }
                    if (cmd >= 0 && bridge != null)
                    {
                        bool ok = false;
                        try { ok = bridge.Command(cmd); } catch (Exception ex) { Log.Error("Media command", ex); }
                        if (!ok) SendMediaKey(cmd);   // e.g. the app ignores session commands
                        Thread.Sleep(250);   // give the app a moment to update its state
                    }
                    MediaSnapshot next = null;
                    if (bridge != null)
                    {
                        try { next = bridge.Poll(); }
                        catch (Exception ex) { Log.Error("Media poll", ex); }
                    }
                    if (next == null || !next.HasMedia) next = WindowTitleMedia.Find();
                    media = next;

                    privacy = privacyEnabled ? PrivacyMonitor.Read() : PrivacySnapshot.None;
                }
                catch (Exception ex) { Log.Error("Monitor loop", ex); }
                wake.WaitOne(1000);
            }
        }

        /// <summary>Presses a standard Windows media key (previous / play-pause / next).</summary>
        public static void SendMediaKey(int cmd)
        {
            byte vk = cmd == 0 ? (byte)0xB1 : cmd == 1 ? (byte)0xB3 : (byte)0xB0;
            Native.keybd_event(vk, 0, 0x0001, UIntPtr.Zero);
            Native.keybd_event(vk, 0, 0x0003, UIntPtr.Zero);
        }

        public void Dispose()
        {
            stopping = true;
            wake.Set();
            if (thread != null && !thread.Join(1500)) { /* background thread; process exit will end it */ }
        }

        /// <summary>Downscales album art to a small square thumbnail (center-cropped).</summary>
        public static Bitmap MakeThumb(Image src, int size)
        {
            Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                float s = Math.Max(size / (float)src.Width, size / (float)src.Height);
                float w = src.Width * s, h = src.Height * s;
                g.DrawImage(src, (size - w) / 2f, (size - h) / 2f, w, h);
            }
            return b;
        }
    }

    /// <summary>Fallback "now playing" detection from visible window titles (used when the Windows media session
    /// is unavailable). Titles are only read, kept in memory and shown on screen.</summary>
    static class WindowTitleMedia
    {
        static readonly string[] Sites = { " - YouTube Music", " - YouTube", " - Twitch", " - Netflix", " - SoundCloud",
            " - Prime Video", " - JioHotstar", " - Hotstar", " - Disney+", " - Spotify", " - VLC media player", " - Apple Music", " - Gaana", " - JioSaavn" };
        static readonly string[] Browsers = { " - Google Chrome", " - Microsoft\u200b Edge", " - Microsoft Edge", " - Brave", " - Mozilla Firefox", " - Opera", " - Vivaldi", " - Arc" };

        public static MediaSnapshot Find()
        {
            string fgTitle = "", fgSrc = "", anyTitle = "", anySrc = "";
            IntPtr fg = Native.GetForegroundWindow();
            Native.EnumWindows(delegate(IntPtr hWnd, IntPtr lp)
            {
                if (!Native.IsWindowVisible(hWnd)) return true;
                int len = Native.GetWindowTextLength(hWnd);
                if (len < 4 || len > 512) return true;
                StringBuilder sb = new StringBuilder(len + 1);
                Native.GetWindowText(hWnd, sb, sb.Capacity);
                string t = sb.ToString().Trim();
                string src, cleaned;
                if (!Match(t, out cleaned, out src)) return true;
                if (hWnd == fg) { fgTitle = cleaned; fgSrc = src; return false; }
                if (anyTitle.Length == 0) { anyTitle = cleaned; anySrc = src; }
                return true;
            }, IntPtr.Zero);

            MediaSnapshot m = new MediaSnapshot();
            m.Title = fgTitle.Length > 0 ? fgTitle : anyTitle;
            m.Source = fgTitle.Length > 0 ? fgSrc : anySrc;
            return m;
        }

        public static bool Match(string t, out string cleaned, out string src)
        {
            cleaned = ""; src = "";
            string c = t;
            foreach (string b in Browsers)
                if (c.EndsWith(b, StringComparison.OrdinalIgnoreCase)) { c = c.Substring(0, c.Length - b.Length).TrimEnd(); break; }
            foreach (string s in Sites)
            {
                if (!c.EndsWith(s, StringComparison.OrdinalIgnoreCase)) continue;
                c = c.Substring(0, c.Length - s.Length).Trim();
                if (c.StartsWith("("))
                {   // "(3) Song name" notification counters
                    int cl = c.IndexOf(") ");
                    if (cl > 0 && cl <= 5) c = c.Substring(cl + 2).Trim();
                }
                if (c.Length < 2) return false;
                cleaned = c; src = s.Substring(3).Trim();
                if (src == "VLC media player") src = "VLC";
                return true;
            }
            // Spotify desktop shows "Artist - Song" with the bare window title "Spotify" when paused.
            return false;
        }
    }

    /// <summary>Detects which app is using the camera or microphone, from the same per-user records Windows uses for
    /// its own privacy indicator (Settings > Privacy). Read-only: this never writes to the registry.</summary>
    static class PrivacyMonitor
    {
        const string Root = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";

        public static PrivacySnapshot Read()
        {
            PrivacySnapshot p = new PrivacySnapshot();
            string app;
            p.Camera = InUse("webcam", out app); p.CameraApp = app;
            p.Microphone = InUse("microphone", out app); p.MicrophoneApp = app;
            return p;
        }

        static bool InUse(string capability, out string app)
        {
            app = "";
            try
            {
                using (RegistryKey root = Registry.CurrentUser.OpenSubKey(Root + capability, false))
                {
                    if (root == null) return false;
                    if (Scan(root, false, ref app)) return true;
                    using (RegistryKey np = root.OpenSubKey("NonPackaged", false))
                        if (np != null && Scan(np, true, ref app)) return true;
                }
            }
            catch { }
            return false;
        }

        static bool Scan(RegistryKey key, bool nonPackaged, ref string app)
        {
            foreach (string name in key.GetSubKeyNames())
            {
                if (name.Equals("NonPackaged", StringComparison.OrdinalIgnoreCase)) continue;
                using (RegistryKey sk = key.OpenSubKey(name, false))
                {
                    if (sk == null) continue;
                    long start = ToLong(sk.GetValue("LastUsedTimeStart")), stop = ToLong(sk.GetValue("LastUsedTimeStop"));
                    if (start > 0 && stop == 0) { app = PrettyApp(name, nonPackaged); return true; }
                }
            }
            return false;
        }

        static long ToLong(object o)
        {
            if (o is long) return (long)o;
            if (o is int) return (int)o;
            if (o is ulong) return unchecked((long)(ulong)o);
            return 0;
        }

        /// <summary>"C:#Program Files#Zoom#bin#Zoom.exe" -> "Zoom"; "Microsoft.WindowsCamera_8wekyb3d8bbwe" -> "Camera".</summary>
        public static string PrettyApp(string key, bool nonPackaged)
        {
            string n = key;
            if (nonPackaged)
            {
                int i = n.LastIndexOf('#');
                if (i >= 0) n = n.Substring(i + 1);
                if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
            }
            else
            {
                int u = n.IndexOf('_');
                if (u > 0) n = n.Substring(0, u);
                int d = n.LastIndexOf('.');
                if (d >= 0 && d < n.Length - 1) n = n.Substring(d + 1);
            }
            return FriendlyName(n);
        }

        public static string FriendlyName(string n)
        {
            string l = n.ToLowerInvariant();
            if (l.Contains("teams")) return "Teams";
            if (l.Contains("zoom")) return "Zoom";
            if (l == "chrome") return "Chrome";
            if (l == "msedge" || l.Contains("edge")) return "Edge";
            if (l.Contains("firefox")) return "Firefox";
            if (l.Contains("brave")) return "Brave";
            if (l.Contains("windowscamera")) return "Camera";
            if (l.Contains("discord")) return "Discord";
            if (l.Contains("slack")) return "Slack";
            if (l.Contains("skype")) return "Skype";
            if (l.Contains("webex")) return "Webex";
            if (l.StartsWith("obs")) return "OBS";
            if (l.Contains("whatsapp")) return "WhatsApp";
            if (l.Contains("spotify")) return "Spotify";
            if (l.Contains("vlc")) return "VLC";
            if (l.Contains("zunemusic") || l.Contains("zunevideo") || l.Contains("mediaplayer")) return "Media Player";
            if (n.Length == 0) return "An app";
            return char.ToUpperInvariant(n[0]) + n.Substring(1);
        }
    }
}
