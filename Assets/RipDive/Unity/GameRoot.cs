using System;
using System.Collections.Generic;
using System.IO;
using RipDive.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;

namespace RipDive.View
{
    /// <summary>
    /// Starts the game in any scene and runs it: read the player, step the core, show what happened. All rules live
    /// in RipDive.Core; if something here disagrees with the core, the core is right.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        private Core.Game _game;
        private Rig _rig; private MapView _map; private FoeView _foes; private PadView _pads; private GoreView _gore; private GibView _gibs; private Fx _fx; private Hud _hud; private Sfx _sfx;
        private readonly List<ApeView> _apes = new List<ApeView>();
        private int _room = -1;
        private float _saveIn = -1, _left;
        private PlayerInput _last;

        private static string SavePath => Path.Combine(Application.persistentDataPath, "ripdive.txt");
        private static int Today => (int)(DateTime.Now.Date - new DateTime(2024, 1, 1)).TotalDays;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<GameRoot>() != null) return;
            var o = new GameObject("RIPDIVE"); DontDestroyOnLoad(o); o.AddComponent<GameRoot>();
        }

        private void Awake()
        {
            MapView.Prepare();
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            QualitySettings.vSyncCount = 0;
            if (!Application.isMobilePlatform) Application.targetFrameRate = -1;

            Profile me; try { me = File.Exists(SavePath) ? Profile.Load(File.ReadAllText(SavePath)) : new Profile(); } catch (Exception e) { Debug.LogWarning("RIPDIVE: could not read the save. " + e.Message); me = new Profile(); }
            _game = new Core.Game(me, Today, (uint)Environment.TickCount | 1u);
            _rig = new Rig(); _fx = new Fx(); _map = new MapView(); _foes = new FoeView(); _pads = new PadView(); _gore = new GoreView(); _gibs = new GibView(); _hud = new Hud(); _sfx = new Sfx();
        }

        private void OnDestroy() { if (_rig != null) _rig.Free(); Save(); }
        private void OnApplicationPause(bool paused) { if (paused) Save(); }
        private void OnApplicationQuit() => Save();

        private void Save()
        {
            if (_game == null) return;
            // Written beside the old save and then swapped in, so a crash half way never costs anyone their level.
            try { string tmp = SavePath + ".new"; File.WriteAllText(tmp, _game.Me.Save()); if (File.Exists(SavePath)) File.Replace(tmp, SavePath, null); else File.Move(tmp, SavePath); }
            catch (Exception e) { Debug.LogWarning("RIPDIVE: could not save. " + e.Message); }
        }

        private void Update()
        {
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.1f);
            if (_game.Today != Today) _game.NewDay(Today);

            PlayerInput now = _rig.Read(_game, dt);
            // The core takes at most a twentieth of a second at a time. A long frame becomes a few short ones.
            int steps = Mathf.CeilToInt(dt / 0.034f);
            for (int i = 1; i <= steps; i++)
            {
                PlayerInput part = now; float k = i / (float)steps;
                if (k < 1) { part.Pose.Head = N3.Lerp(_last.Pose.Head, now.Pose.Head, k); part.Pose.Left = N3.Lerp(_last.Pose.Left, now.Pose.Left, k); part.Pose.Right = N3.Lerp(_last.Pose.Right, now.Pose.Right, k); }
                int room = _game.RoomNumber; _game.Step(part, dt / steps);
                foreach (Ev e in _game.Events) Happened(e);
                if (_game.RoomNumber != room) break;
            }
            _last = now;

            if (_rig.Leaving > 1f && _game.Phase != Phase.Lobby) { _left += dt; if (_left > 0) { _game.GoLobby(); _left = -2f; } } else _left = Mathf.Min(0, _left + dt);
            if (_game.RoomNumber != _room) Enter();
            if (_saveIn > 0 && (_saveIn -= dt) <= 0) Save();
        }

        /// <summary>Drawing happens after everything has moved.</summary>
        private void LateUpdate()
        {
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.1f); Sim s = _game.Sim;
            _rig.Follow(); Vector3 eye = _rig.Eye.position; bool blood = _game.Me.Gore == 0;
            _fx.Begin(_rig.Eye, dt); _fx.Bolts();
            _map.Tick(eye, _fx); _foes.Tick(s, eye, _fx);
            while (_apes.Count < s.Apes.Count) _apes.Add(new ApeView(s.Apes[_apes.Count]));
            foreach (ApeView a in _apes) a.Tick(_rig, s, _fx, dt, blood);
            _gibs.Tick(s, _fx, blood); _gore.Tick(_game.Gore, eye); _pads.Tick(); _hud.Tick(_game, _rig, dt); _sfx.Tick(_game, dt);
            if (s.Me.Alive && s.Me.Vel.Length() > 11f && UnityEngine.Random.value < 0.35f)
            {
                Vector3 v = Art.V(s.Me.Vel), at = eye + v * 0.35f + UnityEngine.Random.insideUnitSphere * 2.2f; _fx.Line(at, at - v.normalized * 1.4f, 0.012f, new Color(1, 1, 1, 0.5f));
            }
            _fx.End(); Letters.Tidy();
        }

        private void Enter()
        {
            _room = _game.RoomNumber;
            foreach (ApeView a in _apes) a.Free(); _apes.Clear();
            _gibs.Clear(); _foes.Clear(); _fx.Clear(); _map.Enter(_game.Sim); _pads.Enter(_game.Pads);
            _saveIn = 0.5f;
        }

        // ---------------------------------------------------------------- what things look, sound and feel like

        private static readonly string[] LandSound = Lands();
        private static string[] Lands()
        {
            var s = new string[(int)Mat.Count];
            for (int i = 0; i < s.Length; i++) s[i] = "land_hard";
            foreach (Mat m in new[] { Mat.Ground, Mat.Dirt, Mat.Leaf, Mat.Gore, Mat.Bounce }) s[(int)m] = "land_soft";
            foreach (Mat m in new[] { Mat.Metal, Mat.Hazard, Mat.Pipe, Mat.Scrap, Mat.Volt, Mat.Beacon, Mat.Sign, Mat.Yellow, Mat.Red, Mat.Blue, Mat.Dark }) s[(int)m] = "land_metal";
            foreach (Mat m in new[] { Mat.Wood, Mat.Crate, Mat.Trunk, Mat.Crumble }) s[(int)m] = "land_wood";
            return s;
        }

        private void Happened(in Ev e)
        {
            Vector3 at = Art.V(e.Pos), dir = Art.V(e.Dir); bool me = e.Ape == 0, gore = _game.Me.Gore == 0, party = _game.Me.Gore == 1; float far = (at - _rig.Eye.position).magnitude;
            void Sound(string n, float v = 1, float p = 1) => _sfx.Play(n, at, v, p, me && far < 1.5f);
            void Both(float s, float t) => _rig.BuzzBoth(s, t);
            switch (e.Kind)
            {
                case EvKind.Scrap: Sound("scrap", 0.55f, 1); _fx.Stars(at, 2, 1.5f); Both(0.12f, 0.03f); break;
                case EvKind.Bag: Sound("bag", 0.9f); _fx.Stars(at, 8, 3f); Both(0.3f, 0.08f); break;
                case EvKind.Hurt: Sound("hurt", me ? 1 : 0.6f); if (me) { _hud.Hurt(e.Power); Both(Mathf.Clamp01(0.4f + e.Power * 0.5f), 0.15f); } break;
                case EvKind.RipArm: Sound("rip"); if (party) _fx.Paper(at, 24, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.35f); } else if (far < 2) Both(0.9f, 0.2f); break;
                case EvKind.RipHead: Sound("rip_big"); if (party) _fx.Paper(at, 34, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.5f); } else if (far < 2) Both(1, 0.3f); break;
                case EvKind.RipHalf: Sound("rip_big", 1, 0.85f); if (party) _fx.Paper(at, 40, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.5f); } else if (far < 2) Both(1, 0.35f); break;
                case EvKind.Death: Sound(gore ? "death" : "stun"); if (party) _fx.Paper(at, 40, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.4f); } break;
                case EvKind.Parry: Sound("parry"); _fx.Bang(at + (me ? _rig.Eye.forward * 0.8f : Vector3.zero), 0.7f); _fx.Stars(at + (me ? _rig.Eye.forward * 0.8f : Vector3.zero), 8, 4f); if (me) { Both(1, 0.12f); _hud.Big("PARRY", 0.6f, 0xFFE45C); } break;
                case EvKind.Dive: Sound(e.Arg == 0 ? "dive" : "ability", 0.8f); _fx.Dust(at - Vector3.up * 0.3f, Vector3.up, 4, 0.3f); if (me) Both(0.5f, 0.1f); break;
                case EvKind.Launch: Sound("launch", Mathf.Clamp01(e.Power) * 0.5f); if (e.Arg == 1) { _fx.Ripple(at - Vector3.up * 0.4f, 0.7f, Color.white); Both(0.4f, 0.08f); } break;
                case EvKind.Super: Sound("super"); _fx.Dust(at - Vector3.up * 0.5f, Vector3.up, 8, 0.45f); if (me) Both(0.9f, 0.14f); break;
                case EvKind.Land:
                    Sound(LandSound[Mathf.Clamp(e.Arg, 0, LandSound.Length - 1)], 0.25f + e.Power * 0.75f); if (e.Power > 0.45f) _fx.Dust(at, Vector3.up, 3, 0.16f);
                    if (me) _rig.Buzz(dir.x < 0 ? 0 : 1, 0.15f + e.Power * 0.6f, 0.03f); break;
                case EvKind.Bounce: Sound("bounce"); _fx.Ripple(at - Vector3.up * 0.4f, 1, new Color(1, 0.6f, 0.9f)); if (me) Both(0.6f, 0.1f); break;
                case EvKind.Ring: Sound("ring"); _fx.Stars(at, 10, 5f); _fx.Ripple(at, 2, new Color(0.5f, 0.85f, 1)); if (me) Both(0.7f, 0.15f); break;
                case EvKind.Beacon: Sound("beacon"); _fx.Stars(at + Vector3.up, 14, 4f); if (me) Both(0.5f, 0.2f); break;
                case EvKind.Checkpoint: break;
                case EvKind.Fuse: Sound("fuse"); break;
                case EvKind.Boom: Sound("boom"); _fx.Bang(at, 2.4f); _fx.Smoke(at, 8, 1.3f); Both(Mathf.Clamp01(1.2f - far / 9f), 0.3f); break;
                case EvKind.Aim: Sound("aim", 0.8f); if (me) Both(0.25f, 0.06f); break;
                case EvKind.Zap: Sound("zap"); _fx.Bolt(dir, at); Both(Mathf.Clamp01(1 - far / 8f), 0.2f); break;
                case EvKind.IceShot: Sound("ice"); break;
                case EvKind.IceHit: Sound("ice_hit"); _fx.Ice(at, 8); if (me) Both(0.6f, 0.15f); break;
                case EvKind.Shove: Sound("shove"); _fx.Bang(at, 0.8f); if (me) Both(0.9f, 0.15f); break;
                case EvKind.FoeStun: Sound("stun"); _fx.Stars(at, 8, 3f); break;
                case EvKind.FoeRip: Sound("foe_rip"); _fx.Bang(at, 1.6f); _fx.Smoke(at, 5, 0.8f); if (me) Both(1, 0.3f); break;
                case EvKind.FoeJoin: _sfx.Play("foe_join", at, 0.8f, 1, true); break;
                case EvKind.Whistle: _sfx.Play("whistle", at, 1, 1, true); Both(1, 0.6f); break;
                case EvKind.NapWake: Sound("wake"); if (me) Both(0.6f, 0.3f); break;
                case EvKind.MittsUp: Sound("mitts"); if (me) Both(0.4f, 0.3f); break;
                case EvKind.Grabbed: Sound("grab"); Sound("stretch"); if (me) Both(0.8f, 0.25f); break;
                case EvKind.Freed: Sound("throw"); break;
                case EvKind.Respawn: Sound("fade_in", 0.7f); _fx.Dust(at - Vector3.up * 0.5f, Vector3.up, 6, 0.4f); break;
                case EvKind.Finish: if (me) { _sfx.Play("finish", at, 1, 1, true); _fx.Paper(_rig.Eye.position + _rig.Eye.forward, 40, Color.white); _hud.Big("MADE IT", 1.6f, 0x9CF28A); Both(0.6f, 0.3f); } else Sound("beacon", 0.4f); break;
                case EvKind.Crumble: Sound("crumble", 0.7f); _fx.Dust(at, Vector3.up, 5, 0.4f); break;
                case EvKind.Regrow: Sound("regrow"); if (me) Both(0.4f, 0.3f); _fx.Stars(at, 6, 2f); break;
                case EvKind.Grab: Sound("grab", 0.7f); _rig.Buzz(e.Arg, 0.4f, 0.05f); break;
                case EvKind.Throw: Sound("throw", 0.7f); _rig.Buzz(e.Arg, 0.3f, 0.04f); break;
                case EvKind.Recycle: Sound("recycle"); _fx.Stars(at, 8, 3f); break;
                case EvKind.Splash: Sound("splash"); _fx.Drops(at, 18); _fx.Ripple(at + Vector3.up * 0.1f, 1.6f, new Color(0.7f, 0.95f, 1)); if (me) Both(0.8f, 0.25f); break;
                case EvKind.Volt: Sound("volt"); if (me) Both(0.5f, 0.2f); break;
                case EvKind.Count: _sfx.Play("count", at, 0.8f, 1, true); _hud.Big(e.Arg.ToString(), 0.8f, 0xFFFFFF); Both(0.2f, 0.05f); break;
                case EvKind.Go: _sfx.Play("go", at, 0.9f, 1, true); _hud.Big("GO", 0.7f, 0x9CF28A); Both(0.5f, 0.12f); break;
                case EvKind.Collapse: _sfx.Play("collapse", at, 0.8f, 1, far > 30); break;
                case EvKind.Cut: _sfx.Play("lose", at, 0.7f, 1, true); break;
                case EvKind.Press: Sound("press"); Both(0.35f, 0.04f); break;
                case EvKind.Vote: Sound("vote"); if (me) Both(0.4f, 0.06f); break;
                case EvKind.Buy: _sfx.Play("buy", at, 1, 1, true); _fx.Stars(at, 10, 2.5f); Both(0.4f, 0.1f); _saveIn = 1f; break;
                case EvKind.Deny: Sound("deny"); Both(0.3f, 0.12f); break;
                case EvKind.Denied: Sound("deny"); break;
                case EvKind.Quest: _sfx.Play("quest", at, 1, 1, true); Both(0.4f, 0.2f); _saveIn = 1f; break;
                case EvKind.LevelUp: _sfx.Play("level_up", at, 1, 1, true); _fx.Paper(_rig.Eye.position + _rig.Eye.forward, 40, Color.white); _hud.Big("LEVEL " + _game.Me.Level, 1.6f, 0xFFC21A); Both(0.7f, 0.4f); _saveIn = 1f; break;
                case EvKind.Unlock: _sfx.Play("quest", at, 1, 1.2f, true); break;
            }
        }
    }
}
