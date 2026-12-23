using System;

// A stand-in for the few Unity types the client uses. Same maths, same names, no pictures: it only has to behave.
namespace UnityEngine
{
    public struct Vector2
    {
        public float magnitude => Mathf.Sqrt(x * x + y * y);
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 one => new Vector2(1, 1); public static Vector2 zero => default;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944e-11f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float s = n.sqrMagnitude; return s < 1e-9f ? v : v - n * (Dot(v, n) / s); }
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public bool Bad => float.IsNaN(x + y + z) || float.IsInfinity(x + y + z);
        public override string ToString() => $"({x:0.###}, {y:0.###}, {z:0.###})";
    }

    public struct Vector4
    { public static Vector4 zero => default; public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0);
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static implicit operator Vector2(Vector4 v) => new Vector2(v.x, v.y);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); return u * (2 * Vector3.Dot(u, v)) + v * (q.w * q.w - Vector3.Dot(u, u)) + Vector3.Cross(u, v) * (2 * q.w); }
        private static Quaternion About(Vector3 n, float deg) { float a = deg * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(a); return new Quaternion(n.x * s, n.y * s, n.z * s, MathF.Cos(a)); }
        public static Quaternion AngleAxis(float a, Vector3 axis) => About(axis.normalized, a);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion Euler(float x, float y, float z) => About(Vector3.up, y) * About(Vector3.right, x) * About(Vector3.forward, z);
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            if (f.sqrMagnitude < 1e-10f) { Debug.LogWarning("Look rotation viewing vector is zero"); return identity; }
            f = f.normalized; Vector3 r = Vector3.Cross(up, f); r = r.sqrMagnitude < 1e-10f ? Vector3.Cross(Mathf.Abs(f.y) > 0.9f ? Vector3.forward : Vector3.up, f).normalized : r.normalized; Vector3 u = Vector3.Cross(f, r);
            float m00 = r.x, m11 = u.y, m22 = f.z, t = m00 + m11 + m22; Quaternion q;
            if (t > 0) { float s = MathF.Sqrt(t + 1) * 2; q = new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4); }
            else if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1 + m00 - m11 - m22) * 2; q = new Quaternion(s / 4, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); }
            else if (m11 > m22) { float s = MathF.Sqrt(1 + m11 - m00 - m22) * 2; q = new Quaternion((u.x + r.y) / s, s / 4, (f.y + u.z) / s, (f.x - r.z) / s); }
            else { float s = MathF.Sqrt(1 + m22 - m00 - m11) * 2; q = new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, s / 4, (r.y - u.x) / s); }
            return q;
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { var q = System.Numerics.Quaternion.Slerp(new System.Numerics.Quaternion(a.x, a.y, a.z, a.w), new System.Numerics.Quaternion(b.x, b.y, b.z, b.w), Mathf.Clamp01(t)); return new Quaternion(q.X, q.Y, q.Z, q.W); }
        public bool Bad => float.IsNaN(x + y + z + w) || Mathf.Abs(x * x + y * y + z * z + w * w - 1) > 0.02f;
        public override string ToString() => $"({x:0.###}, {y:0.###}, {z:0.###}, {w:0.###})";
    }

    /// <summary>Rows and columns as Unity has them: m[row, column], points on the right.</summary>
    public struct Matrix4x4
    {
        public Vector3 X, Y, Z, T;
        public static Matrix4x4 identity => new Matrix4x4 { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward };
        public static Matrix4x4 TRS(Vector3 t, Quaternion q, Vector3 s) => new Matrix4x4 { X = q * Vector3.right * s.x, Y = q * Vector3.up * s.y, Z = q * Vector3.forward * s.z, T = t };
        public Vector3 Point(Vector3 p) => X * p.x + Y * p.y + Z * p.z + T;
        public Vector3 Dir(Vector3 p) => X * p.x + Y * p.y + Z * p.z;
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4 { X = a.Dir(b.X), Y = a.Dir(b.Y), Z = a.Dir(b.Z), T = a.Point(b.T) };
    }

    public struct Bounds
    {
        public Vector3 center, extents;
        public Bounds(Vector3 c, Vector3 size) { center = c; extents = size * 0.5f; }
    }

    public struct Color
    {
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) : this(r, g, b, 1) { }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0);
        private static float Lin(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        private static float Gam(float c) => c <= 0.0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1 / 2.4f) - 0.055f;
        public Color linear => new Color(Lin(r), Lin(g), Lin(b), a); public Color gamma => new Color(Gam(r), Gam(g), Gam(b), a);
        public static Color HSVToRGB(float h, float s, float v) { float K(float n) { float k = (n + h * 6) % 6; return v - v * s * MathF.Max(0, MathF.Min(MathF.Min(k, 4 - k), 1)); } return new Color(K(5), K(3), K(1)); }
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) { byte B(float f) => (byte)MathF.Round(Mathf.Clamp01(f) * 255); return new Color32(B(c.r), B(c.g), B(c.b), B(c.a)); }
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI;
        public static int Abs(int a) => Math.Abs(a); public static float Abs(float a) => MathF.Abs(a); public static int CeilToInt(float f) => (int)MathF.Ceiling(f);
        public static int RoundToInt(float f) => (int)Math.Round(f);
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static int Max(int a, int b) => a > b ? a : b; public static int Min(int a, int b) => a < b ? a : b; public static float Max(float a, float b) => a > b ? a : b; public static float Min(float a, float b) => a < b ? a : b;
        public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Atan2(float y, float x) => MathF.Atan2(y, x); public static float Exp(float a) => MathF.Exp(a); public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Round(float a) => MathF.Round(a); public static float Sign(float a) => a >= 0 ? 1 : -1; public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0, l);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; }
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return a + (b - a) * (t * t * (3 - 2 * t)); }
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0; public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
    }

    public static class Random
    {
        private static System.Random _r = new System.Random(7);
        public static float value => (float)_r.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static Vector3 insideUnitSphere { get { for (; ; ) { var v = new Vector3(Range(-1, 1), Range(-1, 1), Range(-1, 1)); if (v.sqrMagnitude <= 1) return v; } } }
    }
}
