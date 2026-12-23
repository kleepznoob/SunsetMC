using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>Small math helpers. Y is up, Z is forward, left-handed: the same axes Unity uses.</summary>
    public static class M
    {
        public static readonly Vector3 Up = new Vector3(0, 1, 0);
        public static readonly Vector3 Down = new Vector3(0, -1, 0);
        public static readonly Vector3 Forward = new Vector3(0, 0, 1);
        public static readonly Vector3 Right = new Vector3(1, 0, 0);
        public const float Deg = (float)(Math.PI / 180.0);

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
        public static float Exp(float a) => (float)Math.Exp(a);

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static Vector3 Flat(Vector3 v) => new Vector3(v.X, 0, v.Z);
        public static float FlatDist(Vector3 a, Vector3 b) => Flat(a - b).Length();

        public static Vector3 Norm(Vector3 v, Vector3 fallback)
        {
            float l = v.Length();
            return l > 1e-6f ? v / l : fallback;
        }

        public static Vector3 ClampMag(Vector3 v, float max)
        {
            float l = v.Length();
            return l > max ? v * (max / l) : v;
        }

        public static Vector3 OnPlane(Vector3 v, Vector3 n) => v - n * Vector3.Dot(v, n);

        /// <summary>Rotation about the up axis, in degrees. Zero faces +Z, positive turns right.</summary>
        public static Quaternion Yaw(float degrees) => Quaternion.CreateFromAxisAngle(Up, degrees * Deg);

        public static Quaternion Euler(float pitch, float yaw, float roll)
        {
            return Quaternion.CreateFromAxisAngle(Up, yaw * Deg)
                 * Quaternion.CreateFromAxisAngle(Right, pitch * Deg)
                 * Quaternion.CreateFromAxisAngle(Forward, roll * Deg);
        }

        public static float YawOf(Vector3 dir) => (float)Math.Atan2(dir.X, dir.Z) / Deg;
        /// <summary>Brings an angle into -180 to 180.</summary>
        public static float Wrap(float a) { a %= 360f; return a > 180f ? a - 360f : a < -180f ? a + 360f : a; }
        public static Vector3 Rotate(Quaternion q, Vector3 v) => Vector3.Transform(v, q);

        public static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        public static bool Finite(Vector3 v) => Finite(v.X) && Finite(v.Y) && Finite(v.Z);

        /// <summary>
        /// Launch velocity that carries a point from a to b, peaking at least "clearance" above the higher end.
        /// </summary>
        public static Vector3 Ballistic(Vector3 a, Vector3 b, float clearance, float gravity)
        {
            float peak = Math.Max(a.Y, b.Y) + Math.Max(0.02f, clearance);
            float up = Sqrt(2f * gravity * (peak - a.Y));
            float time = up / gravity + Sqrt(2f * (peak - b.Y) / gravity);
            Vector3 flat = Flat(b - a) / Math.Max(0.05f, time);
            return flat + Up * up;
        }
    }

    /// <summary>Repeatable random numbers. The same seed gives the same daily tower on every headset.</summary>
    public sealed class Rng
    {
        private uint _s;
        public Rng(uint seed) { _s = seed == 0 ? 0x9E3779B9u : seed; for (int i = 0; i < 4; i++) Next(); }
        public uint Next()
        {
            _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
            return _s;
        }
        public float Value() => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value();
        public int Int(int maxExclusive) => maxExclusive <= 1 ? 0 : (int)(Next() % (uint)maxExclusive);
        public bool Chance(float p) => Value() < p;

        public static uint Hash(string s)
        {
            uint h = 2166136261u;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619u; }
            return h;
        }
    }
}
