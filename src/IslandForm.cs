// WinIsland - the island window: layout, animation, input, alerts, tray and hotkeys.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Media;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WinIsland
{
    /// <summary>Critically-damped-ish spring used for the island's morphing animation (a little bounce).</summary>
    sealed class Spring
    {
        public float Value, Velocity, Target;
        public bool Settled { get { return Value == Target && Velocity == 0f; } }

        public void Step(float dt)
        {
            const float k = 260f, d = 26f;
            while (dt > 0f)
            {
                float h = Math.Min(dt, 1f / 240f);
                float acc = (Target - Value) * k - Velocity * d;
                Velocity += acc * h;
                Value += Velocity * h;
                dt -= h;
            }
            if (Math.Abs(Target - Value) < 0.002f && Math.Abs(Velocity) < 0.02f) { Value = Target; Velocity = 0f; }
        }
    }

    sealed class IslandForm : Form
    {
        const int HK_VISIBLE = 9001, HK_TITLE = 9002, HK_EXPAND = 9003, HK_FOCUS = 9004, HK_MIC = 9005;
        static readonly int[] HotkeyIds = { HK_VISIBLE, HK_TITLE, HK_EXPAND, HK_FOCUS, HK_MIC };

        readonly AppPrefs prefs;
        IslandTheme theme;
        readonly BackgroundMonitor monitor = new BackgroundMonitor();
        readonly CalendarMonitor calendar = new CalendarMonitor();
        readonly SystemMonitor sys = new SystemMonitor();
        readonly LayeredSurface surface = new LayeredSurface();
        readonly Spring expandSpring = new Spring(), toastSpring = new Spring();
        readonly Timer frameTimer, dataTimer;
        readonly Stopwatch clock = Stopwatch.StartNew();
        double lastFrameSec;
        int dataTicks;

        bool expanded, userShown = true, autoHidden, hovered, locked;
        bool dragging, dragMoved;
        Point dragStartCursor;
        float dragStartCenterX, dragStartPillTop;
        int hoverBtn = Btn.None;

        // placement (physical screen pixels)
        float scale = 1f;
        Rectangle work;
        Screen screen;
        float anchorX, anchorY;   // pill centre-x, and pill top (or bottom when anchorBottom)
        bool anchorBottom;

        // live data
        MediaSnapshot media = MediaSnapshot.Empty;
        Bitmap shownArt;
        PrivacySnapshot privacy = PrivacySnapshot.None;
        float level;
        readonly float[] levelHistory = new float[96];
        int levelHistoryPos;
        double lastHistoryPush;
        int silentTicks;
        bool peakPlaying;
        DateTime manualPlayUntil = DateTime.MinValue;
        bool manualPlaying;

        // alerts
        readonly Queue<Toast> toastQueue = new Queue<Toast>();
        Toast toast;
        DateTime toastUntil = DateTime.MinValue;
        bool primed;              // first data tick seen (suppresses alerts at startup)
        string lastTrackKey = "";
        int lastBattery = -2;
        bool lastCharging, warned20, warned10;

        // focus timer
        bool focusActive;
        DateTime focusStart, focusEnd;

        // meeting companion
        Meeting meeting;
        string meetingWhen = "";
        readonly Dictionary<string, bool> alertedSoon = new Dictionary<string, bool>(), alertedStart = new Dictionary<string, bool>();
        bool micKnown, micMuted, callActive;
        DateTime callStart;
        readonly MutedTalkDetector mutedTalk = new MutedTalkDetector();

        // behaviour
        DateTime lastInteractionUtc = DateTime.UtcNow;
        DateTime lastClipboardUtc = DateTime.MinValue;
        bool clipboardListening;
        string hotkeyConflicts = "";
        bool reduceMotion;
        string lastA11y = "";

        NotifyIcon tray;
        ContextMenuStrip menu;
        ToolStripMenuItem miExpand, miTitle, miShow, miFocus, miMic, miJoin;
        SettingsForm settings;

        public IslandForm()
        {
            prefs = AppPrefs.Load();
            Policy.Apply(prefs);
            theme = ThemeCatalog.Resolve(prefs.ThemeId);

            Text = AppInfo.Name;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Size = new Size(1, 1);
            Cursor = Cursors.Hand;
            Location = new Point(-2000, -2000);
            AccessibleRole = AccessibleRole.StatusBar;
            AccessibleName = AppInfo.Name;

            BuildMenu();
            ContextMenuStrip = menu;

            tray = new NotifyIcon();
            tray.Text = AppInfo.Name + " (click to show/hide)";
            tray.Icon = MakeTrayIcon(theme.Accent1);
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) SetUserShown(!userShown); };

            MouseEnter += delegate { hovered = true; lastInteractionUtc = DateTime.UtcNow; RequestFrame(); };
            MouseLeave += delegate { hovered = false; hoverBtn = Btn.None; RequestFrame(); };
            MouseDown += OnMouseDownIsland;
            MouseMove += OnMouseMoveIsland;
            MouseUp += OnMouseUpIsland;

            frameTimer = new Timer();
            frameTimer.Interval = 15;
            frameTimer.Tick += delegate { Frame(); };

            dataTimer = new Timer();
            dataTimer.Interval = 1000;
            dataTimer.Tick += delegate { DataTick(); };

            monitor.PrivacyEnabled = prefs.PrivacyIndicator;
            calendar.Enabled = prefs.MeetingReminders;
            reduceMotion = !SystemInformation.UIEffectsEnabled;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
        }

        void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (InvokeRequired) { BeginInvoke(new MethodInvoker(delegate { OnSessionSwitch(sender, e); })); return; }
            if (e.Reason == SessionSwitchReason.SessionLock || e.Reason == SessionSwitchReason.ConsoleDisconnect || e.Reason == SessionSwitchReason.RemoteDisconnect)
            {
                locked = true;
                frameTimer.Stop();
                monitor.Paused = true;
            }
            else if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.ConsoleConnect || e.Reason == SessionSwitchReason.RemoteConnect)
            {
                locked = false;
                monitor.Paused = false;
                monitor.PollNow();
                presentedSig = null;
                RequestFrame();
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
                return cp;
            }
        }

        // Layered windows are painted with UpdateLayeredWindow; WinForms painting is not used.
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterHotKeys();
            UpdateClipboardListener();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            sys.Sample();
            monitor.Start();
            calendar.Start();
            UpdatePlacement();
            dataTimer.Start();
            DataTick();
            RequestFrame();
            StartupShortcut.RefreshIfEnabled();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY)
            {
                switch (m.WParam.ToInt32())
                {
                    case HK_VISIBLE: SetUserShown(!userShown); return;
                    case HK_TITLE: SetTitleVisible(!prefs.ShowTitle); return;
                    case HK_EXPAND: if (!userShown) SetUserShown(true); ToggleExpand(); return;
                    case HK_FOCUS: ToggleFocus(25); return;
                    case HK_MIC: ToggleMic(); return;
                }
            }
            else if (m.Msg == Native.WM_CLIPBOARDUPDATE)
            {
                OnClipboardChanged();
                return;
            }
            else if (m.Msg == Native.WM_NCHITTEST)
            {
                // Let clicks on the soft shadow fall through to the pill's own hit area only.
                base.WndProc(ref m);
                Point p = PointToClient(new Point((short)(m.LParam.ToInt64() & 0xFFFF), (short)((m.LParam.ToInt64() >> 16) & 0xFFFF)));
                PointF lp = ToLogical(p);
                if (lp.X < 0 || lp.Y < 0 || lp.X > CurW() || lp.Y > CurH()) m.Result = new IntPtr(Native.HTTRANSPARENT);
                return;
            }
            else if (m.Msg == Native.WM_DISPLAYCHANGE || m.Msg == Native.WM_DPICHANGED)
            {
                base.WndProc(ref m);
                UpdatePlacement();
                RequestFrame();
                return;
            }
            base.WndProc(ref m);
        }

        /// <summary>(Re-)registers the global shortcuts with the chosen modifiers; remembers any taken by other apps.</summary>
        void RegisterHotKeys()
        {
            if (!IsHandleCreated) return;
            foreach (int id in HotkeyIds) Native.UnregisterHotKey(Handle, id);
            hotkeyConflicts = "";
            uint mods = Hotkeys.Modifiers(prefs.HotkeyMods);
            if (mods == 0) return;   // shortcuts turned off
            for (int i = 0; i < HotkeyIds.Length; i++)
            {
                char letter = Hotkeys.Letters[i];
                if (!Native.RegisterHotKey(Handle, HotkeyIds[i], mods | Native.MOD_NOREPEAT, (uint)letter))
                    hotkeyConflicts += (hotkeyConflicts.Length > 0 ? ", " : "") + Hotkeys.Combo(prefs.HotkeyMods, letter);
            }
        }

        void UpdateClipboardListener()
        {
            if (!IsHandleCreated) return;
            bool want = prefs.ClipboardAlerts;
            if (want == clipboardListening) return;
            if (want) clipboardListening = Native.AddClipboardFormatListener(Handle);
            else { Native.RemoveClipboardFormatListener(Handle); clipboardListening = false; }
        }

        void OnClipboardChanged()
        {
            if (!prefs.ClipboardAlerts || !primed || !EffectiveVisible) return;
            DateTime now = DateTime.UtcNow;
            if ((now - lastClipboardUtc).TotalMilliseconds < 700) return;   // apps often announce one copy several times
            lastClipboardUtc = now;
            string[] d = null;
            try { d = ClipboardAlerts.Describe(); } catch (Exception ex) { Log.Error("Clipboard", ex); }
            if (d != null) Enqueue(new Toast(ToastKind.Clipboard, d[0], d[1], ""));
        }

        // ================================================================== geometry & placement

        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        float ExpandT { get { return Math.Max(-0.06f, Math.Min(1.06f, expandSpring.Value)); } }
        float ToastT { get { return Math.Max(-0.06f, Math.Min(1.06f, toastSpring.Value)); } }

        float CurW() { return Lerp(Lerp(IslandRenderer.ColW, IslandRenderer.ToastW, ToastT), IslandRenderer.ExpW, ExpandT); }
        float CurH() { return Lerp(Lerp(IslandRenderer.ColH, IslandRenderer.ToastH, ToastT), IslandRenderer.ExpH, ExpandT); }
        float CurR() { return Lerp(Lerp(IslandRenderer.ColR, IslandRenderer.ToastR, ToastT), IslandRenderer.ExpR, ExpandT); }

        Screen TargetScreen()
        {
            if (!string.IsNullOrEmpty(prefs.Monitor))
                foreach (Screen s in Screen.AllScreens) if (s.DeviceName == prefs.Monitor) return s;
            return Screen.PrimaryScreen;
        }

        /// <summary>Recomputes the monitor, DPI scale and anchor point from the preferences.</summary>
        void UpdatePlacement()
        {
            screen = TargetScreen();
            work = screen.WorkingArea;
            scale = Native.ScaleAt(new Point(work.Left + work.Width / 2, work.Top + work.Height / 2));
            float edge = 10f * scale, side = 18f * scale;
            float colHalf = IslandRenderer.ColW * scale / 2f;
            anchorBottom = false;
            switch (prefs.Position)
            {
                case "top-left": anchorX = work.Left + side + colHalf; anchorY = work.Top + edge; break;
                case "top-right": anchorX = work.Right - side - colHalf; anchorY = work.Top + edge; break;
                case "bottom-center": anchorX = work.Left + work.Width / 2f; anchorY = work.Bottom - edge; anchorBottom = true; break;
                case "custom":
                    anchorX = work.Left + prefs.CustomX * work.Width;
                    float py = work.Top + prefs.CustomY * work.Height;
                    anchorBottom = prefs.CustomY > 0.5f;
                    anchorY = py;
                    break;
                default: anchorX = work.Left + work.Width / 2f; anchorY = work.Top + edge; break;
            }
        }

        /// <summary>Window rectangle (physical px) for the current animated size, clamped to the work area.</summary>
        Rectangle WindowRect(out float pillX, out float pillY)
        {
            float w = CurW() * scale, h = CurH() * scale, m = IslandRenderer.Margin * scale, pad = 6f * scale;
            pillX = anchorX - w / 2f;
            pillY = anchorBottom ? anchorY - h : anchorY;
            pillX = Math.Max(work.Left + pad, Math.Min(work.Right - pad - w, pillX));
            pillY = Math.Max(work.Top + pad * 0.5f, Math.Min(work.Bottom - pad * 0.5f - h, pillY));
            int x = (int)Math.Floor(pillX - m), y = (int)Math.Floor(pillY - m);
            return new Rectangle(x, y, (int)Math.Ceiling(w + m * 2f) + 1, (int)Math.Ceiling(h + m * 2f) + 1);
        }

        PointF ToLogical(Point client)
        {
            float pillX, pillY;
            Rectangle r = WindowRect(out pillX, out pillY);
            float ox = pillX - r.X, oy = pillY - r.Y;
            return new PointF((client.X - ox) / scale, (client.Y - oy) / scale);
        }

        // ================================================================== frame loop

        void RequestFrame()
        {
            if (!frameTimer.Enabled) { lastFrameSec = clock.Elapsed.TotalSeconds; frameTimer.Start(); }
        }

        bool EffectiveVisible { get { return userShown && !autoHidden && !locked; } }

        bool IsPlaying
        {
            get
            {
                if (DateTime.UtcNow < manualPlayUntil) return manualPlaying;
                if (media.HasPlaybackState) return media.IsPlaying;
                return media.HasMedia && peakPlaying;   // window-title fallback: media found + speakers active
            }
        }

        /// <summary>Frames per second for the equalizer/waveform, or 0 for none. Lower on battery; none in battery saver.</summary>
        int LiveFps()
        {
            if (!EffectiveVisible || locked || !IsPlaying) return 0;
            bool onBattery = sys.Battery >= 0 && !sys.Charging;
            if (sys.BatterySaver || reduceMotion) return 0;                   // battery saver / animations off: no motion
            bool exp = ExpandT > 0.5f;
            if (onBattery && prefs.PowerSaver) return exp ? 15 : 8;
            return exp ? 30 : 15;
        }

        void Frame()
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, Math.Max(0.001, now - lastFrameSec));
            lastFrameSec = now;

            expandSpring.Step(dt);
            toastSpring.Step(dt);
            if (reduceMotion)
            {
                // Windows "Animation effects" is off: change shape instantly.
                expandSpring.Value = expandSpring.Target; expandSpring.Velocity = 0f;
                toastSpring.Value = toastSpring.Target; toastSpring.Velocity = 0f;
            }
            if (toast != null && toastSpring.Target == 0f && toastSpring.Value <= 0.001f) { toast = null; ShowNextToast(); }

            int fps = LiveFps();
            if (fps > 0)
            {
                float peak = AudioMeter.GetPeak();
                float target = peak < 0f ? 0.35f : (float)Math.Min(1.0, Math.Sqrt(peak));
                level = target > level ? level + (target - level) * 0.6f : level * 0.86f + target * 0.14f;
                if (now - lastHistoryPush >= 0.05)
                {
                    lastHistoryPush = now;
                    levelHistory[levelHistoryPos % levelHistory.Length] = level;
                    levelHistoryPos = (levelHistoryPos + 1) % (levelHistory.Length * 1000);
                }
            }

            Render(fps > 0);

            bool animating = !expandSpring.Settled || !toastSpring.Settled;
            if (animating) frameTimer.Interval = 15;
            else if (fps > 0) frameTimer.Interval = 1000 / fps;
            else frameTimer.Stop();
        }

        IslandState BuildState()
        {
            IslandState s = new IslandState();
            s.Theme = theme;
            s.ModeLabel = prefs.ThemeId == "auto" ? "Auto \u2022 " + theme.Name : theme.Name + " theme";
            s.W = CurW(); s.H = CurH(); s.R = CurR();
            float e = Gfx.Clamp01(ExpandT), t = Gfx.Clamp01(ToastT);
            s.ExpandedAlpha = Gfx.Clamp01((e - 0.55f) / 0.45f);
            s.CollapsedAlpha = Gfx.Clamp01(1f - e / 0.35f) * Gfx.Clamp01(1f - t / 0.45f);
            s.ToastAlpha = Gfx.Clamp01((t - 0.45f) / 0.55f) * Gfx.Clamp01(1f - e / 0.35f);
            s.Toast = toast;
            s.Media = media;
            s.ShowTitle = prefs.ShowTitle;
            s.IsPlaying = IsPlaying;
            s.Level = level;
            s.LevelHistory = levelHistory;
            s.LevelHistoryPos = levelHistoryPos % levelHistory.Length;
            s.Time = (float)clock.Elapsed.TotalSeconds;
            s.DownBps = sys.DownBps; s.UpBps = sys.UpBps; s.Cpu = sys.Cpu; s.Ram = sys.Ram;
            s.Battery = sys.Battery; s.Charging = sys.Charging;
            s.PrivacyEnabled = prefs.PrivacyIndicator;
            s.Privacy = privacy;
            s.Now = DateTime.Now;
            s.FocusActive = focusActive;
            if (focusActive)
            {
                TimeSpan total = focusEnd - focusStart, left = focusEnd - DateTime.Now;
                if (left < TimeSpan.Zero) left = TimeSpan.Zero;
                s.FocusLeft = left;
                s.FocusProgress = total.TotalSeconds > 0 ? (float)(1.0 - left.TotalSeconds / total.TotalSeconds) : 1f;
            }
            s.Meeting = meeting;
            s.MeetingWhen = meetingWhen;
            s.MeetingOnPill = meeting != null && MeetingLogic.ShowOnPill(meeting, s.Now);
            s.MicKnown = micKnown; s.MicMuted = micMuted;
            s.CallActive = callActive;
            if (callActive)
            {
                s.CallElapsed = DateTime.UtcNow - callStart;
                s.CallApp = privacy.MicrophoneApp;
            }
            s.HoverBtn = hoverBtn;
            s.Hovered = hovered;
            return s;
        }

        // Frame cache: the static picture is drawn once and reused until something visible changes.
        Bitmap frameCache;
        string frameSig, presentedSig;
        readonly List<LiveItem> frameLive = new List<LiveItem>();
        readonly PerfStats perf = new PerfStats();

        /// <summary>A compact description of everything the static layer shows. Same signature = same picture.</summary>
        string Signature(IslandState st, Rectangle r, float ox, float oy)
        {
            System.Text.StringBuilder b = new System.Text.StringBuilder(256);
            System.Globalization.CultureInfo ic = System.Globalization.CultureInfo.InvariantCulture;
            b.Append(st.Theme.Id).Append('|').Append(r.Width).Append('x').Append(r.Height).Append('|')
             .Append(ox.ToString("0.0", ic)).Append(',').Append(oy.ToString("0.0", ic)).Append('|').Append(scale.ToString("0.00", ic)).Append('|')
             .Append(st.W.ToString("0.0", ic)).Append(st.H.ToString("0.0", ic)).Append('|')
             .Append(st.CollapsedAlpha.ToString("0.00", ic)).Append(st.ToastAlpha.ToString("0.00", ic)).Append(st.ExpandedAlpha.ToString("0.00", ic)).Append('|')
             .Append(st.Hovered ? 'h' : '-').Append(st.HoverBtn).Append('|')
             .Append(IslandRenderer.ShortTime(st.Now)).Append(st.Now.Day).Append('|')
             .Append(IslandRenderer.FmtCompact(st.DownBps)).Append(IslandRenderer.FmtCompact(st.UpBps)).Append('|');
            if (st.ExpandedAlpha > 0f)
                b.Append(IslandRenderer.FmtFull(st.DownBps)).Append(IslandRenderer.FmtFull(st.UpBps)).Append((int)st.Cpu).Append(',').Append(st.Ram).Append('|');
            b.Append(st.Battery).Append(st.Charging ? 'c' : '-').Append('|')
             .Append(st.ShowTitle ? 't' : '-').Append(st.IsPlaying ? 'p' : '-').Append(st.Media.TrackKey).Append('|')
             .Append(st.Media.Art == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(st.Media.Art)).Append('|');
            if (st.Media.HasTimeline && st.ExpandedAlpha > 0f)
                b.Append((int)st.Media.LivePosition(DateTime.UtcNow).TotalSeconds).Append('/').Append((int)st.Media.Duration.TotalSeconds).Append('|');
            b.Append(st.PrivacyEnabled ? 'v' : '-').Append(st.Privacy.Camera ? 'C' : '-').Append(st.Privacy.Microphone ? 'M' : '-')
             .Append(st.Privacy.CameraApp).Append(st.Privacy.MicrophoneApp).Append('|')
             .Append(st.FocusActive ? (int)st.FocusLeft.TotalSeconds : -1).Append('|')
             .Append(st.Toast == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(st.Toast)).Append('|')
             .Append(st.ModeLabel).Append('|')
             .Append(st.Meeting == null ? "" : st.Meeting.Key + st.Meeting.JoinUrl.Length).Append(st.MeetingWhen).Append(st.MeetingOnPill ? 'P' : '-').Append('|')
             .Append(st.MicKnown ? (st.MicMuted ? 'm' : 'u') : '-').Append(st.CallActive ? (int)st.CallElapsed.TotalSeconds : -1).Append(st.CallApp);
            return b.ToString();
        }

        void Render() { Render(false); }

        void Render(bool liveTick)
        {
            if (!EffectiveVisible || locked || !IsHandleCreated) return;
            if (!Visible) Show();
            IslandState st = BuildState();
            float pillX, pillY;
            Rectangle r = WindowRect(out pillX, out pillY);
            float ox = pillX - r.X, oy = pillY - r.Y, sc = scale;
            byte opacity = (byte)Math.Max(40, Math.Min(255, prefs.OpacityPct * 255 / 100));
            long t0 = Stopwatch.GetTimestamp();
            try
            {
                bool settled = expandSpring.Settled && toastSpring.Settled;
                if (!settled)
                {
                    // Morphing: the shape changes every frame, so draw everything directly (lasts ~0.4 s).
                    frameSig = null; presentedSig = null;
                    surface.Present(Handle, r.X, r.Y, r.Width, r.Height, opacity, true, delegate(Graphics g)
                    {
                        g.TranslateTransform(ox, oy);
                        g.ScaleTransform(sc, sc);
                        IslandRenderer.Draw(g, st);
                    });
                }
                else
                {
                    string sig = Signature(st, r, ox, oy) + "|o" + opacity;
                    if (sig != frameSig || frameCache == null || frameCache.Width != r.Width || frameCache.Height != r.Height)
                    {
                        if (frameCache == null || frameCache.Width != r.Width || frameCache.Height != r.Height)
                        {
                            if (frameCache != null) frameCache.Dispose();
                            frameCache = new Bitmap(r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                        }
                        using (Graphics g = Graphics.FromImage(frameCache))
                        {
                            g.Clear(Color.Transparent);
                            g.TranslateTransform(ox, oy);
                            g.ScaleTransform(sc, sc);
                            frameLive.Clear();
                            st.Live = frameLive;
                            IslandRenderer.Draw(g, st);
                            st.Live = null;
                        }
                        frameSig = sig;
                    }
                    else if (!liveTick && sig == presentedSig)
                    {
                        return;   // nothing on screen would change: skip the update entirely
                    }

                    Bitmap cache = frameCache;
                    surface.Present(Handle, r.X, r.Y, r.Width, r.Height, opacity, false, delegate(Graphics g)
                    {
                        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                        g.DrawImage(cache, new Rectangle(0, 0, cache.Width, cache.Height), 0, 0, cache.Width, cache.Height, GraphicsUnit.Pixel);
                        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
                        if (frameLive.Count > 0)
                        {
                            g.TranslateTransform(ox, oy);
                            g.ScaleTransform(sc, sc);
                            IslandRenderer.DrawLive(g, st, frameLive);
                        }
                    });
                    presentedSig = sig;
                }
            }
            catch (Exception ex) { Log.Error("Render", ex); }
            finally { perf.AddFrame(Stopwatch.GetTimestamp() - t0); }
        }

        // ================================================================== data tick (1 s)

        void DataTick()
        {
            dataTicks++;
            perf.Tick();

            // Hidden by the user, behind a full-screen app, or the PC is locked: do almost nothing.
            bool active = EffectiveVisible && !locked;
            monitor.Paused = !active;
            calendar.Paused = !active;
            if (dataTicks % 10 == 0) reduceMotion = !SystemInformation.UIEffectsEnabled;

            IslandTheme resolved = ThemeCatalog.Resolve(prefs.ThemeId);
            if (resolved.Id != theme.Id)
            {
                bool autoSwitch = prefs.ThemeId == "auto" && primed && active;
                ApplyTheme();
                if (autoSwitch) Enqueue(new Toast(ToastKind.Theme, ThemeCatalog.Greeting(theme), theme.Name + " theme is on", ""));
            }

            // focus timer (runs even while hidden)
            if (focusActive && DateTime.Now >= focusEnd)
            {
                int mins = (int)Math.Round((focusEnd - focusStart).TotalMinutes);
                focusActive = false;
                ForceToast(new Toast(ToastKind.Focus, "Focus session complete", mins + " minutes \u2022 time for a break", ""));
                try { SystemSounds.Asterisk.Play(); } catch { }
            }

            // auto-hide over full-screen apps (games, videos, presentations) - a few cheap window queries
            if (userShown && !locked)
            {
                bool fs = prefs.HideInFullscreen && SystemMonitor.ForegroundIsFullscreen(Handle, screen);
                if (fs != autoHidden) { autoHidden = fs; ApplyVisibility(); active = EffectiveVisible; monitor.Paused = !active; }
            }
            if (!active) { primed = false; return; }   // re-prime on return so stale changes don't fire alerts

            sys.Sample();
            if (dataTicks % 30 == 0 && (IsPlaying || !media.HasPlaybackState)) AudioMeter.Reset();   // follow headphone/speaker switches

            // media
            MediaSnapshot m = monitor.Media;
            if (!ReferenceEquals(m, media))
            {
                if (m.Art != null && !ReferenceEquals(m.Art, shownArt))
                {
                    Bitmap old = shownArt;
                    shownArt = m.Art;
                    if (old != null) old.Dispose();
                }
                media = m;
                string key = m.HasMedia ? m.TrackKey : "";
                if (key != lastTrackKey)
                {
                    if (primed && key.Length > 0 && prefs.ShowTitle && m.FromSystemSession && m.IsPlaying)
                        Enqueue(new Toast(ToastKind.Music, m.Title, JoinNonEmpty(m.Artist, m.Source), ""));
                    lastTrackKey = key;
                }
            }

            // play state fallback from the speaker level (only when Windows didn't tell us)
            if (!media.HasPlaybackState && media.HasMedia)
            {
                float peak = AudioMeter.GetPeak();
                if (peak >= 0f)
                {
                    if (peak > 0.002f) { silentTicks = 0; peakPlaying = true; }
                    else if (++silentTicks >= 3) peakPlaying = false;
                }
            }

            // camera / microphone
            PrivacySnapshot p = prefs.PrivacyIndicator ? monitor.Privacy : PrivacySnapshot.None;
            if (primed)
            {
                if (p.Camera && !privacy.Camera) Enqueue(new Toast(ToastKind.Camera, "Camera is on", p.CameraApp + " is using your camera", ""));
                if (p.Microphone && !privacy.Microphone) Enqueue(new Toast(ToastKind.Microphone, "Microphone is on", p.MicrophoneApp + " is using your microphone", ""));
            }
            privacy = p;

            // calls: an app is using the microphone
            bool inCall = p.Microphone;
            if (inCall && !callActive) callStart = DateTime.UtcNow;
            callActive = inCall;

            // microphone mute state (cheap COM read; only when it can be seen)
            if (callActive || expanded || dataTicks % 5 == 0)
            {
                bool? mm = MicControl.IsMuted();
                micKnown = mm.HasValue; micMuted = mm.HasValue && mm.Value;
            }
            if (callActive && micMuted && mutedTalk.Sample(true, true, MicControl.InputPeak(), DateTime.UtcNow))
                EnqueueAlways(new Toast(ToastKind.MicMuted, "You're muted", "Click the mic or press " + ShortcutOr(Hotkeys.Mic, "the mic button") + " to unmute", ""));
            else if (!callActive || !micMuted) mutedTalk.Sample(false, false, -1f, DateTime.UtcNow);

            // meetings (Outlook)
            UpdateMeeting();

            // battery
            if (sys.Battery >= 0)
            {
                if (primed && lastBattery >= 0 && sys.Charging != lastCharging)
                {
                    if (sys.Charging) Enqueue(new Toast(ToastKind.Charging, "Charging", "Power connected", sys.Battery + "%"));
                    else Enqueue(new Toast(ToastKind.Unplugged, "On battery", "Power disconnected", sys.Battery + "%"));
                }
                if (sys.Charging || sys.Battery > 25) { warned20 = false; warned10 = false; }
                if (primed && !sys.Charging)
                {
                    if (sys.Battery <= 10 && !warned10) { warned10 = true; warned20 = true; Enqueue(new Toast(ToastKind.BatteryLow, "Battery very low", "Plug in now", sys.Battery + "%")); }
                    else if (sys.Battery <= 20 && !warned20) { warned20 = true; Enqueue(new Toast(ToastKind.BatteryLow, "Battery low", "Plug in soon", sys.Battery + "%")); }
                }
                lastCharging = sys.Charging;
            }
            lastBattery = sys.Battery;

            // toast expiry
            if (toast != null && toastSpring.Target > 0f && DateTime.UtcNow >= toastUntil) { toastSpring.Target = 0f; }

            // the expanded card closes itself after 8 s without the mouse on it
            if (expanded && prefs.AutoCollapse && !hovered && !dragging && (DateTime.UtcNow - lastInteractionUtc).TotalSeconds >= 8)
                ToggleExpand();

            // one-time hints
            if (primed && !prefs.FirstRunDone)
            {
                prefs.FirstRunDone = true; prefs.Save();
                EnqueueAlways(new Toast(ToastKind.Welcome, "Welcome to " + AppInfo.Name, "Click to expand \u2022 right-click for settings", ""));
            }
            if (primed && hotkeyConflicts.Length > 0)
            {
                EnqueueAlways(new Toast(ToastKind.Info, "Shortcut taken by another app", hotkeyConflicts + " \u2022 change it in Settings", ""));
                hotkeyConflicts = "";
            }

            if (dataTicks % 5 == 0 && IsHandleCreated)
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);

            primed = true;
            UpdateAccessibleName();
            RequestFrame();   // renders once; skipped entirely if nothing visible changed
        }

        void UpdateMeeting()
        {
            CalendarSnapshot cs = prefs.MeetingReminders ? calendar.Snapshot : CalendarSnapshot.None;
            if (testMeetings != null) { cs = new CalendarSnapshot(); cs.Items = testMeetings; cs.Available = true; }
            DateTime now = DateTime.Now;
            meeting = MeetingLogic.Relevant(cs.Items, now, TimeSpan.FromHours(12));
            meetingWhen = MeetingLogic.When(meeting, now);
            if (meeting == null || !primed) return;
            switch (MeetingLogic.Due(meeting, now))
            {
                case MeetingLogic.Alert.Soon:
                    if (Once(alertedSoon, meeting.Key))
                        EnqueueAlways(new Toast(ToastKind.Meeting, meeting.Subject, "Starts " + meetingWhen + (meeting.JoinUrl.Length > 0 ? " \u2022 click to join" : ""), ""));
                    break;
                case MeetingLogic.Alert.Starting:
                    if (Once(alertedStart, meeting.Key))
                    {
                        alertedSoon[meeting.Key] = true;
                        string svc = meeting.Service;
                        EnqueueAlways(new Toast(ToastKind.Meeting, meeting.Subject, "Starting now" + (svc.Length > 0 ? " on " + svc + " \u2022 click to join" : ""), ""));
                    }
                    break;
            }
            if (alertedSoon.Count > 200) { alertedSoon.Clear(); alertedStart.Clear(); }
        }

        static bool Once(Dictionary<string, bool> seen, string key)
        {
            if (seen.ContainsKey(key)) return false;
            seen[key] = true;
            return true;
        }

        void UpdateAccessibleName()
        {
            try
            {
                string d = IslandRenderer.Describe(BuildState());
                if (d == lastA11y) return;
                lastA11y = d;
                AccessibleName = d;
                AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
            }
            catch { }
        }

        string ShortcutOr(char letter, string fallback)
        {
            string c = Hotkeys.Combo(prefs.HotkeyMods, letter);
            return c.Length > 0 ? c : fallback;
        }

        static string JoinNonEmpty(string a, string b)
        {
            if (string.IsNullOrEmpty(a)) return b ?? "";
            if (string.IsNullOrEmpty(b)) return a;
            return a + " \u2022 " + b;
        }

        // ================================================================== alerts (live activities)

        void Enqueue(Toast t)
        {
            if (!prefs.LiveAlerts) return;
            EnqueueAlways(t);
        }

        /// <summary>For alerts with their own setting (meetings, mic, hints): shown even if live alerts are off.</summary>
        void EnqueueAlways(Toast t)
        {
            if (!EffectiveVisible) return;
            if (expanded) return;   // the expanded card already shows everything
            if (toastQueue.Count >= 3) toastQueue.Dequeue();
            toastQueue.Enqueue(t);
            if (toast == null) ShowNextToast();
        }

        /// <summary>For alerts the user asked for (focus timer): shown even if live alerts are off.</summary>
        void ForceToast(Toast t)
        {
            if (!EffectiveVisible) return;
            if (expanded) { expanded = false; expandSpring.Target = 0f; }
            toastQueue.Clear();
            toastQueue.Enqueue(t);
            if (toast == null) ShowNextToast(); else toastSpring.Target = 0f;
        }

        void ShowNextToast()
        {
            if (toastQueue.Count == 0 || expanded) return;
            toast = toastQueue.Dequeue();
            toastUntil = DateTime.UtcNow.AddSeconds(toast.Kind == ToastKind.Meeting || toast.Kind == ToastKind.Welcome ? 6.5 : 3.8);
            toastSpring.Target = 1f;
            UpdateAccessibleName();
            RequestFrame();
        }

        // ================================================================== input

        void OnMouseDownIsland(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            dragging = true; dragMoved = false;
            dragStartCursor = Cursor.Position;
            float px, py;
            WindowRect(out px, out py);
            dragStartCenterX = px + CurW() * scale / 2f;
            dragStartPillTop = py;
        }

        void OnMouseMoveIsland(object sender, MouseEventArgs e)
        {
            if (dragging)
            {
                Point c = Cursor.Position;
                int dx = c.X - dragStartCursor.X, dy = c.Y - dragStartCursor.Y;
                if (!dragMoved && (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)) dragMoved = true;
                if (dragMoved)
                {
                    Screen s = Screen.FromPoint(c);
                    if (s.DeviceName != screen.DeviceName) { screen = s; work = s.WorkingArea; scale = Native.ScaleAt(c); }
                    float h = CurH() * scale;
                    float top = dragStartPillTop + dy;
                    anchorX = dragStartCenterX + dx;
                    anchorBottom = top + h / 2f > work.Top + work.Height / 2f;
                    anchorY = anchorBottom ? top + h : top;
                    RequestFrame();
                }
                return;
            }
            lastInteractionUtc = DateTime.UtcNow;
            int hb = IslandRenderer.HitTest(BuildState(), ToLogical(e.Location));
            if (hb != hoverBtn) { hoverBtn = hb; RequestFrame(); }
        }

        void OnMouseUpIsland(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !dragging) return;
            dragging = false;
            if (dragMoved)
            {
                prefs.Position = "custom";
                prefs.Monitor = screen.Primary ? "" : screen.DeviceName;
                prefs.CustomX = Gfx.Clamp01((anchorX - work.Left) / Math.Max(1f, work.Width));
                prefs.CustomY = Gfx.Clamp01((anchorY - work.Top) / Math.Max(1f, work.Height));
                if (anchorBottom && prefs.CustomY <= 0.5f) prefs.CustomY = 0.51f;
                if (!anchorBottom && prefs.CustomY > 0.5f) prefs.CustomY = 0.5f;
                prefs.Save();
                UpdatePlacement();
                if (settings != null && !settings.IsDisposed) settings.SyncFromPrefs();
                return;
            }
            int btn = IslandRenderer.HitTest(BuildState(), ToLogical(e.Location));
            switch (btn)
            {
                case Btn.Prev: MediaCommand(0); break;
                case Btn.Play: MediaCommand(1); break;
                case Btn.Next: MediaCommand(2); break;
                case Btn.Eye: SetTitleVisible(!prefs.ShowTitle); break;
                case Btn.Gear: OpenSettings(); break;
                case Btn.Focus: ToggleFocus(25); break;
                case Btn.Mic: ToggleMic(); break;
                case Btn.Join: JoinMeeting(); break;
                default:
                    // Clicking a meeting alert opens the meeting straight away.
                    if (toast != null && toast.Kind == ToastKind.Meeting && !expanded && meeting != null && meeting.JoinUrl.Length > 0 && toastSpring.Target > 0f)
                    { JoinMeeting(); toastSpring.Target = 0f; RequestFrame(); }
                    else ToggleExpand();
                    break;
            }
        }

        void MediaCommand(int cmd)
        {
            if (cmd == 1)
            {
                manualPlaying = !IsPlaying;
                manualPlayUntil = DateTime.UtcNow.AddSeconds(1.8);
                silentTicks = manualPlaying ? 0 : 3;
            }
            if (!monitor.SendCommand(cmd))
            {
                BackgroundMonitor.SendMediaKey(cmd);
                monitor.PollNow();
            }
            RequestFrame();
        }

        void ToggleMic()
        {
            bool? r = MicControl.Toggle();
            if (!r.HasValue)
            {
                ForceToast(new Toast(ToastKind.Info, "No microphone found", "Connect a microphone or headset", ""));
                return;
            }
            micKnown = true; micMuted = r.Value;
            if (!expanded)
                ForceToast(micMuted ? new Toast(ToastKind.MicMuted, "Microphone muted", "Muted for every app", "")
                                    : new Toast(ToastKind.MicLive, "Microphone on", "Apps can hear you", ""));
            UpdateMenuText();
            RequestFrame();
        }

        void JoinMeeting()
        {
            if (meeting == null || !MeetingLinks.IsAllowed(meeting.JoinUrl)) return;
            try { Process.Start(meeting.JoinUrl); }
            catch (Exception ex) { Log.Error("Join meeting", ex); }
            if (expanded) ToggleExpand();
        }

        void ToggleExpand()
        {
            expanded = !expanded;
            lastInteractionUtc = DateTime.UtcNow;
            expandSpring.Target = expanded ? 1f : 0f;
            if (expanded) { toastSpring.Target = 0f; toastQueue.Clear(); }
            RequestFrame();
        }

        void ToggleFocus(int minutes)
        {
            if (focusActive) { StopFocus(); return; }
            StartFocus(minutes);
        }

        void StartFocus(int minutes)
        {
            focusActive = true;
            focusStart = DateTime.Now;
            focusEnd = focusStart.AddMinutes(minutes);
            if (!expanded) ForceToast(new Toast(ToastKind.Focus, "Focus started", minutes + " minutes \u2022 " + ShortcutOr(Hotkeys.Focus, "right-click") + " to stop", ""));
            RequestFrame();
        }

        void StopFocus()
        {
            focusActive = false;
            RequestFrame();
        }

        // ================================================================== visibility, theme, settings

        void SetUserShown(bool show)
        {
            userShown = show;
            ApplyVisibility();
        }

        void ApplyVisibility()
        {
            if (EffectiveVisible) { if (!Visible) Show(); monitor.Paused = false; monitor.PollNow(); presentedSig = null; RequestFrame(); }
            else { frameTimer.Stop(); monitor.Paused = true; if (Visible) Hide(); }
            UpdateMenuText();
        }

        void SetTitleVisible(bool visible)
        {
            prefs.ShowTitle = visible;
            prefs.Save();
            UpdateMenuText();
            if (settings != null && !settings.IsDisposed) settings.SyncFromPrefs();
            RequestFrame();
        }

        void ApplyTheme()
        {
            theme = ThemeCatalog.Resolve(prefs.ThemeId);
            Icon old = tray.Icon;
            tray.Icon = MakeTrayIcon(theme.Accent1);
            if (old != null) old.Dispose();
        }

        /// <summary>Called by the Settings dialog after any change.</summary>
        void ApplyPrefs()
        {
            ApplyTheme();
            monitor.PrivacyEnabled = prefs.PrivacyIndicator;
            if (!prefs.PrivacyIndicator) privacy = PrivacySnapshot.None;
            calendar.Enabled = prefs.MeetingReminders;
            if (!prefs.MeetingReminders) meeting = null;
            RegisterHotKeys();
            UpdateClipboardListener();
            UpdatePlacement();
            UpdateMenuText();
            RequestFrame();
        }

        void ResetPosition()
        {
            prefs.Position = "top-center";
            prefs.Monitor = "";
            prefs.Save();
            UpdatePlacement();
            if (!userShown) SetUserShown(true);
            if (settings != null && !settings.IsDisposed) settings.SyncFromPrefs();
            RequestFrame();
        }

        void OpenSettings()
        {
            if (settings != null && !settings.IsDisposed) { settings.Activate(); return; }
            IntPtr prev = Native.EnterSystemAwareThread();
            try
            {
                settings = new SettingsForm(prefs, ApplyPrefs);
                settings.Show();
            }
            finally { Native.RestoreThreadDpi(prev); }
        }

        void OnDisplayChanged(object sender, EventArgs e)
        {
            if (InvokeRequired) { BeginInvoke(new MethodInvoker(delegate { OnDisplayChanged(sender, e); })); return; }
            UpdatePlacement();
            RequestFrame();
        }

        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode != PowerModes.Resume) return;
            if (InvokeRequired) { BeginInvoke(new MethodInvoker(delegate { OnPowerModeChanged(sender, e); })); return; }
            AudioMeter.Reset();
            MicControl.Reset();
            calendar.RefreshNow();
            UpdatePlacement();
            RequestFrame();
        }

        // ================================================================== menu & tray

        void BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors());
            menu.ForeColor = Color.FromArgb(240, 242, 248);
            menu.ShowImageMargin = false;

            miExpand = new ToolStripMenuItem("Expand", null, delegate { if (!userShown) SetUserShown(true); ToggleExpand(); });
            menu.Items.Add(miExpand);

            miFocus = new ToolStripMenuItem("Focus timer");
            foreach (int mins in new int[] { 15, 25, 45, 60 })
            {
                int m = mins;
                ToolStripMenuItem it = new ToolStripMenuItem(m + " minutes", null, delegate { if (focusActive) StopFocus(); StartFocus(m); });
                it.ForeColor = menu.ForeColor;
                miFocus.DropDownItems.Add(it);
            }
            ToolStripMenuItem stop = new ToolStripMenuItem("Stop focus", null, delegate { StopFocus(); });
            stop.ForeColor = menu.ForeColor;
            miFocus.DropDownItems.Add(stop);
            ((ToolStripDropDownMenu)miFocus.DropDown).ShowImageMargin = false;
            miFocus.DropDown.Renderer = menu.Renderer;
            menu.Items.Add(miFocus);

            miTitle = new ToolStripMenuItem("Hide title", null, delegate { SetTitleVisible(!prefs.ShowTitle); });
            menu.Items.Add(miTitle);

            miMic = new ToolStripMenuItem("Mute microphone", null, delegate { ToggleMic(); });
            menu.Items.Add(miMic);
            miJoin = new ToolStripMenuItem("Join meeting", null, delegate { JoinMeeting(); });
            menu.Items.Add(miJoin);
            menu.Items.Add(new ToolStripMenuItem("Lock PC", null, delegate { Native.LockWorkStation(); }));

            menu.Items.Add(new ToolStripMenuItem("Settings && themes...", null, delegate { OpenSettings(); }));
            menu.Items.Add(new ToolStripMenuItem("Reset position", null, delegate { ResetPosition(); }));

            miShow = new ToolStripMenuItem("Hide WinIsland", null, delegate { SetUserShown(!userShown); });
            menu.Items.Add(miShow);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("About WinIsland", null, delegate { ShowAbout(); }));
            menu.Items.Add(new ToolStripMenuItem("Quit", null, delegate { QuitApp(); }));

            menu.Opening += delegate { UpdateMenuText(); };
        }

        void UpdateMenuText()
        {
            if (miExpand == null) return;
            miExpand.Text = expanded ? "Collapse" : "Expand";
            miTitle.Text = prefs.ShowTitle ? "Hide title" : "Show title";
            miShow.Text = userShown ? "Hide WinIsland" : "Show WinIsland";
            miFocus.Text = focusActive ? "Focus timer (running)" : "Focus timer";
            miMic.Text = micKnown && micMuted ? "Unmute microphone" : "Mute microphone";
            bool canJoin = meeting != null && meeting.JoinUrl.Length > 0;
            miJoin.Visible = canJoin;
            if (canJoin) miJoin.Text = "Join " + (meeting.Subject.Length > 28 ? meeting.Subject.Substring(0, 27) + "\u2026" : meeting.Subject);
            miExpand.ShortcutKeyDisplayString = Hotkeys.Combo(prefs.HotkeyMods, Hotkeys.Expand);
            miTitle.ShortcutKeyDisplayString = Hotkeys.Combo(prefs.HotkeyMods, Hotkeys.Title);
            miShow.ShortcutKeyDisplayString = Hotkeys.Combo(prefs.HotkeyMods, Hotkeys.Visible);
            miMic.ShortcutKeyDisplayString = Hotkeys.Combo(prefs.HotkeyMods, Hotkeys.Mic);
        }

        void ShowAbout()
        {
            string media = monitor.SystemMediaAvailable ? "Windows media session (album art, progress, controls)" : "Window titles (this Windows version has no media-session API)";
            MessageBox.Show(
                AppInfo.Name + " " + AppInfo.Version + "\n\n" +
                "A live-activity island for Windows 10/11.\n\n" +
                "Now-playing source: " + media + "\n" +
                "Meetings: " + (prefs.MeetingReminders ? (calendar.Snapshot.Status.Length > 0 ? calendar.Snapshot.Status : "checking Outlook\u2026") : "off") + "\n" +
                "Microphone: " + (MicControl.Available ? "found (mute with " + ShortcutOr(Hotkeys.Mic, "the mic button") + ")" : "not found") + "\n" +
                (Policy.Any ? "Some settings are managed by your organization.\n" : "") +
                "Settings: " + AppPrefs.Folder + "\n\n" +
                perf.Summary() + "\n\n" +
                "100% offline. No telemetry. No admin rights.\n" +
                "MIT License.",
                "About " + AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void QuitApp()
        {
            frameTimer.Stop();
            dataTimer.Stop();
            if (settings != null && !settings.IsDisposed) settings.Close();
            Application.Exit();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            if (frameCache != null) { frameCache.Dispose(); frameCache = null; }
            try
            {
                foreach (int id in HotkeyIds) Native.UnregisterHotKey(Handle, id);
                if (clipboardListening) Native.RemoveClipboardFormatListener(Handle);
            }
            catch { }
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            monitor.Dispose();
            calendar.Dispose();
            surface.Dispose();
            base.OnFormClosed(e);
        }

        // ================================================================== self-test hooks (WinIsland.exe --selftest)

        internal static bool SelfTestMode;
        Meeting[] testMeetings;

        internal Rectangle TestWindowRect { get { float x, y; return WindowRect(out x, out y); } }
        internal RectangleF TestPillRect { get { float x, y; WindowRect(out x, out y); return new RectangleF(x, y, CurW() * scale, CurH() * scale); } }
        internal bool TestExpanded { get { return expanded && ExpandT > 0.9f; } }
        internal ToastKind TestToastKind { get { return toast != null ? toast.Kind : (ToastKind)(-1); } }
        internal bool TestJoinVisible { get { return !IslandRenderer.BtnRect(BuildState(), Btn.Join).IsEmpty; } }
        internal long TestFrames { get { return perf.Frames; } }
        internal string TestPerf { get { return perf.Summary(); } }
        internal bool TestPlaying { get { return IsPlaying; } }
        internal Form TestSettings { get { return settings; } }

        internal void TestMeetings(Meeting[] items)
        {
            testMeetings = items;
            alertedSoon.Clear(); alertedStart.Clear();
            DataTick();
        }

        internal void TestAction(string what)
        {
            switch (what)
            {
                case "expand": if (!expanded) ToggleExpand(); break;
                case "collapse": if (expanded) ToggleExpand(); break;
                case "focus": ToggleFocus(25); break;
                case "settings": OpenSettings(); break;
                case "hide": SetUserShown(false); break;
                case "show": SetUserShown(true); break;
                case "quit": QuitApp(); break;
            }
        }

        static Icon MakeTrayIcon(Color accent)
        {
            int sz = Math.Max(16, (int)Math.Round(16 * Native.SystemScale));
            using (Bitmap bmp = new Bitmap(sz, sz))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    float s = sz / 16f;
                    Gfx.FillRound(g, Color.FromArgb(255, 14, 16, 22), 0.5f * s, 4f * s, 15f * s, 8f * s, 4f * s);
                    using (Pen p = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, 0.8f * s)))
                    using (System.Drawing.Drawing2D.GraphicsPath gp = Gfx.RoundRect(0.5f * s, 4f * s, 15f * s, 8f * s, 4f * s)) g.DrawPath(p, gp);
                    Gfx.FillCircle(g, accent, 4.6f * s, 8f * s, 2f * s);
                    Gfx.FillRound(g, Color.FromArgb(220, 255, 255, 255), 8f * s, 7f * s, 4.5f * s, 2f * s, 1f * s);
                }
                return Native.IconFromBitmap(bmp);
            }
        }

        sealed class DarkMenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Color.FromArgb(24, 26, 32); } }
            public override Color MenuBorder { get { return Color.FromArgb(56, 60, 72); } }
            public override Color MenuItemSelected { get { return Color.FromArgb(46, 50, 62); } }
            public override Color MenuItemBorder { get { return Color.FromArgb(60, 66, 80); } }
            public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(46, 50, 62); } }
            public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(46, 50, 62); } }
            public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(36, 40, 50); } }
            public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(36, 40, 50); } }
            public override Color ImageMarginGradientBegin { get { return Color.FromArgb(24, 26, 32); } }
            public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(24, 26, 32); } }
            public override Color ImageMarginGradientEnd { get { return Color.FromArgb(24, 26, 32); } }
            public override Color SeparatorDark { get { return Color.FromArgb(56, 60, 72); } }
            public override Color SeparatorLight { get { return Color.FromArgb(24, 26, 32); } }
        }
    }
}
