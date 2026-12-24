using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// How bots get about in a room. Joins up the stops of a route wherever an ape can walk or jump from one to the
    /// other without going through anything, and knows the shortest way between any two.
    /// </summary>
    public sealed class Nav
    {
        public const float Gravity = 9.81f, HeadHeight = 0.8f;
        private readonly CollisionWorld _world;
        private readonly List<Route.Stop> _stops;
        private readonly int[,] _next;
        private readonly bool[,] _leap;
        private readonly float[,] _cost;

        public Nav(CollisionWorld world, Route route)
        {
            _world = world; _stops = route.Stops; int n = _stops.Count;
            _next = new int[n, n]; _leap = new bool[n, n]; _cost = new float[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { _cost[i, j] = i == j ? 0 : 1e9f; _next[i, j] = i == j ? i : -1; }
            for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++)
            {
                Vector3 a = _stops[i].Pos, b = _stops[j].Pos; float d = (b - a).Length(); bool leap = false;
                if (d > 7f || !Walk(a, b) && !(leap = Leap(a, b))) continue;
                _cost[i, j] = _cost[j, i] = d + (leap ? 4f : 0); _leap[i, j] = _leap[j, i] = leap; _next[i, j] = j; _next[j, i] = i;
            }
            for (int k = 0; k < n; k++) for (int i = 0; i < n; i++)
            {
                float ik = _cost[i, k]; if (ik >= 1e9f) continue;
                for (int j = 0; j < n; j++) if (ik + _cost[k, j] < _cost[i, j]) { _cost[i, j] = ik + _cost[k, j]; _next[i, j] = _next[i, k]; }
            }
        }

        /// <summary>The stop to go to next, or -1 when there is no way.</summary>
        public int Toward(int from, int to) => _next[from, to];
        public bool IsLeap(int from, int to) => _leap[from, to];
        /// <summary>How far it is on foot. A jump counts for a bit more.</summary>
        public float Cost(int from, int to) => _cost[from, to];
        public bool Joined(int from, int to) => _cost[from, to] < 1e9f;

        /// <summary>True when the way is clear at chest and knee height and there is floor all along it.</summary>
        public bool Walk(Vector3 a, Vector3 b)
        {
            float d = (b - a).Length();
            if (Math.Abs(a.Y - b.Y) > 0.3f || d > 5f) return false;
            if (_world.SphereCast(a + M.Up * 0.85f, b + M.Up * 0.85f, 0.3f, out _) || _world.SphereCast(a + M.Up * 0.42f, b + M.Up * 0.42f, 0.26f, out _)) return false;
            int n = (int)(d / 0.5f) + 1;
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)n);
                if (!_world.SphereCast(p + M.Up * 0.35f, p + M.Down * 0.4f, 0.1f, out Hit h) || h.Normal.Y < 0.7f) return false;
            }
            return true;
        }

        /// <summary>Speed upwards and time in the air for a jump that clears both ends.</summary>
        public static void Arc(Vector3 a, Vector3 b, out float up, out float time)
        {
            float top = Math.Max(a.Y, b.Y) + 0.75f, t = M.Sqrt(2 * (top - a.Y) / Gravity);
            up = Gravity * t; time = t + M.Sqrt(2 * (top - b.Y) / Gravity);
        }

        public static Vector3 On(Vector3 a, Vector3 b, float up, float time, float t)
        {
            Vector3 p = Vector3.Lerp(a, b, t); float s = t * time; p.Y = a.Y + up * s - Gravity * 0.5f * s * s; return p;
        }

        private bool Leap(Vector3 a, Vector3 b)
        {
            // On the flat they walk. Nobody wants an ape sailing past their face for no reason.
            if (Math.Abs(a.Y - b.Y) < 0.5f || Math.Abs(a.Y - b.Y) > 4.2f) return false;
            Arc(a, b, out float up, out float time);
            if (M.FlatDist(a, b) / time > 9f) return false;
            Vector3 was = a + M.Up * HeadHeight;
            for (int i = 1; i <= 14; i++)
            {
                Vector3 now = On(a, b, up, time, i / 14f) + M.Up * HeadHeight;
                if (_world.SphereCast(was, now, 0.3f, out _) || i > 1 && i < 14 && _world.SphereCast(was + M.Down * 0.45f, now + M.Down * 0.45f, 0.2f, out _)) return false;
                was = now;
            }
            return true;
        }
    }
}
