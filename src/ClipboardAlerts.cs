// WinIsland - optional "Copied" alerts. Off by default. The clipboard is never opened or read:
// only the kind of data is checked, so copied text, passwords and images never leave the clipboard.
using System;

namespace WinIsland
{
    static class ClipboardAlerts
    {
        const uint CF_BITMAP = 2, CF_DIB = 8, CF_UNICODETEXT = 13, CF_HDROP = 15, CF_DIBV5 = 17;
        static uint fmtExclude, fmtIgnore, fmtHistory;

        /// <summary>Describes the current clipboard content as (title, subtitle), or null to stay quiet.</summary>
        public static string[] Describe()
        {
            if (fmtExclude == 0)
            {
                fmtExclude = Native.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
                fmtIgnore = Native.RegisterClipboardFormat("Clipboard Viewer Ignore");
                fmtHistory = Native.RegisterClipboardFormat("CanIncludeInClipboardHistory");
            }
            bool sensitive = Has(fmtExclude) || Has(fmtIgnore) || Has(fmtHistory);
            return Classify(Has(CF_HDROP), Has(CF_UNICODETEXT), Has(CF_DIB) || Has(CF_DIBV5) || Has(CF_BITMAP), sensitive);
        }

        static bool Has(uint fmt) { return fmt != 0 && Native.IsClipboardFormatAvailable(fmt); }

        /// <summary>Pure classification (unit-tested). Password managers mark their copies as sensitive: no alert.</summary>
        public static string[] Classify(bool files, bool text, bool image, bool sensitive)
        {
            if (sensitive) return null;
            if (files) return new string[] { "Files copied", "Ready to paste" };
            if (text) return new string[] { "Copied", "Text is on the clipboard" };
            if (image) return new string[] { "Image copied", "Screenshot or picture ready to paste" };
            return null;
        }
    }
}
