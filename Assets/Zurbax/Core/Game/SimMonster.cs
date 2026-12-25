using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>Something broken that the apes want running again. Every one they fix takes time off the monster's clock.</summary>
    public sealed class Machine
    {
        /// <summary>Where it stands, and where you stand to work on it.</summary>
        public Vector3 Pos, Front;
        /// <summary>From 0 to 1.</summary>
        public float Done;
        /// <summary>How many apes have their hands in it right now.</summary>
        public int Crew;
        public bool Fixed => Done >= 1;
        public int Stop;
        internal float Clank;
    }

    /// <summary>
    /// Be the monster. You against seven apes in an arena. They fix machines to run your clock down, run when they see you,
    /// and win if anybody is alive when it hits zero. You win by getting all of them. Every kill buys you time.
    /// </summary>
    public sealed partial class Sim
    {
        public const int Prey = 7;
        public const float HuntTime = 150f, FixTime = 26f, FixCut = 15f, KillGain = 8f, LastTime = 40f, GateTime = 5f;
        private const float Sight = 13f, Smell = 3.5f, AtWork = 1.7f;

        public readonly List<Machine> Machines = new List<Machine>();
        public int Kills { get; internal set; }
        /// <summary>Only one of them is left. It gets everything back and a clock of its own.</summary>
        public bool LastApe { get; private set; }

        /// <summary>Who plays the monster. Online that may be somebody else.</summary>
        public Ape Boss { get { if (_boss == null || !_boss.IsBeast) { _boss = Me; foreach (Ape a in Apes) if (a.IsBeast) _boss = a; } return _boss; } }
        private Ape _boss;
        private bool Buried => Boss == Me ? Digging > 0 : Boss.Under;

        /// <summary>Makes somebody the monster and spreads the apes out, away from the gate.</summary>
        public void StartMonster(Foe kind, Ape boss = null)
        {
            boss = boss ?? Me;
            // A stepping stone that ended up somewhere nobody can walk to would only get an ape stuck.
            int door = Route.Nearest(Map.Spawn, Time); Nav all = Nav; var keep = new List<Route.Stop>(); for (int i = 0; i < Route.Stops.Count; i++) if (all.Joined(door, i)) keep.Add(Route.Stops[i]);
            if (keep.Count < Route.Stops.Count) { Route.Stops.Clear(); Route.Stops.AddRange(keep); _nav = null; for (int i = 1; i < Apes.Count; i++) Apes[i].Stop = 0; }
            boss.IsBeast = true; boss.Monster = (int)kind; boss.Hat = boss.Outfit = 0; boss.LateStart = GateTime; Timer = TimeLimit = HuntTime;
            foreach (Spot s in Map.Spots) if (s.Kind == SpotKind.Machine) { Vector3 at = s.Pos + s.Dir * s.Size; Machines.Add(new Machine { Pos = s.Pos, Front = at, Stop = Route.Nearest(at + M.Up * 0.2f, Time) }); }
            int gate = Route.Nearest(Map.Spawn, Time); var far = new List<int>();
            for (int i = 0; i < Route.Stops.Count; i++) if (Nav.Joined(gate, i) && Nav.Cost(gate, i) > 14f) far.Add(i);
            // Everybody goes through them in the same order, so no two start in the same place.
            var prey = new List<Ape>(Apes); prey.Remove(boss); if (Online) prey.Sort((a, b) => a.Net.CompareTo(b.Net)); var rng = Online ? new Rng(_seed) : Rng;
            foreach (Ape a in prey)
            {
                if (far.Count == 0) break;
                int k = rng.Int(far.Count); Vector3 at = Route.Stops[far[k]].Pos; float wait = rng.Range(0, 0.8f); far.RemoveAt(k); if (a.Far) continue;
                if (a.Motor != null) Place(a, at + M.Up * 0.1f, M.YawOf(M.Norm(M.Flat(Map.Spawn - at), M.Forward))); else { Drop(a, at); a.Wait = wait; }
            }
        }

        private void StepMonster(float dt)
        {
            for (int i = 0; i < Machines.Count; i++)
            {
                Machine m = Machines[i]; if (!Keeper) { m.Crew = 0; continue; }
                // Real players work too: standing at it is enough.
                foreach (Ape a in Apes) if (!a.IsBot && !a.IsBeast && a.Alive && a.Stun <= 0 && M.FlatDist(a.Head, m.Front) < AtWork && Math.Abs(a.Head.Y - m.Front.Y - 0.6f) < 1.2f) m.Crew++;
                if (m.Crew == 0 || m.Fixed) { m.Crew = 0; continue; }
                m.Done += dt * (0.5f + 0.5f * m.Crew) / FixTime; m.Crew = 0; m.Clank -= dt;
                if (m.Fixed) { m.Done = 1; Timer = Math.Max(Timer - FixCut, 4f); Say(EvKind.Fixed, m.Pos, -1, i); }
                else if (m.Clank <= 0) { m.Clank = Rng.Range(0.5f, 0.9f); Say(EvKind.Clank, m.Pos, -1, i, m.Done); }
            }
            StepPowers(dt);
            int left = 0; foreach (Ape a in Apes) if (!a.IsBeast && a.Alive) left++;
            if (left == 1 && !LastApe && Kills > 0 && Keeper) StartLast();
            if (!Me.IsBeast && Me.Out) { Over = true; OverCause = Me.LastHurt; return; }
            if ((left > 0 || Kills == 0 && Clock < 5f) && Timer > 0 && !Missing(Boss)) return;
            Won = Me.IsBeast ? left == 0 : Me.Alive; Over = true;
        }

        private void StartLast()
        {
            Ape last = null; foreach (Ape a in Apes) if (!a.IsBeast && a.Alive) last = a;
            LastApe = true; Timer = LastTime; if (last == null) return;
            if (!last.Far) Mend(last); Say(EvKind.LastApe, last.Head, last.Id);
            // Nobody is told about this one either.
            if (Boss.Monster == (int)Foe.Corrupt) LightsOut();
        }

        // ---------------------------------------------------------------- the apes

        /// <summary>What an ape does when there is a monster about: work, or run.</summary>
        private void StepPrey(Ape a, float dt, bool live)
        {
            if (!live) { Pose(a, a.HopFrom, a.HopFrom, 1, 0); return; }
            a.Cool -= dt; a.Fear -= dt;
            if (a.Stun > 0)
            {
                float w = (float)Time * 17; a.HandL = a.Head + new Vector3(-0.4f, 0.3f * M.Sin(w), 0.2f); a.HandR = a.Head + new Vector3(0.4f, 0.3f * M.Sin(w + 2), 0.2f);
                if (!InHand(a) && _reached != a.Id && a.Grasp < 0) Flop(a, dt);
                return;
            }
            float d = (a.Head - Boss.Head).Length();
            if (!Buried && Boss.LateStart <= 0 && (d < Smell || d < Sight && !World.SphereCast(a.Head, Boss.Head, 0.1f, out _))) { if (a.Fear <= 0) a.Yell = Math.Max(a.Yell, 0.35f); a.Fear = 2.2f; }
            bool scared = a.Fear > 0;
            // Nobody can sprint for ever.
            if (scared && !a.Tired) { a.Stamina -= 34f * dt; if (a.Stamina < 4f) a.Tired = true; } else if (a.Stamina > 55f) a.Tired = false;
            if (scared && d < 2.8f && a.Cool <= 0) Dodge(a);
            KeepOff(a, dt);

            if (a.HopT < 1)
            {
                a.HopT += dt / a.HopTime; float t = M.Clamp01(a.HopT), flat = M.Lerp(a.HopFrom.Y, a.HopTo.Y, t), arc = a.Leap > 0 ? Nav.On(a.HopFrom, a.HopTo, a.Leap, a.HopTime, t).Y - flat : 0.3f * 4 * t * (1 - t);
                a.Head = Vector3.Lerp(a.HopFrom, a.HopTo, t) + M.Up * (Nav.HeadHeight + arc); Pose(a, a.HopFrom, a.HopTo, t, arc);
                if (t < 1) return;
                a.HopFrom = a.HopTo; a.Leap = 0; a.Wait = scared ? 0 : 0.03f;
            }
            Pose(a, a.HopFrom, a.HopFrom, 1, 0);
            a.Wait -= dt; if (a.Wait > 0) return;
            if ((Route.Stops[a.Stop].Pos - a.HopFrom).Length() > 1.4f) a.Stop = Route.Nearest(a.HopFrom + M.Up * 0.2f, Time);

            if (scared) { if (a.Goal < 0 || a.Goal == a.Stop || a.Job >= 0 || Toward(a, a.Goal)) a.Goal = Escape(a); a.Job = -1; }
            else if (Doctor(a, dt)) return;
            else
            {
                if (a.Job < 0 || Machines[a.Job].Fixed) a.Job = NextJob(a);
                if (a.Job >= 0)
                {
                    Machine m = Machines[a.Job]; a.Goal = m.Stop;
                    if (M.FlatDist(a.HopFrom, m.Front) < AtWork && Math.Abs(a.HopFrom.Y - m.Front.Y) < 0.8f) { Work(a, m); return; }
                }
                // Nothing left to fix: find a quiet corner and stay there.
                else if (a.Goal < 0 || a.Goal == a.Stop) { a.Goal = Escape(a); if (a.Goal == a.Stop) { a.Wait = Rng.Range(0.6f, 1.6f); return; } }
            }
            Walk(a);
        }

        private float Pace(Ape a) => (2.7f + a.Speed * 0.33f) * (a.Arms < 2 ? 0.86f : 1f) * (a.Sticky > 0 ? 0.45f : 1f) * (a.Fear <= 0 ? 1f : a.Tired ? 0.92f : 1.28f) * (a.Rush > 0 ? 1.45f : a.Float > 0 ? 1.25f : 1f) * (LastApe ? 1.08f : 1f);

        private void Walk(Ape a)
        {
            int next = a.Stop == a.Goal ? a.Goal : Nav.Toward(a.Stop, a.Goal); if (next < 0) { a.Goal = -1; a.Wait = 0.3f; return; }
            Vector3 at = Route.Stops[next].Pos, d = at - a.HopFrom; float len = d.Length();
            if (next != a.Stop && Nav.IsLeap(a.Stop, next)) { a.Stop = next; a.HopTo = at; a.HopT = 0; a.Look = M.Norm(M.Flat(d), a.Look); Nav.Arc(a.HopFrom, at, out a.Leap, out a.HopTime); return; }
            if (len <= 1.7f) a.Stop = next;
            if (len < 0.05f) { if (a.Stop == a.Goal) a.Wait = 0.1f; return; }
            Set(a, a.HopFrom + M.ClampMag(d, 1.7f)); a.HopTime = Math.Max(0.16f, Math.Min(len, 1.7f) / Pace(a));
        }

        private float FromMe(int stop) => (Route.Stops[stop].Pos + M.Up * 0.6f - Boss.Head).Length();

        /// <summary>True when the next step of the way there is a step closer to the monster.</summary>
        private bool Toward(Ape a, int goal) { int n = Nav.Toward(a.Stop, goal); return n < 0 || FromMe(n) < Math.Min(6f, FromMe(a.Stop)); }

        /// <summary>The place that is far from the monster by foot, not far from here, and does not lead past it.</summary>
        private int Escape(Ape a)
        {
            int me = Route.Nearest(Boss.Head + M.Down * 0.5f, Time), best = a.Stop; float most = -1e9f;
            for (int j = 0; j < Route.Stops.Count; j++)
            {
                if (!Nav.Joined(a.Stop, j)) continue;
                float mine = Nav.Cost(a.Stop, j), its = Nav.Joined(me, j) ? Nav.Cost(me, j) : 40f, s = Math.Min(its, 34f) - 0.4f * mine + Rng.Range(0, 4f);
                if (j != a.Stop && Toward(a, j)) s -= 14f; if (its < mine) s -= 8f;
                if (s > most) { most = s; best = j; }
            }
            return best;
        }

        private int NextJob(Ape a)
        {
            int best = -1; float least = 1e9f;
            for (int i = 0; i < Machines.Count; i++)
            {
                Machine m = Machines[i]; if (m.Fixed || !Nav.Joined(a.Stop, m.Stop)) continue;
                float c = Nav.Cost(a.Stop, m.Stop) - m.Done * 8f + ((m.Front - Boss.Head).Length() < 9f ? 30f : 0); for (int k = 1; k < Apes.Count; k++) if (k != a.Id && Apes[k].Alive && Apes[k].Job == i) c += 13f;
                if (c < least) { least = c; best = i; }
            }
            return best;
        }

        private void Work(Ape a, Machine m)
        {
            m.Crew++; a.Look = M.Norm(M.Flat(m.Pos - a.Head), a.Look); Vector3 side = new Vector3(a.Look.Z, 0, -a.Look.X); float w = (float)Time * 9 + a.Id * 2;
            Vector3 at = a.Head + a.Look * 0.55f + M.Down * 0.15f; a.HandL = at - side * (0.2f + 0.05f * M.Sin(w)) + M.Up * (0.12f * M.Sin(w)); a.HandR = at + side * (0.2f + 0.05f * M.Cos(w)) - M.Up * (0.12f * M.Sin(w * 1.3f));
        }

        /// <summary>Floaters put arms back on. It takes a while, and somebody who holds still.</summary>
        private bool Doctor(Ape a, float dt)
        {
            if (a.Class != ApeClass.Floater) return false;
            Ape hurt = null; float near = 9f;
            for (int i = 1; i < Apes.Count; i++) { Ape o = Apes[i]; float d = (o.Head - a.Head).Length(); if (o != a && o.Alive && o.Arms < 2 && o.Fear <= 0 && o.HopT >= 1 && d < near && Nav.Joined(a.Stop, o.Stop)) { near = d; hurt = o; } }
            if (hurt == null) return false;
            if (near > 1.7f) { a.Goal = hurt.Stop; a.Job = -1; if (a.Goal == a.Stop) return false; Walk(a); return true; }
            a.Look = M.Norm(M.Flat(hurt.Head - a.Head), a.Look); a.HandL = a.HandR = Vector3.Lerp(a.Head, hurt.Shoulder(!hurt.LeftArm), 0.6f); hurt.Patch += dt; hurt.Wait = Math.Max(hurt.Wait, 0.1f);
            if (hurt.Patch < 3.5f) return true;
            hurt.Patch = 0; hurt.LeftArm = hurt.RightArm = true; hurt.Bleed = 0; hurt.Hp = Math.Min(Mods.Hp, hurt.Hp + 35f); Say(EvKind.Regrow, hurt.Head, hurt.Id); return true;
        }

        /// <summary>The one trick each class has when you are nearly on top of it.</summary>
        private void Dodge(Ape a)
        {
            a.Cool = 11f;
            switch (a.Class)
            {
                case ApeClass.Rusher: a.Rush = 2.2f; break;
                case ApeClass.Floater: a.Float = 2.6f; break;
                // Grab it now and you are the one seeing stars. Wait for it to come down.
                default: a.Parry = 0.7f; break;
            }
            Say(EvKind.Dive, a.Head, a.Id, 0, 1, a.Look);
        }

        private bool InHand(Ape a) { for (int h = 0; h < 2; h++) if (_grip[h].Kind == Hold.Limb && _grip[h].Id == a.Id) return true; return false; }

        /// <summary>Knocked over: down to the floor from wherever it was.</summary>
        private void Flop(Ape a, float dt)
        {
            if (!World.SphereCast(a.Head, a.Head + M.Down * 9f, 0.2f, out Hit h)) return;
            float floor = h.Center.Y - 0.2f; a.Head.Y = Math.Max(floor + 0.5f, a.Head.Y - 6f * dt); a.HopFrom = a.HopTo = new Vector3(a.Head.X, floor, a.Head.Z); a.HopT = 1; a.Leap = 0; a.Goal = a.Job = -1;
        }

        /// <summary>The monster sees stars: it drops what it holds, and for a moment it is slow and has no power.</summary>
        private void Daze()
        {
            Me.Stun = 1.7f; _reached = 0; Say(EvKind.FoeStun, Me.Head, 0);
            for (int h = 0; h < 2; h++) if (_grip[h].Kind == Hold.Limb) _grip[h].Kind = Hold.None;
        }
    }
}
