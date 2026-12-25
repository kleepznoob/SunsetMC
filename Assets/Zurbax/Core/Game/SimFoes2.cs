using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>The other six: Toasty, Lootie, Magno, Ticky, Bulby and Boxy. One trick each, and one way out of it.</summary>
    public sealed partial class Sim
    {
        /// <summary>How far Ticky's alarm reaches, how many seconds it puts you back, and how long it rings first.</summary>
        public const float AlarmReach = 5f, Rewinds = 3f, AlarmTime = 1.7f;
        public const float PullTime = 2.6f, FlashAt = 1.3f, FlashTime = 2.6f, ToastHeals = 15f;
        private const int Pocket = 25;

        /// <summary>Seconds until you can see again after a flash.</summary>
        public float Blind { get; private set; }

        /// <summary>Where you stood, ten times a second, but only while you really stood or held on somewhere.</summary>
        private struct Was { public Vector3 Head; public double At; }
        private readonly Was[] _past = new Was[64];
        private int _pastCount, _pastMoved = -1;

        private void StepSenses(float dt)
        {
            Ape a = Me; if (Blind > 0) Blind = a.Alive ? Math.Max(0, Blind - dt) : 0;
            if (a.Motor == null || Safe) return;
            if (a.Moved != _pastMoved || !a.Alive) { _pastMoved = a.Moved; _pastCount = 0; }
            if (!a.Alive || a.HeldBy != -1 || !(a.Motor.OnGround || a.Motor.Touching)) return;
            if (_pastCount > 0 && Time - _past[(_pastCount - 1) % _past.Length].At < 0.1) return;
            _past[_pastCount++ % _past.Length] = new Was { Head = a.Head, At = Time };
        }

        /// <summary>Puts you back where you stood three seconds ago.</summary>
        private void Rewind(Ape a)
        {
            if (a.Motor == null) { a.Stun = Math.Max(a.Stun, 1.2f); return; }
            int from = Math.Max(0, _pastCount - _past.Length), pick = -1;
            for (int k = _pastCount - 1; k >= from; k--)
            {
                // Only where there is still something to stand on: floors crumble, and rafts float off.
                Was w = _past[k % _past.Length]; if (!World.SphereCast(w.Head, w.Head + M.Down * 2.4f, 0.15f, out _)) continue;
                pick = k; if (Time - w.At >= Rewinds) break;
            }
            if (pick < 0) return;
            Vector3 head = _past[pick % _past.Length].Head, look = a.Look;
            Place(a, head + M.Down * (ApeMotor.RestHeight + 0.12f), a.Motor.RigYaw, RealPose); a.Look = look; a.Safe = Math.Max(a.Safe, 0.8f); _pastCount = 0; _pastMoved = a.Moved;
            Say(EvKind.Rewind, a.Head, a.Id);
        }

        /// <summary>Is it in front of an ape's eyes, with nothing in between?</summary>
        public bool Sees(Ape a, Vector3 p)
        {
            Vector3 to = p - a.Head; float d = to.Length(); if (d < 0.8f) return true; to /= d;
            return Vector3.Dot(M.Norm(a.Look, M.Forward), to) > 0.42f && (d < 1.6f || !World.SphereCast(a.Head + to * 0.3f, p - to * 0.7f, 0.05f, out _));
        }

        /// <summary>A place on the way, a bit ahead of an ape.</summary>
        private Vector3 Ahead(Ape a, float far, float up) => Map.At(Math.Min(Map.Length - 2f, a.Distance + far), out _) + M.Up * up;
        private bool Passed(Ape a, Vector3 spot, float by) => a.Distance > Map.Progress(spot, out _) + by;

        // ---------------------------------------------------------------- Toasty: two slices, up and down on your head

        private void StepToasty(Enemy e, Ape a, float d, Vector3 fwd, Vector3 side, float dt)
        {
            Float(e, a.Head + fwd * 5.5f + side * 2f * M.Sin((float)Time * 0.7f) + M.Down * 0.2f, e.State == FoeState.Drift ? 7f : 3f, dt);
            if (e.State == FoeState.Drift) { if (e.Next <= 0 && d < 10f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); } }
            else if (e.State == FoeState.Warn)
            {
                if (e.T < 0.9f) return;
                for (int k = -1; k <= 1; k += 2)
                {
                    const float t = 1.15f; Vector3 from = e.Pos + M.Up * 0.9f + side * (0.27f * k), goal = a.Chest + a.Vel * 0.5f + side * (k < 0 ? 0 : (Rng.Chance(0.5f) ? 1 : -1) * Rng.Range(0.6f, 1.1f));
                    Shoot(new Shot { Pos = from, Vel = (goal - from) / t + M.Up * (9.81f * 0.5f * t), Life = 2.6f, Toast = true });
                }
                Say(EvKind.Pop, e.Pos, a.Id); e.Go(FoeState.Strike);
            }
            else if (e.T > 0.6f) e.Calm(Rng.Range(3.5f, 5.5f));
        }

        // ---------------------------------------------------------------- Lootie: looks like scrap, bites, and runs off with yours

        private void StepLootie(int i, Enemy e, Ape a, Vector3 to, float d, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                if (e.Spot == Vector3.Zero || d > 26f || Passed(a, e.Spot, 4f)) e.Spot = Ahead(a, Rng.Range(9f, 13f), 1.15f);
                e.Vel = Vector3.Zero; e.Pos = e.Spot + M.Up * (0.05f * M.Sin((float)Time * 2.4f));
                if (e.Next <= 0 && d < 2.2f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            }
            else if (e.State == FoeState.Warn) { e.Aim = M.Norm(to, M.Forward); if (e.T > 0.35f) e.Go(FoeState.Strike); }
            else if (e.State == FoeState.Strike)
            {
                e.Aim = M.Norm(e.Aim + M.Norm(to, e.Aim) * Math.Min(1, dt * 5f), e.Aim); e.Pos += e.Aim * 11f * dt;
                if (Touches(e, a))
                {
                    if (!Bite(i, a, 8, Cause.Lootie, e.Aim * 3f + M.Up * 2f)) { if (e.Stun <= 0) Hide(e, 3f); return; }
                    e.Trick = a == Me ? Math.Min(Scrap, Pocket) : 0; Scrap -= e.Trick; e.Lap = a.Distance + 2f; e.Go(FoeState.Angry); Say(EvKind.Steal, e.Pos, a.Id, e.Trick);
                }
                else if (e.T > 0.8f) Hide(e, 3f);
            }
            else
            {
                // Off along the track with it, a bit slower than an ape in a hurry. Catch it and you get twice as much back.
                e.Lap += 5.4f * dt; Float(e, Map.At(Math.Min(Map.Length - 1f, e.Lap), out _) + M.Up * (0.9f + 0.35f * Math.Abs(M.Sin((float)Time * 9f))), 9f, dt); e.Aim = M.Norm(e.Vel, e.Aim);
                bool caught = d < 1.2f || a.LeftArm && (a.HandL - e.Pos).Length() < 0.9f || a.RightArm && (a.HandR - e.Pos).Length() < 0.9f;
                if (e.T > 0.7f && caught) StunFoe(i); else if (e.T > 10f || e.Lap > Map.Length - 1f) Hide(e, Rng.Range(4f, 7f));
            }
        }

        private void Hide(Enemy e, float wait) { e.Trick = 0; e.Spot = Vector3.Zero; e.Calm(wait); }

        // ---------------------------------------------------------------- Magno: switches itself on and drags you in

        private void StepMagno(int i, Enemy e, Ape a, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head + fwd * 6f + side * 2.4f * M.Sin((float)Time * 0.6f + 1) + M.Up * (0.9f + 0.3f * M.Sin((float)Time * 1.9f)), 7.5f, dt);
                if (e.Next <= 0 && d < 11f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
                return;
            }
            e.Vel *= Math.Max(0, 1 - 5 * dt); e.Pos += e.Vel * dt;
            if (e.State == FoeState.Warn) { if (e.T > 0.9f) { e.Go(FoeState.Strike); e.Shots = 0; } return; }
            // It sinks to where you are, so you end up on it and not under it.
            e.Pos.Y += M.Clamp(a.Chest.Y + 0.25f - e.Pos.Y, -2.4f * dt, 2.4f * dt); Vector3 way = M.Norm(e.Pos - a.Chest, M.Up);
            // Whoever holds on to something stays where they are.
            if (a.Motor != null && a.Safe <= 0 && d < 16f && Vector3.Dot(a.Motor.Velocity, way) < 9f) a.Motor.Push(way * (24f * dt));
            if ((int)(e.T * 10) >= e.Shots) { e.Shots++; Say(EvKind.Pull, e.Pos, a.Id, e.Shots); }
            if (Touches(e, a) || (e.Pos - a.Chest).Length() < 1.55f) { Bite(i, a, 14, Cause.Magno, -way * 7f + M.Up * 3f); if (e.Stun <= 0) e.Calm(Rng.Range(5f, 7f)); }
            else if (e.T > PullTime) { if (a.IsBot && Rng.Chance(0.4f)) Bite(i, a, 14, Cause.Magno, Vector3.Zero); if (e.Stun <= 0) e.Calm(Rng.Range(4.5f, 6.5f)); }
        }

        // ---------------------------------------------------------------- Ticky: be gone when it goes off, or do it again

        private void StepTicky(int i, Enemy e, Ape a, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head + fwd * 4.1f + side * 1.8f * M.Sin((float)Time * 0.8f) + M.Up * 0.4f, 8.5f, dt);
                if (e.Next <= 0 && d < 5f) { e.Go(FoeState.Warn); Say(EvKind.Alarm, e.Pos, a.Id); }
                return;
            }
            // It stays where it is while it rings, so it is up to you to get away from it.
            e.Vel *= Math.Max(0, 1 - 9 * dt); e.Pos += e.Vel * dt;
            if (e.T < AlarmTime) return;
            Send(NoteKind.Alarm, null, i, 0, e.Pos); if (!Ring(i, e.Pos)) e.Calm(Rng.Range(6f, 9f));
        }

        /// <summary>It goes off. True when somebody parried it.</summary>
        private bool Ring(int i, Vector3 at)
        {
            foreach (Ape b in Apes)
            {
                if (!b.Alive || b.Far || b.Finished || b.HeldBy != -1 || (b.Chest - at).Length() > AlarmReach) continue;
                if (b.Parry > 0) { Parried(b); StunFoe(i); return true; }
                if (b.Safe <= 0) Rewind(b);
            }
            return false;
        }

        /// <summary>The flash. True when the one it was meant for looked.</summary>
        private bool Blinded(Vector3 at, Ape prey)
        {
            bool hit = false;
            foreach (Ape b in Apes) if (b.Alive && !b.Far && !b.Finished && b.Safe <= 0 && (b.Head - at).Length() < 14f && Sees(b, at)) { hit |= b == prey; if (b == Me) Blind = FlashTime; else b.Stun = Math.Max(b.Stun, 1f); }
            return hit;
        }

        // ---------------------------------------------------------------- Bulby: look away, or see nothing at all for a while

        private void StepBulby(int i, Enemy e, Ape a, Vector3 to, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head + fwd * 5.5f + side * 2.6f * M.Sin((float)Time * 0.5f + 2) + M.Up * (0.5f + 0.25f * M.Sin((float)Time * 2.2f)), 8f, dt);
                if (e.Next <= 0 && d < 12f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            }
            else if (e.State == FoeState.Warn)
            {
                Float(e, a.Head + fwd * 5f + M.Up * 0.5f, 6f, dt); if (e.T < FlashAt) return;
                Send(NoteKind.Flash, null, i, 0, e.Pos); bool hit = Blinded(e.Pos, a);
                Say(EvKind.Flash, e.Pos, hit ? a.Id : -1);
                // Nobody looked, and all that light was for nothing.
                if (hit) { e.Aim = M.Norm(to, -fwd); e.Go(FoeState.Strike); } else StunFoe(i);
            }
            else
            {
                e.Aim = M.Norm(e.Aim + M.Norm(to, e.Aim) * Math.Min(1, dt * 1.6f), e.Aim); e.Pos += e.Aim * 10f * dt;
                if (Touches(e, a)) { Bite(i, a, 22, Cause.Bulby, e.Aim * 5f + M.Up * 3f); if (e.Stun <= 0) e.Calm(Rng.Range(6f, 8f)); }
                else if (e.T > 1.1f) e.Calm(Rng.Range(5f, 7f));
            }
        }

        // ---------------------------------------------------------------- Boxy: only a box, as long as you look at it

        private void StepBoxy(int i, Enemy e, Ape a, Vector3 to, float d, float dt)
        {
            if (e.State == FoeState.Strike)
            {
                e.Aim = M.Norm(to, e.Aim); e.Pos += e.Aim * 11f * dt;
                if (Touches(e, a)) { Bite(i, a, 28, Cause.Boxy, e.Aim * 6f + M.Up * 3.5f); if (e.Stun <= 0) { e.Spot = Vector3.Zero; e.Calm(Rng.Range(4f, 6f)); } }
                else if (e.T > 0.6f) e.Calm(2f);
                return;
            }
            if (e.State != FoeState.Drift) e.Go(FoeState.Drift);
            if (e.Next > 0 && e.Spot != Vector3.Zero && !Passed(a, e.Pos, 1f)) { Ground(e, 6f, dt); return; }
            if (e.Spot == Vector3.Zero || d > 24f || Passed(a, e.Pos, 16f)) { e.Spot = Ahead(a, Rng.Range(8f, 12f), e.Size); e.Pos = e.Spot; e.Next = Math.Max(e.Next, 0.5f); }
            Ground(e, 6f, dt); bool seen = Sees(a, e.Pos); e.Trick = seen ? 1 : 0;
            if (seen || e.Next > 0 || d > 15f) { e.Shots = 0; return; }
            e.Aim = M.Norm(M.Flat(to), M.Forward); e.Pos += e.Aim * 6.4f * dt;
            // You cannot see it coming, but you can hear it.
            e.Bump -= dt; if (e.Bump <= 0) { e.Bump = 0.55f; Say(EvKind.Scrape, e.Pos, a.Id); }
            if (d < 2.4f) e.Go(FoeState.Strike);
        }
    }
}
