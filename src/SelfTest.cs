// WinIsland - built-in self-test: `WinIsland.exe --selftest [folder]`.
// Checks every component on the real PC, then drives the real island window end to end
// (show, expand, alerts, meeting, settings, idle cost), saving a report and screenshots.
// Read-only towards the system: it never changes the microphone, media, clipboard or Outlook.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace WinIsland
{
    static class SelfTest
    {
        static readonly StringBuilder report = new StringBuilder();
        static int failures, passes;
        static string outDir;

        static void Pass(string what, string detail) { passes++; Line("PASS", what, detail); }
        static void Fail(string what, string detail) { failures++; Line("FAIL", what, detail); }
        static void Info(string what, string detail) { Line("INFO", what, detail); }

        static void Line(string tag, string what, string detail)
        {
            report.Append(tag).Append("  ").Append(what);
            if (!string.IsNullOrEmpty(detail)) report.Append(" \u2014 ").Append(detail.Replace("\r", " ").Replace("\n", " "));
            report.AppendLine();
        }

        static void Check(string what, Func<string> body)
        {
            try { Pass(what, body()); }
            catch (Exception ex) { Fail(what, ex.GetType().Name + ": " + ex.Message); }
        }

        public static int Run(string folder, bool islandAlreadyRunning)
        {
            outDir = string.IsNullOrEmpty(folder) ? Path.Combine(Path.GetTempPath(), "WinIsland-selftest") : folder;
            Directory.CreateDirectory(outDir);
            report.AppendLine(AppInfo.Name + " " + AppInfo.Version + " self-test, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            report.AppendLine(WindowsVersion() + ", " + (Environment.Is64BitProcess ? "64" : "32") + "-bit, .NET " + Environment.Version +
                ", " + Environment.ProcessorCount + " CPUs, scale " + Native.SystemScale.ToString("0.00", CultureInfo.InvariantCulture));
            report.AppendLine();

            ComponentChecks();
            RenderChecks();
            if (islandAlreadyRunning) Info("End-to-end window test", "skipped: WinIsland is already running (quit it and run again)");
            else EndToEnd();

            report.AppendLine();
            report.AppendLine(string.Format(CultureInfo.InvariantCulture, "RESULT: {0} passed, {1} failed", passes, failures));
            File.WriteAllText(Path.Combine(outDir, "selftest-report.txt"), report.ToString(), Encoding.UTF8);
            return failures;
        }

        // ------------------------------------------------------------------ components

        static void ComponentChecks()
        {
            Check("Settings load", delegate { AppPrefs p = AppPrefs.Load(); return "theme " + p.ThemeId + ", shortcuts " + Hotkeys.Label(p.HotkeyMods); });
            Check("Policy read", delegate { AppPrefs p = AppPrefs.Load(); Policy.Apply(p); return Policy.Any ? "organization policy present" : "no policy (normal)"; });
            Check("Themes", delegate
            {
                foreach (IslandTheme t in ThemeCatalog.All) if (t.Id == null || t.Name == null) throw new Exception("bad theme");
                Color a = ThemeCatalog.WindowsAccent();
                return ThemeCatalog.All.Length + " themes, Windows accent #" + a.R.ToString("X2") + a.G.ToString("X2") + a.B.ToString("X2") +
                    (ThemeCatalog.HighContrast ? ", high contrast ON" : "");
            });
            Check("System stats", delegate
            {
                SystemMonitor sm = new SystemMonitor();
                sm.Sample(); System.Threading.Thread.Sleep(1100); sm.Sample();
                if (sm.Cpu < 0 || sm.Cpu > 100) throw new Exception("CPU out of range: " + sm.Cpu);
                if (sm.Ram == 0 || sm.Ram > 100) throw new Exception("RAM out of range: " + sm.Ram);
                return string.Format(CultureInfo.InvariantCulture, "CPU {0:0}%, RAM {1}%, battery {2}, down {3}, up {4}",
                    sm.Cpu, sm.Ram, sm.Battery < 0 ? "none" : sm.Battery + "%" + (sm.Charging ? " charging" : ""),
                    IslandRenderer.FmtFull(sm.DownBps), IslandRenderer.FmtFull(sm.UpBps));
            });
            Check("Full-screen detection", delegate { return SystemMonitor.ForegroundIsFullscreen(IntPtr.Zero, Screen.PrimaryScreen) ? "a full-screen app is in front" : "no full-screen app"; });
            Check("Speaker level meter", delegate { float p = AudioMeter.GetPeak(); return p < 0 ? "no speaker device (island uses a gentle default)" : "peak " + p.ToString("0.000", CultureInfo.InvariantCulture); });
            Check("Microphone (read only)", delegate
            {
                bool? m = MicControl.IsMuted();
                return m.HasValue ? (m.Value ? "found, muted" : "found, not muted") + ", input " + MicControl.InputPeak().ToString("0.000", CultureInfo.InvariantCulture) : "no microphone";
            });
            Check("Windows media session", delegate
            {
                MediaSessionBridge b = MediaSessionBridge.TryCreate();
                if (b == null) return "not available on this Windows (window-title fallback used)";
                MediaSnapshot m = b.Poll();
                return m != null && m.HasMedia ? "playing: " + m.Title + " (" + m.Source + ")" : "available, nothing playing";
            });
            Check("Window-title fallback", delegate { MediaSnapshot m = WindowTitleMedia.Find(); return m.HasMedia ? "found " + m.Source : "nothing found"; });
            Check("Camera/mic usage", delegate { PrivacySnapshot p = PrivacyMonitor.Read(); return (p.Camera ? "camera: " + p.CameraApp + " " : "camera off ") + (p.Microphone ? "mic: " + p.MicrophoneApp : "mic off"); });
            Check("Camera/mic change notifications", delegate
            {
                using (PrivacyWatcher w = new PrivacyWatcher()) return w.Start() ? "armed" : "unavailable (falls back to polling)";
            });
            Check("Outlook calendar (read only)", delegate { CalendarSnapshot c = CalendarMonitor.ReadOutlook(DateTime.Now); return c.Status; });
            Check("Clipboard kind check", delegate { string[] d = ClipboardAlerts.Describe(); return d == null ? "empty or sensitive" : d[0]; });
        }

        // ------------------------------------------------------------------ drawing

        static IslandState Sample(string theme, float w, float h, float r)
        {
            IslandState s = new IslandState();
            s.Theme = ThemeCatalog.FindById(theme);
            s.W = w; s.H = h; s.R = r;
            s.LevelHistory = new float[96];
            for (int i = 0; i < 96; i++) s.LevelHistory[i] = (float)(0.5 + 0.5 * Math.Sin(i * 0.4));
            s.Level = 0.5f; s.Now = DateTime.Now; s.Battery = 64; s.Cpu = 12; s.Ram = 48; s.DownBps = 2400000; s.UpBps = 180000;
            MediaSnapshot m = new MediaSnapshot();
            m.Title = "Midnight Drive"; m.Artist = "Neon Coast"; m.Source = "Spotify"; m.HasTimeline = true;
            m.Duration = TimeSpan.FromMinutes(3.5); m.Position = TimeSpan.FromMinutes(1.2); m.HasPlaybackState = true; m.IsPlaying = true;
            s.Media = m; s.IsPlaying = true;
            return s;
        }

        static void RenderChecks()
        {
            Meeting mt = new Meeting();
            mt.Subject = "Design review"; mt.Start = DateTime.Now.AddMinutes(4); mt.End = mt.Start.AddMinutes(30);
            mt.JoinUrl = "https://teams.microsoft.com/l/meetup-join/19%3ameeting_test";
            int drawn = 0;
            foreach (IslandTheme t in ThemeCatalog.All)
            {
                foreach (float scale in new float[] { 1f, 1.5f, 2f })
                {
                    try
                    {
                        IslandState c = Sample(t.Id, IslandRenderer.ColW, IslandRenderer.ColH, IslandRenderer.ColR);
                        IslandState e = Sample(t.Id, IslandRenderer.ExpW, IslandRenderer.ExpH, IslandRenderer.ExpR);
                        e.CollapsedAlpha = 0; e.ExpandedAlpha = 1; e.Meeting = mt; e.MeetingWhen = "in 4 min"; e.MeetingOnPill = true; e.MicKnown = true; e.MicMuted = true;
                        IslandState toast = Sample(t.Id, IslandRenderer.ToastW, IslandRenderer.ToastH, IslandRenderer.ToastR);
                        toast.CollapsedAlpha = 0; toast.ToastAlpha = 1; toast.Toast = new Toast(ToastKind.Meeting, "Design review", "Starts in 4 min \u2022 click to join", "");
                        foreach (IslandState s in new IslandState[] { c, e, toast })
                        {
                            using (Bitmap b = RenderState(s, scale))
                            {
                                if (!HasInk(b)) throw new Exception("blank image");
                                if (scale == 1.5f && (t.Id == "auto" || t.Id == "paper" || t.Id == "contrast"))
                                    b.Save(Path.Combine(outDir, "render-" + t.Id + "-" + (ReferenceEquals(s, c) ? "collapsed" : ReferenceEquals(s, e) ? "expanded" : "toast") + ".png"), ImageFormat.Png);
                            }
                            drawn++;
                        }
                    }
                    catch (Exception ex) { Fail("Draw " + t.Id + " @" + scale, ex.Message); }
                }
            }
            Pass("Drawing (real GDI+)", drawn + " frames across every theme at 100/150/200% scaling");

            // Cost per frame on this PC.
            IslandState bench = Sample("evening", IslandRenderer.ExpW, IslandRenderer.ExpH, IslandRenderer.ExpR);
            bench.CollapsedAlpha = 0; bench.ExpandedAlpha = 1;
            using (Bitmap b = new Bitmap((int)((IslandRenderer.ExpW + 40) * 1.5f), (int)((IslandRenderer.ExpH + 40) * 1.5f), PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.ScaleTransform(1.5f, 1.5f); g.TranslateTransform(18, 18);
                Stopwatch sw = Stopwatch.StartNew();
                for (int i = 0; i < 40; i++) IslandRenderer.Draw(g, bench);
                double full = sw.Elapsed.TotalMilliseconds / 40;
                Info("Full redraw, expanded @150%", full.ToString("0.00", CultureInfo.InvariantCulture) + " ms (only when something visible changes)");
            }
        }

        static Bitmap RenderState(IslandState s, float scale)
        {
            float m = IslandRenderer.Margin;
            Bitmap b = new Bitmap((int)Math.Ceiling((s.W + m * 2) * scale), (int)Math.Ceiling((s.H + m * 2) * scale), PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.Transparent);
                g.ScaleTransform(scale, scale);
                g.TranslateTransform(m, m);
                IslandRenderer.Draw(g, s);
            }
            return b;
        }

        static bool HasInk(Bitmap b)
        {
            int opaque = 0;
            for (int y = 0; y < b.Height; y += 3)
                for (int x = 0; x < b.Width; x += 3)
                    if (b.GetPixel(x, y).A > 200) opaque++;
            return opaque > 50;
        }

        // ------------------------------------------------------------------ end to end (real window)

        static void EndToEnd()
        {
            IslandForm.SelfTestMode = true;
            IslandForm f = null;
            try { f = new IslandForm(); }
            catch (Exception ex) { Fail("Create island window", ex.ToString()); return; }

            List<KeyValuePair<double, Action>> steps = new List<KeyValuePair<double, Action>>();
            Stopwatch clock = Stopwatch.StartNew();
            long framesAtIdleStart = 0;
            double idleStart = 0;
            Action<double, Action> at = delegate(double sec, Action a) { steps.Add(new KeyValuePair<double, Action>(sec, a)); };

            at(2.0, delegate
            {
                Rectangle r = f.TestWindowRect;
                Rectangle work = Screen.PrimaryScreen.WorkingArea;
                if (!f.Visible) Fail("Island visible", "window is hidden"); else Pass("Island visible", "at " + r);
                int ex = Native.GetWindowLong(f.Handle, -20);
                if ((ex & Native.WS_EX_LAYERED) != 0 && (ex & Native.WS_EX_TOPMOST) != 0 && (ex & Native.WS_EX_NOACTIVATE) != 0) Pass("Window style", "layered, topmost, never steals focus");
                else Fail("Window style", "ex-style 0x" + ex.ToString("X"));
                // The window includes a soft-shadow margin around the pill; check the pill itself.
                RectangleF pill = f.TestPillRect;
                float cx = pill.X + pill.Width / 2f, mid = work.X + work.Width / 2f;
                if (Math.Abs(cx - mid) <= 3 && pill.Top >= work.Top && pill.Top < work.Top + 40) Pass("Placement", "top centre of the primary display, " + (int)(pill.Top - work.Top) + " px below the top edge");
                else Fail("Placement", "pill centre x " + cx + " vs " + mid + ", pill top " + pill.Top + " vs work top " + work.Top);
                Shot(f, "e2e-1-collapsed.png");
            });
            at(3.0, delegate { f.TestAction("expand"); });
            at(4.5, delegate
            {
                if (f.TestExpanded) Pass("Expand", "card opened"); else Fail("Expand", "card did not open");
                Shot(f, "e2e-2-expanded.png");
                f.TestAction("collapse");
            });
            at(5.8, delegate
            {
                if (!f.TestExpanded) Pass("Collapse", ""); else Fail("Collapse", "card stayed open");
                Meeting m = new Meeting();
                m.Subject = "Self-test meeting"; m.Start = DateTime.Now.AddMinutes(3); m.End = m.Start.AddMinutes(30);
                m.JoinUrl = "https://teams.microsoft.com/l/meetup-join/19%3aselftest";
                f.TestMeetings(new Meeting[] { m });
            });
            at(8.0, delegate
            {
                if (f.TestToastKind == ToastKind.Meeting) Pass("Meeting reminder", "alert shown 3 min before"); else Fail("Meeting reminder", "no meeting alert (got " + f.TestToastKind + ")");
                Shot(f, "e2e-3-meeting-alert.png");
            });
            at(11.0, delegate { f.TestAction("expand"); });
            at(12.5, delegate
            {
                if (f.TestJoinVisible) Pass("Join button", "shown for the Teams meeting"); else Fail("Join button", "not shown");
                Shot(f, "e2e-4-meeting-card.png");
                f.TestAction("collapse");
                f.TestMeetings(null);
            });
            at(13.8, delegate { f.TestAction("focus"); });
            at(15.0, delegate
            {
                Shot(f, "e2e-5-focus.png");
                f.TestAction("focus");   // stop again
                f.TestAction("settings");
            });
            at(16.5, delegate
            {
                Form s = f.TestSettings;
                if (s != null && s.Visible)
                {
                    Pass("Settings window", "opened");
                    try
                    {
                        ScreenGrab(s.Bounds, Path.Combine(outDir, "e2e-6-settings.png"));
                    }
                    catch (Exception ex) { Info("Settings screenshot", ex.Message); }
                    s.Close();
                }
                else Fail("Settings window", "did not open");
            });
            at(18.0, delegate { f.TestAction("hide"); });
            at(19.0, delegate
            {
                if (!f.Visible) Pass("Hide", "Ctrl+Alt+I equivalent hides the island"); else Fail("Hide", "still visible");
                f.TestAction("show");
            });
            at(20.5, delegate
            {
                if (f.Visible) Pass("Show again", ""); else Fail("Show again", "still hidden");
                framesAtIdleStart = f.TestFrames; idleStart = clock.Elapsed.TotalSeconds;
            });
            at(30.5, delegate
            {
                double secs = clock.Elapsed.TotalSeconds - idleStart;
                double ups = (f.TestFrames - framesAtIdleStart) / secs;
                string detail = ups.ToString("0.0", CultureInfo.InvariantCulture) + " screen updates/s while idle; " + f.TestPerf;
                if (f.TestPlaying) Info("Idle cost", "media is playing on this PC, so animation is expected: " + detail);
                else if (ups <= 2.5) Pass("Idle cost", detail);
                else Fail("Idle cost", detail);
                Shot(f, "e2e-7-idle.png");
                f.TestAction("quit");
            });

            Timer t = new Timer();
            t.Interval = 100;
            int next = 0;
            t.Tick += delegate
            {
                double now = clock.Elapsed.TotalSeconds;
                while (next < steps.Count && now >= steps[next].Key)
                {
                    try { steps[next].Value(); }
                    catch (Exception ex) { Fail("Step at " + steps[next].Key + "s", ex.Message); }
                    next++;
                }
                if (now > 60) { Fail("End-to-end timeout", ""); t.Stop(); f.TestAction("quit"); }
            };
            t.Start();
            try { Application.Run(f); }
            catch (Exception ex) { Fail("Island message loop", ex.ToString()); }
            t.Stop();
            if (next < steps.Count) Fail("End-to-end", "stopped after step " + next + " of " + steps.Count);
            string log = Path.Combine(AppPrefs.Folder, "error.log");
            if (File.Exists(log) && File.GetLastWriteTime(log) > DateTime.Now.AddMinutes(-2)) Info("error.log", "has new entries: " + Tail(log));
            else Pass("No errors logged", "");
        }

        static string Tail(string path)
        {
            try { string s = File.ReadAllText(path); return s.Length > 600 ? s.Substring(s.Length - 600) : s; }
            catch { return ""; }
        }

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);

        /// <summary>Copies a screen area, including layered (per-pixel alpha) windows such as the island.</summary>
        static void ScreenGrab(Rectangle r, string path)
        {
            const int SRCCOPY = 0x00CC0020, CAPTUREBLT = 0x40000000;
            using (Bitmap b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    IntPtr dst = g.GetHdc();
                    IntPtr src = Native.GetDC(IntPtr.Zero);
                    try { BitBlt(dst, 0, 0, r.Width, r.Height, src, r.X, r.Y, SRCCOPY | CAPTUREBLT); }
                    finally { Native.ReleaseDC(IntPtr.Zero, src); g.ReleaseHdc(dst); }
                }
                b.Save(path, ImageFormat.Png);
            }
        }

        static string WindowsVersion()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string build = Convert.ToString(k.GetValue("CurrentBuild", ""));
                        int b; int.TryParse(build, out b);
                        string name = Convert.ToString(k.GetValue("ProductName", "Windows"));
                        if (b >= 22000) name = name.Replace("Windows 10", "Windows 11");   // ProductName still says 10 on 11
                        return name + " " + Convert.ToString(k.GetValue("DisplayVersion", "")) + " (build " + build + ")";
                    }
                }
            }
            catch { }
            return "Windows " + Environment.OSVersion.Version;
        }

        static void Shot(IslandForm f, string name)
        {
            try
            {
                Rectangle r = f.TestWindowRect;
                r.Inflate(60, 30);
                Rectangle scr = Screen.PrimaryScreen.Bounds;
                r.Intersect(scr);
                if (r.Width <= 0 || r.Height <= 0) return;
                ScreenGrab(r, Path.Combine(outDir, name));
            }
            catch (Exception ex) { Info("Screenshot " + name, ex.Message); }
        }
    }
}
