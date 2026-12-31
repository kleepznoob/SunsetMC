using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Zurbax.Core;
using Zurbax.View;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using static Preview.Loop;
using NV = System.Numerics.Vector3;
using Object = UnityEngine.Object;

namespace Preview
{
    /// <summary>
    /// A film in which a scripted player with a headset tries everything out. The hands are real: they push, poke,
    /// grab and pull like anybody's would. Every tick on screen is the game being asked whether it really happened.
    /// film.js turns what this writes into pictures.
    /// </summary>
    public static partial class Film
    {
        private static readonly int Every = 3 * Math.Max(1, int.TryParse(Environment.GetEnvironmentVariable("EVERY"), out int e) ? e : 1);
        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        private static int _frames, _files; private static bool _on; private static float _black;
        private static string _title = "", _sub = ""; private static readonly List<(string Text, bool Ok, float At)> Ticks = new List<(string, bool, float)>();
        private static readonly StringBuilder Sounds = new StringBuilder(), Loops = new StringBuilder();
        private static readonly List<Ev> Seen = new List<Ev>();
        private static float FilmTime => _frames / 72f;

        // ---------------------------------------------------------------- the player

        /// <summary>On while the computer moves this player: then its arms are made up, like those of a bot, unless they are busy.</summary>
        private static bool _acted, _busy; private static NV _lv, _rv, _bv; private static float _nod = 4;
        private static NV _l, _r, _wantL, _wantR, _lean, _wantLean; private static float _fov, _high; private static float _yaw, _pitch, _wantYaw, _wantPitch, _handSpeed = 4, _turn = 6;
        private static bool _gripL, _gripR, _dive, _super, _menu; private static Vector3 _aim = Vector3.zero;
        private static Func<(Vector3 From, Vector3 To, float Fov)> _cam;
        private static ApeView _double; private static Ape _copy; private static int _doubleRoom = -1;
        private const string L = "<XRController>{LeftHand}/", R = "<XRController>{RightHand}/";

        private static Vector3 U(NV v) => new Vector3(v.X, v.Y, v.Z);
        private static NV N(Vector3 v) => new NV(v.x, v.y, v.z);
        private static Ape Me => Now.Sim.Me;
        private static NV Flat(float yaw) => N(Quaternion.Euler(0, yaw, 0) * Vector3.forward);
        private static NV Side(float yaw) => N(Quaternion.Euler(0, yaw, 0) * Vector3.right);

        private static void Rest() { NV f = Flat(_yaw), s = Side(_yaw); _wantL = f * 0.3f - s * (0.24f + _high * 0.5f) + M.Down * (0.3f - _high); _wantR = f * 0.3f + s * (0.24f + _high * 0.5f) + M.Down * (0.3f - _high); }

        /// <summary>One frame of the game, and a picture of it when the film is running.</summary>
        private static void Step()
        {
            float dt = Dt, k = 1 - Mathf.Exp(-dt * _turn); _yaw = Mathf.LerpAngle(_yaw, _wantYaw, k); _pitch = Mathf.Lerp(_pitch, _wantPitch, k);
            _lean = Ease(_lean, _wantLean, ref _bv, 1.6f, dt); _l = Ease(_l, _wantL, ref _lv, _handSpeed, dt); _r = Ease(_r, _wantR, ref _rv, _handSpeed, dt);
            float rig = Now == null ? 0 : Me.Motor.RigYaw; Quaternion back = Quaternion.Euler(0, -rig, 0), head = Quaternion.Euler(_pitch, _yaw - rig, 0); Vector3 at = new Vector3(0.4f, 1.5f, 0.3f) + back * U(_lean);
            Device["<XRHMD>/centerEyePosition"] = at; Device["<XRHMD>/centerEyeRotation"] = head;
            Device[L + "devicePosition"] = at + back * U(_l); Device[R + "devicePosition"] = at + back * U(_r);
            Device[L + "pointerRotation"] = head * Quaternion.Euler(35, 10, 0); Device[R + "pointerRotation"] = _dive && _aim != Vector3.zero ? back * Quaternion.LookRotation(_aim) : head * Quaternion.Euler(35, -10, 0);
            Device[R + "{TriggerButton}"] = _dive; Device[L + "{TriggerButton}"] = _super; Device[L + "{GripButton}"] = _gripL; Device[R + "{GripButton}"] = _gripR; Device[L + "{PrimaryButton}"] = _menu;
            if (Now != null && Field<List<ApeView>>("_apes") is { Count: > 0 } all) Act(all[0]);
            Frame(); if (Now != null) Seen.AddRange(Now.Events); if (_cam != null && Now != null) Follow();
            if (!_on) return;
            _frames++; if (_frames % 3 == 0) Hum(); if (_frames % Every == 0) Picture();
        }
        private static void Act(ApeView v) { v.Acted = _acted; v.BusyL = _gripL || _busy; v.BusyR = _gripR || _busy; }
        /// <summary>Nobody's hand starts and stops at once. Above 50 it is exactly where it should be.</summary>
        private static NV Ease(NV a, NV b, ref NV v, float speed, float dt) { if (speed > 50) { v = default; return b; } float k = speed * 4.5f; v = M.ClampMag(v + ((b - a) * k * k - v * (2 * k * 0.82f)) * dt, speed * 1.7f); return a + v * dt; }
        private static NV To(NV a, NV b, float most) { NV d = b - a; float n = d.Length(); return n <= most ? b : a + d * (most / n); }

        private static void Hold(float seconds, Func<bool> until = null) { for (int i = 0; i < seconds * 72 && !(until != null && until()); i++) Step(); }
        /// <summary>The same, but nobody films it.</summary>
        private static void Skip(float seconds, Func<bool> until = null) { bool on = _on; _on = false; Hold(seconds, until); _on = on; }
        private static void Film_(bool on) => _on = on;

        private static void Face(NV p, bool now = false)
        {
            NV d = p - Me.Head; _wantYaw = Mathf.Atan2(d.X, d.Z) * Mathf.Rad2Deg; _wantPitch = -Mathf.Atan2(d.Y, Mathf.Sqrt(d.X * d.X + d.Z * d.Z)) * Mathf.Rad2Deg; if (now) { _yaw = _wantYaw; _pitch = _wantPitch; Rest(); _l = _wantL; _r = _wantR; }
        }
        /// <summary>A cut to somewhere else.</summary>
        private static void Stand(NV feet, NV lookAt)
        {
            NV d = lookAt - feet; _yaw = _wantYaw = Mathf.Atan2(d.X, d.Z) * Mathf.Rad2Deg; _lean = _wantLean = default; Rest(); _l = _wantL; _r = _wantR; Skip(0.03f); Now.Sim.Place(Me, feet, _yaw); Face(lookAt, true); Skip(0.25f); Face(lookAt, true); Skip(0.03f);
        }
        private static void Before(Pad p, float away) => Stand(new NV(p.Pos.X, Me.Head.Y > 3 && p.Pos.Y > 3 ? p.Pos.Y - 1.4f : 0.02f, p.Pos.Z) + M.Flat(p.Normal) * away, p.Pos);

        /// <summary>Moves a hand to a place in the world and holds it there.</summary>
        private static void Reach(bool left, Func<NV> to, float seconds)
        {
            NV from = left ? _l : _r; int n = Math.Max(1, (int)(seconds * 72)); float fast = _handSpeed; _handSpeed = 99;
            for (int i = 1; i <= n; i++) { float k = i / (float)n; k = k * k * (3 - 2 * k); NV h = NV.Lerp(from, to() - Me.Head, k); if (left) _wantL = h; else _wantR = h; Step(); }
            _handSpeed = fast;
        }
        private static void Poke(string id, float after = 0.35f) { Pad p = Now.Find(id); PokeAt(p, p.Pos, after); }
        private static void PokeAt(Pad p, NV at, float after)
        {
            int room = Now.RoomNumber; Lean(at); Reach(false, () => at + p.Normal * 0.16f, 0.26f); Reach(false, () => at - p.Normal * 0.03f, 0.09f); Reach(false, () => at + p.Normal * 0.16f, 0.09f);
            if (Now.RoomNumber != room) { _yaw = _wantYaw = M.YawOf(M.Flat(Me.Look)); _pitch = _wantPitch = 0; } Rest(); Hold(after);
        }
        /// <summary>Leans over for things that are out of reach, like anybody would.</summary>
        private static void Lean(NV to)
        {
            NV d = to - Me.Head, s = Side(_yaw), f = Flat(_yaw); if (d.Length() < 1.14f) return; float x = NV.Dot(d, s) * 0.8f, rest = (d - s * x).Length();
            _wantLean = M.ClampMag(_lean + s * x + f * Math.Max(0, rest - 1.1f), 0.95f);
        }
        private static void Key(char c, float after = 0.02f) { Pad k = Now.Find("keys"); NV at = k.KeySpot(c); Lean(at); Reach(false, () => at + k.Normal * 0.1f, 0.12f); Reach(false, () => at - k.Normal * 0.02f, 0.05f); Reach(false, () => at + k.Normal * 0.1f, 0.05f); Reach(false, () => at + k.Normal * 0.17f, 0.06f); Hold(after); }

        /// <summary>Walks the way everybody does here: both fists down, shove, let go.</summary>
        private static void Walk(NV to, float seconds, float fast = 4.4f)
        {
            var arms = new ArmDriver(); float speed = _handSpeed; _handSpeed = 99; _acted = true;
            for (int i = 0; i < seconds * 72; i++)
            {
                NV d = M.Flat(to - Me.Head); bool near = d.Length() < 0.9f; Face(to); ApeMotor m = Me.Motor; bool ready = m.Contact > ApeMotor.CleanPush && M.Flat(m.Velocity).Length() < fast;
                ApeInput a = arms.Step(m, near || !ready && !arms.Pushing ? (NV?)null : M.Norm(d, M.Forward) * fast + M.Up * 2.1f, M.Norm(d, M.Forward), Dt, false, true); Arms(a, arms.Pushing); Step(); if (near && m.Velocity.Length() < 0.3f) break;
            }
            _handSpeed = speed; _acted = false;
        }
        private static void Arms(in ApeInput a, bool push)
        {
            System.Numerics.Quaternion q = M.Yaw(Me.Motor.RigYaw); NV l = M.Rotate(q, a.Left - a.Head), r = M.Rotate(q, a.Right - a.Head);
            // Down to the ground at once, or the shove is not a shove. Back up again no faster than an arm goes.
            _wantL = push || !_on ? l : To(_l, l, 5f * Dt); _wantR = push || !_on ? r : To(_r, r, 5f * Dt);
        }

        /// <summary>Plays a stage the way the autopilot does, until it is over or the time is up.</summary>
        private static Autopilot Pilot(Autopilot p, float seconds, Func<Autopilot, bool> until = null)
        {
            p ??= new Autopilot(); int room = Now.RoomNumber; float speed = _handSpeed; _handSpeed = 99; _acted = true;
            for (int f = 0; f < seconds * 72 && Now.RoomNumber == room && !(until != null && until(p)); f++)
            {
                PlayerInput i = p.Step(Now.Sim, Dt); Arms(i.Pose, p.Arms.Pushing); _dive = i.Dive; _super = i.Super; _aim = U(i.Aim); Vector3 v = U(Me.Vel);
                bool moving = v.x * v.x + v.z * v.z > 1; _turn = 3.5f; _wantYaw = moving ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : M.YawOf(M.Flat(i.Pose.Look)); _wantPitch = Mathf.Clamp(-v.y * 1.6f, -14, 22) + _nod; Step();
            }
            _dive = _super = _acted = false; _aim = Vector3.zero; _turn = 6; _handSpeed = speed; return p;
        }

        // ---------------------------------------------------------------- the film

        private static void Cap(string title, string sub = "") { if (_bare) return; _title = title; _sub = sub; }
        /// <summary>Asks the game. A yes is a green tick on screen, a no a red cross. Neither is ever made up.</summary>
        private static void Check(string what, bool ok) { if (!_bare) Ticks.Add((what, ok, FilmTime)); Console.WriteLine((ok ? "OK " : "NO ") + _title + " | " + what); }
        private static bool Had(EvKind k, Func<Ev, bool> also = null) => Seen.Any(e => e.Kind == k && (also == null || also(e)));
        private static void Clear() { Ticks.Clear(); Seen.Clear(); }

        private static void Picture()
        {
            string n = "f" + _files++.ToString("00000"), old = Path.Combine(Out, "f" + Math.Max(0, _files - 24).ToString("00000") + ".cap");
            while (_files > 24 && File.Exists(old)) System.Threading.Thread.Sleep(3);
            TextWriter say = Console.Out; Console.SetOut(TextWriter.Null);
            if (_cam == null) Shot(n, null, null, _fov, _bare ? Hud : ""); else { (Vector3 a, Vector3 b, float fov) = _cam(); Double(true); Shot(n, a, b, fov, Hud + ",Tunnel,Fade,Blood in eyes"); Double(false); }
            Console.SetOut(say); string T(string s) => "\"" + s.Replace("\"", "'") + "\"";
            string cap = "{\"title\":" + T(_title) + ",\"sub\":" + T(_sub) + ",\"black\":" + _black.ToString(Inv) + ",\"ticks\":[" + string.Join(",", Ticks.Skip(Math.Max(0, Ticks.Count - 6)).Select(t => "[" + T(t.Text) + "," + (t.Ok ? "true" : "false") + "," + (FilmTime - t.At).ToString(Inv) + "]")) + "]}";
            string f = Path.Combine(Out, n); File.WriteAllText(f + ".tmp", cap); File.Move(f + ".tmp", f + ".cap");
        }

        /// <summary>You cannot see your own head, so when the camera steps outside somebody just like you stands in.</summary>
        private static void Double(bool on)
        {
            if (Now == null) return; ApeView mine = Field<List<ApeView>>("_apes")[0];
            if (!on) { if (_double != null) _double.Root.SetActive(false); mine.Root.SetActive(Me.Alive && !Me.Out); return; }
            if (_double == null) Follow();
            // Whoever is this close to your eyes is not drawn, so the eyes go where the camera is for a moment.
            Transform eye = Loop.Rig.Eye; Vector3 was = eye.position; Quaternion turned = eye.rotation; (Vector3 from, Vector3 to, _) = _cam(); eye.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            _double.Tick(Loop.Rig, Now.Sim, Field<Fx>("_fx"), 0.0001f, true); mine.Root.SetActive(false); eye.SetPositionAndRotation(was, turned);
        }

        private static void Follow()
        {
            if (_double == null || _doubleRoom != Now.RoomNumber) { _double?.Free(); _doubleRoom = Now.RoomNumber; _copy = new Ape { Id = 90 }; _double = new ApeView(_copy); }
            foreach (FieldInfo f in typeof(Ape).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) if (!f.IsInitOnly && f.Name != "Id") f.SetValue(_copy, f.GetValue(Me));
            Act(_double); _double.Tick(Loop.Rig, Now.Sim, Field<Fx>("_fx"), Dt, true); _double.Root.SetActive(false);
        }

        private static void Sound(AudioSource a)
        {
            if (!_on || a.clip == null || a.loop) return; Vector3 d = Quaternion.Inverse(Loop.Rig.Eye.rotation) * (a.transform.position - Loop.Rig.Eye.position); float far = d.magnitude, loud = a.volume * AudioListener.volume, pan = 0;
            if (a.spatialBlend > 0) { loud *= 1 - Mathf.Clamp01((far - a.minDistance) / (a.maxDistance - a.minDistance)); pan = d.x / Mathf.Max(1f, far); }
            Sounds.Append(Sounds.Length > 0 ? ",\n" : "").Append("[").Append(FilmTime.ToString(Inv)).Append(",\"").Append(a.clip.name).Append("\",").Append(loud.ToString(Inv)).Append(',').Append(a.pitch.ToString(Inv)).Append(',').Append(pan.ToString(Inv)).Append(']');
        }
        /// <summary>The song and the wind, 24 times a second.</summary>
        private static void Hum()
        {
            Loops.Append(Loops.Length > 0 ? ",\n" : "").Append('['); Sfx s = Field<Sfx>("_sfx"); int n = 0;
            foreach (string w in new[] { "_music", "_wind" }) { var a = s == null ? null : (AudioSource)typeof(Sfx).GetField(w, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(s); Loops.Append(n++ > 0 ? "," : "").Append("[\"").Append(a?.clip == null ? "" : a.clip.name).Append("\",").Append(((a?.volume ?? 0) * AudioListener.volume).ToString(Inv)).Append(',').Append((a?.pitch ?? 1).ToString(Inv)).Append(']'); }
            Loops.Append(']');
        }

        public static void Make(string clip)
        {
            Headset = Loop.Quest = true; AudioSource.Heard = Sound; Debug.Said.Clear();
            try { Play(clip); } catch (Exception e) { Console.WriteLine("NO " + clip + " | " + e); }
            File.WriteAllText(Path.Combine(Out, "sounds.json"), "{\"length\":" + FilmTime.ToString(Inv) + ",\"sounds\":[" + Sounds + "],\"loops\":[" + Loops + "]}");
            foreach (KeyValuePair<string, int> p in Debug.Said) Console.WriteLine($"   {p.Value} x {p.Key.Split('\n')[0]}"); Console.WriteLine("   referee: " + (Now == null || Now.FairLog.Count == 0 ? "no fouls" : string.Join(", ", Now.FairLog)));
        }

        /// <summary>A save with some hours in it: enough for the good clothes.</summary>
        private static string Saved(int level, int scrap) { var p = new Profile { Name = "ZURBY", Fur = 5 }; p.AddScrap(Profile.TotalFor(level) + scrap); p.BuyXp(Profile.TotalFor(level)); return SaveFile.Write(p); }
        private static void Open(int level = 30, int scrap = 9000) { _on = false; Boot(Saved(level, scrap)); _yaw = _wantYaw = 0; _pitch = _wantPitch = 0; Rest(); Skip(1.5f); }
        private static void Enter(int stage, Mode mode, int level = 30)
        {
            Open(level); Now.Mode = mode; Now.Vote(0, stage); Skip(40, () => { if (Now.Phase == Phase.Lobby) for (int i = 0; i < Now.Sim.Apes.Count; i++) Now.Vote(i, stage); return Now.Phase == Phase.Stage; });
            _yaw = _wantYaw = M.YawOf(M.Flat(Me.Look)); _pitch = _wantPitch = 3; Rest(); Seen.Clear();
        }
        private static Enemy Meet(int stage, Foe kind)
        {
            Enter(stage, Mode.DiveRun); Skip(4, () => Now.Sim.Countdown <= 0); Now.Sim.Enemies.Clear(); foreach (Ape b in Now.Sim.Apes) if (b != Me) b.Out = true;
            for (int i = 0; i < Now.Sim.Taken.Length; i++) if (Now.Sim.Map.Spots[i].Kind == SpotKind.Scrap) Now.Sim.Taken[i] = true;
            Enemy e = Now.Sim.AddFoe(kind); Me.Safe = 0; Skip(1.2f); Me.Safe = 0; Seen.Clear(); return e;
        }

        private static void Play(string clip)
        {
            switch (clip)
            {
                case "boot": BootClip(); break;
                case "lobby": Lobby(); break;
                case "clothes": Clothes(); break;
                case "computer": Computer(); break;
                case "owner": Owner(); break;
                case "rip": Rip(); break;
                case "dive": Dive(); break;
                case "lap": Race(2, Mode.LastLap, "LAST LAP", "Three laps, the slowest get cut"); break;
                case "daily": Race(1, Mode.Daily, "DAILY RUN", "The same run for everybody today"); break;
                case "hunt": Hunt(); break;
                case "foes1": foreach (Foe f in new[] { Foe.Cubey, Foe.Disc, Foe.Shreddy, Foe.Marsh }) Trick(f); break;
                case "foes2": foreach (Foe f in new[] { Foe.Bomby, Foe.Toasty, Foe.Lootie, Foe.Magno }) Trick(f); break;
                case "foes3": foreach (Foe f in new[] { Foe.Ticky, Foe.Bulby, Foe.Boxy }) Trick(f); break;
                case "dark": Dark(); break;
                case "cheat": Cheat(); break;
                default: Trailer(clip); break;
            }
        }

        // ---------------------------------------------------------------- clips

        private static void BootClip()
        {
            Cap("START-UP"); Boot(Saved(30, 9000), false); _on = true; _wantL = _l = new NV(-0.24f, -0.3f, 0.3f); _wantR = _r = new NV(0.24f, -0.3f, 0.3f);
            Hold(12, () => Field<bool>("_ready")); bool clean = Now != null && Debug.Said.Keys.All(k => k.StartsWith("WARNING")); Hold(12, () => Field<BootView>("_boot") == null);
            Check("The game starts", clean); Check("No cheats found on this headset", Integrity.Pretend.Kind == Tamper.None && Now.FairLog.Count == 0); Hold(2.4f);
        }

        private static void Lobby()
        {
            Open(); Cap("LOBBY"); Stand(new NV(-2.2f, 0.02f, -5.2f), new NV(-2.6f, 1.2f, 3)); NV from = Me.Head; Clear(); _on = true;
            Walk(new NV(-2.6f, 1.0f, 2.6f), 3.4f); Check("Walk on two hands", (Me.Head - from).Length() > 4); Hold(0.8f); _on = false;

            Ape b = Now.Sim.Apes.First(a => a.IsBot && !a.IsDummy); Now.Sim.Bring(b); NV toward = M.Norm(M.Flat(b.Head - Me.Head), M.Forward); Stand(b.Head - toward * 1.0f + M.Down * 0.72f, b.Head); b.Wait = 6; Skip(0.5f); Clear(); _on = true; Hold(0.5f);
            for (int go = 0; go < 3 && !Had(EvKind.Clap); go++) { Face(b.Head); Reach(false, () => b.HandR + M.Up * 0.1f - toward * 0.3f, 0.25f); Reach(false, () => b.HandR + toward * 0.05f, 0.07f); Rest(); Hold(0.2f); }
            Check("High five", Had(EvKind.Clap)); Hold(0.8f); _on = false;

            Pad n = Now.Find("buynext"); int level = Now.Me.Level, scrap = Now.Me.Scrap; Before(n, 0.95f); _pitch = _wantPitch = 4; Clear(); _on = true; Hold(0.6f); Poke("buynext", 1.4f); Check($"Buy a level with scrap: {level} to {Now.Me.Level}", Now.Me.Level == level + 1 && Now.Me.Scrap < scrap); Hold(0.9f); _on = false;

            Pad v = Now.Find("vote1"); Before(v, 1.0f); Clear(); _on = true; Hold(0.5f); Poke("vote1", 0.25f); _on = false; Before(v, 2.5f); _on = true; Hold(0.2f); Check("Touch a map to vote: white frame and a dot", v.On && v.Dots.Contains(Looks.Furs[Me.Fur])); Hold(1.7f); _on = false;

            Pad g = Now.Find("gong0"); Before(g, 1.15f); _pitch = _wantPitch = -14; Skip(0.3f); Clear(); _on = true; Hold(0.4f); Poke("gong0", 1.3f); Check("Gong run starts", Now.GongTime > 0 && Had(EvKind.Gong)); Hold(0.8f); _on = false;
        }

        private static void Clothes()
        {
            Open(); Cap("CLOTHES AND VOICE"); Clear(); Before(Now.Find("hat11"), 0.95f); _on = true; Hold(0.4f); Poke("hat11", 0.5f); Check("Buy the wizard hat", Me.Hat == 11 && Now.Me.Owns(11)); Hold(0.4f); _on = false;
            Before(Now.Find("outfit7"), 0.95f); _on = true; Hold(0.3f); Poke("outfit7", 0.4f); Check("Buy the wizard robe", Me.Outfit == 7 && Now.Me.OwnsOutfit(7)); Hold(0.4f); _on = false;
            _fov = 46; Stand(new NV(0, 0.02f, -8.15f), new NV(0, 0.85f, -9.12f)); Microphone.Talking = true; Skip(0.6f); _on = true; float open = 0;
            for (int i = 0; i < 72 * 3.4f; i++) { float t = i / 72f; NV s = Side(_yaw), f = Flat(_yaw); _wantR = f * 0.34f + s * (0.36f + 0.1f * Mathf.Sin(t * 9)) + M.Up * 0.05f; _wantL = f * 0.3f - s * 0.3f + M.Down * 0.3f; open = Math.Max(open, Me.Talk); if (i == 72) { Check("Mouth moves when you talk", open > 0.2f); Check("Your name is over your head", Now.Me.Name == "ZURBY" && Me.Name == "ZURBY"); } Step(); }
            Microphone.Talking = false; _fov = 0;
        }

        private static void Computer()
        {
            Open(); Cap("COMPUTER"); _high = 0.26f; _fov = 92; Stand(new NV(4.2f, 0.02f, -7.1f), new NV(4.1f, 0.95f, -8.26f)); Clear(); _on = true; Hold(0.7f);
            Poke("tab1", 0.15f); int fur = Me.Fur; Poke("fur11", 0.3f); Check("Change your colour", Me.Fur == 11 && fur != 11); Poke("fur5", 0.15f);
            Poke("tab2", 0.1f); _wantPitch = 6; _wantYaw = 164; for (int i = 0; i < 5; i++) Key('<'); foreach (char c in "KONGO") Key(c); _wantR += M.Up * 0.35f; Hold(0.12f); _wantYaw = 180; Rest(); Hold(0.35f); _wantPitch = 3; Console.WriteLine("   typed " + Now.Me.Name); Check("Type a new name", Now.Me.Name == "KONGO");
            Poke("tab3", 0.2f); float loud = Now.Me.Music; Poke("music", 0.25f); Check("Settings", Now.Me.Music != loud); Poke("gore", 0.2f); Poke("gore", 0.05f); Poke("gore", 0.3f); _on = false; Stand(new NV(4.5f, 0.02f, -7.2f), new NV(4.1f, 0.95f, -8.26f)); _on = true;
            Poke("tab0", 0.4f); string was = Now.Server.Name; Poke("random", 0.1f); _on = false; Skip(0.4f); _on = true; Check("Join a random server (test servers, with bots)", Now.Server.Name != was); _high = _fov = 0; Cap("COMPUTER", was + " to " + Now.Server.Name); Hold(1.7f);
        }

        private static void Owner()
        {
            Open(); Cap("SECRET OWNER MENU"); Now.Owner = new OwnerLock(OwnerLock.Make("KONG", new byte[16], 1000)); Pad b = Now.Find("button"); Stand(new NV(b.Pos.X, 0.02f, b.Pos.Z) + b.Normal * 0.8f + new NV(0, 0, 0.5f), b.Pos); Clear(); _on = true; Hold(0.4f);
            Poke("button", 0.4f); Check("Hidden button", Now.Screen == Zurbax.Core.Game.Page.Owner); Hold(0.4f); _on = false; _high = 0.26f; _fov = 92; Stand(new NV(4.1f, 0.02f, -7.1f), new NV(4.1f, 0.95f, -8.26f)); _pitch = _wantPitch = 6; _on = true;
            foreach (char c in "BONG>") Key(c); _wantPitch = 3; _wantR += M.Up * 0.35f; Hold(0.12f); Rest(); Hold(1.2f, () => Now.Owner.Wrong); Hold(0.5f); Check("Wrong password stays shut", !Now.Owner.Open && Now.Owner.Wrong); _wantPitch = 6; foreach (char c in "KONG>") Key(c); _wantPitch = 3; _wantR += M.Up * 0.35f; Hold(0.12f); Rest(); Hold(2f, () => Now.Owner.Open); Hold(0.4f); Check("Right password opens it", Now.Owner.Open); Hold(0.5f); _on = false;

            _high = _fov = 0; OwnerLock key = Now.Owner; Enter(0, Mode.DiveRun); Skip(4, () => Now.Sim.Countdown <= 0); Now.Owner = key; _wantYaw = _yaw = 0; _on = true; Hold(0.2f); _menu = true; Hold(0.1f); _menu = false; Hold(0.5f); Check("X button opens the menu", Now.OwnerOpen);
            Poke("ownp3", 0.3f); int foes = Now.Sim.Enemies.Count; Poke("own0", 0.2f); Poke("own4", 0.2f); Check("Spawn enemies", Now.Sim.Enemies.Count == foes + 2); Poke("ownp0", 0.3f); Poke("own0", 0.15f); Check("Fly", Now.Can.Fly); Poke("ownx", 0.1f);
            float y = Me.Head.Y; _turn = 2; _wantPitch = -28; Hold(0.5f); _dive = true; for (int i = 0; i < 72 * 2.6f; i++) { _aim = Quaternion.Euler(i < 90 ? -38 : 6, _yaw, 0) * Vector3.forward; if (i == 100) _wantPitch = 14; if (i == 110) Check("A run with powers never counts", Now.Helped && Me.Head.Y > y + 2); Step(); } _dive = false; _turn = 6; Hold(0.3f);
        }

        private static void Rip()
        {
            Open(); Cap("BODY RIPPING"); Ape d = Now.Sim.Apes.First(a => a.IsDummy); Clear(); bool Whole() => d.Alive && d.LeftArm && d.RightArm && d.Hp > 90;
            void Front(float away) { Skip(9, Whole); NV f = M.Norm(M.Flat(d.Look), M.Forward); Stand(new NV(d.Head.X, 0.02f, d.Head.Z) + f * away, d.Chest); _pitch = _wantPitch = 3; }
            // An arm: one hand on it, and pull.
            Front(0.85f); NV Arm() => NV.Lerp(d.Shoulder(false), d.HandR, 0.45f); _on = true; Hold(0.4f); Reach(true, Arm, 0.3f); _gripL = true; Hold(0.12f); NV a0 = Me.HandL, s0 = -Side(_yaw); Reach(true, () => a0 + s0 * 0.62f + M.Up * 0.22f - Flat(_yaw) * 0.12f, 1.15f); Hold(0.5f);
            Check("Tear an arm off", Had(EvKind.RipArm) && !(d.LeftArm && d.RightArm)); Hold(1.0f); _on = false; _gripL = false; Rest(); Skip(0.3f);
            // In half: a hand high on the body and one low, and apart.
            Front(0.8f); _on = true; Hold(0.3f); _wantL = d.Chest + M.Up * 0.08f - Me.Head; Reach(false, () => d.Chest + M.Down * 0.26f, 0.35f); _gripL = _gripR = true; Hold(0.12f); NV l0 = Me.HandL, r0 = Me.HandR; float fast = _handSpeed; _handSpeed = 0.75f; _wantL = l0 + M.Up * 0.42f - Me.Head - Side(_yaw) * 0.1f; _wantR = r0 + M.Down * 0.3f + Side(_yaw) * 0.3f - Me.Head; Hold(1.6f, () => Had(EvKind.RipHalf)); Hold(0.25f);
            Check("Rip a body in half", Had(EvKind.RipHalf)); Hold(1.3f); _on = false; _handSpeed = fast; _gripL = _gripR = false; Rest(); Skip(0.3f);
            // The head, and then the hoop.
            Front(0.8f); _on = true; Hold(0.3f); Reach(false, () => d.Head + M.Up * 0.05f, 0.3f); _gripR = true; Hold(0.1f); NV h0 = Me.HandR; Reach(false, () => h0 + M.Up * 0.6f - Flat(_yaw) * 0.25f, 1.0f); Hold(0.3f); Check("Pull a head off", Had(EvKind.RipHead)); Hold(1.0f); _on = false;
            NV hoop = Now.Sim.Map.Spots.First(p => p.Kind == SpotKind.Hoop).Pos; Now.Sim.Place(Me, hoop + new NV(1.15f, -0.95f, 0), -90); _yaw = _wantYaw = -90; _pitch = _wantPitch = -4; _wantL = new NV(-0.35f, -0.3f, 0.35f); _wantR = _r = new NV(-0.45f, 0.62f, 0); _l = _wantL; Me.Motor.Kick(new NV(-0.9f, 2.6f, 0));
            Vector3 eye = U(hoop) + new Vector3(2.6f, -0.35f, -2.7f); _cam = () => (eye, U(hoop) + new Vector3(0.5f, -0.35f, 0), 62); _handSpeed = 99; _on = true;
            for (int i = 0; i < 72 * 1.2f && !Had(EvKind.Dunk); i++) { bool down = Me.Vel.Y < 0.4f; NV want = hoop + M.Up * (down ? -0.3f : 0.34f) - Me.Head; _wantR = To(_r, want, (down ? 6f : 4f) * Dt); Step(); }
            _gripR = false; Rest(); _handSpeed = fast; Hold(0.35f); Check("Slam dunk it", Had(EvKind.Dunk)); Hold(1.3f); _cam = null;
        }

        private static void Dive()
        {
            Enter(0, Mode.DiveRun); Cap("DIVE RUN", Now.Sim.Map.Name); Clear(); _on = true; NV from = Me.Head; Hold(3, () => Now.Sim.Countdown <= 0); Leap(M.Forward); Autopilot p = Pilot(new Autopilot { Next = Now.Sim.Route.Nearest(Me.Head + M.Down * 0.7f, Now.Sim.Time) + 1 }, 5.0f); Check("Swing through the stage on two hands", (Me.Head - from).Length() > 15);
            Vector3 eye = default; _cam = () => { Vector3 h = U(Me.Head), want = h + Quaternion.Euler(0, _yaw, 0) * new Vector3(1.0f, 1.9f, -4.4f); eye = eye == default ? want : Vector3.Lerp(eye, want, 0.16f); return (eye, h + Vector3.up * 0.1f, 66); }; Pilot(p, 5f); _cam = null; Check("Scrap and rings on the way", Had(EvKind.Scrap) || Had(EvKind.Ring)); Pilot(p, 2);
            // The middle of the stage is played, but not shown.
            _on = false; int stage = Now.RoomNumber;
            // This player never dives and cannot fight, so it does not get through a whole stage. The last part is played from a few stops before the end.
            Pilot(p, 25); if (Now.RoomNumber != stage) { Enter(0, Mode.DiveRun); stage = Now.RoomNumber; Pilot(null, 35); } int last = Now.Sim.Route.Stops.Count - 1, near = last - 5; Now.Sim.Place(Me, Now.Sim.Route.At(near, Now.Sim.Time), 0); _yaw = _wantYaw = M.YawOf(M.Flat(Now.Sim.Route.At(near + 1, Now.Sim.Time) - Me.Head)); Me.Hp = 100; p = new Autopilot { Next = near + 1 }; Skip(0.4f);
            Cap("DIVE RUN", "Later, near the end"); Ticks.Clear(); _on = true; Pilot(p, 16, q => Me.Finished); Console.WriteLine($"   stop {p.Next} of {last}, clock {Now.Sim.Timer:0}"); Check("Reach the finish", Me.Finished); Hold(2f, () => Now.RoomNumber != stage); _on = false;
            Skip(30, () => Now.RoomNumber != stage); if (Now.Phase != Phase.Shop) { Check("The shop opens", false); return; }
            Cap("SHOP", "Between stages"); Ticks.Clear(); Seen.Clear(); Now.Sim.Scrap = Math.Max(Now.Sim.Scrap, 120); int had = Now.Sim.Scrap; Before(Now.Find("up0"), 1.05f); _on = true; Hold(0.5f); Poke("up0", 0.5f); Check("Buy an upgrade: " + Now.Find("up0").Title, Now.Sim.Scrap < had && Now.Upgrades.Count > 0); Hold(0.7f); _on = false;
            Before(Now.Find("curse1"), 1.05f); _on = true; Hold(0.4f); Poke("curse1", 0.4f); Check("Pick a curse: " + Now.Find("curse1").Title, Now.Find("curse1").On); Hold(1f);
        }

        /// <summary>Up with both hands, and then the dive.</summary>
        private static void Leap(NV way)
        {
            var arms = new ArmDriver(); float speed = _handSpeed; _handSpeed = 99; _acted = true; bool off = false; int air = 0;
            for (int i = 0; i < 72 * 3; i++)
            {
                ApeMotor m = Me.Motor; bool ready = m.Contact > ApeMotor.CleanPush; ApeInput a = arms.Step(m, !off && (ready || arms.Pushing) ? way * 3.6f + M.Up * 5.6f : (NV?)null, way, Dt, false, true); if (arms.Pushing) off = true; Arms(a, arms.Pushing);
                if (off && !arms.Pushing) air++; _dive = air > 14 && air < 26; _aim = U(M.Norm(way + M.Up * 0.12f, way)); _busy = air > 14 && air < 34; if (air > 14) { _wantL = way * 0.7f - Side(_yaw) * 0.25f + M.Down * 0.05f; _wantR = way * 0.7f + Side(_yaw) * 0.25f + M.Down * 0.05f; } Step(); if (air > 40 && m.OnGround) break;
            }
            _dive = _busy = _acted = false; _handSpeed = speed; Check("Dive", Had(EvKind.Dive));
        }

        private static void Race(int stage, Mode mode, string title, string sub)
        {
            Enter(stage, mode); Cap(title, sub); Clear(); Skip(3, () => Now.Sim.Countdown <= 1.1f); _on = true; NV from = Me.Head; Hold(3, () => Now.Sim.Countdown <= 0); Autopilot p = Pilot(null, 4.5f); Check(Now.Sim.Map.Name + (mode == Mode.LastLap ? $": {Now.Sim.Apes.Count(a => !a.IsDummy)} apes racing" : ": two curses picked by the day"), Now.Mode == mode && (Me.Head - from).Length() > 8 && (mode == Mode.LastLap ? Now.Sim.Apes.Count > 4 : Now.Curses.Count > 0)); Pilot(p, 3f);
        }

        private static void Hunt()
        {
            for (int toss = 0; toss < 12; toss++) { Enter(1, Mode.Hunt); if (!Me.IsBeast) break; }
            Cap("HUNT", "One of them is the beast"); Clear(); Skip(4, () => Now.Sim.Countdown <= 0.4f); _on = true; Autopilot p = Pilot(null, 4.5f); Check("Run from the beast", !Me.IsBeast && Now.Sim.Apes.Count(a => a.IsBeast) == 1); Hold(0.1f); _on = false;
            Ape beast = Now.Sim.Apes.First(a => a.IsBeast); Ape Prey() => Now.Sim.Apes.FirstOrDefault(a => a.HeldBy == -2 - beast.Id); Pilot(p, 60, _ => Prey() != null); Ape v = Prey(); if (v == null) { Check("The beast rips somebody", false); return; }
            Vector3 way = Quaternion.Euler(0, 35, 0) * new Vector3(1, 0, 0); Vector3 mid = U((v.Head + beast.Head) * 0.5f); _cam = () => { mid = Vector3.Lerp(mid, U((v.Alive ? v.Head + beast.Head : beast.Head * 2) * 0.5f), 0.1f); return (mid + way * 2.1f + Vector3.up * 0.5f, mid - Vector3.up * 0.2f, 60); };
            Seen.Clear(); Ticks.Clear(); _on = true; bool Rip(Ev e) => e.Kind == EvKind.RipArm || e.Kind == EvKind.RipHead || e.Kind == EvKind.RipHalf; Pilot(p, 5, _ => Seen.Any(Rip)); Pilot(p, 0.3f); Check("The beast rips somebody apart", Seen.Any(Rip)); Pilot(p, 1.8f); _cam = null;
        }

        /// <summary>One enemy on its own, doing the one thing only it can do.</summary>
        private static void Trick(Foe kind)
        {
            int stage = kind == Foe.Lootie || kind == Foe.Bulby || kind == Foe.Boxy ? 1 : kind == Foe.Magno || kind == Foe.Ticky || kind == Foe.Bomby ? 2 : 0; Enemy e = Meet(stage, kind); string name = Zurbax.Core.Sim.FoeNames[(int)kind], skill = Zurbax.Core.Sim.FoeSkills[(int)kind];
            Cap(name, char.ToUpper(skill[0]) + skill.Substring(1).ToLowerInvariant()); Clear(); _fov = 64; e.Pos = Me.Head + M.Forward * (kind == Foe.Lootie ? 2.1f : kind == Foe.Boxy ? 6.5f : kind == Foe.Ticky ? 3.6f : 5f) + (kind == Foe.Boxy ? M.Down * 0.1f : kind == Foe.Lootie ? M.Down * 0.25f : M.Up * 0.4f); e.Spot = e.Pos; e.Next = kind == Foe.Lootie ? 1.2f : 0.5f; if (kind == Foe.Bomby) e.Trick = Zurbax.Core.Sim.Throws;
            if (kind == Foe.Shreddy) { e.Next = 999; _cam = () => (U(Me.Head) + _close, U(Me.Head) + Vector3.up * (_bare ? 1.1f : 0.4f), _bare ? 58 : 46); }
            float up = kind == Foe.Boxy || kind == Foe.Lootie || kind == Foe.Disc ? 0 : 0.4f, done = -1; int away = 0; Face(e.Pos + M.Up * up, true); _on = kind != Foe.Shreddy; _turn = 9; bool struck = false; float scrap = Now.Sim.Scrap = 80, lost = 0;
            bool Did() => kind switch
            {
                Foe.Cubey => struck, Foe.Disc => struck && e.State != FoeState.Strike, Foe.Shreddy => Had(EvKind.WormUp) && struck, Foe.Marsh => Had(EvKind.Goo), Foe.Bomby => Had(EvKind.Toss) && Had(EvKind.Boom), Foe.Toasty => Had(EvKind.Pop),
                Foe.Lootie => Had(EvKind.Steal), Foe.Magno => Had(EvKind.Pull), Foe.Ticky => Had(EvKind.Rewind), Foe.Bulby => Had(EvKind.Flash), Foe.Boxy => away >= 2 && Had(EvKind.Scrape), _ => false
            };
            for (int f = 0; f < 72 * (kind == Foe.Shreddy ? 20 : 9); f++)
            {
                if (Me.Hp < 30) Me.Hp = 30; struck |= e.State == FoeState.Strike; lost = Math.Max(lost, scrap - Now.Sim.Scrap);
                if (kind == Foe.Shreddy) { if (f == 72) e.Next = 0; _on |= Had(EvKind.WormUp); }
                if (kind == Foe.Boxy) { bool look = f < 72 || f > 118; if (f == 140 && (e.Pos - Me.Head).Length() < 4.8f) away = 2; if (look) Face(e.Pos); else { _wantYaw = _yaw + 0; NV b = Me.Head * 2 - e.Pos; Face(b); } } else if (!(e.Gone || kind == Foe.Shreddy)) Face(e.Pos + M.Up * up);
                Rest(); Step(); if (done < 0 && Did()) { done = f; Check(name + " " + skill.ToLowerInvariant(), true); }
                if (done >= 0 && f > done + 72 * (kind == Foe.Shreddy ? 2.6f : 1.3f)) break;
            }
            if (done < 0) Check(name + " " + skill.ToLowerInvariant(), false); _on = false; _cam = null; _turn = 6; _fov = 0;
            if (kind != Foe.Cubey) return;
            // And what you can do to them.
            e = Meet(0, Foe.Cubey); Cap("FIGHT BACK", "Dazed enemies can be ripped too"); Clear(); e.Pos = Me.Head + M.Forward * 0.75f; e.Vel = default; Now.Sim.StunFoe(0); Face(e.Pos, true); _on = true; Hold(0.25f); _wantL = e.Pos - Side(_yaw) * 0.2f - Me.Head; Reach(false, () => e.Pos + Side(_yaw) * 0.2f, 0.3f); _gripL = _gripR = true; Hold(0.1f); float fast = _handSpeed; _handSpeed = 1.3f; _wantL -= Side(_yaw) * 0.6f; _wantR += Side(_yaw) * 0.6f; Hold(1.3f, () => Had(EvKind.FoeRip)); Hold(0.1f); Check("Rip an enemy apart", Had(EvKind.FoeRip)); _handSpeed = fast; Rest(); Hold(1.2f); _gripL = _gripR = _on = false;
        }

        private static void Dark()
        {
            Enemy e = Meet(1, Foe.Corrupt); e.Next = 999; Cap("CORRUPT", "The secret event"); Clear(); NV Spot(float yaw, float far) => Me.Head + Flat(yaw) * far + M.Up * 0.3f; _turn = 5; float yaw = 0, far = 7; Face(Spot(0, 7), true); _on = true; bool dark = false, torch = false;
            for (int f = 0; f < 72 * 13; f++)
            {
                float t = f / 72f; Me.Hp = Math.Max(Me.Hp, 45); if (t < 3) { yaw = 0; far = 6 - t * 0.6f; } else if (t < 6.4f) { yaw = 70; far = 6; } else { yaw = 48 + Mathf.Sin(t) * 6; far = Mathf.Max(3.4f, 6 - (t - 6.4f) * 1.3f); }
                if (t < 9.0f) { e.Pos = Spot(yaw, far); e.Vel = default; e.Next = 999; } else if (e.State == FoeState.Drift && e.Next > 0) e.Next = 0;
                if (t < 3.6f) Face(e.Pos); else if (t < 6.8f) { _wantYaw = -24 + (t - 3.6f) * 22; _wantPitch = 6; } else Face(e.Pos); Rest(); Step();
                if (!dark && Now.Sim.Dark >= 1) { dark = true; Check("Blackout when Corrupt appears", true); } if (!torch && Now.Sim.Torch) { torch = true; Check("Flashlight comes on", true); }
                if (Had(EvKind.RipArm) || t > 12) { Hold(0.2f); Check("Corrupt takes an arm", Had(EvKind.RipArm) && Me.Arms < 2); Hold(1.6f); break; }
            }
            if (!dark || !torch) Check("Blackout and flashlight", false); _turn = 6;
        }

        private static void Cheat()
        {
            Enter(0, Mode.DiveRun); Cap("ANTICHEAT", "Now somebody cheats: a teleport hack"); Clear(); _on = true; Autopilot p = Pilot(null, 4.2f); int strikes = Now.Me.Strikes; Me.Motor.Teleport(Me.Head + new NV(0, 3, 26), Me.Motor.RigYaw, new ApeInput { Left = _l, Right = _r }); Pilot(p, 3, _ => Now.Me.Strikes > strikes);
            Hold(0.2f); Check("Caught: " + (Now.FairLog.Count > 0 ? Now.FairLog[0].ToLowerInvariant() : "nobody"), Now.FairLog.Contains("TELEPORT HACK")); Hold(0.4f); Check("The run is thrown out", Now.Sim.OverCause == Cause.Cheat && Now.Me.Strikes == strikes + 1); Hold(2.4f); _on = false;
            Cap("ANTICHEAT", "Starting with a mod loader installed"); Ticks.Clear(); Integrity.Pretend = Inspector.Check(new Evidence { Assemblies = new[] { "MelonLoader" } }); _on = false; Boot(null, false); _on = true; Hold(4.2f); Check("The game refuses to start", !Field<bool>("_ready")); Hold(1.8f); Integrity.Pretend = default;
        }
    }
}
