using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>Where an eye sits on an enemy: the middle of it, which way it looks, and how big it is.</summary>
    public readonly struct EyeSpot
    {
        public readonly Vector3 At, Way; public readonly float R;
        public EyeSpot(Vector3 at, Vector3 way, float r) { At = at; Way = M.Norm(way, M.Forward); R = r; }
    }

    /// <summary>
    /// The six enemies, from the game maker's own drawings. Each is about one unit from the middle to the edge and looks
    /// along +Z. Eyes are separate, so they can follow you. Corrupt is an ape gone wrong, so it is in metres like the ape.
    /// </summary>
    public static partial class ApeModel
    {
        private const float FoeLine = 0.03f;
        public const int CorruptFur = 0x3A2A52, WormGreen = 0x86C93C, WormBelly = 0xCFE88A;

        private static MeshData Inked(float line, params MeshData[] parts)
        {
            var o = new MeshData();
            foreach (MeshData m in parts) { m.Shade(0.72f); o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); }
            foreach (MeshData m in parts) o.Ink(m, line);
            return o;
        }

        /// <summary>A pen line in the air.</summary>
        private static MeshData Pen(int hex, float thick, params Vector3[] through)
        {
            // Smooth it: three points between every two.
            var p = new List<Vector3>();
            for (int i = 0; i < through.Length - 1; i++)
            {
                Vector3 a = through[Math.Max(0, i - 1)], b = through[i], c = through[i + 1], d = through[Math.Min(through.Length - 1, i + 2)];
                for (int k = 0; k < 4; k++) { float t = k / 4f; p.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); }
            }
            p.Add(through[through.Length - 1]); var r = new float[p.Count];
            for (int i = 0; i < r.Length; i++) r[i] = thick * (i == 0 || i == r.Length - 1 ? 0.45f : 1f);
            return MeshData.Tube(p.ToArray(), r, hex, 7);
        }

        // ---------------------------------------------------------------- eyes

        /// <summary>The still part of a ring eye: a dark rim round a white ball. One unit across the middle to the rim.</summary>
        public static MeshData EyeWhite()
        {
            var o = new MeshData(); MeshData rim = MeshData.Ball(Vector3.Zero, V(1, 1, 0.24f), Dark, 26), white = MeshData.Ball(V(0, 0, 0.05f), V(0.87f, 0.87f, 0.28f), White, 26); white.Shade(0.88f);
            o.Add(rim, Vector3.Zero, Quaternion.Identity, Vector3.One); o.Add(white, Vector3.Zero, Quaternion.Identity, Vector3.One); return o;
        }

        /// <summary>The part that looks at you: the inner ring.</summary>
        public static MeshData EyeRing()
        {
            var o = new MeshData(); o.Add(MeshData.Ball(V(0, 0, 0.2f), V(0.56f, 0.56f, 0.16f), Dark, 22), Vector3.Zero, Quaternion.Identity, Vector3.One);
            o.Add(MeshData.Ball(V(0, 0, 0.25f), V(0.36f, 0.36f, 0.15f), White, 18), Vector3.Zero, Quaternion.Identity, Vector3.One); return o;
        }

        /// <summary>One of Marsh's: four sides, and a dark half that slides about.</summary>
        public static MeshData SquareWhite() => Slant(0.8f, 0.92f, 0, White, Dark, 0.1f);
        public static MeshData SquareDark() => Slant(0.36f, 0.86f, 0.03f, Dark, Dark, 0);

        private static MeshData Slant(float w, float h, float z, int hex, int edge, float rim)
        {
            var o = new MeshData();
            void Plate(float ww, float hh, float zz, int c) { MeshData b = MeshData.Block(V(0, 0, zz), V(ww * 2, hh * 2, 0.08f), c); for (int i = 0; i < b.Pos.Count; i++) { Vector3 p = b.Pos[i]; b.Pos[i] = V(p.X * (1 + 0.1f * p.Y) - p.Y * 0.16f, p.Y, p.Z); } o.Add(b, Vector3.Zero, Quaternion.Identity, Vector3.One); }
            if (rim > 0) Plate(w + rim, h + rim, z, edge); Plate(w, h, z + 0.03f, hex); return o;
        }

        // ---------------------------------------------------------------- the easy ones

        public static readonly EyeSpot[] CubeyEyes = { new EyeSpot(V(0.28f, 0.2f, 0.82f), V(0, 0, 1), 0.38f), new EyeSpot(V(0.82f, 0.2f, 0.28f), V(1, 0, 0), 0.38f) };

        /// <summary>Three by three on every side. A corner points at you, so there is an eye on each side of it.</summary>
        public static MeshData Cubey()
        {
            const float half = 0.76f, pitch = half * 2 / 3f; int[] paint = { 0xFFD84A, 0xF2F0E6, 0xFF7A59, 0x8E6BFF, 0x35CFC0, 0xFF8AC4 };
            var o = new MeshData(); MeshData core = MeshData.Block(Vector3.Zero, new Vector3(half * 2), 0x2A2338); o.Add(core, Vector3.Zero, Quaternion.Identity, Vector3.One);
            var tiles = new MeshData();
            for (int f = 0; f < 6; f++)
            {
                MeshData.Axis(f, out Vector3 n, out Vector3 u, out Vector3 v);
                for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
                {
                    Vector3 at = n * half + (u * a + v * b) * pitch, size = (Vector3.Abs(u) + Vector3.Abs(v)) * (pitch * 0.84f) + Vector3.Abs(n) * 0.045f; MeshData t = MeshData.Block(at, size, paint[f]);
                    // Not every tile got the same amount of paint.
                    float k = 0.86f + 0.14f * MeshData.Hash(at * 3f + n); for (int i = 0; i < t.Col.Count; i++) t.Col[i] *= k;
                    tiles.Add(t, Vector3.Zero, Quaternion.Identity, Vector3.One);
                }
            }
            tiles.Shade(0.8f); o.Add(tiles, Vector3.Zero, Quaternion.Identity, Vector3.One); o.Ink(MeshData.Block(Vector3.Zero, new Vector3(half * 2 + 0.05f), 0), FoeLine);
            return o;
        }

        public static readonly EyeSpot[] DiscEyes = { new EyeSpot(V(0.46f, 0.32f, 0.1f), V(0, 0, 1), 0.31f), new EyeSpot(V(-0.46f, 0.2f, 0.1f), V(0, 0, 1), 0.31f) };

        /// <summary>A shiny record with two streaks of light across it, and its hub for a nose.</summary>
        public static MeshData Disc()
        {
            const int seg = 64, rings = 9; MeshData edge = MeshData.Tube(new[] { V(0, 0, -0.07f), V(0, 0, 0.07f) }, new[] { 1f, 1f }, 0xAEB6CC, 40); var o = new MeshData();
            edge.Shade(0.8f); o.Add(edge, Vector3.Zero, Quaternion.Identity, Vector3.One);
            for (int side = 1; side >= -1; side -= 2)
            {
                var m = new MeshData();
                for (int r = 0; r <= rings; r++) for (int k = 0; k <= seg; k++)
                {
                    double a = k * 2 * Math.PI / seg; float x = (float)Math.Cos(a), y = (float)Math.Sin(a), t = r / (float)rings, rad = M.Lerp(0.2f, 0.985f, t);
                    // How deep inside a streak this is: they run from the hub to the rim, one opposite the other.
                    float turn = (float)Math.Abs(M.Wrap((float)(a * 180 / Math.PI) - 122)) % 180; turn = Math.Min(turn, 180 - turn);
                    float shine = M.Clamp01((30 - turn) / 7f), hue = t * 0.85f + turn * 0.004f;
                    Vector3 plain = MeshData.Rgb(r % 2 == 0 ? 0xDFE4F0 : 0xD0D7E8), glow = Rainbow(hue);
                    m.Vert(V(x * rad, y * rad, 0.075f * side), Vector3.Lerp(plain, glow, shine));
                }
                for (int r = 0; r < rings; r++) for (int k = 0; k < seg; k++) { int a = r * (seg + 1) + k, b = a + seg + 1; if (side > 0) m.Quad(a, b, b + 1, a + 1); else m.Quad(a, a + 1, b + 1, b); }
                // Clockwise as seen from the side it faces.
                if (Vector3.Dot(Vector3.Cross(m.Pos[m.Tris[1]] - m.Pos[m.Tris[0]], m.Pos[m.Tris[2]] - m.Pos[m.Tris[0]]), V(0, 0, side)) < 0) for (int i = 0; i < m.Tris.Count; i += 3) { int t = m.Tris[i + 1]; m.Tris[i + 1] = m.Tris[i + 2]; m.Tris[i + 2] = t; }
                o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One);
            }
            o.Ink(MeshData.Tube(new[] { V(0, 0, -0.075f), V(0, 0, 0.075f) }, new[] { 1f, 1f }, 0, 40), FoeLine);
            o.Add(Inked(FoeLine * 0.8f, MeshData.Ball(V(0, 0, 0.06f), V(0.27f, 0.27f, 0.2f), 0xF6F1E6, 20)), Vector3.Zero, Quaternion.Identity, Vector3.One);
            o.Add(Pen(Dark, 0.032f, V(0.5f, -0.38f, 0.085f), V(0.34f, -0.52f, 0.085f), V(0.05f, -0.59f, 0.085f), V(-0.38f, -0.56f, 0.085f)), Vector3.Zero, Quaternion.Identity, Vector3.One);
            return o;
        }

        private static Vector3 Rainbow(float h)
        {
            float C(float o) => 0.62f + 0.38f * (float)Math.Cos((h + o) * 2 * Math.PI); return V(C(0), C(-0.33f), C(0.33f));
        }

        // ---------------------------------------------------------------- the medium ones

        public static readonly EyeSpot[] ShreddyEyes = { new EyeSpot(V(0.62f, 1.06f, 0.12f), V(0.12f, 0.1f, 1), 0.36f), new EyeSpot(V(-0.62f, 1.06f, 0.12f), V(-0.12f, 0.1f, 1), 0.36f) };
        public const float WormR = 0.82f;

        /// <summary>The end of the worm that matters: a round mouth full of teeth, and two eyes on top.</summary>
        public static MeshData ShreddyHead()
        {
            const int seg = 28; var o = new MeshData();
            MeshData skin = MeshData.Tube(new[] { V(0, 0, -0.62f), V(0, 0, -0.35f), V(0, 0, 0.05f), V(0, 0, 0.3f), V(0, 0, 0.42f) }, new[] { WormR * 0.86f, WormR * 0.98f, 1.0f, 1.04f, 0.93f }, WormGreen, seg);
            // The mouth is a hole, so the lid at the front comes off.
            int lid = skin.Pos.Count - 1; for (int i = skin.Tris.Count - 3; i >= 0; i -= 3) if (skin.Tris[i] == lid || skin.Tris[i + 1] == lid || skin.Tris[i + 2] == lid) skin.Tris.RemoveRange(i, 3);
            var stalks = new List<MeshData> { skin };
            foreach (EyeSpot e in ShreddyEyes) { stalks.Add(MeshData.Tube(new[] { V(e.At.X * 0.8f, 0.7f, -0.05f), V(e.At.X, e.At.Y, -0.02f) }, new[] { 0.24f, 0.18f }, WormGreen, 12)); stalks.Add(MeshData.Ball(e.At - V(0, 0, 0.14f), V(0.33f, 0.33f, 0.24f), WormGreen, 16)); }
            o.Add(Inked(FoeLine * 1.3f, stalks.ToArray()), Vector3.Zero, Quaternion.Identity, Vector3.One);

            var throat = new MeshData(); float[] rad = { 0.94f, 0.84f, 0.66f, 0.3f, 0.02f }, deep = { 0.42f, 0.36f, -0.02f, -0.4f, -0.5f }; int[] tint = { 0xC23A4E, 0xA82438, 0x6E1224, 0x35060F, 0x120206 };
            for (int r = 0; r < rad.Length; r++) for (int k = 0; k < seg; k++) { double a = k * 2 * Math.PI / seg; throat.Vert(V((float)Math.Cos(a) * rad[r], (float)Math.Sin(a) * rad[r], deep[r]), MeshData.Rgb(tint[r])); }
            for (int r = 0; r < rad.Length - 1; r++) for (int k = 0; k < seg; k++) { int a = r * seg + k, b = r * seg + (k + 1) % seg; throat.Quad(a, a + seg, b + seg, b); }
            if (Vector3.Cross(throat.Pos[throat.Tris[1]] - throat.Pos[throat.Tris[0]], throat.Pos[throat.Tris[2]] - throat.Pos[throat.Tris[0]]).Z < 0) for (int i = 0; i < throat.Tris.Count; i += 3) { int t = throat.Tris[i + 1]; throat.Tris[i + 1] = throat.Tris[i + 2]; throat.Tris[i + 2] = t; }
            o.Add(throat, Vector3.Zero, Quaternion.Identity, Vector3.One);

            var teeth = new List<MeshData>();
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 20 - row * 5; i++)
                {
                    double a = (i + row * 0.5) * 2 * Math.PI / (20 - row * 5); var d = V((float)Math.Cos(a), (float)Math.Sin(a), 0); float k = 0.8f + 0.4f * MeshData.Hash(V(i, row, 3)), root = row == 0 ? 0.9f : 0.68f;
                    teeth.Add(MeshData.Tube(new[] { d * root + V(0, 0, 0.38f - row * 0.32f), d * (root - 0.27f * k) + V(0, 0, 0.44f - row * 0.3f) }, new[] { 0.115f, 0.008f }, 0xFFF9E8, 7));
                }
            o.Add(Inked(FoeLine * 0.7f, teeth.ToArray()), Vector3.Zero, Quaternion.Identity, Vector3.One);
            return o;
        }

        /// <summary>
        /// The rest of the worm, through any curve. It is made again every frame, so nothing in here may be slow or leave
        /// anything behind.
        /// </summary>
        public static void WormBody(MeshData m, Vector3[] at, float[] r, float line)
        {
            const int seg = 16; m.Clear(); Vector3 back = MeshData.Rgb(WormGreen), belly = MeshData.Rgb(WormBelly), sun = Vector3.Normalize(V(-0.35f, 0.85f, 0.4f)), side = M.Right; int n = at.Length;
            for (int shell = 0; shell < 2; shell++)
            {
                int o = m.Pos.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector3 d = M.Norm(at[Math.Min(i + 1, n - 1)] - at[Math.Max(i - 1, 0)], M.Up); side = M.Norm(side - d * Vector3.Dot(side, d), M.Right); Vector3 up = Vector3.Cross(d, side);
                    for (int k = 0; k < seg; k++)
                    {
                        double a = 2 * Math.PI * k / seg; Vector3 out1 = side * (float)Math.Cos(a) + up * (float)Math.Sin(a);
                        // Rings round it, like a real one.
                        float fat = r[i] * (i % 2 == 0 ? 1.03f : 0.97f), lit = M.Lerp(0.7f, 1.05f, M.Clamp01(Vector3.Dot(out1, sun) * 0.6f + 0.5f)) * (i % 2 == 0 ? 1f : 0.88f);
                        if (shell == 0) m.Vert(at[i] + out1 * fat, Vector3.Min(Vector3.One, (Math.Sin(a) < -0.55 ? belly : back) * lit)); else m.Vert(at[i] + out1 * (fat + line), Vector3.Zero);
                    }
                }
                for (int i = 0; i < n - 1; i++) for (int k = 0; k < seg; k++) { int a = o + i * seg + k, b = o + i * seg + (k + 1) % seg; if (shell == 0) m.Quad(a, b, b + seg, a + seg); else m.Quad(a, a + seg, b + seg, b); }
                // The flat cut at the bottom.
                int mid = m.Vert(at[0] - (shell == 0 ? Vector3.Zero : M.Norm(at[1] - at[0], M.Up) * line), shell == 0 ? MeshData.Rgb(0xE58A8A) : Vector3.Zero);
                for (int k = 0; k < seg; k++) { int a = o + k, b = o + (k + 1) % seg; if (shell == 0) m.Tri(mid, b, a); else m.Tri(mid, a, b); }
            }
        }

        public static readonly EyeSpot[] MarshEyes = { new EyeSpot(V(0.42f, 0.4f, 0.37f), V(0, 0, 1), 0.215f), new EyeSpot(V(-0.24f, 0.34f, 0.37f), V(0, 0, 1), 0.215f) };

        /// <summary>Two square marshmallows stuck together, the back one turned.</summary>
        public static MeshData Marsh()
        {
            MeshData front = Pillow(0.8f, 0.36f, 0xFFF6F2), back = new MeshData(); back.Add(Pillow(0.86f, 0.3f, 0xF9BFD0), V(0, 0, -0.42f), M.Euler(0, 0, 40), Vector3.One);
            MeshData nose = MeshData.Block(V(-0.2f, -0.13f, 0.36f), V(0.36f, 0.36f, 0.14f), 0xFF9DB8);
            var o = Inked(FoeLine, front, back, nose);
            o.Add(Pen(Dark, 0.032f, V(0.6f, -0.18f, 0.35f), V(0.47f, -0.37f, 0.375f), V(0.26f, -0.5f, 0.375f), V(0.02f, -0.5f, 0.375f), V(-0.12f, -0.46f, 0.375f)), Vector3.Zero, Quaternion.Identity, Vector3.One);
            return o;
        }

        /// <summary>A square with soft edges.</summary>
        private static MeshData Pillow(float half, float deep, int hex)
        {
            const int seg = 36, rows = 12; var m = new MeshData(); Vector3 c = MeshData.Rgb(hex);
            for (int r = 0; r <= rows; r++) for (int k = 0; k < seg; k++)
            {
                double b = Math.PI * r / rows, a = k * 2 * Math.PI / seg; float w = Power(Math.Sin(b), 0.42f);
                m.Vert(V(Power(Math.Cos(a), 0.3f) * half * w, Power(Math.Sin(a), 0.3f) * half * w, Power(Math.Cos(b), 0.42f) * deep), c);
            }
            for (int r = 0; r < rows; r++) for (int k = 0; k < seg; k++) { int a = r * seg + k, b = r * seg + (k + 1) % seg; m.Quad(a, b, b + seg, a + seg); }
            return m.Facing();
        }

        /// <summary>What Marsh spits: a sticky little lump.</summary>
        public static MeshData Goo() => Inked(0.012f, Blob(0, 0, 0, 0.085f, 0.085f, 0.13f, 0xFFB3CC, 12), Blob(0.03f, 0.05f, -0.1f, 0.045f, 0.045f, 0.06f, 0xFFF6F2, 8));

        /// <summary>What is on you after it hits: a thick coat with drips.</summary>
        public static MeshData Coat()
        {
            var o = new MeshData(); foreach (var (x, y, z, r, d) in new[] { (0f, 0.02f, 0.11f, 0.075f, 0.12f), (-0.11f, -0.01f, 0.08f, 0.055f, 0.17f), (0.12f, 0f, 0.05f, 0.06f, 0.1f), (0.05f, 0.03f, -0.13f, 0.07f, 0.15f), (-0.08f, 0.03f, -0.12f, 0.055f, 0.09f) })
                o.Add(Inked(0.006f, new Sculpt(0.05f).Ball(x, y, z, r, 1, 0.7f, 0.8f).Limb(V(x, y, z), V(x, y - d, z * 1.15f), 0.03f, 0.018f).Skin(0.018f, 0xFFB3CC)), Vector3.Zero, Quaternion.Identity, Vector3.One);
            return o;
        }

        // ---------------------------------------------------------------- the hard ones

        public static readonly EyeSpot[] BombyEyes = { new EyeSpot(V(0.4f, 0.2f, 0.8f), V(0.3f, 0.1f, 1), 0.38f), new EyeSpot(V(-0.4f, 0.2f, 0.8f), V(-0.3f, 0.1f, 1), 0.38f) };
        /// <summary>Where the fuse burns.</summary>
        public static readonly Vector3 BombyTip = V(-0.2f, 1.72f, 0);

        public static MeshData Bomby()
        {
            MeshData body = MeshData.Ball(Vector3.Zero, new Vector3(0.95f), 0x3B3652, 30), cap = MeshData.Tube(new[] { V(0, 0.84f, 0), V(0, 1.12f, 0) }, new[] { 0.27f, 0.27f }, 0x8A90A2, 18);
            var o = Inked(FoeLine, body, cap); void Put(MeshData m) => o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One);
            Put(Inked(FoeLine * 0.5f, Pen(0xE8D9B0, 0.05f, V(0, 1.1f, 0), V(0.05f, 1.24f, 0), V(-0.09f, 1.38f, 0.03f), V(0.03f, 1.52f, 0), BombyTip)));
            // The same w as the ape, in chalk.
            Vector3 On(float x, float y) => V(x, y, (float)Math.Sqrt(Math.Max(0, 0.95f * 0.95f - x * x - y * y)) + 0.012f);
            Put(Pen(0xFFF6E6, 0.034f, On(0.2f, -0.34f), On(0.15f, -0.46f), On(0.07f, -0.47f), On(0, -0.37f), On(-0.07f, -0.47f), On(-0.15f, -0.46f), On(-0.2f, -0.34f)));
            MeshData glint = MeshData.Ball(Vector3.Zero, V(0.13f, 0.07f, 0.02f), 0x8F88B4, 12); Vector3 g = V(0.45f, 0.72f, 0.42f); Put(glint); o.Pos.RemoveRange(o.Pos.Count - glint.Pos.Count, glint.Pos.Count); foreach (Vector3 p in glint.Pos) o.Pos.Add(g + M.Rotate(ApePose.Look(M.Norm(g, M.Up), M.Up), p));
            return o;
        }

        /// <summary>A grin from ear to ear, all of it teeth.</summary>
        public static MeshData Grin(float open)
        {
            const int n = 24; Sculpt clay = Clay(); var o = new MeshData(); const float half = 0.108f; float deep = 0.052f + 0.03f * open;
            float Top(float k) => -0.07f + 0.016f * k * k; float Low(float k) => Top(k) - deep * (float)Math.Sqrt(Math.Max(0, 1 - k * k));
            Vector3 On(float k, float y, float lift) => Face(clay, k * half, y, out Vector3 way) + way * lift;
            int at = o.Pos.Count; for (int r = 0; r <= 4; r++) for (int i = 0; i <= n; i++) { float k = i * 2f / n - 1; o.Vert(On(k, M.Lerp(Top(k), Low(k), r / 4f), 0.003f), MeshData.Rgb(0x4A0716)); }
            for (int r = 0; r < 4; r++) for (int i = 0; i < n; i++) { int a = at + r * (n + 1) + i, b = a + n + 1; o.Quad(a, a + 1, b + 1, b); }
            void Teeth(int count, bool upper)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = (i * 2f / count - 1) * 0.96f, b = ((i + 1) * 2f / count - 1) * 0.96f, m = (a + b) / 2, room = Top(m) - Low(m); Vector3 c = MeshData.Rgb(i % 2 == 0 ? 0xFFF8E2 : 0xF1E6C6);
                    float E(float k) => upper ? Top(k) - 0.001f : Low(k) + 0.001f; float tip = upper ? Top(m) - room * 0.66f : Low(m) + room * 0.6f; float lift = upper ? 0.0065f : 0.005f;
                    int v = o.Vert(On(a, E(a), lift), c); o.Vert(On(b, E(b), lift), c); o.Vert(On(m, tip, lift + 0.003f), c); o.Tri(v, v + 1, v + 2);
                }
            }
            Teeth(9, true); Teeth(8, false);
            for (int i = 0; i < o.Tris.Count; i += 3) if (Vector3.Cross(o.Pos[o.Tris[i + 1]] - o.Pos[o.Tris[i]], o.Pos[o.Tris[i + 2]] - o.Pos[o.Tris[i]]).Z < 0) { int t = o.Tris[i + 1]; o.Tris[i + 1] = o.Tris[i + 2]; o.Tris[i + 2] = t; }
            foreach (Func<float, float> edge in new Func<float, float>[] { Top, Low }) { var p = new Vector3[n + 1]; var w = new float[n + 1]; for (int i = 0; i <= n; i++) { float k = i * 2f / n - 1; p[i] = On(k, edge(k), 0.003f); w[i] = 0.0042f; } o.Add(MeshData.Tube(p, w, Dark, 6), Vector3.Zero, Quaternion.Identity, Vector3.One); }
            return o;
        }

        /// <summary>One sheet of the fire behind its head: an arch of tall spikes.</summary>
        public static MeshData Fire(float wide, float tall, int spikes, int hex, int hot, int seed)
        {
            var m = new MeshData(); var rim = new List<Vector3>(); Vector3 cold = MeshData.Rgb(hex), warm = MeshData.Rgb(hot);
            for (int i = 0; i <= spikes * 2; i++)
            {
                // From low on one side, over the top, to low on the other.
                double a = M.Lerp(-38, 218, i / (spikes * 2f)) * Math.PI / 180; float up = Math.Max(0, (float)Math.Sin(a)), k = i % 2 == 0 ? 0.72f : 1.02f + 0.16f * up + 0.16f * (MeshData.Hash(V(i, seed, 1)) - 0.5f);
                rim.Add(V((float)Math.Cos(a) * wide * k, (float)Math.Sin(a) * (a < 0 || a > Math.PI ? wide * 1.1f : tall) * k, 0));
            }
            foreach (float z in new[] { 0.012f, -0.012f }) { m.Vert(V(0, 0, z), warm); foreach (Vector3 p in rim) m.Vert(p + V(0, 0, z), cold); }
            int half = rim.Count + 1;
            for (int i = 1; i < rim.Count; i++) { m.Tri(0, i + 1, i); m.Tri(half, half + i, half + i + 1); m.Quad(i, i + 1, half + i + 1, half + i); }
            m.Quad(0, 1, half + 1, half); m.Quad(0, half, half + rim.Count, rim.Count); m.Facing();
            var o = new MeshData(); o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); o.Ink(m, 0.011f); return o;
        }

        /// <summary>Torn fur: a jagged hem round the end of something.</summary>
        private static MeshData Shreds(Vector3 at, Vector3 way, Vector3 up, float wide, float deep, float len, int n, int seed)
        {
            var m = new MeshData(); Vector3 s = M.Norm(Vector3.Cross(up, way), M.Right), t = Vector3.Cross(way, s), c = MeshData.Rgb(White); int seg = n * 2;
            for (int row = 0; row < 4; row++) for (int k = 0; k < seg; k++)
            {
                // Down the outside, round the points, and back up the inside.
                double a = k * 2 * Math.PI / seg; bool low = row == 1 || row == 2; float jag = k % 2 == 0 ? 0.65f + 0.7f * MeshData.Hash(V(k, seed, 7)) : 0.12f, r = (row < 2 ? 1f : 0.88f) * (low ? 1.05f : 1f);
                m.Vert(at + (s * ((float)Math.Cos(a) * wide) + t * ((float)Math.Sin(a) * deep)) * r + way * (low ? len * jag : -0.02f), c);
            }
            for (int row = 0; row < 4; row++) for (int k = 0; k < seg; k++) { int a = row * seg + k, b = row * seg + (k + 1) % seg, x = (row + 1) % 4 * seg; m.Quad(a, b, x + (k + 1) % seg, x + k); }
            return m.Facing();
        }

        /// <summary>The body, torn off below the belly.</summary>
        public static PartMesh CorruptBody()
        {
            PartMesh p = Finish(new[] { Trunk(1, Waist), Shreds(V(0, Waist + 0.01f, BodyZ), M.Down, M.Forward, 0.163f, 0.115f, 0.12f, 13, 5) }, new MeshData[0], BodyHair, 2);
            (MeshData panel, MeshData line) = Panel(1, Waist); foreach (MeshData m in new[] { panel, line }) { Bare(m); p.Rest.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); }
            p.Stump = Flesh.Of(WaistStump(M.Down, 0.125f, 14, 9), Flesh.Spine(V(0, -0.215f, -0.05f), V(0, -1, -0.12f), 0.2f, 6, 0.021f), Flesh.Coil(V(0.02f, -0.25f, 0.02f), 0.05f, 0.016f, 30, 4));
            return p;
        }

        public const float CorruptArm = 0.42f;

        /// <summary>An arm along +Z, ragged at the end. "Loose" is the piece that came off: ragged at the start, with a hand.</summary>
        public static PartMesh CorruptLimb(bool loose, bool hand)
        {
            var furs = new List<MeshData> { MeshData.Tube(new[] { V(0, 0, 0), V(0, 0, 0.05f), V(0, 0, CorruptArm * 0.6f), V(0, 0, CorruptArm) }, new[] { ArmR * 0.9f, ArmR, ArmR * 1.02f, ArmR * 0.97f }, White, 14) };
            if (loose) furs.Add(Shreds(V(0, 0, 0.01f), -M.Forward, M.Up, ArmR, ArmR, 0.09f, 7, 11)); if (!loose || hand) furs.Add(Shreds(V(0, 0, CorruptArm), M.Forward, M.Up, ArmR, ArmR, 0.085f, 7, loose ? 17 : hand ? 23 : 29));
            PartMesh p = Finish(furs.ToArray(), new MeshData[0], ArmHair, 1);
            if (hand) p.Rest.Add(Hand().Rest, V(0, 0, CorruptArm + 0.035f), Quaternion.Identity, Vector3.One);
            if (loose) p.Stump = Flesh.Of(Flesh.Stump(V(0, 0, -0.004f), -M.Forward, M.Up, 0.05f, Flesh.Cell.Arm, 9, 61), Flesh.Shard(V(0, 0, 0), -M.Forward, 0.07f, 0.0135f, 63));
            else if (!hand) p.Stump = Flesh.Of(Flesh.Stump(V(0, 0, CorruptArm + 0.004f), M.Forward, M.Up, 0.05f, Flesh.Cell.Arm, 9, 65), Flesh.Shard(V(0, 0, CorruptArm), M.Forward, 0.06f, 0.0135f, 67));
            return p;
        }
    }
}
