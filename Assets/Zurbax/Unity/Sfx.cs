using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>Plays sounds where they happen, and one looping song per place.</summary>
    public sealed class Sfx
    {
        private readonly AudioSource[] _mouths = new AudioSource[24];
        private readonly AudioSource _music, _wind;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _last = new Dictionary<string, float>();
        private int _next;
        private float _heart, _fade = 1;
        private string _song = "", _wanted = "";

        public Sfx()
        {
            var root = new GameObject("Sound"); Object.DontDestroyOnLoad(root);
            for (int i = 0; i < _mouths.Length; i++)
            {
                var o = new GameObject("Voice " + i); o.transform.SetParent(root.transform, false); AudioSource a = _mouths[i] = o.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 1.2f; a.maxDistance = 38f; a.dopplerLevel = 0;
            }
            _music = root.AddComponent<AudioSource>(); _wind = root.AddComponent<AudioSource>();
            foreach (AudioSource a in new[] { _music, _wind }) { a.loop = true; a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; a.priority = 0; }
        }

        /// <summary>Every sound there is. All of them are loaded before the game starts, so none of them makes it stop later.</summary>
        public static readonly string[] Names =
        {
            "ability", "aim", "alarm", "bag", "beacon", "boom", "bounce", "buy", "clap", "collapse", "corrupt", "count", "crumble", "death", "deny", "dig",
            "dive", "dunk", "eat", "fade_in", "finish", "fire", "flash", "foe_join", "foe_rip", "fuse", "go", "gong", "goo", "goo_hit", "grab", "heart", "hurt",
            "land_hard", "land_metal", "land_soft", "land_wood", "launch", "level_up", "lose", "magnet", "miss", "music_base", "music_burn", "music_monster", "music_rust", "music_skies", "parry", "pop", "power_down", "power_up",
            "press", "quest", "recycle", "regrow", "rewind", "ring", "rip", "rip_big", "roll", "scrap", "scrape", "shove", "splash", "splat", "squish", "steal", "stretch", "stun",
            "super", "tear", "throw", "torch", "toss", "volt", "vote", "whistle", "wind", "worm"
        };

        public void Hush() { _music.Stop(); _wind.Stop(); }

        public AudioClip Clip(string n)
        {
            if (!_clips.TryGetValue(n, out AudioClip c)) _clips[n] = c = Resources.Load<AudioClip>("Audio/" + n);
            return c;
        }

        public void Play(string name, Vector3 at, float volume = 1, float pitch = 1, bool flat = false)
        {
            AudioClip c = Clip(name); if (c == null || volume <= 0.01f) return;
            // Ten of the same at once is just noise.
            if (_last.TryGetValue(name, out float t) && Time.unscaledTime - t < 0.035f) return;
            _last[name] = Time.unscaledTime;
            AudioSource a = _mouths[_next]; _next = (_next + 1) % _mouths.Length;
            a.Stop(); a.transform.position = at; a.clip = c; a.volume = Mathf.Clamp01(volume); a.pitch = pitch * Random.Range(0.95f, 1.06f); a.spatialBlend = flat ? 0 : 1; a.Play();
        }

        public void Tick(Core.Game g, float dt)
        {
            Sim s = g.Sim; AudioListener.volume = g.Me.Volume;
            _wanted = "music_" + (g.Phase != Phase.Stage ? "base" : g.Mode == Mode.Monster ? "monster" : s.Map.Theme.Id);
            _fade = Mathf.MoveTowards(_fade, _song == _wanted ? 1 : 0, dt * 1.6f);
            if (_song != _wanted && _fade <= 0) { _song = _wanted; _music.clip = Clip(_song); if (_music.clip != null) _music.Play(); }
            _music.volume = g.Me.Music * _fade * 0.55f * (1 - 0.6f * Mathf.Clamp01(g.Fade)) * (1 - 0.94f * s.Dark);
            _music.pitch = s.LastApe ? 1.16f : g.Phase == Phase.Stage && s.Timer < 0 ? 1.14f : s.Timer < 15 ? 1.06f : 1;

            if (_wind.clip == null) { _wind.clip = Clip("wind"); if (_wind.clip != null) _wind.Play(); }
            float speed = s.Me.Alive ? s.Me.Vel.Length() : 0; _wind.volume = Mathf.Lerp(_wind.volume, Mathf.InverseLerp(4f, 17f, speed) * 0.7f, dt * 8); _wind.pitch = 0.8f + speed * 0.03f;

            if (s.Me.Alive && s.Me.Hp < 35 && !s.Safe) { _heart -= dt; if (_heart <= 0) { _heart = Mathf.Lerp(0.55f, 1f, s.Me.Hp / 35f); Play("heart", Vector3.zero, 0.8f, 1, true); } }
        }
    }
}
