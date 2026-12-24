using System;
using System.Linq;
using System.Numerics;
using Zurbax.Core;
using Xunit;
using Xunit.Abstractions;

public class StageTests
{
    readonly ITestOutputHelper _out;
    public StageTests(ITestOutputHelper o) { _out = o; }

    public static TheoryData<string> Ids => new TheoryData<string> { "skies", "rust", "burn" };

    static Sim NewRun(string id, Mode mode = Mode.DiveRun, Mods mods = null, uint seed = 7)
    {
        MapDef map = Stages.Build(id);
        var s = new Sim(map, mode, mods ?? new Mods(), seed, false);
        s.AddPlayer("me", 0, 0, 1, ApeClass.Diver);
        s.Place(s.Me, map.Spawn, map.SpawnYaw, default);
        return s;
    }

    [Theory] [MemberData(nameof(Ids))]
    public void Is_a_real_stage(string id)
    {
        MapDef map = Stages.Build(id);
        _out.WriteLine($"{map.Name}: {map.Shapes.Count} blocks, {map.Chunks} sections, {map.Length:0} m, {map.Spots.Count} spots");
        Assert.Equal(16, map.Chunks);
        Assert.InRange(map.Length, 440f, 700f); Assert.Equal(5, map.SkullWays.Count);
        Assert.True(map.Shapes.Count > 120);
        Assert.InRange(map.Spots.Count(s => s.Kind == SpotKind.Beacon), 4, 5);
        Assert.Single(map.Spots, s => s.Kind == SpotKind.Exit);
        Assert.All(map.Shapes, s => Assert.True(s.Half.X > 0.01f && s.Half.Y > 0.01f && s.Half.Z > 0.01f && M.Finite(s.Pos)));
        var w = new CollisionWorld(map);
        // Nothing you are meant to reach may be buried inside a block.
        foreach (Spot s in map.Spots.Where(s => s.Kind is SpotKind.Scrap or SpotKind.ScrapBag or SpotKind.BoostRing or SpotKind.Bomb))
        {
            float d = w.Nearest(s.Pos, 1f, out _);
            Assert.True(d > 0.02f, $"{s.Kind} in section {s.Chunk} at {s.Pos} is inside a block ({d})");
        }
    }

    [Theory] [MemberData(nameof(Ids))]
    public void Every_section_has_somewhere_to_stand(string id)
    {
        var s = NewRun(id);
        for (int c = 0; c < s.Map.Chunks; c++) Assert.Contains(s.Route.Stops, x => x.Chunk == c && x.Ring < 0);
        Assert.Equal(s.Map.Spots.Count(x => x.Kind == SpotKind.BoostRing), s.Route.Stops.Count(x => x.Ring >= 0));
        for (int c = 0; c < s.Map.Chunks; c++)
        {
            Vector3 p = s.Route.At(s.Route.FirstIn(c), 0);
            float d = s.World.Nearest(p + M.Up * (ApeMotor.RestHeight + 0.12f), 1f, out Hit h);
            Assert.True(d > 0.15f, $"section {c} restart point {p} is cramped: {d} from {h.Mat}");
        }
    }

    [Theory] [MemberData(nameof(Ids))]
    public void Can_be_finished_with_real_hand_pushes(string id)
    {
        var s = NewRun(id, mods: new Mods { Hp = 1e6f });
        var pilot = new Autopilot();
        float dt = 1f / 72f; int worst = 0; float at = 0; int seen = 1;
        while (!s.Over && s.Clock < 700f)
        {
            PlayerInput input = pilot.Step(s, dt);
            int falls = pilot.Falls;
            s.Events.Clear();
            s.Step(input, dt);
            if (pilot.Next != seen) { seen = pilot.Next; at = s.Clock; }
            if (s.Events.Any(e => e.Kind == EvKind.Splash)) _out.WriteLine($"fell at {s.Clock:0.0}s heading for stop {pilot.Next} (section {s.Route.Stops[pilot.Next].Chunk}) {s.Route.Stops[pilot.Next].Pos} from {s.Me.Head}");
            if (s.Clock - at > 25f) { worst = pilot.Next; break; }
        }
        _out.WriteLine($"{id}: won {s.Won} in {s.Clock:0.0}s, falls {pilot.Falls}, scrap {s.Scrap}");
        Assert.True(s.Won, $"stuck at stop {worst}/{s.Route.Stops.Count} section {s.Route.Stops[Math.Min(worst, s.Route.Stops.Count - 1)].Chunk} aim {s.Route.At(worst, s.Time)} me {s.Me.Head} vel {s.Me.Vel} hp {s.Me.Hp}");
        Assert.InRange(pilot.Falls, 0, 5);
    }

    /// <summary>Every gold skull can really be climbed to, hold by hold, with nothing but two hands.</summary>
    [Theory] [MemberData(nameof(Ids))]
    public void Every_skull_can_be_reached(string id)
    {
        var bad = new System.Text.StringBuilder();
        for (int k = 0; k < 5; k++)
        {
            MapDef map = Stages.Build(id); Vector3[] way = map.SkullWays[k]; int spot = map.Spots.FindIndex(x => x.Kind == SpotKind.Skull && x.Variant == k); int chunk = map.Spots[spot].Chunk;
            map.Spots.RemoveAll(x => x.Kind == SpotKind.BoostRing); spot = map.Spots.FindIndex(x => x.Kind == SpotKind.Skull && x.Variant == k);
            map.Path.Clear(); map.PathChunk.Clear(); foreach (Vector3 w in way) { map.Path.Add(w); map.PathChunk.Add(chunk); } map.Path.Add(way[^1] + M.Up * 0.02f); map.PathChunk.Add(chunk); map.Measure();
            var s = new Sim(map, Mode.DiveRun, new Mods { Hp = 1e6f }, 7, false); s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, way[0] + M.Up * 0.7f, map.SpawnYaw, default);
            var pilot = new Autopilot(); float t = 0, at = 0; int seen = 1, tries = 1;
            for (; t < 90 && !s.Taken[spot] && !s.Over; t += 1f / 72f)
            {
                if (pilot.Next != seen) { seen = pilot.Next; at = t; }
                if (t - at > 7) { if (++tries > 5) break; s.Place(s.Me, way[0] + M.Up * 0.7f, map.SpawnYaw, default); pilot = new Autopilot(); seen = 1; at = t; }
                PlayerInput input = pilot.Step(s, 1f / 72f); s.Events.Clear(); s.Step(input, 1f / 72f);
            }
            _out.WriteLine($"{id} skull {k}: {(s.Taken[spot] ? "found" : "LOST")} in {t:0.0}s, tries {tries}, falls {pilot.Falls}, stop {pilot.Next}/{s.Route.Stops.Count}/{way.Length}");
            if (!s.Taken[spot]) bad.Append($"{id} skull {k} section {chunk}: stop {pilot.Next} of {s.Route.Stops.Count} ({way.Length} holds) at {s.Route.At(Math.Min(pilot.Next, s.Route.Stops.Count - 1), s.Time)}, me {s.Me.Head}, falls {pilot.Falls}\n");
        }
        Assert.True(bad.Length == 0, bad.ToString());
    }

    // ------------------------------------------------------------------ flicker

    /// <summary>Two faces in the same plane fight over every pixel and shimmer in the headset.</summary>
    [Theory] [InlineData("skies")] [InlineData("rust")] [InlineData("burn")] [InlineData("lobby")] [InlineData("shop")]
    public void No_two_faces_share_a_plane(string id)
    {
        MapDef map = id == "lobby" ? Rooms.Lobby() : id == "shop" ? Rooms.ShopRoom() : Stages.Build(id);
        Shape[] all = map.Shapes.Where(s => s.Mover < 0).Select(MapMesher.Drawn).ToArray(); int found = 0; double area = 0;
        for (int i = 0; i < all.Length; i++) for (int j = i + 1; j < all.Length; j++)
        {
            Shape a = all[i], b = all[j]; if (a.Kind == ShapeKind.Sphere || b.Kind == ShapeKind.Sphere || a.Mat == b.Mat) continue;
            Vector3 gap = Vector3.Abs(a.Pos - b.Pos) - a.Extent() - b.Extent(); if (Math.Max(gap.X, Math.Max(gap.Y, gap.Z)) > 0.01f) continue;
            foreach (var (n, p) in Faces(a)) foreach (var (m, q) in Faces(b))
            {
                if (Vector3.Dot(n, m) < 0.9998f || Math.Abs(Vector3.Dot(n, p[0] - q[0])) > 0.003f) continue;
                Vector3[] c = p; for (int k = 0; k < q.Length && c.Length > 2; k++) c = Clip(c, q[k], Vector3.Cross(q[(k + 1) % q.Length] - q[k], n), (q[0] + q[q.Length / 2]) * 0.5f);
                if (c.Length < 3) continue; Vector3 sum = default, mid = default; for (int k = 0; k < c.Length; k++) { sum += Vector3.Cross(c[k] - c[0], c[(k + 1) % c.Length] - c[0]); mid += c[k] / c.Length; }
                float size = sum.Length() * 0.5f; if (size < 0.02f) continue;
                // Something may cover the spot.
                bool seen = false; foreach (Vector3 v in c.Append(mid)) { Vector3 at = Vector3.Lerp(v, mid, 0.1f) + n * 0.03f; if (!all.Any(s => s.Distance(at, out _) < 0)) seen = true; }
                if (!seen) continue; found++; area += size;
                if (found <= 60) _out.WriteLine($"{a.Mat}/{b.Mat} {size:0.00} m2 facing {n.X:0.0},{n.Y:0.0},{n.Z:0.0} at {mid.X:0.00},{mid.Y:0.00},{mid.Z:0.00}");
            }
        }
        Assert.True(found == 0, $"{found} places flicker, {area:0.0} m2");
    }

    static System.Collections.Generic.IEnumerable<(Vector3, Vector3[])> Faces(Shape s)
    {
        Vector3 x = s.Ax * s.Half.X, y = s.Ay * s.Half.Y, z = s.Az * s.Half.Z;
        if (s.Kind == ShapeKind.Cylinder)
        {
            for (int d = -1; d < 2; d += 2) yield return (s.Ay * d, Enumerable.Range(0, 16).Select(i => { float w = i * 6.28318f / 16 * -d; return s.Pos + y * d + x * MathF.Cos(w) + z * MathF.Sin(w); }).ToArray());
            yield break;
        }
        foreach (var (n, u, v) in new[] { (x, y, z), (y, z, x), (z, x, y) }) for (int d = -1; d < 2; d += 2)
            yield return (Vector3.Normalize(n) * d, d > 0 ? new[] { s.Pos + n - u - v, s.Pos + n + u - v, s.Pos + n + u + v, s.Pos + n - u + v } : new[] { s.Pos - n - u - v, s.Pos - n - u + v, s.Pos - n + u + v, s.Pos - n + u - v });
    }

    /// <summary>Keeps the part of a polygon on the same side of a line as "inside".</summary>
    static Vector3[] Clip(Vector3[] p, Vector3 at, Vector3 side, Vector3 inside)
    {
        if (Vector3.Dot(inside - at, side) < 0) side = -side; var o = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < p.Length; i++)
        {
            Vector3 a = p[i], b = p[(i + 1) % p.Length]; float u = Vector3.Dot(a - at, side), v = Vector3.Dot(b - at, side);
            if (u >= 0) o.Add(a); if (u >= 0 != v >= 0) o.Add(Vector3.Lerp(a, b, u / (u - v)));
        }
        return o.ToArray();
    }
}
