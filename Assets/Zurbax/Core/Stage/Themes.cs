namespace Zurbax.Core
{
    /// <summary>The look of a map. Block colours live in the matching texture atlas in Resources/Art.</summary>
    public sealed class Theme
    {
        public string Id = "";
        /// <summary>Whose sky and sea to borrow. Empty means its own.</summary>
        public string Outside = "";
        public string Sky => Outside == "" ? Id : Outside;
        public string Name = "";
        public string Tagline = "";
        /// <summary>Colours as 0xRRGGBB.</summary>
        public int SkyTop, SkyLow, Fog, Water, Accent;
        public float FogStart, FogEnd;
        /// <summary>True for maps built from industrial blocks rather than nature.</summary>
        public bool Indoor;
    }

    public static class Themes
    {
        public static readonly Theme[] All =
        {
            new Theme { Id = "skies", Name = "BLUE SKIES", Tagline = "grass, sea, long way down", SkyTop = 0x2FA0F5, SkyLow = 0xBFEBFF, Fog = 0xBFE6FA, Water = 0x1C6FE0, Accent = 0xFFC21A, FogStart = 45, FogEnd = 170 },
            new Theme { Id = "rust", Name = "RUSTWORKS", Tagline = "the base nobody came back to", SkyTop = 0x15161C, SkyLow = 0x4A2A2E, Fog = 0x2C2228, Water = 0x3D1518, Accent = 0xFF3B30, FogStart = 25, FogEnd = 110, Indoor = true },
            new Theme { Id = "burn", Name = "SUNBURN", Tagline = "hot rocks, no shade", SkyTop = 0xF2682A, SkyLow = 0xFFD98A, Fog = 0xFFCB80, Water = 0xC2401C, Accent = 0x24B5A5, FogStart = 45, FogEnd = 160 }
        };

        public static readonly Theme Base = new Theme { Id = "base", Name = "THE LOBBY", Outside = "skies", SkyTop = 0x2FA0F5, SkyLow = 0xBFEBFF, Fog = 0xBFE6FA, Water = 0x1C6FE0, Accent = 0xFFC21A, FogStart = 60, FogEnd = 200, Indoor = true };

        public static Theme Find(string id)
        {
            foreach (Theme t in All) if (t.Id == id) return t;
            return All[0];
        }

    }
}
