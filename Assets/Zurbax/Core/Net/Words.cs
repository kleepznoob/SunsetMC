using System;
using System.Text;

namespace Zurbax.Core
{
    /// <summary>
    /// Names other people typed, without the ones nobody wants floating over a head. It knows a few words and the usual
    /// tricks with numbers. It is not clever, which is why there is a mute button as well.
    /// </summary>
    public static class Words
    {
        // Every letter thirteen further on, so that they are not standing here to be read.
        private static readonly string[] Bad = "SHPX FUVG PHAG OVGPU AVTTRE AVTTN SNTTBG CRAVF INTVAN CHFFL CBEA ENCVFG UVGYRE ANMV JUBER FYHG QVYQB ERGNEQ GENAAL".Split(' ');

        public static string Clean(string name, string instead)
        {
            var all = new StringBuilder(); var once = new StringBuilder();
            foreach (char c in (name ?? "").ToUpperInvariant())
            {
                int k = "013457@$!".IndexOf(c); char l = k < 0 ? c : "OIEASTASI"[k]; if (l < 'A' || l > 'Z') continue;
                l = (char)('A' + (l - 'A' + 13) % 26); all.Append(l); if (once.Length == 0 || once[once.Length - 1] != l) once.Append(l);
            }
            string a = all.ToString(), b = once.ToString();
            foreach (string w in Bad) if (a.Contains(w) || b.Contains(w)) return instead;
            return name;
        }
    }
}
