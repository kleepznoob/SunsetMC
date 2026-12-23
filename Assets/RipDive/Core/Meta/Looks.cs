namespace RipDive.Core
{
    public sealed class HatInfo { public string Id, Name; public int Cost, Level; }

    /// <summary>Fur colours (free), hats (bought with scrap) and what each level opens up.</summary>
    public static class Looks
    {
        public static readonly string[] FurNames = { "CLEMENTINE", "SKY", "MOSS", "BUBBLEGUM", "GRAPE", "BANANA", "SMOKE", "CHERRY", "SNOW", "MIDNIGHT" };
        public static readonly int[] Furs = { 0xFF8A2B, 0x3FA9F5, 0x5DBB3F, 0xFF7AB8, 0x8E5BE0, 0xFFD23C, 0x8C929C, 0xE23B3B, 0xF2F0E8, 0x39406B };

        public static readonly HatInfo[] Hats =
        {
            new HatInfo { Id = "none", Name = "NO HAT" },
            new HatInfo { Id = "cone", Name = "ROAD CONE", Cost = 150, Level = 1 },
            new HatInfo { Id = "party", Name = "PARTY HAT", Cost = 250, Level = 2 },
            new HatInfo { Id = "bucket", Name = "BUCKET", Cost = 400, Level = 3 },
            new HatInfo { Id = "prop", Name = "PROPELLER", Cost = 700, Level = 5 },
            new HatInfo { Id = "plunger", Name = "PLUNGER", Cost = 900, Level = 7 },
            new HatInfo { Id = "horns", Name = "HORNS", Cost = 1400, Level = 10 },
            new HatInfo { Id = "saw", Name = "STUCK SAW", Cost = 2200, Level = 15 },
            new HatInfo { Id = "crown", Name = "SCRAP CROWN", Cost = 5000, Level = 25 }
        };

        public static readonly string[] ClassNames = { "DIVER", "RUSHER", "FLOATER" };
        public static readonly string[] ClassText = { "Right trigger: dive where you aim. Best parry.", "Right trigger: 3 seconds of wild arm speed.", "Right trigger: pop up and hang in the air." };
        public static readonly int[] ClassLevel = { 1, 5, 10 };

        public static readonly (int Level, string Text)[] Track =
        {
            (2, "BLAST FUR in the shop, PARTY HAT"), (3, "AIR HOP in the shop, BUCKET"), (4, "MOSSY FUR in the shop"), (5, "RUSHER class, LONG PARRY"),
            (6, "TIGHT SOCKETS in the shop"), (7, "BUTCHER in the shop, PLUNGER"), (8, "FEATHER BONES in the shop"), (10, "FLOATER class, HORNS"), (15, "STUCK SAW hat"), (25, "SCRAP CROWN hat")
        };

        public static string NextUnlock(int level)
        {
            foreach (var t in Track) if (t.Level > level) return "LV " + t.Level + ": " + t.Text;
            return "Everything is unlocked. Show off.";
        }
    }
}
