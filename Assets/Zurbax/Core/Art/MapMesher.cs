using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>One drawable piece of a map. Pieces are split where they need to move or vanish on their own.</summary>
    public sealed class MapPiece
    {
        public int Group;
        public int Mover = -1;
        public MeshData Mesh = new MeshData();
    }

    /// <summary>
    /// Turns map blocks into meshes. Every face is cut into tiles of up to two metres that each show one whole
    /// cell of the theme's texture atlas, so one material draws an entire map.
    /// </summary>
    public static class MapMesher
    {
        public const int Cells = 8;
        private const float Tile = 2f, InkWidth = 0.032f;
        /// <summary>A tile is 60 pixels in a cell of 64. The rest repeats it, so tiles meet without a seam and far away no cell leaks into the next.</summary>
        private const float Pad = 2f / 64;

        public static List<MapPiece> Build(MapDef map)
        {
            var pieces = new Dictionary<(int, int, int), MapPiece>();
            for (int i = 0; i < map.Shapes.Count; i++)
            {
                Shape s = map.Shapes[i];
                if ((s.Flags & ShapeFlags.Hidden) != 0) continue;
                // Still blocks are also cut into 48 m squares, so what is behind you is never drawn.
                int area = s.Mover >= 0 || s.Group > 0 ? 0 : 1 + (int)Math.Floor(s.Pos.X / 48f + 50) * 100 + (int)Math.Floor(s.Pos.Z / 48f + 50);
                var key = (s.Group, s.Mover, area);
                if (!pieces.TryGetValue(key, out MapPiece p)) pieces[key] = p = new MapPiece { Group = s.Group, Mover = s.Mover };
                Add(p.Mesh, s);
            }
            return new List<MapPiece>(pieces.Values);
        }

        /// <summary>Atlas position for a material. Each has a top picture and a side picture.</summary>
        public static Vector2 Cell(Mat m, bool top, float u, float v)
        {
            int i = (int)m * 2 + (top ? 0 : 1), x = i % Cells, y = i / Cells;
            u = M.Lerp(Pad, 1 - Pad, u); v = M.Lerp(Pad, 1 - Pad, v);
            return new Vector2((x + u) / Cells, 1f - (y + 1 - v) / Cells);
        }

        /// <summary>
        /// The block as it is drawn: trims a few millimetres bigger than what they sit on. Blocks may then share a plane
        /// without their faces fighting over it, and collisions do not change.
        /// </summary>
        public static Shape Drawn(Shape s)
        {
            int rank = s.Mat switch
            {
                Mat.Hazard => 5, Mat.Yellow => 4, Mat.Accent => 4, Mat.White => 4, Mat.Dark => 3, Mat.Ink => 3, Mat.Ice => 2, Mat.Metal => 2, Mat.Crate => 2,
                Mat.Tile => 1, Mat.Wood => 1, Mat.Red => 1, Mat.Blue => 1, Mat.Rock => 1, Mat.Dirt => 1, _ => 0
            };
            s.Half += new Vector3(rank * 0.004f);
            return s;
        }

        private static bool Glowing(Mat m) => m == Mat.Glow || m == Mat.Bounce || m == Mat.Volt || m == Mat.Beacon;

        public static void Add(MeshData o, Shape s)
        {
            bool ink = (s.Flags & ShapeFlags.NoInk) == 0 && s.Mat != Mat.Glow;
            // Far scenery is huge, so its line has to be too.
            s = Drawn(s);
            float line = InkWidth * M.Clamp(Math.Max(s.Half.X, s.Half.Z) / 4f, 1f, 3.2f);
            Vector3 P(Vector3 l) => s.Pos + s.Ax * l.X + s.Ay * l.Y + s.Az * l.Z;
            if (s.Kind == ShapeKind.Box) { Box(o, s, P); if (ink) BoxInk(o, s, P, line); }
            else if (s.Kind == ShapeKind.Cylinder) Cylinder(o, s, P, ink ? line : 0);
            else Ball(o, s, P, ink ? line : 0);
        }

        /// <summary>Brightness of a face: light from above, a little different on each side, darker lower down.</summary>
        private static Vector3 Light(Vector3 n, Mat m, float down)
        {
            if (Glowing(m)) return Vector3.One;
            float k = n.Y > 0.5f ? 1f : n.Y < -0.5f ? 0.55f : 0.84f + 0.09f * n.X - 0.05f * n.Z;
            if (n.Y <= 0.5f) k *= M.Lerp(1f, 0.74f, M.Clamp01(down / 6f));
            return new Vector3(k, k, k * M.Lerp(1f, 1.05f, 1 - k));
        }

        private static float Ease(float t) => t * t * (3 - 2 * t);

        /// <summary>Big soft patches that do not follow the blocks, a few metres across, so a long floor never looks stamped.</summary>
        private static float Patch(Vector3 p)
        {
            float At(int x, int y, int z) => MeshData.Hash(new Vector3(x, y, z));
            float Layer(Vector3 q)
            {
                int x = (int)Math.Floor(q.X), y = (int)Math.Floor(q.Y), z = (int)Math.Floor(q.Z); float a = Ease(q.X - x), b = Ease(q.Y - y), c = Ease(q.Z - z);
                float Side(int k) => M.Lerp(M.Lerp(At(x, y, k), At(x + 1, y, k), a), M.Lerp(At(x, y + 1, k), At(x + 1, y + 1, k), a), b);
                return M.Lerp(Side(z), Side(z + 1), c);
            }
            return 0.84f + 0.32f * (0.65f * Layer(p / 9f) + 0.35f * Layer(p / 3.7f + new Vector3(7, 3, 5)));
        }

        private static void Box(MeshData o, Shape s, Func<Vector3, Vector3> P)
        {
            Vector3 h = s.Half;
            for (int f = 0; f < 6; f++)
            {
                MeshData.Axis(f, out Vector3 n, out Vector3 u, out Vector3 v);
                float w = Vector3.Dot(Vector3.Abs(u), h) * 2, t = Vector3.Dot(Vector3.Abs(v), h) * 2;
                Vector3 wn = s.Ax * n.X + s.Ay * n.Y + s.Az * n.Z, c = n * h;
                bool top = f < 2;
                // Pictures like signs, crates and glowing panels are stretched to fit; everything else tiles.
                bool fit = s.Mat == Mat.Crate || s.Mat == Mat.Sign || s.Mat == Mat.Glow || s.Mat == Mat.Bounce || s.Mat == Mat.Beacon;
                int nu = fit ? 1 : Math.Max(1, (int)Math.Ceiling(w / Tile - 0.05f)), nv = fit ? 1 : Math.Max(1, (int)Math.Ceiling(t / Tile - 0.05f));
                bool flip = Vector3.Dot(Vector3.Cross(u, v), n) > 0; bool plain = Glowing(s.Mat) || s.Mat == Mat.Sign || s.Mat == Mat.Ink;
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        // Side pictures hang from the top edge, so grass lips and trims always line up.
                        float a0 = w * i / nu, a1 = w * (i + 1) / nu, b1 = t - Math.Min(t, Tile * j), b0 = t - Math.Min(t, Tile * (j + 1));
                        float ul = fit ? 1 : Math.Min(1, (a1 - a0) / Tile), vl = fit ? 1 : Math.Min(1, (b1 - b0) / Tile);
                        if (top) { b0 = t * j / nv; b1 = t * (j + 1) / nv; if (!fit) vl = Math.Min(1, (b1 - b0) / Tile); }
                        if (b1 - b0 < 1e-3f) continue;
                        int q = o.Pos.Count;
                        for (int k = 0; k < 4; k++)
                        {
                            bool ku = k == 1 || k == 2, kv = k >= 2;
                            float a = (ku ? a1 : a0) - w * 0.5f, b = (kv ? b1 : b0) - t * 0.5f;
                            Vector3 p = P(c + u * a + v * b);
                            o.Vert(p, Light(wn, s.Mat, top ? 0 : t * 0.5f - b) * (plain ? 1 : Patch(p)), Cell(s.Mat, top, ku ? ul : 0, kv ? 1 : 1 - vl));
                        }
                        if (flip) o.Quad(q, q + 1, q + 2, q + 3); else o.Quad(q, q + 3, q + 2, q + 1);
                    }
            }
        }

        private static void BoxInk(MeshData o, Shape s, Func<Vector3, Vector3> P, float line)
        {
            int q = o.Pos.Count;
            for (int i = 0; i < 8; i++)
            {
                Vector3 k = new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1);
                float w = line * (0.75f + 0.5f * MeshData.Hash(s.Pos + k));
                o.Vert(P(k * (s.Half + new Vector3(w, w, w))), Vector3.Zero, Cell(Mat.Ink, true, 0.5f, 0.5f));
            }
            // Wound backwards on purpose: only the far inside of the shell is visible.
            void F(int a, int b, int c, int d) => o.Quad(q + a, q + b, q + c, q + d);
            F(0, 4, 5, 1); F(2, 3, 7, 6); F(0, 1, 3, 2); F(4, 6, 7, 5); F(0, 2, 6, 4); F(1, 5, 7, 3);
        }

        private static void Cylinder(MeshData o, Shape s, Func<Vector3, Vector3> P, float line)
        {
            float r = s.Half.X, h = s.Half.Y;
            int seg = M.Clamp((int)(r * 6) + 9, 10, 28), rows = Math.Max(1, (int)Math.Ceiling(h * 2 / Tile - 0.05f)), wrap = Math.Max(1, (int)Math.Round(2 * Math.PI * r / Tile));
            for (int j = 0; j < rows; j++)
            {
                float y1 = h - Math.Min(h * 2, Tile * j), y0 = h - Math.Min(h * 2, Tile * (j + 1)), vl = Math.Min(1, (y1 - y0) / Tile);
                if (y1 - y0 < 1e-3f) continue;
                for (int k = 0; k < seg; k++)
                {
                    double a0 = 2 * Math.PI * k / seg, a1 = 2 * Math.PI * (k + 1) / seg;
                    var d0 = new Vector3((float)Math.Cos(a0), 0, (float)Math.Sin(a0)); var d1 = new Vector3((float)Math.Cos(a1), 0, (float)Math.Sin(a1));
                    float u0 = k * wrap / (float)seg, u1 = (k + 1) * wrap / (float)seg, f = (float)Math.Floor(u0 + 1e-4f);
                    Vector3 n0 = s.Ax * d0.X + s.Az * d0.Z, n1 = s.Ax * d1.X + s.Az * d1.Z;
                    int q = o.Pos.Count;
                    float e0 = M.Clamp01(u0 - f), e1 = M.Clamp01(u1 - f);
                    o.Vert(P(d0 * r + M.Up * y0), Light(n0, s.Mat, h - y0), Cell(s.Mat, false, e0, 1 - vl)); o.Vert(P(d1 * r + M.Up * y0), Light(n1, s.Mat, h - y0), Cell(s.Mat, false, e1, 1 - vl));
                    o.Vert(P(d1 * r + M.Up * y1), Light(n1, s.Mat, h - y1), Cell(s.Mat, false, e1, 1)); o.Vert(P(d0 * r + M.Up * y1), Light(n0, s.Mat, h - y1), Cell(s.Mat, false, e0, 1));
                    o.Quad(q, q + 3, q + 2, q + 1);
                }
            }
            for (int e = -1; e <= 1; e += 2)
            {
                Vector3 n = s.Ay * e, l = Light(n, s.Mat, e > 0 ? 0 : h * 2);
                float k0 = Math.Min(0.5f, r / Tile);
                int c = o.Vert(P(M.Up * (h * e)), l, Cell(s.Mat, true, 0.5f, 0.5f));
                for (int k = 0; k <= seg; k++) { double a = 2 * Math.PI * k / seg; float x = (float)Math.Cos(a), z = (float)Math.Sin(a); o.Vert(P(new Vector3(x * r, h * e, z * r)), l, Cell(s.Mat, true, 0.5f + x * k0, 0.5f + z * k0)); }
                for (int k = 0; k < seg; k++) if (e > 0) o.Tri(c, c + k + 2, c + k + 1); else o.Tri(c, c + k + 1, c + k + 2);
            }
            if (line <= 0) return;
            int g = o.Pos.Count; Vector2 iu = Cell(Mat.Ink, true, 0.5f, 0.5f);
            for (int k = 0; k < seg; k++)
            {
                double a = 2 * Math.PI * k / seg; float w = line * (0.75f + 0.5f * MeshData.Hash(s.Pos + new Vector3(k, 0, 1))); var d = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)) * (r + w);
                o.Vert(P(d - M.Up * (h + line)), Vector3.Zero, iu); o.Vert(P(d + M.Up * (h + line)), Vector3.Zero, iu);
            }
            int lo = o.Vert(P(-M.Up * (h + line)), Vector3.Zero, iu), hi = o.Vert(P(M.Up * (h + line)), Vector3.Zero, iu);
            for (int k = 0; k < seg; k++)
            {
                int a = g + k * 2, b = g + (k + 1) % seg * 2;
                o.Quad(a, b, b + 1, a + 1); o.Tri(hi, a + 1, b + 1); o.Tri(lo, b, a);
            }
        }

        private static void Ball(MeshData o, Shape s, Func<Vector3, Vector3> P, float line)
        {
            // Leaves and clouds are lumpy balls rather than perfect ones.
            float r = s.Half.X; int seg = r > 3 ? 20 : 16, rings = seg / 2;
            float lump = s.Mat == Mat.Leaf ? 0.07f : s.Mat == Mat.White ? 0.03f : 0f;
            for (int pass = 0; pass < (line > 0 ? 2 : 1); pass++)
            {
                int g = o.Pos.Count;
                for (int y = 0; y <= rings; y++)
                    for (int x = 0; x <= seg; x++)
                    {
                        double a = Math.PI * y / rings, b = 2 * Math.PI * (x % seg) / seg;
                        var d = new Vector3((float)(Math.Sin(a) * Math.Cos(b)), (float)Math.Cos(a), (float)(Math.Sin(a) * Math.Sin(b)));
                        float k = r * (1 + lump * (MeshData.Hash(d * 3 + s.Pos) * 2 - 1));
                        if (pass == 0)
                        {
                            float lit = M.Lerp(s.Mat == Mat.White ? 0.88f : 0.66f, 1f, M.Clamp01(d.Y * 0.62f + 0.55f)), side = Math.Abs((x / (float)seg * 4) % 2 - 1), up = Math.Abs(y / (float)rings * 2 - 1);
                            o.Vert(P(d * k), new Vector3(lit, lit, M.Lerp(lit, 1, 0.12f)), Cell(s.Mat, true, side, up));
                        }
                        else o.Vert(P(d * (k + line * (0.7f + 0.6f * MeshData.Hash(d)))), Vector3.Zero, Cell(Mat.Ink, true, 0.5f, 0.5f));
                    }
                for (int y = 0; y < rings; y++)
                    for (int x = 0; x < seg; x++)
                    {
                        int i = g + y * (seg + 1) + x, j = i + seg + 1;
                        if (pass == 0) { if (y > 0) o.Tri(i, i + 1, j + 1); if (y < rings - 1) o.Tri(i, j + 1, j); }
                        else { if (y > 0) o.Tri(i, j + 1, i + 1); if (y < rings - 1) o.Tri(i, j, j + 1); }
                    }
            }
        }
    }
}
