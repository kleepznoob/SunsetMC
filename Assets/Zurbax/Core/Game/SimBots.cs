using System;
using System.Numerics;

namespace Zurbax.Core
{
    public sealed partial class Sim
    {
        public static readonly string[] BotNames = { "bananabandit", "mop", "GREG", "tinyfists", "ooga.exe", "sockpuppet", "vineboom", "pickle_ape", "no arms joe", "zoomer", "crunch", "lil dent", "MOSSY", "spud", "hangtime", "wetfur" };

        public Ape AddBot(string name, int fur, int hat, int level, float skill, int outfit = 0)
        {
            var a = new Ape { Id = Apes.Count, Name = name, Fur = fur, Hat = hat, Outfit = outfit, Level = level, IsBot = true, Class = (ApeClass)Rng.Int(3), Net = (ulong)(1 + _bots++) };
            a.Speed = M.Lerp(2.7f, 5.8f, skill); a.Clumsy = M.Lerp(0.05f, 0.012f, skill);
            Apes.Add(a);
            a.Stop = 0; a.HopT = 1; a.Wait = Rng.Range(0f, 0.7f);
            Vector3 p = Route.Stops.Count > 0 ? Route.At(0, Time) : Map.Spawn;
            a.Head = p + M.Up * 0.8f; a.HopFrom = p;
            return a;
        }

        private int _bots;

        public Ape AddDummy(Vector3 feet, float yaw)
        {
            var a = new Ape { Id = Apes.Count, Name = "PRACTICE APE", Fur = 6, IsBot = true, IsDummy = true, Hp = 1e6f };
            a.Look = M.Rotate(M.Yaw(yaw), M.Forward); a.Head = feet + M.Up * 0.95f; a.HopFrom = feet;
            Apes.Add(a);
            return a;
        }

        /// <summary>Puts a bot down somewhere in a room.</summary>
        public void Drop(Ape a, Vector3 feet)
        {
            a.HopFrom = a.HopTo = feet; a.HopT = 1; a.Leap = 0; a.Head = feet + M.Up * 0.8f; a.Goal = -1; a.Wait = Rng.Range(0, 3f); a.Moved++;
            a.Stop = Route.Nearest(feet + M.Up * 0.2f, Time);
            a.Look = M.Rotate(M.Yaw(Rng.Range(0, 360)), M.Forward);
        }

        private static float Lane(Ape a) => ((a.Id * 37) % 5 - 2) * 0.28f;

        private Vector3 StopFor(Ape a, int i)
        {
            Vector3 p = Route.At(i, Time), n = Route.At(i + 1, Time) - p;
            Vector3 f = M.Norm(M.Flat(n), M.Forward);
            return p + new Vector3(f.Z, 0, -f.X) * Lane(a);
        }

        private void StepBot(Ape a, float dt, bool live)
        {
            Vector3 before = a.Head;
            if (a.IsDummy) { PoseDummy(a); return; }
            if (!a.Alive || a.Finished || a.Out) return;
            if (a.Frozen) { a.Vel = Vector3.Zero; return; }
            if (Safe) { Loiter(a, dt); a.Vel = (a.Head - before) / dt; return; }
            if (Mode == Mode.Monster) { StepPrey(a, dt, live); a.Vel = (a.Head - before) / dt; return; }
            if (!live || a.LateStart > 0) { Pose(a, StopFor(a, a.Stop), StopFor(a, a.Stop), 1, 0); return; }

            if (a.Falling)
            {
                a.FallVel.Y -= 9.81f * dt; a.Head += a.FallVel * dt; a.Vel = a.FallVel;
                a.HandL = a.Head + new Vector3(-0.4f, 0.5f + 0.1f * M.Sin((float)Time * 20), 0.1f); a.HandR = a.Head + new Vector3(0.4f, 0.5f - 0.1f * M.Sin((float)Time * 20), 0.1f);
                if (a.Head.Y < Map.WaterY + 0.3f) { a.Falling = false; Splash(a); a.Wait = 1.2f; }
                return;
            }
            if (a.HeldBy != -1 || a.Stun > 0)
            {
                a.HandL = a.Head + new Vector3(-0.4f, 0.3f * M.Sin((float)Time * 18), 0.2f); a.HandR = a.Head + new Vector3(0.4f, 0.3f * M.Sin((float)Time * 17), 0.2f);
                if (a.HeldBy != -1) { if (!a.LeftArm) a.HandL = a.Head; if (a.HeldLeft) a.HandL = a.HeldAt; else a.HandR = a.HeldAt; if (Rng.Chance(dt * 0.35f)) Free(a); }
                a.Vel = Vector3.Zero;
                return;
            }
            if (a.IsBeast) { StepBeast(a, dt); a.Vel = (a.Head - before) / dt; return; }
            Hop(a, dt, false);
            a.Vel = (a.Head - before) / dt;
        }

        private void Hop(Ape a, float dt, bool back)
        {
            if (a.HopT >= 1f)
            {
                Vector3 here = StopFor(a, a.Stop);
                Pose(a, here, here, 1, 0);
                a.Wait -= dt;
                if (a.Wait > 0) return;
                int next = back ? a.Stop - 1 : a.Stop + 1;
                if (next < 0) return;
                if (next >= Route.Stops.Count) { if (!a.IsBeast) Finish(a); return; }
                while (Route.Stops[next].Ring >= 0 && next < Route.Stops.Count - 1 && next > 0) next += back ? -1 : 1;
                Vector3 goal = StopFor(a, next);
                float d = (goal - here).Length(), pace = a.Speed * (a.Arms < 2 ? 0.6f : 1f) * (a.Sticky > 0 ? 0.6f : 1f);
                // Wait for a lift that is out of reach.
                if (Route.Stops[next].Rides >= 0 && goal.Y - here.Y > 2.6f) { a.Wait = 0.1f; return; }
                a.HopFrom = here; a.Stop = next; a.HopT = 0; a.HopTime = Math.Max(0.32f, d / (d > 8f ? 12f : pace));
                a.Look = M.Norm(M.Flat(goal - here), a.Look);
                bool gap = d > 2.4f && !World.SphereCast(Vector3.Lerp(here, goal, 0.5f) + M.Up * 0.8f, Vector3.Lerp(here, goal, 0.5f) + M.Down * 1.2f, 0.1f, out _);
                if (gap && !a.IsBeast && Rng.Chance(a.Clumsy)) a.HoldTime = -1; else a.HoldTime = 0;
                return;
            }
            a.HopT += dt / a.HopTime;
            Vector3 to = StopFor(a, a.Stop), at = Vector3.Lerp(a.HopFrom, to, M.Clamp01(a.HopT));
            float span = (to - a.HopFrom).Length(), arc = (0.25f + 0.09f * Math.Min(span, 12f)) * 4f * a.HopT * (1 - a.HopT);
            Pose(a, a.HopFrom, to, M.Clamp01(a.HopT), Math.Max(0, arc));
            a.Head = at + M.Up * (0.8f + Math.Max(0, arc));
            if (a.HoldTime < 0 && a.HopT > 0.55f)
            {
                a.HoldTime = 0; a.Falling = true; a.FallVel = (to - a.HopFrom) / a.HopTime * 0.5f; a.FallVel.Y = 0;
                return;
            }
            if (a.HopT >= 1f)
            {
                a.Wait = Rng.Range(0.02f, 0.12f) + (Rng.Chance(0.05f) ? 0.5f : 0f);
                a.Chunk = Math.Max(a.Chunk, Route.Stops[a.Stop].Chunk);
                int ground = Route.Stops[a.Stop].Rides >= 0 ? -1 : GroupUnder(to);
                if (ground > 0) Rattle(ground);
            }
        }

        private int GroupUnder(Vector3 p)
        {
            if (!World.SphereCast(p + M.Up * 0.4f, p + M.Down * 0.4f, 0.1f, out Hit h)) return 0;
            Shape s = World.ShapeAt(h.Shape);
            return s.Mat == Mat.Crumble ? s.Group : 0;
        }

        /// <summary>Head and hands for a gallop: both fists stay planted while the body swings through.</summary>
        private static void Pose(Ape a, Vector3 from, Vector3 to, float t, float arc)
        {
            Vector3 f = M.Norm(M.Flat(a.Look), M.Forward), side = new Vector3(f.Z, 0, -f.X);
            float s = t * t * (3 - 2 * t), lift = 0.55f * 4f * s * (1 - s);
            if (t >= 1f) a.Head = to + M.Up * 0.8f;
            Vector3 hand = Vector3.Lerp(from, to, s) + f * 0.22f + M.Up * (0.05f + lift + arc);
            // Arms are only so long, so hands never leave the body behind.
            Vector3 l = hand - side * 0.27f - a.Head, r = hand + side * 0.27f - a.Head;
            a.HandL = a.Head + M.ClampMag(l, 0.98f); a.HandR = a.Head + M.ClampMag(r, 0.98f);
        }

        private void PoseDummy(Ape a)
        {
            float w = 0.03f * M.Sin((float)Time * 1.4f);
            if (a.StretchL < 0.01f) a.HandL = a.Shoulder(true) + new Vector3(0, -0.42f + w, 0) + a.Look * 0.12f;
            if (a.StretchR < 0.01f) a.HandR = a.Shoulder(false) + new Vector3(0, -0.42f - w, 0) + a.Look * 0.12f;
            if (a.Arms < 2 && a.Alive && a.Bleed <= 0) { a.LeftArm = a.RightArm = true; Say(EvKind.Regrow, a.Head, a.Id); }
        }

        private Nav _nav;
        public Nav Nav => _nav ?? (_nav = new Nav(World, Route));

        /// <summary>Bots in the lobby hop between the spots people actually stand around, and take the way round.</summary>
        private void Loiter(Ape a, float dt)
        {
            if (Route.Stops.Count == 0) return;
            if (a.Falling)
            {
                a.FallVel.Y -= 9.81f * dt; a.Head += a.FallVel * dt;
                a.HandL = a.Head + new Vector3(-0.35f, 0.6f, 0); a.HandR = a.Head + new Vector3(0.35f, 0.6f, 0);
                if (a.Head.Y < -9f) { a.Alive = false; a.Out = true; }
                return;
            }
            bool open = World.IsGone(Map.Hatch);
            if (open)
            {
                Vector3 over = a.HopFrom - Map.HatchAt;
                if (a.HopT >= 1f && Math.Abs(over.X) < Map.HatchHalf && Math.Abs(over.Z) < Map.HatchHalf) { a.Falling = true; a.FallVel = Vector3.Zero; return; }
            }
            KeepOff(a, dt);
            if (a.HopT >= 1f)
            {
                Pose(a, a.HopFrom, a.HopFrom, 1, 0);
                HighFive(a);
                a.Wait -= dt;
                if (a.Wait > 0) return;
                if (open && Math.Abs(a.HopFrom.Y - Map.HatchAt.Y) < 0.3f && M.FlatDist(a.HopFrom, Map.HatchAt) < 5.5f && !World.SphereCast(a.Head, Map.HatchAt + M.Up * Nav.HeadHeight, 0.25f, out _)) { Set(a, a.HopFrom + M.ClampMag(M.Flat(Map.HatchAt - a.HopFrom), 1.7f)); return; }
                if (a.Goal < 0 || (Route.Stops[a.Goal].Pos - a.HopFrom).Length() < (M.Flat(Route.Stops[a.Goal].Pos - Me.Head).Length() < Room ? Room * 2 : 0.5f))
                {
                    if (a.Goal >= 0 && !a.Rested) { a.Rested = true; a.Wait = Rng.Range(1.5f, 6f); if (a.FaceNext.HasValue) a.Look = M.Norm(M.Flat(a.FaceNext.Value - a.Head), a.Look); return; }
                    a.Rested = false; a.FaceNext = null; a.Goal = Rng.Int(Route.Stops.Count);
                }
                // Somebody may have shoved it away from its stop.
                if ((Route.Stops[a.Stop].Pos - a.HopFrom).Length() > 1.4f) a.Stop = Route.Nearest(a.HopFrom + M.Up * 0.2f, Time);
                int next = a.Stop == a.Goal ? a.Goal : Nav.Toward(a.Stop, a.Goal);
                if (next < 0) { a.Goal = -1; a.Wait = 0.5f; return; }
                Vector3 at = Route.Stops[next].Pos;
                if (next != a.Stop && Nav.IsLeap(a.Stop, next))
                {
                    a.Stop = next; a.HopTo = at; a.HopT = 0; a.Look = M.Norm(M.Flat(at - a.HopFrom), a.Look);
                    Nav.Arc(a.HopFrom, at, out a.Leap, out a.HopTime);
                    return;
                }
                Vector3 d = at - a.HopFrom; float len = d.Length();
                if (len <= 1.7f) a.Stop = next;
                Set(a, a.HopFrom + M.ClampMag(d, 1.7f));
                return;
            }
            a.HopT += dt / a.HopTime;
            float t = M.Clamp01(a.HopT), flat = M.Lerp(a.HopFrom.Y, a.HopTo.Y, t), arc = a.Leap > 0 ? Nav.On(a.HopFrom, a.HopTo, a.Leap, a.HopTime, t).Y - flat : 0.3f * 4 * t * (1 - t);
            a.Head = Vector3.Lerp(a.HopFrom, a.HopTo, t) + M.Up * (Nav.HeadHeight + arc);
            Pose(a, a.HopFrom, a.HopTo, t, arc);
            if (t >= 1) { a.HopFrom = a.HopTo; a.Wait = a.Leap > 0 ? 0.18f : 0.05f; a.Leap = 0; }
        }

        private static void Set(Ape a, Vector3 to) { a.Look = M.Norm(M.Flat(to - a.HopFrom), a.Look); a.HopTo = to; a.HopT = 0; a.HopTime = 0.42f; a.Leap = 0; }

        private const float Room = 1.2f;

        /// <summary>Bots give you room, and each other a little: nobody likes an ape standing inside their face.</summary>
        private void KeepOff(Ape a, float dt)
        {
            if (a.Leap > 0) return;
            // The player comes last, so nobody else gets to push them back into your face.
            for (int i = Apes.Count - 1; i >= 0; i--)
            {
                Ape o = Apes[i];
                if (o == a || !o.Alive || o.IsBeast || o.IsBot && o.Id > a.Id || Math.Abs(o.Head.Y - a.Head.Y) > 1.6f) continue;
                Vector3 d = M.Flat(a.Head - o.Head); float len = d.Length(), room = o.IsBot ? Room * 0.7f : Room;
                if (len >= room) continue;
                Vector3 dir = len > 0.05f ? d / len : M.Rotate(Quaternion.CreateFromAxisAngle(M.Up, a.Id * 2.1f), M.Forward), step = dir * Math.Min(room - len, dt * 4f);
                if (Blocked(a, dir)) { dir = new Vector3(dir.Z, 0, -dir.X); if (Blocked(a, dir)) { dir = -dir; if (Blocked(a, dir)) continue; } step = dir * (dt * 4f); }
                // Not if that means standing on the player instead.
                if (o.IsBot && M.Flat(a.Head + step - Me.Head).Length() < Math.Min(Room, M.Flat(a.Head - Me.Head).Length())) continue;
                a.HopFrom += step; a.HopTo += step; a.Head += step;
            }
        }

        /// <summary>A wall that way, or nothing to stand on.</summary>
        private bool Blocked(Ape a, Vector3 dir)
        {
            if (World.SphereCast(a.Head, a.Head + dir * 0.3f, 0.25f, out _)) return true;
            Vector3 p = a.HopFrom + dir * 0.4f, q = a.HopTo + dir * 0.4f;
            return !World.SphereCast(p + M.Up * 0.5f, p + M.Down * 0.5f, 0.1f, out _) || !World.SphereCast(q + M.Up * 0.5f, q + M.Down * 0.5f, 0.1f, out _);
        }

        /// <summary>Sends a lobby bot to a place and has it face something, like the vote wall.</summary>
        public void SendBot(Ape a, Vector3 at, Vector3 face)
        {
            a.Goal = Route.Nearest(at, Time); a.Rested = false; a.FaceNext = face; a.Wait = 0;
        }

        /// <summary>A bot that is standing about puts a hand up when you come close and look at it. Slap it.</summary>
        private void HighFive(Ape a)
        {
            if (a.Five > 0) return;
            Ape o = Me; if (Online) foreach (Ape p in Apes) if (!p.IsBot && p.Alive && (p.Head - a.Head).Length() < (o.Head - a.Head).Length()) o = p;
            Vector3 d = o.Head - a.Head; float len = M.Flat(d).Length();
            if (!o.Alive || len > 1.7f || Math.Abs(d.Y) > 0.7f || Vector3.Dot(M.Norm(M.Flat(o.Look), M.Forward), M.Norm(M.Flat(-d), M.Forward)) < 0.6f) return;
            a.Look = M.Norm(M.Flat(d), a.Look); a.Wait = Math.Max(a.Wait, 0.5f);
            a.HandR = a.Head + new Vector3(a.Look.Z, 0, -a.Look.X) * 0.26f + a.Look * 0.34f + M.Up * 0.16f; if (o != Me) return;
            for (int h = 0; h < 2; h++)
            {
                if (h == 0 ? !Me.LeftArm : !Me.RightArm) continue;
                Vector3 hand = h == 0 ? Me.HandL : Me.HandR;
                if ((hand - a.HandR).Length() > 0.24f || _handVel[h].Length() < 0.9f) continue;
                a.Five = 2.5f; _punchWait = 0.5f; Me.Fives++;
                Say(EvKind.Clap, (hand + a.HandR) * 0.5f, a.Id, h, M.Clamp01(_handVel[h].Length() / 5f));
                return;
            }
        }

        // ---------------------------------------------------------------- the beast, when a bot plays it

        private void StepBeast(Ape b, float dt)
        {
            b.Cool -= dt;
            Ape prey = null; float bd = 1e9f;
            for (int i = 0; i < Apes.Count; i++)
            {
                Ape o = Apes[i];
                if (o == b || !o.Alive || o.Finished || o.Out) continue;
                float d = (o.Head - b.Head).Length();
                if (d < bd) { bd = d; prey = o; }
            }
            if (prey == null) return;
            Ape v = null; foreach (Ape o in Apes) if (o.HeldBy == -2 - b.Id && o.Alive) v = o;
            if (v != null)
            {
                b.Look = M.Norm(M.Flat(v.Head - b.Head), b.Look);
                b.HandL = v.HeldLeft ? v.HandL : v.Chest; b.HandR = v.HeldLeft ? v.Chest : v.HandR;
                return;
            }
            b.Prey = -1;
            if (bd < 4.2f && b.Cool <= 0)
            {
                // Close enough to leap straight at them.
                Vector3 d = prey.Head - b.Head;
                b.Look = M.Norm(M.Flat(d), b.Look);
                b.Head += M.Norm(d, M.Forward) * Math.Min(d.Length(), 7.2f * dt);
                b.HandL = b.Head + b.Look * 0.7f + new Vector3(-b.Look.Z, 0, b.Look.X) * 0.25f; b.HandR = b.Head + b.Look * 0.7f - new Vector3(-b.Look.Z, 0, b.Look.X) * 0.25f;
                b.HoldTime += dt;
                if (d.Length() < 0.95f)
                {
                    if (prey.Far) { if (prey.Safe <= 0) { Grabbed(prey, -2 - b.Id, prey.LeftArm, prey.Head); b.Cool = 0.7f; } }
                    else if (prey.Parry > 0) { Parried(prey); b.Stun = 2.2f; b.Cool = 3f; }
                    else if (prey.Safe <= 0) { Grabbed(prey, -2 - b.Id, prey.LeftArm, b.Head + b.Look * 0.55f); b.Prey = prey.Id; }
                }
                if (b.HoldTime > 2.2f) { b.HoldTime = 0; b.Cool = 1.6f; }
                b.HopT = 1; b.Stop = Route.Nearest(b.Head + M.Down * 0.8f, Time); b.HopFrom = Route.At(b.Stop, Time); b.Wait = 0;
                return;
            }
            b.HoldTime = 0;
            Hop(b, dt, prey.Distance < Route.Stops[b.Stop].Along - 2f);
        }
    }
}
