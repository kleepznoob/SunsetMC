using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Where you play the monster: one closed arena for each of the three maps on the vote wall. All placed by hand, with a way
    /// round everything, two floors, and five machines. North is +Z and the monster's gate is always in the south.
    /// </summary>
    public static class Arenas
    {
        public static MapDef Build(string theme)
        {
            MapDef map = theme == "rust" ? BoilerHall() : theme == "burn" ? OldFort() : WindyFarm();
            map.Measure(); return map;
        }

        public static string NameOf(string theme) => theme == "rust" ? "BOILER HALL" : theme == "burn" ? "OLD FORT" : "WINDY FARM";

        /// <summary>A broken machine, with a spot in front of it where an ape can get its hands in.</summary>
        private static void Machine(this MapBuilder b, float x, float y, float z, float yaw)
        {
            Quaternion q = M.Yaw(yaw); Vector3 At(float r, float f) => new Vector3(x, y, z) + M.Rotate(q, new Vector3(r, 0, f));
            void Part(float r, float up, float f, float w, float h, float d, Mat m, ShapeFlags fl = ShapeFlags.None) { Vector3 p = At(r, f); b.Box(p.X, p.Y + up, p.Z, w, h, d, m, fl, yaw); }
            Part(0, 0.09f, 0, 1.7f, 0.18f, 1.05f, Mat.Hazard); Part(0, 0.72f, -0.05f, 1.45f, 1.1f, 0.8f, Mat.Metal); Part(0, 1.33f, -0.05f, 1.55f, 0.14f, 0.9f, Mat.Dark);
            Part(-0.28f, 0.75f, 0.37f, 0.7f, 0.62f, 0.05f, Mat.Dark, ShapeFlags.Decor); Part(0.42f, 0.95f, 0.38f, 0.3f, 0.12f, 0.06f, Mat.Red, ShapeFlags.Decor); Part(0.42f, 0.7f, 0.38f, 0.3f, 0.12f, 0.06f, Mat.Blue, ShapeFlags.Decor);
            Vector3 stack = At(-0.45f, -0.1f), tank = At(0.4f, -0.1f); b.Cyl(stack.X, y + 1.75f, stack.Z, 0.13f, 0.8f, Mat.Pipe); b.Cyl(tank.X, y + 1.62f, tank.Z, 0.27f, 0.46f, Mat.Red);
            b.Spot(SpotKind.Machine, x, y, z, 1.15f, 0, M.Rotate(q, M.Forward)); Vector3 front = At(0, 1.15f); b.Path(front.X, y, front.Z);
        }

        private static void Walks(MapBuilder b, params float[] p) { for (int i = 0; i + 2 < p.Length; i += 3) b.Path(p[i], p[i + 1], p[i + 2]); }

        /// <summary>A straight line of places to stand, on flat ground.</summary>
        private static void Lane(MapBuilder b, float y, float x0, float z0, float x1, float z1, int n) { for (int i = 0; i < n; i++) { float t = n == 1 ? 0 : i / (n - 1f); b.Path(x0 + (x1 - x0) * t, y, z0 + (z1 - z0) * t); } }

        /// <summary>Four walls round the whole arena, and the gate the monster comes out of in the south one.</summary>
        private static void Ring(MapBuilder b, float x0, float x1, float z0, float z1, float high, float thick, Mat m, Mat gate)
        {
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, w = x1 - x0 + thick, g = z0 + thick * 0.5f + 0.1f;
            b.Box(cx, high * 0.5f, z1, w, high, thick, m); b.Box(cx, high * 0.5f, z0, w, high, thick, m); b.Box(x1, high * 0.5f, cz, thick, high, z1 - z0, m); b.Box(x0, high * 0.5f, cz, thick, high, z1 - z0, m);
            b.Box(0, 1.5f, g, 3.0f, 3.0f, 0.2f, Mat.Ink); b.Box(-1.65f, 1.7f, g + 0.1f, 0.4f, 3.4f, 0.5f, gate); b.Box(1.65f, 1.7f, g + 0.1f, 0.4f, 3.4f, 0.5f, gate); b.Box(0, 3.3f, g + 0.1f, 3.9f, 0.5f, 0.6f, gate);
        }

        /// <summary>A house you can run through: a door in the south and in the east, a window in the west, and a flat roof to stand on.</summary>
        private static void House(MapBuilder b, float x, float z, float w, float d, float h, Mat wall, Mat roof)
        {
            float hw = w * 0.5f, hd = d * 0.5f; b.Box(x, h * 0.5f, z + hd, w + 0.3f, h, 0.3f, wall); b.Slab(x, h + 0.28f, z, w + 0.9f, 0.28f, d + 0.9f, roof);
            float s = (w - 2.8f) * 0.5f; for (int k = -1; k <= 1; k += 2) b.Box(x + k * (1.4f + s * 0.5f), h * 0.5f, z - hd, s, h, 0.3f, wall); b.Box(x, h - 0.2f, z - hd, 2.8f, 0.4f, 0.3f, Mat.White);
            float t = (d - 2.8f) * 0.5f; for (int k = -1; k <= 1; k += 2) b.Box(x + hw, h * 0.5f, z + k * (1.4f + t * 0.5f), 0.3f, h, t, wall); b.Box(x + hw, h - 0.2f, z, 0.3f, 0.4f, 2.8f, Mat.White);
            b.Box(x - hw, 0.5f, z, 0.3f, 1.0f, d - 0.3f, wall); b.Box(x - hw, h - 0.25f, z, 0.3f, 0.5f, d - 0.3f, wall); for (int k = -1; k <= 1; k += 2) b.Box(x - hw, h * 0.5f, z + k * (1.2f + (d - 2.7f) * 0.25f), 0.3f, h - 1.5f, (d - 2.7f) * 0.5f, wall);
        }

        // ------------------------------------------------------------------------------------------------
        // WINDY FARM: a red barn with a loft, a windmill on a deck, a corn maze and a field of bales.
        // ------------------------------------------------------------------------------------------------
        private static MapDef WindyFarm()
        {
            var map = new MapDef { Name = NameOf("skies"), Theme = Themes.Find("skies"), WaterY = -13f }; var b = new MapBuilder(map); b.Section(0, 0, 0, 0);
            b.Island(0, 0, 8.5f, 59, 58); Ring(b, -28, 28, -19.5f, 36, 3.2f, 1.0f, Mat.Leaf, Mat.Wood); map.Spawn = new Vector3(0, 0, -17.2f);

            // The barn. Doors in the west, the south and the east, and a hole in the wall up in the loft.
            b.Slab(9.5f, 0.02f, 10, 10.8f, 0.2f, 9.8f, Mat.Wood);
            b.Box(4, 1.5f, 6.65f, 0.3f, 3.0f, 3.3f, Mat.Red); b.Box(4, 1.5f, 13.0f, 0.3f, 3.0f, 4.0f, Mat.Red); b.Box(4, 2.85f, 9.65f, 0.3f, 0.3f, 2.7f, Mat.White);
            b.Box(4, 4.3f, 5.4f, 0.3f, 2.6f, 0.8f, Mat.Red); b.Box(4, 4.3f, 11.6f, 0.3f, 2.6f, 6.8f, Mat.Red); b.Box(4, 5.45f, 7.0f, 0.3f, 0.3f, 2.4f, Mat.White);
            b.Box(6.9f, 2.8f, 5, 6.0f, 5.6f, 0.3f, Mat.Red); b.Box(13.75f, 2.8f, 5, 2.5f, 5.6f, 0.3f, Mat.Red); b.Box(11.2f, 4.2f, 5, 2.6f, 2.8f, 0.3f, Mat.Red); b.Box(11.2f, 2.85f, 4.95f, 2.9f, 0.25f, 0.35f, Mat.White);
            b.Box(9.5f, 2.8f, 15, 11.3f, 5.6f, 0.3f, Mat.Red); b.Box(15, 2.8f, 7.9f, 0.3f, 5.6f, 5.8f, Mat.Red); b.Box(15, 2.8f, 14.3f, 0.3f, 5.6f, 1.4f, Mat.Red); b.Box(15, 4.2f, 12.2f, 0.3f, 2.8f, 2.8f, Mat.Red);
            b.Box(6.5f, 6.75f, 10, 6.6f, 0.3f, 11.2f, Mat.Dark, ShapeFlags.None, 0, 0, 24); b.Box(12.5f, 6.75f, 10, 6.6f, 0.3f, 11.2f, Mat.Dark, ShapeFlags.None, 0, 0, -24);
            b.Slab(6.9f, 3.0f, 10, 5.6f, 0.25f, 9.7f, Mat.Wood); b.Cyl(9.5f, 1.4f, 7.2f, 0.16f, 2.8f, Mat.Trunk); b.Cyl(9.5f, 1.4f, 12.8f, 0.16f, 2.8f, Mat.Trunk); b.Lamp(12.2f, 5.3f, 10, 1.6f, 90); b.Lamp(6.8f, 2.68f, 9.6f, 1.6f, 90);
            b.Crate(13.9f, 0, 6.2f, 1.2f, 8); b.Crate(5.0f, 0, 6.0f, 1.0f, -6); b.Cyl(8.4f, 3.55f, 6.0f, 0.55f, 1.1f, Mat.Yellow, ShapeFlags.None, 0, 90);

            // The windmill, on a deck you can stand on and hide under.
            b.Slab(-11, 2.3f, 11, 8.6f, 0.3f, 8.6f, Mat.Wood); foreach (float x in new[] { -15f, -7f }) foreach (float z in new[] { 7f, 15f }) b.Cyl(x, 1.0f, z, 0.17f, 2.0f, Mat.Trunk);
            b.Cyl(-11, 4.0f, 11, 1.9f, 8.0f, Mat.White); b.Ball(-11, 8.0f, 11, 2.0f, Mat.Red); b.Cyl(-11, 7.2f, 8.6f, 0.3f, 1.2f, Mat.Dark, ShapeFlags.None, 90);
            foreach (float roll in new[] { 20f, 110f }) { b.Box(-11, 7.2f, 8.1f, 0.9f, 9.0f, 0.12f, Mat.Wood, ShapeFlags.SeeThrough, 0, 0, roll); }
            b.Crate(-5.4f, 0, 8.6f, 1.1f, 12);

            // Corn, higher than any ape.
            void Corn(float x0, float x1, float z) => b.Box((x0 + x1) * 0.5f, 1.05f, z, x1 - x0, 2.1f, 0.8f, Mat.Leaf);
            Corn(3.6f, 8.6f, -3.6f); Corn(11.2f, 19, -3.6f); Corn(6.0f, 15.6f, -6.8f); Corn(3.6f, 8.0f, -10.0f); Corn(10.6f, 19, -10.0f); Corn(6.0f, 15.6f, -13.2f); b.Box(3.6f, 1.05f, -8.4f, 0.8f, 2.1f, 3.2f, Mat.Leaf);

            // Bales, a cart, and a shed with one wall missing.
            void Bale(float x, float z, float yaw) { b.Box(x, 0.75f, z, 1.7f, 1.5f, 1.4f, Mat.Yellow, ShapeFlags.None, yaw); }
            Bale(-6.5f, -5.0f, 10); Bale(-8.4f, -5.4f, -4); Bale(-4.6f, -10.5f, 60); Bale(-12.6f, -13.8f, 25); Bale(-12.4f, -2.4f, 80); b.Box(-7.4f, 2.15f, -5.2f, 1.7f, 1.3f, 1.4f, Mat.Yellow, ShapeFlags.None, 4);
            b.Box(-17.6f, 1.3f, -11.2f, 3.0f, 2.6f, 0.25f, Mat.Wood); b.Box(-17.6f, 1.3f, -5.8f, 3.0f, 2.6f, 0.25f, Mat.Wood); b.Slab(-17.4f, 2.8f, -8.5f, 3.8f, 0.2f, 6.2f, Mat.Red);
            b.Box(-3.2f, 0.7f, 5.4f, 1.6f, 0.4f, 2.8f, Mat.Wood, ShapeFlags.None, 30); b.Cyl(-3.8f, 0.45f, 4.4f, 0.45f, 2.1f, Mat.Dark, ShapeFlags.None, 0, 90);
            b.Tree(0.4f, 0, 0.2f, 1.25f); b.Tree(-17.2f, 0, 3.4f, 1.0f); b.Tree(17.0f, 0, 1.0f, 0.9f); b.Cyl(-1.6f, 0.5f, -5.6f, 0.95f, 1.0f, Mat.Rock); b.Fence(-9.4f, 0, 2.6f, 5.0f, 0); b.Fence(8.5f, 0, 0.4f, 6.4f, 0);

            b.Machine(9.8f, 0.02f, 14.1f, 180); b.Machine(5.0f, 3.0f, 13.6f, 180); b.Machine(-14.4f, 2.3f, 14.2f, 90); b.Machine(26.6f, 0, 10.0f, -90); b.Machine(-12.0f, 0, 32.2f, 180);

            // North: the farmhouse, a pond with a pier, and stones to run round.
            House(b, -12, 28.5f, 10, 9, 2.9f, Mat.White, Mat.Red); b.Crate(-5.6f, 0, 25.4f, 1.4f, 8); b.Crate(-5.4f, 0, 32.4f, 1.1f, -12); b.Box(-14.4f, 0.45f, 27.4f, 2.0f, 0.9f, 1.2f, Mat.Wood); b.Lamp(-12, 2.75f, 28.5f, 1.8f);
            b.Cyl(13.4f, 0.03f, 28.2f, 5.6f, 0.1f, Mat.Water, ShapeFlags.Decor); for (int i = 0; i < 9; i++) if (i != 5) { float a = i * 40 * M.Deg; b.Boulder(13.4f + M.Sin(a) * 6.2f, 0, 28.2f + M.Cos(a) * 6.2f, 0.7f + i % 3 * 0.25f, i * 47); } b.Slab(11.0f, 0.9f, 25.4f, 1.8f, 0.2f, 6.0f, Mat.Wood, ShapeFlags.None, 40);
            b.Tree(1.2f, 0, 27.0f, 1.2f); b.Tree(23.4f, 0, 32.0f, 1.1f); b.Fence(2.4f, 0, 20.6f, 7.0f, 0); b.Fence(-19.6f, 0, 22.6f, 5.0f, 90);
            // East: two silos with a walk between them, and a tractor.
            b.Cyl(23.4f, 3.6f, 4.0f, 2.1f, 7.2f, Mat.Metal); b.Ball(23.4f, 7.2f, 4.0f, 2.05f, Mat.Red); b.Cyl(23.4f, 3.6f, 15.6f, 2.1f, 7.2f, Mat.Metal); b.Ball(23.4f, 7.2f, 15.6f, 2.05f, Mat.Red); b.Slab(23.4f, 3.0f, 9.8f, 1.9f, 0.2f, 7.6f, Mat.Wood); b.Crate(21.4f, 0, 8.6f, 1.6f, 6);
            b.Box(23.6f, 1.1f, -9.4f, 1.8f, 1.2f, 3.4f, Mat.Red); b.Box(23.6f, 2.0f, -10.4f, 1.7f, 1.2f, 1.4f, Mat.Dark); foreach (float x in new[] { 22.5f, 24.7f }) { b.Cyl(x, 0.85f, -10.4f, 0.85f, 0.4f, Mat.Ink, ShapeFlags.None, 0, 90); b.Cyl(x, 0.5f, -8.2f, 0.5f, 0.4f, Mat.Ink, ShapeFlags.None, 0, 90); }
            Bale(20.8f, -15.6f, 15); Bale(24.6f, -3.0f, -30); Bale(22.0f, 21.8f, 40);
            // West: the orchard.
            for (int i = 0; i < 5; i++) { b.Tree(-23.0f + i % 2 * 1.6f, 0, -14.6f + i * 6.4f, 0.85f); if (i % 2 == 0) b.Crate(-25.6f, 0, -11.0f + i * 6.4f, 0.9f, i * 20); } b.Box(-20.2f, 0.9f, -1.6f, 0.5f, 1.8f, 5.0f, Mat.Leaf); b.Box(-20.2f, 0.9f, 12.0f, 0.5f, 1.8f, 6.0f, Mat.Leaf);
            Lane(b, 0, 20.4f, -17.4f, 26.0f, -17.0f, 2); Lane(b, 0, 26.2f, -13.0f, 26.2f, 7.6f, 6); Lane(b, 0, 20.6f, -12.6f, 20.4f, 5.4f, 5); Lane(b, 0, 20.2f, 11.4f, 20.0f, 20.4f, 3); Lane(b, 0, 26.2f, 13.0f, 26.0f, 33.4f, 6); Lane(b, 0, 23.4f, 6.6f, 23.4f, 13.0f, 2); Lane(b, 0, 22.4f, 26.0f, 21.6f, 30.4f, 2);
            Lane(b, 0, -25.8f, -17.0f, -25.8f, 32.0f, 12); Lane(b, 0, -20.6f, -15.0f, -20.8f, -6.0f, 3); Lane(b, 0, -20.4f, 3.0f, -20.4f, 7.4f, 2); Lane(b, 0, -20.6f, 17.4f, -21.6f, 33.4f, 5);
            Lane(b, 0, -17.0f, 21.4f, 19.0f, 18.8f, 9); Lane(b, 0, -14.0f, 34.4f, 21.0f, 34.6f, 9); Lane(b, 0, -5.0f, 28.6f, 5.6f, 28.4f, 3); Lane(b, 0, 5.6f, 24.0f, 5.4f, 32.0f, 2); Lane(b, 0, -12.0f, 22.4f, -12.0f, 26.0f, 2); Walks(b, -8.6f, 0, 28.5f, -15.2f, 0, 30.4f, 13.4f, 0, 28.2f, 16.6f, 0, 27.0f, 14.4f, 0, 31.4f, 17.6f, 0, 22.6f);
            Walks(b, -14.6f, 3.18f, 26.4f, -9.4f, 3.18f, 26.4f, -9.4f, 3.18f, 30.8f, -14.6f, 3.18f, 30.8f, -5.6f, 1.4f, 25.4f, 21.4f, 1.6f, 8.6f, 23.4f, 3.0f, 8.4f, 23.4f, 3.0f, 12.4f);
            Walks(b, 0, 0, -17.2f, 0, 0, -14, 0, 0, -9.5f, 1.8f, 0, -6, 1.8f, 0, -2.6f, 3.4f, 0, -1.6f, 9.9f, 0, -1.6f, 9.9f, 0, -5.2f, 5.0f, 0, -5.2f, 14.6f, 0, -5.2f, 17.2f, 0, -5.4f, 17.2f, 0, -8.4f, 9.4f, 0, -8.4f, 5.0f, 0, -8.4f, 9.4f, 0, -11.6f, 4.6f, 0, -11.6f, 4.6f, 0, -15.6f,
                10.5f, 0, -15.6f, 17.2f, 0, -15.2f, 17.0f, 0, -12.6f, 14.8f, 0, -11.6f, 2.0f, 0, -12.5f, -2.6f, 0, -12.8f, -7.5f, 0, -13.5f, -9.0f, 0, -9.0f, -14.5f, 0, -9.0f, -14.8f, 0, -5.0f, -10.2f, 0, -4.0f, -14.6f, 0, 0.4f, -7.0f, 0, 0.6f, -4.0f, 0, -2.4f, -2.6f, 0, 2.0f,
                -5.6f, 0, 5.0f, -9.4f, 0, 5.0f, -13.4f, 0, 5.0f, -17.0f, 0, 6.4f, -17.2f, 0, 11.5f, -17.0f, 0, 17.0f, -11.0f, 0, 17.4f, -5.0f, 0, 17.0f, -4.8f, 0, 12.0f, 0.6f, 0, 16.8f, 1.2f, 0, 10.4f, 1.6f, 0, 6.2f, 2.6f, 0, 3.4f, 7.4f, 0, 2.8f, 11.2f, 0, 2.8f, 17.2f, 0, 3.6f, 17.3f, 0, 8.0f, 17.3f, 0, 12.2f, 17.2f, 0, 17.2f, 9.0f, 0, 17.2f,
                2.4f, 0, 9.7f, 5.6f, 0.02f, 9.7f, 11.4f, 0.02f, 9.8f, 11.2f, 0.02f, 6.8f, 13.2f, 0.02f, 12.2f, 7.4f, 0.02f, 12.8f, 11.6f, 0.02f, 12.6f, 8.6f, 3.0f, 9.4f, 6.0f, 3.0f, 7.4f, 6.4f, 3.0f, 11.0f, -13.0f, 0, 9.0f, -11.0f, 0, 12.0f, -8.6f, 0, 9.4f, -11.0f, 2.3f, 7.8f, -14.2f, 2.3f, 8.0f, -14.0f, 2.3f, 11.6f, -11.0f, 2.3f, 14.4f, -7.8f, 2.3f, 14.0f, -7.8f, 2.3f, 10.0f);
            return map;
        }

        // ------------------------------------------------------------------------------------------------
        // BOILER HALL: two fat boilers, a catwalk over everything, a control room and shelves to lose somebody in.
        // ------------------------------------------------------------------------------------------------
        private static MapDef BoilerHall()
        {
            var map = new MapDef { Name = NameOf("rust"), Theme = Themes.Find("rust"), WaterY = -16f }; var b = new MapBuilder(map); b.Section(0, 0, 0, 0);
            b.Slab(6, 0, 9.4f, 50, 0.6f, 51, Mat.Tile); b.Slab(6, -0.6f, 9.4f, 47, 1.6f, 48, Mat.Metal); b.Slab(6, -2.2f, 9.4f, 28, 2.4f, 28, Mat.Rock); Ring(b, -18.4f, 30.4f, -15.4f, 34.4f, 6.4f, 0.8f, Mat.Concrete, Mat.Hazard); map.Spawn = new Vector3(0, 0, -13.2f);
            foreach (float x in new[] { -12f, 0f, 12f }) b.Box(x, 6.5f, 0, 0.5f, 0.5f, 31, Mat.Red); foreach (float z in new[] { -8f, 8f }) b.PipeAcross(0, 6.0f, z, 0.22f, 36, Mat.Pipe);
            foreach (float x in new[] { -12f, 0f, 12f }) foreach (float z in new[] { -10f, 0f, 10f }) b.Lamp(x, 6.2f, z, 2.6f, 90);

            // The boilers, with a glowing hatch each.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 6.6f; b.Cyl(x, 2.3f, 0, 2.7f, 4.6f, Mat.Pipe); b.Cyl(x, 0.2f, 0, 3.0f, 0.4f, Mat.Dark); b.Cyl(x, 3.6f, 0, 2.8f, 0.35f, Mat.Hazard); b.Ball(x, 4.6f, 0, 2.2f, Mat.Pipe); b.Cyl(x, 6.0f, 0, 0.5f, 2.0f, Mat.Red);
                b.Box(x, 1.2f, -2.62f, 1.3f, 1.1f, 0.3f, Mat.Dark); b.Box(x, 1.2f, -2.8f, 0.9f, 0.6f, 0.06f, Mat.Glow, ShapeFlags.Decor);
            }
            // The catwalk: along the north wall, and down the middle between the boilers.
            b.Slab(0, 3.0f, 12.6f, 35.6f, 0.2f, 4.2f, Mat.Metal); b.Slab(0, 3.0f, 1.0f, 2.8f, 0.2f, 19.0f, Mat.Metal); b.Box(0, 2.95f, 10.45f, 35.6f, 0.3f, 0.14f, Mat.Hazard);
            foreach (float x in new[] { -13f, -7f, 7f, 13f }) b.Cyl(x, 1.4f, 10.7f, 0.17f, 2.8f, Mat.Yellow); foreach (float z in new[] { -8f, -3f }) for (int s = -1; s <= 1; s += 2) b.Cyl(s * 1.2f, 1.4f, z, 0.14f, 2.8f, Mat.Yellow);
            for (int s = -1; s <= 1; s += 2) { b.Box(s * 1.35f, 3.75f, 0.2f, 0.08f, 0.08f, 13.0f, Mat.Yellow, ShapeFlags.Decor); b.Crate(s * 3.4f, 0, 8.2f, 1.3f, 10 * s); }

            // The control room.
            b.Box(-13.2f, 1.6f, -6.4f, 2.6f, 3.2f, 0.3f, Mat.Dark); b.Box(-17.3f, 1.6f, -6.4f, 1.6f, 3.2f, 0.3f, Mat.Dark); b.Box(-9.6f, 1.6f, -6.4f, 1.0f, 3.2f, 0.3f, Mat.Dark); b.Box(-10.6f, 1.6f, -6.4f, 2.6f, 3.2f, 0.3f, Mat.Dark);
            b.Box(-9.2f, 1.6f, -7.6f, 0.3f, 3.2f, 2.6f, Mat.Dark); b.Box(-9.2f, 1.6f, -13.2f, 0.3f, 3.2f, 3.4f, Mat.Dark); b.Slab(-13.7f, 3.4f, -10.7f, 9.3f, 0.25f, 8.8f, Mat.Metal); b.Box(-11.9f, 0.55f, -7.2f, 2.8f, 1.1f, 0.8f, Mat.Blue); b.Lamp(-13.4f, 3.1f, -10.4f, 2.0f);

            // Storage.
            b.Shelf(12.2f, 0, -5.0f, 7.2f, 0, 3); b.Shelf(13.6f, 0, -8.8f, 7.2f, 0, 3); b.Crate(7.4f, 0, -9.6f, 1.4f, 20); b.Crate(7.0f, 0, -12.4f, 1.1f, -10); b.Crate(7.3f, 1.4f, -9.5f, 1.0f, 5);
            // Along the sides.
            b.Box(-15.2f, 1.4f, 4.4f, 6.0f, 2.8f, 0.5f, Mat.Concrete); b.Box(14.6f, 1.4f, 5.4f, 7.0f, 2.8f, 0.5f, Mat.Concrete); b.Cyl(-16.6f, 1.1f, -2.4f, 1.0f, 2.2f, Mat.Red); b.Cyl(-14.4f, 0.8f, -3.2f, 0.7f, 1.6f, Mat.Blue); b.Crate(15.8f, 0, 0.8f, 1.6f, 30); b.PipeAcross(-3.2f, 1.0f, -8.4f, 0.3f, 3.6f, Mat.Pipe); b.Box(-3.2f, 0.35f, -8.4f, 3.0f, 0.7f, 0.5f, Mat.Concrete);

            b.Machine(-15.6f, 0, -13.8f, 0); b.Machine(28.8f, 0, -12.0f, -90); b.Machine(0, 0, 14.0f, 180); b.Machine(-16.6f, 3.0f, 13.0f, 90); b.Machine(6.0f, 0, 33.0f, 180);

            // The walls of the old hall, with doorways through to the new ones.
            void Wall(float x, float z, float w, float d) => b.Box(x, 3.2f, z, w, 6.4f, d, Mat.Concrete); void Over(float x, float z, float w, float d) { b.Box(x, 4.9f, z, w, 3.0f, d, Mat.Concrete); b.Box(x, 3.3f, z, w + 0.1f, 0.3f, d + 0.1f, Mat.Hazard); }
            Wall(-14.2f, 15.4f, 7.6f, 0.8f); Over(-8.8f, 15.4f, 3.2f, 0.8f); Wall(0.2f, 15.4f, 14.8f, 0.8f); Over(9.2f, 15.4f, 3.2f, 0.8f); Wall(14.8f, 15.4f, 8.0f, 0.8f);
            Wall(18.4f, -13.6f, 0.8f, 2.8f); Over(18.4f, -10.6f, 0.8f, 3.2f); Wall(18.4f, -5.6f, 0.8f, 6.8f); Over(18.4f, -0.6f, 0.8f, 3.2f); Wall(18.4f, 8.0f, 0.8f, 14.0f);
            // The turbine hall: three turbines, a gallery along the west and the north.
            foreach (float x in new[] { -8.6f, 3.0f, 14.6f }) { b.Cyl(x, 1.9f, 24.0f, 1.8f, 7.0f, Mat.Blue, ShapeFlags.None, 0, 90); b.Cyl(x - 2.4f, 1.9f, 24.0f, 2.1f, 0.5f, Mat.Yellow, ShapeFlags.None, 0, 90); b.Cyl(x + 2.4f, 1.9f, 24.0f, 2.1f, 0.5f, Mat.Yellow, ShapeFlags.None, 0, 90); b.Box(x, 0.3f, 24.0f, 6.0f, 0.6f, 3.0f, Mat.Dark); b.Cyl(x, 5.0f, 24.0f, 0.4f, 3.0f, Mat.Pipe); }
            b.Slab(-16.2f, 3.0f, 24.8f, 3.4f, 0.2f, 18.2f, Mat.Metal); b.Slab(-6.0f, 3.0f, 32.4f, 16.8f, 0.2f, 3.0f, Mat.Metal); foreach (float z in new[] { 18.4f, 24.8f, 30.6f }) b.Cyl(-14.8f, 1.4f, z, 0.16f, 2.8f, Mat.Yellow); b.Cyl(-3.4f, 1.4f, 31.2f, 0.16f, 2.8f, Mat.Yellow); b.Cyl(2.0f, 1.4f, 31.2f, 0.16f, 2.8f, Mat.Yellow);
            b.Crate(-13.4f, 0, 28.2f, 1.5f, 10); b.Crate(-1.0f, 0, 18.4f, 1.4f, -14); b.Crate(0.6f, 0, 18.0f, 1.1f, 24); b.Crate(3.6f, 0, 30.6f, 1.5f, 6); b.Box(16.2f, 0.7f, 30.0f, 3.6f, 1.4f, 0.8f, Mat.Hazard);
            foreach (float x in new[] { -12f, 0f, 12f }) { b.Box(x, 6.5f, 25, 0.5f, 0.5f, 18, Mat.Red); b.Lamp(x, 6.2f, 20, 2.6f, 90); b.Lamp(x, 6.2f, 29, 2.6f, 90); }
            // The loading wing: a belt that stopped, and containers stacked anyhow.
            b.Box(24.4f, 0.95f, -2.0f, 1.6f, 0.3f, 13.0f, Mat.Ink); foreach (float z in new[] { -7.6f, -2.0f, 3.6f }) b.Box(24.4f, 0.4f, z, 1.3f, 0.8f, 0.5f, Mat.Metal); b.Crate(24.4f, 1.1f, -5.0f, 0.9f, 10); b.Crate(24.4f, 1.1f, 1.4f, 0.9f, -20);
            void Can(float x, float y, float z, Mat m, float yaw) { b.Box(x, y + 1.25f, z, 2.6f, 2.5f, 6.0f, m, ShapeFlags.None, yaw); } Can(28.2f, 0, 13.0f, Mat.Red, 0); Can(22.0f, 0, 12.6f, Mat.Blue, 4); Can(25.6f, 0, 21.0f, Mat.Yellow, 84); Can(27.6f, 0, 29.6f, Mat.Blue, 0); Can(21.4f, 0, 28.8f, Mat.Red, -6); Can(28.2f, 2.5f, 14.2f, Mat.Yellow, 0); b.Crate(25.4f, 0, 16.4f, 1.3f, 14);
            foreach (float z in new[] { -10f, 0f, 10f, 20f, 30f }) b.Lamp(24.4f, 6.2f, z, 2.6f, 0);
            Lane(b, 0, -8.8f, 13.4f, -8.8f, 18.0f, 2); Lane(b, 0, 9.2f, 13.4f, 9.2f, 18.0f, 2); Lane(b, 0, -13.0f, 19.6f, 17.0f, 20.0f, 7); Lane(b, 0, -13.4f, 23.4f, -13.0f, 32.0f, 2); Lane(b, 0, -8.6f, 28.4f, 13.6f, 28.4f, 6); Lane(b, 0, -2.8f, 23.6f, 8.8f, 23.6f, 2); Lane(b, 0, 10.0f, 32.0f, 18.6f, 32.2f, 3); Lane(b, 0, -9.0f, 32.6f, 0, 32.6f, 3);
            Lane(b, 0, 19.0f, 24.0f, 18.8f, 27.0f, 2); Lane(b, 0, 16.6f, -10.6f, 20.6f, -10.6f, 2); Lane(b, 0, 16.6f, -0.6f, 20.6f, -0.6f, 2); Lane(b, 0, 21.4f, -13.4f, 21.2f, 7.4f, 6); Lane(b, 0, 27.4f, -8.6f, 27.6f, 8.0f, 5); Lane(b, 0, 24.4f, -11.0f, 26.6f, -13.6f, 2); Lane(b, 0, 24.6f, 6.6f, 25.0f, 13.6f, 3); Lane(b, 0, 22.0f, 17.6f, 28.6f, 17.8f, 3); Lane(b, 0, 20.6f, 22.6f, 24.4f, 24.4f, 2); Lane(b, 0, 24.6f, 28.0f, 24.4f, 32.6f, 2); Lane(b, 0, 28.8f, 24.4f, 28.8f, 24.4f, 1);
            Lane(b, 3.0f, -16.2f, 17.0f, -16.2f, 32.0f, 5); Lane(b, 3.0f, -11.4f, 32.4f, 1.0f, 32.4f, 4); Walks(b, -13.4f, 1.5f, 28.2f, 3.6f, 1.5f, 30.6f, 24.4f, 1.1f, -1.8f);
            Walks(b, 0, 0, -13.2f, 0, 0, -10.4f, 3.6f, 0, -10.4f, 4.8f, 0, -13.6f, 10.0f, 0, -13.2f, 13.6f, 0, -11.6f, 9.0f, 0, -7.0f, 4.8f, 0, -6.6f, 9.0f, 0, -6.9f, 14.0f, 0, -6.9f, 17.2f, 0, -6.8f, 17.4f, 0, -10.6f, 17.0f, 0, -3.0f, 11.6f, 0, -2.6f, 11.2f, 0, 1.6f, 13.0f, 0, 3.4f, 9.6f, 0, 4.6f, 9.8f, 0, 8.0f, 14.4f, 0, 8.2f,
                6.0f, 0, 6.6f, 5.0f, 0, 11.6f, 11.0f, 0, 13.2f, 16.0f, 0, 13.4f, 0, 0, 10.4f, 0, 0, 5.4f, 0, 0, 0, 0, 0, -5.6f, -4.6f, 0, -5.6f, -7.4f, 0, -5.2f, -11.4f, 0, -4.0f, -15.4f, 0, -5.0f, -15.4f, 0, -8.0f, -12.4f, 0, -10.0f, -10.4f, 0, -10.2f, -7.4f, 0, -10.2f, -4.0f, 0, -10.8f, -5.6f, 0, -13.2f,
                -11.4f, 0, 0.4f, -14.4f, 0, 1.6f, -10.8f, 0, 4.8f, -10.8f, 0, 8.4f, -15.8f, 0, 7.4f, -16.0f, 0, 12.8f, -9.6f, 0, 13.0f, -4.8f, 0, 11.8f, -6.0f, 0, 6.8f, -3.0f, 0, 5.4f, 3.0f, 0, 5.4f,
                0, 3.0f, -7.4f, 0, 3.0f, -2.0f, 0, 3.0f, 4.0f, 0, 3.0f, 9.4f, -5.0f, 3.0f, 12.4f, -10.0f, 3.0f, 12.4f, -14.2f, 3.0f, 12.0f, 5.0f, 3.0f, 12.4f, 10.0f, 3.0f, 12.4f, 16.0f, 3.0f, 12.4f);
            return map;
        }

        // ------------------------------------------------------------------------------------------------
        // OLD FORT: a keep with four gates and a walk along the top, broken walls all round it.
        // ------------------------------------------------------------------------------------------------
        private static MapDef OldFort()
        {
            var map = new MapDef { Name = NameOf("burn"), Theme = Themes.Find("burn"), WaterY = -13f }; var b = new MapBuilder(map); b.Section(0, 0, 0, 0);
            b.Island(0, 0, 8.5f, 59, 58); Ring(b, -28, 28, -19.4f, 36, 3.6f, 1.2f, Mat.Rock, Mat.Accent); map.Spawn = new Vector3(0, 0, -17.0f);

            // The keep: walls with a gate in each side, never in the middle, and a floor along the top of them.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * -5.6f, 1.35f, s * 7.6f, 4.8f, 2.7f, 0.8f, Mat.Rock); b.Box(s * 3.6f, 1.35f, s * 7.6f, 8.8f, 2.7f, 0.8f, Mat.Rock);
                b.Box(s * 7.6f, 1.35f, s * 5.4f, 0.8f, 2.7f, 5.2f, Mat.Rock); b.Box(s * 7.6f, 1.35f, s * -3.8f, 0.8f, 2.7f, 8.4f, Mat.Rock);
                b.Slab(0, 3.0f, s * 6.9f, 16.4f, 0.32f, 2.4f, Mat.Concrete); b.Slab(s * 7.0f, 3.0f, 0, 2.4f, 0.32f, 11.4f, Mat.Concrete);
                for (int k = 0; k < 6; k++) { b.Box(-6.9f + k * 2.76f, 3.3f, s * 7.9f, 1.1f, 0.6f, 0.4f, Mat.Rock); b.Box(s * 8.0f, 3.3f, -6.9f + k * 2.76f, 0.4f, 0.6f, 1.1f, Mat.Rock); }
                for (int t = -1; t <= 1; t += 2) { b.Cyl(s * 5.6f, 1.35f, t * 5.6f, 0.3f, 2.7f, Mat.Bone); }
            }
            b.Box(-3.6f, 0.55f, -3.0f, 1.8f, 1.1f, 1.8f, Mat.Rock, ShapeFlags.None, 20); b.Box(3.4f, 0.5f, -2.6f, 2.2f, 1.0f, 0.8f, Mat.Bone, ShapeFlags.None, -30); b.Cyl(2.8f, 1.9f, 3.2f, 0.4f, 3.8f, Mat.Bone); b.Cyl(-3.0f, 1.2f, 3.0f, 0.4f, 2.4f, Mat.Bone);
            b.Box(0, 4.4f, 0, 5.0f, 0.12f, 5.0f, Mat.Accent, ShapeFlags.SeeThrough, 45); foreach (float x in new[] { -3.3f, 3.3f }) b.Cyl(x, 3.0f, 0, 0.09f, 3.0f, Mat.Wood);

            // Broken walls and rocks, so nobody sees from one corner to the next.
            void Wall(float x, float z, float len, float yaw, float h) { b.Box(x, h * 0.5f, z, len, h, 0.9f, Mat.Rock, ShapeFlags.None, yaw); b.Box(x, h + 0.2f, z, len * 0.45f, 0.5f, 0.9f, Mat.Rock, ShapeFlags.None, yaw); }
            Wall(-13.2f, 5.0f, 5.4f, 0, 2.4f); Wall(13.4f, -5.2f, 5.6f, 0, 2.4f); Wall(-5.0f, -13.0f, 5.2f, 90, 2.2f); Wall(5.6f, 13.2f, 5.2f, 90, 2.4f); Wall(12.4f, 11.6f, 4.8f, 45, 2.2f); Wall(-12.4f, -11.0f, 4.8f, 45, 2.2f); Wall(-12.0f, 12.6f, 4.4f, -45, 2.0f); Wall(12.2f, -12.4f, 4.4f, -45, 2.0f);
            b.Boulder(5.2f, 0, -12.4f, 1.7f, 20); b.Boulder(-14.6f, 0, -2.0f, 1.6f, 70); b.Boulder(14.8f, 0, 3.6f, 1.8f, 130); b.Boulder(-4.6f, 0, 13.8f, 1.5f, 200); b.Cactus(-17.2f, 0, 8.6f, 1.2f); b.Cactus(17.0f, 0, -8.6f, 1.2f); b.Cactus(9.8f, 0, 17.4f, 1.0f); b.Cactus(-9.6f, 0, -17.2f, 1.0f);
            b.Crate(10.2f, 0, 1.6f, 1.2f, 12); b.Crate(-10.2f, 0, -1.6f, 1.2f, -8);

            b.Machine(0, 0, 1.0f, 180); b.Machine(-6.9f, 3.0f, 6.9f, 135); b.Machine(24.4f, 0, 24.4f, -135); b.Machine(-26.0f, 0, -10.0f, 90); b.Machine(0, 1.2f, 33.6f, 180);

            // North: the temple. Two rows of pillars, half of them down, and a floor one step up.
            b.Slab(0, 1.2f, 31.4f, 15.0f, 1.4f, 7.6f, Mat.Concrete); b.Slab(0, 0.6f, 26.6f, 8.0f, 0.8f, 2.2f, Mat.Rock);
            for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) { float h = (i * 2 + s) % 3 == 0 ? 1.6f : 4.6f, x = s * 6.2f, z = 28.8f + i * 1.9f; if (i < 2 || s > 0) { b.Cyl(x, 1.2f + h * 0.5f, z, 0.5f, h, Mat.Bone); } }
            b.Cyl(-9.6f, 0.5f, 24.6f, 0.5f, 5.0f, Mat.Bone, ShapeFlags.None, 0, 90); b.Cyl(9.8f, 0.5f, 25.4f, 0.5f, 4.0f, Mat.Bone, ShapeFlags.None, 90, 0); b.Box(-4.0f, 1.9f, 33.6f, 1.6f, 1.4f, 1.6f, Mat.Accent); b.Box(4.0f, 1.9f, 33.6f, 1.6f, 1.4f, 1.6f, Mat.Accent);
            // East: a tower that lost its roof. A door west and north, a floor to climb to.
            b.Box(26.4f, 2.6f, 4.0f, 0.8f, 5.2f, 8.0f, Mat.Rock); b.Box(23.2f, 2.6f, 0.2f, 6.0f, 5.2f, 0.8f, Mat.Rock); b.Box(20.4f, 2.0f, 1.8f, 0.8f, 4.0f, 2.6f, Mat.Rock); b.Box(20.4f, 2.0f, 6.8f, 0.8f, 4.0f, 2.0f, Mat.Rock); b.Box(25.4f, 1.6f, 8.0f, 1.4f, 3.2f, 0.8f, Mat.Rock); b.Box(21.0f, 1.6f, 8.0f, 1.8f, 3.2f, 0.8f, Mat.Rock); b.Slab(24.0f, 3.0f, 2.6f, 4.0f, 0.3f, 4.0f, Mat.Wood); b.Box(24.8f, 0.7f, 5.6f, 1.6f, 1.4f, 1.6f, Mat.Rock, ShapeFlags.None, 12);
            // West: the market, long shut.
            void Stall(float x, float z, Mat cloth) { foreach (float sx in new[] { -1.7f, 1.7f }) foreach (float sz in new[] { -1.1f, 1.1f }) b.Cyl(x + sx, 1.2f, z + sz, 0.09f, 2.4f, Mat.Wood); b.Box(x, 2.45f, z, 4.0f, 0.12f, 2.9f, cloth, ShapeFlags.None, 0, 6); b.Box(x, 0.5f, z + 0.5f, 3.0f, 1.0f, 0.9f, Mat.Wood); }
            Stall(-23.4f, 1.0f, Mat.Accent); Stall(-23.0f, 9.0f, Mat.Red); Stall(-23.6f, 17.0f, Mat.Blue); b.Cyl(-20.0f, 0.6f, 25.4f, 1.4f, 1.2f, Mat.Rock); b.Cyl(-20.0f, 1.18f, 25.4f, 1.1f, 0.06f, Mat.Ink); b.Crate(-26.0f, 0, 5.0f, 1.2f, 20); b.Crate(-20.4f, 0, 13.2f, 1.1f, -14);
            Wall(-13.4f, 21.4f, 5.6f, 0, 2.4f); Wall(12.4f, 21.0f, 5.6f, 0, 2.4f); Wall(-14.6f, 30.2f, 5.0f, 90, 2.4f); Wall(15.4f, 29.6f, 5.0f, 90, 2.4f); Wall(22.6f, -8.4f, 5.6f, 0, 2.4f); Wall(-22.2f, -5.4f, 5.0f, 0, 2.2f); Wall(23.0f, 16.0f, 5.2f, 0, 2.4f); b.Boulder(21.0f, 0, -14.6f, 1.8f, 50); b.Boulder(-22.4f, 0, -14.6f, 1.6f, 10); b.Boulder(4.4f, 0, 21.2f, 1.5f, 80); b.Boulder(-24.4f, 0, 31.2f, 1.9f, 140); b.Cactus(26.0f, 0, -3.4f, 1.1f); b.Cactus(20.4f, 0, 33.4f, 1.2f); b.Cactus(-4.6f, 0, 19.6f, 0.9f);
            Lane(b, 0, 18.2f, -16.6f, 25.8f, -16.8f, 3); Lane(b, 0, 18.6f, -11.6f, 26.0f, -11.0f, 3); Lane(b, 0, 18.0f, -5.4f, 25.4f, -5.0f, 3); Lane(b, 0, 18.4f, -1.4f, 24.0f, -1.6f, 2); Lane(b, 0, 18.4f, 4.6f, 23.0f, 5.0f, 2); Lane(b, 0, 23.0f, 6.6f, 23.0f, 11.4f, 3); Lane(b, 0, 18.2f, 9.6f, 18.4f, 23.4f, 4); Lane(b, 0, 25.8f, 11.0f, 26.2f, 19.6f, 3); Lane(b, 0, 22.0f, 19.4f, 22.0f, 23.0f, 2); Lane(b, 0, 19.0f, 27.4f, 25.4f, 30.6f, 3); Lane(b, 0, 17.6f, 33.4f, 9.4f, 33.8f, 3);
            Lane(b, 0, -18.4f, -16.8f, -26.0f, -16.4f, 3); Lane(b, 0, -19.4f, -12.0f, -24.0f, -12.4f, 2); Lane(b, 0, -20.0f, -8.2f, -25.6f, -7.6f, 2); Lane(b, 0, -20.0f, -2.6f, -26.2f, -2.4f, 3); Lane(b, 0, -20.4f, 4.6f, -20.4f, 9.6f, 2); Lane(b, 0, -23.2f, 5.0f, -23.2f, 13.2f, 2); Lane(b, 0, -26.4f, 9.4f, -26.4f, 27.6f, 5); Lane(b, 0, -20.4f, 17.0f, -21.0f, 21.6f, 2); Lane(b, 0, -22.4f, 28.0f, -17.2f, 28.4f, 2); Lane(b, 0, -20.4f, 33.0f, -9.6f, 33.8f, 4);
            Lane(b, 0, -17.4f, 19.0f, 17.4f, 18.6f, 9); Lane(b, 0, -16.6f, 24.0f, -13.0f, 24.2f, 2); Lane(b, 0, -5.8f, 23.4f, 13.4f, 23.4f, 5); Lane(b, 0, -11.4f, 27.4f, -11.0f, 31.0f, 2); Lane(b, 0, 11.8f, 27.4f, 11.6f, 31.0f, 2); Walks(b, 0, 0.6f, 26.6f, 0, 1.2f, 29.4f, -4.0f, 1.2f, 30.6f, 4.0f, 1.2f, 30.6f, 24.8f, 1.4f, 5.6f, 24.0f, 3.0f, 2.8f);
            Walks(b, 0, 0, -17.0f, 0, 0, -13.4f, 2.0f, 0, -10.2f, 1.9f, 0, -7.4f, 1.9f, 0, -4.6f, 0, 0, -3.0f, -5.4f, 0, -4.8f, -5.2f, 0, -1.0f, -5.0f, 0, 3.6f, -1.9f, 0, 5.0f, 0.4f, 0, 3.4f, 5.0f, 0, 5.0f, 5.0f, 0, 1.9f, 5.2f, 0, -4.8f, 7.6f, 0, 1.8f, 10.4f, 0, 3.4f, 10.6f, 0, -1.0f, 10.6f, 0, -7.4f, 7.0f, 0, -10.4f,
                9.2f, 0, -14.4f, 8.2f, 0, -17.0f, 14.6f, 0, -17.0f, 17.4f, 0, -13.0f, 14.4f, 0, -8.6f, 17.4f, 0, -5.0f, 17.4f, 0, -0.6f, 13.0f, 0, -1.6f, 17.4f, 0, 6.8f, 13.0f, 0, 7.0f, 17.4f, 0, 11.6f, 13.2f, 0, 16.0f, 9.4f, 0, 11.4f, 8.6f, 0, 14.6f, 3.0f, 0, 17.0f, 2.4f, 0, 12.6f, 0, 0, 10.2f, -1.9f, 0, 7.6f, -6.6f, 0, 10.4f, -7.6f, 0, 16.4f,
                -13.0f, 0, 16.8f, -10.0f, 0, 7.8f, -14.8f, 0, 8.4f, -17.4f, 0, 5.0f, -10.4f, 0, 3.0f, -14.0f, 0, 1.6f, -17.4f, 0, 1.0f, -10.4f, 0, -4.6f, -17.4f, 0, -5.6f, -14.0f, 0, -6.6f, -17.2f, 0, -11.4f, -9.0f, 0, -9.0f, -7.6f, 0, -1.9f, -7.4f, 0, -12.6f, -10.4f, 0, -14.6f, -6.6f, 0, -16.4f, -3.0f, 0, -11.0f,
                -6.8f, 3.0f, 3.0f, -6.8f, 3.0f, -2.0f, -6.6f, 3.0f, -6.6f, -2.0f, 3.0f, -6.6f, 3.0f, 3.0f, -6.6f, 6.6f, 3.0f, -6.6f, 6.8f, 3.0f, -2.0f, 6.8f, 3.0f, 3.0f, 6.6f, 3.0f, 6.6f, 2.0f, 3.0f, 6.6f, -2.6f, 3.0f, 6.6f);
            return map;
        }
    }
}
