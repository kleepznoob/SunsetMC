using System;
using System.Collections.Generic;

namespace Zurbax.Core
{
    public sealed class Upgrade
    {
        public string Id, Name, Text;
        public int Cost, Max, Level;
        public Action<Mods> Apply;
    }

    public sealed class Curse
    {
        public string Id, Name, Text;
        public int Max = 1;
        public Foe Foe = Foe.Count;
        public Action<Mods> Apply;
    }

    /// <summary>What the shop sells, and what it makes you put up with in return.</summary>
    public static class Shop
    {
        private static Upgrade U(string id, string name, string text, int cost, int max, int level, Action<Mods> f)
            => new Upgrade { Id = id, Name = name, Text = text, Cost = cost, Max = max, Level = level, Apply = f };

        public static readonly Upgrade[] Upgrades =
        {
            U("lungs", "BIG LUNGS", "+25 stamina", 60, 4, 1, m => m.Stamina += 25),
            U("heart", "BIG HEART", "+25 health", 60, 4, 1, m => m.Hp += 25),
            U("magnet", "SCRAP MAGNET", "Scrap flies to you", 110, 3, 1, m => m.Magnet += 1.1f),
            U("shiny", "SHINY SCRAP", "+25% scrap", 80, 4, 1, m => m.Yield += 0.25f),
            U("clock", "MORE TIME", "+15 seconds", 90, 3, 1, m => m.Time += 15),
            U("wind", "SECOND WIND", "Stamina refills 40% faster", 90, 3, 1, m => m.StaminaRegen *= 1.4f),
            U("spring", "SPRING ARMS", "Pushes are 6% stronger", 130, 4, 1, m => m.Push += 0.06f),
            U("flow", "FLOW STATE", "+12% top speed", 130, 4, 1, m => m.Flow += 0.12f),
            U("spare", "SPARE BODY", "One more life", 150, 9, 1, m => { }),
            U("fur", "BLAST FUR", "Bombs hurt half, launch further", 70, 1, 2, m => m.BlastHurt *= 0.5f),
            U("hop", "AIR HOP", "Left trigger in the air: jump again", 140, 2, 3, m => m.AirHops++),
            U("moss", "MOSSY FUR", "Heal slowly, all the time", 120, 3, 4, m => m.Regen += 1.3f),
            U("parry", "LONG PARRY", "Parry window 50% longer", 100, 2, 5, m => m.ParryWindow *= 1.5f),
            U("socket", "TIGHT SOCKETS", "Arms take twice as long to rip", 110, 2, 6, m => m.SocketTime *= 2f),
            U("butcher", "BUTCHER", "Body parts are worth double", 90, 2, 7, m => m.GibWorth *= 2f),
            U("bones", "FEATHER BONES", "8% less gravity", 140, 3, 8, m => m.Gravity -= 0.08f)
        };

        private static Curse C(string id, string name, string text, int max, Action<Mods> f) => new Curse { Id = id, Name = name, Text = text, Max = max, Apply = f };
        private static Curse Joins(Foe f) => new Curse { Id = "foe" + (int)f, Name = Sim.FoeNames[(int)f] + " JOINS", Text = Sim.FoeTips[(int)f], Foe = f, Max = 2, Apply = m => { } };

        public static readonly Curse[] Curses =
        {
            Joins(Foe.Cubey), Joins(Foe.Disc), Joins(Foe.Shreddy), Joins(Foe.Marsh), Joins(Foe.Bomby), Joins(Foe.Corrupt),
            Joins(Foe.Toasty), Joins(Foe.Lootie), Joins(Foe.Magno), Joins(Foe.Ticky), Joins(Foe.Bulby), Joins(Foe.Boxy),
            C("pockets", "LOOSE POCKETS", "Drop 10 scrap every time you are hurt", 3, m => m.LoosePockets += 10),
            C("clockless", "NO CLOCK", "You cannot see the timer", 1, m => m.HideTimer = true),
            C("heavy", "HEAVY BONES", "8% more gravity", 3, m => m.Gravity += 0.08f),
            C("breath", "SHORT BREATH", "Stamina refills 25% slower", 3, m => m.StaminaRegen *= 0.75f),
            C("fog", "THICK FOG", "You cannot see far", 1, m => m.Fog = true),
            C("season", "BOMB SEASON", "Some scrap is bombs now", 1, m => m.MoreBombs = true),
            C("weak", "WEAK SOCKETS", "Hard hits can knock an arm off", 1, m => m.WeakSockets = true),
            C("tide", "COLD WATER", "Falling in hurts twice as much", 2, m => m.FallHurt *= 2f),
            C("hurry", "HURRY UP", "15 seconds less", 3, m => m.Time -= 15),
            C("lap", "LAP TWO", "Run it twice. The track falls apart behind you.", 1, m => m.Laps = 2)
        };

        public static Upgrade UpgradeOf(string id) { foreach (Upgrade u in Upgrades) if (u.Id == id) return u; return null; }
        public static int IndexOfCurse(string id) { for (int i = 0; i < Curses.Length; i++) if (Curses[i].Id == id) return i; return 0; }
        public static Curse CurseOf(string id) { foreach (Curse c in Curses) if (c.Id == id) return c; return null; }
        public static int Count(List<string> have, string id) { int n = 0; foreach (string s in have) if (s == id) n++; return n; }

        public static Mods Build(List<string> upgrades, List<string> curses)
        {
            var m = new Mods();
            foreach (string id in upgrades) UpgradeOf(id)?.Apply(m);
            foreach (string id in curses) CurseOf(id)?.Apply(m);
            return m;
        }

        /// <summary>Picks a few upgrades you do not already have the most of.</summary>
        public static List<Upgrade> Offer(Rng rng, List<string> have, int level, int n)
        {
            var pool = new List<Upgrade>();
            foreach (Upgrade u in Upgrades) if (level >= u.Level && Count(have, u.Id) < u.Max) pool.Add(u);
            return Draw(rng, pool, n);
        }

        public static List<Curse> OfferCurses(Rng rng, List<string> have, int n)
        {
            var pool = new List<Curse>();
            foreach (Curse c in Curses) if (Count(have, c.Id) < c.Max) pool.Add(c);
            return Draw(rng, pool, n);
        }

        private static List<T> Draw<T>(Rng rng, List<T> pool, int n)
        {
            var got = new List<T>();
            while (got.Count < n && pool.Count > 0) { int i = rng.Int(pool.Count); got.Add(pool[i]); pool.RemoveAt(i); }
            return got;
        }
    }
}
