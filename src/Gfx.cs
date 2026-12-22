// WinIsland - drawing helpers: shapes, cached fonts, glyphs and theme motifs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WinIsland
{
    /// <summary>Cached fonts in pixel units (so a ScaleTransform handles DPI). Prefers Segoe UI, falls back cleanly.</summary>
    static class UiFont
    {
        static readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();
        static string regularFamily, semiboldFamily;
        static bool semiboldNeedsBold;

        static bool Has(string family)
        {
            try { using (FontFamily f = new FontFamily(family)) return f.IsStyleAvailable(FontStyle.Regular); }
            catch { return false; }
        }

        static void Init()
        {
            if (regularFamily != null) return;
            string[] regular = { "Segoe UI", "Inter", "Arial" };
            foreach (string r in regular) if (Has(r)) { regularFamily = r; break; }
            if (regularFamily == null) regularFamily = FontFamily.GenericSansSerif.Name;
            if (Has("Segoe UI Semibold")) semiboldFamily = "Segoe UI Semibold";
            else if (Has("Inter SemiBold")) semiboldFamily = "Inter SemiBold";
            else { semiboldFamily = regularFamily; semiboldNeedsBold = true; }
        }

        public static Font Get(float px, bool semibold)
        {
            Init();
            string key = (semibold ? "s" : "r") + px.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            Font f;
            if (cache.TryGetValue(key, out f)) return f;
            if (semibold) f = new Font(semiboldFamily, px, semiboldNeedsBold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            else f = new Font(regularFamily, px, FontStyle.Regular, GraphicsUnit.Pixel);
            cache[key] = f;
            return f;
        }
    }

    static class Gfx
    {
        public static readonly StringFormat Typo;
        public static readonly StringFormat TypoEllipsis;

        static Gfx()
        {
            Typo = (StringFormat)StringFormat.GenericTypographic.Clone();
            Typo.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            TypoEllipsis = (StringFormat)Typo.Clone();
            TypoEllipsis.Trimming = StringTrimming.EllipsisCharacter;
            TypoEllipsis.LineAlignment = StringAlignment.Center;
        }

        public static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        public static int A(float alpha01, int max) { int a = (int)(Clamp01(alpha01) * max); return a < 0 ? 0 : a > 255 ? 255 : a; }
        public static Color WithAlpha(Color c, float alpha01) { return Color.FromArgb(A(alpha01 * (c.A / 255f), 255), c.R, c.G, c.B); }
        public static Color Mix(Color a, Color b, float t)
        {
            t = Clamp01(t);
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static SizeF Measure(Graphics g, string s, Font f)
        {
            if (string.IsNullOrEmpty(s)) return new SizeF(0, f.GetHeight(g));
            return g.MeasureString(s, f, PointF.Empty, Typo);
        }

        /// <summary>Draws single-line text vertically centred on cy.</summary>
        public static float Text(Graphics g, string s, Font f, Color c, float x, float cy)
        {
            if (string.IsNullOrEmpty(s) || c.A == 0) return 0f;
            SizeF sz = Measure(g, s, f);
            using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, x, cy - sz.Height / 2f, Typo);
            return sz.Width;
        }

        public static float TextRight(Graphics g, string s, Font f, Color c, float right, float cy)
        {
            SizeF sz = Measure(g, s, f);
            Text(g, s, f, c, right - sz.Width, cy);
            return sz.Width;
        }

        public static void TextFit(Graphics g, string s, Font f, Color c, float x, float cy, float maxW)
        {
            if (string.IsNullOrEmpty(s) || maxW < 8f || c.A == 0) return;
            // Shorten with "…" ourselves (some GDI+ builds ignore the ellipsis flag on narrow rectangles).
            if (Measure(g, s, f).Width > maxW)
            {
                int lo = 0, hi = s.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    if (Measure(g, s.Substring(0, mid).TrimEnd() + "\u2026", f).Width <= maxW) lo = mid; else hi = mid - 1;
                }
                if (lo == 0) return;
                s = s.Substring(0, lo).TrimEnd() + "\u2026";
            }
            float h = f.GetHeight(g) + 2f;
            using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, new RectangleF(x, cy - h / 2f, maxW + 2f, h), TypoEllipsis);
        }

        public static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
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

        public static void FillRound(Graphics g, Color c, float x, float y, float w, float h, float r)
        {
            if (c.A == 0) return;
            using (GraphicsPath p = RoundRect(x, y, w, h, r))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void FillCircle(Graphics g, Color c, float cx, float cy, float r)
        {
            if (c.A == 0) return;
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, cx - r, cy - r, r * 2f, r * 2f);
        }

        /// <summary>A soft drop shadow made of many faint stacked rounded rects (smooth falloff, no hard band).</summary>
        public static void Shadow(Graphics g, float x, float y, float w, float h, float r, float spread, int maxAlpha)
        {
            const int steps = 12;
            for (int i = steps; i >= 1; i--)
            {
                float t = i / (float)steps;
                float grow = spread * t;
                float falloff = (1f - t);
                int a = (int)Math.Round(maxAlpha * falloff * falloff * falloff / 3f);   // outer rings round to 0 = click-through
                if (a <= 0) continue;
                FillRound(g, Color.FromArgb(Math.Min(255, a), 0, 0, 0), x - grow, y - grow + 2.5f, w + grow * 2f, h + grow * 2f, r + grow);
            }
        }

        public static void RadialGlow(Graphics g, float cx, float cy, float rx, float ry, Color color, int alpha)
        {
            if (alpha <= 0 || rx < 1f || ry < 1f) return;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - rx, cy - ry, rx * 2f, ry * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterPoint = new PointF(cx, cy);
                    pgb.CenterColor = Color.FromArgb(Math.Min(255, alpha), color);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, color) };
                    g.FillPath(pgb, gp);
                }
            }
        }

        static Pen RoundPen(Color c, float w)
        {
            Pen p = new Pen(c, w);
            p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
            return p;
        }

        // ---------- glyphs (drawn as vectors so they stay crisp at any DPI) ----------

        public static void GlyphPlay(Graphics g, Color c, float cx, float cy, float s)
        {
            using (SolidBrush b = new SolidBrush(c))
                g.FillPolygon(b, new PointF[] { new PointF(cx - s * 0.38f, cy - s * 0.55f), new PointF(cx - s * 0.38f, cy + s * 0.55f), new PointF(cx + s * 0.58f, cy) });
        }

        public static void GlyphPause(Graphics g, Color c, float cx, float cy, float s)
        {
            FillRound(g, c, cx - s * 0.42f, cy - s * 0.5f, s * 0.3f, s, s * 0.08f);
            FillRound(g, c, cx + s * 0.12f, cy - s * 0.5f, s * 0.3f, s, s * 0.08f);
        }

        public static void GlyphSkip(Graphics g, Color c, float cx, float cy, float s, bool forward)
        {
            float dir = forward ? 1f : -1f;
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPolygon(b, new PointF[] { new PointF(cx - dir * s * 0.55f, cy - s * 0.42f), new PointF(cx - dir * s * 0.55f, cy + s * 0.42f), new PointF(cx - dir * s * 0.05f, cy) });
                g.FillPolygon(b, new PointF[] { new PointF(cx - dir * s * 0.1f, cy - s * 0.42f), new PointF(cx - dir * s * 0.1f, cy + s * 0.42f), new PointF(cx + dir * s * 0.4f, cy) });
            }
            float bx = forward ? cx + s * 0.42f : cx - s * 0.58f;
            FillRound(g, c, bx, cy - s * 0.42f, s * 0.16f, s * 0.84f, s * 0.06f);
        }

        public static void GlyphEye(Graphics g, Color c, float cx, float cy, float s, bool open)
        {
            using (Pen p = RoundPen(c, Math.Max(1.2f, s * 0.12f)))
            {
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddBezier(cx - s * 0.6f, cy, cx - s * 0.3f, cy - s * 0.45f, cx + s * 0.3f, cy - s * 0.45f, cx + s * 0.6f, cy);
                    gp.AddBezier(cx + s * 0.6f, cy, cx + s * 0.3f, cy + s * 0.45f, cx - s * 0.3f, cy + s * 0.45f, cx - s * 0.6f, cy);
                    g.DrawPath(p, gp);
                }
                if (open) FillCircle(g, c, cx, cy, s * 0.17f);
                else g.DrawLine(p, cx - s * 0.5f, cy + s * 0.45f, cx + s * 0.5f, cy - s * 0.45f);
            }
        }

        public static void GlyphGear(Graphics g, Color c, float cx, float cy, float s)
        {
            using (GraphicsPath gp = new GraphicsPath(FillMode.Winding))
            {
                float body = s * 0.4f, tip = s * 0.58f, half = 0.2f;   // tooth half-width in radians
                gp.AddEllipse(cx - body, cy - body, body * 2f, body * 2f);
                for (int k = 0; k < 8; k++)
                {
                    double a = k * Math.PI / 4.0;
                    gp.AddPolygon(new PointF[] {
                        new PointF(cx + (float)Math.Cos(a - half * 1.3) * body * 0.9f, cy + (float)Math.Sin(a - half * 1.3) * body * 0.9f),
                        new PointF(cx + (float)Math.Cos(a - half * 0.75) * tip, cy + (float)Math.Sin(a - half * 0.75) * tip),
                        new PointF(cx + (float)Math.Cos(a + half * 0.75) * tip, cy + (float)Math.Sin(a + half * 0.75) * tip),
                        new PointF(cx + (float)Math.Cos(a + half * 1.3) * body * 0.9f, cy + (float)Math.Sin(a + half * 1.3) * body * 0.9f) });
                }
                using (Region reg = new Region(gp))
                using (GraphicsPath hole = new GraphicsPath())
                {
                    hole.AddEllipse(cx - s * 0.17f, cy - s * 0.17f, s * 0.34f, s * 0.34f);
                    reg.Exclude(hole);
                    using (SolidBrush b = new SolidBrush(c)) g.FillRegion(b, reg);
                }
            }
        }

        public static void GlyphTimer(Graphics g, Color c, float cx, float cy, float s)
        {
            using (Pen p = RoundPen(c, Math.Max(1.2f, s * 0.12f)))
            {
                g.DrawEllipse(p, cx - s * 0.45f, cy - s * 0.38f, s * 0.9f, s * 0.9f);
                g.DrawLine(p, cx, cy + s * 0.07f, cx, cy - s * 0.18f);
                g.DrawLine(p, cx, cy + s * 0.07f, cx + s * 0.18f, cy + s * 0.15f);
                g.DrawLine(p, cx - s * 0.15f, cy - s * 0.58f, cx + s * 0.15f, cy - s * 0.58f);
            }
        }

        public static void GlyphCamera(Graphics g, Color c, float cx, float cy, float s)
        {
            FillRound(g, c, cx - s * 0.58f, cy - s * 0.32f, s * 0.78f, s * 0.64f, s * 0.14f);
            using (SolidBrush b = new SolidBrush(c))
                g.FillPolygon(b, new PointF[] { new PointF(cx + s * 0.24f, cy - s * 0.05f), new PointF(cx + s * 0.6f, cy - s * 0.3f), new PointF(cx + s * 0.6f, cy + s * 0.3f), new PointF(cx + s * 0.24f, cy + s * 0.05f) });
        }

        public static void GlyphMic(Graphics g, Color c, float cx, float cy, float s)
        {
            FillRound(g, c, cx - s * 0.2f, cy - s * 0.58f, s * 0.4f, s * 0.74f, s * 0.2f);
            using (Pen p = RoundPen(c, Math.Max(1.2f, s * 0.12f)))
            {
                g.DrawArc(p, cx - s * 0.36f, cy - s * 0.3f, s * 0.72f, s * 0.62f, 0, 180);
                g.DrawLine(p, cx, cy + s * 0.32f, cx, cy + s * 0.55f);
            }
        }

        /// <summary>Diagonal "off" stroke drawn over a glyph (muted microphone).</summary>
        public static void Slash(Graphics g, Color c, float cx, float cy, float s)
        {
            using (Pen p = RoundPen(c, Math.Max(1.4f, s * 0.13f)))
                g.DrawLine(p, cx - s * 0.48f, cy - s * 0.52f, cx + s * 0.48f, cy + s * 0.52f);
        }

        public static void GlyphCalendar(Graphics g, Color c, float cx, float cy, float s)
        {
            float w = s * 0.92f, h = s * 0.84f, x = cx - w / 2f, y = cy - h / 2f + s * 0.04f;
            using (Pen p = RoundPen(c, Math.Max(1.2f, s * 0.11f)))
            {
                using (GraphicsPath gp = RoundRect(x, y, w, h, s * 0.18f)) g.DrawPath(p, gp);
                g.DrawLine(p, x + w * 0.28f, y - s * 0.12f, x + w * 0.28f, y + s * 0.14f);
                g.DrawLine(p, x + w * 0.72f, y - s * 0.12f, x + w * 0.72f, y + s * 0.14f);
            }
            FillRound(g, c, x, y, w, h * 0.3f, s * 0.12f);
            float d = s * 0.13f;
            for (int i = 0; i < 3; i++) FillCircle(g, c, x + w * (0.27f + i * 0.23f), y + h * 0.66f, d / 1.6f);
        }

        public static void GlyphClipboard(Graphics g, Color c, float cx, float cy, float s)
        {
            float w = s * 0.74f, h = s * 0.9f, x = cx - w / 2f, y = cy - h / 2f + s * 0.05f;
            using (Pen p = RoundPen(c, Math.Max(1.2f, s * 0.11f)))
            {
                using (GraphicsPath gp = RoundRect(x, y, w, h, s * 0.14f)) g.DrawPath(p, gp);
                g.DrawLine(p, x + w * 0.25f, y + h * 0.45f, x + w * 0.75f, y + h * 0.45f);
                g.DrawLine(p, x + w * 0.25f, y + h * 0.68f, x + w * 0.6f, y + h * 0.68f);
            }
            FillRound(g, c, cx - w * 0.28f, y - s * 0.1f, w * 0.56f, s * 0.22f, s * 0.08f);
        }

        public static void GlyphBolt(Graphics g, Color c, float cx, float cy, float s)
        {
            using (SolidBrush b = new SolidBrush(c))
                g.FillPolygon(b, new PointF[] {
                    new PointF(cx + s * 0.12f, cy - s * 0.62f), new PointF(cx - s * 0.38f, cy + s * 0.08f), new PointF(cx - s * 0.02f, cy + s * 0.08f),
                    new PointF(cx - s * 0.14f, cy + s * 0.62f), new PointF(cx + s * 0.38f, cy - s * 0.1f), new PointF(cx + s * 0.02f, cy - s * 0.1f) });
        }

        public static void GlyphBattery(Graphics g, Color frame, Color fill, float cx, float cy, float s, float level)
        {
            float w = s * 1.1f, h = s * 0.56f, x = cx - w / 2f - s * 0.04f, y = cy - h / 2f;
            using (Pen p = new Pen(frame, Math.Max(1f, s * 0.08f)))
            using (GraphicsPath gp = RoundRect(x, y, w, h, s * 0.12f)) g.DrawPath(p, gp);
            FillRound(g, frame, x + w + s * 0.03f, cy - h * 0.22f, s * 0.08f, h * 0.44f, s * 0.03f);
            float inset = s * 0.1f;
            FillRound(g, fill, x + inset, y + inset, Math.Max(1f, (w - inset * 2f) * Clamp01(level)), h - inset * 2f, s * 0.06f);
        }

        public static void GlyphNote(Graphics g, Color c, float cx, float cy, float s)
        {
            FillCircle(g, c, cx - s * 0.22f, cy + s * 0.34f, s * 0.2f);
            FillCircle(g, c, cx + s * 0.34f, cy + s * 0.22f, s * 0.2f);
            using (Pen p = RoundPen(c, Math.Max(1.2f, s * 0.12f)))
            {
                g.DrawLine(p, cx - s * 0.04f, cy + s * 0.34f, cx - s * 0.04f, cy - s * 0.5f);
                g.DrawLine(p, cx + s * 0.52f, cy + s * 0.22f, cx + s * 0.52f, cy - s * 0.62f);
                g.DrawLine(p, cx - s * 0.04f, cy - s * 0.5f, cx + s * 0.52f, cy - s * 0.62f);
            }
        }

        public static void GlyphSparkle(Graphics g, Color c, float cx, float cy, float s)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPolygon(b, new PointF[] {
                    new PointF(cx, cy - s * 0.62f), new PointF(cx + s * 0.14f, cy - s * 0.14f), new PointF(cx + s * 0.62f, cy),
                    new PointF(cx + s * 0.14f, cy + s * 0.14f), new PointF(cx, cy + s * 0.62f), new PointF(cx - s * 0.14f, cy + s * 0.14f),
                    new PointF(cx - s * 0.62f, cy), new PointF(cx - s * 0.14f, cy - s * 0.14f) });
            }
        }

        /// <summary>Progress ring (0..1), starting at 12 o'clock.</summary>
        public static void Ring(Graphics g, Color track, Color fill, float cx, float cy, float r, float width, float progress)
        {
            using (Pen pt = new Pen(track, width)) g.DrawEllipse(pt, cx - r, cy - r, r * 2f, r * 2f);
            float sweep = 360f * Clamp01(progress);
            if (sweep > 0.5f)
                using (Pen pf = RoundPen(fill, width)) g.DrawArc(pf, cx - r, cy - r, r * 2f, r * 2f, -90f, sweep);
        }

        // ---------- theme motifs ----------

        public static void DrawSun(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            Color c = Color.FromArgb(alpha, col);
            FillCircle(g, c, cx, cy, r * 0.55f);
            using (Pen p = RoundPen(c, Math.Max(1.0f, r * 0.18f)))
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4.0;
                    g.DrawLine(p, cx + (float)Math.Cos(a) * r * 0.82f, cy + (float)Math.Sin(a) * r * 0.82f,
                                  cx + (float)Math.Cos(a) * r * 1.22f, cy + (float)Math.Sin(a) * r * 1.22f);
                }
        }

        public static void DrawSnowflake(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            using (Pen p = RoundPen(Color.FromArgb(alpha, col), Math.Max(1.0f, r * 0.15f)))
                for (int i = 0; i < 3; i++)
                {
                    double a = i * Math.PI / 3.0 + Math.PI / 2.0;
                    float dx = (float)Math.Cos(a) * r, dy = (float)Math.Sin(a) * r;
                    g.DrawLine(p, cx - dx, cy - dy, cx + dx, cy + dy);
                    if (r < 4f) continue;
                    float br = r * 0.3f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float tx = cx + side * dx * 0.6f, ty = cy + side * dy * 0.6f;
                        g.DrawLine(p, tx, ty, tx + side * (float)Math.Cos(a + 0.8) * br, ty + side * (float)Math.Sin(a + 0.8) * br);
                        g.DrawLine(p, tx, ty, tx + side * (float)Math.Cos(a - 0.8) * br, ty + side * (float)Math.Sin(a - 0.8) * br);
                    }
                }
        }

        public static void DrawCrescentMoon(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            using (GraphicsPath moon = new GraphicsPath())
            using (GraphicsPath cut = new GraphicsPath())
            {
                moon.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);
                cut.AddEllipse(cx - r * 0.3f, cy - r * 1.18f, r * 1.9f, r * 1.9f);
                using (Region reg = new Region(moon))
                {
                    reg.Exclude(cut);   // a real cut-out: no background colour needed
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, col))) g.FillRegion(b, reg);
                }
            }
        }

        public static void DrawCloud(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(cx - r * 1.1f, cy - r * 0.3f, r * 1.0f, r * 0.85f);
                p.AddEllipse(cx - r * 0.55f, cy - r * 0.72f, r * 1.15f, r * 1.15f);
                p.AddEllipse(cx + r * 0.15f, cy - r * 0.28f, r * 0.95f, r * 0.82f);
                p.AddRectangle(new RectangleF(cx - r * 0.65f, cy + r * 0.12f, r * 1.3f, r * 0.42f));
                using (Region reg = new Region(p))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, col))) g.FillRegion(b, reg);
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
                using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, col))) g.FillPath(b, lp);
            }
            using (Pen vp = new Pen(Color.FromArgb(alpha / 2, 255, 240, 220), 0.9f)) g.DrawLine(vp, 0, -r * 0.65f, 0, r * 0.85f);
            g.Restore(st);
        }

        public static void DrawThemeMotif(Graphics g, IslandTheme theme, float cx, float cy, float r, int alpha)
        {
            if (alpha <= 0) return;
            switch (theme.Id)
            {
                case "summer": DrawSun(g, cx, cy, r, Color.FromArgb(255, 214, 70), alpha); break;
                case "winter": DrawSnowflake(g, cx, cy, r * 1.05f, Color.FromArgb(200, 240, 255), alpha); break;
                case "morning":
                case "evening":
                {
                    Color top = theme.Id == "morning" ? Color.FromArgb(253, 186, 116) : Color.FromArgb(251, 146, 60);
                    Color bot = theme.Id == "morning" ? Color.FromArgb(253, 224, 71) : Color.FromArgb(232, 121, 249);
                    using (Pen h = RoundPen(Color.FromArgb(alpha, top), Math.Max(1.1f, r * 0.12f)))
                        g.DrawLine(h, cx - r * 1.25f, cy + r * 0.35f, cx + r * 1.25f, cy + r * 0.35f);
                    using (LinearGradientBrush gb = new LinearGradientBrush(new RectangleF(cx - r, cy - r * 0.6f, r * 2, r * 1.2f), Color.FromArgb(alpha, top), Color.FromArgb(alpha, bot), 90f))
                        g.FillPie(gb, cx - r * 0.8f, cy - r * 0.45f, r * 1.6f, r * 1.6f, 180, 180);
                    break;
                }
                case "day":
                    DrawSun(g, cx - r * 0.35f, cy - r * 0.3f, r * 0.55f, Color.FromArgb(245, 158, 11), alpha);
                    DrawCloud(g, cx + r * 0.12f, cy + r * 0.18f, r * 0.72f, Color.White, alpha);
                    break;
                case "afternoon":
                    DrawSun(g, cx, cy - r * 0.15f, r * 0.85f, Color.FromArgb(251, 191, 36), alpha);
                    DrawCloud(g, cx + r * 0.38f, cy + r * 0.35f, r * 0.55f, Color.FromArgb(255, 237, 213), (int)(alpha * 0.85f));
                    break;
                case "night":
                    DrawCrescentMoon(g, cx, cy, r * 0.8f, Color.FromArgb(224, 231, 255), alpha);
                    FillCircle(g, Color.FromArgb(alpha, 224, 231, 255), cx + r * 0.9f, cy - r * 0.7f, 1.2f);
                    FillCircle(g, Color.FromArgb(alpha, 224, 231, 255), cx + r * 0.55f, cy - r * 0.15f, 0.9f);
                    break;
                case "spring":
                    for (int i = 0; i < 5; i++)
                    {
                        double a = i * (2 * Math.PI / 5.0) - Math.PI / 2;
                        FillCircle(g, Color.FromArgb(alpha, 249, 168, 212), cx + (float)Math.Cos(a) * r * 0.48f, cy + (float)Math.Sin(a) * r * 0.48f, r * 0.3f);
                    }
                    FillCircle(g, Color.FromArgb(alpha, 253, 224, 71), cx, cy, r * 0.2f);
                    break;
                case "autumn": DrawLeaf(g, cx, cy, r * 0.9f, 24f, Color.FromArgb(249, 115, 22), alpha); break;
                case "ocean":
                    using (Pen wp = RoundPen(Color.FromArgb(alpha, 45, 212, 191), Math.Max(1.2f, r * 0.13f)))
                    {
                        g.DrawArc(wp, cx - r, cy - r * 0.45f, r, r * 0.7f, 200, 140);
                        g.DrawArc(wp, cx, cy - r * 0.45f, r, r * 0.7f, 20, 140);
                        g.DrawArc(wp, cx - r * 0.8f, cy + r * 0.05f, r, r * 0.6f, 200, 140);
                    }
                    break;
                case "neon": GlyphBolt(g, Color.FromArgb(alpha, 34, 211, 238), cx, cy, r * 1.4f); break;
                case "paper": DrawCloud(g, cx, cy + r * 0.1f, r * 0.95f, Color.FromArgb(129, 140, 248), alpha); break;
                case "contrast": GlyphSparkle(g, Color.FromArgb(alpha, 255, 255, 0), cx, cy, r * 1.3f); break;
                default: GlyphSparkle(g, Color.FromArgb(alpha, theme.Accent1), cx, cy, r * 1.3f); break;
            }
        }
    }
}
