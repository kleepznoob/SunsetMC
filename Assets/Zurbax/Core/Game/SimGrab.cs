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
            /// <summary>We told somebody else that their arm is off, and wait to see it come off.</summary>
            public float Asked;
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
            _dt = dt; float k = Math.Min(1f, dt * 25f);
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
                if (Blasts[i].Gone || Blasts[i].HeldBy >= 2) continue;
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
            if (kind == Hold.Limb && Mode == Mode.Monster && Apes[id].Parry > 0 && !Apes[id].Far) { Parried(Apes[id]); Daze(); return; }
            ref Grip g = ref _grip[h];
            g.Kind = kind; g.Id = id; g.Limb = limb; g.Time = g.Asked = 0;
            g.Offset = kind == Hold.Limb ? hand - Anchor(Apes[id], limb) : kind == Hold.Foe ? hand - Enemies[id].Pos : Vector3.Zero;
            if (kind == Hold.Gib) Gibs[id].HeldBy = h;
            if (kind == Hold.Bomb)
            {
                // A bomb that somebody else threw is ours from here on, so theirs has to go.
                if (Blasts[id].Far && id >= Map.Spots.Count) { Ape was = ByNet(Blasts[id].From); if (was != null) Send(NoteKind.Took, was, Blasts[id].FromId); }
                Blasts[id].HeldBy = h; Blasts[id].By = 0; Blasts[id].Far = false;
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
                    if (!v.IsDummy && g.Time > 3f) { g.Kind = Hold.None; if (!v.Far) { v.Safe = 1.5f; v.Stun = 0; Say(EvKind.Freed, v.Head, v.Id); } break; }
                    if (!v.Far) v.Stun = 0.25f; else if ((hand - Anchor(v, g.Limb)).Length() > 1.9f || v.Way.Quiet > 1f) { g.Kind = Hold.None; break; }
                    if (g.Asked > 0) g.Asked -= Math.Min(g.Asked, _dt);
                    float stretch = Math.Max(0, (hand - Anchor(v, g.Limb) - g.Offset).Length() - 0.05f);
                    Vector3 pull = _handVel[h] * 0.6f + M.Norm(hand - v.Head, M.Up) * 2f;
                    if (g.Limb < 2)
                    {
                        if (g.Limb == 0) v.StretchL = stretch; else v.StretchR = stretch;
                        if (stretch < ArmSnap || Ask(ref g, v, pull)) break;
                        int arm = Gibs.Count; Tear(v, g.Limb, pull); a.Rips++;
                        Hand(h, Math.Min(arm, Gibs.Count - 1));
                    }
                    else if (g.Limb == 2)
                    {
                        v.StretchHead = stretch;
                        if (stretch < HeadSnap || Ask(ref g, v, pull)) break;
                        int first = Gibs.Count; Tear(v, 2, pull); a.Rips++; Pieces(v, 2, h, first);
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

        private float _dt = 0.014f;

        /// <summary>An ape that is played elsewhere only comes apart there. True when we have to wait for that.</summary>
        private bool Ask(ref Grip g, Ape v, Vector3 pull)
        {
            if (!v.Far) return false;
            if (g.Asked <= 0) { g.Asked = 0.3f; Send(NoteKind.Rip, v, g.Limb, 0, v.Head, pull); }
            return true;
        }

        /// <summary>The beast pulls a piece off one of ours: 0 and 1 the arms, 2 the head, 3 everything.</summary>
        private void Tear(Ape v, int limb, Vector3 pull)
        {
            if (limb == 2) { Say(EvKind.RipHead, v.Head, v.Id, 0, 1, pull); Die(v, Cause.Beast, pull); v.How = 1; return; }
            if (limb == 3) { Die(v, Cause.Beast, pull, true); return; }
            RipArm(v, limb == 0, Cause.Beast, pull); if (v.IsDummy) return;
            v.Hp -= 35; if (v.Hp <= 0 || v.Arms == 0) Die(v, Cause.Beast, pull); else { v.Stun = 0.6f; v.Safe = 1.2f; }
        }

        /// <summary>You are left holding what you tore off: the head with the spine on it, or one half in each hand.</summary>
        private void Pieces(Ape v, int limb, int h, int first)
        {
            first = Math.Min(first, Gibs.Count - 1);
            if (limb == 2) { for (int i = first; i < Gibs.Count; i++) if (Gibs[i].Part == Part.Head && Gibs[i].Owner == v.Id) { Gibs[i].Spine = true; Hand(h, i); break; } return; }
            int top = _grip[0].Offset.Y >= _grip[1].Offset.Y ? 0 : 1; _grip[0].Kind = _grip[1].Kind = Hold.None;
            for (int i = Gibs.Count - 1; i >= 0; i--)
            {
                if (Gibs[i].Owner != v.Id || Gibs[i].Age > 0 || Gibs[i].HeldBy >= 0) continue;
                if (Gibs[i].Part == Part.Chest) Hand(top, i); else if (Gibs[i].Part == Part.Hips) Hand(1 - top, i);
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
            if (apart < TearApart || Ask(ref l.Limb == 3 ? ref l : ref r, v, _handVel[0] * 0.3f)) return;
            a.Rips++; int first = Gibs.Count; Tear(v, 3, _handVel[0] * 0.3f); Pieces(v, 3, 0, first);
        }

        private void TearFoe(Ape a, int id)
        {
            Send(NoteKind.Torn, a, id); TornApart(id, a);
        }

        private void TornApart(int id, Ape a)
        {
            Enemy e = Enemies[id];
            e.Gone = true; e.Stun = 0;
            for (int h = 0; h < 2; h++) if (_grip[h].Kind == Hold.Foe && _grip[h].Id == id) _grip[h].Kind = Hold.None;
            if (!a.Far) a.Rips++;
            if (a == Me) Earn((int)(FoePay[(int)e.Kind] * Mods.GibWorth));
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

        private void DropHand(int h) { if (h >= 0 && h < 2) _grip[h].Kind = Hold.None; }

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
                Blasts[g.Id].HeldBy = -1; Blasts[g.Id].Loose = true; Blasts[g.Id].Vel = v; Blasts[g.Id].Far = false; Send(NoteKind.Toss, Me, g.Id, 0, Blasts[g.Id].Pos, v, Blasts[g.Id].Fuse);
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
                if (Online && Safe && _handVel[h].Length() > 0.9f && Slap(a, h, h == 0 ? a.HandL : a.HandR)) return;
                if (_handVel[h].Length() < 2.6f) continue;
                Vector3 hand = h == 0 ? a.HandL : a.HandR;
                if (a.HeldBy >= 0 && a.HeldLeft != (h == 0) && (Enemies[a.HeldBy].Pos - hand).Length() < Enemies[a.HeldBy].Size + 0.15f) { StunFoe(a.HeldBy); Free(a); _punchWait = 0.4f; return; }
                for (int i = 1; i < Apes.Count; i++)
                {
                    Ape v = Apes[i];
                    if (!v.Alive || v.Finished || (v.Head - hand).Length() > 0.36f && (v.Chest - hand).Length() > 0.36f) continue;
                    if (a.HeldBy == -2 - i) Free(a);
                    if (v.Far) { Send(NoteKind.Shove, v, 0, h, hand, _handVel[h], _handVel[h].Length() / 6f); Say(EvKind.Shove, hand, i, h, M.Clamp01(_handVel[h].Length() / 6f), _handVel[h]); _punchWait = 0.4f; return; }
                    v.Stun = v.IsBeast ? 1.1f : Mode == Mode.Monster ? 0.9f : 0.5f;
                    v.Look = M.Norm(M.Flat(a.Head - v.Head), M.Forward);
                    Say(EvKind.Shove, hand, i, h, M.Clamp01(_handVel[h].Length() / 6f), _handVel[h]);
                    _punchWait = 0.4f;
                    return;
                }
            }
        }

        /// <summary>Two hands meet in the middle: that is no punch, that is a high five.</summary>
        private bool Slap(Ape a, int h, Vector3 hand)
        {
            for (int i = 1; i < Apes.Count; i++)
            {
                Ape v = Apes[i]; if (!v.Far || !v.Alive || v.Five > 0) continue;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 o = k == 0 ? v.HandL : v.HandR; if (!(k == 0 ? v.LeftArm : v.RightArm) || (o - hand).Length() > 0.24f || (o - v.Chest).Length() < 0.3f) continue;
                    float hard = M.Clamp01(_handVel[h].Length() / 5f); v.Five = 1f; _punchWait = 0.5f; a.Fives++; Say(EvKind.Clap, (hand + o) * 0.5f, v.Id, h, hard); Send(NoteKind.Heard, a, (int)EvKind.Clap, h, (hand + o) * 0.5f, default, hard); return true;
                }
            }
            return false;
        }
    }
}
