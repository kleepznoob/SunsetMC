using System;
using System.Linq;
using Zurbax.Core;
using Zurbax.View;
using UnityEngine;
using static Preview.Loop;
using NV = System.Numerics.Vector3;

namespace Preview
{
    /// <summary>The shots for the trailer: the same player as in the film, without a word on the picture, and seen from better places.</summary>
    public static partial class Film
    {
        private const string Hud = "Messages,Wrist,Bars";
        private static bool _bare; private static Vector3 _close = new Vector3(6.6f, 3.4f, -7.2f);

        /// <summary>A camera that goes along, on the end of a spring. "side", "up" and "ahead" are from the player, who runs towards "ahead".</summary>
        private static void Along(float side, float up, float ahead, float fov, float stiff = 0.14f, float look = 0.1f)
        {
            Vector3 eye = default, at = default; float yaw = _yaw;
            _cam = () => { yaw = Mathf.LerpAngle(yaw, _yaw, 0.1f); Vector3 h = U(Me.Head), want = h + Quaternion.Euler(0, yaw, 0) * new Vector3(side, up, ahead); if (eye == default) { eye = want; at = h; } eye = Vector3.Lerp(eye, want, stiff); at = Vector3.Lerp(at, h, 0.35f); return (eye, at + Vector3.up * look, fov); };
        }

        /// <summary>Somewhere along the way, with the next stop in front.</summary>
        private static Autopilot From(float share)
        {
            Route r = Now.Sim.Route; int k = (int)((r.Stops.Count - 1) * share); while (r.Stops[k].Ring >= 0 || r.Stops[k].Rides >= 0) k++;
            Now.Sim.Place(Me, r.At(k, Now.Sim.Time), 0); _yaw = _wantYaw = M.YawOf(M.Flat(r.At(k + 1, Now.Sim.Time) - Me.Head)); Me.Hp = 100; var p = new Autopilot { Next = k + 1 }; Skip(0.3f); Pilot(p, 0); bool on = _on; _on = false; Pilot(p, 0.8f); _on = on; return p;
        }
        private static void Run(int stage, Mode mode, float share, float seconds) { Enter(stage, mode); Skip(5, () => Now.Sim.Countdown <= 0); Autopilot p = share <= 0 ? null : From(share); _on = true; Pilot(p, seconds); _on = false; _cam = null; }

        private static void Trailer(string clip)
        {
            _bare = true; _title = _sub = "";
            switch (clip)
            {
                case "t_wide":
                    Enter(0, Mode.DiveRun); Skip(5, () => Now.Sim.Countdown <= 1.6f); NV s0 = Me.Head; float t0 = FilmTime;
                    _cam = () => { float t = Mathf.Clamp01((FilmTime - t0) / 6f); return (U(s0) + Vector3.Lerp(new Vector3(1.1f, -0.1f, -2.4f), new Vector3(5.5f, 6.5f, -9f), t * t * (3 - 2 * t)), Vector3.Lerp(U(s0) + Vector3.forward * 3, U(Me.Head) + Vector3.forward * 6, t), 62); };
                    _on = true; Hold(3, () => Now.Sim.Countdown <= 0); Leap(M.Forward); Pilot(new Autopilot { Next = Now.Sim.Route.Nearest(Me.Head + M.Down * 0.7f, Now.Sim.Time) + 1 }, 3f); break;
                case "t_eyes0": _fov = 88; _nod = 17; Run(0, Mode.DiveRun, 0, 6); break;
                case "t_eyes2": _fov = 88; Run(2, Mode.LastLap, 0.3f, 6); break;
                case "t_front0": Enter(0, Mode.DiveRun); Skip(5, () => Now.Sim.Countdown <= 0); Autopilot p0 = From(0.35f); Along(1.2f, -0.1f, 3.4f, 58, 0.3f); _on = true; Pilot(p0, 6); break;
                case "t_pack": Enter(2, Mode.LastLap); Skip(5, () => Now.Sim.Countdown <= 0.8f); Along(-0.9f, 0.5f, 5.2f, 60, 0.12f); _on = true; Hold(2, () => Now.Sim.Countdown <= 0); Pilot(null, 5); break;
                case "t_rust": Enter(1, Mode.DiveRun); Skip(5, () => Now.Sim.Countdown <= 0); Along(1.5f, 1.3f, -3.6f, 70, 0.16f); Autopilot p1 = Pilot(null, 0.1f); _on = true; Pilot(p1, 8); break;
                case "t_burn": Enter(2, Mode.LastLap); Skip(5, () => Now.Sim.Countdown <= 0); Along(1.7f, 0.2f, 3.2f, 62, 0.25f); Autopilot p2 = Pilot(null, 3); _on = true; Pilot(p2, 7); break;
                case "t_worm": _close = new Vector3(3.4f, 0.7f, -5.4f); Trick(Foe.Shreddy); break;
                case "t_bomb": Trick(Foe.Bomby); break;
                case "t_foes": Trick(Foe.Marsh); Trick(Foe.Toasty); Trick(Foe.Disc); Trick(Foe.Bulby); break;
                case "t_cubey": Trick(Foe.Cubey); break;
                case "t_rip": Rip(); break;
                case "t_hunt": Hunt(); break;
                case "t_mon0": Beast(0, 1); break;
                case "t_mon2": Beast(2, 2); break;
                case "t_mon5": Beast(5, 0); break;
                case "t_glass": Glass(); break;
                case "t_five": FriendsShot(); break;
                default: throw new Exception("no clip called " + clip);
            }
            _on = false; _cam = null; _fov = 0; _nod = 4;
        }

        /// <summary>The burning one looks into the mirror, and comes closer.</summary>
        private static void Glass()
        {
            Open(30); Now.Press("monster5"); Now.Mode = Mode.Monster; Skip(0.4f); Stand(new NV(0, 0.02f, -7.3f), new NV(0, 0.85f, -9.12f)); _fov = 62; Skip(0.6f); _on = true; _handSpeed = 6;
            for (int i = 0; i < 72 * 3; i++) { float t = i / 72f; NV s = Side(_yaw), f = Flat(_yaw); float up = t < 0.9f ? -0.35f : 0.12f + 0.05f * Mathf.Sin(t * 13); _wantL = f * 0.35f - s * (t < 0.9f ? 0.3f : 0.62f) + M.Up * up; _wantR = f * 0.35f + s * (t < 0.9f ? 0.3f : 0.62f) + M.Up * (up + (t < 0.9f ? 0 : 0.06f * Mathf.Cos(t * 15))); _fov = 62 - t * 7; Step(); }
            _handSpeed = 4;
        }

        /// <summary>Being the monster, through its own eyes, whenever somebody is near.</summary>
        private static void Beast(int kind, int stage)
        {
            Open(30); Now.Press("monster" + kind); Skip(0.3f); Now.Mode = Mode.Monster; Now.Vote(0, stage); Skip(40, () => { if (Now.Phase == Phase.Lobby) for (int i = 0; i < Now.Sim.Apes.Count; i++) Now.Vote(i, stage); return Now.Phase == Phase.Stage; });
            _yaw = _wantYaw = M.YawOf(M.Flat(Me.Look)); _fov = 84; var h = new Hunter(); int kills = 0; float since = 9, start = 0; _handSpeed = 99; _turn = 5; _acted = true;
            for (int f = 0; f < 72 * 100 && Now.Phase == Phase.Stage && kills < 3; f++)
            {
                bool near = Now.Sim.Apes.Any(a => a != Me && a.Alive && !a.Out && (a.Head - Me.Head).Length() < 5f && NV.Dot(M.Norm(M.Flat(a.Head - Me.Head), M.Forward), Flat(_yaw)) > 0.6f);
                bool film = near || since < 0.9f; if (film && !_on) { start = FilmTime; Seen.Clear(); } if (!film && _on) Console.WriteLine($"   {start:0.0} to {FilmTime:0.0}"); _on = film;
                PlayerInput i = h.Step(Now.Sim, Dt); System.Numerics.Quaternion q = M.Yaw(Me.Motor.RigYaw); _wantL = M.Rotate(q, i.Pose.Left - i.Pose.Head); _wantR = M.Rotate(q, i.Pose.Right - i.Pose.Head); _gripL = i.GripL; _gripR = i.GripR; _dive = i.Dive; _super = i.Super; _aim = U(i.Aim);
                NV look = M.Flat(i.Pose.Look); if (look.Length() > 0.1f) _wantYaw = M.YawOf(look); _wantPitch = 6; Step(); since += Dt;
                foreach (Ev e in Now.Events) { if (e.Kind == EvKind.Power) Console.WriteLine($"   power {FilmTime:0.0}"); if (_on && (e.Kind == EvKind.RipHalf || e.Kind == EvKind.RipHead || e.Kind == EvKind.RipArm)) { Console.WriteLine($"   {e.Kind} {FilmTime:0.0}"); if (since > 0.9f) kills++; since = 0; } }
            }
            _gripL = _gripR = _dive = _super = _acted = false; _aim = Vector3.zero; _handSpeed = 4; _turn = 6;
        }

        private static void FriendsShot()
        {
            Open(); Now.Press("hat11"); Now.Press("outfit7"); Skip(0.4f); Stand(new NV(0, 0.02f, -7.6f), new NV(0, 0.85f, -9.12f)); _fov = 50; Microphone.Talking = true; Skip(0.6f); _on = true;
            for (int i = 0; i < 72 * 2.4f; i++) { float t = i / 72f; NV s = Side(_yaw), f = Flat(_yaw); _wantR = f * 0.34f + s * (0.36f + 0.1f * Mathf.Sin(t * 9)) + M.Up * 0.05f; _wantL = f * 0.3f - s * 0.3f + M.Down * 0.3f; Step(); }
            Microphone.Talking = false; _on = false; _fov = 0; Rest();
            Stand(new NV(0, 0.02f, -4.6f), new NV(0, 0.85f, 0)); // away from the glass, or your twin sticks an arm out of it
            Ape b = Now.Sim.Apes.First(a => a.IsBot && !a.IsDummy); Now.Sim.Bring(b); NV toward = M.Norm(M.Flat(b.Head - Me.Head), M.Forward); Stand(b.Head - toward + M.Down * 0.72f, b.Head); b.Wait = 6; Skip(0.5f);
            Vector3 mid = U((b.Head + Me.Head) * 0.5f), way = Quaternion.LookRotation(U(toward)) * Vector3.right; _cam = () => (mid - way * 2.2f + Vector3.up * 0.2f, mid - Vector3.up * 0.05f, 52); // on the side of the hands that meet
            Seen.Clear(); _on = true; Hold(0.3f);
            for (int go = 0; go < 3 && !Had(EvKind.Clap); go++) { Face(b.Head); Reach(true, () => b.HandR + M.Up * 0.1f - toward * 0.36f, 0.3f); Reach(true, () => b.HandR + toward * 0.04f, 0.08f); Reach(true, () => b.HandR - toward * 0.1f, 0.12f); Hold(0.15f); Rest(); Hold(0.2f); }
            Hold(1.0f);
        }
    }
}
