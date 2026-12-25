using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>What the monster you play can do with the right trigger. The six that you can be are the first six enemies.</summary>
    public sealed partial class Sim
    {
        public const int Monsters = 6;
        /// <summary>Seconds until each can do it again, in the order of the Foe list.</summary>
        public static readonly float[] PowerWait = { 8f, 9f, 13f, 7f, 8f, 11f };
        private const float DigTime = 0.8f, ReachFar = 12f;

        /// <summary>Seconds until the power is back.</summary>
        public float PowerIn { get; private set; }
        /// <summary>Above zero while you are under the ground.</summary>
        public float Digging { get; private set; }
        /// <summary>The ape on the end of Corrupt's arm, or 0.</summary>
        public int Reached => _reached;
        private int _reached; private float _reachFor; private Vector3 _digTo; private float _digYaw;

        private bool UsePower(Ape a, Vector3 aim)
        {
            if (PowerIn > 0 || Digging > 0 || a.Stun > 0 || Over) return false;
            bool right = a.RightArm; Vector3 from = right ? a.HandR : a.HandL, side = M.Norm(new Vector3(aim.Z, 0, -aim.X), M.Right); float wait = PowerWait[a.Monster];
            void Fire(Vector3 vel) => Shoot(new Shot { Pos = from, Vel = vel, Life = 3.2f, Mine = (byte)(a.Monster + 1) });
            switch ((Foe)a.Monster)
            {
                case Foe.Cubey: for (int k = -1; k <= 1; k++) Fire(M.Norm(aim + side * (k * 0.16f), aim) * 15f + M.Up * 2f); break;
                case Foe.Disc: Fire(aim * 18f); break;
                case Foe.Marsh: Fire(aim * 15f + M.Up * 2.5f); break;
                case Foe.Bomby:
                    for (int i = Map.Spots.Count; i < Blasts.Length; i++) if (Blasts[i].Gone) { Blasts[i] = new Blast { Pos = from, Vel = aim * 11f + M.Up * 3f, HeldBy = -1, Lit = true, Loose = true, Fuse = 1.7f }; Send(NoteKind.Toss, a, i, 0, from, Blasts[i].Vel, 1.7f); break; }
                    break;
                case Foe.Shreddy: Dig(a, aim); break;
                default:
                    _reached = Grabbable(a, aim); _reachFor = 0; if (_reached == 0) { wait = 3f; break; }
                    if (Apes[_reached].Parry > 0 && !Apes[_reached].Far) { Parried(Apes[_reached]); Daze(); }
                    break;
            }
            PowerIn = wait; Say(EvKind.Power, from, a.Id, a.Monster, _reached > 0 ? 1 : 0.5f, aim); return true;
        }

        private void StepPowers(float dt)
        {
            if (PowerIn > 0) PowerIn -= dt;
            if (Digging > 0 && (Digging -= dt) <= 0)
            {
                Digging = 0; Place(Me, _digTo, _digYaw); Say(EvKind.Dig, _digTo, 0, 1); Send(NoteKind.Bowl, Me, 0, 0, _digTo + M.Up * 0.5f); Bowl(_digTo + M.Up * 0.5f, 2.9f, Cause.Shreddy);
            }
            if (_reached <= 0) return;
            Ape v = Apes[_reached]; _reachFor += dt; Vector3 to = Me.Head + M.Norm(M.Flat(Me.Look), M.Forward) * 0.85f + M.Down * 0.05f, d = to - v.Head; float len = d.Length();
            if (!v.Alive || _reachFor > 1.4f || Me.Stun > 0) { _reached = 0; return; }
            // Somebody real is pulled in on their own machine. All we have to do is hold on.
            if (v.Far) { if (len < 0.6f) _reached = 0; return; }
            v.Stun = 0.3f; v.Yell = 0.4f; v.Head += M.ClampMag(d, 14f * dt); v.Moved++;
            if (len < 0.35f) { _reached = 0; v.Stun = 1.3f; }
        }

        /// <summary>Everybody this close is knocked over.</summary>
        private void Bowl(Vector3 at, float far, Cause why)
        {
            for (int i = 0; i < Apes.Count; i++) { Ape v = Apes[i]; if (v.Alive && !v.IsBeast && (v.Chest - at).Length() < far && Hurt(v, 10, why, M.Norm(M.Flat(v.Chest - at), M.Forward) * 3f + M.Up * 2f, out _)) v.Stun = Math.Max(v.Stun, 1.3f); }
        }

        /// <summary>Under the ground and out again, next to whoever is most where you point.</summary>
        private void Dig(Ape a, Vector3 aim)
        {
            Vector3 way = M.Norm(M.Flat(aim), M.Norm(M.Flat(a.Look), M.Forward)), goal = a.Head + way * 10f; float best = 1e9f; bool found = false;
            for (int i = 1; i < Apes.Count; i++)
            {
                Ape v = Apes[i]; if (!v.Alive) continue;
                Vector3 d = M.Flat(v.Head - a.Head); float len = d.Length(), s = len + 22f * (1 - Vector3.Dot(way, M.Norm(d, way)));
                if (len < 22f && s < best && s < 34f) { best = s; goal = v.Head; found = true; }
            }
            int stop = -1; best = 1e9f;
            for (int i = 0; i < Route.Stops.Count; i++) { float d = (Route.Stops[i].Pos + M.Up * 0.8f - goal).Length(), s = Math.Abs(d - (found ? 1.7f : 0)); if (s < best) { best = s; stop = i; } }
            _digTo = Route.Stops[stop].Pos; _digYaw = M.YawOf(found ? M.Norm(M.Flat(goal - _digTo), way) : way); Digging = DigTime; Say(EvKind.Dig, a.Head + M.Down * 0.6f, 0);
        }

        /// <summary>The first ape close to where you point, with nothing in between.</summary>
        private int Grabbable(Ape a, Vector3 aim)
        {
            int best = 0; float least = 1e9f;
            for (int i = 1; i < Apes.Count; i++)
            {
                Ape v = Apes[i]; if (!v.Alive || v.Safe > 0) continue;
                Vector3 d = v.Chest - a.Head; float along = Vector3.Dot(d, aim), off = (d - aim * along).Length();
                if (along < 0.5f || along > ReachFar || off > 0.75f + along * 0.05f || along > least || World.SphereCast(a.Head, v.Head, 0.1f, out _)) continue;
                least = along; best = i;
            }
            return best;
        }

        /// <summary>Cubes, the disc and goo that you threw. True when it is gone.</summary>
        private bool StepMine(ref Shot s, float dt)
        {
            Foe kind = (Foe)(s.Mine - 1); s.Life -= dt; s.Age += dt; bool back = kind == Foe.Disc && s.Age > 0.7f;
            if (kind != Foe.Disc) s.Vel.Y -= (kind == Foe.Cubey ? 9.81f : 6f) * dt;
            if (back) { Ape by = Apes[s.By]; Vector3 home = (by.RightArm ? by.HandR : by.HandL) - s.Pos; if (home.Length() < 0.7f) { Say(EvKind.Pop, s.Pos, 0); return true; } s.Vel = Vector3.Lerp(s.Vel, M.Norm(home, M.Up) * 20f, Math.Min(1, dt * 8f)); }
            Vector3 to = s.Pos + s.Vel * dt;
            for (int k = 0; k < Apes.Count; k++)
            {
                Ape a = Apes[k]; if (!a.Alive || a.IsBeast || (a.Chest - to).Length() > 0.6f && (a.Head - to).Length() > 0.5f) continue;
                if ((s.Hit & 1 << k) != 0) continue; s.Hit |= 1 << k;
                bool hit = Hurt(a, kind == Foe.Disc ? 15 : 10, (Cause)((int)Cause.Cubey + (int)kind), M.Norm(s.Vel, M.Up) * 3f, out bool parried);
                if (kind == Foe.Disc) { if (hit && a.Alive) { RipArm(a, a.LeftArm && (!a.RightArm || Rng.Chance(0.5f)), Cause.Disc, s.Vel * 0.3f); if (Me.IsBeast) Me.Rips++; if (a.Arms == 0) Die(a, Cause.Disc, s.Vel * 0.3f); else a.Stun = Math.Max(a.Stun, 0.7f); } if (parried) s.Age = 9; continue; }
                if (kind == Foe.Marsh) { Splatter(to); return true; }
                if (hit) a.Stun = Math.Max(a.Stun, 1.5f);
                Say(EvKind.Pop, to); return true;
            }
            if (!back && World.SphereCast(s.Pos, to, kind == Foe.Cubey ? 0.22f : 0.12f, out Hit h))
            {
                if (kind == Foe.Marsh) { Splatter(h.Center); return true; }
                if (kind == Foe.Disc) { s.Age = 1; s.Vel = Vector3.Reflect(s.Vel, h.Normal) * 0.5f; Say(EvKind.Scrape, h.Center); return false; }
                // It rolls on until it runs out of bounce.
                s.Pos = h.Center; s.Vel = Vector3.Reflect(s.Vel, h.Normal) * (h.Normal.Y > 0.6f ? 0.85f : 0.5f); Say(EvKind.Shove, h.Center, -1, 0, 0.3f); return s.Life <= 0;
            }
            s.Pos = to; if (s.Life > 0) return false;
            Say(EvKind.Pop, s.Pos); return true;
        }

        /// <summary>Goo on everybody around: half speed for a good while.</summary>
        private void Splatter(Vector3 at)
        {
            Say(EvKind.Splat, at);
            for (int i = 0; i < Apes.Count; i++) { Ape v = Apes[i]; if (v.Alive && !v.Far && !v.IsBeast && (v.Chest - at).Length() < 2.6f) { v.Sticky = 5f; v.Tired = true; v.Stamina = 0; Say(EvKind.Splat, v.Head, i); } }
        }
    }
}
