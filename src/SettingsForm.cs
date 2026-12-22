// WinIsland - Settings dialog: live preview, themes, privacy & behaviour toggles, placement.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace WinIsland
{
    /// <summary>A theme card. Drawn at a fixed design size and scaled to whatever size DPI scaling gives it.</summary>
    sealed class ThemeSwatch : Control
    {
        public readonly IslandTheme ThemeData;
        public bool Selected;
        readonly bool wide;
        readonly SizeF design;
        bool hovering;

        public ThemeSwatch(IslandTheme t, bool selected, int w, int h, bool wide)
        {
            ThemeData = t; Selected = selected; this.wide = wide;
            design = new SizeF(w, h);
            Size = new Size(w, h);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            MouseEnter += delegate { hovering = true; Invalidate(); };
            MouseLeave += delegate { hovering = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(SettingsForm.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.ScaleTransform(Width / design.Width, Height / design.Height);
            float w = design.Width, h = design.Height;

            IslandTheme rt = ThemeData.Id == "auto" ? ThemeCatalog.Resolve("auto") : ThemeData;
            using (GraphicsPath card = Gfx.RoundRect(1, 1, w - 2, h - 2, 12))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(0, 0, w, h), rt.BgTop, rt.BgBot, 90f)) g.FillPath(bg, card);
                GraphicsState gs = g.Save();
                g.SetClip(card, CombineMode.Intersect);
                Gfx.RadialGlow(g, w - 20, h / 2f, 54, 38, rt.GlowColor, rt.IsLight ? 50 : 60);
                g.Restore(gs);
                Color bc = Selected ? rt.Accent1 : Color.FromArgb(hovering ? 170 : 60, rt.BorderRgb);
                using (Pen p = new Pen(bc, Selected ? 2.2f : 1f)) g.DrawPath(p, card);
            }

            if (wide)
            {
                Gfx.DrawThemeMotif(g, rt, 28, h / 2f, 11f, 240);
                Gfx.Text(g, "Auto \u2014 follows the time of day", UiFont.Get(13f, true), rt.TextPrimary, 52, h / 2f - 8f);
                Gfx.Text(g, "Morning \u2192 Day \u2192 Afternoon \u2192 Evening \u2192 Night   \u2022   Now: " + rt.Name, UiFont.Get(11f, false), rt.TextSecondary, 52, h / 2f + 9f);
                if (Selected) DrawCheck(g, rt, w - 22, h / 2f);
                else using (Pen ring = new Pen(Color.FromArgb(110, rt.TextSecondary), 1.4f)) g.DrawEllipse(ring, w - 28.5f, h / 2f - 6.5f, 13f, 13f);
                return;
            }

            using (GraphicsPath bar = Gfx.RoundRect(10, 9, w - 20, 4, 2))
            using (LinearGradientBrush gb = new LinearGradientBrush(new RectangleF(9, 9, w - 18, 4), rt.Accent1, rt.Accent2, 0f)) g.FillPath(gb, bar);
            Gfx.DrawThemeMotif(g, rt, w - 19, 35, 7.5f, 225);
            Gfx.Text(g, ThemeData.Name, UiFont.Get(12f, true), rt.TextPrimary, 10, 27);
            Gfx.Text(g, ThemeData.Tag, UiFont.Get(10f, false), rt.TextSecondary, 10, 43);
            if (Selected) DrawCheck(g, rt, w - 13, 12);
        }

        static void DrawCheck(Graphics g, IslandTheme rt, float cx, float cy)
        {
            Gfx.FillCircle(g, rt.Accent1, cx, cy, 6.5f);
            using (Pen p = new Pen(rt.IsLight ? Color.White : rt.BgBot, 1.8f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[] { new PointF(cx - 3f, cy), new PointF(cx - 0.8f, cy + 2.4f), new PointF(cx + 3.2f, cy - 2.4f) });
            }
        }
    }

    /// <summary>Live preview of the island with the selected theme, using the real renderer.</summary>
    sealed class IslandPreview : Control
    {
        public string ThemeId = "auto";
        public int OpacityPct = 100;
        readonly SizeF design;
        static Bitmap sampleArt;

        public IslandPreview(int w, int h)
        {
            design = new SizeF(w, h);
            Size = new Size(w, h);
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        static Bitmap SampleArt()
        {
            if (sampleArt != null) return sampleArt;
            sampleArt = new Bitmap(96, 96);
            using (Graphics g = Graphics.FromImage(sampleArt))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(0, 0, 96, 96), Color.FromArgb(236, 72, 153), Color.FromArgb(59, 130, 246), 45f)) g.FillRectangle(lb, 0, 0, 96, 96);
                Gfx.FillCircle(g, Color.FromArgb(130, 255, 255, 255), 66, 28, 15);
            }
            return sampleArt;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sx = Width / design.Width, sy = Height / design.Height;
            g.ScaleTransform(sx, sy);
            float w = design.Width, h = design.Height;
            using (GraphicsPath stage = Gfx.RoundRect(0, 0, w - 1, h - 1, 14))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(0, 0, w, h), Color.FromArgb(52, 66, 110), Color.FromArgb(128, 92, 150), 20f)) g.FillPath(lb, stage);
                using (Pen p = new Pen(Color.FromArgb(50, 255, 255, 255))) g.DrawPath(p, stage);
            }

            IslandState s = new IslandState();
            s.Theme = ThemeCatalog.Resolve(ThemeId);
            s.W = IslandRenderer.ColW; s.H = IslandRenderer.ColH; s.R = IslandRenderer.ColR;
            s.Now = DateTime.Now;
            MediaSnapshot m = new MediaSnapshot();
            m.Title = "Midnight Drive"; m.Artist = "Neon Coast"; m.Source = "Spotify"; m.Art = SampleArt();
            s.Media = m; s.IsPlaying = true; s.Level = 0.55f; s.Time = 1.3f;
            s.DownBps = 2.4 * 1048576; s.UpBps = 184 * 1024;

            GraphicsState gs = g.Save();
            g.TranslateTransform((w - s.W) / 2f, (h - s.H) / 2f);
            if (OpacityPct >= 100) IslandRenderer.Draw(g, s);
            else
            {
                // Render into a layer so the opacity setting is previewed faithfully.
                int bw = (int)Math.Ceiling((s.W + 40) * sx), bh = (int)Math.Ceiling((s.H + 40) * sy);
                using (Bitmap layer = new Bitmap(Math.Max(1, bw), Math.Max(1, bh)))
                {
                    using (Graphics lg = Graphics.FromImage(layer))
                    {
                        lg.ScaleTransform(sx, sy);
                        lg.TranslateTransform(20, 20);
                        IslandRenderer.Draw(lg, s);
                    }
                    using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                        cm.Matrix33 = OpacityPct / 100f;
                        ia.SetColorMatrix(cm);
                        g.DrawImage(layer, new Rectangle(-20, -20, (int)Math.Ceiling(s.W + 40), (int)Math.Ceiling(s.H + 40)), 0, 0, layer.Width, layer.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            g.Restore(gs);
        }
    }

    sealed class SettingsForm : Form
    {
        public static readonly Color Bg = Color.FromArgb(18, 20, 26);
        static readonly Color Fg = Color.FromArgb(238, 240, 246);
        static readonly Color Muted = Color.FromArgb(150, 156, 172);
        static readonly Color Field = Color.FromArgb(30, 34, 44);

        readonly AppPrefs prefs;
        readonly Action onApply;
        readonly List<ThemeSwatch> swatches = new List<ThemeSwatch>();
        readonly IslandPreview preview;
        CheckBox chkTitle, chkAlerts, chkPrivacy, chkFullscreen, chkStartup, chkPower, chkMeetings, chkClipboard, chkAutoCollapse;
        ComboBox cmbPos, cmbDisplay, cmbKeys;
        TrackBar tbOpacity;
        Label lblOpacity;
        readonly List<string> displayIds = new List<string>();
        bool syncing;

        static readonly string[] PosLabels = { "Top center", "Top left", "Top right", "Bottom center", "Custom (dragged)" };

        public SettingsForm(AppPrefs prefs, Action onApply)
        {
            this.prefs = prefs; this.onApply = onApply;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = AppInfo.Name + " Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg; ForeColor = Fg;
            Font = new Font("Segoe UI", 9f);
            TopMost = true;
            ShowIcon = false;
            const int pad = 22, inner = 546;
            ClientSize = new Size(pad * 2 + inner, 662);

            Controls.Add(MakeLabel(AppInfo.Name, pad, 12, new Font("Segoe UI Semibold", 14f), Fg));
            Controls.Add(MakeLabel("Themes, privacy and placement  \u2022  v" + AppInfo.Version, pad + 1, 43, new Font("Segoe UI", 8.5f), Muted));

            preview = new IslandPreview(inner, 60);
            preview.Location = new Point(pad, 68);
            Controls.Add(preview);

            ThemeSwatch auto = AddSwatch(ThemeCatalog.All[0], pad, 138, inner, 46, true);
            auto.Click += delegate { SelectTheme("auto"); };

            AddRow("TIME OF DAY", 1, 5, pad, 194, inner);
            AddRow("SEASONS", 6, 4, pad, 274, inner);
            AddRow("CLASSIC & MODERN", 10, ThemeCatalog.Selectable - 10, pad, 354, inner);

            Panel div = new Panel();
            div.BackColor = Color.FromArgb(42, 46, 58); div.Location = new Point(pad, 438); div.Size = new Size(inner, 1);
            Controls.Add(div);

            int c2 = pad + 284;
            chkTitle = AddCheck("Show playing title", pad, 450);
            chkAlerts = AddCheck("Live alerts (charging, camera, music)", pad, 474);
            chkPrivacy = AddCheck("Camera && microphone indicator", pad, 498);
            chkFullscreen = AddCheck("Hide over full-screen apps", c2, 450);
            chkStartup = AddCheck("Start with Windows", c2, 474);
            chkPower = AddCheck("Save power on battery", c2, 498);
            chkMeetings = AddCheck("Meeting reminders (Outlook)", pad, 522);
            chkClipboard = AddCheck("\"Copied\" alerts", c2, 522);
            chkAutoCollapse = AddCheck("Auto-close the expanded card", pad, 546);
            Controls.Add(MakeLabel("Shortcuts", c2, 548, Font, Muted));
            cmbKeys = AddCombo(c2 + 70, 544, pad + inner - (c2 + 70));
            cmbKeys.Items.AddRange(Hotkeys.Labels);
            cmbKeys.SelectedIndexChanged += delegate
            {
                if (syncing || cmbKeys.SelectedIndex < 0) return;
                prefs.HotkeyMods = Hotkeys.Keys[cmbKeys.SelectedIndex];
                Commit();
            };
            chkMeetings.CheckedChanged += delegate { if (syncing) return; prefs.MeetingReminders = chkMeetings.Checked; Commit(); };
            chkClipboard.CheckedChanged += delegate { if (syncing) return; prefs.ClipboardAlerts = chkClipboard.Checked; Commit(); };
            chkAutoCollapse.CheckedChanged += delegate { if (syncing) return; prefs.AutoCollapse = chkAutoCollapse.Checked; Commit(); };
            chkPower.CheckedChanged += delegate { if (syncing) return; prefs.PowerSaver = chkPower.Checked; Commit(); };

            chkTitle.CheckedChanged += delegate { if (syncing) return; prefs.ShowTitle = chkTitle.Checked; Commit(); };
            chkAlerts.CheckedChanged += delegate { if (syncing) return; prefs.LiveAlerts = chkAlerts.Checked; Commit(); };
            chkPrivacy.CheckedChanged += delegate { if (syncing) return; prefs.PrivacyIndicator = chkPrivacy.Checked; Commit(); };
            chkFullscreen.CheckedChanged += delegate { if (syncing) return; prefs.HideInFullscreen = chkFullscreen.Checked; Commit(); };
            chkStartup.CheckedChanged += delegate
            {
                if (syncing) return;
                string err;
                if (!StartupShortcut.Set(chkStartup.Checked, out err))
                {
                    syncing = true; chkStartup.Checked = StartupShortcut.IsEnabled; syncing = false;
                    MessageBox.Show(this, "Could not update the Startup shortcut:\n" + err, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            Controls.Add(MakeLabel("Position", pad, 584, Font, Muted));
            cmbPos = AddCombo(pad + 64, 580, 160);
            cmbPos.Items.AddRange(PosLabels);
            cmbPos.SelectedIndexChanged += delegate
            {
                if (syncing || cmbPos.SelectedIndex < 0) return;
                prefs.Position = AppPrefs.PositionKeys[cmbPos.SelectedIndex];
                Commit();
            };

            Controls.Add(MakeLabel("Display", c2, 584, Font, Muted));
            cmbDisplay = AddCombo(c2 + 58, 580, pad + inner - (c2 + 58));
            cmbDisplay.SelectedIndexChanged += delegate
            {
                if (syncing || cmbDisplay.SelectedIndex < 0) return;
                prefs.Monitor = displayIds[cmbDisplay.SelectedIndex];
                if (prefs.Position == "custom") prefs.Position = "top-center";
                Commit();
            };

            Controls.Add(MakeLabel("Opacity", pad, 623, Font, Muted));
            lblOpacity = MakeLabel("100%", pad + 56, 623, new Font("Segoe UI Semibold", 9f), Color.FromArgb(56, 189, 248));
            Controls.Add(lblOpacity);
            tbOpacity = new TrackBar();
            tbOpacity.Minimum = 40; tbOpacity.Maximum = 100; tbOpacity.TickStyle = TickStyle.None;
            tbOpacity.Location = new Point(pad + 100, 617); tbOpacity.Size = new Size(170, 28);
            tbOpacity.BackColor = Bg;
            tbOpacity.Scroll += delegate
            {
                if (syncing) return;
                prefs.OpacityPct = tbOpacity.Value;
                lblOpacity.Text = prefs.OpacityPct + "%";
                preview.OpacityPct = prefs.OpacityPct; preview.Invalidate();
                prefs.SaveSoon();
                if (onApply != null) onApply();
            };
            Controls.Add(tbOpacity);

            Button reset = MakeButton("Reset defaults", pad + inner - 222, 613, 112, Color.FromArgb(46, 30, 36), Color.FromArgb(255, 196, 196), Color.FromArgb(98, 56, 66));
            reset.Click += delegate
            {
                prefs.ResetToDefaults();
                SyncFromPrefs();
                if (onApply != null) onApply();
            };
            Controls.Add(reset);

            Button done = MakeButton("Done", pad + inner - 100, 613, 100, Color.FromArgb(10, 132, 255), Color.White, Color.FromArgb(10, 132, 255));
            done.Click += delegate { Close(); };
            Controls.Add(done);
            AcceptButton = done;
            CancelButton = done;

            ResumeLayout(false);
            PerformLayout();
            SyncFromPrefs();
        }

        void AddRow(string label, int first, int count, int x, int y, int inner)
        {
            Controls.Add(MakeLabel(label, x, y, new Font("Segoe UI Semibold", 7.5f), Color.FromArgb(120, 128, 148)));
            const int gap = 10;
            int w = (inner - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                IslandTheme t = ThemeCatalog.All[first + i];
                ThemeSwatch sw = AddSwatch(t, x + i * (w + gap), y + 16, w, 56, false);
                string id = t.Id;
                sw.Click += delegate { SelectTheme(id); };
            }
        }

        ThemeSwatch AddSwatch(IslandTheme t, int x, int y, int w, int h, bool wide)
        {
            ThemeSwatch sw = new ThemeSwatch(t, prefs.ThemeId == t.Id, w, h, wide);
            sw.Location = new Point(x, y);
            swatches.Add(sw);
            Controls.Add(sw);
            return sw;
        }

        static Label MakeLabel(string text, int x, int y, Font f, Color c)
        {
            Label l = new Label();
            l.Text = text; l.Font = f; l.ForeColor = c; l.Location = new Point(x, y); l.AutoSize = true; l.BackColor = Color.Transparent;
            l.UseMnemonic = false;
            return l;
        }

        CheckBox AddCheck(string text, int x, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text; c.Location = new Point(x, y); c.AutoSize = true; c.ForeColor = Fg; c.BackColor = Bg;
            c.FlatStyle = FlatStyle.Flat;
            c.FlatAppearance.BorderColor = Color.FromArgb(90, 98, 120);
            c.FlatAppearance.CheckedBackColor = Color.FromArgb(10, 132, 255);
            c.Cursor = Cursors.Hand;
            Controls.Add(c);
            return c;
        }

        ComboBox AddCombo(int x, int y, int w)
        {
            ComboBox cb = new ComboBox();
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = Field; cb.ForeColor = Fg;
            cb.Location = new Point(x, y); cb.Width = w;
            Controls.Add(cb);
            return cb;
        }

        static Button MakeButton(string text, int x, int y, int w, Color bg, Color fg, Color border)
        {
            Button b = new Button();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, 32);
            b.FlatStyle = FlatStyle.Flat; b.BackColor = bg; b.ForeColor = fg; b.Cursor = Cursors.Hand;
            b.FlatAppearance.BorderColor = border;
            b.UseVisualStyleBackColor = false;
            return b;
        }

        static void Lock(Control c, string policyName)
        {
            bool locked = Policy.IsLocked(policyName);
            c.Enabled = !locked;
            if (locked && !c.Text.EndsWith(" (managed)") && c is CheckBox) c.Text += " (managed)";
        }

        void SelectTheme(string id)
        {
            prefs.ThemeId = id;
            foreach (ThemeSwatch s in swatches) { s.Selected = s.ThemeData.Id == id; s.Invalidate(); }
            preview.ThemeId = id; preview.Invalidate();
            Commit();
        }

        void Commit()
        {
            prefs.Save();
            preview.Invalidate();
            if (onApply != null) onApply();
        }

        /// <summary>Refreshes every control from the preferences (after a drag, hotkey or reset).</summary>
        public void SyncFromPrefs()
        {
            syncing = true;
            try
            {
                foreach (ThemeSwatch s in swatches) { s.Selected = s.ThemeData.Id == prefs.ThemeId; s.Invalidate(); }
                chkTitle.Checked = prefs.ShowTitle;
                chkAlerts.Checked = prefs.LiveAlerts;
                chkPrivacy.Checked = prefs.PrivacyIndicator;
                chkFullscreen.Checked = prefs.HideInFullscreen;
                chkPower.Checked = prefs.PowerSaver;
                chkMeetings.Checked = prefs.MeetingReminders;
                chkClipboard.Checked = prefs.ClipboardAlerts;
                chkAutoCollapse.Checked = prefs.AutoCollapse;
                cmbKeys.SelectedIndex = Math.Max(0, Array.IndexOf(Hotkeys.Keys, Hotkeys.Normalize(prefs.HotkeyMods)));
                // Settings enforced by the organization (registry policy) cannot be changed here.
                Lock(chkAlerts, "LiveAlerts"); Lock(chkPrivacy, "PrivacyIndicator"); Lock(chkMeetings, "MeetingReminders");
                Lock(chkClipboard, "ClipboardAlerts"); Lock(chkFullscreen, "HideInFullscreen"); Lock(chkPower, "PowerSaver");
                Lock(chkTitle, "ShowTitle"); Lock(chkAutoCollapse, "AutoCollapse"); Lock(cmbKeys, "Hotkeys");
                bool themeLocked = Policy.IsLocked("Theme");
                foreach (ThemeSwatch sw in swatches) sw.Enabled = !themeLocked;
                chkStartup.Checked = StartupShortcut.IsEnabled;
                int pi = Array.IndexOf(AppPrefs.PositionKeys, prefs.Position);
                cmbPos.SelectedIndex = pi >= 0 ? pi : 0;

                cmbDisplay.Items.Clear(); displayIds.Clear();
                Screen[] all = Screen.AllScreens;
                cmbDisplay.Items.Add("Primary display"); displayIds.Add("");
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].Primary) continue;
                    cmbDisplay.Items.Add(string.Format("Display {0}  ({1}\u00d7{2})", i + 1, all[i].Bounds.Width, all[i].Bounds.Height));
                    displayIds.Add(all[i].DeviceName);
                }
                int di = displayIds.IndexOf(prefs.Monitor ?? "");
                cmbDisplay.SelectedIndex = di >= 0 ? di : 0;
                cmbDisplay.Enabled = displayIds.Count > 1;

                tbOpacity.Value = Math.Max(tbOpacity.Minimum, Math.Min(tbOpacity.Maximum, prefs.OpacityPct));
                lblOpacity.Text = prefs.OpacityPct + "%";
                preview.ThemeId = prefs.ThemeId;
                preview.OpacityPct = prefs.OpacityPct;
                preview.Invalidate();
            }
            finally { syncing = false; }
        }
    }
}
