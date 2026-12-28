using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>Six from the game maker's own drawings, then six more. Always two easy, two medium, two hard.</summary>
    public enum Foe : byte { Cubey, Disc, Shreddy, Marsh, Bomby, Corrupt, Toasty, Lootie, Magno, Ticky, Bulby, Boxy, Count }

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
        /// <summary>Which of its attacks this is.</summary>
        public int Trick;
        /// <summary>Shreddy is all neck: where every ring of it is, head first.</summary>
        public Vector3[] Rings;
        /// <summary>Where it is on its way round (for Cubey: how far apart its three pieces are), and how long until its body may push somebody again.</summary>
        public float Lap, Bump, Dug;
        public Vector3 Spot;
        public bool Gone;
        /// <summary>Seconds until it is back. Bomby needs a while after going off.</summary>
        public float Away;
        /// <summary>The one that comes when time is up. Nothing stops it.</summary>
        public bool Late;
        public bool Here => !Gone && Away <= 0;
        /// <summary>Whose machine moves it: that of the player it is after. The rest is for showing it on the others.</summary>
        public ulong Owner;
        internal Vector3 From, To; internal float K = 1, Age, Since, Hush;

        public void Go(FoeState s) { State = s; T = 0; }
        public void Calm(float t) { Next = t; Go(FoeState.Drift); }
    }

    public sealed partial class Sim
    {
        public static readonly string[] FoeNames = { "CUBEY", "DISC", "SHREDDY", "MARSH", "BOMBY", "CORRUPT", "TOASTY", "LOOTIE", "MAGNO", "TICKY", "BULBY", "BOXY" };
        /// <summary>What each of them can do, in two or three words.</summary>
        public static readonly string[] FoeSkills = { "SPLITS IN THREE", "COMES BACK", "DIGS UNDER YOU", "SPITS GOO", "THROWS BOMBS", "TAKES ARMS", "SHOOTS TOAST", "ACTS LIKE SCRAP", "PULLS YOU IN", "TURNS BACK TIME", "BLINDS YOU", "MOVES UNSEEN" };
        public static readonly string[] FoeTips =
        {
            "EASY. Splits in three and comes at you side by side.",
            "EASY. Flies straight at you, then comes back the same way.",
            "MEDIUM. A giant worm that swims round you. Stand still and it comes up under you.",
            "MEDIUM. Spits sticky goo. Land on its head to bounce.",
            "HARD. Throws bombs, bowls itself at you, and drops on your head. Throw its bombs back.",
            "HARD. Hunts you from behind and takes an arm.",
            "EASY. Its toast comes down on your head. Catch it and eat it.",
            "EASY. Looks like scrap. Bites and runs off with yours. Catch it.",
            "MEDIUM. Pulls you in. Hold on to something.",
            "MEDIUM. Get away before it rings, or go back 3 seconds.",
            "HARD. Look away when it lights up, or you see nothing.",
            "HARD. It only moves when you do not look."
        };
        /// <summary>From the middle of each to its edge. An ape is about half a metre across, so all of them are a good deal bigger than you.</summary>
        private static readonly float[] FoeSize = { 1f, 1f, 1.35f, 1.02f, 1f, 1f, 0.92f, 0.7f, 1f, 0.92f, 0.92f, 1f };
        public static float SizeOf(Foe f) => FoeSize[(int)f];
        /// <summary>Scrap for tearing one in half.</summary>
        public static readonly int[] FoePay = { 30, 30, 40, 40, 60, 60, 30, 30, 40, 40, 60, 60 };
        /// <summary>Which ones a stage may pick from: 0 easy, 1 medium, 2 hard.</summary>
        public static int HardnessOf(Foe f) => (int)f % 6 / 2;

        public Enemy AddFoe(Foe kind, bool late = false)
        {
            var e = new Enemy { Kind = kind, Late = late, Size = FoeSize[(int)kind] * (late ? 1.35f : 1f), Next = 3f + Enemies.Count * 1.3f };
            Vector3 p = Map.At(late ? Math.Max(0, Me.Distance - 25f) : Me.Distance + 14f + Enemies.Count * 4f, out _);
            e.Pos = p + M.Up * (late ? 5f : kind == Foe.Shreddy ? -7f : 1.6f);
            if (kind == Foe.Shreddy) { e.Rings = new Vector3[WormRings]; for (int i = 0; i < WormRings; i++) e.Rings[i] = e.Pos + M.Down * (i * WormGap); e.Vel = M.Up * 6f; e.Aim = M.Up; e.Lap = Enemies.Count; }
            Enemies.Add(e);
            Say(EvKind.FoeJoin, e.Pos, -1, (int)kind);
            return e;
        }

        public void StunFoe(int i)
        {
            Enemy e = Enemies[i];
            if (!e.Here || e.Late) return;
            if (!Mine(e)) { Send(NoteKind.Stun, null, i); e.Hush = 0.6f; }
            Stunned(i);
        }

        private void Stunned(int i)
        {
            Enemy e = Enemies[i];
            if (!e.Here || e.Late) return;
            if (e.Kind == Foe.Lootie && e.Trick > 0 && Mine(e)) { Earn(e.Trick * 2); Say(EvKind.Bag, e.Pos, 0, -1); }
            if (e.Kind == Foe.Lootie || e.Kind == Foe.Boxy) { e.Trick = 0; e.Spot = Vector3.Zero; }
            if (e.Kind == Foe.Cubey) e.Lap = 0;
            e.Stun = 6f; e.Pull = 0; e.Go(FoeState.Rest);
            Say(EvKind.FoeStun, e.Pos, -1, (int)e.Kind);
        }

        private Ape PreyFor(Vector3 p)
        {
            Ape best = null; float bd = 1e9f;
            for (int i = 0; i < Apes.Count; i++)
            {
                Ape a = Apes[i];
                if (!a.Alive || a.Finished || a.IsBeast || a.Far) continue;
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
                if (!Mine(e)) { StepPuppet(e, dt); continue; }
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
                    if (e.Pos.Y > floor.Y + 1.25f) e.Pos.Y -= Math.Min(3f * dt, e.Pos.Y - floor.Y - 1.25f);
                    if (M.FlatDist(e.Pos, floor) > 1f) e.Pos += M.Norm(M.Flat(floor - e.Pos), Vector3.Zero) * 2f * dt;
                    if (e.Rings != null) Follow(e);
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
                    if (d < 1.1f && a.Safe <= 0) { Die(a, Cause.TimeUp, e.Vel * 0.4f, true); if (a.IsBot) e.T = Math.Max(0, e.T - 8f); }
                    continue;
                }
                switch (e.Kind)
                {
                    case Foe.Cubey: StepCubey(i, e, a, to, d, fwd, side, dt); break;
                    case Foe.Disc: StepDisc(i, e, a, d, fwd, side, dt); break;
                    case Foe.Shreddy: StepShreddy(i, e, a, d, fwd, side, dt); break;
                    case Foe.Marsh: StepMarsh(i, e, a, d, fwd, side, dt); break;
                    case Foe.Bomby: StepBomby(i, e, a, to, d, fwd, side, dt); break;
                    case Foe.Corrupt: StepCorrupt(i, e, a, to, d, fwd, side, dt); break;
                    case Foe.Toasty: StepToasty(e, a, d, fwd, side, dt); break;
                    case Foe.Lootie: StepLootie(i, e, a, to, d, dt); break;
                    case Foe.Magno: StepMagno(i, e, a, d, fwd, side, dt); break;
                    case Foe.Ticky: StepTicky(i, e, a, d, fwd, side, dt); break;
                    case Foe.Bulby: StepBulby(i, e, a, to, d, fwd, side, dt); break;
                    case Foe.Boxy: StepBoxy(i, e, a, to, d, dt); break;
                }
            }
        }

        private void StepCubey(int i, Enemy e, Ape a, Vector3 to, float d, Vector3 fwd, Vector3 side, float dt)
        {
            float hop = (float)Math.Abs(Math.Sin(Time * 3.2 + i)); if (e.State != FoeState.Strike) e.Lap = Math.Max(0, e.Lap - 5f * dt);
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head + fwd * 5.4f + side * 2.2f * M.Sin((float)Time * 0.6f + i) + M.Up * (hop * 0.8f - 0.3f), 7.5f, dt);
                if (e.Next <= 0 && d < 8f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            }
            else if (e.State == FoeState.Warn)
            {
                Float(e, a.Head + fwd * 5f + M.Up * 0.5f, 6f, dt);
                if (e.T < 0.75f) e.Aim = M.Norm(to + a.Vel * 0.2f, -fwd);
                if (e.T > 1.05f) { e.Go(FoeState.Strike); e.Lap = 0; }
            }
            else
            {
                // Falls apart into three on the way, so stepping aside is not enough: go between them.
                e.Pos += e.Aim * 10f * dt; e.Lap = Math.Min(CubeGap, e.T * 6f); bool hit = false; for (int k = -1; k <= 1; k++) { Vector3 p = CubeAt(e, k); hit |= (a.Chest - p).Length() < 0.95f || (a.Head - p).Length() < 0.88f; }
                if (hit) { if (Bite(i, a, 10, Cause.Cubey, e.Aim * 6.5f + M.Up * 3f)) Say(EvKind.Shove, e.Pos, a.Id); if (e.Stun <= 0) e.Calm(Rng.Range(5f, 8f)); }
                else if (e.T > 0.9f) e.Calm(Rng.Range(4f, 7f));
            }
        }

        public const float CubeGap = 2.6f;
        /// <summary>Where the pieces of a Cubey are that has fallen apart: -1, 0 and 1.</summary>
        public static Vector3 CubeAt(Enemy e, int k) => e.Pos + M.Norm(Vector3.Cross(M.Up, e.Aim), M.Right) * (k * e.Lap);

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

        // ---------------------------------------------------------------- Shreddy

        public const int WormRings = 30;
        /// <summary>From one ring to the next. Thirty of them make seventeen metres of worm.</summary>
        public const float WormGap = 0.57f;

        /// <summary>
        /// Swims through the ground and the air in big loops round you. Stand still and it comes up under your feet and
        /// takes an arm. Keep moving and it rears up in front of you and lunges.
        /// </summary>
        private void StepShreddy(int i, Enemy e, Ape a, float d, Vector3 fwd, Vector3 side, float dt)
        {
            Vector3 old = e.Pos; e.Bump -= dt;
            if (e.State == FoeState.Hold)
            {
                // It has your arm and lifts you off the floor by it.
                if (a.HeldBy == i) { e.Pos = Vector3.Lerp(e.Pos, a.HeldAt + M.Down * 0.8f, Math.Min(1, dt * 12)); if (e.T < 1.2f) a.HeldAt += M.Up * (0.8f * dt); e.Aim = M.Norm(a.Head - e.Pos, M.Up); }
                else { e.Vel = M.Down * 9f; e.Calm(Rng.Range(4f, 7f)); }
            }
            else if (e.State == FoeState.Drift)
            {
                float lap = e.Lap; Vector3 goal = a.Head + (side * M.Cos(lap) + fwd * M.Sin(lap)) * 9.5f + M.Up * (-2.6f + 4.6f * M.Sin(lap * 2));
                if ((goal - e.Pos).Length() < 5f) e.Lap += dt * 1.1f;
                Swim(e, goal, 9f + Math.Max(0, d - 13f) * 1.6f, 3f, dt);
                // Loitering is what brings it up from below.
                e.Shots = a.Vel.Length() < 2.2f ? e.Shots + 1 : Math.Max(0, e.Shots - 2);
                if (e.Next <= 0 && a.HeldBy == -1 && d < 16f)
                {
                    if (e.Shots * dt > 1.6f) { e.Go(FoeState.Warn); e.Trick = 0; e.Shots = 0; Say(EvKind.WormUp, a.Head + M.Down, a.Id); }
                    else if (e.T > 4f && e.Shots == 0) { e.Go(FoeState.Warn); e.Trick = 1; e.Shots = 0; }
                }
            }
            else if (e.State == FoeState.Warn && e.Trick == 0)
            {
                // Under you, then straight up. Where you are when it stops turning is where it comes out.
                if (e.T < 0.75f) e.Spot = a.Head + M.Down * 5f;
                Swim(e, e.Spot, 9f + (e.Spot - e.Pos).Length() * 2.5f, 14f, dt);
                if (e.T > 1.05f) { e.Pos = e.Spot; e.Aim = M.Up; e.Go(FoeState.Strike); }
            }
            else if (e.State == FoeState.Warn)
            {
                // Down in front of you, up out of the ground like a cobra, a look, and then it lets itself fall on you.
                Vector3 stand = a.Head + fwd * 7f + M.Up * 2f;
                if (e.Shots < 2)
                {
                    Vector3 goal = e.Shots == 0 ? stand + fwd * 3f + M.Down * 7f : stand; float left = (goal - e.Pos).Length();
                    Swim(e, goal, 13f + left, 8f + 26f / Math.Max(1f, left), dt);
                    if (left < 2.2f) { e.Shots++; e.T = 0; if (e.Shots == 2) Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
                    else if (e.T > 3f) { e.Shots = 0; e.Calm(1f); }
                }
                else
                {
                    Float(e, stand + side * (0.5f * M.Sin(e.T * 7f)), 9f, dt); Vector3 foot = e.Pos + fwd * 1.2f;
                    // The neck stands up behind the head, and the rest hangs down into its hole.
                    for (int k = 1; k < WormRings; k++) e.Rings[k] = Vector3.Lerp(e.Rings[k], foot + fwd * (0.5f * M.Sin(k * 0.5f)) + M.Down * (k * WormGap), Math.Min(1, dt * 9f));
                    if (e.T < 0.75f) e.Aim = M.Norm(a.Chest + a.Vel * 0.25f - e.Pos, -fwd);
                    if (e.T > 1.05f) { e.Shots = 0; e.Go(FoeState.Strike); }
                }
            }
            else
            {
                e.Pos += e.Aim * ((e.Trick == 0 ? 12f : 15f) * dt); e.Vel = e.Aim * 9f;
                bool hit = (a.Chest - e.Pos).Length() < e.Size + 0.25f;
                if (hit && e.Trick == 0)
                {
                    if (a.Parry > 0) { Parried(a); StunFoe(i); }
                    else if (a.Safe > 0 || a.HeldBy != -1) e.Calm(3f);
                    else { e.Go(FoeState.Hold); Grabbed(a, i, a.LeftArm, a.Shoulder(a.LeftArm) + M.Down * 0.3f); }
                }
                else if (hit) { Bite(i, a, 24, Cause.Shreddy, e.Aim * 6f + M.Up * 3f); if (e.Stun <= 0) e.Calm(Rng.Range(4f, 6f)); }
                else if (e.T > (e.Trick == 0 ? 0.65f : 0.9f)) e.Calm(Rng.Range(3f, 5f));
            }
            Follow(e);
            if (e.Dug > 0) e.Dug -= dt;
            else if (World.SphereCast(old, e.Pos, 0.05f, out Hit h) || World.SphereCast(e.Pos, old, 0.05f, out h)) { e.Dug = 0.2f; Say(EvKind.Dig, h.Center, -1, 0, 1, h.Normal); }
            if (e.Bump > 0 || e.State == FoeState.Hold || !a.Alive || a.Safe > 0) return;
            for (int k = 2; k < WormRings; k++)
            {
                Vector3 off = a.Chest - e.Rings[k]; if (off.Length() > 1.45f) continue;
                // That much worm just pushes you out of the way.
                e.Bump = 1.2f; Knock(a, M.Norm(M.Flat(off), side) * 5f + M.Up * 3f); Say(EvKind.Shove, e.Rings[k], a.Id); break;
            }
        }

        /// <summary>Always forward, and only so much of a turn at a time.</summary>
        private static void Swim(Enemy e, Vector3 goal, float speed, float turn, float dt)
        {
            Vector3 dir = M.Norm(e.Vel, M.Up), want = M.Norm(goal - e.Pos, dir);
            float angle = (float)Math.Acos(M.Clamp(Vector3.Dot(dir, want), -1, 1));
            // Round the shortest way, or round any way at all when the goal is right behind it.
            if (angle > 1e-3f) { Vector3 over = M.Norm(want - dir * Vector3.Dot(want, dir), M.Norm(Vector3.Cross(dir, new Vector3(0.6f, 0.2f, 0.77f)), M.Right)); float by = Math.Min(angle, turn * dt); dir = M.Norm(dir * M.Cos(by) + over * M.Sin(by), want); }
            e.Vel = dir * speed; e.Pos += e.Vel * dt; e.Aim = dir;
        }

        /// <summary>Every ring goes where the one in front of it pulls it.</summary>
        private static void Follow(Enemy e)
        {
            e.Rings[0] = e.Pos;
            for (int k = 1; k < e.Rings.Length; k++) e.Rings[k] = e.Rings[k - 1] + M.Norm(e.Rings[k] - e.Rings[k - 1], M.Down) * WormGap;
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
                Shoot(new Shot { Pos = e.Pos, Vel = M.Norm(lead - e.Pos, -fwd) * 12f, Life = 2.5f });
                Say(EvKind.Goo, e.Pos, a.Id);
                e.T = 0.42f;
                if (--e.Shots <= 0) e.Calm(Rng.Range(4f, 6.5f));
            }
        }

        // ---------------------------------------------------------------- Bomby

        /// <summary>What Bomby can do: throw three bombs, bowl itself at you, or jump up and come down on you.</summary>
        public const int Throws = 0, Rolls = 1, Drops = 2;

        private void StepBomby(int i, Enemy e, Ape a, Vector3 to, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                float hop = (float)Math.Abs(Math.Sin(Time * 3.6 + i));
                Float(e, a.Head + fwd * 7f + side * 2.5f * M.Sin((float)Time * 0.8f) + M.Up * (hop * 0.9f - 0.3f), 8f, dt);
                if (e.Next > 0 || d > 13f) return;
                e.Go(FoeState.Warn); e.Shots = 3; e.Size = FoeSize[(int)Foe.Bomby];
                if (e.Trick == Throws) Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); else Say(EvKind.Fuse, e.Pos, a.Id);
            }
            else if (e.Trick == Throws)
            {
                Float(e, a.Head + fwd * 7.5f + M.Up * 0.3f, 7f, dt);
                if (e.T < 0.7f) return;
                e.T = 0.32f; Lob(i, e, a.Chest + a.Vel * 0.7f + side * Rng.Range(-1.3f, 1.3f) + fwd * Rng.Range(-0.6f, 1.4f));
                if (--e.Shots <= 0) Another(e, Rng.Range(3f, 4.5f));
            }
            else if (e.Trick == Rolls)
            {
                if (e.State == FoeState.Warn)
                {
                    Ground(e, 6f, dt); e.Vel = Vector3.Zero;
                    if (e.T < 0.7f) e.Aim = M.Norm(M.Flat(to + a.Vel * 0.3f), -fwd);
                    if (e.T > 0.95f) { e.Go(FoeState.Strike); Say(EvKind.Roll, e.Pos, a.Id); }
                    return;
                }
                e.Aim = M.Norm(e.Aim + M.Norm(M.Flat(to), e.Aim) * Math.Min(1, dt * 0.9f), e.Aim);
                e.Pos += e.Aim * 12f * dt; Ground(e, 14f, dt);
                if (Touches(e, a)) { Bite(i, a, 20, Cause.Bomby, e.Aim * 8f + M.Up * 4.5f); if (e.Stun <= 0) Another(e, Rng.Range(3.5f, 5f)); }
                else if (e.T > 1.4f) Another(e, Rng.Range(2.5f, 4f));
            }
            else if (e.State == FoeState.Warn)
            {
                // Up over your head. Its shadow is on you until it lets go.
                Float(e, a.Head + a.Vel * 0.2f + M.Up * 6.5f, 13f, dt);
                if (e.T > 1.25f) { e.Go(FoeState.Strike); e.Vel = Vector3.Zero; }
            }
            else
            {
                Vector3 next = e.Pos + M.Down * (17f * dt); bool land = World.SphereCast(e.Pos, next, 0.3f, out _); e.Pos = next;
                if (a.Parry > 0 && Touches(e, a)) { Parried(a); StunFoe(i); return; }
                if (!land && !Touches(e, a) && e.T < 0.9f) return;
                Vector3 at = e.Pos; Another(e, 1f); e.Away = 5f; Boom(at, Cause.Bomby, i);
            }
        }

        /// <summary>Never the same trick twice in a row.</summary>
        private void Another(Enemy e, float wait) { e.Trick = (e.Trick + 1 + Rng.Int(2)) % 3; e.Calm(wait); }

        /// <summary>One small bomb, in an arc, so that it lands where it should a second from now. You can catch it.</summary>
        private void Lob(int foe, Enemy e, Vector3 goal)
        {
            const float t = 0.95f; Vector3 from = e.Pos + M.Up * (e.Size + 0.25f);
            for (int k = Map.Spots.Count; k < Blasts.Length; k++)
            {
                if (!Blasts[k].Gone) continue;
                Blasts[k] = new Blast { Pos = from, Vel = (goal - from) / t + M.Up * (9.81f * 0.5f * t), Fuse = 2.1f, Lit = true, Loose = true, HeldBy = -1, By = foe + 1 };
                Say(EvKind.Toss, from, -1, k); Send(NoteKind.Toss, Me, k, foe + 1, from, Blasts[k].Vel, 2.1f); return;
            }
        }

        /// <summary>How high the floor under a point is. Far below everything when there is none.</summary>
        public float FloorUnder(Vector3 p) => World.SphereCast(p + M.Up * 0.3f, p + M.Down * 6f, 0.1f, out Hit h) ? h.Center.Y - 0.1f : FoeArt.NoFloor;
        /// <summary>The same above it. Right on top of it is no roof: then it is on its way through something.</summary>
        public float RoofOver(Vector3 p) => World.SphereCast(p, p + M.Up * 8f, 0.1f, out Hit h) && h.Center.Y > p.Y + 0.3f ? h.Center.Y + 0.1f : FoeArt.NoRoof;

        /// <summary>Keeps it on whatever is under it.</summary>
        private void Ground(Enemy e, float speed, float dt)
        {
            if (World.SphereCast(e.Pos + M.Up * 1.2f, e.Pos + M.Down * 5f, 0.2f, out Hit h)) e.Pos.Y += M.Clamp(h.Center.Y + e.Size - 0.2f - e.Pos.Y, -speed * dt, speed * dt);
        }

        private void StepCorrupt(int i, Enemy e, Ape a, Vector3 to, float d, Vector3 fwd, Vector3 side, float dt)
        {
            if (e.State == FoeState.Drift)
            {
                Float(e, a.Head - fwd * 4.2f + side * 2.8f * M.Sin((float)Time * 0.7f + i) + M.Up * 1.3f, 9.5f, dt);
                if (e.Next <= 0 && d < 8f) { e.Go(FoeState.Warn); Say(EvKind.Aim, e.Pos, a.Id, (int)e.Kind); }
            }
            else if (e.State == FoeState.Warn)
            {
                Float(e, a.Head + side * 3f + fwd * 1.8f + M.Up * 0.8f, 9.5f, dt);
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

        /// <summary>Toast you catch with a closed hand is breakfast.</summary>
        private bool Eaten(Vector3 at)
        {
            Ape a = Me; if (!a.Alive || a.Finished) return false;
            for (int h = 0; h < 2; h++)
            {
                if (!_grip[h].Pressed || _grip[h].Kind != Hold.None || !(h == 0 ? a.LeftArm : a.RightArm) || ((h == 0 ? a.HandL : a.HandR) - at).Length() > 0.34f) continue;
                a.Hp = Math.Min(Mods.Hp, a.Hp + ToastHeals); Say(EvKind.Eat, at, a.Id, h); return true;
            }
            return false;
        }

        /// <summary>One shot, here and on everybody else's machine. Each of them only looks whether it hits their own ape.</summary>
        private void Shoot(Shot s) { Shots.Add(s); Send(NoteKind.Shot, Me, s.Mine << 1 | (s.Toast ? 1 : 0), 0, s.Pos, s.Vel, s.Life); }

        private void StepShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                Shot s = Shots[i]; if (s.Mine > 0) { if (StepMine(ref s, dt)) Shots.RemoveAt(i); else Shots[i] = s; continue; }
                if (s.Toast) s.Vel.Y -= 9.81f * dt;
                Vector3 to = s.Pos + s.Vel * dt;
                s.Life -= dt;
                if (s.Toast && Eaten(to)) { Shots.RemoveAt(i); continue; }
                bool gone = s.Life <= 0 || World.SphereCast(s.Pos, to, 0.08f, out _);
                for (int k = 0; k < Apes.Count && !gone; k++)
                {
                    Ape a = Apes[k];
                    if (!a.Alive || (a.Chest - to).Length() > 0.42f && (a.Head - to).Length() > 0.34f) continue;
                    if (Hurt(a, s.Toast ? 8 : 12, s.Toast ? Cause.Toasty : Cause.Marsh, M.Norm(s.Vel, M.Up) * 2f, out bool parried)) { if (!s.Toast) { a.Sticky = 2.4f; Say(EvKind.Splat, to, k); } }
                    else if (parried) for (int e = 0; e < Enemies.Count; e++) if (Enemies[e].Kind == (s.Toast ? Foe.Toasty : Foe.Marsh)) StunFoe(e);
                    gone = true;
                }
                if (gone) { Say(s.Toast ? EvKind.Crumbs : EvKind.Splat, s.Pos, -1); Shots.RemoveAt(i); continue; }
                s.Pos = to; Shots[i] = s;
            }
        }
    }
}
