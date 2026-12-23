using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;

namespace Zurbax.View
{
    /// <summary>The enemies: solid, inked like the ape, with eyes that follow you. Also their goo, warnings and aim lines.</summary>
    public sealed class FoeView
    {
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() => Meshes.Clear();
        private static Mesh Get(string name, System.Func<MeshData> make) { if (!Meshes.TryGetValue(name, out Mesh m)) Meshes[name] = m = Art.Make(make(), false, name); return m; }

        private sealed class Body
        {
            public Foe Kind; public GameObject Root; public Transform Turn; public Transform[] Eyes = new Transform[0], Rings = new Transform[0]; public Vector3[] Sizes = new Vector3[0];
            public Transform Head, Trunk, ArmL, ArmR, Loose, FireA, FireB; public MeshFilter Mouth; public GameObject[] Wet = new GameObject[0]; public Material Own;
            public Mesh Worm; public MeshData Skin; public N3[] Spine; public float[] Fat; public Vector3 Tail; public bool Seen; public Quaternion Roll = Quaternion.identity;
        }

        private readonly List<Body> _foes = new List<Body>(); private readonly List<GameObject> _shots = new List<GameObject>();

        public void Clear()
        {
            foreach (Body b in _foes) Free(b); foreach (GameObject o in _shots) Object.Destroy(o); _foes.Clear(); _shots.Clear();
        }

        public GameObject RootOf(int i) => _foes[i].Root;

        private static void Free(Body b) { if (b.Worm != null) Object.Destroy(b.Worm); if (b.Own != null) Object.Destroy(b.Own); Object.Destroy(b.Root); }

        private static Transform Piece(string name, Transform parent, Mesh m, Material mat) => Art.Object(name, parent, m, mat).transform;

        private static Mesh Furry(string name, System.Func<PartMesh> make) => Get(name, () => { PartMesh p = make(); var d = new MeshData(); Art.AddTinted(d, p.Fur, MeshData.Rgb(ApeModel.CorruptFur), N3.Zero, System.Numerics.Quaternion.Identity, N3.One); d.Add(p.Rest, N3.Zero, System.Numerics.Quaternion.Identity, N3.One); return d; });

        private static Body Build(Foe kind)
        {
            var b = new Body { Kind = kind, Root = new GameObject(Sim.FoeNames[(int)kind]) }; b.Turn = new GameObject("Turn").transform; b.Turn.SetParent(b.Root.transform, false); Material flat = Art.Flat(null, Art.Look.Solid);
            void Eyes(EyeSpot[] at, bool square)
            {
                b.Eyes = new Transform[at.Length]; b.Rings = new Transform[at.Length]; b.Sizes = new Vector3[at.Length];
                for (int i = 0; i < at.Length; i++)
                {
                    b.Eyes[i] = Piece("Eye", b.Turn, square ? Get("sqwhite", ApeModel.SquareWhite) : Get("eyewhite", ApeModel.EyeWhite), flat); b.Rings[i] = Piece("Ring", b.Eyes[i], square ? Get("sqdark", ApeModel.SquareDark) : Get("eyering", ApeModel.EyeRing), flat);
                    b.Eyes[i].localPosition = Art.V(at[i].At); b.Eyes[i].localRotation = Quaternion.LookRotation(Art.V(at[i].Way)); b.Sizes[i] = Vector3.one * at[i].R; b.Eyes[i].localScale = b.Sizes[i];
                }
            }
            switch (kind)
            {
                case Foe.Cubey: Piece("Cube", b.Turn, Get("cubey", ApeModel.Cubey), flat); Eyes(ApeModel.CubeyEyes, false); break;
                case Foe.Disc: Piece("Disc", b.Turn, Get("disc", ApeModel.Disc), flat); Eyes(ApeModel.DiscEyes, false); break;
                case Foe.Marsh: Piece("Marsh", b.Turn, Get("marsh", ApeModel.Marsh), flat); Eyes(ApeModel.MarshEyes, true); break;
                case Foe.Bomby: b.Own = Art.NewFlat(null, Art.Look.Solid); Piece("Bomb", b.Turn, Get("bomby", ApeModel.Bomby), b.Own); Eyes(ApeModel.BombyEyes, false); break;
                case Foe.Shreddy:
                    Piece("Head", b.Turn, Get("shreddy", ApeModel.ShreddyHead), flat); Eyes(ApeModel.ShreddyEyes, false);
                    b.Worm = Art.Live("Worm", b.Root.transform, out _, flat); b.Skin = new MeshData(); b.Spine = new N3[15]; b.Fat = new float[15]; break;
                default:
                    Material coat = ApeParts.Coat; Transform T(string n) { Transform x = new GameObject(n).transform; x.SetParent(b.Turn, false); return x; }
                    b.Head = T("Head"); b.Trunk = T("Trunk"); b.ArmL = T("Arm"); b.ArmR = T("Arm"); b.Loose = T("Loose arm");
                    Piece("Skin", b.Head, Furry("corrupt head", () => ApeParts.Head), coat); b.Mouth = Piece("Grin", b.Head, Get("grin0", () => ApeModel.Grin(0)), flat).GetComponent<MeshFilter>();
                    PartMesh trunk = Limb("body", ApeModel.CorruptBody), whole = Limb("whole", () => ApeModel.CorruptLimb(false, true)), stub = Limb("stub", () => ApeModel.CorruptLimb(false, false)), loose = Limb("loose", () => ApeModel.CorruptLimb(true, true));
                    Piece("Skin", b.Trunk, Furry("corrupt body", () => trunk), coat); Piece("Skin", b.ArmL, Furry("corrupt whole", () => whole), coat); Piece("Skin", b.ArmR, Furry("corrupt stub", () => stub), coat); Piece("Skin", b.Loose, Furry("corrupt loose", () => loose), coat);
                    b.Wet = new[] { Piece("Torn", b.Trunk, ApeParts.Inside("corrupt body wet", () => trunk.Stump), ApeParts.Flesh).gameObject, Piece("Torn", b.ArmR, ApeParts.Inside("corrupt stub wet", () => stub.Stump), ApeParts.Flesh).gameObject, Piece("Torn", b.Loose, ApeParts.Inside("corrupt loose wet", () => loose.Stump), ApeParts.Flesh).gameObject };
                    b.FireA = Piece("Fire", b.Head, Get("fire a", () => ApeModel.Fire(0.37f, 0.66f, 12, 0x5A1BB8, 0x8A35F0, 3)), flat); b.FireB = Piece("Fire", b.Head, Get("fire b", () => ApeModel.Fire(0.265f, 0.42f, 9, 0xE0329B, 0xFFB03A, 8)), flat);
                    b.FireA.localPosition = new Vector3(0, 0, -0.17f); b.FireB.localPosition = new Vector3(0, 0.01f, -0.12f);
                    break;
            }
            return b;
        }

        private static readonly Dictionary<string, PartMesh> Limbs = new Dictionary<string, PartMesh>();
        private static PartMesh Limb(string name, System.Func<PartMesh> make) { if (!Limbs.TryGetValue(name, out PartMesh p)) Limbs[name] = p = make(); return p; }

        public void Tick(Sim sim, Vector3 eye, Fx fx, float dt, bool blood)
        {
            float t = Time.time;
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (i >= _foes.Count) _foes.Add(Build(e.Kind)); else if (_foes[i].Kind != e.Kind) { Free(_foes[i]); _foes[i] = Build(e.Kind); }
                Body b = _foes[i]; if (b.Root.activeSelf != e.Here) b.Root.SetActive(e.Here); if (!e.Here) { b.Seen = false; continue; }
                Vector3 at = Art.V(e.Pos), to = eye - at; if (to.sqrMagnitude < 0.01f) to = Vector3.back;
                if (!b.Seen) { b.Seen = true; b.Tail = at - Vector3.up * 2.4f; b.Turn.rotation = Quaternion.LookRotation(to); fx.Dust(at, Vector3.up, 6, 0.4f); }
                bool dazed = e.Stun > 0, angry = !dazed && (e.Late || e.State == FoeState.Angry || e.State == FoeState.Warn || e.State == FoeState.Strike || e.State == FoeState.Hold);

                Quaternion face = Quaternion.LookRotation(to); float size = e.Size * 1.12f, squash = 1 + Mathf.Sin(t * (angry ? 14 : 4) + i * 2) * 0.03f, easy = Mathf.Clamp01(dt * 10);
                if (dazed) face *= Quaternion.Euler(0, 0, Mathf.Sin(t * 7) * 16); else if (e.Kind != Foe.Cubey && e.Kind != Foe.Corrupt) face *= Quaternion.Euler(0, 0, Mathf.Sin(t * (angry ? 21 : 2.6f) + i) * 4);
                Vector3 aim = Art.V(e.Aim); bool flying = !dazed && (e.State == FoeState.Strike || e.State == FoeState.Angry);
                switch (e.Kind)
                {
                    case Foe.Cubey:
                        // A corner first. When it comes at you it rolls.
                        face *= Quaternion.Euler(dazed ? 12 : 24, 0, dazed ? 0 : -9) * Quaternion.Euler(0, -45, 0);
                        if (flying) { b.Roll = Quaternion.AngleAxis(720 * dt, Vector3.Cross(Vector3.up, aim).normalized) * b.Turn.rotation; b.Turn.rotation = b.Roll; } else b.Turn.rotation = Quaternion.Slerp(b.Turn.rotation, face, easy);
                        break;
                    case Foe.Disc: b.Turn.rotation = flying ? b.Turn.rotation * Quaternion.Euler(0, 0, 1100 * dt) : Quaternion.Slerp(b.Turn.rotation, face, easy); break;
                    case Foe.Marsh: b.Turn.rotation = Quaternion.Slerp(b.Turn.rotation, face * Quaternion.Euler(0, 0, 12), easy); if (e.State == FoeState.Warn) squash *= 1 - 0.16f * Mathf.Sin(Mathf.Clamp01(e.T / 0.75f) * Mathf.PI); break;
                    case Foe.Bomby:
                        b.Turn.rotation = Quaternion.Slerp(b.Turn.rotation, face, easy); float hot = e.State == FoeState.Warn && !dazed ? 0.5f + 0.5f * Mathf.Sin(e.T * e.T * 60) : 0; b.Own.color = Color.Lerp(Color.white, new Color(2.4f, 0.7f, 0.6f), hot); size *= 1 + hot * 0.12f;
                        if (!dazed && Random.value < (hot > 0 ? 0.9f : 0.4f)) fx.Spark(at + b.Turn.rotation * (Art.V(ApeModel.BombyTip) * size)); break;
                    case Foe.Shreddy: Worm(b, e, at, to, t, dt, size, dazed); break;
                    default: Corrupt(b, e, at, to, t, dt, dazed, angry, blood); break;
                }
                // Being pulled apart stretches it.
                float pull = 1 + e.Pull * 0.8f; b.Root.transform.position = e.Kind == Foe.Shreddy ? Vector3.zero : at; if (e.Kind == Foe.Shreddy) b.Turn.position = at;
                if (e.Kind != Foe.Corrupt) b.Turn.localScale = new Vector3(size * pull / squash, size * squash / Mathf.Sqrt(pull), size);
                Watch(b, eye, t, i, dazed, angry);

                if (dazed) { for (int k = 0; k < 3; k++) { float w = t * 5 + k * 2.1f; fx.Sign(at + new Vector3(Mathf.Cos(w) * e.Size, e.Size * 1.5f, Mathf.Sin(w) * e.Size), 0.24f, 3, Color.white); } continue; }
                if (e.State == FoeState.Warn && e.Kind != Foe.Shreddy)
                {
                    fx.Sign(at + Vector3.up * (e.Size * (e.Kind == Foe.Bomby ? 2.6f : e.Kind == Foe.Corrupt ? 2f : 1.7f)), 0.55f + 0.1f * Mathf.Sin(t * 20), 14, Color.white);
                    if (e.Kind == Foe.Disc || e.Kind == Foe.Cubey || e.Kind == Foe.Corrupt) fx.Line(at, at + aim * (e.Kind == Foe.Cubey ? 9f : 14f), 0.05f + 0.03f * Mathf.Sin(t * 40), new Color(1, 0.25f, 0.2f, 0.85f));
                    if (e.Kind == Foe.Bomby) fx.Ring(at, to.normalized, 2.8f * Mathf.Clamp01(e.T / 1.05f), new Color(1, 0.25f, 0.15f, 1));
                }
                if (e.Late && to.magnitude < 25f && Random.value < 0.2f) fx.Smoke(at + Random.insideUnitSphere * 0.6f, 1, 0.5f);
            }
            for (int i = sim.Enemies.Count; i < _foes.Count; i++) if (_foes[i].Root.activeSelf) _foes[i].Root.SetActive(false);

            for (int i = 0; i < sim.Shots.Count; i++)
            {
                if (i >= _shots.Count) _shots.Add(Art.Object("Goo", null, Get("goo", ApeModel.Goo), Art.Flat(null, Art.Look.Solid)));
                Shot s = sim.Shots[i]; if (!_shots[i].activeSelf) _shots[i].SetActive(true);
                Vector3 v = Art.V(s.Vel); float w = 1 + 0.2f * Mathf.Sin(t * 30 + i); _shots[i].transform.SetPositionAndRotation(Art.V(s.Pos), Quaternion.LookRotation(v.sqrMagnitude > 0.01f ? v : Vector3.forward)); _shots[i].transform.localScale = new Vector3(1.5f / w, 1.5f / w, 1.6f * w);
            }
            for (int i = sim.Shots.Count; i < _shots.Count; i++) if (_shots[i].activeSelf) _shots[i].SetActive(false);
        }

        /// <summary>Eyes on you. They go wide when it is about to do something, and roll about when it is dazed.</summary>
        private static void Watch(Body b, Vector3 eye, float t, int seed, bool dazed, bool angry)
        {
            bool blink = !angry && !dazed && Mathf.Repeat(t + seed * 1.3f, 3.7f) < 0.12f, square = b.Kind == Foe.Marsh;
            for (int k = 0; k < b.Eyes.Length; k++)
            {
                Vector3 s = b.Sizes[k] * (angry ? 1.12f : 1); s.y *= blink ? 0.1f : dazed ? 0.8f : 1; b.Eyes[k].localScale = s;
                Vector3 d = Quaternion.Inverse(b.Eyes[k].rotation) * (eye - b.Eyes[k].position).normalized; float w = t * 9 + k * 2.4f;
                Vector3 look = dazed ? new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0) * 0.26f : new Vector3(Mathf.Clamp(d.x, -1, 1), Mathf.Clamp(d.y, -1, 1), 0) * 0.32f;
                // Marsh looks out of the corner of its eye, always.
                b.Rings[k].localPosition = square ? new Vector3(-0.42f + look.x * 0.12f, 0, 0) : look; b.Rings[k].localScale = square ? Vector3.one : new Vector3(angry ? 0.72f : 1, angry ? 0.72f : 1, 1.15f);
            }
        }

        private static void Worm(Body b, Enemy e, Vector3 at, Vector3 to, float t, float dt, float size, bool dazed)
        {
            // The tail stays where it came out of the ground until it is dragged along.
            Vector3 flat = new Vector3(to.x, 0, to.z).normalized, tail = at - Vector3.up * 1.9f - flat * 0.5f + Vector3.Cross(Vector3.up, flat) * 0.95f; b.Tail = Vector3.Lerp(b.Tail, tail, Mathf.Clamp01(dt * 3.5f)); if ((b.Tail - tail).magnitude > 2.5f) b.Tail = tail + (b.Tail - tail).normalized * 2.5f;
            Quaternion face = Quaternion.LookRotation(to); if (e.State == FoeState.Hold) face *= Quaternion.Euler(Mathf.Sin(t * 38) * 10, Mathf.Sin(t * 31) * 16, Mathf.Sin(t * 27) * 12); else if (dazed) face *= Quaternion.Euler(18, 0, Mathf.Sin(t * 7) * 20);
            b.Turn.rotation = Quaternion.Slerp(b.Turn.rotation, face, Mathf.Clamp01(dt * 16));
            Vector3 f = b.Turn.rotation * Vector3.forward, neck = at - f * (size * 0.68f), side = Vector3.Cross(Vector3.up, flat); int n = b.Spine.Length;
            Vector3 p1 = b.Tail + Vector3.up * 1.15f + side * 0.25f, p2 = neck - f * 0.5f - Vector3.up * 0.75f - side * 0.1f;
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f), q = 1 - k; Vector3 p = b.Tail * (q * q * q) + p1 * (3 * q * q * k) + p2 * (3 * q * k * k) + neck * (k * k * k);
                p += side * (Mathf.Sin(t * 5 - k * 7) * 0.09f * Mathf.Sin(k * Mathf.PI)); b.Spine[i] = Art.N(p); b.Fat[i] = size * ApeModel.WormR * (i == 0 ? 0.92f : 1 + 0.06f * Mathf.Sin(k * 9 - t * 4)) * Mathf.Lerp(1.08f, 0.9f, k) * (i == n - 1 ? 0.75f : 1);
            }
            ApeModel.WormBody(b.Skin, b.Spine, b.Fat, 0.034f * size); Art.Fill(b.Worm, b.Skin, false, false); b.Worm.bounds = new Bounds(at, Vector3.one * 7);
        }

        private static void Corrupt(Body b, Enemy e, Vector3 at, Vector3 to, float t, float dt, bool dazed, bool angry, bool blood)
        {
            float size = 1.5f * e.Size / 0.6f, slope = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -35, 35), pull = 1 + e.Pull * 0.8f;
            Quaternion face = Quaternion.LookRotation(new Vector3(to.x, 0, to.z).sqrMagnitude > 0.01f ? new Vector3(to.x, 0, to.z) : Vector3.back); bool lunge = !dazed && (e.State == FoeState.Strike || e.Late);
            // It jumps about like a picture that will not load.
            Vector3 glitch = angry && Random.value < 0.22f ? Random.insideUnitSphere * 0.05f : Vector3.zero;
            b.Turn.rotation = Quaternion.Slerp(b.Turn.rotation, face * Quaternion.Euler(lunge ? 28 : slope * 0.3f, 0, dazed ? Mathf.Sin(t * 7) * 14 : 0), Mathf.Clamp01(dt * 10)); b.Turn.localScale = new Vector3(size * pull, size / Mathf.Sqrt(pull), size); b.Turn.localPosition = b.Turn.rotation * new Vector3(0, 0.16f * size, 0) + glitch;
            b.Head.localRotation = Quaternion.Euler(slope * 0.6f - (lunge ? 20 : 0), 0, Mathf.Sin(t * (angry ? 17 : 2.2f)) * (dazed ? 14 : 5)); b.Head.localPosition = new Vector3(0, 0, lunge ? 0.05f : 0); b.Trunk.localPosition = new Vector3(0, -0.16f, -0.03f); b.Trunk.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.9f) * 4);
            Mesh grin = angry ? Get("grin1", () => ApeModel.Grin(1)) : Get("grin0", () => ApeModel.Grin(0)); if (b.Mouth.sharedMesh != grin) b.Mouth.sharedMesh = grin;
            // Both arms out wide, and forward when it comes for you. The piece that came off never got the message.
            float reach = lunge ? 62 : dazed ? -8 : 6 + Mathf.Sin(t * 2.4f) * 7, lift = dazed ? 48 : -9 + Mathf.Sin(t * 3.1f) * 7; Vector3 shoulder = new Vector3(0.155f, -0.235f, -0.03f);
            b.ArmL.localPosition = new Vector3(-shoulder.x, shoulder.y, shoulder.z); b.ArmL.localRotation = Quaternion.Euler(lift, -90 + reach, 0); b.ArmR.localPosition = shoulder; b.ArmR.localRotation = Quaternion.Euler(lift * 0.7f, 90 - reach, 0);
            Vector3 gap = shoulder + b.ArmR.localRotation * new Vector3(0, 0.02f * Mathf.Sin(t * 5), ApeModel.CorruptArm + 0.13f + 0.035f * Mathf.Sin(t * 4.3f)); b.Loose.localPosition = gap; b.Loose.localRotation = Quaternion.Euler(24 + Mathf.Sin(t * 3.7f) * 12 - (lunge ? 24 : 0), 96 - reach * 1.1f, Mathf.Sin(t * 2.9f) * 20);
            float burn = angry ? 1.12f : dazed ? 0.72f : 1; b.FireA.localScale = new Vector3(burn * (1 + 0.04f * Mathf.Sin(t * 13)), burn * (1 + 0.07f * Mathf.Sin(t * 17)), 1); b.FireB.localScale = new Vector3(burn * (1 + 0.05f * Mathf.Sin(t * 19 + 1)), burn * (1 + 0.09f * Mathf.Sin(t * 23 + 2)), 1);
            b.FireA.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 7) * 2.5f); b.FireB.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 9 + 1) * -3);
            foreach (GameObject o in b.Wet) if (o.activeSelf != blood) o.SetActive(blood);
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
