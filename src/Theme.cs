// WinIsland - colour themes.
using System;
using System.Drawing;

namespace WinIsland
{
    sealed class IslandTheme
    {
        public string Id, Name, Tag, Group;
        public bool IsLight;
        public Color BgTop, BgBot, BorderRgb, Accent1, Accent2, DownColor, UpColor, TextPrimary, TextSecondary, TextFooter, GlowColor;
    }

    static class ThemeCatalog
    {
        static IslandTheme T(string id, string name, string tag, string group, bool light,
            Color bgTop, Color bgBot, Color border, Color a1, Color a2, Color down, Color up,
            Color tp, Color ts, Color tf, Color glow)
        {
            IslandTheme t = new IslandTheme();
            t.Id = id; t.Name = name; t.Tag = tag; t.Group = group; t.IsLight = light;
            t.BgTop = bgTop; t.BgBot = bgBot; t.BorderRgb = border; t.Accent1 = a1; t.Accent2 = a2;
            t.DownColor = down; t.UpColor = up; t.TextPrimary = tp; t.TextSecondary = ts; t.TextFooter = tf; t.GlowColor = glow;
            return t;
        }

        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }

        public static readonly IslandTheme[] All = new IslandTheme[]
        {
            T("auto", "Auto", "Follows PC clock", "auto", false,
              C(20, 24, 38), C(8, 10, 16), C(165, 195, 255), C(96, 165, 250), C(251, 191, 36),
              C(74, 222, 128), C(251, 191, 36), C(245, 247, 252), C(160, 170, 192), C(118, 128, 148), C(96, 165, 250)),
            // Time of day
            T("morning", "Morning", "5-11 AM", "time", false,
              C(30, 38, 60), C(14, 18, 30), C(253, 210, 168), C(253, 186, 116), C(125, 211, 252),
              C(125, 211, 252), C(253, 186, 116), C(255, 249, 242), C(196, 198, 216), C(144, 150, 174), C(253, 186, 116)),
            T("day", "Day", "11 AM-2 PM", "time", true,
              C(246, 249, 254), C(222, 232, 246), C(110, 134, 166), C(14, 165, 233), C(16, 185, 129),
              C(5, 150, 105), C(217, 119, 6), C(18, 24, 38), C(74, 85, 104), C(100, 116, 139), C(56, 189, 248)),
            T("afternoon", "Afternoon", "2-5 PM", "time", false,
              C(36, 44, 62), C(28, 24, 20), C(253, 212, 128), C(251, 191, 36), C(56, 189, 248),
              C(125, 211, 252), C(251, 191, 36), C(255, 249, 236), C(210, 196, 174), C(164, 150, 130), C(251, 191, 36)),
            T("evening", "Evening", "5-9 PM", "time", false,
              C(46, 22, 46), C(18, 10, 24), C(251, 168, 132), C(251, 146, 60), C(232, 121, 249),
              C(253, 186, 116), C(244, 114, 182), C(255, 244, 246), C(214, 172, 194), C(166, 128, 152), C(251, 146, 60)),
            T("night", "Night", "9 PM-5 AM", "time", false,
              C(10, 14, 30), C(4, 5, 12), C(148, 163, 218), C(129, 140, 248), C(56, 189, 248),
              C(125, 211, 252), C(167, 139, 250), C(238, 242, 255), C(148, 163, 200), C(104, 118, 156), C(129, 140, 248)),
            // Seasons
            T("summer", "Summer", "Sunny glow", "season", false,
              C(48, 28, 12), C(18, 10, 4), C(255, 204, 102), C(255, 184, 0), C(255, 94, 58),
              C(255, 209, 71), C(255, 122, 84), C(255, 248, 234), C(218, 182, 136), C(174, 138, 96), C(255, 184, 0)),
            T("winter", "Winter", "Snow & frost", "season", false,
              C(14, 34, 56), C(6, 14, 24), C(148, 224, 255), C(103, 232, 249), C(96, 165, 250),
              C(103, 232, 249), C(186, 230, 253), C(240, 249, 255), C(148, 197, 226), C(116, 160, 192), C(103, 232, 249)),
            T("spring", "Spring", "Sakura bloom", "season", false,
              C(40, 18, 38), C(14, 12, 20), C(249, 168, 212), C(244, 114, 182), C(74, 222, 128),
              C(110, 231, 183), C(249, 168, 212), C(253, 242, 248), C(216, 164, 194), C(172, 128, 158), C(244, 114, 182)),
            T("autumn", "Autumn", "Maple leaves", "season", false,
              C(44, 20, 12), C(16, 8, 5), C(251, 146, 60), C(249, 115, 22), C(234, 179, 8),
              C(250, 204, 21), C(251, 113, 66), C(255, 244, 230), C(214, 165, 130), C(168, 122, 92), C(249, 115, 22)),
            // Classic & modern
            T("obsidian", "Obsidian", "Pure black", "classic", false,
              C(16, 16, 22), C(4, 4, 6), C(255, 255, 255), C(48, 209, 88), C(10, 132, 255),
              C(48, 209, 88), C(255, 159, 10), C(245, 245, 247), C(152, 152, 157), C(118, 118, 124), C(48, 209, 88)),
            T("ocean", "Ocean", "Deep waves", "classic", false,
              C(8, 32, 46), C(3, 12, 20), C(94, 234, 212), C(20, 184, 166), C(56, 189, 248),
              C(45, 212, 191), C(125, 211, 252), C(236, 254, 255), C(142, 198, 210), C(102, 152, 168), C(20, 184, 166)),
            T("neon", "Neon", "Cyber glow", "classic", false,
              C(26, 12, 46), C(8, 4, 16), C(192, 132, 252), C(34, 211, 238), C(232, 121, 249),
              C(34, 211, 238), C(244, 114, 182), C(245, 240, 255), C(182, 156, 220), C(142, 118, 178), C(232, 121, 249))
        };

        public static IslandTheme FindById(string id)
        {
            foreach (IslandTheme t in All)
                if (t.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase)) return t;
            return All[0];
        }

        /// <summary>Resolves "auto" to the time-of-day theme for the given hour.</summary>
        public static IslandTheme Resolve(string id, DateTime now)
        {
            if (string.IsNullOrEmpty(id) || id.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                int hr = now.Hour;
                if (hr >= 5 && hr < 11) return FindById("morning");
                if (hr >= 11 && hr < 14) return FindById("day");
                if (hr >= 14 && hr < 17) return FindById("afternoon");
                if (hr >= 17 && hr < 21) return FindById("evening");
                return FindById("night");
            }
            return FindById(id);
        }

        public static IslandTheme Resolve(string id) { return Resolve(id, DateTime.Now); }

        public static string Greeting(IslandTheme resolved)
        {
            switch (resolved.Id)
            {
                case "morning": return "Good morning";
                case "day": return "Good afternoon";
                case "afternoon": return "Good afternoon";
                case "evening": return "Good evening";
                default: return "Good night";
            }
        }
    }
}
