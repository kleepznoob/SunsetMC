using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>A little pixel alphabet and the means to write with it. The start-up screen is made of nothing else.</summary>
    public static class Ascii
    {
        /// <summary>One letter is five by seven dots with a gap of one.</summary>
        public const int W = 6, H = 8, Zoom = 4, SheetW = W * 8 * Zoom, SheetH = H * 8 * Zoom;
        /// <summary>From almost nothing to almost solid.</summary>
        public const string Ramp = " .:-=+*%#@";

        // Every letter from space to underscore: seven rows each, one byte a row.
        private const string Dots =
            "00000000000000040404040400040A0A00000000000A1F0A0A0A1F0A040F140E051E04191902040813130C12120C13120D04040000000000" +
            "020404040404020804040404040800110A1F0A11000004041F040400000000000404080000001F00000000000000000C0C01010204081010" +
            "0E11131519110E040C140404041F1E01010E10101F1E01010601011E1212121F0202021F10101E01011E0F10101E11110E1F010202040404" +
            "0E11110E11110E0E11110F01011E000C0C000C0C00000C0C000C04080204081008040200001F001F0000080402010204081E010106040004" +
            "1F11171517101F0E11111F1111111E11111E11111E0F10101010100F1E11111111111E1F10101E10101F1F10101E1010100F10101711110E" +
            "1111111F1111111F04040404041F0701010101110E111214181412111010101010101F111B1515111111111915151311110E11111111110E" +
            "1E11111E1010100E11111115120D1E11111E1412110F10100E01011E1F0404040404041111111111110E111111110A0A0411111115151B11" +
            "11110A040A111111110A040404041F01020408101F0E08080808080E101008040201010E02020202020E040A11000000000000000000001F";

        public static bool Dot(char c, int x, int y)
        {
            if (c >= 'a' && c <= 'z') c = (char)(c - 32);
            if (c < ' ' || c > '_' || x < 0 || x > 4 || y < 0 || y > 6) return false;
            int row = Convert.ToInt32(Dots.Substring((c - ' ') * 14 + y * 2, 2), 16);
            return (row >> (4 - x) & 1) == 1;
        }

        /// <summary>The whole alphabet as a picture, eight by eight letters, bottom row first. One byte a pixel.</summary>
        public static byte[] Sheet()
        {
            var o = new byte[SheetW * SheetH];
            for (int c = 0; c < 64; c++)
                for (int y = 0; y < 7; y++)
                    for (int x = 0; x < 5; x++)
                    {
                        if (!Dot((char)(' ' + c), x, y)) continue;
                        int px = (c % 8 * W + x) * Zoom, py = SheetH - (c / 8 * H + y + 1) * Zoom;
                        for (int k = 0; k < Zoom * Zoom; k++) o[(py + k / Zoom) * SheetW + px + k % Zoom] = 255;
                    }
            return o;
        }

        // ---------------------------------------------------------------- with a black edge, for names over heads

        private const int EdgeW = 8, EdgeH = 10;
        public const int EdgeSheetW = EdgeW * 16 * Zoom, EdgeSheetH = EdgeH * 8 * Zoom;

        /// <summary>Sixteen letters a row: the letters in the top half, the same ones a dot fatter all round in the bottom half.</summary>
        public static byte[] EdgeSheet()
        {
            var o = new byte[EdgeSheetW * EdgeSheetH];
            bool Fat(char c, int x, int y) { for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if (Dot(c, x + a, y + b)) return true; return false; }
            for (int c = 0; c < 128; c++)
                for (int y = 0; y < 9; y++)
                    for (int x = 0; x < 7; x++)
                    {
                        char l = (char)(' ' + c % 64); if (!(c < 64 ? Dot(l, x - 1, y - 1) : Fat(l, x - 1, y - 1))) continue;
                        int px = (c % 16 * EdgeW + x) * Zoom, py = EdgeSheetH - (c / 16 * EdgeH + y + 1) * Zoom;
                        for (int k = 0; k < Zoom * Zoom; k++) o[(py + k / Zoom) * EdgeSheetW + px + k % Zoom] = 255;
                    }
            return o;
        }

        /// <summary>A line with its middle at x and its top at y, black edge included. Size is one dot.</summary>
        public static void Tag(MeshData o, string text, float x, float y, float size, Vector3 color)
        {
            x -= (text.Length * W + 1) * size * 0.5f;
            // All of the black first, or the edge of one letter would cover the one before it.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i]; if (c >= 'a' && c <= 'z') c = (char)(c - 32); if (c <= ' ' || c > '_') continue;
                    int s = c - ' ' + (pass == 0 ? 64 : 0); float u = s % 16 / 16f, v = 1 - s / 16 / 8f, w = 7f / EdgeW / 16f, h = 9f / EdgeH / 8f, l = x + i * W * size, sx = 7 * size, sy = 9 * size; Vector3 ink = pass == 0 ? Vector3.Zero : color;
                    int a = o.Vert(new Vector3(l, y, 0), ink, new Vector2(u, v)), b = o.Vert(new Vector3(l + sx, y, 0), ink, new Vector2(u + w, v)), d = o.Vert(new Vector3(l + sx, y - sy, 0), ink, new Vector2(u + w, v - h)), e = o.Vert(new Vector3(l, y - sy, 0), ink, new Vector2(u, v - h));
                    o.Quad(a, b, d, e);
                }
        }

        /// <summary>One letter. X and Y are its top left corner, up is up, size 1 is six by eight.</summary>
        public static void Put(MeshData o, char c, float x, float y, float size, Vector3 color)
        {
            if (c >= 'a' && c <= 'z') c = (char)(c - 32);
            if (c <= ' ' || c > '_') return;
            int i = c - ' '; float u = i % 8 / 8f, v = 1 - i / 8 / 8f, w = (W - 1f) / W / 8f, h = (H - 1f) / H / 8f, sx = (W - 1) * size, sy = (H - 1) * size;
            int a = o.Vert(new Vector3(x, y, 0), color, new Vector2(u, v)), b = o.Vert(new Vector3(x + sx, y, 0), color, new Vector2(u + w, v)), d = o.Vert(new Vector3(x + sx, y - sy, 0), color, new Vector2(u + w, v - h)), e = o.Vert(new Vector3(x, y - sy, 0), color, new Vector2(u, v - h));
            o.Quad(a, b, d, e);
        }

        /// <summary>A line of writing with its middle at x.</summary>
        public static void Write(MeshData o, string text, float x, float y, float size, Vector3 color)
        {
            x -= (text.Length * W - 1) * size * 0.5f;
            for (int i = 0; i < text.Length; i++) Put(o, text[i], x + i * W * size, y, size, color);
        }
    }
}
