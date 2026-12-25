using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Other real players in the same room. Everybody runs the whole room, and everybody is the judge of their own ape:
    /// what hits you is decided where your hands are, so lag never costs you an arm. Apes played elsewhere are only
    /// shown here. One player, the keeper, also runs the bots, the clock and the laps; an enemy is run by whoever it is
    /// after. If the keeper leaves, the next one simply carries on from what everybody can see.
    /// </summary>
    public sealed partial class Sim
    {
        public bool Online;
        public bool Keeper { get; private set; } = true;
        public ulong Self;
        /// <summary>What the others have to be told.</summary>
        public readonly List<Note> Notes = new List<Note>();
        /// <summary>Holds the countdown until everybody is here.</summary>
        public bool Waiting;
        private const float Reachable = 3.6f;
        /// <summary>No real player loses an arm quicker than this. That is the time to dive out of it.</summary>
        private const float MinGrip = 0.8f;

        private static readonly bool[] Loud = MakeLoud();
        private static bool[] MakeLoud()
        {
            var b = new bool[256];
            foreach (EvKind k in new[] { EvKind.Parry, EvKind.Dive, EvKind.Super, EvKind.Launch, EvKind.Land, EvKind.Bounce, EvKind.Ring, EvKind.Beacon, EvKind.Aim, EvKind.Goo, EvKind.Splat, EvKind.WormUp, EvKind.Grabbed, EvKind.Freed, EvKind.Hurt, EvKind.Respawn, EvKind.Grab, EvKind.Throw, EvKind.Recycle, EvKind.Splash, EvKind.Volt, EvKind.Dig, EvKind.Roll, EvKind.Eat, EvKind.Steal, EvKind.Pull, EvKind.Alarm, EvKind.Rewind, EvKind.Scrape, EvKind.Power, EvKind.Regrow, EvKind.Dunk, EvKind.Clap }) b[(int)k] = true;
            return b;
        }

        private void Tell(in Ev e)
        {
            if (!Online || e.Ape < 0 || e.Ape >= Apes.Count || !Loud[(int)e.Kind] || e.Kind == EvKind.Land && e.Power < 0.15f) return;
            Ape a = Apes[e.Ape]; if (a.Far || a.Net == 0) return;
            Send(NoteKind.Heard, a, (int)e.Kind, e.Arg, e.Pos, e.Dir, e.Power);
        }

        private void Send(NoteKind k, Ape who, int a = 0, int b = 0, Vector3 p = default, Vector3 v = default, float f = 0)
        { if (Online) Notes.Add(new Note { Kind = k, Who = who == null ? 0 : who.Net, A = a, B = b, P = p, V = v, F = f }); }

        public Ape ByNet(ulong who) { if (who != 0) for (int i = 0; i < Apes.Count; i++) if (Apes[i].Net == who) return Apes[i]; return null; }

        // ---------------------------------------------------------------- who is who

        /// <summary>Puts somebody who plays on another machine into the room. Nobody sees them before they say where they are.</summary>
        public Ape AddFar(ulong who, in Card card)
        {
            Ape a = ByNet(who); if (a != null) return a;
            a = new Ape { Id = Apes.Count, Net = who, Far = true, Hp = Mods.Hp, Stamina = Mods.Stamina, Way = new Puppet(), Alive = false, Out = true }; card.Wear(a);
            a.Head = Map.Spawn + M.Up * 0.9f; a.HandL = a.Shoulder(true) + M.Down * 0.4f; a.HandR = a.Shoulder(false) + M.Down * 0.4f; Hide(a);
            Apes.Add(a); return a;
        }

        /// <summary>Real players start next to each other, not inside each other.</summary>
        public Vector3 Gate(Ape a)
        {
            if (!Online) return Map.Spawn;
            int n = (int)(a.Net % 5); if (!Safe) { n = 0; foreach (Ape o in Apes) if (!o.IsBot && o.Net < a.Net) n++; }
            Vector3 at = Map.Spawn + M.Rotate(M.Yaw(Map.SpawnYaw), M.Right) * (new[] { 0f, 0.9f, -0.9f, 1.8f, -1.8f }[n % 5]) + M.Up * 0.02f;
            bool free = !World.SphereCast(Map.Spawn + M.Up * 0.8f, at + M.Up * 0.8f, 0.3f, out _) && World.SphereCast(at + M.Up * 0.8f, at + M.Down * 0.6f, 0.2f, out _); return free ? at : Map.Spawn;
        }

        private static void Hide(Ape a) { a.Way.Known = false; a.Way.K = 1; a.Way.HeadA = a.Way.HeadB = a.Head; a.Way.LookA = a.Way.LookB = a.Look; a.Way.LeftA = a.Way.LeftB = a.HandL - a.Head; a.Way.RightA = a.Way.RightB = a.HandR - a.Head; a.Way.Vel = Vector3.Zero; }

        /// <summary>They went somewhere else, or were cut off.</summary>
        public void Gone(Ape a)
        {
            if (!a.Far || a.IsBot) return;
            if (Safe && a.Alive && !a.Out) Say(EvKind.Pop, a.Head, a.Id);
            a.Left = true; LetGo(a, 0); LetGo(a, 1); a.Way.L = a.Way.R = default; a.Way.Reach = 0; Hide(a);
            if (!a.Finished) a.Out = true; a.Alive = false; a.HeldBy = -1;
        }

        /// <summary>Left, or never came.</summary>
        private bool Missing(Ape a) => a.Far && !a.IsBot && (a.Left || !a.Shown && Clock > 5f);

        /// <summary>Makes this machine the one that runs the bots and the clock, or no longer.</summary>
        public void Lead(bool on)
        {
            if (Keeper == on) return; Keeper = on;
            for (int i = 1; i < Apes.Count; i++)
            {
                Ape a = Apes[i]; if (!a.IsBot || a.IsDummy) continue;
                bool never = a.Way == null || !a.Way.Known; a.Far = !on;
                if (!on) { if (a.Way == null) a.Way = new Puppet(); Hide(a); a.Out = true; a.Alive = false; continue; }
                a.HeldBy = -1; a.Prey = a.Goal = a.Job = -1; a.Falling = false; a.HopT = 1; a.Leap = 0; a.Wait = 0.3f; a.Moved++;
                if (never) { a.Out = false; a.Alive = true; continue; }
                a.HopFrom = a.HopTo = a.Head + M.Down * 0.8f; a.Stop = Route.Nearest(a.Head + M.Down * 0.6f, Time);
            }
        }

        /// <summary>Bots in the lobby make room for people, and come back when those leave.</summary>
        public void Crowd(int want)
        {
            for (int i = 1; i < Apes.Count; i++)
            {
                Ape a = Apes[i]; if (!a.IsBot || a.IsDummy || a.Far || a.Falling) continue;
                bool stay = (int)a.Net <= want; if (stay == !a.Out) continue;
                if (stay) { a.Out = false; a.Alive = true; a.Hp = Mods.Hp; a.LeftArm = a.RightArm = true; Drop(a, Route.At(Rng.Int(Route.Stops.Count), Time)); }
                else { Say(EvKind.Pop, a.Head, a.Id); a.Out = true; a.Alive = false; }
            }
        }

        // ---------------------------------------------------------------- showing an ape that is played elsewhere

        public Pose PoseOf(Ape a, int vote)
        {
            bool me = a == Me; Ape by = a.HeldBy <= -2 ? Apes[-2 - a.HeldBy] : a.Grasp >= 0 ? Apes[a.Grasp] : null;
            return new Pose
            {
                Alive = a.Alive, LeftArm = a.LeftArm, RightArm = a.RightArm, Finished = a.Finished, Out = a.Out, HeldLeft = a.HeldLeft, Under = me && Digging > 0, How = a.How, Head = a.Head, Vel = a.Vel, Look = M.Norm(a.Look, M.Forward), HandL = M.ClampMag(a.HandL - a.Head, 2.4f), HandR = M.ClampMag(a.HandR - a.Head, 2.4f),
                Hp = a.Hp, Moved = a.Moved & 255, Hurt = a.LastHurt, Place = a.Place, Rips = Math.Min(255, a.Rips), Vote = vote, Distance = a.Distance, Safe = a.Safe, Parry = a.Parry, Stun = a.Stun, Sticky = a.Sticky, Rush = a.Rush, Float = a.Float, Volt = a.Volt,
                StretchL = a.StretchL, StretchR = a.StretchR, StretchHead = a.StretchHead, StretchBody = a.StretchBody, Talk = a.Talk, Round = a.TalkRound, Soak = a.Soak,
                HeldBy = by == null ? 0 : by.Net, HeldFoe = a.HeldBy >= 0 ? a.HeldBy : -1, Reach = me && _reached > 0 ? Apes[_reached].Net : 0, L = me ? InHand(0) : default, R = me ? InHand(1) : default
            };
        }

        private Grasp InHand(int h)
        {
            Grip g = _grip[h]; var r = new Grasp { Kind = g.Kind, Id = g.Id, Limb = g.Limb };
            if (g.Kind == Hold.Gib) { if (g.Id < 0 || g.Id >= Gibs.Count) return default; Gib b = Gibs[g.Id]; r.Part = b.Part; r.Fur = b.Fur; r.Hat = b.Hat; r.Outfit = b.Outfit; }
            if (g.Kind == Hold.Limb) { Ape v = Apes[g.Id]; if (v.Net == 0) return default; r.Who = v.Net; r.Stretch = g.Limb == 0 ? v.StretchL : g.Limb == 1 ? v.StretchR : g.Limb == 2 ? v.StretchHead : v.StretchBody; }
            return r;
        }

        /// <summary>The newest word on an ape that is not ours. "gap" is how long there is between two of these.</summary>
        public void Show(Ape a, in Pose p, float gap)
        {
            if (!a.Far) return;
            Puppet w = a.Way; bool fresh = !w.Known, jump = fresh || p.Moved != w.Moved || (p.Head - a.Head).Length() > 5f;
            if (jump) { a.Head = p.Head; a.HandL = p.Head + p.HandL; a.HandR = p.Head + p.HandR; a.Look = p.Look; a.Moved++; }
            w.HeadA = a.Head; w.LeftA = a.HandL - a.Head; w.RightA = a.HandR - a.Head; w.LookA = a.Look; w.HeadB = p.Head; w.LeftB = p.HandL; w.RightB = p.HandR; w.LookB = p.Look; w.Vel = p.Alive && !p.Finished ? p.Vel : Vector3.Zero;
            w.K = 0; w.Age = w.Quiet = 0; w.Span = M.Clamp(gap * 1.15f, 0.03f, 0.3f); w.Known = true; a.Left = false; w.Moved = p.Moved; w.L = p.L; w.R = p.R; w.Reach = p.Reach;
            a.Vel = p.Vel; a.Hp = p.Hp; a.Safe = p.Safe; a.Parry = p.Parry; a.Stun = p.Stun; a.Sticky = p.Sticky; a.Rush = p.Rush; a.Float = p.Float; a.Volt = p.Volt; a.Talk = p.Talk; a.TalkRound = p.Round; a.Soak = p.Soak; a.Distance = p.Distance; a.Rips = p.Rips; a.Under = p.Under; a.LastHurt = p.Hurt;
            bool l = Pulled(a, 0), r = Pulled(a, 1), h = Pulled(a, 2), b = Pulled(a, 3); if (!l) a.StretchL = p.StretchL; if (!r) a.StretchR = p.StretchR; if (!h) a.StretchHead = p.StretchHead; if (!b) a.StretchBody = p.StretchBody;
            Ape by = ByNet(p.HeldBy); a.HeldBy = p.HeldFoe >= 0 ? p.HeldFoe : by != null ? -2 - by.Id : -1; a.HeldLeft = p.HeldLeft;

            // What it has lost since we last heard of it.
            if (!fresh && a.Alive && !a.Out)
            {
                Vector3 push = M.ClampMag(p.Vel, 8f);
                if (p.Alive) { if (a.LeftArm && !p.LeftArm) Lost(a, 0, p.Hurt, push); if (a.RightArm && !p.RightArm) Lost(a, 1, p.Hurt, push); }
                else Lost(a, p.How == 1 ? 2 : p.How == 2 ? 3 : 4, p.Hurt, push);
            }
            a.Alive = p.Alive; a.LeftArm = p.LeftArm; a.RightArm = p.RightArm; a.Out = p.Out || a.Out && !fresh && !Safe && !a.IsBeast;
            if (p.Finished && !a.Finished) { a.Place = p.Place; _placed = Math.Max(_placed, a.Place); a.FinishTime = Clock; if (!fresh) Say(EvKind.Finish, a.Head, a.Id, a.Place); }
            a.Finished = p.Finished;
        }

        private bool Pulled(Ape v, int limb) { for (int h = 0; h < 2; h++) if (_grip[h].Kind == Hold.Limb && _grip[h].Id == v.Id && _grip[h].Limb == limb) return true; return false; }

        /// <summary>A far ape came apart. If that was us, we are left holding the piece.</summary>
        private void Lost(Ape a, int limb, Cause cause, Vector3 push)
        {
            int first = Gibs.Count, hand = -1; for (int h = 0; h < 2; h++) if (_grip[h].Kind == Hold.Limb && _grip[h].Id == a.Id && _grip[h].Limb == limb) hand = h;
            bool mine = hand >= 0 && cause == Cause.Beast; if (mine) push = _handVel[hand] * 0.6f; if (mine || Me.IsBeast && Mode == Mode.Monster) Me.Rips++;
            if (limb < 2) { TearArm(a, limb == 0, cause, push); if (mine) Take(hand); return; }
            if (limb == 2) Say(EvKind.RipHead, a.Head, a.Id, 0, 1, push);
            Fall(a, cause, push, limb == 3); if (mine) Pieces(a, limb, hand, first);
        }

        private void StepFar(Ape a, float dt)
        {
            Puppet w = a.Way; w.Age += dt; w.Quiet += dt; w.K = Math.Min(1, w.K + dt / w.Span);
            a.Head = Vector3.Lerp(w.HeadA, w.HeadB + w.Vel * Math.Min(w.Age, 0.12f), w.K);
            a.HandL = a.Head + Vector3.Lerp(w.LeftA, w.LeftB, w.K); a.HandR = a.Head + Vector3.Lerp(w.RightA, w.RightB, w.K); a.Look = M.Norm(Vector3.Lerp(w.LookA, w.LookB, w.K), a.Look);
            float D(float t) => t > 0 ? t - dt : 0;
            a.Safe = D(a.Safe); a.Parry = D(a.Parry); a.Stun = D(a.Stun); a.Sticky = D(a.Sticky); a.Rush = D(a.Rush); a.Float = D(a.Float); a.Volt = D(a.Volt); a.Yell = D(a.Yell); if (Countdown <= 0) a.LateStart = D(a.LateStart);
            if (a.IsBot) return;
            Carry(a, 0, w.L, a.HandL, (w.LeftB - w.LeftA) / w.Span); Carry(a, 1, w.R, a.HandR, (w.RightB - w.RightA) / w.Span);
        }

        /// <summary>What a far ape has in a hand goes where the hand goes.</summary>
        private void Carry(Ape a, int h, in Grasp g, Vector3 hand, Vector3 speed)
        {
            int code = 2 + a.Id * 2 + h;
            if (g.Kind != Hold.Gib || !a.Alive) LetGo(a, h, speed);
            else
            {
                Gib held = null, near = null; float best = 1.4f;
                foreach (Gib b in Gibs) { if (b.HeldBy == code) held = b; else if (b.HeldBy < 0 && b.Part == g.Part && (b.Pos - hand).Length() < best) { best = (b.Pos - hand).Length(); near = b; } }
                if (held != null && held.Part != g.Part) { LetGo(a, h, speed); held = null; }
                if (held == null) { held = near; if (held == null) Gibs.Add(held = new Gib { Part = g.Part, Fur = g.Fur, Hat = g.Hat, Outfit = g.Outfit, Pos = hand }); held.HeldBy = code; held.Shot = false; held.Thrown = 0; }
            }
            if (g.Kind != Hold.Bomb || !a.Alive) { for (int i = 0; i < Blasts.Length; i++) if (Blasts[i].HeldBy == code) { Blasts[i].HeldBy = -1; Blasts[i].Loose = true; Blasts[i].Vel = a.Vel + speed; } return; }
            int s = Slot(a.Net, g.Id); if (s < 0) { s = Empty(); if (s < 0) return; Blasts[s] = new Blast { Lit = true, Fuse = 1.8f, From = a.Net, FromId = g.Id }; }
            for (int k = 0; k < 2; k++) if (_grip[k].Kind == Hold.Bomb && _grip[k].Id == s) _grip[k].Kind = Hold.None;
            ref Blast t = ref Blasts[s]; if (t.Gone) return; t.Far = true; t.HeldBy = code; t.Pos = hand; t.By = 0; if (!t.Lit) { t.Lit = true; t.Fuse = 1.8f; }
        }

        private void LetGo(Ape a, int h, Vector3 speed = default)
        {
            int code = 2 + a.Id * 2 + h;
            for (int i = 0; i < Gibs.Count; i++) if (Gibs[i].HeldBy == code) { Gib g = Gibs[i]; g.HeldBy = -1; g.Vel = a.Vel + speed * 1.3f; g.Spin = new Vector3(8, 3, 1); g.Life = M.Clamp(g.Life, 10f, 25f); }
        }

        private int Empty() { for (int i = Map.Spots.Count; i < Blasts.Length; i++) if (Blasts[i].Gone) return i; return -1; }

        /// <summary>Our number for a bomb that somebody else told us about, or -1.</summary>
        private int Slot(ulong from, int id)
        {
            if (id >= 0 && id < Map.Spots.Count) return id;
            for (int i = Map.Spots.Count; i < Blasts.Length; i++) if (!Blasts[i].Gone && Blasts[i].Far && Blasts[i].From == from && Blasts[i].FromId == id) return i;
            return -1;
        }

        // ---------------------------------------------------------------- being held by somebody real

        /// <summary>For an ape that is ours: does a beast that is not ours have hold of it?</summary>
        private void StepGrasp(Ape a, float dt)
        {
            if (a.Shook > 0) a.Shook -= dt; if (a.Nudge > 0) a.Nudge -= dt;
            Ape by = null; Vector3 hand = default; int limb = 0; bool reach = false; float pull = 0;
            if (a.Net != 0 && a.Shook <= 0)
                for (int i = 0; i < Apes.Count && by == null; i++)
                {
                    Ape b = Apes[i]; if (!b.Far || !b.IsBeast || !b.Alive || b.Stun > 0 || b.Way.Quiet > 0.6f) continue;
                    if (b.Way.Reach == a.Net) { by = b; reach = true; }
                    for (int h = 0; h < 2; h++) { Grasp g = h == 0 ? b.Way.L : b.Way.R; if (g.Kind != Hold.Limb || g.Who != a.Net) continue; by = b; reach = false; limb = g.Limb; pull = g.Stretch; hand = h == 0 ? b.HandL : b.HandR; }
                }
            if (by != null && (by.Head - a.Head).Length() > (reach ? ReachFar + 4f : Reachable)) by = null;
            if (by == null) { if (a.Grasp < 0) return; a.Grasp = -1; if (a.Hooked) a.Stun = 1.3f; else a.Safe = Math.Max(a.Safe, 0.25f); Say(EvKind.Freed, a.Head, a.Id); return; }
            if (a.Grasp < 0)
            {
                if (a.Safe > 0) return;
                if (a.Parry > 0) { Parried(a); a.Shook = 1.5f; Send(NoteKind.Daze, by); return; }
                a.Grasp = by.Id; a.GraspFor = 0; Say(EvKind.Grabbed, reach ? a.Chest : hand, a.Id, -2 - by.Id);
            }
            if (a.HeldBy != -1) a.HeldBy = -1; a.Hooked = reach; a.GraspFor += dt; if (a.GraspFor > 3.2f) { SlipAway(a); return; }
            // A player who is held can still dive out of it.
            if (a.Motor == null) a.Stun = Math.Max(a.Stun, reach ? 0.5f : 0.25f); Vector3 d;
            if (reach) d = M.ClampMag(by.Head + M.Norm(M.Flat(by.Look), M.Forward) * 0.85f + M.Down * 0.05f - a.Head, 14f * dt);
            else
            {
                if (limb == 0) a.StretchL = pull; else if (limb == 1) a.StretchR = pull; else if (limb == 2) a.StretchHead = pull; else a.StretchBody = pull;
                d = hand - Anchor(a, limb); float len = d.Length(), slack = limb < 2 ? 0.75f : 0.45f; d = len > slack ? d / len * (len - slack) * Math.Min(1, dt * 12f) : Vector3.Zero;
            }
            if (a.Motor != null) { a.Motor.Shift(d); a.Motor.Velocity *= Math.Max(0, 1 - 6f * dt); a.Head = a.Motor.Head; } else { a.Head += d; a.HopFrom += d; a.HopTo += d; }
        }

        /// <summary>Out of its hands, for the price of a dive.</summary>
        private void SlipAway(Ape a) { Send(NoteKind.Slip, Apes[a.Grasp], 0, 0, a.Head); a.Grasp = -1; a.Stun = 0; a.Shook = 1.2f; a.Safe = Math.Max(a.Safe, 1.2f); Say(EvKind.Freed, a.Head, a.Id); }

        // ---------------------------------------------------------------- enemies that hunt somebody else

        public bool Mine(Enemy e) => !Online || e.Owner == Self;
        private float _deal;

        /// <summary>The keeper sees to it that every enemy has somebody to hunt, and that nobody gets all of them.</summary>
        private void DealFoes(float dt)
        {
            for (int i = 0; i < Enemies.Count; i++) Enemies[i].Since += dt;
            if (!Keeper || (_deal -= dt) > 0) return; _deal = 0.25f;
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i]; if (e.Gone) continue;
                Ape now = ByNet(e.Owner); bool lost = now == null || !Hunted(now), bored = e.Late ? e.Since > 3f : e.Since > 10f && e.State == FoeState.Drift && e.Stun <= 0;
                if (!lost && !bored) continue;
                Ape best = null; float least = 1e9f;
                for (int k = 0; k < Apes.Count; k++)
                {
                    Ape a = Apes[k]; if (!Hunted(a)) continue;
                    float s = (a.Head - e.Pos).Length(); if (!e.Late) { for (int j = 0; j < Enemies.Count; j++) if (j != i && !Enemies[j].Gone && Enemies[j].Owner == a.Net) s += 40f; if (a == now) s += 25f; }
                    if (s < least) { least = s; best = a; }
                }
                if (best == null) continue;
                e.Since = 0; Belong(e, best.Net);
            }
        }

        private static bool Hunted(Ape a) => !a.IsBot && a.Alive && !a.Finished && !a.Out && !a.IsBeast && (!a.Far || a.Way.Quiet < 1.5f);

        private void Belong(Enemy e, ulong who)
        {
            if (e.Owner == who) return;
            e.Owner = who; e.From = e.To = e.Pos; e.K = 1; e.Since = 0;
            if (who == Self && e.State == FoeState.Drift) { e.Next = Math.Max(e.Next, 1.5f); e.Spot = Vector3.Zero; }
        }

        private void StepPuppet(Enemy e, float dt)
        {
            e.T += dt; e.Hush -= dt; e.Age += dt; if (e.Stun > 0) e.Stun -= dt; if (e.Away > 0) { e.Away = Math.Max(0.01f, e.Away - dt); return; }
            e.K = Math.Min(1, e.K + dt / 0.075f); e.Pos = Vector3.Lerp(e.From, e.To + e.Vel * Math.Min(e.Age, 0.15f), e.K);
            if (e.Rings != null) Follow(e);
        }

        /// <summary>How the enemies are doing that are after us.</summary>
        public void WriteFoes(Pack p)
        {
            int n = 0; foreach (Enemy e in Enemies) if (!e.Gone && Mine(e)) n++; p.Byte(n);
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i]; if (e.Gone || !Mine(e)) continue;
                p.Byte(i); p.Spot(e.Pos); p.Near(e.Vel, 60); p.Near(e.Aim, 1.01f); p.Byte((int)e.State); p.Byte(e.Trick); p.Byte(Math.Min(255, e.Shots)); p.Near(Math.Min(e.T, 39f), 40); p.Part(e.Stun, 8); p.Part(e.Away, 8); p.Float(e.Lap);
            }
        }

        public void ReadFoes(Pack p, ulong from)
        {
            int n = p.Byte();
            for (int k = 0; k < n && !p.Bad; k++)
            {
                int i = p.Byte(); Vector3 at = p.Spot(), vel = p.NearSpot(60), aim = p.NearSpot(1.01f); int state = p.Byte(), trick = p.Byte(), shots = p.Byte(); float t = p.Near(40), stun = p.Part(8), away = p.Part(8), lap = p.Float();
                if (p.Bad || i >= Enemies.Count || state > (int)FoeState.Hold) continue;
                Enemy e = Enemies[i]; if (e.Owner != from || e.Owner == Self || e.Gone || e.Hush > 0 && stun <= 0) continue;
                if (stun > 0 && e.Stun <= 0) Say(EvKind.FoeStun, e.Pos, -1, (int)e.Kind);
                bool back = e.Away > 0 && away <= 0; e.From = back || (at - e.Pos).Length() > 12f ? at : e.Pos; e.To = at; e.K = 0; e.Age = 0; e.Vel = vel; e.Aim = aim; e.State = (FoeState)state; e.Trick = trick; e.Shots = shots; e.T = t; e.Stun = stun; e.Away = away; e.Lap = lap;
            }
        }

        // ---------------------------------------------------------------- what only one of us decides

        public void WriteWorld(Pack p)
        {
            p.Float((float)(Time % 1e6)); p.Float(Countdown); p.Float(Math.Min(Timer, 1e6f)); p.Float(Clock); p.Byte(Lap); p.Float(_lapClock); p.Near(Intermission, 10); p.Byte(LastApe ? 1 : 0);
            p.Byte(Machines.Count); foreach (Machine m in Machines) p.Part(m.Done, 1);
            p.Byte(Enemies.Count); foreach (Enemy e in Enemies) p.Long(e.Owner);
        }

        /// <summary>False when it makes no sense.</summary>
        public bool ReadWorld(Pack p)
        {
            float time = p.Float(), down = p.Float(), timer = p.Float(), clock = p.Float(); int lap = p.Byte(); float laps = p.Float(), rest = p.Near(10); bool last = p.Byte() == 1;
            int n = p.Byte(); var done = new float[Math.Min(n, 32)]; for (int i = 0; i < done.Length; i++) done[i] = p.Part(1);
            int foes = p.Byte(); var owners = new ulong[Math.Min(foes, 64)]; for (int i = 0; i < owners.Length; i++) owners[i] = p.Long();
            if (p.Bad || n > 32 || foes > 64) return false;
            // A lift that jumps would shake off whoever stands on it, so small differences are made up slowly.
            double late = time - Time % 1e6; if (Math.Abs(late) > 0.8) Time += late; else Time += late * 0.12;
            if (!Safe)
            {
                if (Math.Abs(down - Countdown) > 0.2f && (Countdown > 0 || down > 0.4f)) Countdown = Math.Max(0.01f, down);
                if (timer < 9e5f && Math.Abs(timer - Timer) > 0.3f) Timer = timer; if (Math.Abs(clock - Clock) > 0.3f) Clock = clock;
                if (lap == Lap && Math.Abs(laps - _lapClock) > 0.4f) _lapClock = laps; if (rest > 0 && Intermission > 0) Intermission = rest;
            }
            for (int i = 0; i < done.Length && i < Machines.Count; i++)
            {
                Machine m = Machines[i]; if (m.Fixed) continue; bool busy = done[i] > m.Done; m.Done = Math.Max(m.Done, done[i]);
                if (m.Fixed) Say(EvKind.Fixed, m.Pos, -1, i); else if (busy && (m.Clank -= 0.1f) <= 0) { m.Clank = Rng.Range(0.5f, 0.9f); Say(EvKind.Clank, m.Pos, -1, i, m.Done); }
            }
            if (last && !LastApe) StartLast();
            for (int i = 0; i < owners.Length && i < Enemies.Count; i++) if (owners[i] != 0) Belong(Enemies[i], owners[i]);
            return true;
        }

        // ---------------------------------------------------------------- what the others tell us

        /// <summary>Something another player says happened. "lead" is true when it comes from the keeper.</summary>
        public void Hear(in Note n, Ape from, bool lead)
        {
            if (from == null || !from.Far) return;
            Ape who = ByNet(n.Who); bool ours = who != null && !who.Far, theirs = who == from || lead && who != null && who.IsBot && who.Far;
            void Show(EvKind k, int ape, int arg, float power, Vector3 at, Vector3 dir) => Events.Add(new Ev { Kind = k, Pos = at, Dir = dir, Ape = ape, Arg = arg, Power = power, Far = true });
            switch (n.Kind)
            {
                case NoteKind.Heard:
                    if (!theirs || n.A < 0 || n.A > 255 || !Loud[n.A]) return;
                    if ((EvKind)n.A == EvKind.Clap && Keeper) for (int i = 1; i < Apes.Count; i++) if (Apes[i].IsBot && (Apes[i].HandR - n.P).Length() < 0.5f) Apes[i].Five = 2.5f;
                    if ((EvKind)n.A == EvKind.Hurt) who.Yell = 0.7f;
                    if ((EvKind)n.A == EvKind.Regrow) for (int i = Gibs.Count - 1; i >= 0; i--) if (Gibs[i].HeldBy == 2 + who.Id * 2 || Gibs[i].HeldBy == 3 + who.Id * 2) Gibs.RemoveAt(i);
                    Show((EvKind)n.A, who.Id, n.B, n.F, n.P, n.V); return;
                case NoteKind.Rip:
                    if (!ours || !from.IsBeast || n.A > 3 || !who.Alive || who.Finished || who.Shook > 0 || who.Safe > 0 && who.Grasp != from.Id || !Close(from, who, Reachable) || !who.IsBot && who.GraspFor < MinGrip * Mods.SocketTime) return;
                    who.Grasp = -1; Tear(who, n.A, M.ClampMag(n.V, 10f)); if (who.Alive) who.Shook = 0.3f; return;
                case NoteKind.Shove:
                    if (who == null || who == from || !Close(from, who, 2.8f)) return;
                    Show(EvKind.Shove, who.Id, n.B, M.Clamp01(n.F), n.P, n.V); if (!ours || who.Nudge > 0) return;
                    who.Nudge = who.IsBeast ? 1.6f : 0.35f; if (who.HeldBy == -2 - from.Id) Free(who);
                    if (who.Motor == null) { who.Stun = who.IsBeast ? 1.1f : Mode == Mode.Monster ? 0.9f : 0.5f; who.Look = M.Norm(M.Flat(from.Head - who.Head), M.Forward); return; }
                    who.Stun = Math.Max(who.Stun, who.IsBeast ? 0.8f : 0.25f); who.Motor.Kick(who.Motor.Velocity * 0.5f + M.Norm(M.Flat(n.V), Vector3.Zero) * (1.5f + 2.5f * M.Clamp01(n.F)) + M.Up * 1.2f); return;
                case NoteKind.Grab:
                    Ape b = ByNet((ulong)Math.Max(0, n.A)); if (!lead || !ours || b == null || !b.IsBeast || !Close(b, who, Reachable) || who.Safe > 0) return;
                    if (who.Parry > 0) { Parried(who); Send(NoteKind.Daze, b); } else Grabbed(who, -2 - b.Id, who.LeftArm, b.Head + b.Look * 0.55f); return;
                case NoteKind.Daze:
                    if (!ours || !who.IsBeast || !Close(from, who, ReachFar + 5f)) return;
                    if (who == Me) Daze(); else { who.Stun = 2.2f; who.Cool = 3f; who.Prey = -1; Say(EvKind.FoeStun, who.Head, who.Id); } return;
                case NoteKind.Slip:
                    if (!ours || !who.IsBeast) return;
                    if (who != Me) { who.Prey = -1; who.Cool = 2f; return; }
                    for (int h = 0; h < 2; h++) if (_grip[h].Kind == Hold.Limb && _grip[h].Id == from.Id) _grip[h].Kind = Hold.None; if (_reached == from.Id) _reached = 0; return;
                case NoteKind.Fuse:
                    if (n.A < 0 || n.A >= Map.Spots.Count || Blasts[n.A].Gone || Blasts[n.A].Lit) return;
                    Blasts[n.A].Lit = true; Blasts[n.A].Far = true; Blasts[n.A].Fuse = M.Clamp(n.F, 0, 3); Show(EvKind.Fuse, -1, n.A, 1, Blasts[n.A].Pos, default); return;
                case NoteKind.Toss:
                    if (!Near(from, n.P)) return; int s = Slot(from.Net, n.A);
                    if (s < 0) s = Empty();
                    if (s < 0 || s < Map.Spots.Count && Blasts[s].Gone) return;
                    Blasts[s] = new Blast { Pos = n.P, Vel = n.V, Fuse = M.Clamp(n.F, 0, 3), Lit = true, Loose = true, HeldBy = -1, By = n.B, Far = true, From = from.Net, FromId = n.A }; Show(EvKind.Toss, -1, s, 1, n.P, default); return;
                case NoteKind.Took:
                    int t = n.Who == Self ? n.A : Slot(n.Who, n.A); if (t >= Map.Spots.Count && t < Blasts.Length) { Blasts[t].Gone = true; DropBomb(t); } return;
                case NoteKind.Boom:
                    if (!Near(from, n.P) || n.B > (int)Cause.Boxy) return; int k = n.A < 0 ? -1 : Slot(from.Net, n.A); if (k >= 0) { if (Blasts[k].Gone) return; Blasts[k].Gone = true; DropBomb(k); }
                    Boom(n.P, (Cause)n.B, -1, true); return;
                case NoteKind.Shot:
                    int mine = n.A >> 1; bool toast = (n.A & 1) != 0; if (!Near(from, n.P) || Shots.Count > 60) return;
                    if (mine > 0 ? !from.IsBeast || from.Monster != mine - 1 : !Hunts(from.Net, toast ? Foe.Toasty : Foe.Marsh)) return;
                    Shots.Add(new Shot { Pos = n.P, Vel = n.V, Life = M.Clamp(n.F, 0, 4), Toast = toast, Mine = (byte)mine, By = from.Id }); return;
                case NoteKind.Stun:
                    if (n.A < 0 || n.A >= Enemies.Count) return; if (Mine(Enemies[n.A])) Stunned(n.A); return;
                case NoteKind.Torn:
                    if (n.A >= 0 && n.A < Enemies.Count && !Enemies[n.A].Gone && Enemies[n.A].Stun > 0) TornApart(n.A, from); return;
                case NoteKind.Alarm: if (n.A >= 0 && n.A < Enemies.Count && Enemies[n.A].Owner == from.Net) Ring(n.A, n.P); return;
                case NoteKind.Flash: if (n.A >= 0 && n.A < Enemies.Count && Enemies[n.A].Owner == from.Net) { Blinded(n.P, null); Show(EvKind.Flash, -1, 0, 1, n.P, default); } return;
                case NoteKind.Bowl: if (from.IsBeast && Close(from, n.P, 6f)) { Show(EvKind.Dig, from.Id, 1, 1, n.P, default); Bowl(n.P, 2.9f, Cause.Shreddy); } return;
                case NoteKind.Rattle: Shake(n.A); return;
                case NoteKind.Cut: if (lead && Mode == Mode.LastLap && who != null) CutOff(who, n.A); return;
                case NoteKind.Lap: if (lead && Mode == Mode.LastLap && Intermission <= 0) LapOver(n.A == 1); return;
            }
        }

        private static bool Close(Ape a, Ape b, float far) => (a.Head - b.Head).Length() < far;
        private static bool Close(Ape a, Vector3 p, float far) => (a.Head - p).Length() < far;
        /// <summary>Nobody makes things happen at the other end of the map.</summary>
        private static bool Near(Ape a, Vector3 p) => (a.Head - p).Length() < 45f;
        private bool Hunts(ulong who, Foe kind) { foreach (Enemy e in Enemies) if (e.Kind == kind && e.Owner == who) return true; return false; }
        private void DropBomb(int id) { for (int k = 0; k < 2; k++) if (_grip[k].Kind == Hold.Bomb && _grip[k].Id == id) _grip[k].Kind = Hold.None; }
    }
}
