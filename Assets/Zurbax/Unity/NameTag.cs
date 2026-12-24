using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>Who somebody is, over their head, in the same pixel letters as the start-up screen. Under it: their stars, their rank and their level.</summary>
    public sealed class NameTag
    {
        private const float Dot = 0.0125f;
        private static Material _ink;

        private readonly GameObject _object;
        private readonly Mesh _mesh;
        private readonly MeshData _data = new MeshData();
        private string _name;
        private int _level = -1, _rank, _stars;
        private bool _beast;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() => _ink = null;

        public NameTag()
        {
            if (_ink == null)
            {
                byte[] dots = Ascii.EdgeSheet(); var px = new Color32[dots.Length]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, dots[i]);
                var t = new Texture2D(Ascii.EdgeSheetW, Ascii.EdgeSheetH, TextureFormat.RGBA32, true) { name = "Name letters", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                t.SetPixels32(px); t.Apply(true, true);
                _ink = Art.NewFlat(t, Art.Look.Clear, false); _ink.SetFloat("_AlphaOnly", 1); _ink.renderQueue = 3020;
            }
            _mesh = Art.Live("Name", null, out _object, _ink);
        }

        public void Show(bool on) { if (_object.activeSelf != on) _object.SetActive(on); }
        public void Free() { Object.Destroy(_mesh); Object.Destroy(_object); }

        /// <param name="head">Middle of the head.</param>
        /// <param name="top">How high the hat reaches above that.</param>
        public void Tick(Ape a, Vector3 head, float top, Vector3 eye, bool close)
        {
            // Not in your face, and not from the other end of the map.
            Vector3 to = head - eye; float away = to.magnitude; bool on = away < 16f && (close || away > 1.3f); Show(on); if (!on) return;
            if (_name != a.Name || _level != a.Level || _beast != a.IsBeast || _stars != a.Stars || _rank != Ladder.TierOf(a.Rank))
            {
                _name = a.Name; _level = a.Level; _beast = a.IsBeast; _stars = a.Stars; _rank = Ladder.TierOf(a.Rank); _data.Clear();
                Ascii.Tag(_data, _name, 0, Dot * 16.5f, Dot, MeshData.Rgb(_beast ? 0xFF4A3A : 0xFFFFFF)); Ascii.Tag(_data, Ladder.Tiers[_rank] + "  LV " + _level, 0, Dot * 7f, Dot * 0.6f, MeshData.Rgb(Ladder.TierColor[_rank]));
                if (_stars > 0) Ascii.Tag(_data, new string('*', _stars), 0, Dot * 25f, Dot * 0.9f, MeshData.Rgb(0xFFC21A));
                Art.Fill(_mesh, _data);
            }
            // Grows a little with distance, so it can still be read across the lobby.
            float size = 1 + Mathf.Clamp01((away - 3f) / 11f) * 1.1f;
            _object.transform.SetPositionAndRotation(head + Vector3.up * (top + 0.07f), Quaternion.LookRotation(new Vector3(to.x, to.y * 0.5f, to.z))); _object.transform.localScale = Vector3.one * size;
        }
    }
}
