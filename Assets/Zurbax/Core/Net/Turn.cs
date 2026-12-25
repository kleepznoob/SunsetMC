using System.Collections.Generic;

namespace Zurbax.Core
{
    /// <summary>
    /// The next thing the room does together: a stage or the shop after it. Whoever opens it tells the others all there
    /// is to know, so everybody builds the same place with the same bots and enemies in it. The lobby is no turn.
    /// </summary>
    public sealed class Turn
    {
        public const int MostApes = 16;
        public int N, Stage, Round, Bots, Level = 1;
        public Phase Phase;
        public Mode Mode;
        public uint Seed;
        /// <summary>The place it leaves from.</summary>
        public uint From;
        /// <summary>Who the beast or the monster is.</summary>
        public ulong Beast;
        public readonly List<string> Curses = new List<string>();
        /// <summary>Who is coming along.</summary>
        public readonly List<ulong> Who = new List<ulong>();

        /// <summary>Two players see each other when this is the same for both. 0 is the lobby.</summary>
        public uint Key { get { uint h = 2166136261u; void Mix(uint v) { h = (h ^ v) * 16777619u; h ^= h >> 13; } Mix((uint)N); Mix(Seed); Mix((uint)Phase * 7 + (uint)Stage * 31 + (uint)Mode * 101); return h == 0 ? 1 : h; } }

        public void Write(Pack p)
        {
            p.Short(N); p.Byte((int)Phase); p.Byte((int)Mode); p.Byte(Stage); p.Short(Round); p.Byte(Bots); p.Byte(Level); p.Int(Seed); p.Int(From); p.Long(Beast);
            p.Byte(Curses.Count); foreach (string id in Curses) p.Byte(Shop.IndexOfCurse(id));
            p.Byte(Who.Count); foreach (ulong w in Who) p.Long(w);
        }

        public static Turn Read(Pack p)
        {
            var t = new Turn { N = p.UShort(), Phase = (Phase)p.Byte(), Mode = (Mode)p.Byte(), Stage = p.Byte(), Round = p.UShort(), Bots = p.Byte(), Level = p.Byte(), Seed = p.Int(), From = p.Int(), Beast = p.Long() };
            int n = p.Byte(); if (n > 60) p.Bad = true; for (int i = 0; i < n && !p.Bad; i++) { int c = p.Byte(); if (c < Shop.Curses.Length) t.Curses.Add(Shop.Curses[c].Id); else p.Bad = true; }
            n = p.Byte(); if (n > MostApes) p.Bad = true; for (int i = 0; i < n && !p.Bad; i++) t.Who.Add(p.Long());
            if (t.Phase == Phase.Lobby || t.Phase > Phase.Shop || t.Mode > Mode.Monster || t.Stage > 2 || t.Bots > MostApes || t.Level < 1 || t.Level > Profile.MaxLevel || t.Round < 1) p.Bad = true;
            return p.Bad ? null : t;
        }
    }

    /// <summary>What there is to see of a player before they do anything.</summary>
    public struct Card
    {
        public string Name;
        public int Fur, Hat, Outfit, Level, Rank, Stars, Monster;
        public ApeClass Class;
        public bool Gold;

        public void Write(Pack p) { p.Text(Name, Profile.NameMax); p.Byte(Fur); p.Byte(Hat); p.Byte(Outfit); p.Byte(Level); p.Short(Rank); p.Byte(Stars); p.Byte(Monster); p.Byte((int)Class); p.Byte(Gold ? 1 : 0); }

        public static Card Read(Pack p)
        {
            var c = new Card { Name = p.Text(Profile.NameMax), Fur = p.Byte(), Hat = p.Byte(), Outfit = p.Byte(), Level = p.Byte(), Rank = p.UShort(), Stars = p.Byte(), Monster = p.Byte(), Class = (ApeClass)p.Byte(), Gold = p.Byte() == 1 };
            if (c.Name == "") c.Name = Profile.NoName;
            if (c.Fur >= Looks.Furs.Length || c.Hat >= Looks.Hats.Length || c.Outfit >= Looks.Outfits.Length || c.Level < 1 || c.Level > Profile.MaxLevel || c.Rank > Ladder.MaxRank || c.Stars > Profile.MaxStars || c.Monster >= Sim.Monsters || c.Class > ApeClass.Floater) p.Bad = true;
            return c;
        }

        public bool Same(in Card o) => Name == o.Name && Fur == o.Fur && Hat == o.Hat && Outfit == o.Outfit && Level == o.Level && Rank == o.Rank && Stars == o.Stars && Monster == o.Monster && Class == o.Class && Gold == o.Gold;

        public void Wear(Ape a) { a.Name = Name; a.Fur = Fur; a.Hat = Hat; a.Outfit = Outfit; a.Level = Level; a.Rank = Rank; a.Stars = Stars; a.Class = Class; a.Gold = Gold; }
    }
}
