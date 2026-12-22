// WinIsland - Win32 interop. Every call here is a standard, documented Windows API.
// Nothing here writes to the registry, injects into other processes, or hooks input.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace WinIsland
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int CX, CY; public SIZE(int cx, int cy) { CX = cx; CY = cy; } }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize; public int biWidth, biHeight; public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage; public int biXPelsPerMeter, biYPelsPerMeter; public uint biClrUsed, biClrImportant;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX { public uint dwLength, dwMemoryLoad; public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual; }
        [StructLayout(LayoutKind.Sequential)] public struct FILETIME { public uint Low, High; }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        // Window styles / messages
        public const int WS_EX_LAYERED = 0x00080000, WS_EX_TOOLWINDOW = 0x00000080, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x00000008;
        public const int WM_HOTKEY = 0x0312, WM_NCHITTEST = 0x0084, WM_DISPLAYCHANGE = 0x007E, WM_DPICHANGED = 0x02E0;
        public const int HTTRANSPARENT = -1;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010;
        public const uint MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, MOD_SHIFT = 0x0004, MOD_NOREPEAT = 0x4000;
        public const int WM_CLIPBOARDUPDATE = 0x031D;
        public const int ULW_ALPHA = 0x02;
        public const byte AC_SRC_OVER = 0x00, AC_SRC_ALPHA = 0x01;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool GdiFlush();
        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER pbmi, uint usage, out IntPtr ppvBits, IntPtr hSection, uint offset);

        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool AddClipboardFormatListener(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RemoveClipboardFormatListener(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterClipboardFormat(string name);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool LockWorkStation();
        public const int GWL_STYLE = -16, WS_CAPTION = 0x00C00000;
        [DllImport("user32.dll")] public static extern IntPtr GetDesktopWindow();

        [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX ms);
        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS { public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public int BatteryLifeTime, BatteryFullLifeTime; }
        [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);

        // Registry change notification (read-only watching; used to react instantly to camera/mic use)
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] public static extern int RegOpenKeyEx(IntPtr hKey, string subKey, int options, int samDesired, out IntPtr result);
        [DllImport("advapi32.dll")] public static extern int RegNotifyChangeKeyValue(IntPtr hKey, bool watchSubtree, int notifyFilter, IntPtr hEvent, bool asynchronous);
        [DllImport("advapi32.dll")] public static extern int RegCloseKey(IntPtr hKey);
        public static readonly IntPtr HKEY_CURRENT_USER = new IntPtr(unchecked((int)0x80000001));
        public const int KEY_NOTIFY = 0x0010, KEY_READ = 0x20019, REG_NOTIFY_CHANGE_NAME = 0x1, REG_NOTIFY_CHANGE_LAST_SET = 0x4;
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

        // DPI
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int value);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr hmon, int type, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT pt, uint flags);

        static readonly IntPtr DPI_CONTEXT_SYSTEM_AWARE = new IntPtr(-2);
        static readonly IntPtr DPI_CONTEXT_PER_MONITOR_V2 = new IntPtr(-4);
        static bool perMonitor;

        /// <summary>Per-monitor DPI awareness (Windows 10 1703+), falling back gracefully on older systems.</summary>
        public static void EnableDpiAwareness()
        {
            try { if (SetProcessDpiAwarenessContext(DPI_CONTEXT_PER_MONITOR_V2)) { perMonitor = true; return; } } catch { }
            try { if (SetProcessDpiAwareness(2) == 0) { perMonitor = true; return; } } catch { }
            try { SetProcessDPIAware(); } catch { }
        }

        /// <summary>Makes windows created on this thread system-DPI-aware (Windows scales them per monitor).
        /// Used for the WinForms Settings dialog. Returns the previous context, or IntPtr.Zero.</summary>
        public static IntPtr EnterSystemAwareThread()
        {
            try { return SetThreadDpiAwarenessContext(DPI_CONTEXT_SYSTEM_AWARE); } catch { return IntPtr.Zero; }
        }

        public static void RestoreThreadDpi(IntPtr previous)
        {
            if (previous == IntPtr.Zero) return;
            try { SetThreadDpiAwarenessContext(previous); } catch { }
        }

        static float systemScale = -1f;

        public static float SystemScale
        {
            get
            {
                if (systemScale < 0f)
                {
                    systemScale = 1f;
                    try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) systemScale = g.DpiX / 96f; } catch { }
                }
                return systemScale;
            }
        }

        /// <summary>Scale factor (1.0 = 100%) of the monitor containing the point.</summary>
        public static float ScaleAt(Point screenPt)
        {
            if (perMonitor)
            {
                try
                {
                    IntPtr mon = MonitorFromPoint(new POINT(screenPt.X, screenPt.Y), 2 /*MONITOR_DEFAULTTONEAREST*/);
                    uint dx, dy;
                    if (mon != IntPtr.Zero && GetDpiForMonitor(mon, 0 /*MDT_EFFECTIVE_DPI*/, out dx, out dy) == 0 && dx > 0) return dx / 96f;
                }
                catch { }
            }
            return SystemScale;
        }

        /// <summary>Creates an Icon that owns its own handle (no GDI leak), from a bitmap.</summary>
        public static Icon IconFromBitmap(Bitmap bmp)
        {
            IntPtr h = bmp.GetHicon();
            try
            {
                using (Icon tmp = Icon.FromHandle(h)) return (Icon)tmp.Clone();
            }
            finally { DestroyIcon(h); }
        }
    }

    /// <summary>A per-pixel-alpha drawing surface for a layered window: anti-aliased edges and real soft shadows.</summary>
    sealed class LayeredSurface : IDisposable
    {
        IntPtr memDC, hBmp, oldBmp, bits;
        int capW, capH;
        Bitmap bmp;

        void Ensure(int w, int h)
        {
            if (bmp != null && w <= capW && h <= capH) return;
            Free();
            capW = Math.Max(w, 64); capH = Math.Max(h, 32);
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            memDC = Native.CreateCompatibleDC(screen);
            Native.ReleaseDC(IntPtr.Zero, screen);
            Native.BITMAPINFOHEADER bi = new Native.BITMAPINFOHEADER();
            bi.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bi.biWidth = capW; bi.biHeight = -capH; bi.biPlanes = 1; bi.biBitCount = 32;
            hBmp = Native.CreateDIBSection(memDC, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (hBmp == IntPtr.Zero || bits == IntPtr.Zero) throw new InvalidOperationException("CreateDIBSection failed");
            oldBmp = Native.SelectObject(memDC, hBmp);
            bmp = new Bitmap(capW, capH, capW * 4, PixelFormat.Format32bppPArgb, bits);
        }

        /// <param name="clear">false when the drawing overwrites every pixel itself (cached frame copy).</param>
        public void Present(IntPtr hwnd, int x, int y, int w, int h, byte opacity, bool clear, Action<Graphics> draw)
        {
            if (w <= 0 || h <= 0) return;
            Ensure(w, h);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SetClip(new Rectangle(0, 0, w, h));
                if (clear) g.Clear(Color.Transparent);
                draw(g);
            }
            Native.GdiFlush();
            Native.POINT dst = new Native.POINT(x, y), src = new Native.POINT(0, 0);
            Native.SIZE size = new Native.SIZE(w, h);
            Native.BLENDFUNCTION bf = new Native.BLENDFUNCTION();
            bf.BlendOp = Native.AC_SRC_OVER; bf.SourceConstantAlpha = opacity; bf.AlphaFormat = Native.AC_SRC_ALPHA;
            Native.UpdateLayeredWindow(hwnd, IntPtr.Zero, ref dst, ref size, memDC, ref src, 0, ref bf, Native.ULW_ALPHA);
        }

        void Free()
        {
            if (bmp != null) { bmp.Dispose(); bmp = null; }
            if (memDC != IntPtr.Zero)
            {
                if (oldBmp != IntPtr.Zero) Native.SelectObject(memDC, oldBmp);
                Native.DeleteDC(memDC); memDC = IntPtr.Zero;
            }
            if (hBmp != IntPtr.Zero) { Native.DeleteObject(hBmp); hBmp = IntPtr.Zero; }
            oldBmp = IntPtr.Zero; bits = IntPtr.Zero; capW = capH = 0;
        }

        public void Dispose() { Free(); }
    }
}
