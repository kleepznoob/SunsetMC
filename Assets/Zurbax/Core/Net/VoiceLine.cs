using System;

namespace Zurbax.Core
{
    /// <summary>
    /// One second of sound that is played round and round while somebody talks. What comes in is written a little ahead of
    /// where it is being played, so bits that arrive late still make it, and what was played is wiped, so nothing is ever
    /// heard twice.
    /// </summary>
    public sealed class VoiceLine
    {
        public readonly float[] Ring;
        private readonly int _ahead;
        private long _played, _end;
        private int _head;

        /// <summary>Set when the ring changed since the last time somebody set it back.</summary>
        public bool Fresh;
        public bool Talking => _end > _played;

        public VoiceLine(int rate) { Ring = new float[rate]; _ahead = rate * 12 / 100; }

        /// <summary>Adds sound of two bytes a sample.</summary>
        public void Add(byte[] pcm, int bytes)
        {
            // Started talking, or was gone for a moment: leave some room again. Far too much waiting: skip ahead.
            if (_end <= _played || _end - _played > _ahead * 4) { if (_end > _played) Array.Clear(Ring, 0, Ring.Length); _end = _played + _ahead; }
            int n = Math.Min(bytes / 2, Ring.Length - (int)(_end - _played)); if (n <= 0) return;
            for (int i = 0; i < n; i++) Ring[(int)((_end + i) % Ring.Length)] = (short)(pcm[i * 2] | pcm[i * 2 + 1] << 8) / 32768f;
            _end += n; Fresh = true;
        }

        /// <summary>Call every frame with the sample that is being played now.</summary>
        public void Step(int head)
        {
            int n = (head - _head + Ring.Length) % Ring.Length; _head = head; if (n == 0) return;
            for (int i = 0; i < n; i++) { int at = (int)((_played + i) % Ring.Length); if (Ring[at] != 0) { Ring[at] = 0; Fresh = true; } }
            _played += n;
        }
    }
}
