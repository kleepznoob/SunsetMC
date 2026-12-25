using System;
using System.Numerics;
using System.Text;

namespace Zurbax.Core
{
    /// <summary>
    /// One message on its way over the network. Whoever sent it may be broken or up to something, so reading never
    /// throws and never gives back a number that is not one: it says Bad, and the whole message is thrown away.
    /// </summary>
    public sealed class Pack
    {
        public const int Most = 4096;
        public readonly byte[] Data = new byte[Most];
        public int At, End;
        public bool Bad;

        public Pack Clear() { At = End = 0; Bad = false; return this; }
        public Pack Load(byte[] from, int count) { Bad = count < 0 || count > Most; At = 0; End = Bad ? 0 : count; if (!Bad) Buffer.BlockCopy(from, 0, Data, 0, count); return this; }

        private bool Room(int n) { if (At + n <= Most) return true; Bad = true; return false; }
        private bool More(int n) { if (!Bad && At + n <= End) return true; Bad = true; return false; }

        public void Byte(int v) { if (!Room(1)) return; Data[At++] = (byte)v; End = At; }
        public void Short(int v) { Byte(v); Byte(v >> 8); }
        public void Int(uint v) { Short((int)(v & 0xFFFF)); Short((int)(v >> 16)); }
        public void Long(ulong v) { Int((uint)v); Int((uint)(v >> 32)); }
        public void Float(float v) => Int((uint)BitConverter.SingleToInt32Bits(v));
        public void Spot(Vector3 v) { Float(v.X); Float(v.Y); Float(v.Z); }
        /// <summary>A number between plus and minus "most", in two bytes.</summary>
        public void Near(float v, float most) => Short((int)Math.Round(M.Clamp(M.Finite(v) ? v / most : 0, -1, 1) * 32000));
        public void Near(Vector3 v, float most) { Near(v.X, most); Near(v.Y, most); Near(v.Z, most); }
        /// <summary>A number from zero to "most", in one byte.</summary>
        public void Part(float v, float most) => Byte((int)Math.Round(M.Clamp01(M.Finite(v) ? v / most : 0) * 255));
        public void Text(string s, int most) { s = s ?? ""; int n = Math.Min(s.Length, most); Byte(n); for (int i = 0; i < n; i++) Byte(s[i] < 127 ? s[i] : '?'); }

        public int Byte() => More(1) ? Data[At++] : 0;
        public int Short() { int a = Byte(); return (short)(a | Byte() << 8); }
        public int UShort() => Short() & 0xFFFF;
        public uint Int() { uint a = (uint)UShort(); return a | (uint)UShort() << 16; }
        public ulong Long() { ulong a = Int(); return a | (ulong)Int() << 32; }
        public float Float() { float v = BitConverter.Int32BitsToSingle((int)Int()); if (M.Finite(v) && Math.Abs(v) < 1e7f) return v; Bad = true; return 0; }
        /// <summary>A place in the world. Nothing in this game is a kilometre away.</summary>
        public Vector3 Spot() { var v = new Vector3(Float(), Float(), Float()); if (v.Length() < 3000f) return v; Bad = true; return Vector3.Zero; }
        public float Near(float most) => Short() / 32000f * most;
        public Vector3 NearSpot(float most) => new Vector3(Near(most), Near(most), Near(most));
        public float Part(float most) => Byte() / 255f * most;
        /// <summary>Only what the pixel font can write.</summary>
        public string Text(int most)
        {
            int n = Byte(); if (n > most) { Bad = true; return ""; }
            var b = new StringBuilder(); for (int i = 0; i < n; i++) { int c = Byte(); if (c >= 32 && c < 127) b.Append((char)c); }
            return b.ToString().Trim();
        }
    }
}
