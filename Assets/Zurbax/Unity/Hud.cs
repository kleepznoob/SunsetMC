using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;
using N2 = System.Numerics.Vector2;

namespace Zurbax.View
{
    /// <summary>
    /// The timer and messages float ahead and drift after your gaze. Health, stamina and scrap sit on your wrist,
    /// and move to the other wrist when you lose that arm. Also the fade, the comfort tunnel and blood in your eyes.
    /// </summary>
    public sealed class Hud
    {
        private readonly Transform _ahead, _wrist;
        private readonly Letters _timer, _line, _banner, _big, _scrap, _help;
        private readonly Mesh _bars = new Mesh();
        private readonly MeshData _d = new MeshData();
        private readonly GameObject _black, _tunnel, _lens;
        private readonly Material _blackMat, _tunnelMat, _lensMat;
        private Quaternion _gaze = Quaternion.identity;
        private float _hurt, _tunnelNow, _bigFor, _shownHp = -1, _shownStamina = -1;

        public Hud()
        {
            _ahead = new GameObject("Messages").transform; _wrist = new GameObject("Wrist").transform; Object.DontDestroyOnLoad(_ahead.gameObject); Object.DontDestroyOnLoad(_wrist.gameObject);
            Letters At(Transform p, float x, float y, float z) { var l = new Letters(p, true); l.Object.transform.localPosition = new Vector3(x, y, z); return l; }
            _timer = At(_ahead, 0, 0.56f, 1.5f); _line = At(_ahead, 0, 0.455f, 1.5f); _banner = At(_ahead, 0, 0.2f, 1.5f); _big = At(_ahead, 0, 0.02f, 1.5f); _help = At(_ahead, 0, -0.8f, 1.5f);
            Material plain = Art.NewFlat(null, Art.Look.Over, false); plain.renderQueue = 4005; Art.Object("Bars", _wrist, _bars, plain);
            _scrap = At(_wrist, 0, -0.045f, -0.002f);

            _blackMat = Art.NewFlat(null, Art.Look.Over, false); _blackMat.renderQueue = 4100; _black = Art.Object("Fade", null, Art.Dome(0.2f), _blackMat);
            _tunnelMat = Art.NewFlat(null, Art.Look.Over, false); _tunnelMat.renderQueue = 3990; _tunnel = Art.Object("Tunnel", null, Tunnel(), _tunnelMat);
            _lensMat = Art.NewFlat(Art.Picture("Art/blood"), Art.Look.Over, false); _lensMat.renderQueue = 3995; _lens = Art.Object("Blood in eyes", null, Lens(), _lensMat);
            foreach (GameObject o in new[] { _black, _tunnel, _lens }) Object.DontDestroyOnLoad(o);
        }

        /// <summary>A dark ring that is clear in the middle.</summary>
        private static Mesh Tunnel()
        {
            var p = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); float[] r = { 0.32f, 0.62f, 3.2f }; byte[] a = { 0, 255, 255 }; const int n = 40;
            for (int k = 0; k < 3; k++) for (int i = 0; i < n; i++) { float w = i * Mathf.PI * 2 / n; p.Add(new Vector3(Mathf.Cos(w) * r[k], Mathf.Sin(w) * r[k], 0.5f)); c.Add(new Color32(6, 5, 8, a[k])); }
            for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++) { int o = k * n + i, q = k * n + (i + 1) % n; t.Add(o); t.Add(o + n); t.Add(q + n); t.Add(o); t.Add(q + n); t.Add(q); }
            var m = new Mesh(); m.SetVertices(p); m.SetColors(c); m.SetUVs(0, new Vector2[p.Count]); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        /// <summary>Splats around the edge of your sight, never over the middle of it.</summary>
        private static Mesh Lens()
        {
            var p = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color32>(); var t = new List<int>();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f + 0.3f, r = 0.36f + 0.07f * (i % 3), s = 0.13f + 0.05f * (i % 2); var at = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.85f, 0.5f); int o = p.Count, cell = i % 6;
                Vector3 x = new Vector3(Mathf.Cos(a * 3), Mathf.Sin(a * 3), 0) * s, y = new Vector3(-Mathf.Sin(a * 3), Mathf.Cos(a * 3), 0) * s; float u0 = cell % 4 * 0.25f, v0 = 0.75f - cell / 4 * 0.25f;
                p.Add(at - x - y); p.Add(at - x + y); p.Add(at + x + y); p.Add(at + x - y); u.Add(new Vector2(u0, v0)); u.Add(new Vector2(u0, v0 + 0.25f)); u.Add(new Vector2(u0 + 0.25f, v0 + 0.25f)); u.Add(new Vector2(u0 + 0.25f, v0));
                for (int k = 0; k < 4; k++) c.Add(new Color32(200, 190, 190, 255)); t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
            }
            var m = new Mesh(); m.SetVertices(p); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        public void Hurt(float power) => _hurt = Mathf.Max(_hurt, 0.35f + 0.65f * Mathf.Clamp01(power));
        public void Big(string text, float seconds, int color) { _big.Set(text, 0.26f, color, true, true, 3f); _bigFor = seconds; }

        private static void Show(GameObject o, bool on) { if (o.activeSelf != on) o.SetActive(on); }

        public void Tick(Core.Game g, Rig rig, float dt, string story)
        {
            Sim s = g.Sim; Ape me = s.Me; Transform eye = rig.Eye; bool stage = g.Phase == Phase.Stage;
            _gaze = Quaternion.Slerp(_gaze, Quaternion.LookRotation(eye.forward, Vector3.up), 1 - Mathf.Exp(-dt * (rig.Vr ? 5f : 60f)));
            _ahead.SetPositionAndRotation(eye.position, _gaze); Show(_ahead.gameObject, !g.OwnerOpen);

            // The clock.
            string clock = "", line = ""; int color = 0xFFFFFF;
            if (g.GongTime >= 0) { clock = Core.Game.Clock(g.GongTime); line = "GONG " + (g.GongNext == 0 ? "1. LAST ONE" : (g.GongNext + 1).ToString()); color = 0xFFD80F; }
            if (stage)
            {
                if (g.Mode == Mode.LastLap) { clock = Core.Game.Clock(s.Clock); line = "LAP " + Mathf.Min(Sim.LapsToWin, s.Lap) + " OF " + Sim.LapsToWin; }
                else if (s.Mods.HideTimer) clock = "??:??";
                else if (s.Timer <= 0) { clock = "RUN"; color = Time.time % 0.4f < 0.2f ? 0xFF3B30 : 0xFFFFFF; }
                else { clock = Core.Game.Clock(s.Timer); if (s.Timer < 15) color = 0xFF5A46; }
                if (g.Mode == Mode.DiveRun) line = "STAGE " + g.Round + "   SPARES " + s.Spares;
                else if (g.Mode == Mode.Hunt) line = me.IsBeast ? "CATCH THEM" : "REACH THE HATCH";
                else if (g.Mode == Mode.Daily) line = "DAILY DIVE";
                else if (g.Mode == Mode.Monster && !me.IsBeast) { int done = 0; foreach (Machine m in s.Machines) if (m.Fixed) done++; line = "FIXED " + done + " OF " + s.Machines.Count + "     " + s.Alive + " LEFT"; }
                else if (g.Mode == Mode.Monster) line = s.Alive + " LEFT     " + Looks.PowerNames[Mathf.Max(0, me.Monster)] + (s.PowerIn > 0 ? " IN " + Mathf.CeilToInt(s.PowerIn) : " READY");
            }
            else if (g.VoteClock > 0 && !Reading(g, eye)) { clock = Mathf.CeilToInt(g.VoteClock).ToString(); line = g.Phase == Phase.Shop ? "SHOP CLOSES" : "VOTE CLOSES"; }
            _timer.Set(clock, 0.13f, color, true, true, 2f); _line.Set(line, 0.05f, 0xFFFFFF, true, true, 2f);

            string say = g.BannerTime > 0 ? g.Banner : ""; if (stage && !me.Alive) say = Core.Game.Why(me.LastHurt);
            _banner.Set(say, 0.075f, me.Alive ? 0xFFE45C : 0xFF5A46, true, true, 1.7f);
            _bigFor -= dt; if (_bigFor <= 0) _big.Set("", 0.26f, 0xFFFFFF, true, true, 3f);
            _help.Set(story != "" ? story : rig.Leaving > 0.1f && g.Phase != Phase.Lobby ? "HOLD TO LEAVE" : rig.Vr || Time.time > 14f ? "" : "WASD + SPACE push   SHIFT hard push   MOUSE look   CLICK dive / touch   F grab and rip   T watch a demo", 0.045f, 0xFFFFFF, false, true, 1.9f);

            // The wrist.
            bool leftWrist = me.LeftArm || !me.RightArm; Vector3 hand = Art.V(leftWrist ? me.HandL : me.HandR);
            if (rig.Vr)
            {
                Quaternion hr = rig.HandRot[leftWrist ? 0 : 1]; Vector3 at = hand - hr * Vector3.forward * 0.1f + Vector3.up * 0.09f;
                _wrist.SetPositionAndRotation(at, Quaternion.LookRotation(at - eye.position)); _wrist.localScale = Vector3.one;
            }
            else { _wrist.SetPositionAndRotation(eye.TransformPoint(new Vector3(-0.72f, -0.36f, 0.8f)), eye.rotation); _wrist.localScale = Vector3.one * 1.4f; }
            Show(_wrist.gameObject, me.Alive || !stage);
            float hp = Mathf.Clamp01(me.Hp / Mathf.Max(1, s.Mods.Hp)), st = Mathf.Clamp01(me.Stamina / Mathf.Max(1, s.Mods.Stamina));
            if (Mathf.Abs(hp - _shownHp) > 0.004f || Mathf.Abs(st - _shownStamina) > 0.004f)
            {
                _shownHp = hp; _shownStamina = st; _d.Clear();
                Bar(0.012f, 0.026f, hp, hp < 0.4f ? 0xFF3B30 : 0x5DDB4A); Bar(-0.014f, 0.014f, st, 0x3FB8FF); Art.Fill(_bars, _d);
            }
            _scrap.Set((stage || g.Phase == Phase.Shop ? s.Scrap : g.Me.Scrap) + " SCRAP", 0.024f, 0xFFC21A, true, true, 0.4f);

            // What covers the eyes.
            _hurt = Mathf.Max(0, _hurt - dt * 2.2f); float red = _hurt * 0.45f, dark = Mathf.Clamp01(Mathf.Max(g.Fade, s.Digging > 0 ? 0.97f : 0));
            // Bulby's flash: white at once, then slowly the world again.
            float white = 0.97f * Mathf.SmoothStep(0, 1, s.Blind / 1.7f); if (white > dark && white > red) { dark = red = 0; } else white = 0;
            _black.transform.position = eye.position; _blackMat.color = white > 0 ? new Color(1, 0.98f, 0.92f, white) : dark > red ? new Color(0, 0, 0, dark) : new Color(0.55f, 0, 0.02f, red); Show(_black, white > 0.004f || dark > 0.004f || red > 0.004f);
            float want = !g.Me.Vignette || !rig.Vr ? 0 : Mathf.Max(rig.Turned > 0 ? 0.75f : 0, Mathf.InverseLerp(7f, 15f, me.Vel.Length()) * 0.7f);
            _tunnelNow = Mathf.MoveTowards(_tunnelNow, want, dt * 5f); _tunnel.transform.SetPositionAndRotation(eye.position, eye.rotation); _tunnelMat.color = new Color(1, 1, 1, _tunnelNow); Show(_tunnel, _tunnelNow > 0.01f);
            float lens = g.Gore.Style == 0 ? Mathf.Clamp01(g.Gore.Lens) : 0; _lens.transform.SetPositionAndRotation(eye.position, eye.rotation); _lensMat.color = new Color(1, 1, 1, lens * 0.85f); Show(_lens, lens > 0.02f);
        }

        /// <summary>The signs show the same clock, so it only floats in front of you while you are not looking at a board.</summary>
        private static bool Reading(Core.Game g, Transform eye)
        {
            Vector3 at = eye.position, f = eye.forward;
            for (int i = 0; i < g.Pads.Count; i++)
            {
                Pad p = g.Pads[i]; Vector3 to = Art.V(p.Pos) - at; float d = to.magnitude;
                if (d < (p.Id == "sign" ? 30f : 3.2f) && Vector3.Dot(f, to) > 0.8f * d) return true;
            }
            return false;
        }

        private void Bar(float y, float h, float fill, int color)
        {
            const float w = 0.15f; Rect(-w / 2 - 0.004f, y - h / 2 - 0.004f, w + 0.008f, h + 0.008f, 0x100D12); Rect(-w / 2, y - h / 2, w, h, 0x3A3540); if (fill > 0.005f) Rect(-w / 2, y - h / 2, w * fill, h, color);
        }

        private void Rect(float x, float y, float w, float h, int color)
        {
            var c = MeshData.Rgb(color); int o = _d.Vert(new System.Numerics.Vector3(x, y, 0), c, N2.Zero); _d.Vert(new System.Numerics.Vector3(x, y + h, 0), c, N2.Zero); _d.Vert(new System.Numerics.Vector3(x + w, y + h, 0), c, N2.Zero); _d.Vert(new System.Numerics.Vector3(x + w, y, 0), c, N2.Zero);
            _d.Quad(o, o + 1, o + 2, o + 3);
        }
    }
}
