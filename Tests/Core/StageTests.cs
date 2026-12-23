using System;
using System.Linq;
using System.Numerics;
using RipDive.Core;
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
        Assert.Equal(10, map.Chunks);
        Assert.InRange(map.Length, 200f, 420f);
        Assert.True(map.Shapes.Count > 120);
        Assert.Equal(2, map.Spots.Count(s => s.Kind == SpotKind.Beacon));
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
        while (!s.Over && s.Clock < 400f)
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
        Assert.InRange(pilot.Falls, 0, 4);
    }
}
