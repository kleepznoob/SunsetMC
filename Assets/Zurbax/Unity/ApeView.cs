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
        private static readonly PartMesh[][] Clothes = new PartMesh[Looks.Outfits.Length][];

        /// <summary>The pieces of an outfit, in the same order. Null where it has none.</summary>
        public static PartMesh[] Cloth(int outfit)
        {
            if (Clothes[outfit] != null) return Clothes[outfit];
            OutfitInfo o = Looks.Outfits[outfit]; var c = Clothes[outfit] = new PartMesh[(int)Bone.Count]; PartMesh P(Bone b) => ApeModel.Outfit(o.Id, b, o.Covers);
            c[(int)Bone.Chest] = P(Bone.Chest); c[(int)Bone.Hips] = P(Bone.Hips); c[(int)Bone.UpperL] = c[(int)Bone.UpperR] = P(Bone.UpperR); c[(int)Bone.ForeL] = c[(int)Bone.ForeR] = P(Bone.ForeR);
            return c;
        }

        /// <summary>What blood runs down: the cloth, or the fur where there is none.</summary>
        public static PartMesh Outside(Bone bone, int outfit) { PartMesh c = Looks.Outfits[outfit].Covers ? Cloth(outfit)[(int)bone] : null; return c != null && c.Soak.Tris.Count > 0 ? c : ByBone[(int)bone]; }

        /// <summary>Fur and cloth are in one picture. Skin and ink look at a white spot in it.</summary>
        public static Material Coat => Art.Flat("Art/atlas_ape", Art.Look.Solid);

        public const int BeastFur = 0x2B1E2A;

        private static readonly Dictionary<(int, int), Mesh> Bodies = new Dictionary<(int, int), Mesh>();
        private static readonly Dictionary<int, (Mesh Mesh, float Top)> Hats = new Dictionary<int, (Mesh, float)>();
        private static readonly Mesh[] Mouths = new Mesh[Shapes * 3];
        private const int Shapes = 9;
        private static readonly Dictionary<string, Mesh> Insides = new Dictionary<string, Mesh>();
        private static readonly Mesh[] Soaks = new Mesh[Looks.Outfits.Length];

        /// <summary>Play mode can start again without a reload, and by then everything made last time is gone.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Fresh() { Bodies.Clear(); Hats.Clear(); Insides.Clear(); System.Array.Clear(Mouths, 0, Mouths.Length); System.Array.Clear(Soaks, 0, Soaks.Length); }

        /// <summary>RAINBOW never stays one colour for long.</summary>
        public static int ColorOf(int fur) => fur == Looks.Furs.Length - 1 ? Looks.Rainbow[(int)(Time.time * 5) % Looks.Rainbow.Length] : Looks.Furs[M.Clamp(fur, 0, Looks.Furs.Length - 1)];

        /// <summary>A whole ape as one mesh on nine stiff bones, so a full room of them stays cheap.</summary>
        public static Mesh Body(int color, int outfit)
        {
            if (!Bodies.TryGetValue((color, outfit), out Mesh m)) Bodies[(color, outfit)] = m = Boned(p => p.Fur, p => p.Rest, MeshData.Rgb(color), false, outfit);
            return m;
        }

        /// <summary>The bloody shell over it.</summary>
        public static Mesh Soak(int outfit)
        {
            if (!Looks.Outfits[outfit].Covers) outfit = 0;
            return Soaks[outfit] != null ? Soaks[outfit] : Soaks[outfit] = Boned(p => p.Soak, null, N3.One, true, outfit);
        }

        /// <summary>The mouth, a few shapes to pick from: 0 to 1 open, 0 to 1 round.</summary>
        public static Mesh Mouth(float open, float round)
        {
            int o = Mathf.Clamp(Mathf.RoundToInt(open * (Shapes - 1)), 0, Shapes - 1), r = o == 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(round * 2), 0, 2), i = o * 3 + r;
            return Mouths[i] != null ? Mouths[i] : Mouths[i] = Art.Make(ApeModel.Mouth(o / (Shapes - 1f), r * 0.5f), false, "Mouth");
        }

        /// <summary>A piece of an outfit, put on a piece of ape.</summary>
        public static void Dress(MeshData d, Bone bone, int outfit, N3 at, NQ rot, N3 scale)
        {
            PartMesh c = Cloth(outfit)[(int)bone]; if (c == null) return;
            d.Add(c.Fur, at, rot, scale); d.Add(c.Rest, at, rot, scale);
        }

        private static Mesh Boned(System.Func<PartMesh, MeshData> a, System.Func<PartMesh, MeshData> b, N3 tint, bool lit, int outfit)
        {
            var d = new MeshData(); var w = new List<BoneWeight>(); var bind = new Matrix4x4[(int)Bone.Count];
            for (int i = 0; i < bind.Length; i++)
            {
                bind[i] = Matrix4x4.identity;
                N3 flip = i == (int)Bone.HandL ? new N3(-1, 1, 1) : N3.One;
                Art.AddTinted(d, a(b == null ? Outside((Bone)i, outfit) : ByBone[i]), tint, N3.Zero, NQ.Identity, flip);
                if (b != null) { d.Add(b(ByBone[i]), N3.Zero, NQ.Identity, flip); Dress(d, (Bone)i, outfit, N3.Zero, NQ.Identity, flip); }
                while (w.Count < d.Pos.Count) w.Add(new BoneWeight { boneIndex0 = i, weight0 = 1 });
            }
            Mesh m = Art.Make(d, lit, "Ape"); m.boneWeights = w.ToArray(); m.bindposes = bind;
            return m;
        }

        private static Mesh _sticky;
        /// <summary>What Marsh leaves on you.</summary>
        public static Mesh Sticky => _sticky != null ? _sticky : _sticky = Art.Make(ApeModel.Coat(), false, "Goo");

        public static Mesh Hat(int hat) => Hat(hat, out _);

        /// <summary>Also says how high above the eyes it reaches.</summary>
        public static Mesh Hat(int hat, out float top)
        {
            if (!Hats.TryGetValue(hat, out (Mesh Mesh, float Top) h))
            {
                string id = Looks.Hats[M.Clamp(hat, 0, Looks.Hats.Length - 1)].Id; MeshData d = id == "none" ? null : ApeModel.Hat(id); h = (null, 0.19f);
                if (d != null && d.Pos.Count > 0) { h.Mesh = Art.Make(d); foreach (N3 p in d.Pos) h.Top = Mathf.Max(h.Top, p.Y); }
                Hats[hat] = h;
            }
            top = h.Top; return h.Mesh;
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
        private ApeMoves _moves;
        /// <summary>Moved by the computer, so it needs somebody to make up what its arms do. All bots are.</summary>
        public bool Acted;
        /// <summary>For the film: these hands are busy, so leave them where they are.</summary>
        public bool BusyL, BusyR;
        private readonly Transform[] _bones = new Transform[(int)Bone.Count];
        private readonly SkinnedMeshRenderer _body, _soak;
        private readonly Material _soakMat;
        private readonly GameObject _headStump, _headWound, _chestStump, _chestWound, _hipsStump, _socketL, _socketR, _neck, _upperL, _upperR, _goo;
        private readonly MeshFilter _mouth;
        private GameObject _hat;
        private float _hatTop = 0.19f, _mouthRound;
        /// <summary>How much higher the name hangs, for a monster that is taller than an ape.</summary>
        public float Taller;
        private readonly NameTag _tag;
        private int _color = -1, _hatNow = -1, _outfit = -1;

        /// <summary>The ape on the other side of the mirror: everything you do, the other way round.</summary>
        private readonly bool _twin;

        public ApeView(Ape ape, bool twin = false)
        {
            _twin = twin; Ape = ape; Root = new GameObject("Ape " + ape.Name);
            for (int i = 0; i < _bones.Length; i++) { _bones[i] = new GameObject(((Bone)i).ToString()).transform; _bones[i].SetParent(Root.transform, false); }
            _body = Skin("Body", ApeParts.Coat); _soakMat = Art.NewWet("soak", 0.9f, 0.9f, false, false, false); _soak = Skin("Blood", _soakMat); _soak.enabled = false;
            Material f = ApeParts.Flesh; Transform B(Bone b) => _bones[(int)b];
            _headStump = Art.Object("Torn neck", B(Bone.Head), ApeParts.Inside("head", () => ApeParts.Head.Stump), f); _headWound = Art.Object("Gash", B(Bone.Head), ApeParts.Inside("headw", () => ApeParts.Head.Wound), f);
            _chestStump = Art.Object("Torn waist", B(Bone.Chest), ApeParts.Inside("chest", () => ApeParts.Chest.Stump), f); _chestWound = Art.Object("Gash", B(Bone.Chest), ApeParts.Inside("chestw0", () => ApeParts.Chest.Wound), f);
            _mouth = Art.Object("Mouth", B(Bone.Head), ApeParts.Mouth(0, 0), Art.Flat(null, Art.Look.Solid)).GetComponent<MeshFilter>();
            _hipsStump = Art.Object("Torn waist", B(Bone.Hips), ApeParts.Inside("hips", () => ApeParts.Hips.Stump), f);
            _socketL = Art.Object("Socket", B(Bone.Chest), ApeParts.Inside("socketL", () => ApeModel.Socket(true)), f); _socketR = Art.Object("Socket", B(Bone.Chest), ApeParts.Inside("socketR", () => ApeModel.Socket(false)), f);
            _neck = Art.Object("Neck", B(Bone.Chest), ApeParts.Inside("neck", ApeModel.NeckStump), f);
            _upperL = Art.Object("Torn arm", B(Bone.UpperL), ApeParts.Inside("upper", () => ApeParts.Upper.Stump), f); _upperR = Art.Object("Torn arm", B(Bone.UpperR), ApeParts.Inside("upper", () => ApeParts.Upper.Stump), f);
            _goo = Art.Object("Goo", B(Bone.Head), ApeParts.Sticky, Art.Flat(null, Art.Look.Solid));
            foreach (GameObject o in new[] { _headStump, _headWound, _chestStump, _chestWound, _hipsStump, _socketL, _socketR, _neck, _upperL, _upperR, _goo }) o.SetActive(false);
            // Yours hangs over your head too. The mirror is where you get to see it.
            if ((ape.Id != 0 || twin) && !ape.IsDummy) _tag = new NameTag();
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
            Ape a = Ape; bool you = a.Id == 0, mine = you && !_twin, show = a.Alive && !a.Out && a.Shown && !a.Under;
            // The room behind the glass is only so deep. Further back than that there is nothing to stand on.
            if (_twin) { Vector3 e = rig.Eye.position; show &= e.z > Rooms.MirrorZ && e.z < Rooms.MirrorZ + Rooms.MirrorDeep - 0.2f && Mathf.Abs(e.x) < 2.4f && e.y < 2.8f; }
            Show(Root, show); if (_tag != null) _tag.Show(false);
            if (!show) return;

            bool monster = a.Monster >= 0; int color = monster ? a.Gold ? Looks.Furs[Looks.Common] : Looks.MonsterColor[a.Monster] : a.IsBeast ? ApeParts.BeastFur : ApeParts.ColorOf(a.Fur), outfit = monster ? 0 : a.Outfit;
            if (color != _color || outfit != _outfit)
            {
                _color = color; _outfit = outfit; bool dressed = Looks.Outfits[_outfit].Covers; _body.sharedMesh = ApeParts.Body(color, _outfit); _soak.sharedMesh = ApeParts.Soak(_outfit);
                _chestWound.GetComponent<MeshFilter>().sharedMesh = ApeParts.Inside("chestw" + (dressed ? _outfit : 0), () => ApeParts.Outside(Bone.Chest, _outfit).Wound);
                // Torn shoulders have to come out past the cloth.
                _socketL.transform.localPosition = new Vector3(dressed ? -ApeModel.Thick : 0, 0, 0); _socketR.transform.localPosition = new Vector3(dressed ? ApeModel.Thick : 0, 0, 0);
            }
            if (a.Hat != _hatNow && !mine)
            {
                _hatNow = a.Hat; if (_hat != null) Object.Destroy(_hat);
                Mesh h = ApeParts.Hat(a.Hat, out _hatTop); _hat = h == null ? null : Art.Object("Hat", _bones[0], h, Art.Flat(null, Art.Look.Solid));
            }

            bool armL = _twin ? a.RightArm : a.LeftArm, armR = _twin ? a.LeftArm : a.RightArm; float pullL = _twin ? a.StretchR : a.StretchL, pullR = _twin ? a.StretchL : a.StretchR;
            _pose.StretchL = pullL; _pose.StretchR = pullR; _pose.StretchHead = mine ? 0 : a.StretchHead; _pose.StretchBody = a.StretchBody;
            NQ look = you ? Art.N(rig.Eye.rotation) : ApePose.Look(M.Norm(a.Look, M.Forward), M.Up); N3 head = you ? Art.N(rig.Eye.position) : a.Head;
            bool floor = sim.World.SphereCast(a.Head, a.Head + M.Down * 14f, 0.1f, out Hit hit);
            if (Acted || a.IsBot && !a.IsDummy)
            {
                bool plain = Acted || ApeMoves.Plain(a.Head, a.Look, a.HandL, a.HandR); _moves ??= new ApeMoves(); _moves.Eyes = mine;
                _moves.Tick(sim.World, a.Head, a.Look, a.HandL, a.HandR, !plain || BusyL || a.StretchL > 0, !plain || BusyR || a.StretchR > 0, floor ? a.Head.Y - hit.Center.Y + 0.1f : 14, a.IsBot ? 0.8f : ApeMotor.RestHeight + 0.04f, a.Id, dt);
                _pose.Solve(mine ? head : _moves.Head, mine ? look : _moves.Look, _moves.HandL, _moves.HandR, _moves.RotL, _moves.RotR, a.Vel, dt);
            }
            else if (_twin) _pose.Solve(Flip(head), Flip(look), Flip(a.HandR), Flip(a.HandL), Flip(Art.N(rig.HandRot[1])), Flip(Art.N(rig.HandRot[0])), new N3(a.Vel.X, a.Vel.Y, -a.Vel.Z), dt);
            else _pose.Solve(head, look, a.HandL, a.HandR, mine ? Art.N(rig.HandRot[0]) : (NQ?)null, mine ? Art.N(rig.HandRot[1]) : (NQ?)null, a.Vel, dt);
            for (int i = 0; i < _bones.Length; i++)
            {
                PartPose p = _pose.Bones[i]; Vector3 s = Art.V(p.Scale); s.x = Mathf.Abs(s.x);
                bool arm = i >= (int)Bone.UpperL, left = i % 2 == 1;
                // A monster is a drawing with the arms of an ape. Corrupt was drawn with its own.
                if (i == 0 && mine || arm && !(left ? armL : armR) || monster && !mine && (!arm || a.Monster == (int)Foe.Corrupt)) s = Vector3.zero;
                if (a.IsBeast && i == 0 && !mine) s *= 1.12f;
                _bones[i].SetPositionAndRotation(Art.V(p.Pos), Art.Q(p.Rot)); _bones[i].localScale = s;
            }

            if (!mine) { _mouthRound = Mathf.Lerp(_mouthRound, a.Talk > 0.05f ? a.TalkRound : 0, dt * 14f); Mesh m = ApeParts.Mouth(a.Mouth, _mouthRound); if (_mouth.sharedMesh != m) _mouth.sharedMesh = m; }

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
            Show(_goo, a.Sticky > 0 && !mine);
            bool soaked = blood && a.Soak > 0.03f; if (_soak.enabled != soaked) _soak.enabled = soaked;
            if (soaked) _soakMat.SetFloat("_Cutoff", Mathf.Max(0.02f, 1 - a.Soak * 0.8f));

            Vector3 at = Art.V(a.Head);
            if (_tag != null) _tag.Tick(a, _twin ? _bones[0].position : at, _hatTop + Taller, rig.Eye.position, _twin);
            if (_twin) return;

            if (floor)
            {
                float high = Mathf.Clamp01((at.y - hit.Center.Y) / 14f);
                fx.Shadow(Art.V(hit.Center - hit.Normal * 0.1f), Art.V(hit.Normal), 0.34f + high * 0.5f, 0.9f - high * 0.55f);
            }
            // Gold and diamond glitter, a ghost smokes, and rainbow does a bit of everything.
            int rare = monster ? a.Gold ? 0 : -1 : a.Fur - Looks.Common;
            if (rare >= 0 && !a.IsBeast && Random.value < dt * (2 + rare * 2)) { Vector3 near = at + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.6f, 0.25f), Random.Range(-0.35f, 0.35f)); if (rare == 2) fx.Smoke(near, 1, 0.16f); else if (rare == 3) fx.Paper(near, 1, Color.white); else fx.Stars(near, 1, 0.4f); }
            if (a.Volt > 0 && Random.value < 0.15f) fx.Sign(at + Random.insideUnitSphere * 0.6f, 0.2f, 7, new Color(0.7f, 1, 1));
            if (a.Stun > 0) for (int i = 0; i < 3; i++) { float w = Time.time * 5 + i * 2.1f; fx.Sign(at + new Vector3(Mathf.Cos(w) * 0.3f, 0.4f, Mathf.Sin(w) * 0.3f), 0.16f, 3, Color.white); }
            // A diver about to turn your grab against you.
            if (sim.Mode == Mode.Monster && !you && a.Parry > 0) fx.Ring(at + Vector3.down * 0.25f, (rig.Eye.position - at).normalized, 0.75f, new Color(1, 0.86f, 0.2f, 1));
            if (sim.LastApe && !you && !a.IsBeast) fx.Sign(at + Vector3.up * (1.0f + 0.12f * Mathf.Sin(Time.time * 5)), 0.6f, 15, Color.white, 180);
            if (a.IsBeast && !mine) fx.Sign(at + Vector3.up * 0.95f, 0.45f, 14, Color.white);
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
        private static readonly int[] JunkColors = { 0x8E6BFF, 0xDFE4F0, 0x86C93C, 0xFFD9E4, 0x3B3652, 0x3A2A52 };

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

            int color = ApeParts.ColorOf(g.Fur), outfit = g.Part == Part.Head ? 0 : g.Outfit; string key = g.Part + "." + color + "." + outfit; bool arm = g.Part == Part.ArmL || g.Part == Part.ArmR;
            if (!Skins.TryGetValue(key, out Mesh skin)) Skins[key] = skin = Art.Make(Join(g.Part, p => p.Fur, p => p.Rest, MeshData.Rgb(color), outfit));
            Art.Object("Skin", o.transform, skin, ApeParts.Coat);
            if (g.Part == Part.Head) { Art.Object("Mouth", o.transform, ApeParts.Mouth(0, 0), flat); Mesh hat = ApeParts.Hat(g.Hat); if (hat != null) Art.Object("Hat", o.transform, hat, flat); }
            if (!blood) return b;
            string wet = "gib" + g.Part + g.Spine;
            Art.Object("Inside", o.transform, ApeParts.Inside(wet, () => Insides(g.Part, g.Spine)), ApeParts.Flesh);
            Art.Object("Blood", o.transform, ApeParts.Inside("gibsoak" + g.Part + (Looks.Outfits[outfit].Covers ? outfit : 0), () => Join(g.Part, p => p.Soak, null, N3.One, outfit)), Art.Wet("soak", 0.9f, arm ? 0.5f : 0.4f, false, false, false));
            return b;
        }

        private static N3 Lift(Part p) => p == Part.Chest ? new N3(0, 0.13f, 0) : p == Part.Hips ? new N3(0, 0.3f, 0) : N3.Zero;
        private static Bone At(Part p) => p == Part.Head ? Bone.Head : p == Part.Chest ? Bone.Chest : Bone.Hips;
        private static PartMesh Of(Part p) => ApeParts.ByBone[(int)At(p)];

        private static MeshData Join(Part part, System.Func<PartMesh, MeshData> a, System.Func<PartMesh, MeshData> b, N3 tint, int outfit)
        {
            var d = new MeshData();
            void Put(Bone bone, N3 at, NQ rot, N3 scale)
            {
                Art.AddTinted(d, a(b == null ? ApeParts.Outside(bone, outfit) : ApeParts.ByBone[(int)bone]), tint, at, rot, scale);
                if (b != null) { d.Add(b(ApeParts.ByBone[(int)bone]), at, rot, scale); ApeParts.Dress(d, bone, outfit, at, rot, scale); }
            }
            if (part != Part.ArmL && part != Part.ArmR) { Put(At(part), Lift(part), NQ.Identity, N3.One); return d; }
            PartPose[] l = ApePose.LimpArm(part == Part.ArmL); for (int i = 0; i < 3; i++) Put(Bone.UpperL + i * 2, l[i].Pos, l[i].Rot, l[i].Scale);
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
