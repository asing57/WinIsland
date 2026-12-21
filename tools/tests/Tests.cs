// Logic tests that run anywhere (Mono or .NET Framework): no window, no Windows APIs.
// Build (Mono): mcs -langversion:5 -r:System.Drawing.dll -r:System.Windows.Forms.dll -out:tests.exe tools/tests/Tests.cs src/*.cs -main:WinIsland.Tests
using System;
using System.IO;

namespace WinIsland
{
    static class Tests
    {
        static int failed, passed;

        static void Eq(object expected, object actual, string what)
        {
            if (Equals(expected, actual)) { passed++; return; }
            failed++;
            Console.WriteLine("FAIL " + what + ": expected [" + expected + "] got [" + actual + "]");
        }

        static int Main()
        {
            // camera / microphone app names
            Eq("Zoom", PrivacyMonitor.PrettyApp("C:#Users#me#AppData#Roaming#Zoom#bin#Zoom.exe", true), "nonpackaged zoom");
            Eq("Teams", PrivacyMonitor.PrettyApp("MSTeams_8wekyb3d8bbwe", false), "packaged teams");
            Eq("Camera", PrivacyMonitor.PrettyApp("Microsoft.WindowsCamera_8wekyb3d8bbwe", false), "packaged camera");
            Eq("Chrome", PrivacyMonitor.PrettyApp("C:#Program Files#Google#Chrome#Application#chrome.exe", true), "chrome");
            Eq("Edge", PrivacyMonitor.PrettyApp("C:#Program Files (x86)#Microsoft#Edge#Application#msedge.exe", true), "edge");
            Eq("Myapp", PrivacyMonitor.PrettyApp("C:#tools#myapp.exe", true), "unknown app capitalised");

            // window-title fallback parsing
            string c, s;
            Eq(true, WindowTitleMedia.Match("(3) Lofi Girl - beats to relax - YouTube - Google Chrome", out c, out s), "yt match");
            Eq("Lofi Girl - beats to relax", c, "yt title"); Eq("YouTube", s, "yt source");
            Eq(true, WindowTitleMedia.Match("Song - YouTube Music - Microsoft\u200b Edge", out c, out s), "ytm match");
            Eq("Song", c, "ytm title"); Eq("YouTube Music", s, "ytm source");
            Eq(true, WindowTitleMedia.Match("movie.mkv - VLC media player", out c, out s), "vlc match");
            Eq("VLC", s, "vlc source");
            Eq(false, WindowTitleMedia.Match("Inbox - Outlook", out c, out s), "no match");

            // formatting
            Eq("1:23", IslandRenderer.FmtTime(TimeSpan.FromSeconds(83)), "fmt m:ss");
            Eq("1:02:03", IslandRenderer.FmtTime(TimeSpan.FromSeconds(3723)), "fmt h:mm:ss");
            Eq("0:00", IslandRenderer.FmtTime(TimeSpan.FromSeconds(-5)), "fmt negative");
            Eq("512B", IslandRenderer.FmtCompact(512), "compact B");

            // themes
            Eq("morning", ThemeCatalog.Resolve("auto", new DateTime(2026, 1, 1, 7, 0, 0)).Id, "auto 7am");
            Eq("day", ThemeCatalog.Resolve("auto", new DateTime(2026, 1, 1, 12, 0, 0)).Id, "auto noon");
            Eq("afternoon", ThemeCatalog.Resolve("auto", new DateTime(2026, 1, 1, 15, 0, 0)).Id, "auto 3pm");
            Eq("evening", ThemeCatalog.Resolve("auto", new DateTime(2026, 1, 1, 19, 0, 0)).Id, "auto 7pm");
            Eq("night", ThemeCatalog.Resolve("auto", new DateTime(2026, 1, 1, 2, 0, 0)).Id, "auto 2am");
            Eq("neon", ThemeCatalog.Resolve("NEON").Id, "case-insensitive");
            Eq("auto", ThemeCatalog.FindById("does-not-exist").Id, "unknown theme -> auto");

            // media position extrapolation
            MediaSnapshot m = new MediaSnapshot();
            m.HasTimeline = true; m.IsPlaying = true; m.Duration = TimeSpan.FromSeconds(100); m.Position = TimeSpan.FromSeconds(10);
            DateTime now = DateTime.UtcNow; m.PositionStampUtc = now.AddSeconds(-5);
            Eq(15, (int)Math.Round(m.LivePosition(now).TotalSeconds), "position extrapolates");
            m.PositionStampUtc = now.AddSeconds(-500);
            Eq(100, (int)m.LivePosition(now).TotalSeconds, "position clamps to duration");
            m.IsPlaying = false;
            Eq(10, (int)m.LivePosition(now).TotalSeconds, "paused position frozen");

            // prefs round-trip in a temp profile
            string tmp = Path.Combine(Path.GetTempPath(), "winisland-test-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("APPDATA", tmp);
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", tmp);
            AppPrefs p = new AppPrefs();
            p.ThemeId = "ocean"; p.ShowTitle = false; p.OpacityPct = 70; p.Position = "custom"; p.CustomX = 0.25f; p.CustomY = 0.8f; p.LiveAlerts = false;
            p.Save();
            AppPrefs q = AppPrefs.Load();
            Eq("ocean", q.ThemeId, "prefs theme"); Eq(false, q.ShowTitle, "prefs title"); Eq(70, q.OpacityPct, "prefs opacity");
            Eq("custom", q.Position, "prefs position"); Eq(0.25f, q.CustomX, "prefs x"); Eq(0.8f, q.CustomY, "prefs y"); Eq(false, q.LiveAlerts, "prefs alerts");
            File.WriteAllText(Path.Combine(AppPrefs.Folder, "settings.ini"), "theme=bogus\nopacity=5\nposition=../../etc\ngarbage line\ncustomX=abc\n");
            AppPrefs r = AppPrefs.Load();
            Eq("auto", r.ThemeId, "bad theme rejected"); Eq(40, r.OpacityPct, "opacity clamped"); Eq("top-center", r.Position, "bad position rejected"); Eq(0.5f, r.CustomX, "bad float default");
            try { Directory.Delete(tmp, true); } catch { }

            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }
    }
}
