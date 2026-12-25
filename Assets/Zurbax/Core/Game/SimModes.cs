using System;
using System.Numerics;

namespace Zurbax.Core
{
    public sealed partial class Sim
    {
        public const int LapsToWin = 3;
        private static readonly int[] CutsPerLap = { 2, 2, 1 };
        private static readonly float[] FrontDelay = { 40f, 28f, 18f };
        private static readonly float[] FrontSpeed = { 2.3f, 2.8f, 3.4f };

        /// <summary>First section still standing. Everything before it has fallen into the sea.</summary>
        public int Front;
        /// <summary>How far along the track the collapse has got, or negative when it has not started.</summary>
        public float FrontAt = -1f;
        public int Lap = 1;
        /// <summary>True once the player reached the end on a run, survived a hunt or won the laps.</summary>
        public bool Won;
        /// <summary>Pause between laps while the losers are taken care of.</summary>
        public float Intermission;
        private bool _late;
        private float _lapClock;
        private int _placed;

        public int FirstSolidChunk() => Front;

        public int Alive
        {
            get { int n = 0; for (int i = 0; i < Apes.Count; i++) if (!Apes[i].Out && !Apes[i].IsBeast && !Apes[i].IsDummy) n++; return n; }
        }

        public void Finish(Ape a)
        {
            if (a.Finished || !a.Alive) return;
            if (Mode == Mode.DiveRun || Mode == Mode.Daily)
            {
                if (a == Me && Lap < Mods.Laps) { Lap++; NextLap(); return; }
                a.Finished = true; a.FinishTime = Clock; a.Place = ++_placed;
                Say(EvKind.Finish, a.Head, a.Id, a.Place);
                if (a == Me) { Won = true; Over = true; }
                return;
            }
            a.Finished = true; a.FinishTime = Clock; a.Place = ++_placed;
            Say(EvKind.Finish, a.Head, a.Id, a.Place);
        }

        /// <summary>The LAP TWO curse: back to the start, everything refilled, and the ground is leaving.</summary>
        private void NextLap()
        {
            for (int i = 0; i < Taken.Length; i++) if (Map.Spots[i].Kind == SpotKind.Scrap || Map.Spots[i].Kind == SpotKind.ScrapBag) Taken[i] = false;
            Me.Chunk = 0; Me.Distance = 0; Front = 0; FrontAt = -1; _lapClock = 0;
            Timer += TimeLimit * 0.8f;
            Place(Me, Map.Spawn, Map.SpawnYaw);
            Me.Safe = 2f;
            Say(EvKind.Go, Me.Head, 0, Lap);
        }

        private void StepMode(float dt)
        {
            _lapClock += dt;
            switch (Mode)
            {
                case Mode.DiveRun:
                case Mode.Daily:
                    if (Timer <= 0 && !_late) { _late = true; AddFoe(Foe.Corrupt, true); Say(EvKind.TimeUp, Me.Head); }
                    if (Lap > 1) Collapse(dt, 10f, 2.6f);
                    break;
                case Mode.LastLap: StepLaps(dt); break;
                case Mode.Hunt: StepHunt(); break;
                case Mode.Monster: StepMonster(dt); break;
            }
        }

        private void Collapse(float dt, float delay, float speed)
        {
            if (_lapClock < delay) return;
            if (FrontAt < 0) { FrontAt = 0; Say(EvKind.Collapse, Map.Spawn); }
            FrontAt += speed * dt;
            int c = FrontAt >= Map.Length ? Map.Chunks : ChunkAt(FrontAt);
            while (Front < c)
            {
                for (int g = 1; g < Map.GroupChunk.Count; g++) if (Map.GroupChunk[g] == Front) World.SetGone(g, true);
                Say(EvKind.Collapse, Map.At(FrontAt, out _), -1, Front);
                Front++;
                for (int k = 0; k < Apes.Count; k++)
                {
                    Ape a = Apes[k];
                    if (!a.Alive || a.Finished || a.Out) continue;
                    // Standing on a section when it goes is the end of you. Being in the air above it is not.
                    if (a.IsBot && !a.Falling && Route.Stops[a.Stop].Chunk < Front) Die(a, Cause.Collapse, M.Down * 2f);
                }
            }
        }

        private void StepLaps(float dt)
        {
            if (Intermission > 0)
            {
                Intermission -= dt;
                if (Intermission <= 0) StartLap();
                return;
            }
            Collapse(dt, FrontDelay[Lap - 1], FrontSpeed[Lap - 1]);
            if (!Keeper) return;
            int running = 0, done = 0;
            for (int i = 0; i < Apes.Count; i++) { if (Apes[i].Out) continue; if (Apes[i].Finished) done++; else running++; }
            int cuts = Math.Min(CutsPerLap[Lap - 1], Math.Max(0, done + running - 1));
            bool last = Lap >= LapsToWin;
            if (last ? done == 0 && running > 0 && FrontAt < Map.Length : running > cuts && FrontAt < Map.Length) return;

            // Slowest apes get cut.
            int left = done;
            for (int i = 0; i < Apes.Count; i++)
            {
                Ape a = Apes[i];
                if (a.Out || a.Finished) continue;
                int place = done + running--; Send(NoteKind.Cut, a, place); CutOff(a, place);
            }
            last |= left <= 1; Send(NoteKind.Lap, null, last ? 1 : 0); LapOver(last);
        }

        private void CutOff(Ape a, int place)
        {
            if (a.Out || a.Finished) return;
            a.Place = place; Say(EvKind.Cut, a.Head, a.Id);
            if (a.Alive) Die(a, Cause.Cut, M.Up * 3f); else a.Out = true;
        }

        private void LapOver(bool end)
        {
            if (Me.Out) { Over = true; OverCause = Me.LastHurt; }
            else if (end) { Won = Me.Finished; Over = true; }
            if (!end) { Lap++; Intermission = 3.2f; }
        }

        private void StartLap()
        {
            for (int g = 1; g < Map.GroupChunk.Count; g++) World.SetGone(g, false);
            Array.Clear(_crumble, 0, _crumble.Length);
            Front = 0; FrontAt = -1; _lapClock = 0; _placed = 0;
            for (int i = 0; i < Apes.Count; i++)
            {
                Ape a = Apes[i];
                if (a.Out) continue;
                if (a.Far) { a.Finished = false; if (Missing(a)) a.Out = true; continue; }
                a.Finished = false; a.Alive = true; a.LeftArm = a.RightArm = true; a.Hp = Mods.Hp; a.Stamina = Mods.Stamina; a.Chunk = 0; a.Distance = 0; a.Bleed = 0; a.Falling = false;
                if (a.Motor != null) Place(a, Gate(a), Map.SpawnYaw);
                else { a.Stop = 0; a.HopT = 1; a.Wait = Rng.Range(0, 0.6f); a.HopFrom = Route.At(0, Time); a.Head = a.HopFrom + M.Up * 0.8f; }
                a.Safe = 2f;
            }
            Countdown = 3f;
        }

        private void StepHunt()
        {
            int left = 0, safe = 0, dead = 0;
            for (int i = 0; i < Apes.Count; i++)
            {
                if (Apes[i].IsBeast) continue;
                if (Apes[i].Finished) safe++; else if (Apes[i].Out || !Apes[i].Alive) dead++; else left++;
            }
            // The beast coming back from a fall is not out.
            for (int i = 0; i < Apes.Count; i++) if (Apes[i].IsBeast && Apes[i].Out) Apes[i].Out = false;
            bool mine = !Me.IsBeast && (Me.Finished || Me.Out);
            // The beast walked out. That counts as getting away from it.
            foreach (Ape a in Apes) if (a.IsBeast && Missing(a) && !mine) { Won = Me.Alive; Over = true; return; }
            if (left > 0 && Timer > 0 && !mine) return;
            if (Me.IsBeast) Won = dead > safe + left;
            else Won = Me.Finished;
            OverCause = Me.LastHurt;
            Over = true;
        }
    }
}
