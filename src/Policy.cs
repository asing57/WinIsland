// WinIsland - settings an IT department can enforce through the registry (Group Policy / Intune).
using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace WinIsland
{
    /// <summary>
    /// Reads HKLM\SOFTWARE\Policies\WinIsland, then HKCU\SOFTWARE\Policies\WinIsland (machine wins).
    /// DWORD values (0/1): LiveAlerts, PrivacyIndicator, MeetingReminders, ClipboardAlerts, HideInFullscreen,
    /// PowerSaver, ShowTitle, AutoCollapse. Strings: Theme (theme id), Hotkeys (e.g. "ctrl+alt+shift" or "off").
    /// A policy value overrides the user's choice and the matching control in Settings is locked.
    /// </summary>
    static class Policy
    {
        public const string KeyPath = @"SOFTWARE\Policies\WinIsland";
        static readonly Dictionary<string, bool> locked = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        public static bool IsLocked(string name) { return locked.ContainsKey(name); }
        public static bool Any { get { return locked.Count > 0; } }

        /// <summary>Applies policies from the registry to prefs. Safe to call repeatedly.</summary>
        public static void Apply(AppPrefs prefs)
        {
            Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            Read(Registry.CurrentUser, values);
            Read(Registry.LocalMachine, values);   // machine policy overrides user policy
            ApplyValues(prefs, values);
        }

        static void Read(RegistryKey root, Dictionary<string, object> into)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(KeyPath, false))
                {
                    if (k == null) return;
                    foreach (string name in k.GetValueNames()) into[name] = k.GetValue(name);
                }
            }
            catch (Exception ex) { Log.Error("Reading policy", ex); }
        }

        /// <summary>Applies already-read values (also used by the tests).</summary>
        public static void ApplyValues(AppPrefs p, IDictionary<string, object> v)
        {
            locked.Clear();
            bool b;
            if (Flag(v, "LiveAlerts", out b)) { p.LiveAlerts = b; locked["LiveAlerts"] = true; }
            if (Flag(v, "PrivacyIndicator", out b)) { p.PrivacyIndicator = b; locked["PrivacyIndicator"] = true; }
            if (Flag(v, "MeetingReminders", out b)) { p.MeetingReminders = b; locked["MeetingReminders"] = true; }
            if (Flag(v, "ClipboardAlerts", out b)) { p.ClipboardAlerts = b; locked["ClipboardAlerts"] = true; }
            if (Flag(v, "HideInFullscreen", out b)) { p.HideInFullscreen = b; locked["HideInFullscreen"] = true; }
            if (Flag(v, "PowerSaver", out b)) { p.PowerSaver = b; locked["PowerSaver"] = true; }
            if (Flag(v, "ShowTitle", out b)) { p.ShowTitle = b; locked["ShowTitle"] = true; }
            if (Flag(v, "AutoCollapse", out b)) { p.AutoCollapse = b; locked["AutoCollapse"] = true; }
            object o;
            if (v.TryGetValue("Theme", out o) && o is string && ((string)o).Length > 0)
            {
                IslandTheme t = ThemeCatalog.FindById((string)o);
                if (t.Id.Equals((string)o, StringComparison.OrdinalIgnoreCase)) { p.ThemeId = t.Id; locked["Theme"] = true; }
            }
            if (v.TryGetValue("Hotkeys", out o) && o is string && ((string)o).Length > 0)
            {
                p.HotkeyMods = Hotkeys.Normalize((string)o); locked["Hotkeys"] = true;
            }
        }

        static bool Flag(IDictionary<string, object> v, string name, out bool value)
        {
            value = false;
            object o;
            if (!v.TryGetValue(name, out o) || o == null) return false;
            if (o is int) { value = (int)o != 0; return true; }
            if (o is long) { value = (long)o != 0; return true; }
            string s = o as string;
            if (s == "0" || s == "1") { value = s == "1"; return true; }
            return false;
        }
    }
}
