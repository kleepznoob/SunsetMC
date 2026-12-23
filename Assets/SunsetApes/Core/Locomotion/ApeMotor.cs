using System;
using System.Numerics;

namespace SunsetApes.Core
{
    /// <summary>How strong an ape is. The server works this out from role and mode, so clients cannot raise it.</summary>
    public struct MoveTuning
    {
        /// <summary>Fastest speed a push can leave you with, in metres per second.</summary>
        public float MaxJump;
        /// <summary>How much of your hand speed turns into launch speed.</summary>
        public float JumpMul;
        public float ArmLength;
        public float Gravity;

        public static readonly MoveTuning Ape = new MoveTuning { MaxJump = 6.5f, JumpMul = 1.12f, ArmLength = 1.3f, Gravity = 9.81f };
        /// <summary>Taggers are a little faster so a chase always closes.</summary>
        public static readonly MoveTuning Ember = new MoveTuning { MaxJump = 7.4f, JumpMul = 1.2f, ArmLength = 1.3f, Gravity = 9.81f };
        public static readonly MoveTuning Beast = new MoveTuning { MaxJump = 7.9f, JumpMul = 1.25f, ArmLength = 1.7f, Gravity = 9.81f };

        public MoveTuning Slowed(float amount)
        {
            MoveTuning t = this;
            t.MaxJump *= M.Clamp(1f - amount, 0.4f, 1f);
            return t;
        }
    }

    /// <summary>Where the headset and controllers are, relative to the play space.</summary>
    public struct ApeInput
    {
        public Vector3 Head, Left, Right;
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
    }

    /// <summary>
    /// Two-handed ape movement. There are no legs and no thumbstick walking. A hand that touches something
    /// sticks to it, so moving that hand moves the body the other way. Let go mid-push and you keep the speed.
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
        public const float MaxHandDrive = 11f;
        public const float MaxFall = 32f;
        public const float BounceSpeed = 10f;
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
        public bool Touching => Left.Touching || Right.Touching;

        private readonly Vector3[] _move = new Vector3[24];
        private readonly float[] _moveDt = new float[24];
        private int _moveAt, _moveCount;
        private ApeInput _last;
        private bool _placed;

        public ApeMotor(CollisionWorld world) { World = world; }

        /// <summary>Puts the ape's head at a point and clears all momentum.</summary>
        public void Teleport(Vector3 head, float yaw, ApeInput input)
        {
            RigYaw = yaw;
            Rig = head - M.Rotate(M.Yaw(yaw), input.Head);
            Head = head;
            Velocity = Vector3.Zero;
            _moveCount = 0;
            Quaternion q = M.Yaw(yaw);
            Left = new HandState { Pos = Clamp(Rig + M.Rotate(q, input.Left)), Shape = -1 };
            Right = new HandState { Pos = Clamp(Rig + M.Rotate(q, input.Right)), Shape = -1 };
            _last = input;
            _placed = true;
            OnGround = false;
        }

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
            // Long frames are split so fast hands cannot skip through thin surfaces.
            int parts = Math.Max(1, (int)Math.Ceiling(dt / 0.0171f));
            Bounced = false;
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
                    Right = Vector3.Lerp(start.Right, input.Right, f)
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
                Velocity.Y -= Tuning.Gravity * dt;
                if (Velocity.Y < -MaxFall) Velocity.Y = -MaxFall;
                Vector3 at = Head;
                MoveBody(Velocity * dt, dt, true);
                Rig += Head - at;
            }

            // Hands try to reach the controllers. Whatever is in the way pushes the body instead.
            Vector3 press = M.Down * (2f * Tuning.Gravity * dt * dt);
            Vector3 lTarget = Clamp(Rig + M.Rotate(q, input.Left));
            Vector3 rTarget = Clamp(Rig + M.Rotate(q, input.Right));
            bool lHit = Reach(ref Left, lTarget, press, out Vector3 lEnd, out Hit lh);
            bool rHit = Reach(ref Right, rTarget, press, out Vector3 rEnd, out Hit rh);

            Vector3 push = Vector3.Zero;
            if (lHit && rHit) push = ((lEnd - lTarget) + (rEnd - rTarget)) * 0.5f;
            else if (lHit) push = lEnd - lTarget;
            else if (rHit) push = rEnd - rTarget;

            if ((lHit || rHit) && !Frozen)
            {
                push = M.ClampMag(push, MaxHandDrive * dt);
                Vector3 at = Head;
                MoveBody(push, dt, false);
                Rig += Head - at;
            }

            Settle(ref Left, Clamp(Rig + M.Rotate(q, input.Left)), lHit, lh, dt);
            Settle(ref Right, Clamp(Rig + M.Rotate(q, input.Right)), rHit, rh, dt);

            Record(Rig - rigStart, dt);

            if (!Frozen && Touching)
            {
                Vector3 avg = Average();
                Velocity = avg.Length() > LaunchThreshold ? M.ClampMag(avg * Tuning.JumpMul, Tuning.MaxJump) : Vector3.Zero;
                if ((Left.Touching && Left.Mat == Mat.Bounce) || (Right.Touching && Right.Mat == Mat.Bounce))
                    Bounce(Left.Touching && Left.Mat == Mat.Bounce ? lh.Normal : rh.Normal);
            }
            _last = input;
        }

        private int _groundShape = -1;

        private Vector3 Clamp(Vector3 hand) => Head + M.ClampMag(hand - Head, Tuning.ArmLength);

        public static float SlipOf(Mat m) => m == Mat.Ice ? 0.93f : 0.03f;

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
