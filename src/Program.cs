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
        static int Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\WinIsland.SingleInstance.3f6c2a91", out createdNew))
            {
                if (args.Length > 0 && args[0].Equals("--selftest", StringComparison.OrdinalIgnoreCase))
                {
                    Native.EnableDpiAwareness();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    return SelfTest.Run(args.Length > 1 ? args[1] : null, !createdNew);
                }
                if (args.Length > 0 && args[0].Equals("--register", StringComparison.OrdinalIgnoreCase)) return Installer.Register() ? 0 : 1;
                if (args.Length > 0 && args[0].Equals("--unregister", StringComparison.OrdinalIgnoreCase)) return Installer.Unregister() ? 0 : 1;
                if (!createdNew) return 0;   // already running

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
            return 0;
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

        static void Create() { CreateShortcut(LinkPath, Application.ExecutablePath, ""); }

        /// <summary>Writes a .lnk file through the Windows Script Host shell object.</summary>
        public static void CreateShortcut(string linkPath, string exe, string arguments)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) throw new InvalidOperationException("Windows Script Host is not available.");
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { linkPath });
                Type lt = link.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { exe });
                if (arguments.Length > 0) lt.InvokeMember("Arguments", BindingFlags.SetProperty, null, link, new object[] { arguments });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Path.GetDirectoryName(exe) });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { AppInfo.Name });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);
            }
            finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
        }
    }

    /// <summary>Used by install.bat / uninstall.bat: Start menu shortcut and the "Apps and features" entry, current user only.</summary>
    static class Installer
    {
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinIsland";

        static string MenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppInfo.Name + ".lnk"); } }

        public static bool Register()
        {
            try
            {
                string exe = Application.ExecutablePath, dir = Path.GetDirectoryName(exe);
                StartupShortcut.CreateShortcut(MenuLink, exe, "");
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(UninstallKey))
                {
                    string un = Path.Combine(dir, "uninstall.bat");
                    k.SetValue("DisplayName", AppInfo.Name);
                    k.SetValue("DisplayVersion", AppInfo.Version);
                    k.SetValue("Publisher", "WinIsland contributors");
                    k.SetValue("DisplayIcon", exe);
                    k.SetValue("InstallLocation", dir);
                    k.SetValue("UninstallString", "\"" + un + "\"");
                    k.SetValue("QuietUninstallString", "\"" + un + "\" /quiet");
                    k.SetValue("NoModify", 1, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(exe).Length / 1024), Microsoft.Win32.RegistryValueKind.DWord);
                }
                return true;
            }
            catch (Exception ex) { Log.Error("Register", ex); return false; }
        }

        public static bool Unregister()
        {
            bool ok = true;
            try { if (File.Exists(MenuLink)) File.Delete(MenuLink); } catch (Exception ex) { ok = false; Log.Error("Unregister menu", ex); }
            string err;
            if (StartupShortcut.IsEnabled && !StartupShortcut.Set(false, out err)) ok = false;
            try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch (Exception ex) { ok = false; Log.Error("Unregister key", ex); }
            return ok;
        }
    }
}
