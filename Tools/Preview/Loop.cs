using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Zurbax.Core;
using Zurbax.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Preview
{
    /// <summary>Unity's frame loop, a camera that writes scenes to disk, and the fake keyboard and headset.</summary>
    public static class Loop
    {
        public static bool Headset, Quest;
        public static readonly Dictionary<string, object> Device = new Dictionary<string, object>();
        public static readonly HashSet<string> TooWide = new HashSet<string>(), TooTall = new HashSet<string>();
        private static readonly List<MonoBehaviour> Scripts = new List<MonoBehaviour>(), New = new List<MonoBehaviour>();
        private static readonly Dictionary<string, string> Shaders = new Dictionary<string, string>();
        private static readonly Dictionary<(Type, string), MethodInfo> Calls = new Dictionary<(Type, string), MethodInfo>();
        public static string Repo, Out;
        public static GameRoot Root;
        public static float Dt = 1 / 72f;
        public static long Frames, Bytes, Worst, Calm, CalmBytes; public static double Ms, WorstMs;

        public static string ShaderText(string n) { if (!Shaders.TryGetValue(n, out string s)) Shaders[n] = s = File.ReadAllText(Path.Combine(UnityEngine.Resources.Root, "Shaders", n + ".shader")); return s; }
        public static void Added(Component c) { if (c is MonoBehaviour m) { Call(m, "Awake"); New.Add(m); } }

        private static void Call(MonoBehaviour m, string what)
        {
            if (!Calls.TryGetValue((m.GetType(), what), out MethodInfo f)) Calls[(m.GetType(), what)] = f = m.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f == null) return;
            try { f.Invoke(m, null); } catch (TargetInvocationException e) { Debug.LogException(e.InnerException); }
        }

        /// <summary>Starts the game, and waits for it to load unless told to look at that.</summary>
        public static void Boot(string save, bool wait = true)
        {
            Application.persistentDataPath = Path.Combine(Out, "save"); Directory.CreateDirectory(Application.persistentDataPath);
            string f = Path.Combine(Application.persistentDataPath, "zurbax.txt"); if (save == null) File.Delete(f); else File.WriteAllText(f, save);
            foreach (GameObject g in GameObject.All.ToArray()) if (g.transform.Parent is null) Object.Destroy(g);
            foreach (MonoBehaviour m in Scripts) Call(m, "OnDestroy"); Object.Bury(); Scripts.Clear(); New.Clear(); Device.Clear(); Cursor.lockState = CursorLockMode.None;
            foreach (RuntimeInitializeLoadType when in new[] { RuntimeInitializeLoadType.SubsystemRegistration, RuntimeInitializeLoadType.AfterSceneLoad })
                foreach (Type t in typeof(GameRoot).Assembly.GetTypes())
                    foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
                        if (m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>()?.When == when) m.Invoke(null, null);
            Root = Object.FindFirstObjectByType<GameRoot>();
            for (int i = 0; wait && i < 72 * 20 && (!Field<bool>("_ready") || Field<BootView>("_boot") != null); i++) Frame();
        }

        public static T Field<T>(string n) => (T)typeof(GameRoot).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root);
        public static Zurbax.Core.Game Now => Field<Zurbax.Core.Game>("_game");
        public static Rig Rig => Field<Rig>("_rig");

        /// <summary>
        /// Everything here plays many times faster than real time, which is just what the anti-cheat's clock check is
        /// there to catch. So it gets a fresh clock every frame, unless a scenario plays at true speed.
        /// </summary>
        public static bool TrueSpeed;
        private static readonly FieldInfo Watch = typeof(Zurbax.Core.Game).GetField("_clock", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>Runs one frame the way Unity does.</summary>
        public static void Frame()
        {
            Time.unscaledDeltaTime = Dt; Time.time += Dt; Time.unscaledTime = Time.time;
            Scripts.AddRange(New); New.Clear();
            if (!TrueSpeed && Root != null && Now != null) Watch.SetValue(Now, new ClockWatch());
            long b = GC.GetAllocatedBytesForCurrentThread(); long t = Stopwatch.GetTimestamp();
            foreach (MonoBehaviour m in Scripts) Call(m, "Update");
            foreach (MonoBehaviour m in Scripts) Call(m, "LateUpdate");
            InputState.currentUpdateType = InputUpdateType.BeforeRender; InputSystem.After(); InputState.currentUpdateType = InputUpdateType.Dynamic;
            double ms = (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency; b = GC.GetAllocatedBytesForCurrentThread() - b;
            Frames++; Bytes += b; if (b < 500_000) { Calm++; CalmBytes += b; } Worst = Math.Max(Worst, b); Ms += ms; WorstMs = Math.Max(WorstMs, ms);
            Tell(ms, b); Object.Bury();
            foreach (var k in Keyboard.current.All) k.Was = k.Down; Mouse.current.leftButton.Was = Mouse.current.leftButton.Down; Mouse.current.delta.V = default;
        }

        /// <summary>Prints every slow frame, and which meshes were made in it.</summary>
        public static double Slow = 1e9;
        private static void Tell(double ms, long b) { if (ms > Slow) Console.WriteLine($"SLOW {Time.time,6:0.0}s {Now?.Phase} {ms,6:0.0} ms, {b / 1024} KB: " + string.Join(", ", Mesh.New.GroupBy(n => n).Select(g => g.Count() + " x " + g.Key).Take(9))); Mesh.New.Clear(); }

        /// <summary>Everything switched on right now, seen or not: how much there is to draw and to bend.</summary>
        public static void Weigh(string name)
        {
            long bent = 0, still = 0, bentTris = 0, stillTris = 0; int bends = 0, stills = 0; var by = new Dictionary<string, long>();
            foreach (GameObject g in GameObject.All) if (g.activeInHierarchy) foreach (Component c in g.Parts) if (c is Renderer r && r.enabled)
            {
                Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : g.GetComponent<MeshFilter>()?.sharedMesh; if (m == null || m.V.Length == 0) continue; long t = m.T.Sum(x => (long)x.Length) / 3;
                if (r is SkinnedMeshRenderer) { bent += m.V.Length; bentTris += t; bends++; } else { still += m.V.Length; stillTris += t; stills++; }
                string n = g.name.Split(' ')[0]; by.TryGetValue(n, out long had); by[n] = had + m.V.Length;
            }
            Console.WriteLine($"WEIGHT {name,-14} {bends} bent with {bent / 1000}k corners, {bentTris / 1000}k triangles; {stills} still with {still / 1000}k corners, {stillTris / 1000}k triangles.  " + string.Join(", ", by.OrderByDescending(k => k.Value).Take(9).Select(k => k.Key + " " + k.Value / 1000 + "k")));
        }

        /// <summary>Times this many seconds of play and prints the middle, the slow end and the rubbish left behind.</summary>
        public static void Cost(string name, float seconds)
        {
            int n = (int)(seconds / Dt); var ms = new double[n]; long junk = Bytes, sent = Mesh.Sent; int fills = Mesh.Fills; for (int i = 0; i < n; i++) { double was = Ms; Frame(); ms[i] = Ms - was; }
            Array.Sort(ms); Shot("cost"); Weigh(name); Console.WriteLine($"COST {name,-14} apes {Now.Sim.Apes.Count}  half of the frames under {ms[n / 2]:0.00} ms, 95% under {ms[n * 95 / 100]:0.00}, worst {ms[n - 1]:0.0}   {(Bytes - junk) / n / 1024.0:0.0} KB rubbish   {(Mesh.Fills - fills) / (double)n:0.0} meshes and {(Mesh.Sent - sent) / n / 1024.0:0} KB sent   {LastDraws} draws, {LastTris / 1000}k triangles");
        }

        /// <summary>Who allocates: each part of the client on its own, many times over.</summary>
        public static void Who()
        {
            var g = Now; var fx = Field<Fx>("_fx"); var apes = Field<List<ApeView>>("_apes"); Vector3 eye = Rig.Eye.position; const float dt = 0.0001f; bool blood = true;
            var map = Field<MapView>("_map"); var foes = Field<FoeView>("_foes"); var gibs = Field<GibView>("_gibs"); var gore = Field<GoreView>("_gore"); var pads = Field<PadView>("_pads"); var hud = Field<Hud>("_hud"); var sfx = Field<Sfx>("_sfx");
            void One(string name, Action a) { a(); a(); long b = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 100; i++) a(); Console.WriteLine($"      {name}: {(GC.GetAllocatedBytesForCurrentThread() - b) / 100} bytes a frame"); }
            Zurbax.Core.PlayerInput input = default; One("read", () => input = Rig.Read(g, dt)); One("step", () => g.Step(input, dt)); One("follow", () => Rig.Follow());
            One("fx", () => { fx.Begin(Rig.Eye, dt); fx.End(); }); One("map", () => { fx.Begin(Rig.Eye, dt); map.Tick(eye, fx); }); One("foes", () => foes.Tick(g.Sim, eye, fx, dt, blood));
            One("apes", () => { foreach (ApeView a in apes) a.Tick(Rig, g.Sim, fx, dt, blood); }); { var h = g.Sim.Me.Head; One("cast", () => g.Sim.World.SphereCast(h, h + Zurbax.Core.M.Down * 14f, 0.1f, out _)); var pose = new Zurbax.Core.ApePose(); One("solve", () => pose.Solve(h, System.Numerics.Quaternion.Identity, h, h, null, null, default, dt)); var o = new GameObject("x").transform; var par = new GameObject("y").transform; o.SetParent(par, false); One("transform", () => o.SetPositionAndRotation(eye, Quaternion.identity)); var tag = new Letters(null); One("tag", () => tag.Set("abc  " + 5, 0.1f, 0xFFFFFF, true, true, 3f)); }
            One("gibs", () => gibs.Tick(g.Sim, fx, blood)); One("gore", () => gore.Tick(g.Gore, eye)); One("pads", () => pads.Tick()); One("hud", () => hud.Tick(g, Rig, dt, "")); One("sfx", () => sfx.Tick(g, dt)); One("tidy", Letters.Tidy);
        }

        public static void Run(float seconds, Func<bool> until = null) { int n = (int)(seconds / Dt); for (int i = 0; i < n && !(until != null && until()); i++) Frame(); }
        public static void Key(char c, bool down) => Keyboard.current.K(c).Down = down;
        public static void Tap(char c) { Key(c, true); Frame(); Key(c, false); Frame(); }
        public static void Button(bool down) => Mouse.current.leftButton.Down = down;
        public static void Click() { Button(true); Frame(); Button(false); Frame(); }

        // ---------------------------------------------------------------- pictures

        private static readonly List<object> Drawn = new List<object>();
        public static int LastDraws, LastTris;
        /// <summary>Set to draw nothing but one ape, with nothing behind it. That is how icons are made.</summary>
        public static GameObject Only;

        /// <summary>Writes everything the camera sees as a list of draws. With a place to look from, the player's eyes stay where they are.</summary>
        public static void Shot(string name, Vector3? from = null, Vector3? to = null, float fov = 0, string hide = "", float roll = 0)
        {
            // The enemies are flat and face whoever looks, so they have to know who that is.
            if (from.HasValue && Now != null && Now.Sim.Enemies.Count > 0) { Fx fx = Field<Fx>("_fx"); Field<FoeView>("_foes").Tick(Now.Sim, from.Value, fx, 0, true); }
            Rig rig = Rig; Camera cam = rig.Cam; Vector3 eye = from ?? rig.Eye.position; Quaternion q = from.HasValue ? Quaternion.LookRotation(to.Value - from.Value) : rig.Eye.rotation; if (fov <= 0) fov = cam.fieldOfView; if (roll != 0) q *= Quaternion.Euler(0, 0, roll);
            using var bin = new BinaryWriter(File.Create(Path.Combine(Out, name + ".bin"))); var js = new StringBuilder(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            string N(float f) => f.ToString("R", inv); string V(Vector3 v) => N(v.x) + "," + N(v.y) + "," + N(v.z);
            js.Append("{\"clear\":" + (Only != null ? "true" : "false") + ",\"eye\":[" + V(eye) + "],\"rot\":[" + N(q.x) + "," + N(q.y) + "," + N(q.z) + "," + N(q.w) + "],\"fov\":" + N(fov) + ",\"near\":" + N(cam.nearClipPlane) + ",\"far\":" + N(cam.farClipPlane) + ",\"time\":" + N(Time.time) + ",\"back\":[" + N(cam.backgroundColor.r) + "," + N(cam.backgroundColor.g) + "," + N(cam.backgroundColor.b) + "],\"fog\":[");
            Shader.Globals.TryGetValue("_RipFogColor", out Vector4 fc); Shader.Globals.TryGetValue("_RipFogRange", out Vector4 fr); js.Append(N(fc.x) + "," + N(fc.y) + "," + N(fc.z) + "," + N(fr.x) + "," + N(fr.y) + "]");
            foreach (string g in new[] { "Dark", "Torch", "TorchWay", "Fire" }) { Shader.Globals.TryGetValue("_Rip" + g, out Vector4 x); js.Append(",\"" + g + "\":[" + N(x.x) + "," + N(x.y) + "," + N(x.z) + "," + N(x.w) + "]"); }
            js.Append(",\"draws\":[");
            // The sky and the sea go where the player is, so for this picture that is here.
            if (from.HasValue && Now != null) Field<MapView>("_map").Tick(eye, Field<Fx>("_fx"));

            Quaternion back = new Quaternion(-q.x, -q.y, -q.z, q.w); float ty = Mathf.Sin(fov * 0.5f * Mathf.Deg2Rad) / Mathf.Cos(fov * 0.5f * Mathf.Deg2Rad), tx = ty * 1.78f;
            bool Seen(Bounds b, Matrix4x4 m)
            {
                int l = 0, r = 0, d = 0, u = 0, n = 0, f = 0;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = back * (m.Point(b.center + new Vector3((i & 1) == 0 ? -b.extents.x : b.extents.x, (i & 2) == 0 ? -b.extents.y : b.extents.y, (i & 4) == 0 ? -b.extents.z : b.extents.z)) - eye);
                    if (p.x < -p.z * tx) l++; if (p.x > p.z * tx) r++; if (p.y < -p.z * ty) d++; if (p.y > p.z * ty) u++; if (p.z < cam.nearClipPlane) n++; if (p.z > cam.farClipPlane) f++;
                }
                return l < 8 && r < 8 && d < 8 && u < 8 && n < 8 && f < 8;
            }

            var meshes = new Dictionary<Mesh, string>(); var draws = new List<(int q, float d, string s)>(); int tris = 0; long at = 0;
            string Put(Mesh m, Vector3[] v, Vector3[] no)
            {
                string s = "\"v\":" + at + ",\"n\":" + v.Length; bool lit = no.Length == v.Length;
                for (int i = 0; i < v.Length; i++)
                {
                    bin.Write(v[i].x); bin.Write(v[i].y); bin.Write(v[i].z); Vector3 k = lit ? no[i] : Vector3.up; bin.Write(k.x); bin.Write(k.y); bin.Write(k.z);
                    Vector2 u = m.U.Length > 0 ? m.U[i] : default; bin.Write(u.x); bin.Write(u.y); Color32 c = m.C.Length > 0 ? m.C[i] : new Color32(255, 255, 255, 255); bin.Write(c.r); bin.Write(c.g); bin.Write(c.b); bin.Write(c.a);
                }
                at += v.Length * 36L; return s;
            }
            string[] away = hide == "" ? new string[0] : hide.Split(','); bool Away(Transform t) { for (; !(t is null); t = t.Parent) if (away.Contains(t.gameObject.name)) return true; return false; }
            foreach (GameObject g in GameObject.All)
            {
                if (!g.activeInHierarchy || away.Length > 0 && Away(g.transform)) continue;
                if (Only != null) { Transform up = g.transform; while (!(up.Parent is null)) up = up.Parent; if (up.gameObject != Only) continue; }
                foreach (Component part in g.Parts)
                {
                    if (!(part is Renderer r) || !r.enabled) continue;
                    Mesh m = r is SkinnedMeshRenderer s0 ? s0.sharedMesh : g.GetComponent<MeshFilter>()?.sharedMesh; if (m == null || m.V.Length == 0) continue;
                    Matrix4x4 w = g.transform.World; Bounds box = m.bounds; string where;
                    if (r is SkinnedMeshRenderer s)
                    {
                        if (s.bones.Length != m.Bind.Length) Debug.LogError("Number of bind poses doesn't match number of bones");
                        if (!Seen(s.localBounds, s.rootBone.World)) continue; w = Matrix4x4.identity;
                        var bw = s.bones.Select((t, i) => t.World * m.Bind[i]).ToArray(); var v = new Vector3[m.V.Length]; for (int i = 0; i < v.Length; i++) v[i] = bw[m.W[i].boneIndex0].Point(m.V[i]);
                        var no = new Vector3[m.N.Length]; for (int i = 0; i < no.Length; i++) no[i] = bw[m.W[i].boneIndex0].Dir(m.N[i]).normalized; where = Put(m, v, no); box = new Bounds(s.rootBone.position, Vector3.one);
                        // The website moves the ape by itself, so it wants to know which corner hangs on which bone, and where the bones are.
                        var runs = new List<string>(); for (int i = 0, z = 0; i <= v.Length; i++) if (i == v.Length || m.W[i].boneIndex0 != m.W[z].boneIndex0) { runs.Add("[" + m.W[z].boneIndex0 + "," + (i - z) + "]"); z = i; }
                        where += ",\"corners\":[" + string.Join(",", runs) + "],\"bones\":[" + string.Join(",", s.bones.Select(t => { Quaternion o = t.rotation; return "[" + V(t.position) + "," + N(o.x) + "," + N(o.y) + "," + N(o.z) + "," + N(o.w) + "," + V(t.localScale) + "]"; })) + "]";
                    }
                    else { if (!Seen(box, w)) continue; if (!meshes.TryGetValue(m, out where)) meshes[m] = where = Put(m, m.V, m.N); }
                    if (r.Mats.Length != m.T.Count) Debug.LogWarning(g.name + " has " + r.Mats.Length + " materials for " + m.T.Count + " submeshes");
                    for (int k = 0; k < Math.Min(r.Mats.Length, m.T.Count); k++)
                    {
                        Material a = r.Mats[k]; int[] t = m.T[k]; if (t.Length == 0) continue; if (a == null) { Debug.LogError(g.name + " is drawn with a destroyed material"); continue; } if (a.F.TryGetValue("_Cutoff", out float cut) && cut > 0 != a.Keys.Contains("ZURBAX_HOLES")) Debug.LogError(g.name + " has holes but not the shader for them, or the other way round");
                        tris += t.Length / 3; long io = at; foreach (int i in t) bin.Write(i); at += t.Length * 4L;
                        string Tex(string n) => a.Tex.TryGetValue(n, out Texture x) && x != null ? x.name : ""; Color tint = a.Tint.linear; Vector4 sc = a.Vec.TryGetValue("_Scroll", out Vector4 sv) ? sv : default;
                        draws.Add((a.renderQueue, a.renderQueue > 2500 ? -(w.Point(box.center) - eye).magnitude : (w.Point(box.center) - eye).magnitude, "{" + where + ",\"i\":" + io + ",\"c\":" + t.Length + ",\"name\":\"" + g.name.Replace("\"", "'") + "\",\"q\":" + a.renderQueue + ",\"sh\":\"" + a.S.name + "\",\"tex\":\"" + Tex("_BaseMap") + "\",\"bump\":\"" + Tex("_BumpMap") + "\",\"tint\":[" + N(tint.r) + "," + N(tint.g) + "," + N(tint.b) + "," + N(tint.a) + "],\"scroll\":[" + N(sc.x) + "," + N(sc.y) + "],\"m\":[" + V(w.X) + ",0," + V(w.Y) + ",0," + V(w.Z) + ",0," + V(w.T) + ",1],\"f\":{" + string.Join(",", a.F.Select(p => "\"" + p.Key + "\":" + N(p.Value))) + "}}"));
                    }
                }
            }
            js.Append(string.Join(",\n", draws.OrderBy(d => d.q).ThenBy(d => d.d).Select(d => d.s))); js.Append("]}"); File.WriteAllText(Path.Combine(Out, name + ".json"), js.ToString());
            LastDraws = draws.Count; LastTris = tris; Console.WriteLine($"   shot {name}: {draws.Count} draws, {tris / 1000}k triangles");
        }

        public static void Report()
        {
            Console.WriteLine($"{Frames} frames, {Ms / Frames:0.00} ms and {CalmBytes / Math.Max(1, Calm)} bytes each on average outside loading, worst {WorstMs:0.0} ms and {Worst / 1024} KB");
            foreach (string s in TooWide.Take(12)) Console.WriteLine("   text wider than its box: " + s); foreach (string s in TooTall.Take(12)) Console.WriteLine("   text taller than its box: " + s);
            foreach (string s in UnityEngine.Resources.Missing) Console.WriteLine("   not in Resources: " + s);
            foreach (KeyValuePair<string, int> p in Debug.Said) Console.WriteLine($"   {p.Value} x {p.Key.Split('\n')[0]}");
        }
    }
}
