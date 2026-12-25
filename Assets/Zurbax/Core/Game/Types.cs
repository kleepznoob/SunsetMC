using System.Numerics;

namespace Zurbax.Core
{
    public enum Mode : byte { DiveRun, LastLap, Hunt, Daily, Monster }
    public enum ApeClass : byte { Diver, Rusher, Floater }
    public enum Cause : byte { None, Water, Thorn, Bomb, Cubey, Disc, Shreddy, Marsh, Bomby, Corrupt, TimeUp, Beast, Collapse, Bleed, Cut, Cheat, Toasty, Lootie, Magno, Ticky, Bulby, Boxy }
    /// <summary>Everything that can end up on the floor. Junk is a scrap of enemy; what follows it is what was inside an ape.</summary>
    public enum Part : byte { Head, Chest, Hips, ArmL, ArmR, Junk, Heart, Guts, Meat, Bone, Eye, Brain }

    public enum EvKind : byte
    {
        Scrap, Bag, Hurt, RipArm, RipHead, RipHalf, Death, Parry, Dive, Launch, Super, Land, Bounce, Ring, Beacon, Checkpoint,
        Fuse, Boom, Aim, Goo, Splat, Shove, FoeStun, FoeRip, FoeJoin, TimeUp, WormUp, Grabbed, Freed,
        Respawn, Finish, Crumble, Regrow, Grab, Throw, Recycle, Splash, Volt, Go, Count, Collapse, Cut,
        Press, Vote, Buy, Deny, Quest, LevelUp, Unlock, Denied,
        Foul, Gong, GongsDone, Dunk, Miss, Clap,
        Toss, Dig, Roll, LightsOut, TorchOn, LightsOn,
        Pop, Eat, Crumbs, Steal, Pull, Alarm, Rewind, Flash, Scrape,
        Power, Fixed, Clank, LastApe,
        Skull, Rare, RankUp, Star
    }

    /// <summary>Something that happened this step, for sound, particles and rumble.</summary>
    public struct Ev
    {
        public EvKind Kind;
        public Vector3 Pos, Dir;
        /// <summary>Which ape it is about, or -1.</summary>
        public int Ape;
        public int Arg;
        public float Power;
        /// <summary>It happened to somebody who plays elsewhere: to be heard and seen, but it counts for nothing here.</summary>
        public bool Far;
    }

    /// <summary>Everything one player tells the game in one frame.</summary>
    public struct PlayerInput
    {
        public ApeInput Pose;
        /// <summary>Unit vector the dive goes along.</summary>
        public Vector3 Aim;
        public bool Dive, Super, GripL, GripR;
    }

    /// <summary>A loose body part (or a chunk of enemy). You can pick it up, throw it, sell it or stick it back on.</summary>
    public sealed class Gib
    {
        public Part Part;
        public int Owner = -1;
        public int Fur;
        /// <summary>What the ape it came off was wearing.</summary>
        public int Hat, Outfit;
        public Vector3 Pos, Vel;
        public Quaternion Rot = Quaternion.Identity;
        public Vector3 Spin;
        public float Life = 25f, Age;
        /// <summary>A head that was pulled off rather than blown off brings the spine with it.</summary>
        public bool Spine;
        internal bool Pooled;
        /// <summary>Where it was thrown from, while it might still go in the hoop.</summary>
        internal Vector3 From;
        internal bool Shot;
        public bool Organ => Part > Part.Junk;
        /// <summary>0 left hand, 1 right hand, -1 loose. From 2 on it is in the hand of somebody else.</summary>
        public int HeldBy = -1;
        public float Thrown;
    }

    /// <summary>Marsh's goo, a slice of toast, or something you threw. Mine is 0 when it is an enemy's, else the monster you play, counted from 1. Hit has a bit for every ape it already cut.</summary>
    public struct Shot { public Vector3 Pos, Vel; public float Life, Age; public bool Dead, Toast; public byte Mine; public int Hit, By; }

    /// <summary>A bomb. By is the enemy that threw it plus one, so it does not hit itself, until you pick the bomb up.</summary>
    public struct Blast { public Vector3 Pos; public float Fuse; public bool Lit, Gone; public int HeldBy, By; public Vector3 Vel; public bool Loose; /* Somebody else decides when it goes off, and this is what they call it. */ public bool Far; public ulong From; public int FromId; }

    /// <summary>Upgrades and curses boiled down to numbers.</summary>
    public sealed class Mods
    {
        public float Hp = 100, Stamina = 100, Regen = 0, StaminaRegen = 16, Push = 1, Flow = 1, Gravity = 1, Yield = 1, Time = 0, Magnet = 0.55f;
        public float ParryWindow = 0.35f, BlastHurt = 1, FallHurt = 25, GibWorth = 1, SocketTime = 1;
        public int AirHops = 0, LoosePockets = 0, Laps = 1;
        public bool HideTimer, Fog, MoreBombs, WeakSockets, Slick;
    }
}
