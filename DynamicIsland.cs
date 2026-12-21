/* WinIsland — iOS-Style Dynamic Island for Windows 10/11
   Standalone ultra-lightweight native app — zero server, zero browser, zero internet,
   zero PowerShell spawns, near 0.0% idle CPU.
   - 13 Themes:
       Auto (follows clock: Morning -> Day -> Afternoon -> Evening -> Night)
       Time of Day: Morning, Day (frosted light), Afternoon, Evening, Night
       Seasons: Summer (sun), Winter (snow), Spring (petals), Autumn (leaves)
       Classic: Obsidian, Ocean, Neon
   - Soft feathered radial glows + crisp subtle vector motif per theme (sun, snow, moon+stars, clouds, waves, petals, leaves).
   - Native Settings dialog with Reset to Default button.
   - Live Play/Pause icon sync via native Windows Core Audio meter.
   - Zero-spawn Win32 media title detection + Show/Hide Title (Ctrl+Alt+T) & Show/Hide Island (Ctrl+Alt+I).
*/

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace StandaloneIsland
{
    static class Gfx
    {
        public static GraphicsPath PillPath(float x, float y, float w, float h, float r)
        {
            GraphicsPath gp = new GraphicsPath();
            float d = Math.Min(Math.Min(w, h), r * 2f);
            if (d <= 0.5f) { gp.AddRectangle(new RectangleF(x, y, w, h)); return gp; }
            gp.AddArc(x, y, d, d, 180, 90);
            gp.AddArc(x + w - d, y, d, d, 270, 90);
            gp.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            gp.AddArc(x, y + h - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        public static void RadialGlow(Graphics g, float cx, float cy, float rx, float ry, Color centerColor, int alpha)
        {
            if (alpha <= 0) return;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - rx, cy - ry, rx * 2f, ry * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterPoint = new PointF(cx, cy);
                    pgb.CenterColor = Color.FromArgb(Math.Min(255, alpha), centerColor);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, centerColor) };
                    g.FillPath(pgb, gp);
                }
            }
        }

        // Crisp subtle theme vector icons (sun, snow, moon, cloud, petal, leaf, wave, bolt)
        public static void DrawSun(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            using (Brush b = new SolidBrush(Color.FromArgb(alpha, col)))
            using (Pen p = new Pen(Color.FromArgb(alpha, col), Math.Max(1.0f, r * 0.2f)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.FillEllipse(b, cx - r * 0.55f, cy - r * 0.55f, r * 1.1f, r * 1.1f);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4.0;
                    g.DrawLine(p,
                        cx + (float)Math.Cos(a) * r * 0.8f, cy + (float)Math.Sin(a) * r * 0.8f,
                        cx + (float)Math.Cos(a) * r * 1.25f, cy + (float)Math.Sin(a) * r * 1.25f);
                }
            }
        }

        public static void DrawSnowflake(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            using (Pen p = new Pen(Color.FromArgb(alpha, col), Math.Max(1.0f, r * 0.16f)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++)
                {
                    double a = i * Math.PI / 3.0;
                    float dx = (float)Math.Cos(a) * r, dy = (float)Math.Sin(a) * r;
                    g.DrawLine(p, cx - dx, cy - dy, cx + dx, cy + dy);
                    // Tiny V-branch on each tip
                    if (r >= 4f)
                    {
                        float tx = cx + dx * 0.62f, ty = cy + dy * 0.62f;
                        float br = r * 0.28f;
                        g.DrawLine(p, tx, ty, tx + (float)Math.Cos(a + 0.8) * br, ty + (float)Math.Sin(a + 0.8) * br);
                        g.DrawLine(p, tx, ty, tx + (float)Math.Cos(a - 0.8) * br, ty + (float)Math.Sin(a - 0.8) * br);
                        float tx2 = cx - dx * 0.62f, ty2 = cy - dy * 0.62f;
                        g.DrawLine(p, tx2, ty2, tx2 - (float)Math.Cos(a + 0.8) * br, ty2 - (float)Math.Sin(a + 0.8) * br);
                        g.DrawLine(p, tx2, ty2, tx2 - (float)Math.Cos(a - 0.8) * br, ty2 - (float)Math.Sin(a - 0.8) * br);
                    }
                }
            }
        }

        public static void DrawCrescentMoon(Graphics g, float cx, float cy, float r, Color col, Color cutColor, int alpha)
        {
            using (Brush mb = new SolidBrush(Color.FromArgb(alpha, col)))
                g.FillEllipse(mb, cx - r, cy - r, r * 2f, r * 2f);
            using (Brush cb = new SolidBrush(cutColor))
                g.FillEllipse(cb, cx - r * 0.35f, cy - r * 1.15f, r * 1.9f, r * 1.9f);
        }

        public static void DrawCloud(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            using (Brush b = new SolidBrush(Color.FromArgb(alpha, col)))
            {
                g.FillEllipse(b, cx - r * 1.1f, cy - r * 0.3f, r * 1.0f, r * 0.85f);
                g.FillEllipse(b, cx - r * 0.55f, cy - r * 0.72f, r * 1.15f, r * 1.15f);
                g.FillEllipse(b, cx + r * 0.15f, cy - r * 0.28f, r * 0.95f, r * 0.82f);
                g.FillRectangle(b, cx - r * 0.65f, cy + r * 0.12f, r * 1.3f, r * 0.42f);
            }
        }

        public static void DrawLeaf(Graphics g, float cx, float cy, float r, float angleDeg, Color col, int alpha)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(angleDeg);
            using (GraphicsPath lp = new GraphicsPath())
            {
                lp.AddBezier(0, -r, r * 0.85f, -r * 0.3f, r * 0.7f, r * 0.6f, 0, r);
                lp.AddBezier(0, r, -r * 0.7f, r * 0.6f, -r * 0.85f, -r * 0.3f, 0, -r);
                using (Brush b = new SolidBrush(Color.FromArgb(alpha, col)))
                    g.FillPath(b, lp);
            }
            using (Pen vp = new Pen(Color.FromArgb(alpha, 255, 240, 220), 0.9f))
                g.DrawLine(vp, 0, -r * 0.65f, 0, r * 0.85f);
            g.Restore(st);
        }

        public static void DrawThemeMotif(Graphics g, IslandTheme theme, float cx, float cy, float r, int alpha, Color cutBg)
        {
            switch (theme.Id)
            {
                case "summer":
                    DrawSun(g, cx, cy, r, Color.FromArgb(255, 214, 70), alpha);
                    break;
                case "winter":
                    DrawSnowflake(g, cx, cy, r * 1.05f, Color.FromArgb(200, 240, 255), alpha);
                    break;
                case "morning":
                    using (Pen h = new Pen(Color.FromArgb(alpha, Color.FromArgb(253, 186, 116)), 1.2f))
                        g.DrawLine(h, cx - r * 1.3f, cy + r * 0.35f, cx + r * 1.3f, cy + r * 0.35f);
                    using (Brush b = new SolidBrush(Color.FromArgb(alpha, Color.FromArgb(253, 186, 116))))
                        g.FillPie(b, cx - r * 0.8f, cy - r * 0.45f, r * 1.6f, r * 1.6f, 180, 180);
                    break;
                case "day":
                    DrawSun(g, cx - r * 0.35f, cy - r * 0.3f, r * 0.55f, Color.FromArgb(245, 158, 11), alpha);
                    DrawCloud(g, cx + r * 0.12f, cy + r * 0.18f, r * 0.72f, Color.FromArgb(255, 255, 255), alpha);
                    break;
                case "afternoon":
                    DrawSun(g, cx, cy - r * 0.15f, r * 0.88f, Color.FromArgb(251, 191, 36), alpha);
                    DrawCloud(g, cx + r * 0.38f, cy + r * 0.35f, r * 0.55f, Color.FromArgb(255, 237, 213), (int)(alpha * 0.85f));
                    break;
                case "evening":
                    using (Pen h = new Pen(Color.FromArgb(alpha, Color.FromArgb(244, 114, 182)), 1.2f))
                        g.DrawLine(h, cx - r * 1.3f, cy + r * 0.32f, cx + r * 1.3f, cy + r * 0.32f);
                    using (LinearGradientBrush gb = new LinearGradientBrush(new RectangleF(cx - r, cy - r * 0.5f, r * 2, r * 1.6f), Color.FromArgb(alpha, 251, 146, 60), Color.FromArgb(alpha, 232, 121, 249), 90f))
                        g.FillPie(gb, cx - r * 0.8f, cy - r * 0.45f, r * 1.6f, r * 1.6f, 180, 180);
                    break;
                case "night":
                    DrawCrescentMoon(g, cx, cy, r * 0.82f, Color.FromArgb(224, 231, 255), cutBg, alpha);
                    using (Brush sb = new SolidBrush(Color.FromArgb(alpha, 224, 231, 255)))
                    {
                        g.FillEllipse(sb, cx + r * 0.85f, cy - r * 0.7f, 2.2f, 2.2f);
                        g.FillEllipse(sb, cx + r * 0.45f, cy - r * 0.2f, 1.6f, 1.6f);
                    }
                    break;
                case "spring":
                    for (int i = 0; i < 5; i++)
                    {
                        double a = i * (2 * Math.PI / 5.0);
                        using (Brush pb = new SolidBrush(Color.FromArgb(alpha, 249, 168, 212)))
                            g.FillEllipse(pb, cx + (float)Math.Cos(a) * r * 0.48f - r * 0.28f, cy + (float)Math.Sin(a) * r * 0.48f - r * 0.28f, r * 0.56f, r * 0.56f);
                    }
                    using (Brush cb = new SolidBrush(Color.FromArgb(alpha, 253, 224, 71)))
                        g.FillEllipse(cb, cx - r * 0.22f, cy - r * 0.22f, r * 0.44f, r * 0.44f);
                    break;
                case "autumn":
                    DrawLeaf(g, cx, cy, r * 0.9f, 24f, Color.FromArgb(249, 115, 22), alpha);
                    break;
                case "ocean":
                    using (Pen wp = new Pen(Color.FromArgb(alpha, 45, 212, 191), 1.3f))
                    {
                        g.DrawArc(wp, cx - r, cy - r * 0.35f, r, r * 0.7f, 200, 140);
                        g.DrawArc(wp, cx, cy - r * 0.35f, r, r * 0.7f, 20, 140);
                        g.DrawArc(wp, cx - r * 0.8f, cy + r * 0.1f, r, r * 0.6f, 200, 140);
                    }
                    break;
                case "neon":
                    using (Brush nb = new SolidBrush(Color.FromArgb(alpha, 34, 211, 238)))
                        g.FillPolygon(nb, new PointF[] {
                            new PointF(cx + r * 0.15f, cy - r), new PointF(cx - r * 0.55f, cy + r * 0.08f),
                            new PointF(cx, cy + r * 0.08f), new PointF(cx - r * 0.18f, cy + r),
                            new PointF(cx + r * 0.55f, cy - r * 0.12f), new PointF(cx, cy - r * 0.12f)
                        });
                    break;
            }
        }
    }

    // Zero-spawn native Windows Core Audio meter for real Play/Pause sync
    static class AudioSync
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumeratorCom { }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate([MarshalAs(UnmanagedType.LPStruct)] Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float pfPeak);
        }

        private static IAudioMeterInformation meter;
        private static bool initFailed;

        public static float GetPeak()
        {
            if (initFailed) return -1f;
            try
            {
                if (meter == null)
                {
                    IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                    IMMDevice dev;
                    if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) { initFailed = true; return -1f; }
                    object obj;
                    if (dev.Activate(new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), 23, IntPtr.Zero, out obj) != 0 || obj == null)
                    { initFailed = true; return -1f; }
                    meter = (IAudioMeterInformation)obj;
                }
                float peak = 0f;
                if (meter.GetPeakValue(out peak) != 0) { meter = null; return -1f; }
                return peak;
            }
            catch { meter = null; return -1f; }
        }
    }

    class IslandTheme
    {
        public string Id, Name, Tag, Group;
        public bool IsLight;
        public Color BgTop, BgBot, BorderRgb, Accent1, Accent2, DownColor, UpColor, TextPrimary, TextSecondary, TextFooter, GlowColor;
    }

    static class ThemeCatalog
    {
        public static readonly IslandTheme[] All = new IslandTheme[]
        {
            new IslandTheme {
                Id = "auto", Name = "Auto", Tag = "Follows PC clock", Group = "auto",
                BgTop = Color.FromArgb(20, 24, 38), BgBot = Color.FromArgb(8, 10, 16),
                BorderRgb = Color.FromArgb(165, 195, 255),
                Accent1 = Color.FromArgb(96, 165, 250), Accent2 = Color.FromArgb(251, 191, 36),
                DownColor = Color.FromArgb(74, 222, 128), UpColor = Color.FromArgb(251, 191, 36),
                TextPrimary = Color.FromArgb(245, 247, 252), TextSecondary = Color.FromArgb(160, 170, 192), TextFooter = Color.FromArgb(118, 128, 148),
                GlowColor = Color.FromArgb(96, 165, 250)
            },
            // Time of Day (5)
            new IslandTheme {
                Id = "morning", Name = "Morning", Tag = "5–11 AM", Group = "time",
                BgTop = Color.FromArgb(30, 38, 60), BgBot = Color.FromArgb(14, 18, 30),
                BorderRgb = Color.FromArgb(253, 210, 168),
                Accent1 = Color.FromArgb(253, 186, 116), Accent2 = Color.FromArgb(125, 211, 252),
                DownColor = Color.FromArgb(125, 211, 252), UpColor = Color.FromArgb(253, 186, 116),
                TextPrimary = Color.FromArgb(255, 249, 242), TextSecondary = Color.FromArgb(196, 198, 216), TextFooter = Color.FromArgb(144, 150, 174),
                GlowColor = Color.FromArgb(253, 186, 116)
            },
            new IslandTheme {
                Id = "day", Name = "Day", Tag = "11 AM–2 PM", Group = "time", IsLight = true,
                BgTop = Color.FromArgb(244, 248, 254), BgBot = Color.FromArgb(222, 232, 246),
                BorderRgb = Color.FromArgb(110, 134, 166),
                Accent1 = Color.FromArgb(14, 165, 233), Accent2 = Color.FromArgb(16, 185, 129),
                DownColor = Color.FromArgb(5, 150, 105), UpColor = Color.FromArgb(217, 119, 6),
                TextPrimary = Color.FromArgb(18, 24, 38), TextSecondary = Color.FromArgb(74, 85, 104), TextFooter = Color.FromArgb(100, 116, 139),
                GlowColor = Color.FromArgb(56, 189, 248)
            },
            new IslandTheme {
                Id = "afternoon", Name = "Afternoon", Tag = "2–5 PM", Group = "time",
                BgTop = Color.FromArgb(36, 44, 62), BgBot = Color.FromArgb(28, 24, 20),
                BorderRgb = Color.FromArgb(253, 212, 128),
                Accent1 = Color.FromArgb(251, 191, 36), Accent2 = Color.FromArgb(56, 189, 248),
                DownColor = Color.FromArgb(125, 211, 252), UpColor = Color.FromArgb(251, 191, 36),
                TextPrimary = Color.FromArgb(255, 249, 236), TextSecondary = Color.FromArgb(210, 196, 174), TextFooter = Color.FromArgb(164, 150, 130),
                GlowColor = Color.FromArgb(251, 191, 36)
            },
            new IslandTheme {
                Id = "evening", Name = "Evening", Tag = "5–9 PM", Group = "time",
                BgTop = Color.FromArgb(46, 22, 46), BgBot = Color.FromArgb(18, 10, 24),
                BorderRgb = Color.FromArgb(251, 168, 132),
                Accent1 = Color.FromArgb(251, 146, 60), Accent2 = Color.FromArgb(232, 121, 249),
                DownColor = Color.FromArgb(253, 186, 116), UpColor = Color.FromArgb(244, 114, 182),
                TextPrimary = Color.FromArgb(255, 244, 246), TextSecondary = Color.FromArgb(214, 172, 194), TextFooter = Color.FromArgb(166, 128, 152),
                GlowColor = Color.FromArgb(251, 146, 60)
            },
            new IslandTheme {
                Id = "night", Name = "Night", Tag = "9 PM–5 AM", Group = "time",
                BgTop = Color.FromArgb(10, 14, 30), BgBot = Color.FromArgb(4, 5, 12),
                BorderRgb = Color.FromArgb(148, 163, 218),
                Accent1 = Color.FromArgb(129, 140, 248), Accent2 = Color.FromArgb(56, 189, 248),
                DownColor = Color.FromArgb(125, 211, 252), UpColor = Color.FromArgb(167, 139, 250),
                TextPrimary = Color.FromArgb(238, 242, 255), TextSecondary = Color.FromArgb(148, 163, 200), TextFooter = Color.FromArgb(104, 118, 156),
                GlowColor = Color.FromArgb(129, 140, 248)
            },
            // Seasons (4)
            new IslandTheme {
                Id = "summer", Name = "Summer", Tag = "Sunny Glow", Group = "season",
                BgTop = Color.FromArgb(48, 28, 12), BgBot = Color.FromArgb(18, 10, 4),
                BorderRgb = Color.FromArgb(255, 204, 102),
                Accent1 = Color.FromArgb(255, 184, 0), Accent2 = Color.FromArgb(255, 94, 58),
                DownColor = Color.FromArgb(255, 209, 71), UpColor = Color.FromArgb(255, 122, 84),
                TextPrimary = Color.FromArgb(255, 248, 234), TextSecondary = Color.FromArgb(218, 182, 136), TextFooter = Color.FromArgb(174, 138, 96),
                GlowColor = Color.FromArgb(255, 184, 0)
            },
            new IslandTheme {
                Id = "winter", Name = "Winter", Tag = "Snow & Frost", Group = "season",
                BgTop = Color.FromArgb(14, 34, 56), BgBot = Color.FromArgb(6, 14, 24),
                BorderRgb = Color.FromArgb(148, 224, 255),
                Accent1 = Color.FromArgb(103, 232, 249), Accent2 = Color.FromArgb(96, 165, 250),
                DownColor = Color.FromArgb(103, 232, 249), UpColor = Color.FromArgb(186, 230, 253),
                TextPrimary = Color.FromArgb(240, 249, 255), TextSecondary = Color.FromArgb(148, 197, 226), TextFooter = Color.FromArgb(116, 160, 192),
                GlowColor = Color.FromArgb(103, 232, 249)
            },
            new IslandTheme {
                Id = "spring", Name = "Spring", Tag = "Sakura Bloom", Group = "season",
                BgTop = Color.FromArgb(40, 18, 38), BgBot = Color.FromArgb(14, 12, 20),
                BorderRgb = Color.FromArgb(249, 168, 212),
                Accent1 = Color.FromArgb(244, 114, 182), Accent2 = Color.FromArgb(74, 222, 128),
                DownColor = Color.FromArgb(110, 231, 183), UpColor = Color.FromArgb(249, 168, 212),
                TextPrimary = Color.FromArgb(253, 242, 248), TextSecondary = Color.FromArgb(216, 164, 194), TextFooter = Color.FromArgb(172, 128, 158),
                GlowColor = Color.FromArgb(244, 114, 182)
            },
            new IslandTheme {
                Id = "autumn", Name = "Autumn", Tag = "Maple Leaves", Group = "season",
                BgTop = Color.FromArgb(44, 20, 12), BgBot = Color.FromArgb(16, 8, 5),
                BorderRgb = Color.FromArgb(251, 146, 60),
                Accent1 = Color.FromArgb(249, 115, 22), Accent2 = Color.FromArgb(234, 179, 8),
                DownColor = Color.FromArgb(250, 204, 21), UpColor = Color.FromArgb(251, 113, 66),
                TextPrimary = Color.FromArgb(255, 244, 230), TextSecondary = Color.FromArgb(214, 165, 130), TextFooter = Color.FromArgb(168, 122, 92),
                GlowColor = Color.FromArgb(249, 115, 22)
            },
            // Classic & Modern (3)
            new IslandTheme {
                Id = "obsidian", Name = "Obsidian", Tag = "Classic iOS", Group = "classic",
                BgTop = Color.FromArgb(16, 16, 22), BgBot = Color.FromArgb(4, 4, 6),
                BorderRgb = Color.FromArgb(255, 255, 255),
                Accent1 = Color.FromArgb(48, 209, 88), Accent2 = Color.FromArgb(10, 132, 255),
                DownColor = Color.FromArgb(48, 209, 88), UpColor = Color.FromArgb(255, 159, 10),
                TextPrimary = Color.FromArgb(245, 245, 247), TextSecondary = Color.FromArgb(152, 152, 157), TextFooter = Color.FromArgb(118, 118, 124),
                GlowColor = Color.FromArgb(48, 209, 88)
            },
            new IslandTheme {
                Id = "ocean", Name = "Ocean", Tag = "Deep Waves", Group = "classic",
                BgTop = Color.FromArgb(8, 32, 46), BgBot = Color.FromArgb(3, 12, 20),
                BorderRgb = Color.FromArgb(94, 234, 212),
                Accent1 = Color.FromArgb(20, 184, 166), Accent2 = Color.FromArgb(56, 189, 248),
                DownColor = Color.FromArgb(45, 212, 191), UpColor = Color.FromArgb(125, 211, 252),
                TextPrimary = Color.FromArgb(236, 254, 255), TextSecondary = Color.FromArgb(142, 198, 210), TextFooter = Color.FromArgb(102, 152, 168),
                GlowColor = Color.FromArgb(20, 184, 166)
            },
            new IslandTheme {
                Id = "neon", Name = "Neon", Tag = "Cyber Glow", Group = "classic",
                BgTop = Color.FromArgb(26, 12, 46), BgBot = Color.FromArgb(8, 4, 16),
                BorderRgb = Color.FromArgb(192, 132, 252),
                Accent1 = Color.FromArgb(34, 211, 238), Accent2 = Color.FromArgb(232, 121, 249),
                DownColor = Color.FromArgb(34, 211, 238), UpColor = Color.FromArgb(244, 114, 182),
                TextPrimary = Color.FromArgb(245, 240, 255), TextSecondary = Color.FromArgb(182, 156, 220), TextFooter = Color.FromArgb(142, 118, 178),
                GlowColor = Color.FromArgb(232, 121, 249)
            }
        };

        public static IslandTheme FindById(string id)
        {
            foreach (IslandTheme t in All)
                if (t.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase)) return t;
            return All[0];
        }

        public static IslandTheme Resolve(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                int hr = DateTime.Now.Hour;
                if (hr >= 5 && hr < 11) return FindById("morning");
                if (hr >= 11 && hr < 14) return FindById("day");
                if (hr >= 14 && hr < 17) return FindById("afternoon");
                if (hr >= 17 && hr < 21) return FindById("evening");
                return FindById("night");
            }
            return FindById(id);
        }
    }

    class AppPrefs
    {
        public string ThemeId = "auto";
        public bool ShowTitle = true;
        public int OpacityPct = 100;
        public string Position = "top-center";

        public void ResetToDefaults()
        {
            ThemeId = "auto";
            ShowTitle = true;
            OpacityPct = 100;
            Position = "top-center";
            Save();
        }

        static string PrefPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinIsland", "settings.ini"); }
        }

        public static AppPrefs Load()
        {
            AppPrefs p = new AppPrefs();
            try
            {
                if (!File.Exists(PrefPath)) return p;
                foreach (string line in File.ReadAllLines(PrefPath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    if (k == "theme") p.ThemeId = ThemeCatalog.FindById(v).Id;
                    else if (k == "showTitle") p.ShowTitle = v != "0";
                    else if (k == "opacity") { int op; if (int.TryParse(v, out op)) p.OpacityPct = Math.Max(55, Math.Min(100, op)); }
                    else if (k == "position" && (v == "top-center" || v == "top-left" || v == "top-right" || v == "bottom-center")) p.Position = v;
                }
            }
            catch { }
            return p;
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(PrefPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllLines(PrefPath, new string[] {
                    "theme=" + ThemeId,
                    "showTitle=" + (ShowTitle ? "1" : "0"),
                    "opacity=" + OpacityPct,
                    "position=" + Position
                });
            }
            catch { }
        }
    }

    class ThemeSwatchPanel : Control
    {
        public IslandTheme ThemeData;
        public bool Selected;
        public bool WideBanner;
        private bool hovering;

        public ThemeSwatchPanel(IslandTheme t, bool selected, int w, int h, bool wide)
        {
            ThemeData = t; Selected = selected; WideBanner = wide;
            Size = new Size(w, h);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            MouseEnter += (s, e) => { hovering = true; Invalidate(); };
            MouseLeave += (s, e) => { hovering = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.FromArgb(18, 20, 26));

            IslandTheme rt = ThemeData.Id == "auto" ? ThemeCatalog.Resolve("auto") : ThemeData;
            using (GraphicsPath card = Gfx.PillPath(1, 1, Width - 3, Height - 3, 11))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(ClientRectangle, rt.BgTop, rt.BgBot, 90f))
                    g.FillPath(bg, card);
                g.SetClip(card);
                Gfx.RadialGlow(g, Width - 18, Height / 2f, 44, 34, rt.GlowColor, rt.IsLight ? 45 : 46);
                g.ResetClip();
                Color bc = Selected ? rt.Accent1 : (hovering ? Color.FromArgb(160, rt.BorderRgb) : Color.FromArgb(62, rt.BorderRgb));
                using (Pen p = new Pen(bc, Selected ? 2.1f : 1f)) g.DrawPath(p, card);
            }

            if (WideBanner)
            {
                Gfx.DrawThemeMotif(g, rt, 28, Height / 2f, 11f, 235, rt.BgTop);
                using (Font fn = new Font("Segoe UI Semibold", 9.6f))
                using (Font ft = new Font("Segoe UI", 8.0f))
                using (Brush bp = new SolidBrush(rt.TextPrimary))
                using (Brush bs = new SolidBrush(rt.TextSecondary))
                {
                    g.DrawString("Auto — Follow Time of Day", fn, bp, 52, 8);
                    g.DrawString("Morning → Day → Afternoon → Evening → Night  •  Now: " + rt.Name, ft, bs, 52, 27);
                }
                using (Brush bd = new SolidBrush(Selected ? rt.Accent1 : Color.FromArgb(75, rt.TextSecondary)))
                    g.FillEllipse(bd, Width - 28, Height / 2f - 6, 12, 12);
                if (Selected)
                    using (Pen bp = new Pen(rt.TextPrimary, 1.8f))
                        g.DrawLines(bp, new PointF[] { new PointF(Width - 25, Height / 2f), new PointF(Width - 22.5f, Height / 2f + 2.5f), new PointF(Width - 18.5f, Height / 2f - 2.5f) });
                return;
            }

            // Accent gradient bar + mini motif icon on right
            using (GraphicsPath bar = Gfx.PillPath(9, 10, Width - 18, 4, 2))
            using (LinearGradientBrush gb = new LinearGradientBrush(new Rectangle(9, 10, Width - 18, 4), rt.Accent1, rt.Accent2, 0f))
                g.FillPath(gb, bar);

            Gfx.DrawThemeMotif(g, rt, Width - 18, 36, 7.5f, 215, rt.BgBot);

            using (Font fn = new Font("Segoe UI Semibold", 8.5f))
            using (Font ft = new Font("Segoe UI", 6.9f))
            using (Brush bp = new SolidBrush(rt.TextPrimary))
            using (Brush bs = new SolidBrush(rt.TextSecondary))
            {
                g.DrawString(ThemeData.Name, fn, bp, 8, 22);
                g.DrawString(ThemeData.Tag, ft, bs, 8, 40);
            }
        }
    }

    class SettingsForm : Form
    {
        private AppPrefs prefs;
        private Action onApply;
        private Action onResetPos;
        private ThemeSwatchPanel[] swatches;
        private CheckBox chkTitle;
        private ComboBox cmbPos;
        private TrackBar tbOp;
        private Label lblOpVal;
        private static readonly string[] PosKeys = new string[] { "top-center", "top-left", "top-right", "bottom-center" };

        public SettingsForm(AppPrefs prefs, Action onApply, Action onResetPos)
        {
            this.prefs = prefs; this.onApply = onApply; this.onResetPos = onResetPos;

            AutoScaleMode = AutoScaleMode.Font;
            Text = "WinIsland Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(18, 20, 26);
            ForeColor = Color.FromArgb(245, 245, 247);
            Font = new Font("Segoe UI", 9.0f);
            TopMost = true;

            int pad = 22, innerW = 546, gap = 10;
            int totalW = pad * 2 + innerW;
            ClientSize = new Size(totalW, 512);

            Controls.Add(new Label { Text = "WinIsland Settings", Font = new Font("Segoe UI Semibold", 14f), Location = new Point(pad, 14), AutoSize = true });
            Controls.Add(new Label { Text = "Pick Auto for live Morning/Day/Afternoon/Evening/Night themes, or choose a season.", ForeColor = Color.FromArgb(152, 158, 174), Font = new Font("Segoe UI", 8.2f), Location = new Point(pad + 1, 44), AutoSize = true });

            var list = new System.Collections.Generic.List<ThemeSwatchPanel>();

            // Featured Auto Banner
            ThemeSwatchPanel autoSw = new ThemeSwatchPanel(ThemeCatalog.All[0], prefs.ThemeId == "auto", innerW, 50, true) { Location = new Point(pad, 72) };
            autoSw.Click += (s, e) => SelectTheme("auto");
            list.Add(autoSw); Controls.Add(autoSw);

            // Section: Time of Day (5 cards)
            Controls.Add(MakeSectionLabel("TIME OF DAY", pad, 134));
            int tw = (innerW - gap * 4) / 5;
            for (int i = 0; i < 5; i++)
            {
                IslandTheme t = ThemeCatalog.All[1 + i];
                ThemeSwatchPanel sw = new ThemeSwatchPanel(t, prefs.ThemeId == t.Id, tw, 62, false) { Location = new Point(pad + i * (tw + gap), 153) };
                string tid = t.Id;
                sw.Click += (s, e) => SelectTheme(tid);
                list.Add(sw); Controls.Add(sw);
            }

            // Section: Seasons (4 cards with sun / snow / petals / leaves)
            Controls.Add(MakeSectionLabel("SEASONS", pad, 227));
            int sew = (innerW - gap * 3) / 4;
            for (int i = 0; i < 4; i++)
            {
                IslandTheme t = ThemeCatalog.All[6 + i];
                ThemeSwatchPanel sw = new ThemeSwatchPanel(t, prefs.ThemeId == t.Id, sew, 62, false) { Location = new Point(pad + i * (sew + gap), 246) };
                string tid = t.Id;
                sw.Click += (s, e) => SelectTheme(tid);
                list.Add(sw); Controls.Add(sw);
            }

            // Section: Classic & Modern (3 cards)
            Controls.Add(MakeSectionLabel("CLASSIC & MODERN", pad, 320));
            int cw = (innerW - gap * 2) / 3;
            for (int i = 0; i < 3; i++)
            {
                IslandTheme t = ThemeCatalog.All[10 + i];
                ThemeSwatchPanel sw = new ThemeSwatchPanel(t, prefs.ThemeId == t.Id, cw, 62, false) { Location = new Point(pad + i * (cw + gap), 339) };
                string tid = t.Id;
                sw.Click += (s, e) => SelectTheme(tid);
                list.Add(sw); Controls.Add(sw);
            }
            swatches = list.ToArray();

            Controls.Add(new Panel { BackColor = Color.FromArgb(40, 44, 56), Location = new Point(pad, 416), Size = new Size(innerW, 1) });

            // Controls row A
            chkTitle = new CheckBox { Text = "Show playing title (Ctrl+Alt+T)", Checked = prefs.ShowTitle, Location = new Point(pad, 429), AutoSize = true, ForeColor = Color.FromArgb(235, 238, 244) };
            chkTitle.CheckedChanged += (s, e) => { prefs.ShowTitle = chkTitle.Checked; prefs.Save(); if (onApply != null) onApply(); };
            Controls.Add(chkTitle);

            Controls.Add(new Label { Text = "Position:", Location = new Point(totalW - pad - 196, 431), AutoSize = true, ForeColor = Color.FromArgb(196, 202, 214) });
            cmbPos = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(totalW - pad - 126, 427), Width = 126, BackColor = Color.FromArgb(28, 32, 42), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            cmbPos.Items.AddRange(new object[] { "Top Center", "Top Left", "Top Right", "Bottom Center" });
            int pIdx = Array.IndexOf(PosKeys, prefs.Position);
            cmbPos.SelectedIndex = pIdx >= 0 ? pIdx : 0;
            cmbPos.SelectedIndexChanged += (s, e) => { prefs.Position = PosKeys[cmbPos.SelectedIndex]; prefs.Save(); if (onResetPos != null) onResetPos(); };
            Controls.Add(cmbPos);

            // Controls row B: Opacity + Action Buttons
            Controls.Add(new Label { Text = "Opacity", Location = new Point(pad, 468), AutoSize = true, ForeColor = Color.FromArgb(196, 202, 214) });
            lblOpVal = new Label { Text = prefs.OpacityPct + "%", Location = new Point(pad + 60, 468), AutoSize = true, ForeColor = Color.FromArgb(56, 189, 248), Font = new Font("Segoe UI Semibold", 9.0f) };
            Controls.Add(lblOpVal);
            tbOp = new TrackBar { Minimum = 55, Maximum = 100, Value = Math.Max(55, Math.Min(100, prefs.OpacityPct)), TickStyle = TickStyle.None, Location = new Point(pad + 108, 463), Size = new Size(134, 28), BackColor = Color.FromArgb(18, 20, 26) };
            tbOp.Scroll += (s, e) => { prefs.OpacityPct = tbOp.Value; lblOpVal.Text = prefs.OpacityPct + "%"; prefs.Save(); if (onApply != null) onApply(); };
            Controls.Add(tbOp);

            Button btnDefault = new Button { Text = "Reset Default", Location = new Point(totalW - pad - 302, 463), Size = new Size(102, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 30, 34), ForeColor = Color.FromArgb(255, 190, 190), Cursor = Cursors.Hand };
            btnDefault.FlatAppearance.BorderColor = Color.FromArgb(98, 56, 64);
            btnDefault.Click += (s, e) =>
            {
                prefs.ResetToDefaults();
                foreach (ThemeSwatchPanel item in swatches) { item.Selected = item.ThemeData.Id == prefs.ThemeId; item.Invalidate(); }
                chkTitle.Checked = prefs.ShowTitle;
                tbOp.Value = prefs.OpacityPct;
                lblOpVal.Text = prefs.OpacityPct + "%";
                cmbPos.SelectedIndex = 0;
                if (onApply != null) onApply();
                if (onResetPos != null) onResetPos();
            };
            Controls.Add(btnDefault);

            Button btnResetPos = new Button { Text = "Center Pill", Location = new Point(totalW - pad - 192, 463), Size = new Size(92, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 34, 46), ForeColor = Color.White, Cursor = Cursors.Hand };
            btnResetPos.FlatAppearance.BorderColor = Color.FromArgb(62, 68, 86);
            btnResetPos.Click += (s, e) => { if (onResetPos != null) onResetPos(); };
            Controls.Add(btnResetPos);

            Button btnDone = new Button { Text = "Done", Location = new Point(totalW - pad - 92, 463), Size = new Size(92, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(10, 132, 255), ForeColor = Color.White, Cursor = Cursors.Hand };
            btnDone.FlatAppearance.BorderSize = 0;
            btnDone.Click += (s, e) => Close();
            Controls.Add(btnDone);
        }

        static Label MakeSectionLabel(string text, int x, int y)
        {
            return new Label { Text = text, ForeColor = Color.FromArgb(120, 128, 148), Font = new Font("Segoe UI Semibold", 7.4f), Location = new Point(x, y), AutoSize = true };
        }

        void SelectTheme(string id)
        {
            prefs.ThemeId = id;
            foreach (ThemeSwatchPanel item in swatches) { item.Selected = item.ThemeData.Id == id; item.Invalidate(); }
            prefs.Save();
            if (onApply != null) onApply();
        }
    }

    class IslandForm : Form
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MEMORYSTATUSEX { public uint dwLength, dwMemoryLoad; public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual; }
        [StructLayout(LayoutKind.Sequential)]
        struct FILETIME { public uint Low, High; }
        delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int cx, int cy);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);
        [DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hWnd);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX ms);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const int WS_EX_TOOLWINDOW = 0x00000080, WS_EX_NOACTIVATE = 0x08000000, WM_HOTKEY = 0x0312;
        const int HOTKEY_ID = 9001, HOTKEY_TITLE_ID = 9002;
        const uint MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, VK_I = 0x49, VK_T = 0x54;

        private const float ColW = 352f, ColH = 36f, ColR = 18f;
        private const float ExpW = 432f, ExpH = 158f, ExpR = 30f;

        private AppPrefs prefs;
        private IslandTheme theme;
        private string lastResolvedId = "";
        private SettingsForm settingsDialog;

        private bool expanded = false, isShown = true, hovered = false, isPlaying = false, dragging = false, movedManually = false;
        private int hoverBtn = -1, silentTicks = 0;
        private DateTime manualToggleUntil = DateTime.MinValue;
        private float animT = 0f, curW = ColW, curH = ColH, curR = ColR, pulsePhase = 0f, barFill = 0.08f, cpuPct = 0f;
        private Point dragStart;
        private long lastRx = -1, lastTx = -1;
        private DateTime lastNetSample = DateTime.MinValue;
        private double downBps = 0, upBps = 0;
        private ulong lastIdle = 0, lastKern = 0, lastUser = 0;
        private uint ramPct = 0;
        private string mediaTitle = "", mediaSub = "";
        private bool mediaActive = false;

        private System.Windows.Forms.Timer animTimer, dataTimer;
        private ContextMenuStrip pillMenu, trayMenu;
        private NotifyIcon trayIcon;
        private ToolStripMenuItem trayShowItem, trayTitleItem, pillTitleItem, pillExpandItem;

        public IslandForm()
        {
            prefs = AppPrefs.Load();
            theme = ThemeCatalog.Resolve(prefs.ThemeId);
            lastResolvedId = theme.Id;

            Text = "WinIsland";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false; TopMost = true; DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual; Cursor = Cursors.Hand;
            BackColor = theme.BgBot; Opacity = prefs.OpacityPct / 100.0;

            pillMenu = new ContextMenuStrip { Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors()), ForeColor = Color.White };
            pillMenu.Items.Add("Settings & Themes...", null, (s, e) => OpenSettings());
            pillTitleItem = new ToolStripMenuItem(TitleMenuLabel(), null, (s, e) => SetTitleVisible(!prefs.ShowTitle));
            pillMenu.Items.Add(pillTitleItem);
            pillExpandItem = new ToolStripMenuItem("Expand", null, (s, e) => ToggleExpand());
            pillMenu.Items.Add(pillExpandItem);
            pillMenu.Items.Add("Reset to Default Theme", null, (s, e) => { prefs.ResetToDefaults(); ApplyPrefs(); ResetPosition(); });
            pillMenu.Items.Add("Hide Island  (Ctrl+Alt+I)", null, (s, e) => SetIslandVisible(false));
            pillMenu.Items.Add(new ToolStripSeparator());
            pillMenu.Items.Add("Quit WinIsland", null, (s, e) => QuitApp());
            ContextMenuStrip = pillMenu;

            trayMenu = new ContextMenuStrip { Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors()), ForeColor = Color.White };
            trayMenu.Items.Add("Settings & Themes...", null, (s, e) => OpenSettings());
            trayTitleItem = new ToolStripMenuItem(TitleMenuLabel(), null, (s, e) => SetTitleVisible(!prefs.ShowTitle));
            trayMenu.Items.Add(trayTitleItem);
            trayShowItem = new ToolStripMenuItem("Hide WinIsland", null, (s, e) => SetIslandVisible(!isShown));
            trayMenu.Items.Add(trayShowItem);
            trayMenu.Items.Add("Reset to Default Theme", null, (s, e) => { prefs.ResetToDefaults(); ApplyPrefs(); ResetPosition(); });
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Quit WinIsland", null, (s, e) => QuitApp());

            trayIcon = new NotifyIcon { Icon = CreateTrayIcon(theme.Accent1), Text = "WinIsland (Click to Show/Hide • Ctrl+Alt+I)", Visible = true, ContextMenuStrip = trayMenu };
            trayIcon.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) SetIslandVisible(!isShown); };

            MouseEnter += (s, e) => { hovered = true; Invalidate(); };
            MouseLeave += (s, e) => { hovered = false; hoverBtn = -1; Invalidate(); };
            MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { dragging = true; dragStart = e.Location; } };
            MouseMove += (s, e) =>
            {
                if (dragging && (Math.Abs(e.X - dragStart.X) > 4 || Math.Abs(e.Y - dragStart.Y) > 4))
                { movedManually = true; Location = new Point(Left + e.X - dragStart.X, Top + e.Y - dragStart.Y); return; }
                int prev = hoverBtn; hoverBtn = HitTestButton(e.Location); if (hoverBtn != prev) Invalidate();
            };
            MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && dragging)
                {
                    bool click = Math.Abs(e.X - dragStart.X) <= 4 && Math.Abs(e.Y - dragStart.Y) <= 4;
                    dragging = false;
                    if (click)
                    {
                        int btn = HitTestButton(e.Location);
                        if (btn == 0) SendMedia(0xB1);
                        else if (btn == 1) { isPlaying = !isPlaying; manualToggleUntil = DateTime.UtcNow.AddSeconds(1.8); silentTicks = isPlaying ? 0 : 3; SendMedia(0xB3); Invalidate(); }
                        else if (btn == 2) SendMedia(0xB0);
                        else if (btn == 3) SetTitleVisible(!prefs.ShowTitle);
                        else if (btn == 4) OpenSettings();
                        else ToggleExpand();
                    }
                }
                else dragging = false;
            };

            SampleSystem(); SampleWindowMedia(); ApplyGeometry();

            animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            animTimer.Tick += (s, e) =>
            {
                float target = expanded ? 1f : 0f;
                animT += (target - animT) * 0.24f;
                if (Math.Abs(animT - target) <= 0.005f) { animT = target; animTimer.Stop(); }
                ApplyGeometry(); Invalidate();
            };

            dataTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            dataTimer.Tick += (s, e) =>
            {
                if (!isShown) return;
                IslandTheme resolved = ThemeCatalog.Resolve(prefs.ThemeId);
                if (resolved.Id != lastResolvedId) ApplyPrefs();
                pulsePhase += 1.0f;
                SampleSystem(); SampleWindowMedia();
                if (DateTime.UtcNow >= manualToggleUntil)
                {
                    float peak = AudioSync.GetPeak();
                    if (peak >= 0f)
                    {
                        if (peak > 0.002f) { silentTicks = 0; isPlaying = true; }
                        else { silentTicks++; if (silentTicks >= 2) isPlaying = false; }
                    }
                }
                barFill = (float)Math.Min(1.0, Math.Max(0.06, Math.Log10(Math.Max(10, downBps + upBps)) / 7.2));
                Invalidate();
            };
            dataTimer.Start();
        }

        string TitleMenuLabel() { return prefs.ShowTitle ? "Hide Title  (Ctrl+Alt+T)" : "Show Title  (Ctrl+Alt+T)"; }

        void ApplyPrefs()
        {
            theme = ThemeCatalog.Resolve(prefs.ThemeId);
            lastResolvedId = theme.Id;
            BackColor = theme.BgBot;
            Opacity = prefs.OpacityPct / 100.0;
            string lbl = TitleMenuLabel();
            if (pillTitleItem != null) pillTitleItem.Text = lbl;
            if (trayTitleItem != null) trayTitleItem.Text = lbl;
            if (trayIcon != null) { Icon old = trayIcon.Icon; trayIcon.Icon = CreateTrayIcon(theme.Accent1); if (old != null) old.Dispose(); }
            Invalidate();
        }

        void ResetPosition() { movedManually = false; if (!isShown) SetIslandVisible(true); ApplyGeometry(); }

        void OpenSettings()
        {
            if (settingsDialog != null && !settingsDialog.IsDisposed) { settingsDialog.Activate(); return; }
            settingsDialog = new SettingsForm(prefs, ApplyPrefs, ResetPosition);
            settingsDialog.Show();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { RegisterHotKey(Handle, HOTKEY_ID, MOD_CONTROL | MOD_ALT, VK_I); } catch { }
            try { RegisterHotKey(Handle, HOTKEY_TITLE_ID, MOD_CONTROL | MOD_ALT, VK_T); } catch { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_ID) { SetIslandVisible(!isShown); return; }
                if (id == HOTKEY_TITLE_ID) { SetTitleVisible(!prefs.ShowTitle); return; }
            }
            base.WndProc(ref m);
        }

        void SetTitleVisible(bool visible) { prefs.ShowTitle = visible; prefs.Save(); ApplyPrefs(); }

        void SetIslandVisible(bool visible)
        {
            isShown = visible;
            if (visible) { Show(); SampleSystem(); SampleWindowMedia(); ApplyGeometry(); Invalidate(); }
            else { animTimer.Stop(); Hide(); }
            if (trayShowItem != null) trayShowItem.Text = visible ? "Hide WinIsland" : "Show WinIsland";
        }

        void QuitApp()
        {
            if (animTimer != null) animTimer.Stop();
            if (dataTimer != null) dataTimer.Stop();
            if (settingsDialog != null && !settingsDialog.IsDisposed) settingsDialog.Close();
            try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            try { UnregisterHotKey(Handle, HOTKEY_TITLE_ID); } catch { }
            if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); }
            Application.Exit();
        }

        static Icon CreateTrayIcon(Color dotColor)
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.Transparent);
                using (GraphicsPath p = Gfx.PillPath(1, 8, 30, 16, 8))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(10, 10, 14)))
                using (Pen border = new Pen(Color.FromArgb(130, 255, 255, 255), 1.5f)) { g.FillPath(b, p); g.DrawPath(border, p); }
                using (SolidBrush dot = new SolidBrush(dotColor)) g.FillEllipse(dot, 7, 12, 8, 8);
                using (SolidBrush bar = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillRectangle(bar, 18, 14, 7, 4);
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        class DarkMenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Color.FromArgb(24, 26, 32); } }
            public override Color MenuBorder { get { return Color.FromArgb(56, 60, 72); } }
            public override Color MenuItemSelected { get { return Color.FromArgb(46, 50, 62); } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color ImageMarginGradientBegin { get { return Color.FromArgb(24, 26, 32); } }
            public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(24, 26, 32); } }
            public override Color ImageMarginGradientEnd { get { return Color.FromArgb(24, 26, 32); } }
            public override Color SeparatorDark { get { return Color.FromArgb(56, 60, 72); } }
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE; return cp; }
        }

        void ToggleExpand()
        {
            expanded = !expanded;
            if (pillExpandItem != null) pillExpandItem.Text = expanded ? "Collapse" : "Expand";
            if (!animTimer.Enabled) animTimer.Start();
        }

        RectangleF BtnRect(int idx)
        {
            if (idx == 3) return new RectangleF(curW - 38f, 15f, 22f, 22f);
            if (idx == 4) return new RectangleF(curW - 64f, 15f, 22f, 22f);
            float cy = 106f, sz = 38f;
            float cx = idx == 0 ? curW * 0.5f - 64f : idx == 1 ? curW * 0.5f : curW * 0.5f + 64f;
            return new RectangleF(cx - sz / 2f, cy - sz / 2f, sz, sz);
        }

        int HitTestButton(Point pt)
        {
            if (animT < 0.7f) return -1;
            for (int i = 0; i < 5; i++) if (BtnRect(i).Contains(pt)) return i;
            return -1;
        }

        static void SendMedia(byte vk) { keybd_event(vk, 0, 0x0001, UIntPtr.Zero); keybd_event(vk, 0, 0x0003, UIntPtr.Zero); }

        void FindVisibleMediaWindow(out string foundTitle, out string foundSrc)
        {
            foundTitle = ""; foundSrc = "";
            string fgTitle = "", fgSrc = "", anyTitle = "", anySrc = "";
            IntPtr fg = GetForegroundWindow();
            string[] sites = new string[] { " - YouTube Music", " - YouTube", " - Twitch", " - Netflix", " - SoundCloud", " - Prime Video", " - Hotstar", " - Disney+", " - VLC media player", "Spotify" };
            string[] browsers = new string[] { " - Google Chrome", " - Microsoft\u200b Edge", " - Microsoft Edge", " - Brave", " - Mozilla Firefox", " - Opera" };
            EnumWindows((hWnd, lp) =>
            {
                if (!IsWindowVisible(hWnd)) return true;
                int len = GetWindowTextLength(hWnd); if (len < 4) return true;
                StringBuilder sb = new StringBuilder(len + 1); GetWindowText(hWnd, sb, sb.Capacity);
                string t = sb.ToString().Trim();
                foreach (string s in sites)
                {
                    if (t.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string cleaned = t;
                        foreach (string b in browsers) if (cleaned.EndsWith(b, StringComparison.OrdinalIgnoreCase)) cleaned = cleaned.Substring(0, cleaned.Length - b.Length).Trim();
                        if (cleaned.EndsWith(s, StringComparison.OrdinalIgnoreCase) && s != "Spotify") cleaned = cleaned.Substring(0, cleaned.Length - s.Length).Trim();
                        if (cleaned.StartsWith("(")) { int cl = cleaned.IndexOf(") "); if (cl > 0 && cl <= 5) cleaned = cleaned.Substring(cl + 2).Trim(); }
                        if (cleaned.Length >= 2)
                        {
                            string src = s.TrimStart(' ', '-').Trim();
                            if (hWnd == fg) { fgTitle = cleaned; fgSrc = src; return false; }
                            if (string.IsNullOrEmpty(anyTitle)) { anyTitle = cleaned; anySrc = src; }
                        }
                    }
                }
                return true;
            }, IntPtr.Zero);
            if (!string.IsNullOrEmpty(fgTitle)) { foundTitle = fgTitle; foundSrc = fgSrc; } else { foundTitle = anyTitle; foundSrc = anySrc; }
        }

        void SampleWindowMedia() { string ft, fs; FindVisibleMediaWindow(out ft, out fs); mediaTitle = ft; mediaSub = fs; mediaActive = !string.IsNullOrEmpty(ft); }

        static ulong Ft(FILETIME ft) { return ((ulong)ft.High << 32) | ft.Low; }

        void SampleSystem()
        {
            DateTime now = DateTime.UtcNow; long rx = 0, tx = 0;
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    IPInterfaceStatistics st = ni.GetIPStatistics(); rx += st.BytesReceived; tx += st.BytesSent;
                }
            }
            catch { }
            if (lastRx >= 0 && lastNetSample != DateTime.MinValue)
            {
                double dt = Math.Max(0.25, (now - lastNetSample).TotalSeconds);
                downBps = Math.Max(0, rx - lastRx) / dt; upBps = Math.Max(0, tx - lastTx) / dt;
            }
            lastRx = rx; lastTx = tx; lastNetSample = now;

            FILETIME idle, kern, user;
            if (GetSystemTimes(out idle, out kern, out user))
            {
                ulong ci = Ft(idle), ck = Ft(kern), cu = Ft(user);
                if (lastKern > 0) { ulong tot = (ck - lastKern) + (cu - lastUser); if (tot > 0) cpuPct = (float)Math.Max(0, Math.Min(100, ((tot - (ci - lastIdle)) * 100.0) / tot)); }
                lastIdle = ci; lastKern = ck; lastUser = cu;
            }
            MEMORYSTATUSEX ms = new MEMORYSTATUSEX(); ms.dwLength = (uint)Marshal.SizeOf(ms);
            if (GlobalMemoryStatusEx(ref ms)) ramPct = ms.dwMemoryLoad;
        }

        static string FmtCompact(double bps)
        {
            if (bps >= 1048576.0) return (bps / 1048576.0).ToString("0.0") + "M";
            if (bps >= 1024.0) return (bps / 1024.0).ToString(bps >= 10240 ? "0" : "0.0") + "K";
            return ((int)bps).ToString() + "B";
        }

        static string FmtFull(double bps)
        {
            if (bps >= 1048576.0) return (bps / 1048576.0).ToString("0.00") + " MB/s";
            if (bps >= 1024.0) return (bps / 1024.0).ToString("0.0") + " KB/s";
            return ((int)bps).ToString() + " B/s";
        }

        void ApplyGeometry()
        {
            curW = ColW + (ExpW - ColW) * animT; curH = ColH + (ExpH - ColH) * animT; curR = ColR + (ExpR - ColR) * animT;
            int w = (int)Math.Round(curW), h = (int)Math.Round(curH);
            Rectangle scr = Screen.PrimaryScreen.WorkingArea;
            int x, y;
            if (movedManually) { x = Left + Width / 2 - w / 2; y = Top; }
            else
            {
                if (prefs.Position == "top-left") { x = scr.Left + 18; y = scr.Top + 10; }
                else if (prefs.Position == "top-right") { x = scr.Right - w - 18; y = scr.Top + 10; }
                else if (prefs.Position == "bottom-center") { x = scr.Left + (scr.Width - w) / 2; y = scr.Bottom - h - 12; }
                else { x = scr.Left + (scr.Width - w) / 2; y = scr.Top + 10; }
            }
            Size = new Size(w, h);
            SetWindowPos(Handle, HWND_TOPMOST, x, y, w, h, 0x0010 | 0x0040);
            SetWindowRgn(Handle, CreateRoundRectRgn(0, 0, w + 1, h + 1, (int)(curR * 2), (int)(curR * 2)), true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath pill = Gfx.PillPath(0, 0, curW, curH, curR))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(0, 0, curW, curH), theme.BgTop, theme.BgBot, 90f))
                    g.FillPath(bg, pill);

                g.SetClip(pill);
                int glowA = theme.IsLight ? 42 : 46;
                Gfx.RadialGlow(g, 38f, 22f, 98f, 64f, theme.GlowColor, glowA);

                // Seasonal / time-of-day ambient background motifs in expanded lower corners (subtle, non-intrusive!)
                if (animT > 0.35f)
                {
                    Gfx.RadialGlow(g, curW - 46f, curH - 18f, 110f, 62f, theme.Accent2, (int)(glowA * 0.55f * animT));
                    int ma = (int)(110 * animT);
                    if (theme.Id == "winter")
                    {
                        Gfx.DrawSnowflake(g, 52, 108, 7.5f, Color.FromArgb(200, 240, 255), ma);
                        Gfx.DrawSnowflake(g, 82, 124, 4.5f, Color.FromArgb(200, 240, 255), (int)(ma * 0.75f));
                        Gfx.DrawSnowflake(g, curW - 56, 106, 8.0f, Color.FromArgb(200, 240, 255), ma);
                        Gfx.DrawSnowflake(g, curW - 88, 125, 4.2f, Color.FromArgb(200, 240, 255), (int)(ma * 0.7f));
                    }
                    else if (theme.Id == "summer")
                    {
                        Gfx.DrawSun(g, curW - 58, 108, 11f, Color.FromArgb(255, 214, 70), ma);
                        Gfx.DrawSun(g, 54, 112, 6.5f, Color.FromArgb(255, 190, 60), (int)(ma * 0.55f));
                    }
                    else if (theme.Id == "night")
                    {
                        Gfx.DrawCrescentMoon(g, curW - 56, 106, 9f, Color.FromArgb(224, 231, 255), theme.BgBot, ma);
                        using (Brush sb = new SolidBrush(Color.FromArgb(ma, 224, 231, 255)))
                        {
                            g.FillEllipse(sb, 44, 102, 2.4f, 2.4f); g.FillEllipse(sb, 76, 118, 1.8f, 1.8f);
                            g.FillEllipse(sb, 62, 92, 1.5f, 1.5f); g.FillEllipse(sb, curW - 88, 118, 2.0f, 2.0f);
                            g.FillEllipse(sb, curW - 34, 92, 1.6f, 1.6f);
                        }
                    }
                    else if (theme.Id == "day")
                    {
                        Gfx.DrawSun(g, 48, 106, 8f, Color.FromArgb(245, 158, 11), (int)(ma * 0.9f));
                        Gfx.DrawCloud(g, 60, 114, 10f, Color.White, (int)(ma * 1.15f));
                        Gfx.DrawCloud(g, curW - 58, 112, 11f, Color.White, (int)(ma * 1.1f));
                    }
                    else if (theme.Id == "afternoon")
                    {
                        Gfx.DrawSun(g, curW - 58, 106, 10f, Color.FromArgb(251, 191, 36), ma);
                        Gfx.DrawCloud(g, 56, 114, 10f, Color.FromArgb(255, 237, 213), (int)(ma * 0.65f));
                    }
                    else if (theme.Id == "morning" || theme.Id == "evening")
                    {
                        Gfx.DrawThemeMotif(g, theme, curW - 56, 112, 12f, ma, theme.BgBot);
                    }
                    else if (theme.Id == "spring")
                    {
                        Gfx.DrawThemeMotif(g, theme, 54, 108, 8.5f, ma, theme.BgBot);
                        Gfx.DrawThemeMotif(g, theme, curW - 56, 112, 9.5f, ma, theme.BgBot);
                    }
                    else if (theme.Id == "autumn")
                    {
                        Gfx.DrawLeaf(g, 52, 108, 8.5f, -22f, Color.FromArgb(249, 115, 22), ma);
                        Gfx.DrawLeaf(g, curW - 54, 110, 9.5f, 34f, Color.FromArgb(234, 179, 8), ma);
                    }
                    else if (theme.Id == "ocean")
                    {
                        Gfx.DrawThemeMotif(g, theme, 54, 114, 14f, ma, theme.BgBot);
                        Gfx.DrawThemeMotif(g, theme, curW - 56, 114, 14f, ma, theme.BgBot);
                    }
                    else if (theme.Id == "neon")
                    {
                        Gfx.DrawThemeMotif(g, theme, curW - 56, 108, 10f, ma, theme.BgBot);
                    }
                }
                g.ResetClip();
            }

            int bAlpha = hovered ? (theme.IsLight ? 140 : 96) : (theme.IsLight ? 86 : 54);
            using (Pen bdr = new Pen(Color.FromArgb(bAlpha, theme.BorderRgb), 1.1f))
            using (GraphicsPath pill = Gfx.PillPath(0.6f, 0.6f, curW - 1.6f, curH - 1.6f, curR))
                g.DrawPath(bdr, pill);
            using (Pen glint = new Pen(Color.FromArgb(theme.IsLight ? 140 : (hovered ? 52 : 28), 255, 255, 255), 1f))
                g.DrawLine(glint, curR + 8, 1.5f, curW - curR - 8, 1.5f);

            if (animT < 0.45f) DrawCollapsed(g, (int)(255 * Math.Max(0f, 1f - animT / 0.45f)));
            else DrawExpanded(g, (int)(255 * Math.Min(1f, (animT - 0.45f) / 0.45f)));
        }

        void DrawCollapsed(Graphics g, int alpha)
        {
            float pulse = (pulsePhase % 2 == 0) ? 1.0f : 0.62f;
            Color dotCol = isPlaying ? theme.Accent2 : theme.Accent1;
            using (Brush halo = new SolidBrush(Color.FromArgb((int)(alpha * 0.28f * pulse), dotCol))) g.FillEllipse(halo, 11f, curH / 2f - 7f, 14f, 14f);
            using (Brush core = new SolidBrush(Color.FromArgb(alpha, dotCol))) g.FillEllipse(core, 14.5f, curH / 2f - 3.5f, 7f, 7f);

            using (Font ft = new Font("Segoe UI Semibold", 8.8f))
            using (Brush wt = new SolidBrush(Color.FromArgb(alpha, theme.TextPrimary)))
            {
                string timeStr = DateTime.Now.ToString("h:mm tt");
                SizeF st = g.MeasureString(timeStr, ft);
                float cy = (curH - st.Height) / 2f + 0.5f;
                g.DrawString(timeStr, ft, wt, 28f, cy);

                string dnVal = FmtCompact(downBps), upVal = FmtCompact(upBps);
                using (Font fArr = new Font("Segoe UI", 8.2f, FontStyle.Bold))
                using (Brush bDn = new SolidBrush(Color.FromArgb(alpha, theme.DownColor)))
                using (Brush bUp = new SolidBrush(Color.FromArgb(alpha, theme.UpColor)))
                {
                    float rightX = curW - 16f;
                    SizeF sUp = g.MeasureString(upVal, ft);
                    float upValX = rightX - sUp.Width;
                    g.DrawString(upVal, ft, wt, upValX, cy);
                    g.DrawString("↑", fArr, bUp, upValX - 11f, cy);

                    float divX = upValX - 17f;
                    using (Pen div = new Pen(Color.FromArgb((int)(alpha * 0.22f), theme.BorderRgb), 1f)) g.DrawLine(div, divX, 11f, divX, curH - 11f);

                    SizeF sDn = g.MeasureString(dnVal, ft);
                    float dnValX = divX - 6f - sDn.Width;
                    g.DrawString(dnVal, ft, wt, dnValX, cy);
                    g.DrawString("↓", fArr, bDn, dnValX - 11f, cy);

                    if (prefs.ShowTitle && !string.IsNullOrEmpty(mediaTitle))
                    {
                        float tLeft = 92f, tRight = dnValX - 20f;
                        if (tRight - tLeft > 44f)
                            using (Font fMini = new Font("Segoe UI", 8.0f))
                            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
                            using (Brush mb = new SolidBrush(Color.FromArgb((int)(alpha * 0.85f), theme.TextSecondary)))
                                g.DrawString(mediaTitle, fMini, mb, new RectangleF(tLeft, 0, tRight - tLeft, curH), sf);
                    }
                }
            }
        }

        void DrawExpanded(Graphics g, int alpha)
        {
            string titleSnap = mediaTitle, subSnap = mediaSub;
            string modeLabel = prefs.ThemeId == "auto" ? ("Auto • " + theme.Name) : theme.Name;
            if (!prefs.ShowTitle) { titleSnap = "Live Activity"; subSnap = "Title hidden"; }
            else if (string.IsNullOrEmpty(titleSnap)) { titleSnap = "No Media Playing"; subSnap = modeLabel + " • Live Monitor"; }

            // Rounded badge showing theme motif when idle, animated equalizer bars when playing!
            using (GraphicsPath badge = Gfx.PillPath(22, 17, 36, 36, 11))
            using (LinearGradientBrush bb = new LinearGradientBrush(new RectangleF(22, 17, 36, 36), Color.FromArgb(alpha, theme.Accent1), Color.FromArgb(alpha, theme.Accent2), 45f))
                g.FillPath(bb, badge);

            if (isPlaying)
            {
                for (int i = 0; i < 3; i++)
                {
                    float bh = 7f + (float)Math.Abs(Math.Sin(pulsePhase * 1.4 + i * 1.1)) * 14f;
                    using (Brush wb = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
                        g.FillRectangle(wb, 31f + i * 6.5f, 35f - bh / 2f, 3.4f, bh);
                }
            }
            else if (theme.Id != "obsidian")
            {
                Gfx.DrawThemeMotif(g, theme, 40f, 35f, 8.5f, alpha, theme.Accent2);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    using (Brush wb = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
                        g.FillRectangle(wb, 31f + i * 6.5f, 32.5f, 3.4f, 5f);
            }

            Color ctrlBg = theme.IsLight ? Color.FromArgb((int)(alpha * 0.08f), 15, 23, 42) : Color.FromArgb((int)(alpha * 0.13f), 255, 255, 255);
            Color ctrlHover = theme.IsLight ? Color.FromArgb((int)(alpha * 0.18f), 15, 23, 42) : Color.FromArgb((int)(alpha * 0.27f), 255, 255, 255);

            using (Font fTitle = new Font("Segoe UI Semibold", 10.0f))
            using (Font fSub = new Font("Segoe UI", 8.2f))
            using (Font fTime = new Font("Segoe UI Semibold", 9.2f))
            using (Brush wt = new SolidBrush(Color.FromArgb(alpha, theme.TextPrimary)))
            using (Brush gy = new SolidBrush(Color.FromArgb(alpha, theme.TextSecondary)))
            using (Brush gr = new SolidBrush(Color.FromArgb(alpha, theme.DownColor)))
            using (Brush am = new SolidBrush(Color.FromArgb(alpha, theme.UpColor)))
            using (StringFormat trim = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
            {
                RectangleF eb = BtnRect(3);
                using (Brush ebg = new SolidBrush(hoverBtn == 3 ? ctrlHover : ctrlBg)) g.FillEllipse(ebg, eb);
                float ex = eb.Left + eb.Width / 2f, ey = eb.Top + eb.Height / 2f;
                using (Pen ep = new Pen(Color.FromArgb(alpha, prefs.ShowTitle ? theme.Accent1 : theme.TextSecondary), 1.45f))
                {
                    g.DrawEllipse(ep, ex - 5.5f, ey - 3.3f, 11f, 6.6f);
                    if (prefs.ShowTitle) using (Brush pupil = new SolidBrush(Color.FromArgb(alpha, theme.Accent1))) g.FillEllipse(pupil, ex - 1.8f, ey - 1.8f, 3.6f, 3.6f);
                    else g.DrawLine(ep, ex - 5f, ey + 4.5f, ex + 5f, ey - 4.5f);
                }

                RectangleF gb = BtnRect(4);
                using (Brush gbg = new SolidBrush(hoverBtn == 4 ? ctrlHover : ctrlBg)) g.FillEllipse(gbg, gb);
                float gx = gb.Left + gb.Width / 2f, gyc = gb.Top + gb.Height / 2f;
                using (Pen gp = new Pen(Color.FromArgb(alpha, hoverBtn == 4 ? theme.Accent1 : theme.TextSecondary), 1.45f))
                {
                    g.DrawEllipse(gp, gx - 3.2f, gyc - 3.2f, 6.4f, 6.4f);
                    for (int k = 0; k < 6; k++)
                    {
                        double ang = k * Math.PI / 3.0;
                        g.DrawLine(gp, gx + (float)Math.Cos(ang) * 3.6f, gyc + (float)Math.Sin(ang) * 3.6f, gx + (float)Math.Cos(ang) * 5.6f, gyc + (float)Math.Sin(ang) * 5.6f);
                    }
                }

                string clk = DateTime.Now.ToString("h:mm tt");
                SizeF sc = g.MeasureString(clk, fTime);
                float clkX = gb.Left - sc.Width - 8f;
                g.DrawString(clk, fTime, wt, clkX, 16f);

                string sys = string.Format("CPU {0:0}% • RAM {1}%", cpuPct, ramPct);
                SizeF ss = g.MeasureString(sys, fSub);
                float sysX = curW - ss.Width - 20f;
                g.DrawString(sys, fSub, gy, sysX, 37f);

                g.DrawString(titleSnap, fTitle, wt, new RectangleF(68f, 15f, Math.Max(40f, clkX - 80f), 21f), trim);
                g.DrawString(subSnap, fSub, gy, new RectangleF(68f, 37f, Math.Max(40f, sysX - 80f), 18f), trim);

                float trX = 22f, trY = 63f, trW = curW - 44f, trH = 3.5f;
                Color trackCol = theme.IsLight ? Color.FromArgb((int)(alpha * 0.14f), 15, 23, 42) : Color.FromArgb((int)(alpha * 0.16f), 255, 255, 255);
                using (GraphicsPath tr = Gfx.PillPath(trX, trY, trW, trH, 2f))
                using (Brush tb = new SolidBrush(trackCol)) g.FillPath(tb, tr);
                float fillW = Math.Max(10f, trW * barFill);
                using (GraphicsPath fp = Gfx.PillPath(trX, trY, fillW, trH, 2f))
                using (LinearGradientBrush fb = new LinearGradientBrush(new RectangleF(trX, trY, Math.Max(10f, fillW), trH), Color.FromArgb(alpha, theme.Accent1), Color.FromArgb(alpha, theme.Accent2), 0f))
                    g.FillPath(fb, fp);

                g.DrawString("↓ " + FmtFull(downBps), fSub, gr, 22f, 71f);
                string upLine = "↑ " + FmtFull(upBps);
                SizeF sup = g.MeasureString(upLine, fSub);
                g.DrawString(upLine, fSub, am, curW - sup.Width - 22f, 71f);
            }

            for (int i = 0; i < 3; i++)
            {
                RectangleF br = BtnRect(i);
                if (hoverBtn == i || i == 1)
                    using (Brush hb = new SolidBrush(hoverBtn == i ? ctrlHover : ctrlBg)) g.FillEllipse(hb, br);
                float cx = br.Left + br.Width / 2f, cy = br.Top + br.Height / 2f;
                using (Brush ib = new SolidBrush(Color.FromArgb(alpha, theme.TextPrimary)))
                {
                    if (i == 0)
                    {
                        g.FillRectangle(ib, cx - 8f, cy - 6f, 2.2f, 12f);
                        g.FillPolygon(ib, new PointF[] { new PointF(cx - 5f, cy), new PointF(cx + 3f, cy - 6f), new PointF(cx + 3f, cy + 6f) });
                        g.FillPolygon(ib, new PointF[] { new PointF(cx + 1.5f, cy), new PointF(cx + 8.5f, cy - 6f), new PointF(cx + 8.5f, cy + 6f) });
                    }
                    else if (i == 1)
                    {
                        if (isPlaying) { g.FillRectangle(ib, cx - 5.5f, cy - 7f, 3.8f, 14f); g.FillRectangle(ib, cx + 1.7f, cy - 7f, 3.8f, 14f); }
                        else g.FillPolygon(ib, new PointF[] { new PointF(cx - 4.5f, cy - 7.5f), new PointF(cx - 4.5f, cy + 7.5f), new PointF(cx + 7.5f, cy) });
                    }
                    else
                    {
                        g.FillPolygon(ib, new PointF[] { new PointF(cx - 8.5f, cy - 6f), new PointF(cx - 8.5f, cy + 6f), new PointF(cx - 1.5f, cy) });
                        g.FillPolygon(ib, new PointF[] { new PointF(cx - 3f, cy - 6f), new PointF(cx - 3f, cy + 6f), new PointF(cx + 5f, cy) });
                        g.FillRectangle(ib, cx + 5.8f, cy - 6f, 2.2f, 12f);
                    }
                }
            }

            using (Font ff = new Font("Segoe UI", 7.8f))
            using (Brush dm = new SolidBrush(Color.FromArgb(alpha, theme.TextFooter)))
            {
                string foot = DateTime.Now.ToString("ddd, MMM d") + "  •  " + modeLabel + "  •  Ctrl+Alt+T title";
                SizeF sf = g.MeasureString(foot, ff);
                g.DrawString(foot, ff, dm, (curW - sf.Width) / 2f, 132f);
            }
        }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "WindhawkLocal_StandaloneDynamicIsland", out createdNew))
            {
                if (!createdNew) return;
                try { SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new IslandForm());
            }
        }
    }
}
