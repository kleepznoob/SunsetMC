using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// Blood that flies, lands, sticks and runs; stumps that spurt; flesh that stretches before it gives; guts that
    /// hang between two halves. It reads the game but never changes it, so it can be turned to confetti or off.
    /// </summary>
    public sealed class Gore
    {
        public const int MaxDrops = 520, MaxStains = 340, MaxRopes = 6;

        public struct Drop { public Vector3 Pos, From, Vel; public float Size, Life; public int Hue; }

        /// <summary>A puff of fine spray that hangs for a moment.</summary>
        public struct Puff { public Vector3 Pos, Vel; public float Size, Life, Turn; }

        /// <summary>
        /// Blood on a surface. Along is the way it was flying when it hit, which decides how the spatter points.
        /// Drip is how far it has run down a wall; pools keep growing until they reach Full.
        /// </summary>
        public struct Stain { public Vector3 Pos, Normal, Along; public float Size, Full, Room, Drip, Run, Age; public int Shape, Seed, Hue; public bool Slant, Pool; }

        /// <summary>A gut: hangs between two body parts until it is pulled too far.</summary>
        public sealed class Rope
        {
            public readonly Vector3[] P = new Vector3[12], Last = new Vector3[12];
            public Gib A, B;
            public float Life = 14f, Length = 1.1f;
        }

        /// <summary>Raw strings of flesh across a joint that is being pulled open right now.</summary>
        public struct Strand { public Vector3 A, B; public float Size; public bool Skin; }

        /// <summary>0 blood, 1 confetti, 2 nothing.</summary>
        public int Style;
        public readonly List<Drop> Drops = new List<Drop>(MaxDrops);
        public readonly List<Puff> Mist = new List<Puff>();
        public readonly List<Stain> Stains = new List<Stain>(MaxStains);
        public readonly List<Rope> Ropes = new List<Rope>();
        public readonly List<Strand> Strands = new List<Strand>();
        /// <summary>Blood on the player's own eyes, 0 to 1.</summary>
        public float Lens;
        /// <summary>Changes whenever the stains do, so the view knows when to rebuild them.</summary>
        public int StainVersion;

        private readonly Rng _rng = new Rng(77);
        private int _next, _tick;
        private float _pulse, _run;
        private double _last;

        public void Clear() { Drops.Clear(); Mist.Clear(); Stains.Clear(); Ropes.Clear(); Strands.Clear(); _next = 0; Lens = 0; StainVersion++; _last = 0; }

        private Vector3 Spray(float s) => new Vector3(_rng.Range(-s, s), _rng.Range(-s, s), _rng.Range(-s, s));

        /// <summary>Throws n drops from a point, roughly along a direction.</summary>
        public void Burst(Vector3 at, Vector3 along, float spread, int n, float size = 0.012f)
        {
            if (Style == 2) return;
            if (n >= 14 && Style == 0) for (int i = 0; i < Math.Min(5, n / 14) && Mist.Count < 24; i++) Mist.Add(new Puff { Pos = at + Spray(0.05f), Vel = along * 0.3f + Spray(spread * 0.35f), Size = _rng.Range(0.09f, 0.2f), Life = _rng.Range(0.25f, 0.5f), Turn = _rng.Range(0, 6.28f) });
            for (int i = 0; i < n && Drops.Count < MaxDrops; i++)
                Drops.Add(new Drop { Pos = at, From = at, Vel = along * _rng.Range(0.35f, 1.1f) + Spray(spread) + M.Up * _rng.Range(0, spread * 0.5f), Size = size * (0.22f + 1.1f * (float)Math.Pow(_rng.Value(), 4)), Life = 3f, Hue = _rng.Int(1000) });
        }

        public void Step(Sim sim, List<Ev> events, float dt)
        {
            Strands.Clear(); _world = sim.World;
            if (Style == 2) { if (Drops.Count + Stains.Count + Ropes.Count > 0) Clear(); return; }
            _pulse += dt; _tick++;
            if (Lens > 0) Lens = Math.Max(0, Lens - dt * 0.45f);
            foreach (Ev e in events) React(sim, e);
            Bleed(sim, dt);
            for (int i = Mist.Count - 1; i >= 0; i--) { Puff q = Mist[i]; q.Life -= dt; q.Pos += q.Vel * dt; q.Vel *= 1 - 3f * dt; q.Size += dt * 0.35f; if (q.Life <= 0) Mist.RemoveAt(i); else Mist[i] = q; }
            Stretch(sim);
            Fly(sim, dt);
            Settle(sim, dt);
            foreach (Rope r in Ropes) Swing(sim, r, dt);
            for (int i = Ropes.Count - 1; i >= 0; i--) if (Ropes[i].Life <= 0) Ropes.RemoveAt(i);
        }

        private void React(Sim sim, in Ev e)
        {
            Ape a = e.Ape >= 0 && e.Ape < sim.Apes.Count ? sim.Apes[e.Ape] : null;
            switch (e.Kind)
            {
                case EvKind.Hurt:
                    if (e.Arg == (int)Cause.Water) return;
                    Burst(e.Pos + M.Down * 0.2f, M.ClampMag(e.Dir * 0.35f, 4f), 2.4f, (int)(10 + 14 * M.Clamp01(e.Power)));
                    Soak(a, 0.18f);
                    if (a != null && a.Id == 0) Lens = Math.Min(1, Lens + 0.35f);
                    break;
                case EvKind.RipArm:
                    Burst(e.Pos, M.ClampMag(e.Dir, 5f), 2.2f, 90, 0.013f); Burst(e.Pos, M.Up * 3f, 1.2f, 20, 0.017f); Paint(e.Pos, M.ClampMag(e.Dir, 1), 7);
                    Soak(a, 0.4f); Splash(sim, e.Pos, 0.45f);
                    break;
                case EvKind.RipHead:
                    Burst(e.Pos + M.Down * 0.15f, M.Up * 6.5f, 1.3f, 100, 0.013f); Burst(e.Pos, Vector3.Zero, 3f, 30); Paint(e.Pos, M.Up * 0.4f, 8);
                    Soak(a, 0.6f); Splash(sim, e.Pos, 0.6f);
                    break;
                case EvKind.RipHalf:
                    Burst(e.Pos, M.Up * 2f, 3.6f, 150, 0.014f); Burst(e.Pos, M.Down * 2f, 1.5f, 50, 0.02f);
                    Splash(sim, e.Pos, 0.9f); Tie(sim, e.Ape); Paint(e.Pos, M.Down * 0.5f, 18);
                    break;
                case EvKind.Death:
                    if (e.Arg == (int)Cause.Water) return;
                    Burst(e.Pos, M.ClampMag(e.Dir * 0.3f, 4f) + M.Up * 2f, 4.2f, 150, 0.014f);
                    if (e.Ape == 0) Lens = 1; Splash(sim, e.Pos, 0.35f); Paint(e.Pos, M.Down * 0.3f, 14);
                    break;
                case EvKind.FoeRip:
                    Burst(e.Pos, M.Up, 4f, 130, 0.014f); Splash(sim, e.Pos, 0.8f); Paint(e.Pos, M.Down * 0.3f, 12);
                    break;
                case EvKind.Shove:
                    if (e.Power > 0.5f) Burst(e.Pos, M.ClampMag(e.Dir * 0.4f, 3f), 1f, 5, 0.008f);
                    break;
                case EvKind.Regrow: case EvKind.Respawn: if (a != null) a.Soak = 0; break;
                case EvKind.Splash: if (a != null) a.Soak = 0; break;
            }
        }

        private static void Soak(Ape a, float n) { if (a != null) a.Soak = Math.Min(1, a.Soak + n); }

        /// <summary>Everyone standing close enough gets some on them.</summary>
        private void Splash(Sim sim, Vector3 at, float n)
        {
            foreach (Ape a in sim.Apes)
            {
                float d = (a.Head - at).Length();
                if (d > 1.7f || !a.Alive) continue;
                Soak(a, n * (1 - d / 2f));
                if (a.Id == 0) Lens = Math.Min(1, Lens + n * (1 - d / 2f));
            }
        }

        private void Bleed(Sim sim, float dt)
        {
            // Two beats a second, like something is still pumping.
            float beat = (float)Math.Pow(Math.Max(0, Math.Sin(_pulse * 12.5)), 3);
            foreach (Ape a in sim.Apes)
            {
                if (a.Soak > 0) a.Soak = Math.Max(0, a.Soak - dt * 0.012f);
                if (!a.Alive || a.Finished) continue;
                for (int k = 0; k < 2; k++)
                {
                    bool left = k == 0;
                    if (left ? a.LeftArm : a.RightArm) continue;
                    Vector3 s = a.Shoulder(left), o = M.Norm(M.Flat(s - a.Head), M.Right);
                    if (a.Bleed > 0) { if (_rng.Chance(beat * 0.9f)) Burst(s, o * 2.6f + M.Up * 1.4f + a.Vel * 0.7f, 0.5f, 3, 0.011f); }
                    else if (_rng.Chance(dt * 1.5f)) Burst(s, a.Vel * 0.7f, 0.15f, 1, 0.01f);
                }
                if (a.Hp < 35 && !a.IsDummy && _rng.Chance(dt * 4f)) Burst(a.Chest, a.Vel * 0.7f, 0.3f, 1, 0.01f);
            }
            // Corrupt has been dripping since before you met it.
            foreach (Enemy e in sim.Enemies) if (e.Kind == Foe.Corrupt && e.Here && _rng.Chance(dt * (e.Stun > 0 ? 26f : 12f))) Burst(e.Pos + new Vector3(_rng.Range(-0.5f, 0.5f), _rng.Range(-1.3f, -0.5f), _rng.Range(-0.2f, 0.2f)) * (e.Size / 0.6f), e.Vel * 0.3f, 0.3f, 1, 0.014f);
            foreach (Gib g in sim.Gibs)
            {
                if (g.Part == Part.Junk || g.Part == Part.Bone || g.Part == Part.Eye) continue;
                if (g.HeldBy < 0 && !g.Pooled && g.Age > 0.3f && g.Vel == Vector3.Zero && Style == 0) { g.Pooled = true; if (g.Age < 9f) Puddle(sim, g.Pos, g.Organ ? _rng.Range(0.05f, 0.1f) : g.Part == Part.ArmL || g.Part == Part.ArmR ? 0.2f : _rng.Range(0.28f, 0.42f)); }
                float wet = 1 - g.Age / 5f;
                if (wet <= 0 || !_rng.Chance(dt * (g.Organ ? 7f : 26f) * wet)) continue;
                Vector3 vel = g.HeldBy >= 2 ? sim.Apes[(g.HeldBy - 2) / 2].Vel : g.HeldBy >= 0 ? sim.Me.Vel : g.Vel;
                Burst(g.Pos, vel * 0.5f + M.Rotate(g.Rot, M.Down) * 0.8f, 0.6f, 1, 0.01f);
            }
        }

        private void Stretch(Sim sim)
        {
            foreach (Ape a in sim.Apes)
            {
                if (!a.Alive) continue;
                if (a.StretchL > 0.03f) Fibres(a.Shoulder(true), a.StretchL, a.HandL - a.Shoulder(true), a.Id);
                if (a.StretchR > 0.03f) Fibres(a.Shoulder(false), a.StretchR, a.HandR - a.Shoulder(false), a.Id + 9);
                if (a.StretchHead > 0.03f) Fibres(a.Head + M.Down * 0.16f, a.StretchHead * 0.7f, M.Up, a.Id + 18);
                if (a.StretchBody > 0.03f) { Fibres(a.Chest + M.Down * 0.08f, a.StretchBody, M.Down, a.Id + 27); Fibres(a.Chest + M.Down * 0.08f, a.StretchBody, M.Down, a.Id + 36); }
            }
        }

        private void Fibres(Vector3 root, float len, Vector3 dir, int seed)
        {
            dir = M.Norm(dir, M.Down);
            for (int i = 0; i < 9; i++)
            {
                // Fibres go one by one, thin ones first.
                float hold = 0.16f + 0.5f * MeshData.Hash(new Vector3(i, seed, 4)), thick = 0.006f + 0.02f * hold;
                var o = new Vector3(MeshData.Hash(new Vector3(i, seed, 1)) - 0.5f, MeshData.Hash(new Vector3(i, seed, 2)) - 0.5f, MeshData.Hash(new Vector3(i, seed, 3)) - 0.5f) * 0.085f;
                Vector3 a = root + o, b = root + dir * len + o * 0.8f; bool skin = i % 3 == 0;
                if (len < hold) { Strands.Add(new Strand { A = a, B = b, Size = thick * (1 - 0.6f * len / hold), Skin = skin }); continue; }
                float stub = Math.Max(0.02f, hold * 0.3f - (len - hold) * 0.3f);
                Strands.Add(new Strand { A = a, B = a + (dir + M.Down * 0.8f) * stub, Size = thick * 0.6f, Skin = skin }); Strands.Add(new Strand { A = b, B = b + (M.Down * 0.8f - dir) * stub, Size = thick * 0.6f, Skin = skin });
            }
            if (_rng.Chance(M.Clamp01(len * 1.6f))) Burst(root + dir * len * _rng.Value(), dir * 0.6f, 0.7f, 1, 0.009f);
        }

        private void Fly(Sim sim, float dt)
        {
            for (int i = Drops.Count - 1; i >= 0; i--)
            {
                Drop d = Drops[i];
                d.Vel.Y -= 9.81f * dt; d.Vel *= 1 - 0.35f * dt;
                if (Style == 1) d.Vel *= 1 - 2.4f * dt;
                d.Pos += d.Vel * dt; d.Life -= dt;
                // Half of them look for walls each step, which nobody can see and the headset can feel.
                if ((i + _tick) % 2 == 0)
                {
                    if (sim.World.SphereCast(d.From, d.Pos, 0.015f, out Hit h) && h.Normal != Vector3.Zero)
                    {
                        Land(h, d);
                        Drops[i] = Drops[Drops.Count - 1]; Drops.RemoveAt(Drops.Count - 1);
                        continue;
                    }
                    d.From = d.Pos;
                }
                if (d.Life <= 0 || sim.Map.HasWater && d.Pos.Y < sim.Map.WaterY) { Drops[i] = Drops[Drops.Count - 1]; Drops.RemoveAt(Drops.Count - 1); continue; }
                Drops[i] = d;
            }
        }

        private void Land(in Hit h, in Drop d)
        {
            float v = d.Vel.Length(), into = Math.Abs(Vector3.Dot(d.Vel, h.Normal)), size = Math.Max(0.012f, d.Size * (6f + M.Clamp(v * 1.3f, 0, 9f))); Vector3 at = h.Center - h.Normal * 0.012f, along = d.Vel - h.Normal * Vector3.Dot(d.Vel, h.Normal);
            bool wall = Math.Abs(h.Normal.Y) < 0.5f;
            // Drops that land in older blood feed it instead of stacking up.
            for (int i = Stains.Count - 1, n = 0; i >= 0 && n < 70; i--, n++)
            {
                Stain o = Stains[i]; float r = o.Pool ? o.Size * 0.7f : o.Size * 0.8f;
                if (o.Shape != h.Shape || (o.Pos - at).LengthSquared() > r * r || Vector3.Dot(o.Normal, h.Normal) < 0.9f) continue;
                if (!o.Pool) o.Size = Math.Min(Math.Min(0.15f, o.Room), o.Size + size * 0.12f);
                if (wall) o.Run = Math.Min(0.9f, o.Run + size * 1.4f);
                o.Age = Math.Min(o.Age, 4f); Stains[i] = o; StainVersion++;
                return;
            }
            float room = Room(h.Center, h.Normal, size * 3.2f) / 3.2f;
            Put(new Stain { Pos = at, Normal = h.Normal, Along = M.Norm(along, M.Right), Slant = v > 1.5f && along.Length() > into * 1.25f, Size = Math.Min(size, room), Room = room * 1.5f, Shape = h.Shape, Seed = _rng.Int(4096), Hue = d.Hue, Run = wall && size > 0.024f ? size * _rng.Range(1f, 7f) : 0 });
        }

        private void Put(in Stain s)
        {
            if (Stains.Count < MaxStains) Stains.Add(s); else { Stains[_next] = s; _next = (_next + 1) % MaxStains; }
            StainVersion++;
        }

        private CollisionWorld _world;

        /// <summary>The big throws: the sheets of blood that hit whatever is nearby all at once.</summary>
        private void Paint(Vector3 at, Vector3 lean, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 d = M.Norm(Spray(1) + lean, M.Down);
                if (!_world.SphereCast(at, at + d * 2.8f, 0.015f, out Hit h) || h.Normal == Vector3.Zero) continue;
                float near = 1 - h.T * 0.65f, size = _rng.Range(0.05f, 0.15f) * near, room = Room(h.Center, h.Normal, size * 3.2f) / 3.2f, into = Math.Abs(Vector3.Dot(d, h.Normal)); bool wall = Math.Abs(h.Normal.Y) < 0.5f;
                if (room < 0.012f) continue;
                Put(new Stain { Pos = h.Center - h.Normal * 0.012f, Normal = h.Normal, Along = M.Norm(d - h.Normal * Vector3.Dot(d, h.Normal), M.Right), Slant = into < 0.62f, Size = Math.Min(size, room), Room = room, Shape = h.Shape, Seed = _rng.Int(4096), Hue = _rng.Int(1000), Run = wall ? size * _rng.Range(2f, 9f) : 0 });
            }
        }

        /// <summary>How big a splat fits here before it would hang off an edge.</summary>
        private float Room(Vector3 c, Vector3 n, float want)
        {
            Vector3 s = M.Norm(Vector3.Cross(n, Math.Abs(n.Y) > 0.9f ? M.Forward : M.Up), M.Right), t = Vector3.Cross(n, s);
            for (int k = 0; k < 4; k++)
            {
                bool ok = true;
                for (int i = 0; i < 4 && ok; i++) { Vector3 p = c + (i < 2 ? s : t) * (i % 2 == 0 ? want : -want) * 0.8f + n * 0.05f; ok = _world.SphereCast(p, p - n * 0.12f, 0.01f, out _); }
                if (ok) return want;
                want *= 0.6f;
            }
            return want;
        }

        /// <summary>Blood that spreads out from under something lying on the floor.</summary>
        private void Puddle(Sim sim, Vector3 from, float size)
        {
            if (!sim.World.SphereCast(from, from + M.Down * 0.6f, 0.02f, out Hit h) || h.Normal.Y < 0.7f) return;
            float room = Room(h.Center, h.Normal, size * 1.35f) / 1.35f;
            if (room < 0.04f) return;
            Put(new Stain { Pos = h.Center - h.Normal * 0.018f, Normal = h.Normal, Along = M.Rotate(M.Yaw(_rng.Range(0, 360)), M.Forward), Pool = true, Size = 0.03f, Full = Math.Min(size, room), Room = room, Shape = h.Shape, Seed = _rng.Int(4096), Hue = _rng.Int(1000) });
        }

        private void Settle(Sim sim, float dt)
        {
            double now = sim.World.Time; bool moved = _last > 0 && now != _last;
            _run += dt; bool slow = _run > 0.1f; float step = _run; if (slow) _run = 0;
            for (int i = Stains.Count - 1; i >= 0; i--)
            {
                Stain s = Stains[i]; Shape on = sim.World.ShapeAt(s.Shape);
                if (moved && on.Mover >= 0) { Vector3 d = sim.World.MoverDelta(s.Shape, _last, now); if (d != Vector3.Zero) { s.Pos += d; Stains[i] = s; StainVersion++; } }
                if (!slow) continue;
                s.Age += step;
                if (s.Pool && s.Size < s.Full) { s.Size = Math.Min(s.Full, s.Size + step * (0.02f + (s.Full - s.Size) * 0.45f)); StainVersion++; }
                if (s.Drip < s.Run) { s.Drip = Math.Min(s.Run, s.Drip + step * 0.22f); StainVersion++; }
                if (s.Age > 45f || sim.World.IsGone(on.Group)) { Stains[i] = Stains[Stains.Count - 1]; Stains.RemoveAt(Stains.Count - 1); _next = 0; StainVersion++; continue; }
                Stains[i] = s;
            }
            _last = now;
        }

        // ---------------------------------------------------------------- guts

        private void Tie(Sim sim, int ape)
        {
            Gib top = null, low = null;
            for (int i = sim.Gibs.Count - 1; i >= 0; i--)
            {
                Gib g = sim.Gibs[i];
                if (g.Owner != ape) continue;
                if (g.Part == Part.Chest && top == null) top = g; else if (g.Part == Part.Hips && low == null) low = g;
            }
            if (top == null || low == null || Style != 0) return;
            for (int k = 0; k < 2; k++)
            {
                if (Ropes.Count >= MaxRopes) Ropes.RemoveAt(0);
                var r = new Rope { A = top, B = low, Length = 1.0f + k * 0.45f };
                for (int i = 0; i < r.P.Length; i++) r.P[i] = r.Last[i] = Vector3.Lerp(End(top, k), End(low, k), i / (r.P.Length - 1f)) + Spray(0.03f);
                Ropes.Add(r);
            }
        }

        private static Vector3 End(Gib g, int k) => g.Pos + M.Rotate(g.Rot, new Vector3(k * 0.06f - 0.03f, g.Part == Part.Chest ? -0.09f : 0.09f, 0));

        private void Swing(Sim sim, Rope r, float dt)
        {
            r.Life -= dt;
            int k = Ropes.IndexOf(r) % 2, n = r.P.Length; float seg = r.Length / (n - 1);
            if (r.A != null && !sim.Gibs.Contains(r.A)) r.A = null;
            if (r.B != null && !sim.Gibs.Contains(r.B)) r.B = null;
            if (r.A == null && r.B == null && r.Life > 5f) r.Life = 5f;
            if (r.A != null && r.B != null && (End(r.A, k) - End(r.B, k)).Length() > r.Length * 1.5f)
            {
                // It lets go at one end and whips back.
                Burst(End(r.B, k), M.Norm(End(r.A, k) - End(r.B, k), M.Up) * 3f, 1.2f, 16);
                r.B = null;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 p = r.P[i], v = M.ClampMag((p - r.Last[i]) * 0.985f, 0.4f);
                r.Last[i] = p; r.P[i] = p + v + M.Down * (9.81f * dt * dt);
                if (sim.World.Nearest(r.P[i], 0.05f, out Hit h) < 0.03f && h.Normal != Vector3.Zero)
                {
                    sim.World.Resolve(ref r.P[i], 0.03f);
                    r.Last[i] = Vector3.Lerp(r.Last[i], r.P[i], 0.6f);
                }
            }
            for (int it = 0; it < 6; it++)
            {
                if (r.A != null) r.P[0] = End(r.A, k);
                if (r.B != null) r.P[n - 1] = End(r.B, k);
                for (int i = 0; i < n - 1; i++)
                {
                    Vector3 d = r.P[i + 1] - r.P[i]; float l = d.Length();
                    if (l < 1e-5f) continue;
                    Vector3 c = d * ((l - seg) / l * 0.5f);
                    r.P[i] += c; r.P[i + 1] -= c;
                }
            }
        }
    }
}
