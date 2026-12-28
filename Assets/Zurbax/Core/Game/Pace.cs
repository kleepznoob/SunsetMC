using System;

namespace Zurbax.Core
{
    /// <summary>
    /// Watches how long frames take. When they are late it asks for less to be drawn, a step at a time, and takes the step
    /// back if it did not help, because then something else is slow and a blurry picture would be for nothing.
    /// </summary>
    public sealed class Pace
    {
        public const int Steps = 4;
        private const int Look = 45;
        private const float Late = 1.15f, Helped = 0.94f, Settle = 0.8f, Longest = 480f;

        /// <summary>0 draws everything. The last one draws the least.</summary>
        public int Step { get; private set; }
        /// <summary>Seconds a frame took on average lately. 0 until there is something to say.</summary>
        public float Frame { get; private set; }

        private readonly float[] _times = new float[Look];
        private int _n, _late;
        private float _wait = 2f, _before, _calm, _patience = 40f, _rest, _sulk = 60f;
        private bool _down, _up;

        /// <summary>One frame took dt and should take want. True when Step has changed.</summary>
        public bool Tick(float dt, float want)
        {
            // Half a second is a door opening or the headset being put down, not a slow picture.
            if (dt > 0.5f) { _n = 0; _late = 0; _wait = Settle; return false; }
            if (_rest > 0) _rest -= dt; _calm += dt;
            if (_wait > 0) { _wait -= dt; return false; }
            _times[_n++] = dt; if (_n < Look) return false;
            // The worst few are hiccups. Drawing less would not have helped them.
            Array.Sort(_times); float sum = 0; const int keep = Look - 5; for (int i = 0; i < keep; i++) sum += _times[i];
            Frame = sum / keep; _n = 0; bool late = Frame > want * Late; _late = late ? _late + 1 : 0;

            if (_down)
            {
                _down = false;
                if (Frame > _before * Helped) { _rest = _sulk; _sulk = Math.Min(Longest, _sulk * 2); return Go(-1); }
            }
            if (_up) { _up = false; if (late) { _patience = Math.Min(Longest, _patience * 2); return Go(1); } }
            if (_late >= 2 && Step < Steps - 1 && _rest <= 0) { _down = true; _before = Frame; return Go(1); }
            if (late) _calm = 0; else if (Step > 0 && _calm > _patience) { _up = true; return Go(-1); }
            return false;
        }

        private bool Go(int by) { Step += by; _wait = Settle; _calm = 0; _late = 0; return true; }
    }
}
