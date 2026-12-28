using System;
using System.Collections.Generic;
using System.IO;
using Zurbax.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;

namespace Zurbax.View
{
    /// <summary>
    /// Starts the game in any scene and runs it: read the player, step the core, show what happened. All rules live
    /// in Zurbax.Core; if something here disagrees with the core, the core is right.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        private Core.Game _game;
        private Rig _rig; private MapView _map; private FoeView _foes; private NightView _night; private float _crackle; private PadView _pads; private GoreView _gore; private GibView _gibs; private Fx _fx; private Hud _hud; private Sfx _sfx;
        private readonly List<ApeView> _apes = new List<ApeView>();
        private ApeView _twin;
        private int _room = -1;
        private float _saveIn = -1, _left;
        private readonly Mic _mic = new Mic();
        private Frames _frames;
        private bool _telling;
        private PlayerInput _last;

        private static string SavePath => Path.Combine(Application.persistentDataPath, "zurbax.txt");
        private static int Today => (int)(DateTime.Now.Date - new DateTime(2024, 1, 1)).TotalDays;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<GameRoot>() != null) return;
            var o = new GameObject("ZURBAX"); DontDestroyOnLoad(o); o.AddComponent<GameRoot>();
        }

        private void Awake()
        {
            MapView.Prepare();
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            QualitySettings.vSyncCount = 0; _frames = new Frames();

            _me = Open(); _rig = new Rig(); _boot = new BootView(); _load = Load(); _steps = 0;
        }

        // ---------------------------------------------------------------- starting up

        private BootView _boot;
        private IEnumerator<string> _load;
        private Profile _me;
        private SaveState _saved;
        private int _steps;
        private bool _ready;
        private const int Batch = 3;

        /// <summary>Everything there is to load, a piece a frame, so the head keeps moving. Says what comes next.</summary>
        private IEnumerator<string> Load()
        {
            yield return "LOOKING FOR ROOT AND MODS";
            _boot.Found = Integrity.Look(); if (_boot.Found.Kind != Tamper.None) yield break;
            _fx = new Fx(); _sfx = new Sfx(); int lost = 0;
            for (int i = 0; i < Pictures.Length; i++) { if (i % Batch == 0) yield return "HANGING UP THE SKY"; if (Art.Picture("Art/" + Pictures[i]) == null) { lost++; Debug.LogError("ZURBAX: the picture " + Pictures[i] + " is not there, so what it belongs on is white. ZURBAX > Set up project again imports it once more."); } }
            for (int i = 0; i < Sfx.Names.Length; i++) { if (i % Batch == 0) yield return "PRACTISING THE SCREAMS"; _sfx.Clip(Sfx.Names[i]); }
            yield return "FILLING THE BLOOD BUCKET"; _gore = new GoreView(); _gibs = new GibView();
            yield return "WAKING UP THE ENEMIES"; _foes = new FoeView(); _night = new NightView(); _map = new MapView(); _pads = new PadView(); _hud = new Hud();
            yield return "OPENING THE LOBBY"; _game = new Core.Game(_me, Today, (uint)Environment.TickCount | 1u) { Owner = OwnerFile(), OwnerFree = Application.isEditor }; Plug();
            yield return "OPENING THE LOBBY"; Enter();
            if (lost > 0) _game.Say(lost + " PICTURES ARE MISSING, SO SOME THINGS ARE WHITE. IN UNITY: ZURBAX > SET UP PROJECT AGAIN", 20f);
            else if (_saved == SaveState.Restored) _game.Say("YOUR SAVE WAS CHANGED BY SOMETHING ELSE. BACK TO THE LAST GOOD ONE.", 9f);
            else if (_saved == SaveState.Refused) _game.Say("YOUR SAVE WAS CHANGED BY SOMETHING ELSE. STARTING AGAIN.", 9f);
        }

        private static readonly string[] Pictures = { "atlas_ape", "atlas_base", "atlas_skies", "atlas_rust", "atlas_burn", "sky_skies", "sky_rust", "sky_burn", "water_skies", "water_rust", "water_burn", "fx", "foes", "flesh", "flesh_n", "blood", "blood_n", "soak", "soak_n" };
        private static readonly int Steps = 6 + (Pictures.Length + Batch - 1) / Batch + (Sfx.Names.Length + Batch - 1) / Batch;

        /// <summary>True while there is no game to run: still loading, or stopped at the door.</summary>
        private bool Waiting()
        {
            if (_ready) return false;
            _rig.Wait();
            if (_boot.Found.Kind != Tamper.None) return true;
            if (_load != null)
            {
                if (_load.MoveNext()) { _boot.Doing = _load.Current; _boot.Done = _steps++ / (float)Steps; }
                else { _load = null; if (_boot.Found.Kind != Tamper.None) new Sfx().Play("lose", _rig.Eye.position, 1, 0.8f, true); else _boot.Done = 1; }
                return true;
            }
            if (!_boot.Full) return true;
            _ready = true; _boot.Dive(); _sfx.Play("dive", _rig.Eye.position, 1, 0.8f, true);
            return false;
        }

        /// <summary>Something climbed in while the game was running. Keep what was earned and stop.</summary>
        private void Stop(Finding f)
        {
            Unplug(); _game.GoLobby(); Save(); _sfx.Play("lose", _rig.Eye.position, 1, 0.8f, true); _sfx.Hush();
            if (_boot != null) _boot.Free();
            _boot = new BootView { Found = f }; _ready = false;
        }

        // ---------------------------------------------------------------- saving

        private static string Text(string path) { try { return File.Exists(path) ? File.ReadAllText(path) : null; } catch (Exception e) { Debug.LogWarning("ZURBAX: could not read " + path + ". " + e.Message); return null; } }

        /// <summary>The fingerprint of the owner's password, put there by ZURBAX > Set the owner password.</summary>
        private static OwnerLock OwnerFile() { var t = Resources.Load<TextAsset>("owner"); return new OwnerLock(t != null ? t.text : null); }

        private Profile Open()
        {
            Profile p; try { p = SaveFile.Open(Text(SavePath), Text(SavePath + ".bak"), out _saved); } catch (Exception e) { Debug.LogWarning("ZURBAX: could not read the save. " + e.Message); p = new Profile(); _saved = SaveState.Refused; }
            // Never thrown away: if this was a mistake, everything is still in there.
            if (_saved == SaveState.Restored || _saved == SaveState.Refused) try { if (File.Exists(SavePath)) File.Copy(SavePath, SavePath + ".refused", true); } catch (Exception e) { Debug.LogWarning("ZURBAX: " + e.Message); }
            return p;
        }

        private IDisposable _wire;
        private VoiceChat _voice;

        /// <summary>
        /// Real people come in here. With an address in Resources/server.txt that is our own server, for headsets and PCs
        /// together. Without one it is Steam on a PC, and a headset on its own keeps its bots.
        /// </summary>
        private void Plug()
        {
            var file = Resources.Load<TextAsset>("server"); string server = file == null ? "" : file.text.Trim();
            if (server != "") { var cloud = new CloudWire(server); _wire = cloud; _voice = new VoiceChat(_mic, _game); _game.Connect(cloud, true); return; }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var steam = new SteamWire(); if (steam.Note != "") Debug.Log("ZURBAX: " + steam.Note + " " + steam.Why); _wire = steam; _voice = new VoiceChat(steam, _game); _game.Connect(steam, true);
#endif
        }

        private void Talk(float dt) => _voice?.Tick(dt);
        private void Unplug() { _voice?.Free(); _wire?.Dispose(); _voice = null; _wire = null; }

        private void OnDestroy() { Unplug(); if (_rig != null) _rig.Free(); if (_frames != null) _frames.Free(); Save(); }
        private void OnApplicationPause(bool paused) { if (paused) Save(); }
        private void OnApplicationQuit() => Save();

        private void Save()
        {
            if (_game == null) return;
            // Written beside the old save and then swapped in, so a crash half way never costs anyone their level.
            try { string tmp = SavePath + ".new"; File.WriteAllText(tmp, SaveFile.Write(_game.Me)); if (File.Exists(SavePath)) File.Replace(tmp, SavePath, SavePath + ".bak"); else File.Move(tmp, SavePath); }
            catch (Exception e) { Debug.LogWarning("ZURBAX: could not save. " + e.Message); }
        }

        private void Update()
        {
            bool waiting = Waiting(); _frames.Tick(_rig.Vr, _rig.Displays, Time.unscaledDeltaTime); if (waiting) return;
            _game.Speed = _frames.Note; if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f3Key.wasPressedThisFrame) _telling = !_telling;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.1f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // F8 shows what a rooted headset gets to see.
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f8Key.wasPressedThisFrame) Integrity.Pretend = Inspector.Check(new Evidence { BuildTags = "test-keys" });
#endif
            Finding f = Integrity.Watch(); if (f.Kind != Tamper.None) { Stop(f); return; }
            _game.CheckClock(dt, (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds);
            if (_game.Today != Today) _game.NewDay(Today);

            PlayerInput now = _rig.Read(_game, dt); if (_rig.Menu) _game.ToggleOwner();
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
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.1f);
            if (!_ready) { _boot.Tick(_rig.Eye, dt); return; }
            Sim s = _game.Sim;
            // The question about the microphone waits until the start-up screen is gone.
            _mic.Tick(_game.Me.Mic && _boot == null, dt); s.Me.Talk = _mic.Voice.Open; s.Me.TalkRound = _mic.Voice.Round; if (_boot == null) _game.MicNote = _mic.Note;
            Talk(dt); _rig.Follow(); Vector3 eye = _rig.Eye.position; bool blood = _game.Me.Gore == 0;
            _fx.Begin(_rig.Eye, dt);
            _foes.Mirror = _twin != null && _twin.Root.activeSelf ? new Vector3(eye.x, eye.y, 2 * Rooms.MirrorZ - eye.z) : (Vector3?)null;
            if (_game.Phase == Phase.Lobby && _game.Mode == Mode.Monster && _game.VoteClock > 0) MapView.Prepare(_game.Winner());
            _map.Tick(eye, _fx); _foes.Tick(s, eye, _fx, dt, blood); _night.Tick(s, _rig, _foes);
            if (_foes.FireHeat > 0 && (_crackle -= dt) <= 0) { _crackle = 0.42f; _sfx.Play("fire", _foes.FireAt, 0.4f); }
            while (_apes.Count < s.Apes.Count) _apes.Add(new ApeView(s.Apes[_apes.Count]));
            foreach (ApeView a in _apes) { a.Taller = _foes.Taller(a.Ape); a.Tick(_rig, s, _fx, dt, blood); }
            if (_twin != null) _twin.Tick(_rig, s, _fx, dt, blood);
            _gibs.Tick(s, _fx, blood); _gore.Tick(_game.Gore, eye); _pads.Tick(); _hud.Tick(_game, _rig, dt, _telling ? _frames.Story : ""); _sfx.Tick(_game, dt);
            if (s.Me.Alive && s.Me.Vel.Length() > 11f && UnityEngine.Random.value < 0.35f)
            {
                Vector3 v = Art.V(s.Me.Vel), at = eye + v * 0.35f + UnityEngine.Random.insideUnitSphere * 2.2f; _fx.Line(at, at - v.normalized * 1.4f, 0.012f, new Color(1, 1, 1, 0.5f));
            }
            _fx.End(); Letters.Tidy();
            if (_boot != null) { _boot.Tick(_rig.Eye, dt); if (_boot.Gone) { _boot.Free(); _boot = null; } }
        }

        private void Enter()
        {
            _room = _game.RoomNumber;
            foreach (ApeView a in _apes) a.Free(); _apes.Clear();
            if (_twin != null) _twin.Free(); _twin = _game.Phase == Phase.Lobby ? new ApeView(_game.Sim.Me, true) : null;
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

        /// <summary>Every ape you get is a bit more time on your clock.</summary>
        private void Bonus(in Ev e) { if (e.Ape > 0 && _game.Mode == Mode.Monster && _game.Sim.Me.IsBeast && _game.Phase == Phase.Stage && !_game.Sim.LastApe && !_game.Sim.Over) _hud.Big("+" + (int)Sim.KillGain + " SECONDS", 1.1f, 0x9CF28A); }

        private void Happened(in Ev e)
        {
            Vector3 at = Art.V(e.Pos), dir = Art.V(e.Dir); bool me = e.Ape == 0, gore = _game.Me.Gore == 0, party = _game.Me.Gore == 1; float far = (at - _rig.Eye.position).magnitude;
            void Sound(string n, float v = 1, float p = 1) => _sfx.Play(n, at, v, p, me && far < 1.5f);
            // What somebody else picks up or throws is heard, not felt.
            bool felt = !e.Far; void Both(float s, float t) { if (felt || me) _rig.BuzzBoth(s, t); } void One(int hand, float s, float t) { if (felt) _rig.Buzz(hand, s, t); }
            switch (e.Kind)
            {
                case EvKind.Scrap: Sound("scrap", 0.55f, 1); _fx.Stars(at, 2, 1.5f); Both(0.12f, 0.03f); break;
                case EvKind.Bag: Sound("bag", 0.9f); _fx.Stars(at, 8, 3f); Both(0.3f, 0.08f); break;
                case EvKind.Hurt: Sound("hurt", me ? 1 : 0.6f); if (me) { _hud.Hurt(e.Power); Both(Mathf.Clamp01(0.4f + e.Power * 0.5f), 0.15f); } break;
                case EvKind.RipArm: Sound("rip"); if (party) _fx.Paper(at, 24, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.35f); } else if (far < 2) Both(0.9f, 0.2f); break;
                case EvKind.RipHead: Sound("rip_big"); if (party) _fx.Paper(at, 34, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.5f); } else if (far < 2) Both(1, 0.3f); break;
                case EvKind.RipHalf: Bonus(e); Sound("rip_big", 1, 0.85f); if (party) _fx.Paper(at, 40, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.5f); } else if (far < 2) Both(1, 0.35f); break;
                case EvKind.Death: Bonus(e); Sound(gore ? "death" : "stun"); if (party) _fx.Paper(at, 40, Color.white); if (me) { _hud.Hurt(1); Both(1, 0.4f); } break;
                case EvKind.Parry: Sound("parry"); _fx.Bang(at + (me ? _rig.Eye.forward * 0.8f : Vector3.zero), 0.7f); _fx.Stars(at + (me ? _rig.Eye.forward * 0.8f : Vector3.zero), 8, 4f); if (me) { Both(1, 0.12f); _hud.Big("PARRY", 0.6f, 0xFFE45C); } break;
                case EvKind.Dive: Sound(e.Arg == 0 ? "dive" : "ability", 0.8f); _fx.Dust(at - Vector3.up * 0.3f, Vector3.up, 4, 0.3f); if (me) Both(0.5f, 0.1f); break;
                case EvKind.Launch: Sound("launch", Mathf.Clamp01(e.Power) * 0.5f); if (e.Arg == 1) { _fx.Ripple(at - Vector3.up * 0.4f, 0.7f, Color.white); Both(0.4f, 0.08f); } break;
                case EvKind.Super: Sound("super"); _fx.Dust(at - Vector3.up * 0.5f, Vector3.up, 8, 0.45f); if (me) Both(0.9f, 0.14f); break;
                case EvKind.Land:
                    Sound(LandSound[Mathf.Clamp(e.Arg, 0, LandSound.Length - 1)], 0.25f + e.Power * 0.75f); if (e.Power > 0.45f) _fx.Dust(at, Vector3.up, 3, 0.16f);
                    if (me) _rig.Buzz(dir.x < 0 ? 0 : 1, 0.15f + e.Power * 0.6f, 0.03f); break;
                case EvKind.Bounce: Sound("bounce"); _fx.Ripple(at - Vector3.up * 0.4f, 1, new Color(1, 0.6f, 0.9f)); if (me) Both(0.6f, 0.1f); break;
                case EvKind.Skull: Sound("gong", 0.8f, 1.5f); Sound("bag"); _fx.Stars(at, 24, 4f); Both(0.7f, 0.25f); break;
                case EvKind.Ring: Sound("ring"); _fx.Stars(at, 10, 5f); _fx.Ripple(at, 2, new Color(0.5f, 0.85f, 1)); if (me) Both(0.7f, 0.15f); break;
                case EvKind.Beacon: Sound("beacon"); _fx.Stars(at + Vector3.up, 14, 4f); if (me) Both(0.5f, 0.2f); break;
                case EvKind.Checkpoint: break;
                case EvKind.Fuse: Sound("fuse"); break;
                case EvKind.Boom: Sound("boom"); _fx.Bang(at, 2.4f); _fx.Smoke(at, 8, 1.3f); _rig.BuzzBoth(Mathf.Clamp01(1.2f - far / 9f), 0.3f); break;
                case EvKind.Aim: Sound(e.Arg == (int)Foe.Corrupt ? "corrupt" : "aim", 0.8f); if (me) Both(0.25f, 0.06f); break;
                case EvKind.Goo: Sound("goo"); break;
                case EvKind.Splat: Sound("goo_hit"); _fx.Goo(at, 8); if (me) Both(0.6f, 0.15f); break;
                case EvKind.Shove: Sound("shove"); _fx.Bang(at, 0.8f); if (me) Both(0.9f, 0.15f); break;
                case EvKind.FoeStun: Sound("stun"); _fx.Stars(at, 8, 3f); if (me) { _hud.Big("PARRIED", 1f, 0xFF5A46); Both(1, 0.4f); } break;
                case EvKind.FoeRip: Sound("foe_rip"); _fx.Bang(at, 1.6f); _fx.Smoke(at, 5, 0.8f); if (me) Both(1, 0.3f); break;
                case EvKind.FoeJoin: _sfx.Play("foe_join", at, 0.8f, 1, true); break;
                case EvKind.TimeUp: _sfx.Play("whistle", at, 1, 1, true); _sfx.Play("corrupt", at, 1, 1, true); Both(1, 0.6f); break;
                case EvKind.Toss: Sound("toss"); _fx.Dust(at, Vector3.up, 3, 0.25f); break;
                case EvKind.Dig: Sound("dig", 1); _fx.Dust(at, Vector3.up, 12, 0.7f); _fx.Smoke(at, 3, 0.9f); if (far < 12) Both(0.7f * (1 - far / 14f), 0.3f); break;
                case EvKind.Roll: Sound("roll"); break;
                case EvKind.Pop: Sound("pop"); _fx.Smoke(at + Vector3.up * 0.4f, 2, 0.3f, 0.7f); break;
                case EvKind.Eat: Sound("eat"); _fx.Paper(at, 8, new Color(0.85f, 0.6f, 0.3f)); One(e.Arg, 0.7f, 0.1f); if (felt) _hud.Big("+" + (int)Sim.ToastHeals, 0.6f, 0x9CF28A); break;
                case EvKind.Crumbs: Sound("eat", 0.35f, 1.3f); _fx.Dust(at, Vector3.up, 3, 0.15f); break;
                case EvKind.Steal: Sound("steal"); if (me) { Both(0.8f, 0.2f); if (e.Arg > 0) _hud.Big("-" + e.Arg + " SCRAP", 0.8f, 0xFF6B5E); } break;
                case EvKind.Pull: if (e.Arg == 1) Sound("magnet"); if (me) Both(0.2f, 0.06f); break;
                case EvKind.Power:
                    Sound(new[] { "roll", "throw", "dig", "goo", "toss", "stretch" }[e.Arg], e.Arg == (int)Foe.Corrupt && e.Power < 1 ? 0.4f : 1); if (e.Arg == (int)Foe.Bomby) Sound("fuse"); if (e.Arg == (int)Foe.Corrupt && e.Power >= 1) _sfx.Play("corrupt", at, 0.7f);
                    One(_game.Sim.Me.RightArm ? 1 : 0, 0.8f, 0.15f); break;
                case EvKind.Fixed: Sound("power_up"); _sfx.Play("beacon", at, 0.45f, 0.8f, true); _fx.Stars(at + Vector3.up * 1.6f, 14, 4f); _hud.Big("-" + (int)Sim.FixCut + " SECONDS", 1.2f, _game.Sim.Me.IsBeast ? 0xFF5A46 : 0x9CF28A); Both(0.4f, 0.2f); break;
                case EvKind.Clank: Sound(e.Arg % 2 == 0 ? "land_metal" : "scrape", 0.7f, 0.9f + e.Power * 0.4f); break;
                case EvKind.LastApe: _sfx.Play("whistle", at, 0.9f, 1, true); Both(0.8f, 0.4f); break;
                case EvKind.Alarm: Sound("alarm"); if (me) Both(0.4f, 0.2f); break;
                case EvKind.Rewind: Sound("rewind"); if (me) { _hud.Big("BACK " + (int)Sim.Rewinds + " SECONDS", 1f, 0xFFE45C); Both(0.7f, 0.3f); } break;
                case EvKind.Flash: Sound("flash"); if (me) Both(0.8f, 0.2f); break;
                case EvKind.Scrape: Sound("scrape", 0.9f, 0.9f + 0.2f * UnityEngine.Random.value); break;
                case EvKind.LightsOut: _sfx.Play("power_down", at, 1, 1, true); Both(0.6f, 0.4f); break;
                case EvKind.TorchOn: _sfx.Play("torch", at, 0.9f, 1, true); _rig.Buzz(1, 0.6f, 0.05f); break;
                case EvKind.LightsOn: _sfx.Play("power_up", at, 0.9f, 1, true); break;
                case EvKind.WormUp: Sound("worm"); if (me) Both(0.4f, 0.3f); break;
                case EvKind.Grabbed: Sound("grab"); Sound("stretch"); if (me) Both(0.8f, 0.25f); break;
                case EvKind.Freed: Sound("throw"); break;
                case EvKind.Respawn: Sound("fade_in", 0.7f); _fx.Dust(at - Vector3.up * 0.5f, Vector3.up, 6, 0.4f); break;
                case EvKind.Finish: if (me) { _sfx.Play("finish", at, 1, 1, true); _fx.Paper(_rig.Eye.position + _rig.Eye.forward, 40, Color.white); _hud.Big("MADE IT", 1.6f, 0x9CF28A); Both(0.6f, 0.3f); } else Sound("beacon", 0.4f); break;
                case EvKind.Crumble: Sound("crumble", 0.7f); _fx.Dust(at, Vector3.up, 5, 0.4f); break;
                case EvKind.Regrow: Sound("regrow"); if (me) Both(0.4f, 0.3f); _fx.Stars(at, 6, 2f); break;
                case EvKind.Grab: Sound("grab", 0.7f); One(e.Arg, 0.4f, 0.05f); break;
                case EvKind.Throw: Sound("throw", 0.7f); One(e.Arg, 0.3f, 0.04f); break;
                case EvKind.Recycle: Sound("recycle"); _fx.Stars(at, 8, 3f); break;
                case EvKind.Splash: Sound("splash"); _fx.Drops(at, 18); _fx.Ripple(at + Vector3.up * 0.1f, 1.6f, new Color(0.7f, 0.95f, 1)); if (me) Both(0.8f, 0.25f); break;
                case EvKind.Volt: Sound("volt"); if (me) Both(0.5f, 0.2f); break;
                case EvKind.Count: _sfx.Play("count", at, 0.8f, 1, true); _hud.Big(e.Arg.ToString(), 0.8f, 0xFFFFFF); Both(0.2f, 0.05f); break;
                case EvKind.Go: _sfx.Play("go", at, 0.9f, 1, true); _hud.Big("GO", 0.7f, 0x9CF28A); Both(0.5f, 0.12f); break;
                case EvKind.Collapse: _sfx.Play("collapse", at, 0.8f, 1, far > 30); break;
                case EvKind.Cut: _sfx.Play("lose", at, 0.7f, 1, true); break;
                case EvKind.Gong: Sound("gong", 1, 1 + e.Arg * 0.12f); _fx.Ripple(at, 1.6f, new Color(1, 0.85f, 0.3f)); if (me) Both(0.8f, 0.15f); break;
                case EvKind.GongsDone: _sfx.Play("finish", at, 1, 1, true); _fx.Paper(_rig.Eye.position + _rig.Eye.forward, 40, Color.white); Both(0.7f, 0.3f); _saveIn = 1f; break;
                case EvKind.Dunk: Sound("dunk"); _fx.Stars(at, 12, 4f); _fx.Drops(at, 14); if (e.Arg == 1) Both(1, 0.25f); _saveIn = 1f; break;
                case EvKind.Miss: Sound("miss", 0.8f); break;
                case EvKind.Clap: Sound("clap", 0.6f + e.Power * 0.4f); _fx.Bang(at, 0.35f); One(e.Arg, 0.9f, 0.09f); break;
                case EvKind.Foul: _sfx.Play("whistle", at, 1, 1.25f, true); Both(1, 0.4f); _saveIn = 0.2f; break;
                case EvKind.Press: Sound("press"); Both(0.35f, 0.04f); break;
                case EvKind.Vote: Sound("vote"); if (me) Both(0.4f, 0.06f); break;
                case EvKind.Buy: _sfx.Play("buy", at, 1, 1, true); _fx.Stars(at, 10, 2.5f); Both(0.4f, 0.1f); _saveIn = 1f; break;
                case EvKind.Deny: Sound("deny"); Both(0.3f, 0.12f); break;
                case EvKind.Denied: Sound("deny"); break;
                case EvKind.Quest: _sfx.Play("quest", at, 1, 1, true); Both(0.4f, 0.2f); _saveIn = 1f; break;
                case EvKind.LevelUp: _sfx.Play("level_up", at, 1, 1, true); _fx.Paper(_rig.Eye.position + _rig.Eye.forward, 40, Color.white); _hud.Big("LEVEL " + _game.Me.Level, 1.6f, 0xFFC21A); Both(0.7f, 0.4f); _saveIn = 1f; break;
                case EvKind.Rare: _sfx.Play("level_up", at, 1, 0.8f, true); _sfx.Play("gong", at, 1, 1.2f, true); _fx.Paper(_rig.Eye.position + _rig.Eye.forward, 90, Color.white); _fx.Stars(at, 40, 5f); _hud.Big(Looks.FurNames[Looks.Common + e.Arg], 2.6f, Looks.Furs[Looks.Common + e.Arg]); Both(1, 0.7f); _saveIn = 0.1f; break;
                case EvKind.RankUp: _sfx.Play("level_up", at, 1, 1.1f, true); _hud.Big(Ladder.Tiers[e.Arg], 2f, Ladder.TierColor[e.Arg]); Both(0.7f, 0.4f); _saveIn = 1f; break;
                case EvKind.Star: _sfx.Play("level_up", at, 1, 0.9f, true); _fx.Stars(_rig.Eye.position + _rig.Eye.forward, 60, 5f); _hud.Big("STAR " + e.Arg, 2.2f, 0xFFC21A); Both(1, 0.5f); _saveIn = 0.1f; break;
                case EvKind.Unlock: _sfx.Play("quest", at, 1, 1.2f, true); break;
            }
        }
    }
}
