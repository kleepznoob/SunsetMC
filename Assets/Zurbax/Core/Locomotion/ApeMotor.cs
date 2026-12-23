using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>How strong an ape is. Upgrades, curses and classes change these numbers and nothing else.</summary>
    public struct MoveTuning
    {
        /// <summary>Fastest speed a single push can leave you with, in metres per second.</summary>
        public float MaxPush;
        /// <summary>How much of your hand speed turns into launch speed.</summary>
        public float PushMul;
        /// <summary>Fastest speed you can build up by chaining clean pushes.</summary>
        public float MaxFlow;
        /// <summary>Speed each clean push adds on top of what you already had.</summary>
        public float FlowGain;
        public float ArmLength;
        public float Gravity;
        /// <summary>How fast your flight bends toward where you look, in degrees per second.</summary>
        public float AirSteer;

        public static readonly MoveTuning Ape = new MoveTuning
        {
            MaxPush = 8.2f, PushMul = 1.3f, MaxFlow = 12.5f, FlowGain = 0.7f, ArmLength = 1.3f, Gravity = 9.81f, AirSteer = 40f
        };
    }

    /// <summary>Where the headset and controllers are, relative to the play space.</summary>
    public struct ApeInput
    {
        public Vector3 Head, Left, Right;
        /// <summary>Where the player is looking, in world space. Bends flight a little.</summary>
        public Vector3 Look;
        /// <summary>Held to spend stamina on a much harder push.</summary>
        public bool Super;
    }

    public struct HandState
    {
        /// <summary>Where the ape's hand is in the world. It stops at walls even when the real hand does not.</summary>
        public Vector3 Pos;
        public bool Touching;
        /// <summary>True only on the frame a hand lands, for sound and haptics.</summary>
        public bool Landed;
        public float LandSpeed;
        public Mat Mat;
        internal int Shape;
        internal float Age;
    }

    /// <summary>
    /// Two-handed ape movement. There are no legs and no thumbstick walking. A hand that touches something
    /// sticks to it, so moving that hand moves the body the other way. Let go mid-push and you keep the speed.
    /// Quick pushes in the direction you are already going stack up into flow, which is how you get really fast.
    /// </summary>
    public sealed class ApeMotor
    {
        public const float HandRadius = 0.05f;
        public const float HeadRadius = 0.18f;
        public const float BodyRadius = 0.17f;
        public const float ChestDrop = 0.22f;
        public const float HipDrop = 0.42f;
        /// <summary>Height of the head above the floor when resting.</summary>
        public const float RestHeight = HipDrop + BodyRadius;
        public const float MaxHandDrive = 14f;
        public const float MaxFall = 32f;
        public const float BounceSpeed = 10.5f;
        public const float SuperMul = 1.45f;
        public const float DiveTime = 0.6f;
        private const float WallShove = 2.2f;
        private const float WallGripDepth = 0.32f;
        private const float SpeedWindow = 0.085f;
        private const float LaunchThreshold = 0.4f;
        private const float UnstickDistance = 0.9f;

        public CollisionWorld World;
        public MoveTuning Tuning = MoveTuning.Ape;
        /// <summary>World position of the play space origin.</summary>
        public Vector3 Rig;
        public float RigYaw;
        public Vector3 Velocity;
        public HandState Left, Right;
        public Vector3 Head { get; private set; }
        public bool OnGround { get; private set; }
        public bool Bounced { get; private set; }
        public bool Frozen;
        /// <summary>A torn-off arm cannot push, grab or touch anything.</summary>
        public bool LeftOn = true, RightOn = true;
        /// <summary>Seconds of dive left. Zero when not diving.</summary>
        public float Diving;
        /// <summary>True on the step a push let go of the ground.</summary>
        public bool Launched { get; private set; }
        /// <summary>True on the step a super push was used.</summary>
        public bool SuperUsed { get; private set; }
        public float Speed => Velocity.Length();
        /// <summary>How long the hands have been in contact. Pushes sooner than this keep your speed.</summary>
        public float Contact => Touching ? _touchTime : 0;
        public const float CleanPush = 0.3f;
        public bool Touching => Left.Touching || Right.Touching;
        /// <summary>How many times the play space jumped under the player.</summary>
        public int Recentred { get; private set; }

        private readonly Vector3[] _move = new Vector3[24];
        private readonly float[] _moveDt = new float[24];
        private int _moveAt, _moveCount;
        private ApeInput _last;
        private bool _placed;
        private Vector3 _entry;
        private float _touchTime;

        public ApeMotor(CollisionWorld world) { World = world; }

        /// <summary>Puts the ape's head at a point and clears all momentum.</summary>
        public void Teleport(Vector3 head, float yaw, ApeInput input)
        {
            RigYaw = yaw;
            Rig = head - M.Rotate(M.Yaw(yaw), input.Head);
            Head = head;
            Velocity = Vector3.Zero;
            _moveCount = 0;
            // Hands start at the head, which is always in the open, and reach out from there. Starting them where the
            // controllers are could leave them under the floor.
            Left = Right = new HandState { Pos = head, Shape = -1 };
            _last = input;
            _placed = true;
            OnGround = false;
            Diving = 0;
            _entry = Vector3.Zero;
            _touchTime = 0;
        }

        /// <summary>Throws the body in a direction. Gravity is weak and steering is strong until it runs out.</summary>
        public void StartDive(Vector3 dir, float speed)
        {
            Velocity = M.Norm(dir, M.Forward) * speed;
            Diving = DiveTime;
            Left.Touching = Right.Touching = false;
            _moveCount = 0;
        }

        /// <summary>Changes speed at once, for knockback and boosts.</summary>
        public void Kick(Vector3 velocity)
        {
            Velocity = velocity;
            Left.Touching = Right.Touching = false;
            _moveCount = 0;
        }

        /// <summary>A pull from outside. Hands that hold on keep holding on.</summary>
        public void Push(Vector3 change) { Velocity += change; }

        /// <summary>Moves the whole body without touching its speed. Used when something has hold of you.</summary>
        public void Shift(Vector3 d)
        {
            Rig += d; Head += d; Left.Pos += d; Right.Pos += d;
        }

        /// <summary>The block a hand or the body is resting on, or -1.</summary>
        public int SurfaceOf(int which) => which == 0 ? (Left.Touching ? Left.Shape : -1) : which == 1 ? (Right.Touching ? Right.Shape : -1) : (OnGround ? _groundShape : -1);

        /// <summary>Turns on the spot, keeping the head where it is.</summary>
        public void Turn(float degrees)
        {
            Quaternion q = M.Yaw(degrees);
            Rig = Head + M.Rotate(q, Rig - Head);
            RigYaw += degrees;
            if (RigYaw > 180f) RigYaw -= 360f; else if (RigYaw < -180f) RigYaw += 360f;
            Velocity = M.Rotate(q, Velocity);
            for (int i = 0; i < _move.Length; i++) _move[i] = M.Rotate(q, _move[i]);
            if (!Left.Touching) Left.Pos = Head + M.Rotate(q, Left.Pos - Head);
            if (!Right.Touching) Right.Pos = Head + M.Rotate(q, Right.Pos - Head);
        }

        public void Step(ApeInput input, float dt, double worldTime)
        {
            if (!_placed) Teleport(Head, RigYaw, input);
            dt = M.Clamp(dt, 0.0005f, 0.1f);
            // Nobody's real head jumps half a metre in one frame. The headset was recentred, or a tool is dragging the play
            // space around: either way the ape stays where it is.
            Vector3 jump = input.Head - _last.Head;
            if (jump.Length() > 0.45f + 6f * dt) { Rig -= M.Rotate(M.Yaw(RigYaw), jump); _last.Head += jump; _last.Left += jump; _last.Right += jump; Recentred++; }
            // Long frames are split so fast hands cannot skip through thin surfaces.
            int parts = Math.Max(1, (int)Math.Ceiling(dt / 0.0171f));
            Bounced = false; Launched = false; SuperUsed = false;
            bool ll = false, rl = false; float ls = 0, rs = 0;
            ApeInput start = _last;
            double t0 = World.Time;
            if (worldTime < t0 || worldTime - t0 > 0.5) t0 = worldTime;
            for (int i = 1; i <= parts; i++)
            {
                float f = i / (float)parts;
                var part = new ApeInput
                {
                    Head = Vector3.Lerp(start.Head, input.Head, f),
                    Left = Vector3.Lerp(start.Left, input.Left, f),
                    Right = Vector3.Lerp(start.Right, input.Right, f),
                    Look = input.Look, Super = input.Super
                };
                SubStep(part, dt / parts, t0 + (worldTime - t0) * f);
                if (Left.Landed) { ll = true; ls = Math.Max(ls, Left.LandSpeed); }
                if (Right.Landed) { rl = true; rs = Math.Max(rs, Right.LandSpeed); }
            }
            Left.Landed = ll; Left.LandSpeed = ls;
            Right.Landed = rl; Right.LandSpeed = rs;
        }

        private void SubStep(ApeInput input, float dt, double worldTime)
        {
            Quaternion q = M.Yaw(RigYaw);

            // Anything you are holding or standing on that moves takes you with it.
            double before = World.Time;
            Vector3 carry = Vector3.Zero;
            if (Left.Touching) { Vector3 d = World.MoverDelta(Left.Shape, before, worldTime); Left.Pos += d; if (d != Vector3.Zero) carry = d; }
            if (Right.Touching) { Vector3 d = World.MoverDelta(Right.Shape, before, worldTime); Right.Pos += d; if (d != Vector3.Zero) carry = d; }
            if (carry == Vector3.Zero && OnGround) carry = World.MoverDelta(_groundShape, before, worldTime);
            World.SetTime(worldTime);
            if (carry != Vector3.Zero) { Rig += carry; Head += carry; }

            // Leaning or stepping in the real room moves the head, but never through a wall.
            Vector3 wanted = Rig + M.Rotate(q, input.Head);
            Vector3 lean = wanted - Head;
            if (lean.LengthSquared() > 1e-10f)
            {
                MoveBody(lean, 0f, false);
                Rig += Head - wanted;
            }

            Vector3 rigStart = Rig;
            bool wasTouching = Touching;

            if (Frozen) Velocity = Vector3.Zero;
            else if (!wasTouching)
            {
                Fly(input.Look, dt);
                if (Velocity.Y < -MaxFall) Velocity.Y = -MaxFall;
                Vector3 at = Head;
                MoveBody(Velocity * dt, dt, true);
                Rig += Head - at;
            }

            // Hands try to reach the controllers. Whatever is in the way pushes the body instead.
            Vector3 press = M.Down * (2f * Tuning.Gravity * dt * dt);
            Vector3 lTarget = Clamp(Rig + M.Rotate(q, input.Left));
            Vector3 rTarget = Clamp(Rig + M.Rotate(q, input.Right));
            Vector3 lEnd = lTarget, rEnd = rTarget;
            Hit lh = default, rh = default;
            bool lHit = LeftOn && Reach(ref Left, lTarget, press, out lEnd, out lh);
            bool rHit = RightOn && Reach(ref Right, rTarget, press, out rEnd, out rh);

            Vector3 lPush = lHit ? Grip(lEnd - lTarget, lh.Normal, M.Rotate(q, input.Left - _last.Left), Left.Age, dt) : Vector3.Zero;
            Vector3 rPush = rHit ? Grip(rEnd - rTarget, rh.Normal, M.Rotate(q, input.Right - _last.Right), Right.Age, dt) : Vector3.Zero;
            Vector3 push = lHit && rHit ? (lPush + rPush) * 0.5f : lPush + rPush;

            if ((lHit || rHit) && !Frozen)
            {
                push = M.ClampMag(push, MaxHandDrive * dt);
                Vector3 at = Head;
                MoveBody(push, dt, false);
                Rig += Head - at;
            }

            if (LeftOn) Settle(ref Left, Clamp(Rig + M.Rotate(q, input.Left)), lHit, lh, dt);
            else Left = new HandState { Pos = Clamp(Rig + M.Rotate(q, input.Left)), Shape = -1 };
            if (RightOn) Settle(ref Right, Clamp(Rig + M.Rotate(q, input.Right)), rHit, rh, dt);
            else Right = new HandState { Pos = Clamp(Rig + M.Rotate(q, input.Right)), Shape = -1 };

            Record(Rig - rigStart, dt);

            if (!Frozen && Touching)
            {
                if (!wasTouching) { _entry = Velocity; _touchTime = 0; Diving = 0; }
                _touchTime += dt;
                Velocity = Push(input.Super, out bool super);
                _superReady = super;
                if (Left.Touching && Left.Mat == Mat.Bounce) Bounce(lh.Normal);
                else if (Right.Touching && Right.Mat == Mat.Bounce) Bounce(rh.Normal);
            }
            else if (wasTouching && !Frozen)
            {
                Launched = Velocity.Length() > 1f;
                if (Launched && _superReady) SuperUsed = true;
                _superReady = false;
            }
            _last = input;
        }

        private int _groundShape = -1;
        private bool _superReady;

        private void Fly(Vector3 look, float dt)
        {
            float gravity = Tuning.Gravity, steer = Tuning.AirSteer;
            if (Diving > 0) { Diving = Math.Max(0, Diving - dt); gravity *= 0.25f; steer *= 3f; }
            Velocity.Y -= gravity * dt;

            Vector3 flat = M.Flat(Velocity), want = M.Flat(look);
            float speed = flat.Length();
            if (steer <= 0 || speed < 1f || want.LengthSquared() < 0.01f) return;
            float turn = M.YawOf(want) - M.YawOf(flat);
            while (turn > 180f) turn -= 360f;
            while (turn < -180f) turn += 360f;
            // Looking behind you should not swing you around.
            if (Math.Abs(turn) > 100f) return;
            turn = M.Clamp(turn, -steer * dt, steer * dt);
            flat = M.Rotate(M.Yaw(turn), flat);
            Velocity = new Vector3(flat.X, Velocity.Y, flat.Z);
        }

        /// <summary>Speed the body would leave with if both hands let go right now.</summary>
        private Vector3 Push(bool wantSuper, out bool super)
        {
            super = false;
            Vector3 avg = Average();
            float power = avg.Length();
            if (power <= LaunchThreshold) return Vector3.Zero;
            float max = Tuning.MaxPush, mul = Tuning.PushMul;
            if (wantSuper && power > 2f) { max *= SuperMul; mul *= SuperMul; super = true; }
            Vector3 v = M.ClampMag(avg * mul, max);

            // A clean push the way you were already moving keeps that speed and adds to it.
            Vector3 entry = M.Flat(_entry), flat = M.Flat(v);
            float had = entry.Length(), now = flat.Length();
            if (_touchTime < CleanPush && had > 2f && now > 1.5f && Vector3.Dot(entry / had, flat / now) > 0.7f)
            {
                float keep = Math.Min(had + Tuning.FlowGain, Math.Max(Tuning.MaxFlow, max));
                if (keep > now) v = flat / now * keep + M.Up * v.Y;
            }
            return v;
        }

        private Vector3 Clamp(Vector3 hand) => Head + M.ClampMag(hand - Head, Tuning.ArmLength);

        /// <summary>
        /// On a wall, a gentle press holds on instead of shoving you away, so you can climb hand over hand.
        /// A hard shove still throws you off, which is how you wall jump.
        /// </summary>
        private static Vector3 Grip(Vector3 push, Vector3 normal, Vector3 handMove, float age, float dt)
        {
            if (Math.Abs(normal.Y) > 0.55f) return push;
            float depth = Vector3.Dot(push, normal);
            if (depth <= 0) return push;
            float shove = -Vector3.Dot(handMove, normal);
            // The first moment of contact is the hand arriving, not a shove.
            float away = shove > WallShove * dt && age > 0.05f ? shove : 0f;
            if (depth > WallGripDepth) away = Math.Max(away, depth - WallGripDepth);
            return push - normal * (depth - Math.Min(depth, away));
        }

        public static float SlipOf(Mat m) => m == Mat.Ice ? 0.86f : 0.03f;

        private bool Reach(ref HandState hand, Vector3 target, Vector3 press, out Vector3 end, out Hit hit)
        {
            Vector3 goal = target + press;
            if (!World.SphereCast(hand.Pos, goal, HandRadius, out hit)) { end = target; return false; }
            Vector3 slide = M.OnPlane(goal - hit.Center, hit.Normal) * SlipOf(hit.Mat);
            end = hit.Center;
            if (slide.LengthSquared() > 1e-10f)
                end = World.SphereCast(hit.Center, hit.Center + slide, HandRadius, out Hit h2) ? h2.Center : hit.Center + slide;
            return true;
        }

        private void Settle(ref HandState hand, Vector3 target, bool touched, Hit first, float dt)
        {
            Vector3 from = hand.Pos;
            bool was = hand.Touching;
            Vector3 end = target;
            Hit hit = first;
            if (World.SphereCast(from, target, HandRadius, out Hit h))
            {
                Vector3 slide = M.OnPlane(target - h.Center, h.Normal) * SlipOf(h.Mat);
                end = World.SphereCast(h.Center, h.Center + slide, HandRadius, out Hit h2) ? h2.Center : h.Center + slide;
                hit = h; touched = true;
            }
            World.Resolve(ref end, HandRadius - CollisionWorld.Skin * 2f);

            // A hand left behind a corner lets go once the way back to the body is clear.
            if (touched && (target - end).Length() > UnstickDistance && !World.SphereCast(Head, target, HandRadius, out _))
            {
                end = target; touched = false;
            }
            hand.Landed = touched && !was;
            hand.LandSpeed = hand.Landed ? (target - from).Length() / dt + Math.Abs(Vector3.Dot(Velocity, hit.Normal)) : 0f;
            hand.Touching = touched;
            hand.Age = touched ? hand.Age + dt : 0f;
            hand.Pos = end;
            if (touched) { hand.Mat = hit.Mat; hand.Shape = hit.Shape; } else hand.Shape = -1;
        }

        /// <summary>Sweeps the head and torso, sliding along whatever they meet.</summary>
        private void MoveBody(Vector3 delta, float dt, bool falling)
        {
            Vector3 pos = Head;
            bool ground = false;
            for (int iter = 0; iter < 4 && delta.LengthSquared() > 1e-12f; iter++)
            {
                if (!BodyCast(pos, delta, out Hit hit)) { pos += delta; break; }
                pos += delta * hit.T;
                Vector3 left = delta * (1f - hit.T);
                if (falling && hit.Mat == Mat.Bounce && Vector3.Dot(Velocity, hit.Normal) < -0.5f) { Bounce(hit.Normal); break; }
                if (hit.Normal.Y > 0.6f) { ground = true; _groundShape = hit.Shape; }
                if (falling)
                {
                    Velocity = M.OnPlane(Velocity, hit.Normal);
                    if (hit.Normal.Y > 0.6f)
                    {
                        float drag = hit.Mat == Mat.Ice ? 0.5f : 10f;
                        Velocity *= M.Exp(-drag * dt);
                        left *= hit.Mat == Mat.Ice ? 1f : 0.85f;
                    }
                }
                delta = M.OnPlane(left, hit.Normal);
            }
            World.Resolve(ref pos, HeadRadius);
            Vector3 chest = pos + M.Down * ChestDrop, c0 = chest;
            World.Resolve(ref chest, BodyRadius); pos += chest - c0;
            Vector3 hip = pos + M.Down * HipDrop, h0 = hip;
            World.Resolve(ref hip, BodyRadius); pos += hip - h0;
            // A lift came down on us and there is no room under it: get shoved out from under, sideways.
            if (World.Nearest(pos, HeadRadius, out Hit lid) < HeadRadius * 0.5f && lid.Ok && World.Map.Shapes[lid.Shape].Mover >= 0) pos += M.Norm(M.Flat(pos - lid.Center), M.Forward) * (3f * dt);
            Head = pos;
            if (falling) { OnGround = ground; if (!ground) _groundShape = -1; }
        }

        private bool BodyCast(Vector3 head, Vector3 delta, out Hit best)
        {
            bool any = World.SphereCast(head, head + delta, HeadRadius, out best);
            Vector3 c = head + M.Down * ChestDrop, h = head + M.Down * HipDrop;
            if (World.SphereCast(c, c + delta, BodyRadius, out Hit a) && (!any || a.T < best.T)) { best = a; any = true; }
            if (World.SphereCast(h, h + delta, BodyRadius, out Hit b) && (!any || b.T < best.T)) { best = b; any = true; }
            return any;
        }

        private void Bounce(Vector3 normal)
        {
            Velocity = M.OnPlane(Velocity, normal) + normal * BounceSpeed;
            Left.Touching = Right.Touching = false;
            _moveCount = 0;
            Bounced = true;
            OnGround = false;
        }

        private void Record(Vector3 moved, float dt)
        {
            _move[_moveAt] = moved; _moveDt[_moveAt] = dt;
            _moveAt = (_moveAt + 1) % _move.Length;
            if (_moveCount < _move.Length) _moveCount++;
        }

        /// <summary>Body speed averaged over the last twelfth of a second, whatever the headset refresh rate.</summary>
        private Vector3 Average()
        {
            Vector3 sum = Vector3.Zero; float time = 0;
            for (int i = 1; i <= _moveCount && time < SpeedWindow; i++)
            {
                int k = (_moveAt - i + _move.Length) % _move.Length;
                sum += _move[k]; time += _moveDt[k];
            }
            return time > 0 ? sum / Math.Max(time, SpeedWindow * 0.5f) : Vector3.Zero;
        }
    }
}
