using System;
using System.Collections.Generic;

namespace RipDive.Core
{
    public struct ServerInfo { public string Name; public Mode Mode; public int Players, Max, Ping; }

    /// <summary>
    /// The public server list. There is no network yet: this makes up a believable list and fills the room with
    /// bots when you join. A real one only has to return the same kind of rows.
    /// </summary>
    public static class Servers
    {
        public const int Max = 8;
        public static readonly string[] ModeNames = { "DIVE RUN", "LAST LAP", "HUNT", "DAILY" };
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
                got.Add(new ServerInfo { Name = Regions[r] + " " + n, Mode = (Mode)(i % 3), Players = players, Max = Max, Ping = Pings[r] + (int)(5 * Math.Sin(time * 0.6 + wave)) });
            }
            return got;
        }
    }
}
