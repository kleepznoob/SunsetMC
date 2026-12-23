using System;
using System.Numerics;

namespace RipDive.Core
{
    /// <summary>
    /// Plays a stage with nothing but hand pushes, following the route stop by stop. Tests use it to prove that
    /// every stage can be finished; the desktop demo uses it to show the game without a headset.
    /// </summary>
    public sealed class Autopilot
    {
        public readonly ArmDriver Arms = new ArmDriver();
        public int Next = 1;
        /// <summary>Where the last few launches were trying to get to, for finding bad jumps.</summary>
        public int Falls;
        public bool UseSuper = true;
        private int _tries;
        private float _stuck, _airborne;
        private bool _tapped;

        public PlayerInput Step(Sim sim, float dt)
        {
            Ape me = sim.Me; ApeMotor m = me.Motor; Route route = sim.Route;
            for (int i = sim.Events.Count - 1; i >= 0; i--)
                if (sim.Events[i].Kind == EvKind.Respawn && sim.Events[i].Ape == me.Id) { Falls++; Sync(sim); break; }

            Vector3 feet = me.Head + M.Down * ApeMotor.RestHeight;
            int last = route.Stops.Count - 1;
            Next = M.Clamp(Next, 0, last);
            // Count a stop as reached when standing on it, or when through its ring.
            for (int k = Math.Min(last, Next + 2); k >= Next; k--)
            {
                bool ring = route.Stops[k].Ring >= 0;
                Vector3 s = route.At(k, sim.Time);
                bool hit = ring ? (me.Head - s).Length() < 1.5f : M.FlatDist(feet, s) < 0.7f && Math.Abs(feet.Y - s.Y) < 0.6f && (m.OnGround || m.Touching);
                if (!hit) continue;
                Next = Math.Min(last, k + 1); _tries = 0; _stuck = 0;
                break;
            }
            _stuck += dt;
            bool below = Next > 0 && feet.Y < route.At(Next - 1, sim.Time).Y - 1.3f && feet.Y < route.At(Next, sim.Time).Y - 2.2f;
            if (m.Contact > 0.3f && (_stuck > 7.5f || below)) Sync(sim);

            Vector3 goal = Aim(route, Next, sim.Time);
            Vector3 look = M.Norm(M.Flat(goal - me.Head), me.Look);
            Vector3? launch = null; bool super = false;
            bool ready = m.Contact > ApeMotor.CleanPush && M.Flat(m.Velocity).Length() < 1.2f && me.Alive && sim.Countdown <= 0;
            if (ready || Arms.Pushing)
            {
                float g = m.Tuning.Gravity, cap = m.Tuning.MaxPush * 0.97f, big = me.Stamina > Sim.SuperCost && UseSuper ? cap * ApeMotor.SuperMul : cap;
                bool rides = route.Stops[Next].Rides >= 0;
                Vector3 v = Shot(route, Next, me.Head, sim.Time, g, _tries, m.Tuning.PushMul);
                float rise = goal.Y - me.Head.Y;
                if ((rides && rise > 2.4f || Drifting(sim, route, Next - 1)) && _stuck < 7f) launch = null;
                else if (_tries >= 2 && rise > 0.5f && rise < 2.4f && M.FlatDist(goal, me.Head) < 3.2f)
                {
                    // Bumped into the ledge twice: go straight up and pull over the edge instead.
                    launch = M.Up * M.Sqrt(2f * g * (rise + 0.3f)) - look * 0.25f;
                }
                else if (v.Length() <= cap) launch = v;
                else if (v.Length() <= big) { launch = v; super = true; }
                else if (rides && _stuck < 7f) launch = null;
                else
                {
                    // Too far from here: shuffle toward the edge first.
                    Vector3 step = me.Head + M.Norm(M.Flat(goal - me.Head), look) * 0.9f;
                    if (sim.World.SphereCast(step, step + M.Down * 1.2f, 0.1f, out Hit h) && h.Normal.Y > 0.6f) launch = M.Ballistic(me.Head, h.Center + M.Up * (ApeMotor.RestHeight - 0.05f), 0.15f, g);
                    else { launch = M.ClampMag(v, big); super = v.Length() > cap; }
                }
            }
            float ahead = 0.12f;
            if (!m.Touching && !m.OnGround && !Arms.Pushing && route.Stops[Next].Ring < 0 && m.Velocity.Y < 1.2f && M.Flat(m.Velocity).Length() < 1.2f && me.Head.Y > goal.Y - ApeMotor.RestHeight + 0.12f && _airborne > 0.2f && M.FlatDist(me.Head, goal) is > 0.6f and < 2.4f)
            {
                // Short of a ledge: reach over the edge and haul the body up after the hands.
                Vector3 over = me.Head + look * 0.55f;
                if (sim.World.SphereCast(over, over + M.Down * 0.8f, 0.06f, out Hit h) && h.Normal.Y > 0.7f && Math.Abs(h.Center.Y - (goal.Y - ApeMotor.RestHeight)) < 0.4f)
                {
                    launch = look * M.Clamp(M.FlatDist(me.Head, goal) / 0.75f, 0.8f, 2.6f) + M.Up * 3.2f; super = false; ahead = 0.55f;
                }
            }
            _airborne = m.Touching || m.OnGround ? 0 : _airborne + dt;
            bool was = Arms.Pushing;
            ApeInput pose = Arms.Step(m, launch, look, dt, super, m.Touching || m.Velocity.Y < 0.5f && (M.FlatDist(me.Head, goal) < 0.45f || _airborne > 1.3f || m.OnGround), ahead);
            if (!was && Arms.Pushing) { _tries++; _tapped = super; }
            return new PlayerInput { Pose = pose, Aim = look, Super = _tapped && Arms.Pushing };
        }

        public void Sync(Sim sim)
        {
            Next = Math.Min(sim.Route.Stops.Count - 1, sim.Route.Nearest(sim.Me.Head + M.Down * ApeMotor.RestHeight, sim.Time) + 1);
            _tries = 0; _stuck = 0;
        }

        /// <summary>True while the platform underfoot is moving fast enough to spoil a jump.</summary>
        private static bool Drifting(Sim sim, Route route, int i)
        {
            if (i < 0 || route.Stops[i].Rides < 0) return false;
            double t = sim.Time + ArmDriver.Stroke;
            return (route.At(i, t + 0.05) - route.At(i, t - 0.05)).Length() > 0.075f;
        }

        private static Vector3 Aim(Route route, int i, double time)
            => route.At(i, time) + (route.Stops[i].Ring >= 0 ? Vector3.Zero : M.Up * ApeMotor.RestHeight);

        private static Vector3 Shot(Route route, int i, Vector3 head, double time, float g, int tries, float mul)
        {
            Vector3 v = Vector3.Zero;
            float t = 0.5f;
            Vector3 start = head;
            for (int k = 0; k < 5; k++)
            {
                // The push itself carries the body some of the way before the hands let go.
                head = start + v / mul * ArmDriver.Stroke + (k > 0 ? M.Up * 0.04f : Vector3.Zero);
                Vector3 goal = Aim(route, i, time + ArmDriver.Stroke + (route.Stops[i].Rides >= 0 ? t : 0));
                float rise = goal.Y - head.Y, d = M.FlatDist(goal, head);
                float clear = route.Stops[i].Ring >= 0 ? 0.03f : (rise > 0.3f ? 0.4f : 0.16f + 0.05f * d) + 0.12f * Math.Min(4, tries);
                v = M.Ballistic(head, goal, clear, g);
                t = d / Math.Max(0.5f, M.Flat(v).Length());
            }
            return v;
        }
    }
}
