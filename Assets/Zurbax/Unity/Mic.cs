using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>
    /// Listens to the player, so the ape's mouth can move along. It keeps one second of sound, over and over, works out
    /// how loud the newest bit is, and that is all: nothing is saved and nothing leaves the headset.
    /// </summary>
    public sealed class Mic
    {
        private const int Rate = 16000, Window = 512;

        public readonly Voice Voice = new Voice();
        /// <summary>Why it hears nothing, for the board. Empty when all is well.</summary>
        public string Note { get; private set; } = "";

        private readonly float[] _new = new float[Window];
        private AudioClip _clip;
        private int _read;
        private float _wait, _quiet;
        private bool _asked;
        private int _fails;

        public void Tick(bool want, float dt)
        {
            if (!want) { if (_clip != null) Stop(); _asked = false; _fails = 0; _wait = 0; Note = ""; Voice.Hush(dt); return; }
            if (_clip == null)
            {
                Voice.Hush(dt); if ((_wait -= dt) > 0) return;
                // Asking the computer for its microphones can hold up the whole picture, so it is asked less and less often.
                _wait = _fails < 1 ? 2f : _fails < 3 ? 15f : 120f;
                if (!Allowed()) return;
                if (Microphone.devices.Length == 0) { _fails++; Note = "NO MIC"; return; }
                _clip = Microphone.Start(null, true, 1, Rate); _read = 0; _quiet = 0; Note = _clip == null ? "MIC IS BUSY" : ""; _fails++; return;
            }
            // Taking the headset off, or another app, can cut it short. Then it simply starts again.
            if (!Microphone.IsRecording(null)) { Stop(); return; }
            int at = Microphone.GetPosition(null), fresh = (at - _read + Rate) % Rate;
            if (fresh < Window / 2) { if ((_quiet += dt) > 0.12f) Voice.Hush(dt); return; }
            _clip.GetData(_new, (at - Window + Rate) % Rate); _read = at; Voice.Hear(_new, Window, Rate, dt + _quiet); _quiet = 0; _fails = 0;
        }

        private void Stop() { Microphone.End(null); if (_clip != null) Object.Destroy(_clip); _clip = null; }

        /// <summary>Asks once. After a no, only switching it off and on again asks again.</summary>
        private bool Allowed()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) return true;
            Note = "MIC NOT ALLOWED"; if (!_asked) { _asked = true; UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone); }
            return false;
#else
            _asked = true; return true;
#endif
        }
    }
}
