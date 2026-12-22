// WinIsland - meeting companion: upcoming meetings from Outlook (read-only), join links and countdown text.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace WinIsland
{
    /// <summary>One calendar entry. Immutable once published.</summary>
    sealed class Meeting
    {
        public string Subject = "", Location = "", JoinUrl = "";
        public DateTime Start, End;
        public bool AllDay;

        public string Key { get { return Subject + "\u0001" + Start.Ticks.ToString(CultureInfo.InvariantCulture); } }

        /// <summary>"Teams", "Zoom", "Meet", "Webex" or "" (from the join link).</summary>
        public string Service { get { return MeetingLinks.ServiceName(JoinUrl); } }
    }

    /// <summary>What the calendar reader found. Immutable once published.</summary>
    sealed class CalendarSnapshot
    {
        public bool Available;                 // Outlook (classic) answered
        public string Status = "";             // human-readable state for About/self-test
        public Meeting[] Items = new Meeting[0];
        public static readonly CalendarSnapshot None = new CalendarSnapshot();
    }

    /// <summary>Finds and validates online-meeting links. Only well-known meeting sites are ever opened.</summary>
    static class MeetingLinks
    {
        static readonly Regex UrlRx = new Regex(@"https://[^\s<>""'\)\]]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>The first meeting link in the given texts (location first, then body), or "".</summary>
        public static string Find(params string[] texts)
        {
            if (texts == null) return "";
            foreach (string text in texts)
            {
                if (string.IsNullOrEmpty(text)) continue;
                foreach (Match m in UrlRx.Matches(text))
                {
                    string url = m.Value.TrimEnd('.', ',', ';', ':', '>', '!', '?');
                    if (IsAllowed(url)) return url;
                }
            }
            return "";
        }

        /// <summary>True only for https links to Teams, Zoom, Google Meet or Webex meeting pages.</summary>
        public static bool IsAllowed(string url)
        {
            if (string.IsNullOrEmpty(url) || url.Length > 2048) return false;
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (u.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(u.UserInfo) || !u.IsDefaultPort) return false;
            string host = u.Host.ToLowerInvariant(), path = u.AbsolutePath.ToLowerInvariant();
            if (host == "teams.microsoft.com" || host == "teams.live.com")
                return path.StartsWith("/l/meetup-join/") || path.StartsWith("/meet/") || path.StartsWith("/l/meet/");
            if (host == "zoom.us" || host.EndsWith(".zoom.us"))
                return path.StartsWith("/j/") || path.StartsWith("/my/") || path.StartsWith("/w/") || path.StartsWith("/s/");
            if (host == "meet.google.com") return path.Length > 4;
            if (host.EndsWith(".webex.com")) return path.Length > 1;
            return false;
        }

        public static string ServiceName(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            string l = url.ToLowerInvariant();
            if (l.Contains("teams.microsoft.com") || l.Contains("teams.live.com")) return "Teams";
            if (l.Contains("zoom.us")) return "Zoom";
            if (l.Contains("meet.google.com")) return "Meet";
            if (l.Contains("webex.com")) return "Webex";
            return "";
        }
    }

    /// <summary>Pure meeting logic (no OS calls), so it can be unit-tested.</summary>
    static class MeetingLogic
    {
        /// <summary>The meeting worth showing: one in progress, else the next one today. All-day entries are ignored.</summary>
        public static Meeting Relevant(Meeting[] items, DateTime now, TimeSpan lookAhead)
        {
            if (items == null) return null;
            Meeting best = null;
            foreach (Meeting m in items)
            {
                if (m == null || m.AllDay || m.End <= now || m.Start > now + lookAhead) continue;
                if (best == null) { best = m; continue; }
                bool mNow = m.Start <= now, bNow = best.Start <= now;
                // Prefer the next meeting over one that has been running a while once the next is close (back-to-back).
                if (bNow && !mNow && m.Start - now <= TimeSpan.FromMinutes(5)) { best = m; continue; }
                if (!bNow && !mNow && m.Start < best.Start) best = m;
                if (bNow && mNow && m.Start > best.Start) best = m;
            }
            return best;
        }

        /// <summary>"in 4 min", "in 1 h 20 min", "now", "ends in 12 min".</summary>
        public static string When(Meeting m, DateTime now)
        {
            if (m == null) return "";
            if (m.Start > now)
            {
                int mins = (int)Math.Ceiling((m.Start - now).TotalMinutes);
                if (mins <= 0) return "now";
                if (mins < 60) return "in " + mins + " min";
                int h = mins / 60, r = mins % 60;
                return r == 0 ? "in " + h + " h" : "in " + h + " h " + r + " min";
            }
            if (now - m.Start < TimeSpan.FromMinutes(2)) return "now";
            int left = (int)Math.Ceiling((m.End - now).TotalMinutes);
            return left <= 1 ? "ending" : "ends in " + left + " min";
        }

        public enum Alert { None, Soon, Starting }

        /// <summary>Which alert is due: "soon" from 5 minutes before, "starting" in the first 2 minutes.</summary>
        public static Alert Due(Meeting m, DateTime now)
        {
            if (m == null || m.AllDay) return Alert.None;
            TimeSpan until = m.Start - now;
            if (until > TimeSpan.Zero && until <= TimeSpan.FromMinutes(5)) return Alert.Soon;
            if (until <= TimeSpan.Zero && -until < TimeSpan.FromMinutes(2)) return Alert.Starting;
            return Alert.None;
        }

        /// <summary>Show it on the collapsed pill: from 15 min before until 10 min after the start.</summary>
        public static bool ShowOnPill(Meeting m, DateTime now)
        {
            if (m == null) return false;
            return m.Start - now <= TimeSpan.FromMinutes(15) && now - m.Start <= TimeSpan.FromMinutes(10) && now < m.End;
        }

        public static string TimeRange(Meeting m)
        {
            if (m == null) return "";
            string f = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern;
            return m.Start.ToString(f, CultureInfo.CurrentCulture) + " \u2013 " + m.End.ToString(f, CultureInfo.CurrentCulture);
        }
    }

    /// <summary>
    /// Reads today's meetings from classic Outlook through its COM interface, read-only.
    /// Only connects when Outlook is already running (it never starts Outlook), polls every 5 minutes on its own
    /// low-priority thread, and stops while the island is hidden. The new Outlook app has no such interface.
    /// </summary>
    sealed class CalendarMonitor : IDisposable
    {
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        volatile bool stopping, paused, enabled = true;
        volatile CalendarSnapshot snapshot = CalendarSnapshot.None;
        Thread thread;

        public CalendarSnapshot Snapshot { get { return snapshot; } }
        public bool Enabled { set { enabled = value; if (!value) snapshot = CalendarSnapshot.None; else wake.Set(); } }
        public bool Paused { set { paused = value; } }

        public void Start()
        {
            if (thread != null) return;
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "WinIsland.Calendar";
            thread.Priority = ThreadPriority.BelowNormal;
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        public void RefreshNow() { wake.Set(); }

        void Loop()
        {
            Thread.Sleep(4000);   // let the island start first
            while (!stopping)
            {
                int wait = 5 * 60 * 1000;
                if (enabled && !paused)
                {
                    try { snapshot = ReadOutlook(DateTime.Now); }
                    catch (Exception ex) { snapshot = new CalendarSnapshot { Status = "Outlook error: " + ex.Message }; Log.Error("Calendar", ex); }
                    if (!snapshot.Available) wait = 2 * 60 * 1000;   // look again sooner for Outlook to open
                }
                wake.WaitOne(wait);
            }
        }

        public void Dispose() { stopping = true; wake.Set(); }

        // ------------------------------------------------------------------ Outlook (late-bound COM)

        public static CalendarSnapshot ReadOutlook(DateTime now)
        {
            CalendarSnapshot snap = new CalendarSnapshot();
            object app = null;
            try { app = Marshal.GetActiveObject("Outlook.Application"); }
            catch { snap.Status = "Outlook is not running (classic Outlook needed)"; return snap; }

            List<object> com = new List<object>();
            com.Add(app);
            try
            {
                object ns = Call(app, "GetNamespace", "MAPI"); com.Add(ns);
                object folder = Call(ns, "GetDefaultFolder", 9 /* olFolderCalendar */); com.Add(folder);
                object items = Get(folder, "Items"); com.Add(items);
                Call(items, "Sort", "[Start]");
                Set(items, "IncludeRecurrences", true);
                DateTime from = now.AddHours(-2), to = now.Date.AddDays(1).AddHours(6);
                string filter = "[Start] < '" + to.ToString("g", CultureInfo.CurrentCulture) + "' AND [End] > '" + from.ToString("g", CultureInfo.CurrentCulture) + "'";
                object found = Call(items, "Restrict", filter); com.Add(found);

                List<Meeting> list = new List<Meeting>();
                object it = Call(found, "GetFirst");
                int guard = 0;
                while (it != null && guard++ < 60)
                {
                    try
                    {
                        Meeting m = ReadItem(it, now);
                        if (m != null) list.Add(m);
                    }
                    catch (Exception ex) { Log.Error("Calendar item", ex); }
                    finally { Release(it); }
                    it = Call(found, "GetNext");
                }
                list.Sort(delegate(Meeting a, Meeting b) { return a.Start.CompareTo(b.Start); });
                snap.Items = list.ToArray();
                snap.Available = true;
                snap.Status = "Outlook calendar: " + list.Count + " meeting(s) today";
            }
            finally { for (int i = com.Count - 1; i >= 0; i--) Release(com[i]); }
            return snap;
        }

        static Meeting ReadItem(object it, DateTime now)
        {
            object cls = Get(it, "Class");
            if (!(cls is int) || (int)cls != 26 /* olAppointment */) return null;
            object status = Get(it, "MeetingStatus");
            if (status is int && ((int)status == 5 || (int)status == 7)) return null;   // cancelled
            Meeting m = new Meeting();
            m.Subject = Str(Get(it, "Subject"));
            if (m.Subject.Length == 0) m.Subject = "Meeting";
            m.Start = (DateTime)Get(it, "Start");
            m.End = (DateTime)Get(it, "End");
            m.AllDay = Get(it, "AllDayEvent") is bool && (bool)Get(it, "AllDayEvent");
            m.Location = Str(Get(it, "Location"));
            m.JoinUrl = MeetingLinks.Find(m.Location);
            // The body is only read for meetings still to come today, to find a Teams/Zoom link.
            if (m.JoinUrl.Length == 0 && !m.AllDay && m.End > now)
            {
                string body = "";
                try { body = Str(Get(it, "Body")); } catch { }
                if (body.Length > 40000) body = body.Substring(0, 40000);
                m.JoinUrl = MeetingLinks.Find(body);
            }
            return m;
        }

        static object Get(object o, string name) { return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null); }
        static void Set(object o, string name, object v) { o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new object[] { v }); }
        static object Call(object o, string name, params object[] args) { return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args); }
        static string Str(object o) { return o == null ? "" : Convert.ToString(o, CultureInfo.CurrentCulture).Trim(); }
        static void Release(object o) { try { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); } catch { } }
    }
}
