using System.Collections.Generic;
using System.Text;

namespace Zurbax.Core
{
    /// <summary>Ranks, and the top ten on the lobby wall. Until there are real servers the other names are made up, and the board says so.</summary>
    public static class Ladder
    {
        public enum Tab { Rank, Time, Kills }

        public static readonly string[] Tiers = { "TWIG", "BARK", "STONE", "IRON", "GOLD", "DIAMOND", "ZURBAX" };
        public static readonly int[] TierAt = { 0, 200, 500, 900, 1400, 2000, 2800 };
        public static readonly int[] TierColor = { 0xB08A5A, 0xC97B3A, 0xA9AEB8, 0xDCE3EC, 0xFFC21A, 0x7FE9FF, 0xFF5AC8 };
        public const int MaxRank = 9999;

        public static int TierOf(int rank) { int t = 0; while (t + 1 < TierAt.Length && rank >= TierAt[t + 1]) t++; return t; }

        /// <summary>What a finished game does to your rank. The runs against the clock do nothing. Losing costs more the higher you are.</summary>
        public static int Change(Mode mode, bool won, int place, int kills, int rank)
        {
            int[] laps = { 30, 15, 5, -8, -14, -20 };
            int c = mode == Mode.LastLap ? laps[M.Clamp(place, 1, 6) - 1] : mode == Mode.Hunt ? won ? 20 : -12 : mode == Mode.Monster ? won ? 25 : kills * 2 - 15 : 0;
            return c >= 0 ? c : c * (4 + TierOf(rank)) / 4;
        }

        /// <summary>Ten rows, best first, with you in your place among them, or under them if you are not that good yet.</summary>
        public static string Board(Tab tab, int map, Profile me, int today)
        {
            var rng = new Rng((uint)(today / 7 * 31 + (int)tab * 7 + map + 3)); string[] names = Sim.BotNames; var rows = new List<(string Name, float V)>();
            int first = rng.Int(names.Length);
            for (int i = 0; i < 10; i++)
                rows.Add((names[(first + i * 3) % names.Length], tab == Tab.Rank ? 3400 - i * 270 + rng.Int(120) : tab == Tab.Kills ? 4600 / (1 + i * 0.45f) + rng.Int(60) : new[] { 88f, 84f, 98f }[map] + i * 6.5f + rng.Range(0f, 5f)));
            float mine = tab == Tab.Rank ? me.Rank : tab == Tab.Kills ? me.AllKills : me.BestTimes[map]; bool low = tab == Tab.Time;
            int at = 0; while (at < rows.Count && (mine <= 0 || (low ? rows[at].V <= mine : rows[at].V >= mine))) at++;
            bool made = at < 10; if (made) { rows.Insert(at, (me.Name + " (YOU)", mine)); rows.RemoveAt(10); }
            string Show(float v) => tab == Tab.Time ? v <= 0 ? "NO TIME YET" : Game.Clock(v) : tab == Tab.Rank ? (int)v + " " + Tiers[TierOf((int)v)] : ((int)v).ToString();
            var b = new StringBuilder(); for (int i = 0; i < 10; i++) b.Append(i + 1).Append(".  ").Append(rows[i].Name.ToUpperInvariant()).Append("   ").Append(Show(rows[i].V)).Append('\n');
            return b.Append(made ? "" : "YOU   " + Show(mine) + "\n").ToString();
        }
    }
}
