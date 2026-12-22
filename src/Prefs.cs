// WinIsland - user preferences, stored as a tiny INI file in %AppData%\WinIsland.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace WinIsland
{
    sealed class AppPrefs
    {
        public string ThemeId = "auto";
        public bool ShowTitle = true;
        public bool LiveAlerts = true;
        public bool PrivacyIndicator = true;
        public bool HideInFullscreen = true;
        public bool PowerSaver = true;           // fewer animation frames on battery
        public bool MeetingReminders = true;     // Outlook meetings: countdown, alerts, Join button
        public bool ClipboardAlerts = false;     // "Copied" alerts (off by default)
        public bool AutoCollapse = true;         // the expanded card closes itself after a few seconds
        public string HotkeyMods = "ctrl+alt";   // see Hotkeys.Keys
        public bool FirstRunDone = false;        // the welcome hint was shown
        public int OpacityPct = 100;
        public string Position = "top-center";   // top-center | top-left | top-right | bottom-center | custom
        public string Monitor = "";              // Screen.DeviceName, "" = primary
        public float CustomX = 0.5f, CustomY = 0.02f; // fraction of the monitor's work area (custom position)

        public static readonly string[] PositionKeys = { "top-center", "top-left", "top-right", "bottom-center", "custom" };

        private System.Windows.Forms.Timer saveTimer;

        /// <summary>Tests point this at a temporary folder so they never touch the real settings.</summary>
        internal static string FolderOverride = null;

        public static string Folder
        {
            get { if (!string.IsNullOrEmpty(FolderOverride)) return FolderOverride; return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name); }
        }

        static string PrefPath { get { return Path.Combine(Folder, "settings.ini"); } }

        public void ResetToDefaults()
        {
            AppPrefs d = new AppPrefs();
            ThemeId = d.ThemeId; ShowTitle = d.ShowTitle; LiveAlerts = d.LiveAlerts; PrivacyIndicator = d.PrivacyIndicator;
            HideInFullscreen = d.HideInFullscreen; PowerSaver = d.PowerSaver;
            MeetingReminders = d.MeetingReminders; ClipboardAlerts = d.ClipboardAlerts; AutoCollapse = d.AutoCollapse; HotkeyMods = d.HotkeyMods; OpacityPct = d.OpacityPct; Position = d.Position; Monitor = d.Monitor;
            CustomX = d.CustomX; CustomY = d.CustomY;
            Save();
            Policy.Apply(this);
        }

        public static AppPrefs Load()
        {
            AppPrefs p = new AppPrefs();
            try
            {
                if (!File.Exists(PrefPath)) return p;
                Dictionary<string, string> kv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string line in File.ReadAllLines(PrefPath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    kv[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
                string v;
                if (kv.TryGetValue("theme", out v)) p.ThemeId = ThemeCatalog.FindById(v).Id;
                if (kv.TryGetValue("showTitle", out v)) p.ShowTitle = v != "0";
                if (kv.TryGetValue("liveAlerts", out v)) p.LiveAlerts = v != "0";
                if (kv.TryGetValue("privacyIndicator", out v)) p.PrivacyIndicator = v != "0";
                if (kv.TryGetValue("hideInFullscreen", out v)) p.HideInFullscreen = v != "0";
                if (kv.TryGetValue("powerSaver", out v)) p.PowerSaver = v != "0";
                if (kv.TryGetValue("meetingReminders", out v)) p.MeetingReminders = v != "0";
                if (kv.TryGetValue("clipboardAlerts", out v)) p.ClipboardAlerts = v == "1";
                if (kv.TryGetValue("autoCollapse", out v)) p.AutoCollapse = v != "0";
                if (kv.TryGetValue("hotkeys", out v)) p.HotkeyMods = Hotkeys.Normalize(v);
                if (kv.TryGetValue("firstRunDone", out v)) p.FirstRunDone = v == "1";
                if (kv.TryGetValue("opacity", out v)) { int op; if (int.TryParse(v, out op)) p.OpacityPct = Math.Max(40, Math.Min(100, op)); }
                if (kv.TryGetValue("position", out v) && Array.IndexOf(PositionKeys, v) >= 0) p.Position = v;
                if (kv.TryGetValue("monitor", out v)) p.Monitor = v;
                if (kv.TryGetValue("customX", out v)) p.CustomX = Clamp01(ParseF(v, 0.5f));
                if (kv.TryGetValue("customY", out v)) p.CustomY = Clamp01(ParseF(v, 0.02f));
            }
            catch (Exception ex) { Log.Error("Loading settings", ex); }
            return p;
        }

        static float ParseF(string s, float def)
        {
            float f;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : def;
        }

        static float Clamp01(float f) { return f < 0f ? 0f : f > 1f ? 1f : f; }

        /// <summary>Saves after a short delay so dragging a slider doesn't write the file 50 times.</summary>
        public void SaveSoon()
        {
            if (saveTimer == null)
            {
                saveTimer = new System.Windows.Forms.Timer();
                saveTimer.Interval = 600;
                saveTimer.Tick += delegate { saveTimer.Stop(); Save(); };
            }
            saveTimer.Stop();
            saveTimer.Start();
        }

        public void Save()
        {
            if (saveTimer != null) saveTimer.Stop();
            try
            {
                Directory.CreateDirectory(Folder);
                CultureInfo ic = CultureInfo.InvariantCulture;
                string tmp = PrefPath + ".tmp";
                File.WriteAllLines(tmp, new string[] {
                    "theme=" + ThemeId,
                    "showTitle=" + (ShowTitle ? "1" : "0"),
                    "liveAlerts=" + (LiveAlerts ? "1" : "0"),
                    "privacyIndicator=" + (PrivacyIndicator ? "1" : "0"),
                    "hideInFullscreen=" + (HideInFullscreen ? "1" : "0"),
                    "powerSaver=" + (PowerSaver ? "1" : "0"),
                    "meetingReminders=" + (MeetingReminders ? "1" : "0"),
                    "clipboardAlerts=" + (ClipboardAlerts ? "1" : "0"),
                    "autoCollapse=" + (AutoCollapse ? "1" : "0"),
                    "hotkeys=" + HotkeyMods,
                    "firstRunDone=" + (FirstRunDone ? "1" : "0"),
                    "opacity=" + OpacityPct.ToString(ic),
                    "position=" + Position,
                    "monitor=" + Monitor,
                    "customX=" + CustomX.ToString("0.0000", ic),
                    "customY=" + CustomY.ToString("0.0000", ic)
                });
                if (File.Exists(PrefPath)) File.Delete(PrefPath);
                File.Move(tmp, PrefPath);
            }
            catch (Exception ex) { Log.Error("Saving settings", ex); }
        }
    }

    /// <summary>Local-only error log (%AppData%\WinIsland\error.log). Nothing is ever sent anywhere.</summary>
    static class Log
    {
        static readonly object gate = new object();
        static readonly Dictionary<string, DateTime> lastWrite = new Dictionary<string, DateTime>();

        /// <summary>Writes at most one entry per context every 10 minutes, so a recurring problem never causes constant disk writes.</summary>
        public static void Error(string context, Exception ex)
        {
            try
            {
                lock (gate)
                {
                    DateTime last;
                    if (lastWrite.TryGetValue(context, out last) && (DateTime.UtcNow - last).TotalMinutes < 10) return;
                    lastWrite[context] = DateTime.UtcNow;
                    Directory.CreateDirectory(AppPrefs.Folder);
                    string path = Path.Combine(AppPrefs.Folder, "error.log");
                    FileInfo fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > 256 * 1024) fi.Delete();   // keep it small
                    File.AppendAllText(path, string.Format(CultureInfo.InvariantCulture, "[{0:yyyy-MM-dd HH:mm:ss}] v{1} {2}: {3}{4}",
                        DateTime.Now, AppInfo.Version, context, ex, Environment.NewLine));
                }
            }
            catch { }
        }
    }
}
