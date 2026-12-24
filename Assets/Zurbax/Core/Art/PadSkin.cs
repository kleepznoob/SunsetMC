using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    public struct PadText
    {
        public string Text;
        /// <summary>Middle of the box, and its size, in metres.</summary>
        public Vector2 At, Box;
        /// <summary>Letter size in metres.</summary>
        public float Size;
        public int Color;
        /// <summary>-1 left, 0 middle, 1 right.</summary>
        public int Align;
        /// <summary>Fat marker letters instead of neat handwriting.</summary>
        public bool Fat;
        public bool Outline;
    }

    /// <summary>
    /// How a pad looks: X right and Y up as you read it, Z into the wall. The view turns it by Yaw + 180.
    /// </summary>
    public sealed class PadFace
    {
        public readonly MeshData Mesh = new MeshData();
        public readonly List<PadText> Texts = new List<PadText>();
        /// <summary>Resources path of the picture, or empty.</summary>
        public string Image = "";
        public Vector2 ImageAt, ImageSize, UvMin = Vector2.Zero, UvMax = Vector2.One;
        public float ImageLight = 1f;
        public const float ImageZ = -0.012f, TextZ = -0.02f;
    }

    /// <summary>Hand-made looking boards: uneven edges, a fat black line, a coloured frame that goes white when picked.</summary>
    public static class PadSkin
    {
        public const int Board = 0x1C1A21, White = 0xFFFFFF, Grey = 0x8D8A94;
        private const float Line = 0.022f;


        /// <summary>Changes whenever the pad has to be drawn again.</summary>
        public static int Stamp(Pad p)
        {
            var h = new HashCode();
            h.Add(p.Title); h.Add(p.Body); h.Add(p.Kind == PadKind.Keys && p.Flash > 0); h.Add(p.Foot); h.Add(p.Image); h.Add(p.Tint); h.Add(p.On); h.Add(p.Off); h.Add(p.W);
            foreach (int d in p.Dots) h.Add(d);
            return h.ToHashCode();
        }

        public static PadFace Draw(Pad p)
        {
            var f = new PadFace();
            switch (p.Kind)
            {
                case PadKind.Poster: Poster(f, p); break;
                case PadKind.Card: Card(f, p); break;
                case PadKind.Button: Button(f, p); break;
                case PadKind.Swatch: Swatch(f, p); break;
                case PadKind.Gong: Gong(f, p); break;
                case PadKind.Keys: Keys(f, p); break;
                case PadKind.Screen: Screen(f, p); break;
                case PadKind.Row: Row(f, p); break;
                default: Plain(f, p); break;
            }
            return f;
        }

        // ---------------------------------------------------------------- the kinds

        private static void Poster(PadFace f, Pad p)
        {
            const float rim = 0.12f, strip = 0.38f;
            int seed = Seed(p);
            // The frame: painted wood until you touch it, then white.
            int frame = p.On ? White : p.Off ? 0x4A4650 : Darker(p.Tint, 0.62f);
            Slab(f.Mesh, 0, 0, p.W, p.H, 0, frame, seed, true);
            float iw = p.W - rim * 2, ih = p.H - rim - strip, iy = p.H * 0.5f - rim - ih * 0.5f;
            Slab(f.Mesh, 0, iy, iw, ih, -0.006f, 0x000000, seed + 1, false);
            Picture(f, p, 0, iy, iw, ih);
            Slab(f.Mesh, 0, iy - ih * 0.5f + 0.17f, iw + 0.07f, 0.29f, -0.018f, 0x000000, seed + 2, false, 0.02f);
            f.Texts.Add(new PadText { Text = p.Title, At = new Vector2(-iw * 0.5f + 0.75f, iy - ih * 0.5f + 0.17f), Box = new Vector2(1.36f, 0.3f), Size = 0.21f, Color = White, Align = -1, Fat = true });
            if (p.Foot != "") f.Texts.Add(new PadText { Text = p.Foot, At = new Vector2(iw * 0.5f - 0.4f, iy - ih * 0.5f + 0.17f), Box = new Vector2(0.74f, 0.2f), Size = 0.14f, Color = 0xFFE48A, Align = 1 });
            // Votes: one dot each, under the picture, still inside the frame.
            int n = p.Dots.Count;
            float gap = Math.Min(0.22f, (iw - 0.2f) / Math.Max(1, n)), y = -p.H * 0.5f + strip * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * gap;
                Dot(f.Mesh, x, y, 0.094f, -0.006f, 0x000000, seed + i);
                Dot(f.Mesh, x, y, 0.074f, -0.010f, p.Dots[i], seed + i);
            }
            if (n == 0) f.Texts.Add(new PadText { Text = p.Off ? "DAILY RUNS ALL THREE" : p.Body, At = new Vector2(0, y), Box = new Vector2(iw, 0.24f), Size = 0.15f, Color = p.On ? 0x000000 : 0xFFF3D8, Align = 0 });
        }

        private static void Card(PadFace f, Pad p)
        {
            int seed = Seed(p);
            bool small = p.H < 0.8f;
            float rim = small ? 0.028f : 0.05f, w = p.W - rim * 2, h = p.H - rim * 2, top = h * 0.5f;
            Slab(f.Mesh, 0, 0, p.W, p.H, 0, p.On ? White : p.Off ? 0x4A4650 : p.Tint, seed, true);
            Slab(f.Mesh, 0, 0, w, h, -0.006f, Board, seed + 1, false);
            float ts = small ? 0.082f : M.Clamp(w * 1.35f / Math.Max(7, p.Title.Length), 0.1f, 0.19f), fs = small ? 0.074f : 0.14f, bs = small ? 0 : 0.128f;
            int ink = p.Off ? Grey : White;
            f.Texts.Add(new PadText { Text = p.Title, At = new Vector2(0, top - ts * 0.72f), Box = new Vector2(w, ts * 1.4f), Size = ts, Color = ink, Fat = true });
            float bottom = -top;
            if (p.Foot != "")
            {
                float bar = fs * 1.5f;
                Slab(f.Mesh, 0, bottom + bar * 0.5f + 0.01f, w * 0.94f, bar, -0.010f, p.On ? White : p.Off ? 0x35323B : p.Tint, seed + 2, false);
                f.Texts.Add(new PadText { Text = p.Foot, At = new Vector2(0, bottom + bar * 0.5f + 0.012f), Box = new Vector2(w * 0.94f, bar), Size = fs, Color = p.Off ? Grey : 0x000000 });
                bottom += bar + 0.02f;
            }
            if (p.Body != "" && !small)
            {
                float bh = Lines(p.Body, w - 0.06f, bs) * bs * 1.12f + 0.02f;
                f.Texts.Add(new PadText { Text = p.Body, At = new Vector2(0, bottom + bh * 0.5f), Box = new Vector2(w - 0.06f, bh), Size = bs, Color = p.Off ? Grey : 0xDDD8E4 });
                bottom += bh;
            }
            float room = top - ts * 1.42f - bottom, side = Math.Min(room, w * 0.92f);
            if (p.Image != "") Picture(f, p, 0, bottom + room * 0.5f, side, side);
        }

        /// <summary>A round brass plate. The next one to hit is bright, the others are dull.</summary>
        private static void Gong(PadFace f, Pad p)
        {
            int seed = Seed(p), brass = p.On ? 0xFFC21A : 0x9A7A3A, edge = p.On ? White : 0x5E4A26; float r = p.W * 0.5f;
            Dot(f.Mesh, 0, 0, r, 0, 0x000000, seed); Dot(f.Mesh, 0, 0, r * 0.94f, -0.006f, edge, seed + 1); Dot(f.Mesh, 0, 0, r * 0.84f, -0.010f, 0x000000, seed + 2); Dot(f.Mesh, 0, 0, r * 0.8f, -0.014f, brass, seed + 3); Dot(f.Mesh, 0, 0, r * 0.46f, -0.018f, Darker(brass, 0.8f), seed + 4);
            f.Texts.Add(new PadText { Text = p.Title, At = new Vector2(0, p.Body == "" ? 0 : 0.06f), Box = new Vector2(r, r), Size = 0.36f, Color = p.On ? 0x000000 : 0x2A2214, Fat = true });
            if (p.Body != "") f.Texts.Add(new PadText { Text = p.Body, At = new Vector2(0, -r * 0.62f), Box = new Vector2(r * 1.5f, 0.14f), Size = 0.11f, Color = 0x000000 });
        }

        private static void Button(PadFace f, Pad p)
        {
            int seed = Seed(p);
            bool dark = Bright(p.Tint) < 0.35f;
            int face = p.On && dark ? 0x3B5A2C : p.Off ? Darker(p.Tint, dark ? 0.7f : 0.45f) : p.Tint, ink = p.Off ? (dark ? 0x77747E : 0xB9B4C0) : dark ? White : 0x000000;
            if (p.On && !dark) { face = White; ink = 0; }
            Slab(f.Mesh, 0, 0, p.W, p.H, 0, face, seed, true);
            if (p.W > 2.5f && p.Body != "")
            {
                // Rows: what it is, the numbers, what touching does.
                float s = Math.Min(0.19f, p.H * 0.6f), l = -p.W * 0.5f + 0.08f, r = p.W * 0.5f - 0.05f, go = 0.78f, info = p.Id[0] == 'q' ? 0.5f : 1.12f, name = r - go - info - 0.06f - l;
                f.Texts.Add(new PadText { Text = p.Title, At = new Vector2(l + name * 0.5f, 0), Box = new Vector2(name, p.H), Size = Math.Min(s, name / Math.Max(1, p.Title.Length) / 0.45f), Color = ink, Align = -1 });
                f.Texts.Add(new PadText { Text = p.Body, At = new Vector2(r - go - info * 0.5f - 0.04f, 0), Box = new Vector2(info, p.H), Size = Math.Min(s * 0.8f, info / Math.Max(1, p.Body.Length) / 0.44f), Color = p.Off ? 0x77747E : 0xD0CBD8, Align = 1 });
                Slab(f.Mesh, r - go * 0.5f, 0, go, p.H * 0.78f, -0.008f, !p.Off ? p.On ? White : 0xFFC21A : 0x35323B, seed + 3, false);
                f.Texts.Add(new PadText { Text = p.Foot, At = new Vector2(r - go * 0.5f, 0), Box = new Vector2(go, p.H), Size = Math.Min(s * 0.85f, 1.7f / Math.Max(4, p.Foot.Length) ), Color = !p.Off ? 0x000000 : 0x77747E });
                return;
            }
            float t = Math.Min(p.H * 0.46f, p.W * 1.55f / Math.Max(4, p.Title.Length));
            bool two = p.Body != "";
            f.Texts.Add(new PadText { Text = p.Title, At = new Vector2(0, two ? p.H * 0.15f : 0), Box = new Vector2(p.W, p.H), Size = t, Color = ink, Fat = true });
            if (two) f.Texts.Add(new PadText { Text = p.Body, At = new Vector2(0, -p.H * 0.24f), Box = new Vector2(p.W, p.H * 0.4f), Size = p.H * 0.22f, Color = ink });
        }

        /// <summary>A keyboard.</summary>
        private static void Keys(PadFace f, Pad p)
        {
            int seed = Seed(p);
            Slab(f.Mesh, 0, 0, p.W, p.H, 0, p.Tint, seed, true); Slab(f.Mesh, 0, 0, p.W - 0.07f, p.H - 0.07f, -0.006f, Board, seed + 1, false);
            for (int i = 0; i < Pad.Keys.Length; i++)
            {
                char k = Pad.Keys[i]; int wide = i + 1 < Pad.Keys.Length && Pad.Keys[i + 1] == k ? 2 : 1; if (i > 0 && Pad.Keys[i - 1] == k) continue;
                Vector2 at = p.KeyAt(i % Pad.KeyCols, i / Pad.KeyCols); at.X += (wide - 1) * p.KeyW * 0.5f; bool hot = p.Flash > 0 && p.Body.Length > 0 && p.Body[0] == k;
                Slab(f.Mesh, at.X, at.Y, p.KeyW * wide - 0.028f, p.KeyH - 0.028f, -0.012f, hot ? White : k == '<' ? 0xE23B3B : k == '>' ? 0x5DBB3F : 0x3A3742, seed + 3 + i, false);
                float dot = wide > 1 ? 0.0072f : 0.015f; Dots(f.Mesh, k == '<' ? "RUB OUT" : k == '>' ? "ENTER" : k == ' ' ? "SPACE" : k.ToString(), at.X, at.Y + dot * 3.5f, dot, p.KeyW * wide - 0.06f, hot || wide > 1 && k != ' ' ? 0x0D1017 : White, 0, -0.018f);
            }
        }

        /// <summary>The front of a computer: dark glass and letters made of dots.</summary>
        private static void Screen(PadFace f, Pad p)
        {
            int seed = Seed(p); float l = -p.W * 0.5f + 0.1f, w = p.W - 0.2f, y = p.H * 0.5f - 0.09f;
            Slab(f.Mesh, 0, 0, p.W, p.H, 0, 0x26232C, seed, true); Slab(f.Mesh, 0, 0, p.W - 0.09f, p.H - 0.09f, -0.004f, 0x0D1017, seed + 1, false);
            Dots(f.Mesh, p.Title, l, y, 0.0125f, w, p.Tint, -1); Bar(f.Mesh, l, y - 0.11f, w, 0.008f, p.Tint); y -= 0.17f;
            if (p.Body != "") foreach (string line in p.Body.Split('\n')) { Dots(f.Mesh, line, l, y, 0.0098f, w, White, -1); y -= 0.112f; }
            if (p.Foot != "") Dots(f.Mesh, p.Foot, l, y - 0.03f, 0.02f, w, p.Tint, -1);
        }

        /// <summary>Something to touch on a screen: a line with a word at each end, or a button with one in the middle.</summary>
        private static void Row(PadFace f, Pad p)
        {
            int face = p.On ? White : p.Off ? 0x1A1D26 : p.Tint, ink = p.On ? 0x0D1017 : p.Off ? 0x5B6070 : Bright(p.Tint) > 0.3f ? 0x0D1017 : White; float dot = Math.Min(p.Letter, p.H * 0.6f / 7), w = p.W - 0.05f;
            // The ones on the case are real buttons that stick out. The rest is only on the screen.
            if (p.H > 0.18f) Slab(f.Mesh, 0, 0, p.W, p.H, 0, face, Seed(p), true); else Bar(f.Mesh, -p.W * 0.5f, p.H * 0.5f, p.W, p.H, 0x0D1017, 0); if (p.H <= 0.18f) Bar(f.Mesh, -p.W * 0.5f + 0.006f, p.H * 0.5f - 0.006f, p.W - 0.012f, p.H - 0.012f, face, -0.003f);
            float y = dot * 3.5f;
            if (p.Body == "") { Dots(f.Mesh, p.Title, 0, y, dot, w, ink, 0); return; }
            Dots(f.Mesh, p.Title, -w * 0.5f, y, dot, w * 0.6f, ink, -1); Dots(f.Mesh, p.Body, w * 0.5f, y, dot, w * 0.38f, p.Off || p.On ? ink : 0xFFC21A, 1);
        }

        private static void Bar(MeshData o, float left, float top, float w, float h, int hex, float z = -0.008f)
        {
            Vector3 c = MeshData.Rgb(hex);
            int a = o.Vert(new Vector3(left, top, z), c); o.Vert(new Vector3(left + w, top, z), c); o.Vert(new Vector3(left + w, top - h, z), c); o.Vert(new Vector3(left, top - h, z), c); o.Quad(a, a + 1, a + 2, a + 3);
        }

        /// <summary>Writes a line dot by dot, smaller if it would not fit. "x" is its left end, its middle or its right end.</summary>
        private static void Dots(MeshData o, string text, float x, float top, float dot, float room, int hex, int align, float z = -0.008f)
        {
            if (text.Length == 0) return;
            float small = Math.Min(dot, room / (text.Length * Ascii.W - 1)), wide = (text.Length * Ascii.W - 1) * small; top -= (dot - small) * 3.5f; x -= align < 0 ? 0 : align > 0 ? wide : wide * 0.5f;
            for (int i = 0; i < text.Length; i++)
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 5; c++)
                    {
                        if (!Ascii.Dot(text[i], c, r)) continue;
                        int n = 1; while (Ascii.Dot(text[i], c + n, r)) n++;
                        Bar(o, x + (i * Ascii.W + c) * small, top - r * small, n * small, small, hex, z); c += n;
                    }
        }

        private static void Swatch(PadFace f, Pad p)
        {
            int seed = Seed(p);
            Slab(f.Mesh, 0, 0, p.W, p.H, 0, p.On ? White : 0x3A3742, seed, true);
            Slab(f.Mesh, 0, 0, p.W - 0.07f, p.H - 0.07f, -0.006f, p.Off ? Darker(p.Tint, 0.4f) : p.Tint, seed + 1, false);
            if (p.Foot != "") f.Texts.Add(new PadText { Text = p.Foot, At = Vector2.Zero, Box = new Vector2(p.W, p.H), Size = 0.055f, Color = White, Outline = true });
            if (p.On) { Dot(f.Mesh, 0, 0, 0.062f, -0.010f, 0x000000, seed); Dot(f.Mesh, 0, 0, 0.044f, -0.014f, White, seed); }
        }

        private static void Plain(PadFace f, Pad p)
        {
            if (p.Title == "" && p.Body == "") return;
            int seed = Seed(p);
            bool line = p.Title == "" || p.Body == "";
            Slab(f.Mesh, 0, 0, p.W, p.H, 0, p.Tint == White ? 0xE9E4D8 : p.Tint, seed, true);
            Slab(f.Mesh, 0, 0, p.W - 0.07f, p.H - 0.07f, -0.006f, Board, seed + 1, false);
            float w = p.W - 0.2f, h = p.H - 0.1f;
            if (line)
            {
                string t = p.Title != "" ? p.Title : p.Body;
                float s = Math.Min(h * 0.62f, w * 1.7f / Math.Max(6, t.Length));
                f.Texts.Add(new PadText { Text = t, At = Vector2.Zero, Box = new Vector2(p.W - 0.08f, h), Size = s, Color = White, Fat = p.Title != "" });
                return;
            }
            int rows = Lines(p.Body, 100, 1) + (p.Foot != "" ? 1 : 0);
            float head = Math.Min(0.24f, h * 0.36f), rest = h - head * 1.25f, bs = Math.Min(0.17f, rest / Math.Max(1, rows) * 0.84f), y = h * 0.5f - head * 0.62f;
            f.Texts.Add(new PadText { Text = p.Title, At = new Vector2(0, y), Box = new Vector2(w, head * 1.3f), Size = head, Color = p.Tint, Align = -1, Fat = true });
            float low = p.Foot != "" ? bs * 1.25f : 0, tall = Math.Min(rest - low, Lines(p.Body, w, bs) * bs * 1.22f + 0.02f);
            f.Texts.Add(new PadText { Text = p.Body, At = new Vector2(0, h * 0.5f - head * 1.3f - tall * 0.5f), Box = new Vector2(w, tall), Size = bs, Color = White, Align = -1 });
            if (p.Foot != "") f.Texts.Add(new PadText { Text = p.Foot, At = new Vector2(0, -h * 0.5f + bs * 0.6f), Box = new Vector2(w, bs * 1.3f), Size = bs * 0.86f, Color = 0xFFC21A, Align = -1 });
        }

        // ---------------------------------------------------------------- parts

        private static void Picture(PadFace f, Pad p, float x, float y, float w, float h)
        {
            string s = p.Image;
            f.Image = (s.StartsWith("map_", StringComparison.Ordinal) ? "Art/Posters/" : "Art/Icons/") + s;
            f.ImageAt = new Vector2(x, y); f.ImageSize = new Vector2(w, h); f.ImageLight = p.Off ? 0.72f : 1f;
        }

        private static int Seed(Pad p) { int h = 17; foreach (char c in p.Id) h = h * 31 + c; return h & 0xFFFF; }
        private static float Bright(int c) { Vector3 v = MeshData.Rgb(c); return v.X * 0.3f + v.Y * 0.59f + v.Z * 0.11f; }
        private static int Darker(int c, float k) => ((int)(((c >> 16) & 255) * k) << 16) | ((int)(((c >> 8) & 255) * k) << 8) | (int)((c & 255) * k);

        /// <summary>How many lines a text takes in a box. Close enough for both fonts.</summary>
        internal static int Lines(string s, float width, float size)
        {
            int rows = 0, room = Math.Max(4, (int)(width / (size * 0.43f)));
            foreach (string line in s.TrimEnd('\n').Split('\n'))
            {
                int x = 0; rows++;
                foreach (string word in line.Split(' ')) { if (x > 0 && x + word.Length > room) { rows++; x = 0; } x += word.Length + 1; }
            }
            return rows;
        }

        private static float Wobble(int seed, int i) => (MeshData.Hash(new Vector3(seed * 0.37f + i, i * 1.7f, seed % 97)) - 0.5f) * 0.022f;

        /// <summary>A board with uneven edges. Raised ones get a black line around them and sides that reach the wall.</summary>
        private static void Slab(MeshData o, float x, float y, float w, float h, float z, int hex, int seed, bool raised, float wobble = -1)
        {
            float a = w * 0.5f, b = h * 0.5f, k = Math.Min(1f, Math.Min(w, h) / 0.6f) * (wobble >= 0 ? 0.6f : 1f);
            var e = new[] { new Vector2(-a, -b), new Vector2(-a * 0.96f, 0), new Vector2(-a, b), new Vector2(-a * 0.3f, b), new Vector2(a * 0.4f, b), new Vector2(a, b), new Vector2(a, b * 0.1f), new Vector2(a, -b), new Vector2(a * 0.35f, -b), new Vector2(-a * 0.35f, -b) };
            e[1].X = -a;
            for (int i = 0; i < e.Length; i++) e[i] += new Vector2(Wobble(seed, i * 2), Wobble(seed, i * 2 + 1)) * k + new Vector2(x, y);
            Vector3 c = MeshData.Rgb(hex);
            if (raised)
            {
                var ink = new Vector2[e.Length];
                for (int i = 0; i < e.Length; i++) { Vector2 d = e[i] - new Vector2(x, y); ink[i] = e[i] + new Vector2(Math.Sign(d.X) * (Math.Abs(d.X) > a * 0.8f ? Line : 0), Math.Sign(d.Y) * (Math.Abs(d.Y) > b * 0.8f ? Line : 0)); }
                Fan(o, ink, z + 0.004f, Vector3.Zero);
                for (int i = 0; i < ink.Length; i++)
                {
                    Vector2 p = ink[i], q = ink[(i + 1) % ink.Length];
                    int s = o.Vert(new Vector3(p, z + 0.004f), Vector3.Zero); o.Vert(new Vector3(p, z + 0.075f), Vector3.Zero); o.Vert(new Vector3(q, z + 0.075f), Vector3.Zero); o.Vert(new Vector3(q, z + 0.004f), Vector3.Zero);
                    o.Quad(s, s + 1, s + 2, s + 3);
                }
            }
            Fan(o, e, z, c);
        }

        private static void Dot(MeshData o, float x, float y, float r, float z, int hex, int seed)
        {
            var e = new Vector2[14];
            for (int i = 0; i < e.Length; i++) { float a = -i * 6.28318f / e.Length, k = r * (1 + Wobble(seed, i) * 3f); e[i] = new Vector2(x + MathF.Cos(a) * k, y + MathF.Sin(a) * k); }
            Fan(o, e, z, MeshData.Rgb(hex));
        }

        /// <summary>Points go clockwise as you look at the board.</summary>
        private static void Fan(MeshData o, Vector2[] e, float z, Vector3 c)
        {
            Vector2 m = Vector2.Zero; foreach (Vector2 p in e) m += p / e.Length;
            int s = o.Vert(new Vector3(m, z), c);
            foreach (Vector2 p in e) o.Vert(new Vector3(p, z), c);
            for (int i = 0; i < e.Length; i++) o.Tri(s, s + 1 + i, s + 1 + (i + 1) % e.Length);
        }
    }
}
