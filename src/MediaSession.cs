// WinIsland - Windows system media session integration (song, artist, album art, progress, play state, controls).
// Uses the official Windows API behind the volume-flyout media controls (GlobalSystemMediaTransportControls),
// bound at runtime so the app builds with only the compiler that ships in Windows and still runs (falling back
// to window titles) on Windows versions without this API. Everything stays on this PC.
using System;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace WinIsland
{
    /// <summary>Minimal helpers for calling Windows Runtime APIs from .NET Framework without compile-time references.</summary>
    static class WinRT
    {
        static MethodInfo asTaskOperation, asStreamForRead;
        static bool initDone;

        public static Type GetType(string fullName, string winmd)
        {
            return Type.GetType(fullName + ", " + winmd + ", ContentType=WindowsRuntime", false);
        }

        static void Init()
        {
            if (initDone) return;
            initDone = true;
            Assembly a = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
            Type ext = a.GetType("System.WindowsRuntimeSystemExtensions", true);
            foreach (MethodInfo m in ext.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (m.Name != "AsTask" || !m.IsGenericMethodDefinition) continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length == 1 && ps[0].ParameterType.Name == "IAsyncOperation`1") { asTaskOperation = m; break; }
            }
            Type streams = a.GetType("System.IO.WindowsRuntimeStreamExtensions", true);
            foreach (MethodInfo m in streams.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (m.Name != "AsStreamForRead") continue;
                if (m.GetParameters().Length == 1) { asStreamForRead = m; break; }
            }
            if (asTaskOperation == null) throw new MissingMethodException("AsTask(IAsyncOperation<T>)");
        }

        /// <summary>Waits for an IAsyncOperation&lt;resultType&gt; and returns its result, or null on timeout.</summary>
        public static object Await(object asyncOperation, Type resultType, int timeoutMs)
        {
            if (asyncOperation == null) return null;
            Init();
            Task task = (Task)asTaskOperation.MakeGenericMethod(resultType).Invoke(null, new object[] { asyncOperation });
            if (!task.Wait(timeoutMs)) return null;
            return task.GetType().GetProperty("Result").GetValue(task, null);
        }

        public static Stream AsStreamForRead(object inputStream)
        {
            Init();
            if (asStreamForRead == null) return null;
            return (Stream)asStreamForRead.Invoke(null, new object[] { inputStream });
        }

        public static object Call(object target, string method)
        {
            return target.GetType().InvokeMember(method, BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.Instance, null, target, null);
        }

        /// <summary>Calls a method through a WinRT interface (for objects whose class is not public metadata).</summary>
        public static object CallVia(Type iface, object target, string method)
        {
            if (iface != null)
            {
                MethodInfo mi = iface.GetMethod(method, Type.EmptyTypes);
                if (mi != null) return mi.Invoke(target, null);
            }
            return Call(target, method);
        }

        public static object Prop(object target, string name)
        {
            if (target == null) return null;
            return target.GetType().InvokeMember(name, BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, target, null);
        }

        public static string Str(object target, string name)
        {
            object v = Prop(target, name);
            return v == null ? "" : Convert.ToString(v).Trim();
        }
    }

    sealed class MediaSessionBridge
    {
        const string Ns = "Windows.Media.Control.";
        const string Winmd = "Windows.Media.Control";

        Type tManager, tSession, tProps, tStreamWithType, tStreamRef;
        object manager;
        string artKey = "";
        Bitmap art;

        /// <summary>Returns a working bridge, or null if this Windows version has no media-session API (before Windows 10 1809).</summary>
        public static MediaSessionBridge TryCreate()
        {
            MediaSessionBridge b = new MediaSessionBridge();
            b.tManager = WinRT.GetType(Ns + "GlobalSystemMediaTransportControlsSessionManager", Winmd);
            b.tSession = WinRT.GetType(Ns + "GlobalSystemMediaTransportControlsSession", Winmd);
            b.tProps = WinRT.GetType(Ns + "GlobalSystemMediaTransportControlsSessionMediaProperties", Winmd);
            b.tStreamWithType = WinRT.GetType("Windows.Storage.Streams.IRandomAccessStreamWithContentType", "Windows.Storage.Streams");
            b.tStreamRef = WinRT.GetType("Windows.Storage.Streams.IRandomAccessStreamReference", "Windows.Storage.Streams");
            if (b.tManager == null || b.tSession == null || b.tProps == null) return null;

            object op = b.tManager.InvokeMember("RequestAsync", BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.Static, null, null, null);
            b.manager = WinRT.Await(op, b.tManager, 4000);
            return b.manager != null ? b : null;
        }

        object Pick()
        {
            // Prefer whatever is actually playing; otherwise Windows' own "current" session.
            try
            {
                IEnumerable sessions = WinRT.Call(manager, "GetSessions") as IEnumerable;
                if (sessions != null)
                    foreach (object s in sessions)
                    {
                        object pb = WinRT.Call(s, "GetPlaybackInfo");
                        if (pb != null && WinRT.Str(pb, "PlaybackStatus") == "Playing") return s;
                    }
            }
            catch { }
            try { return WinRT.Call(manager, "GetCurrentSession"); } catch { return null; }
        }

        public MediaSnapshot Poll()
        {
            object s = Pick();
            if (s == null) return null;

            object props = WinRT.Await(WinRT.Call(s, "TryGetMediaPropertiesAsync"), tProps, 1500);
            if (props == null) return null;

            MediaSnapshot m = new MediaSnapshot();
            m.FromSystemSession = true;
            m.Title = WinRT.Str(props, "Title");
            m.Artist = WinRT.Str(props, "Artist");
            if (m.Artist.Length == 0) m.Artist = WinRT.Str(props, "AlbumArtist");
            m.Source = SourceName(WinRT.Str(s, "SourceAppUserModelId"));

            try
            {
                object pb = WinRT.Call(s, "GetPlaybackInfo");
                if (pb != null)
                {
                    string st = WinRT.Str(pb, "PlaybackStatus");
                    m.HasPlaybackState = st.Length > 0;
                    m.IsPlaying = st == "Playing";
                }
            }
            catch { }

            try
            {
                object tl = WinRT.Call(s, "GetTimelineProperties");
                if (tl != null)
                {
                    TimeSpan start = (TimeSpan)WinRT.Prop(tl, "StartTime"), end = (TimeSpan)WinRT.Prop(tl, "EndTime"), pos = (TimeSpan)WinRT.Prop(tl, "Position");
                    DateTimeOffset updated = (DateTimeOffset)WinRT.Prop(tl, "LastUpdatedTime");
                    TimeSpan dur = end - start;
                    if (dur > TimeSpan.FromSeconds(1) && dur < TimeSpan.FromHours(24))
                    {
                        m.HasTimeline = true;
                        m.Duration = dur;
                        m.Position = pos - start;
                        m.PositionStampUtc = updated.UtcDateTime;
                        if (m.PositionStampUtc.Year < 2000 || m.PositionStampUtc > DateTime.UtcNow.AddMinutes(1)) m.PositionStampUtc = DateTime.UtcNow;
                    }
                }
            }
            catch { }

            // Album art: only re-read when the track changes. The UI releases the previous bitmap.
            string key = m.TrackKey;
            if (key != artKey)
            {
                artKey = key;
                art = LoadArt(WinRT.Prop(props, "Thumbnail"));
            }
            m.Art = art;
            return m;
        }

        Bitmap LoadArt(object thumbRef)
        {
            if (thumbRef == null || tStreamWithType == null) return null;
            try
            {
                object rs = WinRT.Await(WinRT.CallVia(tStreamRef, thumbRef, "OpenReadAsync"), tStreamWithType, 1500);
                if (rs == null) return null;
                try
                {
                    using (Stream st = WinRT.AsStreamForRead(rs))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        if (st == null) return null;
                        st.CopyTo(ms);
                        if (ms.Length == 0) return null;
                        ms.Position = 0;
                        using (Image img = Image.FromStream(ms)) return BackgroundMonitor.MakeThumb(img, 96);
                    }
                }
                finally { IDisposable d = rs as IDisposable; if (d != null) d.Dispose(); }
            }
            catch { return null; }
        }

        /// <summary>0 = previous, 1 = play/pause, 2 = next. Returns true if the app accepted the command.</summary>
        public bool Command(int cmd)
        {
            object s = Pick();
            if (s == null) return false;
            string method = cmd == 0 ? "TrySkipPreviousAsync" : cmd == 1 ? "TryTogglePlayPauseAsync" : "TrySkipNextAsync";
            object r = WinRT.Await(WinRT.Call(s, method), typeof(bool), 1500);
            return r is bool && (bool)r;
        }

        /// <summary>"Spotify.exe" / "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify" / "MSEdge" -> friendly name.</summary>
        static string SourceName(string aumid)
        {
            if (string.IsNullOrEmpty(aumid)) return "";
            if (aumid.ToLowerInvariant().Contains("308046b0af4a39cb")) return "Firefox";   // Firefox's AppUserModelID
            string n = aumid;
            int bang = n.LastIndexOf('!');
            if (bang >= 0 && bang < n.Length - 1) n = n.Substring(bang + 1);
            int slash = Math.Max(n.LastIndexOf('\\'), n.LastIndexOf('/'));
            if (slash >= 0) n = n.Substring(slash + 1);
            if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
            if (n.Equals("App", StringComparison.OrdinalIgnoreCase)) n = aumid;
            return PrivacyMonitor.FriendlyName(n);
        }
    }
}
