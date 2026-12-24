namespace Zurbax.Core
{
    /// <summary>"Found" means it is on no shelf: it comes with all fifteen gold skulls.</summary>
    public class HatInfo { public string Id, Name; public int Cost, Level; public bool Found; }
    /// <summary>Something to wear below the head. "Covers" means it hides the fur, like a sweater does and a scarf does not.</summary>
    public sealed class OutfitInfo : HatInfo { public bool Covers; }

    /// <summary>Fur colours (free, except the four you have to rip for), hats and outfits (bought with scrap) and what each level opens up.</summary>
    public static class Looks
    {
        public static readonly string[] FurNames = { "CLEMENTINE", "SKY", "MOSS", "BUBBLEGUM", "GRAPE", "BANANA", "SMOKE", "CHERRY", "SNOW", "MIDNIGHT", "MINT", "LAVA", "PEACH", "COFFEE", "LIME", "OCEAN", "SWAMP", "HOT PINK", "TEAL", "LAVENDER", "VOID", "GOLD", "DIAMOND", "GHOST", "RAINBOW" };
        public static readonly int[] Furs = { 0xFF8A2B, 0x3FA9F5, 0x5DBB3F, 0xFF7AB8, 0x8E5BE0, 0xFFD23C, 0x8C929C, 0xE23B3B, 0xF2F0E8, 0x39406B, 0x8FF0C4, 0xFF5A1F, 0xFFC29E, 0x6B4430, 0xB8F02C, 0x1566C0, 0x4C5A22, 0xFF2FA0, 0x13A89E, 0xC9A6FF, 0x1A1720, 0xF2B200, 0xA6F4FF, 0xDDE6FF, 0xFF4060 };
        /// <summary>How many of those anybody can pick. The rest only come from ripping, one time in this many.</summary>
        public const int Common = 21;
        public static readonly int[] RareOdds = { 250, 1000, 4000, 10000 };
        /// <summary>The colours RAINBOW goes round.</summary>
        public static readonly int[] Rainbow = { 0xFF4060, 0xFF7A2A, 0xFFC21A, 0xB8F02C, 0x3DDB6A, 0x2FD6C8, 0x3FA9F5, 0x5A6BFF, 0x9A5BFF, 0xE64FE0 };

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
            new HatInfo { Id = "crown", Name = "SCRAP CROWN", Cost = 5000, Level = 25 },
            // Saves remember hats by their place in this list, so new ones go at the end.
            new HatInfo { Id = "santa", Name = "SANTA HAT", Cost = 200, Level = 1 },
            new HatInfo { Id = "cowboy", Name = "BIG HAT", Cost = 1100, Level = 8 },
            new HatInfo { Id = "wizard", Name = "WIZARD HAT", Cost = 3200, Level = 20 },
            new HatInfo { Id = "skull", Name = "GOLD SKULL", Found = true }
        };

        public static readonly OutfitInfo[] Outfits =
        {
            new OutfitInfo { Id = "none", Name = "JUST FUR" },
            new OutfitInfo { Id = "bowtie", Name = "BOW TIE", Cost = 120, Level = 1 },
            new OutfitInfo { Id = "scarf", Name = "SCARF", Cost = 250, Level = 2 },
            new OutfitInfo { Id = "xmas", Name = "XMAS SWEATER", Cost = 500, Level = 3, Covers = true },
            new OutfitInfo { Id = "duck", Name = "DUCK RING", Cost = 900, Level = 6 },
            new OutfitInfo { Id = "beach", Name = "BEACH SHIRT", Cost = 1300, Level = 9, Covers = true },
            new OutfitInfo { Id = "cape", Name = "HERO CAPE", Cost = 1900, Level = 13 },
            new OutfitInfo { Id = "robe", Name = "WIZARD ROBE", Cost = 3000, Level = 18, Covers = true },
            new OutfitInfo { Id = "chain", Name = "NUT CHAIN", Cost = 7000, Level = 30 }
        };

        /// <summary>Hats by price, which is how they hang on the wall.</summary>
        public static readonly int[] HatOrder = { 0, 1, 9, 2, 3, 4, 5, 10, 6, 7, 11, 8, 12 };
        public const int SkullHat = 12;

        public static readonly string[] ClassNames = { "DIVER", "RUSHER", "FLOATER" };
        public static readonly string[] ClassText = { "Right trigger: dive where you aim. Best parry.", "Right trigger: 3 seconds of wild arm speed.", "Right trigger: pop up and hang in the air." };
        public static readonly int[] ClassLevel = { 1, 5, 10 };

        /// <summary>The monsters you can be, in the order of the Foe list: the level each opens at, what its trigger does, and the colour of its arms.</summary>
        public static readonly int[] MonsterLevel = { 1, 3, 12, 5, 8, 16 };
        public static readonly string[] PowerNames = { "SPLIT", "THROW", "DIG", "SPIT", "BOMB", "REACH" };
        public static readonly string[] PowerText =
        {
            "TRIGGER: cubes knock them over.", "TRIGGER: a disc takes an arm off.", "TRIGGER: dig, and come up close.",
            "TRIGGER: goo slows them down.", "TRIGGER: throw a bomb.", "TRIGGER: a long arm drags one over."
        };
        public static readonly int[] MonsterColor = { 0x8E6BFF, 0xDFE4F0, 0x86C93C, 0xFFD9E4, 0x3B3652, 0x5A2030 };
        /// <summary>Cheapest first, which is how they hang on the wall.</summary>
        public static readonly int[] MonsterOrder = { 0, 1, 3, 4, 2, 5 };

        public static readonly (int Level, string Text)[] Track =
        {
            (2, "BLAST FUR in the shop, PARTY HAT, SCARF"), (3, "AIR HOP in the shop, BUCKET, XMAS SWEATER, be DISC"), (4, "MOSSY FUR in the shop"), (5, "RUSHER class, LONG PARRY, be MARSH"),
            (6, "TIGHT SOCKETS in the shop, DUCK RING"), (7, "BUTCHER in the shop, PLUNGER"), (8, "FEATHER BONES in the shop, BIG HAT, be BOMBY"), (9, "BEACH SHIRT"), (10, "FLOATER class, HORNS"),
            (12, "be SHREDDY"), (13, "HERO CAPE"), (15, "STUCK SAW hat"), (16, "be CORRUPT"), (18, "WIZARD ROBE"), (20, "WIZARD HAT"), (25, "SCRAP CROWN hat"), (30, "NUT CHAIN")
        };

        public static string NextUnlock(int level)
        {
            foreach (var t in Track) if (t.Level > level) return "LV " + t.Level + ": " + t.Text;
            return "Everything is unlocked. Trade it in for a star.";
        }
    }
}
