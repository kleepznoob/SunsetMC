using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public sealed class MissingReferenceException : Exception { public MissingReferenceException(string s) : base(s) { } }

    public static class Debug
    {
        public static bool isDebugBuild => false;
        public static readonly Dictionary<string, int> Said = new Dictionary<string, int>();
        private static void Say(string kind, object o) { string s = kind + ": " + o; Said[s] = Said.TryGetValue(s, out int n) ? n + 1 : 1; if (Said[s] == 1) Console.WriteLine("   " + s); }
        public static void Log(object o) => Console.WriteLine(o); public static void LogWarning(object o) => Say("WARNING", o); public static void LogError(object o) => Say("ERROR", o); public static void LogException(Exception e) => Say("EXCEPTION", e);
    }

    public class Object
    {
        internal bool Dead; internal static readonly List<Object> Dying = new List<Object>();
        private string _name = "";
        public string name { get => _name; set => _name = value; }
        internal void Live() { if (Dead) throw new MissingReferenceException(GetType().Name + " '" + _name + "' has been destroyed but you are still trying to access it."); }
        public static bool operator ==(Object a, Object b) { bool x = a is null || a.Dead, y = b is null || b.Dead; return x || y ? x == y : ReferenceEquals(a, b); }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o); public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static void Destroy(Object o) { if (o != null) Dying.Add(o); }
        public static void DontDestroyOnLoad(Object o) { if (o is GameObject g && g.transform.Parent != null) Debug.LogWarning("DontDestroyOnLoad only works for root GameObjects: " + g.name); }
        public static T FindFirstObjectByType<T>() where T : Object => GameObject.All.SelectMany(g => g.Parts).OfType<T>().FirstOrDefault();
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => GameObject.All.Where(g => g.activeInHierarchy).SelectMany(g => g.Parts).OfType<T>().ToArray();

        /// <summary>What Unity does at the end of a frame.</summary>
        internal static void Bury()
        {
            foreach (Object o in Dying) if (!o.Dead) Kill(o);
            Dying.Clear();
        }
        private static void Kill(Object o)
        {
            if (o is GameObject g) { foreach (Transform t in g.transform.Kids.ToArray()) Kill(t.gameObject); foreach (Component c in g.Parts) c.Dead = true; g.transform.Dead = true; g.transform.Unhook(); GameObject.All.Remove(g); }
            o.Dead = true;
        }
    }

    public enum FindObjectsSortMode { None, InstanceID }

    public class Component : Object
    {
        internal GameObject Of;
        public GameObject gameObject { get { Live(); return Of; } }
        public Transform transform { get { Live(); return Of.transform; } }
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class MonoBehaviour : Component { }

    public sealed class GameObject : Object
    {
        internal static readonly HashSet<GameObject> All = new HashSet<GameObject>();
        internal readonly List<Component> Parts = new List<Component>();
        private readonly Transform _t = new Transform();
        private bool _on = true;
        public GameObject(string n) { name = n; _t.Of = this; All.Add(this); }
        public Transform transform { get { Live(); return _t; } }
        public string tag { get; set; }
        public bool activeSelf { get { Live(); return _on; } }
        public bool activeInHierarchy { get { for (Transform t = _t; !(t is null); t = t.Parent) if (!t.Of._on) return false; return true; } }
        public void SetActive(bool on) { Live(); _on = on; }
        public T AddComponent<T>() where T : Component, new() { Live(); var c = new T { Of = this }; Parts.Add(c); Preview.Loop.Added(c); return c; }
        public T GetComponent<T>() where T : Component { Live(); foreach (Component c in Parts) if (c is T t) return t; return null; }
    }

    public sealed class Transform : Component
    {
        internal Transform Parent; internal readonly List<Transform> Kids = new List<Transform>();
        private Vector3 _p, _s = Vector3.one; private Quaternion _q = Quaternion.identity;
        private T Sane<T>(T v, bool bad) { if (bad) Debug.LogError(name + ": not a number in transform of " + Of.name + " " + v); return v; }
        internal void Unhook() { if (!(Parent is null)) Parent.Kids.Remove(this); Parent = null; }
        public void SetParent(Transform p, bool keepWorld)
        {
            Live(); if (!(p is null)) p.Live(); if (keepWorld) throw new NotSupportedException();
            Unhook(); Parent = p; if (!(p is null)) p.Kids.Add(this);
        }
        internal Matrix4x4 World { get { Matrix4x4 m = Matrix4x4.TRS(_p, _q, _s); return Parent is null ? m : Parent.World * m; } }
        public Vector3 localPosition { get { Live(); return _p; } set { Live(); _p = Sane(value, value.Bad); } }
        public Quaternion localRotation { get { Live(); return _q; } set { Live(); _q = Sane(value, value.Bad); } }
        public Vector3 localScale { get { Live(); return _s; } set { Live(); _s = Sane(value, value.Bad); } }
        public Vector3 position { get { Live(); return Parent is null ? _p : Parent.World.Point(_p); } set { Live(); Sane(value, value.Bad); _p = Parent is null ? value : Back(value); } }
        public Quaternion rotation { get { Live(); return Parent is null ? _q : Parent.rotation * _q; } set { Live(); Sane(value, value.Bad); if (Parent is null) _q = value; else { Quaternion p = Parent.rotation; _q = new Quaternion(-p.x, -p.y, -p.z, p.w) * value; } } }
        private Vector3 Back(Vector3 w)
        {
            var c = new List<Transform>(); for (Transform t = Parent; !(t is null); t = t.Parent) c.Add(t);
            for (int i = c.Count - 1; i >= 0; i--) { Transform t = c[i]; Quaternion q = t._q; w = new Quaternion(-q.x, -q.y, -q.z, q.w) * (w - t._p); w = new Vector3(w.x / t._s.x, w.y / t._s.y, w.z / t._s.z); }
            return w;
        }
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        public Vector3 forward => rotation * Vector3.forward; public Vector3 right => rotation * Vector3.right; public Vector3 up => rotation * Vector3.up;
        public Vector3 TransformPoint(Vector3 p) { Live(); return World.Point(p); }
    }

    public enum CameraClearFlags { Skybox = 1, SolidColor = 2 }
    public sealed class Camera : Component { public float nearClipPlane { get; set; } public float farClipPlane { get; set; } public float fieldOfView { get; set; } public bool allowHDR { get; set; } public CameraClearFlags clearFlags { get; set; } public Color backgroundColor { get; set; } }

    // ---------------------------------------------------------------- meshes and drawing

    public struct BoneWeight { public int boneIndex0 { get; set; } public float weight0 { get; set; } }
    public enum SkinQuality { Auto = 0, Bone1 = 1 }
    public enum MotionVectorGenerationMode { Camera, Object, ForceNoMotion }

    public sealed class Mesh : Object
    {
        internal Vector3[] V = new Vector3[0], N = new Vector3[0]; internal Vector2[] U = new Vector2[0]; internal Color32[] C = new Color32[0]; internal List<int[]> T = new List<int[]> { new int[0] }; internal BoneWeight[] W = new BoneWeight[0]; internal Matrix4x4[] Bind = new Matrix4x4[0];
        internal bool Shut; internal static long Uploaded, Sent; internal static int Fills; internal static readonly List<string> New = new List<string>();
        private void Edit() { Live(); if (Shut) Debug.LogError("Not allowed to change mesh '" + name + "' after UploadMeshData(true)"); }
        private void Same(int n, string what) { if (n != 0 && n != V.Length) Debug.LogError("Mesh." + what + " is out of bounds: " + n + " for " + V.Length + " vertices in '" + name + "'"); Uploaded += n; }
        public IndexFormat indexFormat { get; set; }
        public Bounds bounds { get; set; }
        public void Clear() { Edit(); V = N = new Vector3[0]; U = new Vector2[0]; C = new Color32[0]; T = new List<int[]> { new int[0] }; W = new BoneWeight[0]; bounds = default; }
        public void MarkDynamic() { }
        public void UploadMeshData(bool shut) { Edit(); Shut |= shut; }
        public int subMeshCount { set { Edit(); while (T.Count < value) T.Add(new int[0]); while (T.Count > value) T.RemoveAt(T.Count - 1); } }
        public Vector3[] vertices { set { Edit(); V = (Vector3[])value.Clone(); } }
        public void SetVertices(List<Vector3> v) { Edit(); V = v.ToArray(); Uploaded += V.Length; Sent += V.Length * 24L; if (V.Length > 0) Fills++; if (V.Length > 1500) New.Add(name + " " + V.Length); foreach (Vector3 p in V) if (p.Bad) { Debug.LogError("not a number in mesh " + name); break; } if (V.Length > 65535 && indexFormat == IndexFormat.UInt16) Debug.LogError("Mesh '" + name + "' has " + V.Length + " vertices with 16 bit indices"); }
        public Vector2[] uv { set { Edit(); Same(value.Length, "uv"); U = (Vector2[])value.Clone(); } }
        public void SetUVs(int c, List<Vector2> u) { Edit(); Same(u.Count, "uvs"); U = u.ToArray(); }
        public void SetUVs(int c, Vector2[] u) { Edit(); Same(u.Length, "uvs"); U = (Vector2[])u.Clone(); }
        public Color32[] colors32 { set { Edit(); Same(value.Length, "colors"); C = (Color32[])value.Clone(); } }
        public void SetColors(List<Color32> c) { Edit(); Same(c.Count, "colors"); C = c.ToArray(); }
        public int[] triangles { set { Set(value, 0); RecalculateBounds(); } }
        public void SetTriangles(List<int> t, int sub, bool calculateBounds = true) { Set(t.ToArray(), sub); if (calculateBounds) RecalculateBounds(); }
        private void Set(int[] t, int sub)
        {
            Edit(); if (sub >= T.Count) { Debug.LogError("Failed setting triangles. Submesh index is out of bounds."); return; }
            if (t.Length % 3 != 0) Debug.LogError("Failed setting triangles. The number of supplied triangle indices must be a multiple of 3."); foreach (int i in t) if (i < 0 || i >= V.Length) { Debug.LogError("Failed setting triangles. Some indices are referencing out of bounds vertices. " + name); return; }
            T[sub] = t;
        }
        public BoneWeight[] boneWeights { set { Edit(); if (value.Length != V.Length) Debug.LogError("Mesh.boneWeights is out of bounds"); W = value; } }
        public Matrix4x4[] bindposes { set { Edit(); Bind = value; } }
        public void RecalculateBounds()
        {
            if (V.Length == 0) { bounds = default; return; }
            Vector3 a = V[0], b = V[0]; foreach (Vector3 p in V) { a = new Vector3(MathF.Min(a.x, p.x), MathF.Min(a.y, p.y), MathF.Min(a.z, p.z)); b = new Vector3(MathF.Max(b.x, p.x), MathF.Max(b.y, p.y), MathF.Max(b.z, p.z)); }
            bounds = new Bounds((a + b) * 0.5f, b - a);
        }
        public void RecalculateNormals()
        {
            N = new Vector3[V.Length]; foreach (int[] t in T) for (int i = 0; i < t.Length; i += 3) { Vector3 n = Vector3.Cross(V[t[i + 1]] - V[t[i]], V[t[i + 2]] - V[t[i]]); N[t[i]] += n; N[t[i + 1]] += n; N[t[i + 2]] += n; }
            for (int i = 0; i < N.Length; i++) { float m = N[i].magnitude; N[i] = m > 1e-20f ? N[i] / m : Vector3.up; }
        }
    }

    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }

    public class Renderer : Component
    {
        internal Material[] Mats = new Material[0];
        public bool enabled { get; set; } = true;
        public Material sharedMaterial { get => Mats[0]; set => Mats = new[] { value }; } public Material[] sharedMaterials { set => Mats = (Material[])value.Clone(); }
        public ShadowCastingMode shadowCastingMode { get; set; } public bool receiveShadows { get; set; } public LightProbeUsage lightProbeUsage { get; set; } public ReflectionProbeUsage reflectionProbeUsage { get; set; } public MotionVectorGenerationMode motionVectorGenerationMode { get; set; }
        public Bounds localBounds { get; set; }
    }
    public sealed class MeshRenderer : Renderer { }
    public sealed class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh { get; set; } public Transform[] bones { get; set; } public Transform rootBone { get; set; } public SkinQuality quality { get; set; } public bool skinnedMotionVectors { get; set; } }

    public sealed class Shader : Object
    {
        internal static readonly Dictionary<string, Vector4> Globals = new Dictionary<string, Vector4>();
        public bool isSupported => true;
        public static Shader Find(string n) => null;
        public static void SetGlobalVector(string n, Vector4 v) => Globals[n] = v; private static readonly List<string> Ids = new List<string>(); public static int PropertyToID(string n) { if (!Ids.Contains(n)) Ids.Add(n); return Ids.IndexOf(n); } public static void SetGlobalVector(int id, Vector4 v) => SetGlobalVector(Ids[id], v);
    }

    public sealed class Material : Object
    {
        internal readonly Shader S; internal readonly Dictionary<string, float> F = new Dictionary<string, float>(); internal readonly Dictionary<string, Vector4> Vec = new Dictionary<string, Vector4>(); internal readonly Dictionary<string, Texture> Tex = new Dictionary<string, Texture>(); internal Color Tint = Color.white;
        public Material(Shader s) { if (s == null) throw new ArgumentNullException("shader"); S = s; }
        public Texture mainTexture { get => Tex.TryGetValue("_BaseMap", out Texture t) ? t : null; set => Tex["_BaseMap"] = value; }
        public Color color { set { Live(); Tint = value; } }
        internal readonly HashSet<string> Keys = new HashSet<string>(); public void EnableKeyword(string k) { Live(); Keys.Add(k); if (!Preview.Loop.ShaderText(S.name.Split('/').Last()).Contains(k)) Debug.LogError("shader " + S.name + " has no " + k); }
        public int renderQueue { get; set; } = 2000;
        private void Has(string n) { Live(); if (!Preview.Loop.ShaderText(S.name).Contains(n + "(")) Debug.LogError("Material: shader " + S.name + " has no property " + n); }
        public void SetFloat(string n, float v) { Has(n); F[n] = v; } public void SetVector(string n, Vector4 v) { Has(n); Vec[n] = v; } public void SetTexture(string n, Texture t) { Has(n); Tex[n] = t; }
        public void SetColor(string n, Color c) { Has(n); if (n == "_BaseColor") Tint = c; else throw new NotSupportedException(n); }
    }

    public enum TextureFormat { RGBA32 } public enum TextureWrapMode { Clamp } public enum FilterMode { Trilinear }
    public class Texture : Object { public TextureWrapMode wrapMode { set { } } public FilterMode filterMode { set { } } }
    public sealed class Texture2D : Texture
    {
        private readonly int _w, _h;
        public Texture2D() { } public Texture2D(int w, int h, TextureFormat f, bool mips) { _w = w; _h = h; }
        /// <summary>A picture made in code travels to the browser inside its own name. Only how see-through it is.</summary>
        public void SetPixels32(Color32[] p) { var a = new byte[_w * _h]; for (int i = 0; i < a.Length; i++) a[i] = p[i].a; name = "gen:" + _w + ":" + _h + ":" + Convert.ToBase64String(a); }
        public void Apply(bool mips, bool done) { }
    }

    public class TextAsset : Object { public readonly string text; public TextAsset(string t) { text = t; } }
    public static class Resources
    {
        internal static string Root; internal static readonly HashSet<string> Missing = new HashSet<string>();
        public static T Load<T>(string path) where T : Object
        {
            if (typeof(T) == typeof(TextAsset)) { string f = Path.Combine(Root, path + ".txt"); return File.Exists(f) ? (T)(Object)new TextAsset(File.ReadAllText(f)) : null; }
            string[] ends = typeof(T) == typeof(Texture2D) ? new[] { ".png", ".jpg" } : typeof(T) == typeof(AudioClip) ? new[] { ".ogg" } : typeof(T) == typeof(Shader) ? new[] { ".shader" } : new[] { ".ttf" };
            foreach (string e in ends)
            {
                string f = Path.Combine(Root, path + e); if (!File.Exists(f)) continue;
                Object o = typeof(T) == typeof(Texture2D) ? new Texture2D() : typeof(T) == typeof(AudioClip) ? new AudioClip() : typeof(T) == typeof(Shader) ? (Object)new Shader() : new Font(f);
                o.name = typeof(T) == typeof(Shader) ? Path.GetFileName(path) : path + e; return (T)o;
            }
            Missing.Add(typeof(T).Name + " " + path); return null;
        }
        public static T GetBuiltinResource<T>(string n) where T : Object => throw new NotSupportedException(n);
    }

    // ---------------------------------------------------------------- sound

    public enum AudioRolloffMode { Logarithmic, Linear }
    public sealed class AudioClip : Object
    {
        public static AudioClip Create(string name, int samples, int channels, int rate, bool stream) => new AudioClip();
        public bool SetData(float[] from, int at) => true;
        /// <summary>Somebody saying "ba ba oo ba": what the stand-in microphone hears.</summary>
        public bool GetData(float[] to, int from)
        {
            float t = Time.time, beat = t * 3.2f % 1f, loud = Microphone.Talking ? 0.22f * Mathf.Max(0, Mathf.Sin(beat * Mathf.PI)) : 0.002f, hz = (int)(t * 3.2f) % 4 == 2 ? 220 : 720;
            for (int i = 0; i < to.Length; i++) to[i] = Mathf.Sin(i / 16000f * hz * 2 * Mathf.PI) * loud; return true;
        }
    }
    public static class Microphone
    {
        public static bool Talking; private static bool _on;
        public static string[] devices => new[] { "stand-in" };
        public static AudioClip Start(string device, bool loop, int seconds, int rate) { _on = true; return new AudioClip(); }
        public static void End(string device) => _on = false;
        public static bool IsRecording(string device) => _on;
        public static int GetPosition(string device) => (int)(Time.time * 16000) % 16000;
    }
    public sealed class AudioListener : Component { public static float volume { get; set; } }
    public sealed class AudioSource : Component
    {
        internal static readonly Dictionary<string, int> Played = new Dictionary<string, int>();
        public bool mute { get; set; } public int timeSamples { get; set; } public AudioClip clip { get; set; } public float volume { get; set; } public float pitch { get; set; } public float spatialBlend { get; set; } public float minDistance { get; set; } public float maxDistance { get; set; } public float dopplerLevel { get; set; } public bool loop { get; set; } public bool playOnAwake { get; set; } public int priority { get; set; } public AudioRolloffMode rolloffMode { get; set; }
        /// <summary>Told about every sound that starts, so a film can have them too.</summary>
        public static Action<AudioSource> Heard;
        public void Play() { Heard?.Invoke(this); if (clip == null) Debug.LogWarning("PlayOneShot was called with a null AudioClip."); else Played[clip.name] = Played.TryGetValue(clip.name, out int n) ? n + 1 : 1; }
        public void Stop() { }
    }

    // ---------------------------------------------------------------- the rest

    public static class Time { public static float time, unscaledTime, unscaledDeltaTime; }
    public static class Application { public const string version = "1.0", buildGUID = "7c41e09b", identifier = "com.zurbax.game"; public const bool isEditor = false; public static string dataPath => Path.Combine(persistentDataPath, "Data"); public static bool isMobilePlatform => Preview.Loop.Quest; public static string persistentDataPath; public static int targetFrameRate { get; set; } = -1; }
    public static class QualitySettings { public static int vSyncCount { set { } } }
    public struct RefreshRate { public double value => 60; } public struct Resolution { public RefreshRate refreshRateRatio => default; } public static class Screen { public static Resolution currentResolution => default; }
    public struct FrameTiming { public double cpuMainThreadFrameTime, gpuFrameTime; } public static class FrameTimingManager { public static void CaptureFrameTimings() { } public static uint GetLatestTimings(uint n, FrameTiming[] t) => 0; }
    public enum CursorLockMode { None, Locked } public static class Cursor { public static CursorLockMode lockState { get; set; } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public readonly RuntimeInitializeLoadType When; public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { When = t; } }
    public class IntegratedSubsystem { public bool running => Preview.Loop.Headset; }
    public static class SubsystemManager { public static void GetSubsystems<T>(List<T> l) where T : new() { l.Clear(); if (Preview.Loop.Headset) l.Add(new T()); } }

    // ---------------------------------------------------------------- text

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow } public enum VerticalWrapMode { Truncate, Overflow }
    public struct TextGenerationSettings { public Font font; public Color color; public int fontSize; public float lineSpacing, scaleFactor; public TextAnchor textAnchor; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public bool generateOutOfBounds, updateBounds; public Vector2 generationExtents, pivot; }
    public struct UIVertex { public Vector3 position; public Vector4 uv0; }

    /// <summary>Reads letter widths out of a real .ttf. The letters themselves are drawn by the page, one per 64th of a picture side.</summary>
    public sealed class Font : Object
    {
        internal const int Grid = 10, Cell = 128, Base = 92, Left = 24;
        public static event Action<Font> textureRebuilt;
        internal static void Rebuild(Font f) => textureRebuilt?.Invoke(f);
        public int fontSize => 32; public int lineHeight { get; } public Material material { get; }
        internal readonly Dictionary<char, float> Wide = new Dictionary<char, float>(); internal readonly float Up, Down;
        internal Font(string file)
        {
            byte[] b = File.ReadAllBytes(file); int U16(int o) => b[o] << 8 | b[o + 1]; int S16(int o) => (short)U16(o); int U32(int o) => U16(o) << 16 | U16(o + 2);
            var t = new Dictionary<string, int>(); for (int i = 0; i < U16(4); i++) t[System.Text.Encoding.ASCII.GetString(b, 12 + i * 16, 4)] = U32(12 + i * 16 + 8);
            float em = U16(t["head"] + 18); Up = S16(t["hhea"] + 4) / em; Down = -S16(t["hhea"] + 6) / em; int many = U16(t["hhea"] + 34), cm = t["cmap"], sub = 0;
            for (int i = 0; i < U16(cm + 2); i++) { int o = cm + U32(cm + 4 + i * 8 + 4); if (U16(o) == 4) sub = o; }
            int seg = U16(sub + 6) / 2;
            for (int c = 32; c < 127; c++)
                for (int i = 0; i < seg; i++)
                {
                    if (U16(sub + 14 + i * 2) < c) continue; int st = U16(sub + 16 + seg * 2 + i * 2); if (st > c) break; int d = U16(sub + 16 + seg * 4 + i * 2), ro = sub + 16 + seg * 6 + i * 2, r = U16(ro);
                    int g = r == 0 ? c + d & 65535 : U16(ro + r + (c - st) * 2) + d & 65535; Wide[(char)c] = U16(t["hmtx"] + Math.Min(g, many - 1) * 4) / em; break;
                }
            lineHeight = (int)MathF.Round((Up + Down) * 32); material = new Material(new Shader { name = "Toon" }) { mainTexture = new Texture2D { name = "font:" + Path.GetFileName(file) } };
        }
        public void RequestCharactersInTexture(string s, int size) { foreach (char c in s) if (!Wide.ContainsKey(c)) Debug.LogWarning("no letter '" + c + "' in " + material.mainTexture.name); }
    }

    public sealed class TextGenerator
    {
        private readonly List<UIVertex> _v = new List<UIVertex>();
        public TextGenerator(int size) { }
        public void Invalidate() { }
        public void GetVertices(List<UIVertex> l) { l.Clear(); l.AddRange(_v); }
        public bool Populate(string s, TextGenerationSettings g)
        {
            _v.Clear(); Font f = g.font; float em = g.fontSize, high = (f.Up + f.Down) * em * g.lineSpacing; float W(char c) => (f.Wide.TryGetValue(c, out float w) ? w : 0.5f) * em;
            var lines = new List<string>();
            foreach (string para in s.Split('\n'))
            {
                string line = ""; float wide = 0;
                foreach (string word in para.Split(' '))
                {
                    float w = word.Sum(W); if (line != "" && wide + W(' ') + w > g.generationExtents.x + 0.01f) { lines.Add(line); line = word; wide = w; } else { wide += (line == "" ? 0 : W(' ')) + w; line = line == "" ? word : line + " " + word; }
                }
                if (wide > g.generationExtents.x * 1.02f) Preview.Loop.TooWide.Add(line); lines.Add(line);
            }
            float all = high * (lines.Count - 1) + (f.Up + f.Down) * em; if (all > g.generationExtents.y * 1.05f) Preview.Loop.TooTall.Add(s.Replace('\n', '/'));
            float y = all / 2 - f.Up * em; int side = (int)g.textAnchor % 3;
            foreach (string l in lines)
            {
                float w = l.Sum(W), x = side == 0 ? -g.generationExtents.x / 2 : side == 2 ? g.generationExtents.x / 2 - w : -w / 2;
                foreach (char c in l)
                {
                    if (c != ' ')
                    {
                        int i = c - 32; float k = em / 72f, x0 = x - Font.Left * k, y0 = y - (Font.Cell - Font.Base) * k, z = Font.Cell * k, u = i % Font.Grid / (float)Font.Grid, v = 1 - (i / Font.Grid + 1) / (float)Font.Grid, q = 1f / Font.Grid;
                        void P(float px, float py, float pu, float pv) => _v.Add(new UIVertex { position = new Vector3(px, py, 0), uv0 = new Vector4(pu, pv, 0, 0) });
                        P(x0, y0 + z, u, v + q); P(x0 + z, y0 + z, u + q, v + q); P(x0 + z, y0, u + q, v); P(x0, y0, u, v);
                    }
                    x += W(c);
                }
                y -= high;
            }
            return true;
        }
    }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 } public enum ShadowCastingMode { Off, On } public enum LightProbeUsage { Off } public enum ReflectionProbeUsage { Off } public enum CullMode { Off, Front, Back }
    public enum BlendMode { Zero = 0, One = 1, SrcAlpha = 5, OneMinusSrcAlpha = 10 } public enum CompareFunction { Disabled, Never, Less, Equal, LessEqual, Greater, NotEqual, GreaterEqual, Always }
}

namespace UnityEngine.Rendering { public class RenderPipelineAsset : Object { } public static class GraphicsSettings { public static RenderPipelineAsset currentRenderPipeline { get; } = new Universal.UniversalRenderPipelineAsset(); } }
namespace UnityEngine.Rendering.Universal { public sealed class UniversalRenderPipelineAsset : RenderPipelineAsset { public float renderScale { get; set; } = 1; public int msaaSampleCount { get; set; } = 4; } }

namespace UnityEngine.XR
{
    public enum TrackingOriginModeFlags { Unknown = 0, Device = 1, Floor = 2 }
    public sealed class XRDisplaySubsystem : IntegratedSubsystem { public float foveatedRenderingLevel { set { } } public bool TryGetDisplayRefreshRate(out float hz) { hz = 72; return true; } }
    public sealed class XRInputSubsystem : IntegratedSubsystem { public event Action<XRInputSubsystem> trackingOriginUpdated; public bool TrySetTrackingOriginMode(TrackingOriginModeFlags f) => true; }
}

namespace UnityEngine.InputSystem.LowLevel { [Flags] public enum InputUpdateType { None = 0, Dynamic = 1, BeforeRender = 4 } public static class InputState { public static InputUpdateType currentUpdateType { get; internal set; } } }
namespace UnityEngine.InputSystem.Utilities { public struct InternedString { } }
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { internal bool Down, Was; public bool isPressed => Down; public bool wasPressedThisFrame => Down && !Was; } public sealed class KeyControl : ButtonControl { }
    public sealed class DeltaControl { internal Vector2 V; public Vector2 ReadValue() => V; }
}
namespace UnityEngine.InputSystem.XR { public class XRController { } public class XRControllerWithRumble : XRController { internal static int Buzzes; public void SendImpulse(float a, float s) => Buzzes++; } }
namespace UnityEngine.InputSystem
{
    using Controls;
    public enum InputActionType { Value, Button, PassThrough }
    public sealed class InputAction : IDisposable
    {
        internal string Path; private readonly InputActionType _type;
        public InputAction(string name = null, InputActionType type = default, string binding = null, string interactions = null, string processors = null, string expectedControlType = null) { _type = type; }
        public void Enable() { } public void Dispose() { }
        public T ReadValue<T>() where T : struct => Preview.Loop.Device.TryGetValue(Path, out object o) ? (T)o : default;
        public bool IsPressed() => Preview.Loop.Device.TryGetValue(Path, out object o) && (bool)o;
    }
    public static class InputActionSetupExtensions { public struct BindingSyntax { } public static BindingSyntax AddBinding(this InputAction a, string path, string interactions = null, string processors = null, string groups = null) { a.Path = path; return default; } }
    public static class CommonUsages { public static Utilities.InternedString LeftHand, RightHand; }
    public static class InputSystem { public static event Action onAfterUpdate; internal static void After() => onAfterUpdate?.Invoke(); public static T GetDevice<T>(Utilities.InternedString s) where T : XR.XRController => (T)(XR.XRController)new XR.XRControllerWithRumble(); }
    public class Pointer { public DeltaControl delta { get; } = new DeltaControl(); }
    public sealed class Mouse : Pointer { public static Mouse current { get; internal set; } = new Mouse(); public ButtonControl leftButton { get; } = new ButtonControl(); }
    public sealed class Keyboard
    {
        public static Keyboard current { get; internal set; } = new Keyboard(); private readonly Dictionary<char, KeyControl> _k = new Dictionary<char, KeyControl>(); internal KeyControl K(char c) { if (!_k.TryGetValue(c, out KeyControl k)) _k[c] = k = new KeyControl(); return k; } internal IEnumerable<KeyControl> All => _k.Values;
        public KeyControl aKey => K('a'); public KeyControl dKey => K('d'); public KeyControl fKey => K('f'); public KeyControl f3Key => K('3'); public KeyControl f8Key => K('8'); public KeyControl sKey => K('s'); public KeyControl mKey => K('m'); public KeyControl tKey => K('t'); public KeyControl wKey => K('w'); public KeyControl spaceKey => K(' '); public KeyControl leftShiftKey => K('^'); public KeyControl escapeKey => K('!'); public KeyControl backspaceKey => K('<');
    }
}
