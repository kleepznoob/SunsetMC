using System;
using System.Numerics;

namespace Zurbax.Core
{
    public sealed partial class Sim
    {
        public enum Hold : byte { None, Gib, Bomb, Limb, Foe }

        private struct Grip
        {
            public Hold Kind;
            public int Id;
            /// <summary>For limbs: 0 left arm, 1 right arm, 2 head, 3 body.</summary>
            public int Limb;
            public Vector3 Offset;
            public float Time;
            public bool Pressed;
        }

        private const float ArmSnap = 0.42f, HeadSnap = 0.5f, TearApart = 0.7f, FoeTear = 0.45f;
        private readonly Grip[] _grip = new Grip[2];
        private readonly Vector3[] _handVel = new Vector3[2];
        private float _punchWait;

        public Hold Holding(bool left) => _grip[left ? 0 : 1].Kind;
        public int HoldingId(bool left) => _grip[left ? 0 : 1].Id;

        private void StepGrips(Ape a, in PlayerInput input, float dt)
        {
            Vector3 l = a.HandL - a.Head, r = a.HandR - a.Head;
            float k = Math.Min(1f, dt * 25f);
            _handVel[0] = Vector3.Lerp(_handVel[0], (l - _lastHandL) / dt, k);
            _handVel[1] = Vector3.Lerp(_handVel[1], (r - _lastHandR) / dt, k);

            for (int h = 0; h < 2; h++)
            {
                bool on = (h == 0 ? input.GripL : input.GripR) && a.Alive && (h == 0 ? a.LeftArm : a.RightArm);
                Vector3 hand = h == 0 ? a.HandL : a.HandR;
                if (on && !_grip[h].Pressed) TryGrab(a, h, hand);
                if (!on && _grip[h].Kind != Hold.None) Release(h, hand);
                _grip[h].Pressed = on;
                if (_grip[h].Kind != Hold.None) { _grip[h].Time += dt; Pull(a, h, hand); }
            }
            if (_grip[0].Kind != Hold.None && _grip[0].Kind == _grip[1].Kind && _grip[0].Id == _grip[1].Id) PullApart(a);
        }

        private void TryGrab(Ape a, int h, Vector3 hand)
        {
            Hold kind = Hold.None; int id = -1, limb = 0; float best = ReachToGrab;
            for (int i = 0; i < Gibs.Count; i++)
            {
                if (Gibs[i].Part == Part.Junk || Gibs[i].HeldBy >= 0) continue;
                float d = (Gibs[i].Pos - hand).Length();
                if (d < best) { best = d; kind = Hold.Gib; id = i; }
            }
            for (int i = 0; i < Blasts.Length; i++)
            {
                if (Blasts[i].Gone) continue;
                float d = (Blasts[i].Pos - hand).Length() - 0.15f;
                if (d < best) { best = d; kind = Hold.Bomb; id = i; }
            }
            for (int i = 1; i < Apes.Count; i++)
            {
                Ape v = Apes[i];
                if (!v.Alive || v.Finished || !(v.IsDummy || a.IsBeast) || Mode == Mode.Monster && (a.Stun > 0 || v.Safe > 0 && !InHand(v))) continue;
                for (int p = 0; p < 4; p++)
                {
                    if (p == 0 && !v.LeftArm || p == 1 && !v.RightArm) continue;
                    float d = LimbDistance(v, p, hand) - (p == 3 ? 0.12f : 0.05f);
                    if (d < best) { best = d; kind = Hold.Limb; id = i; limb = p; }
                }
            }
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].Gone || Enemies[i].Stun <= 0) continue;
                float d = (Enemies[i].Pos - hand).Length() - Enemies[i].Size;
                if (d < best) { best = d; kind = Hold.Foe; id = i; }
            }
            if (kind == Hold.None) return;
            if (kind == Hold.Limb && Mode == Mode.Monster && Apes[id].Parry > 0) { Parried(Apes[id]); Daze(); return; }
            ref Grip g = ref _grip[h];
            g.Kind = kind; g.Id = id; g.Limb = limb; g.Time = 0;
            g.Offset = kind == Hold.Limb ? hand - Anchor(Apes[id], limb) : kind == Hold.Foe ? hand - Enemies[id].Pos : Vector3.Zero;
            if (kind == Hold.Gib) Gibs[id].HeldBy = h;
            if (kind == Hold.Bomb)
            {
                Blasts[id].HeldBy = h; Blasts[id].By = 0;
                if (!Blasts[id].Lit) { Blasts[id].Lit = true; Blasts[id].Fuse = 1.8f; Say(EvKind.Fuse, hand, a.Id, id); }
            }
            Say(EvKind.Grab, hand, a.Id, h);
        }

        private static float LimbDistance(Ape v, int p, Vector3 hand)
        {
            if (p == 2) return (v.Head - hand).Length();
            if (p == 3) return (v.Chest + M.Down * 0.1f - hand).Length();
            Vector3 s = v.Shoulder(p == 0), e = p == 0 ? v.HandL : v.HandR, d = e - s;
            float t = M.Clamp01(Vector3.Dot(hand - s, d) / Math.Max(1e-4f, d.LengthSquared()));
            return (s + d * t - hand).Length();
        }

        private static Vector3 Anchor(Ape v, int p) => p == 2 ? v.Head : p == 3 ? v.Chest : v.Shoulder(p == 0);

        private void Pull(Ape a, int h, Vector3 hand)
        {
            ref Grip g = ref _grip[h];
            switch (g.Kind)
            {
                case Hold.Gib:
                    // Parts can be sold or burn out while held.
                    if (g.Id >= Gibs.Count || Gibs[g.Id].HeldBy != h) { g.Id = -1; for (int i = 0; i < Gibs.Count; i++) if (Gibs[i].HeldBy == h) g.Id = i; if (g.Id < 0) g.Kind = Hold.None; }
                    break;
                case Hold.Bomb:
                    if (Blasts[g.Id].Gone) g.Kind = Hold.None;
                    else Blasts[g.Id].Pos = hand + M.Norm(hand - a.Head, M.Forward) * 0.12f;
                    break;
                case Hold.Limb:
                    Ape v = Apes[g.Id];
                    if (!v.Alive || (g.Limb == 0 && !v.LeftArm) || (g.Limb == 1 && !v.RightArm)) { g.Kind = Hold.None; break; }
                    // A victim that is not torn in time wriggles out.
                    if (!v.IsDummy && g.Time > 3f) { g.Kind = Hold.None; v.Safe = 1.5f; v.Stun = 0; Say(EvKind.Freed, v.Head, v.Id); break; }
                    v.Stun = 0.25f;
                    float stretch = Math.Max(0, (hand - Anchor(v, g.Limb) - g.Offset).Length() - 0.05f);
                    Vector3 pull = _handVel[h] * 0.6f + M.Norm(hand - v.Head, M.Up) * 2f;
                    if (g.Limb < 2)
                    {
                        if (g.Limb == 0) v.StretchL = stretch; else v.StretchR = stretch;
                        if (stretch < ArmSnap) break;
                        bool left = g.Limb == 0;
                        RipArm(v, left, Cause.Beast, pull);
                        Take(h);
                        a.Rips++;
                        if (!v.IsDummy) { v.Hp -= 35; if (v.Hp <= 0 || v.Arms == 0) Die(v, Cause.Beast, pull); else { v.Stun = 0.6f; v.Safe = 1.2f; } }
                    }
                    else if (g.Limb == 2)
                    {
                        v.StretchHead = stretch;
                        if (stretch < HeadSnap) break;
                        Say(EvKind.RipHead, v.Head, v.Id, 0, 1, pull);
                        a.Rips++;
                        int first = Gibs.Count;
                        Die(v, Cause.Beast, pull);
                        for (int i = Math.Min(first, Gibs.Count - 1); i < Gibs.Count; i++) if (Gibs[i].Part == Part.Head && Gibs[i].Owner == v.Id) { Gibs[i].Spine = true; Hand(h, i); break; }
                    }
                    break;
                case Hold.Foe:
                    Enemy e = Enemies[g.Id];
                    if (e.Gone || e.Stun <= 0) { g.Kind = Hold.None; break; }
                    e.Pull = Math.Max(0, (hand - e.Pos - g.Offset).Length());
                    if (e.Pull > FoeTear * 1.4f) TearFoe(a, g.Id);
                    break;
            }
        }

        /// <summary>Both hands on the same body: pull them away from each other to tear it in two.</summary>
        private void PullApart(Ape a)
        {
            ref Grip l = ref _grip[0]; ref Grip r = ref _grip[1];
            float apart = (a.HandL - a.HandR).Length();
            if (l.Kind == Hold.Foe) { if (apart > Math.Min(0.6f, Enemies[l.Id].Size) * 1.2f + FoeTear) TearFoe(a, l.Id); return; }
            if (l.Kind != Hold.Limb || l.Limb != 3 && r.Limb != 3) return;
            Ape v = Apes[l.Id];
            v.StretchBody = Math.Max(0, apart - 0.15f) * 0.6f;
            if (apart < TearApart) return;
            a.Rips++;
            Die(v, Cause.Beast, _handVel[0] * 0.3f, true);
            // You are left holding one half in each hand.
            int top = _grip[0].Offset.Y >= _grip[1].Offset.Y ? 0 : 1;
            l.Kind = r.Kind = Hold.None;
            for (int i = Gibs.Count - 1; i >= 0; i--)
            {
                if (Gibs[i].Owner != v.Id || Gibs[i].Age > 0 || Gibs[i].HeldBy >= 0) continue;
                if (Gibs[i].Part == Part.Chest) Hand(top, i);
                else if (Gibs[i].Part == Part.Hips) Hand(1 - top, i);
            }
        }

        private void TearFoe(Ape a, int id)
        {
            Enemy e = Enemies[id];
            e.Gone = true; e.Stun = 0;
            for (int h = 0; h < 2; h++) if (_grip[h].Kind == Hold.Foe && _grip[h].Id == id) _grip[h].Kind = Hold.None;
            a.Rips++;
            Earn((int)(FoePay[(int)e.Kind] * Mods.GibWorth));
            Junk(e.Pos, 6, (int)e.Kind);
            Spill(e.Pos, Vector3.Zero, 3, false);
            Say(EvKind.FoeRip, e.Pos, a.Id, (int)e.Kind);
        }

        private void Take(int h) => Hand(h, Gibs.Count - 1);

        private void Hand(int h, int gib)
        {
            Gibs[gib].HeldBy = h;
            _grip[h].Kind = Hold.Gib; _grip[h].Id = gib; _grip[h].Time = 0;
        }

        private void DropHand(int h) { if (h >= 0) _grip[h].Kind = Hold.None; }

        private void Release(int h, Vector3 hand)
        {
            ref Grip g = ref _grip[h];
            Vector3 v = _handVel[h] * 1.35f + Me.Vel;
            if (g.Kind == Hold.Gib)
            {
                for (int i = 0; i < Gibs.Count; i++)
                    if (Gibs[i].HeldBy == h) { Gibs[i].HeldBy = -1; Gibs[i].Vel = v; Gibs[i].Thrown = 3f; Gibs[i].From = hand; Gibs[i].Shot = v.Length() > 1.5f; Gibs[i].Life = M.Clamp(Gibs[i].Life, 10f, 25f); Gibs[i].Spin = new Vector3(8, 3, 1); }
                Say(EvKind.Throw, hand, 0, h, M.Clamp01(v.Length() / 8f));
            }
            else if (g.Kind == Hold.Bomb && !Blasts[g.Id].Gone)
            {
                Blasts[g.Id].HeldBy = -1; Blasts[g.Id].Loose = true; Blasts[g.Id].Vel = v;
                Say(EvKind.Throw, hand, 0, h, M.Clamp01(v.Length() / 8f));
            }
            else if (g.Kind == Hold.Foe) Enemies[g.Id].Pull = 0;
            g.Kind = Hold.None;
        }

        /// <summary>A fast fist shoves whoever it lands on, and breaks grips.</summary>
        private void StepPunch(Ape a, float dt)
        {
            if (_punchWait > 0) { _punchWait -= dt; return; }
            if (!a.Alive || a.Finished) return;
            for (int h = 0; h < 2; h++)
            {
                if ((h == 0 ? !a.LeftArm : !a.RightArm) || _grip[h].Kind == Hold.Limb || _grip[h].Kind == Hold.Foe) continue;
                if (_handVel[h].Length() < 2.6f) continue;
                Vector3 hand = h == 0 ? a.HandL : a.HandR;
                if (a.HeldBy >= 0 && a.HeldLeft != (h == 0) && (Enemies[a.HeldBy].Pos - hand).Length() < Enemies[a.HeldBy].Size + 0.15f) { StunFoe(a.HeldBy); Free(a); _punchWait = 0.4f; return; }
                for (int i = 1; i < Apes.Count; i++)
                {
                    Ape v = Apes[i];
                    if (!v.Alive || v.Finished || (v.Head - hand).Length() > 0.36f && (v.Chest - hand).Length() > 0.36f) continue;
                    if (a.HeldBy == -2 - i) Free(a);
                    v.Stun = v.IsBeast ? 1.1f : Mode == Mode.Monster ? 0.9f : 0.5f;
                    v.Look = M.Norm(M.Flat(a.Head - v.Head), M.Forward);
                    Say(EvKind.Shove, hand, i, h, M.Clamp01(_handVel[h].Length() / 6f), _handVel[h]);
                    _punchWait = 0.4f;
                    return;
                }
            }
        }
    }
}
