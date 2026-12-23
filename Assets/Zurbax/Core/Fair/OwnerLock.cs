using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Zurbax.Core
{
    /// <summary>
    /// The lock on the owner menu. The game only carries a salted, slowed-down fingerprint of the password, never the
    /// password. It keeps nosy players out. It does not stop somebody who takes the game apart, so the menu may only
    /// ever change that player's own copy; powers over other people have to be handed out by a server.
    /// </summary>
    public sealed class OwnerLock
    {
        public const int Rounds = 120000, Shortest = 8, Longest = 20, Tries = 5;
        /// <summary>Seconds to wait after too many wrong ones. Doubles every time.</summary>
        public const float Wait = 60f;

        private readonly int _rounds;
        private readonly byte[] _salt, _want;
        private Task<bool> _work;
        private float _pause = Wait;

        /// <summary>False when the game was built without an owner password.</summary>
        public bool Set => _want != null;
        public bool Busy => _work != null;
        public bool Open { get; private set; }
        public int Left { get; private set; } = Tries;
        public float Waiting { get; private set; }
        public bool Wrong { get; private set; }

        public OwnerLock(string line = null)
        {
            string[] p = (line ?? "").Trim().Split(' ');
            if (p.Length != 3 || !int.TryParse(p[0], out _rounds) || _rounds < 1) return;
            try { _salt = Convert.FromBase64String(p[1]); byte[] w = Convert.FromBase64String(p[2]); if (w.Length == 32) _want = w; } catch (FormatException) { }
        }

        /// <summary>The keyboard only has capitals, so that is all that counts.</summary>
        private static string Clean(string password) => (password ?? "").Trim().ToUpperInvariant();

        /// <summary>Why a password will not do, or empty.</summary>
        public static string Problem(string password)
        {
            string s = Clean(password);
            if (s.Length < Shortest) return "It needs at least " + Shortest + " letters or numbers.";
            if (s.Length > Longest) return "It can have at most " + Longest + " letters or numbers.";
            foreach (char c in s) if (c == '<' || c == '>' || Pad.Keys.IndexOf(c) < 0) return "The lobby keyboard has no \"" + c + "\" on it.";
            return "";
        }

        /// <summary>What goes into owner.txt. Safe to share: the password cannot be read back out of it, only guessed at, slowly.</summary>
        public static string Make(string password, byte[] salt, int rounds = Rounds)
            => rounds + " " + Convert.ToBase64String(salt) + " " + Convert.ToBase64String(Stretch(Clean(password), salt, rounds));

        /// <summary>Starts checking. It takes about a second on a headset, so it happens on the side.</summary>
        public void Try(string password)
        {
            if (!Set || Open || Busy || Waiting > 0) return;
            string s = Clean(password); byte[] salt = _salt, want = _want; int rounds = _rounds; Wrong = false;
            _work = Task.Run(() => { byte[] got = Stretch(s, salt, rounds); int off = 0; for (int i = 0; i < want.Length; i++) off |= got[i] ^ want[i]; return off == 0; });
        }

        public void Step(float dt)
        {
            if (Waiting > 0) { Waiting = Math.Max(0, Waiting - dt); if (Waiting <= 0) { Left = Tries; Wrong = false; } }
            if (_work == null || !_work.IsCompleted) return;
            bool right = _work.Status == TaskStatus.RanToCompletion && _work.Result; _work = null;
            if (right) { Open = true; Left = Tries; return; }
            Wrong = true;
            if (--Left <= 0) { Waiting = _pause; _pause *= 2; }
        }

        /// <summary>For the Unity editor, where there may be no password yet.</summary>
        public void Unlock() { if (!Set) Open = true; }
        public void Shut() { Open = false; Wrong = false; }

        /// <summary>PBKDF2 with SHA-256, one block of it.</summary>
        private static byte[] Stretch(string password, byte[] salt, int rounds)
        {
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(password)))
            {
                var first = new byte[salt.Length + 4]; Buffer.BlockCopy(salt, 0, first, 0, salt.Length); first[salt.Length + 3] = 1;
                byte[] u = h.ComputeHash(first), o = (byte[])u.Clone();
                for (int i = 1; i < rounds; i++) { u = h.ComputeHash(u); for (int k = 0; k < o.Length; k++) o[k] ^= u[k]; }
                return o;
            }
        }
    }
}
