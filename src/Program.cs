// WinIsland - entry point, single-instance guard, crash logging, and the optional Startup shortcut.
using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace WinIsland
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\WinIsland.SingleInstance.3f6c2a91", out createdNew))
            {
                if (!createdNew) return;   // already running

                Native.EnableDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log.Error("UI thread", e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    Log.Error("Unhandled", e.ExceptionObject as Exception ?? new Exception(Convert.ToString(e.ExceptionObject)));
                };

                Application.Run(new IslandForm());
                GC.KeepAlive(mutex);
            }
        }
    }

    /// <summary>Optional "Start with Windows": a normal shortcut in the user's Startup folder.
    /// No registry entries; unticking the box (or deleting the shortcut) removes it.</summary>
    static class StartupShortcut
    {
        static string LinkPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), AppInfo.Name + ".lnk"); }
        }

        public static bool IsEnabled { get { try { return File.Exists(LinkPath); } catch { return false; } } }

        public static bool Set(bool enable, out string error)
        {
            error = "";
            try
            {
                if (!enable) { if (File.Exists(LinkPath)) File.Delete(LinkPath); return true; }
                Create();
                return true;
            }
            catch (Exception ex) { error = ex.Message; Log.Error("Startup shortcut", ex); return false; }
        }

        /// <summary>If enabled, re-points the shortcut at this exe (in case the folder was moved).</summary>
        public static void RefreshIfEnabled()
        {
            try { if (IsEnabled) Create(); } catch (Exception ex) { Log.Error("Startup shortcut refresh", ex); }
        }

        static void Create()
        {
            string exe = Application.ExecutablePath;
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) throw new InvalidOperationException("Windows Script Host is not available.");
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { LinkPath });
                Type lt = link.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { exe });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Path.GetDirectoryName(exe) });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { AppInfo.Name });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);
            }
            finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
        }
    }
}
