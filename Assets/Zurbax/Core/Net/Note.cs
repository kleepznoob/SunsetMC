using System.Numerics;

namespace Zurbax.Core
{
    public enum NoteKind : byte { Heard, Rip, Shove, Grab, Daze, Slip, Fuse, Toss, Took, Boom, Shot, Stun, Torn, Alarm, Flash, Bowl, Rattle, Cut, Lap, Curse, Count }

    /// <summary>One thing that happened, told to everybody in the same place. What the fields mean depends on the kind.</summary>
    public struct Note
    {
        public NoteKind Kind;
        /// <summary>Which ape it is about.</summary>
        public ulong Who;
        public int A, B;
        public Vector3 P, V;
        public float F;
        /// <summary>Sounds may get lost. Everything else may not.</summary>
        public bool Sure => Kind != NoteKind.Heard;
        public const int Size = 38;

        public void Write(Pack p) { p.Byte((int)Kind); p.Long(Who); p.Short(A); p.Byte(B); p.Spot(P); p.Near(V, 60); p.Near(F, 40); }

        public static bool Read(Pack p, out Note n)
        {
            n = new Note { Kind = (NoteKind)p.Byte(), Who = p.Long(), A = p.Short(), B = p.Byte(), P = p.Spot(), V = p.NearSpot(60), F = p.Near(40) };
            if (n.Kind >= NoteKind.Count) p.Bad = true;
            return !p.Bad;
        }
    }

    /// <summary>What is in somebody's hand.</summary>
    public struct Grasp
    {
        public Sim.Hold Kind;
        /// <summary>For a limb: whose, which and how far it is pulled. For a bomb: which one. For a part: what it looks like.</summary>
        public ulong Who; public int Id, Limb, Fur, Hat, Outfit; public float Stretch; public Part Part;
    }

    /// <summary>How one ape stands, as sent twenty times a second.</summary>
    public struct Pose
    {
        public bool Alive, LeftArm, RightArm, Finished, Out, HeldLeft, Under;
        public Vector3 Head, Vel, Look, HandL, HandR;
        public float Hp, Safe, Parry, Stun, Sticky, Rush, Float, Volt, StretchL, StretchR, StretchHead, StretchBody, Talk, Round, Soak, Distance;
        public int How, Moved, Place, Rips, Vote, HeldFoe;
        public ulong HeldBy, Reach;
        public Cause Hurt;
        public Grasp L, R;

        public void Write(Pack p)
        {
            bool hands = L.Kind != Sim.Hold.None || R.Kind != Sim.Hold.None;
            p.Short((Alive ? 1 : 0) | (LeftArm ? 2 : 0) | (RightArm ? 4 : 0) | (Finished ? 8 : 0) | (Out ? 16 : 0) | (HeldLeft ? 32 : 0) | (Under ? 64 : 0) | How << 7 | (HeldBy != 0 ? 512 : 0) | (HeldFoe >= 0 ? 1024 : 0) | (hands ? 2048 : 0) | (Reach != 0 ? 4096 : 0));
            p.Spot(Head); p.Near(Vel, 60); p.Near(Look, 1.01f); p.Near(HandL, 3); p.Near(HandR, 3); p.Byte((int)M.Clamp(Hp, 0, 255)); p.Byte(Moved); p.Byte((int)Hurt); p.Byte(Place); p.Byte(Rips); p.Byte(Vote + 1); p.Float(Distance);
            p.Part(Safe, 5); p.Part(Parry, 5); p.Part(Stun, 5); p.Part(Sticky, 5); p.Part(Rush, 5); p.Part(Float, 5); p.Part(Volt, 5); p.Part(StretchL, 1); p.Part(StretchR, 1); p.Part(StretchHead, 1); p.Part(StretchBody, 1); p.Part(Talk, 1); p.Part(Round, 1); p.Part(Soak, 1);
            if (HeldBy != 0) p.Long(HeldBy); if (HeldFoe >= 0) p.Byte(HeldFoe); if (Reach != 0) p.Long(Reach);
            if (hands) { Put(p, L); Put(p, R); }
        }

        private static void Put(Pack p, in Grasp g)
        {
            p.Byte((int)g.Kind);
            if (g.Kind == Sim.Hold.Gib) { p.Byte((int)g.Part); p.Byte(g.Fur); p.Byte(g.Hat); p.Byte(g.Outfit); } else if (g.Kind == Sim.Hold.Bomb || g.Kind == Sim.Hold.Foe) p.Short(g.Id); else if (g.Kind == Sim.Hold.Limb) { p.Long(g.Who); p.Byte(g.Limb); p.Part(g.Stretch, 1); }
        }

        private static Grasp Get(Pack p)
        {
            var g = new Grasp { Kind = (Sim.Hold)p.Byte() }; if (g.Kind > Sim.Hold.Foe) p.Bad = true;
            if (g.Kind == Sim.Hold.Gib) { g.Part = (Part)p.Byte(); g.Fur = p.Byte(); g.Hat = p.Byte(); g.Outfit = p.Byte(); if (g.Part > Part.Brain || g.Part == Part.Junk || g.Fur >= Looks.Furs.Length || g.Hat >= Looks.Hats.Length || g.Outfit >= Looks.Outfits.Length) p.Bad = true; }
            else if (g.Kind == Sim.Hold.Bomb || g.Kind == Sim.Hold.Foe) { g.Id = p.Short(); if (g.Id < 0) p.Bad = true; } else if (g.Kind == Sim.Hold.Limb) { g.Who = p.Long(); g.Limb = p.Byte(); g.Stretch = p.Part(1); if (g.Limb > 3) p.Bad = true; }
            return g;
        }

        public static bool Read(Pack p, out Pose q)
        {
            int f = p.UShort(); q = new Pose { Alive = (f & 1) != 0, LeftArm = (f & 2) != 0, RightArm = (f & 4) != 0, Finished = (f & 8) != 0, Out = (f & 16) != 0, HeldLeft = (f & 32) != 0, Under = (f & 64) != 0, How = f >> 7 & 3, HeldFoe = -1 };
            q.Head = p.Spot(); q.Vel = p.NearSpot(60); q.Look = p.NearSpot(1.01f); q.HandL = p.NearSpot(3); q.HandR = p.NearSpot(3); q.Hp = p.Byte(); q.Moved = p.Byte(); q.Hurt = (Cause)p.Byte(); q.Place = p.Byte(); q.Rips = p.Byte(); q.Vote = p.Byte() - 1; q.Distance = p.Float();
            q.Safe = p.Part(5); q.Parry = p.Part(5); q.Stun = p.Part(5); q.Sticky = p.Part(5); q.Rush = p.Part(5); q.Float = p.Part(5); q.Volt = p.Part(5); q.StretchL = p.Part(1); q.StretchR = p.Part(1); q.StretchHead = p.Part(1); q.StretchBody = p.Part(1); q.Talk = p.Part(1); q.Round = p.Part(1); q.Soak = p.Part(1);
            if ((f & 512) != 0) q.HeldBy = p.Long(); if ((f & 1024) != 0) q.HeldFoe = p.Byte(); if ((f & 4096) != 0) q.Reach = p.Long(); if ((f & 2048) != 0) { q.L = Get(p); q.R = Get(p); }
            if (q.Hurt > Cause.Boxy || q.Vote > 2 || q.HandL.Length() > 2.6f || q.HandR.Length() > 2.6f) p.Bad = true;
            return !p.Bad;
        }
    }

    /// <summary>Carries an ape that is played somewhere else from the last place we heard of to the newest one.</summary>
    internal sealed class Puppet
    {
        public Vector3 HeadA, HeadB, LookA, LookB, LeftA, LeftB, RightA, RightB, Vel;
        public float K = 1, Span = 0.06f, Age, Quiet;
        public int Moved;
        public bool Known;
        public Grasp L, R;
        public ulong Reach;
    }
}
