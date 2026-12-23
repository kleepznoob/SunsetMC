using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// What you see while the game loads: an ape head drawn out of letters, that fills up from the chin as things are
    /// loaded and mutters what it is loading. When the check at the door finds something, it goes red and stays red.
    /// </summary>
    public sealed class BootScreen
    {
        /// <summary>Size of the head in letters, and of the whole screen in letter dots.</summary>
        public const int Cols = 72, Rows = 46;
        public const float Wide = Cols * Ascii.W, Tall = Rows * Ascii.H + 150;

        private const int Fine = 2, Pw = Cols * Fine, Ph = Rows * Fine;
        private const float PerMetre = 820f;
        private const int Yellow = 0xFFD80F;
        private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        // The head with the mouth shut, and then wider and wider.
        private const int Shapes = 5;
        private readonly MeshData[] _heads = new MeshData[Shapes];
        private readonly Vector3[][] _normals = new Vector3[Shapes][];
        private MeshData _head;
        private Vector3[] _normal;
        private readonly float[] _depth = new float[Pw * Ph];
        private readonly Vector3[] _pixel = new Vector3[Pw * Ph];
        private Vector3[] _p;
        private string _said = "";
        private float _since = 9;
        private float _last;

        public BootScreen()
        {
            PartMesh h = ApeModel.Head();
            for (int k = 0; k < Shapes; k++)
            {
                MeshData d = _heads[k] = new MeshData();
                void Add(MeshData m, Vector3 tint) { int at = d.Pos.Count; d.Add(m, Vector3.Zero, Quaternion.Identity, Vector3.One); for (int i = at; i < d.Col.Count; i++) d.Col[i] *= tint; }
                Add(h.Fur, MeshData.Rgb(Yellow)); Add(h.Rest, Vector3.One); 
                // The mouth is a hole in the letters, and bigger than life or it would be lost between them.
                Add(ApeModel.Mouth(k / (Shapes - 1f) * 0.8f, k % 2 * 0.5f, 1.75f), Vector3.Zero);
                _normals[k] = d.Normals();
            }
        }

        /// <param name="done">How much is loaded, 0 to 1.</param>
        /// <param name="drop">Seconds since loading finished. Everything falls off the screen: time to dive.</param>
        public void Draw(MeshData o, float time, float done, string doing, string version, Finding found, float drop = -1)
        {
            o.Clear(); bool red = found.Kind != Tamper.None; Vector3 blood = MeshData.Rgb(0xFF2A2A);
            // The mouth goes for as long as it takes to say what is being loaded.
            float dt = M.Clamp(time - _last, 0, 0.2f); _last = time; if (doing != _said) { _said = doing; if (_since > 0.25f) _since = 0; } _since += dt;
            bool talk = !red && drop < 0 && _since < doing.Length * 0.055f; int shape = talk ? (int)(Noise((int)(time * 9), 3) * (Shapes - 0.01f)) : drop >= 0 && !red ? Shapes - 1 : 0;
            _head = _heads[shape]; _normal = _normals[shape]; if (_p == null || _p.Length < _head.Pos.Count) _p = new Vector3[_head.Pos.Count];
            // It looks around while it waits. Caught, it stares.
            Render(red ? 0 : 24f * M.Sin(time * 0.9f), red ? -4 : -5f + 5f * M.Sin(time * 0.63f), red ? 0 : 4f * M.Sin(time * 0.5f));

            float left = -Wide * 0.5f, top = Tall * 0.5f; int beat = (int)(time * 14);
            for (int r = 0; r < Rows; r++)
            {
                bool have = red || Rows - r <= done * Rows + 0.5f;
                // Caught: rows slip sideways, like a picture that has lost its grip.
                float slip = red && Noise(r / 3, beat) > 0.9f ? (Noise(r / 3, beat + 7) - 0.5f) * 60 : 0;
                for (int c = 0; c < Cols; c++)
                {
                    Vector3 sum = Vector3.Zero; int hit = 0;
                    for (int k = 0; k < Fine * Fine; k++) { int i = (r * Fine + k / Fine) * Pw + c * Fine + k % Fine; if (_depth[i] > -9) { sum += _pixel[i]; hit++; } }
                    if (hit == 0) continue;
                    sum /= Fine * Fine; float light = Math.Max(sum.X, Math.Max(sum.Y, sum.Z)); if (light < 0.05f) continue;
                    int step = (int)(M.Clamp01(light) * (Ascii.Ramp.Length - 1) + (Bayer[(r & 3) * 4 + (c & 3)] + 0.5f) / 16f);
                    char ch = Ascii.Ramp[Math.Min(step, Ascii.Ramp.Length - 1)]; if (ch == ' ') continue;
                    // How light it is, is told by the letter. The colour only says what it is.
                    float pale = Math.Min(sum.X, Math.Min(sum.Y, sum.Z)) / light;
                    Vector3 color = red ? Vector3.Lerp(blood * (0.2f + 0.6f * light), new Vector3(1, 0.5f, 0.45f) * (0.4f + 0.6f * light), M.Clamp01(pale * 2f - 0.8f)) : sum / light * (0.62f + 0.38f * light);
                    if (!have) { ch = '.'; color *= 0.4f; }
                    Letter(o, ch, left + c * Ascii.W + slip, top - r * Ascii.H, 1, color, drop, r * Cols + c);
                }
            }
            Title(o, top - Rows * Ascii.H - 6, red, drop, beat);
            float y = top - Rows * Ascii.H - 88; Vector3 white = Vector3.One, dim = new Vector3(0.45f, 0.45f, 0.48f);
            if (red)
            {
                Ascii.Write(o, found.Title, 0, y, Math.Min(1.7f, Wide / (found.Title.Length * Ascii.W)), blood);
                Ascii.Write(o, found.Fix, 0, y - 20, Math.Min(1.25f, Wide / (found.Fix.Length * Ascii.W)), white); Ascii.Write(o, "CODE " + found.Code, 0, y - 37, 1, blood * 0.65f);
            }
            else if (drop < 0) { Ascii.Write(o, "LOADING " + (int)(M.Clamp01(done) * 100) + "%", 0, y, 1.7f, white); Ascii.Write(o, doing, 0, y - 20, 1, dim); }
            if (drop < 0) Ascii.Write(o, version, 0, y - 53, 1, dim);
        }

        /// <summary>The name, in letters made of letters, ripped across the middle.</summary>
        private static void Title(MeshData o, float y, bool red, float drop, int beat)
        {
            const string name = "ZURBAX"; const float s = 1.4f; float w = (name.Length * 6 - 1) * Ascii.W * s, pull = red ? 4 + 8 * Noise(beat / 2, 5) : 3;
            for (int i = 0; i < name.Length; i++)
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 5; c++)
                    {
                        if (!Ascii.Dot(name[i], c, r)) continue;
                        int x = i * 6 + c; bool low = r > 3 || r == 3 && (x * 7 + x / 3) % 4 < 2;
                        Vector3 color = red ? MeshData.Rgb(0xFF2A2A) * (1 - r * 0.07f) : Vector3.Lerp(MeshData.Rgb(0xFFF27A), MeshData.Rgb(0xFFCE00), r / 6f);
                        Letter(o, low ? '#' : '@', -w * 0.5f + x * Ascii.W * s + (low ? pull : -pull) * 0.5f, y - r * Ascii.H * s * 0.9f - (low ? 2.5f : 0), s, color, drop, x * 7 + r);
                    }
        }

        private static void Letter(MeshData o, char c, float x, float y, float size, Vector3 color, float drop, int seed)
        {
            if (drop > 0) { float t = drop - 0.25f * Noise(seed, 1); if (t > 0) y -= 1500 * t * t; color *= M.Clamp01(1.6f - drop * 2.2f); if (color.LengthSquared() < 0.001f) return; }
            Ascii.Put(o, c, x, y, size, color);
        }

        private static float Noise(int a, int b)
        {
            unchecked { uint h = (uint)a * 374761393u + (uint)b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
        }

        /// <summary>Draws the head into a tiny picture with depth and light. The letters are read off that.</summary>
        private void Render(float yaw, float pitch, float roll)
        {
            Array.Fill(_depth, -10f); Quaternion q = M.Euler(pitch, yaw, roll); Vector3 sun = Vector3.Normalize(new Vector3(0.4f, 0.22f, 0.9f));
            const float sx = PerMetre / Ascii.W * Fine, sy = PerMetre / Ascii.H * Fine;
            // It looks at you, so its left is on your right.
            for (int i = 0; i < _head.Pos.Count; i++) { Vector3 v = M.Rotate(q, _head.Pos[i]); _p[i] = new Vector3(Pw * 0.5f - v.X * sx, (0.265f - v.Y) * sy, v.Z); }
            for (int i = 0; i < _head.Tris.Count; i += 3)
            {
                int ia = _head.Tris[i], ib = _head.Tris[i + 1], ic = _head.Tris[i + 2]; Vector3 a = _p[ia], b = _p[ib], c = _p[ic];
                float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); if (area <= 1e-6f) continue;
                int x0 = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))), x1 = Math.Min(Pw - 1, (int)Math.Max(a.X, Math.Max(b.X, c.X)) + 1), y0 = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))), y1 = Math.Min(Ph - 1, (int)Math.Max(a.Y, Math.Max(b.Y, c.Y)) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f, wa = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) / area, wb = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) / area, wc = 1 - wa - wb;
                        if (wa < 0 || wb < 0 || wc < 0) continue;
                        float z = a.Z * wa + b.Z * wb + c.Z * wc; int at = y * Pw + x; if (z <= _depth[at]) continue;
                        Vector3 n = M.Rotate(q, M.Norm(_normal[ia] * wa + _normal[ib] * wb + _normal[ic] * wc, M.Forward));
                        float light = 0.2f + 0.88f * M.Clamp01(Vector3.Dot(n, sun)); light *= M.Clamp01(0.15f + n.Z * 1.5f);
                        _depth[at] = z; _pixel[at] = (_head.Col[ia] * wa + _head.Col[ib] * wb + _head.Col[ic] * wc) * (light * 1.15f);
                    }
            }
        }
    }
}
