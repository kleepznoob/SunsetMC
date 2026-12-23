using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;
using NQ = System.Numerics.Quaternion;

namespace Zurbax.View
{
    /// <summary>Meshes every ape shares, made once per fur colour.</summary>
    public static class ApeParts
    {
        public static readonly PartMesh Head = ApeModel.Head(), Chest = ApeModel.Chest(), Hips = ApeModel.Hips(), Upper = ApeModel.UpperArm(), Fore = ApeModel.ForeArm(), Hand = ApeModel.Hand();
        /// <summary>In the order of the Bone list.</summary>
        public static readonly PartMesh[] ByBone = { Head, Chest, Hips, Upper, Upper, Fore, Fore, Hand, Hand };
        public const int BeastFur = 0x2B1E2A;

        private static readonly Dictionary<int, Mesh> Bodies = new Dictionary<int, Mesh>();
        private static readonly Dictionary<int, Mesh> Hats = new Dictionary<int, Mesh>();
        private static readonly Dictionary<string, Mesh> Insides = new Dictionary<string, Mesh>();
        private static Mesh _soak;

        /// <summary>Play mode can start again without a reload, and by then everything made last time is gone.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Fresh() { Bodies.Clear(); Hats.Clear(); Insides.Clear(); _soak = null; }

        public static int ColorOf(int fur) => Looks.Furs[M.Clamp(fur, 0, Looks.Furs.Length - 1)];

        /// <summary>A whole ape as one mesh on nine stiff bones, so a full room of them stays cheap.</summary>
        public static Mesh Body(int color)
        {
            if (!Bodies.TryGetValue(color, out Mesh m)) Bodies[color] = m = Boned(p => p.Fur, p => p.Rest, MeshData.Rgb(color), false);
            return m;
        }

        public static Mesh Soak => _soak != null ? _soak : _soak = Boned(p => p.Soak, null, N3.One, true);

        private static Mesh Boned(System.Func<PartMesh, MeshData> a, System.Func<PartMesh, MeshData> b, N3 tint, bool lit)
        {
            var d = new MeshData(); var w = new List<BoneWeight>(); var bind = new Matrix4x4[(int)Bone.Count];
            for (int i = 0; i < bind.Length; i++)
            {
                bind[i] = Matrix4x4.identity;
                N3 flip = i == (int)Bone.HandL ? new N3(-1, 1, 1) : N3.One;
                Art.AddTinted(d, a(ByBone[i]), tint, N3.Zero, NQ.Identity, flip);
                if (b != null) d.Add(b(ByBone[i]), N3.Zero, NQ.Identity, flip);
                while (w.Count < d.Pos.Count) w.Add(new BoneWeight { boneIndex0 = i, weight0 = 1 });
            }
            Mesh m = Art.Make(d, lit, "Ape"); m.boneWeights = w.ToArray(); m.bindposes = bind;
            return m;
        }

        public static Mesh Hat(int hat)
        {
            if (!Hats.TryGetValue(hat, out Mesh m)) { string id = Looks.Hats[M.Clamp(hat, 0, Looks.Hats.Length - 1)].Id; MeshData d = id == "none" ? null : ApeModel.Hat(id); Hats[hat] = m = d == null || d.Pos.Count == 0 ? null : Art.Make(d); }
            return m;
        }

        /// <summary>Lit flesh, by name so that it is only made once.</summary>
        public static Mesh Inside(string name, System.Func<MeshData> make)
        {
            if (!Insides.TryGetValue(name, out Mesh m)) Insides[name] = m = Art.Make(make(), true, name);
            return m;
        }

        public static Material Flesh => Art.Wet("flesh", 0.8f, 0.5f, false, true);
    }

    /// <summary>One ape: you, a bot, the practice dummy or the beast.</summary>
    public sealed class ApeView
    {
        public readonly Ape Ape;
        public readonly GameObject Root;
        private readonly ApePose _pose = new ApePose();
        private readonly Transform[] _bones = new Transform[(int)Bone.Count];
        private readonly SkinnedMeshRenderer _body, _soak;
        private readonly Material _soakMat;
        private readonly GameObject _headStump, _headWound, _chestStump, _chestWound, _hipsStump, _socketL, _socketR, _neck, _upperL, _upperR, _ice;
        private GameObject _hat;
        private Letters _tag;
        private int _color = -1, _hatNow = -1, _tagLevel = -1;
        private string _tagText;

        /// <summary>The ape on the other side of the mirror: everything you do, the other way round.</summary>
        private readonly bool _twin;

        public ApeView(Ape ape, bool twin = false)
        {
            _twin = twin; Ape = ape; Root = new GameObject("Ape " + ape.Name);
            for (int i = 0; i < _bones.Length; i++) { _bones[i] = new GameObject(((Bone)i).ToString()).transform; _bones[i].SetParent(Root.transform, false); }
            _body = Skin("Body", Art.Flat(null, Art.Look.Solid)); _soakMat = Art.NewWet("soak", 0.9f, 0.9f, false, false, false); _soak = Skin("Blood", _soakMat); _soak.sharedMesh = ApeParts.Soak; _soak.enabled = false;
            Material f = ApeParts.Flesh; Transform B(Bone b) => _bones[(int)b];
            _headStump = Art.Object("Torn neck", B(Bone.Head), ApeParts.Inside("head", () => ApeParts.Head.Stump), f); _headWound = Art.Object("Gash", B(Bone.Head), ApeParts.Inside("headw", () => ApeParts.Head.Wound), f);
            _chestStump = Art.Object("Torn waist", B(Bone.Chest), ApeParts.Inside("chest", () => ApeParts.Chest.Stump), f); _chestWound = Art.Object("Gash", B(Bone.Chest), ApeParts.Inside("chestw", () => ApeParts.Chest.Wound), f);
            _hipsStump = Art.Object("Torn waist", B(Bone.Hips), ApeParts.Inside("hips", () => ApeParts.Hips.Stump), f);
            _socketL = Art.Object("Socket", B(Bone.Chest), ApeParts.Inside("socketL", () => ApeModel.Socket(true)), f); _socketR = Art.Object("Socket", B(Bone.Chest), ApeParts.Inside("socketR", () => ApeModel.Socket(false)), f);
            _neck = Art.Object("Neck", B(Bone.Chest), ApeParts.Inside("neck", ApeModel.NeckStump), f);
            _upperL = Art.Object("Torn arm", B(Bone.UpperL), ApeParts.Inside("upper", () => ApeParts.Upper.Stump), f); _upperR = Art.Object("Torn arm", B(Bone.UpperR), ApeParts.Inside("upper", () => ApeParts.Upper.Stump), f);
            MeshData cube = MeshData.Block(N3.Zero, new N3(0.95f, 1.15f, 0.8f), 0xBFF0FF);
            Material frost = Art.Flat("Art/none", Art.Look.Clear); frost.color = new Color(1, 1, 1, 0.38f);
            _ice = Art.Object("Ice", B(Bone.Chest), Art.Make(cube), frost); _ice.transform.localPosition = new Vector3(0, -0.12f, 0);
            foreach (GameObject o in new[] { _headStump, _headWound, _chestStump, _chestWound, _hipsStump, _socketL, _socketR, _neck, _upperL, _upperR, _ice }) o.SetActive(false);
            if (ape.Id != 0 && !ape.IsDummy) { _tag = new Letters(null); }
        }

        private SkinnedMeshRenderer Skin(string name, Material m)
        {
            var o = new GameObject(name); o.transform.SetParent(Root.transform, false);
            var r = o.AddComponent<SkinnedMeshRenderer>(); Art.Dress(r, m); r.bones = _bones; r.rootBone = _bones[(int)Bone.Chest]; r.quality = SkinQuality.Bone1; r.skinnedMotionVectors = false;
            r.localBounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            return r;
        }

        public void Free() { if (_tag != null) _tag.Free(); Object.Destroy(_soakMat); Object.Destroy(Root); }

        private static N3 Flip(N3 p) => new N3(p.X, p.Y, 2 * Rooms.MirrorZ - p.Z);
        private static NQ Flip(NQ q) => M.Yaw(180) * new NQ(q.X, -q.Y, -q.Z, q.W);

        private static void Show(GameObject o, bool on) { if (o.activeSelf != on) o.SetActive(on); }

        /// <summary>"mine" is your own body: no head in the way of your eyes, and hands that turn with the controllers.</summary>
        public void Tick(Rig rig, Sim sim, Fx fx, float dt, bool blood)
        {
            Ape a = Ape; bool you = a.Id == 0, mine = you && !_twin, show = a.Alive && !a.Out;
            // The room behind the glass is only so deep. Further back than that there is nothing to stand on.
            if (_twin) { Vector3 e = rig.Eye.position; show &= e.z > Rooms.MirrorZ && e.z < Rooms.MirrorZ + Rooms.MirrorDeep - 0.2f && Mathf.Abs(e.x) < 2.4f && e.y < 2.8f; }
            Show(Root, show); if (_tag != null) Show(_tag.Object, false);
            if (!show) return;

            int color = a.IsBeast ? ApeParts.BeastFur : ApeParts.ColorOf(a.Fur);
            if (color != _color) { _color = color; _body.sharedMesh = ApeParts.Body(color); }
            if (a.Hat != _hatNow && !mine)
            {
                _hatNow = a.Hat; if (_hat != null) Object.Destroy(_hat);
                Mesh h = ApeParts.Hat(a.Hat); _hat = h == null ? null : Art.Object("Hat", _bones[0], h, Art.Flat(null, Art.Look.Solid));
            }

            bool armL = _twin ? a.RightArm : a.LeftArm, armR = _twin ? a.LeftArm : a.RightArm; float pullL = _twin ? a.StretchR : a.StretchL, pullR = _twin ? a.StretchL : a.StretchR;
            _pose.StretchL = pullL; _pose.StretchR = pullR; _pose.StretchHead = mine ? 0 : a.StretchHead; _pose.StretchBody = a.StretchBody;
            NQ look = you ? Art.N(rig.Eye.rotation) : ApePose.Look(M.Norm(a.Look, M.Forward), M.Up); N3 head = you ? Art.N(rig.Eye.position) : a.Head;
            if (_twin) _pose.Solve(Flip(head), Flip(look), Flip(a.HandR), Flip(a.HandL), Flip(Art.N(rig.HandRot[1])), Flip(Art.N(rig.HandRot[0])), new N3(a.Vel.X, a.Vel.Y, -a.Vel.Z), dt);
            else _pose.Solve(head, look, a.HandL, a.HandR, mine ? Art.N(rig.HandRot[0]) : (NQ?)null, mine ? Art.N(rig.HandRot[1]) : (NQ?)null, a.Vel, dt);
            for (int i = 0; i < _bones.Length; i++)
            {
                PartPose p = _pose.Bones[i]; Vector3 s = Art.V(p.Scale); s.x = Mathf.Abs(s.x);
                bool arm = i >= (int)Bone.UpperL, left = i % 2 == 1;
                if (i == 0 && mine || arm && !(left ? armL : armR)) s = Vector3.zero;
                if (a.IsBeast && i == 0 && !mine) s *= 1.12f;
                _bones[i].SetPositionAndRotation(Art.V(p.Pos), Art.Q(p.Rot)); _bones[i].localScale = s;
            }

            // Never let anyone see the inside of somebody else.
            if (!mine)
            {
                Vector3 top = _bones[0].position, spine = _bones[(int)Bone.Hips].position - top, eye = rig.Eye.position - top; float along = Mathf.Clamp01(Vector3.Dot(eye, spine) / Mathf.Max(0.01f, spine.sqrMagnitude));
                if ((eye - spine * along).sqrMagnitude < 0.36f * 0.36f) { Show(Root, false); return; }
            }

            const float open = 0.02f;
            Show(_headStump, blood && !mine && a.StretchHead > open); Show(_neck, blood && a.StretchHead > open); Show(_chestStump, blood && a.StretchBody > open); Show(_hipsStump, blood && a.StretchBody > open);
            Show(_socketL, blood && (!armL || pullL > open)); Show(_socketR, blood && (!armR || pullR > open));
            Show(_upperL, blood && armL && pullL > open); Show(_upperR, blood && armR && pullR > open);
            Show(_headWound, blood && !mine && a.Hp < 40); Show(_chestWound, blood && a.Hp < 40);
            Show(_ice, a.Frozen > 0 && !mine);
            bool soaked = blood && a.Soak > 0.03f; if (_soak.enabled != soaked) _soak.enabled = soaked;
            if (soaked) _soakMat.SetFloat("_Cutoff", Mathf.Max(0.02f, 1 - a.Soak * 0.8f));

            if (_twin) return;

            Vector3 at = Art.V(a.Head);
            if (sim.World.SphereCast(a.Head, a.Head + M.Down * 14f, 0.1f, out Hit hit))
            {
                float high = Mathf.Clamp01((at.y - hit.Center.Y) / 14f);
                fx.Shadow(Art.V(hit.Center - hit.Normal * 0.1f), Art.V(hit.Normal), 0.34f + high * 0.5f, 0.9f - high * 0.55f);
            }
            if (a.Shock > 0 && Random.value < 0.25f) fx.Sign(at + Random.insideUnitSphere * 0.45f, 0.35f, 7, Color.white, Random.Range(-40f, 40f));
            if (a.Volt > 0 && Random.value < 0.15f) fx.Sign(at + Random.insideUnitSphere * 0.6f, 0.2f, 7, new Color(0.7f, 1, 1));
            if (a.Stun > 0) for (int i = 0; i < 3; i++) { float w = Time.time * 5 + i * 2.1f; fx.Sign(at + new Vector3(Mathf.Cos(w) * 0.3f, 0.4f, Mathf.Sin(w) * 0.3f), 0.16f, 3, Color.white); }
            if (a.IsBeast && !mine) fx.Sign(at + Vector3.up * 0.95f, 0.45f, 14, Color.white);

            if (_tag == null) return;
            Vector3 to = at - rig.Eye.position; bool near = to.sqrMagnitude < 14f * 14f && to.sqrMagnitude > 1.6f * 1.6f;
            Show(_tag.Object, near); if (!near) return;
            if (_tagLevel != a.Level) { _tagLevel = a.Level; _tagText = a.Name + "  " + a.Level; }
            _tag.Set(_tagText, 0.1f, a.IsBeast ? 0xFF4A3A : 0xFFFFFF, true, true, 3f);
            _tag.Object.transform.SetPositionAndRotation(at + Vector3.up * 0.46f, Quaternion.LookRotation(new Vector3(to.x, to.y * 0.5f, to.z)));
        }
    }

    /// <summary>Body parts and scraps of enemy that lie about, fly about or are being carried.</summary>
    public sealed class GibView
    {
        private sealed class Bit { public GameObject Object; public bool Seen; public GameObject Wet; public Material Soak; }

        private readonly Dictionary<Gib, Bit> _bits = new Dictionary<Gib, Bit>();
        private readonly List<Gib> _old = new List<Gib>();
        private static readonly Dictionary<string, Mesh> Skins = new Dictionary<string, Mesh>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() => Skins.Clear();
        private static readonly int[] JunkColors = { 0x3A3F4C, 0xE24B3B, 0x9FE3FF, 0x6B7487, 0xFFC21A, 0xB98CE0, 0x7A4A2A };

        public void Clear() { foreach (Bit b in _bits.Values) Object.Destroy(b.Object); _bits.Clear(); }

        /// <summary>The cartoon outside of a part and the wet inside of it, each as a single mesh.</summary>
        private static Bit Build(Gib g, bool blood)
        {
            var o = new GameObject(g.Part.ToString()); var b = new Bit { Object = o }; Material flat = Art.Flat(null, Art.Look.Solid);
            if (g.Part == Part.Junk)
            {
                int c = JunkColors[Mathf.Abs(g.Fur) % JunkColors.Length]; string k = "junk" + c;
                if (!Skins.TryGetValue(k, out Mesh j)) { var d = MeshData.Block(N3.Zero, new N3(0.13f, 0.11f, 0.03f), c); d.Ink(MeshData.Block(N3.Zero, new N3(0.13f, 0.11f, 0.03f), 0), 0.01f); Skins[k] = j = Art.Make(d); }
                Art.Object("Scrap", o.transform, j, flat); return b;
            }
            if (g.Organ) { if (blood) Art.Object("Organ", o.transform, ApeParts.Inside(g.Part.ToString(), () => Flesh.Organ(g.Part)), ApeParts.Flesh); return b; }

            int color = ApeParts.ColorOf(g.Fur); string key = g.Part + "." + color; bool arm = g.Part == Part.ArmL || g.Part == Part.ArmR;
            if (!Skins.TryGetValue(key, out Mesh skin)) Skins[key] = skin = Art.Make(Join(g.Part, p => p.Fur, p => p.Rest, MeshData.Rgb(color)));
            Art.Object("Skin", o.transform, skin, flat);
            if (!blood) return b;
            string wet = "gib" + g.Part + g.Spine;
            Art.Object("Inside", o.transform, ApeParts.Inside(wet, () => Insides(g.Part, g.Spine)), ApeParts.Flesh);
            Art.Object("Blood", o.transform, ApeParts.Inside("gibsoak" + g.Part, () => Join(g.Part, p => p.Soak, null, N3.One)), Art.Wet("soak", 0.9f, arm ? 0.5f : 0.4f, false, false, false));
            return b;
        }

        private static N3 Lift(Part p) => p == Part.Chest ? new N3(0, 0.13f, 0) : p == Part.Hips ? new N3(0, 0.3f, 0) : N3.Zero;
        private static PartMesh Of(Part p) => p == Part.Head ? ApeParts.Head : p == Part.Chest ? ApeParts.Chest : ApeParts.Hips;

        private static MeshData Join(Part part, System.Func<PartMesh, MeshData> a, System.Func<PartMesh, MeshData> b, N3 tint)
        {
            var d = new MeshData();
            if (part == Part.ArmL || part == Part.ArmR)
            {
                PartPose[] l = ApePose.LimpArm(part == Part.ArmL); PartMesh[] m = { ApeParts.Upper, ApeParts.Fore, ApeParts.Hand };
                for (int i = 0; i < 3; i++) { Art.AddTinted(d, a(m[i]), tint, l[i].Pos, l[i].Rot, l[i].Scale); if (b != null) d.Add(b(m[i]), l[i].Pos, l[i].Rot, l[i].Scale); }
                return d;
            }
            Art.AddTinted(d, a(Of(part)), tint, Lift(part), NQ.Identity, N3.One); if (b != null) d.Add(b(Of(part)), Lift(part), NQ.Identity, N3.One);
            return d;
        }

        private static MeshData Insides(Part part, bool spine)
        {
            var d = new MeshData();
            if (part == Part.ArmL || part == Part.ArmR) { PartPose u = ApePose.LimpArm(part == Part.ArmL)[0]; d.Add(ApeParts.Upper.Stump, u.Pos, u.Rot, u.Scale); return d; }
            void Put(MeshData m) => d.Add(m, Lift(part), NQ.Identity, N3.One);
            Put(Of(part).Stump);
            if (part == Part.Chest) { Put(ApeModel.Socket(true)); Put(ApeModel.Socket(false)); Put(ApeModel.NeckStump()); }
            if (part == Part.Head && spine) Put(Flesh.HeadSpine());
            return d;
        }

        public void Tick(Sim sim, Fx fx, bool blood)
        {
            foreach (Bit b in _bits.Values) b.Seen = false;
            for (int i = 0; i < sim.Gibs.Count; i++)
            {
                Gib g = sim.Gibs[i];
                if (!_bits.TryGetValue(g, out Bit b)) _bits[g] = b = Build(g, blood);
                b.Seen = true; Transform t = b.Object.transform; t.SetPositionAndRotation(Art.V(g.Pos), Art.Q(g.Rot));
                // Things shrink away at the end instead of blinking out.
                float s = Mathf.Clamp01(g.Life * 2f); if (g.HeldBy >= 0) s = 1; t.localScale = Vector3.one * Mathf.Max(0.001f, s);
            }
            _old.Clear(); foreach (KeyValuePair<Gib, Bit> p in _bits) if (!p.Value.Seen) _old.Add(p.Key);
            foreach (Gib g in _old) { Object.Destroy(_bits[g].Object); _bits.Remove(g); }
        }
    }
}
