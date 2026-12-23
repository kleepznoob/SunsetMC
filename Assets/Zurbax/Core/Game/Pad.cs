using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    public enum PadKind : byte { Button, Poster, Card, Board, Swatch, Gong, Keys, Screen, Row }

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
        /// <summary>How far it leans back, in degrees. Only the keyboard does.</summary>
        public float Tilt;
        public float W, H;
        public string Title = "", Body = "", Foot = "", Image = "";
        /// <summary>Colour as 0xRRGGBB. What it tints depends on the kind.</summary>
        public int Tint = 0xFFC21A;
        public bool On, Off, Touchable = true;
        /// <summary>Not there right now: not drawn and not touched. The computer shows one page at a time.</summary>
        public bool Hidden;
        /// <summary>Fur colours of everyone who voted for this.</summary>
        public readonly List<int> Dots = new List<int>();
        /// <summary>Biggest dot a pixel letter on it may be made of, so buttons in a row match.</summary>
        public float Letter = 0.0098f;
        /// <summary>Counts down after a press, so the view can make it pop.</summary>
        public float Flash;

        internal bool Inside, InsideL, InsideR;

        private Vector3 Flat => M.Rotate(M.Yaw(Yaw), M.Forward);
        public Vector3 Normal => Flat * M.Cos(Tilt * M.Deg) + M.Up * M.Sin(Tilt * M.Deg);
        /// <summary>Up along the face.</summary>
        public Vector3 Up => M.Up * M.Cos(Tilt * M.Deg) - Flat * M.Sin(Tilt * M.Deg);
        /// <summary>To the right as you read it.</summary>
        public Vector3 Right { get { Vector3 n = Flat; return new Vector3(-n.Z, 0, n.X); } }

        // ---------------------------------------------------------------- the keyboard

        /// <summary>What is on the keys, a row at a time. The wide ones are rub out, space and enter.</summary>
        public const string Keys = "1234567890-QWERTYUIOP!ASDFGHJKL<<ZXCVBNM  >>";
        public const int KeyCols = 11, KeyRows = 4;
        private const float KeyTop = 0.05f;
        public float KeyW => (W - 0.1f) / KeyCols;
        public float KeyH => (H - KeyTop * 2) / KeyRows;
        /// <summary>Middle of a key, from the middle of the pad.</summary>
        public Vector2 KeyAt(int col, int row) => new Vector2((col - (KeyCols - 1) * 0.5f) * KeyW, H * 0.5f - KeyTop - (row + 0.5f) * KeyH);

        /// <summary>The key under a hand, or 0.</summary>
        public char KeyUnder(Vector3 hand)
        {
            Vector3 d = hand - Pos; float x = Vector3.Dot(d, Right), y = Vector3.Dot(d, Up);
            int col = (int)System.Math.Floor(x / KeyW + KeyCols * 0.5f), row = (int)System.Math.Floor((H * 0.5f - KeyTop - y) / KeyH);
            return col < 0 || row < 0 || col >= KeyCols || row >= KeyRows ? '\0' : Keys[row * KeyCols + col];
        }

        /// <summary>Where a key is in the world.</summary>
        public Vector3 KeySpot(char key)
        {
            int i = Keys.IndexOf(key); Vector2 k = KeyAt(i % KeyCols, i / KeyCols);
            return Pos + Right * k.X + Up * k.Y;
        }

        /// <summary>True when a point is on the pad: over its face and close to it.</summary>
        public bool Hit(Vector3 p)
        {
            Vector3 d = p - Pos;
            float depth = Vector3.Dot(d, Normal);
            return depth > -0.2f && depth < 0.075f && System.Math.Abs(Vector3.Dot(d, Right)) < W * 0.5f && System.Math.Abs(Vector3.Dot(d, Up)) < H * 0.5f;
        }
    }
}
