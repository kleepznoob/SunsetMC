using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// The three stages. Every block here was placed by hand. Each stage is a string of sections, and each
    /// section is laid out from its own origin with +Z pointing down the track.
    /// </summary>
    public static partial class Stages
    {
        public static MapDef Build(string theme)
        {
            MapDef map;
            switch (theme)
            {
                case "rust": map = Rustworks(); break;
                case "burn": map = Sunburn(); break;
                default: map = BlueSkies(); break;
            }
            map.Measure();
            return map;
        }

        // ------------------------------------------------------------------------------------------------
        // BLUE SKIES: grass islands over the sea. Climb the Old Tree, dive through the rings, ride the mill.
        // ------------------------------------------------------------------------------------------------
        private static MapDef BlueSkies()
        {
            var map = new MapDef { Name = "BLUE SKIES", Theme = Themes.Find("skies"), WaterY = -13f };
            var b = new MapBuilder(map);

            // 0. The jetty. A wooden gate, a leaning tree and a first line of scrap.
            b.Section(0, 0, 0, 0);
            b.Island(0, 0, 2, 13, 14);
            b.Tree(-4.6f, 0, -2.2f, 1.15f); b.Tree(4.9f, 0, 4.8f, 0.85f);
            b.Boulder(4.6f, 0, -3.0f, 1.3f, 24);
            b.Fence(-6.0f, 0, 3.5f, 6.4f, 90); b.Fence(0, 0, -4.6f, 9.6f, 0);
            b.Box(-2.6f, 2.0f, 7.4f, 0.5f, 4.0f, 0.5f, Mat.Wood); b.Box(2.6f, 2.0f, 7.4f, 0.5f, 4.0f, 0.5f, Mat.Wood);
            b.Box(0, 4.2f, 7.4f, 6.6f, 0.5f, 0.6f, Mat.Accent); b.Box(0, 3.3f, 7.4f, 2.8f, 0.9f, 0.2f, Mat.Sign);
            b.Flower(3.2f, 0, 1.4f);
            map.Spawn = b.W(0, 0.7f, -1.5f); map.SpawnYaw = 0;
            b.Path(0, 0, -1.5f); b.Path(0, 0, 3); b.Path(0, 0, 8.2f);
            b.ScrapLine(0, 0.7f, 1.5f, 0, 0.7f, 6.5f, 4);

            // 1. Stepping islands. Small, then smaller, each a little higher.
            b.Section(0, 0, 9, 0);
            b.Island(0.8f, 0.3f, 5.2f, 5.0f, 4.6f);
            b.Island(-1.8f, 0.9f, 12.4f, 4.4f, 4.4f, Mat.Ground, 12);
            b.Island(1.4f, 1.7f, 19.4f, 4.0f, 4.2f, Mat.Ground, -9);
            b.Tree(2.4f, 0.3f, 6.4f, 0.6f); b.Flower(-3.2f, 0.9f, 13.6f); b.Flower(2.6f, 1.7f, 20.6f);
            b.Boulder(-3.3f, 0.9f, 10.9f, 0.7f, 60);
            b.Path(0.4f, 0.3f, 5.2f); b.Path(-1.6f, 0.9f, 12.4f); b.Path(1.2f, 1.7f, 19.2f);
            b.ScrapArc(0, 0.9f, 0, 0.5f, 1.0f, 3.6f, 1.0f, 3); b.ScrapArc(0.2f, 1.1f, 7.2f, -1.6f, 1.6f, 10.6f, 1.0f, 3);
            b.ScrapArc(-1.0f, 1.7f, 14.2f, 1.0f, 2.4f, 17.6f, 1.1f, 3);

            // 2. The Old Tree. Stumps spiral up a trunk you can also just climb.
            b.Section(0, 2, 34, 0);
            b.Island(0, 0, 9, 17, 17);
            b.Cyl(0, 7.5f, 9.5f, 2.3f, 15, Mat.Trunk);
            b.Cyl(2.0f, 0.5f, 7.8f, 0.8f, 1.0f, Mat.Trunk); b.Cyl(-2.1f, 0.4f, 11.0f, 0.9f, 0.8f, Mat.Trunk);
            b.Cyl(-4.4f, 0.65f, 5.0f, 1.25f, 1.3f, Mat.Wood); b.Cyl(-5.5f, 1.3f, 8.9f, 1.25f, 2.6f, Mat.Wood);
            b.Cyl(-4.2f, 2.0f, 12.9f, 1.25f, 4.0f, Mat.Wood); b.Cyl(-0.2f, 2.7f, 15.0f, 1.25f, 5.4f, Mat.Wood);
            b.Cyl(2.6f, 3.3f, 15.3f, 1.2f, 6.6f, Mat.Wood);
            b.Box(3.2f, 7.6f, 9.6f, 5.4f, 0.35f, 2.6f, Mat.Wood); // The branch deck.
            b.Box(5.4f, 7.6f, 12.4f, 2.4f, 0.35f, 5.0f, Mat.Wood);
            b.Box(5.4f, 7.6f, 17.0f, 2.6f, 0.35f, 5.0f, Mat.Wood, ShapeFlags.None, 0, -3);
            b.Ball(0, 16.5f, 9.5f, 5.2f, Mat.Leaf, ShapeFlags.SeeThrough); b.Ball(-4.4f, 14.6f, 7.0f, 3.2f, Mat.Leaf, ShapeFlags.SeeThrough);
            b.Ball(4.2f, 14.8f, 11.6f, 3.4f, Mat.Leaf, ShapeFlags.SeeThrough); b.Ball(1.6f, 14.4f, 4.6f, 2.8f, Mat.Leaf, ShapeFlags.SeeThrough);
            b.Tree(-6.6f, 0, 2.6f, 0.8f); b.Boulder(6.2f, 0, 4.2f, 1.5f, 15); b.Flower(5.8f, 0, 7.6f); b.Flower(-6.6f, 0, 11.6f); b.Flower(2.8f, 0, 3.0f);
            b.Path(-0.6f, 0, 2.4f); b.Path(-4.4f, 1.3f, 5.0f); b.Path(-5.5f, 2.6f, 8.9f); b.Path(-4.2f, 4.0f, 12.9f); b.Path(-0.2f, 5.4f, 15.0f);
            b.Path(2.6f, 6.6f, 15.3f); b.Path(5.4f, 7.78f, 14.6f); b.Path(5.4f, 7.9f, 18.6f);
            b.ScrapLine(-4.4f, 2.0f, 5.0f, -5.5f, 3.3f, 8.9f, 2); b.ScrapLine(-4.2f, 4.7f, 12.9f, -0.2f, 6.1f, 15.0f, 2);
            b.ScrapLine(3.4f, 8.4f, 9.6f, 5.4f, 8.4f, 12.0f, 3); b.Spot(SpotKind.ScrapBag, 3.4f, 8.4f, 8.8f, 0.5f);

            b.Slab(-0.2f, 8.4f, 13.4f, 2.6f, 0.3f, 2.2f, Mat.Wood); b.Slab(-3.7f, 9.2f, 11.4f, 2.6f, 0.3f, 2.8f, Mat.Wood); b.Skull(-3.9f, 9.2f, 11.0f, 3.6f, 7.78f, 10.2f, -0.2f, 8.4f, 13.4f);

            // 3. The big dive. Three rings curve down off the branch to a meadow far below.
            b.Section(5.4f, 9.9f, 54, 0);
            b.Slab(0, 0, 0.5f, 2.8f, 0.35f, 2.0f, Mat.Wood); b.Box(0, 0.02f, 1.35f, 2.8f, 0.1f, 0.3f, Mat.Hazard, ShapeFlags.Decor); b.Path(0, 0, 0.4f);
            b.Spot(SpotKind.BoostRing, 0, 1.4f, 2.4f, 1.7f, 0, b.Dir(-0.05f, 0.16f, 1));
            b.Spot(SpotKind.BoostRing, -1.2f, 0.6f, 13.0f, 1.9f, 0, b.Dir(-0.12f, -0.12f, 1));
            b.Spot(SpotKind.BoostRing, -3.0f, -3.4f, 23.0f, 2.1f, 0, b.Dir(-0.1f, -0.3f, 1));
            b.ScrapArc(0, 1.2f, 4, -1.2f, 0.6f, 12, 0.6f, 4); b.ScrapArc(-1.4f, 0.4f, 14.5f, -3.0f, -3.0f, 22, 0.9f, 4);
            b.Island(-8.5f, -2.4f, 11, 3.6f, 3.6f); b.Tree(-8.5f, -2.4f, 11, 0.7f); // Safe but slow: a ledge to scramble back from.
            b.Path(-0.6f, 0.6f, 8.0f); b.Path(-1.6f, -0.6f, 16.0f); b.Path(-3.4f, -5.6f, 27.0f);

            // 4. The meadow. First beacon, crates, thorn flowers in the lazy line.
            b.Section(1.2f, 2.6f, 80, 0);
            b.Island(0, 0, 8, 15, 21);
            b.Beacon(0, 0, 5.4f);
            b.Crate(-4.4f, 0, 9.5f, 1.4f, 12); b.Crate(-5.6f, 0, 11.2f, 1.1f, 40); b.Crate(-4.7f, 1.4f, 9.6f, 0.9f, 30);
            b.Crate(5.6f, 0, 12.4f, 1.5f, -14); b.Fence(6.8f, 0, 6.0f, 9.6f, 90); b.Tree(-6.0f, 0, 2.4f, 1.0f); b.Tree(5.6f, 0, 16.0f, 1.1f);
            b.Flower(-1.6f, 0, 11.6f); b.Flower(0.2f, 0, 12.2f); b.Flower(1.9f, 0, 11.4f); b.Flower(-3.2f, 0, 15.6f);
            b.Boulder(-6.0f, 0, 16.4f, 1.2f, 70);
            b.Path(0, 0, 3.0f); b.Path(0, 0, 8.4f); b.Path(3.2f, 0, 12.2f); b.Path(0.4f, 0, 17.2f);
            b.ScrapLine(3.2f, 0.7f, 9.6f, 3.2f, 0.7f, 14.4f, 4);

            // 5. The mill. Sails are gone, but its two lifts still run. Turns right at the top.
            b.Section(1.2f, 2.6f, 99, 0);
            b.Island(0, -0.6f, 12.4f, 11, 12);
            b.Cyl(3.4f, 4.4f, 14.6f, 2.5f, 10, Mat.White); b.Cyl(3.4f, 9.9f, 14.6f, 2.9f, 1.0f, Mat.Accent); b.Cyl(3.4f, 11.2f, 14.6f, 1.7f, 1.8f, Mat.Accent);
            b.Box(3.4f, 8.2f, 11.8f, 0.5f, 7.5f, 0.2f, Mat.Wood, ShapeFlags.Decor, 0, 0, 38); b.Box(3.4f, 8.2f, 11.8f, 0.5f, 7.5f, 0.2f, Mat.Wood, ShapeFlags.Decor, 0, 0, 128);
            b.Box(3.4f, 0.5f, 12.2f, 1.2f, 2.2f, 0.4f, Mat.Dark, ShapeFlags.Decor);
            int liftA = b.Mover(0, 3.4f, 0, 5.0f, 0), liftB = b.Mover(0, 3.2f, 0, 5.0f, 0.5f);
            b.Slab(0, 0.7f, 3.4f, 3.2f, 0.4f, 3.2f, Mat.Wood);
            b.Slab(-2.6f, 0.2f, 12.6f, 3.2f, 0.4f, 3.2f, Mat.Wood, ShapeFlags.None, 0, liftA);
            b.Slab(-2.6f, 3.4f, 17.6f, 3.2f, 0.4f, 3.2f, Mat.Wood, ShapeFlags.None, 0, liftB);
            b.Island(-1.0f, 6.2f, 23.6f, 8, 7); b.Tree(-4.0f, 6.2f, 25.6f, 0.8f); b.Flower(1.8f, 6.2f, 25.6f);
            b.Path(0, 0.7f, 3.4f); b.Path(-1.6f, -0.6f, 9.4f); b.Path(-2.6f, 3.4f, 12.6f); b.Path(-2.6f, 6.4f, 17.6f); b.Path(-0.8f, 6.2f, 23.4f);
            b.ScrapLine(-2.6f, 1.4f, 12.6f, -2.6f, 4.8f, 12.6f, 3); b.Spot(SpotKind.ScrapBag, 3.4f, 13.0f, 14.6f, 0.5f);

            // 6. Fallen logs, heading right. Narrow, round, and somebody left bombs on them.
            b.Section(3.2f, 8.8f, 122.6f, 90);
            b.PipeAlong(0, -0.55f, 7.4f, 0.55f, 11.0f, Mat.Trunk); b.PipeAlong(1.9f, -0.85f, 8.2f, 0.5f, 9.5f, Mat.Trunk);
            b.Island(0.4f, 0.0f, 15.6f, 4.8f, 4.0f);
            b.PipeAlong(-0.9f, -0.2f, 22.8f, 0.55f, 9.0f, Mat.Trunk);
            b.Spot(SpotKind.Bomb, 1.9f, 0.05f, 9.6f, 0.42f); b.Spot(SpotKind.Bomb, -0.9f, 0.75f, 24.6f, 0.42f);
            b.Island(0, 0.2f, 31.4f, 9, 7); b.Boulder(3.2f, 0.2f, 33.4f, 1.2f, 20); b.Tree(-3.4f, 0.2f, 33.2f, 0.9f);
            b.Path(0, 0, 4.0f); b.Path(0, 0, 9.0f); b.Path(0.4f, 0, 15.6f); b.Path(-0.9f, 0.35f, 20.4f); b.Path(-0.4f, 0.2f, 29.6f); b.Path(0, 0.2f, 33.6f);
            b.ScrapLine(0, 0.8f, 4.0f, 0, 0.8f, 11.0f, 4); b.ScrapArc(-0.9f, 1.0f, 21.5f, -0.6f, 1.2f, 28.0f, 1.0f, 4);

            // 7. The split cliff. Wall-jump up the gap, or take the shelves if you must.
            b.Section(37.6f, 9.0f, 122.6f, 90);
            b.Box(-3.2f, 1.6f, 9.0f, 3.0f, 9.0f, 12.0f, Mat.Rock); b.Box(3.4f, 1.6f, 9.0f, 3.0f, 9.0f, 12.0f, Mat.Rock);
            b.Slab(0, 0.6f, 4.4f, 3.6f, 0.4f, 3.0f, Mat.Rock); b.Slab(-0.8f, 2.2f, 8.4f, 2.0f, 0.4f, 1.8f, Mat.Rock);
            b.Slab(0.9f, 3.8f, 11.8f, 2.0f, 0.4f, 1.8f, Mat.Rock); b.Slab(0, 5.2f, 15.0f, 3.6f, 0.4f, 2.0f, Mat.Rock);
            b.Tree(-3.2f, 6.1f, 7.0f, 0.7f); b.Tree(3.4f, 6.1f, 11.4f, 0.8f); b.Flower(-3.0f, 6.1f, 11.6f);
            b.Path(0, 0.6f, 4.4f); b.Path(-0.8f, 2.2f, 8.4f); b.Path(0.9f, 3.8f, 11.8f); b.Path(0, 5.2f, 15.0f);
            b.ScrapLine(0, 2.6f, 4.0f, 0, 6.0f, 9.0f, 4); b.Spot(SpotKind.ScrapBag, 3.4f, 6.8f, 6.0f, 0.5f);

            // 8. Bouncy mushrooms, then a beacon. Half way.
            b.Section(54.2f, 13.6f, 122.6f, 90);
            b.Column(0, -0.6f, 4.6f, 1.5f, 5, Mat.White); b.Slab(0, -0.35f, 4.6f, 3.2f, 0.4f, 3.2f, Mat.Bounce);
            b.Column(-2.4f, 0.4f, 11.6f, 1.4f, 6, Mat.White); b.Slab(-2.4f, 0.65f, 11.6f, 3.0f, 0.4f, 3.0f, Mat.Bounce);
            b.Column(1.6f, 1.2f, 18.6f, 1.4f, 7, Mat.White); b.Slab(1.6f, 1.45f, 18.6f, 3.0f, 0.4f, 3.0f, Mat.Bounce);
            b.Island(0, 3.0f, 27.6f, 11, 10); b.Beacon(-1.0f, 3.0f, 26.6f); b.Tree(3.8f, 3.0f, 29.6f, 1.0f); b.Flower(3.4f, 3.0f, 25.4f);
            b.Path(0, -0.35f, 4.6f); b.Path(-2.4f, 0.65f, 11.6f); b.Path(1.6f, 1.45f, 18.6f); b.Path(-1.0f, 3.0f, 26.4f);
            b.ScrapArc(0, 1.0f, 5.4f, -2.2f, 1.6f, 10.8f, 2.6f, 4); b.ScrapArc(-2.2f, 2.0f, 12.4f, 1.4f, 2.4f, 17.8f, 2.6f, 4);

            FarSkies(b);

            // 15. The long green. Flat out, downhill, all the way to the shop.
            for (int i = 0; i < 6; i++)
            {
                float z = 4.5f + i * 6.2f;
                b.Island((i % 2) * 1.6f - 0.8f, -i * 1.15f, z, 7.0f - (i % 3) * 0.6f, 5.4f, Mat.Ground, (i % 2) * 7 - 3);
                b.ScrapLine((i % 2) * 1.6f - 0.8f, 0.7f - i * 1.15f, z - 1.4f, (i % 2) * 1.6f - 0.8f, 0.7f - i * 1.15f, z + 1.4f, 2);
                b.Path((i % 2) * 1.2f - 0.6f, -i * 1.15f, z);
            }
            b.Flower(1.9f, -1.15f, 11.6f); b.Flower(-2.4f, -3.45f, 24.0f); b.Tree(3.2f, -2.3f, 18.0f, 0.7f); b.Spot(SpotKind.VoltTile, -0.8f, -2.3f, 16.4f, 1.3f);
            b.Island(0, -6.6f, 45.4f, 13, 12); b.Tree(-4.8f, -6.6f, 42.6f, 1.0f); b.Tree(4.9f, -6.6f, 42.2f, 0.9f); b.Boulder(-5.0f, -6.6f, 47.6f, 1.3f, 33);
            b.ShopDoor(0, -6.6f, 47.6f);
            b.Path(0, -6.6f, 41.6f); b.Path(0, -6.6f, 47.6f);

            // Far-off islands. Scenery only.
            b.Group = 0; b.Origin = Vector3.Zero; b.Yaw = 0;
            Far(b, -34, 4, 30, 14, true); Far(b, 38, -3, 58, 18, true); Far(b, -42, 12, 96, 20, true); Far(b, 60, 2, 86, 16, true); Far(b, 22, 24, 168, 22, true);
            Far(b, 96, 6, 168, 18, true); Far(b, 128, 22, 82, 15, true); Far(b, -20, -6, 150, 17, true); Far(b, 158, 4, 156, 20, true);
            Far(b, 232, 12, 140, 22, true); Far(b, 168, 8, 78, 18, true); Far(b, 240, 24, 76, 20, true); Far(b, 160, 20, 32, 22, true); Far(b, 246, 6, 18, 18, true); Far(b, 168, 12, -30, 20, true); Far(b, 238, 26, -48, 22, true);
            Cloud(b, -26, 24, 20, 1.3f); Cloud(b, 30, 30, 44, 1.7f); Cloud(b, -34, 28, 78, 1.5f); Cloud(b, 44, 34, 112, 2.0f); Cloud(b, 4, 38, 160, 2.2f);
            Cloud(b, 88, 32, 84, 1.6f); Cloud(b, 120, 36, 158, 1.9f); Cloud(b, 22, -5, 24, 1.2f); Cloud(b, -18, -7, 64, 1.4f); Cloud(b, 70, -4, 104, 1.5f); Cloud(b, 112, 2, 142, 1.4f);
            Cloud(b, 176, 44, 146, 2.1f); Cloud(b, 228, 40, 104, 1.8f); Cloud(b, 180, 46, 50, 2.0f); Cloud(b, 226, 48, 30, 1.7f); Cloud(b, 184, 44, -12, 1.9f); Cloud(b, 222, 4, 60, 1.6f); Cloud(b, 184, 8, 88, 1.5f); Cloud(b, 224, 10, -8, 1.6f);
            return map;
        }

        private static void Far(MapBuilder b, float x, float y, float z, float s, bool tree)
        {
            b.Slab(x, y, z, s, 1.4f, s * 0.8f, Mat.Ground, ShapeFlags.Decor, x * 3);
            b.Slab(x, y - 1.4f, z, s * 0.8f, 3.0f, s * 0.64f, Mat.Dirt, ShapeFlags.Decor, x * 3 + 6);
            b.Slab(x + 0.6f, y - 4.4f, z, s * 0.46f, 4.2f, s * 0.36f, Mat.Rock, ShapeFlags.Decor, x * 3 - 9);
            if (!tree) return;
            b.Cyl(x + 1, y + s * 0.16f, z, s * 0.03f, s * 0.32f, Mat.Trunk, ShapeFlags.Decor);
            b.Ball(x + 1, y + s * 0.38f, z, s * 0.15f, Mat.Leaf, ShapeFlags.Decor);
            b.Ball(x - s * 0.24f, y + s * 0.2f, z + 1, s * 0.1f, Mat.Leaf, ShapeFlags.Decor);
        }

        private static void Cloud(MapBuilder b, float x, float y, float z, float s)
        {
            const ShapeFlags f = ShapeFlags.Decor;
            b.Ball(x, y, z, 2.4f * s, Mat.White, f); b.Ball(x + 2.6f * s, y - 0.3f * s, z + 0.4f, 1.8f * s, Mat.White, f);
            b.Ball(x - 2.7f * s, y - 0.4f * s, z - 0.3f, 1.7f * s, Mat.White, f); b.Ball(x + 4.6f * s, y - 0.7f * s, z, 1.1f * s, Mat.White, f);
        }

        // ------------------------------------------------------------------------------------------------
        // RUSTWORKS: an abandoned underground works. Storage hall, burst pipes, the Shaft, a flooded floor.
        // ------------------------------------------------------------------------------------------------

        /// <summary>A stretch of corridor: floor, walls and ceiling, with an optional hole where the floor should be.</summary>
        private static void Hall(MapBuilder b, float z, float len, float w, float h, float y = 0, bool floor = true, bool roof = true, Mat wall = Mat.Concrete)
        {
            if (floor) b.Slab(0, y, z + len * 0.5f, w, 0.6f, len, Mat.Tile);
            b.Box(-w * 0.5f - 0.25f, y + h * 0.5f - (floor ? 0 : 3), z + len * 0.5f, 0.5f, h + (floor ? 1.2f : 7.2f), len, wall);
            b.Box(w * 0.5f + 0.25f, y + h * 0.5f - (floor ? 0 : 3), z + len * 0.5f, 0.5f, h + (floor ? 1.2f : 7.2f), len, wall);
            if (roof) b.Slab(0, y + h + 0.5f, z + len * 0.5f, w + 1, 0.5f, len, Mat.Dark);
        }

        /// <summary>A wall across the hall with a doorway in it.</summary>
        private static void Doorway(MapBuilder b, float z, float w, float h, float dw, float dh, float y = 0, Mat trim = Mat.Hazard)
        {
            float side = (w - dw) * 0.5f;
            b.Box(-dw * 0.5f - side * 0.5f, y + h * 0.5f, z, side, h, 0.5f, Mat.Concrete); b.Box(dw * 0.5f + side * 0.5f, y + h * 0.5f, z, side, h, 0.5f, Mat.Concrete);
            b.Box(0, y + dh + (h - dh) * 0.5f, z, dw, h - dh, 0.5f, Mat.Concrete);
            b.Box(0, y + dh + 0.16f, z, dw + 0.6f, 0.32f, 0.62f, trim);
            b.Box(-dw * 0.5f - 0.15f, y + dh * 0.5f, z, 0.3f, dh, 0.62f, trim); b.Box(dw * 0.5f + 0.15f, y + dh * 0.5f, z, 0.3f, dh, 0.62f, trim);
        }

        private static MapDef Rustworks()
        {
            var map = new MapDef { Name = "RUSTWORKS", Theme = Themes.Find("rust"), WaterY = -21f };
            var b = new MapBuilder(map);

            // 0. Loading dock. Roller door behind you, forklift, a hazard-striped way out.
            b.Section(0, 0, 0, 0);
            Hall(b, -5, 17, 13, 5.2f);
            b.Box(0, 2.6f, -5.2f, 14, 5.8f, 0.5f, Mat.Concrete); b.Box(0, 1.9f, -4.9f, 5.6f, 3.8f, 0.2f, Mat.Metal);
            for (int i = 0; i < 5; i++) b.Box(0, 0.5f + i * 0.72f, -4.76f, 5.6f, 0.1f, 0.12f, Mat.Dark, ShapeFlags.Decor);
            Doorway(b, 12, 13, 5.2f, 4.4f, 3.3f);
            b.Crate(-5.2f, 0, -2.8f, 1.5f, 8); b.Crate(-3.8f, 0, -3.2f, 1.2f, -12); b.Crate(-5.0f, 1.5f, -2.8f, 1.1f, 25); b.Crate(-5.2f, 0, 8.8f, 1.3f, 4);
            b.Box(4.3f, 0.75f, 3.0f, 1.5f, 1.1f, 2.4f, Mat.Yellow); b.Box(4.3f, 1.7f, 3.5f, 1.4f, 1.4f, 0.12f, Mat.Dark); b.Box(3.9f, 1.4f, 1.6f, 0.14f, 2.8f, 0.16f, Mat.Dark);
            b.Box(4.7f, 1.4f, 1.6f, 0.14f, 2.8f, 0.16f, Mat.Dark); b.Box(3.9f, 0.16f, 0.8f, 0.2f, 0.1f, 1.5f, Mat.Metal); b.Box(4.7f, 0.16f, 0.8f, 0.2f, 0.1f, 1.5f, Mat.Metal);
            b.Lamp(-3.0f, 5.0f, 0); b.Lamp(3.0f, 5.0f, 0); b.Lamp(0, 5.0f, 7);
            b.PipeAlong(-5.9f, 4.4f, 3.5f, 0.24f, 16.5f, Mat.Red);
            map.Spawn = b.W(0, 0.7f, -2.0f);
            b.Path(0, 0, -2.0f); b.Path(0, 0, 4); b.Path(0, 0, 11.6f);
            b.ScrapLine(0, 0.7f, 2, 0, 0.7f, 9, 4);

            // 1. Storage hall. Shelves in rows: weave between them, or run the tops where the good scrap is.
            b.Section(0, 0, 12.3f, 0);
            Hall(b, 0, 30, 16, 7.0f);
            b.Shelf(-4.4f, 0, 5.2f, 7.0f, 0, 3); b.Shelf(4.6f, 0, 9.4f, 6.4f, 0, 3); b.Shelf(-3.6f, 0, 14.0f, 7.0f, 0, 3); b.Shelf(4.9f, 0, 18.6f, 6.0f, 0, 3); b.Shelf(-4.4f, 0, 23.0f, 6.0f, 0, 3);
            b.Crate(1.4f, 0, 5.0f, 1.2f, 20); b.Crate(2.2f, 0, 14.2f, 1.4f, -8); b.Crate(3.4f, 0, 14.0f, 1.0f, 33); b.Crate(-0.4f, 0, 23.4f, 1.2f, 10); b.Crate(-1.4f, 0, 24.4f, 0.9f, 50);
            b.Cyl(6.8f, 0.6f, 3.0f, 0.42f, 1.2f, Mat.Blue); b.Cyl(7.0f, 0.6f, 4.1f, 0.42f, 1.2f, Mat.Red); b.Cyl(-7.0f, 0.6f, 18.4f, 0.42f, 1.2f, Mat.Red);
            for (int i = 0; i < 3; i++) { b.Lamp(-3.6f, 6.8f, 5 + i * 10); b.Lamp(3.6f, 6.8f, 5 + i * 10); }
            Doorway(b, 30, 16, 7.0f, 4.4f, 3.3f);
            b.Path(0, 0, 1.8f); b.Path(0.6f, 0, 7.4f); b.Path(0.6f, 0, 11.4f); b.Path(0.6f, 0, 16.4f); b.Path(0.8f, 0, 20.8f); b.Path(0.8f, 0, 25.6f); b.Path(0, 0, 29.4f);
            b.ScrapLine(-6.4f, 4.3f, 5.2f, -2.4f, 4.3f, 5.2f, 3); b.ScrapLine(-5.8f, 4.3f, 14.0f, -1.4f, 4.3f, 14.0f, 3); b.ScrapLine(2.8f, 4.3f, 18.6f, 7.0f, 4.3f, 18.6f, 3);
            b.Spot(SpotKind.ScrapBag, 4.6f, 4.35f, 9.4f, 0.5f); b.ScrapLine(0.6f, 0.7f, 9.0f, 0.8f, 0.7f, 21.0f, 4);
            b.Crate(-0.5f, 1.2f, 23.3f, 0.95f, 24); b.Skull(-6.0f, 3.75f, 23.0f, 0.8f, 0, 20.4f, -0.4f, 2.15f, 23.4f, -3.0f, 3.75f, 23.0f);

            // 2. Burst pipes. The floor fell in years ago; the pipes did not.
            b.Section(0, 0, 42.8f, 0);
            Hall(b, 0, 30, 11, 6.0f, 0, false);
            b.Slab(0, 0, 0.9f, 11, 0.6f, 1.8f, Mat.Tile);
            b.PipeAlong(-1.6f, -0.6f, 7.4f, 0.6f, 9.0f); b.PipeAlong(1.9f, -0.2f, 9.4f, 0.6f, 9.0f);
            b.PipeAcross(0, 0.0f, 15.4f, 0.65f, 11); b.PipeAcross(0, 0.4f, 18.6f, 0.65f, 11); b.PipeAcross(0, 0.0f, 21.8f, 0.65f, 11);
            b.Slab(-3.2f, 0.3f, 12.8f, 2.4f, 0.3f, 2.0f, Mat.Metal);
            b.PipeAlong(-3.6f, 4.6f, 14, 0.3f, 27, Mat.Red); b.PipeAlong(3.9f, 4.9f, 14, 0.22f, 27, Mat.Blue);
            b.Slab(0, 0, 27.6f, 11, 0.6f, 4.8f, Mat.Tile); b.Spot(SpotKind.Bomb, 3.0f, 0.5f, 26.4f, 0.42f);
            b.Lamp(0, 5.8f, 6, 1.6f, 90); b.Lamp(0, 5.8f, 20, 1.6f, 90);
            Doorway(b, 30, 11, 6.0f, 4.4f, 3.3f);
            b.Path(-0.8f, 0, 1.0f); b.Path(-1.6f, 0, 5.6f); b.Path(-1.6f, 0, 10.6f); b.Path(0, 0.65f, 15.4f); b.Path(0, 1.05f, 18.6f); b.Path(0, 0.65f, 21.8f); b.Path(0, 0, 26.6f);
            b.ScrapLine(1.9f, 1.1f, 6.4f, 1.9f, 1.1f, 12.4f, 4); b.ScrapLine(0, 1.8f, 15.4f, 0, 1.8f, 21.8f, 3); b.Spot(SpotKind.ScrapBag, -3.2f, 0.95f, 12.8f, 0.5f);

            // 3. The Shaft. The floor just stops. Dive.
            b.Section(0, 0, 73.3f, 0);
            b.Slab(0, 0, 1.6f, 9, 0.6f, 3.2f, Mat.Tile); b.Box(0, 0.05f, 3.0f, 9, 0.12f, 0.4f, Mat.Hazard, ShapeFlags.Decor);
            b.Box(-4.75f, -5.0f, 6.5f, 0.5f, 22, 13.0f, Mat.Concrete); b.Box(4.75f, -5.0f, 6.5f, 0.5f, 22, 13.0f, Mat.Concrete);
            b.Box(0, -2.2f, 13.2f, 10, 16.4f, 0.5f, Mat.Concrete); b.Box(0, -8.6f, 3.0f, 9, 16.0f, 0.5f, Mat.Concrete); b.Slab(0, 6.2f, 6.5f, 10, 0.5f, 13.4f, Mat.Dark);
            b.Slab(-3.0f, -5.0f, 6.2f, 3.0f, 0.25f, 2.4f, Mat.Metal); b.Slab(3.0f, -9.5f, 10.8f, 3.0f, 0.25f, 2.4f, Mat.Metal);
            b.PipeAcross(0, -3.4f, 11.6f, 0.3f, 9, Mat.Red); b.Cyl(4.1f, -5, 4.2f, 0.28f, 20, Mat.Pipe);
            b.Slab(0, -15.0f, 8.0f, 9, 0.6f, 10.0f, Mat.Tile); b.Slab(0, -14.8f, 8.4f, 5.0f, 0.3f, 5.0f, Mat.Accent);
            b.Lamp(0, -4.0f, 12.8f); b.Lamp(0, -10.0f, 12.8f);
            b.Path(0, 0, 2.2f); b.Path(0, -6.0f, 8.0f); b.Path(0, -14.8f, 8.4f);
            for (int i = 0; i < 6; i++) b.Spot(SpotKind.Scrap, i % 2 == 0 ? 0.6f : -0.6f, -1.8f - i * 2.1f, 7.6f + (i % 3) * 0.4f, 0.3f);
            b.Spot(SpotKind.ScrapBag, -3.0f, -4.3f, 6.2f, 0.5f);

            // 4. Flooded floor. Low ceiling, water at your knuckles, crates for stepping stones.
            b.Section(0, -15.0f, 86.6f, 0);
            Hall(b, 0, 28, 12, 3.4f, 0, false, true, Mat.Tile);
            b.Slab(0, 0, 0.8f, 12, 0.6f, 2.0f, Mat.Tile);
            b.Box(-0.8f, -0.9f, 4.4f, 1.9f, 1.9f, 1.9f, Mat.Crate, ShapeFlags.None, 8); b.Box(1.6f, -1.2f, 7.6f, 1.9f, 1.9f, 1.9f, Mat.Crate, ShapeFlags.None, -14);
            int drift = b.Mover(4.4f, 0, 0, 6.0f, 0.1f);
            b.Slab(-2.4f, -0.5f, 11.2f, 2.8f, 0.4f, 2.2f, Mat.Wood, ShapeFlags.None, 0, drift);
            b.Slab(0, -0.2f, 15.2f, 3.4f, 0.4f, 2.4f, Mat.Metal);
            b.Crumble(-1.5f, -0.2f, 18.6f, 2.2f, 2.0f); b.Crumble(0.6f, 0, 21.0f, 2.2f, 2.0f); b.Crumble(-0.7f, 0, 23.4f, 2.2f, 2.0f);
            b.Slab(0, 0, 26.6f, 12, 0.6f, 2.8f, Mat.Tile); b.PipeAlong(4.6f, 2.7f, 14, 0.3f, 26, Mat.Pipe); b.PipeAlong(-4.8f, 2.8f, 14, 0.22f, 26, Mat.Red);
            b.Lamp(0, 3.2f, 5); b.Lamp(0, 3.2f, 15); b.Lamp(0, 3.2f, 25); Doorway(b, 28, 12, 3.9f, 4.4f, 2.9f);
            b.Path(0, 0, 1.0f); b.Path(-0.8f, 0.05f, 4.4f); b.Path(1.6f, -0.25f, 7.6f); b.Path(-0.2f, -0.5f, 11.2f); b.Path(0, -0.2f, 15.2f); b.Path(-1.5f, -0.2f, 18.6f); b.Path(0.6f, 0, 21.0f); b.Path(-0.7f, 0, 23.4f); b.Path(0, 0, 26.6f);
            b.ScrapLine(-0.8f, 0.8f, 4.4f, 1.6f, 0.6f, 7.6f, 3); b.ScrapLine(-1.5f, 0.6f, 18.6f, -0.7f, 0.7f, 23.4f, 3);

            // 5. Break room. Lockers, benches, a beacon humming in the middle. The way on is to the left.
            b.Section(0, -15.0f, 115.1f, 0);
            b.Slab(0, 0, 6, 13, 0.6f, 12, Mat.Tile); b.Slab(0, 5.1f, 6, 14, 0.5f, 12, Mat.Dark); b.Box(6.75f, 2.3f, 6, 0.5f, 5.8f, 12, Mat.Concrete);
            // Left wall, with the side door that leads to the press line.
            b.Box(-6.75f, 2.3f, 3.1f, 0.5f, 5.8f, 6.2f, Mat.Concrete); b.Box(-6.75f, 2.3f, 11.3f, 0.5f, 5.8f, 1.6f, Mat.Concrete); b.Box(-6.75f, 4.3f, 8.35f, 0.5f, 1.6f, 4.3f, Mat.Concrete);
            b.Box(-6.75f, 1.7f, 6.1f, 0.62f, 3.4f, 0.3f, Mat.Hazard); b.Box(-6.75f, 1.7f, 10.6f, 0.62f, 3.4f, 0.3f, Mat.Hazard); b.Box(-6.75f, 3.55f, 8.35f, 0.62f, 0.32f, 4.8f, Mat.Hazard);
            b.Beacon(0, 0, 5.4f);
            b.Box(0, 2.3f, 12.2f, 14, 5.4f, 0.5f, Mat.Concrete);
            for (int i = 0; i < 5; i++) b.Box(6.0f, 1.0f, 2.2f + i * 0.86f, 0.8f, 2.0f, 0.8f, Mat.Blue);
            b.Box(4.0f, 0.75f, 10.4f, 2.6f, 0.1f, 1.0f, Mat.Metal); b.Box(3.0f, 0.36f, 10.4f, 0.1f, 0.7f, 0.9f, Mat.Dark); b.Box(5.0f, 0.36f, 10.4f, 0.1f, 0.7f, 0.9f, Mat.Dark);
            b.Crate(-5.4f, 0, 2.0f, 1.2f, 12); b.Lamp(-3, 4.4f, 4); b.Lamp(3, 4.4f, 4); b.Lamp(0, 4.4f, 9); b.Spot(SpotKind.VoltTile, -2.6f, 0, 8.6f, 1.3f);
            b.Path(0, 0, 1.6f); b.Path(1.6f, 0, 5.6f); b.Path(0, 0, 8.3f); b.Path(-5.0f, 0, 8.3f);

            // 6. The press line. Slabs slide in and out of the walls over a drop. Ride them left to right.
            b.Section(-6.8f, -15.0f, 123.4f, -90);
            // The side door out of the break room is the gap this section starts from.
            Hall(b, 0.0f, 30, 7.4f, 6.4f, 0, false);
            b.Slab(0, 0, 0.9f, 7.4f, 0.6f, 2.6f, Mat.Tile);
            int s1 = b.Mover(3.4f, 0, 0, 4.4f, 0), s2 = b.Mover(-3.4f, 0, 0, 4.4f, 0.25f), s3 = b.Mover(3.4f, 0, 0, 4.4f, 0.5f);
            b.Slab(-1.7f, 0.2f, 5.6f, 3.2f, 0.7f, 2.6f, Mat.Hazard, ShapeFlags.None, 0, s1); b.Slab(1.7f, 0.6f, 10.0f, 3.2f, 0.7f, 2.6f, Mat.Hazard, ShapeFlags.None, 0, s2);
            b.Slab(-1.7f, 1.0f, 14.4f, 3.2f, 0.7f, 2.6f, Mat.Hazard, ShapeFlags.None, 0, s3); b.Slab(0, 1.0f, 19.0f, 4.6f, 0.4f, 2.8f, Mat.Metal);
            b.Slab(0, 0.6f, 26.6f, 7.4f, 0.6f, 7.0f, Mat.Tile); b.Crate(-2.6f, 0.6f, 25.6f, 1.2f, 10); b.Spot(SpotKind.Bomb, 1.6f, 1.1f, 24.6f, 0.42f);
            b.Lamp(0, 6.2f, 8, 1.6f, 90); b.Lamp(0, 6.2f, 20, 1.6f, 90);
            b.Path(0, 0, 0.9f); b.Path(0, 0.2f, 5.6f); b.Path(0, 0.6f, 10.0f); b.Path(0, 1.0f, 14.4f); b.Path(0, 1.0f, 19.0f); b.Path(0, 0.6f, 25.4f);
            b.ScrapArc(0, 0.9f, 1.6f, 0, 1.0f, 5.0f, 0.9f, 2); b.ScrapArc(0, 1.0f, 6.2f, 0, 1.4f, 9.4f, 0.9f, 2); b.ScrapArc(0, 1.4f, 10.6f, 0, 1.8f, 13.8f, 0.9f, 2);

            // 7. The lift is dead. Climb the lift shaft: wall to wall, ledge to ledge.
            b.Section(-36.8f, -14.4f, 123.4f, -90);
            b.Slab(0, 0, 3.4f, 7.4f, 0.6f, 6.8f, Mat.Tile);
            b.Box(-3.95f, 5.6f, 3.4f, 0.5f, 12.4f, 7.0f, Mat.Concrete); b.Box(3.95f, 5.6f, 3.4f, 0.5f, 12.4f, 7.0f, Mat.Concrete); b.Box(0, 4.4f, 6.95f, 7.4f, 9.0f, 0.5f, Mat.Metal);
            b.Box(0, 9.2f, 0.0f, 7.4f, 5.6f, 0.5f, Mat.Concrete);
            b.Slab(-2.5f, 1.9f, 5.4f, 2.4f, 0.3f, 2.2f, Mat.Metal); b.Slab(2.5f, 3.9f, 5.2f, 2.4f, 0.3f, 2.2f, Mat.Metal); b.Slab(-2.5f, 5.9f, 5.2f, 2.4f, 0.3f, 2.2f, Mat.Metal); b.Slab(2.3f, 7.8f, 5.2f, 2.8f, 0.3f, 2.4f, Mat.Metal);
            b.PipeAcross(0, 6.9f, 2.0f, 0.16f, 7.4f, Mat.Red); b.Cyl(-0.2f, 6.0f, 6.4f, 0.09f, 12, Mat.Dark); b.Lamp(0, 11.5f, 3.4f);
            b.Path(0, 0, 2.6f); b.Path(-2.5f, 1.9f, 5.0f); b.Path(2.5f, 3.9f, 5.0f); b.Path(-2.5f, 5.9f, 5.0f); b.Path(2.3f, 7.8f, 5.0f);
            b.ScrapLine(0, 2.4f, 4.6f, 0, 8.4f, 4.6f, 4);

            // 8. High catwalk over the pit. The plates give way behind you.
            b.Section(-44.0f, -5.4f, 123.4f, -90);
            b.Slab(0, 0, 1.6f, 4.4f, 0.3f, 3.4f, Mat.Metal);
            for (int i = 0; i < 7; i++) { float x = (i % 3 - 1) * 0.7f; b.Crumble(x, i * 0.12f, 4.6f + i * 2.5f, 2.6f, 2.1f, Mat.Crumble); b.Path(x, i * 0.12f, 4.6f + i * 2.5f); }
            b.Box(-1.9f, 0.9f, 12.4f, 0.1f, 0.1f, 19.0f, Mat.Red, ShapeFlags.Decor); b.Box(1.9f, 0.9f, 12.4f, 0.1f, 0.1f, 19.0f, Mat.Red, ShapeFlags.Decor);
            for (int i = 0; i < 5; i++) { b.Cyl(-1.9f, 5.0f, 4.0f + i * 4.4f, 0.05f, 9.4f, Mat.Dark, ShapeFlags.Decor); b.Cyl(1.9f, 5.0f, 4.0f + i * 4.4f, 0.05f, 9.4f, Mat.Dark, ShapeFlags.Decor); }
            b.Cyl(-7.5f, -4, 12, 2.6f, 14, Mat.Pipe); b.Cyl(7.5f, -3, 17, 3.2f, 14, Mat.Red);
            b.ScrapLine(-0.7f, 0.9f, 4.6f, 0, 1.5f, 19.6f, 6);

            FarRust(b);

            // 15. Emergency exit. Red light, long straight, last beacon, shop.
            Hall(b, 0, 34, 9, 5.0f); b.Beacon(0, 0, 4.4f); Doorway(b, 0.0f, 9, 5.0f, 5.0f, 3.6f);
            for (int i = 0; i < 6; i++) { b.Box(i % 2 == 0 ? -2.7f : 2.7f, 0.6f, 9.0f + i * 3.2f, 3.6f, 1.2f, 0.7f, Mat.Hazard); b.Path(i % 2 == 0 ? 1.8f : -1.8f, 0, 9.0f + i * 3.2f); }
            b.Spot(SpotKind.Bomb, 0.4f, 0.5f, 13.8f, 0.42f); b.Spot(SpotKind.Bomb, -0.4f, 0.5f, 20.2f, 0.42f); b.Spot(SpotKind.VoltTile, 0, 0, 27.0f, 1.3f);
            for (int i = 0; i < 4; i++) b.Lamp(0, 4.8f, 4 + i * 8.6f); b.PipeAlong(-3.9f, 4.2f, 17, 0.26f, 32, Mat.Red);
            b.ShopDoor(0, 0, 31.6f); b.ScrapLine(0, 0.7f, 26.0f, 0, 0.7f, 30.0f, 3);
            b.Path(0, 0, 28.0f); b.Path(0, 0, 31.6f);

            // Distant machinery through the gaps.
            b.Group = 0; b.Origin = Vector3.Zero; b.Yaw = 0;
            b.Cyl(-22, -8, 60, 6, 30, Mat.Pipe, ShapeFlags.Decor); b.Cyl(24, -6, 90, 7, 34, Mat.Pipe, ShapeFlags.Decor); b.Box(-46, -6, 98, 16, 26, 14, Mat.Concrete, ShapeFlags.Decor);
            b.Box(-62, 0, 150, 26, 34, 12, Mat.Concrete, ShapeFlags.Decor); b.Cyl(-88, -8, 100, 6, 30, Mat.Red, ShapeFlags.Decor); b.Box(26, 4, 40, 10, 34, 20, Mat.Concrete, ShapeFlags.Decor);
            b.Cyl(-120, -14, 88, 7, 40, Mat.Pipe, ShapeFlags.Decor); b.Box(-196, -4, 90, 18, 50, 22, Mat.Concrete, ShapeFlags.Decor); b.Box(-134, 0, 40, 16, 60, 26, Mat.Concrete, ShapeFlags.Decor); b.Cyl(-190, -6, 34, 7, 50, Mat.Red, ShapeFlags.Decor);
            return map;
        }

        // ------------------------------------------------------------------------------------------------
        // SUNBURN: desert mesas and a buried temple. Glass dunes, falling pillars, one very tall tower.
        // ------------------------------------------------------------------------------------------------
        private static void Mesa(MapBuilder b, float x, float top, float z, float w, float d, float deep = 9f, float yaw = 0)
        {
            b.Slab(x, top, z, w, 0.8f, d, Mat.Ground, ShapeFlags.None, yaw);
            b.Slab(x, top - 0.8f, z, w * 0.94f, deep * 0.45f, d * 0.94f, Mat.Rock, ShapeFlags.None, yaw + 2);
            b.Slab(x, top - 0.8f - deep * 0.45f, z, w * 0.8f, deep * 0.55f, d * 0.8f, Mat.Dirt, ShapeFlags.None, yaw - 4);
        }

        private static MapDef Sunburn()
        {
            var map = new MapDef { Name = "SUNBURN", Theme = Themes.Find("burn"), WaterY = -15f };
            var b = new MapBuilder(map);

            // 0. Camp on the first mesa, under a sandstone arch.
            b.Section(0, 0, 0, 0);
            Mesa(b, 0, 0, 2, 14, 15, 12);
            b.Box(-4.6f, 2.6f, 7.0f, 2.2f, 5.6f, 2.4f, Mat.Rock, ShapeFlags.None, 8); b.Box(4.6f, 2.6f, 7.0f, 2.2f, 5.6f, 2.4f, Mat.Rock, ShapeFlags.None, -6); b.Box(0, 5.9f, 7.0f, 12.2f, 1.7f, 2.6f, Mat.Rock, ShapeFlags.None, 2, 0, 3);
            b.Cactus(-5.0f, 0, 0.6f); b.Cactus(5.4f, 0, 3.2f, 0.8f); b.Boulder(5.0f, 0, -2.6f, 1.4f, 30); b.Crate(-4.6f, 0, -2.8f, 1.2f, 18);
            b.Box(-2.2f, 1.0f, -3.4f, 2.6f, 0.1f, 2.4f, Mat.Accent, ShapeFlags.None, 10, 0, 20); b.Cyl(-3.4f, 0.8f, -3.2f, 0.07f, 1.6f, Mat.Wood);
            map.Spawn = b.W(0, 0.7f, -1.6f);
            b.Path(0, 0, -1.6f); b.Path(0, 0, 4); b.Path(0, 0, 8.6f); b.ScrapLine(0, 0.7f, 1.0f, 0, 0.7f, 7.0f, 4);

            b.Column(-6.2f, 1.8f, 3.4f, 0.9f, 3, Mat.Rock); b.Column(-8.8f, 3.6f, 6.0f, 1.0f, 10, Mat.Rock); b.Column(-8.0f, 5.3f, 9.6f, 1.0f, 12, Mat.Rock); b.Skull(4.4f, 6.95f, 7.0f, -3.4f, 0, 1.6f, -6.2f, 1.8f, 3.4f, -8.8f, 3.6f, 6.0f, -8.0f, 5.3f, 9.6f, -4.4f, 6.5f, 7.0f);

            // 1. Broken causeway. Tilted slabs with cactus on the comfortable side.
            b.Section(0, 0, 9.6f, 0);
            Mesa(b, -1.2f, -0.4f, 6.0f, 5.0f, 4.4f, 7, 9); Mesa(b, 1.8f, 0.4f, 13.4f, 4.6f, 4.4f, 8, -12); Mesa(b, -1.4f, 1.4f, 20.8f, 4.4f, 4.2f, 9, 6);
            b.Cactus(-3.0f, -0.4f, 6.8f, 0.7f); b.Cactus(3.4f, 0.4f, 12.6f, 0.75f); b.Boulder(-2.8f, 1.4f, 22.0f, 0.6f, 50);
            b.Path(-0.9f, -0.4f, 6.0f); b.Path(1.4f, 0.4f, 13.4f); b.Path(-1.2f, 1.4f, 20.6f);
            b.ScrapArc(0, 0.7f, 0, -0.8f, 0.5f, 4.4f, 1.1f, 3); b.ScrapArc(-0.6f, 0.6f, 7.6f, 1.2f, 1.2f, 11.8f, 1.2f, 3); b.ScrapArc(1.2f, 1.4f, 15.0f, -1.0f, 2.2f, 19.0f, 1.2f, 3);

            // 2. Glass dunes. Lightning baked them smooth: no grip, all speed.
            b.Section(0, 1.4f, 32.4f, 0);
            Mesa(b, 0, 0, 2.4f, 8, 5, 8);
            b.Box(0, -2.0f, 12.2f, 6.6f, 0.6f, 16.2f, Mat.Ice, ShapeFlags.None, 0, 15); b.Box(-3.6f, -1.5f, 12.2f, 0.7f, 1.3f, 16.4f, Mat.Rock, ShapeFlags.None, 0, 15); b.Box(3.6f, -1.5f, 12.2f, 0.7f, 1.3f, 16.4f, Mat.Rock, ShapeFlags.None, 0, 15);
            b.Slab(0, -4.0f, 22.6f, 6.6f, 0.6f, 5.6f, Mat.Ice); b.Box(0, -3.4f, 26.6f, 6.6f, 0.6f, 4.0f, Mat.Ground, ShapeFlags.None, 0, -18);
            b.Box(-1.7f, -1.2f, 9.4f, 0.6f, 1.0f, 0.6f, Mat.Rock, ShapeFlags.None, 20); b.Box(1.5f, -2.4f, 14.4f, 0.6f, 1.0f, 0.6f, Mat.Rock, ShapeFlags.None, -14);
            Mesa(b, 0, -3.6f, 35.4f, 9, 8, 8); b.Cactus(3.4f, -3.6f, 37.4f, 0.9f); b.Boulder(-3.2f, -3.6f, 37.6f, 1.1f, 10);
            b.Path(0, 0, 2.4f); b.Path(0, -1.0f, 8.6f); b.Path(0, -3.0f, 16.6f); b.Path(0, -4.0f, 22.6f); b.Path(0, -2.7f, 27.8f); b.Path(0, -3.6f, 34.6f);
            b.ScrapLine(0, 0.2f, 7.0f, 0, -3.2f, 20.0f, 6); b.ScrapArc(0, -1.9f, 28.8f, 0, -2.7f, 33.2f, 1.0f, 3);

            // 3. Temple steps. Beacon at the bottom, a blank wall to climb at the top.
            b.Section(0, -2.2f, 72.2f, 0);
            Mesa(b, 0, 0, 7.0f, 14, 13, 10); b.Beacon(0, 0, 3.4f);
            for (int i = 0; i < 4; i++) b.Slab(0, 0.7f * (i + 1), 8.2f + i * 1.5f, 9.0f - i * 0.7f, 0.7f * (i + 1), 1.5f, Mat.Concrete);
            b.Box(0, 4.6f, 16.0f, 12, 11.0f, 3.0f, Mat.Concrete); b.Slab(0, 10.3f, 16.0f, 12.2f, 0.4f, 3.0f, Mat.Accent);
            b.Box(-3.6f, 4.6f, 14.44f, 0.7f, 0.5f, 0.5f, Mat.Rock); b.Box(-4.4f, 6.2f, 14.44f, 0.7f, 0.5f, 0.5f, Mat.Rock); b.Box(2.6f, 8.2f, 14.44f, 0.7f, 0.5f, 0.5f, Mat.Rock);
            b.Slab(4.2f, 4.3f, 13.5f, 2.4f, 0.35f, 2.2f, Mat.Concrete); b.Slab(1.2f, 5.8f, 13.5f, 2.2f, 0.35f, 2.2f, Mat.Concrete); b.Slab(-1.7f, 7.3f, 13.5f, 2.2f, 0.35f, 2.2f, Mat.Concrete); b.Slab(-4.6f, 8.8f, 13.5f, 2.4f, 0.35f, 2.2f, Mat.Concrete);
            b.Column(-5.6f, 5.6f, 9.6f, 0.7f, 6, Mat.Concrete); b.Column(5.6f, 7.0f, 9.6f, 0.7f, 7.4f, Mat.Concrete); b.Column(-5.6f, 2.4f, 4.6f, 0.7f, 2.8f, Mat.Concrete); b.Column(5.6f, 6.0f, 4.6f, 0.7f, 6.4f, Mat.Concrete);
            b.Path(0, 0, 3.6f); b.Path(0, 0.7f, 8.2f); b.Path(1.6f, 2.8f, 12.6f); b.Path(4.2f, 4.3f, 13.2f); b.Path(1.2f, 5.8f, 13.2f); b.Path(-1.7f, 7.3f, 13.2f); b.Path(-4.6f, 8.8f, 13.2f); b.Path(-3.6f, 10.3f, 16.0f); b.Path(0, 10.3f, 16.6f);
            b.ScrapLine(4.2f, 5.0f, 13.2f, -4.6f, 9.5f, 13.2f, 4); b.Spot(SpotKind.ScrapBag, 5.6f, 7.6f, 9.6f, 0.5f);

            // 4. Pillar field. Tops of a drowned hall. The pale ones crumble. Track turns right.
            b.Section(2.6f, 8.1f, 91.4f, 20);
            b.Column(0, -0.6f, 3.4f, 1.25f, 14, Mat.Concrete); b.Column(1.6f, -0.2f, 7.8f, 1.15f, 14, Mat.Concrete);
            b.Crumble(-0.4f, 0.1f, 12.2f, 2.3f, 2.3f); b.Column(1.5f, 0.6f, 16.4f, 1.15f, 15, Mat.Concrete); b.Crumble(-0.9f, 0.8f, 20.4f, 2.3f, 2.3f); b.Column(0.9f, 1.2f, 24.8f, 1.25f, 15, Mat.Concrete);
            b.Column(-5.0f, 2.8f, 10.0f, 1.0f, 17, Mat.Concrete); b.Column(6.0f, -2.0f, 14.0f, 1.1f, 11, Mat.Concrete); b.Column(-5.6f, -1.0f, 19.0f, 1.0f, 12, Mat.Concrete); b.Column(5.6f, 3.4f, 21.0f, 1.0f, 18, Mat.Concrete);
            b.Path(0, -0.6f, 3.4f); b.Path(1.6f, -0.2f, 7.8f); b.Path(-0.4f, 0.1f, 12.2f); b.Path(1.5f, 0.6f, 16.4f); b.Path(-0.9f, 0.8f, 20.4f); b.Path(0.9f, 1.2f, 24.8f);
            b.ScrapArc(0, 0.4f, 3.8f, 1.6f, 0.6f, 7.4f, 1.0f, 2); b.ScrapArc(-0.2f, 0.9f, 12.8f, 1.4f, 1.3f, 15.8f, 1.0f, 2); b.ScrapArc(-0.7f, 1.6f, 21.0f, 0.8f, 1.9f, 24.2f, 1.0f, 2);
            b.Spot(SpotKind.ScrapBag, -5.0f, 3.4f, 10.0f, 0.5f);

            // 5. The chasm. Two rings hang over nothing. Miss and you swim.
            b.Section(12.6f, 9.3f, 115.4f, 55);
            Mesa(b, 0, 0, 4.2f, 5.6f, 5.0f, 12);
            b.Spot(SpotKind.BoostRing, 0, 1.5f, 8.2f, 1.7f, 0, b.Dir(0, 0.24f, 1)); b.Spot(SpotKind.BoostRing, 0.4f, 1.6f, 20.0f, 1.9f, 0, b.Dir(0.02f, 0.02f, 1));
            b.ScrapArc(0, 1.6f, 9.4f, 0.4f, 1.8f, 19.0f, 1.2f, 5); b.ScrapArc(0.4f, 1.6f, 21.4f, 0.4f, -1.6f, 30.0f, 1.0f, 5);
            Mesa(b, 0.6f, -3.4f, 37.0f, 11, 12, 10, 5); b.Beacon(0.6f, -3.4f, 36.0f); b.Cactus(4.4f, -3.4f, 40.4f); b.Cactus(-3.4f, -3.4f, 33.4f, 0.8f); b.Boulder(-3.4f, -3.4f, 40.2f, 1.6f, 15);
            b.Path(0, 0, 4.0f); b.Path(0, 0.6f, 12.0f); b.Path(0.3f, 0.9f, 20.0f); b.Path(0.6f, -3.4f, 34.6f); b.Path(0.6f, -3.4f, 41.0f);

            // 6. Runner's canyon. Two smooth walls and a trickle of footholds. Bounce between them.
            b.Section(47.2f, 5.9f, 139.6f, 80);
            b.Box(-3.0f, 0.6f, 10.6f, 2.0f, 10, 17.0f, Mat.Rock, ShapeFlags.None, 2); b.Box(3.0f, 0.6f, 10.6f, 2.0f, 10, 17.0f, Mat.Rock, ShapeFlags.None, -2);
            b.Slab(-1.2f, -0.2f, 5.2f, 1.7f, 0.35f, 1.8f, Mat.Rock); b.Slab(1.2f, 0.4f, 9.0f, 1.7f, 0.35f, 1.8f, Mat.Rock); b.Slab(-1.2f, 1.0f, 12.8f, 1.7f, 0.35f, 1.8f, Mat.Rock); b.Slab(1.1f, 1.6f, 16.6f, 1.8f, 0.35f, 1.8f, Mat.Rock);
            b.Spot(SpotKind.Bomb, 1.2f, 0.95f, 9.4f, 0.42f);
            Mesa(b, 0, 1.6f, 23.6f, 8, 7, 11); b.Cactus(-3.0f, 1.6f, 25.4f, 0.8f); b.Spot(SpotKind.VoltTile, 0.4f, 1.6f, 23.4f, 1.3f);
            b.Path(-1.1f, -0.2f, 5.2f); b.Path(1.0f, 0.4f, 8.7f); b.Path(-1.1f, 1.0f, 12.8f); b.Path(1.0f, 1.6f, 16.6f); b.Path(0, 1.6f, 22.0f); b.Path(0, 1.6f, 26.0f);
            b.ScrapLine(0, 2.2f, 5.0f, 0, 3.8f, 17.0f, 6);

            // 7. Floating stones. Whoever built the temple left them running.
            b.Section(74.0f, 7.5f, 144.4f, 80);
            int f1 = b.Mover(0, 2.4f, 0, 4.6f, 0), f2 = b.Mover(4.0f, 0, 0, 5.0f, 0.2f), f3 = b.Mover(0, -2.2f, 0, 4.6f, 0.5f);
            b.Slab(0, 0, 3.7f, 3.4f, 0.8f, 3.2f, Mat.Accent, ShapeFlags.None, 0, f1); b.Slab(-2.0f, 1.8f, 9.2f, 2.8f, 0.8f, 2.8f, Mat.Accent, ShapeFlags.None, 0, f2);
            b.Slab(0, 3.6f, 14.0f, 2.8f, 0.8f, 2.8f, Mat.Accent, ShapeFlags.None, 0, f3); b.Slab(0, 3.0f, 18.8f, 3.2f, 0.8f, 3.0f, Mat.Concrete);
            b.Path(0, 1.2f, 3.7f); b.Path(0, 1.8f, 9.2f); b.Path(0, 2.6f, 14.0f); b.Path(0, 3.0f, 18.8f);
            b.ScrapArc(0, 3.2f, 5.4f, 0, 2.8f, 8.4f, 0.8f, 2); b.ScrapArc(0, 2.6f, 10.0f, 0, 3.4f, 13.2f, 0.8f, 2);

            // 8. The tower. Ledges wind around the outside, all the way to the top.
            b.Section(94.4f, 10.5f, 148.0f, 80);
            b.Cyl(0, 2.0f, 10.0f, 4.6f, 26, Mat.Concrete); b.Cyl(0, 15.2f, 10.0f, 4.7f, 0.6f, Mat.Accent);
            float[] ang = { 180, 215, 250, 285, 320, 355, 30, 65 };
            for (int i = 0; i < ang.Length; i++)
            {
                float a = ang[i] * M.Deg, x = M.Sin(a) * 5.5f, z = 10 + M.Cos(a) * 5.5f, y = 0.6f + i * 1.9f;
                b.Slab(x, y, z, 2.6f, 0.45f, 2.6f, i == 3 ? Mat.Metal : Mat.Rock, ShapeFlags.None, ang[i]);
                b.Path(M.Sin(a) * 5.7f, y, 10 + M.Cos(a) * 5.7f);
                b.Spot(SpotKind.Scrap, M.Sin(a) * 5.7f, y + 0.7f, 10 + M.Cos(a) * 5.7f, 0.3f);
            }
            b.Path(2.4f, 15.5f, 11.4f); b.Path(0, 15.5f, 12.6f); b.Spot(SpotKind.ScrapBag, -2.6f, 16.2f, 8.4f, 0.5f); b.Cactus(-3.0f, 15.5f, 12.6f, 0.7f);

            FarBurn(b);

            // 15. Last leap. One ring, one long fall, one shop.
            b.Spot(SpotKind.BoostRing, 0, 1.4f, 3.4f, 1.8f, 0, b.Dir(0, 0.1f, 1)); b.ScrapArc(0, 1.2f, 5.0f, 0, -9.0f, 26.0f, 3.0f, 7);
            Mesa(b, 0, -13.0f, 38.0f, 16, 24, 9); b.Cactus(-5.6f, -13.0f, 34.0f); b.Cactus(5.6f, -13.0f, 38.0f); b.Cactus(-5.8f, -13.0f, 44.0f, 0.9f); b.Boulder(5.6f, -13.0f, 30.6f, 1.5f, 40);
            b.ShopDoor(0, -13.0f, 45.6f); b.Path(0, 0.2f, 6.0f); b.Path(0, -2.6f, 16.0f); b.Path(0, -13.0f, 33.0f); b.Path(0, -13.0f, 40.0f); b.Path(0, -13.0f, 45.6f);

            b.Group = 0; b.Origin = Vector3.Zero; b.Yaw = 0;
            Butte(b, -38, 6, 36, 15); Butte(b, 40, 2, 48, 18); Butte(b, -44, 14, 96, 20); Butte(b, 60, 8, 96, 14); Butte(b, -6, 18, 160, 20); Butte(b, 62, 16, 196, 24); Butte(b, 128, 4, 104, 20); Butte(b, 162, 26, 222, 22);
            Butte(b, 226, 20, 190, 24); Butte(b, 150, 12, 84, 20); Butte(b, 252, 26, 96, 22); Butte(b, 186, 8, 60, 18); Butte(b, 292, 18, 40, 24); Butte(b, 214, 22, -4, 20); Butte(b, 330, 30, -30, 26);
            return map;
        }

        private static void Butte(MapBuilder b, float x, float top, float z, float w)
        {
            const ShapeFlags f = ShapeFlags.Decor;
            b.Slab(x, top, z, w, 2.2f, w * 0.8f, Mat.Ground, f, x * 2); b.Slab(x, top - 2.2f, z, w * 0.92f, 9, w * 0.74f, Mat.Rock, f, x * 2 + 5); b.Slab(x, top - 11.2f, z, w * 1.1f, 24, w * 0.9f, Mat.Dirt, f, x * 2 - 4);
        }
    }
}
