namespace Zurbax.Core
{
    public enum Stat : byte { Stages, Scrap, Parries, FoeRips, Rings, Bombs, PartsSold, LapsRun, Hunts, Dives, BeastRips, CleanStage, HeadDunks, GongRuns, HighFives }

    public sealed class Quest { public Stat Stat; public string Text; public int Goal, Pay; }

    /// <summary>Three small jobs a day, the same three for everybody. Doing all of them keeps a streak going.</summary>
    public static class Quests
    {
        public const int PerDay = 3;

        public static readonly Quest[] Pool =
        {
            new Quest { Stat = Stat.Stages, Text = "Clear 3 stages", Goal = 3, Pay = 150 },
            new Quest { Stat = Stat.Scrap, Text = "Pick up 200 scrap", Goal = 200, Pay = 150 },
            new Quest { Stat = Stat.Parries, Text = "Parry 5 attacks", Goal = 5, Pay = 200 },
            new Quest { Stat = Stat.FoeRips, Text = "Tear 2 stunned enemies in half", Goal = 2, Pay = 250 },
            new Quest { Stat = Stat.Rings, Text = "Fly through 6 rings", Goal = 6, Pay = 120 },
            new Quest { Stat = Stat.Bombs, Text = "Get thrown by 3 bombs and live", Goal = 3, Pay = 160 },
            new Quest { Stat = Stat.PartsSold, Text = "Sell 5 body parts", Goal = 5, Pay = 180 },
            new Quest { Stat = Stat.LapsRun, Text = "Survive 3 laps of LAST LAP", Goal = 3, Pay = 200 },
            new Quest { Stat = Stat.Hunts, Text = "Play 2 rounds of HUNT", Goal = 2, Pay = 160 },
            new Quest { Stat = Stat.Dives, Text = "Dive 30 times", Goal = 30, Pay = 120 },
            new Quest { Stat = Stat.BeastRips, Text = "Rip 4 limbs as the beast", Goal = 4, Pay = 220 },
            new Quest { Stat = Stat.CleanStage, Text = "Clear a stage without falling in", Goal = 1, Pay = 200 },
            new Quest { Stat = Stat.HeadDunks, Text = "Dunk 5 parts in the lobby", Goal = 5, Pay = 120 },
            new Quest { Stat = Stat.GongRuns, Text = "Finish the gong run", Goal = 1, Pay = 120 },
            new Quest { Stat = Stat.HighFives, Text = "Give 5 high fives", Goal = 5, Pay = 100 }
        };

        public static Quest Of(int day, int slot)
        {
            // Three different picks per day, spread out so they are never the same kind.
            var rng = new Rng((uint)(day * 7919 + 13));
            int third = Pool.Length / PerDay;
            int pick = 0;
            for (int i = 0; i <= slot; i++) pick = rng.Int(third);
            return Pool[(slot + pick * PerDay) % Pool.Length];
        }

        /// <summary>Starts a new day if the date has changed. Missing a day ends the streak.</summary>
        public static void Roll(Profile p, int day)
        {
            if (p.QuestDay == day) return;
            if (day < p.QuestDay)
            {
                // Winding the clock back does not hand out the same quests twice. Today is a rest day; tomorrow is normal.
                p.Streak = 0; p.QuestDay = day;
                for (int i = 0; i < PerDay; i++) { p.QuestCount[i] = 0; p.QuestPaid[i] = true; }
                return;
            }
            bool finished = p.QuestDay != 0;
            for (int i = 0; i < PerDay; i++) finished &= p.QuestPaid[i];
            if (!finished || day != p.QuestDay + 1) p.Streak = 0;
            p.QuestDay = day;
            for (int i = 0; i < PerDay; i++) { p.QuestCount[i] = 0; p.QuestPaid[i] = false; }
        }

        /// <summary>Counts something towards today's quests. Returns the slot of one that just finished, or -1.</summary>
        public static int Count(Profile p, Stat s, int n)
        {
            int done = -1;
            for (int i = 0; i < PerDay; i++)
            {
                Quest q = Of(p.QuestDay, i);
                if (q.Stat != s || p.QuestCount[i] >= q.Goal) continue;
                p.QuestCount[i] += n;
                if (p.QuestCount[i] >= q.Goal) { p.QuestCount[i] = q.Goal; done = i; }
            }
            return done;
        }

        public static bool Ready(Profile p, int slot) => !p.QuestPaid[slot] && p.QuestCount[slot] >= Of(p.QuestDay, slot).Goal;

        /// <summary>Collects a finished quest. Streak days pay a bit more, up to double.</summary>
        public static int Claim(Profile p, int slot)
        {
            if (!Ready(p, slot)) return 0;
            int pay = Of(p.QuestDay, slot).Pay;
            pay += pay * System.Math.Min(10, p.Streak) / 10;
            p.QuestPaid[slot] = true;
            p.AddScrap(pay);
            bool all = true;
            for (int i = 0; i < PerDay; i++) all &= p.QuestPaid[i];
            if (all) { p.Streak++; if (p.Streak > p.BestStreak) p.BestStreak = p.Streak; }
            return pay;
        }
    }
}
