using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RipDive.Core
{
    /// <summary>Everything that survives between sessions: level, scrap, looks, quests, records and settings.</summary>
    public sealed class Profile
    {
        public const int MaxLevel = 100;

        public string Name = "APE";
        public int Level = 1, Xp, Scrap, LifetimeScrap;
        public int Fur, Hat;
        public ApeClass Class;
        public long Hats = 1;
        public int BestRounds, RunsPlayed, LapWins, HuntWins, Rips;
        public readonly float[] BestTimes = new float[3];
        public float DailyBest;
        public int DailyDay;

        public int QuestDay, Streak, BestStreak;
        public readonly int[] QuestCount = new int[Quests.PerDay];
        public readonly bool[] QuestPaid = new bool[Quests.PerDay];

        // Settings.
        public int SnapTurn = 30;
        public int Gore;
        public float Volume = 0.9f, Music = 0.5f;
        public bool Vignette = true;

        /// <summary>Scrap needed to go from a level to the next one. One scrap is one XP.</summary>
        public static int CostOf(int level) => level * 100;
        public int ToNext => Level >= MaxLevel ? 0 : CostOf(Level) - Xp;

        /// <summary>Pays scrap into the next level. Returns how many levels that gained.</summary>
        public int BuyXp(int amount)
        {
            int from = Level;
            amount = Math.Min(amount, Scrap);
            while (amount > 0 && Level < MaxLevel)
            {
                int pay = Math.Min(amount, ToNext);
                Scrap -= pay; amount -= pay; Xp += pay;
                if (ToNext > 0) break;
                Level++; Xp = 0;
            }
            return Level - from;
        }

        public void AddScrap(int n) { if (n <= 0) return; Scrap += n; LifetimeScrap += n; }

        public bool Owns(int hat) => (Hats & (1L << hat)) != 0;

        public string Save()
        {
            var b = new StringBuilder();
            void W(string k, object v) => b.Append(k).Append('=').Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append('\n');
            W("v", 1); W("name", Name.Replace("\n", " ").Replace("=", " ")); W("level", Level); W("xp", Xp); W("scrap", Scrap); W("life", LifetimeScrap);
            W("fur", Fur); W("hat", Hat); W("class", (int)Class); W("hats", Hats);
            W("rounds", BestRounds); W("runs", RunsPlayed); W("laps", LapWins); W("hunts", HuntWins); W("rips", Rips);
            for (int i = 0; i < BestTimes.Length; i++) W("time" + i, BestTimes[i]);
            W("daily", DailyBest); W("dailyday", DailyDay);
            W("qday", QuestDay); W("streak", Streak); W("beststreak", BestStreak);
            for (int i = 0; i < QuestCount.Length; i++) { W("q" + i, QuestCount[i]); W("p" + i, QuestPaid[i] ? 1 : 0); }
            W("snap", SnapTurn); W("gore", Gore); W("vol", Volume); W("music", Music); W("vig", Vignette ? 1 : 0);
            return b.ToString();
        }

        /// <summary>Reads a save. Anything missing, broken or out of range falls back to a sensible value.</summary>
        public static Profile Load(string text)
        {
            var p = new Profile();
            var d = new Dictionary<string, string>();
            foreach (string line in (text ?? "").Split('\n'))
            {
                int e = line.IndexOf('=');
                if (e > 0) d[line.Substring(0, e)] = line.Substring(e + 1).Trim('\r');
            }
            int I(string k, int def, int lo, int hi) => d.TryGetValue(k, out string s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? M.Clamp(v, lo, hi) : def;
            float F(string k, float def, float lo, float hi) => d.TryGetValue(k, out string s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && M.Finite(v) ? M.Clamp(v, lo, hi) : def;
            const int big = int.MaxValue;
            if (d.TryGetValue("name", out string n) && n.Trim().Length > 0) p.Name = n.Length > 16 ? n.Substring(0, 16) : n;
            p.Level = I("level", 1, 1, MaxLevel); p.Xp = I("xp", 0, 0, CostOf(p.Level) - 1); p.Scrap = I("scrap", 0, 0, big); p.LifetimeScrap = I("life", p.Scrap, 0, big);
            p.Fur = I("fur", 0, 0, Looks.Furs.Length - 1); p.Hat = I("hat", 0, 0, Looks.Hats.Length - 1); p.Class = (ApeClass)I("class", 0, 0, 2);
            p.Hats = d.TryGetValue("hats", out string h) && long.TryParse(h, NumberStyles.Integer, CultureInfo.InvariantCulture, out long hats) ? hats | 1L : 1L;
            if (!p.Owns(p.Hat)) p.Hat = 0;
            if (p.Level < Looks.ClassLevel[(int)p.Class]) p.Class = ApeClass.Diver;
            p.BestRounds = I("rounds", 0, 0, big); p.RunsPlayed = I("runs", 0, 0, big); p.LapWins = I("laps", 0, 0, big); p.HuntWins = I("hunts", 0, 0, big); p.Rips = I("rips", 0, 0, big);
            for (int i = 0; i < p.BestTimes.Length; i++) p.BestTimes[i] = F("time" + i, 0, 0, 1e5f);
            p.DailyBest = F("daily", 0, 0, 1e5f); p.DailyDay = I("dailyday", 0, 0, big);
            p.QuestDay = I("qday", 0, 0, big); p.Streak = I("streak", 0, 0, big); p.BestStreak = I("beststreak", 0, 0, big);
            for (int i = 0; i < p.QuestCount.Length; i++) { p.QuestCount[i] = I("q" + i, 0, 0, big); p.QuestPaid[i] = I("p" + i, 0, 0, 1) == 1; }
            p.SnapTurn = I("snap", 30, 0, 90); p.Gore = I("gore", 0, 0, 2); p.Volume = F("vol", 0.9f, 0, 1); p.Music = F("music", 0.5f, 0, 1); p.Vignette = I("vig", 1, 0, 1) == 1;
            return p;
        }
    }
}
