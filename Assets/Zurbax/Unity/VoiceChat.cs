using System;
using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>Listens to the player and packs what is said, and unpacks what others said.</summary>
    public interface ISpeech
    {
        /// <summary>Samples a second in what Unpack gives back.</summary>
        int Rate { get; }
        void Record(bool on);
        /// <summary>What was said since last time, packed small. 0 when nobody said anything.</summary>
        int Listen(byte[] into);
        /// <summary>Two bytes for every sample. Returns how many bytes.</summary>
        int Unpack(byte[] packed, int count, byte[] into);
    }

    /// <summary>
    /// Voice chat. What the player says goes to the others in the same place, and theirs comes out of their mouths: loud
    /// up close, gone on the other side of the map. Nothing is kept.
    /// </summary>
    public sealed class VoiceChat
    {
        private const int MostPacked = 1100;

        private sealed class Speaker { public ulong Who; public AudioSource From; public AudioClip Clip; public VoiceLine Line; public float Silent; }

        private readonly ISpeech _speech;
        private readonly Core.Game _game;
        private readonly Transform _root;
        private readonly List<Speaker> _speakers = new List<Speaker>();
        private readonly byte[] _mine = new byte[8192], _heard;
        private bool _on;

        public VoiceChat(ISpeech speech, Core.Game game)
        {
            _speech = speech; _heard = new byte[speech.Rate * 2]; _game = game; game.OnVoice = Hear;
            var o = new GameObject("Voices"); UnityEngine.Object.DontDestroyOnLoad(o); _root = o.transform;
        }

        private void Hear(ulong who, byte[] packed, int count)
        {
            int n = _speech.Unpack(packed, count, _heard); if (n <= 0) return;
            Speaker s = _speakers.Find(x => x.Who == who); if (s == null) _speakers.Add(s = Start(who));
            s.Silent = 0; s.Line.Add(_heard, n);
        }

        private Speaker Start(ulong who)
        {
            var o = new GameObject("Voice"); o.transform.SetParent(_root, false); int rate = _speech.Rate; var s = new Speaker { Who = who, Line = new VoiceLine(rate), From = o.AddComponent<AudioSource>(), Clip = AudioClip.Create("Voice", rate, 1, rate, false) };
            AudioSource a = s.From; a.playOnAwake = false; a.loop = true; a.clip = s.Clip; a.spatialBlend = 1; a.dopplerLevel = 0; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 2f; a.maxDistance = 34f; a.priority = 10; a.Play();
            return s;
        }

        public void Tick(float dt)
        {
            bool want = _game.Online && _game.Me.Voice && _game.Me.Mic; if (want != _on) { _on = want; _speech.Record(want); }
            // Emptied every frame, so what is said is never old. Too much at once only happens after a long stop.
            if (_on) for (int n, i = 0; i < 4 && (n = _speech.Listen(_mine)) > 0; i++) if (n <= MostPacked) _game.Talk(_mine, n);

            for (int i = _speakers.Count - 1; i >= 0; i--)
            {
                Speaker s = _speakers[i]; Ape a = _game.Online ? _game.Sim.ByNet(s.Who) : null; Peer p = _game.Online ? _game.Of(s.Who) : null; s.Silent += dt;
                if (p == null || s.Silent > 20f) { UnityEngine.Object.Destroy(s.Clip); UnityEngine.Object.Destroy(s.From.gameObject); _speakers.RemoveAt(i); continue; }
                s.From.mute = p.Muted || p.Caught || !_game.Me.Voice; if (a != null) s.From.transform.position = Art.V(a.Head);
                s.Line.Step(s.From.timeSamples); if (s.Line.Fresh) { s.Line.Fresh = false; s.Clip.SetData(s.Line.Ring, 0); }
            }
        }

        public void Free() { if (_on) _speech.Record(false); _on = false; _game.OnVoice = null; }
    }
}
