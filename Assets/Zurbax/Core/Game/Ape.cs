using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>One player or bot: a body that can lose pieces.</summary>
    public sealed class Ape
    {
        public int Id;
        public string Name = "APE";
        public int Fur, Hat, Outfit, Level = 1;
        public ApeClass Class;
        /// <summary>What there is to show off: rank points, stars, and golden arms on a monster.</summary>
        public int Rank, Stars; public bool Gold;
        public bool IsBot, IsBeast;
        /// <summary>A stuffed practice ape. Stands still and grows its arms back.</summary>
        public bool IsDummy;
        /// <summary>Which enemy this ape is playing, or -1 for a plain ape.</summary>
        public int Monster = -1;
        /// <summary>Played on another machine. Here it is only shown.</summary>
        public bool Far;
        /// <summary>Who it is to everybody in the room: a player's own number, or 1 and up for bots.</summary>
        public ulong Net;
        /// <summary>A digging monster that is played elsewhere: under the ground right now.</summary>
        public bool Under;
        internal Puppet Way;
        /// <summary>We know where it is. Somebody who is still on their way is not drawn.</summary>
        public bool Shown => Way == null || Way.Known || !Far;
        /// <summary>The beast played by somebody real that has hold of it, or -1.</summary>
        public int Grasp { get; internal set; } = -1;
        /// <summary>How long nobody can grab it again, and nobody can shove it again.</summary>
        internal float Shook, Nudge, GraspFor;
        /// <summary>It is on the end of Corrupt's long arm, and not in a hand yet.</summary>
        internal bool Hooked;
        /// <summary>It was here, and then whoever played it went away.</summary>
        public bool Left { get; internal set; }
        /// <summary>How it died: 0 in pieces, 1 the head came off, 2 in two halves.</summary>
        internal int How;
        /// <summary>Held still by the owner menu.</summary>
        public bool Frozen;

        public float Hp = 100, Stamina = 100;
        public bool LeftArm = true, RightArm = true, Alive = true, Finished, Out;
        public int Arms => (LeftArm ? 1 : 0) + (RightArm ? 1 : 0);
        public float FinishTime, Distance, Respawn;
        /// <summary>Seconds still to wait at the gate after GO.</summary>
        public float LateStart;
        public int Place, Chunk, Rips, Parries;
        public Cause LastHurt;
        /// <summary>Goes up when the game itself puts the ape somewhere, so the referee does not call that a teleport.</summary>
        public int Moved;
        /// <summary>High fives given, and how long until this ape wants another.</summary>
        public int Fives;
        internal float Five;

        public Vector3 Head, Vel, HandL, HandR;
        public Vector3 Look = M.Forward;

        // Timers, all counting down to zero.
        public float Safe, Parry, ParryWait, Bleed, Sticky, Stun, Rush, Float, Volt;
        public int HopsLeft;

        /// <summary>What has hold of an arm: an enemy index, or -2 - ape id. -1 when free.</summary>
        public int HeldBy = -1;
        public bool HeldLeft;
        public float HeldFor;
        public Vector3 HeldAt;
        /// <summary>How far each arm and the head are being stretched right now, in metres. For the view.</summary>
        public float StretchL, StretchR, StretchHead, StretchBody;
        /// <summary>How covered in blood it is, 0 to 1. Only for show.</summary>
        public float Soak;

        /// <summary>What the voice of whoever plays this ape is doing: how far open the mouth is, and how round. Set from outside.</summary>
        public float Talk, TalkRound;
        /// <summary>Counts down after something hurt.</summary>
        internal float Yell;
        /// <summary>How far open the mouth is right now. Pain is louder than talking.</summary>
        public float Mouth => Math.Max(M.Clamp01(Talk), Math.Max(M.Clamp01(Yell * 3f), M.Clamp01((StretchL + StretchR + StretchHead + StretchBody) * 5f)));

        public ApeMotor Motor;

        // Bot travel.
        internal int Stop;
        internal Vector3 HopFrom, FallVel;
        internal float Leap, HopT = 1, HopTime = 0.5f, Wait, Speed = 5, Clumsy, Cool, HoldTime;
        internal bool Falling;
        internal int Prey = -1, Goal = -1, Job = -1;
        /// <summary>How long it still runs from a monster it has seen, and how far along its new arm is.</summary>
        internal float Fear, Patch;
        internal bool Tired;
        internal bool Rested;
        internal Vector3? FaceNext;
        internal Vector3 HopTo;

        /// <summary>Where the arm joins the body.</summary>
        public Vector3 Shoulder(bool left)
        {
            Vector3 f = M.Norm(M.Flat(Look), M.Forward), side = new Vector3(f.Z, 0, -f.X);
            return Head + M.Down * 0.24f + side * (left ? -0.2f : 0.2f);
        }

        public Vector3 Chest => Head + M.Down * 0.32f;
    }
}
