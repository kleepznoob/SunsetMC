using System;
using System.Collections.Generic;
using System.Numerics;

namespace RipDive.Core
{
    /// <summary>
    /// A plain triangle mesh with a colour per vertex. Triangles wind clockwise seen from outside, which is what
    /// Unity draws. Outlines are a second, slightly bigger, black copy turned inside out.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Pos = new List<Vector3>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        /// <summary>sRGB colour, 0 to 1. The view converts it.</summary>
        public readonly List<Vector3> Col = new List<Vector3>();
        public readonly List<int> Tris = new List<int>();

        public void Clear() { Pos.Clear(); Uv.Clear(); Col.Clear(); Tris.Clear(); }
        public int Vert(Vector3 p, Vector3 c, Vector2 uv = default) { Pos.Add(p); Col.Add(c); Uv.Add(uv); return Pos.Count - 1; }
        public void Tri(int a, int b, int c) { Tris.Add(a); Tris.Add(b); Tris.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        public static Vector3 Rgb(int hex) => new Vector3(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        /// <summary>Adds another mesh, moved into place.</summary>
        public void Add(MeshData m, Vector3 at, Quaternion rot, Vector3 scale)
        {
            int o = Pos.Count; bool flip = scale.X * scale.Y * scale.Z < 0;
            for (int i = 0; i < m.Pos.Count; i++) { Pos.Add(at + M.Rotate(rot, m.Pos[i] * scale)); Col.Add(m.Col[i]); Uv.Add(m.Uv[i]); }
            for (int i = 0; i < m.Tris.Count; i += 3) { Tris.Add(o + m.Tris[i]); Tris.Add(o + m.Tris[i + (flip ? 2 : 1)]); Tris.Add(o + m.Tris[i + (flip ? 1 : 2)]); }
        }

        /// <summary>Smooth normals, welded by position so hard-edged meshes outline without gaps.</summary>
        public Vector3[] Normals()
        {
            var sum = new Dictionary<(int, int, int), Vector3>();
            (int, int, int) Key(Vector3 p) => ((int)Math.Round(p.X * 2000), (int)Math.Round(p.Y * 2000), (int)Math.Round(p.Z * 2000));
            for (int i = 0; i < Tris.Count; i += 3)
            {
                Vector3 a = Pos[Tris[i]], b = Pos[Tris[i + 1]], c = Pos[Tris[i + 2]], n = Vector3.Cross(b - a, c - a);
                for (int k = 0; k < 3; k++) { var key = Key(Pos[Tris[i + k]]); sum.TryGetValue(key, out Vector3 s); sum[key] = s + n; }
            }
            var r = new Vector3[Pos.Count];
            for (int i = 0; i < r.Length; i++) { sum.TryGetValue(Key(Pos[i]), out Vector3 s); r[i] = M.Norm(s, M.Up); }
            return r;
        }

        /// <summary>Appends an inside-out black shell of "of", so its edge shows as a drawn line.</summary>
        public void Ink(MeshData of, float width)
        {
            Vector3[] n = of.Normals(); int o = Pos.Count;
            for (int i = 0; i < of.Pos.Count; i++)
            {
                // A slightly uneven line looks drawn rather than computed.
                Vector3 p = of.Pos[i]; float wob = 0.8f + 0.4f * Hash(p);
                Vert(p + n[i] * width * wob, Vector3.Zero);
            }
            for (int i = 0; i < of.Tris.Count; i += 3) Tri(o + of.Tris[i], o + of.Tris[i + 2], o + of.Tris[i + 1]);
        }

        internal static float Hash(Vector3 p)
        {
            int h = (int)Math.Round(p.X * 311) * 73856093 ^ (int)Math.Round(p.Y * 311) * 19349663 ^ (int)Math.Round(p.Z * 311) * 83492791;
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFF) / 65535f;
        }

        /// <summary>Paints soft light from above and in front onto the colours.</summary>
        public void Shade(float dark = 0.66f, float light = 1.06f)
        {
            Vector3[] n = Normals(); Vector3 sun = Vector3.Normalize(new Vector3(-0.35f, 0.85f, 0.4f));
            for (int i = 0; i < Pos.Count; i++)
            {
                float k = M.Lerp(dark, light, M.Clamp01(Vector3.Dot(n[i], sun) * 0.6f + 0.5f));
                Col[i] = Vector3.Min(Col[i] * k, Vector3.One);
            }
        }

        // ---------------------------------------------------------------- building blocks

        public static MeshData Ball(Vector3 at, Vector3 r, int hex, int seg = 14, Quaternion? rot = null)
        {
            var m = new MeshData(); Vector3 c = Rgb(hex); Quaternion q = rot ?? Quaternion.Identity; int rings = Math.Max(4, seg / 2 + 1);
            for (int y = 0; y <= rings; y++)
                for (int x = 0; x <= seg; x++)
                {
                    double a = Math.PI * y / rings, b = 2 * Math.PI * (x % seg) / seg;
                    m.Vert(at + M.Rotate(q, new Vector3((float)(Math.Sin(a) * Math.Cos(b)) * r.X, (float)Math.Cos(a) * r.Y, (float)(Math.Sin(a) * Math.Sin(b)) * r.Z)), c, new Vector2(x / (float)seg, 1 - y / (float)rings));
                }
            for (int y = 0; y < rings; y++)
                for (int x = 0; x < seg; x++)
                {
                    int i = y * (seg + 1) + x, j = i + seg + 1;
                    if (y > 0) m.Tri(i, i + 1, j + 1);
                    if (y < rings - 1) m.Tri(i, j + 1, j);
                }
            return m;
        }

        /// <summary>A tube through points, with a radius at each. Ends are closed.</summary>
        public static MeshData Tube(Vector3[] pts, float[] rad, int hex, int seg = 10)
        {
            var m = new MeshData(); Vector3 c = Rgb(hex);
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 d = M.Norm(pts[Math.Min(i + 1, pts.Length - 1)] - pts[Math.Max(i - 1, 0)], M.Up), s = M.Norm(Vector3.Cross(Math.Abs(d.Y) > 0.95f ? M.Forward : M.Up, d), M.Right), t = Vector3.Cross(d, s);
                for (int k = 0; k < seg; k++) { double a = 2 * Math.PI * k / seg; m.Vert(pts[i] + (s * (float)Math.Cos(a) + t * (float)Math.Sin(a)) * rad[i], c); }
            }
            for (int i = 0; i < pts.Length - 1; i++)
                for (int k = 0; k < seg; k++) { int a = i * seg + k, b = i * seg + (k + 1) % seg; m.Quad(a, a + seg, b + seg, b); }
            int s0 = m.Vert(pts[0], c), s1 = m.Vert(pts[pts.Length - 1], c), l = (pts.Length - 1) * seg;
            for (int k = 0; k < seg; k++) { m.Tri(s0, k, (k + 1) % seg); m.Tri(s1, l + (k + 1) % seg, l + k); }
            return m.Facing();
        }

        public static MeshData Block(Vector3 at, Vector3 size, int hex, Quaternion? rot = null)
        {
            var m = new MeshData(); Vector3 c = Rgb(hex), h = size * 0.5f; Quaternion q = rot ?? Quaternion.Identity;
            for (int f = 0; f < 6; f++)
            {
                Axis(f, out Vector3 n, out Vector3 u, out Vector3 v);
                int o = m.Pos.Count;
                for (int k = 0; k < 4; k++)
                {
                    float a = k == 1 || k == 2 ? 1 : -1, b = k >= 2 ? 1 : -1;
                    m.Vert(at + M.Rotate(q, (n + u * a + v * b) * h), c, new Vector2(a * 0.5f + 0.5f, b * 0.5f + 0.5f));
                }
                if (Vector3.Dot(Vector3.Cross(u, v), n) > 0) m.Quad(o, o + 1, o + 2, o + 3); else m.Quad(o, o + 3, o + 2, o + 1);
            }
            return m;
        }

        internal static void Axis(int f, out Vector3 n, out Vector3 u, out Vector3 v)
        {
            float s = f % 2 == 0 ? 1 : -1;
            if (f < 2) { n = new Vector3(0, s, 0); u = new Vector3(1, 0, 0); v = new Vector3(0, 0, 1); }
            else if (f < 4) { n = new Vector3(s, 0, 0); u = new Vector3(0, 0, 1); v = new Vector3(0, 1, 0); }
            else { n = new Vector3(0, 0, s); u = new Vector3(1, 0, 0); v = new Vector3(0, 1, 0); }
        }

        /// <summary>Turns the whole mesh the right way out, judged by its volume.</summary>
        public MeshData Facing()
        {
            double vol = 0;
            for (int i = 0; i < Tris.Count; i += 3) vol += Vector3.Dot(Pos[Tris[i]], Vector3.Cross(Pos[Tris[i + 1]], Pos[Tris[i + 2]]));
            // In Unity's left-handed space this cross product still points outward for clockwise triangles.
            if (vol < 0) for (int i = 0; i < Tris.Count; i += 3) { int t = Tris[i + 1]; Tris[i + 1] = Tris[i + 2]; Tris[i + 2] = t; }
            return this;
        }
    }
}
