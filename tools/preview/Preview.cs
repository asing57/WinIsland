// Renders WinIsland states to PNG using the real renderer (src/IslandRenderer.cs).
// Used to produce docs/ images and to check the UI on machines without Windows.
// Build (Mono):  mcs -langversion:5 -r:System.Drawing.dll -r:System.Windows.Forms.dll -main:WinIsland.Preview -out:preview.exe tools/preview/Preview.cs src/*.cs
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace WinIsland
{
    static class Preview
    {
        static Bitmap FakeArt(Color a, Color b)
        {
            Bitmap bmp = new Bitmap(96, 96, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(0, 0, 96, 96), a, b, 45f)) g.FillRectangle(lb, 0, 0, 96, 96);
                using (SolidBrush s = new SolidBrush(Color.FromArgb(120, 255, 255, 255))) g.FillEllipse(s, 52, 12, 30, 30);
                using (SolidBrush s = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPolygon(s, new Point[] { new Point(0, 96), new Point(40, 50), new Point(70, 80), new Point(96, 60), new Point(96, 96) });
            }
            return bmp;
        }

        static float[] Hist(int n, bool active)
        {
            float[] h = new float[n];
            Random r = new Random(7);
            for (int i = 0; i < n; i++) h[i] = active ? (float)(0.15 + 0.45 * Math.Abs(Math.Sin(i * 0.37)) * r.NextDouble() + 0.1 * r.NextDouble()) : 0f;
            return h;
        }

        static IslandState Base(string theme, float w, float h, float r)
        {
            IslandState s = new IslandState();
            s.Theme = ThemeCatalog.FindById(theme);
            s.ModeLabel = s.Theme.Name + " theme \u2022 Live monitor";
            s.W = w; s.H = h; s.R = r;
            s.Now = new DateTime(2026, 12, 21, 18, 53, 0);
            s.DownBps = 2.4 * 1048576; s.UpBps = 184 * 1024; s.Cpu = 14; s.Ram = 48; s.Battery = 78; s.Charging = false;
            s.LevelHistory = Hist(80, false); s.LevelHistoryPos = 80;
            s.Time = 1.3f;
            return s;
        }

        static MediaSnapshot Song(Bitmap art)
        {
            MediaSnapshot m = new MediaSnapshot();
            m.Title = "Midnight Drive"; m.Artist = "Neon Coast"; m.Source = "Spotify";
            m.HasPlaybackState = true; m.IsPlaying = true; m.HasTimeline = true;
            m.Duration = TimeSpan.FromSeconds(214); m.Position = TimeSpan.FromSeconds(83); m.PositionStampUtc = DateTime.UtcNow;
            m.Art = art; m.FromSystemSession = true;
            return m;
        }

        static void Render(string path, float scale, int bgW, int bgH, Color bgA, Color bgB, params IslandState[] states)
        {
            Bitmap bmp = new Bitmap((int)(bgW * scale), (int)(bgH * scale), PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(0, 0, bmp.Width, bmp.Height), bgA, bgB, 60f)) g.FillRectangle(lb, 0, 0, bmp.Width, bmp.Height);
                float y = 26f;
                foreach (IslandState s in states)
                {
                    GraphicsState gs = g.Save();
                    g.ScaleTransform(scale, scale);
                    g.TranslateTransform((bgW - s.W) / 2f, y);
                    IslandRenderer.Draw(g, s);
                    g.Restore(gs);
                    y += s.H + 30f;
                }
            }
            bmp.Save(path, ImageFormat.Png);
            bmp.Dispose();
            Console.WriteLine("wrote " + path);
        }

        static void DrawIcon(Graphics g, float S)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float pad = S * 0.04f, sz = S - pad * 2;
            using (GraphicsPath tile = Gfx.RoundRect(pad, pad, sz, sz, sz * 0.24f))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(0, 0, S, S), Color.FromArgb(40, 46, 86), Color.FromArgb(10, 12, 22), 70f)) g.FillPath(bg, tile);
                GraphicsState gs = g.Save();
                g.SetClip(tile);
                Gfx.RadialGlow(g, S * 0.3f, S * 0.22f, S * 0.75f, S * 0.6f, Color.FromArgb(236, 72, 153), 120);
                Gfx.RadialGlow(g, S * 0.8f, S * 0.85f, S * 0.7f, S * 0.55f, Color.FromArgb(56, 189, 248), 110);
                g.Restore(gs);
            }
            float pw = S * 0.74f, ph = S * 0.27f, px = (S - pw) / 2f, py = (S - ph) / 2f;
            Gfx.FillRound(g, Color.FromArgb(255, 6, 7, 12), px, py, pw, ph, ph / 2f);
            using (Pen p = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, S * 0.012f)))
            using (GraphicsPath gp = Gfx.RoundRect(px, py, pw, ph, ph / 2f)) g.DrawPath(p, gp);
            float dr = ph * 0.3f, dcx = px + ph / 2f, dcy = py + ph / 2f;
            using (LinearGradientBrush db = new LinearGradientBrush(new RectangleF(dcx - dr, dcy - dr, dr * 2, dr * 2), Color.FromArgb(244, 114, 182), Color.FromArgb(96, 165, 250), 45f))
                g.FillEllipse(db, dcx - dr, dcy - dr, dr * 2, dr * 2);
            if (S >= 24)
            {
                float bw = ph * 0.12f, gap = bw * 0.9f, bx = px + pw - ph * 0.5f - (bw * 4 + gap * 3);
                float[] hs = { 0.35f, 0.62f, 0.45f, 0.28f };
                for (int i = 0; i < 4; i++)
                {
                    float bh = ph * hs[i];
                    Gfx.FillRound(g, Color.FromArgb(235, 255, 255, 255), bx + i * (bw + gap), dcy - bh / 2f, bw, bh, bw / 2f);
                }
            }
            else Gfx.FillRound(g, Color.FromArgb(235, 255, 255, 255), px + pw * 0.48f, dcy - ph * 0.1f, pw * 0.3f, ph * 0.2f, ph * 0.1f);
        }

        /// <summary>Writes a classic ICO (32-bit BMP entries) that every Windows resource compiler accepts.</summary>
        static void WriteIco(string path, int[] sizes)
        {
            List<byte[]> images = new List<byte[]>();
            foreach (int n in sizes)
            {
                using (Bitmap b = new Bitmap(n, n, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.Transparent); DrawIcon(g, n); }
                    if (n == 256) b.Save(Path.ChangeExtension(path, ".png"), ImageFormat.Png);
                    MemoryStream ms = new MemoryStream();
                    BinaryWriter w = new BinaryWriter(ms);
                    int maskStride = ((n + 31) / 32) * 4;
                    w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32); w.Write(0);
                    w.Write(n * n * 4 + maskStride * n); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
                    for (int y = n - 1; y >= 0; y--)
                        for (int x = 0; x < n; x++) { Color c = b.GetPixel(x, y); w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A); }
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < maskStride; x++) w.Write((byte)0);
                    w.Flush();
                    images.Add(ms.ToArray());
                }
            }
            using (BinaryWriter w = new BinaryWriter(File.Create(path)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    int n = sizes[i];
                    w.Write((byte)(n >= 256 ? 0 : n)); w.Write((byte)(n >= 256 ? 0 : n)); w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32); w.Write(images[i].Length); w.Write(offset);
                    offset += images[i].Length;
                }
                foreach (byte[] img in images) w.Write(img);
            }
            Console.WriteLine("wrote " + path);
        }

        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--icon") { WriteIco(args[1], new int[] { 16, 20, 24, 32, 40, 48, 64, 128 }); using (Bitmap b = new Bitmap(256, 256)) { using (Graphics g = Graphics.FromImage(b)) DrawIcon(g, 256); b.Save(Path.ChangeExtension(args[1], ".png"), ImageFormat.Png); } return; }
            string outDir = args.Length > 0 ? args[0] : ".";
            Directory.CreateDirectory(outDir);
            float sc = args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 2f;
            Bitmap art = FakeArt(Color.FromArgb(236, 72, 153), Color.FromArgb(59, 130, 246));
            const float CW = IslandRenderer.ColW, CH = IslandRenderer.ColH, CR = IslandRenderer.ColR;
            const float TW = IslandRenderer.ToastW, TH = IslandRenderer.ToastH, TR = IslandRenderer.ToastR;
            const float EW = IslandRenderer.ExpW, EH = IslandRenderer.ExpH, ER = IslandRenderer.ExpR;
            Color desk1 = Color.FromArgb(58, 76, 120), desk2 = Color.FromArgb(150, 110, 170);

            // 1. Collapsed states
            IslandState c1 = Base("night", CW, CH, CR);
            IslandState c2 = Base("evening", CW, CH, CR); c2.Media = Song(art); c2.IsPlaying = true; c2.Level = 0.5f;
            IslandState c3 = Base("ocean", CW, CH, CR); c3.Privacy = new PrivacySnapshot(); c3.Privacy.Camera = true; c3.Privacy.Microphone = true; c3.Privacy.CameraApp = "Teams"; c3.Privacy.MicrophoneApp = "Teams";
            IslandState c4 = Base("neon", CW, CH, CR); c4.FocusActive = true; c4.FocusLeft = TimeSpan.FromMinutes(18.7); c4.FocusProgress = 0.25f;
            Render(Path.Combine(outDir, "collapsed.png"), sc, 520, 300, desk1, desk2, c1, c2, c3, c4);

            // 2. Live-activity toasts
            IslandState t1 = Base("night", TW, TH, TR); t1.CollapsedAlpha = 0; t1.ToastAlpha = 1; t1.Toast = new Toast(ToastKind.Camera, "Camera is on", "Teams is using your camera", "");
            IslandState t2 = Base("autumn", TW, TH, TR); t2.CollapsedAlpha = 0; t2.ToastAlpha = 1; t2.Charging = true; t2.Toast = new Toast(ToastKind.Charging, "Charging", "About 1 h 20 min to full", "78%");
            IslandState t3 = Base("evening", TW, TH, TR); t3.CollapsedAlpha = 0; t3.ToastAlpha = 1; t3.Media = Song(art); t3.Toast = new Toast(ToastKind.Music, "Midnight Drive", "Neon Coast \u2022 Spotify", "");
            IslandState t4 = Base("winter", TW, TH, TR); t4.CollapsedAlpha = 0; t4.ToastAlpha = 1; t4.Battery = 12; t4.Toast = new Toast(ToastKind.BatteryLow, "Battery low", "Plug in soon", "12%");
            Render(Path.Combine(outDir, "toasts.png"), sc, 520, 350, desk1, desk2, t1, t2, t3, t4);

            // 3. Expanded card variants
            IslandState e1 = Base("evening", EW, EH, ER); e1.CollapsedAlpha = 0; e1.ExpandedAlpha = 1; e1.Media = Song(art); e1.IsPlaying = true; e1.Level = 0.6f; e1.HoverBtn = Btn.Next;
            Render(Path.Combine(outDir, "expanded.png"), sc, 520, 262, desk1, desk2, e1);

            IslandState e2 = Base("night", EW, EH, ER); e2.CollapsedAlpha = 0; e2.ExpandedAlpha = 1; e2.Battery = -1;
            e2.Media = new MediaSnapshot(); e2.Media.Title = "Lo-fi beats to study to"; e2.Media.Source = "YouTube"; e2.IsPlaying = true; e2.Level = 0.4f;
            e2.LevelHistory = Hist(80, true);
            e2.Privacy = new PrivacySnapshot(); e2.Privacy.Camera = true; e2.Privacy.CameraApp = "Zoom"; e2.Privacy.Microphone = true; e2.Privacy.MicrophoneApp = "Zoom";
            Render(Path.Combine(outDir, "expanded-privacy.png"), sc, 520, 262, desk1, desk2, e2);

            IslandState e3 = Base("day", EW, EH, ER); e3.CollapsedAlpha = 0; e3.ExpandedAlpha = 1; e3.Charging = true; e3.FocusActive = true; e3.FocusLeft = TimeSpan.FromMinutes(12); e3.FocusProgress = 0.5f;
            Render(Path.Combine(outDir, "expanded-day.png"), sc, 520, 262, Color.FromArgb(120, 170, 220), Color.FromArgb(230, 200, 160), e3);

            // 4. Meeting companion and calls
            Meeting mt = new Meeting(); mt.Subject = "Design review"; mt.Start = new DateTime(2026, 3, 2, 10, 30, 0); mt.End = mt.Start.AddMinutes(30);
            mt.JoinUrl = "https://teams.microsoft.com/l/meetup-join/example";
            IslandState m1 = Base("night", CW, CH, CR); m1.Now = mt.Start.AddMinutes(-4); m1.Meeting = mt; m1.MeetingWhen = "in 4 min"; m1.MeetingOnPill = true;
            IslandState m2 = Base("evening", TW, TH, TR); m2.CollapsedAlpha = 0; m2.ToastAlpha = 1; m2.Toast = new Toast(ToastKind.Meeting, "Design review", "Starts in 5 min \u2022 click to join", "");
            IslandState m3 = Base("ocean", CW, CH, CR); m3.CallActive = true; m3.MicMuted = true; m3.MicKnown = true; m3.CallElapsed = TimeSpan.FromSeconds(754); m3.CallApp = "Teams";
            m3.Privacy = new PrivacySnapshot(); m3.Privacy.Microphone = true; m3.Privacy.MicrophoneApp = "Teams";
            IslandState m4 = Base("night", TW, TH, TR); m4.CollapsedAlpha = 0; m4.ToastAlpha = 1; m4.Toast = new Toast(ToastKind.MicMuted, "You're muted", "Click the mic or press Ctrl+Alt+M to unmute", "");
            Render(Path.Combine(outDir, "meetings.png"), sc, 520, 350, desk1, desk2, m1, m2, m3, m4);
            IslandState m5 = Base("night", EW, EH, ER); m5.CollapsedAlpha = 0; m5.ExpandedAlpha = 1; m5.Now = mt.Start.AddMinutes(-4);
            m5.Meeting = mt; m5.MeetingWhen = "in 4 min"; m5.MeetingOnPill = true; m5.MicKnown = true; m5.HoverBtn = Btn.Join;
            Render(Path.Combine(outDir, "expanded-meeting.png"), sc, 520, 262, desk1, desk2, m5);

            // 5. All themes, collapsed
            List<IslandState> all = new List<IslandState>();
            foreach (IslandTheme th in ThemeCatalog.All) { if (th.Id == "auto" || th.Group == "hidden") continue; IslandState s = Base(th.Id, CW, CH, CR); s.Media = Song(art); s.IsPlaying = true; s.Level = 0.5f; all.Add(s); }
            Render(Path.Combine(outDir, "themes.png"), sc, 520, 26 + all.Count * 68, desk1, desk2, all.ToArray());
        }
    }
}
