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

        /// <summary>Four walls round a square, and the gate the monster comes out of.</summary>
        private static void Ring(MapBuilder b, float x, float z, float high, float thick, Mat m, Mat gate)
        {
            b.Box(0, high * 0.5f, z, x * 2 + thick, high, thick, m); b.Box(0, high * 0.5f, -z, x * 2 + thick, high, thick, m); b.Box(x, high * 0.5f, 0, thick, high, z * 2, m); b.Box(-x, high * 0.5f, 0, thick, high, z * 2, m);
            float g = -z + thick * 0.5f + 0.1f;
            b.Box(0, 1.5f, g, 3.0f, 3.0f, 0.2f, Mat.Ink); b.Box(-1.65f, 1.7f, g + 0.1f, 0.4f, 3.4f, 0.5f, gate); b.Box(1.65f, 1.7f, g + 0.1f, 0.4f, 3.4f, 0.5f, gate); b.Box(0, 3.3f, g + 0.1f, 3.9f, 0.5f, 0.6f, gate);
        }

        // ------------------------------------------------------------------------------------------------
        // WINDY FARM: a red barn with a loft, a windmill on a deck, a corn maze and a field of bales.
        // ------------------------------------------------------------------------------------------------
        private static MapDef WindyFarm()
        {
            var map = new MapDef { Name = NameOf("skies"), Theme = Themes.Find("skies"), WaterY = -13f }; var b = new MapBuilder(map); b.Section(0, 0, 0, 0);
            b.Island(0, 0, 0, 41, 41); Ring(b, 19.5f, 19.5f, 3.2f, 1.0f, Mat.Leaf, Mat.Wood); map.Spawn = new Vector3(0, 0, -17.2f);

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

            b.Machine(9.8f, 0.02f, 14.1f, 180); b.Machine(5.0f, 3.0f, 13.6f, 180); b.Machine(-14.4f, 2.3f, 14.2f, 90); b.Machine(18.0f, 0, -11.7f, -90); b.Machine(-18.1f, 0, -8.5f, 90);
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
            b.Slab(0, 0, 0, 38, 0.6f, 32, Mat.Tile); b.Slab(0, -0.6f, 0, 36, 1.6f, 30, Mat.Metal); b.Slab(0, -2.2f, 0, 20, 2.4f, 16, Mat.Rock); Ring(b, 18.4f, 15.4f, 6.4f, 0.8f, Mat.Concrete, Mat.Hazard); map.Spawn = new Vector3(0, 0, -13.2f);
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

            b.Machine(-15.6f, 0, -13.8f, 0); b.Machine(16.8f, 0, -13.4f, -45); b.Machine(0, 0, 14.0f, 180); b.Machine(-16.6f, 3.0f, 13.0f, 90); b.Machine(16.9f, 0, 9.6f, -90);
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
            b.Island(0, 0, 0, 41, 41); Ring(b, 19.4f, 19.4f, 3.6f, 1.2f, Mat.Rock, Mat.Accent); map.Spawn = new Vector3(0, 0, -17.0f);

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

            b.Machine(0, 0, 1.0f, 180); b.Machine(-6.9f, 3.0f, 6.9f, 135); b.Machine(17.2f, 0, 16.6f, -135); b.Machine(-17.2f, 0, -16.4f, 45); b.Machine(-17.4f, 0, 14.6f, 135);
            Walks(b, 0, 0, -17.0f, 0, 0, -13.4f, 2.0f, 0, -10.2f, 1.9f, 0, -7.4f, 1.9f, 0, -4.6f, 0, 0, -3.0f, -5.4f, 0, -4.8f, -5.2f, 0, -1.0f, -5.0f, 0, 3.6f, -1.9f, 0, 5.0f, 0.4f, 0, 3.4f, 5.0f, 0, 5.0f, 5.0f, 0, 1.9f, 5.2f, 0, -4.8f, 7.6f, 0, 1.8f, 10.4f, 0, 3.4f, 10.6f, 0, -1.0f, 10.6f, 0, -7.4f, 7.0f, 0, -10.4f,
                9.2f, 0, -14.4f, 8.2f, 0, -17.0f, 14.6f, 0, -17.0f, 17.4f, 0, -13.0f, 14.4f, 0, -8.6f, 17.4f, 0, -5.0f, 17.4f, 0, -0.6f, 13.0f, 0, -1.6f, 17.4f, 0, 6.8f, 13.0f, 0, 7.0f, 17.4f, 0, 11.6f, 13.2f, 0, 16.0f, 9.4f, 0, 11.4f, 8.6f, 0, 14.6f, 3.0f, 0, 17.0f, 2.4f, 0, 12.6f, 0, 0, 10.2f, -1.9f, 0, 7.6f, -6.6f, 0, 10.4f, -7.6f, 0, 16.4f,
                -13.0f, 0, 16.8f, -10.0f, 0, 7.8f, -14.8f, 0, 8.4f, -17.4f, 0, 5.0f, -10.4f, 0, 3.0f, -14.0f, 0, 1.6f, -17.4f, 0, 1.0f, -10.4f, 0, -4.6f, -17.4f, 0, -5.6f, -14.0f, 0, -6.6f, -17.2f, 0, -11.4f, -9.0f, 0, -9.0f, -7.6f, 0, -1.9f, -7.4f, 0, -12.6f, -10.4f, 0, -14.6f, -6.6f, 0, -16.4f, -3.0f, 0, -11.0f,
                -6.8f, 3.0f, 3.0f, -6.8f, 3.0f, -2.0f, -6.6f, 3.0f, -6.6f, -2.0f, 3.0f, -6.6f, 3.0f, 3.0f, -6.6f, 6.6f, 3.0f, -6.6f, 6.8f, 3.0f, -2.0f, 6.8f, 3.0f, 3.0f, 6.6f, 3.0f, 6.6f, 2.0f, 3.0f, 6.6f, -2.6f, 3.0f, 6.6f);
            return map;
        }
    }
}
