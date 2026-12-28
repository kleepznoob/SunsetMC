using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>
    /// Listens to the player, so the ape's mouth can move along. It keeps one second of sound, over and over, and works out
    /// how loud the newest bit is. With voice chat on, in a room on our own server, what is said also goes to the others
    /// there. Nothing is ever saved.
    /// </summary>
    public sealed class Mic : ISpeech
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

        // ---------------------------------------------------------------- for voice chat

        private const float Tail = 0.45f;
        private readonly float[] _raw = new float[Packet];
        private readonly short[] _said = new short[Packet];
        /// <summary>A sixteenth of a second. Smaller ones would fill the line with beginnings.</summary>
        private const int Packet = 1000;
        private bool _send;
        private int _from, _loud;
        private float _last;

        int ISpeech.Rate => Rate;
        public void Record(bool on) { _send = on; _from = -1; }

        /// <summary>One packet of what the player said, if there is one. The quiet in between is not worth sending.</summary>
        public int Listen(byte[] into)
        {
            if (!_send || _clip == null || !Microphone.IsRecording(null)) { _from = -1; return 0; }
            int at = Microphone.GetPosition(null); if (_from < 0) _from = at;
            if ((at - _from + Rate) % Rate < Packet) return 0;
            _clip.GetData(_raw, _from); _from = (_from + Packet) % Rate;
            if (Voice.Open > 0.05f) _last = Time.unscaledTime; if (Time.unscaledTime - _last > Tail) { _loud = 0; return 0; }
            for (int i = 0; i < Packet; i++) _said[i] = (short)(Mathf.Clamp(_raw[i], -1f, 1f) * 32767f);
            return Squeeze.Pack(_said, Packet, into, ref _loud);
        }

        public int Unpack(byte[] packed, int count, byte[] into) => Squeeze.Unpack(packed, count, into);

        // ---------------------------------------------------------------- the mouth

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
