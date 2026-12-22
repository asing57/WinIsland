// WinIsland - draws the island (collapsed pill, live-activity toast, expanded card) for one frame.
// Pure drawing: no window or OS calls here, so the same code renders the Settings preview and docs images.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace WinIsland
{
    enum LiveKind { Equalizer, Waveform }

    struct LiveItem
    {
        public LiveKind Kind; public float X, Cy, W, MaxH, A; public Color C;
        public LiveItem(LiveKind k, float x, float cy, float w, float maxH, float a, Color c) { Kind = k; X = x; Cy = cy; W = w; MaxH = maxH; A = a; C = c; }
    }

    static class IslandRenderer
    {
        public const float ColW = 344f, ColH = 38f, ColR = 19f;
        public const float ToastW = 396f, ToastH = 52f, ToastR = 26f;
        public const float ExpW = 460f, ExpH = 208f, ExpR = 34f;
        public const float Margin = 18f;   // room around the pill for the soft shadow

        static readonly Color CamGreen = Color.FromArgb(52, 211, 107);
        static readonly Color MicOrange = Color.FromArgb(255, 159, 10);
        static readonly Color AlertRed = Color.FromArgb(255, 82, 82);

        public static void Draw(Graphics g, IslandState s)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            IslandTheme t = s.Theme;
            float w = s.W, h = s.H, r = Math.Min(s.R, h / 2f);

            Gfx.Shadow(g, 0, 0, w, h, r, 14f, t.IsLight ? 60 : 110);

            using (GraphicsPath pill = Gfx.RoundRect(0, 0, w, h, r))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(0, -1, w, h + 2), t.BgTop, t.BgBot, 90f))
                    g.FillPath(bg, pill);

                GraphicsState gs = g.Save();
                g.SetClip(pill, CombineMode.Intersect);
                int glowA = t.IsLight ? 50 : 58;
                Gfx.RadialGlow(g, 30f, 10f, 120f, 70f, t.GlowColor, glowA);
                if (s.ExpandedAlpha > 0f)
                {
                    Gfx.RadialGlow(g, w - 40f, h - 10f, 170f, 90f, t.Accent2, (int)(glowA * 0.6f * s.ExpandedAlpha));
                }
                if (s.ToastAlpha > 0f && s.Toast != null)
                    Gfx.RadialGlow(g, 26f, h / 2f, 90f, 50f, ToastTint(s), (int)(70 * s.ToastAlpha));
                g.Restore(gs);
            }

            int bA = s.Hovered ? (t.IsLight ? 150 : 110) : (t.IsLight ? 96 : 60);
            using (Pen bdr = new Pen(Color.FromArgb(bA, t.BorderRgb), 1f))
            using (GraphicsPath edge = Gfx.RoundRect(0.5f, 0.5f, w - 1f, h - 1f, r - 0.5f))
                g.DrawPath(bdr, edge);
            // Top highlight that fades out towards the ends.
            float gx0 = r * 0.6f, gx1 = w - r * 0.6f;
            if (gx1 - gx0 > 4f)
            {
                int ga = t.IsLight ? 190 : (s.Hovered ? 70 : 40);
                using (LinearGradientBrush gb = new LinearGradientBrush(new RectangleF(gx0, 0, gx1 - gx0, 2), Color.Transparent, Color.Transparent, 0f))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(ga, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                    cb.Positions = new float[] { 0f, 0.5f, 1f };
                    gb.InterpolationColors = cb;
                    using (Pen glint = new Pen(gb, 1f)) g.DrawLine(glint, gx0, 1.2f, gx1, 1.2f);
                }
            }

            if (s.CollapsedAlpha > 0.01f) DrawCollapsed(g, s, s.CollapsedAlpha);
            if (s.ToastAlpha > 0.01f && s.Toast != null) DrawToast(g, s, s.ToastAlpha);
            if (s.ExpandedAlpha > 0.01f) DrawExpanded(g, s, s.ExpandedAlpha);
        }

        // ------------------------------------------------------------------ collapsed pill

        static void DrawCollapsed(Graphics g, IslandState s, float a)
        {
            IslandTheme t = s.Theme;
            float cy = s.H / 2f;
            bool media = s.Media.HasMedia && s.ShowTitle;

            // Leading badge: album art > focus ring > playing note > theme motif
            float lx = 22f;
            bool meetingNow = s.MeetingOnPill && s.Meeting != null && !s.FocusActive && !s.CallActive;
            if (s.CallActive && !s.FocusActive)
            {
                Color mc = s.MicMuted ? AlertRed : MicOrange;
                Gfx.FillCircle(g, Gfx.WithAlpha(mc, a * 0.22f), lx, cy, 12f);
                Gfx.GlyphMic(g, Gfx.WithAlpha(mc, a), lx, cy, 13f);
                if (s.MicMuted) Gfx.Slash(g, Gfx.WithAlpha(mc, a), lx, cy, 13f);
            }
            else if (meetingNow)
            {
                Gfx.FillCircle(g, Gfx.WithAlpha(t.Accent1, a * 0.22f), lx, cy, 12f);
                Gfx.GlyphCalendar(g, Gfx.WithAlpha(t.Accent1, a), lx, cy, 13f);
            }
            else if (media && s.Media.Art != null) DrawArt(g, s.Media.Art, lx - 12f, cy - 12f, 24f, 12f, a);
            else if (s.FocusActive)
            {
                Gfx.Ring(g, Gfx.WithAlpha(t.TextSecondary, a * 0.3f), Gfx.WithAlpha(t.Accent1, a), lx, cy, 8.5f, 2.6f, 1f - s.FocusProgress);
            }
            else if (s.IsPlaying)
            {
                Gfx.FillCircle(g, Gfx.WithAlpha(t.Accent2, a * 0.22f), lx, cy, 12f);
                Gfx.GlyphNote(g, Gfx.WithAlpha(t.Accent2, a), lx, cy, 11f);
            }
            else Gfx.DrawThemeMotif(g, t, lx, cy, 7.5f, Gfx.A(a, 255));

            Font fTime = UiFont.Get(13f, true);
            float x = 42f;
            x += Gfx.Text(g, ShortTime(s.Now), fTime, Gfx.WithAlpha(t.TextPrimary, a), x, cy) + 10f;

            // Right cluster, laid out from the right edge inward.
            float right = s.W - 15f;
            if (s.PrivacyEnabled && s.Privacy.Any)
            {
                if (s.Privacy.Microphone) { Gfx.FillCircle(g, Gfx.WithAlpha(MicOrange, a), right - 3.5f, cy, 3.5f); right -= 11f; }
                if (s.Privacy.Camera) { Gfx.FillCircle(g, Gfx.WithAlpha(CamGreen, a), right - 3.5f, cy, 3.5f); right -= 11f; }
                right -= 5f;
            }

            if (!(s.CallActive && !s.FocusActive) && !meetingNow)   // calls and meetings need the room more than network speed
            {
                Font fVal = UiFont.Get(11.5f, true), fArr = UiFont.Get(11f, true);
                right -= Gfx.TextRight(g, FmtCompact(s.UpBps), fVal, Gfx.WithAlpha(t.TextPrimary, a * 0.92f), right, cy) + 2f;
                right -= Gfx.TextRight(g, "\u2191", fArr, Gfx.WithAlpha(t.UpColor, a), right, cy) + 8f;
                right -= Gfx.TextRight(g, FmtCompact(s.DownBps), fVal, Gfx.WithAlpha(t.TextPrimary, a * 0.92f), right, cy) + 2f;
                right -= Gfx.TextRight(g, "\u2193", fArr, Gfx.WithAlpha(t.DownColor, a), right, cy);
            }

            if (s.IsPlaying)
            {
                right -= 12f;
                Live(g, s, LiveKind.Equalizer, right - 19f, cy, 19f, 14f, a, Gfx.WithAlpha(t.Accent2, a));
                right -= 19f;
            }

            float midW = right - 10f - x;
            if (s.FocusActive)
            {
                Font f = UiFont.Get(12f, true);
                float fx = x + Gfx.Text(g, "Focus", f, Gfx.WithAlpha(t.Accent1, a), x, cy) + 6f;
                Gfx.TextFit(g, FmtTime(s.FocusLeft), UiFont.Get(12f, false), Gfx.WithAlpha(t.TextPrimary, a), fx, cy, right - 10f - fx);
            }
            else if (s.CallActive)
            {
                Font f = UiFont.Get(12f, true);
                string lead = s.MicMuted ? "Muted" : "On call";
                float fx = x + Gfx.Text(g, lead, f, Gfx.WithAlpha(s.MicMuted ? AlertRed : MicOrange, a), x, cy) + 6f;
                string rest = FmtTime(s.CallElapsed) + (s.CallApp.Length > 0 ? "  •  " + s.CallApp : "");
                Gfx.TextFit(g, rest, UiFont.Get(12f, false), Gfx.WithAlpha(t.TextPrimary, a), fx, cy, right - 10f - fx);
            }
            else if (meetingNow)
            {
                Font f = UiFont.Get(12f, true);
                string when = s.MeetingWhen;
                float ww = Gfx.Measure(g, when, f).Width;
                float avail = right - 10f - x;
                Gfx.TextFit(g, s.Meeting.Subject, UiFont.Get(12f, false), Gfx.WithAlpha(t.TextPrimary, a), x, cy, Math.Max(20f, avail - ww - 8f));
                Gfx.TextRight(g, when, f, Gfx.WithAlpha(t.Accent1, a), right - 10f, cy);
            }
            else if (media) Gfx.TextFit(g, s.Media.Title, UiFont.Get(12f, false), Gfx.WithAlpha(t.TextSecondary, a), x, cy, midW);
            else Gfx.TextFit(g, s.Now.ToString("ddd d MMM", CultureInfo.CurrentCulture), UiFont.Get(12f, false), Gfx.WithAlpha(t.TextFooter, a), x, cy, midW);
        }

        // ------------------------------------------------------------------ live-activity toast

        static Color ToastTint(IslandState s)
        {
            Toast tt = s.Toast;
            if (tt == null) return s.Theme.Accent1;
            switch (tt.Kind)
            {
                case ToastKind.Camera: return CamGreen;
                case ToastKind.Charging: return CamGreen;
                case ToastKind.Microphone: return MicOrange;
                case ToastKind.BatteryLow: return AlertRed;
                case ToastKind.Unplugged: return MicOrange;
                case ToastKind.Music: return s.Theme.Accent2;
                case ToastKind.MicMuted: return AlertRed;
                case ToastKind.MicLive: return CamGreen;
                default: return s.Theme.Accent1;
            }
        }

        static void DrawToast(Graphics g, IslandState s, float a)
        {
            IslandTheme t = s.Theme;
            Toast tt = s.Toast;
            float cy = s.H / 2f, ix = 26f, ir = 17f;
            Color tint = ToastTint(s);

            if (tt.Kind == ToastKind.Music && s.Media.Art != null) DrawArt(g, s.Media.Art, ix - ir, cy - ir, ir * 2f, 10f, a);
            else
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(ix - ir, cy - ir, ir * 2f, ir * 2f),
                    Gfx.WithAlpha(tint, a), Gfx.WithAlpha(Gfx.Mix(tint, Color.Black, 0.35f), a), 60f))
                    g.FillEllipse(b, ix - ir, cy - ir, ir * 2f, ir * 2f);
                Color gc = Gfx.WithAlpha(Color.White, a);
                switch (tt.Kind)
                {
                    case ToastKind.Camera: Gfx.GlyphCamera(g, gc, ix, cy, 15f); break;
                    case ToastKind.Microphone: Gfx.GlyphMic(g, gc, ix, cy, 16f); break;
                    case ToastKind.Charging: Gfx.GlyphBolt(g, gc, ix, cy, 17f); break;
                    case ToastKind.Unplugged:
                    case ToastKind.BatteryLow: Gfx.GlyphBattery(g, gc, gc, ix, cy, 17f, s.Battery / 100f); break;
                    case ToastKind.Music: Gfx.GlyphNote(g, gc, ix, cy, 15f); break;
                    case ToastKind.Focus: Gfx.GlyphTimer(g, gc, ix, cy, 17f); break;
                    case ToastKind.Theme: Gfx.DrawThemeMotif(g, t, ix, cy, 8.5f, Gfx.A(a, 255)); break;
                    case ToastKind.Meeting: Gfx.GlyphCalendar(g, gc, ix, cy, 17f); break;
                    case ToastKind.MicMuted: Gfx.GlyphMic(g, gc, ix, cy, 16f); Gfx.Slash(g, gc, ix, cy, 16f); break;
                    case ToastKind.MicLive: Gfx.GlyphMic(g, gc, ix, cy, 16f); break;
                    case ToastKind.Clipboard: Gfx.GlyphClipboard(g, gc, ix, cy, 16f); break;
                    default: Gfx.GlyphSparkle(g, gc, ix, cy, 15f); break;
                }
            }

            float valueW = 0f;
            if (tt.Value.Length > 0)
                valueW = Gfx.TextRight(g, tt.Value, UiFont.Get(16f, true), Gfx.WithAlpha(tint, a), s.W - 20f, cy) + 12f;
            float tx = ix + ir + 12f, maxW = s.W - 20f - valueW - tx;
            if (tt.Subtitle.Length > 0)
            {
                Gfx.TextFit(g, tt.Title, UiFont.Get(13.5f, true), Gfx.WithAlpha(t.TextPrimary, a), tx, cy - 8f, maxW);
                Gfx.TextFit(g, tt.Subtitle, UiFont.Get(12f, false), Gfx.WithAlpha(t.TextSecondary, a), tx, cy + 9f, maxW);
            }
            else Gfx.TextFit(g, tt.Title, UiFont.Get(13.5f, true), Gfx.WithAlpha(t.TextPrimary, a), tx, cy, maxW);
        }

        // ------------------------------------------------------------------ expanded card

        public static RectangleF BtnRect(IslandState s, int id)
        {
            float cy = 130f, cx;
            float rad;
            switch (id)
            {
                case Btn.Prev: cx = s.W / 2f - 62f; rad = 19f; break;
                case Btn.Play: cx = s.W / 2f; rad = 24f; break;
                case Btn.Next: cx = s.W / 2f + 62f; rad = 19f; break;
                case Btn.Eye: cx = 38f; rad = 16f; break;
                case Btn.Focus: cx = 76f; rad = 16f; break;
                case Btn.Gear: cx = s.W - 38f; rad = 16f; break;
                case Btn.Mic: cx = s.W - 76f; rad = 16f; break;
                case Btn.Join:
                    if (!ShowJoin(s)) return RectangleF.Empty;
                    return new RectangleF(s.W - 22f - 64f, 90f - 12f, 64f, 24f);
                default: return RectangleF.Empty;
            }
            return new RectangleF(cx - rad, cy - rad, rad * 2f, rad * 2f);
        }

        public static int HitTest(IslandState s, PointF p)
        {
            if (s.ExpandedAlpha < 0.6f) return Btn.None;
            for (int i = 0; i < Btn.Count; i++)
            {
                RectangleF rc = BtnRect(s, i);
                if (rc.IsEmpty) continue;
                rc.Inflate(3f, 3f);
                if (rc.Contains(p)) return i;
            }
            return Btn.None;
        }

        /// <summary>The expanded card shows the meeting row (instead of the music progress / waveform).</summary>
        public static bool ShowMeetingRow(IslandState s)
        {
            if (s.Meeting == null) return false;
            bool timeline = s.ShowTitle && s.Media.HasTimeline && s.Media.Duration > TimeSpan.Zero;
            return !timeline || s.MeetingOnPill;
        }

        static bool ShowJoin(IslandState s) { return ShowMeetingRow(s) && s.Meeting.JoinUrl.Length > 0; }

        static void DrawExpanded(Graphics g, IslandState s, float a)
        {
            IslandTheme t = s.Theme;
            float w = s.W;
            Color ctrlBg = t.IsLight ? Color.FromArgb(Gfx.A(a, 22), 15, 23, 42) : Color.FromArgb(Gfx.A(a, 30), 255, 255, 255);
            Color ctrlHover = t.IsLight ? Color.FromArgb(Gfx.A(a, 44), 15, 23, 42) : Color.FromArgb(Gfx.A(a, 62), 255, 255, 255);
            Color tp = Gfx.WithAlpha(t.TextPrimary, a), ts = Gfx.WithAlpha(t.TextSecondary, a), tf = Gfx.WithAlpha(t.TextFooter, a);

            // --- artwork / badge
            float ax = 20f, ay = 20f, asz = 54f;
            if (s.ShowTitle && s.Media.Art != null) DrawArt(g, s.Media.Art, ax, ay, asz, 15f, a);
            else
            {
                using (GraphicsPath bp = Gfx.RoundRect(ax, ay, asz, asz, 15f))
                using (LinearGradientBrush bb = new LinearGradientBrush(new RectangleF(ax, ay, asz, asz), Gfx.WithAlpha(t.Accent1, a), Gfx.WithAlpha(t.Accent2, a), 45f))
                    g.FillPath(bb, bp);
                if (s.IsPlaying) Live(g, s, LiveKind.Equalizer, ax + 15f, ay + asz / 2f, 24f, 24f, a, Gfx.WithAlpha(Color.White, a));
                else Gfx.DrawThemeMotif(g, t, ax + asz / 2f, ay + asz / 2f, 12f, Gfx.A(a, 255));
            }

            // --- clock + date (or privacy chips)
            float right = w - 22f;
            float clockW = Gfx.TextRight(g, ShortTime(s.Now), UiFont.Get(15f, true), tp, right, 32f);
            float line2W;
            if (s.PrivacyEnabled && s.Privacy.Any) line2W = DrawPrivacyChips(g, s, right, 54f, a);
            else line2W = Gfx.TextRight(g, s.Now.ToString("ddd d MMM", CultureInfo.CurrentCulture), UiFont.Get(12f, false), tf, right, 54f);

            // --- title + subtitle
            string title, sub;
            if (!s.ShowTitle) { title = "Title hidden"; sub = "Privacy mode \u2022 click the eye to show"; }
            else if (!s.Media.HasMedia) { title = "Nothing playing"; sub = "Play music or a video in any app"; }
            else
            {
                title = s.Media.Title;
                sub = s.Media.Artist;
                if (s.Media.Source.Length > 0) sub = sub.Length > 0 ? sub + "  \u2022  " + s.Media.Source : s.Media.Source;
                if (sub.Length == 0) sub = s.IsPlaying ? "Playing" : "Paused";
            }
            float tx = ax + asz + 14f;
            Gfx.TextFit(g, title, UiFont.Get(15.5f, true), tp, tx, 33f, right - clockW - 14f - tx);
            Gfx.TextFit(g, sub, UiFont.Get(12f, false), ts, tx, 54f, right - line2W - 14f - tx);

            // --- progress (system media timeline) or live audio waveform
            float py = 90f;
            if (ShowMeetingRow(s)) DrawMeetingRow(g, s, py, a, ctrlBg, ctrlHover);
            else if (s.ShowTitle && s.Media.HasTimeline && s.Media.Duration > TimeSpan.Zero)
            {
                TimeSpan pos = s.Media.LivePosition(DateTime.UtcNow);
                float frac = (float)(pos.TotalSeconds / s.Media.Duration.TotalSeconds);
                Font ft = UiFont.Get(11f, false);
                Gfx.Text(g, FmtTime(pos), ft, tf, 20f, py);
                Gfx.TextRight(g, "-" + FmtTime(s.Media.Duration - pos), ft, tf, w - 20f, py);
                float bx = 62f, bw = w - 124f;
                Gfx.FillRound(g, t.IsLight ? Color.FromArgb(Gfx.A(a, 30), 15, 23, 42) : Color.FromArgb(Gfx.A(a, 40), 255, 255, 255), bx, py - 2f, bw, 4f, 2f);
                float fw = Math.Max(4f, bw * Gfx.Clamp01(frac));
                using (GraphicsPath fp = Gfx.RoundRect(bx, py - 2f, fw, 4f, 2f))
                using (LinearGradientBrush fb = new LinearGradientBrush(new RectangleF(bx - 1, py - 2f, bw + 2, 4f), Gfx.WithAlpha(t.Accent1, a), Gfx.WithAlpha(t.Accent2, a), 0f))
                    g.FillPath(fb, fp);
                Gfx.FillCircle(g, tp, bx + fw, py, 4.5f);
            }
            else Live(g, s, LiveKind.Waveform, 22f, py, w - 44f, 18f, a, Color.Empty);

            // --- controls
            for (int i = 0; i < Btn.Count; i++)
            {
                RectangleF br = BtnRect(s, i);
                float cx = br.X + br.Width / 2f, cyb = br.Y + br.Height / 2f;
                bool hover = s.HoverBtn == i;
                if (i == Btn.Play)
                {
                    float rr = br.Width / 2f + (hover ? 1.5f : 0f);
                    using (LinearGradientBrush pb = new LinearGradientBrush(new RectangleF(cx - rr, cyb - rr, rr * 2, rr * 2), Gfx.WithAlpha(t.Accent1, a), Gfx.WithAlpha(t.Accent2, a), 45f))
                        g.FillEllipse(pb, cx - rr, cyb - rr, rr * 2, rr * 2);
                    Color gc = Gfx.WithAlpha(t.IsLight ? Color.White : Color.FromArgb(12, 14, 20), a);
                    if (s.IsPlaying) Gfx.GlyphPause(g, gc, cx, cyb, 16f); else Gfx.GlyphPlay(g, gc, cx + 1.5f, cyb, 17f);
                    continue;
                }
                if (i == Btn.Join) continue;   // drawn with the meeting row
                bool alwaysBg = i == Btn.Eye || i == Btn.Focus || i == Btn.Gear || i == Btn.Mic;
                if (i == Btn.Mic && s.MicKnown && s.MicMuted)
                {
                    Gfx.FillCircle(g, Color.FromArgb(Gfx.A(a, hover ? 90 : 60), AlertRed), cx, cyb, br.Width / 2f);
                    Gfx.GlyphMic(g, Gfx.WithAlpha(AlertRed, a), cx, cyb, 15f);
                    Gfx.Slash(g, Gfx.WithAlpha(AlertRed, a), cx, cyb, 15f);
                    continue;
                }
                if (hover || alwaysBg) Gfx.FillCircle(g, hover ? ctrlHover : ctrlBg, cx, cyb, br.Width / 2f);
                switch (i)
                {
                    case Btn.Prev: Gfx.GlyphSkip(g, tp, cx, cyb, 15f, false); break;
                    case Btn.Next: Gfx.GlyphSkip(g, tp, cx, cyb, 15f, true); break;
                    case Btn.Eye: Gfx.GlyphEye(g, s.ShowTitle ? Gfx.WithAlpha(t.Accent1, a) : ts, cx, cyb, 15f, s.ShowTitle); break;
                    case Btn.Gear: Gfx.GlyphGear(g, hover ? Gfx.WithAlpha(t.Accent1, a) : ts, cx, cyb, 15f); break;
                    case Btn.Mic: Gfx.GlyphMic(g, !s.MicKnown ? Gfx.WithAlpha(t.TextSecondary, a * 0.45f) : hover ? Gfx.WithAlpha(t.Accent1, a) : ts, cx, cyb, 15f); break;
                    case Btn.Focus:
                        if (s.FocusActive)
                        {
                            Gfx.Ring(g, Gfx.WithAlpha(t.TextSecondary, a * 0.25f), Gfx.WithAlpha(t.Accent1, a), cx, cyb, 13f, 2.4f, 1f - s.FocusProgress);
                            Gfx.GlyphTimer(g, Gfx.WithAlpha(t.Accent1, a), cx, cyb, 13f);
                        }
                        else Gfx.GlyphTimer(g, hover ? Gfx.WithAlpha(t.Accent1, a) : ts, cx, cyb, 14f);
                        break;
                }
            }

            // --- stat tiles
            DrawTiles(g, s, 20f, 160f, w - 40f, 34f, a, ctrlBg);
        }

        /// <summary>Calendar glyph, "Subject  10:30 – 11:00", countdown, and a Join button for Teams/Zoom/Meet/Webex.</summary>
        static void DrawMeetingRow(Graphics g, IslandState s, float cy, float a, Color bg, Color hoverBg)
        {
            IslandTheme t = s.Theme;
            Meeting m = s.Meeting;
            float x = 22f, right = s.W - 22f;
            Gfx.GlyphCalendar(g, Gfx.WithAlpha(t.Accent1, a), x + 7f, cy, 14f);
            x += 20f;
            if (ShowJoin(s))
            {
                RectangleF jr = BtnRect(s, Btn.Join);
                bool hov = s.HoverBtn == Btn.Join;
                using (GraphicsPath jp = Gfx.RoundRect(jr.X, jr.Y, jr.Width, jr.Height, jr.Height / 2f))
                using (LinearGradientBrush jb = new LinearGradientBrush(jr, Gfx.WithAlpha(t.Accent1, a), Gfx.WithAlpha(t.Accent2, a), 0f))
                    g.FillPath(jb, jp);
                if (hov) Gfx.FillRound(g, Color.FromArgb(Gfx.A(a, 40), 255, 255, 255), jr.X, jr.Y, jr.Width, jr.Height, jr.Height / 2f);
                Font jf = UiFont.Get(12f, true);
                string label = "Join";
                float lw = Gfx.Measure(g, label, jf).Width;
                Gfx.Text(g, label, jf, Gfx.WithAlpha(t.IsLight ? Color.White : Color.FromArgb(12, 14, 20), a), jr.X + (jr.Width - lw) / 2f, cy);
                right = jr.X - 10f;
            }
            Font fw = UiFont.Get(12f, true);
            float whenW = Gfx.TextRight(g, s.MeetingWhen, fw, Gfx.WithAlpha(t.Accent1, a), right, cy);
            right -= whenW + 10f;
            string range = MeetingLogic.TimeRange(m);
            Font fr = UiFont.Get(11.5f, false);
            float rangeW = Gfx.Measure(g, range, fr).Width;
            float subjMax = right - x - rangeW - 8f;
            if (subjMax < 40f) { subjMax = right - x; range = ""; }
            float used = Math.Min(subjMax, Gfx.Measure(g, m.Subject, UiFont.Get(12.5f, true)).Width);
            Gfx.TextFit(g, m.Subject, UiFont.Get(12.5f, true), Gfx.WithAlpha(t.TextPrimary, a), x, cy, subjMax);
            if (range.Length > 0) Gfx.Text(g, range, fr, Gfx.WithAlpha(t.TextFooter, a), x + used + 8f, cy);
        }

        static float DrawPrivacyChips(Graphics g, IslandState s, float right, float cy, float a)
        {
            Font f = UiFont.Get(11.5f, true);
            float x = right;
            if (s.Privacy.Microphone) x -= Chip(g, "Mic \u2022 " + s.Privacy.MicrophoneApp, MicOrange, f, x, cy, a) + 6f;
            if (s.Privacy.Camera) x -= Chip(g, "Cam \u2022 " + s.Privacy.CameraApp, CamGreen, f, x, cy, a) + 6f;
            return right - x;
        }

        static float Chip(Graphics g, string text, Color c, Font f, float right, float cy, float a)
        {
            if (text.Length > 22) text = text.Substring(0, 21) + "\u2026";
            SizeF sz = Gfx.Measure(g, text, f);
            float w = sz.Width + 22f, x = right - w;
            Gfx.FillRound(g, Color.FromArgb(Gfx.A(a, 46), c), x, cy - 10f, w, 20f, 10f);
            Gfx.FillCircle(g, Gfx.WithAlpha(c, a), x + 9f, cy, 3f);
            Gfx.Text(g, text, f, Gfx.WithAlpha(c, a), x + 16f, cy);
            return w;
        }

        static void DrawTiles(Graphics g, IslandState s, float x, float y, float w, float h, float a, Color bg)
        {
            IslandTheme t = s.Theme;
            int n = s.Battery >= 0 ? 5 : 4;
            float gap = 8f, tw = (w - gap * (n - 1)) / n;
            Font fl = UiFont.Get(9.5f, true), fv = UiFont.Get(13f, true);
            string[] labels = { "DOWN", "UP", "PC CPU", "PC RAM", "BATTERY" };
            for (int i = 0; i < n; i++)
            {
                float tx = x + i * (tw + gap);
                Gfx.FillRound(g, bg, tx, y, tw, h, 11f);
                Gfx.Text(g, labels[i], fl, Gfx.WithAlpha(t.TextFooter, a), tx + 11f, y + 11f);
                string val; Color vc;
                switch (i)
                {
                    case 0: val = FmtTile(s.DownBps); vc = s.DownBps < 1024 ? t.TextFooter : t.DownColor; break;
                    case 1: val = FmtTile(s.UpBps); vc = s.UpBps < 1024 ? t.TextFooter : t.UpColor; break;
                    case 2: val = string.Format(CultureInfo.CurrentCulture, "{0:0}%", s.Cpu); vc = LoadColor(t, s.Cpu); break;
                    case 3: val = s.Ram + "%"; vc = LoadColor(t, s.Ram); break;
                    default:
                        val = s.Battery + "%";
                        vc = s.Charging ? CamGreen : s.Battery <= 20 ? AlertRed : t.TextPrimary;
                        break;
                }
                float vx = tx + 11f;
                if (i == 4 && s.Charging) { Gfx.GlyphBolt(g, Gfx.WithAlpha(CamGreen, a), vx + 4f, y + 24f, 11f); vx += 11f; }
                Gfx.TextFit(g, val, fv, Gfx.WithAlpha(vc, a), vx, y + 24f, tw - (vx - tx) - 6f);
            }
        }

        static Color LoadColor(IslandTheme t, float pct)
        {
            if (pct >= 90f) return AlertRed;
            if (pct >= 75f) return MicOrange;
            return t.TextPrimary;
        }

        // ------------------------------------------------------------------ shared pieces

        static void DrawArt(Graphics g, Image art, float x, float y, float size, float radius, float a)
        {
            GraphicsState gs = g.Save();
            using (GraphicsPath p = Gfx.RoundRect(x, y, size, size, radius))
            {
                g.SetClip(p, CombineMode.Intersect);
                if (a >= 0.99f) g.DrawImage(art, x, y, size, size);
                else
                {
                    using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                        cm.Matrix33 = a;
                        ia.SetColorMatrix(cm);
                        g.DrawImage(art, new Rectangle((int)x, (int)y, (int)size, (int)size), 0, 0, art.Width, art.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            g.Restore(gs);
            using (Pen p = new Pen(Color.FromArgb(Gfx.A(a, 40), 255, 255, 255), 1f))
            using (GraphicsPath e = Gfx.RoundRect(x + 0.5f, y + 0.5f, size - 1f, size - 1f, radius))
                g.DrawPath(p, e);
        }

        // ------------------------------------------------------------------ live (animated) layer
        // Everything above is static between data updates and is cached by the window as a bitmap.
        // Only these items move every frame, so an animation frame costs a bitmap copy plus a few bars.

        static void Live(Graphics g, IslandState s, LiveKind kind, float x, float cy, float w, float maxH, float a, Color c)
        {
            if (s.Live != null) { s.Live.Add(new LiveItem(kind, x, cy, w, maxH, a, c)); return; }
            DrawLiveItem(g, s, new LiveItem(kind, x, cy, w, maxH, a, c));
        }

        /// <summary>Draws the animated items recorded during a static pass (s.Live).</summary>
        public static void DrawLive(Graphics g, IslandState s, System.Collections.Generic.List<LiveItem> items)
        {
            if (items == null || items.Count == 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            foreach (LiveItem it in items) DrawLiveItem(g, s, it);
        }

        static void DrawLiveItem(Graphics g, IslandState s, LiveItem it)
        {
            if (it.Kind == LiveKind.Equalizer) DrawEqualizer(g, s, it.X, it.Cy, it.W, it.MaxH, it.C);
            else DrawWaveform(g, s, it.X, it.Cy, it.W, it.A);
        }

        /// <summary>Four bars whose heights follow the real audio level.</summary>
        static void DrawEqualizer(Graphics g, IslandState s, float x, float cy, float w, float maxH, Color c)
        {
            int bars = 4;
            float bw = w / (bars * 1.7f), gap = (w - bw * bars) / (bars - 1);
            float lvl = Math.Max(0.12f, Math.Min(1f, s.Level * 1.8f));
            for (int i = 0; i < bars; i++)
            {
                float wobble = 0.55f + 0.45f * (float)Math.Abs(Math.Sin(s.Time * (5.1 + i * 1.7) + i * 1.3));
                float bh = Math.Max(bw, maxH * lvl * wobble);
                Gfx.FillRound(g, c, x + i * (bw + gap), cy - bh / 2f, bw, bh, bw / 2f);
            }
        }

        /// <summary>A scrolling waveform of the recent audio level history (flat dots when silent).</summary>
        static void DrawWaveform(Graphics g, IslandState s, float x, float cy, float w, float a)
        {
            IslandTheme t = s.Theme;
            float[] hist = s.LevelHistory;
            int n = hist != null ? hist.Length : 0;
            int bars = 64;
            float step = w / bars, bw = Math.Max(1.6f, step * 0.5f);
            for (int i = 0; i < bars; i++)
            {
                float v = 0f;
                if (n > 0 && s.IsPlaying)
                {
                    int idx = (s.LevelHistoryPos - bars + i) % n;
                    if (idx < 0) idx += n;
                    v = hist[idx];
                }
                float bh = Math.Max(bw, Math.Min(18f, 2f + v * 30f));
                float frac = i / (float)(bars - 1);
                Color c = Gfx.Mix(t.Accent1, t.Accent2, frac);
                Gfx.FillRound(g, Gfx.WithAlpha(c, a * (0.35f + 0.65f * frac)), x + i * step, cy - bh / 2f, bw, bh, bw / 2f);
            }
        }

        // ------------------------------------------------------------------ formatting

        public static string ShortTime(DateTime now)
        {
            return now.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern, CultureInfo.CurrentCulture);
        }

        public static string FmtCompact(double bps)
        {
            if (bps >= 1048576.0 * 100) return (bps / 1048576.0).ToString("0", CultureInfo.CurrentCulture) + "M";
            if (bps >= 1048576.0) return (bps / 1048576.0).ToString("0.0", CultureInfo.CurrentCulture) + "M";
            if (bps >= 1024.0) return (bps / 1024.0).ToString(bps >= 10240 ? "0" : "0.0", CultureInfo.CurrentCulture) + "K";
            return ((int)bps).ToString(CultureInfo.CurrentCulture) + "B";
        }

        public static string FmtFull(double bps)
        {
            if (bps >= 1048576.0) return (bps / 1048576.0).ToString(bps >= 1048576.0 * 100 ? "0" : "0.0", CultureInfo.CurrentCulture) + " MB/s";
            if (bps >= 1024.0) return (bps / 1024.0).ToString("0", CultureInfo.CurrentCulture) + " KB/s";
            return ((int)bps).ToString(CultureInfo.CurrentCulture) + " B/s";
        }

        /// <summary>Like FmtFull, but "Idle" below 1 KB/s (background chatter is not worth showing).</summary>
        public static string FmtTile(double bps) { return bps < 1024.0 ? "Idle" : FmtFull(bps); }

        /// <summary>One sentence for screen readers describing what the island shows.</summary>
        public static string Describe(IslandState s)
        {
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            b.Append(AppInfo.Name).Append(". ").Append(ShortTime(s.Now)).Append(". ");
            if (s.Toast != null) b.Append(s.Toast.Title).Append(". ").Append(s.Toast.Subtitle).Append(". ");
            if (s.CallActive) b.Append(s.MicMuted ? "On a call, microphone muted. " : "On a call. ");
            if (s.Meeting != null) b.Append("Meeting ").Append(s.Meeting.Subject).Append(" ").Append(s.MeetingWhen).Append(". ");
            if (s.Media.HasMedia && s.ShowTitle) b.Append(s.IsPlaying ? "Playing " : "Paused ").Append(s.Media.Title).Append(". ");
            if (s.FocusActive) b.Append("Focus timer, ").Append(FmtTime(s.FocusLeft)).Append(" left. ");
            if (s.Battery >= 0) b.Append("Battery ").Append(s.Battery).Append(s.Charging ? " percent, charging." : " percent.");
            return b.ToString().Trim();
        }

        public static string FmtTime(TimeSpan ts)
        {
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
            if (ts.TotalHours >= 1) return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds);
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", (int)ts.TotalMinutes, ts.Seconds);
        }
    }
}
