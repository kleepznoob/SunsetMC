using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Things to wear below the head. They come in the same pieces as the ape, so they tear where the ape tears. Cloth takes
    /// its pattern from Art/atlas_ape, which Tools/Art/coat.js draws; the rest is plain colour.
    /// </summary>
    public static partial class ApeModel
    {
        /// <summary>A strip of the ape's picture. It repeats sideways and runs from A at the top to B at the bottom.</summary>
        private readonly struct Weave { public readonly float A, B; public Weave(int top, int high) { A = 1 - (top + 6) / 2048f; B = 1 - (top + high - 6) / 2048f; } }
        private static readonly Weave Stars = new Weave(0, 448), Beach = new Weave(448, 448), Knit = new Weave(896, 448), Fur = new Weave(1344 + 10, 704 - 20);

        /// <summary>How far cloth stands off the fur.</summary>
        public const float Thick = 0.011f;
        private const float Hem = -0.345f, Long = -0.42f, Up = -0.012f;

        // ---------------------------------------------------------------- fur

        /// <summary>
        /// Lays the fur picture round a shape. "At" says how far round (1 is once) and how far down (0 to 1) a point is.
        /// Triangles that cross the seam at the back get corners of their own.
        /// </summary>
        private static MeshData Hairy(MeshData m, Func<Vector3, Vector2> at, int times)
        {
            var o = new MeshData(); var made = new Dictionary<(int, bool), int>();
            int V(int i, bool over) { if (made.TryGetValue((i, over), out int k)) return k; Vector2 t = at(m.Pos[i]); return made[(i, over)] = o.Vert(m.Pos[i], m.Col[i], new Vector2((t.X + (over ? 1 : 0)) * times, M.Lerp(Fur.A, Fur.B, M.Clamp01(t.Y)))); }
            for (int i = 0; i < m.Tris.Count; i += 3)
            {
                float a = at(m.Pos[m.Tris[i]]).X, b = at(m.Pos[m.Tris[i + 1]]).X, c = at(m.Pos[m.Tris[i + 2]]).X, hi = Math.Max(a, Math.Max(b, c)); bool seam = hi - Math.Min(a, Math.Min(b, c)) > 0.5f;
                o.Tri(V(m.Tris[i], seam && a < hi - 0.5f), V(m.Tris[i + 1], seam && b < hi - 0.5f), V(m.Tris[i + 2], seam && c < hi - 0.5f));
            }
            return o;
        }

        private static float Turn(float x, float z) => (float)(Math.Atan2(x, z) / (2 * Math.PI)) + 0.5f;
        /// <summary>From the crown down all sides of the head, along the body, and down an arm to the hand.</summary>
        private static Vector2 HeadHair(Vector3 p) { Vector3 d = p - new Vector3(0, 0, -0.03f); return new Vector2(Turn(d.X, d.Z), (float)(Math.Acos(M.Clamp(d.Y / Math.Max(1e-4f, d.Length()), -1, 1)) / Math.PI)); }
        private static Vector2 BodyHair(Vector3 p) => new Vector2(Turn(p.X, p.Z - BodyZ), (0.01f - p.Y) / 0.42f);
        private static Vector2 ArmHair(Vector3 p) => new Vector2(Turn(p.X, p.Y), (p.Z + 0.13f) / 1.26f);

        // ---------------------------------------------------------------- cloth

        /// <summary>A stretch of body between two heights, blown up a little. Dome: -1 rounds off the bottom, 1 the top.</summary>
        private static MeshData Barrel(float top, float bottom, Func<float, float> grow, int rows, int hex, Weave? w = null, int dome = 0, float hem = Hem)
        {
            const int seg = 24; var at = new List<Vector2>();
            if (dome > 0) { at.Add(new Vector2(Waist + 0.045f, 0.07f)); at.Add(new Vector2(Waist + 0.03f, 0.125f)); }
            for (int i = 0; i <= rows; i++) { float y = M.Lerp(top, bottom, i / (float)rows); at.Add(new Vector2(y, Wide(BodyWide, y))); }
            if (dome < 0) { at.Add(new Vector2(Waist - 0.03f, 0.125f)); at.Add(new Vector2(Waist - 0.045f, 0.07f)); }
            var m = new MeshData(); Vector3 c = MeshData.Rgb(hex);
            // The pattern goes round twice, with the middle of it in front.
            Vector2 Uv(float round, float y) => w == null ? default : new Vector2(round * 2, M.Lerp(w.Value.A, w.Value.B, M.Clamp01((Up - y) / (Up - hem))));
            foreach (Vector2 k in at) for (int i = 0; i <= seg; i++) { double a = i % seg * 2 * Math.PI / seg; float g = grow(k.X); m.Vert(new Vector3(Power(Math.Cos(a), 2 / Boxy) * (k.Y + g), k.X, BodyZ + Power(Math.Sin(a), 2 / Boxy) * (k.Y * Deep + g)), c, Uv(i / (float)seg, k.X)); }
            const int n = seg + 1;
            for (int r = 0; r < at.Count - 1; r++) for (int i = 0; i < seg; i++) { int a = r * n + i, b = a + 1; m.Quad(a, b, b + n, a + n); }
            foreach (int r in new[] { 0, at.Count - 1 }) { int mid = m.Vert(new Vector3(0, at[r].X, BodyZ), c, Uv(0.25f, at[r].X)); for (int i = 0; i < seg; i++) { int a = r * n + i, b = a + 1; if (r == 0) m.Tri(mid, b, a); else m.Tri(mid, a, b); } }
            return m.Facing();
        }

        /// <summary>A sleeve along the arm, closed at both ends. The far end is dark inside when it is wide.</summary>
        private static MeshData Sleeve(float[] z, float[] r, Weave w, bool open = false)
        {
            const int seg = 14, n = seg + 1; var m = new MeshData(); Vector3 c = Vector3.One;
            for (int k = 0; k < z.Length; k++) for (int i = 0; i <= seg; i++) { double a = i % seg * 2 * Math.PI / seg; m.Vert(new Vector3((float)Math.Cos(a) * r[k], (float)Math.Sin(a) * r[k], z[k]), c, new Vector2(i / (float)seg, M.Lerp(w.A, w.B, M.Clamp01((z[k] + 0.13f) / 1.2f)))); }
            for (int k = 0; k < z.Length - 1; k++) for (int i = 0; i < seg; i++) { int a = k * n + i; m.Quad(a, a + n, a + n + 1, a + 1); }
            foreach (int k in new[] { 0, z.Length - 1 })
            {
                // Its own corners, so the end can be another colour.
                Vector3 d = open && k > 0 ? MeshData.Rgb(0x1E1233) : c; Vector2 t = open && k > 0 ? default : new Vector2(0.5f, k == 0 ? w.A : w.B); int mid = m.Vert(new Vector3(0, 0, z[k]), d, t), rim = m.Pos.Count;
                for (int i = 0; i < seg; i++) m.Vert(m.Pos[k * n + i], d, t);
                for (int i = 0; i < seg; i++) { int a = rim + i, b = rim + (i + 1) % seg; if (k == 0) m.Tri(mid, a, b); else m.Tri(mid, b, a); }
            }
            return m.Facing();
        }

        /// <summary>A ring that lies flat, wider than it is deep.</summary>
        private static MeshData Hoop(Vector3 at, float wide, float deep, float thick, params int[] stripes)
        {
            const int seg = 24, sub = 8; var m = new MeshData();
            for (int i = 0; i < seg; i++) for (int k = 0; k < sub; k++)
            {
                double a = i * 2 * Math.PI / seg, b = k * 2 * Math.PI / sub; float r = thick * (float)Math.Cos(b);
                m.Vert(at + new Vector3((float)Math.Cos(a) * (wide + r), thick * (float)Math.Sin(b), (float)Math.Sin(a) * (deep + r)), MeshData.Rgb(stripes[i * stripes.Length / seg]));
            }
            for (int i = 0; i < seg; i++) for (int k = 0; k < sub; k++) { int a = i * sub + k, b = (i + 1) % seg * sub + k, c = i * sub + (k + 1) % sub, d = (i + 1) % seg * sub + (k + 1) % sub; m.Quad(a, b, d, c); }
            return m.Facing();
        }

        private static int[] Striped(int a, int b, int n) { var s = new int[24]; for (int i = 0; i < 24; i++) s[i] = i / n % 2 == 0 ? a : b; return s; }

        private static Vector3 Front(float x, float y, float lift) { Vector3 p = OnBelly(x, y, 0); return new Vector3(p.X, p.Y, p.Z + lift); }

        private static MeshData Bare(MeshData m) { for (int i = 0; i < m.Uv.Count; i++) m.Uv[i] = default; return m; }

        /// <summary>One piece of an outfit, or null where it has none.</summary>
        /// <param name="covers">Cloth hides the fur, so blood and wounds go on the cloth.</param>
        public static PartMesh Outfit(string id, Bone bone, bool covers)
        {
            bool chest = bone == Bone.Chest, hips = bone == Bone.Hips, upper = bone == Bone.UpperL || bone == Bone.UpperR, fore = bone == Bone.ForeL || bone == Bone.ForeR;
            var cloth = new List<MeshData>(); var bits = new List<MeshData>(); var extra = new MeshData(); float r = ArmR + 0.01f; const int cream = 0xF6F1E6, gold = 0xFFC21A;
            void Bit(MeshData m) => bits.Add(m); float Even(float y) => Thick; Vector3 neck = new Vector3(0, 0.002f, -0.012f);
            switch (id)
            {
                case "bowtie":
                    if (!chest) break;
                    Bit(Hoop(neck + M.Down * 0.006f, 0.098f, 0.086f, 0.0095f, 0x2B2733)); Vector3 tie = new Vector3(0, -0.034f, 0.098f);
                    for (int s = -1; s <= 1; s += 2) { var wing = new MeshData(); wing.Add(MeshData.Tube(new[] { V(0.008f * s, 0, 0), V(0.03f * s, 0.002f, 0), V(0.075f * s, 0, 0), V(0.083f * s, 0, 0) }, new[] { 0.011f, 0.022f, 0.042f, 0.034f }, 0xE23B3B, 12), tie, M.Euler(0, 9 * s, 0), new Vector3(1, 1, 0.42f)); Bit(wing); foreach (Vector2 d in new[] { new Vector2(0.036f, 0.008f), new Vector2(0.058f, -0.013f), new Vector2(0.063f, 0.016f) }) extra.Add(MeshData.Ball(tie + new Vector3(d.X * s, d.Y, 0.0135f + d.X * 0.06f - 0.003f), new Vector3(0.0062f, 0.0062f, 0.0032f), cream, 8), Vector3.Zero, Quaternion.Identity, Vector3.One); }
                    Bit(MeshData.Ball(tie + M.Forward * 0.004f, new Vector3(0.0165f, 0.0195f, 0.015f), 0xB82531, 10));
                    break;
                case "scarf":
                    if (!chest) break;
                    Bit(Hoop(neck, 0.108f, 0.096f, 0.033f, Striped(0x1E9E8A, cream, 3)));
                    // Two ends hang down in front, one longer than the other.
                    foreach (var (x, n, tilt) in new[] { (0.05f, 5, -4f), (0.092f, 3, 9f) })
                    {
                        Quaternion q = M.Euler(0, 0, tilt); Vector3 top = Front(x, -0.03f, 0); top.Z = Math.Max(top.Z, 0.085f);
                        for (int i = 0; i < n; i++) { float y = -0.036f - i * 0.034f; Bit(MeshData.Block(Front(x + (y + 0.03f) * M.Sin(-tilt * (float)(Math.PI / 180)) * 1.2f, y, 0.014f - x * 0.05f), new Vector3(0.056f, 0.0345f, 0.018f), i % 2 == 0 ? cream : 0x1E9E8A, q)); }
                        float low = -0.036f - (n - 0.5f) * 0.034f; for (int i = -2; i <= 2; i++) { Vector3 f = Front(x + (low + 0.03f) * M.Sin(-tilt * (float)(Math.PI / 180)) * 1.2f + i * 0.0115f, low, 0.014f - x * 0.05f); Bit(MeshData.Tube(new[] { f, f + M.Down * 0.02f }, new[] { 0.0042f, 0.0028f }, n % 2 == 1 ? cream : 0x1E9E8A, 5)); }
                    }
                    break;
                case "xmas":
                    if (chest) { cloth.Add(Barrel(Up, Waist, Even, 6, 0xFFFFFF, Knit, -1)); Bit(Hoop(neck, 0.1f, 0.09f, 0.026f, Striped(cream, 0xDAD3C2, 1))); }
                    if (hips) { cloth.Add(Barrel(Waist, Hem + 0.02f, Even, 4, 0xFFFFFF, Knit, 1)); Bit(Barrel(Hem + 0.026f, Hem - 0.006f, _ => Thick + 0.006f, 1, cream)); }
                    if (upper) cloth.Add(Sleeve(new[] { -0.11f, -0.075f, 0.02f, 0.5f, 1f, 1.085f, 1.13f }, new[] { r * 0.4f, r * 0.8f, r, r * 1.05f, r, r * 0.8f, r * 0.4f }, Knit));
                    if (fore) { cloth.Add(Sleeve(new[] { -0.13f, -0.085f, 0, 0.4f, 0.82f }, new[] { r * 0.4f, r * 0.8f, r, r * 1.06f, r }, Knit)); Bit(MeshData.Tube(new[] { Along(0.79f), Along(0.845f), Along(0.9f) }, new[] { r + 0.005f, r + 0.007f, r + 0.003f }, cream, 14)); }
                    break;
                case "beach":
                    if (chest)
                    {
                        cloth.Add(Barrel(Up, Waist, Even, 6, 0xFFFFFF, Beach, -1)); Bit(Hoop(neck + M.Down * 0.004f, 0.102f, 0.092f, 0.013f, 0x0E8386));
                        for (int s = -1; s <= 1; s += 2) Bit(MeshData.Tube(new[] { new Vector3(0.012f * s, -0.018f, 0.104f), new Vector3(0.05f * s, -0.032f, 0.108f), new Vector3(0.076f * s, -0.052f, 0.108f) }, new[] { 0.013f, 0.019f, 0.004f }, 0x0E8386, 7));
                    }
                    if (hips) cloth.Add(Barrel(Waist, Hem, y => Thick + (Waist - y) * 0.05f, 4, 0xFFFFFF, Beach, 1));
                    if (chest || hips)
                    {
                        float a = chest ? -0.045f : Waist, b = chest ? Waist : Hem + 0.003f; extra.Add(MeshData.Tube(new[] { Front(0, a, Thick + 0.001f), Front(0, (a + b) * 0.5f, Thick + 0.001f), Front(0, b, Thick + (chest ? 0.001f : 0.007f)) }, new[] { 0.003f, 0.003f, 0.003f }, Dark, 5), Vector3.Zero, Quaternion.Identity, Vector3.One);
                        foreach (float y in chest ? new[] { -0.075f, -0.125f, -0.175f } : new[] { -0.245f, -0.295f }) Bit(MeshData.Ball(Front(0.011f, y, Thick + 0.003f), new Vector3(0.0072f, 0.0072f, 0.004f), cream, 8));
                    }
                    if (upper) { cloth.Add(Sleeve(new[] { -0.11f, -0.075f, 0.02f, 0.35f, 0.66f }, new[] { r * 0.4f, r * 0.8f, r, r * 1.12f, r * 1.22f }, Beach)); }
                    break;
                case "robe":
                    if (chest) { cloth.Add(Barrel(Up, Waist, Even, 6, 0xFFFFFF, Stars, -1, Long)); Bit(Hoop(neck, 0.102f, 0.092f, 0.02f, gold)); }
                    if (hips)
                    {
                        // All the way down and wider at the bottom, with a rope round the middle.
                        cloth.Add(Barrel(Waist, Long, y => Thick + 0.055f * (float)Math.Pow(M.Clamp01((Waist - y) / 0.208f), 1.3), 7, 0xFFFFFF, Stars, 1, Long)); float w = Wide(BodyWide, -0.225f) + Thick, low = Wide(BodyWide, -0.415f);
                        Bit(Hoop(new Vector3(0, -0.225f, BodyZ), w * 0.985f, w * Deep + 0.012f, 0.0105f, Striped(gold, 0xD9971A, 1))); Bit(Barrel(-0.408f, -0.426f, _ => Thick + 0.06f, 1, gold));
                        Vector3 k = Front(0.05f, -0.228f, Thick + 0.012f); Bit(MeshData.Ball(k, new Vector3(0.017f, 0.017f, 0.015f), gold, 9)); foreach (float x in new[] { -0.014f, 0.016f }) Bit(MeshData.Tube(new[] { k, k + new Vector3(x, -0.05f, 0.009f), k + new Vector3(x * 1.4f, -0.095f, 0.021f) }, new[] { 0.007f, 0.007f, 0.011f }, gold, 7));
                    }
                    if (upper) cloth.Add(Sleeve(new[] { -0.11f, -0.075f, 0.02f, 0.5f, 1f, 1.085f, 1.13f }, new[] { r * 0.4f, r * 0.8f, r, r * 1.05f, r * 1.06f, r * 0.84f, r * 0.4f }, Stars));
                    if (fore) { cloth.Add(Sleeve(new[] { -0.13f, -0.085f, 0, 0.3f, 0.6f, 0.86f }, new[] { r * 0.4f, r * 0.84f, r * 1.06f, r * 1.14f, r * 1.4f, r * 1.78f }, Stars, true)); Bit(Ring(new Vector3(0, 0, 0.86f), r * 1.78f, 0.006f, gold)); }
                    break;
                case "cape":
                    if (!chest) break;
                    const int cols = 10, rows = 9; var front = new int[rows + 1, cols + 1]; var back = new int[rows + 1, cols + 1]; var cape = new MeshData();
                    Vector3 On(float u, float v, float lift)
                    {
                        float x = u * M.Lerp(0.118f, 0.25f, (float)Math.Pow(v, 0.8)), y = -0.012f - v * 0.42f, z = -0.128f + 0.075f * u * u * (1 - v * 0.55f) - 0.12f * v * v - 0.012f * M.Sin(u * 9f) * v;
                        // It lies on the back, never in it, and goes over the shoulders.
                        float w = Wide(BodyWide, y), back = 2 * BodyZ - OnBelly(M.Clamp(x, -w * 0.97f, w * 0.97f), y, 0.016f).Z; return new Vector3(x, y, Math.Min(z, back) - 0.03f * u * u * M.Clamp01(1 - v * 2.2f) - lift);
                    }
                    for (int j = 0; j <= rows; j++) for (int i = 0; i <= cols; i++) { float u = i * 2f / cols - 1, v = j / (float)rows; front[j, i] = cape.Vert(On(u, v, 0.004f), MeshData.Rgb(0xD8252F)); back[j, i] = cape.Vert(On(u, v, -0.004f), MeshData.Rgb(gold)); }
                    for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) { cape.Quad(front[j, i], front[j, i + 1], front[j + 1, i + 1], front[j + 1, i]); cape.Quad(back[j, i], back[j + 1, i], back[j + 1, i + 1], back[j, i + 1]); }
                    for (int i = 0; i < cols; i++) { cape.Quad(front[0, i + 1], front[0, i], back[0, i], back[0, i + 1]); cape.Quad(front[rows, i], front[rows, i + 1], back[rows, i + 1], back[rows, i]); }
                    for (int j = 0; j < rows; j++) { cape.Quad(front[j, 0], front[j + 1, 0], back[j + 1, 0], back[j, 0]); cape.Quad(front[j + 1, cols], front[j, cols], back[j, cols], back[j + 1, cols]); }
                    Bit(cape.Facing()); Bit(Hoop(neck + M.Down * 0.002f, 0.106f, 0.094f, 0.0125f, 0xD8252F)); for (int s = -1; s <= 1; s += 2) Bit(MeshData.Ball(new Vector3(0.05f * s, -0.012f, 0.082f), new Vector3(0.02f, 0.02f, 0.013f), gold, 10));
                    // The Z of the game on the back, in its own pixels.
                    for (int y = 0; y < 7; y++) for (int x = 0; x < 5; x++) if (Ascii.Dot('Z', x, y)) { float u0 = (x - 2.5f) * 0.145f, u1 = u0 + 0.146f, v0 = 0.3f + y * 0.062f, v1 = v0 + 0.0625f; Vector3 c = MeshData.Rgb(gold); int a = extra.Vert(On(u0, v0, 0.0075f), c), b = extra.Vert(On(u1, v0, 0.0075f), c), d = extra.Vert(On(u1, v1, 0.0075f), c), e = extra.Vert(On(u0, v1, 0.0075f), c); extra.Quad(a, b, d, e); }
                    break;
                case "duck":
                    if (!hips) break;
                    Bit(Hoop(new Vector3(0, -0.268f, BodyZ), 0.196f, 0.156f, 0.05f, 0xFFD23C)); Vector3 head = new Vector3(0, -0.165f, 0.215f);
                    Bit(MeshData.Tube(new[] { new Vector3(0, -0.262f, 0.175f), new Vector3(0, -0.21f, 0.207f) }, new[] { 0.046f, 0.034f }, 0xFFD23C, 12)); Bit(MeshData.Ball(head, new Vector3(0.05f, 0.048f, 0.05f), 0xFFD23C, 14)); Bit(MeshData.Ball(head + new Vector3(0, -0.006f, 0.052f), new Vector3(0.027f, 0.011f, 0.027f), 0xFF8A2B, 10));
                    for (int s = -1; s <= 1; s += 2) extra.Add(MeshData.Ball(head + new Vector3(0.026f * s, 0.013f, 0.039f), new Vector3(0.0085f, 0.01f, 0.006f), Dark, 8), Vector3.Zero, Quaternion.Identity, Vector3.One);
                    Bit(MeshData.Tube(new[] { new Vector3(0, -0.25f, -0.2f), new Vector3(0, -0.205f, -0.255f) }, new[] { 0.034f, 0.004f }, 0xFFD23C, 9));
                    break;
                case "chain":
                    if (!chest) break;
                    // Beads down to the nut that everything runs on.
                    Vector3 nut = Front(0, -0.155f, 0.02f);
                    for (int i = 0; i < 26; i++)
                    {
                        float t = i / 25f * 2 - 1, k = Math.Abs(t); Vector3 round = neck + new Vector3(M.Sin(t * 3.0f) * -0.1f, -0.002f, -(float)Math.Cos(t * 3.0f) * -0.088f);
                        // Behind the neck it is a ring, in front a v.
                        Vector3 p = k > 0.62f ? neck + new Vector3(Math.Sign(t) * 0.1f * (float)Math.Cos((k - 0.62f) / 0.38f * Math.PI * 0.5), 0.004f, -0.09f * (float)Math.Sin((k - 0.62f) / 0.38f * Math.PI * 0.5)) : Front(Math.Sign(t) * M.Lerp(0.014f, 0.098f, k / 0.62f), M.Lerp(-0.112f, -0.012f, k / 0.62f), 0.012f);
                        if (k <= 0.62f && k > 0.42f) p.Z = M.Lerp(p.Z, neck.Z, (k - 0.42f) / 0.2f); Bit(MeshData.Ball(p, new Vector3(0.0118f, 0.0118f, 0.0118f), i % 2 == 0 ? gold : 0xE8A21A, 7));
                    }
                    extra.Add(ScrapNut(), nut, M.Euler(0, 0, 90), new Vector3(0.44f, 0.44f, 0.36f));
                    break;
            }
            if (cloth.Count + bits.Count + extra.Tris.Count == 0) return null;
            var o = new PartMesh(); var bloody = new MeshData(); bool arm = upper || fore;
            foreach (MeshData m in cloth) { o.Rest.Ink(m, Line * 0.9f); m.Shade(0.7f); o.Fur.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); bloody.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); }
            foreach (MeshData m in bits) { Bare(m); o.Rest.Ink(m, Line * 0.75f); m.Shade(0.72f); o.Rest.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); if (covers) bloody.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); }
            o.Rest.Add(Bare(extra), Vector3.Zero, Quaternion.Identity, Vector3.One);
            if (covers) { o.Soak = Flesh.Shell(bloody, 0.0016f, 2.3f, arm ? ArmGrow : Vector3.One); if (chest) o.Wound = Flesh.Patch(o.Fur, new Vector3(0.05f, -0.13f, 0.13f), M.Norm(new Vector3(0.25f, 0, 1), M.Up), 0.125f, Flesh.Cell.Ribs, 0.012f); }
            return o;
        }

        private static Vector3 Along(float z) => new Vector3(0, 0, z);

        /// <summary>A ring round an arm.</summary>
        private static MeshData Ring(Vector3 at, float wide, float thick, int hex)
        {
            var p = new MeshData(); p.Add(Hoop(Vector3.Zero, wide, wide, thick, hex), at, M.Euler(90, 0, 0), Vector3.One); return p;
        }
    }
}
