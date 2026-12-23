using System.Collections.Generic;
using RipDive.Core;
using UnityEngine;

namespace RipDive.View
{
    /// <summary>Enemies are flat drawings that always face you. Also their ice, their warnings and their aim lines.</summary>
    public sealed class FoeView
    {
        private readonly Mesh[] _cells = new Mesh[4];
        private readonly List<GameObject> _foes = new List<GameObject>(), _shots = new List<GameObject>();
        private Mesh _shard;

        public FoeView()
        {
            for (int i = 0; i < 4; i++) { var a = new Vector2(i % 2 * 0.5f, i < 2 ? 0.5f : 0); _cells[i] = Art.Card(a + Vector2.one * 0.002f, a + Vector2.one * 0.498f); }
        }

        public void Clear()
        {
            foreach (GameObject o in _foes) Object.Destroy(o); foreach (GameObject o in _shots) Object.Destroy(o); _foes.Clear(); _shots.Clear();
        }

        public void Tick(Sim sim, Vector3 eye, Fx fx)
        {
            float t = Time.time;
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (i >= _foes.Count) _foes.Add(Art.Object(e.Kind.ToString(), null, _cells[0], Art.Flat("Art/" + PadSkin.FoeArt[(int)e.Kind], Art.Look.Cut, true, true)));
                GameObject o = _foes[i]; if (o.activeSelf == e.Gone) o.SetActive(!e.Gone); if (e.Gone) continue;
                bool angry = e.State == FoeState.Angry || e.State == FoeState.Warn || e.State == FoeState.Strike || e.State == FoeState.Hold;
                o.GetComponent<MeshFilter>().sharedMesh = _cells[e.Stun > 0 ? 2 : angry ? 1 : 0];

                Vector3 at = Art.V(e.Pos), to = at - eye; if (to.sqrMagnitude < 0.01f) to = Vector3.forward;
                float wobble = Mathf.Sin(t * (angry ? 23 : 3) + i) * (angry ? 5 : 4), size = 2.4f * e.Size, squash = 1 + Mathf.Sin(t * (angry ? 14 : 4) + i * 2) * 0.04f;
                // Being pulled apart stretches the drawing.
                float pull = 1 + e.Pull * 0.8f;
                o.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to) * Quaternion.Euler(0, 0, e.Stun > 0 ? Mathf.Sin(t * 7) * 14 : wobble));
                o.transform.localScale = new Vector3(size * pull / squash, size * squash / Mathf.Sqrt(pull), 1);

                if (e.Stun > 0) { for (int k = 0; k < 3; k++) { float w = t * 5 + k * 2.1f; fx.Sign(at + new Vector3(Mathf.Cos(w) * e.Size, e.Size * 1.1f, Mathf.Sin(w) * e.Size), 0.24f, 3, Color.white); } continue; }
                if (e.State == FoeState.Warn)
                {
                    fx.Sign(at + Vector3.up * (e.Size * 1.5f), 0.55f + 0.1f * Mathf.Sin(t * 20), 14, Color.white);
                    if (e.Kind == Foe.Buzz) fx.Line(at, at + Art.V(e.Aim) * 14f, 0.05f + 0.03f * Mathf.Sin(t * 40), new Color(1, 0.25f, 0.2f, 0.85f));
                    if (e.Kind == Foe.Stormy)
                    {
                        Vector3 floor = Art.V(e.Aim) - Vector3.up * 0.09f; float k = Mathf.Clamp01(e.T / 1.15f);
                        fx.Ring(floor, Vector3.up, 1.35f, new Color(1, 0.2f, 0.15f, 1)); fx.Ring(floor + Vector3.up * 0.01f, Vector3.up, 1.35f * (1 - k) + 0.05f, new Color(1, 0.85f, 0.2f, 1));
                        fx.Line(at, floor, 0.02f + 0.03f * k, new Color(1, 0.9f, 0.4f, 0.4f));
                    }
                }
                else if (e.Kind == Foe.Whistle && to.magnitude < 25f && Random.value < 0.2f) fx.Smoke(at + Random.insideUnitSphere * 0.6f, 1, 0.5f);
            }
            for (int i = sim.Enemies.Count; i < _foes.Count; i++) if (_foes[i].activeSelf) _foes[i].SetActive(false);

            for (int i = 0; i < sim.Shots.Count; i++)
            {
                if (i >= _shots.Count) { if (_shard == null) _shard = Art.Make(ApeModel.IceShard()); _shots.Add(Art.Object("Ice", null, _shard, Art.Flat(null, Art.Look.Solid))); }
                Shot s = sim.Shots[i]; if (!_shots[i].activeSelf) _shots[i].SetActive(true);
                Vector3 v = Art.V(s.Vel); _shots[i].transform.SetPositionAndRotation(Art.V(s.Pos), Quaternion.LookRotation(v.sqrMagnitude > 0.01f ? v : Vector3.forward) * Quaternion.Euler(0, 0, t * 720)); _shots[i].transform.localScale = Vector3.one * 1.8f;
            }
            for (int i = sim.Shots.Count; i < _shots.Count; i++) if (_shots[i].activeSelf) _shots[i].SetActive(false);
        }
    }

    /// <summary>Everything on the walls: the vote wall, modes, levels, quests, shop and settings boards.</summary>
    public sealed class PadView
    {
        private sealed class Face { public GameObject Object, Picture; public Mesh Mesh, Card; public Letters Text; public int Stamp; public Pad Pad; public bool Drawn; }

        private readonly List<Face> _faces = new List<Face>();

        public void Enter(List<Pad> pads)
        {
            foreach (Face f in _faces) { f.Text.Free(); Object.Destroy(f.Mesh); if (f.Card != null) Object.Destroy(f.Card); Object.Destroy(f.Object); }
            _faces.Clear();
            foreach (Pad p in pads)
            {
                var m = new Mesh(); GameObject o = Art.Object("Pad " + p.Id, null, m, Art.Flat(null, Art.Look.Solid));
                o.transform.SetPositionAndRotation(Art.V(p.Pos), Quaternion.Euler(0, p.Yaw + 180, 0));
                var t = new Letters(o.transform); t.Object.transform.localPosition = new Vector3(0, 0, PadFace.TextZ);
                _faces.Add(new Face { Object = o, Mesh = m, Pad = p, Text = t });
            }
        }

        public void Tick()
        {
            foreach (Face f in _faces)
            {
                int stamp = PadSkin.Stamp(f.Pad); if (!f.Drawn || stamp != f.Stamp) { f.Stamp = stamp; f.Drawn = true; Draw(f); }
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
