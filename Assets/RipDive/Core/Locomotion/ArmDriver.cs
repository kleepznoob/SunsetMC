using System;
using System.Numerics;

namespace RipDive.Core
{
    /// <summary>
    /// Moves a pair of arms the way a player would, using nothing but hand positions. It lets you play with a
    /// keyboard, and lets the tests run whole stages through the real movement code.
    /// </summary>
    public sealed class ArmDriver
    {
        public const float Stroke = 0.13f;
        private const float Reach = 1.02f;

        public Vector3 Left = new Vector3(-0.28f, -0.28f, 0.2f), Right = new Vector3(0.28f, -0.28f, 0.2f);
        private Vector3 _plantL, _plantR, _push, _press;
        private float _time = -1f, _rest;

        public bool Pushing => _time >= 0;

        /// <summary>
        /// Advances the arms. When a surface is close enough and a launch is wanted, both hands plant and shove
        /// so the body leaves with roughly that velocity. "brake" puts the fists down to stop a slide.
        /// </summary>
        public ApeInput Step(ApeMotor motor, Vector3? launch, Vector3 look, float dt, bool super = false, bool brake = false, float ahead = 0.12f)
        {
            Vector3 head = motor.Head;
            Quaternion back = Quaternion.Conjugate(M.Yaw(motor.RigYaw));
            _rest -= dt;

            if (_time < 0 && launch.HasValue && _rest <= 0 && launch.Value.LengthSquared() > 0.04f)
            {
                if (Plant(motor, launch.Value, ahead, out _plantL, out _plantR, out Vector3 n))
                {
                    float mul = motor.Tuning.PushMul * (super ? ApeMotor.SuperMul : 1f);
                    _push = launch.Value / mul;
                    _press = -n * 0.05f;
                    _time = 0;
                }
            }

            Vector3 l, r;
            if (_time >= 0)
            {
                _time += dt;
                Vector3 slide = -_push * _time;
                l = _plantL + slide + _press; r = _plantR + slide + _press;
                if (_time >= Stroke) { _time = -1f; _rest = 0.06f; }
            }
            else
            {
                Vector3 f = M.Norm(M.Flat(look), M.Forward), side = new Vector3(f.Z, 0, -f.X);
                l = f * 0.22f - side * 0.28f + M.Down * 0.26f;
                r = f * 0.22f + side * 0.28f + M.Down * 0.26f;
            }
            if (_time < 0 && brake)
            {
                // Catch yourself on your fists, the way everybody lands in these games.
                Vector3 f = M.Norm(M.Flat(launch ?? look), M.Forward), side = new Vector3(f.Z, 0, -f.X);
                l = f * 0.12f - side * 0.24f + M.Down * 0.68f; r = f * 0.12f + side * 0.24f + M.Down * 0.68f;
            }
            Left = l; Right = r;
            return new ApeInput
            {
                Head = Vector3.Zero, Left = M.Rotate(back, l), Right = M.Rotate(back, r), Look = look, Super = super
            };
        }

        private static bool Plant(ApeMotor motor, Vector3 launch, float ahead, out Vector3 l, out Vector3 r, out Vector3 normal)
        {
            Vector3 head = motor.Head;
            l = r = Vector3.Zero; normal = M.Up;
            Vector3 f = M.Norm(M.Flat(launch), M.Forward), side = new Vector3(f.Z, 0, -f.X);
            // Prefer the floor. Failing that, use whatever wall is within arm's reach.
            if (Down(motor, head - side * 0.24f + f * ahead, out l, out Vector3 nl) & Down(motor, head + side * 0.24f + f * ahead, out r, out Vector3 nr))
            {
                normal = nl; l -= head; r -= head; return true;
            }
            if (nl.Y > 0.5f || nr.Y > 0.5f)
            {
                if (nl.Y > 0.5f) r = l; else l = r;
                l -= head; r -= head; normal = nl.Y > 0.5f ? nl : nr; return true;
            }
            float d = motor.World.Nearest(head + M.Down * 0.2f, 0.85f, out Hit h);
            if (!h.Ok || d > 0.85f || Vector3.Dot(launch, h.Normal) < -3f) return false;
            Vector3 p = h.Center + h.Normal * ApeMotor.HandRadius;
            Vector3 along = M.Norm(Vector3.Cross(h.Normal, M.Up), side);
            l = p - along * 0.1f - head; r = p + along * 0.1f - head; normal = h.Normal;
            return true;
        }

        private static bool Down(ApeMotor motor, Vector3 from, out Vector3 at, out Vector3 n)
        {
            at = from; n = Vector3.Zero;
            if (!motor.World.SphereCast(from, from + M.Down * (Reach - 0.05f), ApeMotor.HandRadius, out Hit h) || h.Normal.Y < 0.5f) return false;
            at = h.Center; n = h.Normal;
            return true;
        }
    }
}
