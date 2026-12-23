using System;
using System.Numerics;

namespace RipDive.Core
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
    /// The RIPDIVE ape: no legs, long arms, a big round head and stitches at every joint, because every joint
    /// comes apart. An original design, built in code. Tools/Export writes it out as OBJ for Blender.
    /// Heads sit at the camera, arms run along +Z from joint to joint at a length of one metre.
    /// </summary>
    public static class ApeModel
    {
        public const int Skin = 0xC9BDB4, Dark = 0x17131A, White = 0xFFFFFF, Thread = 0x2A2230;
        private const float Line = 0.0085f;

        private static PartMesh Finish(MeshData fur, params MeshData[] rest) => Finish(new[] { fur }, rest);
        private static readonly Vector3 ArmGrow = new Vector3(1, 1, ApePose.Upper);

        private static PartMesh Finish(MeshData[] furs, MeshData[] rest, Vector3? grow = null)
        {
            var p = new PartMesh(); Vector3 dark = MeshData.Rgb(Dark);
            foreach (MeshData r in rest)
            {
                bool flat = r.Col[0] == dark;
                if (!flat) r.Shade(0.78f);
                p.Rest.Add(r, Vector3.Zero, Quaternion.Identity, Vector3.One);
                if (!flat) p.Rest.Ink(r, Line * 0.8f);
            }
            foreach (MeshData f in furs)
            {
                p.Rest.Ink(f, Line);
                f.Shade();
                p.Fur.Add(f, Vector3.Zero, Quaternion.Identity, Vector3.One);
            }
            p.Soak = Flesh.Shell(p.Fur, 0.0016f, 2.3f, grow ?? Vector3.One);
            return p;
        }

        private static MeshData Blob(float x, float y, float z, float rx, float ry, float rz, int hex, int seg = 14, float pitch = 0, float yaw = 0, float roll = 0)
            => MeshData.Ball(new Vector3(x, y, z), new Vector3(rx, ry, rz), hex, seg, M.Euler(pitch, yaw, roll));

        /// <summary>A ring of fat stitches around a joint.</summary>
        private static MeshData Stitches(Vector3 at, Vector3 axis, float r, int n, float size)
        {
            var m = new MeshData(); Vector3 s = M.Norm(Vector3.Cross(axis, Math.Abs(axis.Y) > 0.9f ? M.Forward : M.Up), M.Right), t = Vector3.Cross(axis, s);
            for (int i = 0; i < n; i++)
            {
                double a = 2 * Math.PI * (i + 0.5) / n; Vector3 o = s * (float)Math.Cos(a) + t * (float)Math.Sin(a), side = Vector3.Cross(axis, o);
                // Each stitch leans a little, like somebody was in a hurry.
                Vector3 d = M.Norm(axis + side * (i % 2 == 0 ? 0.35f : -0.2f), axis);
                m.Add(MeshData.Tube(new[] { at + o * r - d * size, at + o * (r + size * 0.35f), at + o * r + d * size }, new[] { size * 0.26f, size * 0.3f, size * 0.26f }, Thread, 5), Vector3.Zero, Quaternion.Identity, Vector3.One);
            }
            return m;
        }

        public static PartMesh Head()
        {
            var fur = new Sculpt(0.07f)
                .Ball(0, 0.03f, -0.045f, 0.165f, 1.05f, 1f, 1f)      // skull
                .Ball(0, 0.085f, 0.055f, 0.08f, 1.65f, 0.55f, 0.8f)   // one heavy brow
                .Ball(-0.105f, -0.055f, 0.015f, 0.075f).Ball(0.105f, -0.055f, 0.015f, 0.075f) // cheeks
                .Limb(new Vector3(0.01f, 0.17f, -0.03f), new Vector3(0.05f, 0.262f, -0.07f), 0.042f, 0.012f)   // tuft
                .Limb(new Vector3(-0.02f, 0.17f, -0.05f), new Vector3(-0.045f, 0.24f, -0.1f), 0.036f, 0.01f)
                .Skin(0.027f, White);
            var face = new MeshData();
            face.Add(Blob(0, 0.018f, 0.082f, 0.112f, 0.062f, 0.05f, Skin), Vector3.Zero, Quaternion.Identity, Vector3.One);
            var muzzle = Blob(0, -0.068f, 0.112f, 0.105f, 0.066f, 0.072f, Skin, 16);
            // Ears are fur too, so they take the player's colour.
            MeshData[] furs = { fur, Blob(-0.198f, 0.018f, -0.05f, 0.03f, 0.072f, 0.062f, White, 12, 0, 12), Blob(0.198f, 0.018f, -0.05f, 0.03f, 0.072f, 0.062f, White, 12, 0, -12) };
            var p = Finish(furs, new[] { face, muzzle,
                Blob(-0.216f, 0.016f, -0.036f, 0.022f, 0.046f, 0.04f, Skin, 10, 0, 12), Blob(0.216f, 0.016f, -0.036f, 0.022f, 0.046f, 0.04f, Skin, 10, 0, -12),
                Blob(-0.047f, 0.026f, 0.121f, 0.041f, 0.05f, 0.022f, White, 14, -4, -9), Blob(0.047f, 0.026f, 0.121f, 0.046f, 0.056f, 0.022f, White, 14, -4, 9),
                Blob(-0.04f, 0.021f, 0.142f, 0.017f, 0.023f, 0.008f, Dark, 10, -4, -9), Blob(0.041f, 0.02f, 0.143f, 0.019f, 0.026f, 0.008f, Dark, 10, -4, 9),
                Blob(-0.02f, -0.034f, 0.177f, 0.011f, 0.007f, 0.006f, Dark, 8), Blob(0.02f, -0.034f, 0.177f, 0.011f, 0.007f, 0.006f, Dark, 8),
                // A crooked mouth.
                MeshData.Tube(new[] { new Vector3(-0.068f, -0.076f, 0.166f), new Vector3(-0.025f, -0.091f, 0.182f), new Vector3(0.025f, -0.088f, 0.183f), new Vector3(0.072f, -0.066f, 0.163f) }, new[] { 0.004f, 0.007f, 0.007f, 0.004f }, Dark, 6),
                Stitches(new Vector3(0, -0.108f, -0.05f), M.Up, 0.112f, 9, 0.022f) });
            p.Stump = Flesh.Of(Flesh.Stump(new Vector3(0, -0.112f, -0.045f), M.Down, -M.Forward, 0.088f, Flesh.Cell.Neck, 12, 5));
            p.Wound = Flesh.Patch(p.Fur, new Vector3(-0.1f, 0.12f, 0.1f), M.Norm(new Vector3(-0.55f, 0.6f, 0.6f), M.Up), 0.1f, Flesh.Cell.Gash, 0.003f);
            return p;
        }

        /// <summary>Origin is the neck.</summary>
        public static PartMesh Chest()
        {
            var fur = new Sculpt(0.09f).Ball(0, -0.13f, -0.01f, 0.15f, 1.15f, 0.92f, 0.85f).Ball(-0.13f, -0.085f, -0.01f, 0.07f).Ball(0.13f, -0.085f, -0.01f, 0.07f).Ball(0, -0.03f, -0.01f, 0.075f).Skin(0.033f, White);
            PartMesh p = Finish(fur, Blob(0, -0.135f, 0.085f, 0.105f, 0.09f, 0.045f, Skin, 14), Stitches(new Vector3(-0.185f, -0.095f, -0.01f), M.Right, 0.062f, 7, 0.02f), Stitches(new Vector3(0.185f, -0.095f, -0.01f), M.Right, 0.062f, 7, 0.02f), Stitches(new Vector3(0, -0.225f, -0.005f), M.Up, 0.128f, 10, 0.022f));
            p.Stump = Flesh.Of(Flesh.Stump(new Vector3(0, -0.225f, -0.01f), M.Down, -M.Forward, 0.128f, Flesh.Cell.Waist, 16, 9), Flesh.Spine(new Vector3(0, -0.215f, -0.075f), new Vector3(0, -1, -0.12f), 0.16f, 5, 0.021f), Flesh.Ribs(new Vector3(0, -0.215f, -0.01f), 0.1f));
            p.Wound = Flesh.Patch(p.Fur, new Vector3(0.05f, -0.13f, 0.12f), M.Norm(new Vector3(0.25f, 0, 1), M.Up), 0.125f, Flesh.Cell.Ribs, 0.012f);
            return p;
        }

        /// <summary>The bottom half. No legs. There never were any.</summary>
        public static PartMesh Hips()
        {
            var fur = new Sculpt(0.08f).Ball(0, -0.29f, -0.01f, 0.13f, 1.1f, 0.95f, 0.95f).Ball(0, -0.37f, -0.02f, 0.085f, 1.2f, 0.8f, 1f).Skin(0.033f, White);
            PartMesh p = Finish(fur, Blob(0, -0.3f, 0.085f, 0.085f, 0.085f, 0.04f, Skin, 12));
            p.Stump = Flesh.Of(Flesh.Stump(new Vector3(0, -0.2f, -0.01f), M.Up, -M.Forward, 0.122f, Flesh.Cell.Waist, 14, 21), Flesh.Spine(new Vector3(0, -0.21f, -0.07f), new Vector3(0, 1, -0.1f), 0.07f, 2, 0.022f), Flesh.Coil(new Vector3(0, -0.185f, 0.02f), 0.06f, 0.017f, 40, 3));
            return p;
        }

        /// <summary>What is left on the chest when an arm is gone.</summary>
        public static MeshData Socket(bool left) => Flesh.Of(Flesh.Stump(new Vector3(left ? -0.182f : 0.182f, -0.095f, -0.01f), left ? -M.Right : M.Right, M.Up, 0.068f, Flesh.Cell.Socket, 11, left ? 31 : 37));

        /// <summary>What is left on top of the chest when the head is gone.</summary>
        public static MeshData NeckStump() => Flesh.Of(Flesh.Stump(new Vector3(0, 0.012f, -0.01f), M.Up, -M.Forward, 0.078f, Flesh.Cell.Neck, 12, 51), Flesh.Spine(new Vector3(0, 0.0f, -0.035f), new Vector3(0, 1, 0.1f), 0.055f, 2, 0.017f));

        public static PartMesh UpperArm()
        {
            var fur = MeshData.Tube(new[] { new Vector3(0, 0, -0.03f), new Vector3(0, 0, 0.03f), new Vector3(0, 0.004f, 0.3f), new Vector3(0, 0, 0.75f), new Vector3(0, 0, 1f), new Vector3(0, 0, 1.05f) }, new[] { 0.052f, 0.057f, 0.066f, 0.054f, 0.05f, 0.028f }, White, 11);
            PartMesh p = Finish(new[] { fur }, new MeshData[0], ArmGrow);
            // The arm is squeezed to length when it is drawn, so the stump is stretched first to come out right.
            p.Stump.Add(Flesh.Of(Flesh.Stump(Vector3.Zero, -M.Forward, M.Up, 0.06f, Flesh.Cell.Arm, 12, 41), Flesh.Shard(new Vector3(0.003f, 0.003f, 0), -M.Forward, 0.06f, 0.0135f, 43)), new Vector3(0, 0, -0.034f), Quaternion.Identity, new Vector3(1, 1, 1 / ApePose.Upper));
            return p;
        }

        public static PartMesh ForeArm()
        {
            var fur = MeshData.Tube(new[] { new Vector3(0, 0, -0.05f), new Vector3(0, 0, 0.0f), new Vector3(0, 0, 0.35f), new Vector3(0, 0, 0.8f), new Vector3(0, 0, 0.97f), new Vector3(0, 0, 1f) }, new[] { 0.028f, 0.05f, 0.064f, 0.06f, 0.066f, 0.045f }, White, 11);
            return Finish(new[] { fur }, new[] { Stitches(new Vector3(0, 0, 0.93f), M.Forward, 0.062f, 7, 0.018f) }, ArmGrow);
        }

        /// <summary>Right hand, palm down, fingers along +Z. Mirror it for the left.</summary>
        public static PartMesh Hand()
        {
            var s = new Sculpt(0.026f).Ball(0, 0, 0.01f, 0.048f, 1.05f, 0.7f, 1.1f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.033f + i * 0.023f, len = i == 0 || i == 3 ? 0.088f : 0.102f;
                s.Limb(new Vector3(x, 0.002f, 0.045f), new Vector3(x * 1.12f, -0.006f, len), 0.0145f, 0.0135f).Limb(new Vector3(x * 1.12f, -0.006f, len), new Vector3(x * 1.1f, -0.03f, len + 0.017f), 0.0135f, 0.0125f);
            }
            s.Limb(new Vector3(-0.035f, -0.006f, 0.0f), new Vector3(-0.071f, -0.018f, 0.036f), 0.017f, 0.0145f);
            var fur = MeshData.Ball(new Vector3(0, 0.004f, -0.012f), new Vector3(0.053f, 0.045f, 0.045f), White, 12);
            return Finish(fur, s.Skin(0.0125f, Skin));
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
                case "bucket": return Done(MeshData.Tube(new[] { V(0, 0.09f, -0.05f), V(0, 0.32f, -0.06f) }, new[] { 0.2f, 0.15f }, 0x9AA3AE, 16), MeshData.Tube(new[] { V(0, 0.08f, -0.05f), V(0, 0.105f, -0.05f) }, new[] { 0.213f, 0.213f }, 0x6E7681, 16), MeshData.Tube(new[] { V(-0.2f, 0.12f, -0.05f), V(-0.17f, 0.03f, 0.06f), V(0, -0.0f, 0.18f), V(0.17f, 0.03f, 0.06f), V(0.2f, 0.12f, -0.05f) }, new[] { 0.008f, 0.008f, 0.008f, 0.008f, 0.008f }, 0x4A505C, 6));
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
                    var c = new System.Collections.Generic.List<MeshData> { MeshData.Tube(new[] { V(0, 0.14f, -0.05f), V(0, 0.2f, -0.05f) }, new[] { 0.135f, 0.145f }, 0xFFC21A, 16) };
                    for (int i = 0; i < 7; i++) { double a = i * 2 * Math.PI / 7; var d = V((float)Math.Sin(a), 0, (float)Math.Cos(a)); c.Add(MeshData.Tube(new[] { V(0, 0.19f, -0.05f) + d * 0.13f, V(0, 0.29f, -0.05f) + d * 0.16f }, new[] { 0.036f, 0.007f }, 0xFFC21A, 6)); c.Add(MeshData.Ball(V(0, 0.3f, -0.05f) + d * 0.163f, V(0.017f, 0.017f, 0.017f), i % 2 == 0 ? 0xE23B3B : 0x3FA9F5, 7)); }
                    return Done(c.ToArray());
                default: return new MeshData();
            }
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

        public static MeshData IceShard() => Done(MeshData.Tube(new[] { V(0, 0, -0.18f), V(0, 0, 0.02f), V(0, 0, 0.2f) }, new[] { 0.01f, 0.075f, 0.005f }, 0xBFF0FF, 6));
    }
}
