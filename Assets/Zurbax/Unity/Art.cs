using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;
using UnityEngine.Rendering;
using N3 = System.Numerics.Vector3;
using NQ = System.Numerics.Quaternion;

namespace Zurbax.View
{
    /// <summary>Turns the core's plain meshes, colours and picture names into Unity ones.</summary>
    public static class Art
    {
        private static readonly List<Vector3> P = new List<Vector3>(4096);
        private static readonly List<Vector2> U = new List<Vector2>(4096);
        private static readonly List<Color32> C = new List<Color32>(4096);
        private static readonly Dictionary<string, Texture> Pictures = new Dictionary<string, Texture>();
        private static readonly Dictionary<string, Material> Shared = new Dictionary<string, Material>();
        private static Shader _toon, _wet;
        /// <summary>Only what really has holes may use the slower shader that can cut them.</summary>
        private const string Holes = "ZURBAX_HOLES";

        /// <summary>Play mode can start again without a reload, and by then everything made last time is gone.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Fresh() { Pictures.Clear(); Shared.Clear(); _toon = _wet = null; }

        public static Vector3 V(N3 v) => new Vector3(v.X, v.Y, v.Z);
        public static N3 N(Vector3 v) => new N3(v.x, v.y, v.z);
        public static Quaternion Q(NQ q) => new Quaternion(q.X, q.Y, q.Z, q.W);
        public static NQ N(Quaternion q) => new NQ(q.x, q.y, q.z, q.w);
        public static Color Rgb(int hex, float a = 1f) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);

        private static byte Byte(float f) => (byte)(f <= 0 ? 0 : f >= 1 ? 255 : (int)(f * 255f + 0.5f));

        // ---------------------------------------------------------------- meshes

        public static Mesh Make(MeshData d, bool lit = false, string name = "")
        {
            var m = new Mesh { name = name };
            Fill(m, d, lit);
            return m;
        }

        /// <summary>Copies a core mesh into a Unity one. Lit meshes also get normals.</summary>
        public static void Fill(Mesh m, MeshData d, bool lit = false, bool bounds = true)
        {
            P.Clear(); U.Clear(); C.Clear();
            for (int i = 0; i < d.Pos.Count; i++)
            {
                N3 p = d.Pos[i], c = d.Col[i]; System.Numerics.Vector2 u = d.Uv[i];
                P.Add(new Vector3(p.X, p.Y, p.Z)); U.Add(new Vector2(u.X, u.Y)); C.Add(new Color32(Byte(c.X), Byte(c.Y), Byte(c.Z), 255));
            }
            m.Clear();
            m.indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(P); m.SetColors(C); m.SetUVs(0, U); m.SetTriangles(d.Tris, 0, false);
            if (lit) m.RecalculateNormals();
            if (bounds) m.RecalculateBounds();
        }

        /// <summary>Adds "part" to a mesh with its colours multiplied, which is how white fur gets its colour.</summary>
        public static void AddTinted(MeshData to, MeshData part, N3 tint, N3 at, NQ rot, N3 scale)
        {
            int from = to.Col.Count; to.Add(part, at, rot, scale);
            for (int i = from; i < to.Col.Count; i++) to.Col[i] *= tint;
        }

        /// <summary>A flat picture, one by one metre, facing back along Z, with an optional part of the texture.</summary>
        public static Mesh Card(Vector2 uvMin, Vector2 uvMax, float light = 1f)
        {
            byte l = Byte(light); var c = new Color32(l, l, l, 255);
            var m = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0) },
                uv = new[] { uvMin, new Vector2(uvMin.x, uvMax.y), uvMax, new Vector2(uvMax.x, uvMin.y) },
                colors32 = new[] { c, c, c, c }, triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A ball seen from inside, for skies and for blacking out the view.</summary>
        public static Mesh Dome(float radius)
        {
            const int w = 40, h = 20; var p = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var c = new List<Color32>();
            for (int y = 0; y <= h; y++)
                for (int x = 0; x <= w; x++)
                {
                    float a = x * Mathf.PI * 2 / w, b = (y / (float)h - 0.5f) * Mathf.PI;
                    p.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b)) * radius);
                    u.Add(new Vector2(x / (float)w, y / (float)h)); c.Add(new Color32(255, 255, 255, 255));
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) { int o = y * (w + 1) + x; t.Add(o); t.Add(o + 1); t.Add(o + w + 2); t.Add(o); t.Add(o + w + 2); t.Add(o + w + 1); }
            var m = new Mesh(); m.SetVertices(p); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // ---------------------------------------------------------------- pictures and materials

        /// <summary>A picture from Resources, or null.</summary>
        public static Texture Picture(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (!Pictures.TryGetValue(path, out Texture t)) Pictures[path] = t = Resources.Load<Texture2D>(path);
            return t;
        }

        private static Shader Load(ref Shader s, string name)
        {
            if (s == null)
            {
                s = Resources.Load<Shader>("Shaders/" + name);
                if (s == null || !s.isSupported) { Debug.LogError("ZURBAX: shader " + name + " did not compile here, using a plain one."); s = Shader.Find("Sprites/Default"); }
            }
            return s;
        }

        public enum Look { Solid, Cut, Clear, Over }

        /// <summary>
        /// Flat colour. Solid has no holes, Cut has hard-edged holes, Clear is see-through, Over is see-through and
        /// drawn on top of everything.
        /// </summary>
        public static Material Flat(string picture, Look look, bool fog = true, bool bothSides = false)
        {
            string key = picture + "|" + look + fog + bothSides;
            if (!Shared.TryGetValue(key, out Material m)) Shared[key] = m = NewFlat(Picture(picture), look, fog, bothSides);
            return m;
        }

        public static Material NewFlat(Texture picture, Look look, bool fog = true, bool bothSides = false)
        {
            var m = new Material(Load(ref _toon, "Toon"));
            if (picture != null) m.mainTexture = picture;
            bool clear = look == Look.Clear || look == Look.Over;
            m.SetFloat("_FogAmount", fog ? 1 : 0);
            m.SetFloat("_Cull", (float)(bothSides || look == Look.Over ? CullMode.Off : CullMode.Back));
            m.SetFloat("_Cutoff", look == Look.Cut ? 0.5f : 0); if (look == Look.Cut) m.EnableKeyword(Holes);
            m.SetFloat("_Coverage", look == Look.Cut ? 1 : 0);
            m.SetFloat("_SrcBlend", (float)(clear ? BlendMode.SrcAlpha : BlendMode.One));
            m.SetFloat("_DstBlend", (float)(clear ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            m.SetFloat("_ZWrite", clear ? 0 : 1);
            m.SetFloat("_ZTest", (float)(look == Look.Over ? CompareFunction.Always : CompareFunction.LessEqual));
            // What is drawn over everything is a screen, not a thing in the room, so a blackout does not touch it.
            m.SetFloat("_Glow", look == Look.Over ? 1 : 0);
            m.renderQueue = look == Look.Solid ? 2000 : look == Look.Cut ? 2450 : look == Look.Clear ? 3000 : 4000;
            return m;
        }

        /// <summary>Raw flesh and blood. See Wet.shader.</summary>
        public static Material Wet(string picture, float wet, float cutoff = 0, bool clear = false, bool bothSides = false, bool colour = true)
        {
            string key = "wet" + picture + wet + cutoff + clear + bothSides + colour;
            if (Shared.TryGetValue(key, out Material m)) return m;
            return Shared[key] = NewWet(picture, wet, cutoff, clear, bothSides, colour);
        }

        public static Material NewWet(string picture, float wet, float cutoff, bool clear, bool bothSides, bool colour)
        {
            var m = new Material(Load(ref _wet, "Wet"));
            Texture t = Picture("Art/" + picture), n = Picture("Art/" + picture + "_n");
            if (t != null) m.mainTexture = t;
            if (n != null) m.SetTexture("_BumpMap", n);
            m.SetColor("_BaseColor", new Color(1.35f, 1.2f, 1.2f).gamma);
            m.SetFloat("_Wet", wet); m.SetFloat("_Cutoff", cutoff); m.SetFloat("_UseColor", colour ? 1 : 0); if (cutoff > 0) m.EnableKeyword(Holes);
            m.SetFloat("_Cull", (float)(bothSides ? CullMode.Off : CullMode.Back));
            m.SetFloat("_SrcBlend", (float)(clear ? BlendMode.SrcAlpha : BlendMode.One));
            m.SetFloat("_DstBlend", (float)(clear ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            m.SetFloat("_ZWrite", clear ? 0 : 1); m.SetFloat("_Push", clear ? -1 : 0);
            m.renderQueue = clear ? 2600 : cutoff > 0 ? 2450 : 2000;
            return m;
        }

        // ---------------------------------------------------------------- objects

        public static GameObject Object(string name, Transform parent, Mesh mesh, params Material[] mats)
        {
            var o = new GameObject(name); o.transform.SetParent(parent, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh; Dress(o.AddComponent<MeshRenderer>(), mats);
            return o;
        }

        public static void Dress(Renderer r, params Material[] mats)
        {
            r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A mesh that is rebuilt all the time, in world space, so it is never culled by an old box.</summary>
        public static Mesh Live(string name, Transform parent, out GameObject o, params Material[] mats)
        {
            var m = new Mesh { name = name }; m.MarkDynamic(); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            o = Object(name, parent, m, mats);
            return m;
        }
    }
}
