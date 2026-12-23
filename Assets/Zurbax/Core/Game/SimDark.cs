using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// The secret: soon after Corrupt shows itself the lights go out, once a stage, and all you have is a torch. They come
    /// back after a while, or as soon as you put Corrupt down. No board or tip ever says so.
    /// </summary>
    public sealed partial class Sim
    {
        public const float DarkTime = 22f;
        private const float Flicker = 0.9f, TorchAt = 1.7f, Back = 0.7f;
        private float _dark = -1, _ends, _wait = -1;
        private bool _darkDone, _torch;

        /// <summary>How dark it is, from 0 to 1.</summary>
        public float Dark { get; private set; }
        /// <summary>The torch in your hand is on.</summary>
        public bool Torch => _torch;
        public bool Blackout => _dark >= 0;

        /// <summary>Lights out, now.</summary>
        public void LightsOut() { if (_dark >= 0) return; _dark = 0; _ends = -1; _darkDone = true; Say(EvKind.LightsOut, Me.Head); }

        private void StepDark(float dt, bool live)
        {
            if (_dark < 0)
            {
                if (_darkDone || Safe || !live) return;
                if (_wait < 0) { if (Seen(out _)) _wait = 2.5f; return; }
                _wait -= dt; if (_wait <= 0 && Seen(out _)) LightsOut();
                return;
            }
            _dark += dt;
            if (_ends < 0)
            {
                Dark = _dark > Flicker ? 1 : Blink(_dark);
                if (!_torch && _dark > TorchAt) { _torch = true; Say(EvKind.TorchOn, Me.Head); }
                bool there = false, down = false; foreach (Enemy e in Enemies) if (e.Kind == Foe.Corrupt) { there |= !e.Gone; down |= e.Stun > 0 || e.Gone; }
                if (_dark > DarkTime || Over || _dark > TorchAt + 1 && down || !there && _dark > DarkTime * 0.5f) { _ends = _dark; Say(EvKind.LightsOn, Me.Head); }
                return;
            }
            float k = _dark - _ends; Dark = k > Back ? 0 : Blink(Back - k);
            if (k > Back) { _dark = -1; _torch = false; }
        }

        /// <summary>A bulb on its way out: off and on, more and more off.</summary>
        private static float Blink(float t) { float k = t / Flicker; return (t * 17 % 1 + t * 5.3f % 1) * 0.5f < 0.25f + k * 0.6f ? 0.96f : 0.15f; }

        private bool Seen(out Enemy who)
        {
            foreach (Enemy e in Enemies) if (e.Kind == Foe.Corrupt && e.Here && (e.Pos - Me.Head).Length() < 14f) { who = e; return true; }
            who = null; return false;
        }
    }
}
