using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Gives a body to somebody who has none. The computer only knows where the head of a bot goes. From that this works
    /// out what the arms do on the way: one hand leads, lands and stays where it landed while the body swings over it,
    /// and then comes round for the next slap. It is only for looking at. Nothing in here can touch or grab anything.
    /// </summary>
    public sealed class ApeMoves
    {
        private struct Arm { public Vector3 Rel, Vel, From, Plant, Off; public Quaternion Rot; public float Since, Real; public bool Down, Tried; }

        /// <summary>Where to draw the hands and the head.</summary>
        public Vector3 HandL, HandR, Head;
        public Quaternion RotL, RotR, Look;

        /// <summary>Seen through its own eyes: the arms reach further to the front, or you would never see them.</summary>
        public bool Eyes;

        public const float Reach = 0.98f;
        private const float Side = 0.27f;
        private Arm _l, _r;
        private Vector3 _head, _vel, _f = M.Forward;
        private float _fall = 14, _yaw, _turn, _pitch, _roll, _dip, _dipVel, _time, _still;
        private bool _set, _leadLeft, _rising;

        /// <summary>Is this the plain gallop of a bot, or is it doing something with its hands on purpose?</summary>
        public static bool Plain(Vector3 head, Vector3 look, Vector3 handL, Vector3 handR)
        {
            Vector3 l = handL - head, r = handR - head, f = M.Norm(M.Flat(look), M.Forward), side = new Vector3(f.Z, 0, -f.X);
            return l.Y < -0.12f && Math.Abs(l.Y - r.Y) < 0.05f && Math.Abs(Vector3.Dot(l + r, side)) < 0.08f && Math.Abs(Vector3.Dot(l - r, f)) < 0.08f;
        }

        /// <summary>
        /// "rest" is how high the head is above the floor between two jumps, "gap" how high it is now. A real hand is one that
        /// is busy: it is drawn exactly where it is.
        /// </summary>
        public void Tick(CollisionWorld world, Vector3 head, Vector3 look, Vector3 handL, Vector3 handR, bool realL, bool realR, float gap, float rest, float seed, float dt)
        {
            dt = M.Clamp(dt, 0.001f, 0.05f);
            if (!_set || (head - _head).Length() > 1f + 25f * dt)
            {
                _set = true; _head = head; _vel = Vector3.Zero; _f = M.Norm(M.Flat(look), M.Forward); _yaw = M.YawOf(_f); _turn = _pitch = _roll = _dip = _dipVel = 0; _time = seed * 3.7f; _still = 1; _leadLeft = ((int)seed & 1) == 0;
                _l = new Arm { Rel = M.ClampMag(handL - head, Reach), Rot = Quaternion.Identity, Real = 1 }; _r = new Arm { Rel = M.ClampMag(handR - head, Reach), Rot = Quaternion.Identity, Real = 1 };
            }
            _time += dt;
            Vector3 v = (head - _head) / dt; float was = _vel.Y; _vel = Vector3.Lerp(_vel, v, 1 - (float)Math.Exp(-dt * 45)); _head = head;
            // A bot falls as fast as its jump is short, so how fast has to be measured.
            float fall = (was - _vel.Y) / dt; if (fall > 4 && fall < 45 && gap > rest + 0.05f) _fall = M.Lerp(_fall, fall, 0.12f);
            Vector3 flat = M.Flat(_vel); float speed = flat.Length();
            _f = M.Norm(Vector3.Lerp(_f, speed > 1 ? flat / speed : M.Norm(M.Flat(look), M.Forward), 1 - (float)Math.Exp(-dt * 12)), M.Forward); _f = M.Norm(M.Flat(_f), M.Forward);
            bool calm = speed < 0.7f && gap < rest + 0.2f; _still = M.Clamp01(_still + (calm ? dt * 2.5f : -dt * 8));

            // How long until the floor is back.
            float drop = Math.Max(0, gap - rest), land = drop < 0.02f && _vel.Y <= 0.2f ? 0 : (_vel.Y + (float)Math.Sqrt(Math.Max(0, _vel.Y * _vel.Y + 2 * _fall * drop))) / _fall;
            bool up = _vel.Y > 0.1f;
            if (up && !_rising) { _leadLeft = !_leadLeft; _dipVel -= Math.Min(1.1f, speed * 0.16f); _l.Tried = _r.Tried = false; }
            _rising = up;

            HandL = One(ref _l, true, world, handL, realL, gap, land, speed, calm, dt); HandR = One(ref _r, false, world, handR, realR, gap, land, speed, calm, dt);
            RotL = _l.Rot; RotR = _r.Rot;

            // The head turns first, leans into the turn and looks where it is going to land. Standing still it looks around.
            float want = M.Wrap(M.YawOf(M.Norm(M.Flat(look), M.Forward)) + _still * 16 * M.Sin(_time * 0.63f) * M.Sin(_time * 0.29f + 1)), off = M.Wrap(want - _yaw);
            _turn = M.Lerp(_turn, M.Clamp(off * 9, -420, 420), 1 - (float)Math.Exp(-dt * 16)); _yaw = M.Wrap(_yaw + _turn * dt);
            float near = 1 - (float)Math.Exp(-dt * 9), down = -(float)Math.Asin(M.Clamp(M.Norm(look, M.Forward).Y, -1, 1)) / M.Deg;
            _pitch = M.Lerp(_pitch, down + M.Clamp(-_vel.Y * 2.6f, -13, 20) + _still * 5 * M.Sin(_time * 0.9f), near); _roll = M.Lerp(_roll, M.Clamp(-_turn * 0.07f, -16, 16) + _still * 4 * M.Sin(_time * 0.51f), near);
            Look = M.Yaw(_yaw) * M.Euler(_pitch, 0, _roll);
            _dipVel += (-_dip * 260 - _dipVel * 17) * dt; _dip += _dipVel * dt;
            Head = head + M.Up * (M.Clamp(_dip, -0.07f, 0.04f) + _still * 0.013f * M.Sin(_time * 2.1f));
        }

        private Vector3 One(ref Arm a, bool left, CollisionWorld world, Vector3 real, bool busy, float gap, float land, float speed, bool calm, float dt)
        {
            float s = left ? -1 : 1; Vector3 side = new Vector3(_f.Z, 0, -_f.X); bool lead = left == _leadLeft; a.Since += dt;
            Vector3 Local(float f, float x, float y) => _f * f + side * (x * s) + M.Up * y;
            // The hand in front lands a moment before the other one, which lands beside the body.
            float ahead = calm ? (lead ? 0.2f : 0.12f) : lead ? Math.Min(0.46f, 0.16f + speed * 0.045f) : Math.Min(0.16f, speed * 0.02f), floor = -Math.Min(gap, 0.86f) + ApeMotor.HandRadius;
            if (Eyes) ahead += 0.24f;
            Vector3 spot = Local(ahead, calm ? 0.31f : Side, floor);

            if (a.Down)
            {
                Vector3 d = a.Plant - _head; float along = Vector3.Dot(d, _f);
                if (d.Length() > Reach + 0.03f || !calm && along < (lead ? -0.3f : -0.42f) || calm && M.Flat(d - spot).Length() > 0.3f) { a.Down = false; a.From = a.Rel; a.Since = 0; a.Vel -= _vel * 0.6f; }
                else { a.Off *= (float)Math.Exp(-dt * 50); a.Rel = d + a.Off; a.Vel = -_vel; }
            }
            if (!a.Down)
            {
                float left0 = calm ? Math.Max(0, (lead ? 0.2f : 0.3f) - a.Since) : Math.Max(0, land - (lead ? 0.085f : 0.03f)), p = a.Since / Math.Max(0.05f, a.Since + left0), all = a.Since + left0;
                Vector3 to;
                if (!calm && (land > 1.1f || gap > 6 && _vel.Y < -5))
                {
                    // A long way down: both arms go round.
                    float w = _time * 11 + (left ? 0 : 2.6f); to = Local(0.3f * M.Sin(w), 0.55f, 0.22f + 0.3f * (float)Math.Cos(w)); a.From = a.Rel; a.Since = 0;
                }
                else
                {
                    // Off the floor behind you, out and up past the shoulder, and down in front.
                    float high = M.Clamp01((all - 0.25f) * 2.2f), fast = M.Clamp01(speed / 6); p = M.Clamp01(p); p = p * p * (3 - 2 * p) * 0.5f + p * 0.5f;
                    Vector3 b = calm ? Vector3.Lerp(a.From, spot, 0.4f) + M.Up * 0.1f : Local(-0.12f - 0.3f * fast, 0.36f + 0.06f * high, -0.46f + 0.16f * high), c = calm ? Vector3.Lerp(a.From, spot, 0.8f) + M.Up * 0.1f : Local(0.12f + 0.12f * fast, 0.42f + 0.12f * high, -0.3f + 0.32f * high + (lead ? 0.08f : 0));
                    if (Eyes && !calm) c += _f * 0.34f + M.Up * 0.12f - side * (s * 0.16f);
                    float t = p * 3; to = t < 1 ? Spline(a.From, a.From, b, c, t) : t < 2 ? Spline(a.From, b, c, spot, t - 1) : Spline(b, c, spot, spot, t - 2);
                }
                const float stiff = 27, soft = 0.8f; a.Vel += ((to - a.Rel) * stiff * stiff - a.Vel * (2 * stiff * soft)) * dt; a.Rel = M.ClampMag(a.Rel + a.Vel * dt, Reach);
                // It stays exactly where it slaps the floor. Too far away still? Then a moment later.
                Vector3 under = new Vector3(a.Rel.X, ApeMotor.HandRadius - gap, a.Rel.Z);
                if (left0 <= 0 && under.Length() < Reach && (!a.Tried || calm))
                {
                    a.Tried = true; Vector3 over = _head + M.Flat(a.Rel); bool ok = world == null; Vector3 at = _head + under;
                    if (!ok && world.SphereCast(over, over + M.Down * 1.35f, ApeMotor.HandRadius, out Hit h) && h.Normal.Y > 0.5f && (h.Center - _head).Length() < Reach + 0.02f) { ok = true; at = h.Center; }
                    if (ok) { a.Down = true; a.Plant = at; a.Off = _head + a.Rel - at; }
                }
            }

            a.Real = M.Clamp01(a.Real + (busy ? dt : -dt) * 9); Vector3 hand = _head + a.Rel; float k = a.Real * a.Real * (3 - 2 * a.Real); hand = Vector3.Lerp(hand, real, k);
            if (a.Real >= 1) { a.Rel = M.ClampMag(real - _head, Reach); a.Vel = Vector3.Zero; a.From = a.Rel; a.Since = 0; a.Down = false; }

            // Flat on the floor with the fingers forward, and up on the fingertips when the body has passed. In the air the wrist hangs loose.
            Vector3 shoulder = _head + side * (0.165f * s) + M.Down * 0.22f, arm = M.Norm(hand - shoulder, _f), fingers, back;
            if (a.Down) { float heel = M.Clamp01(-Vector3.Dot(a.Rel, _f) * 2.4f); fingers = M.Norm(_f * (1 - 0.65f * heel) + side * (0.22f * s) + M.Down * (0.1f + 0.9f * heel), _f); back = M.Norm(M.Up * (1 - 0.5f * heel) + _f * heel, M.Up); }
            else { fingers = M.Norm(arm + _f * (0.9f - 0.6f * M.Clamp01(-Vector3.Dot(a.Rel, _f) * 2)) + M.Down * 0.3f - a.Vel * 0.07f * (1 - k), _f); back = M.Norm(M.Up + side * (0.35f * s), M.Up); }
            a.Rot = Quaternion.Slerp(a.Rot, ApePose.Look(fingers, back), 1 - (float)Math.Exp(-dt * 20));
            return hand;
        }

        private static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    }
}
