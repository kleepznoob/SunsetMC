using System;
using System.Security.Cryptography;
using System.Text;

namespace Zurbax.Core
{
    public enum SaveState : byte
    {
        /// <summary>Nothing saved yet.</summary>
        New,
        Good,
        /// <summary>From before saves were signed. Brought over once, up to a limit.</summary>
        Old,
        /// <summary>The save had been changed or broken, so the last good one was used.</summary>
        Restored,
        /// <summary>Changed, and no good one to go back to. Looks and settings stay, progress does not.</summary>
        Refused
    }

    /// <summary>
    /// Signed saves. Typing a bigger number into the file breaks the signature, and the game goes back to the last
    /// save it wrote itself. The key is inside the game, so somebody who takes the game apart can still sign their own
    /// file: that is why a real server has to keep the real numbers once there is one.
    /// </summary>
    public static class SaveFile
    {
        /// <summary>The most scrap an unsigned save can bring with it.</summary>
        public const int OldLimit = 10000;

        public static string Write(Profile p) { string body = p.Save(); return body + "sig=" + Sign(body) + "\n"; }

        public static Profile Open(string main, string backup, out SaveState state)
        {
            bool any = !string.IsNullOrWhiteSpace(main), spare = !string.IsNullOrWhiteSpace(backup);
            if (!any && !spare) { state = SaveState.New; return new Profile(); }
            if (any && Genuine(main)) { state = SaveState.Good; return Profile.Load(main); }
            if (spare && Genuine(backup)) { state = SaveState.Restored; return Profile.Load(backup); }
            Profile p = Profile.Load(any ? main : backup);
            if (!spare && Unsigned(main) && p.LifetimeScrap <= OldLimit) { state = SaveState.Old; return p; }
            p.Forget(); state = SaveState.Refused; return p;
        }

        private static bool Unsigned(string text) => text.StartsWith("v=1\n", StringComparison.Ordinal) || text.StartsWith("v=1\r", StringComparison.Ordinal);

        public static bool Genuine(string text)
        {
            text = text.Replace("\r", "");
            int at = text.LastIndexOf("sig=", StringComparison.Ordinal);
            if (at <= 0 || text[at - 1] != '\n') return false;
            string want = Sign(text.Substring(0, at)), got = text.Substring(at + 4).Trim();
            if (got.Length != want.Length) return false;
            int off = 0; for (int i = 0; i < want.Length; i++) off |= want[i] ^ got[i];
            return off == 0;
        }

        private static string Sign(string body)
        {
            using (var h = new HMACSHA256(Key()))
            {
                var b = new StringBuilder(64);
                foreach (byte x in h.ComputeHash(Encoding.UTF8.GetBytes(body))) b.Append(x.ToString("x2"));
                return b.ToString();
            }
        }

        /// <summary>Worked out rather than written down, so it does not show up as text in the build.</summary>
        private static byte[] Key()
        {
            var k = new byte[32]; uint x = 0x9E3779B9u;
            for (int i = 0; i < k.Length; i++) { x ^= x << 13; x ^= x >> 17; x ^= x << 5; k[i] = (byte)(x >> (i % 3 * 8) ^ (uint)(i * 91 + 37)); }
            return k;
        }
    }
}
