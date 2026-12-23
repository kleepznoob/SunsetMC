using System;
using System.Collections.Generic;
using System.Numerics;

namespace RipDive.Core
{
    /// <summary>
    /// Everything on the inside. These meshes have no ink and no flat colours: they use the painted flesh atlas
    /// with a normal map and a wet, lit material, which is what makes them look real next to a cartoon ape.
    /// Vertex colours only carry shadow.
    /// </summary>
    public static class Flesh
    {
        /// <summary>Order of the pictures in flesh.png, four to a row. Made by Tools/Art/gore.py.</summary>
        public enum Cell { Arm, Neck, Waist, Socket, Muscle, Bone, Gut, Heart, Meat, Brain, Eye, Skin, Gash, Ribs, Vertebra, Clot }

        public static Vector2 At(Cell c, float u, float v)
        {
            int i = (int)c; u = M.Lerp(0.012f, 0.988f, M.Clamp01(u)); v = M.Lerp(0.012f, 0.988f, M.Clamp01(v));
            return new Vector2((i % 4 + u) / 4f, 1 - (i / 4 + 1 - v) / 4f);
        }

        public static MeshData Of(params MeshData[] parts)
        {
            var o = new MeshData();
            foreach (MeshData m in parts) o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One);
            return o;
        }

        private static Vector3 Ao(float k) => new Vector3(k, k, k);
        private static float H(int s, int k) => MeshData.Hash(new Vector3(s * 0.713f, k * 0.417f, s * 0.11f + 7));
        private static void Frame(Vector3 axis, Vector3 up, out Vector3 s, out Vector3 t) { t = M.Norm(up - axis * Vector3.Dot(up, axis), Math.Abs(axis.Y) > 0.9f ? M.Forward : M.Up); s = M.Norm(Vector3.Cross(t, axis), M.Right); }

        /// <summary>A torn end: the cross-section of the limb, bulging and uneven, with strips of muscle and skin hanging off it.</summary>
        public static MeshData Stump(Vector3 at, Vector3 axis, Vector3 up, float r, Cell cell, int shreds, int seed)
        {
            var m = new MeshData(); Frame(axis, up, out Vector3 s, out Vector3 t); const int seg = 30, rings = 7;
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float q = j / (float)rings; double a = i * 2 * Math.PI / seg; float x = (float)Math.Cos(a) * q, y = (float)Math.Sin(a) * q;
                    float bump = MeshData.Hash(new Vector3((float)Math.Round(x * 3.4) + seed, (float)Math.Round(y * 3.4), 5)) - 0.5f;
                    float z = r * (0.2f * (1 - q * q) + 0.13f * bump * (1 - q * q * 0.6f)) - (q > 0.95f ? r * 0.10f : 0);
                    m.Vert(at + (s * x + t * y) * r * 1.02f + axis * z, Ao(M.Lerp(0.95f, 1f, bump + 0.5f)), At(cell, x * 0.5f + 0.5f, y * 0.5f + 0.5f));
                }
            for (int j = 0; j < rings; j++) for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b = a + seg + 1; if (j > 0) m.Tri(a, b, a + 1); m.Tri(a + 1, b, b + 1); }
            Outward(m, axis);
            for (int k = 0; k < shreds; k++)
            {
                double a = (k + H(seed, k) * 0.7) * 2 * Math.PI / shreds; bool deep = k % 3 == 1; float q = deep ? 0.35f + 0.4f * H(seed, k + 30) : 0.9f, len = r * M.Lerp(0.35f, 1.15f, H(seed, k + 60) * H(seed, k + 61) * 1.6f);
                Vector3 o = (s * (float)Math.Cos(a) + t * (float)Math.Sin(a)), root = at + o * r * q - axis * r * 0.06f, side = Vector3.Cross(axis, o);
                Vector3 dir = M.Norm(axis + o * (deep ? 0.05f : 0.12f) + side * (H(seed, k + 90) - 0.5f) * 0.7f, axis);
                m.Add(Shred(root, dir, side, len, r * (deep ? 0.1f : 0.2f) * (0.6f + 0.8f * H(seed, k + 120)), deep || k % 2 == 0 ? Cell.Muscle : Cell.Skin, seed + k), Vector3.Zero, Quaternion.Identity, Vector3.One);
            }
            return m;
        }

        private static void Outward(MeshData m, Vector3 axis)
        {
            for (int i = 0; i < m.Tris.Count; i += 3)
                if (Vector3.Dot(Vector3.Cross(m.Pos[m.Tris[i + 1]] - m.Pos[m.Tris[i]], m.Pos[m.Tris[i + 2]] - m.Pos[m.Tris[i]]), axis) < 0) { int x = m.Tris[i + 1]; m.Tris[i + 1] = m.Tris[i + 2]; m.Tris[i + 2] = x; }
        }

        /// <summary>A flat strip that thins, twists and sags to a point.</summary>
        private static MeshData Shred(Vector3 root, Vector3 dir, Vector3 side, float len, float wide, Cell cell, int seed)
        {
            const int n = 6; var p = new Vector3[n]; var w = new float[n]; Vector3 at = root, d = dir;
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); p[i] = at; w[i] = wide * (1 - t * t * 0.62f) * (0.72f + 0.5f * H(seed, i)); d = M.Norm(d + M.Down * 0.34f + side * (H(seed, i + 9) - 0.5f) * 0.6f, dir); at += d * (len / (n - 1)); }
            return Tube(p, w, cell, 7, side, 0.2f, H(seed, 50) * 0.6f, 0.4f);
        }

        /// <summary>A textured tube. Flat below 1 squashes it into a strap.</summary>
        public static MeshData Tube(Vector3[] p, float[] rad, Cell cell, int seg = 8, Vector3? hold = null, float flat = 1f, float u0 = 0, float du = 1f, float repeat = 1f)
        {
            var m = new MeshData(); int n = p.Length; Vector3 s = hold ?? M.Right;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = M.Norm(p[Math.Min(n - 1, i + 1)] - p[Math.Max(0, i - 1)], M.Up);
                s = M.Norm(s - d * Vector3.Dot(s, d), Vector3.Cross(d, Math.Abs(d.Y) > 0.9f ? M.Right : M.Up)); Vector3 t = Vector3.Cross(d, s);
                // The picture runs up and back down again, so it never shows a seam.
                float v = i / (n - 1f) * repeat % 2f; if (v > 1) v = 2 - v;
                for (int k = 0; k <= seg; k++) { double a = k % seg * 2 * Math.PI / seg; float u = Math.Abs(k / (float)seg * 2 - 1); m.Vert(p[i] + (s * (float)Math.Cos(a) + t * ((float)Math.Sin(a) * flat)) * rad[i], Ao(1), At(cell, u0 + u * du, v)); }
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < seg; k++) { int a = i * (seg + 1) + k, b = a + seg + 1; m.Quad(a, a + 1, b + 1, b); }
            int c0 = m.Vert(p[0], Ao(0.7f), At(cell, 0.5f, 0.02f)), c1 = m.Vert(p[n - 1], Ao(0.7f), At(cell, 0.5f, 0.98f)), l = (n - 1) * (seg + 1);
            for (int k = 0; k < seg; k++) { m.Tri(c0, k + 1, k); m.Tri(c1, l + k, l + k + 1); }
            return m.Facing();
        }

        /// <summary>A lumpy ball with the picture wrapped round it; "bulge" pushes the surface in or out.</summary>
        public static MeshData Lump(Vector3 at, Vector3 size, Cell cell, Func<Vector3, float> bulge, int seg = 18, bool polar = false, Quaternion? rot = null)
        {
            var m = new MeshData(); int rings = seg * 2 / 3; Quaternion q = rot ?? Quaternion.Identity;
            for (int y = 0; y <= rings; y++)
                for (int x = 0; x <= seg; x++)
                {
                    double a = Math.PI * y / rings, b = x % seg * 2 * Math.PI / seg; var d = new Vector3((float)(Math.Sin(a) * Math.Cos(b)), (float)(Math.Sin(a) * Math.Sin(b)), (float)Math.Cos(a));
                    if (!polar) d = new Vector3(d.X, d.Z, d.Y);
                    float k = bulge(d); Vector2 uv = polar ? At(cell, 0.5f + d.X * 0.49f * (float)(a / Math.PI) / Math.Max(0.05f, (float)Math.Sin(a)), 0.5f + d.Y * 0.49f * (float)(a / Math.PI) / Math.Max(0.05f, (float)Math.Sin(a))) : At(cell, Math.Abs(x / (float)seg * 2 - 1), 1 - y / (float)rings);
                    m.Vert(at + M.Rotate(q, d * size * k), Ao(M.Clamp(0.55f + (k - 0.75f) * 1.6f, 0.45f, 1f)), uv);
                }
            for (int y = 0; y < rings; y++) for (int x = 0; x < seg; x++) { int i = y * (seg + 1) + x, j = i + seg + 1; if (y > 0) m.Tri(i, i + 1, j + 1); if (y < rings - 1) m.Tri(i, j + 1, j); }
            return m.Facing();
        }

        /// <summary>A length of backbone: bodies, discs between them and the wings and spikes that make it a spine.</summary>
        public static MeshData Spine(Vector3 at, Vector3 dir, float len, int bones, float r)
        {
            var m = new MeshData(); dir = M.Norm(dir, M.Down); Frame(dir, -M.Forward, out Vector3 s, out Vector3 back); float step = len / bones;
            for (int i = 0; i < bones; i++)
            {
                float k = 1 - 0.05f * i, a = r * k; Vector3 c = at + dir * (step * (i + 0.5f)) + s * (float)Math.Sin(i * 1.3) * r * 0.14f, h = dir * step * 0.42f;
                void Add(MeshData x) => m.Add(x, Vector3.Zero, Quaternion.Identity, Vector3.One);
                Add(Tube(new[] { c - h, c - h * 0.72f, c, c + h * 0.72f, c + h }, new[] { a * 0.94f, a * 1.08f, a * 0.8f, a * 1.08f, a * 0.94f }, Cell.Vertebra, 11));
                Add(Tube(new[] { c + h * 0.98f, c + h * 1.2f, c + h * 1.4f }, new[] { a * 0.86f, a * 0.98f, a * 0.86f }, Cell.Gut, 9));
                Add(Tube(new[] { c + back * a * 0.6f, c + back * a * 1.5f + h * 0.3f, c + back * a * 2.2f + h * 0.8f }, new[] { a * 0.42f, a * 0.24f, a * 0.17f }, Cell.Vertebra, 6, s, 0.6f));
                for (int e = -1; e <= 1; e += 2) Add(Tube(new[] { c + (s * e + back * 0.4f) * a * 0.6f, c + (s * e * 1.4f + back * 0.6f) * a, c + (s * e * 1.95f + back * 0.85f) * a }, new[] { a * 0.34f, a * 0.24f, a * 0.15f }, Cell.Vertebra, 6));
                if (i % 2 == 0) Add(Shred(c + s * a * (i % 4 == 0 ? 0.9f : -0.9f), M.Norm(dir + s * (i % 4 == 0 ? 0.5f : -0.5f), dir), back, a * 2.4f, a * 0.5f, Cell.Muscle, i + 3));
            }
            m.Add(Shred(at + dir * len, dir, s, r * 3f, r * 0.34f, Cell.Skin, 5), Vector3.Zero, Quaternion.Identity, Vector3.One);
            return m;
        }

        /// <summary>Snapped rib ends that stick out of the bottom of the chest.</summary>
        public static MeshData Ribs(Vector3 at, float r)
        {
            var m = new MeshData();
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 3; i++)
                {
                    float a = 40 + i * 42, len = 0.052f - i * 0.011f; Vector3 o = M.Rotate(M.Yaw(a * e), M.Forward) * new Vector3(1.05f, 1, 0.85f) * r, f = M.Norm(new Vector3(-o.X * 0.4f, -0.09f, -o.Z * 0.5f), M.Down);
                    Vector3 p = at + o + M.Up * 0.012f; m.Add(Tube(new[] { p, p + M.Down * len * 0.5f, p + M.Down * len * 0.8f + f * len * 0.3f, p + M.Down * len + f * len * 0.62f }, new[] { 0.0085f, 0.008f, 0.0072f, 0.0022f }, Cell.Bone, 7, o, 0.7f), Vector3.Zero, Quaternion.Identity, Vector3.One);
                }
            return m;
        }

        /// <summary>A snapped bone with a splintered end.</summary>
        public static MeshData Shard(Vector3 at, Vector3 dir, float len, float r, int seed)
        {
            Frame(dir, M.Up, out Vector3 s, out Vector3 t);
            MeshData m = Tube(new[] { at, at + dir * len * 0.35f, at + dir * len * 0.75f }, new[] { r * 1.1f, r, r * 1.02f }, Cell.Bone, 9);
            for (int i = 0; i < 4; i++) { double a = i * 1.57 + H(seed, i); Vector3 o = s * (float)Math.Cos(a) + t * (float)Math.Sin(a), p = at + dir * len * 0.7f + o * r * 0.55f; m.Add(Tube(new[] { p, p + dir * len * 0.15f, p + dir * len * (0.2f + 0.35f * H(seed, i + 9)) + o * r * 0.1f }, new[] { r * 0.55f, r * 0.4f, r * 0.05f }, Cell.Bone, 5, o, 0.45f), Vector3.Zero, Quaternion.Identity, Vector3.One); }
            m.Add(Lump(at + dir * len * 0.74f, new Vector3(r * 0.62f), Cell.Clot, d => 0.8f + 0.4f * MeshData.Hash(d * 2), 8), Vector3.Zero, Quaternion.Identity, Vector3.One);
            return m;
        }

        /// <summary>A pile of intestine.</summary>
        public static MeshData Coil(Vector3 at, float size, float r, int n, int seed)
        {
            var p = new Vector3[n]; var w = new float[n];
            for (int i = 0; i < n; i++)
            {
                double t = i / (n - 1.0) * Math.PI * 2 * 3.5; float k = 0.6f + 0.4f * (float)Math.Sin(t * 0.63 + seed);
                p[i] = at + new Vector3((float)Math.Cos(t) * k, (float)Math.Sin(t * 1.37 + seed) * 0.42f, (float)Math.Sin(t) * k * 0.85f) * size; w[i] = r * (0.86f + 0.2f * (float)Math.Abs(Math.Sin(i * 1.15)));
            }
            return Tube(p, w, Cell.Gut, 9, null, 1, 0, 1, 7);
        }

        // ---------------------------------------------------------------- loose organs

        public static MeshData Organ(Part p)
        {
            switch (p)
            {
                case Part.Heart:
                    MeshData heart = Lump(Vector3.Zero, new Vector3(0.05f, 0.062f, 0.044f), Cell.Heart, d => (1 - 0.34f * M.Clamp01(-d.Y)) * (1 + 0.1f * M.Clamp01(d.Y + 0.2f) * Math.Abs(d.X)) * (0.96f + 0.08f * MeshData.Hash(d * 0.8f)), 20, false, M.Euler(10, 0, 18));
                    return Of(heart, Tube(new[] { new Vector3(0, 0.045f, 0), new Vector3(0.002f, 0.078f, 0.004f), new Vector3(0.022f, 0.094f, 0.002f), new Vector3(0.04f, 0.084f, -0.006f) }, new[] { 0.017f, 0.0145f, 0.013f, 0.012f }, Cell.Gut, 9), Tube(new[] { new Vector3(-0.018f, 0.042f, 0.012f), new Vector3(-0.024f, 0.074f, 0.014f), new Vector3(-0.034f, 0.088f, 0.01f) }, new[] { 0.013f, 0.0105f, 0.01f }, Cell.Skin, 8), Tube(new[] { new Vector3(-0.034f, 0.026f, -0.012f), new Vector3(-0.046f, 0.052f, -0.014f) }, new[] { 0.011f, 0.009f }, Cell.Muscle, 7));
                case Part.Guts: return Coil(Vector3.Zero, 0.085f, 0.02f, 62, 1);
                case Part.Brain: return Of(Lump(Vector3.Zero, new Vector3(0.062f, 0.05f, 0.075f), Cell.Brain, d => (1 - 0.2f * (float)Math.Exp(-d.X * d.X * 90) * M.Clamp01(d.Y + 0.5f)) * (0.95f + 0.1f * MeshData.Hash(d * 1.7f)), 22), Lump(new Vector3(0, -0.03f, -0.05f), new Vector3(0.036f, 0.022f, 0.026f), Cell.Brain, d => 1, 12), Shred(new Vector3(0, -0.035f, -0.03f), M.Down, M.Right, 0.06f, 0.012f, Cell.Gut, 3));
                case Part.Eye: return Of(Lump(Vector3.Zero, new Vector3(0.036f), Cell.Eye, d => d.Z > 0.86f ? 1.0f + (d.Z - 0.86f) * 0.6f : 1, 18, true), Shred(new Vector3(0, 0, -0.033f), -M.Forward, M.Right, 0.09f, 0.0085f, Cell.Gut, 8), Shred(new Vector3(0.012f, 0.008f, -0.03f), M.Norm(new Vector3(0.4f, 0.2f, -1), M.Down), M.Up, 0.05f, 0.009f, Cell.Muscle, 11), Shred(new Vector3(-0.012f, 0, -0.03f), M.Norm(new Vector3(-0.5f, 0, -1), M.Down), M.Up, 0.04f, 0.009f, Cell.Muscle, 14));
                case Part.Bone: return Of(Shard(new Vector3(0, 0, -0.03f), M.Forward, 0.09f, 0.0125f, 4), Lump(new Vector3(0, 0, -0.04f), new Vector3(0.02f, 0.017f, 0.018f), Cell.Bone, d => 1 - 0.2f * (float)Math.Exp(-d.X * d.X * 25), 12), Shred(new Vector3(0.01f, 0, -0.02f), new Vector3(0.2f, 0, 1), M.Up, 0.05f, 0.011f, Cell.Muscle, 2));
                default: return Of(Lump(Vector3.Zero, new Vector3(0.05f, 0.032f, 0.042f), Cell.Meat, d => 0.75f + 0.55f * MeshData.Hash(new Vector3((float)Math.Round(d.X * 2), (float)Math.Round(d.Y * 2), (float)Math.Round(d.Z * 2))), 14), Shred(new Vector3(0.03f, 0, 0), new Vector3(1, 0.1f, 0.2f), M.Up, 0.06f, 0.013f, Cell.Muscle, 6), Shred(new Vector3(-0.03f, 0.005f, 0.01f), new Vector3(-1, 0.1f, 0.5f), M.Up, 0.045f, 0.014f, Cell.Skin, 9));
            }
        }

        /// <summary>The backbone that comes out with a head.</summary>
        public static MeshData HeadSpine() => Spine(new Vector3(0, -0.12f, -0.07f), new Vector3(0, -1, -0.16f), 0.3f, 9, 0.021f);

        // ---------------------------------------------------------------- skins over fur

        /// <summary>
        /// A copy of a surface pushed out a hair for blood to show on. Each triangle takes its pattern from the side it
        /// faces most, so nothing smears. "grow" is how the part is scaled when it is drawn, which arms are.
        /// </summary>
        public static MeshData Shell(MeshData of, float lift, float scale, Vector3 grow)
        {
            var m = new MeshData(); Vector3[] n = of.Normals(); var map = new Dictionary<(int, int), int>();
            for (int i = 0; i < of.Tris.Count; i += 3)
            {
                Vector3 f = Vector3.Abs(Vector3.Cross((of.Pos[of.Tris[i + 1]] - of.Pos[of.Tris[i]]) * grow, (of.Pos[of.Tris[i + 2]] - of.Pos[of.Tris[i]]) * grow)); int ax = f.X > f.Y && f.X > f.Z ? 0 : f.Y > f.Z ? 1 : 2;
                for (int k = 0; k < 3; k++)
                {
                    int v = of.Tris[i + k]; if (map.TryGetValue((v, ax), out int id)) { m.Tris.Add(id); continue; }
                    Vector3 p = of.Pos[v] * grow; Vector2 uv = ax == 0 ? new Vector2(p.Z, p.Y) : ax == 1 ? new Vector2(p.X + 0.37f, p.Z) : new Vector2(p.X, p.Y + 0.61f);
                    map[(v, ax)] = id = m.Vert(of.Pos[v] + n[v] * lift, Vector3.One, uv * scale); m.Tris.Add(id);
                }
            }
            return m;
        }

        /// <summary>Cuts a round patch out of a surface and puts a picture on it, so a wound follows the body.</summary>
        public static MeshData Patch(MeshData of, Vector3 at, Vector3 face, float r, Cell cell, float lift)
        {
            var m = new MeshData(); Vector3[] n = of.Normals(); Frame(face, M.Up, out Vector3 s, out Vector3 t); var map = new Dictionary<int, int>();
            float Far(Vector3 p) => Math.Max(Math.Abs(Vector3.Dot(p - at, s)), Math.Abs(Vector3.Dot(p - at, t)));
            int V(int i)
            {
                if (map.TryGetValue(i, out int k)) return k;
                Vector3 p = of.Pos[i]; return map[i] = m.Vert(p + n[i] * lift, Vector3.One, At(cell, Vector3.Dot(p - at, s) / r * 0.5f + 0.5f, Vector3.Dot(p - at, t) / r * 0.5f + 0.5f));
            }
            for (int i = 0; i < of.Tris.Count; i += 3)
            {
                int a = of.Tris[i], b = of.Tris[i + 1], c = of.Tris[i + 2];
                if (Vector3.Dot(n[a], face) < 0.15f || Vector3.Dot(n[b], face) < 0.15f || Vector3.Dot(n[c], face) < 0.15f || Math.Min(Far(of.Pos[a]), Math.Min(Far(of.Pos[b]), Far(of.Pos[c]))) > r) continue;
                m.Tri(V(a), V(b), V(c));
            }
            return m;
        }
    }
}
