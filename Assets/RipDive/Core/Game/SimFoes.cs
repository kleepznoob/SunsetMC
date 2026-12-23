using System;
using System.Numerics;

namespace RipDive.Core
{
    public enum Foe : byte { Whistle, Chunk, Slushy, Stormy, Buzz, Nap, Mitts, Count }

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

        public void Go(FoeState s) { State = s; T = 0; }
        public void Calm(float t) { Next = t; Go(FoeState.Drift); }
    }

    public sealed partial class Sim
    {
        public static readonly string[] FoeNames = { "THE WHISTLE", "CHUNK", "SLUSHY", "STORMY", "BUZZ", "NAP", "MITTS" };
        public static readonly string[] FoeTips =
        {
            "Shows up when time runs out. Do not be there.",
            "A vending machine with no manners. Shoves you off ledges.",
            "Spits ice. Land on its head to bounce.",
            "Lightning, right where you are about to be. Watch the floor.",
            "Lines up, then charges. Takes an arm if it can.",
            "Fast asleep in your way. Do not wake it.",
            "Hands from below. Keep moving or they hold on."
        };
        private static readonly float[] FoeSize = { 0.8f, 0.75f, 0.6f, 0.8f, 0.55f, 0.75f, 0.4f };

        public void AddFoe(Foe kind)
        {
            var e = new Enemy { Kind = kind, Size = FoeSize[(int)kind], Next = 3f + Enemies.Count * 1.3f };
            Vector3 p = Map.At(kind == Foe.Whistle ? Math.Max(0, Me.Distance - 25f) : Me.Distance + 14f + Enemies.Count * 4f, out _);
            e.Pos = p + M.Up * (kind == Foe.Whistle ? 5f : 1.6f);
            Enemies.Add(e);
            Say(EvKind.FoeJoin, e.Pos, -1, (int)kind);
        }

        public void StunFoe(int i)
        {
            Enemy e = Enemies[i];
            if (e.Gone || e.Kind == Foe.Whistle) return;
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
                switch (e.Kind)
                {
                    case Foe.Whistle:
                        // Starts slow, never stops, never forgets.
                        float speed = Math.Min(14f, 4.5f + e.T * 0.32f);
                        e.Vel = Vector3.Lerp(e.Vel, M.Norm(to, M.Forward) * speed, Math.Min(1, dt * 2.5f));
                        e.Pos += e.Vel * dt;
                        if (d < 0.85f && a.Safe <= 0) { Die(a, Cause.Whistle, e.Vel * 0.4f, true); if (a.IsBot) e.T = Math.Max(0, e.T - 8f); }
                        break;

                    case Foe.Chunk:
                        if (e.State == FoeState.Drift)
                        {
                            Float(e, a.Head - fwd * 3.2f + side * 1.6f * M.Sin((float)Time * 0.7f) + M.Up * 0.1f, 7.5f, dt);
                            if (e.Next <= 0 && d < 6f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
                        }
                        else if (e.State == FoeState.Warn)
                        {
                            Float(e, a.Chest - side * 1.5f, 10f, dt);
                            if (e.T > 0.9f) { e.Go(FoeState.Strike); e.Aim = side; }
                        }
                        else if (e.State == FoeState.Strike)
                        {
                            e.Pos += (e.Aim * 11f + a.Vel * 0.7f) * dt;
                            if (d < e.Size + 0.35f) { if (Bite(i, a, 8, Cause.Chunk, e.Aim * 7.5f + M.Up * 3f)) Say(EvKind.Shove, e.Pos, a.Id); e.Calm(Rng.Range(5f, 8f)); }
                            else if (e.T > 0.5f) e.Calm(Rng.Range(4f, 7f));
                        }
                        break;

                    case Foe.Slushy:
                        Float(e, a.Head + fwd * 7.5f + side * 2.2f * M.Sin((float)Time * 0.5f + i) + M.Up * (0.5f + 0.4f * M.Sin((float)Time * 1.6f)), 6.5f, dt);
                        // Its head is a trampoline.
                        if (a.Motor != null && a.Vel.Y < -0.5f && M.FlatDist(a.Head, e.Pos) < e.Size + 0.3f && a.Head.Y > e.Pos.Y + 0.3f && a.Head.Y - e.Pos.Y < e.Size + 0.9f)
                        {
                            a.Motor.Kick(new Vector3(a.Vel.X, 11f, a.Vel.Z)); Say(EvKind.Bounce, e.Pos, a.Id); StunFoe(i); break;
                        }
                        if (e.State == FoeState.Drift && e.Next <= 0 && d < 16f) { e.Go(FoeState.Warn); e.Shots = 3; Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
                        else if (e.State == FoeState.Warn && e.T > 0.75f)
                        {
                            Vector3 lead = a.Chest + a.Vel * M.Clamp(d / 12f, 0, 0.8f) * 0.7f;
                            Shots.Add(new Shot { Pos = e.Pos, Vel = M.Norm(lead - e.Pos, -fwd) * 12f, Life = 2.5f });
                            Say(EvKind.IceShot, e.Pos, a.Id);
                            e.T = 0.42f;
                            if (--e.Shots <= 0) e.Calm(Rng.Range(4f, 6.5f));
                        }
                        break;

                    case Foe.Stormy:
                        Float(e, a.Head + fwd * 3.5f + M.Up * 3.6f, 9f, dt);
                        if (e.State == FoeState.Drift && e.Next <= 0)
                        {
                            Vector3 guess = Map.At(a.Distance + M.Clamp(Vector3.Dot(a.Vel, fwd), 0, 9) * 1.1f, out _);
                            if (World.SphereCast(guess + M.Up * 1.2f, guess + M.Down * 2f, 0.1f, out Hit h)) guess = h.Center;
                            e.Aim = guess; e.Go(FoeState.Warn); Say(EvKind.Aim, e.Aim, a.Id, (int)e.Kind);
                        }
                        else if (e.State == FoeState.Warn && e.T > 1.15f)
                        {
                            Say(EvKind.Zap, e.Aim, a.Id, i, 1, e.Pos);
                            for (int k = 0; k < Apes.Count; k++)
                            {
                                Ape v = Apes[k];
                                if (!v.Alive || M.FlatDist(v.Head, e.Aim) > 1.35f || v.Head.Y < e.Aim.Y - 1f || v.Head.Y > e.Aim.Y + 3f) continue;
                                if (Bite(i, v, 30, Cause.Stormy, M.Up * 3f)) v.Shock = 3f;
                            }
                            if (e.Stun <= 0) e.Calm(Rng.Range(3.6f, 5.2f));
                        }
                        break;

                    case Foe.Buzz:
                        if (e.State == FoeState.Drift)
                        {
                            Float(e, a.Head + fwd * 6f + side * (M.Sin((float)Time * 0.9f + i) > 0 ? 3.4f : -3.4f) + M.Up * 0.4f, 9f, dt);
                            if (e.Next <= 0 && d < 12f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
                        }
                        else if (e.State == FoeState.Warn)
                        {
                            // Tracks you, then locks. The last quarter second is your cue.
                            if (e.T < 0.65f) e.Aim = M.Norm(a.Chest + a.Vel * 0.22f - e.Pos, -fwd);
                            if (e.T > 0.9f) e.Go(FoeState.Strike);
                        }
                        else if (e.State == FoeState.Strike)
                        {
                            e.Pos += e.Aim * 21f * dt;
                            if ((a.Chest - e.Pos).Length() < e.Size + 0.3f || (a.Head - e.Pos).Length() < e.Size + 0.25f)
                            {
                                bool left = Vector3.Dot(e.Aim, side) > 0;
                                if (Bite(i, a, 34, Cause.Buzz, e.Aim * 5f + M.Up * 2.5f) && a.Alive && a.Arms == 2) RipArm(a, left, Cause.Buzz, e.Aim * 4f);
                                if (e.Stun <= 0) e.Calm(Rng.Range(5f, 7f));
                            }
                            else if (e.T > 0.85f) e.Calm(Rng.Range(3.5f, 6f));
                        }
                        break;

                    case Foe.Nap:
                        if (e.State != FoeState.Angry)
                        {
                            float mine = Map.Progress(e.Pos, out _);
                            if (mine < a.Distance - 4f || e.Aim == Vector3.Zero)
                            {
                                Vector3 spot = Map.At(Math.Min(Map.Length - 6f, a.Distance + Rng.Range(12f, 20f)), out _);
                                e.Aim = spot + M.Up * 1.25f;
                            }
                            Float(e, e.Aim + M.Up * 0.15f * M.Sin((float)Time), 11f, dt);
                            for (int k = 0; k < Apes.Count; k++)
                                if (Apes[k].Alive && !Apes[k].IsBot && (Apes[k].Chest - e.Pos).Length() < e.Size + 0.45f)
                                {
                                    if (Apes[k].Parry > 0) { Parried(Apes[k]); StunFoe(i); break; }
                                    e.Go(FoeState.Angry); Say(EvKind.NapWake, e.Pos, k); Apes[k].Safe = Math.Max(Apes[k].Safe, 0.8f); break;
                                }
                        }
                        else
                        {
                            e.Vel = Vector3.Lerp(e.Vel, M.Norm(to, M.Forward) * 8.6f, Math.Min(1, dt * 2.4f));
                            e.Pos += e.Vel * dt;
                            if (d < e.Size + 0.3f && Bite(i, a, 28, Cause.Nap, M.Norm(e.Vel, fwd) * 8f + M.Up * 4f)) { e.Aim = Vector3.Zero; e.Calm(3f); }
                            else if (e.T > 8f) { e.Aim = Vector3.Zero; e.Calm(3f); }
                        }
                        break;

                    case Foe.Mitts:
                        StepMitts(i, e, a, dt);
                        break;
                }
            }
        }

        private void StepMitts(int i, Enemy e, Ape a, float dt)
        {
            Vector3 under = a.Head + M.Down * 3.2f;
            if (e.State == FoeState.Hold)
            {
                if (a.HeldBy == i) { e.Pos = a.HeldAt; return; }
                e.Calm(Rng.Range(4f, 7f));
                return;
            }
            if (e.State == FoeState.Drift)
            {
                Float(e, under, 12f, dt);
                // Loitering is what brings them up.
                e.Shots = a.Vel.Length() < 2.2f ? e.Shots + 1 : Math.Max(0, e.Shots - 2);
                if (e.Next > 0 || e.Shots * dt < 1.6f || a.HeldBy != -1) return;
                e.Go(FoeState.Warn); e.Shots = 0; Say(EvKind.MittsUp, under, a.Id);
            }
            else if (e.State == FoeState.Warn)
            {
                Vector3 goal = a.Shoulder(a.LeftArm) + M.Down * M.Lerp(2.6f, 0.75f, M.Clamp01(e.T / 0.9f));
                Float(e, goal, 9f, dt);
                if (e.T < 0.95f) return;
                e.Go(FoeState.Strike);
            }
            else
            {
                Vector3 s = a.Shoulder(a.LeftArm) + M.Down * 0.4f, d = s - e.Pos;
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
                    if (Hurt(a, 12, Cause.Slushy, M.Norm(s.Vel, M.Up) * 2f, out bool parried)) { a.Frozen = 2.4f; Say(EvKind.IceHit, to, k); }
                    else if (parried) for (int e = 0; e < Enemies.Count; e++) if (Enemies[e].Kind == Foe.Slushy && !Enemies[e].Gone) StunFoe(e);
                    gone = true;
                }
                if (gone) { Say(EvKind.IceHit, s.Pos, -1); Shots.RemoveAt(i); continue; }
                s.Pos = to; Shots[i] = s;
            }
        }
    }
}
