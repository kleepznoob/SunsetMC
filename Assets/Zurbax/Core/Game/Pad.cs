using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    public enum PadKind : byte { Button, Poster, Card, Board, Swatch, Gong, Keys }

    /// <summary>
    /// Anything on a wall you can read or touch. The game owns the state; the Unity side only draws it.
    /// Posters are the vote wall: "On" turns the frame white and every entry in Dots is one vote, drawn under
    /// the picture but still inside the frame.
    /// </summary>
    public sealed class Pad
    {
        public string Id = "";
        public PadKind Kind;
        /// <summary>Centre of the front face.</summary>
        public Vector3 Pos;
        /// <summary>Direction the front faces, in degrees.</summary>
        public float Yaw;
        public float W, H;
        public string Title = "", Body = "", Foot = "", Image = "";
        /// <summary>Colour as 0xRRGGBB. What it tints depends on the kind.</summary>
        public int Tint = 0xFFC21A;
        public bool On, Off, Touchable = true;
        /// <summary>Fur colours of everyone who voted for this.</summary>
        public readonly List<int> Dots = new List<int>();
        /// <summary>Counts down after a press, so the view can make it pop.</summary>
        public float Flash;

        internal bool Inside, InsideL, InsideR;

        public Vector3 Normal => M.Rotate(M.Yaw(Yaw), M.Forward);

        // ---------------------------------------------------------------- the keyboard

        /// <summary>What is on the keys, a row at a time. The last row has two wide ones: space and rub out.</summary>
        public const string Keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-!  <<";
        public const int KeyCols = 7, KeyRows = 6;
        /// <summary>Height of the strip on top that shows what you typed.</summary>
        public const float KeyTop = 0.36f;
        public float KeyW => (W - 0.1f) / KeyCols;
        public float KeyH => (H - KeyTop - 0.06f) / KeyRows;
        /// <summary>Middle of a key, from the middle of the pad.</summary>
        public Vector2 KeyAt(int col, int row) => new Vector2((col - (KeyCols - 1) * 0.5f) * KeyW, H * 0.5f - KeyTop - (row + 0.5f) * KeyH);

        /// <summary>The key under a hand, or 0.</summary>
        public char KeyUnder(Vector3 hand)
        {
            Vector3 d = hand - Pos, n = Normal; float x = -Vector3.Dot(d, new Vector3(n.Z, 0, -n.X));
            int col = (int)System.Math.Floor(x / KeyW + KeyCols * 0.5f), row = (int)System.Math.Floor((H * 0.5f - KeyTop - d.Y) / KeyH);
            return col < 0 || row < 0 || col >= KeyCols || row >= KeyRows ? '\0' : Keys[row * KeyCols + col];
        }

        /// <summary>Where a key is in the world.</summary>
        public Vector3 KeySpot(char key)
        {
            int i = Keys.IndexOf(key); Vector2 k = KeyAt(i % KeyCols, i / KeyCols); Vector3 n = Normal;
            return Pos - new Vector3(n.Z, 0, -n.X) * k.X + new Vector3(0, k.Y, 0);
        }

        /// <summary>True when a point is on the pad: over its face and close to it.</summary>
        public bool Hit(Vector3 p)
        {
            Vector3 d = p - Pos, n = Normal, side = new Vector3(n.Z, 0, -n.X);
            float depth = Vector3.Dot(d, n);
            return depth > -0.2f && depth < 0.075f && System.Math.Abs(Vector3.Dot(d, side)) < W * 0.5f && System.Math.Abs(d.Y) < H * 0.5f;
        }
    }
}
