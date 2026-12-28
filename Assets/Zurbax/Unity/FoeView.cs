using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>
    /// The enemies: flat pixel drawings that turn to face you and are drawn again a few times a second. FoeArt says where every
    /// piece of paper goes; this puts them on screen, with their warnings, sparks and embers.
    /// </summary>
    public sealed class FoeView
    {
        private readonly FoeArt _art = new FoeArt(); private readonly Mesh _ink, _fire; private readonly List<bool> _seen = new List<bool>();
        /// <summary>Holds all of them.</summary>
        public readonly GameObject Root = new GameObject("Enemies");
        /// <summary>Where the last Corrupt burns, and how brightly. The blackout needs to know.</summary>
        public Vector3 FireAt => Art.V(_art.FireAt); public float FireHeat => _art.FireHeat;

        public FoeView()
        {
            _ink = Art.Live("Paper", Root.transform, out _, Art.Flat("Art/foes", Art.Look.Cut, true, true));
            // Fire lights itself, blackout or not.
            _fire = Art.Live("Fire", Root.transform, out _, Burning); Object.DontDestroyOnLoad(Root);
        }

        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 4000);

        private static Material Burning { get { Material m = Art.NewFlat(Art.Picture("Art/foes"), Art.Look.Cut, true, true); m.SetFloat("_Glow", 1); return m; } }

        /// <summary>How far somebody else's monster sticks out above the head of the ape inside, so the name can hang over it.</summary>
        public float Taller(Ape a) => a.Far && a.Monster >= 0 ? Mathf.Clamp(_art.Top(78 + a.Id) - a.Head.Y - 0.15f, 0, 4) : 0;

        public void Clear() { _seen.Clear(); _ink.Clear(); _fire.Clear(); }

        public void Tick(Sim sim, Vector3 eye, Fx fx, float dt, bool blood)
        {
            float t = Time.time; _art.Blood = blood; _art.Begin(Art.N(eye), t, dt);
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i]; if (i >= _seen.Count) _seen.Add(false); bool was = _seen[i]; _seen[i] = e.Here; if (!e.Here) continue;
                Vector3 at = Art.V(e.Pos); if (!was) fx.Dust(at, Vector3.up, 6, 0.4f);
                _art.Draw(e, i, e.Kind == Foe.Shreddy ? FoeArt.NoFloor : sim.FloorUnder(e.Pos), e.Kind == Foe.Shreddy ? FoeArt.NoRoof : sim.RoofOver(e.Pos)); at += Vector3.up * _art.Lift(i); Around(e, at, eye - at, t, dt, fx);
            }
            for (int i = sim.Map.Spots.Count; i < sim.Blasts.Length; i++)
            {
                Blast b = sim.Blasts[i]; if (b.Gone) continue;
                Vector3 at = Art.V(b.Pos); _art.Bomb(b, i); if (Random.value < 0.5f) fx.Spark(at + Vector3.up * 0.26f); if (b.Fuse > 0 && b.Fuse < 0.9f) fx.Ring(at, (eye - at).normalized, Sim.BoomAt * (1 - b.Fuse / 0.9f), new Color(1, 0.25f, 0.15f, 1));
            }
            for (int i = 0; i < sim.Shots.Count; i++) _art.Shot(sim.Shots[i], i);
            if (Mirror.HasValue && sim.Me.Monster >= 0) _art.Self((Foe)sim.Me.Monster, Art.N(Mirror.Value + Vector3.down * 0.15f), 77, sim.FloorUnder(sim.Me.Head), sim.RoofOver(sim.Me.Head));
            if (sim.Reached > 0) Reach(Art.V(sim.Me.RightArm ? sim.Me.HandR : sim.Me.HandL), Art.V(sim.Apes[sim.Reached].Chest), t, fx);
            // Somebody else who is the monster looks the way you do in the mirror.
            foreach (Ape a in sim.Apes)
            {
                if (a.Far && a.Monster >= 0 && a.Alive && !a.Out && a.Shown && !a.Under) _art.Self((Foe)a.Monster, a.Head + M.Down * 0.15f, 78 + a.Id, sim.FloorUnder(a.Head), sim.RoofOver(a.Head));
                int held = a.Grasp >= 0 ? a.Grasp : -2 - a.HeldBy; Ape by = held > 0 ? sim.Apes[held] : null;
                if (by != null && by.Monster == (int)Foe.Corrupt && (by.Head - a.Head).Length() > 1.4f) Reach(Art.V(by.RightArm ? by.HandR : by.HandL), Art.V(a.Chest), t, fx);
            }
            // Filling a mesh forgets its box, and without one it is only drawn when you look at the middle of the map.
            Art.Fill(_ink, _art.Ink, false, false); _ink.bounds = Everywhere; Art.Fill(_fire, _art.Fire, false, false); _fire.bounds = Everywhere;
        }

        /// <summary>Where the monster you play stands behind the glass, when there is a mirror to see it in.</summary>
        public Vector3? Mirror;

        /// <summary>Corrupt's arm, a good deal longer than it should be.</summary>
        private static void Reach(Vector3 from, Vector3 to, float t, Fx fx)
        {
            Vector3 way = to - from, side = Vector3.Cross(way.normalized, Vector3.up), last = from; float len = way.magnitude; const int n = 9;
            for (int i = 1; i <= n; i++)
            {
                float f = i / (float)n, bend = Mathf.Sin(f * Mathf.PI) * Mathf.Min(0.5f, len * 0.08f); Vector3 p = from + way * f + side * (bend * Mathf.Sin(t * 9 + f * 7)) + Vector3.up * (bend * Mathf.Cos(t * 7 + f * 5));
                fx.Line(last, p, 0.17f, Color.black); fx.Line(last, p, 0.11f, Art.Rgb(Looks.MonsterColor[(int)Foe.Corrupt])); last = p;
            }
        }

        /// <summary>Stars when it is dazed, a sign and an aim line before it strikes, and what drips, burns and sparks.</summary>
        private void Around(Enemy e, Vector3 at, Vector3 to, float t, float dt, Fx fx)
        {
            if (e.Kind == Foe.Corrupt)
            {
                Vector3 side = Vector3.Cross(Vector3.up, to).normalized; float size = Wide(e);
                if (Random.value < dt * 16) fx.Ember(at + side * (Random.Range(-0.45f, 0.45f) * size) + Vector3.up * (Random.Range(0.3f, 1.1f) * size)); if (Random.value < dt * 3) fx.Smoke(at + Vector3.up * (size * 1.4f), 1, 0.4f, 0.35f);
            }
            if (e.Stun > 0) { for (int k = 0; k < 3; k++) { float w = t * 5 + k * 2.1f; fx.Sign(at + new Vector3(Mathf.Cos(w) * e.Size, e.Size * 1.5f, Mathf.Sin(w) * e.Size), 0.24f, 3, Color.white); } return; }
            if (e.Kind == Foe.Bomby && Random.value < (e.State == FoeState.Warn ? 0.9f : 0.4f)) fx.Spark(at + Vector3.up * (e.Size * 1.55f));
            Vector3 way = to.normalized;
            // Rings run from you into the magnet while it pulls.
            if (e.Kind == Foe.Magno && e.State == FoeState.Strike) for (int k = 0; k < 3; k++) { float f = 1 - (t * 1.4f + k / 3f) % 1f; Loop(fx, at + way * (0.9f + f * Mathf.Max(0, to.magnitude - 2f)), way, 0.5f + 0.5f * f, 9, 0.05f, new Color(1, 0.89f, 0.36f, 1)); }
            // How far the alarm reaches, and a second ring that closes: when it is shut, it goes off.
            if (e.Kind == Foe.Ticky && e.State == FoeState.Warn) { Vector3 low = at - Vector3.up * 1.35f; Loop(fx, low, Vector3.up, Sim.AlarmReach, 22, 0.09f, new Color(1, 0.25f, 0.15f, 1)); Loop(fx, low, Vector3.up, Sim.AlarmReach * Mathf.Clamp01(1 - e.T / Sim.AlarmTime), 16, 0.07f, new Color(1, 0.9f, 0.4f, 1)); }
            if (e.Kind == Foe.Lootie && e.State == FoeState.Angry && Random.value < dt * 14) fx.Stars(at, 1, 1.5f);
            if (e.State == FoeState.Warn && e.Kind != Foe.Lootie && (e.Kind != Foe.Shreddy || e.Shots > 1))
            {
                fx.Sign(at + Vector3.up * (e.Size * (e.Kind == Foe.Bomby ? 2.6f : e.Kind == Foe.Corrupt ? 3.1f : 1.7f)), 0.55f + 0.1f * Mathf.Sin(t * 20), 14, Color.white); bool rolls = e.Kind == Foe.Bomby && e.Trick == Sim.Rolls;
                if (e.Kind == Foe.Cubey) for (int k = -1; k <= 1; k++) fx.Line(at, Art.V(Sim.CubeAt(e, k) + e.Aim * 9f) + Vector3.Cross(Vector3.up, Art.V(e.Aim)).normalized * (Sim.CubeGap * k), 0.04f + 0.02f * Mathf.Sin(t * 40), new Color(1, 0.25f, 0.2f, 0.85f));
                if (e.Kind == Foe.Disc || e.Kind == Foe.Corrupt || e.Kind == Foe.Shreddy || rolls) fx.Line(at, at + Art.V(e.Aim) * (rolls ? 9f : 14f), 0.05f + 0.03f * Mathf.Sin(t * 40), new Color(1, 0.25f, 0.2f, 0.85f));
                if (e.Kind == Foe.Bomby && e.Trick == Sim.Drops) fx.Ring(at, to.normalized, 2.8f * Mathf.Clamp01(e.T / 1.05f), new Color(1, 0.25f, 0.15f, 1));
            }
            // The floor shakes where the worm is about to come out.
            if (e.Kind == Foe.Shreddy && e.Trick == 0 && e.State == FoeState.Warn) { Vector3 hole = Art.V(e.Spot) + Vector3.up * 4.15f; fx.Ring(hole, Vector3.up, 1.5f + 0.15f * Mathf.Sin(t * 30), new Color(1, 0.25f, 0.15f, 1)); if (Random.value < 0.35f) fx.Dust(hole + Random.insideUnitSphere * 0.7f, Vector3.up, 1, 0.45f); }
            if (e.Late && to.magnitude < 25f && Random.value < 0.2f) fx.Smoke(at + Random.insideUnitSphere * 0.6f, 1, 0.5f, 0.35f);
        }

        /// <summary>A circle out of straight strokes, as thick when it is big as when it is small.</summary>
        private static void Loop(Fx fx, Vector3 at, Vector3 normal, float r, int n, float width, Color c)
        {
            Vector3 x = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up).normalized * r, y = Vector3.Cross(normal, x), last = at + x;
            for (int i = 1; i <= n; i++) { float a = i * 2 * Mathf.PI / n; Vector3 p = at + x * Mathf.Cos(a) + y * Mathf.Sin(a); fx.Line(last, p, width, c); last = p; }
        }

        private static float Wide(Enemy e) => 1.4f * e.Size / 0.6f;
    }

    /// <summary>Everything on the walls: the vote wall, modes, levels, quests, shop and settings boards.</summary>
    public sealed class PadView
    {
        private sealed class Face { public GameObject Object, Picture; public Mesh Mesh, Card; public Letters Text; public int Stamp; public Pad Pad; public bool Drawn; public System.Numerics.Vector3 At; public float Yaw = float.NaN; }

        private readonly List<Face> _faces = new List<Face>();
        private List<Pad> _pads;

        public void Enter(List<Pad> pads)
        {
            foreach (Face f in _faces) { f.Text.Free(); Object.Destroy(f.Mesh); if (f.Card != null) Object.Destroy(f.Card); Object.Destroy(f.Object); }
            _faces.Clear(); _pads = pads;
        }

        private void Add(Pad p)
        {
            var m = new Mesh(); GameObject o = Art.Object("Pad " + p.Id, null, m, Art.Flat(null, Art.Look.Solid));
            var t = new Letters(o.transform); t.Object.transform.localPosition = new Vector3(0, 0, PadFace.TextZ);
            _faces.Add(new Face { Object = o, Mesh = m, Pad = p, Text = t });
        }

        public void Tick()
        {
            // The owner menu is only made once somebody opens it.
            while (_faces.Count < _pads.Count) Add(_pads[_faces.Count]);
            foreach (Face f in _faces)
            {
                Pad p = f.Pad; if (f.Object.activeSelf == p.Hidden) f.Object.SetActive(!p.Hidden);
                if (p.Hidden) continue;
                if (f.At != p.Pos || f.Yaw != p.Yaw) { f.At = p.Pos; f.Yaw = p.Yaw; f.Object.transform.SetPositionAndRotation(Art.V(p.Pos), Quaternion.LookRotation(-Art.V(p.Normal), Art.V(p.Up))); }
                int stamp = PadSkin.Stamp(p); if (!f.Drawn || stamp != f.Stamp) { f.Stamp = stamp; f.Drawn = true; Draw(f); }
                // A pressed board dips into the wall and springs back.
                float pop = f.Pad.Flash > 0 ? 1 - 0.06f * Mathf.Sin(Mathf.Clamp01(f.Pad.Flash) * Mathf.PI) : 1;
                f.Object.transform.localScale = new Vector3(pop, pop, 1);
            }
        }

        private static void Draw(Face f)
        {
            PadFace d = PadSkin.Draw(f.Pad); Art.Fill(f.Mesh, d.Mesh);
            f.Text.Lines.Clear(); f.Text.Lines.AddRange(d.Texts); f.Text.Write();
            bool has = Art.Picture(d.Image) != null;
            if (!has) { if (f.Picture != null) f.Picture.SetActive(false); return; }
            if (f.Card != null) Object.Destroy(f.Card);
            f.Card = Art.Card(new Vector2(d.UvMin.X, d.UvMin.Y), new Vector2(d.UvMax.X, d.UvMax.Y), d.ImageLight);
            Material m = Art.Flat(d.Image, d.Image.Contains("Posters") ? Art.Look.Solid : Art.Look.Clear);
            if (f.Picture == null) f.Picture = Art.Object("Picture", f.Object.transform, f.Card, m);
            f.Picture.SetActive(true); f.Picture.GetComponent<MeshFilter>().sharedMesh = f.Card; f.Picture.GetComponent<MeshRenderer>().sharedMaterial = m;
            f.Picture.transform.localPosition = new Vector3(d.ImageAt.X, d.ImageAt.Y, PadFace.ImageZ); f.Picture.transform.localScale = new Vector3(d.ImageSize.X, d.ImageSize.Y, 1);
        }
    }
}
