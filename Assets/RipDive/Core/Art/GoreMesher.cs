using System;
using System.Collections.Generic;
using System.Numerics;

namespace RipDive.Core
{
    /// <summary>
    /// Turns the state of the blood into plain meshes for the view. Splats use blood.png, guts and torn fibres use
    /// flesh.png, both lit and wet. In confetti mode the same lists become scraps of coloured paper.
    /// </summary>
    public static class GoreMesher
    {
        private static readonly int[] Party = { 0xFFC21A, 0x3FA9F5, 0xFF4FA0, 0x5DBB3F, 0x8E5BE0, 0xFF8A2B };
        private static Vector3 Tone(Gore g, int hue) => g.Style == 1 ? MeshData.Rgb(Party[hue % Party.Length]) : Vector3.One;
        private static float H(int seed, int k) => MeshData.Hash(new Vector3(seed * 0.37f, k * 0.91f, 3));

        /// <summary>Cells of blood.png: 0-5 splats, 6-9 slanted, 10-11 pools, 12-13 runs, 14 mist, 15 plain.</summary>
        private static Vector2 At(int cell, float u, float v) => new Vector2((cell % 4 + M.Lerp(0.006f, 0.994f, u)) / 4f, 1 - (cell / 4 + 1 - M.Lerp(0.006f, 0.994f, v)) / 4f);

        /// <summary>Drops in the air: beads pulled out along the way they fly.</summary>
        public static void Drops(Gore g, MeshData m)
        {
            m.Clear(); Vector2 uv = At(15, 0.5f, 0.5f);
            foreach (Gore.Drop d in g.Drops)
            {
                float v = d.Vel.Length(); Vector3 f = v > 0.1f ? d.Vel / v : M.Down, s = M.Norm(Vector3.Cross(f, Math.Abs(f.Y) > 0.9f ? M.Forward : M.Up), M.Right), t = Vector3.Cross(f, s), c = Tone(g, d.Hue);
                float w = d.Size * 0.62f, len = d.Size * (1f + Math.Min(5f, v * 0.75f));
                if (g.Style == 1) { w = 0.016f; len = 0.016f; double a = d.Life * 14 + d.Hue; Vector3 q = s * (float)Math.Cos(a) + t * (float)Math.Sin(a); t = Vector3.Cross(f, q) * 0.05f; s = q; }
                int o = m.Vert(d.Pos + f * d.Size, c, uv);
                for (int j = 0; j < 2; j++) for (int i = 0; i < 5; i++) { float a = i * 1.2566f, k = j == 0 ? w : w * 0.62f; m.Vert(d.Pos + (j == 0 ? f * d.Size * 0.35f : f * (len * -0.4f)) + (s * (float)Math.Cos(a) + t * (float)Math.Sin(a)) * k, c, uv); }
                int e = m.Vert(d.Pos - f * len, c, uv);
                for (int i = 0; i < 5; i++) { int a = o + 1 + i, b = o + 1 + (i + 1) % 5; m.Tri(o, b, a); m.Quad(a, b, b + 5, a + 5); m.Tri(e, a + 5, b + 5); }
            }
        }

        /// <summary>Fine spray, always facing the eye.</summary>
        public static void Mist(Gore g, MeshData m, Vector3 eye)
        {
            m.Clear();
            foreach (Gore.Puff p in g.Mist)
            {
                Vector3 n = M.Norm(eye - p.Pos, M.Forward), s = M.Norm(Vector3.Cross(M.Up, n), M.Right), t = Vector3.Cross(n, s); float a = (float)Math.Cos(p.Turn), b = (float)Math.Sin(p.Turn), k = p.Size * M.Clamp01(p.Life * 6f);
                Quad(m, p.Pos, (s * a + t * b) * k, (t * a - s * b) * k, n, 14, new Vector3(0.62f, 0.5f, 0.5f));
            }
        }

        private static void Quad(MeshData m, Vector3 at, Vector3 x, Vector3 y, Vector3 n, int cell, Vector3 c, float v0 = 0, float v1 = 1)
        {
            int o = m.Vert(at - x - y, c, At(cell, 0, v0)); m.Vert(at + x - y, c, At(cell, 1, v0)); m.Vert(at + x + y, c, At(cell, 1, v1)); m.Vert(at - x + y, c, At(cell, 0, v1));
            if (Vector3.Dot(Vector3.Cross(m.Pos[o + 1] - m.Pos[o], m.Pos[o + 2] - m.Pos[o]), n) < 0) m.Quad(o, o + 3, o + 2, o + 1); else m.Quad(o, o + 1, o + 2, o + 3);
        }

        /// <summary>Everything that has landed.</summary>
        public static void Stains(Gore g, MeshData m)
        {
            m.Clear();
            for (int i = 0; i < g.Stains.Count; i++)
            {
                Gore.Stain s = g.Stains[i]; Vector3 n = s.Normal, x = M.Norm(s.Along - n * Vector3.Dot(s.Along, n), M.Norm(Vector3.Cross(n, M.Forward), M.Right)), y = Vector3.Cross(n, x);
                float dry = M.Clamp01((s.Age - 6f) / 24f), end = M.Clamp01((45f - s.Age) / 4f), size = s.Size * end; if (size < 0.002f) continue;
                // Newer splats sit a hair higher, so two never fight over the same spot. Dried blood goes brown.
                Vector3 at = s.Pos + n * (0.007f + 0.00002f * i), c = g.Style == 1 ? Tone(g, s.Hue) : Vector3.Lerp(Vector3.One, new Vector3(0.62f, 0.66f, 0.7f), dry);
                if (g.Style == 1) { Quad(m, at, x * 0.017f, y * 0.017f, n, 15, c); continue; }
                if (s.Pool) { Quad(m, at, x * size * 1.35f, y * size * 1.35f, n, 10 + s.Seed % 2, c); continue; }
                if (!s.Slant) { double a = H(s.Seed, 1) * 6.283; Vector3 q = x * (float)Math.Cos(a) + y * (float)Math.Sin(a); y = Vector3.Cross(n, q); x = q; }
                Quad(m, at + (s.Slant ? x * size * 0.6f : Vector3.Zero), x * size * 3.2f, y * size * 3.2f, n, s.Slant ? 6 + s.Seed % 4 : s.Seed % 6, c);
                if (s.Drip < 0.015f || Math.Abs(n.Y) > 0.5f) continue;
                Vector3 up = M.Norm(M.Up - n * n.Y, M.Up), side = Vector3.Cross(up, n);
                for (int j = 0; j < 3; j++)
                {
                    float l = s.Drip * (j == 0 ? 1 : 0.35f + 0.5f * H(s.Seed, j)) * end, w = M.Clamp(size * (0.42f - 0.1f * j), 0.006f, 0.034f), off = j == 0 ? 0 : (H(s.Seed, j + 5) - 0.5f) * size * 1.3f, tip = Math.Min(w * 1.1f, l * 0.5f); Vector3 top = at + side * off + n * 0.0006f;
                    // The heavy end keeps its shape while the trail above it stretches.
                    Quad(m, top - up * (l * 0.5f), side * w, up * (l * 0.5f), n, 12 + (s.Seed + j) % 2, c, 0.3f, 1f);
                    Quad(m, top - up * (l + tip), side * w, up * tip, n, 12 + (s.Seed + j) % 2, c, 0f, 0.3f);
                }
            }
        }

        private static readonly Vector3[] Line = new Vector3[34];
        private static readonly float[] Rad = new float[34];

        /// <summary>Guts and stretched flesh.</summary>
        public static void Ropes(Gore g, MeshData m)
        {
            m.Clear();
            if (g.Style != 0) return;
            foreach (Gore.Rope r in g.Ropes)
            {
                float k = M.Clamp01(r.Life / 1.5f); int n = r.P.Length;
                for (int i = 0; i < Line.Length; i++)
                {
                    float t = i * (n - 1f) / (Line.Length - 1); int a = Math.Min(n - 2, (int)t); t -= a;
                    Line[i] = Curve(r.P[Math.Max(0, a - 1)], r.P[a], r.P[a + 1], r.P[Math.Min(n - 1, a + 2)], t);
                    // Pouches: a gut is never a clean pipe.
                    Rad[i] = 0.0195f * (0.84f + 0.26f * (float)Math.Abs(Math.Sin(i * 1.08))) * k;
                }
                Tube(m, Line, Rad, Line.Length, Flesh.Cell.Gut, 9, 8f);
            }
            foreach (Gore.Strand s in g.Strands)
            {
                for (int i = 0; i < 5; i++) { float t = i / 4f; Line[i] = Vector3.Lerp(s.A, s.B, t) + M.Down * (0.02f * t * (1 - t)); Rad[i] = s.Size * (0.42f + 2.3f * (t - 0.5f) * (t - 0.5f)); }
                Tube(m, Line, Rad, 5, s.Skin ? Flesh.Cell.Skin : Flesh.Cell.Muscle, 6, 1f);
            }
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

        private static void Tube(MeshData m, Vector3[] p, float[] rad, int n, Flesh.Cell cell, int seg, float repeat)
        {
            int o = m.Pos.Count; Vector3 s = M.Right;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = M.Norm(p[Math.Min(n - 1, i + 1)] - p[Math.Max(0, i - 1)], M.Up);
                s = M.Norm(s - d * Vector3.Dot(s, d), Vector3.Cross(d, Math.Abs(d.Y) > 0.9f ? M.Right : M.Up)); Vector3 t = Vector3.Cross(d, s);
                float v = i / (n - 1f) * repeat % 2f; if (v > 1) v = 2 - v;
                for (int k = 0; k <= seg; k++) { double a = k % seg * 2 * Math.PI / seg; m.Vert(p[i] + (s * (float)Math.Cos(a) + t * (float)Math.Sin(a)) * rad[i], Vector3.One, Flesh.At(cell, Math.Abs(k / (float)seg * 2 - 1), v)); }
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k, b = a + seg + 1; m.Quad(a, a + 1, b + 1, b); }
        }
    }
}
