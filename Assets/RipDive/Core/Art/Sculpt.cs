using System;
using System.Collections.Generic;
using System.Numerics;

namespace RipDive.Core
{
    /// <summary>
    /// Digital clay: add balls and tapered limbs, and it melts them together into one smooth, low-poly skin.
    /// The ape's fur is made with this.
    /// </summary>
    public sealed class Sculpt
    {
        private struct Lump { public Vector3 A, B, Squash; public float Ra, Rb; public bool Cut; }
        private readonly List<Lump> _lumps = new List<Lump>();
        private readonly float _melt;

        public Sculpt(float melt) { _melt = melt; }

        public Sculpt Ball(float x, float y, float z, float r, float sx = 1, float sy = 1, float sz = 1, bool cut = false)
        { _lumps.Add(new Lump { A = new Vector3(x, y, z), B = new Vector3(x, y, z), Ra = r, Rb = r, Squash = new Vector3(sx, sy, sz), Cut = cut }); return this; }

        public Sculpt Limb(Vector3 a, Vector3 b, float ra, float rb) { _lumps.Add(new Lump { A = a, B = b, Ra = ra, Rb = rb, Squash = Vector3.One }); return this; }

        public float At(Vector3 p)
        {
            float d = 1e3f;
            foreach (Lump l in _lumps)
            {
                float e;
                if (l.A == l.B)
                {
                    Vector3 q = (p - l.A) / l.Squash; float m = Math.Min(l.Squash.X, Math.Min(l.Squash.Y, l.Squash.Z));
                    e = (q.Length() - l.Ra) * m;
                }
                else
                {
                    Vector3 ab = l.B - l.A; float t = M.Clamp01(Vector3.Dot(p - l.A, ab) / ab.LengthSquared());
                    e = (p - l.A - ab * t).Length() - M.Lerp(l.Ra, l.Rb, t);
                }
                if (l.Cut) { d = Math.Max(d, -e); continue; }
                float h = Math.Max(_melt - Math.Abs(d - e), 0) / _melt;
                d = Math.Min(d, e) - h * h * _melt * 0.25f;
            }
            return d;
        }

        /// <summary>Skins the clay with surface nets: one vertex per crossed cell, pulled onto the surface.</summary>
        public MeshData Skin(float cell, int hex)
        {
            Vector3 lo = new Vector3(1e3f), hi = new Vector3(-1e3f);
            foreach (Lump l in _lumps)
            {
                if (l.Cut) continue;
                Vector3 r = l.Squash * Math.Max(l.Ra, l.Rb) + new Vector3(_melt * 0.3f + cell * 1.6f);
                lo = Vector3.Min(lo, Vector3.Min(l.A, l.B) - r); hi = Vector3.Max(hi, Vector3.Max(l.A, l.B) + r);
            }
            int nx = (int)((hi.X - lo.X) / cell) + 2, ny = (int)((hi.Y - lo.Y) / cell) + 2, nz = (int)((hi.Z - lo.Z) / cell) + 2;
            var f = new float[nx * ny * nz]; int I(int x, int y, int z) => x + nx * (y + ny * z);
            Vector3 G(int x, int y, int z) => lo + new Vector3(x, y, z) * cell;
            for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) f[I(x, y, z)] = At(G(x, y, z));

            var m = new MeshData(); var id = new int[f.Length]; Vector3 c = MeshData.Rgb(hex);
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
            {
                id[I(x, y, z)] = -1; Vector3 sum = Vector3.Zero; int n = 0;
                for (int e = 0; e < 12; e++)
                {
                    // The twelve edges of a cell, as a start corner and an axis.
                    int ax = e / 4, k = e % 4, a = k & 1, b = k >> 1;
                    int x0 = x + (ax == 0 ? 0 : a), y0 = y + (ax == 1 ? 0 : ax == 0 ? a : b), z0 = z + (ax == 2 ? 0 : b);
                    int x1 = x0 + (ax == 0 ? 1 : 0), y1 = y0 + (ax == 1 ? 1 : 0), z1 = z0 + (ax == 2 ? 1 : 0);
                    float p = f[I(x0, y0, z0)], q = f[I(x1, y1, z1)];
                    if (p < 0 == q < 0) continue;
                    sum += Vector3.Lerp(G(x0, y0, z0), G(x1, y1, z1), p / (p - q)); n++;
                }
                if (n == 0) continue;
                Vector3 v = sum / n;
                for (int k = 0; k < 2; k++)
                {
                    const float h = 0.004f; float d = At(v);
                    var g = new Vector3(At(v + M.Right * h) - d, At(v + M.Up * h) - d, At(v + M.Forward * h) - d) / h;
                    if (g.LengthSquared() > 0.05f) v -= g * M.Clamp(d / g.LengthSquared(), -cell * 0.5f, cell * 0.5f);
                }
                id[I(x, y, z)] = m.Vert(v, c);
            }
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
            {
                bool s = f[I(x, y, z)] < 0;
                if (s != f[I(x + 1, y, z)] < 0) Face(m, s, id[I(x, y - 1, z - 1)], id[I(x, y, z - 1)], id[I(x, y, z)], id[I(x, y - 1, z)]);
                if (s != f[I(x, y + 1, z)] < 0) Face(m, s, id[I(x - 1, y, z - 1)], id[I(x - 1, y, z)], id[I(x, y, z)], id[I(x, y, z - 1)]);
                if (s != f[I(x, y, z + 1)] < 0) Face(m, s, id[I(x - 1, y - 1, z)], id[I(x, y - 1, z)], id[I(x, y, z)], id[I(x - 1, y, z)]);
            }
            return m.Facing();
        }

        private static void Face(MeshData m, bool s, int a, int b, int c, int d) { if (s) m.Quad(a, b, c, d); else m.Quad(a, d, c, b); }
    }
}
