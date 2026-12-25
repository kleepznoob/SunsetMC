using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Keeps an eye on the other players in a room. The referee sees every step of your own ape; of theirs we only get to
    /// see where it is twenty times a second, and some of that gets lost. So this one only calls what no lost message and
    /// no lucky bounce can explain: far too fast for seconds on end, all over the place, or a clock that runs fast.
    /// </summary>
    public sealed class LineJudge
    {
        private const float TooFast = 34f, TooHigh = 27f, Window = 6f;
        public Foul Out { get; private set; }
        /// <summary>How sure it is, from 0 to 1. The tests make sure honest play stays far away from it.</summary>
        public float Heat { get; private set; }
        public float Peak { get; private set; }

        private bool _fresh = true;
        private Vector3 _at;
        private float _clock, _startClock;
        private double _start;
        private int _moved, _jumps, _bad;

        public void Fresh() { _fresh = true; _start = 0; _jumps = 0; }

        private void Suspect(Foul f, float sure) { Heat += sure; Peak = Math.Max(Peak, Heat); if (Heat >= 1 && Out == Foul.None) Out = f; }

        /// <summary>True once they are out.</summary>
        public bool Watch(in Pose p, float clock, double now, Sim s, Ape a)
        {
            float t = clock - _clock; _clock = clock; bool jump = p.Moved != _moved; _moved = p.Moved; Vector3 d = p.Head - _at; _at = p.Head;
            if (_start == 0 || t < 0 || t > 3f) { _start = now; _startClock = clock; _jumps = 0; _fresh = false; return Out != Foul.None; }
            Heat = Math.Max(0, Heat - 0.05f * t); if (jump) _jumps++;
            bool still = _fresh || jump || !p.Alive || p.Finished || p.Under || p.HeldBy != 0 || p.HeldFoe >= 0; _fresh = false;
            // Two messages in one: with none in between, the shortest gap is a step of the game.
            if (!still && t > 0.02f)
            {
                float flat = M.Flat(d).Length() / t, up = d.Y / t; if (flat > TooFast || up > TooHigh) Suspect(Foul.Speed, Math.Min(0.35f, 0.1f * Math.Max(flat / TooFast, up / TooHigh)));
            }
            double wall = now - _start; if (wall < Window) return Out != Foul.None;
            // Messages that got stuck and came in all at once look like a fast clock too, but only once.
            _bad = clock - _startClock > wall * 1.2 + 0.4 ? _bad + 1 : 0; if (_bad >= 3) Suspect(Foul.Clock, 1);
            // Dying, being put back and digging all move you somewhere else, but not several times a second.
            if (_jumps > 14) Suspect(Foul.Blink, Math.Min(1, _jumps / 28f));
            _start = now; _startClock = clock; _jumps = 0; return Out != Foul.None;
        }
    }
}
