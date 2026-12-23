using System;
using System.Collections.Generic;
using RipDive.Core;
using UnityEngine;

namespace RipDive.View
{
    /// <summary>
    /// Writes text straight into a mesh, both fonts at once, so a whole board of writing is two draws. Every letter
    /// the game uses is put in the font picture at the start; if Unity still rebuilds that picture, everything
    /// listed in All is written again.
    /// </summary>
    public sealed class Letters
    {
        private const int Raster = 72;
        private const string Used = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyz";
        private static readonly List<Letters> All = new List<Letters>();
        private static readonly Font[] Fonts = new Font[2];
        private static readonly Material[] Inks = new Material[4];
        private static readonly TextGenerator Gen = new TextGenerator(256);
        private static readonly List<UIVertex> Out = new List<UIVertex>();
        private static readonly List<Vector3> P = new List<Vector3>();
        private static readonly List<Vector2> U = new List<Vector2>();
        private static readonly List<Color32> C = new List<Color32>();
        private static readonly List<int>[] T = { new List<int>(), new List<int>() };

        public readonly GameObject Object;
        public readonly List<PadText> Lines = new List<PadText>();
        private readonly Mesh _mesh = new Mesh { name = "Letters" };
        private bool _dirty;

        /// <summary>"over" text is drawn on top of everything, for messages in front of the eyes.</summary>
        public Letters(Transform parent, bool over = false)
        {
            Prepare();
            Object = Art.Object("Letters", parent, _mesh, Inks[over ? 2 : 0], Inks[over ? 3 : 1]);
            All.Add(this);
        }

        public void Free() { All.Remove(this); UnityEngine.Object.Destroy(_mesh); if (Object != null) UnityEngine.Object.Destroy(Object); }

        /// <summary>Play mode can start again without a reload, and by then everything made last time is gone.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Fresh() { All.Clear(); Fonts[0] = Fonts[1] = null; Font.textureRebuilt -= Rebuilt; }

        private static void Rebuilt(Font f)
        {
            for (int i = 0; i < 4; i++) if (Fonts[i % 2] == f) Inks[i].mainTexture = f.material.mainTexture;
            foreach (Letters l in All) l._dirty = true;
        }

        private static void Prepare()
        {
            if (Fonts[0] != null) return;
            Fonts[0] = Resources.Load<Font>("Fonts/PatrickHandSC"); Fonts[1] = Resources.Load<Font>("Fonts/PermanentMarker");
            for (int i = 0; i < 2; i++)
            {
                if (Fonts[i] == null) Fonts[i] = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Fonts[i].RequestCharactersInTexture(Used, Raster);
                for (int k = 0; k < 2; k++)
                {
                    Material m = Inks[i + k * 2] = Art.NewFlat(null, k == 0 ? Art.Look.Clear : Art.Look.Over, k == 0);
                    m.SetFloat("_AlphaOnly", 1); m.renderQueue = k == 0 ? 3010 : 4010;
                    // Letters are written facing back along Z, like everything on a board.
                    m.mainTexture = Fonts[i].material.mainTexture;
                }
            }
            Font.textureRebuilt += Rebuilt;
        }

        /// <summary>Call once a frame: writes again whatever a font rebuild made wrong.</summary>
        public static void Tidy()
        {
            for (int i = 0; i < All.Count; i++) if (All[i]._dirty) All[i].Write();
        }

        public void Set(string text, float size, int color, bool fat = true, bool outline = true, float width = 4f, int align = 0, float height = 1f)
        {
            if (Lines.Count == 1 && Lines[0].Text == text && Lines[0].Color == color) return;
            Lines.Clear();
            Lines.Add(new PadText { Text = text ?? "", Size = size, Color = color, Fat = fat, Outline = outline, Align = align, Box = new System.Numerics.Vector2(width, height) });
            Write();
        }

        public void Write()
        {
            _dirty = false; P.Clear(); U.Clear(); C.Clear(); T[0].Clear(); T[1].Clear();
            foreach (PadText l in Lines)
            {
                if (string.IsNullOrEmpty(l.Text)) continue;
                int f = l.Fat ? 1 : 0; Font font = Fonts[f]; float k = l.Size / Raster;
                var s = new TextGenerationSettings
                {
                    font = font, fontSize = Raster, color = Color.white, lineSpacing = 1.12f * font.fontSize / Mathf.Max(1, font.lineHeight), scaleFactor = 1,
                    textAnchor = l.Align < 0 ? TextAnchor.MiddleLeft : l.Align > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter,
                    horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow, generateOutOfBounds = true,
                    generationExtents = new Vector2(l.Box.X / k, l.Box.Y / k), pivot = new Vector2(0.5f, 0.5f), updateBounds = false
                };
                Gen.Invalidate();
                if (!Gen.Populate(l.Text.TrimEnd('\n'), s)) continue;
                Out.Clear(); Gen.GetVertices(Out);
                var at = new Vector3(l.At.X, l.At.Y, 0); Color32 ink = Art.Rgb(l.Color);
                if (l.Outline)
                {
                    float w = l.Size * 0.055f;
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Stamp(at + new Vector3(Mathf.Cos(a) * w, Mathf.Sin(a) * w, 0.002f), k, new Color32(16, 13, 18, 255), T[f]); }
                }
                Stamp(at, k, ink, T[f]);
            }
            _mesh.Clear(); _mesh.SetVertices(P); _mesh.SetUVs(0, U); _mesh.SetColors(C);
            _mesh.subMeshCount = 2; _mesh.SetTriangles(T[0], 0, false); _mesh.SetTriangles(T[1], 1, false); _mesh.RecalculateBounds();
        }

        private static void Stamp(Vector3 at, float k, Color32 ink, List<int> tris)
        {
            for (int i = 0; i + 3 < Out.Count; i += 4)
            {
                if ((Out[i].position - Out[i + 2].position).sqrMagnitude < 1e-4f) continue;
                int o = P.Count;
                for (int j = 0; j < 4; j++) { UIVertex v = Out[i + j]; P.Add(at + new Vector3(v.position.x * k, v.position.y * k, 0)); U.Add(new Vector2(v.uv0.x, v.uv0.y)); C.Add(ink); }
                tris.Add(o); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o + 2); tris.Add(o + 3); tris.Add(o);
            }
        }
    }
}
