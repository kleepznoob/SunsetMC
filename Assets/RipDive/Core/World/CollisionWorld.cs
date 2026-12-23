using System;
using System.Collections.Generic;
using System.Numerics;

namespace RipDive.Core
{
    public struct Hit
    {
        public bool Ok;
        /// <summary>Fraction of the cast that was travelled, 0 to 1.</summary>
        public float T;
        /// <summary>Where the centre of the cast sphere stopped.</summary>
        public Vector3 Center;
        public Vector3 Normal;
        public int Shape;
        public Mat Mat;
    }

    /// <summary>
    /// Collision for one map. It is plain C#, so the same code runs on the headset, in tests, and on a
    /// server later. Not thread safe.
    /// </summary>
    public sealed class CollisionWorld
    {
        public const float Skin = 0.002f;
        private const float Cell = 4f;

        public readonly MapDef Map;
        private readonly Shape[] _shapes;
        private readonly Vector3[] _min, _max, _home;
        private readonly int[][] _grid;
        private readonly int[] _loose;
        private readonly int _nx, _ny, _nz;
        private readonly Vector3 _origin;
        private readonly int[] _stamp;
        private int _stampId;
        private readonly List<int> _found = new List<int>(64);
        private bool[] _gone = new bool[8];

        public double Time { get; private set; }

        public CollisionWorld(MapDef map)
        {
            Map = map;
            _shapes = map.Shapes.ToArray();
            int n = _shapes.Length;
            _min = new Vector3[n]; _max = new Vector3[n]; _home = new Vector3[n]; _stamp = new int[n];
            Vector3 lo = new Vector3(1e9f, 1e9f, 1e9f), hi = -lo;
            var loose = new List<int>();
            for (int i = 0; i < n; i++)
            {
                _home[i] = _shapes[i].Pos;
                Bound(i);
                if ((_shapes[i].Flags & ShapeFlags.Decor) != 0) continue;
                if (_shapes[i].Mover >= 0) { loose.Add(i); continue; }
                lo = Vector3.Min(lo, _min[i]); hi = Vector3.Max(hi, _max[i]);
            }
            if (lo.X > hi.X) { lo = Vector3.Zero; hi = Vector3.One; }
            _origin = lo;
            _nx = Math.Max(1, (int)((hi.X - lo.X) / Cell) + 1);
            _ny = Math.Max(1, (int)((hi.Y - lo.Y) / Cell) + 1);
            _nz = Math.Max(1, (int)((hi.Z - lo.Z) / Cell) + 1);
            var build = new List<int>[_nx * _ny * _nz];
            for (int i = 0; i < n; i++)
            {
                if ((_shapes[i].Flags & ShapeFlags.Decor) != 0 || _shapes[i].Mover >= 0) continue;
                Range(_min[i], _max[i], out int x0, out int y0, out int z0, out int x1, out int y1, out int z1);
                for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                {
                    int c = (x * _ny + y) * _nz + z;
                    (build[c] ??= new List<int>()).Add(i);
                }
            }
            _grid = new int[build.Length][];
            for (int i = 0; i < build.Length; i++) _grid[i] = build[i]?.ToArray();
            _loose = loose.ToArray();
            SetTime(0);
        }

        public int ShapeCount => _shapes.Length;
        public Shape ShapeAt(int i) => _shapes[i];

        /// <summary>Moves every scheduled platform to where it belongs at this time.</summary>
        public void SetTime(double t)
        {
            Time = t;
            foreach (int i in _loose)
            {
                _shapes[i].Pos = _home[i] + Map.Movers[_shapes[i].Mover].Offset(t);
                Bound(i);
            }
        }

        /// <summary>How far a shape moves between two times. Zero for anything that is not a platform.</summary>
        public Vector3 MoverDelta(int shape, double from, double to)
        {
            if (shape < 0 || shape >= _shapes.Length || _shapes[shape].Mover < 0) return Vector3.Zero;
            Mover m = Map.Movers[_shapes[shape].Mover];
            return m.Offset(to) - m.Offset(from);
        }

        /// <summary>Removes a group of shapes from the world, or puts it back.</summary>
        public void SetGone(int group, bool gone)
        {
            if (group <= 0) return;
            if (group >= _gone.Length) Array.Resize(ref _gone, Math.Max(group + 1, _gone.Length * 2));
            _gone[group] = gone;
        }

        public bool IsGone(int group) => group > 0 && group < _gone.Length && _gone[group];

        private void Bound(int i)
        {
            Vector3 e = _shapes[i].Extent();
            _min[i] = _shapes[i].Pos - e; _max[i] = _shapes[i].Pos + e;
        }

        private void Range(Vector3 lo, Vector3 hi, out int x0, out int y0, out int z0, out int x1, out int y1, out int z1)
        {
            x0 = Index(lo.X - _origin.X, _nx); x1 = Index(hi.X - _origin.X, _nx);
            y0 = Index(lo.Y - _origin.Y, _ny); y1 = Index(hi.Y - _origin.Y, _ny);
            z0 = Index(lo.Z - _origin.Z, _nz); z1 = Index(hi.Z - _origin.Z, _nz);
        }

        private static int Index(float v, int n) => M.Clamp((int)Math.Floor(M.Clamp(v / Cell, -1f, 100000f)), 0, n - 1);

        private bool Solid(int i) => !IsGone(_shapes[i].Group);

        private List<int> Gather(Vector3 lo, Vector3 hi)
        {
            _found.Clear();
            if (++_stampId == int.MaxValue) { Array.Clear(_stamp, 0, _stamp.Length); _stampId = 1; }
            Range(lo, hi, out int x0, out int y0, out int z0, out int x1, out int y1, out int z1);
            for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            for (int z = z0; z <= z1; z++)
            {
                int[] cell = _grid[(x * _ny + y) * _nz + z];
                if (cell == null) continue;
                foreach (int i in cell)
                {
                    if (_stamp[i] == _stampId) continue;
                    _stamp[i] = _stampId;
                    if (Overlap(lo, hi, _min[i], _max[i]) && Solid(i)) _found.Add(i);
                }
            }
            foreach (int i in _loose) if (Overlap(lo, hi, _min[i], _max[i]) && Solid(i)) _found.Add(i);
            return _found;
        }

        private static bool Overlap(Vector3 aLo, Vector3 aHi, Vector3 bLo, Vector3 bHi)
        {
            return aLo.X <= bHi.X && aHi.X >= bLo.X && aLo.Y <= bHi.Y && aHi.Y >= bLo.Y && aLo.Z <= bHi.Z && aHi.Z >= bLo.Z;
        }

        /// <summary>Slides a sphere from one point to another and reports the first thing it touches.</summary>
        public bool SphereCast(Vector3 from, Vector3 to, float radius, out Hit hit, bool sight = false)
        {
            hit = default; hit.T = 1f; hit.Center = to; hit.Shape = -1;
            Vector3 delta = to - from;
            float len = delta.Length();
            if (len < 1e-7f) return false;
            Vector3 dir = delta / len;
            var pad = new Vector3(radius + Skin, radius + Skin, radius + Skin);
            List<int> list = Gather(Vector3.Min(from, to) - pad, Vector3.Max(from, to) + pad);
            float best = len;
            for (int k = 0; k < list.Count; k++)
            {
                int i = list[k];
                if (sight && (_shapes[i].Flags & ShapeFlags.SeeThrough) != 0) continue;
                // Distance to a convex shape along a line is a convex function, so stepping to the
                // root of its tangent never overshoots and settles in a handful of steps.
                float t = 0;
                for (int step = 0; step < 24; step++)
                {
                    float d = _shapes[i].Distance(from + dir * t, out Vector3 n) - radius;
                    float approach = -Vector3.Dot(dir, n);
                    if (approach <= 1e-4f) break;
                    if (d <= Skin)
                    {
                        if (t < best || !hit.Ok)
                        {
                            best = t; hit.Ok = true; hit.Normal = n; hit.Shape = i; hit.Mat = _shapes[i].Mat;
                        }
                        break;
                    }
                    t += Math.Max((d - Skin * 0.5f) / approach, 1e-5f);
                    if (t >= best) break;
                }
            }
            if (!hit.Ok) return false;
            hit.T = best / len;
            hit.Center = from + dir * best;
            return true;
        }

        public bool Blocked(Vector3 a, Vector3 b) => SphereCast(a, b, 0.01f, out _, true);

        /// <summary>Distance from a point to the nearest solid surface within reach.</summary>
        public float Nearest(Vector3 p, float reach, out Hit hit)
        {
            hit = default; hit.Shape = -1;
            var r = new Vector3(reach, reach, reach);
            List<int> list = Gather(p - r, p + r);
            float best = reach;
            for (int k = 0; k < list.Count; k++)
            {
                float d = _shapes[list[k]].Distance(p, out Vector3 n);
                if (d >= best) continue;
                best = d;
                hit.Ok = true; hit.Normal = n; hit.Shape = list[k]; hit.Mat = _shapes[list[k]].Mat; hit.Center = p - n * d;
            }
            return best;
        }

        /// <summary>Pushes a sphere out of anything it is inside. Returns how far it had to go.</summary>
        public float Resolve(ref Vector3 p, float radius)
        {
            float moved = 0;
            for (int iter = 0; iter < 4; iter++)
            {
                float d = Nearest(p, radius, out Hit h);
                if (!h.Ok || d >= radius - Skin) break;
                float push = radius - d;
                p += h.Normal * push; moved += push;
            }
            return moved;
        }
    }
}
