using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>What the owner menu can switch on. A run with any of these in it never counts.</summary>
    public sealed class Powers
    {
        public bool Fly, Fast, NoHurt, LowGravity, StopClock;
        public bool Any => Fly || Fast || NoHurt || LowGravity || StopClock;
        public void Clear() { Fly = Fast = NoHurt = LowGravity = StopClock = false; }
    }

    public sealed partial class Sim
    {
        public Powers Can = new Powers();

        private void OwnerTuning(Ape a, ref MoveTuning t)
        {
            if (Can.LowGravity) t.Gravity *= 0.25f;
            if (a != Me) return;
            if (Can.Fast) { t.MaxPush *= 1.8f; t.MaxFlow *= 1.9f; t.PushMul *= 1.4f; }
            if (Can.Fly) t.Gravity = 0;
        }

        /// <summary>Hold the dive trigger and you go where you point. Let go and you hang there.</summary>
        private void OwnerFly(Ape a, in PlayerInput input, float dt)
        {
            if (!Can.Fly || a.Motor.Frozen || !input.Dive && a.Motor.Touching) return;
            Vector3 want = input.Dive ? M.Norm(input.Aim, a.Look) * (Can.Fast ? 20f : 11f) : Vector3.Zero;
            a.Motor.Push((want - a.Motor.Velocity) * (1 - M.Exp(-dt * (input.Dive ? 6f : 2f))));
        }

        private void OwnerBody(Ape a)
        {
            if (a != Me || !a.Alive) return;
            if (Can.Fast) a.Stamina = Mods.Stamina;
            if (Can.NoHurt) { a.Hp = Mods.Hp; a.Bleed = 0; }
        }

        /// <summary>Nothing hurts the monster you play either. Dazed is the worst it gets.</summary>
        private bool Untouchable(Ape a) => a == Me && (Can.NoHurt || a.IsBeast && Mode == Mode.Monster);

        /// <summary>Health and arms back, right now.</summary>
        public void Mend(Ape a)
        {
            if (!a.Alive) { a.Respawn = 0; return; }
            a.Hp = Mods.Hp; a.Stamina = Mods.Stamina; a.Bleed = 0; a.Soak = 0;
            if (!a.LeftArm || !a.RightArm) Say(EvKind.Regrow, a.Chest, a.Id);
            a.LeftArm = a.RightArm = true;
        }

        /// <summary>Out of the room for good.</summary>
        public void Kick(Ape a)
        {
            if (a == Me || a.IsDummy || a.Out) return;
            Say(EvKind.Pop, a.Head, a.Id); a.Alive = false; a.Out = true; a.IsBeast = a.Frozen = false; a.HeldBy = -1;
        }

        /// <summary>Puts a bot down in front of you.</summary>
        public void Bring(Ape a)
        {
            if (a == Me || a.Out || a.IsDummy) return;
            Vector3 f = M.Norm(M.Flat(Me.Look), M.Forward), at = Clear(Me.Head, f * 1.6f, out _), feet = Clear(at, M.Down * 6f, out bool floor);
            if (!floor) feet = at + M.Down * 0.8f;
            if (!a.Alive) { a.Alive = true; a.Hp = Mods.Hp; a.LeftArm = a.RightArm = true; }
            a.Falling = false; Drop(a, feet); a.Look = -f; a.Wait = 2f; Say(EvKind.Respawn, a.Head, a.Id);
        }

        public void GoTo(Ape a)
        {
            if (a == Me || a.Out) return;
            Vector3 f = M.Norm(M.Flat(a.Look), M.Forward); Place(Me, Clear(a.Head, f * 1.1f, out _), M.YawOf(-f)); Say(EvKind.Respawn, Me.Head, 0);
        }

        /// <summary>As far that way as there is room.</summary>
        private Vector3 Clear(Vector3 from, Vector3 way, out bool hit) { hit = World.SphereCast(from, from + way, 0.2f, out Hit h); return hit ? h.Center : from + way; }

        /// <summary>One more enemy, close by, no matter what the stage had planned.</summary>
        public Enemy Spawn(Foe kind) { Enemy e = AddFoe(kind); if (kind != Foe.Shreddy) e.Pos = Clear(Me.Head, M.Norm(M.Flat(Me.Look), M.Forward) * 9f + M.Up * 1.2f, out _); return e; }

        public void ClearFoes()
        {
            foreach (Enemy e in Enemies) if (!e.Gone) { e.Gone = true; Say(EvKind.Pop, e.Pos); }
            for (int i = 0; i < Apes.Count; i++) if (Apes[i].HeldBy >= 0) Free(Apes[i]);
            Shots.Clear();
        }

        /// <summary>Straight to the end of the stage.</summary>
        public void Win()
        {
            if (Safe || Over) return;
            Me.Finished = true; Won = Over = true; Say(EvKind.Finish, Me.Head, 0, 1);
        }
    }
}
