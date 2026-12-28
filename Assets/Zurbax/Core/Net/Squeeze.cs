using System;

namespace Zurbax.Core
{
    /// <summary>
    /// Packs sound into a quarter of its size: every sample becomes half a byte that says how far it is from the last one
    /// (IMA ADPCM). Each packet starts with where it begins, so a lost one does not spoil the next.
    /// </summary>
    public static class Squeeze
    {
        private static readonly int[] Move = { -1, -1, -1, -1, 2, 4, 6, 8 };
        private static readonly int[] Steps =
        {
             7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767
        };

        private static int Next(int was, int code, ref int at)
        {
            int step = Steps[at], d = step >> 3; if ((code & 4) != 0) d += step; if ((code & 2) != 0) d += step >> 1; if ((code & 1) != 0) d += step >> 2;
            at = Math.Max(0, Math.Min(Steps.Length - 1, at + Move[code & 7])); return Math.Max(-32768, Math.Min(32767, (code & 8) != 0 ? was - d : was + d));
        }

        /// <summary>"at" is how loud it was at the end of the last packet, and is kept by whoever calls this. Returns the size.</summary>
        public static int Pack(short[] sound, int count, byte[] into, ref int at)
        {
            count &= ~1; if (count <= 0 || 3 + count / 2 > into.Length) return 0;
            int was = sound[0]; into[0] = (byte)was; into[1] = (byte)(was >> 8); into[2] = (byte)at;
            for (int i = 0; i < count; i++)
            {
                int d = sound[i] - was, step = Steps[at], code = 0; if (d < 0) { code = 8; d = -d; }
                if (d >= step) { code |= 4; d -= step; } if (d >= step >> 1) { code |= 2; d -= step >> 1; } if (d >= step >> 2) code |= 1;
                was = Next(was, code, ref at); if (i % 2 == 0) into[3 + i / 2] = (byte)code; else into[3 + i / 2] |= (byte)(code << 4);
            }
            return 3 + count / 2;
        }

        /// <summary>Back to sound of two bytes a sample. Returns how many bytes. It may come from anybody, so nothing in it can go wrong.</summary>
        public static int Unpack(byte[] packed, int count, byte[] into)
        {
            if (count < 4 || count > packed.Length) return 0;
            int was = (short)(packed[0] | packed[1] << 8), at = Math.Min((int)packed[2], Steps.Length - 1), n = Math.Min((count - 3) * 2, into.Length / 2);
            for (int i = 0; i < n; i++) { was = Next(was, i % 2 == 0 ? packed[3 + i / 2] & 15 : packed[3 + i / 2] >> 4, ref at); into[i * 2] = (byte)was; into[i * 2 + 1] = (byte)(was >> 8); }
            return n * 2;
        }
    }
}
