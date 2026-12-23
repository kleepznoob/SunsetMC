using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>The six from the game maker's own drawings, two easy, two medium, two hard.</summary>
    public enum Foe : byte { Cubey, Disc, Shreddy, Marsh, Bomby, Corrupt, Count }

    public enum FoeState : byte { Drift, Warn, Strike, Rest, Angry, Hold }

    public sealed class Enemy
    {
        public Foe Kind;
        public Vector3 Pos, Vel, Aim;
        public FoeState State;
        /// <summary>Time in this state.</summary>
        public float T;
        public float Stun, Size = 0.6f, Pull, Next = 4f;
        public int Prey, Shots;
        public bool Gone;
        /// <summary>Seconds until it is back. Bomby needs a while after going off.</summary>
        public float Away;
        /// <summary>The one that comes when time is up. Nothing stops it.</summary>
        public bool Late;
        public bool Here => !Gone && Away <= 0;

        public void Go(FoeState s) { State = s; T = 0; }
        public void Calm(float t) { Next = t; Go(FoeState.Drift); }
    }

    public sealed partial class Sim
    {
        public static readonly string[] FoeNames = { "CUBEY", "DISC", "SHREDDY", "MARSH", "BOMBY", "CORRUPT" };
        public static readonly string[] FoeTips =
        {
            "EASY. Hops along with you, then tumbles right at you.",
            "EASY. Lines up, flies straight, and comes back the same way.",
            "MEDIUM. Comes up from below when you stand still. Bites on and shreds.",
            "MEDIUM. Spits sticky goo. Land on its head to bounce.",
            "HARD. Runs after you and goes off. Then it comes back.",
            "HARD. Hunts you from behind and takes an arm."
        };
        private static readonly float[] FoeSize = { 0.6f, 0.6f, 0.45f, 0.62f, 0.55f, 0.6f };
        public static float SizeOf(Foe f) => FoeSize[(int)f];
        /// <summary>Scrap for tearing one in half.</summary>
        public static readonly int[] FoePay = { 30, 30, 40, 40, 60, 60 };

        public Enemy AddFoe(Foe kind, bool late = false)
        {
            var e = new Enemy { Kind = kind, Late = late, Size = FoeSize[(int)kind] * (late ? 1.35f : 1f), Next = 3f + Enemies.Count * 1.3f };
            Vector3 p = Map.At(late ? Math.Max(0, Me.Distance - 25f) : Me.Distance + 14f + Enemies.Count * 4f, out _);
            e.Pos = p + M.Up * (late ? 5f : 1.6f);
            Enemies.Add(e);
            Say(EvKind.FoeJoin, e.Pos, -1, (int)kind);
            return e;
        }

        public void StunFoe(int i)
        {
            Enemy e = Enemies[i];
            if (!e.Here || e.Late) return;
            e.Stun = 6f; e.Pull = 0; e.Go(FoeState.Rest);
            Say(EvKind.FoeStun, e.Pos, -1, (int)e.Kind);
        }

        private Ape PreyFor(Vector3 p)
        {
            Ape best = null; float bd = 1e9f;
            for (int i = 0; i < Apes.Count; i++)
            {
                Ape a = Apes[i];
                if (!a.Alive || a.Finished || a.IsBeast) continue;
                float d = (a.Head - p).Length() * (i == 0 ? 0.6f : 1f);
                if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        private void StepEnemies(float dt)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i];
                if (e.Gone) continue;
                if (e.Away > 0)
                {
                    e.Away -= dt;
                    if (e.Away <= 0) { e.Pos = Map.At(Math.Min(Map.Length - 3f, Me.Distance + 13f), out _) + M.Up * 1.6f; e.Vel = Vector3.Zero; e.Calm(1.2f); }
                    continue;
                }
                if (e.Stun > 0)
                {
                    e.Stun -= dt; e.Vel *= Math.Max(0, 1 - 4 * dt); e.Pos += e.Vel * dt;
                    // Dazed enemies sink to where you can reach them.
                    Vector3 floor = Map.At(Map.Progress(e.Pos, out _), out _);
                    if (e.Pos.Y > floor.Y + 1.0f) e.Pos.Y -= Math.Min(3f * dt, e.Pos.Y - floor.Y - 1.0f);
                    if (M.FlatDist(e.Pos, floor) > 1f) e.Pos += M.Norm(M.Flat(floor - e.Pos), Vector3.Zero) * 2f * dt;
                    if (e.Stun <= 0) e.Calm(4f);
                    continue;
                }
                Ape a = PreyFor(e.Pos);
                if (a == null) continue;
                e.T += dt; e.Next -= dt; e.Prey = a.Id;
                Vector3 to = a.Chest - e.Pos;
                float d = to.Length();
                Map.At(a.Distance + 1f, out Vector3 track);
                Vector3 fwd = M.Norm(M.Flat(track), a.Look), side = new Vector3(fwd.Z, 0, -fwd.X);
                if (e.Late)
                {
                    // Starts slow, never stops, never forgets.
                    float speed = Math.Min(14f, 4.5f + e.T * 0.32f);
                    e.Vel = Vector3.Lerp(e.Vel, M.Norm(to, M.Forward) * speed, Math.Min(1, dt * 2.5f));
                    e.Pos += e.Vel * dt;
                    if (d < 0.85f && a.Safe <= 0) { Die(a, Cause.TimeUp, e.Vel * 0.4f, true); if (a.IsBot) e.T = Math.Max(0, e.T - 8f); }
                    continue;
                }
                switch (e.Kind)
                {
                    case Foe.Cubey: StepCubey(i, e, a, to, d, fwd, side, dt); break;
                    case Foe.Disc: StepDisc(i, e, a, d, fwd, side, dt); break;
                    case Foe.Shreddy: StepShreddy(i, e, a, dt); break;
                    case Foe.Marsh: StepMarsh(i, e, a, d, fwd, side, dt); break;
                    case Foe.Bomby: StepBomby(e, a, to, d, fwd, side, dt); break;
                    case Foe.Corrupt: StepCorrupt(i, e, a, to, d, fwd, side, dt); break;
                }
            }
        }

        private void StepCubey(int i, Enemy e, Ape a, Vector3 to, float d, Vector3 fwd, Vector3 side, float dt)
        {
            float hop = (float)Math.Abs(Math.Sin(Time * 3.2 + i));
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head + fwd * 4.4f + side * 1.8f * M.Sin((float)Time * 0.6f + i) + M.Up * (hop * 0.8f - 0.6f), 7.5f, dt);
                if (e.Next <= 0 && d < 8f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            }
            else if (e.State == FoeState.Warn)
            {
                Float(e, a.Head + fwd * 4f + M.Up * 0.5f, 6f, dt);
                if (e.T < 0.75f) e.Aim = M.Norm(to + a.Vel * 0.2f, -fwd);
                if (e.T > 1.05f) e.Go(FoeState.Strike);
            }
            else
            {
                e.Pos += e.Aim * 10f * dt;
                if (Touches(e, a)) { if (Bite(i, a, 10, Cause.Cubey, e.Aim * 6.5f + M.Up * 3f)) Say(EvKind.Shove, e.Pos, a.Id); if (e.Stun <= 0) e.Calm(Rng.Range(5f, 8f)); }
                else if (e.T > 0.9f) e.Calm(Rng.Range(4f, 7f));
            }
        }

        private void StepDisc(int i, Enemy e, Ape a, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head + fwd * 6f + side * (M.Sin((float)Time * 0.9f + i) > 0 ? 3.2f : -3.2f) + M.Up * 0.5f, 9f, dt);
                if (e.Next <= 0 && d < 12f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            }
            else if (e.State == FoeState.Warn)
            {
                // Tracks you, then locks. The last bit is your cue.
                if (e.T < 0.75f) e.Aim = M.Norm(a.Chest + a.Vel * 0.2f - e.Pos, -fwd);
                if (e.T > 1.1f) e.Go(FoeState.Strike);
            }
            else
            {
                e.Pos += e.Aim * 17f * dt;
                if (Touches(e, a)) { Bite(i, a, 18, Cause.Disc, e.Aim * 4.5f + M.Up * 2.5f); if (e.Stun <= 0) e.Calm(Rng.Range(5f, 7f)); }
                else if (e.T > 0.8f) { if (e.State == FoeState.Strike) { e.Aim = -e.Aim; e.Go(FoeState.Angry); } else e.Calm(Rng.Range(4f, 6f)); }
            }
        }

        private void StepShreddy(int i, Enemy e, Ape a, float dt)
        {
            if (e.State == FoeState.Hold)
            {
                if (a.HeldBy == i) { e.Pos = a.HeldAt; return; }
                e.Calm(Rng.Range(4f, 7f));
                return;
            }
            Vector3 under = a.Head + M.Down * 3.2f;
            if (e.State == FoeState.Drift)
            {
                Float(e, under, 12f, dt);
                // Loitering is what brings it up.
                e.Shots = a.Vel.Length() < 2.2f ? e.Shots + 1 : Math.Max(0, e.Shots - 2);
                if (e.Next > 0 || e.Shots * dt < 1.6f || a.HeldBy != -1) return;
                e.Go(FoeState.Warn); e.Shots = 0; Say(EvKind.WormUp, under, a.Id);
            }
            else if (e.State == FoeState.Warn)
            {
                Vector3 goal = a.Shoulder(a.LeftArm) + M.Norm(M.Flat(a.Look), M.Forward) * 0.55f + M.Down * M.Lerp(2.6f, 0.55f, M.Clamp01(e.T / 0.9f));
                Float(e, goal, 9f, dt);
                if (e.T >= 0.95f) e.Go(FoeState.Strike);
            }
            else
            {
                Vector3 d = a.Shoulder(a.LeftArm) + M.Down * 0.3f - e.Pos;
                e.Pos += M.Norm(d, M.Up) * Math.Min(d.Length(), 9f * dt);
                if (d.Length() < 0.35f)
                {
                    if (a.Parry > 0) { Parried(a); StunFoe(i); return; }
                    if (a.Safe > 0) { e.Calm(3f); return; }
                    e.Go(FoeState.Hold); Grabbed(a, i, a.LeftArm, e.Pos + M.Down * 0.1f);
                }
                else if (e.T > 1.1f) e.Calm(Rng.Range(3f, 5f));
            }
        }

        private void StepMarsh(int i, Enemy e, Ape a, float d, Vector3 fwd, Vector3 side, float dt)
        {
            Float(e, a.Head + fwd * 7.5f + side * 2.2f * M.Sin((float)Time * 0.5f + i) + M.Up * (0.4f + 0.4f * M.Sin((float)Time * 1.6f)), 6.5f, dt);
            // It is a marshmallow. Of course you can bounce on it.
            if (a.Motor != null && a.Vel.Y < -0.5f && M.FlatDist(a.Head, e.Pos) < e.Size + 0.3f && a.Head.Y > e.Pos.Y + 0.3f && a.Head.Y - e.Pos.Y < e.Size + 0.9f)
            {
                a.Motor.Kick(new Vector3(a.Vel.X, 11f, a.Vel.Z)); Say(EvKind.Bounce, e.Pos, a.Id); StunFoe(i); return;
            }
            if (e.State == FoeState.Drift && e.Next <= 0 && d < 16f) { e.Go(FoeState.Warn); e.Shots = 3; Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            else if (e.State == FoeState.Warn && e.T > 0.75f)
            {
                Vector3 lead = a.Chest + a.Vel * M.Clamp(d / 12f, 0, 0.8f) * 0.7f;
                Shots.Add(new Shot { Pos = e.Pos, Vel = M.Norm(lead - e.Pos, -fwd) * 12f, Life = 2.5f });
                Say(EvKind.Goo, e.Pos, a.Id);
                e.T = 0.42f;
                if (--e.Shots <= 0) e.Calm(Rng.Range(4f, 6.5f));
            }
        }

        private void StepBomby(Enemy e, Ape a, Vector3 to, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift && e.Next > 0) { Float(e, a.Head + fwd * 8f + side * 2.5f * M.Sin((float)Time * 0.8f), 8f, dt); e.T = 0; return; }
            float speed = e.State == FoeState.Warn ? 4.6f : Math.Min(7.8f, 4.2f + e.T * 0.5f);
            e.Vel = Vector3.Lerp(e.Vel, M.Norm(to, M.Forward) * speed, Math.Min(1, dt * 3f));
            if (d > 0.5f) e.Pos += e.Vel * dt;
            if (e.State == FoeState.Drift && d < 2.4f) { e.Go(FoeState.Warn); Say(EvKind.Fuse, e.Pos, a.Id); }
            else if (e.State == FoeState.Warn && e.T > 1.05f)
            {
                Vector3 at = e.Pos; e.Away = 6f; e.Go(FoeState.Rest);
                Boom(at, Cause.Bomby);
            }
        }

        private void StepCorrupt(int i, Enemy e, Ape a, Vector3 to, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head - fwd * 3.6f + side * 2.6f * M.Sin((float)Time * 0.7f + i) + M.Up * 0.9f, 9.5f, dt);
                if (e.Next <= 0 && d < 8f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            }
            else if (e.State == FoeState.Warn)
            {
                Float(e, a.Head + side * 2.4f + fwd * 1.5f + M.Up * 0.6f, 9.5f, dt);
                if (e.T < 0.65f) e.Aim = M.Norm(to + a.Vel * 0.25f, -fwd);
                if (e.T > 0.85f) e.Go(FoeState.Strike);
            }
            else
            {
                // It turns with you, so a sidestep is not enough. Parry it or outrun the turn.
                e.Aim = M.Norm(e.Aim + M.Norm(to, e.Aim) * Math.Min(1, dt * 2.2f), e.Aim);
                e.Pos += e.Aim * 14.5f * dt;
                if (Touches(e, a))
                {
                    bool left = Vector3.Dot(e.Aim, side) > 0;
                    if (Bite(i, a, 34, Cause.Corrupt, e.Aim * 5f + M.Up * 2.5f) && a.Alive && a.Arms == 2) RipArm(a, left, Cause.Corrupt, e.Aim * 4f);
                    if (e.Stun <= 0) e.Calm(Rng.Range(4.5f, 6.5f));
                }
                else if (e.T > 1.2f) e.Calm(Rng.Range(3f, 5f));
            }
        }

        private static bool Touches(Enemy e, Ape a) => (a.Chest - e.Pos).Length() < e.Size + 0.3f || (a.Head - e.Pos).Length() < e.Size + 0.25f;

        /// <summary>One enemy hits one ape, with the parry handled.</summary>
        private bool Bite(int foe, Ape a, float dmg, Cause cause, Vector3 push)
        {
            bool hit = Hurt(a, dmg, cause, push, out bool parried);
            if (parried) StunFoe(foe);
            return hit;
        }

        private static void Float(Enemy e, Vector3 goal, float speed, float dt)
        {
            Vector3 d = goal - e.Pos;
            Vector3 want = M.ClampMag(d * 2.6f, speed + Math.Max(0, d.Length() - 8f) * 1.5f);
            e.Vel = Vector3.Lerp(e.Vel, want, Math.Min(1, dt * 5f));
            e.Pos += e.Vel * dt;
        }

        private void StepShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                Shot s = Shots[i];
                Vector3 to = s.Pos + s.Vel * dt;
                s.Life -= dt;
                bool gone = s.Life <= 0 || World.SphereCast(s.Pos, to, 0.08f, out _);
                for (int k = 0; k < Apes.Count && !gone; k++)
                {
                    Ape a = Apes[k];
                    if (!a.Alive || (a.Chest - to).Length() > 0.42f && (a.Head - to).Length() > 0.34f) continue;
                    if (Hurt(a, 12, Cause.Marsh, M.Norm(s.Vel, M.Up) * 2f, out bool parried)) { a.Sticky = 2.4f; Say(EvKind.Splat, to, k); }
                    else if (parried) for (int e = 0; e < Enemies.Count; e++) if (Enemies[e].Kind == Foe.Marsh) StunFoe(e);
                    gone = true;
                }
                if (gone) { Say(EvKind.Splat, s.Pos, -1); Shots.RemoveAt(i); continue; }
                s.Pos = to; Shots[i] = s;
            }
        }
    }
}
