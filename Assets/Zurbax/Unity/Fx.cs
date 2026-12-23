using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>
    /// Every cartoon puff, star, warning ring and shadow, drawn from fx.png as three meshes: things in the air, things on
    /// the ground, and things that shine even when the lights are out. Cells: 0-1 puffs,
    /// 2 dots, 3 star, 4-5 bangs, 6 smoke, 7 bolt, 8 ring, 9 drop, 10 streak, 11 flame, 12 shadow, 13 paper, 14 !, 15 arrow.
    /// </summary>
    public sealed class Fx
    {
        private struct Bit { public Vector3 Pos, Vel; public float Size, Grow, Life, Full, Turn, Spin, Pull; public int Cell; public Color Tint; public bool Hot; }

        private const int Most = 260;
        private readonly List<Bit> _bits = new List<Bit>(Most);
        private readonly List<Vector3> _p = new List<Vector3>(); private readonly List<Vector2> _u = new List<Vector2>();
        private readonly List<Color32> _c = new List<Color32>(); private readonly List<int> _t = new List<int>();
        private readonly Mesh _mesh, _low, _bright;
        private readonly List<Vector3> _lp = new List<Vector3>(); private readonly List<Vector2> _lu = new List<Vector2>();
        private readonly List<Color32> _lc = new List<Color32>(); private readonly List<int> _lt = new List<int>();
        private readonly List<Vector3> _hp = new List<Vector3>(); private readonly List<Vector2> _hu = new List<Vector2>();
        private readonly List<Color32> _hc = new List<Color32>(); private readonly List<int> _ht = new List<int>();
        private Vector3 _eye, _right = Vector3.right, _up = Vector3.up;

        public Fx()
        {
            Material air = Art.NewFlat(Art.Picture("Art/fx"), Art.Look.Clear, true, true), ground = Art.NewFlat(Art.Picture("Art/fx"), Art.Look.Clear, true, true), bright = Art.NewFlat(Art.Picture("Art/fx"), Art.Look.Clear, true, true);
            air.renderQueue = 3100; ground.renderQueue = 2550; bright.renderQueue = 3101; bright.SetFloat("_Glow", 1);
            _low = Art.Live("Ground marks", null, out _, ground); _mesh = Art.Live("Puffs", null, out _, air); _bright = Art.Live("Sparks", null, out _, bright);
        }

        public void Clear() { _bits.Clear(); }

        /// <summary>Starts a frame. Signs, rings and shadows are asked for again every frame; puffs live on.</summary>
        public void Begin(Transform eye, float dt)
        {
            _eye = eye.position; _right = eye.right; _up = eye.up;
            _p.Clear(); _u.Clear(); _c.Clear(); _t.Clear(); _lp.Clear(); _lu.Clear(); _lc.Clear(); _lt.Clear(); _hp.Clear(); _hu.Clear(); _hc.Clear(); _ht.Clear();
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                Bit b = _bits[i]; b.Life -= dt; if (b.Life <= 0) { _bits[i] = _bits[_bits.Count - 1]; _bits.RemoveAt(_bits.Count - 1); continue; }
                b.Vel += Vector3.down * (b.Pull * dt); b.Vel *= Mathf.Exp(-1.6f * dt); b.Pos += b.Vel * dt; b.Size += b.Grow * dt; b.Turn += b.Spin * dt; _bits[i] = b;
            }
        }

        public void End()
        {
            foreach (Bit b in _bits)
            {
                float k = b.Life / b.Full; Color c = b.Tint; c.a *= Mathf.Clamp01(k * 3f);
                Facing(b.Pos, Mathf.Max(0.001f, b.Size * Mathf.Min(1, (1 - k) * 8 + 0.5f)), b.Cell, c, b.Turn, b.Hot);
            }
            Upload(_mesh, _p, _u, _c, _t); Upload(_low, _lp, _lu, _lc, _lt); Upload(_bright, _hp, _hu, _hc, _ht);
        }

        private static void Upload(Mesh m, List<Vector3> p, List<Vector2> u, List<Color32> c, List<int> t)
        {
            Bounds b = m.bounds; m.Clear(); m.SetVertices(p); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(t, 0, false); m.bounds = b;
        }

        private static void Quad(List<Vector3> p, List<Vector2> u, List<Color32> c, List<int> t, Vector3 at, Vector3 x, Vector3 y, int cell, Color tint)
        {
            int o = p.Count; float u0 = cell % 4 * 0.25f + 0.002f, v0 = 0.75f - cell / 4 * 0.25f + 0.002f, s = 0.246f; Color32 k = tint;
            p.Add(at - x - y); p.Add(at - x + y); p.Add(at + x + y); p.Add(at + x - y);
            u.Add(new Vector2(u0, v0)); u.Add(new Vector2(u0, v0 + s)); u.Add(new Vector2(u0 + s, v0 + s)); u.Add(new Vector2(u0 + s, v0));
            for (int i = 0; i < 4; i++) c.Add(k);
            t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
        }

        private void Facing(Vector3 at, float size, int cell, Color tint, float turn, bool hot)
        {
            float a = turn * Mathf.Deg2Rad, co = Mathf.Cos(a) * size * 0.5f, si = Mathf.Sin(a) * size * 0.5f;
            // Stays upright and turns to the eye, so nothing rolls when you tilt your head.
            Vector3 n = _eye - at; n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.back;
            Vector3 x = Vector3.Cross(n, Vector3.up); x = x.sqrMagnitude > 1e-3f ? x.normalized : _right; Vector3 y = Vector3.Cross(x, n);
            if (hot) Quad(_hp, _hu, _hc, _ht, at, x * co + y * si, y * co - x * si, cell, tint); else Quad(_p, _u, _c, _t, at, x * co + y * si, y * co - x * si, cell, tint);
        }

        // ---------------------------------------------------------------- things that last one frame

        public void Sign(Vector3 at, float size, int cell, Color tint, float turn = 0) => Facing(at, size, cell, tint, turn, true);

        public void Ring(Vector3 at, Vector3 normal, float radius, Color tint) => OnGround(at, normal, radius, 8, tint);
        public void Shadow(Vector3 at, Vector3 normal, float radius, float dark) => OnGround(at, normal, radius, 12, new Color(1, 1, 1, dark));

        private void OnGround(Vector3 at, Vector3 n, float r, int cell, Color tint)
        {
            Vector3 x = Vector3.Cross(n, Mathf.Abs(n.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, y = Vector3.Cross(x, n);
            Quad(_lp, _lu, _lc, _lt, at + n * 0.015f, x * r, y * r, cell, tint);
        }

        public void Line(Vector3 a, Vector3 b, float width, Color tint)
        {
            Vector3 x = (b - a) * 0.5f, mid = (a + b) * 0.5f, y = Vector3.Cross(x, _eye - mid).normalized * width;
            Quad(_hp, _hu, _hc, _ht, mid, x, y, 10, tint);
        }

        // ---------------------------------------------------------------- things that live a while

        private void Add(int cell, Vector3 at, Vector3 vel, float size, float grow, float life, Color tint, float pull = 0, float spin = 0, bool hot = false)
        {
            if (_bits.Count >= Most) _bits.RemoveAt(0);
            _bits.Add(new Bit { Cell = cell, Pos = at, Vel = vel, Size = size, Grow = grow, Life = life, Full = life, Tint = tint, Pull = pull, Spin = spin, Turn = Random.Range(-25f, 25f), Hot = hot });
        }

        private static Vector3 Any(float s) => Random.insideUnitSphere * s;

        public void Spark(Vector3 at) => Add(4, at, Any(1.5f) + Vector3.up, 0.12f, -0.2f, 0.25f, Color.white, 0, 0, true);
        /// <summary>A flake of fire that floats up and burns out.</summary>
        public void Ember(Vector3 at) => Add(11, at, Any(0.5f) + Vector3.up * Random.Range(0.8f, 1.8f), Random.Range(0.05f, 0.12f), -0.05f, Random.Range(0.5f, 1.1f), Color.white, -1.2f, Random.Range(-90f, 90f), true);
        public void Dust(Vector3 at, Vector3 n, int count, float size) { for (int i = 0; i < count; i++) Add(i % 2, at + Any(0.08f), Vector3.ProjectOnPlane(Any(2.2f), n) + n * 0.7f, size * Random.Range(0.6f, 1f), size, Random.Range(0.25f, 0.45f), Color.white); }
        public void Stars(Vector3 at, int count, float speed) { for (int i = 0; i < count; i++) Add(3, at, Any(speed) + Vector3.up * 1.5f, Random.Range(0.12f, 0.26f), -0.05f, Random.Range(0.4f, 0.8f), Color.white, 6f, Random.Range(-300f, 300f)); }
        public void Bang(Vector3 at, float size) { Add(5, at, Vector3.zero, size * 0.6f, size * 4f, 0.16f, Color.white, 0, 0, true); Add(4, at, Vector3.zero, size * 0.5f, size * 2f, 0.1f, Color.white, 0, 0, true); }
        public void Smoke(Vector3 at, int count, float size, float light = 1) { for (int i = 0; i < count; i++) Add(6, at + Any(size * 0.5f), Any(3f) + Vector3.up * 1.5f, size * Random.Range(0.4f, 0.8f), size * 0.8f, Random.Range(0.5f, 1f), new Color(light, light, light), -1.5f, Random.Range(-60f, 60f)); }
        public void Drops(Vector3 at, int count) { for (int i = 0; i < count; i++) Add(9, at + Any(0.4f), Any(3f) + Vector3.up * Random.Range(3f, 7f), Random.Range(0.12f, 0.3f), 0, Random.Range(0.5f, 0.9f), Color.white, 14f); }
        public void Goo(Vector3 at, int count) { for (int i = 0; i < count; i++) Add(9, at, Any(3f) + Vector3.up * 1.5f, Random.Range(0.1f, 0.26f), 0, Random.Range(0.35f, 0.7f), new Color(1, 0.72f, 0.82f), 8f); }
        public void Paper(Vector3 at, int count, Color c) { for (int i = 0; i < count; i++) Add(13, at, Any(4f) + Vector3.up * 3f, Random.Range(0.06f, 0.14f), 0, Random.Range(0.7f, 1.4f), Color.HSVToRGB(Random.value, 0.75f, 1f), 7f, Random.Range(-500f, 500f)); }
        public void Ripple(Vector3 at, float size, Color c) => Add(8, at, Vector3.zero, size * 0.2f, size * 3f, 0.3f, c);
    }
}
