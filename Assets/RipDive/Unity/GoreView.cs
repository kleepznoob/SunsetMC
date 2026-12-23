using RipDive.Core;
using UnityEngine;

namespace RipDive.View
{
    /// <summary>Blood in the air, on the walls and on the floor, and guts. The core works out where all of it is.</summary>
    public sealed class GoreView
    {
        private readonly MeshData _d = new MeshData();
        private readonly Mesh _drops, _mist, _stains, _ropes;
        private readonly MeshRenderer _dropsR, _stainsR;
        private int _version = -1, _style = -1, _wait;
        private bool _hadDrops, _hadMist, _hadRopes;

        public GoreView()
        {
            var root = new GameObject("Gore").transform; Object.DontDestroyOnLoad(root.gameObject);
            _drops = Art.Live("Drops", root, out GameObject a, Art.Wet("blood", 0.95f)); _dropsR = a.GetComponent<MeshRenderer>();
            _mist = Art.Live("Mist", root, out _, Art.Flat("Art/blood", Art.Look.Clear, true, true));
            _stains = Art.Live("Stains", root, out GameObject s, Art.Wet("blood", 0.95f, 0, true)); _stainsR = s.GetComponent<MeshRenderer>();
            _ropes = Art.Live("Guts", root, out _, Art.Wet("flesh", 0.85f, 0, false, true));
        }

        private void Fill(Mesh m, bool lit) { Bounds b = m.bounds; Art.Fill(m, _d, lit, false); m.bounds = b; }

        public void Tick(Gore g, Vector3 eye)
        {
            if (g.Style != _style)
            {
                _style = g.Style; bool party = _style == 1; Material paper = Art.Flat(null, Art.Look.Solid, true, true);
                _dropsR.sharedMaterial = party ? paper : Art.Wet("blood", 0.95f); _stainsR.sharedMaterial = party ? paper : Art.Wet("blood", 0.95f, 0, true); _version = -1;
            }
            if (g.Drops.Count > 0 || _hadDrops) { GoreMesher.Drops(g, _d); Fill(_drops, _style == 0); _hadDrops = g.Drops.Count > 0; }
            if (g.Mist.Count > 0 || _hadMist) { GoreMesher.Mist(g, _d, Art.N(eye)); Fill(_mist, false); _hadMist = g.Mist.Count > 0; }
            bool ropes = g.Ropes.Count + g.Strands.Count > 0;
            if (ropes || _hadRopes) { GoreMesher.Ropes(g, _d); Fill(_ropes, true); _hadRopes = ropes; }
            // Blood on the floor creeps slowly, so every third frame is plenty.
            if (g.StainVersion == _version || --_wait > 0) return;
            _version = g.StainVersion; _wait = 3; GoreMesher.Stains(g, _d); Fill(_stains, _style == 0);
        }
    }
}
