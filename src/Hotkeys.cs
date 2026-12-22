// WinIsland - configurable global shortcuts.
using System;

namespace WinIsland
{
    static class Hotkeys
    {
        /// <summary>Modifier sets offered in Settings. Ctrl+Alt types characters (AltGr) on many European layouts,
        /// so Ctrl+Alt+Shift is offered as a safe alternative.</summary>
        public static readonly string[] Keys = { "ctrl+alt", "ctrl+alt+shift", "ctrl+shift", "alt+shift", "off" };
        public static readonly string[] Labels = { "Ctrl+Alt", "Ctrl+Alt+Shift", "Ctrl+Shift", "Alt+Shift", "Off" };

        public const char Visible = 'I', Title = 'T', Expand = 'E', Focus = 'F', Mic = 'M';
        public static readonly char[] Letters = { Visible, Title, Expand, Focus, Mic };

        public static string Normalize(string key)
        {
            string k = (key ?? "").Trim().ToLowerInvariant().Replace(" ", "");
            return Array.IndexOf(Keys, k) >= 0 ? k : "ctrl+alt";
        }

        /// <summary>RegisterHotKey modifier flags (MOD_ALT=1, MOD_CONTROL=2, MOD_SHIFT=4), or 0 when shortcuts are off.</summary>
        public static uint Modifiers(string key)
        {
            string k = Normalize(key);
            if (k == "off") return 0;
            uint m = 0;
            foreach (string part in k.Split('+'))
            {
                if (part == "ctrl") m |= Native.MOD_CONTROL;
                else if (part == "alt") m |= Native.MOD_ALT;
                else if (part == "shift") m |= Native.MOD_SHIFT;
            }
            return m;
        }

        public static string Label(string key) { return Labels[Array.IndexOf(Keys, Normalize(key))]; }

        /// <summary>"Ctrl+Alt+E", or "" when shortcuts are off.</summary>
        public static string Combo(string key, char letter)
        {
            string k = Normalize(key);
            return k == "off" ? "" : Label(k) + "+" + letter;
        }
    }
}
