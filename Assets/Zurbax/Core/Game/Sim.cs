using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Everything that happens inside one room or stage: you, the bots, enemies, pickups and body parts.
    /// It knows nothing about Unity, so the tests can run it and a real server could too.
    /// </summary>
    public sealed partial class Sim
    {
        public const float DiveCost = 25f, SuperCost = 18f, DiveSpeed = 13f, RingSpeed = 15f, ReachToGrab = 0.32f;

        public readonly MapDef Map;
        public readonly CollisionWorld World;
        public readonly Route Route;
        public readonly Rng Rng;
        public readonly Mods Mods;
        public readonly Mode Mode;
        public readonly List<Ape> Apes = new List<Ape>();
        public Ape Me => Apes[0];
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Gib> Gibs = new List<Gib>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Ev> Events = new List<Ev>();
        public readonly bool[] Taken;
        /// <summary>One for every spot on the map, then a few for the ones Bomby throws.</summary>
        public readonly Blast[] Blasts;
        public const int Thrown = 12;

        public double Time;
        /// <summary>Seconds left before Corrupt comes for you. Below zero is overtime.</summary>
        public float Timer = 1e9f;
        public float TimeLimit = 1e9f;
        /// <summary>Time since GO.</summary>
        public float Clock;
        /// <summary>Counts down before the start. Nobody moves until it hits zero.</summary>
        public float Countdown;
        /// <summary>Rooms like the lobby have no hazards, timer or water.</summary>
        public bool Safe;
        /// <summary>Scrap picked up this run and not banked yet.</summary>
        public int Scrap { get => _scrap.Value; set => _scrap.Value = value; }
        public bool Honest => _scrap.Ok;
        private Guarded _scrap;
        public int Spares = 2;
        public bool Over;
        public Cause OverCause;

        private readonly float[] _crumble;
        private readonly int[] _crumbleOrder;
        private bool _diveHeld, _superHeld;
        private Vector3 _lastHandL, _lastHandR;

        private readonly uint _seed;

        public Sim(MapDef map, Mode mode, Mods mods, uint seed, bool safe)
        {
            Map = map; Mode = mode; Mods = mods; Safe = safe;
            World = new CollisionWorld(map);
            Route = new Route(World);
            Rng = new Rng(seed); _seed = seed;
            Taken = new bool[map.Spots.Count];
            Blasts = new Blast[map.Spots.Count + Thrown];
            _crumble = new float[map.Groups + 2];
            var list = new List<int>();
            for (int i = 0; i < map.Shapes.Count; i++) if (map.Shapes[i].Mat == Mat.Crumble) list.Add(i);
            _crumbleOrder = list.ToArray();
            for (int i = map.Spots.Count; i < Blasts.Length; i++) Blasts[i] = new Blast { HeldBy = -1, Gone = true };
            for (int i = 0; i < map.Spots.Count; i++)
            {
                Spot s = map.Spots[i];
                if (s.Kind == SpotKind.Hoop) _hoop = i;
                if (s.Kind == SpotKind.Bin) _bin = i;
                Blasts[i] = new Blast { Pos = s.Pos, HeldBy = -1, Gone = s.Kind != SpotKind.Bomb };
                // Bomb season: plain scrap turns into bombs here and there.
                if (mods.MoreBombs && s.Kind == SpotKind.Scrap && Rng.Chance(0.16f)) { Blasts[i].Gone = false; Taken[i] = true; }
            }
        }

        internal void Say(EvKind k, Vector3 pos, int ape = -1, int arg = 0, float power = 1f, Vector3 dir = default)
            { var e = new Ev { Kind = k, Pos = pos, Ape = ape, Arg = arg, Power = power, Dir = dir }; Events.Add(e); Tell(e); }

        /// <summary>Adds the player. Must be called before any bots.</summary>
        public Ape AddPlayer(string name, int fur, int hat, int level, ApeClass cls, int outfit = 0)
        {
            var a = new Ape { Id = Apes.Count, Name = name, Fur = fur, Hat = hat, Outfit = outfit, Level = level, Class = cls, Hp = Mods.Hp, Stamina = Mods.Stamina };
            a.Motor = new ApeMotor(World);
            Apes.Add(a);
            return a;
        }

        /// <summary>The player's last real pose. Respawns need it: nobody stands dead centre facing forward in their own room.</summary>
        public ApeInput RealPose;

        /// <summary>Stands an ape somewhere, looking along yaw no matter which way the player faces in real life.</summary>
        public void Place(Ape a, Vector3 feet, float yaw)
        {
            if (a.Motor == null || a != Me) { Place(a, feet, yaw, default); return; }
            float turned = M.Flat(RealPose.Look).LengthSquared() > 0.01f ? M.YawOf(M.Flat(RealPose.Look)) - a.Motor.RigYaw : 0;
            Place(a, feet, M.Wrap(yaw - turned), RealPose);
            a.Look = M.Rotate(M.Yaw(yaw), M.Forward);
            RealPose.Look = a.Look;
        }

        public void Place(Ape a, Vector3 feet, float yaw, ApeInput pose)
        {
            Vector3 head = feet + M.Up * (ApeMotor.RestHeight + 0.12f); a.Moved++;
            if (a.Motor != null) a.Motor.Teleport(head, yaw, pose);
            a.Head = head; a.Vel = Vector3.Zero;
            a.Look = M.Rotate(M.Yaw(yaw), M.Forward);
            a.HeldBy = -1; a.StretchL = a.StretchR = a.StretchHead = a.StretchBody = 0;
            _lastHandL = _lastHandR = Vector3.Zero;
        }

        public void Step(in PlayerInput input, float dt)
        {
            dt = M.Clamp(dt, 0.0005f, 0.05f);
            Time += dt;
            World.SetTime(Time);

            if (Countdown > 0 && !Waiting)
            {
                int before = (int)Math.Ceiling(Countdown);
                Countdown -= dt;
                if (Countdown <= 0) Say(EvKind.Go, Me.Head);
                else if ((int)Math.Ceiling(Countdown) != before) Say(EvKind.Count, Me.Head, -1, (int)Math.Ceiling(Countdown));
            }
            bool live = Countdown <= 0 && !Over;
            if (live) { Clock += dt; if (!Safe && !Can.StopClock) Timer -= dt; }

            StepPlayer(Me, input, dt, live);
            StepPunch(Me, dt);
            for (int i = 1; i < Apes.Count; i++) if (Apes[i].Far) StepFar(Apes[i], dt); else StepBot(Apes[i], dt, live);
            for (int i = 0; i < Apes.Count; i++) if (!Apes[i].Far) StepBody(Apes[i], dt);
            StepSenses(dt);
            StepSpots(dt, live);
            StepBlasts(dt);
            StepShots(dt);
            StepGibs(dt);
            StepCrumble(dt);
            if (Online) DealFoes(dt); if (live) { StepEnemies(dt); StepMode(dt); }
            StepDark(dt, live);
        }

        // ---------------------------------------------------------------- player

        private MoveTuning TuningFor(Ape a)
        {
            MoveTuning t = MoveTuning.Ape;
            t.MaxPush *= Mods.Push; t.MaxFlow *= Mods.Flow; t.Gravity *= Mods.Gravity;
            if (a.Class == ApeClass.Floater) t.AirSteer *= 1.8f;
            if (a.IsBeast) { t.MaxPush *= 1.18f; t.MaxFlow *= 1.12f; t.PushMul *= 1.1f; }
            if (a.Rush > 0) { t.MaxPush *= 1.3f; t.MaxFlow *= 1.35f; t.PushMul *= 1.15f; }
            if (a.Float > 0) { t.Gravity *= 0.3f; t.AirSteer *= 2f; }
            if (a.Sticky > 0) { t.MaxPush *= 0.68f; t.MaxFlow *= 0.6f; }
            // Seeing stars.
            if (a == Me && a.Stun > 0) { t.MaxPush *= 0.45f; t.MaxFlow *= 0.4f; }
            OwnerTuning(a, ref t);
            return t;
        }

        private void StepPlayer(Ape a, in PlayerInput input, float dt, bool live)
        {
            ApeMotor m = a.Motor;
            m.Tuning = TuningFor(a);
            m.LeftOn = a.LeftArm; m.RightOn = a.RightArm;
            m.Frozen = !a.Alive || a.Finished || a.Out || (!live && !Safe) || a.LateStart > 0 || Digging > 0;

            ApeInput pose = RealPose = input.Pose;
            bool super = input.Super && a.Stamina >= SuperCost;
            pose.Super = super; OwnerFly(a, input, dt);
            m.Step(pose, dt, Time);
            a.Head = m.Head; a.Vel = m.Velocity; a.HandL = m.Left.Pos; a.HandR = m.Right.Pos;
            if (M.Flat(pose.Look).LengthSquared() > 0.01f) a.Look = pose.Look;

            if (a.Alive && !m.Frozen)
            {
                if (m.SuperUsed) { a.Stamina -= SuperCost; Say(EvKind.Super, a.Head, a.Id); }
                else if (m.Launched && m.Speed > 3f) Say(EvKind.Launch, a.Head, a.Id, 0, m.Speed / 10f);
                if (m.Bounced) Say(EvKind.Bounce, a.Head, a.Id);
                if (m.Left.Landed) Say(EvKind.Land, m.Left.Pos, a.Id, (int)m.Left.Mat, M.Clamp01(m.Left.LandSpeed / 6f), M.Right * -1);
                if (m.Right.Landed) Say(EvKind.Land, m.Right.Pos, a.Id, (int)m.Right.Mat, M.Clamp01(m.Right.LandSpeed / 6f), M.Right);
                if (m.Touching || m.OnGround) a.HopsLeft = Mods.AirHops;
                else if (input.Super && !_superHeld && a.HopsLeft > 0)
                {
                    a.HopsLeft--;
                    m.Kick(new Vector3(m.Velocity.X, Math.Max(m.Velocity.Y, 0) * 0.3f + 6.2f, m.Velocity.Z));
                    Say(EvKind.Launch, a.Head, a.Id, 1);
                }
                if (input.Dive && !_diveHeld && !Can.Fly) UseAbility(a, M.Norm(input.Aim, a.Look));
                TouchCrumble(m);
            }
            _diveHeld = input.Dive; _superHeld = input.Super;
            StepGrips(a, input, dt);
            _lastHandL = a.HandL - a.Head; _lastHandR = a.HandR - a.Head;
        }

        /// <summary>The right-trigger move. Every class can parry with it, but each moves differently.</summary>
        public bool UseAbility(Ape a, Vector3 aim)
        {
            if (!a.Alive || a.Finished) return false;
            if (a.IsBeast && a.Monster >= 0) return UsePower(a, aim);
            // Pressing again mid-dive reopens the parry window, so you can time it exactly.
            if (a.Motor != null && a.Motor.Diving > 0 && a.ParryWait <= 0)
            {
                a.Parry = Mods.ParryWindow * 0.8f; a.ParryWait = 0.6f;
                Say(EvKind.Dive, a.Head, a.Id, 1);
                return true;
            }
            if (a.Stamina < DiveCost || a.ParryWait > 0) return false;
            a.Stamina -= DiveCost;
            a.Parry = Mods.ParryWindow; a.ParryWait = 0.25f;
            if (a.HeldBy != -1) Free(a); if (a.Grasp >= 0) SlipAway(a);
            if (a.Motor != null)
            {
                Vector3 v = a.Motor.Velocity;
                switch (a.Class)
                {
                    case ApeClass.Rusher: a.Rush = 3f; a.Motor.Kick(M.Norm(M.Flat(aim), M.Forward) * Math.Max(9f, M.Flat(v).Length()) + M.Up * Math.Max(2.5f, v.Y)); break;
                    case ApeClass.Floater: a.Float = 1.8f; a.Motor.Kick(M.ClampMag(M.Flat(v) + M.Flat(aim) * 4f, Math.Max(16f, M.Flat(v).Length())) + M.Up * Math.Max(5.5f, v.Y)); break;
                    default: a.Motor.StartDive(aim, Math.Max(DiveSpeed, Math.Min(18f, v.Length() + 2f))); break;
                }
            }
            Say(EvKind.Dive, a.Head, a.Id, 0, 1, aim);
            return true;
        }

        private void StepBody(Ape a, float dt)
        {
            float D(float t) => t > 0 ? t - dt : 0;
            a.Safe = D(a.Safe); a.Parry = D(a.Parry); a.ParryWait = D(a.ParryWait); a.Sticky = D(a.Sticky);
            a.Stun = D(a.Stun); a.Rush = D(a.Rush); a.Float = D(a.Float); a.Volt = D(a.Volt); a.Five = D(a.Five);
            if (Countdown <= 0) a.LateStart = D(a.LateStart);

            if (!a.Alive)
            {
                if (a.Out || a.Finished) return;
                a.Respawn -= dt;
                if (a.Respawn <= 0 && !Over) Revive(a);
                return;
            }
            if (a.Finished) return;

            a.Hp = Math.Min(Mods.Hp, a.Hp + Mods.Regen * dt);
            a.Stamina = Math.Min(Mods.Stamina, a.Stamina + Mods.StaminaRegen * (a.Volt > 0 ? 3f : 1f) * dt);
            OwnerBody(a);
            if (a.Bleed > 0) { a.Bleed -= dt; a.Hp -= 2.2f * dt; if (a.Hp <= 0) { Die(a, Cause.Bleed, Vector3.Zero); return; } }

            if (Online) StepGrasp(a, dt); StepHeld(a, dt);

            float along = Map.Progress(a.Head + M.Down * ApeMotor.RestHeight, out float stray);
            if (stray < 6f) { a.Distance = along; }
            if (!Safe && Map.HasWater && a.Head.Y < Map.WaterY + 0.3f && !a.IsBot) Splash(a);
            if (Safe && a.Head.Y < -20f) Place(a, Map.Spawn, Map.SpawnYaw);

            // Remember the last section you stood on.
            if (a.Motor != null && !Safe && (a.Motor.OnGround || a.Motor.Touching) && stray < 5f)
            {
                int c = ChunkAt(along);
                if (c > a.Chunk) { a.Chunk = c; Say(EvKind.Checkpoint, a.Head, a.Id, c); }
            }
        }

        public int ChunkAt(float along)
        {
            float walked = 0; int c = 0;
            for (int i = 1; i < Map.Path.Count; i++)
            {
                if (along + 0.01f < walked) break;
                c = Map.PathChunk[i - 1];
                walked += (Map.Path[i] - Map.Path[i - 1]).Length();
            }
            return along >= walked - 0.01f ? Map.PathChunk[Map.PathChunk.Count - 1] : c;
        }

        private void Splash(Ape a)
        {
            Say(EvKind.Splash, new Vector3(a.Head.X, Map.WaterY, a.Head.Z), a.Id);
            if (Untouchable(a)) { BackToSection(a); return; }
            a.Hp -= Mods.FallHurt; a.LastHurt = Cause.Water;
            LosePockets(a);
            if (a.Hp <= 0) { Die(a, Cause.Water, M.Up * 4f); return; }
            Say(EvKind.Hurt, a.Head, a.Id, (int)Cause.Water);
            BackToSection(a);
        }

        private void BackToSection(Ape a)
        {
            int c = Math.Max(a.Chunk, FirstSolidChunk());
            int stop = Route.FirstIn(c);
            Vector3 p = Route.At(stop, Time), next = Route.At(stop + 1, Time);
            if (a.Motor != null)
            {
                Vector3 face = M.Flat(next - p);
                float yaw = face.LengthSquared() > 0.01f ? M.YawOf(face) : a.Motor.RigYaw;
                Place(a, p, yaw);
            }
            else { a.Moved++; a.Stop = stop; a.HopT = 1; a.Wait = 0.3f; a.Falling = false; a.Head = p + M.Up * 0.8f; a.HopFrom = p; }
            a.Safe = 1.5f;
            Say(EvKind.Respawn, a.Head, a.Id);
        }

        // ---------------------------------------------------------------- getting hurt

        /// <summary>
        /// Something hits an ape. Returns true if it landed, false if it was dodged. If the ape was mid-parry the
        /// attacker is the one that suffers; the caller finds out through "parried".
        /// </summary>
        public bool Hurt(Ape a, float damage, Cause cause, Vector3 push, out bool parried)
        {
            parried = false; if (a.Far) return false;
            if (!a.Alive || a.Finished || Over || Untouchable(a)) return false;
            if (a.Parry > 0 && cause != Cause.TimeUp && cause != Cause.Collapse) { parried = true; Parried(a); return false; }
            if (a.Safe > 0) return false;
            a.Hp -= damage; a.Safe = 0.7f; a.LastHurt = cause; a.Yell = 0.7f;
            LosePockets(a);
            Say(EvKind.Hurt, a.Head, a.Id, (int)cause, damage / 50f, push);
            if (push != Vector3.Zero) Knock(a, push);
            if (a.Hp <= 0) Die(a, cause, push);
            else if (Mods.WeakSockets && damage >= 20f && a.Arms > 0 && Rng.Chance(0.4f)) RipArm(a, a.LeftArm && (!a.RightArm || Rng.Chance(0.5f)), cause, push);
            return true;
        }

        private void LosePockets(Ape a)
        {
            if (a != Me || Mods.LoosePockets <= 0) return;
            Scrap = Math.Max(0, Scrap - Mods.LoosePockets);
        }

        private void Knock(Ape a, Vector3 push)
        {
            if (a.Far) return;
            if (a.Motor != null) a.Motor.Kick(a.Motor.Velocity * 0.3f + push);
            else { a.Stun = Math.Max(a.Stun, 0.45f); }
        }

        private const float ParryTop = 20f;

        private void Parried(Ape a)
        {
            a.Stamina = Math.Min(Mods.Stamina, a.Stamina + 35f);
            a.Safe = 0.5f; a.Parries++;
            Say(EvKind.Parry, a.Head, a.Id);
            if (a.Motor != null)
            {
                Vector3 v = a.Motor.Velocity, f = M.Norm(M.Flat(v), M.Norm(M.Flat(a.Look), M.Forward));
                // A bit faster each time, but not without end: with a crowd round you it used to add up to more than anybody can do.
                float fast = M.Flat(v).Length(); a.Motor.Kick(f * Math.Max(12f, Math.Max(fast, Math.Min(fast + 2.5f, ParryTop))) + M.Up * Math.Max(4.5f, v.Y));
            }
        }

        /// <summary>Tears an arm off. The arm becomes something you can pick up, and put back.</summary>
        public void RipArm(Ape a, bool left, Cause cause, Vector3 pull)
        {
            if (a.Far || !a.Alive || Untouchable(a) || (left ? !a.LeftArm : !a.RightArm)) return;
            TearArm(a, left, cause, pull);
            if (a.Motor != null) a.Motor.Kick(a.Motor.Velocity);
        }

        /// <summary>What losing an arm looks like.</summary>
        private void TearArm(Ape a, bool left, Cause cause, Vector3 pull)
        {
            Vector3 at = a.Shoulder(left);
            if (left) a.LeftArm = false; else a.RightArm = false;
            a.StretchL = left ? 0 : a.StretchL; a.StretchR = left ? a.StretchR : 0;
            a.Bleed = 6f; a.LastHurt = cause;
            Toss(left ? Part.ArmL : Part.ArmR, a, at, pull * 0.6f + M.Up * 2.5f);
            a.Yell = 1.4f; Say(EvKind.RipArm, at, a.Id, left ? 0 : 1, 1, pull);
        }

        public void Die(Ape a, Cause cause, Vector3 push, bool half = false)
        {
            if (a.Far || !a.Alive || Untouchable(a) && cause != Cause.Cut) return;
            a.How = half ? 2 : 0; Fall(a, cause, push, half); a.Respawn = 2.6f;

            if (a.IsDummy) a.Respawn = 4f;
            if (Mode == Mode.Hunt && !Safe) a.Out = true;
            if (Mode == Mode.Monster) a.Out = true;
            if (cause == Cause.Cut || (Mode == Mode.LastLap && (cause == Cause.Collapse || cause == Cause.TimeUp))) a.Out = true;
            if (a == Me && !Safe && (Mode == Mode.DiveRun || Mode == Mode.Daily))
            {
                if (Spares > 0) Spares--;
                else { a.Out = true; Over = true; OverCause = cause; }
            }
        }

        /// <summary>What dying looks like. It is the same for an ape that died on another machine.</summary>
        private void Fall(Ape a, Cause cause, Vector3 push, bool half)
        {
            a.Alive = false; a.Hp = 0; a.LastHurt = cause; a.HeldBy = a.Grasp = -1; a.StretchL = a.StretchR = a.StretchHead = a.StretchBody = 0;
            Vector3 c = a.Chest;
            Toss(Part.Head, a, a.Head, push * 0.5f + M.Up * 4f + Spray(1.5f));
            Toss(Part.Chest, a, c, push * 0.3f + Spray(2f) + M.Up * 2f);
            Toss(Part.Hips, a, c + M.Down * 0.15f, push * 0.3f + Spray(2f));
            if (a.LeftArm) Toss(Part.ArmL, a, a.Shoulder(true), push * 0.4f + Spray(3f) + M.Up * 2.5f);
            if (a.RightArm) Toss(Part.ArmR, a, a.Shoulder(false), push * 0.4f + Spray(3f) + M.Up * 2.5f);
            a.LeftArm = a.RightArm = false;
            Spill(c, push, half ? 5 : 3, cause == Cause.Bomb || cause == Cause.Bomby || cause == Cause.TimeUp);
            Say(half ? EvKind.RipHalf : EvKind.Death, c, a.Id, (int)cause, 1, push);
            if (Mode == Mode.Monster && !Safe && !a.IsBeast) { Kills++; Timer += KillGain; }
        }

        private Vector3 Spray(float s) => new Vector3(Rng.Range(-s, s), Rng.Range(0, s), Rng.Range(-s, s));

        private void Revive(Ape a)
        {
            a.Alive = true; a.LeftArm = a.RightArm = true; a.Hp = Mods.Hp; a.Stamina = Mods.Stamina; a.Bleed = a.Yell = 0;
            if (a.IsDummy) return;
            if (Safe) { Place(a, Map.Spawn, Map.SpawnYaw); Say(EvKind.Respawn, a.Head, a.Id); a.Safe = 1; }
            else BackToSection(a);
            a.Safe = 2.5f;
            // It does not wait at the respawn point.
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Late && a == Me && Mine(Enemies[i])) Enemies[i].Pos = a.Head - M.Norm(M.Flat(a.Look), M.Forward) * 22f + M.Up * 4f;
        }

        // ---------------------------------------------------------------- being held

        private void StepHeld(Ape a, float dt)
        {
            a.Yell = Math.Max(0, a.Yell - dt);
            if (a.HeldBy == -1) { a.StretchL = Ease(a.StretchL, dt); a.StretchR = Ease(a.StretchR, dt); a.StretchHead = Ease(a.StretchHead, dt); a.StretchBody = Ease(a.StretchBody, dt); return; }
            bool foe = a.HeldBy >= 0;
            if (foe && (a.HeldBy >= Enemies.Count || Enemies[a.HeldBy].Stun > 0 || Enemies[a.HeldBy].Gone)) { Free(a); return; }
            Ape beast = null;
            if (!foe)
            {
                beast = Apes[-2 - a.HeldBy];
                if (!beast.Alive || beast.Stun > 0) { Free(a); return; }
                a.HeldAt = beast.Head + M.Norm(M.Flat(beast.Look), M.Forward) * 0.55f + M.Down * 0.15f;
            }
            a.HeldFor += dt;
            float need = (foe ? 1.6f : 1.5f) * Mods.SocketTime, k = M.Clamp01(a.HeldFor / need);
            if (a.HeldLeft) a.StretchL = k * 0.5f; else a.StretchR = k * 0.5f;

            // Held apes can only strain against the grip.
            Vector3 s = a.Shoulder(a.HeldLeft), d = a.HeldAt - s;
            float slack = 0.45f + k * 0.3f, len = d.Length();
            if (len > slack)
            {
                Vector3 fix = d / len * (len - slack);
                if (a.Motor != null) { a.Motor.Shift(fix * Math.Min(1f, dt * 14f)); a.Motor.Velocity *= Math.Max(0, 1 - 8f * dt); a.Head = a.Motor.Head; }
                else a.Head += fix * Math.Min(1f, dt * 10f);
            }
            if (a.HeldFor < need) return;

            Vector3 pull = M.Norm(d, M.Down) * 5f;
            Cause why = foe ? Cause.Shreddy : Cause.Beast;
            bool left = a.HeldLeft;
            a.HeldBy = -1; a.HeldFor = 0;
            if (beast != null)
            {
                beast.Rips++; beast.Prey = -1; beast.Cool = 2.4f;
                if (a.Arms <= 1) { Die(a, why, pull, true); return; }
            }
            if ((left ? a.LeftArm : a.RightArm) == false) left = !left;
            RipArm(a, left, why, pull);
            a.Hp -= 20; a.Safe = 1.2f;
            if (a.Hp <= 0 || a.Arms == 0) Die(a, why, pull);
        }

        private static float Ease(float v, float dt) => v > 0.002f ? v * Math.Max(0, 1 - 14f * dt) : 0f;

        public void Grabbed(Ape a, int by, bool left, Vector3 at)
        {
            if (!a.Alive || a.HeldBy != -1 || a.Finished || Untouchable(a)) return;
            if (a.Far) { if (by <= -2) Send(NoteKind.Grab, a, (int)Apes[-2 - by].Net); return; }
            if (left ? !a.LeftArm : !a.RightArm) left = !left;
            a.HeldBy = by; a.HeldLeft = left; a.HeldFor = 0; a.HeldAt = at;
            Say(EvKind.Grabbed, at, a.Id, by);
        }

        public void Free(Ape a)
        {
            if (a.HeldBy == -1) return;
            int by = a.HeldBy;
            a.HeldBy = -1; a.HeldFor = 0;
            a.Safe = Math.Max(a.Safe, 1f);
            if (by >= 0 && by < Enemies.Count) Enemies[by].Calm(3f);
            else if (by <= -2) { Apes[-2 - by].Cool = 2f; Apes[-2 - by].Prey = -1; }
            Say(EvKind.Freed, a.Head, a.Id);
        }

        // ---------------------------------------------------------------- things lying around

        private void StepSpots(float dt, bool live)
        {
            for (int i = 0; i < Taken.Length; i++)
            {
                Spot s = Map.Spots[i];
                switch (s.Kind)
                {
                    case SpotKind.Scrap:
                    case SpotKind.ScrapBag:
                        if (Taken[i]) break;
                        Ape a = Me;
                        if (!a.Alive) break;
                        float r = Mods.Magnet + s.Size;
                        if (Near(a, s.Pos, r))
                        {
                            Taken[i] = true;
                            Earn(s.Kind == SpotKind.Scrap ? 2 : 15);
                            Say(s.Kind == SpotKind.Scrap ? EvKind.Scrap : EvKind.Bag, s.Pos, 0, i);
                        }
                        break;
                    case SpotKind.Skull:
                        if (Taken[i] || !Me.Alive || !Near(Me, s.Pos, s.Size)) break;
                        Taken[i] = true; Say(EvKind.Skull, s.Pos, 0, s.Variant);
                        break;
                    case SpotKind.Thorn:
                        for (int k = 0; k < Apes.Count; k++)
                        {
                            Ape t = Apes[k];
                            if (!t.Alive || t.IsBot || t.Far || t.Safe > 0) continue;
                            if ((t.Head - s.Pos).Length() < s.Size + 0.2f || (t.Chest - s.Pos).Length() < s.Size + 0.18f || (t.HandL - s.Pos).Length() < s.Size || (t.HandR - s.Pos).Length() < s.Size)
                                Hurt(t, 15, Cause.Thorn, M.Norm(M.Flat(t.Head - s.Pos), -M.Forward) * 4.5f + M.Up * 3.5f, out _);
                        }
                        break;
                    case SpotKind.Beacon:
                        for (int k = 0; k < Apes.Count; k++)
                        {
                            Ape t = Apes[k];
                            if (!t.Alive || t.Far || (t.Head - s.Pos).Length() > s.Size + 0.8f) continue;
                            if (t.Hp < Mods.Hp) t.Hp = Math.Min(Mods.Hp, t.Hp + 30f * dt);
                            if (t.Arms < 2) { t.LeftArm = t.RightArm = true; t.Bleed = 0; Say(EvKind.Regrow, t.Head, t.Id); }
                            if (t == Me && !Taken[i]) { Taken[i] = true; Say(EvKind.Beacon, s.Pos, 0, i); }
                        }
                        break;
                    case SpotKind.BoostRing:
                        if (Me.Alive && Me.Motor.Velocity.LengthSquared() > 1f && _ringWait <= 0 && InRing(s, Me.Head)) FlyRing(i);
                        break;
                    case SpotKind.VoltTile:
                        if (Me.Alive && Me.Volt <= 0 && M.FlatDist(Me.Head, s.Pos) < s.Size && Math.Abs(Me.Head.Y - s.Pos.Y) < 1.6f)
                        {
                            Me.Volt = 4f; Me.Stamina = Mods.Stamina; Say(EvKind.Volt, s.Pos, 0);
                        }
                        break;
                    case SpotKind.Exit:
                        if (!live || Safe) break;
                        for (int k = 0; k < Apes.Count; k++)
                        {
                            Ape t = Apes[k];
                            if (t.Alive && !t.Finished && !t.IsBeast && !t.IsBot && !t.Far && (t.Head - s.Pos).Length() < s.Size) Finish(t);
                        }
                        break;
                }
            }
            if (_ringWait > 0) _ringWait -= dt;
        }

        private float _ringWait;

        private static bool InRing(Spot s, Vector3 p)
        {
            Vector3 d = p - s.Pos;
            float front = Vector3.Dot(d, s.Dir);
            return Math.Abs(front) < 0.8f && (d - s.Dir * front).Length() < s.Size;
        }

        /// <summary>A ring throws you at whatever comes next, so a clean entry always makes the line.</summary>
        private void FlyRing(int spot)
        {
            Vector3 aim = Map.Spots[spot].Pos + Map.Spots[spot].Dir * 8f;
            for (int i = 0; i < Route.Stops.Count - 1; i++) if (Route.Stops[i].Ring == spot) { aim = Route.At(i + 1, Time); if (Route.Stops[i + 1].Ring < 0) aim += M.Up * (ApeMotor.RestHeight + 0.5f); break; }
            Me.Motor.Tuning = TuningFor(Me);
            Me.Motor.StartDive(M.Forward, 1);
            Me.Motor.Velocity = RingShot(Me.Head, aim, Me.Motor.Tuning.Gravity);
            Me.Parry = Mods.ParryWindow;
            _ringWait = 0.4f;
            Say(EvKind.Ring, Map.Spots[spot].Pos, 0, spot);
        }

        /// <summary>Launch velocity that reaches a point when gravity starts weak, the way a dive does.</summary>
        public static Vector3 RingShot(Vector3 from, Vector3 to, float gravity)
        {
            Vector3 flat = M.Flat(to - from);
            float d = flat.Length(), t = Math.Max(0.15f, d / RingSpeed);
            float light = Math.Min(t, ApeMotor.DiveTime), rest = t - light, gl = gravity * 0.25f;
            // Height lost to gravity over both phases, starting from zero vertical speed.
            float drop = 0.5f * gl * light * light + gl * light * rest + 0.5f * gravity * rest * rest;
            float vy = (to.Y - from.Y + drop) / t;
            return M.Norm(flat, M.Forward) * (d / t) + M.Up * M.Clamp(vy, -16f, 14f);
        }

        private bool Near(Ape a, Vector3 p, float r) =>
            (a.Head - p).LengthSquared() < r * r || (a.Chest - p).LengthSquared() < r * r ||
            (a.LeftArm && (a.HandL - p).LengthSquared() < r * r) || (a.RightArm && (a.HandR - p).LengthSquared() < r * r);

        public void Earn(int amount) { Scrap += (int)Math.Ceiling(amount * Mods.Yield); }

        private void TouchCrumble(ApeMotor m)
        {
            for (int k = 0; k < 3; k++)
            {
                int s = m.SurfaceOf(k);
                if (s < 0 || World.ShapeAt(s).Mat != Mat.Crumble) continue;
                Rattle(World.ShapeAt(s).Group);
            }
        }

        internal void Rattle(int group)
        {
            if (group <= 0 || group >= _crumble.Length || _crumble[group] != 0) return;
            Shake(group); Send(NoteKind.Rattle, null, group);
        }

        private void Shake(int group)
        {
            if (group <= 0 || group >= _crumble.Length || _crumble[group] != 0) return;
            _crumble[group] = 0.9f;
            for (int i = 0; i < _crumbleOrder.Length; i++)
                if (Map.Shapes[_crumbleOrder[i]].Group == group) { Say(EvKind.Crumble, Map.Shapes[_crumbleOrder[i]].Pos, -1, group); break; }
        }

        /// <summary>Seconds until a crumbling block falls. Zero means it is fine, negative means it is gone.</summary>
        public float CrumbleOf(int group) => group > 0 && group < _crumble.Length ? _crumble[group] : 0;

        private void StepCrumble(float dt)
        {
            for (int i = 1; i < _crumble.Length; i++)
            {
                if (_crumble[i] == 0) continue;
                bool standing = _crumble[i] > 0;
                _crumble[i] -= dt;
                if (standing && _crumble[i] <= 0) { _crumble[i] = -0.0001f; World.SetGone(i, true); }
                else if (_crumble[i] < -5f)
                {
                    int chunk = Map.GroupChunk[i];
                    _crumble[i] = 0;
                    if (chunk < 0 || chunk >= Front) World.SetGone(i, false);
                }
            }
        }

        // ---------------------------------------------------------------- bombs

        private void StepBlasts(float dt)
        {
            for (int i = 0; i < Blasts.Length; i++)
            {
                if (Blasts[i].Gone) continue;
                ref Blast b = ref Blasts[i];
                if (b.HeldBy < 0 && b.Loose)
                {
                    b.Vel.Y -= 9.81f * dt;
                    Vector3 to = b.Pos + b.Vel * dt;
                    if (World.SphereCast(b.Pos, to, 0.2f, out Hit h)) { b.Pos = h.Center; b.Vel = Vector3.Reflect(b.Vel, h.Normal) * 0.45f; }
                    else b.Pos = to;
                    if (!b.Far) for (int e = 0; e < Enemies.Count; e++) if (e != b.By - 1 && Enemies[e].Here && (Enemies[e].Pos - b.Pos).Length() < Enemies[e].Size + 0.3f) b.Fuse = 0;
                    if (Mode == Mode.Monster && !b.Far) for (int k = 0; k < Apes.Count; k++) if (Apes[k].Alive && !Apes[k].IsBeast && (Apes[k].Chest - b.Pos).Length() < 0.8f) b.Fuse = 0;
                    if (b.Pos.Y < Map.WaterY) { b.Gone = true; continue; }
                }
                if (!b.Lit)
                {
                    if (Countdown > 0) continue;
                    for (int k = 0; k < Apes.Count; k++)
                        if (Apes[k].Alive && !Apes[k].IsBot && !Apes[k].Far && (Apes[k].Head - b.Pos).Length() < 1.7f) { b.Lit = true; b.Fuse = 1.1f; b.Far = false; Say(EvKind.Fuse, b.Pos, k, i); Send(NoteKind.Fuse, Apes[k], i, 0, b.Pos, default, b.Fuse); break; }
                    continue;
                }
                b.Fuse -= dt;
                // Whoever threw it says when it goes off. If they are gone, it fizzles out.
                if (b.Far) { b.Fuse = Math.Max(b.Fuse, -2); if (b.Fuse < -1.5f) b.Gone = true; continue; }
                if (b.Fuse > 0) continue;
                b.Gone = true; DropBomb(i); Cause why = b.By > 0 ? Cause.Bomby : Cause.Bomb;
                Send(NoteKind.Boom, null, i, (int)why, b.Pos); Boom(b.Pos, why, b.By - 1);
            }
        }

        /// <summary>How far a bang reaches, in metres.</summary>
        public const float BoomAt = 2.8f;

        /// <summary>A bang. "far" means somebody else made it, and sees to the enemies too.</summary>
        public void Boom(Vector3 at, Cause cause = Cause.Bomb, int by = -1, bool far = false)
        {
            Say(EvKind.Boom, at);
            for (int k = 0; k < Apes.Count; k++)
            {
                Ape a = Apes[k];
                Vector3 d = a.Chest - at; float l = d.Length();
                if (l > BoomAt || !a.Alive || a.Far) continue;
                float f = 1f - l / BoomAt * 0.6f;
                Vector3 push = M.Norm(d + M.Up * 0.7f, M.Up) * (11f * f * (Mods.BlastHurt < 1 ? 1.3f : 1f));
                // Blast jumps are allowed: even a dodged bomb still throws you.
                if (!Hurt(a, 40f * f * Mods.BlastHurt, cause, push, out bool parried) && !parried && a.Alive) Knock(a, push);
                if (Mode == Mode.Monster && !a.IsBeast && a.Alive && !parried) a.Stun = Math.Max(a.Stun, 1.3f);
            }
            if (!far) for (int e = 0; e < Enemies.Count; e++) if (e != by && !Enemies[e].Late && (Enemies[e].Pos - at).Length() < 2.4f + Enemies[e].Size) StunFoe(e);
        }

        // ---------------------------------------------------------------- body parts

        private void Toss(Part part, Ape a, Vector3 at, Vector3 vel)
        {
            if (Gibs.Count > 110) { if (Gibs[0].HeldBy >= 0) DropHand(Gibs[0].HeldBy); Gibs.RemoveAt(0); }
            Gibs.Add(new Gib { Part = part, Owner = a.Id, Fur = a.Fur, Hat = a.Hat, Outfit = a.Outfit, Pos = at, Vel = vel, Spin = new Vector3(Rng.Range(-9, 9), Rng.Range(-9, 9), Rng.Range(-9, 9)), Rot = M.Euler(Rng.Range(0, 360), Rng.Range(0, 360), 0) });
        }

        /// <summary>What an ape is full of.</summary>
        private void Spill(Vector3 at, Vector3 push, int meat, bool burst)
        {
            void One(Part p) => Gibs.Add(new Gib { Part = p, Pos = at + Spray(0.12f), Vel = push * 0.35f + Spray(2.6f) + M.Up * 2.6f, Spin = Spray(14f), Life = 16f });
            One(Part.Heart); One(Part.Guts); One(Part.Bone); One(Part.Bone);
            for (int i = 0; i < meat; i++) One(Part.Meat);
            // Only a blast opens the skull.
            if (burst) { One(Part.Brain); One(Part.Eye); One(Part.Eye); }
            while (Gibs.Count > 110) { if (Gibs[0].HeldBy >= 0) DropHand(Gibs[0].HeldBy); Gibs.RemoveAt(0); }
        }

        internal void Junk(Vector3 at, int n, int tint)
        {
            for (int i = 0; i < n; i++) Gibs.Add(new Gib { Part = Part.Junk, Owner = -1, Fur = tint, Pos = at + Spray(0.2f), Vel = Spray(4f) + M.Up * 3f, Spin = Spray(12f), Life = 12f });
        }

        private float _binWait;
        private int _binNext;

        /// <summary>Tops up the bin of spare parts by the hoop.</summary>
        private void FillBin(float dt)
        {
            if (_bin < 0 || (_binWait -= dt) > 0) return;
            _binWait = 0.5f; Vector3 at = Map.Spots[_bin].Pos; int have = 0;
            for (int i = 0; i < Gibs.Count; i++) if (Gibs[i].HeldBy < 0 && (Gibs[i].Pos - at).Length() < Map.Spots[_bin].Size) have++;
            if (have >= 4) return;
            Part[] what = { Part.Head, Part.ArmL, Part.Head, Part.ArmR };
            Gibs.Add(new Gib { Part = what[_binNext++ % 4], Owner = -1, Fur = Rng.Int(Looks.Common), Pos = at + new Vector3(Rng.Range(-0.3f, 0.3f), 0.5f, Rng.Range(-0.12f, 0.12f)), Spin = Spray(4f), Life = 1e6f, Age = 99 });
        }

        private void StepGibs(float dt)
        {
            FillBin(dt);
            for (int i = Gibs.Count - 1; i >= 0; i--)
            {
                Gib g = Gibs[i];
                if (g.HeldBy >= 2)
                {
                    Ape by = Apes[(g.HeldBy - 2) / 2]; g.Age += dt; g.Pos = g.HeldBy % 2 == 0 ? by.HandL : by.HandR; g.Rot = Quaternion.Slerp(g.Rot, M.Yaw(M.YawOf(by.Look)) * M.Euler(-60, 0, 0), Math.Min(1, dt * 10f)); continue;
                }
                if (g.HeldBy >= 0)
                {
                    g.Age += dt; Vector3 old = g.Pos;
                    g.Pos = g.HeldBy == 0 ? Me.HandL : Me.HandR;
                    // Rammed down through the ring with your fist still on it.
                    if (Scored(old, g)) { int h0 = g.HeldBy; DropHand(h0); g.HeldBy = -1; g.Vel = M.Down * 3f; g.Thrown = 0; Say(EvKind.Dunk, HoopAt, 0, 1, 1); continue; }
                    g.Rot = Quaternion.Slerp(g.Rot, M.Yaw(M.YawOf(Me.Look)) * M.Euler(-60, 0, 0), Math.Min(1, dt * 10f));
                    // Hold your own arm to the empty socket and it goes back on.
                    if (g.Owner == Me.Id && Me.Alive && (g.Part == Part.ArmL && !Me.LeftArm || g.Part == Part.ArmR && !Me.RightArm) && (g.Pos - Me.Shoulder(g.Part == Part.ArmL)).Length() < 0.3f)
                    {
                        if (g.Part == Part.ArmL) Me.LeftArm = true; else Me.RightArm = true;
                        Me.Bleed = 0; DropHand(g.HeldBy); Gibs.RemoveAt(i);
                        Say(EvKind.Regrow, Me.Head, 0, 1);
                    }
                    else if (SellSpot(g.Pos)) { DropHand(g.HeldBy); Sell(i); }
                    continue;
                }
                g.Life -= dt; g.Thrown -= dt; g.Age += dt;
                if (g.Life <= 0 || g.Pos.Y < Map.WaterY - 1f) { Gibs.RemoveAt(i); continue; }
                g.Vel.Y -= 9.81f * dt;
                Vector3 to = g.Pos + g.Vel * dt, before = g.Pos;
                float r = g.Part >= Part.Junk ? 0.06f : 0.13f;
                if (World.SphereCast(g.Pos, to, r, out Hit h))
                {
                    g.Pos = h.Center; g.Vel = Vector3.Reflect(g.Vel, h.Normal) * 0.38f; g.Spin *= 0.5f;
                    if (g.Vel.Length() < 0.6f) { g.Vel = Vector3.Zero; g.Spin = Vector3.Zero; }
                }
                else g.Pos = to;
                if (g.Shot)
                {
                    if (Scored(before, g)) { g.Shot = false; g.Vel = new Vector3(g.Vel.X * 0.2f, g.Vel.Y * 0.5f, g.Vel.Z * 0.2f); Say(EvKind.Dunk, HoopAt, 0, 0, M.FlatDist(g.From, HoopAt)); }
                    else if (g.Vel == Vector3.Zero || g.Pos.Y < -3f) { g.Shot = false; if (_hoop >= 0 && M.FlatDist(g.From, HoopAt) < 9f) Say(EvKind.Miss, g.Pos, 0); }
                }
                if (g.Spin.LengthSquared() > 0.01f) g.Rot = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(M.Norm(g.Spin, M.Up), g.Spin.Length() * dt) * g.Rot);
                if (g.Thrown > 0)
                {
                    if (SellSpot(g.Pos)) { Sell(i); continue; }
                    for (int e = 0; e < Enemies.Count; e++)
                    {
                        if (!Enemies[e].Here || Enemies[e].Late || (Enemies[e].Pos - g.Pos).Length() > Enemies[e].Size + 0.2f) continue;
                        StunFoe(e); g.Thrown = 0; break;
                    }
                    for (int k = 1; k < Apes.Count && g.Thrown > 0; k++)
                        if (Apes[k].Alive && (Apes[k].Head - g.Pos).Length() < 0.45f) { if (!Apes[k].Far) Apes[k].Stun = 1f; g.Thrown = 0; Say(EvKind.Shove, g.Pos, k); }
                }
            }
        }

        private int _hoop = -1, _bin = -1;
        private Vector3 HoopAt => Map.Spots[_hoop].Pos;

        /// <summary>Did a part just drop through the hoop, from above?</summary>
        private bool Scored(Vector3 before, Gib g) => _hoop >= 0 && before.Y > HoopAt.Y && g.Pos.Y <= HoopAt.Y && before.Y - g.Pos.Y < 1f && M.FlatDist(Vector3.Lerp(before, g.Pos, (before.Y - HoopAt.Y) / Math.Max(1e-4f, before.Y - g.Pos.Y)), HoopAt) < Map.Spots[_hoop].Size - 0.03f;

        private bool SellSpot(Vector3 p)
        {
            for (int i = 0; i < Map.Spots.Count; i++)
            {
                Spot s = Map.Spots[i];
                if (s.Kind == SpotKind.Recycler && (p - s.Pos).Length() < s.Size) return true;
                if (s.Kind == SpotKind.Beacon && !Safe && M.FlatDist(p, s.Pos) < 0.8f && Math.Abs(p.Y - s.Pos.Y) < 1.3f) return true;
            }
            return false;
        }

        private void Sell(int i)
        {
            Gib g = Gibs[i];
            Gibs.RemoveAt(i);
            // Practice parts in the lobby pay almost nothing, or everyone would farm the dummy.
            Earn((int)((g.Part == Part.Heart && !Safe ? 25 : g.Part >= Part.Junk ? 3 : Safe ? 1 : 15) * (Safe ? 1 : Mods.GibWorth)));
            Say(EvKind.Recycle, g.Pos, 0);
        }
    }
}
