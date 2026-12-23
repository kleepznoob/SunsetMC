using System.Numerics;

namespace RipDive.Core
{
    /// <summary>Set dressing and building parts shared by the hand-built stages.</summary>
    public static class Pieces
    {
        /// <summary>A floating chunk of land: walkable top, tapering dirt and rock underneath.</summary>
        public static void Island(this MapBuilder b, float x, float top, float z, float w, float d, Mat mat = Mat.Ground, float yaw = 0)
        {
            b.Slab(x, top, z, w, 0.7f, d, mat, ShapeFlags.None, yaw);
            b.Slab(x, top - 0.7f, z, w * 0.88f, 1.3f, d * 0.88f, Mat.Dirt, ShapeFlags.None, yaw);
            b.Slab(x + w * 0.04f, top - 2.0f, z - d * 0.03f, w * 0.6f, 1.6f, d * 0.6f, Mat.Rock, ShapeFlags.None, yaw + 8);
            b.Slab(x - w * 0.05f, top - 3.6f, z + d * 0.04f, w * 0.3f, 1.4f, d * 0.3f, Mat.Rock, ShapeFlags.None, yaw - 11);
        }

        public static void Tree(this MapBuilder b, float x, float y, float z, float s = 1f)
        {
            b.Cyl(x, y + 1.6f * s, z, 0.28f * s, 3.2f * s, Mat.Trunk);
            b.Ball(x, y + 3.9f * s, z, 1.35f * s, Mat.Leaf, ShapeFlags.SeeThrough);
            b.Ball(x + 0.9f * s, y + 3.3f * s, z + 0.4f * s, 0.9f * s, Mat.Leaf, ShapeFlags.SeeThrough);
            b.Ball(x - 0.8f * s, y + 3.4f * s, z - 0.5f * s, 0.95f * s, Mat.Leaf, ShapeFlags.SeeThrough);
        }

        public static void Crate(this MapBuilder b, float x, float y, float z, float s = 1f, float yaw = 0)
            => b.Box(x, y + s * 0.5f, z, s, s, s, Mat.Crate, ShapeFlags.None, yaw);

        public static void Boulder(this MapBuilder b, float x, float y, float z, float s, float yaw)
        {
            b.Box(x, y + s * 0.35f, z, s * 1.2f, s * 0.9f, s, Mat.Rock, ShapeFlags.None, yaw, 8, 5);
            b.Box(x + s * 0.4f, y + s * 0.2f, z - s * 0.4f, s * 0.7f, s * 0.6f, s * 0.6f, Mat.Rock, ShapeFlags.None, yaw + 40, -6, 9);
        }

        public static void Fence(this MapBuilder b, float x, float y, float z, float len, float yaw)
        {
            Vector3 a = M.Rotate(M.Yaw(yaw), new Vector3(1, 0, 0));
            int posts = (int)(len / 1.6f) + 1;
            for (int i = 0; i < posts; i++)
            {
                float t = -len * 0.5f + len * i / (posts - 1f);
                b.Box(x + a.X * t, y + 0.45f, z + a.Z * t, 0.16f, 0.9f, 0.16f, Mat.Wood, ShapeFlags.None, yaw);
            }
            b.Box(x, y + 0.65f, z, len, 0.12f, 0.08f, Mat.Wood, ShapeFlags.None, yaw);
        }

        /// <summary>Storage shelving with boxes on it. Every level is climbable.</summary>
        public static void Shelf(this MapBuilder b, float x, float y, float z, float len, float yaw, int levels = 3)
        {
            Quaternion q = M.Yaw(yaw);
            void P(float lx, float ly, float lz, float w, float h, float d, Mat m, float extra = 0)
            {
                Vector3 o = M.Rotate(q, new Vector3(lx, 0, lz));
                b.Box(x + o.X, y + ly, z + o.Z, w, h, d, m, ShapeFlags.None, yaw + extra);
            }
            float top = levels * 1.25f;
            for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2) P(i * (len * 0.5f - 0.07f), top * 0.5f, j * 0.48f, 0.13f, top, 0.13f, Mat.Blue);
            for (int l = 1; l <= levels; l++)
            {
                P(0, l * 1.25f - 0.05f, 0, len, 0.1f, 1.1f, Mat.Metal);
                if (l == levels) continue;
                for (int k = 0; k < (int)(len / 1.4f); k++)
                    if ((k + l) % 3 != 2) P(-len * 0.5f + 0.8f + k * 1.4f, l * 1.25f + 0.35f, 0.05f, 0.7f, 0.7f, 0.7f, Mat.Crate, k * 9 - 8);
            }
        }

        /// <summary>A long pipe along the track (or across it), good for running on or swinging over.</summary>
        public static void PipeAlong(this MapBuilder b, float x, float y, float z, float r, float len, Mat m = Mat.Pipe)
        {
            b.Cyl(x, y, z, r, len, m, ShapeFlags.None, 90);
            b.Cyl(x, y, z - len * 0.5f + 0.25f, r * 1.18f, 0.3f, m, ShapeFlags.None, 90);
            b.Cyl(x, y, z + len * 0.5f - 0.25f, r * 1.18f, 0.3f, m, ShapeFlags.None, 90);
        }

        public static void PipeAcross(this MapBuilder b, float x, float y, float z, float r, float len, Mat m = Mat.Pipe)
            => b.Cyl(x, y, z, r, len, m, ShapeFlags.None, 0, 90);

        public static void Lamp(this MapBuilder b, float x, float y, float z, float w = 1.6f, float yaw = 0)
        {
            b.Box(x, y, z, w, 0.1f, 0.35f, Mat.Glow, ShapeFlags.Decor, yaw);
            b.Box(x, y + 0.09f, z, w + 0.14f, 0.1f, 0.5f, Mat.Dark, ShapeFlags.Decor, yaw);
        }

        /// <summary>A spiky plant. The Thorn spot is what hurts you.</summary>
        public static void Cactus(this MapBuilder b, float x, float y, float z, float s = 1f)
        {
            b.Cyl(x, y + 1.0f * s, z, 0.26f * s, 2.0f * s, Mat.Thorn);
            b.Box(x + 0.42f * s, y + 1.05f * s, z, 0.5f * s, 0.26f * s, 0.26f * s, Mat.Thorn);
            b.Cyl(x + 0.62f * s, y + 1.4f * s, z, 0.15f * s, 0.75f * s, Mat.Thorn);
            b.Box(x - 0.4f * s, y + 0.75f * s, z, 0.45f * s, 0.24f * s, 0.24f * s, Mat.Thorn);
            b.Cyl(x - 0.56f * s, y + 1.05f * s, z, 0.14f * s, 0.65f * s, Mat.Thorn);
            b.Spot(SpotKind.Thorn, x, y + 1.0f * s, z, 0.62f * s, 1);
        }

        public static void Flower(this MapBuilder b, float x, float y, float z) => b.Spot(SpotKind.Thorn, x, y + 0.45f, z, 0.5f, 0);

        public static void Column(this MapBuilder b, float x, float top, float z, float r, float depth, Mat m)
        {
            b.Cyl(x, top - depth * 0.5f, z, r, depth, m);
            b.Cyl(x, top - 0.22f, z, r * 1.15f, 0.44f, m);
        }

        public static void ScrapLine(this MapBuilder b, float x0, float y0, float z0, float x1, float y1, float z1, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0.5f : i / (n - 1f);
                b.Spot(SpotKind.Scrap, M.Lerp(x0, x1, t), M.Lerp(y0, y1, t), M.Lerp(z0, z1, t), 0.3f);
            }
        }

        /// <summary>Pickups along a jump, so the line shows you how to take it.</summary>
        public static void ScrapArc(this MapBuilder b, float x0, float y0, float z0, float x1, float y1, float z1, float high, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                b.Spot(SpotKind.Scrap, M.Lerp(x0, x1, t), M.Lerp(y0, y1, t) + 4f * high * t * (1 - t), M.Lerp(z0, z1, t), 0.3f);
            }
        }

        public static void Crumble(this MapBuilder b, float x, float top, float z, float w, float d, Mat m = Mat.Crumble)
        {
            int keep = b.Group;
            b.Group = b.NewGroup();
            b.Slab(x, top, z, w, 0.35f, d, m);
            b.Group = keep;
        }

        public static void Beacon(this MapBuilder b, float x, float y, float z)
        {
            b.Cyl(x, y + 0.12f, z, 0.9f, 0.24f, Mat.Dark);
            b.Spot(SpotKind.Beacon, x, y + 0.24f, z, 1.7f);
        }

        /// <summary>The shop lift that ends every stage.</summary>
        public static void ShopDoor(this MapBuilder b, float x, float y, float z)
        {
            b.Box(x, y + 2.2f, z + 1.6f, 5.0f, 4.4f, 0.4f, Mat.Dark);
            b.Box(x - 2.3f, y + 2.2f, z + 0.5f, 0.4f, 4.4f, 2.6f, Mat.Hazard);
            b.Box(x + 2.3f, y + 2.2f, z + 0.5f, 0.4f, 4.4f, 2.6f, Mat.Hazard);
            b.Box(x, y + 4.6f, z + 0.5f, 5.0f, 0.5f, 2.6f, Mat.Yellow);
            b.Box(x, y + 2.1f, z + 1.35f, 4.0f, 3.9f, 0.1f, Mat.Glow, ShapeFlags.Decor);
            b.Box(x, y + 5.5f, z + 0.3f, 3.6f, 1.2f, 0.25f, Mat.Sign);
            b.Spot(SpotKind.Exit, x, y + 1.2f, z + 0.6f, 1.9f);
            b.Map.Exit = b.W(x, y, z);
        }
    }
}
