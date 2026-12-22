// WinIsland - plain data passed between the monitors, the window and the renderer.
using System;
using System.Drawing;

namespace WinIsland
{
    static class AppInfo
    {
        public const string Name = "WinIsland";
        public const string Version = "2.1.0";
    }

    /// <summary>What is playing right now. Immutable once published by the background monitor.</summary>
    sealed class MediaSnapshot
    {
        public string Title = "", Artist = "", Source = "";
        public bool HasPlaybackState;   // true when Windows told us Playing/Paused (system media session)
        public bool IsPlaying;
        public bool HasTimeline;
        public TimeSpan Position, Duration;
        public DateTime PositionStampUtc;
        public Bitmap Art;              // small album-art thumbnail, may be null
        public bool FromSystemSession;  // true = Windows media session, false = window-title fallback

        public static readonly MediaSnapshot Empty = new MediaSnapshot();

        public bool HasMedia { get { return Title.Length > 0; } }

        public string TrackKey { get { return Title + "\u0001" + Artist + "\u0001" + Source; } }

        /// <summary>Position extrapolated to "now" while playing, clamped to the track length.</summary>
        public TimeSpan LivePosition(DateTime utcNow)
        {
            if (!HasTimeline) return TimeSpan.Zero;
            TimeSpan p = Position;
            if (IsPlaying && PositionStampUtc != DateTime.MinValue)
            {
                TimeSpan delta = utcNow - PositionStampUtc;
                if (delta > TimeSpan.Zero && delta < TimeSpan.FromHours(6)) p += delta;
            }
            if (p < TimeSpan.Zero) p = TimeSpan.Zero;
            if (Duration > TimeSpan.Zero && p > Duration) p = Duration;
            return p;
        }
    }

    /// <summary>Which apps are using the camera / microphone right now.</summary>
    sealed class PrivacySnapshot
    {
        public bool Camera, Microphone;
        public string CameraApp = "", MicrophoneApp = "";
        public static readonly PrivacySnapshot None = new PrivacySnapshot();
        public bool Any { get { return Camera || Microphone; } }
    }

    enum ToastKind { Info, Charging, Unplugged, BatteryLow, Camera, Microphone, Music, Focus, Theme, Meeting, MicMuted, MicLive, Clipboard, Welcome }

    /// <summary>A short "live activity" the island morphs into for a few seconds.</summary>
    sealed class Toast
    {
        public ToastKind Kind;
        public string Title = "", Subtitle = "", Value = "";
        public Toast(ToastKind kind, string title, string subtitle, string value)
        {
            Kind = kind; Title = title ?? ""; Subtitle = subtitle ?? ""; Value = value ?? "";
        }
    }

    /// <summary>Hit-test ids for the expanded card's buttons.</summary>
    static class Btn
    {
        public const int None = -1, Prev = 0, Play = 1, Next = 2, Eye = 3, Gear = 4, Focus = 5, Mic = 6, Join = 7;
        public const int Count = 8;
    }

    /// <summary>Everything the renderer needs to draw one frame. Coordinates are logical (96-DPI) pixels.</summary>
    sealed class IslandState
    {
        public IslandTheme Theme;
        public string ModeLabel = "";
        public float W, H, R;
        public float CollapsedAlpha = 1f, ToastAlpha, ExpandedAlpha;
        public Toast Toast;

        public MediaSnapshot Media = MediaSnapshot.Empty;
        public bool ShowTitle = true;
        public bool IsPlaying;
        public float Level;               // 0..1 smoothed audio output level
        public float[] LevelHistory;      // ring buffer of recent levels
        public int LevelHistoryPos;
        public float Time;                // seconds, drives idle animation

        public double DownBps, UpBps;
        public float Cpu;
        public uint Ram;
        public int Battery = -1;          // -1 = no battery
        public bool Charging;

        public PrivacySnapshot Privacy = PrivacySnapshot.None;
        public bool PrivacyEnabled = true;

        public DateTime Now = DateTime.Now;
        public bool FocusActive;
        public TimeSpan FocusLeft;
        public float FocusProgress;       // 0..1 elapsed

        // meeting companion
        public Meeting Meeting;           // in progress or next today (null = none / reminders off)
        public string MeetingWhen = "";   // "in 4 min"
        public bool MeetingOnPill;        // close enough to show on the collapsed pill
        public bool MicKnown, MicMuted;   // default microphone state
        public bool CallActive;           // an app is using the microphone
        public TimeSpan CallElapsed;
        public string CallApp = "";

        public int HoverBtn = Btn.None;
        public bool Hovered;

        /// <summary>When set, animated items are recorded here instead of drawn (static/cached pass).</summary>
        public System.Collections.Generic.List<LiveItem> Live;
    }
}
