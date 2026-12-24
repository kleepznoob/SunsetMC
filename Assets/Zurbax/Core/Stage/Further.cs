using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>The far half of each stage: six more sections, bigger than the ones before. Placed by hand, block by block, like the rest.</summary>
    public static partial class Stages
    {
        // ------------------------------------------------------------------------------------------------
        // BLUE SKIES
        // ------------------------------------------------------------------------------------------------

        /// <summary>A cloud you can stand on. Some have a springy middle.</summary>
        private static void Puff(MapBuilder b, float x, float top, float z, float w, bool springy = false)
        {
            b.Slab(x, top, z, w, 0.5f, w * 0.9f, Mat.White); const ShapeFlags f = ShapeFlags.Decor; if (springy) b.Slab(x, top + 0.14f, z, 2.8f, 0.4f, 2.8f, Mat.Bounce);
            b.Ball(x, top - w * 0.42f, z, w * 0.36f, Mat.White, f); b.Ball(x - w * 0.36f, top - w * 0.33f, z + 0.3f, w * 0.27f, Mat.White, f); b.Ball(x + w * 0.38f, top - w * 0.35f, z - 0.2f, w * 0.29f, Mat.White, f);
        }

        private static void Hut(MapBuilder b, float x, float z, float w, float d, float h, Mat wall, Mat roof, float yaw)
        {
            Quaternion q = M.Yaw(yaw); void Part(float px, float py, float pz, float sx, float sy, float sz, Mat m, float roll = 0, ShapeFlags f = ShapeFlags.None) { Vector3 o = M.Rotate(q, new Vector3(px, 0, pz)); b.Box(x + o.X, py, z + o.Z, sx, sy, sz, m, f, yaw, 0, roll); }
            Part(0, h * 0.5f, 0, w, h, d, wall); float half = w * 0.5f; Part(-half * 0.5f, h + half * 0.27f, 0, half * 1.32f, 0.3f, d + 0.9f, roof, 28); Part(half * 0.5f, h + half * 0.27f, 0, half * 1.32f, 0.3f, d + 0.9f, roof, -28);
            Part(0, 1.0f, -d * 0.5f - 0.04f, 1.2f, 2.0f, 0.12f, Mat.Dark, 0, ShapeFlags.Decor); Part(w * 0.32f, 1.6f, -d * 0.5f - 0.04f, 0.8f, 0.8f, 0.1f, Mat.Glass, 0, ShapeFlags.Decor);
        }

        private static void FarSkies(MapBuilder b)
        {
            // 9. The sky ship. Somebody parked it here and never came back. Its crow's nest is a long way up.
            b.After(0, 3.0f, 33.0f, 0);
            b.Box(0, 0.42f, 1.9f, 1.8f, 0.16f, 4.9f, Mat.Trunk, ShapeFlags.None, 0, -4);
            b.Slab(0, 0.6f, 17, 9, 0.4f, 26, Mat.Wood); b.Box(0, -1.0f, 17, 8.2f, 2.5f, 24.6f, Mat.Trunk); b.Box(0, -2.9f, 17, 5.4f, 1.6f, 20, Mat.Trunk); b.Box(0, -3.9f, 17, 0.8f, 0.8f, 18, Mat.Dark);
            for (int s = -1; s <= 1; s += 2) { b.Box(s * 4.35f, 1.05f, 17, 0.3f, 1.0f, 25.6f, Mat.Wood); b.Box(s * 3.0f, 1.05f, 29.8f, 2.6f, 1.0f, 0.3f, Mat.Wood); foreach (float z in new[] { 5.5f, 28.5f }) b.Cyl(s * 3.9f, 11, z, 0.05f, 20, Mat.Dark, ShapeFlags.Decor); }
            b.Box(0, 2.2f, 13, 4.4f, 3.3f, 5.0f, Mat.Red); b.Slab(0, 4.1f, 13, 5.2f, 0.3f, 5.8f, Mat.Wood); b.Box(-0.9f, 1.6f, 10.46f, 1.2f, 1.9f, 0.1f, Mat.Dark, ShapeFlags.Decor); b.Box(-2.24f, 2.4f, 13, 0.1f, 0.9f, 2.4f, Mat.Glass, ShapeFlags.Decor);
            b.Crate(1.4f, 0.6f, 8.5f, 1.9f, 6); b.Cyl(0, 8.6f, 20, 0.32f, 16, Mat.Trunk); b.Box(0, 5.6f, 20, 7.0f, 0.3f, 1.3f, Mat.Wood); b.Box(0, 7.4f, 20.6f, 1.3f, 0.3f, 6.4f, Mat.Wood); b.Slab(0, 9.2f, 20, 2.8f, 0.25f, 2.8f, Mat.Wood);
            b.Box(0, 13.4f, 20.6f, 5.6f, 4.0f, 0.08f, Mat.White, ShapeFlags.Decor); b.Ball(0, 24, 17, 6.4f, Mat.Accent, ShapeFlags.Decor); b.Ball(0, 23, 7.5f, 4.6f, Mat.Red, ShapeFlags.Decor); b.Ball(0, 23, 26.5f, 4.6f, Mat.Yellow, ShapeFlags.Decor);
            b.Spot(SpotKind.Bomb, 2.9f, 1.1f, 23.0f, 0.42f); b.Crate(2.6f, 0.6f, 26.0f, 1.2f, 30); b.Cyl(-2.9f, 1.1f, 26.4f, 0.55f, 1.0f, Mat.Trunk);
            b.Path(0, 0.43f, 1.8f); b.Path(0, 0.6f, 6.2f); b.Path(-3.3f, 0.6f, 10.0f); b.Path(-3.3f, 0.6f, 16.0f); b.Path(0, 0.6f, 23.5f); b.Path(0, 0.6f, 28.6f);
            b.ScrapLine(-3.3f, 1.3f, 10.5f, -3.3f, 1.3f, 15.5f, 4); b.ScrapLine(0, 1.3f, 23.0f, 0, 1.3f, 28.0f, 3); b.Spot(SpotKind.ScrapBag, -1.2f, 4.8f, 13, 0.5f);
            b.Skull(0.9f, 9.2f, 20.6f, 1.0f, 0.6f, 5.6f, 1.4f, 2.5f, 8.5f, 1.2f, 4.1f, 11.6f, 1.6f, 4.1f, 15.2f, 2.4f, 5.75f, 20, 0, 7.55f, 22.9f);

            // 10. The cloud field. Soft, white, and nothing at all underneath.
            b.After(0, 0.6f, 30.2f, 0);
            Puff(b, 0, 0, 5.0f, 4.8f); Puff(b, -1.8f, 0, 11.4f, 4.8f); Puff(b, 1.2f, 0.8f, 17.8f, 4.8f); Puff(b, -1.2f, 1.0f, 24.2f, 4.8f); Puff(b, 0, 2.0f, 31.2f, 5.2f);
            Puff(b, 7.8f, 0.4f, 9.0f, 3.8f, true); Puff(b, -9.5f, 1.0f, 15.0f, 4.4f, true); Puff(b, -9.0f, 2.8f, 22.4f, 4.0f); Puff(b, 7.8f, 2.6f, 20.8f, 3.8f); Puff(b, 10.6f, 4.6f, 26.2f, 3.6f); Puff(b, 14.8f, 6.6f, 22.6f, 3.6f); Puff(b, 13.6f, 8.6f, 17.4f, 3.8f);
            b.Path(0, 0, 5.0f); b.Path(-1.8f, 0, 11.4f); b.Path(1.2f, 0.8f, 17.8f); b.Path(-1.2f, 1.0f, 24.2f); b.Path(0, 2.0f, 31.2f);
            b.ScrapArc(0, 0.9f, 5.6f, -1.8f, 0.9f, 10.8f, 1.1f, 3); b.ScrapArc(-1.8f, 0.9f, 12.0f, 1.2f, 1.7f, 17.2f, 1.6f, 3); b.ScrapArc(1.2f, 1.7f, 18.4f, -1.2f, 1.9f, 23.6f, 1.1f, 3); b.ScrapArc(-1.2f, 1.9f, 24.8f, 0, 2.9f, 30.6f, 1.6f, 3);
            b.Spot(SpotKind.ScrapBag, -9.0f, 3.5f, 22.4f, 0.5f);
            b.Skull(13.6f, 8.6f, 17.0f, 1.4f, 0.8f, 17.8f, 7.8f, 2.6f, 20.8f, 10.6f, 4.6f, 26.2f, 14.8f, 6.6f, 22.6f);

            // 11. The village, on the biggest island of them all. Nobody home. The track turns right here.
            b.After(0, 2.2f, 35.4f, 90);
            b.Island(-16.5f, 0, 0, 33, 30);
            Hut(b, -8.5f, -9.6f, 5.6f, 5.0f, 3.0f, Mat.White, Mat.Red, 180); Hut(b, -17.5f, -10.4f, 6.4f, 5.0f, 3.4f, Mat.Wood, Mat.Accent, 180); Hut(b, -27.0f, -9.0f, 5.6f, 5.4f, 3.0f, Mat.White, Mat.Blue, 215); Hut(b, -6.6f, 9.4f, 5.4f, 5.4f, 2.8f, Mat.Wood, Mat.Red, 0); Hut(b, -26.6f, 9.6f, 6.0f, 5.0f, 3.2f, Mat.White, Mat.Accent, -30);
            b.Cyl(-16.5f, 0.5f, 0.6f, 1.3f, 1.0f, Mat.Rock); b.Cyl(-17.6f, 1.4f, 0.6f, 0.12f, 2.8f, Mat.Trunk); b.Cyl(-15.4f, 1.4f, 0.6f, 0.12f, 2.8f, Mat.Trunk); b.Slab(-16.5f, 3.0f, 0.6f, 3.4f, 0.25f, 2.6f, Mat.Red);
            // The bell tower.
            for (int s = -1; s <= 1; s += 2) for (int t = -1; t <= 1; t += 2) b.Cyl(-30.0f + s * 2.0f, 4.9f, t * 2.0f - 0.4f, 0.18f, 9.8f, Mat.Trunk);
            b.Slab(-31.0f, 2.2f, -0.4f, 2.2f, 0.25f, 4.4f, Mat.Wood); b.Slab(-29.0f, 4.4f, -0.4f, 2.2f, 0.25f, 4.4f, Mat.Wood); b.Slab(-31.0f, 6.6f, -0.4f, 2.2f, 0.25f, 4.4f, Mat.Wood); b.Slab(-30, 10.0f, -0.4f, 5.2f, 0.3f, 5.2f, Mat.Red); b.Ball(-29.2f, 9.0f, -0.4f, 0.75f, Mat.Yellow); b.Spot(SpotKind.ScrapBag, -31.0f, 7.4f, 0.8f, 0.5f);
            // A stall, and what is left of the fruit.
            foreach (float x in new[] { -13.4f, -10.2f }) foreach (float z in new[] { 5.2f, 7.4f }) b.Cyl(x, 1.2f, z, 0.08f, 2.4f, Mat.Wood); b.Slab(-11.8f, 2.55f, 6.3f, 4.0f, 0.15f, 3.0f, Mat.Accent); b.Box(-11.8f, 0.5f, 6.3f, 3.0f, 1.0f, 1.1f, Mat.Wood); b.Crate(-22.4f, 0, 10.4f, 1.1f, 20); b.Crate(-2.6f, 0, -4.6f, 1.2f, 40);
            b.Tree(-2.8f, 0, 5.6f, 0.9f); b.Tree(-22.5f, 0, -12.4f, 1.0f); b.Tree(-30.6f, 0, 6.0f, 0.9f); b.Fence(-3.4f, 0, 13.6f, 5.0f, 0); b.Flower(-9.4f, 0, 1.6f); b.Flower(-23.0f, 0, 5.4f); b.Flower(-13.0f, 0, 11.0f); b.Boulder(-31.0f, 0, -5.4f, 1.3f, 40);
            b.Beacon(-13.4f, 0, -4.0f); b.Path(-1.4f, 0, 0); b.Path(-6.0f, 0, -1.4f); b.Path(-13.0f, 0, -4.0f); b.Path(-19.4f, 0, -3.6f); b.Path(-21.0f, 0, 1.6f); b.Path(-18.4f, 0, 7.4f); b.Path(-16.5f, 0, 13.6f);
            b.ScrapLine(-5.0f, 0.7f, -1.2f, -10.4f, 0.7f, -3.2f, 3); b.ScrapLine(-20.8f, 0.7f, 2.4f, -17.4f, 0.7f, 10.6f, 4);

            // 12. The long bridge. Forty metres of plank and rope, and some of it is still there.
            b.After(-16.5f, 0, 15.2f, 0);
            for (int s = -1; s <= 1; s += 2) { b.Box(s * 1.5f, 1.4f, 0.2f, 0.36f, 4.0f, 0.36f, Mat.Trunk); b.Box(s * 1.5f, 1.8f, 41.4f, 0.36f, 4.4f, 0.36f, Mat.Trunk); }
            for (int i = 0; i < 32; i++)
            {
                float t = i / 31f, y = 0.4f * t - 2.4f * 4 * t * (1 - t), z = 1.2f + i * 1.28f; if (i == 9 || i == 22 || i == 23 || i > 14 && i < 18) continue;
                if (i % 6 == 4) b.Crumble(0, y, z, 2.3f, 0.95f); else b.Slab(0, y, z, 2.3f, 0.16f, 0.95f, Mat.Wood, ShapeFlags.None, i * 37 % 7 - 3);
                if (i % 2 == 0) for (int s = -1; s <= 1; s += 2) { b.Cyl(s * 1.25f, y + 0.5f, z, 0.03f, 1.0f, Mat.Dark, ShapeFlags.Decor); b.Box(s * 1.25f, y + 0.98f, z + 0.6f, 0.05f, 0.05f, 2.7f, Mat.Dark, ShapeFlags.Decor); }
            }
            b.Column(0, -1.95f, 21.7f, 2.4f, 14, Mat.Rock); b.Tree(1.5f, -1.95f, 22.6f, 0.45f); b.Slab(3.4f, -4.4f, 21.6f, 2.4f, 0.5f, 2.4f, Mat.Rock); b.Slab(2.4f, -5.6f, 26.0f, 2.6f, 0.5f, 2.4f, Mat.Rock); b.Slab(-2.4f, -6.8f, 25.8f, 3.0f, 0.5f, 2.6f, Mat.Rock);
            for (int i = 0; i < 32; i += 3) { if (i > 14 && i < 18 || i == 9) continue; float t = i / 31f; b.Path(0, 0.4f * t - 2.4f * 4 * t * (1 - t), 1.2f + i * 1.28f); if (i == 12) b.Path(-0.4f, -1.95f, 21.4f); }
            b.ScrapLine(0, -0.4f, 6.4f, 0, -1.4f, 14.0f, 4); b.ScrapLine(0, -1.4f, 26.6f, 0, 0, 36.0f, 4);
            b.Skull(-2.8f, -6.8f, 25.8f, -0.4f, -1.95f, 21.4f, 3.4f, -4.4f, 21.6f, 2.4f, -5.6f, 26.0f);

            // 13. The giant's garden. Everything here is bigger than you, so climb it.
            b.After(0, 0.4f, 41.6f, 0);
            b.Island(0, 0, 14, 30, 27);
            void Pot(float x, float top, float z, float r) { b.Cyl(x, top * 0.5f, z, r, top, Mat.Accent); b.Cyl(x, top - 0.3f, z, r * 1.12f, 0.6f, Mat.Accent); b.Cyl(x, top + 0.02f, z, r * 0.9f, 0.1f, Mat.Dirt); }
            void Shroom(float x, float top, float z, float r, Mat cap) { b.Cyl(x, top * 0.5f - 0.3f, z, r * 0.3f, top - 0.5f, Mat.White); b.Cyl(x, top - 0.4f, z, r, 0.8f, cap); b.Cyl(x, top - 0.9f, z, r * 0.75f, 0.4f, Mat.White); }
            void Daisy(float x, float z, float h, Mat m) { b.Cyl(x, h * 0.5f, z, 0.22f, h, Mat.Leaf); for (int i = 0; i < 6; i++) b.Ball(x + M.Sin(i * 1.047f) * 1.1f, h + 0.2f, z + M.Cos(i * 1.047f) * 1.1f, 0.75f, m, ShapeFlags.Decor); b.Ball(x, h + 0.4f, z, 0.8f, Mat.Yellow, ShapeFlags.Decor); }
            Pot(-4.2f, 1.7f, 7.6f, 2.2f); Pot(1.4f, 3.4f, 11.2f, 2.1f); Shroom(5.4f, 5.2f, 15.6f, 2.3f, Mat.Red); Shroom(0, 6.9f, 19.2f, 2.4f, Mat.Accent); Shroom(-3.6f, 8.4f, 24.0f, 2.4f, Mat.Red);
            Daisy(-10.5f, 6.0f, 6.5f, Mat.White); Daisy(9.8f, 6.4f, 5.0f, Mat.Red); Daisy(-8.6f, 18.4f, 9.0f, Mat.Accent); Daisy(11.0f, 22.0f, 7.5f, Mat.White); Shroom(-11.4f, 2.4f, 13.4f, 1.8f, Mat.Red); Shroom(10.6f, 3.0f, 13.0f, 1.9f, Mat.Yellow);
            b.Cyl(8.8f, 1.9f, 23.0f, 2.0f, 3.8f, Mat.Blue); b.Cyl(5.9f, 2.4f, 22.2f, 0.3f, 3.6f, Mat.Blue, ShapeFlags.None, 0, 50); b.Flower(-7.0f, 0, 4.0f); b.Flower(3.6f, 0, 5.0f); b.Flower(-1.6f, 0, 14.6f); b.Spot(SpotKind.ScrapBag, 10.6f, 3.8f, 13.0f, 0.5f);
            b.Path(0, 0, 2.4f); b.Path(-4.0f, 1.77f, 7.4f); b.Path(1.4f, 3.47f, 11.2f); b.Path(5.2f, 5.2f, 15.6f); b.Path(0, 6.9f, 19.2f); b.Path(-3.6f, 8.4f, 24.0f);
            b.ScrapArc(-3.6f, 2.5f, 8.2f, 0.8f, 4.2f, 10.8f, 0.9f, 3); b.ScrapArc(2.0f, 4.2f, 11.8f, 4.8f, 6.0f, 15.0f, 0.9f, 3); b.ScrapArc(4.6f, 6.0f, 16.2f, 0.6f, 7.7f, 18.8f, 0.9f, 3);

            // 14. The old castle. In at the gate, out at the back, unless you want what is on the roof.
            b.After(-3.6f, 8.4f, 27.4f, 0);
            b.Island(0, 0, 17, 32, 33);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * 8.6f, 2.1f, 4.4f, 11.2f, 4.6f, 1.2f, Mat.Rock); b.Box(s * 14.2f, 1.9f, 18.4f, 1.2f, 4.2f, 24.0f, Mat.Rock); b.Box(s * 8.8f, 1.3f, 31.2f, 11.0f, 3.0f, 1.2f, Mat.Rock); b.Cyl(s * 14.2f, 3.1f, 4.4f, 2.1f, 6.6f, Mat.Concrete); b.Cyl(s * 14.2f, 6.7f, 4.4f, 2.4f, 0.8f, Mat.Red);
                for (int i = 0; i < 4; i++) b.Box(s * (4.4f + i * 2.5f), 4.75f, 4.4f, 1.1f, 0.9f, 1.0f, Mat.Rock); for (int i = 0; i < 6; i++) b.Box(s * 14.2f, 4.35f, 9.0f + i * 4.0f, 1.0f, 0.9f, 1.2f, Mat.Rock);
            }
            b.Box(0, 5.0f, 4.4f, 6.4f, 1.2f, 1.4f, Mat.Rock); b.Box(0, 3.9f, 4.4f, 4.4f, 1.2f, 0.2f, Mat.Dark, ShapeFlags.Decor);
            b.Box(-6.4f, 3.45f, 18.4f, 8.0f, 7.1f, 8.0f, Mat.Concrete); b.Box(-8.6f, 8.2f, 16.6f, 3.4f, 2.6f, 3.4f, Mat.Rock); b.Cyl(-8.6f, 11.4f, 16.6f, 0.07f, 4.0f, Mat.Trunk); b.Box(-7.7f, 12.8f, 16.6f, 1.7f, 1.0f, 0.06f, Mat.Red, ShapeFlags.Decor); b.Box(-2.36f, 1.2f, 17.0f, 0.12f, 2.4f, 1.6f, Mat.Dark, ShapeFlags.Decor);
            b.Slab(-0.9f, 1.8f, 14.6f, 2.8f, 1.9f, 2.6f, Mat.Rock); b.Slab(-0.9f, 3.5f, 17.9f, 2.8f, 0.5f, 2.6f, Mat.Rock); b.Slab(-0.9f, 5.2f, 21.2f, 2.8f, 0.5f, 2.6f, Mat.Rock); b.Crate(-6.1f, 7.0f, 17.8f, 1.2f, 0);
            b.Beacon(6.4f, 0, 12.6f); b.Tree(10.2f, 0, 20.4f, 1.2f); b.Tree(10.6f, 0, 8.6f, 0.9f); b.Boulder(9.0f, 0, 26.4f, 1.6f, 60); b.Crate(-11.4f, 0, 9.0f, 1.4f, 12); b.Crate(-9.8f, 0, 8.6f, 1.1f, -20); b.Flower(3.4f, 0, 20.6f); b.Flower(6.6f, 0, 23.4f); b.Spot(SpotKind.Bomb, 1.6f, 0.5f, 26.0f, 0.42f); b.Fence(6.0f, 0, 29.0f, 6.4f, 0);
            b.Path(0, 0, 2.2f); b.Path(0, 0, 7.4f); b.Path(5.6f, 0, 12.4f); b.Path(5.6f, 0, 18.4f); b.Path(2.4f, 0, 23.4f); b.Path(0, 0, 32.2f);
            b.ScrapLine(1.0f, 0.7f, 8.2f, 4.6f, 0.7f, 11.6f, 3); b.ScrapLine(5.4f, 0.7f, 18.8f, 2.6f, 0.7f, 23.0f, 3); b.Spot(SpotKind.ScrapBag, -4.0f, 7.8f, 20.6f, 0.5f);
            b.Skull(-8.2f, 9.5f, 15.8f, 2.4f, 0, 14.0f, -0.9f, 1.8f, 14.6f, -0.9f, 3.5f, 17.9f, -0.9f, 5.2f, 21.2f, -4.2f, 7.0f, 20.4f, -6.1f, 8.2f, 17.8f);
            b.After(0, 0, 33.8f, 0);
        }

        // ------------------------------------------------------------------------------------------------
        // RUSTWORKS
        // ------------------------------------------------------------------------------------------------
        private static void FarRust(MapBuilder b)
        {
            // 9. The train yard. Wagons nobody came back for, and one lying across the way.
            b.After(0, 0.8f, 22.0f, 0);
            Hall(b, 0, 42, 25, 9); Doorway(b, 0.3f, 25, 9, 5.4f, 4.2f);
            void Wagon(float x, float z, Mat m, float yaw = 0) { b.Box(x, 1.9f, z, 3.0f, 2.5f, 8.4f, m, ShapeFlags.None, yaw); b.Box(x, 0.35f, z, 2.3f, 0.7f, 7.4f, Mat.Dark, ShapeFlags.None, yaw); b.Box(x, 3.2f, z, 2.2f, 0.2f, 7.8f, Mat.Dark, ShapeFlags.None, yaw); }
            Wagon(-7.0f, 8.0f, Mat.Red); Wagon(-7.0f, 17.6f, Mat.Blue); Wagon(-7.0f, 27.4f, Mat.Red); Wagon(6.6f, 12.0f, Mat.Blue); Wagon(6.6f, 30.0f, Mat.Red); Wagon(0.6f, 20.6f, Mat.Pipe, 82);
            foreach (float x in new[] { -7.8f, -6.2f, 5.8f, 7.4f }) b.Box(x, 0.05f, 21, 0.14f, 0.14f, 40, Mat.Metal);
            b.Crate(0.4f, 0, 17.2f, 1.6f, 10); b.Crate(2.2f, 0, 16.6f, 1.1f, -20); b.Crate(-1.4f, 0, 24.6f, 1.5f, 35); b.Cyl(10.6f, 1.0f, 20.0f, 0.8f, 2.0f, Mat.Red); b.Cyl(10.8f, 0.8f, 22.0f, 0.7f, 1.6f, Mat.Blue); b.Shelf(-11.3f, 0, 18.0f, 8.4f, 90, 3); b.Shelf(11.3f, 0, 32.0f, 7.0f, 90, 3);
            for (int i = 0; i < 4; i++) { b.Box(0, 7.6f, 5.0f + i * 10.4f, 24.8f, 0.4f, 0.9f, Mat.Red); b.Lamp(0, 7.2f, 5.0f + i * 10.4f, 3.0f); } b.Spot(SpotKind.Bomb, 2.4f, 0.5f, 8.4f, 0.42f); b.Spot(SpotKind.VoltTile, 0, 0, 30.0f, 1.3f); b.Box(-1.8f, 0.6f, 35.0f, 4.4f, 1.2f, 0.7f, Mat.Hazard);
            b.Path(0, 0, 2.4f); b.Path(-0.6f, 0, 8.0f); b.Path(-0.6f, 0, 13.6f); b.Path(0.4f, 1.6f, 17.2f); b.Path(0.6f, 3.3f, 20.6f); b.Path(1.4f, 0, 25.4f); b.Path(1.6f, 0, 31.0f); b.Path(1.8f, 0, 35.4f); b.Path(0, 0, 40.8f);
            b.ScrapLine(-0.6f, 0.7f, 6.0f, -0.6f, 0.7f, 13.0f, 4); b.ScrapLine(1.6f, 0.7f, 27.0f, 1.8f, 0.7f, 38.0f, 5); b.Spot(SpotKind.ScrapBag, 6.6f, 4.0f, 12.0f, 0.5f);
            b.Slab(-10.2f, 6.5f, 28.4f, 2.4f, 0.3f, 2.4f, Mat.Hazard); b.Skull(-8.8f, 7.8f, 25.8f, 0.6f, 3.3f, 20.6f, -6.6f, 3.3f, 19.6f, -11.0f, 5.0f, 24.6f, -10.2f, 6.5f, 28.4f);
            b.Slab(-11.0f, 5.0f, 24.6f, 2.4f, 0.3f, 2.4f, Mat.Metal);

            // 10. The crane hall. No floor. The cranes still swing, so ride what hangs from them.
            b.After(0, 0, 42.0f, 0);
            Hall(b, 0, 36, 18, 10, 0, false); b.Slab(0, 0, 1.4f, 18, 0.6f, 3.6f, Mat.Tile); b.Slab(0, 0.6f, 34.0f, 18, 0.6f, 4.0f, Mat.Tile);
            int c1 = b.Mover(3.0f, 0, 0, 4.8f, 0), c2 = b.Mover(-3.0f, 0, 0, 4.8f, 0.3f), c3 = b.Mover(0, 1.8f, 0, 5.0f, 0);
            void Hung(float x, float top, float z, Mat m, int mover) { b.Slab(x, top, z, 3.6f, 0.5f, 3.2f, m, ShapeFlags.None, 0, mover); for (int s = -1; s <= 1; s += 2) b.Cyl(x + s * 1.45f, top + 5.0f, z, 0.05f, 10.2f, Mat.Dark, ShapeFlags.Decor, 0, 0, mover); }
            Hung(-1.5f, 0.2f, 6.2f, Mat.Hazard, c1); Hung(1.5f, 0.6f, 11.0f, Mat.Hazard, c2); b.Column(0, 0.8f, 16.2f, 1.7f, 16, Mat.Concrete); Hung(0, 0.4f, 21.2f, Mat.Yellow, c3); b.Column(1.0f, 1.8f, 26.2f, 1.6f, 16, Mat.Concrete); Hung(-1.0f, 1.2f, 30.2f, Mat.Red, -1);
            b.Box(-6.4f, 9.2f, 17.5f, 0.6f, 0.7f, 35, Mat.Yellow); b.Box(6.4f, 9.2f, 17.5f, 0.6f, 0.7f, 35, Mat.Yellow); b.Box(0, 9.7f, 8.6f, 14, 0.6f, 1.4f, Mat.Hazard); b.Box(0, 9.7f, 21.2f, 14, 0.6f, 1.4f, Mat.Hazard); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) b.Lamp(s * 8.4f, 5.6f, 4 + i * 9, 2.0f, 90);
            b.Path(0, 0, 1.4f); b.Path(0, 0.2f, 6.2f); b.Path(0, 0.6f, 11.0f); b.Path(0, 0.8f, 16.2f); b.Path(0, 1.4f, 21.2f); b.Path(1.0f, 1.8f, 26.2f); b.Path(-1.0f, 1.2f, 30.2f); b.Path(0, 0.6f, 34.0f);
            b.ScrapArc(0, 0.9f, 2.2f, 0, 1.1f, 5.4f, 0.9f, 2); b.ScrapArc(0, 1.4f, 11.8f, 0, 1.7f, 15.4f, 0.9f, 3); b.ScrapArc(0.2f, 2.8f, 22.4f, 1.0f, 2.7f, 25.4f, 0.8f, 2);

            // 11. The foundry. Four vats, still hot. The way on is a door on the left.
            b.After(0, 0.6f, 36.0f, 0);
            b.Slab(0, 0, 15, 24, 0.6f, 30, Mat.Tile); b.Slab(0, 8.6f, 15, 25, 0.5f, 30, Mat.Dark); b.Box(12.25f, 4.0f, 15, 0.5f, 9.2f, 30, Mat.Concrete); b.Box(0, 4.0f, 30.25f, 25, 9.2f, 0.5f, Mat.Concrete);
            b.Box(-12.25f, 4.0f, 9.0f, 0.5f, 9.2f, 18.0f, Mat.Concrete); b.Box(-12.25f, 4.0f, 26.8f, 0.5f, 9.2f, 6.4f, Mat.Concrete); b.Box(-12.25f, 6.2f, 20.8f, 0.5f, 4.8f, 5.6f, Mat.Concrete); Doorway(b, 0.3f, 24, 8.4f, 6.0f, 4.4f);
            b.Box(-12.25f, 1.9f, 18.15f, 0.62f, 3.8f, 0.3f, Mat.Hazard); b.Box(-12.25f, 1.9f, 23.45f, 0.62f, 3.8f, 0.3f, Mat.Hazard); b.Box(-12.25f, 3.95f, 20.8f, 0.62f, 0.32f, 5.6f, Mat.Hazard);
            void Vat(float x, float z) { b.Cyl(x, 1.5f, z, 2.5f, 3.0f, Mat.Dark); b.Cyl(x, 2.7f, z, 2.7f, 0.5f, Mat.Pipe); b.Cyl(x, 3.03f, z, 2.1f, 0.06f, Mat.Glow, ShapeFlags.Decor); b.Cyl(x, 7.0f, z, 0.5f, 3.0f, Mat.Pipe); }
            Vat(-6.6f, 7.0f); Vat(6.6f, 7.6f); Vat(6.6f, 17.4f); Vat(0.6f, 22.6f); b.PipeAcross(0, 5.6f, 12.4f, 0.3f, 23.6f, Mat.Red); b.PipeAlong(10.6f, 6.4f, 15, 0.35f, 29, Mat.Pipe);
            b.Box(-0.4f, 0.6f, 12.2f, 4.0f, 1.2f, 0.7f, Mat.Hazard); b.Crate(-10.2f, 0, 3.0f, 1.5f, 14); b.Crate(-10.0f, 1.5f, 3.0f, 1.1f, 30); b.Crate(10.4f, 0, 26.6f, 1.6f, 8); b.Crate(8.6f, 0, 27.6f, 1.2f, -16); b.Spot(SpotKind.Bomb, -2.0f, 0.5f, 15.6f, 0.42f); b.Beacon(-5.4f, 0, 19.2f);
            for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2) b.Lamp(s * 4.0f, 8.0f, 5 + i * 10, 2.4f, 90);
            b.Path(0, 0, 2.6f); b.Path(0, 0, 8.6f); b.Path(-4.4f, 0, 11.4f); b.Path(-5.2f, 0, 15.0f); b.Path(-5.4f, 0, 19.2f); b.Path(-10.8f, 0, 20.8f);
            b.ScrapLine(0, 0.7f, 4.0f, 0, 0.7f, 8.8f, 3); b.ScrapLine(-7.4f, 0.7f, 20.0f, -10.4f, 0.7f, 20.8f, 2);
            b.Skull(10.7f, 6.8f, 13.6f, 3.0f, 0, 13.0f, 6.6f, 3.0f, 15.6f, 9.6f, 4.7f, 20.6f); b.Slab(10.8f, 4.7f, 20.8f, 2.6f, 0.3f, 2.6f, Mat.Metal);

            // 12. The fan shaft. Eight ledges, once round, all the way up.
            b.After(-12.5f, 0, 20.8f, -90);
            b.Slab(0, 0, 7, 14, 0.6f, 14.6f, Mat.Metal); b.Box(-7.25f, 10.4f, 7, 0.5f, 22.0f, 14.6f, Mat.Concrete); b.Box(7.25f, 10.4f, 7, 0.5f, 22.0f, 14.6f, Mat.Concrete); b.Slab(0, 21.8f, 7, 15, 0.5f, 15, Mat.Dark);
            b.Box(-4.75f, 10.4f, -0.05f, 4.5f, 22.0f, 0.5f, Mat.Concrete); b.Box(4.75f, 10.4f, -0.05f, 4.5f, 22.0f, 0.5f, Mat.Concrete); b.Box(0, 12.7f, -0.05f, 5.0f, 17.4f, 0.5f, Mat.Concrete);
            b.Box(-4.6f, 10.4f, 14.05f, 4.8f, 22.0f, 0.5f, Mat.Concrete); b.Box(4.6f, 10.4f, 14.05f, 4.8f, 22.0f, 0.5f, Mat.Concrete); b.Box(0, 6.7f, 14.05f, 4.4f, 14.6f, 0.5f, Mat.Concrete); b.Box(0, 19.6f, 14.05f, 4.4f, 3.6f, 0.5f, Mat.Concrete); b.Box(0, 17.95f, 14.05f, 4.8f, 0.3f, 0.62f, Mat.Hazard);
            b.Cyl(0, 0.35f, 7, 1.0f, 0.7f, Mat.Red); for (int i = 0; i < 4; i++) b.Box(M.Sin(i * 1.571f + 0.4f) * 2.6f, 0.5f, 7 + M.Cos(i * 1.571f + 0.4f) * 2.6f, 1.2f, 0.1f, 3.4f, Mat.Yellow, ShapeFlags.Decor, (i * 90) + 23, 0, 14); b.Cyl(0, 12, 7, 0.1f, 19, Mat.Dark);
            b.Path(0, 0, 1.6f);
            for (int i = 0; i < 8; i++)
            {
                float a = (45 + i * 45) * M.Deg, x = M.Sin(a) * 4.8f, z = 7 + M.Cos(a) * 4.8f, y = 1.8f * (i + 1);
                b.Slab(x, y, z, 2.8f, 0.3f, 2.8f, i % 3 == 2 ? Mat.Hazard : Mat.Metal, ShapeFlags.None, 45 + i * 45); b.Path(x, y, z); b.Spot(SpotKind.Scrap, x, y + 0.7f, z, 0.3f); if (i % 2 == 0) b.Lamp(M.Sin(a) * 5.6f, y + 3.0f, 7 + M.Cos(a) * 5.6f, 1.6f, 45 + i * 45);
            }
            b.Slab(5.2f, 16.4f, 9.4f, 2.6f, 0.3f, 2.6f, Mat.Pipe); b.Slab(5.2f, 18.4f, 4.2f, 2.6f, 0.3f, 2.6f, Mat.Pipe); b.Skull(5.2f, 18.4f, 3.8f, 0, 14.4f, 11.8f, 5.0f, 16.4f, 9.4f);

            // 13. The offices. Everybody left in a hurry, and part of the floor went with them.
            b.After(0, 14.4f, 14.3f, 0);
            Hall(b, 0, 36, 21, 4.6f, 0, false, true); b.Slab(0, 0, 7.4f, 21, 0.6f, 14.8f, Mat.Tile); b.Slab(0, 0, 28.6f, 21, 0.6f, 14.8f, Mat.Tile);
            void Desk(float x, float z, float yaw) { b.Box(x, 0.78f, z, 2.2f, 0.12f, 1.1f, Mat.Wood, ShapeFlags.None, yaw); b.Box(x, 0.37f, z, 1.9f, 0.74f, 0.8f, Mat.Metal, ShapeFlags.None, yaw); b.Box(x, 1.1f, z, 0.7f, 0.52f, 0.12f, Mat.Dark, ShapeFlags.None, yaw + 8); }
            void Screen(float x, float z, float len, float yaw) { b.Box(x, 0.85f, z, len, 1.7f, 0.14f, Mat.Blue, ShapeFlags.None, yaw); b.Box(x, 1.74f, z, len + 0.1f, 0.1f, 0.2f, Mat.Dark, ShapeFlags.None, yaw); }
            Desk(-6.6f, 4.0f, 0); Desk(-6.4f, 9.0f, 10); Desk(5.8f, 5.0f, -6); Desk(6.4f, 11.0f, 180); Desk(-6.2f, 25.0f, 0); Desk(5.6f, 26.0f, 20); Desk(6.4f, 32.0f, 0); Screen(-2.4f, 6.4f, 5.0f, 90); Screen(2.6f, 9.0f, 6.0f, 90); Screen(-5.6f, 12.0f, 5.0f, 0); Screen(2.2f, 27.0f, 5.0f, 90); Screen(-2.6f, 31.0f, 5.0f, 90);
            b.Crumble(-0.4f, 0, 16.4f, 2.4f, 2.0f); b.Crumble(1.0f, 0, 19.2f, 2.4f, 2.0f); b.Slab(-7.6f, 0, 18.0f, 1.4f, 0.4f, 6.36f, Mat.Red); b.Beacon(0, 0, 24.0f);
            for (int i = 0; i < 6; i++) { b.Box(10.46f, 2.4f, 3.2f + i * 6.0f, 0.1f, 1.7f, 3.4f, Mat.Glass, ShapeFlags.Decor); if (i % 5 != 2) b.Box(-10.0f, 1.0f, 3.2f + i * 6.0f, 0.8f, 2.0f, 1.6f, Mat.Blue); } for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) b.Lamp(s * 5, 4.4f, 5 + i * 8.6f, 2.0f);
            b.Path(0, 0, 1.6f); b.Path(0, 0, 7.4f); b.Path(0, 0, 13.4f); b.Path(-0.4f, 0, 16.4f); b.Path(1.0f, 0, 19.2f); b.Path(0, 0, 23.0f); b.Path(0, 0, 29.0f); b.Path(0, 0, 34.6f);
            b.ScrapLine(0, 0.7f, 3.0f, 0, 0.7f, 12.0f, 5); b.ScrapLine(0, 0.7f, 26.4f, 0, 0.7f, 33.0f, 4); b.Spot(SpotKind.ScrapBag, 8.6f, 0.7f, 19.8f + 3.0f, 0.5f);

            // 14. The pipe forest. Straight up out of the dark, every one a different height.
            b.After(0, 0, 36.0f, 0);
            void Stack(float x, float top, float z, float r, Mat m) { b.Column(x, top - 0.12f, z, r, 22, m); b.Cyl(x, top - 0.1f, z, r * 1.3f, 0.2f, Mat.Metal); }
            Stack(0, -0.2f, 4.0f, 1.3f, Mat.Pipe); Stack(-2.8f, 0.3f, 8.4f, 1.2f, Mat.Red); Stack(0.6f, 0.8f, 12.6f, 1.2f, Mat.Pipe); Stack(3.6f, 0.4f, 17.0f, 1.3f, Mat.Blue); Stack(0.6f, -0.2f, 21.2f, 1.2f, Mat.Red); Stack(-1.6f, 0.2f, 25.8f, 1.3f, Mat.Pipe);
            Stack(8.6f, 2.2f, 18.4f, 1.2f, Mat.Pipe); Stack(12.4f, 4.0f, 14.4f, 1.2f, Mat.Red); Stack(11.0f, 5.8f, 9.4f, 1.3f, Mat.Pipe); Stack(-8.4f, 1.6f, 13.0f, 1.3f, Mat.Blue); Stack(-10.6f, -3.0f, 20.0f, 1.8f, Mat.Pipe); Stack(9.4f, -4.0f, 25.6f, 2.0f, Mat.Red); Stack(-7.6f, 5.0f, 4.6f, 1.6f, Mat.Pipe); Stack(7.0f, -5.0f, 5.0f, 1.8f, Mat.Pipe); Stack(-13.0f, 7.0f, 27.0f, 2.2f, Mat.Red); Stack(16.0f, 8.0f, 23.0f, 2.4f, Mat.Pipe);
            b.Slab(0, 0.2f, 31.2f, 9.6f, 0.6f, 4.8f, Mat.Tile); b.Spot(SpotKind.ScrapBag, -8.4f, 2.4f, 13.0f, 0.5f);
            b.Path(0, -0.2f, 4.0f); b.Path(-2.8f, 0.3f, 8.4f); b.Path(0.6f, 0.8f, 12.6f); b.Path(3.6f, 0.4f, 17.0f); b.Path(0.6f, -0.2f, 21.2f); b.Path(-1.6f, 0.2f, 25.8f); b.Path(0, 0.2f, 31.0f);
            b.ScrapArc(-0.4f, 0.8f, 4.6f, -2.6f, 1.2f, 7.8f, 0.9f, 2); b.ScrapArc(0.9f, 1.6f, 13.2f, 3.3f, 1.3f, 16.4f, 0.9f, 2); b.ScrapArc(0.4f, 0.8f, 21.8f, -1.4f, 1.1f, 25.2f, 0.9f, 2);
            b.Skull(11.0f, 5.8f, 9.4f, 3.6f, 0.4f, 17.0f, 8.6f, 2.2f, 18.4f, 12.4f, 4.0f, 14.4f);
            b.After(0, 0.2f, 33.6f, 0);
        }

        // ------------------------------------------------------------------------------------------------
        // SUNBURN
        // ------------------------------------------------------------------------------------------------
        private static void FarBurn(MapBuilder b)
        {
            // 9. The spine. Whatever this was, it was long. Run down its back.
            b.After(0, 15.5f, 14.7f, 0);
            for (int i = 0; i < 9; i++)
            {
                float z = 3.0f + i * 3.6f, y = -0.55f * i, x = M.Sin(i * 0.8f) * 1.0f, w = 2.7f - i * 0.03f;
                b.Box(x, y - 0.55f, z, w, 1.1f, 2.4f, Mat.Bone, ShapeFlags.None, i * 13 % 9 - 4); b.Path(x, y, z); if (i % 2 == 1) b.Spot(SpotKind.Scrap, x, y + 0.7f, z, 0.3f);
                for (int s = -1; s <= 1; s += 2) { b.Box(x + s * 2.4f, y - 1.1f, z, 2.8f, 0.5f, 0.6f, Mat.Bone, ShapeFlags.Decor, 0, 0, s * -24); b.Box(x + s * 3.9f, y - 3.6f, z, 0.5f, 4.6f, 0.6f, Mat.Bone, ShapeFlags.Decor, 0, 0, s * 8); b.Box(x + s * 2.6f, y - 6.3f, z, 2.6f, 0.5f, 0.6f, Mat.Bone, ShapeFlags.Decor, 0, 0, s * 28); }
            }
            b.Slab(0.4f, -5.0f, 37.0f, 5.4f, 3.4f, 5.4f, Mat.Bone); b.Slab(0.4f, -6.6f, 40.6f, 3.8f, 1.4f, 3.0f, Mat.Bone); b.Box(-1.0f, -6.2f, 39.72f, 1.2f, 1.2f, 0.1f, Mat.Ink, ShapeFlags.Decor); b.Box(1.8f, -6.2f, 39.72f, 1.2f, 1.2f, 0.1f, Mat.Ink, ShapeFlags.Decor);
            b.Path(0.4f, -5.0f, 37.0f); b.Path(0.4f, -6.6f, 41.0f); b.Slab(4.4f, -4.6f, 17.6f, 2.0f, 0.5f, 2.4f, Mat.Bone); b.Slab(0, -7.0f, 18.6f, 3.0f, 0.6f, 3.0f, Mat.Gore);
            b.Skull(0, -7.0f, 19.0f, M.Sin(3.2f), -2.2f, 17.4f, 4.4f, -4.6f, 17.6f);

            // 10. The buried town. Only the roofs are left above the sand.
            b.After(0.4f, -6.8f, 43.4f, 0);
            Mesa(b, 0, 0, 17.4f, 36, 34, 11);
            void House(float x, float z, float w, float d, float h, Mat m, float yaw = 0) { b.Box(x, h * 0.5f - 0.2f, z, w, h + 0.4f, d, m, ShapeFlags.None, yaw); b.Box(x, h + 0.06f, z, w + 0.4f, 0.2f, d + 0.4f, Mat.Bone, ShapeFlags.None, yaw); }
            House(-6.4f, 8.6f, 6.0f, 5.4f, 1.8f, Mat.Concrete, 6); House(6.8f, 7.6f, 5.4f, 6.4f, 2.6f, Mat.Rock, -4); House(-1.4f, 16.6f, 5.6f, 4.6f, 1.7f, Mat.Concrete, 12); House(9.4f, 25.6f, 7.0f, 5.4f, 2.2f, Mat.Concrete, 8); House(-5.8f, 26.4f, 5.0f, 5.4f, 1.6f, Mat.Rock, -10); House(-14.2f, 9.6f, 4.6f, 6.0f, 3.0f, Mat.Rock, 3);
            b.Ball(9.4f, -0.6f, 16.6f, 4.4f, Mat.Accent); b.Cyl(9.4f, 4.4f, 16.6f, 0.12f, 1.8f, Mat.Yellow);
            b.Cyl(-12.6f, 4.8f, 20.6f, 1.6f, 10.6f, Mat.Concrete); b.Cyl(-12.6f, 10.1f, 20.6f, 2.0f, 0.4f, Mat.Bone); b.Ball(-12.6f, 12.2f, 20.6f, 1.3f, Mat.Accent);
            float[] turn = { 60, 122, 184, 246, 308 }; for (int i = 0; i < 5; i++) { float far = i == 4 ? 3.4f : 3.0f; b.Slab(-12.6f + M.Sin(turn[i] * M.Deg) * far, 1.7f * (i + 1), 20.6f + M.Cos(turn[i] * M.Deg) * far, 2.2f, 0.35f, 2.2f, Mat.Rock, ShapeFlags.None, turn[i]); }
            b.Beacon(0.6f, 0, 5.2f); b.Cactus(-3.4f, 0, 21.6f); b.Cactus(14.4f, 0, 11.6f, 1.2f); b.Cactus(3.4f, 0, 27.0f, 0.8f); b.Cactus(-15.0f, 0, 29.4f, 1.1f); b.Boulder(14.6f, 0, 30.6f, 1.7f, 70); b.Spot(SpotKind.VoltTile, 3.0f, 0, 21.4f, 1.3f); b.Crate(-9.8f, 0, 31.4f, 1.3f, 20); b.Spot(SpotKind.ScrapBag, 9.4f, 3.0f, 26.0f, 0.5f);
            b.Path(0.4f, 0, 1.8f); b.Path(0.6f, 0, 6.6f); b.Path(2.6f, 0, 12.4f); b.Path(3.2f, 0, 18.4f); b.Path(1.0f, 0, 24.6f); b.Path(0, 0, 33.0f);
            b.ScrapLine(1.2f, 0.7f, 8.4f, 3.0f, 0.7f, 15.0f, 4); b.ScrapLine(1.0f, 0.7f, 25.4f, 0, 0.7f, 32.0f, 4);
            b.Skull(-13.4f, 10.3f, 21.6f, -7.0f, 0, 22.4f, -10.0f, 1.7f, 22.1f, -10.1f, 3.4f, 19.0f, -12.8f, 5.1f, 17.6f, -15.3f, 6.8f, 19.4f, -15.4f, 8.5f, 22.8f);

            // 11. Fallen obelisks. They used to stand in a row. Track turns right.
            b.After(0, 0, 36.4f, 60);
            void Needle(float x, float top, float z, float len, float yaw) { b.Box(x, top - 0.6f, z, 2.0f, 1.2f, len, Mat.Concrete, ShapeFlags.None, yaw); b.Column(x, top - 1.3f, z, 0.9f, 12, Mat.Rock); Vector3 tip = M.Rotate(M.Yaw(yaw), new Vector3(0, 0, len * 0.5f)); b.Box(x + tip.X, top - 0.6f, z + tip.Z, 1.3f, 1.0f, 1.3f, Mat.Accent, ShapeFlags.None, yaw + 45); }
            Needle(0, 0, 5.4f, 7.6f, 4); Needle(1.4f, 0.4f, 15.6f, 7.6f, -8); b.Crumble(0.2f, 0.7f, 21.8f, 2.4f, 2.4f); Needle(-0.6f, 1.0f, 28.0f, 7.2f, 6); b.Crumble(1.2f, 1.2f, 34.2f, 2.4f, 2.4f);
            void Standing(float x, float top, float z) { b.Box(x, top - 8, z, 2.2f, 16, 2.2f, Mat.Concrete, ShapeFlags.None, 12); b.Box(x, top + 0.5f, z, 1.4f, 1.2f, 1.4f, Mat.Accent, ShapeFlags.None, 57); }
            Standing(-6.4f, 7.0f, 10.0f); Standing(7.6f, 8.4f, 12.0f); Standing(-6.8f, 6.0f, 23.0f); Standing(7.4f, 9.0f, 28.0f); b.Spot(SpotKind.Bomb, 1.8f, 0.9f, 17.6f, 0.42f);
            b.Path(-0.1f, 0, 2.8f); b.Path(0.1f, 0, 8.0f); b.Path(1.7f, 0.4f, 13.0f); b.Path(1.0f, 0.4f, 18.4f); b.Path(0.2f, 0.7f, 21.8f); b.Path(-0.8f, 1.0f, 25.8f); b.Path(-0.4f, 1.0f, 30.6f); b.Path(1.2f, 1.2f, 34.2f);
            b.ScrapLine(-0.1f, 0.7f, 3.4f, 0.1f, 0.7f, 7.4f, 3); b.ScrapArc(0.2f, 0.9f, 9.0f, 1.6f, 1.2f, 12.2f, 0.9f, 2); b.ScrapLine(-0.8f, 1.7f, 26.0f, -0.4f, 1.7f, 30.0f, 3);

            // 12. The colossus. He has been sitting there for three thousand years. He will not mind if you climb him.
            b.After(0, 1.2f, 37.4f, 0);
            Mesa(b, 0, 0, 14, 28, 27, 11); const Mat st = Mat.Concrete;
            b.Box(0, 1.35f, 17.6f, 9.6f, 3.1f, 6.0f, st); b.Box(0, 5.4f, 19.0f, 7.0f, 5.4f, 3.6f, st); b.Box(0, 9.6f, 19.0f, 3.4f, 3.2f, 3.2f, st); b.Box(0, 10.85f, 19.0f, 3.6f, 0.4f, 3.4f, Mat.Accent);
            for (int s = -1; s <= 1; s += 2) { b.Box(s * 2.6f, 0.75f, 12.6f, 2.4f, 1.9f, 4.4f, st); b.Box(s * 4.5f, 6.4f, 18.8f, 2.0f, 3.4f, 2.6f, st); b.Box(s * 4.6f, 4.2f, 16.0f, 1.8f, 1.6f, 5.4f, st); b.Box(s * 4.6f, 5.7f, 16.6f, 1.6f, 1.4f, 1.8f, st); b.Box(s * 2.5f, 9.0f, 19.4f, 1.6f, 1.9f, 2.4f, Mat.Accent); b.Box(s * 0.75f, 9.9f, 17.36f, 0.7f, 0.5f, 0.1f, Mat.Ink, ShapeFlags.Decor); }
            b.Box(0, 8.9f, 17.36f, 1.5f, 0.24f, 0.1f, Mat.Ink, ShapeFlags.Decor); b.Cactus(-9.6f, 0, 8.0f, 1.2f); b.Cactus(10.4f, 0, 6.0f); b.Cactus(-10.4f, 0, 22.0f); b.Boulder(11.0f, 0, 22.4f, 1.8f, 100); b.Boulder(-6.4f, 0, 5.4f, 1.2f, 10); b.Spot(SpotKind.Bomb, 8.4f, 0.5f, 19.2f, 0.42f);
            b.Path(0, 0, 2.6f); b.Path(4.4f, 0, 7.4f); b.Path(7.4f, 0, 12.4f); b.Path(7.4f, 0, 18.4f); b.Path(4.6f, 0, 23.6f); b.Path(0, 0, 26.4f);
            b.ScrapLine(1.0f, 0.7f, 3.6f, 6.6f, 0.7f, 10.8f, 4); b.ScrapLine(7.0f, 0.7f, 21.0f, 1.0f, 0.7f, 25.8f, 4); b.Spot(SpotKind.ScrapBag, 0, 3.6f, 15.6f, 0.5f);
            b.Skull(-0.6f, 11.2f, 19.0f, 0, 0, 7.0f, 2.6f, 1.7f, 11.6f, 0.4f, 2.9f, 15.8f, 4.6f, 5.0f, 14.6f, 4.6f, 6.4f, 16.5f, 4.5f, 8.1f, 18.8f, 2.6f, 9.95f, 19.4f);

            // 13. The aqueduct. Dry for a thousand years, polished by the sand.
            b.After(0, 0, 28.2f, 0);
            for (int i = 0; i < 5; i++)
            {
                float z = 4.6f + i * 9.4f, y = 0.5f * i; b.Slab(0, y, z, 3.8f, 0.7f, 6.8f, Mat.Rock); b.Box(0, y - 5.4f, z, 2.6f, 9.6f, 2.2f, Mat.Rock); b.Box(0, y - 1.3f, z, 3.2f, 1.4f, 4.2f, Mat.Concrete);
                for (int s = -1; s <= 1; s += 2) if ((i + s) % 3 != 0) b.Box(s * 1.75f, y + 0.25f, z, 0.35f, 0.7f, 6.4f, Mat.Concrete); if (i % 2 == 1) b.Slab(0, y + 0.06f, z, 2.2f, 0.1f, 5.4f, Mat.Ice);
                b.Path(0, y, z - 2.4f); b.Path(0, y, z + 2.4f); b.ScrapLine(0, y + 0.8f, z - 1.6f, 0, y + 0.8f, z + 1.6f, 2);
            }
            b.Cactus(1.1f, 1.0f, 23.4f, 0.55f); b.Spot(SpotKind.Bomb, -0.9f, 2.5f, 41.0f, 0.42f);

            // 14. The sun court. Ten pillars, one pyramid. The way out is off the top of it.
            b.After(0, 2.0f, 47.4f, 0);
            Mesa(b, 0, 0, 17.4f, 36, 34, 12);
            for (int i = 0; i < 10; i++) { float a = (18 + i * 36) * M.Deg, h = i % 3 == 0 ? 3.2f : i % 3 == 1 ? 7.0f : 5.2f; b.Cyl(M.Sin(a) * 14.0f, h * 0.5f, 17.4f + M.Cos(a) * 13.4f, 1.1f, h, Mat.Concrete); b.Cyl(M.Sin(a) * 14.0f, h - 0.2f, 17.4f + M.Cos(a) * 13.4f, 1.35f, 0.5f, Mat.Bone); }
            for (int i = 0; i < 4; i++) { float w = 16.5f - i * 4.1f; b.Slab(0, 2.0f * (i + 1), 17.4f, w, 2.1f, w, i % 2 == 0 ? Mat.Rock : Mat.Concrete); }
            b.Cyl(0, 8.05f, 17.4f, 1.3f, 0.2f, Mat.Yellow); b.Beacon(0, 0, 5.4f); b.Cactus(-11.0f, 0, 5.0f); b.Cactus(12.0f, 0, 7.0f); b.Cactus(-14.6f, 0, 26.0f, 1.2f); b.Crate(3.6f, 0, 7.4f, 1.2f, 25);
            b.Path(0, 0, 2.0f); b.Path(0, 0, 7.0f); b.Path(0, 2.0f, 10.0f); b.Path(0, 4.0f, 12.1f); b.Path(0, 6.0f, 14.2f); b.Path(0, 8.0f, 16.6f); b.Path(0, 8.0f, 19.0f);
            for (int i = 0; i < 4; i++) b.Spot(SpotKind.Scrap, 0, 2.7f + i * 2.0f, 10.0f + i * 2.1f, 0.3f);
            b.Skull(-11.4f, 5.2f, 25.3f, 0, 4.0f, 22.6f, -4.8f, 4.0f, 22.6f, -7.6f, 4.8f, 25.2f); b.Slab(-7.6f, 4.8f, 25.2f, 2.2f, 0.4f, 2.2f, Mat.Bone, ShapeFlags.None, 20); b.Cyl(-7.6f, 2.3f, 25.2f, 0.4f, 4.6f, Mat.Bone);
            b.After(0, 8.0f, 18.4f, 0);
        }
    }
}
