using System;

namespace Zurbax.Core
{
    /// <summary>
    /// Turns the sound of somebody talking into the shape of a mouth: louder is wider, deep and dull is rounder. It only
    /// ever holds these few numbers. The sound itself is looked at once and forgotten.
    /// </summary>
    public sealed class Voice
    {
        /// <summary>0 shut, 1 wide open.</summary>
        public float Open { get; private set; }
        /// <summary>0 "ah", 1 "oo".</summary>
        public float Round { get; private set; }

        // How loud the room is when nobody talks: the quietest moment of the last second or two. Talking has gaps, a fan does not.
        private float _room = 0.01f, _low = 1, _before = 0.01f, _since;

        /// <summary>The newest bit of sound, samples from -1 to 1.</summary>
        public void Hear(float[] sound, int count, int rate, float dt)
        {
            double sum = 0; int cross = 0;
            for (int i = 0; i < count; i++) { sum += sound[i] * sound[i]; if (i > 0 && sound[i] >= 0 != sound[i - 1] >= 0) cross++; }
            float loud = count == 0 ? 0 : (float)Math.Sqrt(sum / count), pitch = count == 0 ? 0 : cross * 0.5f * rate / count;
            if (!M.Finite(loud)) loud = 0;
            _low = Math.Min(_low, loud); _since += dt; if (_since > 1.2f) { _before = _low; _low = loud; _since = 0; }
            // It never counts more than this as the room, so a long scream stays a scream.
            float quiet = M.Clamp(Math.Min(_before, _low), 0.0015f, 0.03f); _room = M.Lerp(_room, quiet, M.Clamp01(dt * (quiet < _room ? 6f : 1.5f)));
            // Twice the room is noise, sixteen times is shouting.
            float want = loud < 0.005f ? 0 : M.Clamp01(((float)Math.Log(loud / _room, 2) - 1f) / 3f);
            Move(want, 1 - M.Clamp01((pitch - 330f) / 420f), dt);
        }

        /// <summary>Nobody is talking.</summary>
        public void Hush(float dt) => Move(0, Round, dt);

        private void Move(float open, float round, float dt)
        {
            Open = M.Lerp(Open, open, M.Clamp01(dt * (open > Open ? 30f : 14f))); if (Open < 0.02f && open <= 0) Open = 0;
            if (open > 0.05f) Round = M.Lerp(Round, round, M.Clamp01(dt * 12f));
        }
    }
}
