using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>The drawings on Art/foes, sixteen to a row, in the order Tools/Art/foes.js paints them.</summary>
    public enum Cut
    {
        Cubey, Cubey2, CubeyMad, CubeyMad2, CubeyDazed, CubeyShut, Disc, Disc2,
        DiscMad, DiscMad2, DiscDazed, DiscShut, Marsh, Marsh2, MarshMad, MarshMad2,
        MarshDazed, MarshShut, MarshSpit, Bomby, Bomby2, BombyMad, BombyMad2, BombyDazed,
        BombyShut, BombyHot, BombyOpen, Mini, MiniHot, Goo, Goo2, WormInk,
        Ring, RingRough, RingBare, Tail, Worm, Worm2, WormMad, WormMad2,
        WormChew, WormDazed, WormSide, WormSideMad, WormAway, Head, Head2, HeadMad,
        HeadMad2, HeadDazed, Trunk, Trunk2, Guts, Guts2, ArmTorn, ArmBone,
        ArmLoose, Fire, Fire2, Fire3, Fire4, Toasty, Toasty2, ToastyMad,
        ToastyMad2, ToastyDazed, ToastyShut, ToastyPop, Toast, LootieHide, LootieBite, LootieBite2,
        LootieRun, LootieRun2, LootieDazed, Magno, Magno2, MagnoMad, MagnoMad2, MagnoOn,
        MagnoOn2, MagnoDazed, MagnoShut, Ticky, Ticky2, TickyRing, TickyRing2, TickyDazed,
        TickyShut, Bulby, Bulby2, BulbyMad, BulbyLit, BulbyFlash, BulbyDazed, BulbyShut,
        Boxy, BoxyPeek, BoxyPeek2, BoxyMad, BoxyMad2, BoxyDazed
    }

    /// <summary>
    /// The enemies are drawings. Flat ones, cut out along their lines, that turn to whoever looks at them, and that somebody
    /// keeps drawing again: the lines never stand quite still. This works out where every piece of paper goes.
    /// </summary>
    public sealed class FoeArt
    {
        /// <summary>Everything that needs light, and the fire, which does not.</summary>
        public readonly MeshData Ink = new MeshData(), Fire = new MeshData();
        /// <summary>Where the last Corrupt burns, and how brightly.</summary>
        public Vector3 FireAt; public float FireHeat;
        /// <summary>With gore switched off Corrupt is burnt black, and nothing hangs out of it.</summary>
        public bool Blood = true;

        /// <summary>How wide a drawing's square is in metres, for the ones that are one piece.</summary>
        private static readonly float[] Wide = { 3.5f, 2.7f, 3.8f, 3.15f, 3f, 2.5f, 2.7f, 2.05f, 3.05f, 2.8f, 2.9f, 3.05f };
        private const float Times = 5f;
        /// <summary>From Corrupt's chest up to its neck, where its drawing hangs from.</summary>
        private const float Chest = 0.42f;
        /// <summary>A bomb's fuse sticks out on top, so its drawing hangs this much higher than its middle.</summary>
        private const float Fuse = 0.156f;

        private readonly Dictionary<int, float> _turn = new Dictionary<int, float>(), _lift = new Dictionary<int, float>(), _tops = new Dictionary<int, float>(), _fit = new Dictionary<int, float>();
        private Vector3 _eye, _tint = Vector3.One; private float _t, _dt, _low, _high;
        /// <summary>For drawings with nothing under them.</summary>
        public const float NoFloor = float.NegativeInfinity, NoRoof = float.PositiveInfinity;

        public void Begin(Vector3 eye, float time, float dt) { _eye = eye; _t = time; _dt = dt; Ink.Clear(); Fire.Clear(); FireHeat = 0; }

        // ---------------------------------------------------------------- paper

        /// <summary>A place to stick paper on: upright, turned to the eye.</summary>
        private struct Board
        {
            public Vector3 At, X, Y, N; public float Size;
            public Vector3 On(float x, float y) => At + X * (x * Size) + Y * (y * Size);
        }

        private Board Facing(Vector3 at, float size, float roll = 0)
        {
            Vector3 n = M.Norm(_eye - at, -M.Forward), x = M.Norm(Vector3.Cross(n, M.Up), M.Right), y = Vector3.Cross(x, n);
            if (roll != 0) { float c = M.Cos(roll), s = M.Sin(roll); Vector3 a = x * c + y * s; y = y * c - x * s; x = a; }
            return new Board { At = at, X = x, Y = y, N = n, Size = size };
        }

        /// <summary>One drawing. x and y are its middle, w and h its size, all in board sizes; near moves it to the eye, in metres.</summary>
        private void Put(MeshData m, in Board b, Cut c, float x, float y, float w, float h, float near = 0, float turn = 0, float from = 0, float to = 1)
        {
            float co = M.Cos(turn), si = M.Sin(turn); Vector3 r = (b.X * co + b.Y * si) * (w * b.Size), u = (b.Y * co - b.X * si) * (h * b.Size), at = b.On(x, y) + b.N * near;
            Quad(m, c, at + r * (from - 0.5f), at + r * (to - 0.5f), u * 0.5f, from, to);
        }

        private void Quad(MeshData m, Cut c, Vector3 left, Vector3 right, Vector3 up, float from = 0, float to = 1)
        {
            // As low and as high as an egg around it, whichever way it is turned. Flames may lick the floor.
            float side = (right.Y - left.Y) * 0.5f, mid = (left.Y + right.Y) * 0.5f, foot = up.Y * (1 - 2 * Empty(c)); _high = Math.Max(_high, mid + (float)Math.Sqrt(side * side + up.Y * up.Y * 0.8f));
            if (m == Ink) _low = Math.Min(_low, mid - (float)Math.Sqrt(side * side + foot * foot));
            int o = m.Pos.Count; float u = (int)c % 16 / 16f, v = 1 - ((int)c / 16 + 1) / 8f; const float r = 1 / 16f, s = 1 / 8f, inset = 0.0002f; float a = u + M.Lerp(inset, r - inset, from), z = u + M.Lerp(inset, r - inset, to);
            m.Vert(left - up, _tint, new Vector2(a, v + inset)); m.Vert(left + up, _tint, new Vector2(a, v + s - inset)); m.Vert(right + up, _tint, new Vector2(z, v + s - inset)); m.Vert(right - up, _tint, new Vector2(z, v + inset));
            m.Tris.Add(o); m.Tris.Add(o + 1); m.Tris.Add(o + 2); m.Tris.Add(o); m.Tris.Add(o + 2); m.Tris.Add(o + 3);
        }

        /// <summary>A whole enemy on one piece of paper. Pull at it and the paper tears down the middle.</summary>
        private void Whole(in Board b, Cut c, float w, float h, float pull, float up = 0, bool lit = false)
        {
            if (pull <= 0.02f) { Put(lit ? Fire : Ink, b, c, 0, up * h, w, h); return; }
            float gap = pull * 0.5f / b.Size; Put(Ink, b, c, -gap, up, w, h, 0, pull * 0.3f, 0, 0.5f); Put(Ink, b, c, gap, up, w, h, 0, -pull * 0.3f, 0.5f, 1);
        }

        /// <summary>How much of the picture is empty under the drawing.</summary>
        private static float Empty(Cut c) =>
            c <= Cut.CubeyShut ? 0.18f : c <= Cut.DiscShut ? 0.01f : c <= Cut.MarshSpit ? 0.05f : c < Cut.Worm ? 0 : c <= Cut.WormAway ? 0.03f : c <= Cut.HeadDazed ? 0.1f : c <= Cut.Trunk2 ? 0.09f : c <= Cut.Guts2 ? 0 :
            c <= Cut.ArmLoose ? 0.22f : c <= Cut.ToastyPop ? 0.02f : c <= Cut.LootieBite2 || c == Cut.LootieDazed ? 0.19f : c <= Cut.MagnoShut ? 0.08f : c <= Cut.TickyShut ? 0.03f : c <= Cut.BulbyShut ? 0.04f : 0.08f;

        /// <summary>How far a drawing was lifted to stand on the floor and not in it.</summary>
        public float Lift(int id) => _lift.TryGetValue(id, out float a) ? a : 0;
        /// <summary>How high its highest point is.</summary>
        public float Top(int id) => _tops.TryGetValue(id, out float a) ? a : NoFloor;

        /// <summary>
        /// Moves what was drawn since the two marks out of the floor and out of the ceiling. Where it is taller than the
        /// room it gets smaller. Fast when it has to, slowly on the way back, so it never jumps.
        /// </summary>
        private void Stand(int id, Vector3 at, float floor, float roof, int ink, int fire)
        {
            if (_high < _low) return;
            float room = roof - floor - 0.08f, fit = M.Clamp(room / (_high - _low), 0.35f, 1);
            if (_fit.TryGetValue(id, out float k)) fit = k + M.Clamp(fit - k, -6f * _dt, 0.8f * _dt); _fit[id] = fit;
            float low = floor + 0.02f - (at.Y + (_low - at.Y) * fit), high = roof - 0.06f - (at.Y + (_high - at.Y) * fit), need = Math.Max(low, Math.Min(0, high));
            float a = _lift.TryGetValue(id, out float was) ? was + M.Clamp(need - was, was > high ? -14f * _dt : -3f * _dt, 14f * _dt) : need; _lift[id] = a; _tops[id] = at.Y + (_high - at.Y) * fit + a; if (a == 0 && fit >= 1) return;
            Vector3 Put(Vector3 p) => at + (p - at) * fit + M.Up * a;
            for (int i = ink; i < Ink.Pos.Count; i++) Ink.Pos[i] = Put(Ink.Pos[i]); for (int i = fire; i < Fire.Pos.Count; i++) Fire.Pos[i] = Put(Fire.Pos[i]); if (Fire.Pos.Count > fire) FireAt = Put(FireAt);
        }

        private int Again(int seed) => ((int)(_t * Times) + seed) & 1;
        private float Turn(int id, float by) { _turn.TryGetValue(id, out float a); a = by == 0 ? 0 : (a + by) % (float)(2 * Math.PI); _turn[id] = a; return a; }

        // ---------------------------------------------------------------- all of them

        /// <summary>One enemy. With a floor under it, it stands on that and not in it, and its head stays under the roof.</summary>
        public void Draw(Enemy e, int id, float floor = NoFloor, float roof = NoRoof)
        {
            if (!e.Here) return;
            int ink = Ink.Pos.Count, fire = Fire.Pos.Count; _low = float.PositiveInfinity; _high = NoFloor; One(e, id); Stand(id, e.Pos, floor, roof, ink, fire);
        }

        private void One(Enemy e, int id)
        {
            bool dazed = e.Stun > 0, struck = !dazed && (e.State == FoeState.Strike || e.State == FoeState.Angry), mad = !dazed && (e.Late || struck || e.State == FoeState.Warn || e.State == FoeState.Hold), shut = !mad && !dazed && (_t + id * 1.3f) % 3.7f < 0.14f;
            float size = Wide[(int)e.Kind] * e.Size / Sim.SizeOf(e.Kind), w = 1, h = 1, roll = dazed ? 0.28f * M.Sin(_t * 7) : 0.07f * M.Sin(_t * (mad ? 19 : 2.6f) + id); int k = Again(id); float up = 0; bool lit = false; Cut c;
            Cut Pick(Cut calm, Cut angry, Cut daze, Cut blink) => dazed ? daze : shut ? blink : (mad ? angry : calm) + k;
            switch (e.Kind)
            {
                case Foe.Cubey:
                    c = Pick(Cut.Cubey, Cut.CubeyMad, Cut.CubeyDazed, Cut.CubeyShut); roll += Turn(id, struck ? -13f * _dt : 0); float hop = (float)Math.Abs(Math.Sin(_t * 3.2 + id)); if (!dazed && !struck) { h = 0.86f + 0.2f * hop; w = 1.12f - 0.18f * hop; } break;
                case Foe.Disc: c = Pick(Cut.Disc, Cut.DiscMad, Cut.DiscDazed, Cut.DiscShut); roll += Turn(id, struck ? 20f * _dt : 0); if (!struck && !dazed) w = 0.55f + 0.45f * Math.Abs(M.Cos(_t * (mad ? 0 : 0.9f) + id)); break;
                case Foe.Marsh:
                    c = Pick(Cut.Marsh, Cut.MarshMad, Cut.MarshDazed, Cut.MarshShut); float soft = 0.07f * M.Sin(_t * 4 + id); if (!dazed && e.State == FoeState.Warn) { float s = M.Clamp01(e.T / 0.75f); soft = e.T > 0.42f && e.T < 0.6f && e.Shots < 3 ? -0.14f : 0.16f * M.Sin(s * 3.14f); if (soft < 0) c = Cut.MarshSpit; }
                    w = 1 + soft; h = 1 - soft; break;
                case Foe.Bomby: c = Bomby(e, id, dazed, struck, mad, shut, k, ref roll, ref w, ref h, ref size); break;
                case Foe.Shreddy: Worm(e, id, dazed, mad, k); return;
                case Foe.Toasty:
                    c = Pick(Cut.Toasty, Cut.ToastyMad, Cut.ToastyDazed, Cut.ToastyShut); up = 0.135f; if (dazed) break;
                    // The spring winds up, the slices jump, and it bounces after them.
                    if (e.State == FoeState.Warn) { float s = M.Clamp01(e.T / 0.9f); h = 1 - 0.2f * s; w = 1 + 0.12f * s; if (e.T > 0.45f) c = Cut.ToastyPop; } else if (struck) { float s = Math.Max(0, 1 - e.T / 0.5f); h = 1 + 0.25f * s * M.Cos(e.T * 26); w = 1 - 0.12f * s * M.Cos(e.T * 26); }
                    break;
                case Foe.Lootie:
                    // Turns and bobs like any other piece of scrap, until you are close.
                    if (!dazed && e.State == FoeState.Drift) { c = Cut.LootieHide; roll = 0; size *= 0.33f; w = 0.1f + 0.9f * Math.Abs(M.Cos(_t * 1.92f + id)); break; }
                    c = dazed ? Cut.LootieDazed : (e.State == FoeState.Angry ? Cut.LootieRun : Cut.LootieBite) + k; if (e.State == FoeState.Warn && !dazed) size *= 0.33f + 0.67f * M.Clamp01(e.T / 0.16f); if (e.State == FoeState.Angry && !dazed) { roll = 0.2f * M.Sin(_t * 9); h = 0.92f + 0.12f * Math.Abs(M.Sin(_t * 9)); } break;
                case Foe.Magno: c = Pick(Cut.Magno, struck ? Cut.MagnoOn : Cut.MagnoMad, Cut.MagnoDazed, Cut.MagnoShut); if (struck) { h = 1 + 0.07f * M.Sin(_t * 24); w = 1 - 0.07f * M.Sin(_t * 24); } break;
                case Foe.Ticky:
                    c = Pick(Cut.Ticky, Cut.TickyRing, Cut.TickyDazed, Cut.TickyShut); up = 0.06f; if (dazed) break;
                    if (mad) { c = Cut.TickyRing + ((int)(_t * 16) & 1); roll = 0.16f * M.Sin(_t * 46); size *= 1 + 0.2f * M.Clamp01(e.T / Sim.AlarmTime); } else { roll = 0.13f * (((int)(_t * 2) & 1) * 2 - 1); h = 1 + 0.03f * M.Sin(_t * 12.6f); } break;
                case Foe.Bulby:
                    c = Pick(Cut.Bulby, Cut.BulbyMad, Cut.BulbyDazed, Cut.BulbyShut); if (dazed) break; if (c == Cut.BulbyLit) c = Cut.BulbyMad;
                    // Glows brighter and brighter and never flickers: that would hurt real eyes.
                    if (e.State == FoeState.Warn) { size *= 1 + 0.25f * M.Clamp01(e.T / Sim.FlashAt); if (e.T > 0.4f) { c = Cut.BulbyLit; lit = true; } } else if (struck) { c = e.T < 0.35f ? Cut.BulbyFlash : Cut.BulbyLit; lit = true; } break;
                case Foe.Boxy:
                    // Only a box while you look at it. Well, almost.
                    up = 0.07f; bool still = !dazed && !struck && !e.Late; if (still) roll = 0; c = dazed ? Cut.BoxyDazed : !still ? Cut.BoxyMad + k : e.Trick == 1 && (_t + id * 1.7f) % 4.3f > 0.45f ? Cut.Boxy : Cut.BoxyPeek + k; if (struck) h = 1 + 0.1f * M.Sin(_t * 30); break;
                default: Corrupt(e, id, size, dazed, mad, struck || e.Late && !dazed, k); return;
            }
            if (e.Kind == Foe.Bomby) up = Fuse;
            if (e.Kind == Foe.Cubey && !dazed && e.Lap > 0.05f) { size *= 1 - 0.29f * Math.Min(1, e.Lap / Sim.CubeGap); for (int i = -1; i <= 1; i++) Whole(Facing(Sim.CubeAt(e, i), size, roll * (i == 0 ? 1 : i * 0.8f) + i), c, w, h, 0); return; }
            Whole(Facing(e.Pos, size, roll), c, w, h, dazed ? e.Pull : 0, up, lit);
        }

        private Cut Bomby(Enemy e, int id, bool dazed, bool struck, bool mad, bool shut, int k, ref float roll, ref float w, ref float h, ref float size)
        {
            float hop = (float)Math.Abs(Math.Sin(_t * 3.6 + id)), spin = 0;
            if (dazed) { Turn(id, 0); return Cut.BombyDazed; }
            if (e.Trick == Sim.Rolls && e.State != FoeState.Drift) spin = -(struck ? 17f : 4f + 14f * e.T) * _dt;
            roll += Turn(id, spin); if (spin != 0) return Cut.BombyMad + k;
            if (e.State == FoeState.Warn && e.Trick == Sim.Throws)
            {
                // The lid pops up and the bombs jump out one by one.
                float kick = e.Shots < 3 ? M.Clamp01(1 - (e.T - 0.32f) / 0.2f) : 0; w = 1 + 0.16f * kick; h = 1 - 0.18f * kick; roll = 0; return e.T > 0.25f || e.Shots < 3 ? Cut.BombyOpen : Cut.BombyMad + k;
            }
            if (mad) { size *= 1 + 0.12f * (0.5f + 0.5f * M.Sin(e.T * e.T * 40)); if (struck) { w = 0.86f; h = 1.2f; } return M.Sin(e.T * (10 + e.T * 16)) > 0 || struck ? Cut.BombyHot : Cut.BombyMad + k; }
            h = 0.88f + 0.16f * hop; w = 1.1f - 0.14f * hop; return shut ? Cut.BombyShut : Cut.Bomby + k;
        }

        /// <summary>A bomb that Bomby threw.</summary>
        public void Bomb(in Blast b, int id)
        {
            float beat = 1 + 0.16f * Math.Abs(M.Sin(_t * (10 + 14 * M.Clamp01(1.4f - b.Fuse)))); bool still = b.HeldBy >= 0; Board at = Facing(b.Pos, 0.62f * beat, still ? 0 : (_t * 7 + id * 2) % 6.283f);
            Put(Ink, at, b.Fuse < 0.8f || (int)(_t * 8) % 3 == 0 ? Cut.MiniHot : Cut.Mini, 0, Fuse, 1, 1);
        }

        private readonly Enemy _self = new Enemy();
        /// <summary>The monster you play, as the mirror shows it: no bigger than an ape, because that is who is inside. Of the worm there is only room for the head.</summary>
        public void Self(Foe kind, Vector3 at, int id = 77, float floor = NoFloor, float roof = NoRoof)
        {
            if (kind == Foe.Shreddy) { int ink = Ink.Pos.Count; _low = float.PositiveInfinity; _high = NoFloor; Whole(Facing(at, 1.25f, 0.06f * M.Sin(_t * 3)), Cut.Worm + Again(id), 1, 1, 0); Stand(id, at, floor, roof, ink, Fire.Pos.Count); return; }
            _self.Kind = kind; _self.Pos = kind == Foe.Corrupt ? at + M.Down * 0.35f : at; _self.Size = Sim.SizeOf(kind) * 0.44f; Draw(_self, id, floor, roof);
        }

        /// <summary>What is in the air: a slice of toast, goo, and what you throw when you are the monster.</summary>
        public void Shot(in Shot s, int id)
        {
            if (s.Mine == 1) { Whole(Facing(s.Pos, 1.05f, _t * 11 * (id % 2 * 2 - 1) + id), Cut.CubeyMad + Again(id), 1, 1, 0); return; }
            if (s.Mine == 2) { Whole(Facing(s.Pos, 0.95f, _t * 22), Cut.DiscMad + Again(id), 1, 1, 0); return; }
            if (s.Toast) { Put(Ink, Facing(s.Pos, 0.56f, _t * 6 * (id % 2 * 2 - 1) + id), Cut.Toast, 0, 0, 1, 1); return; }
            Board b = Facing(s.Pos, 0.5f, _t * 5 + id); float w = 1 + 0.2f * M.Sin(_t * 30 + id); Put(Ink, b, Cut.Goo + Again(id), 0, 0, w, 2 - w);
        }

        /// <summary>
        /// Every ring of the worm is a round piece of paper, and behind each hangs a slightly bigger black one, so together
        /// they have one thick outline, whichever way it bends. Where the worm comes at you or swims away the black ones hang
        /// further back, behind the next rings too, or it would look striped.
        /// </summary>
        private void Worm(Enemy e, int id, bool dazed, bool mad, int k)
        {
            const float fat = 1.35f, cell = 512f / 472f; int n = e.Rings.Length; Vector3 last = e.Rings[0];
            for (int i = 1; i < n; i++)
            {
                float f = i / (n - 1f), r = fat * (1 + 0.05f * M.Sin(i * 1.1f - _t * 6)) * (f > 0.55f ? M.Lerp(1, 0.6f, (f - 0.55f) / 0.45f) : 1); Vector3 p = e.Rings[i], along = M.Norm(last - p, M.Up); last = p;
                // It never stops wriggling, least of all in the middle.
                p += M.Norm(Vector3.Cross(along, M.Up), M.Right) * (0.27f * M.Sin(_t * 5 - i * 0.62f) * M.Clamp01(i / 5f)); Board b = Facing(p, 2 * r * cell, dazed ? 0 : 0.25f * M.Sin(i * 2.4f)); float back = -0.04f * i;
                float hang = 0.57f + 1.75f * Math.Abs(Vector3.Dot(along, b.N)), grow = 1 + hang / Math.Max(0.5f, (_eye - p).Length()); Put(Ink, b, Cut.WormInk, 0, 0, grow, grow, back - hang);
                if (i == n - 1) { Put(Ink, b, Cut.Tail, 0, 0, 1, 1, back - 0.02f, (float)Math.Atan2(-Vector3.Dot(-along, b.X), Vector3.Dot(-along, b.Y))); continue; }
                Put(Ink, b, i % 5 == 3 ? Cut.RingRough : i % 2 == 0 ? Cut.Ring : Cut.RingBare, 0, 0, 1, 1, back);
            }
            Vector3 at = e.Rings[0]; bool chew = e.State == FoeState.Hold && !dazed; float sway = dazed ? 0.3f * M.Sin(_t * 6) : chew ? 0.22f * M.Sin(_t * 31) : 0.08f * M.Sin(_t * 3 + id); Board h = Facing(at, Wide[(int)Foe.Shreddy] * (1 + (mad ? 0.05f * M.Sin(_t * 17) : 0)), sway);
            float look = Vector3.Dot(e.Aim, h.N); const float near = 0.54f;
            if (dazed || look > 0.42f || chew) { Cut c = dazed ? Cut.WormDazed : chew ? (int)(_t * 9) % 2 == 0 ? Cut.WormChew : Cut.WormMad : (mad ? Cut.WormMad : Cut.Worm) + k; if (dazed && e.Pull > 0.02f) { Whole(new Board { At = h.At + h.N * near, X = h.X, Y = h.Y, N = h.N, Size = h.Size }, c, 1, 1, e.Pull); return; } Put(Ink, h, c, 0, 0.098f, 1, 1, near); return; }
            if (look < -0.6f) { Put(Ink, h, Cut.WormAway, 0, 0.098f, 1, 1, near); return; }
            // On its way past: the drawing from the side, turned the way it goes, eyes up.
            Vector3 x = M.Norm(e.Aim - h.N * look, h.X), y = Vector3.Cross(x, h.N); if (y.Y < 0) y = -y; y *= h.Size * 0.5f;
            Quad(Ink, mad || M.Sin(_t * 2.2f) > 0.6f ? Cut.WormSideMad : Cut.WormSide, at + h.N * near - x * (h.Size * 0.56f), at + h.N * near + x * (h.Size * 0.44f), y);
        }

        /// <summary>What is left of an ape. Nothing on it is joined to anything else any more, and all of it is on fire.</summary>
        private void Corrupt(Enemy e, int id, float size, bool dazed, bool mad, bool lunge, int k)
        {
            // It jerks from one place to the next, like a bad tape.
            int beat = (int)(_t * 11); float Jerk(int s) => mad && MeshData.Hash(new Vector3(beat, s, id)) > 0.72f ? (MeshData.Hash(new Vector3(s, beat, 7)) - 0.5f) * 0.16f : 0;
            float pull = dazed ? e.Pull * 0.5f / size : 0, breath = 0.012f * M.Sin(_t * 3.1f), swing = 0.09f * M.Sin(_t * 1.9f), big = lunge ? 1.12f : 1; Board b = Facing(e.Pos + M.Up * (Chest * size), size * big, dazed ? 0.2f * M.Sin(_t * 7) : 0.04f * M.Sin(_t * 1.4f));
            float burn = (mad ? 1.12f : dazed ? 0.62f : 1) * (e.Late ? 1.2f : 1); int f = (int)(_t * 9) % 4;
            // Two jagged layers from the shoulders up, all the way round its head, and a bit on everything else that is left.
            Put(Fire, b, Cut.Fire + f, 0, -0.33f + 0.75f * burn, 1.59f, 1.59f * burn, -0.16f); FireAt = b.On(0, 0.35f); FireHeat = burn * (0.86f + 0.14f * M.Sin(_t * 23) * M.Sin(_t * 7.3f));
            if (!Blood) _tint = new Vector3(0.2f);
            float reach = lunge ? 0.5f : dazed ? -0.55f : 0.25f + 0.1f * M.Sin(_t * 2.4f), other = lunge ? 0.42f : dazed ? -0.6f : 0.25f + 0.09f * M.Sin(_t * 2.1f + 2);
            // The left arm ends in rags. The right one comes off half way, and its hand goes on without it.
            Vector2 sl = new Vector2(-0.25f - pull, -0.49f + breath), sr = new Vector2(0.24f + pull, -0.5f + breath), dl = new Vector2(-M.Cos(reach), M.Sin(reach)), dr = new Vector2(M.Cos(other), M.Sin(other));
            Arm(b, Cut.ArmTorn, sl, dl, 0.03f, Jerk(1)); Arm(b, Cut.ArmBone, sr, dr, 0.03f, Jerk(2));
            float hang = other - (dazed ? -0.35f : lunge ? 0.37f : 0.72f) - 0.16f * M.Sin(_t * 3.3f), off = 0.1f + 0.05f * M.Sin(_t * 2.7f) + pull; Vector2 at = sr + dr * (0.66f + off) + new Vector2(0, 0.03f * M.Sin(_t * 4.3f)), dh = new Vector2(M.Cos(hang), M.Sin(hang)); Arm(b, Cut.ArmLoose, at, dh, 0.05f, Jerk(3));
            Vector2 p = sl + dl * 0.42f; Flame(b, (f + 1) % 4, p.X, p.Y + 0.15f * burn, 0.36f, 0.41f * burn, -0.06f); p = sr + dr * 0.36f; Flame(b, (f + 2) % 4, p.X, p.Y + 0.13f * burn, 0.32f, 0.37f * burn, -0.06f); p = at + dh * 0.36f; Flame(b, f, p.X, p.Y + 0.16f * burn, 0.4f, 0.46f * burn, -0.06f);
            // Guts swing behind the rags of its belly. Knocked out it sits on them, with its chest where your hands are.
            if (Blood) Put(Ink, b, Cut.Guts + k, 0.01f + swing * 0.9f, (dazed ? -0.95f : -1.16f) + breath, dazed ? 0.85f : 0.6f, dazed ? 0.42f : 0.66f, 0.05f, dazed ? 0 : swing * 1.4f); Put(Ink, b, Cut.Trunk + k, Jerk(4), -0.7f + breath, 1, 1, 0.09f, swing * 0.3f);
            _tint = Vector3.One; float nod = (dazed ? 0.3f * M.Sin(_t * 6) : -0.1f + 0.06f * M.Sin(_t * (mad ? 16 : 2.2f))), hx = Jerk(5) - pull * 0.4f, hy = -0.03f + 0.02f * M.Sin(_t * 3.1f + 1) + pull * 0.5f; Put(Ink, b, dazed ? Cut.HeadDazed : (mad ? Cut.HeadMad : Cut.Head) + k, hx, hy, 1.06f, 1.06f, 0.14f, nod);
        }

        private void Flame(in Board b, int f, float x, float y, float w, float h, float near) { Vector3 was = _tint; _tint = Vector3.One; Put(Fire, b, Cut.Fire + f, x, y, w, h, near); _tint = was; }

        private void Arm(in Board b, Cut c, Vector2 from, Vector2 way, float near, float jerk)
        {
            Vector3 x = (b.X * way.X + b.Y * way.Y) * b.Size, y = Vector3.Cross(M.Norm(x, b.X), b.N) * (b.Size * 0.5f); if (Vector3.Dot(y, b.Y) < 0) y = -y;
            Vector3 at = b.On(from.X + jerk, from.Y) + b.N * near; Quad(Ink, c, at, at + x, y);
        }
    }
}
