using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Zurbax.Core
{
    /// <summary>Everything that survives between sessions: level, scrap, looks, quests, records and settings.</summary>
    public sealed class Profile
    {
        public const int MaxLevel = 100;

        /// <summary>What you are called until you type something else.</summary>
        public const string NoName = "APE";
        /// <summary>Longest name that still fits over a head.</summary>
        public const int NameMax = 12;

        public string Name = NoName;
        public int Fur, Hat, Outfit;
        public ApeClass Class;
        /// <summary>Which monster you are when you play one: a place in the Foe list.</summary>
        public int Monster;
        /// <summary>One bit for each hat and each outfit you own. The first one is none at all.</summary>
        public long Hats = 1, Outfits = 1;

        // Scrap and level are never stored. They are worked out from three running totals, so there is no single number to edit.
        private Guarded _earned, _spent, _paid;
        // What cannot be bought: skulls and rare furs, one bit each, rank points and stars.
        private Guarded _skulls, _rares, _rank, _stars;
        /// <summary>All the scrap ever earned.</summary>
        public int LifetimeScrap => _earned.Value;
        public int Scrap => Math.Max(0, _earned.Value - _spent.Value);
        public int Level => LevelAt(_paid.Value);
        public int Xp { get { int l = Level; return l >= MaxLevel ? 0 : _paid.Value - TotalFor(l); } }

        public const int MapSkulls = 5, AllSkulls = (1 << MapSkulls * 3) - 1, StarLevel = 30, MaxStars = 10, GoldKills = 100;
        public int Skulls => _skulls.Value;
        public static int SkullBit(int map, int i) => 1 << (map * MapSkulls + i);
        public bool HasSkull(int map, int i) => (_skulls.Value & SkullBit(map, i)) != 0;
        public int SkullsOn(int map) { int n = 0; for (int i = 0; i < MapSkulls; i++) if (HasSkull(map, i)) n++; return n; }
        /// <summary>Keeps skulls that were found. The last one brings one to wear.</summary>
        public void AddSkulls(int bits) { _skulls.Value = (_skulls.Value | bits) & AllSkulls; if (_skulls.Value == AllSkulls) Hats |= 1L << Looks.SkullHat; }

        public bool HasRare(int k) => (_rares.Value & 1 << k) != 0;
        public void AddRare(int k) => _rares.Value |= 1 << k;
        public bool OwnsFur(int fur) => fur < Looks.Common || HasRare(fur - Looks.Common);

        public int Rank => _rank.Value;
        /// <summary>Moves your rank and says how far it really went.</summary>
        public int AddRank(int by) { int was = _rank.Value; _rank.Value = M.Clamp(was + by, 0, Ladder.MaxRank); return _rank.Value - was; }

        public int Stars => _stars.Value;
        public bool CanStar => Level >= StarLevel && Stars < MaxStars;
        /// <summary>Thirty levels for a star. XP past level thirty is kept, and so is everything you own.</summary>
        public bool AddStar()
        {
            if (!CanStar) return false;
            _paid.Value -= TotalFor(StarLevel); _stars.Value++; Shut(); return true;
        }

        /// <summary>Puts back what the level you are now does not open.</summary>
        private void Shut() { if (Level < Looks.ClassLevel[(int)Class]) Class = ApeClass.Diver; if (Level < Looks.MonsterLevel[Monster]) Monster = 0; }

        /// <summary>Apes caught as each monster. A hundred turns its arms to gold.</summary>
        public readonly int[] MonsterKills = new int[Sim.Monsters];
        public int AllKills { get { int n = 0; foreach (int k in MonsterKills) n += k; return n; } }
        public bool GoldArms(int monster) => MonsterKills[monster] >= GoldKills;

        public int BestRounds, RunsPlayed, LapWins, HuntWins, MonsterWins, Rips;
        public readonly float[] BestTimes = new float[3];
        public float DailyBest;
        public int DailyDay;

        public int QuestDay, Streak, BestStreak;
        public readonly int[] QuestCount = new int[Quests.PerDay];
        public readonly bool[] QuestPaid = new bool[Quests.PerDay];

        /// <summary>Best time around the lobby's gongs, and the most dunks without a miss.</summary>
        public float GongBest;
        public int Dunks, DunkBest, DunkDay, DunksPaid;

        /// <summary>Runs the referee threw out: today, and ever.</summary>
        public int Strikes, StrikeDay, ThrownOut;

        // Settings.
        public int SnapTurn = 30;
        public int Gore;
        public float Volume = 0.9f, Music = 0.5f;
        public bool Vignette = true;
        /// <summary>Listen to the microphone, so your ape's mouth moves with yours.</summary>
        public bool Mic = true;
        /// <summary>Talk to the people in the room, and hear them.</summary>
        public bool Voice = true;

        /// <summary>Scrap needed to go from a level to the next one. One scrap is one XP.</summary>
        public static int CostOf(int level) => level * 100;
        public int ToNext => Level >= MaxLevel ? 0 : CostOf(Level) - Xp;

        /// <summary>XP it takes to get to a level from nothing.</summary>
        public static int TotalFor(int level) => 50 * level * (level - 1);

        private static int LevelAt(int xp)
        {
            int l = M.Clamp((int)((1 + Math.Sqrt(1 + 0.08 * Math.Max(0, xp))) / 2), 1, MaxLevel);
            if (l < MaxLevel && TotalFor(l + 1) <= xp) l++;
            return l > 1 && TotalFor(l) > xp ? l - 1 : l;
        }

        /// <summary>Pays scrap into the next level. Returns how many levels that gained.</summary>
        public int BuyXp(int amount)
        {
            int from = Level;
            amount = Math.Min(Math.Min(amount, Scrap), TotalFor(MaxLevel) - _paid.Value);
            if (amount <= 0) return 0;
            _spent.Value += amount; _paid.Value += amount;
            return Level - from;
        }

        public void AddScrap(int n) { if (n > 0) _earned.Value = (int)Math.Min(int.MaxValue, (long)_earned.Value + n); }

        public bool Spend(int n)
        {
            if (n < 0 || n > Scrap) return false;
            _spent.Value += n;
            return true;
        }

        /// <summary>
        /// Books that balance: nothing touched in memory, never more spent than earned, and everything owned was paid for.
        /// </summary>
        public bool Honest
        {
            get
            {
                if (!_earned.Ok || !_spent.Ok || !_paid.Ok || !_skulls.Ok || !_rares.Ok || !_rank.Ok || !_stars.Ok) return false;
                if (_rank.Value < 0 || _rank.Value > Ladder.MaxRank || _stars.Value < 0 || _stars.Value > MaxStars || !OwnsFur(Fur) || Owns(Looks.SkullHat) && Skulls != AllSkulls) return false;
                long worn = (long)_stars.Value * TotalFor(StarLevel); for (int i = 1; i < Looks.Hats.Length; i++) if (Owns(i)) worn += Looks.Hats[i].Cost;
                for (int i = 1; i < Looks.Outfits.Length; i++) if (OwnsOutfit(i)) worn += Looks.Outfits[i].Cost;
                return _spent.Value >= 0 && _paid.Value >= 0 && _spent.Value <= _earned.Value && _paid.Value + worn <= _spent.Value;
            }
        }

        /// <summary>Makes the books balance again by giving up whatever cannot be accounted for.</summary>
        public void Balance()
        {
            int earned = Math.Max(0, _earned.Value), spent = M.Clamp(_spent.Value, 0, earned), paid = M.Clamp(_paid.Value, 0, Math.Min(spent, TotalFor(MaxLevel)));
            long left = spent - paid;
            int stars = M.Clamp(_stars.Value, 0, (int)Math.Min(MaxStars, left / TotalFor(StarLevel))); left -= (long)stars * TotalFor(StarLevel); _stars.Value = stars; _rank.Value = M.Clamp(_rank.Value, 0, Ladder.MaxRank); _skulls.Value &= AllSkulls; _rares.Value = _rares.Value;
            if (Skulls == AllSkulls) Hats |= 1L << Looks.SkullHat; else Hats &= ~(1L << Looks.SkullHat); if (!OwnsFur(Fur)) Fur = 0;
            for (int i = 1; i < Looks.Hats.Length; i++) if (Owns(i)) { if (Looks.Hats[i].Cost <= left) left -= Looks.Hats[i].Cost; else Hats &= ~(1L << i); }
            for (int i = 1; i < Looks.Outfits.Length; i++) if (OwnsOutfit(i)) { if (Looks.Outfits[i].Cost <= left) left -= Looks.Outfits[i].Cost; else Outfits &= ~(1L << i); }
            _earned.Value = earned; _spent.Value = spent; _paid.Value = paid;
            if (!Owns(Hat)) Hat = 0; if (!OwnsOutfit(Outfit)) Outfit = 0;
            Shut();
        }

        /// <summary>Drops all progress but keeps the name, fur and settings.</summary>
        public void Forget()
        {
            _earned.Value = _spent.Value = _paid.Value = _skulls.Value = _rares.Value = _rank.Value = _stars.Value = 0; Array.Clear(MonsterKills, 0, MonsterKills.Length); if (Fur >= Looks.Common) Fur = 0; Hats = Outfits = 1; Hat = Outfit = Monster = 0; Class = ApeClass.Diver;
            BestRounds = RunsPlayed = LapWins = HuntWins = MonsterWins = Rips = 0; Array.Clear(BestTimes, 0, BestTimes.Length); DailyBest = 0; DailyDay = 0;
            QuestDay = Streak = BestStreak = 0; Array.Clear(QuestCount, 0, QuestCount.Length); Array.Clear(QuestPaid, 0, QuestPaid.Length);
            GongBest = 0; Dunks = DunkBest = DunkDay = DunksPaid = 0;
        }

        public bool Owns(int hat) => (Hats & (1L << hat)) != 0;
        public bool OwnsOutfit(int outfit) => (Outfits & (1L << outfit)) != 0;

        public string Save()
        {
            var b = new StringBuilder();
            void W(string k, object v) => b.Append(k).Append('=').Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append('\n');
            W("v", 2); W("name", Name.Replace("\n", " ").Replace("=", " ")); W("earned", _earned.Value); W("spent", _spent.Value); W("paid", _paid.Value);
            W("fur", Fur); W("hat", Hat); W("class", (int)Class); W("hats", Hats); W("outfit", Outfit); W("outfits", Outfits);
            W("rounds", BestRounds); W("runs", RunsPlayed); W("laps", LapWins); W("hunts", HuntWins); W("mon", Monster); W("monwins", MonsterWins); W("rips", Rips);
            W("skulls", Skulls); W("rares", _rares.Value); W("rank", Rank); W("stars", Stars); for (int i = 0; i < MonsterKills.Length; i++) W("kills" + i, MonsterKills[i]);
            for (int i = 0; i < BestTimes.Length; i++) W("long" + i, BestTimes[i]);
            W("daily", DailyBest); W("dailyday", DailyDay);
            W("qday", QuestDay); W("streak", Streak); W("beststreak", BestStreak);
            for (int i = 0; i < QuestCount.Length; i++) { W("q" + i, QuestCount[i]); W("p" + i, QuestPaid[i] ? 1 : 0); }
            W("gong", GongBest); W("dunks", Dunks); W("dunkbest", DunkBest); W("dunkday", DunkDay); W("dunkpaid", DunksPaid);
            W("strikes", Strikes); W("strikeday", StrikeDay); W("thrown", ThrownOut);
            W("snap", SnapTurn); W("gore", Gore); W("vol", Volume); W("music", Music); W("vig", Vignette ? 1 : 0); W("mic", Mic ? 1 : 0); W("voice", Voice ? 1 : 0);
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
            if (d.TryGetValue("name", out string n) && n.Trim().Length > 0) p.Name = n.Length > NameMax ? n.Substring(0, NameMax).TrimEnd() : n;
            if (I("v", 1, 1, big) < 2)
            {
                // Before the books: a level, some XP and a pile of scrap.
                int level = I("level", 1, 1, MaxLevel), paid = Math.Min(TotalFor(MaxLevel), TotalFor(level) + I("xp", 0, 0, CostOf(level) - 1)), had = I("scrap", 0, 0, big);
                long life = Math.Max(I("life", 0, 0, big), (long)paid + had), spent = life - had;
                p._earned.Value = (int)Math.Min(big, life); p._spent.Value = (int)Math.Min(big, spent); p._paid.Value = paid;
            }
            else { p._earned.Value = I("earned", 0, 0, big); p._spent.Value = I("spent", 0, 0, big); p._paid.Value = I("paid", 0, 0, TotalFor(MaxLevel)); }
            p.Fur = I("fur", 0, 0, Looks.Furs.Length - 1); p.Hat = I("hat", 0, 0, Looks.Hats.Length - 1); p.Class = (ApeClass)I("class", 0, 0, 2); p.Monster = I("mon", 0, 0, Sim.Monsters - 1);
            long Bits(string k) => d.TryGetValue(k, out string h) && long.TryParse(h, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l) ? l | 1L : 1L;
            p.Hats = Bits("hats"); p.Outfits = Bits("outfits"); p.Outfit = I("outfit", 0, 0, Looks.Outfits.Length - 1);
            p._skulls.Value = I("skulls", 0, 0, AllSkulls); p._rares.Value = I("rares", 0, 0, (1 << Looks.RareOdds.Length) - 1); p._rank.Value = I("rank", 0, 0, Ladder.MaxRank); p._stars.Value = I("stars", 0, 0, MaxStars);
            for (int i = 0; i < p.MonsterKills.Length; i++) p.MonsterKills[i] = I("kills" + i, 0, 0, big);
            p.Balance();
            p.BestRounds = I("rounds", 0, 0, big); p.RunsPlayed = I("runs", 0, 0, big); p.LapWins = I("laps", 0, 0, big); p.HuntWins = I("hunts", 0, 0, big); p.MonsterWins = I("monwins", 0, 0, big); p.Rips = I("rips", 0, 0, big);
            // Times from before the stages grew are not worth comparing, so they are under another name.
            for (int i = 0; i < p.BestTimes.Length; i++) p.BestTimes[i] = F("long" + i, 0, 0, 1e5f);
            p.DailyBest = F("daily", 0, 0, 1e5f); p.DailyDay = I("dailyday", 0, 0, big);
            p.QuestDay = I("qday", 0, 0, big); p.Streak = I("streak", 0, 0, big); p.BestStreak = I("beststreak", 0, 0, big);
            for (int i = 0; i < p.QuestCount.Length; i++) { p.QuestCount[i] = I("q" + i, 0, 0, big); p.QuestPaid[i] = I("p" + i, 0, 0, 1) == 1; }
            p.GongBest = F("gong", 0, 0, 1e5f); p.Dunks = I("dunks", 0, 0, big); p.DunkBest = I("dunkbest", 0, 0, big); p.DunkDay = I("dunkday", 0, 0, big); p.DunksPaid = I("dunkpaid", 0, 0, big);
            p.Strikes = I("strikes", 0, 0, big); p.StrikeDay = I("strikeday", 0, 0, big); p.ThrownOut = I("thrown", 0, 0, big);
            p.SnapTurn = I("snap", 30, 0, 90); p.Gore = I("gore", 0, 0, 2); p.Volume = F("vol", 0.9f, 0, 1); p.Music = F("music", 0.5f, 0, 1); p.Vignette = I("vig", 1, 0, 1) == 1; p.Mic = I("mic", 1, 0, 1) == 1; p.Voice = I("voice", 1, 0, 1) == 1;
            return p;
        }
    }
}
