using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>What fills the hall. Every piece is there to be used: climbed, swung on, slid down, ridden or thrown.</summary>
    public static partial class Rooms
    {
        private const ShapeFlags Paint = ShapeFlags.Decor | ShapeFlags.NoInk;

        /// <summary>Where the loose parts for the hoop are kept.</summary>
        public static readonly Vector3 PartsBin = new Vector3(-12.6f, 0.42f, 4.7f);

        private static void Playground(MapBuilder b)
        {
            // Wood where you vote and where you change, and a mat in front of each map to stand on.
            b.Slab(0, 0.02f, -6.88f, 21.9f, 0.04f, 4.2f, Mat.Wood, Paint); b.Slab(0, 0.02f, 11.15f, 11.2f, 0.04f, 3.3f, Mat.Wood, Paint);
            for (int i = 0; i < 3; i++) { b.Cyl((i - 1) * 3.2f, 0.022f, 11.5f, 0.86f, 0.02f, Mat.Ink, Paint); b.Cyl((i - 1) * 3.2f, 0.036f, 11.5f, 0.78f, 0.04f, i == 0 ? Mat.Leaf : i == 1 ? Mat.Metal : Mat.Accent, Paint); }
            BigTree(b); Tower(b); Slide(b); Swings(b); Bin(b);
            // Trampolines: one throws you to the loft and the pipes, one to the ring outside.
            b.Slab(-7.6f, 0.18f, -0.9f, 2.6f, 0.18f, 2.6f, Mat.Bounce); b.Slab(-18.6f, 0.16f, 3.0f, 1.5f, 0.16f, 1.5f, Mat.Bounce);
        }

        /// <summary>It was here first. The clubhouse was built around it, and it goes out through the roof.</summary>
        private static void BigTree(MapBuilder b)
        {
            const float x = -7.0f, z = 3.4f;
            b.Cyl(x, 0.01f, z, 1.75f, 0.024f, Mat.Leaf, Paint);
            b.Cyl(x, 2.0f, z, 0.44f, 4.0f, Mat.Trunk); b.Cyl(x, 6.4f, z, 0.36f, 5.0f, Mat.Trunk);
            for (int i = 0; i < 5; i++) { float a = i * 72 + 20, r = a * 0.0174533f; b.Box(x + M.Sin(r) * 0.62f, 0.16f, z + M.Cos(r) * 0.62f, 0.3f, 0.36f, 0.95f, Mat.Trunk, ShapeFlags.None, a, 24); }
            // Branches as thick as a leg, going round and up like a staircase for apes.
            void Branch(float y, float yaw, float len, float up, float leaf)
            {
                Vector3 d = M.Rotate(M.Yaw(yaw), new Vector3(0, up, 1)); Vector3 c = new Vector3(x, y, z) + d * (len * 0.5f), e = new Vector3(x, y, z) + d * len;
                b.Box(c.X, c.Y, c.Z, 0.24f, 0.24f, len, Mat.Trunk, ShapeFlags.None, yaw, -M.Atan2(up, 1) / 0.0174533f);
                if (leaf > 0) { b.Ball(e.X, e.Y + 0.12f, e.Z, leaf, Mat.Leaf, ShapeFlags.SeeThrough); b.Ball(e.X + leaf * 0.6f, e.Y - 0.05f, e.Z - leaf * 0.3f, leaf * 0.66f, Mat.Leaf, ShapeFlags.SeeThrough); }
            }
            Branch(1.55f, 250, 1.9f, 0.18f, 0.42f); Branch(2.35f, 330, 1.8f, 0.2f, 0.5f); Branch(2.75f, 75, 1.5f, 0.25f, 0.4f); Branch(4.95f, 200, 2.0f, 0.12f, 0.55f); Branch(5.45f, 40, 1.8f, 0.25f, 0.5f);
            // The tree house: a deck round the trunk under the roof, reached by the branches or the pipes.
            b.Slab(x - 0.95f, 4.12f, z, 1.0f, 0.14f, 2.9f, Mat.Wood); b.Slab(x + 0.95f, 4.12f, z, 1.0f, 0.14f, 2.9f, Mat.Wood); b.Slab(x, 4.12f, z - 0.95f, 0.9f, 0.14f, 1.0f, Mat.Wood); b.Slab(x, 4.12f, z + 0.95f, 0.9f, 0.14f, 1.0f, Mat.Wood);
            for (int i = 0; i < 4; i++) b.Box(x + (i % 2 * 2 - 1) * 0.6f, 3.72f, z + (i / 2 * 2 - 1) * 0.6f, 0.13f, 0.95f, 0.13f, Mat.Trunk, ShapeFlags.None, 0, (i / 2 * 2 - 1) * 32, (i % 2 * 2 - 1) * -32);
            b.Box(x - 1.4f, 4.5f, z, 0.1f, 0.1f, 2.9f, Mat.Yellow); b.Box(x - 1.4f, 4.3f, z - 1.35f, 0.1f, 0.4f, 0.1f, Mat.Yellow); b.Box(x - 1.4f, 4.3f, z + 1.35f, 0.1f, 0.4f, 0.1f, Mat.Yellow);
            // The top of it, above the roof.
            b.Ball(x, 10.4f, z, 2.3f, Mat.Leaf, ShapeFlags.SeeThrough); b.Ball(x + 1.7f, 9.6f, z + 0.9f, 1.6f, Mat.Leaf, ShapeFlags.SeeThrough); b.Ball(x - 1.6f, 9.7f, z - 1.0f, 1.7f, Mat.Leaf, ShapeFlags.SeeThrough); b.Ball(x + 0.4f, 9.4f, z - 1.9f, 1.4f, Mat.Leaf, ShapeFlags.SeeThrough);
        }

        /// <summary>Blocks going round and up to the pipes, each one a jump from the last.</summary>
        private static void Tower(MapBuilder b)
        {
            b.Box(6.0f, 0.45f, 1.3f, 1.6f, 0.9f, 1.5f, Mat.Red, ShapeFlags.None, 8); b.Box(7.7f, 0.95f, 2.4f, 1.5f, 1.9f, 1.5f, Mat.Blue, ShapeFlags.None, -10);
            b.Box(6.7f, 2.75f, 4.0f, 1.5f, 0.3f, 1.4f, Mat.Yellow, ShapeFlags.None, 14); b.Cyl(6.7f, 1.3f, 4.0f, 0.13f, 2.6f, Mat.Dark); b.Box(5.3f, 3.6f, 4.7f, 1.2f, 0.24f, 1.2f, Mat.Pipe, ShapeFlags.None, 5);
            // Rungs from the top of it across to the tree.
            for (int i = 0; i < 9; i++) b.PipeAlong(3.5f - i * 1.05f, 4.0f, 4.4f, 0.07f, 1.5f, i % 2 == 0 ? Mat.Red : Mat.White);
            for (int s = -1; s <= 1; s += 2) b.PipeAcross(-0.55f, 4.0f, 4.4f + s * 0.75f, 0.06f, 9.9f, Mat.Yellow);
        }

        /// <summary>From the loft to the floor in one second. Ice, so it really is slippery.</summary>
        private static void Slide(MapBuilder b)
        {
            const float x = 6.3f; const float top = LoftY, z0 = -4.75f, z1 = -0.75f; float len = M.Sqrt((z1 - z0) * (z1 - z0) + (top - 0.12f) * (top - 0.12f)), tilt = M.Atan2(top - 0.12f, z1 - z0) / 0.0174533f, y = (top + 0.12f) * 0.5f, z = (z0 + z1) * 0.5f;
            b.Box(x, y - 0.12f, z, 1.36f, 0.16f, len, Mat.Ice, ShapeFlags.None, 0, tilt);
            for (int s = -1; s <= 1; s += 2) b.Box(x + s * 0.75f, y, z, 0.14f, 0.46f, len + 0.1f, Mat.Red, ShapeFlags.None, 0, tilt);
            b.Slab(x, 0.14f, -0.3f, 1.64f, 0.14f, 1.0f, Mat.Blue); b.Cyl(x - 0.55f, 0.95f, -2.5f, 0.09f, 1.9f, Mat.Yellow); b.Cyl(x + 0.55f, 0.95f, -2.5f, 0.09f, 1.9f, Mat.Yellow);
        }

        /// <summary>Tyres and ropes to swing on, and a platform that never stops going up and down the hall.</summary>
        private static void Swings(MapBuilder b)
        {
            foreach (Vector3 p in new[] { new Vector3(3.3f, 2.6f, 0.6f), new Vector3(-3.4f, 2.7f, -1.0f), new Vector3(8.8f, 2.8f, 5.6f) })
            {
                b.Cyl(p.X, (p.Y + 7.4f) * 0.5f, p.Z, 0.05f, 7.4f - p.Y, Mat.Wood); b.Cyl(p.X, p.Y - 0.3f, p.Z, 0.42f, 0.26f, Mat.Ink, ShapeFlags.None, 0, 90); b.Cyl(p.X, p.Y - 0.3f, p.Z, 0.2f, 0.28f, Mat.Metal, ShapeFlags.None, 0, 90);
            }
            foreach (Vector3 p in new[] { new Vector3(-9.6f, 1.2f, 5.6f), new Vector3(9.4f, 1.2f, 0.4f), new Vector3(0, 2.3f, -4.4f) }) { b.Cyl(p.X, (p.Y + 7.4f) * 0.5f, p.Z, 0.06f, 7.4f - p.Y, Mat.Bone); for (float y = p.Y; y < 7.2f; y += 0.62f) b.Ball(p.X, y, p.Z, 0.13f, Mat.Bone); }
            int ride = b.Mover(0, 0, 10.0f, 13, 0);
            b.Box(9.6f, 4.55f, -2.9f, 1.4f, 0.16f, 1.5f, Mat.Hazard, ShapeFlags.None, 0, 0, 0, ride); b.Box(9.6f, 6.0f, -2.9f, 0.08f, 2.8f, 0.08f, Mat.Dark, ShapeFlags.None, 0, 0, 0, ride); b.Box(9.6f, 7.2f, -2.9f, 0.6f, 0.2f, 0.5f, Mat.Yellow, ShapeFlags.None, 0, 0, 0, ride);
        }

        /// <summary>A bin of loose arms and heads, so there is always something to throw at the hoop. And the net.</summary>
        private static void Bin(MapBuilder b)
        {
            Vector3 p = PartsBin;
            b.Box(p.X, 0.12f, p.Z, 1.3f, 0.12f, 0.9f, Mat.Metal); b.Box(p.X, 0.3f, p.Z - 0.42f, 1.3f, 0.5f, 0.08f, Mat.Hazard); b.Box(p.X, 0.3f, p.Z + 0.42f, 1.3f, 0.5f, 0.08f, Mat.Hazard); b.Box(p.X - 0.62f, 0.3f, p.Z, 0.08f, 0.49f, 0.76f, Mat.Hazard); b.Box(p.X + 0.62f, 0.3f, p.Z, 0.08f, 0.49f, 0.76f, Mat.Hazard);
            b.Slab(p.X, 0.196f, p.Z, 0.9f, 0.012f, 0.5f, Mat.Gore, Paint, 8);
            b.Spot(SpotKind.Bin, p.X, p.Y, p.Z, 0.7f);
            for (int i = 0; i < 8; i++) { float a = i * 0.7854f; b.Box(Hoop.X + M.Cos(a) * 0.4f, Hoop.Y - 0.26f, Hoop.Z + M.Sin(a) * 0.4f, 0.03f, 0.5f, 0.03f, Mat.White, Paint, 0, M.Sin(a) * 18, -M.Cos(a) * 18); }
        }
    }
}
