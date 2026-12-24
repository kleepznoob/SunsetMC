using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Plays the monster with nothing but two hands and the trigger: pushes off the floor after the nearest ape, grabs it and
    /// pulls it apart. Tests use it to prove a hunt can be won; the desktop demo uses it to show one.
    /// </summary>
    public sealed class Hunter
    {
        public readonly ArmDriver Arms = new ArmDriver();
        /// <summary>Seconds it thinks before it uses its power. Higher plays worse.</summary>
        public float Slow = 0.4f;
        private float _hold, _pause, _stuck, _think; private int _prey; private Vector3 _was;

        public PlayerInput Step(Sim sim, float dt)
        {
            Ape me = sim.Me; ApeMotor m = me.Motor; Route route = sim.Route; Ape prey = Pick(sim, me);
            _pause -= dt; _think -= dt;
            if (prey == null || m.Frozen) return Idle(m, me, dt);
            Vector3 d = prey.Chest - me.Head; float far = d.Length(); Vector3 look = M.Norm(d, me.Look);

            // Close enough: both hands in, hold on, and pull.
            bool holding = sim.Holding(true) == Sim.Hold.Limb || sim.Holding(false) == Sim.Hold.Limb;
            if (far < 1.15f && _pause <= 0 && prey.Parry <= 0 && prey.Safe <= 0 || holding)
            {
                _hold += dt; if (_hold > 1.6f) { _hold = 0; _pause = 0.35f; }
                Vector3 f = M.Norm(M.Flat(look), M.Forward), side = new Vector3(f.Z, 0, -f.X); float open = 0.06f + (holding ? Math.Max(0, _hold - 0.25f) * 1.7f : 0);
                Quaternion back = Quaternion.Conjugate(M.Yaw(m.RigYaw)); Vector3 at = M.ClampMag(prey.Chest + M.Down * 0.08f - me.Head, 0.95f);
                return new PlayerInput { Pose = new ApeInput { Left = M.Rotate(back, at - side * open), Right = M.Rotate(back, at + side * open), Look = look }, Aim = look, GripL = _hold > 0.1f, GripR = _hold > 0.1f };
            }
            _hold = 0;
            _stuck = (me.Head - _was).Length() > 1.2f ? 0 : _stuck + dt; if (_stuck == 0) _was = me.Head;

            // Straight at it when nothing is in the way, else from stop to stop.
            Vector3 feet = me.Head + M.Down * ApeMotor.RestHeight, goal; int here = route.Nearest(feet + M.Up * 0.2f, sim.Time);
            bool clear = Math.Abs(prey.Head.Y - me.Head.Y) < 0.7f && !sim.World.SphereCast(me.Head, prey.Head, 0.25f, out _) && _stuck < 2f;
            if (clear) goal = prey.Head + M.ClampMag(prey.Vel * 0.25f, 1.2f);
            else
            {
                int to = route.Nearest(prey.Head + M.Down * 0.6f, sim.Time), next = here == to ? to : sim.Nav.Toward(here, to); if (next < 0) next = to;
                if (M.FlatDist(feet, route.Stops[here].Pos) > 1.1f && _stuck > 0.8f) next = here;
                goal = route.Stops[next].Pos + M.Up * ApeMotor.RestHeight;
            }
            Vector3? launch = null; Vector3 way = goal - me.Head; float g = m.Tuning.Gravity, cap = m.Tuning.MaxPush * 0.97f; bool super = false;
            if (m.Contact > (clear ? 0.05f : 0.12f) || Arms.Pushing || m.OnGround)
            {
                if (way.Y > 0.5f || way.Y < -0.8f) launch = M.Ballistic(me.Head, goal, 0.4f, g);
                else { float hop = Math.Min(M.Flat(way).Length() + 0.3f, clear ? 4.2f : 3.2f); launch = M.Norm(M.Flat(way), look) * Math.Min(cap * 0.82f, 3f + hop * 1.7f) + M.Up * 1.7f; }
                if (_stuck > 3f) launch = M.Rotate(M.Yaw(sim.Rng.Range(-90, 90)), M.Norm(M.Flat(way), look)) * 3.5f + M.Up * 5f;
                if (launch.Value.Length() > cap) { super = me.Stamina > Sim.SuperCost; launch = M.ClampMag(launch.Value, super ? cap * ApeMotor.SuperMul : cap); }
            }
            ApeInput pose = Arms.Step(m, launch, M.Norm(M.Flat(way), look), dt, super, M.Flat(way).Length() < 0.6f);

            bool fire = false; if (sim.PowerIn > 0) _think = Slow;
            else if (_think <= 0 && (me.Monster == (int)Foe.Shreddy ? far > 6f && far < 20f : clear && far > 1.6f && far < 10f)) { fire = _tap = !_tap; }
            Vector3 lead = prey.Chest + prey.Vel * (far / 18f) - me.HandR;
            return new PlayerInput { Pose = pose, Aim = M.Norm(me.Monster == (int)Foe.Corrupt ? prey.Chest - me.Head : lead, look), Dive = fire, Super = super };
        }

        private bool _tap;

        private Ape Pick(Sim s, Ape me)
        {
            Ape best = null; float least = 1e9f;
            for (int i = 1; i < s.Apes.Count; i++) { Ape a = s.Apes[i]; if (!a.Alive) continue; float d = (a.Head - me.Head).Length() + Math.Abs(a.Head.Y - me.Head.Y) * 2f - (i == _prey ? 3f : 0); if (d < least) { least = d; best = a; } }
            _prey = best?.Id ?? 0; return best;
        }

        private PlayerInput Idle(ApeMotor m, Ape me, float dt) => new PlayerInput { Pose = Arms.Step(m, null, me.Look, dt), Aim = me.Look };
    }
}
