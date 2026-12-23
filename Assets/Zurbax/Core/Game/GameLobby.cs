using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace Zurbax.Core
{
    /// <summary>Things to do in the lobby while you wait: the gong run, the head hoop and high fives.</summary>
    public sealed partial class Game
    {
        public const int PaidDunks = 10, DunkPay = 5;
        private const float GongLimit = 90f;

        /// <summary>Time on the gong run, or negative when nobody is running.</summary>
        public float GongTime { get; private set; } = -1;
        /// <summary>Which gong is next.</summary>
        public int GongNext { get; private set; }
        /// <summary>Dunks in a row.</summary>
        public int DunkRun { get; private set; }

        /// <summary>The straight-line trip round all the gongs at a speed nobody has.</summary>
        public static float GongFastest
        {
            get
            {
                float d = 0; int n = Rooms.Gongs.Length;
                for (int i = 0; i < n; i++) d += (Rooms.Gongs[i].On(0, Rooms.GongY[i]) - Rooms.Gongs[(i + 1) % n].On(0, Rooms.GongY[(i + 1) % n])).Length();
                return d / Referee.TopPace;
            }
        }

        private void StepLobby(float dt)
        {
            if (GongTime < 0) return;
            GongTime += dt;
            if (GongTime > GongLimit) { StopGongs(); Say("TOO SLOW. HIT THE FIRST GONG TO TRY AGAIN", 3f); }
        }

        private void StopGongs() { GongTime = -1; GongNext = 0; }

        private bool HitGong(int n)
        {
            if (n == 0 && (GongTime < 0 || GongNext != 0))
            {
                GongTime = 0; GongNext = 1; Say("GO! 5 GONGS, THEN BACK HERE", 2.5f); Tell(EvKind.Gong, Find("gong0").Pos, 0, 0); return true;
            }
            if (GongTime < 0 || n != GongNext) return false;
            Tell(EvKind.Gong, Find("gong" + n).Pos, 0, n == 0 ? 5 : n);
            if (n != 0) { GongNext = (n + 1) % Rooms.Gongs.Length; return true; }
            float t = GongTime; StopGongs();
            if (t < GongFastest && !Helped) { Ref.Suspect(Foul.Early, 1f); return true; }
            bool best = !Boxed && !Helped && (Me.GongBest <= 0 || t < Me.GongBest);
            if (best) Me.GongBest = t;
            Tell(EvKind.GongsDone, Sim.Me.Head, 0, best ? 1 : 0);
            Say(Clock(t) + (best ? "   NEW BEST" : "   BEST " + Clock(Me.GongBest)), 4f);
            Bump(Stat.GongRuns, 1);
            return true;
        }

        private void Dunked(in Ev e)
        {
            if (Helped) { Say("IN", 1f); return; }
            if (Me.DunkDay < Today) { Me.DunkDay = Today; Me.DunksPaid = 0; }
            Me.Dunks++; DunkRun++; if (DunkRun > Me.DunkBest) Me.DunkBest = DunkRun;
            string what = e.Arg == 1 ? "SLAM" : e.Power > 6f ? "FROM DOWNTOWN" : e.Power > 3f ? "NICE THROW" : "IN";
            if (Me.DunksPaid < PaidDunks && Me.DunkDay == Today) { Me.DunksPaid++; Me.AddScrap(DunkPay); what += "   +" + DunkPay; }
            Say(what + (DunkRun > 1 ? "   " + DunkRun + " IN A ROW" : ""), 2f);
            Bump(Stat.HeadDunks, 1);
        }

        /// <summary>Times to beat. Made up from the server's name, like the rest of the mock servers.</summary>
        private void GongBoard(StringBuilder b)
        {
            var rows = new List<(float T, string Who)>(); var rng = new Rng(Rng.Hash(Server.Name ?? "x") + 9u);
            for (int i = 0; i < 3; i++) rows.Add((rng.Range(17f, 26f) + i * 7.5f, Sim.BotNames[(rng.Int(5) + i * 5) % Sim.BotNames.Length]));
            if (Me.GongBest > 0) rows.Add((Me.GongBest, "YOU"));
            rows.Sort((x, y) => x.T.CompareTo(y.T));
            for (int i = 0; i < rows.Count; i++) b.Append(i + 1).Append(".  ").Append(Clock(rows[i].T)).Append("   ").Append(rows[i].Who).Append('\n');
            if (Me.GongBest <= 0) b.Append("4.  --:--   YOU?\n");
        }
    }
}
