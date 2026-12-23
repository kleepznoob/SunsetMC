using System;

namespace Zurbax.Core
{
    /// <summary>
    /// A number that cheat tools cannot find by searching memory for what is on screen, because it is never stored
    /// plainly. It is kept twice in two disguises plus a check. Change one of them and the real value comes back;
    /// change more and it reads as zero. Either way Ok turns false.
    /// </summary>
    public struct Guarded
    {
        private int _a, _b, _key, _check;
        private static int _next = Environment.TickCount * 397 ^ 0x2F6B1D35;

        public Guarded(int value) : this() { Value = value; }

        public int Value
        {
            get
            {
                int a = _a ^ _key, b = _b ^ Turn(_key, 11);
                if (a == b) return _check == Mix(a, _key) ? a : 0;
                return _check == Mix(a, _key) ? a : _check == Mix(b, _key) ? b : 0;
            }
            set
            {
                // A new disguise on every write, so watching for "what changed" finds everything and nothing.
                _next = unchecked(_next * 1664525 + 1013904223);
                _key = _next; _a = value ^ _key; _b = value ^ Turn(_key, 11); _check = Mix(value, _key);
            }
        }

        public bool Ok { get { int a = _a ^ _key; return a == (_b ^ Turn(_key, 11)) && _check == Mix(a, _key); } }

        private static int Turn(int v, int n) => (v << n) | (int)((uint)v >> (32 - n));
        private static int Mix(int v, int k) => unchecked(Turn(v * 0x5BD1E995, 13) ^ (Turn(k, 7) * 0x1B873593));
    }
}
