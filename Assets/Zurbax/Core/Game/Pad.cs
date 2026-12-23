using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    public enum PadKind : byte { Button, Poster, Card, Board, Swatch, Gong }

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

        internal bool Inside;

        public Vector3 Normal => M.Rotate(M.Yaw(Yaw), M.Forward);

        /// <summary>True when a point is on the pad: over its face and close to it.</summary>
        public bool Hit(Vector3 p)
        {
            Vector3 d = p - Pos, n = Normal, side = new Vector3(n.Z, 0, -n.X);
            float depth = Vector3.Dot(d, n);
            return depth > -0.2f && depth < 0.075f && System.Math.Abs(Vector3.Dot(d, side)) < W * 0.5f && System.Math.Abs(d.Y) < H * 0.5f;
        }
    }
}
