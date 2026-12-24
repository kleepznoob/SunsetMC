using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// The stepping stones through a stage, worked out from its path. Bots hop along it, and the autopilot
    /// that proves a stage can be finished follows the same stops with real hands.
    /// </summary>
    public sealed class Route
    {
        public struct Stop
        {
            public Vector3 Pos;
            /// <summary>Moving block this stop rides on, or -1.</summary>
            public int Rides;
            public int Chunk;
            /// <summary>Boost ring at this stop, or -1. Rings are flown through, not stood on.</summary>
            public int Ring;
            public float Along;
        }

        public readonly List<Stop> Stops = new List<Stop>();
        private readonly CollisionWorld _world;

        public Route(CollisionWorld world)
        {
            _world = world;
            MapDef map = world.Map;
            var raw = new List<Stop>();
            for (int i = 0; i < map.Path.Count; i++)
            {
                if (Ground(map.Path[i], map.PathChunk[i], out Stop s)) raw.Add(s);
            }
            for (int i = 0; i < map.Spots.Count; i++)
            {
                if (map.Spots[i].Kind != SpotKind.BoostRing) continue;
                raw.Add(new Stop { Pos = map.Spots[i].Pos, Rides = -1, Ring = i, Chunk = map.Spots[i].Chunk, Along = map.Progress(map.Spots[i].Pos, out _) });
            }
            // Insertion sort keeps equal stops in the order they were written.
            for (int i = 1; i < raw.Count; i++)
                for (int j = i; j > 0 && raw[j].Along < raw[j - 1].Along; j--) { Stop t = raw[j]; raw[j] = raw[j - 1]; raw[j - 1] = t; }

            for (int i = 0; i < raw.Count; i++)
            {
                if (i > 0) Fill(raw[i - 1], raw[i]);
                Stops.Add(raw[i]);
            }
        }

        private bool Ground(Vector3 p, int chunk, out Stop stop)
        {
            stop = new Stop { Pos = p, Rides = -1, Ring = -1, Chunk = chunk, Along = _world.Map.Progress(p, out _) };
            for (int i = 0; i < _world.ShapeCount; i++)
            {
                Shape s = _world.Map.Shapes[i];
                if (s.Mover < 0) continue;
                Vector3 top = s.Pos + M.Up * s.Half.Y, d = _world.Map.Movers[s.Mover].Travel;
                float t = M.Clamp01(Vector3.Dot(p - top, d) / Math.Max(1e-4f, d.LengthSquared()));
                if ((top + d * t - p).Length() < 1.3f) { stop.Rides = i; stop.Pos = top; return true; }
            }
            if (!_world.SphereCast(p + M.Up * 0.6f, p + M.Down * 0.9f, 0.05f, out Hit h) || h.Normal.Y < 0.5f) return false;
            stop.Pos = h.Center + M.Down * 0.05f;
            return true;
        }

        private void Fill(Stop a, Stop b)
        {
            if (a.Rides >= 0 || b.Rides >= 0 || a.Ring >= 0 || b.Ring >= 0) return;
            float d = (b.Pos - a.Pos).Length();
            int n = (int)(d / 2.9f);
            for (int k = 1; k <= n; k++)
            {
                float t = k / (n + 1f);
                Vector3 p = Vector3.Lerp(a.Pos, b.Pos, t);
                if (!_world.SphereCast(p + M.Up * 1.0f, p + M.Down * 1.4f, 0.12f, out Hit h) || h.Normal.Y < 0.7f || h.T < 0.02f) continue;
                if (Math.Abs(h.Center.Y - 0.12f - p.Y) > 0.6f || !Wide(h.Center) || _world.Nearest(h.Center + M.Up * 0.5f, 0.1f, out _) < 0) continue;
                Stops.Add(new Stop { Pos = h.Center + M.Down * 0.12f, Rides = -1, Ring = -1, Chunk = a.Chunk, Along = M.Lerp(a.Along, b.Along, t) });
            }
        }

        /// <summary>True when there is room for a landing, not just a sliver of edge.</summary>
        private bool Wide(Vector3 p)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 o = p + new Vector3(i < 2 ? (i * 2 - 1) * 0.55f : 0, 0.5f, i < 2 ? 0 : (i * 2 - 5) * 0.55f);
                if (!_world.SphereCast(o, o + M.Down * 1.1f, 0.1f, out Hit h) || h.T < 0.01f) return false;
            }
            return true;
        }

        /// <summary>Where a stop is at a given time. Moving platforms move their stops.</summary>
        public Vector3 At(int i, double time)
        {
            Stop s = Stops[M.Clamp(i, 0, Stops.Count - 1)];
            if (s.Rides < 0) return s.Pos;
            Shape sh = _world.Map.Shapes[s.Rides];
            return sh.Pos + M.Up * sh.Half.Y + _world.Map.Movers[sh.Mover].Offset(time);
        }

        /// <summary>First place in a section that is safe to stand on.</summary>
        public int FirstIn(int chunk)
        {
            for (int i = 0; i < Stops.Count; i++) if (Stops[i].Chunk >= chunk && Stops[i].Rides < 0 && Stops[i].Ring < 0) return i;
            return Stops.Count - 1;
        }

        /// <summary>Closest stop to a point that is not above it.</summary>
        public int Nearest(Vector3 p, double time)
        {
            int best = 0; float bd = 1e9f;
            for (int i = 0; i < Stops.Count; i++)
            {
                Vector3 to = At(i, time) - p;
                // Something overhead is close, but you cannot get there from here.
                float d = to.LengthSquared() + (to.Y > 1f ? 400f : 0f);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }
    }
}
