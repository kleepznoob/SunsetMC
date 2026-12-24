using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>One body part. The fur is separate so the view can tint it; everything else has its own colours.</summary>
    public sealed class PartMesh
    {
        /// <summary>White fur, tinted by the player's colour.</summary>
        public MeshData Fur = new MeshData();
        /// <summary>Skin, eyes, stitches and the ink outline.</summary>
        public MeshData Rest = new MeshData();
        /// <summary>What shows where the part was torn off. Realistic, lit and wet: see Flesh.</summary>
        public MeshData Stump = new MeshData();
        /// <summary>A thin shell over the fur that turns bloody. Its texture says which spots go first.</summary>
        public MeshData Soak = new MeshData();
        /// <summary>An open wound for apes that are nearly dead. Empty for parts that have none.</summary>
        public MeshData Wound = new MeshData();
    }

    /// <summary>
    /// The ZURBAX ape, from the game maker's own drawing: a round head with big ring eyes and a small w for a smile, one tall body
    /// with a belly panel that nearly fills it, arms like two lengths of pipe, and hands with a thumb and two pointed
    /// fingers. No legs. It comes apart at the neck, the waist and the shoulders. Tools/Export writes it out as OBJ.
    /// Heads sit at the camera, arms run along +Z from joint to joint at a length of one metre.
    /// </summary>
    public static partial class ApeModel
    {
        public const int Skin = 0xE6D6C2, Dark = 0x17131A, White = 0xFFFFFF;
        private const float Line = 0.0085f, Waist = -0.212f, ArmR = 0.056f;
        private static readonly Vector3 ArmGrow = new Vector3(1, 1, ApePose.Upper);

        /// <param name="hair">How the fur picture lies on it.</param>
        /// <param name="times">How often that goes round.</param>
        /// <param name="wet">Skin that gets bloody too, next to the fur.</param>
        private static PartMesh Finish(MeshData[] furs, MeshData[] rest, Func<Vector3, Vector2> hair, int times, MeshData[] wet = null, Vector3? grow = null)
        {
            var p = new PartMesh(); Vector3 dark = MeshData.Rgb(Dark); var bloody = new MeshData();
            foreach (MeshData r in rest)
            {
                Bare(r); bool flat = r.Col[0] == dark;
                if (!flat) r.Shade(0.78f);
                p.Rest.Add(r, Vector3.Zero, Quaternion.Identity, Vector3.One);
                if (!flat) p.Rest.Ink(r, Line * 0.8f);
            }
            foreach (MeshData f in furs)
            {
                p.Rest.Ink(f, Line);
                f.Shade();
                p.Fur.Add(Hairy(f, hair, times), Vector3.Zero, Quaternion.Identity, Vector3.One); bloody.Add(f, Vector3.Zero, Quaternion.Identity, Vector3.One);
            }
            if (wet != null) foreach (MeshData w in wet) bloody.Add(w, Vector3.Zero, Quaternion.Identity, Vector3.One);
            p.Soak = Flesh.Shell(bloody, 0.0016f, 2.3f, grow ?? Vector3.One);
            return p;
        }

        private static MeshData Blob(float x, float y, float z, float rx, float ry, float rz, int hex, int seg = 14, float pitch = 0, float yaw = 0, float roll = 0)
            => MeshData.Ball(new Vector3(x, y, z), new Vector3(rx, ry, rz), hex, seg, M.Euler(pitch, yaw, roll));

        // ---------------------------------------------------------------- head

        /// <summary>Where the front of the head is at a spot on the face, and which way it faces there.</summary>
        private static Vector3 Face(Sculpt s, float x, float y, out Vector3 n)
        {
            float lo = 0, hi = 0.3f; for (int i = 0; i < 24; i++) { float m = (lo + hi) * 0.5f; if (s.At(new Vector3(x, y, m)) < 0) lo = m; else hi = m; }
            var p = new Vector3(x, y, lo); const float h = 0.004f; float d = s.At(p);
            n = M.Norm(new Vector3(s.At(p + M.Right * h) - d, s.At(p + M.Up * h) - d, s.At(p + M.Forward * h) - d), M.Forward);
            return p;
        }

        private static Sculpt Clay() => new Sculpt(0.08f).Ball(0, 0.015f, -0.03f, 0.163f, 1.05f, 1f, 1f).Ball(0, -0.062f, -0.018f, 0.112f, 1.12f, 0.9f, 1.05f);

        /// <summary>Everything but the mouth. That one moves, so it is a mesh of its own: see Mouth.</summary>
        public static PartMesh Head()
        {
            Sculpt clay = Clay();
            var furs = new List<MeshData> { clay.Skin(0.026f, White) }; var rest = new List<MeshData>(); var white = new List<MeshData>();
            for (int s = -1; s <= 1; s += 2)
            {
                // Ears are fur too, so they take the player's colour.
                furs.Add(Blob(0.18f * s, 0.022f, -0.03f, 0.046f, 0.062f, 0.026f, White, 14, 0, 14 * s));
                rest.Add(Blob(0.191f * s, 0.021f, -0.012f, 0.028f, 0.043f, 0.017f, Skin, 12, 0, 14 * s));
                // Eyes: white, a dark ring, white again.
                Vector3 at = Face(clay, 0.071f * s, 0.024f, out Vector3 n); n = M.Norm(n + M.Forward * 0.45f, M.Forward); Quaternion q = ApePose.Look(n, M.Up);
                // The ring sits a little towards the nose, or the two eyes would look past you on both sides.
                MeshData Eye(float forward, float inward, float r, float deep, int hex, int seg) => MeshData.Ball(at + n * (forward - 0.004f) - M.Right * (inward * s), new Vector3(r, r * 1.02f, deep), hex, seg, q);
                rest.Add(Eye(-0.002f, 0, 0.0635f, 0.0165f, Dark, 24)); white.Add(Eye(0.0035f, 0, 0.0575f, 0.0205f, White, 24)); rest.Add(Eye(0.0135f, 0.005f, 0.036f, 0.0145f, Dark, 20)); white.Add(Eye(0.0195f, 0.0065f, 0.02f, 0.0125f, White, 16));
                rest.Add(MeshData.Ball(Face(clay, 0.018f * s, -0.052f, out _), new Vector3(0.0058f, 0.0058f, 0.005f), Dark, 8));
            }
            PartMesh p = Finish(furs.ToArray(), rest.ToArray(), HeadHair, 2);
            // The whites have their own dark rim, so they need no ink.
            foreach (MeshData w in white) { Bare(w); w.Shade(0.86f); p.Rest.Add(w, Vector3.Zero, Quaternion.Identity, Vector3.One); }
            p.Stump = Flesh.Of(Flesh.Stump(new Vector3(0, -0.148f, -0.028f), M.Down, -M.Forward, 0.088f, Flesh.Cell.Neck, 12, 5));
            p.Wound = Flesh.Patch(p.Fur, new Vector3(-0.09f, 0.13f, 0.09f), M.Norm(new Vector3(-0.5f, 0.7f, 0.5f), M.Up), 0.085f, Flesh.Cell.Gash, 0.003f);
            return p;
        }

        /// <summary>
        /// A small w, the same on both sides. It stays the top lip when the mouth opens, and the bottom lip drops away under it.
        /// </summary>
        /// <param name="open">0 shut, 1 as wide as it goes.</param>
        /// <param name="round">0 for "ah", 1 for "oo".</param>
        public static MeshData Mouth(float open = 0, float round = 0, float size = 1)
        {
            const int n = 20; Sculpt clay = Clay(); var o = new MeshData();
            float half = size * 0.037f * (1 + 0.12f * open) * (1 - 0.34f * round * M.Clamp01(open * 3)), gap = size * 0.046f * open;
            float Top(float k) => -0.092f + size * (0.004f * k * k - 0.0145f * (float)Math.Pow(Math.Abs(Math.Sin(Math.PI * k)), 0.85));
            // The bottom lip starts as the same w and turns into a round u.
            float Low(float k) => M.Lerp(Top(k), -0.092f + size * 0.004f - (size * 0.016f + gap) * (float)Math.Sqrt(Math.Max(0, 1 - k * k)), M.Clamp01(open * 4));
            Vector3 On(float k, float y, float lift) => Face(clay, k * half, y, out Vector3 to) + to * lift;
            void Fill(Func<float, float> top, Func<float, float> low, float wide, float lift, int hex, int rows)
            {
                int at = o.Pos.Count; Vector3 c = MeshData.Rgb(hex);
                for (int r = 0; r <= rows; r++) for (int i = 0; i <= n; i++) { float k = (i * 2f / n - 1) * wide; o.Vert(On(k, M.Lerp(top(k), low(k), r / (float)rows), lift), c); }
                for (int r = 0; r < rows; r++) for (int i = 0; i < n; i++) { int a = at + r * (n + 1) + i, b = a + n + 1; o.Quad(a, a + 1, b + 1, b); }
            }
            if (open > 0.01f)
            {
                Fill(Top, Low, 1, 0.003f, 0x5E1522, 4);
                Fill(k => Math.Min(Top(k) - 0.003f, Low(k) + gap * 0.52f * (float)Math.Sqrt(Math.Max(0, 1 - k * k / 0.5625f))), Low, 0.75f, 0.0036f, 0xF0798C, 2);
                // The two halves of the strip wind the same way; the face looks along +Z.
                for (int i = 0; i < o.Tris.Count; i += 3) if (Vector3.Cross(o.Pos[o.Tris[i + 1]] - o.Pos[o.Tris[i]], o.Pos[o.Tris[i + 2]] - o.Pos[o.Tris[i]]).Z < 0) { int t = o.Tris[i + 1]; o.Tris[i + 1] = o.Tris[i + 2]; o.Tris[i + 2] = t; }
            }
            void Lip(Func<float, float> at) { var p = new Vector3[n + 1]; var w = new float[n + 1]; for (int i = 0; i <= n; i++) { float k = i * 2f / n - 1; p[i] = On(k, at(k), 0.0025f); w[i] = 0.0052f * size; } o.Add(MeshData.Tube(p, w, Dark, 6), Vector3.Zero, Quaternion.Identity, Vector3.One); }
            Lip(Top); if (open > 0.01f) Lip(Low);
            return o;
        }

        // ---------------------------------------------------------------- body

        // Half the width of the body and of the belly panel, from the neck down.
        private static readonly Vector2[] BodyWide = { new Vector2(0.006f, 0.05f), new Vector2(0.002f, 0.09f), new Vector2(-0.012f, 0.122f), new Vector2(-0.036f, 0.148f), new Vector2(-0.07f, 0.162f), new Vector2(-0.12f, 0.166f), new Vector2(-0.17f, 0.165f), new Vector2(Waist, 0.162f), new Vector2(-0.27f, 0.155f), new Vector2(-0.33f, 0.146f), new Vector2(-0.385f, 0.134f), new Vector2(-0.42f, 0.119f), new Vector2(-0.443f, 0.093f), new Vector2(-0.455f, 0.055f) };
        private static readonly Vector2[] PanelWide = { new Vector2(-0.034f, 0.062f), new Vector2(-0.038f, 0.085f), new Vector2(-0.05f, 0.106f), new Vector2(-0.072f, 0.121f), new Vector2(-0.1f, 0.127f), new Vector2(-0.155f, 0.127f), new Vector2(Waist, 0.124f), new Vector2(-0.27f, 0.118f), new Vector2(-0.33f, 0.109f), new Vector2(-0.37f, 0.098f), new Vector2(-0.396f, 0.082f), new Vector2(-0.41f, 0.061f), new Vector2(-0.415f, 0.042f) };
        private const float Boxy = 2.5f, Deep = 0.7f, BodyZ = -0.01f;

        private static float Wide(Vector2[] k, float y)
        {
            for (int i = 1; i < k.Length; i++) if (y >= k[i].X) return M.Lerp(k[i - 1].Y, k[i].Y, M.Clamp01((k[i - 1].X - y) / (k[i - 1].X - k[i].X)));
            return k[k.Length - 1].Y;
        }

        private static float Power(double v, float e) => (float)(Math.Sign(v) * Math.Pow(Math.Abs(v), e));

        /// <summary>A stack of rounded boxes between two heights, closed at both ends.</summary>
        private static MeshData Trunk(float top, float bottom)
        {
            const int seg = 22; var m = new MeshData(); Vector3 c = MeshData.Rgb(White); int rows = 0;
            void Ring(float y, float w) { for (int k = 0; k < seg; k++) { double a = k * 2 * Math.PI / seg; m.Vert(new Vector3(Power(Math.Cos(a), 2 / Boxy) * w, y, BodyZ + Power(Math.Sin(a), 2 / Boxy) * w * Deep), c); } rows++; }
            void Join(int r) { for (int k = 0; k < seg; k++) { int a = r * seg + k, b = r * seg + (k + 1) % seg; m.Quad(a, b, b + seg, a + seg); } }
            // At the waist each half gets a dome that hides inside the other one. It does not share points with the wall,
            // or the light would bend at the seam.
            if (top <= Waist) { Ring(Waist + 0.045f, 0.07f); Ring(Waist + 0.03f, 0.125f); Ring(Waist - 0.001f, 0.158f); Join(0); Join(1); }
            int from = rows; foreach (Vector2 k in BodyWide) if (k.X <= top && k.X >= bottom) Ring(k.X, k.Y);
            for (int r = from; r < rows - 1; r++) Join(r);
            if (bottom >= Waist) { int d = rows; Ring(Waist + 0.001f, 0.158f); Ring(Waist - 0.03f, 0.125f); Ring(Waist - 0.045f, 0.07f); Join(d); Join(d + 1); }
            foreach (int r in new[] { 0, rows - 1 }) { int mid = m.Vert((m.Pos[r * seg] + m.Pos[r * seg + seg / 2]) * 0.5f, c); for (int k = 0; k < seg; k++) { int a = r * seg + k, b = r * seg + (k + 1) % seg; if (r == 0) m.Tri(mid, b, a); else m.Tri(mid, a, b); } }
            return m.Facing();
        }

        private static Vector3 OnBelly(float x, float y, float lift)
        {
            float w = Wide(BodyWide, y), z = (float)Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(x / w), Boxy)), 1 / Boxy) * w * Deep;
            return new Vector3(x, y, BodyZ + z + lift);
        }

        /// <summary>The bare belly, and the line round it.</summary>
        private static (MeshData, MeshData) Panel(float top, float bottom)
        {
            const int cols = 12; var m = new MeshData(); Vector3 c = MeshData.Rgb(Skin); int rows = 0; var left = new List<Vector3>(); var right = new List<Vector3>();
            foreach (Vector2 k in PanelWide)
            {
                if (k.X > top || k.X < bottom) continue;
                for (int i = 0; i <= cols; i++) m.Vert(OnBelly((i * 2f / cols - 1) * k.Y, k.X, 0.004f), c);
                left.Add(OnBelly(-k.Y, k.X, 0.003f)); right.Add(OnBelly(k.Y, k.X, 0.003f)); rows++;
            }
            for (int r = 0; r < rows - 1; r++) for (int i = 0; i < cols; i++) { int a = r * (cols + 1) + i, b = a + cols + 1; m.Quad(a, a + 1, b + 1, b); }
            for (int i = 0; i < m.Tris.Count; i += 3) if (Vector3.Cross(m.Pos[m.Tris[i + 1]] - m.Pos[m.Tris[i]], m.Pos[m.Tris[i + 2]] - m.Pos[m.Tris[i]]).Z < 0) { int t = m.Tris[i + 1]; m.Tris[i + 1] = m.Tris[i + 2]; m.Tris[i + 2] = t; }
            m.Shade(0.78f);
            // Down one side, round the end, up the other.
            bool upper = top > Waist; if (upper) { left.Reverse(); } else { right.Reverse(); }
            var line = new List<Vector3>(left); line.AddRange(right);
            var thick = new float[line.Count]; Array.Fill(thick, 0.0046f);
            return (m, MeshData.Tube(line.ToArray(), thick, Dark, 6));
        }

        private static PartMesh Body(float top, float bottom)
        {
            (MeshData panel, MeshData line) = Panel(top, bottom); PartMesh p = Finish(new[] { Trunk(top, bottom) }, new[] { line }, BodyHair, 2, new[] { panel });
            p.Rest.Add(panel, Vector3.Zero, Quaternion.Identity, Vector3.One);
            return p;
        }

        /// <summary>The torn waist is as wide and as flat as the body.</summary>
        private static MeshData WaistStump(Vector3 way, float r, int shreds, int seed)
        {
            var o = new MeshData(); o.Add(Flesh.Stump(Vector3.Zero, way, -M.Forward, r, Flesh.Cell.Waist, shreds, seed), new Vector3(0, Waist + way.Y * 0.012f, BodyZ), Quaternion.Identity, new Vector3(1.2f, 1, 0.86f)); return o;
        }

        /// <summary>Origin is the neck.</summary>
        public static PartMesh Chest()
        {
            PartMesh p = Body(1, Waist);
            p.Stump = Flesh.Of(WaistStump(M.Down, 0.131f, 16, 9), Flesh.Spine(new Vector3(0, -0.215f, -0.075f), new Vector3(0, -1, -0.12f), 0.16f, 5, 0.021f), Flesh.Ribs(new Vector3(0, -0.215f, -0.01f), 0.115f));
            p.Wound = Flesh.Patch(p.Fur, new Vector3(0.05f, -0.13f, 0.12f), M.Norm(new Vector3(0.25f, 0, 1), M.Up), 0.125f, Flesh.Cell.Ribs, 0.012f);
            return p;
        }

        /// <summary>The bottom half. No legs. There never were any.</summary>
        public static PartMesh Hips()
        {
            PartMesh p = Body(Waist, -1);
            p.Stump = Flesh.Of(WaistStump(M.Up, 0.128f, 14, 21), Flesh.Spine(new Vector3(0, -0.21f, -0.07f), new Vector3(0, 1, -0.1f), 0.07f, 2, 0.022f), Flesh.Coil(new Vector3(0, -0.185f, 0.02f), 0.06f, 0.017f, 40, 3));
            return p;
        }

        /// <summary>What is left on the chest when an arm is gone.</summary>
        public static MeshData Socket(bool left) => Flesh.Of(Flesh.Stump(new Vector3((left ? -1 : 1) * 0.158f, ApePose.ShoulderY, -0.01f), left ? -M.Right : M.Right, M.Up, 0.06f, Flesh.Cell.Socket, 11, left ? 31 : 37));

        /// <summary>What is left on top of the chest when the head is gone.</summary>
        public static MeshData NeckStump() => Flesh.Of(Flesh.Stump(new Vector3(0, 0.006f, -0.01f), M.Up, -M.Forward, 0.082f, Flesh.Cell.Neck, 12, 51), Flesh.Spine(new Vector3(0, 0.0f, -0.035f), new Vector3(0, 1, 0.1f), 0.055f, 2, 0.017f));

        // ---------------------------------------------------------------- arms

        private static MeshData Pipe(float a, float b, float ra, float rb) => MeshData.Tube(
            new[] { new Vector3(0, 0, a - 0.13f), new Vector3(0, 0, a - 0.085f), new Vector3(0, 0, a), new Vector3(0, 0, M.Lerp(a, b, 0.5f)), new Vector3(0, 0, b), new Vector3(0, 0, b + 0.085f), new Vector3(0, 0, b + 0.13f) },
            new[] { ra * 0.4f, ra * 0.8f, ra, Math.Max(ra, rb) * 1.03f, rb, rb * 0.8f, rb * 0.4f }, White, 14);

        /// <summary>The line where two lengths of arm meet.</summary>
        private static MeshData Seam(float z, float r) => MeshData.Tube(new[] { new Vector3(0, 0, z - 0.009f), new Vector3(0, 0, z + 0.009f) }, new[] { r + 0.0022f, r + 0.0022f }, Dark, 16);

        public static PartMesh UpperArm()
        {
            PartMesh p = Finish(new[] { Pipe(0.02f, 1f, ArmR, ArmR) }, new MeshData[0], ArmHair, 1, null, ArmGrow);
            // The arm is squeezed to length when it is drawn, so the stump is stretched first to come out right.
            p.Stump.Add(Flesh.Of(Flesh.Stump(Vector3.Zero, -M.Forward, M.Up, 0.06f, Flesh.Cell.Arm, 12, 41), Flesh.Shard(new Vector3(0.003f, 0.003f, 0), -M.Forward, 0.06f, 0.0135f, 43)), new Vector3(0, 0, -0.034f), Quaternion.Identity, new Vector3(1, 1, 1 / ApePose.Upper));
            return p;
        }

        public static PartMesh ForeArm() => Finish(new[] { Pipe(0, 0.97f, ArmR, ArmR * 0.93f) }, new[] { Seam(0.02f, ArmR), Seam(0.985f, ArmR * 0.93f) }, ArmHair, 1, null, ArmGrow);

        /// <summary>Right hand, palm down, fingers along +Z: a thumb and two pointed fingers. Mirror it for the left.</summary>
        public static PartMesh Hand()
        {
            var s = new Sculpt(0.022f).Ball(0, 0, 0.008f, 0.05f, 1f, 0.66f, 1.1f)
                .Limb(new Vector3(-0.026f, -0.002f, 0.006f), new Vector3(-0.078f, -0.012f, 0.062f), 0.024f, 0.006f)
                .Limb(new Vector3(-0.012f, 0, 0.04f), new Vector3(-0.012f, -0.014f, 0.136f), 0.0235f, 0.006f)
                .Limb(new Vector3(0.024f, 0, 0.034f), new Vector3(0.05f, -0.014f, 0.122f), 0.0235f, 0.006f);
            MeshData hand = s.Skin(0.0105f, Skin);
            return Finish(new MeshData[0], new[] { hand }, null, 1, new[] { hand });
        }

        // ---------------------------------------------------------------- hats and props

        private static MeshData Done(params MeshData[] parts)
        {
            var o = new MeshData();
            foreach (MeshData m in parts) { m.Shade(0.72f); o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); }
            foreach (MeshData m in parts) o.Ink(m, Line);
            return o;
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Hats sit on top of the head, with the origin at the camera.</summary>
        public static MeshData Hat(string id)
        {
            switch (id)
            {
                case "cone": return Done(MeshData.Block(V(0, 0.165f, -0.05f), V(0.3f, 0.025f, 0.3f), 0xFF6A1A), MeshData.Tube(new[] { V(0, 0.17f, -0.05f), V(0, 0.27f, -0.05f) }, new[] { 0.105f, 0.077f }, 0xFF6A1A, 14), MeshData.Tube(new[] { V(0, 0.27f, -0.05f), V(0, 0.34f, -0.05f) }, new[] { 0.077f, 0.056f }, White, 14), MeshData.Tube(new[] { V(0, 0.34f, -0.05f), V(0, 0.46f, -0.05f) }, new[] { 0.056f, 0.02f }, 0xFF6A1A, 14));
                case "party": return Done(MeshData.Tube(new[] { V(0.03f, 0.16f, -0.05f), V(0.05f, 0.27f, -0.06f) }, new[] { 0.09f, 0.048f }, 0xFF4FA0, 12), MeshData.Tube(new[] { V(0.05f, 0.27f, -0.06f), V(0.07f, 0.38f, -0.07f) }, new[] { 0.048f, 0.006f }, 0xFFD23C, 12), MeshData.Ball(V(0.072f, 0.39f, -0.07f), V(0.028f, 0.028f, 0.028f), 0x3FA9F5, 9));
                case "bucket": return Done(MeshData.Tube(new[] { V(0, 0.09f, -0.05f), V(0, 0.32f, -0.06f) }, new[] { 0.2f, 0.15f }, 0x9AA3AE, 16), MeshData.Tube(new[] { V(0, 0.08f, -0.05f), V(0, 0.105f, -0.05f) }, new[] { 0.213f, 0.213f }, 0x6E7681, 16), MeshData.Tube(new[] { V(-0.2f, 0.12f, -0.05f), V(-0.18f, 0.03f, -0.13f), V(0, -0.03f, -0.21f), V(0.18f, 0.03f, -0.13f), V(0.2f, 0.12f, -0.05f) }, new[] { 0.008f, 0.008f, 0.008f, 0.008f, 0.008f }, 0x4A505C, 6));
                case "prop": return Done(MeshData.Ball(V(0, 0.13f, -0.05f), V(0.165f, 0.1f, 0.165f), 0xE23B3B, 14), MeshData.Block(V(0, 0.115f, 0.14f), V(0.19f, 0.018f, 0.12f), 0x3FA9F5), MeshData.Tube(new[] { V(0, 0.22f, -0.05f), V(0, 0.29f, -0.05f) }, new[] { 0.012f, 0.012f }, 0x4A505C, 7), MeshData.Block(V(0, 0.29f, -0.05f), V(0.34f, 0.012f, 0.05f), 0xFFD23C, M.Euler(8, 25, 0)));
                case "plunger": return Done(MeshData.Tube(new[] { V(0, 0.15f, -0.05f), V(0, 0.2f, -0.05f), V(0, 0.25f, -0.05f) }, new[] { 0.11f, 0.1f, 0.04f }, 0xC93A2B, 14), MeshData.Tube(new[] { V(0, 0.25f, -0.05f), V(0.02f, 0.52f, -0.07f) }, new[] { 0.017f, 0.017f }, 0xC98B4A, 8));
                case "horns": return Done(Horn(-1), Horn(1));
                case "saw":
                    var saw = new MeshData();
                    saw.Add(MeshData.Tube(new[] { V(0, 0, -0.007f), V(0, 0, 0.007f) }, new[] { 0.14f, 0.14f }, 0xC4CBD4, 18), Vector3.Zero, Quaternion.Identity, Vector3.One);
                    for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; saw.Add(MeshData.Block(Vector3.Zero, V(0.05f, 0.05f, 0.013f), 0xC4CBD4), V((float)Math.Cos(a) * 0.14f, (float)Math.Sin(a) * 0.14f, 0), M.Euler(0, 0, (float)(a / Math.PI * 180) + 28), Vector3.One); }
                    var o = new MeshData(); o.Add(saw, V(0.03f, 0.17f, -0.03f), M.Euler(12, 72, 14), Vector3.One);
                    return Done(o, MeshData.Tube(new[] { V(-0.02f, 0.175f, 0.0f), V(0.075f, 0.18f, -0.04f) }, new[] { 0.03f, 0.03f }, 0xC3202B, 10));
                case "crown":
                    var c = new List<MeshData> { MeshData.Tube(new[] { V(0, 0.14f, -0.05f), V(0, 0.2f, -0.05f) }, new[] { 0.135f, 0.145f }, 0xFFC21A, 16) };
                    for (int i = 0; i < 7; i++) { double a = i * 2 * Math.PI / 7; var d = V((float)Math.Sin(a), 0, (float)Math.Cos(a)); c.Add(MeshData.Tube(new[] { V(0, 0.19f, -0.05f) + d * 0.13f, V(0, 0.29f, -0.05f) + d * 0.16f }, new[] { 0.036f, 0.007f }, 0xFFC21A, 6)); c.Add(MeshData.Ball(V(0, 0.3f, -0.05f) + d * 0.163f, V(0.017f, 0.017f, 0.017f), i % 2 == 0 ? 0xE23B3B : 0x3FA9F5, 7)); }
                    return Done(c.ToArray());
                case "santa":
                    var fold = new[] { V(0, 0.13f, -0.04f), V(0.005f, 0.2f, -0.045f), V(0.03f, 0.265f, -0.055f), V(0.09f, 0.3f, -0.065f), V(0.15f, 0.275f, -0.07f), V(0.182f, 0.215f, -0.07f) };
                    return Done(MeshData.Tube(fold, new[] { 0.157f, 0.128f, 0.088f, 0.056f, 0.034f, 0.018f }, 0xD0202C, 16), Puff(), MeshData.Ball(V(0.188f, 0.186f, -0.07f), V(0.043f, 0.043f, 0.043f), 0xF6F1E6, 12));
                case "cowboy": return Done(Brim(), MeshData.Tube(new[] { V(0, 0.135f, -0.04f), V(0, 0.22f, -0.04f), V(0, 0.275f, -0.04f), V(0, 0.29f, -0.04f) }, new[] { 0.148f, 0.136f, 0.112f, 0.07f }, 0xA9713C, 18), Band(0.142f, 0.172f, 0.151f, 0x5E1522));
                case "wizard":
                    var tip = new[] { V(0, 0.135f, -0.04f), V(0, 0.22f, -0.045f), V(-0.008f, 0.31f, -0.055f), V(-0.03f, 0.39f, -0.085f), V(-0.075f, 0.445f, -0.13f), V(-0.12f, 0.45f, -0.175f) };
                    var w = new List<MeshData> { MeshData.Tube(tip, new[] { 0.15f, 0.118f, 0.082f, 0.052f, 0.028f, 0.006f }, 0x4A2D9C, 16), Rim(0.15f, 0.3f, 0.132f, 0.05f, 0x4A2D9C), Band(0.142f, 0.176f, 0.152f, 0xFFC21A) };
                    foreach (var (a, y, r, size) in new[] { (20f, 0.232f, 0.119f, 0.026f), (-42f, 0.292f, 0.098f, 0.02f), (100f, 0.25f, 0.113f, 0.021f), (165f, 0.222f, 0.123f, 0.025f), (-115f, 0.24f, 0.117f, 0.023f), (48f, 0.335f, 0.083f, 0.016f) })
                        { var star = new MeshData(); Quaternion q = M.Euler(-22, a, 0); star.Add(Spark(size), V(0, y, -0.047f) + M.Rotate(M.Yaw(a), M.Forward) * r, q, Vector3.One); w.Add(star); }
                    return Done(w.ToArray());
                case "skull": var k = new MeshData(); k.Add(Skull(false), V(0, 0.235f, -0.03f), M.Euler(-8, 0, 0), new Vector3(1.2f, 0.95f, 1.12f)); return k;
                default: return new MeshData();
            }
        }

        /// <summary>A gold ape skull, with the crest and the heavy brow of a gorilla. There are five on every map. Worn on the head it has no jaw.</summary>
        public static MeshData Skull(bool jaw = true)
        {
            const int gold = 0xF2B200, dark = 0x3A2205, pale = 0xFFE27A;
            var p = new List<MeshData>
            {
                MeshData.Ball(V(0, 0.04f, -0.03f), V(0.165f, 0.155f, 0.18f), gold, 16), MeshData.Ball(V(0, 0.185f, -0.05f), V(0.026f, 0.05f, 0.125f), pale, 10), MeshData.Ball(V(0, 0.065f, 0.115f), V(0.15f, 0.036f, 0.055f), pale, 14),
                MeshData.Ball(V(0, -0.08f, 0.09f), V(0.098f, 0.068f, 0.095f), gold, 14), MeshData.Ball(V(0, -0.042f, 0.172f), V(0.024f, 0.03f, 0.022f), dark, 8), MeshData.Block(V(0, -0.135f, 0.13f), V(0.12f, 0.03f, 0.06f), dark)
            };
            if (jaw) p.Add(MeshData.Ball(V(0, -0.165f, 0.075f), V(0.082f, 0.034f, 0.085f), gold, 12));
            for (int s = -1; s <= 1; s += 2) { p.Add(MeshData.Ball(V(s * 0.066f, 0.012f, 0.128f), V(0.05f, 0.047f, 0.036f), dark, 12)); p.Add(MeshData.Ball(V(s * 0.145f, -0.02f, 0.05f), V(0.036f, 0.028f, 0.09f), gold, 10)); }
            for (int i = 0; i < 5; i++) p.Add(MeshData.Block(V((i - 2) * 0.026f, -0.13f, 0.172f - (i - 2) * (i - 2) * 0.007f), V(0.021f, i % 4 == 0 ? 0.05f : 0.034f, 0.016f), 0xFFF3CF));
            return Done(p.ToArray());
        }

        private static MeshData Band(float low, float high, float r, int hex) => MeshData.Tube(new[] { V(0, low, -0.04f), V(0, high, -0.04f) }, new[] { r, r }, hex, 20);

        /// <summary>A thick band of wool.</summary>
        private static MeshData Puff()
        {
            var m = new MeshData(); m.Add(Hoop(V(0, 0.128f, -0.035f), 0.152f, 0.152f, 0.03f, 0xF6F1E6), Vector3.Zero, Quaternion.Identity, Vector3.One); return m;
        }

        /// <summary>A little five-pointed star, thicker in the middle.</summary>
        private static MeshData Spark(float r)
        {
            var m = new MeshData(); Vector3 c = MeshData.Rgb(0xFFC21A); int top = m.Vert(V(0, 0, 0.007f), c), back = m.Vert(V(0, 0, -0.007f), c);
            for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5; float k = i % 2 == 0 ? r : r * 0.46f; m.Vert(V((float)Math.Sin(a) * k, (float)Math.Cos(a) * k, 0), c); }
            for (int i = 0; i < 10; i++) { int a = 2 + i, b = 2 + (i + 1) % 10; m.Tri(top, a, b); m.Tri(back, b, a); }
            return m.Facing();
        }

        private static MeshData Brim() => Rim(0.14f, 0.262f, 0.135f, 0.09f, 0xA9713C);

        /// <summary>A brim from one radius to another, rolled up at the sides.</summary>
        private static MeshData Rim(float from, float to, float y, float roll, int hex)
        {
            const int seg = 28; var m = new MeshData(); Vector3 c = MeshData.Rgb(hex); var rings = new[] { from, M.Lerp(from, to, 0.55f), to };
            foreach (float side in new[] { 0.007f, -0.007f })
            {
                int at = m.Vert(V(0, y + side, -0.04f), c);
                foreach (float r in rings) for (int k = 0; k < seg; k++) { double a = k * 2 * Math.PI / seg; float x = (float)Math.Cos(a), z = (float)Math.Sin(a), up = (r - from) / (to - from); m.Vert(V(x * r, y + side + up * up * roll * x * x - up * 0.014f, z * r * 1.06f - 0.04f), c); }
                for (int k = 0; k < seg; k++) { int n = (k + 1) % seg; if (side > 0) m.Tri(at, at + 1 + k, at + 1 + n); else m.Tri(at, at + 1 + n, at + 1 + k); for (int r = 0; r < 2; r++) { int a = at + 1 + r * seg + k, b = at + 1 + r * seg + n; if (side > 0) m.Quad(a, a + seg, b + seg, b); else m.Quad(a, b, b + seg, a + seg); } }
            }
            int half = m.Pos.Count / 2, rim = 1 + 2 * seg; for (int k = 0; k < seg; k++) { int n = (k + 1) % seg; m.Quad(rim + k, half + rim + k, half + rim + n, rim + n); }
            return m.Facing();
        }

        private static MeshData Horn(float s) => MeshData.Tube(new[] { V(0.11f * s, 0.13f, -0.03f), V(0.19f * s, 0.18f, -0.02f), V(0.225f * s, 0.27f, 0.0f), V(0.2f * s, 0.36f, 0.035f) }, new[] { 0.045f, 0.036f, 0.023f, 0.005f }, 0xF4E4BE, 10);

        /// <summary>A nut: what the whole economy runs on.</summary>
        public static MeshData ScrapNut()
        {
            var m = new MeshData(); const int n = 6; Vector3 c = MeshData.Rgb(0xFFC21A);
            for (int i = 0; i < n; i++)
            {
                double a = i * 2 * Math.PI / n; var d = V((float)Math.Cos(a), (float)Math.Sin(a), 0);
                m.Vert(d * 0.13f + V(0, 0, 0.04f), c); m.Vert(d * 0.13f - V(0, 0, 0.04f), c); m.Vert(d * 0.062f + V(0, 0, 0.04f), c); m.Vert(d * 0.062f - V(0, 0, 0.04f), c);
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 4, b = (i + 1) % n * 4;
                m.Quad(a, a + 1, b + 1, b); m.Quad(a + 2, b + 2, b + 3, a + 3); m.Quad(a, b, b + 2, a + 2); m.Quad(a + 1, a + 3, b + 3, b + 1);
            }
            return Done(m.Facing());
        }

        public static MeshData ScrapBag() => Done(new Sculpt(0.07f).Ball(0, -0.03f, 0, 0.16f, 1.05f, 0.9f, 1f).Limb(V(0, 0.08f, 0), V(0, 0.19f, 0), 0.05f, 0.075f).Skin(0.03f, 0xC98B4A), MeshData.Tube(new[] { V(0, 0.088f, 0), V(0, 0.118f, 0) }, new[] { 0.082f, 0.082f }, 0xE23B3B, 12), MeshData.Tube(new[] { V(0, -0.03f, 0.145f), V(0, -0.03f, 0.172f) }, new[] { 0.065f, 0.06f }, 0xFFC21A, 6));

        public static MeshData Bomb() => Done(MeshData.Ball(V(0, 0, 0), V(0.24f, 0.24f, 0.24f), 0x2B2733, 18), MeshData.Tube(new[] { V(0, 0.2f, 0), V(0, 0.28f, 0) }, new[] { 0.085f, 0.085f }, 0x6E7681, 12), MeshData.Tube(new[] { V(0, 0.27f, 0), V(0.02f, 0.36f, 0), V(0.08f, 0.4f, 0) }, new[] { 0.015f, 0.015f, 0.013f }, 0xF4E4BE, 6), MeshData.Ball(V(-0.09f, 0.1f, 0.185f), V(0.04f, 0.055f, 0.02f), White, 9, M.Euler(-20, -25, 25)));

        /// <summary>A hoop one metre across that stands in the XY plane.</summary>
        public static MeshData Ring(int hex)
        {
            const int seg = 28, sub = 7; var m = new MeshData();
            for (int i = 0; i < seg; i++)
                for (int k = 0; k < sub; k++)
                {
                    double a = i * 2 * Math.PI / seg, b = k * 2 * Math.PI / sub; float r = 1f + 0.075f * (float)Math.Cos(b);
                    // Striped, so it reads as "go" from far away.
                    m.Vert(V((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0.075f * (float)Math.Sin(b)), MeshData.Rgb(i / 2 % 2 == 0 ? hex : White));
                }
            for (int i = 0; i < seg; i++) for (int k = 0; k < sub; k++) { int a = i * sub + k, b = (i + 1) % seg * sub + k, c = i * sub + (k + 1) % sub, d = (i + 1) % seg * sub + (k + 1) % sub; m.Quad(a, b, d, c); }
            m.Facing(); var o = new MeshData(); o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); o.Ink(m, 0.02f);
            return o;
        }

        public static MeshData ThornFlower() => Done(MeshData.Tube(new[] { V(0, -0.45f, 0), V(0.03f, -0.2f, 0.02f), V(0, 0, 0) }, new[] { 0.045f, 0.04f, 0.05f }, 0x3D8C2F, 8), Star(0xE23B3B, 0.4f, 0.15f, 0.05f), MeshData.Ball(V(0, 0.03f, 0), V(0.13f, 0.1f, 0.13f), 0xFFD23C, 12), MeshData.Ball(V(-0.045f, 0.09f, 0.075f), V(0.022f, 0.032f, 0.02f), Dark, 7), MeshData.Ball(V(0.045f, 0.09f, 0.075f), V(0.022f, 0.032f, 0.02f), Dark, 7));

        private static MeshData Star(int hex, float outer, float inner, float thick)
        {
            var m = new MeshData();
            for (int i = 0; i < 7; i++) { double a = i * 2 * Math.PI / 7; var d = V((float)Math.Cos(a), 0.12f, (float)Math.Sin(a)); m.Add(MeshData.Tube(new[] { d * 0.05f, d * inner, d * outer }, new[] { thick, thick * 1.4f, 0.004f }, hex, 6), Vector3.Zero, Quaternion.Identity, Vector3.One); }
            return m;
        }

        /// <summary>What is on you after Marsh hits: a thick coat with drips.</summary>
        public static MeshData Coat()
        {
            var o = new MeshData(); void Put(MeshData m) => o.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One);
            foreach (var (x, y, z, r, d) in new[] { (0f, 0.02f, 0.11f, 0.075f, 0.12f), (-0.11f, -0.01f, 0.08f, 0.055f, 0.17f), (0.12f, 0f, 0.05f, 0.06f, 0.1f), (0.05f, 0.03f, -0.13f, 0.07f, 0.15f), (-0.08f, 0.03f, -0.12f, 0.055f, 0.09f) })
            {
                MeshData blob = new Sculpt(0.05f).Ball(x, y, z, r, 1, 0.7f, 0.8f).Limb(V(x, y, z), V(x, y - d, z * 1.15f), 0.03f, 0.018f).Skin(0.018f, 0xFFA9C4); Put(blob); o.Ink(blob, 0.006f);
            }
            return o;
        }
    }
}
