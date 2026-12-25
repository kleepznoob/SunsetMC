using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    public enum Foul : byte { None, Speed, Blink, Fly, Walls, Stamina, Unhurt, Clock, Edited, Early, Count }

    /// <summary>
    /// Watches how an ape really moves and works out whether an ape could have done that. It only looks at where the
    /// head and hands are, at the blocks around them and at what the game says happened (a dive, a ring, a bomb).
    /// It never asks the player's own movement code whether everything is fine, because that is what a cheat changes.
    /// One odd moment is forgiven. It has to add up before anybody is out, so lag and tracking glitches do not count.
    /// Plain C# with nothing from Unity: a server can run the same file on what players send it.
    /// </summary>
    public sealed class Referee
    {
        public static readonly string[] Names = { "", "SPEED HACK", "TELEPORT HACK", "FLY HACK", "WALKING THROUGH WALLS", "ENDLESS STAMINA", "CANNOT BE HURT", "CHANGED THE CLOCK", "EDITED THE NUMBERS", "IMPOSSIBLE TIME" };

        /// <summary>Nothing gets through a stage faster than this, in metres per second, start to finish.</summary>
        public const float TopPace = 16f;
        public static float Fastest(MapDef map) => map.Length / TopPace;

        private const float Look = 0.028f, Fade = 0.1f, MaxBoost = 25f, Beacon = 32f;

        /// <summary>How sure the referee is of each foul, from 0 to 1. At 1 you are out.</summary>
        public readonly float[] Heat = new float[(int)Foul.Count];
        /// <summary>The highest each ever got. The tests keep an eye on this for honest play.</summary>
        public readonly float[] Peak = new float[(int)Foul.Count];
        /// <summary>The first foul that added up, or None.</summary>
        public Foul Out { get; private set; }

        private bool _fresh = true, _boost, _touched, _slick;
        private int _air;
        private float _nod, _nodV;
        private int _moved = -1, _hops, _calm;
        private float _t, _was, _light, _lightBy = 1, _boostEnds, _had, _ran, _lift, _pace, _stamina = -1, _hp;
        private Vector3 _at, _v;

        public void Clear() { Array.Clear(Heat, 0, Heat.Length); Out = Foul.None; _fresh = true; _lift = _pace = _had = 0; }

        public void Suspect(Foul f, float sure)
        {
            int i = (int)f; Heat[i] += sure; if (Heat[i] > Peak[i]) Peak[i] = Heat[i];
            if (Heat[i] >= 1 && Out == Foul.None) Out = f;
        }

        /// <summary>Call once for every step of the game, before its events are thrown away.</summary>
        public void Watch(Sim s, Ape a, float dt)
        {
            for (int i = 0; i < Heat.Length; i++) if (Heat[i] > 0) Heat[i] = Math.Max(0, Heat[i] - Fade * dt);
            _t += dt; if (_light > 0) _light -= dt; if (_boostEnds > 0 && (_boostEnds -= dt) <= 0) { _boost = false; _had = _ran + 0.5f; }
            if (a.IsBot) { if (s.Safe) Moves(s, a); return; }

            Mods m = s.Mods;
            if (_stamina < 0) _stamina = m.Stamina;
            _stamina = Math.Min(m.Stamina, _stamina + m.StaminaRegen * (a.Volt > 0 ? 3f : 1f) * dt);
            Heard(s, a);
            // Health only comes back slowly, or all at once when you come back from the dead.
            if (_hp > 0 && a.Alive && a.Hp > _hp + (m.Regen * 2 + Beacon) * dt + 0.5f) Suspect(Foul.Unhurt, 0.4f);
            Moves(s, a);
            _hp = a.Hp;
        }

        // ---------------------------------------------------------------- what the game says happened

        private void Heard(Sim s, Ape a)
        {
            List<Ev> events = s.Events;
            for (int i = 0; i < events.Count; i++)
            {
                Ev e = events[i];
                if (e.Kind == EvKind.Boom && (e.Pos - a.Head).Length() < 4.5f) { Boosted(); continue; }
                if (e.Ape != a.Id) continue;
                switch (e.Kind)
                {
                    case EvKind.Dive:
                        if (e.Arg != 0) break;
                        Pay(Sim.DiveCost); Boosted();
                        if (a.Class == ApeClass.Floater) { _light = 1.9f; _lightBy = 0.3f; } else if (a.Class == ApeClass.Diver) { _light = 0.66f; _lightBy = 0.25f; }
                        break;
                    case EvKind.Ring: Boosted(); _light = 0.66f; _lightBy = 0.25f; break;
                    case EvKind.Super: Pay(Sim.SuperCost); break;
                    case EvKind.Launch:
                        if (e.Arg != 1) break;
                        if (++_hops > s.Mods.AirHops) Suspect(Foul.Fly, 0.5f);
                        _calm = 2; _lift = 0;
                        break;
                    case EvKind.Parry: _stamina = Math.Min(s.Mods.Stamina, _stamina + 35f); Boosted(); break;
                    case EvKind.Eat: _hp = Math.Min(s.Mods.Hp, _hp + Sim.ToastHeals); break;
                    case EvKind.Volt: _stamina = s.Mods.Stamina; break;
                    case EvKind.Hurt: if (a.Alive && a.Hp >= _hp - 0.25f && _hp > 0) Suspect(Foul.Unhurt, 0.4f); Boosted(); break;
                    case EvKind.Respawn: case EvKind.Go: _hp = s.Mods.Hp; _stamina = s.Mods.Stamina; _calm = 2; break;
                    case EvKind.Bounce: case EvKind.Shove: case EvKind.Grabbed: case EvKind.Freed: case EvKind.RipArm: case EvKind.FoeRip: case EvKind.Pull: case EvKind.Power: Boosted(); break;
                }
            }
        }

        private void Boosted() { _boost = true; _boostEnds = 0; _calm = 2; _lift = 0; }

        private void Pay(float cost)
        {
            _stamina -= cost;
            if (_stamina > -4f) return;
            // Spent more than anybody could have had.
            Suspect(Foul.Stamina, 0.45f); _stamina = 0;
        }

        // ---------------------------------------------------------------- how it moved

        private void Moves(Sim s, Ape a)
        {
            // When it is over everybody stops where they are, in the air too. That is not flying.
            bool held = s.Over || !a.Alive || a.Out || a.Finished || a.HeldBy != -1 || a.Grasp >= 0 || a.LateStart > 0 || s.Countdown > 0 || a.Falling || s.Digging > 0;
            if (held || a.Moved != _moved) { _moved = a.Moved; _fresh = true; }
            if (_fresh) { _fresh = held; _at = a.Head; _v = Vector3.Zero; _t = 0; _calm = 2; _lift = 0; _pace = 0; _had = 0; _air = 0; _touched = _slick = false; _nod = s.RealPose.Head.Y; _nodV = 0; if (!held) _hops = 0; return; }
            // A hand can hit and leave between two looks, so this is asked every frame.
            if (Near(s.World, a, out bool slick)) { _touched = true; _slick |= slick; }
            if (_t < Look) return;
            float nod = (s.RealPose.Head.Y - _nod) / _t, nodded = _nodV; _nod = s.RealPose.Head.Y; _nodV = nod;

            float t = _t, before = _was; _t = 0; _was = t;
            Vector3 d = a.Head - _at, from = _at, v = d / t; _at = a.Head;
            float far = d.Length(), flat = M.Flat(v).Length();

            bool touch = _touched, ice = _slick; _touched = _slick = false;
            if (touch) { _hops = 0; _lift = 0; if (_boost && _boostEnds <= 0 && !ice && _calm <= 0) _boostEnds = 0.9f; }

            // Somewhere else entirely, with nothing that could have put you there.
            float room = MaxBoost * t + Math.Max(0, -v.Y) * t * 0.5f + 1.4f;
            if (far > room) { Suspect(Foul.Blink, M.Clamp(far / 9f, 0.4f, 1.1f)); _calm = 2; _v = Vector3.Zero; _air = 0; return; }

            // Too fast right now, or too fast for too long.
            float mods = (a.IsBeast ? 1.18f : 1f) * (a.Class == ApeClass.Rusher ? 1.35f : 1f), usual = Math.Max(MoveTuning.Ape.MaxFlow * s.Mods.Flow, MoveTuning.Ape.MaxPush * s.Mods.Push * ApeMotor.SuperMul) * mods;
            // What is left of a boost is yours for as long as it only gets less. Brushing past a ledge does not stop you.
            _had = Math.Min(_had - (touch ? 4f * t : 0), flat + 0.5f); _ran = flat; bool carried = !_boost && flat <= _had;
            float cap = _boost || carried ? MaxBoost : Math.Max(ApeMotor.MaxHandDrive, usual) + 2f;
            if (flat > cap || v.Y > cap + 1f) Suspect(Foul.Speed, 0.12f + 0.5f * (Math.Max(flat, v.Y) / cap - 1));
            _pace += ((_boost || carried ? Math.Min(flat, usual) : flat) - _pace) * (1 - M.Exp(-t / 1.5f));
            if (_pace > usual * 1.12f) Suspect(Foul.Speed, 0.9f * t);

            // In the air with nothing to push on, all you can do is fall. Anything else is lift.
            if (touch || _air < 2 || _calm > 0) { if (_calm > 0) _calm--; }
            else if (v.Y > -ApeMotor.MaxFall * 0.75f)
            {
                float g = MoveTuning.Ape.Gravity * s.Mods.Gravity * (_light > 0 ? _lightBy : 1f);
                _lift = Math.Max(0, _lift + v.Y - nod - _v.Y + nodded + g * (t + before) * 0.5f);
                // Your real head moving up and down inside the headset is taken off first: it can only ever go so far.
                if (_lift > 5f) Suspect(Foul.Fly, 3f * t);
            }
            _air = touch ? 0 : _air + 1; _v = v;

            // Straight through something solid.
            if (far > 0.05f && s.World.SphereCast(from, a.Head, 0.04f, out Hit h1) && s.World.SphereCast(a.Head, from, 0.04f, out Hit h2) && far * (1 - h1.T - h2.T) > 0.3f) Suspect(Foul.Walls, 0.45f);
            // Being sat on by a lift is not walking through walls.
            else if (s.World.Nearest(a.Head, 0.02f, out Hit inside) < -0.12f && s.Map.Shapes[inside.Shape].Mover < 0) Suspect(Foul.Walls, 1.6f * t);
        }

        /// <summary>True when a hand or the body is close enough to something to push off it.</summary>
        private static bool Near(CollisionWorld w, Ape a, out bool ice)
        {
            ice = false;
            if (a.LeftArm && w.Nearest(a.HandL, 0.2f, out Hit h) < 0.2f || a.RightArm && w.Nearest(a.HandR, 0.2f, out h) < 0.2f || w.Nearest(a.Head + M.Down * ApeMotor.HipDrop, 0.36f, out h) < 0.36f
                || w.Nearest(a.Head + M.Down * ApeMotor.ChestDrop, 0.32f, out h) < 0.32f || w.Nearest(a.Head, 0.32f, out h) < 0.32f) { ice = h.Mat == Mat.Ice; return true; }
            return false;
        }
    }

    /// <summary>
    /// Compares the game's clock with the one on the wall. Speed tools run the whole game faster, or slower to make it
    /// easy; then the two drift apart and keep drifting. A slow frame or the clock being set does not look like that.
    /// </summary>
    public sealed class ClockWatch
    {
        private const float Window = 4f;
        private float _game;
        private double _start = double.NaN, _last;
        private int _bad;

        public void Forgive() => _bad = 0;

        /// <summary>True once the clocks have disagreed for a good while.</summary>
        public bool Tick(float game, double real)
        {
            if (double.IsNaN(_start) || Math.Abs(real - _last - game) > 0.5 || game > 0.099f) { _start = _last = real; _game = 0; return _bad >= 3; }
            _last = real; _game += game;
            double wall = real - _start;
            if (_game < Window && wall < Window) return _bad >= 3;
            _bad = _game > wall * 1.15 || _game < wall * 0.8 ? _bad + 1 : 0;
            _start = real; _game = 0;
            return _bad >= 3;
        }
    }
}
