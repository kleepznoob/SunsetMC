using System.Numerics;

namespace RipDive.Core
{
    /// <summary>The lobby and the shop: two hand-built rooms with a hatch in the floor that drops you into the next stage.</summary>
    public static class Rooms
    {
        public const float WallY = 1.35f;

        /// <summary>Room shell with a square hole in the floor, plugged by a hatch that can be switched off.</summary>
        private static void Shell(MapBuilder b, float x0, float x1, float z0, float z1, float h, float hz, float half, Mat floor, Mat wall)
        {
            float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            b.Slab(cx, 0, (z0 + hz - half) * 0.5f, w, 0.6f, hz - half - z0, floor); b.Slab(cx, 0, (hz + half + z1) * 0.5f, w, 0.6f, z1 - hz - half, floor);
            b.Slab((x0 - half) * 0.5f, 0, hz, -half - x0, 0.6f, half * 2, floor); b.Slab((half + x1) * 0.5f, 0, hz, x1 - half, 0.6f, half * 2, floor);
            b.Box(cx, h * 0.5f, z1 + 0.25f, w + 1, h + 1, 0.5f, wall); b.Box(cx, h * 0.5f, z0 - 0.25f, w + 1, h + 1, 0.5f, wall);
            b.Box(x0 - 0.25f, h * 0.5f, cz, 0.5f, h + 1, d, wall); b.Box(x1 + 0.25f, h * 0.5f, cz, 0.5f, h + 1, d, wall);
            b.Slab(cx, h + 0.5f, cz, w + 1, 0.5f, d + 1, Mat.Dark);
            // Skirting, so the walls do not just stop.
            b.Box(cx, 0.14f, z1 - 0.03f, w, 0.28f, 0.06f, Mat.Dark, ShapeFlags.Decor); b.Box(cx, 0.14f, z0 + 0.03f, w, 0.28f, 0.06f, Mat.Dark, ShapeFlags.Decor);
            b.Box(x0 + 0.03f, 0.14f, cz, 0.06f, 0.28f, d, Mat.Dark, ShapeFlags.Decor); b.Box(x1 - 0.03f, 0.14f, cz, 0.06f, 0.28f, d, Mat.Dark, ShapeFlags.Decor);
            // Striped lip and a shaft to fall down.
            float o = half + 0.12f;
            b.Box(0, 0.03f, hz - o, o * 2 + 0.24f, 0.12f, 0.24f, Mat.Hazard, ShapeFlags.Decor); b.Box(0, 0.03f, hz + o, o * 2 + 0.24f, 0.12f, 0.24f, Mat.Hazard, ShapeFlags.Decor);
            b.Box(-o, 0.03f, hz, 0.24f, 0.12f, o * 2, Mat.Hazard, ShapeFlags.Decor); b.Box(o, 0.03f, hz, 0.24f, 0.12f, o * 2, Mat.Hazard, ShapeFlags.Decor);
            b.Box(0, -5.6f, hz - half - 0.2f, half * 2 + 0.8f, 10, 0.4f, Mat.Concrete); b.Box(0, -5.6f, hz + half + 0.2f, half * 2 + 0.8f, 10, 0.4f, Mat.Concrete);
            b.Box(-half - 0.2f, -5.6f, hz, 0.4f, 10, half * 2, Mat.Concrete); b.Box(half + 0.2f, -5.6f, hz, 0.4f, 10, half * 2, Mat.Concrete);
            for (int i = 0; i < 4; i++) b.Box(0, -1.6f - i * 1.8f, hz + half - 0.04f, half * 2, 0.18f, 0.1f, Mat.Glow, ShapeFlags.Decor);
            int keep = b.Group;
            b.Group = b.Map.Hatch = b.NewGroup();
            b.Slab(-half * 0.5f, -0.02f, hz, half - 0.03f, 0.3f, half * 2 - 0.06f, Mat.Metal); b.Slab(half * 0.5f, -0.02f, hz, half - 0.03f, 0.3f, half * 2 - 0.06f, Mat.Metal);
            b.Group = keep;
            b.Map.HatchAt = b.W(0, 0, hz); b.Map.HatchHalf = half;
        }

        /// <summary>An abandoned bunker somebody turned into a clubhouse.</summary>
        public static MapDef Lobby()
        {
            var map = new MapDef { Name = "THE LOBBY", Theme = Themes.Base, HasWater = false, WaterY = -40f, Chunks = 1 };
            var b = new MapBuilder(map);
            Shell(b, -9, 9, -9, 11, 5.2f, 6.4f, 1.7f, Mat.Tile, Mat.Concrete);
            map.Spawn = new Vector3(0, 0, -1.5f); map.SpawnYaw = 0;

            // Vote wall: a raised dark panel with a lit header, dead ahead when you spawn.
            b.Box(0, 1.75f, 10.93f, 8.6f, 3.3f, 0.14f, Mat.Dark, ShapeFlags.Decor); b.Lamp(-2.8f, 3.75f, 10.6f, 1.8f); b.Lamp(2.8f, 3.75f, 10.6f, 1.8f); b.Lamp(0, 3.75f, 10.6f, 1.8f);
            b.Cyl(-4.9f, 2.6f, 10.7f, 0.2f, 5.2f, Mat.Red); b.Cyl(4.9f, 2.6f, 10.7f, 0.2f, 5.2f, Mat.Pipe); b.Cyl(5.4f, 2.6f, 10.7f, 0.14f, 5.2f, Mat.Pipe);

            // Things to climb and to hang around on.
            b.Shelf(6.6f, 0, 9.6f, 3.6f, 0, 3); b.Crate(-7.7f, 0, 9.6f, 1.5f, 6); b.Crate(-6.3f, 0, 10.0f, 1.2f, -10); b.Crate(-7.5f, 1.5f, 9.7f, 1.1f, 22); b.Crate(-7.8f, 0, 8.0f, 1.0f, 33);
            b.PipeAcross(0, 3.9f, 2.6f, 0.2f, 18, Mat.Pipe); b.PipeAcross(0, 4.3f, 3.2f, 0.13f, 18, Mat.Red); b.PipeAlong(-6.2f, 4.2f, 1, 0.18f, 19.5f, Mat.Blue); b.PipeAlong(6.4f, 4.0f, 1, 0.18f, 19.5f, Mat.Pipe);
            b.Cyl(8.35f, 0.62f, 7.5f, 0.45f, 1.24f, Mat.Red); b.Cyl(-8.35f, 0.62f, -4.75f, 0.45f, 1.24f, Mat.Red);
            b.Slab(0, 0.45f, -4.6f, 2.6f, 0.45f, 0.8f, Mat.Accent); b.Slab(0, 0.95f, -4.95f, 2.6f, 0.6f, 0.25f, Mat.Accent); // The couch.

            // Practice corner: a stuffed ape to tear up, and the machine that eats the bits.
            b.Slab(5.9f, 0.08f, -5.0f, 2.6f, 0.1f, 2.6f, Mat.Hazard, ShapeFlags.Decor);
            b.Spot(SpotKind.Dummy, 5.9f, 0.08f, -5.0f, 1f, 0, new Vector3(-0.5f, 0, 0.8f));
            b.Box(8.1f, 0.65f, -7.9f, 1.5f, 1.3f, 1.5f, Mat.Metal); b.Box(8.1f, 1.45f, -7.9f, 1.7f, 0.3f, 1.7f, Mat.Hazard); b.Box(8.1f, 1.58f, -7.9f, 1.1f, 0.1f, 1.1f, Mat.Ink, ShapeFlags.Decor); b.Cyl(8.1f, 3.4f, -8.3f, 0.3f, 3.6f, Mat.Pipe);
            b.Spot(SpotKind.Recycler, 8.1f, 1.7f, -7.9f, 0.75f);

            // Wardrobe corner with a mirror frame.
            b.Box(-3.2f, 1.45f, -8.9f, 1.7f, 2.5f, 0.2f, Mat.Wood, ShapeFlags.Decor); b.Spot(SpotKind.Prop, -3.2f, 0.4f, -8.7f, 1f, 1);
            for (int i = 0; i < 3; i++) b.Box(-8.5f, 1.0f, -7.9f + i * 0.86f, 0.8f, 2.0f, 0.8f, Mat.Blue);
            for (int i = 0; i < 3; i++) { b.Lamp(-4.4f, 5.0f, -5.5f + i * 6.0f, 2.0f); b.Lamp(4.4f, 5.0f, -5.5f + i * 6.0f, 2.0f); }

            // Where bots like to stand.
            b.Path(0, 0, -1.5f); b.Path(-2.6f, 0, 9.4f); b.Path(0.2f, 0, 9.4f); b.Path(2.8f, 0, 9.4f); b.Path(4.4f, 0, 2.0f); b.Path(6.6f, 0, 1.0f); b.Path(3.6f, 0, -4.0f); b.Path(-1.6f, 0, -6.6f); b.Path(-6.6f, 0, -2.0f); b.Path(-6.6f, 0, 3.2f); b.Path(-3.0f, 0, 2.4f);
            map.Measure();
            return map;
        }

        /// <summary>The shop between stages. Small, loud and full of bad deals.</summary>
        public static MapDef ShopRoom()
        {
            var map = new MapDef { Name = "THE SHOP", Theme = Themes.Base, HasWater = false, WaterY = -40f, Chunks = 1 };
            var b = new MapBuilder(map);
            Shell(b, -7, 7, -6, 7, 4.4f, 2.9f, 1.5f, Mat.Wood, Mat.Red);
            map.Spawn = new Vector3(0, 0, -2.2f); map.SpawnYaw = 0;
            b.Box(0, 1.6f, 6.93f, 8.2f, 3.0f, 0.14f, Mat.Dark, ShapeFlags.Decor);
            b.Box(-6.93f, 1.6f, 0.2f, 0.14f, 3.0f, 8.0f, Mat.Dark, ShapeFlags.Decor); b.Box(6.93f, 1.6f, 0.2f, 0.14f, 3.0f, 6.4f, Mat.Dark, ShapeFlags.Decor);
            // The counter, with junk stacked on both ends.
            b.Box(0, 0.55f, -5.0f, 6.0f, 1.1f, 1.0f, Mat.Wood); b.Box(0, 1.14f, -5.0f, 6.3f, 0.1f, 1.3f, Mat.Accent); b.Crate(-2.4f, 1.19f, -5.0f, 0.6f, 14); b.Cyl(2.3f, 1.5f, -5.0f, 0.22f, 0.6f, Mat.Yellow);
            b.Crate(-6.1f, 0, -5.1f, 1.3f, 8); b.Crate(-6.0f, 1.3f, -5.2f, 0.9f, 30); b.Cyl(6.2f, 0.62f, -5.2f, 0.45f, 1.24f, Mat.Pipe); b.Cyl(5.2f, 0.62f, -5.4f, 0.45f, 1.24f, Mat.Red);
            b.Spot(SpotKind.Recycler, 6.2f, 1.4f, -5.2f, 0.6f);
            b.Lamp(-2.8f, 4.2f, 0, 1.8f); b.Lamp(2.8f, 4.2f, 0, 1.8f); b.Lamp(0, 4.2f, 5.2f, 2.4f); b.PipeAcross(0, 3.6f, -1.6f, 0.16f, 14, Mat.Pipe);
            b.Beacon(3.6f, 0, -2.6f);
            b.Path(0, 0, -2.2f); b.Path(-2.4f, 0, 5.6f); b.Path(0.2f, 0, 5.6f); b.Path(2.6f, 0, 5.6f); b.Path(-4.8f, 0, 0.4f); b.Path(4.8f, 0, 0.4f);
            map.Measure();
            return map;
        }
    }
}
