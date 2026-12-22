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
            AppPrefs.FolderOverride = tmp;   // never touch the real settings
            AppPrefs p = new AppPrefs();
            p.ThemeId = "ocean"; p.ShowTitle = false; p.OpacityPct = 70; p.Position = "custom"; p.CustomX = 0.25f; p.CustomY = 0.8f; p.LiveAlerts = false;
            p.Save();
            AppPrefs q = AppPrefs.Load();
            Eq("ocean", q.ThemeId, "prefs theme"); Eq(false, q.ShowTitle, "prefs title"); Eq(70, q.OpacityPct, "prefs opacity");
            Eq("custom", q.Position, "prefs position"); Eq(0.25f, q.CustomX, "prefs x"); Eq(0.8f, q.CustomY, "prefs y"); Eq(false, q.LiveAlerts, "prefs alerts");
            File.WriteAllText(Path.Combine(AppPrefs.Folder, "settings.ini"), "theme=bogus\nopacity=5\nposition=../../etc\ngarbage line\ncustomX=abc\n");
            AppPrefs r = AppPrefs.Load();
            Eq("auto", r.ThemeId, "bad theme rejected"); Eq(40, r.OpacityPct, "opacity clamped"); Eq("top-center", r.Position, "bad position rejected"); Eq(0.5f, r.CustomX, "bad float default");
            // new settings round-trip
            AppPrefs n = new AppPrefs();
            Eq(true, n.MeetingReminders, "meetings default on"); Eq(false, n.ClipboardAlerts, "clipboard default off");
            Eq(true, n.AutoCollapse, "auto-collapse default on"); Eq("ctrl+alt", n.HotkeyMods, "hotkeys default");
            n.MeetingReminders = false; n.ClipboardAlerts = true; n.AutoCollapse = false; n.HotkeyMods = "ctrl+alt+shift"; n.FirstRunDone = true; n.ThemeId = "paper";
            n.Save();
            AppPrefs n2 = AppPrefs.Load();
            Eq(false, n2.MeetingReminders, "prefs meetings"); Eq(true, n2.ClipboardAlerts, "prefs clipboard"); Eq(false, n2.AutoCollapse, "prefs auto-collapse");
            Eq("ctrl+alt+shift", n2.HotkeyMods, "prefs hotkeys"); Eq(true, n2.FirstRunDone, "prefs first run"); Eq("paper", n2.ThemeId, "prefs paper theme");
            File.WriteAllText(Path.Combine(AppPrefs.Folder, "settings.ini"), "hotkeys=ctrl+win+q\n");
            Eq("ctrl+alt", AppPrefs.Load().HotkeyMods, "bad hotkeys rejected");
            try { Directory.Delete(tmp, true); } catch { }

            MoreTests();

            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }

        static Meeting Mt(string subject, DateTime start, int minutes)
        {
            Meeting m = new Meeting(); m.Subject = subject; m.Start = start; m.End = start.AddMinutes(minutes); return m;
        }

        static void MoreTests()
        {
            // meeting links: only https Teams / Zoom / Meet / Webex meeting pages
            Eq("https://teams.microsoft.com/l/meetup-join/19%3ameeting_abc%40thread.v2/0?context=%7b%7d",
               MeetingLinks.Find("Microsoft Teams meeting\nJoin: <https://teams.microsoft.com/l/meetup-join/19%3ameeting_abc%40thread.v2/0?context=%7b%7d>"), "teams link in body");
            Eq("https://us02web.zoom.us/j/123456789?pwd=xyz", MeetingLinks.Find("Room 4", "Join Zoom https://us02web.zoom.us/j/123456789?pwd=xyz."), "zoom link, trailing dot");
            Eq("https://meet.google.com/abc-defg-hij", MeetingLinks.Find("https://meet.google.com/abc-defg-hij"), "meet link");
            Eq("https://acme.webex.com/meet/jane", MeetingLinks.Find("https://acme.webex.com/meet/jane"), "webex link");
            Eq("", MeetingLinks.Find("http://teams.microsoft.com/l/meetup-join/x"), "http rejected");
            Eq("", MeetingLinks.Find("https://evil.com/teams.microsoft.com/l/meetup-join/x"), "lookalike path rejected");
            Eq("", MeetingLinks.Find("https://teams.microsoft.com.evil.com/l/meetup-join/x"), "lookalike host rejected");
            Eq("", MeetingLinks.Find("https://zoom.us.evil.com/j/1"), "zoom lookalike rejected");
            Eq("", MeetingLinks.Find("https://user@zoom.us/j/1"), "userinfo rejected");
            Eq("", MeetingLinks.Find("https://zoom.us:8443/j/1"), "odd port rejected");
            Eq("", MeetingLinks.Find("https://teams.microsoft.com/settings"), "non-meeting teams page rejected");
            Eq("", MeetingLinks.Find(null, ""), "nothing");
            Eq("https://zoom.us/j/1", MeetingLinks.Find("first https://example.com/x then https://zoom.us/j/1"), "skips other links");
            Eq("Teams", MeetingLinks.ServiceName("https://teams.microsoft.com/l/meetup-join/x"), "service teams");
            Eq("Zoom", MeetingLinks.ServiceName("https://us02web.zoom.us/j/1"), "service zoom");
            Eq("", MeetingLinks.ServiceName(""), "service none");

            // meeting selection and countdown text
            DateTime t0 = new DateTime(2026, 3, 2, 10, 0, 0);
            Meeting a = Mt("Standup", t0.AddMinutes(4), 15), b = Mt("Review", t0.AddMinutes(90), 30), past = Mt("Old", t0.AddMinutes(-60), 30);
            Meeting allDay = Mt("Holiday", t0.Date, 1440); allDay.AllDay = true;
            Eq("Standup", MeetingLogic.Relevant(new Meeting[] { b, past, allDay, a }, t0, TimeSpan.FromHours(12)).Subject, "next meeting");
            Eq(null, MeetingLogic.Relevant(new Meeting[] { b }, t0, TimeSpan.FromMinutes(30)), "beyond look-ahead");
            Eq(null, MeetingLogic.Relevant(new Meeting[] { past, allDay }, t0, TimeSpan.FromHours(12)), "past and all-day ignored");
            Meeting running = Mt("Running", t0.AddMinutes(-25), 30), nextUp = Mt("Next", t0.AddMinutes(3), 30);
            Eq("Next", MeetingLogic.Relevant(new Meeting[] { running, nextUp }, t0, TimeSpan.FromHours(12)).Subject, "back-to-back prefers next");
            Eq("Running", MeetingLogic.Relevant(new Meeting[] { running, b }, t0, TimeSpan.FromHours(12)).Subject, "in-progress kept");
            Eq("in 4 min", MeetingLogic.When(a, t0), "when 4 min");
            Eq("in 1 h 30 min", MeetingLogic.When(b, t0), "when 1h30");
            Eq("in 2 h", MeetingLogic.When(Mt("x", t0.AddHours(2), 30), t0), "when 2h");
            Eq("now", MeetingLogic.When(a, a.Start.AddSeconds(30)), "when now");
            Eq("ends in 5 min", MeetingLogic.When(running, t0), "when ends");
            Eq(MeetingLogic.Alert.Soon, MeetingLogic.Due(a, t0), "alert soon");
            Eq(MeetingLogic.Alert.None, MeetingLogic.Due(b, t0), "no alert far");
            Eq(MeetingLogic.Alert.Starting, MeetingLogic.Due(a, a.Start.AddSeconds(20)), "alert starting");
            Eq(MeetingLogic.Alert.None, MeetingLogic.Due(a, a.Start.AddMinutes(3)), "no alert later");
            Eq(true, MeetingLogic.ShowOnPill(a, t0), "pill soon");
            Eq(false, MeetingLogic.ShowOnPill(b, t0), "pill not far");
            Eq(false, MeetingLogic.ShowOnPill(running, t0), "pill not long-running");

            // muted-talk hint
            MutedTalkDetector d = new MutedTalkDetector();
            DateTime u = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
            Eq(false, d.Sample(true, true, 0.3f, u), "muted talk 1st loud tick");
            Eq(true, d.Sample(true, true, 0.3f, u.AddSeconds(1)), "muted talk warns after 2 ticks");
            Eq(false, d.Sample(true, true, 0.3f, u.AddSeconds(2)), "muted talk no repeat");
            Eq(false, d.Sample(true, true, 0.3f, u.AddSeconds(3)), "muted talk cooldown");
            Eq(false, d.Sample(true, false, 0.5f, u.AddSeconds(60)), "not muted: no warning");
            Eq(false, d.Sample(true, true, 0.01f, u.AddSeconds(61)), "quiet: no warning");
            Eq(false, d.Sample(true, true, -1f, u.AddSeconds(62)), "no meter: no warning");

            // shortcuts
            Eq(Native.MOD_CONTROL | Native.MOD_ALT, Hotkeys.Modifiers("ctrl+alt"), "mods ctrl+alt");
            Eq(Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_SHIFT, Hotkeys.Modifiers("Ctrl + Alt + Shift"), "mods normalised");
            Eq(0u, Hotkeys.Modifiers("off"), "mods off");
            Eq("Ctrl+Alt+Shift+M", Hotkeys.Combo("ctrl+alt+shift", 'M'), "combo label");
            Eq("", Hotkeys.Combo("off", 'M'), "combo off");
            Eq("ctrl+alt", Hotkeys.Normalize("garbage"), "normalize fallback");

            // organization policy
            AppPrefs p = new AppPrefs();
            System.Collections.Generic.Dictionary<string, object> pol = new System.Collections.Generic.Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            pol["ClipboardAlerts"] = 1; pol["MeetingReminders"] = 0; pol["Theme"] = "ocean"; pol["Hotkeys"] = "off"; pol["LiveAlerts"] = "junk";
            Policy.ApplyValues(p, pol);
            Eq(true, p.ClipboardAlerts, "policy forces clipboard on"); Eq(false, p.MeetingReminders, "policy forces meetings off");
            Eq("ocean", p.ThemeId, "policy theme"); Eq("off", p.HotkeyMods, "policy hotkeys");
            Eq(true, Policy.IsLocked("ClipboardAlerts"), "policy locks"); Eq(false, Policy.IsLocked("LiveAlerts"), "invalid value ignored");
            Eq(true, p.LiveAlerts, "unlocked value untouched");
            pol.Clear(); pol["Theme"] = "nope"; Policy.ApplyValues(p, pol);
            Eq(false, Policy.IsLocked("Theme"), "unknown theme policy ignored"); Eq(false, Policy.Any, "policy cleared");

            // clipboard alerts never fire for password managers
            Eq(null, ClipboardAlerts.Classify(false, true, false, true), "sensitive copy quiet");
            Eq("Copied", ClipboardAlerts.Classify(false, true, false, false)[0], "text copy");
            Eq("Image copied", ClipboardAlerts.Classify(false, false, true, false)[0], "image copy");
            Eq("Copied", ClipboardAlerts.Classify(false, true, true, false)[0], "text wins over picture (Office)");
            Eq("Files copied", ClipboardAlerts.Classify(true, true, false, false)[0], "files copy");
            Eq(null, ClipboardAlerts.Classify(false, false, false, false), "unknown format quiet");

            // themes: new ones, accent parsing, high contrast
            Eq(true, ThemeCatalog.FindById("paper").IsLight, "paper is light");
            Eq("accent", ThemeCatalog.FindById("accent").Id, "accent theme exists");
            System.Drawing.Color ac = ThemeCatalog.AccentFromAbgr(0xFFD47800);
            Eq(0, (int)ac.R, "accent R"); Eq(120, (int)ac.G, "accent G"); Eq(212, (int)ac.B, "accent B");
            Eq(ThemeCatalog.All.Length - 1, ThemeCatalog.Selectable, "contrast hidden from grid");
            ThemeCatalog.forceHighContrast = true;
            Eq("contrast", ThemeCatalog.Resolve("neon").Id, "high contrast overrides");
            ThemeCatalog.forceHighContrast = false;
            Eq("neon", ThemeCatalog.Resolve("neon").Id, "normal theme");
            ThemeCatalog.forceHighContrast = null;

            // formatting and screen-reader text
            Eq("Idle", IslandRenderer.FmtTile(281), "tile idle");
            Eq("2 KB/s", IslandRenderer.FmtTile(2048), "tile KB");
            IslandState st = new IslandState();
            st.Theme = ThemeCatalog.FindById("night"); st.Battery = 40; st.Charging = true;
            st.Meeting = a; st.MeetingWhen = "in 4 min"; st.CallActive = true; st.MicMuted = true;
            string desc = IslandRenderer.Describe(st);
            Eq(true, desc.Contains("Standup in 4 min") && desc.Contains("muted") && desc.Contains("charging"), "describe for screen readers");

            // buttons: Join only when a meeting has a link
            IslandState ex = new IslandState(); ex.Theme = st.Theme; ex.W = IslandRenderer.ExpW; ex.H = IslandRenderer.ExpH; ex.ExpandedAlpha = 1f;
            Eq(true, IslandRenderer.BtnRect(ex, Btn.Join).IsEmpty, "no join without meeting");
            ex.Meeting = a; ex.MeetingWhen = "in 4 min"; ex.MeetingOnPill = true;
            Eq(true, IslandRenderer.BtnRect(ex, Btn.Join).IsEmpty, "no join without link");
            a.JoinUrl = "https://zoom.us/j/1";
            System.Drawing.RectangleF jr = IslandRenderer.BtnRect(ex, Btn.Join);
            Eq(Btn.Join, IslandRenderer.HitTest(ex, new System.Drawing.PointF(jr.X + jr.Width / 2, jr.Y + jr.Height / 2)), "join hit-test");
            System.Drawing.RectangleF mr = IslandRenderer.BtnRect(ex, Btn.Mic);
            Eq(Btn.Mic, IslandRenderer.HitTest(ex, new System.Drawing.PointF(mr.X + mr.Width / 2, mr.Y + mr.Height / 2)), "mic hit-test");
            Eq(Btn.None, IslandRenderer.HitTest(ex, new System.Drawing.PointF(2, 2)), "corner hits nothing");
            for (int i = 0; i < Btn.Count; i++)
                for (int k = i + 1; k < Btn.Count; k++)
                {
                    System.Drawing.RectangleF r1 = IslandRenderer.BtnRect(ex, i), r2 = IslandRenderer.BtnRect(ex, k);
                    if (!r1.IsEmpty && !r2.IsEmpty && r1.IntersectsWith(r2)) Eq("no overlap", i + "/" + k, "buttons overlap");
                }
            passed++;
        }
    }
}
