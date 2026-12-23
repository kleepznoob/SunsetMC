using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>Hangs the start-up screen in front of the player, wherever they are looking, with nothing but black behind it.</summary>
    public sealed class BootView
    {
        private const float Away = 2f, Scale = 0.0036f, Beat = 1 / 24f;

        private readonly BootScreen _screen;
        private readonly MeshData _data = new MeshData();
        private readonly Mesh _mesh;
        private readonly GameObject _object, _dark;
        private readonly Material _ink, _black;
        private readonly Texture2D _letters;
        private readonly string _version;
        private float _time, _next, _shown, _yaw, _drop = -1;
        private bool _placed;

        public Finding Found;
        /// <summary>How much is loaded, and what is loading now.</summary>
        public float Done;
        public string Doing = "";
        /// <summary>True once the picture has caught up with the loading.</summary>
        public bool Full => _shown >= 1;
        /// <summary>True once everything has fallen off it.</summary>
        public bool Gone => _drop > 1.1f;

        public BootView()
        {
            _screen = new BootScreen();
            byte[] dots = Ascii.Sheet(); var px = new Color32[dots.Length]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, dots[i]);
            _letters = new Texture2D(Ascii.SheetW, Ascii.SheetH, TextureFormat.RGBA32, true) { name = "Boot letters", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            _letters.SetPixels32(px); _letters.Apply(true, true);
            _ink = Art.NewFlat(_letters, Art.Look.Over, false); _ink.SetFloat("_AlphaOnly", 1); _ink.renderQueue = 4901;
            _black = Art.NewFlat(null, Art.Look.Over, false); _black.renderQueue = 4900;
            _mesh = Art.Live("Boot", null, out _object, _ink);
            var d = new MeshData(); d.Quad(d.Vert(new System.Numerics.Vector3(-40, 40, 0), Black), d.Vert(new System.Numerics.Vector3(40, 40, 0), Black), d.Vert(new System.Numerics.Vector3(40, -40, 0), Black), d.Vert(new System.Numerics.Vector3(-40, -40, 0), Black));
            _dark = Art.Object("Boot dark", null, Art.Make(d), _black);
            Object.DontDestroyOnLoad(_object); Object.DontDestroyOnLoad(_dark);
            _version = "V" + Application.version + (Application.buildGUID.Length > 6 ? "  BUILD " + Application.buildGUID.Substring(0, 6) : "  EDITOR");
        }

        private static readonly System.Numerics.Vector3 Black = System.Numerics.Vector3.Zero;

        /// <summary>Loading is over: let it all drop.</summary>
        public void Dive() { if (_drop < 0) _drop = 0; }

        public void Tick(Transform eye, float dt)
        {
            _time += dt; _shown = Mathf.MoveTowards(_shown, Done, dt * 1.5f); if (_drop >= 0) _drop += dt;
            // Stays where it is until you look well away from it, then comes along.
            Vector3 f = eye.forward; float to = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(_yaw, to);
            if (!_placed) { _yaw = to; _placed = true; } else if (Mathf.Abs(off) > 22f && _drop < 0) _yaw += (off - Mathf.Sign(off) * 22f) * Mathf.Clamp01(dt * 6f);
            Quaternion turn = Quaternion.Euler(0, _yaw, 0);
            _object.transform.SetPositionAndRotation(eye.position + turn * Vector3.forward * Away - Vector3.up * 0.04f, turn); _object.transform.localScale = Vector3.one * Scale;
            _dark.transform.SetPositionAndRotation(eye.position + eye.forward * 3f, eye.rotation);
            _black.SetColor("_BaseColor", new Color(1, 1, 1, _drop < 0 ? 1 : Mathf.Clamp01(1.15f - _drop * 1.5f)));
            if (_time < _next) return;
            _next = _time + (_drop < 0 ? Beat : 0);
            _screen.Draw(_data, _time, _shown, Doing, _version, Found, _drop); Art.Fill(_mesh, _data, false, false);
        }

        public void Free() { Object.Destroy(_object); Object.Destroy(_dark); Object.Destroy(_mesh); Object.Destroy(_ink); Object.Destroy(_black); Object.Destroy(_letters); }
    }
}
