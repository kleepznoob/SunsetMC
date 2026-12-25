using System;
using System.Collections.Generic;

namespace Zurbax.Core
{
    public struct ServerInfo
    {
        public string Name;
        /// <summary>What a friend types into the lobby computer to end up in the same place.</summary>
        public string Code;
        /// <summary>A room somebody made up a code for. It is on no list.</summary>
        public bool Private;
        public Mode Mode;
        public int Players, Max, Ping;
        /// <summary>The real room behind it, or 0 when it is made up.</summary>
        public ulong Room;
        /// <summary>They are in the middle of a run.</summary>
        public bool Playing;
    }

    /// <summary>
    /// The server list for a game that cannot reach anybody, like the one on a headset: this makes up a believable list
    /// and fills the room with bots when you join. Real rooms come from an IWire and look just the same.
    /// </summary>
    public static class Servers
    {
        public const int Max = 8, Pages = 4, CodeMax = 8, CodeMin = 3;
        public static readonly string[] ModeNames = { "DIVE RUN", "LAST LAP", "HUNT", "DAILY", "MONSTER" };
        private static readonly string[] Regions = { "US EAST", "US WEST", "EUROPE", "BRAZIL", "ASIA" };
        private static readonly int[] Pings = { 34, 71, 96, 128, 164 };

        public static List<ServerInfo> List(int page, double time)
        {
            var got = new List<ServerInfo>();
            var rng = new Rng((uint)(page * 977 + 5));
            for (int i = 0; i < 5; i++)
            {
                int r = rng.Int(Regions.Length), n = 1000 + rng.Int(9000), b = rng.Int(Max), wave = rng.Int(1000);
                int players = M.Clamp(1 + b + (int)Math.Round(1.6 * Math.Sin(time * 0.05 + wave)), 1, Max);
                string name = Regions[r] + " " + n; got.Add(new ServerInfo { Name = name, Code = CodeOf(name), Mode = i == 4 ? Mode.Monster : (Mode)(i % 3), Players = players, Max = Max, Ping = Pings[r] + (int)(5 * Math.Sin(time * 0.6 + wave)) });
            }
            return got;
        }

        /// <summary>Four letters, without the ones that look like numbers.</summary>
        public static string CodeOf(string name)
        {
            const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; uint h = Rng.Hash(name) * 2654435761u; var c = new char[4];
            for (int i = 0; i < c.Length; i++) { c[i] = letters[(int)(h % (uint)letters.Length)]; h /= (uint)letters.Length; }
            return new string(c);
        }

        /// <summary>The public server with this code, or else a room of your own that anybody with the code can join.</summary>
        public static ServerInfo Find(string code, Mode mode, double time)
        {
            for (int p = 0; p < Pages; p++) foreach (ServerInfo s in List(p, time)) if (s.Code == code) return s;
            return new ServerInfo { Name = "ROOM " + code, Code = code, Private = true, Mode = mode, Players = 1, Max = Max, Ping = 0 };
        }

        /// <summary>Any public server with room in it, but not the one you are in.</summary>
        public static ServerInfo Random(Rng rng, string here, double time)
        {
            var open = new List<ServerInfo>();
            for (int p = 0; p < Pages; p++) foreach (ServerInfo s in List(p, time)) if (s.Players < s.Max && s.Name != here) open.Add(s);
            return open.Count > 0 ? open[rng.Int(open.Count)] : List(0, time)[0];
        }
    }
}
