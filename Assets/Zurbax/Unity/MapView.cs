using System.Collections.Generic;
using System.Threading.Tasks;
using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>The room or stage: blocks, sky, water, fog and everything lying around in it.</summary>
    public sealed class MapView
    {
        private struct Piece { public GameObject Object; public int Group, Mover; }
        private struct Thing { public GameObject Object; public int Spot; public SpotKind Kind; public Vector3 At; public float Size; }

        private static readonly Dictionary<string, List<MapPiece>> Built = new Dictionary<string, List<MapPiece>>();
        private static readonly Dictionary<string, Task<List<MapPiece>>> Coming = new Dictionary<string, Task<List<MapPiece>>>();
        private readonly Dictionary<string, List<Mesh>> _meshes = new Dictionary<string, List<Mesh>>();
        private readonly Dictionary<SpotKind, Mesh> _things = new Dictionary<SpotKind, Mesh>();
        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly List<Thing> _spots = new List<Thing>();
        private readonly List<GameObject> _bombs = new List<GameObject>();
        /// <summary>For every machine a red, a yellow and a green lamp, and the bar that fills up.</summary>
        private readonly List<GameObject[]> _machines = new List<GameObject[]>();
        private readonly Mesh[] _lamps = new Mesh[4];
        private readonly GameObject _sky, _water;
        private Transform _root;
        private Sim _sim;

        /// <summary>Works an arena out the moment somebody wants to be the monster.</summary>
        public static void Prepare(int stage)
        {
            string id = Themes.All[stage].Id, name = Arenas.NameOf(id); if (!Built.ContainsKey(name) && !Coming.ContainsKey(name)) Coming[name] = Task.Run(() => MapMesher.Build(Arenas.Build(id)));
        }

        /// <summary>Works the three stages out on other threads while the player is still in the lobby.</summary>
        public static void Prepare()
        {
            foreach (Theme t in Themes.All) { string id = t.Id; Coming[t.Name] = Task.Run(() => MapMesher.Build(Stages.Build(id))); }
        }

        public MapView()
        {
            _sky = Art.Object("Sky", null, Art.Dome(150f)); _sky.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            Mesh sheet = Art.Card(new Vector2(-40, -40), new Vector2(40, 40));
            _water = Art.Object("Water", null, sheet); _water.transform.localScale = new Vector3(800, 800, 1); _water.transform.rotation = Quaternion.Euler(90, 0, 0);
            _things[SpotKind.Scrap] = Art.Make(ApeModel.ScrapNut()); _things[SpotKind.ScrapBag] = Art.Make(ApeModel.ScrapBag()); _things[SpotKind.Bomb] = Art.Make(ApeModel.Bomb()); _things[SpotKind.Skull] = Art.Make(ApeModel.Skull());
            _things[SpotKind.BoostRing] = Art.Make(ApeModel.Ring(0x3FA9F5)); _things[SpotKind.Thorn] = Art.Make(ApeModel.ThornFlower());
            for (int i = 0; i < 4; i++) { var d = MeshData.Block(new System.Numerics.Vector3(0, 0.5f, 0), System.Numerics.Vector3.One, new[] { 0xFF3B30, 0xFFC21A, 0x4CE05A, 0x4CE05A }[i]); _lamps[i] = Art.Make(d); }
        }

        public void Enter(Sim sim)
        {
            _sim = sim; MapDef map = sim.Map; Theme th = map.Theme;
            if (_root != null) Object.Destroy(_root.gameObject);
            _root = new GameObject("Map").transform; _pieces.Clear(); _spots.Clear(); _bombs.Clear();

            string look = th.Id;
            Material blocks = Art.Flat("Art/atlas_" + look, Art.Look.Solid);
            List<MapPiece> pieces = Pieces(map); List<Mesh> meshes = Meshes(map.Name, pieces);
            for (int i = 0; i < pieces.Count; i++) _pieces.Add(new Piece { Object = Art.Object("Piece " + i, _root, meshes[i], blocks), Group = pieces[i].Group, Mover = pieces[i].Mover });

            Material sky = Art.Flat("Art/sky_" + th.Sky, Art.Look.Solid, false, true); sky.SetFloat("_Behind", 1); sky.SetFloat("_ZWrite", 0); sky.renderQueue = 2490;
            Art.Dress(_sky.GetComponent<MeshRenderer>(), sky);
            _water.SetActive(map.HasWater);
            if (map.HasWater) { Material w = Art.Flat("Art/water_" + th.Sky, Art.Look.Solid); w.SetVector("_Scroll", new Vector4(0.03f, 0.02f, 0, 0)); Art.Dress(_water.GetComponent<MeshRenderer>(), w); }

            float start = th.FogStart, end = th.FogEnd; if (sim.Mods.Fog) { start = 4f; end = 26f; }
            Color fog = Art.Rgb(th.Fog).linear;
            Shader.SetGlobalVector("_RipFogColor", new Vector4(fog.r, fog.g, fog.b, 1));
            Shader.SetGlobalVector("_RipFogRange", new Vector4(start, 1f / Mathf.Max(1, end - start), 0, 0));

            Material plain = Art.Flat(null, Art.Look.Solid);
            for (int i = 0; i < map.Spots.Count; i++)
            {
                Spot s = map.Spots[i]; if (s.Kind == SpotKind.Bomb || !_things.TryGetValue(s.Kind, out Mesh m) || s.Kind == SpotKind.Thorn && s.Variant != 0) continue;
                GameObject o = Art.Object(s.Kind.ToString(), _root, m, plain); Vector3 at = Art.V(s.Pos); o.transform.localPosition = at;
                float size = s.Kind == SpotKind.BoostRing ? s.Size : s.Kind == SpotKind.Scrap ? 1.6f : s.Kind == SpotKind.Skull ? 1.5f : 1f; o.transform.localScale = Vector3.one * size;
                if (s.Kind == SpotKind.BoostRing) o.transform.localRotation = Quaternion.LookRotation(Art.V(s.Dir)); else o.transform.localRotation = Quaternion.Euler(0, i * 57, 0);
                _spots.Add(new Thing { Object = o, Spot = i, Kind = s.Kind, At = at, Size = size });
            }
            _machines.Clear();
            foreach (Machine m in sim.Machines)
            {
                var set = new GameObject[4]; Quaternion q = Quaternion.LookRotation(Art.V(m.Front - m.Pos)); Vector3 at = Art.V(m.Pos);
                for (int i = 0; i < 4; i++) { set[i] = Art.Object(i < 3 ? "Lamp" : "Bar", _root, _lamps[i], plain); set[i].transform.localPosition = at + q * (i < 3 ? new Vector3(0.4f, 1.85f, -0.1f) : new Vector3(-0.28f, 0.5f, 0.41f)); set[i].transform.localRotation = q; set[i].transform.localScale = new Vector3(0.3f, 0.26f, 0.3f); }
                _machines.Add(set);
            }
            for (int i = 0; i < sim.Blasts.Length; i++) _bombs.Add(sim.Blasts[i].Gone ? null : Art.Object("Bomb", _root, _things[SpotKind.Bomb], plain));
        }

        private static List<MapPiece> Pieces(MapDef map)
        {
            if (Built.TryGetValue(map.Name, out List<MapPiece> p)) return p;
            if (Coming.TryGetValue(map.Name, out Task<List<MapPiece>> t))
            {
                try { p = t.Result; } catch (System.Exception e) { Debug.LogException(e); }
            }
            return Built[map.Name] = p ?? MapMesher.Build(map);
        }

        private List<Mesh> Meshes(string name, List<MapPiece> pieces)
        {
            if (_meshes.TryGetValue(name, out List<Mesh> l)) return l;
            _meshes[name] = l = new List<Mesh>();
            foreach (MapPiece p in pieces) { Mesh m = Art.Make(p.Mesh, false, name); m.UploadMeshData(true); l.Add(m); }
            return l;
        }

        public void Tick(Vector3 eye, Fx fx)
        {
            float t = Time.time;
            _sky.transform.position = eye;
            if (_water.activeSelf) _water.transform.position = new Vector3(Mathf.Round(eye.x / 10f) * 10f, _sim.Map.WaterY, Mathf.Round(eye.z / 10f) * 10f);

            foreach (Piece p in _pieces)
            {
                bool gone = _sim.World.IsGone(p.Group);
                if (p.Object.activeSelf == gone) p.Object.SetActive(!gone);
                if (gone) continue;
                Vector3 at = p.Mover >= 0 ? Art.V(_sim.Map.Movers[p.Mover].Offset(_sim.Time)) : Vector3.zero;
                if (_sim.CrumbleOf(p.Group) > 0) at += new Vector3(Mathf.Sin(t * 71), Mathf.Sin(t * 83) * 0.4f, Mathf.Sin(t * 97)) * 0.02f;
                if (p.Mover >= 0 || p.Group > 0) p.Object.transform.localPosition = at;
            }

            foreach (Thing s in _spots)
            {
                float d = (s.At - eye).sqrMagnitude; bool show = d < 65f * 65f && !(_sim.Taken[s.Spot] && (s.Kind == SpotKind.Scrap || s.Kind == SpotKind.ScrapBag || s.Kind == SpotKind.Skull));
                if (s.Object.activeSelf != show) s.Object.SetActive(show);
                if (!show || d > 30f * 30f) continue;
                if (s.Kind == SpotKind.Scrap || s.Kind == SpotKind.ScrapBag) s.Object.transform.SetPositionAndRotation(s.At + Vector3.up * Mathf.Sin(t * 2.4f + s.Spot) * 0.05f, Quaternion.Euler(0, t * 110 + s.Spot * 40, 0));
                else if (s.Kind == SpotKind.Skull) { s.Object.transform.SetPositionAndRotation(s.At + Vector3.up * Mathf.Sin(t * 1.8f + s.Spot) * 0.06f, Quaternion.Euler(0, t * 60, 0)); if (Random.value < 0.06f) fx.Stars(s.At, 1, 0.6f); }
                else if (s.Kind == SpotKind.BoostRing) s.Object.transform.localScale = Vector3.one * (s.Size * (1 + 0.04f * Mathf.Sin(t * 5 + s.Spot)));
                else if (s.Kind == SpotKind.Thorn) s.Object.transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + s.Spot) * 7, s.Spot * 57, Mathf.Cos(t * 1.3f + s.Spot) * 7);
            }

            for (int i = 0; i < _bombs.Count; i++)
            {
                GameObject o = _bombs[i]; if (o == null) continue;
                Blast b = _sim.Blasts[i]; if (o.activeSelf == b.Gone) o.SetActive(!b.Gone);
                if (b.Gone) continue;
                // A lit bomb swells faster and faster.
                float beat = b.Lit ? 0.12f * Mathf.Abs(Mathf.Sin(t * (10 + 14 * Mathf.Clamp01(1.4f - b.Fuse)))) : 0;
                o.transform.localPosition = Art.V(b.Pos); o.transform.localScale = Vector3.one * (1 + beat);
                if (b.Lit && Random.value < 0.4f) fx.Spark(Art.V(b.Pos) + Vector3.up * 0.32f);
            }

            for (int i = 0; i < _machines.Count; i++)
            {
                Machine m = _sim.Machines[i]; bool busy = m.Crew > 0; int lit = m.Fixed ? 2 : m.Done > 0 && (!busy || t * 4 % 1 < 0.5f) ? 1 : m.Done > 0 ? -1 : 0; Vector3 at = Art.V(m.Pos), front = Art.V(m.Front);
                for (int k = 0; k < 3; k++) if (_machines[i][k].activeSelf != (k == lit)) _machines[i][k].SetActive(k == lit);
                _machines[i][3].transform.localScale = new Vector3(0.6f, Mathf.Max(0.001f, 0.52f * m.Done), 0.03f);
                if ((at - eye).sqrMagnitude > 45f * 45f) continue;
                if (busy && Random.value < 0.3f) fx.Spark(Vector3.Lerp(at, front, 0.45f) + Vector3.up * 0.9f); if (Random.value < (m.Fixed ? 0.05f : 0.015f)) fx.Smoke(at + Vector3.up * 2.2f, 1, 0.22f, m.Fixed ? 1 : 0.3f);
            }

            for (int i = 0; i < _sim.Map.Spots.Count; i++)
            {
                Spot s = _sim.Map.Spots[i];
                if (s.Kind == SpotKind.Beacon) { Vector3 at = Art.V(s.Pos); if ((at - eye).sqrMagnitude < 50 * 50) { fx.Sign(at + Vector3.up * (1.9f + 0.12f * Mathf.Sin(t * 2)), 0.7f, 3, _sim.Taken[i] ? new Color(1, 1, 1, 0.45f) : Color.white); fx.Ring(at + Vector3.up * 0.03f, Vector3.up, 0.6f + Mathf.Repeat(t * 0.7f, 1f) * 0.9f, new Color(0.6f, 1, 0.75f, 1 - Mathf.Repeat(t * 0.7f, 1f))); } }
                else if (s.Kind == SpotKind.Exit && !_sim.Safe) { Vector3 at = Art.V(s.Pos); if ((at - eye).sqrMagnitude < 60 * 60) fx.Sign(at + Vector3.up * (0.9f + 0.2f * Mathf.Sin(t * 4)), 1.1f, 15, Color.white, 180); }
            }
        }
    }
}
