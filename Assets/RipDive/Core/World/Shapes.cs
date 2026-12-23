using System;
using System.Numerics;

namespace RipDive.Core
{
    /// <summary>What a surface is made of. Drives grip, sound, colour and hazards.</summary>
    public enum Mat : byte
    {
        Ground, Dirt, Rock, Wood, Leaf, Metal, Hazard, Concrete, Tile, Crate,
        Ice, Bounce, Volt, Crumble, Water, Scrap, Beacon, Thorn, Trunk, Accent,
        Glass, Ink, White, Dark, Red, Blue, Yellow, Pipe, Gore, Bone, Sign, Glow,
        Count
    }

    public enum ShapeKind : byte { Box, Sphere, Cylinder }

    [Flags]
    public enum ShapeFlags : byte
    {
        None = 0,
        /// <summary>Drawn but never collided with.</summary>
        Decor = 1,
        /// <summary>Solid but does not block sight, such as leaves and glass.</summary>
        SeeThrough = 2,
        /// <summary>Collided with but never drawn.</summary>
        Hidden = 4,
        /// <summary>Drawn without an ink outline.</summary>
        NoInk = 8
    }

    public struct Shape
    {
        public ShapeKind Kind;
        public Mat Mat;
        public ShapeFlags Flags;
        /// <summary>Index into MapDef.Movers, or -1 for shapes that stay put.</summary>
        public int Mover;
        /// <summary>Shapes in a group vanish together: collapsing track, crumbling tiles, the lobby hatch. Zero never does.</summary>
        public int Group;
        public Vector3 Pos;
        public Quaternion Rot;
        /// <summary>Box: half size. Sphere: X is the radius. Cylinder: X is the radius and Y is half the height.</summary>
        public Vector3 Half;
        public Vector3 Ax, Ay, Az;

        public static Shape Make(ShapeKind kind, Vector3 pos, Quaternion rot, Vector3 half, Mat mat, ShapeFlags flags = ShapeFlags.None)
        {
            return new Shape
            {
                Kind = kind, Pos = pos, Rot = rot, Half = half, Mat = mat, Flags = flags, Mover = -1,
                Ax = M.Rotate(rot, M.Right), Ay = M.Rotate(rot, M.Up), Az = M.Rotate(rot, M.Forward)
            };
        }

        public Vector3 Extent()
        {
            switch (Kind)
            {
                case ShapeKind.Sphere: return new Vector3(Half.X, Half.X, Half.X);
                case ShapeKind.Cylinder:
                {
                    var h = new Vector3(Half.X, Half.Y, Half.X);
                    return AbsMul(h);
                }
                default: return AbsMul(Half);
            }
        }

        private Vector3 AbsMul(Vector3 h)
        {
            return new Vector3(
                Math.Abs(Ax.X) * h.X + Math.Abs(Ay.X) * h.Y + Math.Abs(Az.X) * h.Z,
                Math.Abs(Ax.Y) * h.X + Math.Abs(Ay.Y) * h.Y + Math.Abs(Az.Y) * h.Z,
                Math.Abs(Ax.Z) * h.X + Math.Abs(Ay.Z) * h.Y + Math.Abs(Az.Z) * h.Z);
        }

        /// <summary>Signed distance from p to the surface and the outward direction there.</summary>
        public float Distance(Vector3 p, out Vector3 normal)
        {
            Vector3 d = p - Pos;
            if (Kind == ShapeKind.Sphere)
            {
                float l = d.Length();
                normal = l > 1e-6f ? d / l : M.Up;
                return l - Half.X;
            }

            float x = Vector3.Dot(d, Ax), y = Vector3.Dot(d, Ay), z = Vector3.Dot(d, Az);

            if (Kind == ShapeKind.Cylinder)
            {
                float r = M.Sqrt(x * x + z * z);
                float qr = r - Half.X, qy = Math.Abs(y) - Half.Y;
                Vector3 radial = r > 1e-6f ? (Ax * x + Az * z) / r : Ax;
                Vector3 axial = y >= 0 ? Ay : -Ay;
                if (qr > 0 && qy > 0)
                {
                    float l = M.Sqrt(qr * qr + qy * qy);
                    normal = (radial * qr + axial * qy) / l;
                    return l;
                }
                if (qr > qy) { normal = radial; return qr; }
                normal = axial; return qy;
            }

            float qx = Math.Abs(x) - Half.X, qb = Math.Abs(y) - Half.Y, qz = Math.Abs(z) - Half.Z;
            Vector3 sx = x >= 0 ? Ax : -Ax, sy = y >= 0 ? Ay : -Ay, sz = z >= 0 ? Az : -Az;
            if (qx <= 0 && qb <= 0 && qz <= 0)
            {
                if (qx > qb && qx > qz) { normal = sx; return qx; }
                if (qb > qz) { normal = sy; return qb; }
                normal = sz; return qz;
            }
            float ox = Math.Max(qx, 0), oy = Math.Max(qb, 0), oz = Math.Max(qz, 0);
            float len = M.Sqrt(ox * ox + oy * oy + oz * oz);
            normal = (sx * ox + sy * oy + sz * oz) / len;
            return len;
        }
    }

    /// <summary>A platform that moves on a fixed schedule, so every machine agrees where it is.</summary>
    public struct Mover
    {
        public Vector3 Travel;
        public float Period;
        public float Phase;

        public Vector3 Offset(double time)
        {
            double a = (time / Math.Max(0.1f, Period) + Phase) * Math.PI * 2.0;
            return Travel * (float)(0.5 - 0.5 * Math.Cos(a));
        }
    }
}
