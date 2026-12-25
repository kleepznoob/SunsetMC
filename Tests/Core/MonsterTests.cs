using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using Xunit.Abstractions;
using Zurbax.Core;

/// <summary>The mode where you are the monster.</summary>
public class MonsterTests
{
    const float Dt = 1f / 72f;
    readonly ITestOutputHelper _out;
    public MonsterTests(ITestOutputHelper o) { _out = o; }
    static PlayerInput Idle => new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.28f, -0.26f, 0.22f), Right = new Vector3(0.28f, -0.26f, 0.22f), Look = M.Forward }, Aim = M.Forward };

    static Sim Hunt(string map, Foe kind = Foe.Cubey, uint seed = 3, int apes = Sim.Prey)
    {
        MapDef d = Arenas.Build(map); var s = new Sim(d, Mode.Monster, new Mods(), seed, false);
        s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, d.Spawn, d.SpawnYaw, Idle.Pose);
        for (int i = 0; i < apes; i++) s.AddBot("b" + i, i, 0, 1, i / (float)Sim.Prey);
        s.StartMonster(kind); return s;
    }

    [Theory] [InlineData("skies")] [InlineData("rust")] [InlineData("burn")]
    public void Every_arena_is_one_place_with_a_way_to_every_machine(string id)
    {
        Sim s = Hunt(id); Nav n = s.Nav; var stops = s.Route.Stops; int gate = s.Route.Nearest(s.Map.Spawn, 0);
        var lost = Enumerable.Range(0, stops.Count).Where(i => !n.Joined(gate, i)).ToList();
        _out.WriteLine($"{id}: {stops.Count} stops of {s.Map.Path.Count} points, lost: " + string.Join(" ", lost.Select(i => stops[i].Pos.ToString("0.0"))));
        foreach (Vector3 p in s.Map.Path) if (!stops.Any(t => (t.Pos - p).Length() < 0.6f)) _out.WriteLine("no floor at " + p.ToString("0.0"));
        Assert.Equal(5, s.Machines.Count);
        foreach (Machine m in s.Machines) _out.WriteLine($"machine {m.Pos:0.0} stop {(stops[m.Stop].Pos - m.Front).Length():0.00} away, {n.Cost(gate, m.Stop):0} m from the gate");
        foreach (Machine m in s.Machines) { Assert.True((stops[m.Stop].Pos - m.Front).Length() < 0.6f); Assert.True(n.Joined(gate, m.Stop)); }
        Assert.Empty(lost);
        // More than one way out of nearly everywhere: nobody should be cornered just for being somewhere.
        Assert.True(Enumerable.Range(0, stops.Count).Count(i => Enumerable.Range(0, stops.Count).Count(j => j != i && n.Toward(i, j) == j) < 2) <= stops.Count / 12);
    }

    [Theory] [InlineData("skies")] [InlineData("rust")] [InlineData("burn")]
    public void Left_alone_the_apes_fix_everything_and_win(string id)
    {
        Sim s = Hunt(id); int fixedOnes = 0;
        for (int i = 0; i < 72 * 170 && !s.Over; i++) { s.Step(Idle, Dt); fixedOnes += s.Events.Count(e => e.Kind == EvKind.Fixed); s.Events.Clear(); }
        _out.WriteLine($"{id}: {fixedOnes} fixed, over after {s.Clock:0} s"); Assert.True(s.Over); Assert.False(s.Won); Assert.InRange(fixedOnes, 4, 5); Assert.Equal(0, s.Kills); Assert.InRange(s.Clock, 60, 100);
    }

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void Every_monster_can_win_with_two_real_hands_and_the_referee_has_nothing_to_say(int kind)
    {
        int won = 0; var log = new List<string>(); float heat = 0;
        for (uint seed = 1; seed <= 6; seed++)
        {
            Sim s = Hunt(new[] { "skies", "rust", "burn" }[seed % 3], (Foe)kind, seed); var h = new Hunter(); var r = new Referee(); int powers = 0;
            for (int i = 0; i < 72 * 400 && !s.Over; i++) { s.Step(h.Step(s, Dt), Dt); r.Watch(s, s.Me, Dt); powers += s.Events.Count(e => e.Kind == EvKind.Power); s.Events.Clear(); }
            Assert.True(s.Over); if (s.Won) won++; heat = Math.Max(heat, r.Peak.Max()); log.Add($"{s.Kills} in {s.Clock:0}s x{powers}"); if (r.Out != Foul.None) log.Add("FOUL " + r.Out);
            Assert.Equal(Foul.None, r.Out);
        }
        _out.WriteLine($"{(Foe)kind}: won {won} of 6, heat {heat:0.00}: " + string.Join(", ", log));
        Assert.True(won >= 1); 
    }

    [Fact]
    public void Winning_in_the_middle_of_a_jump_is_not_flying()
    {
        Sim s = Hunt("skies"); var r = new Referee(); for (int i = 0; i < 72 * 6; i++) { s.Step(Idle, Dt); r.Watch(s, s.Me, Dt); s.Events.Clear(); }
        s.Place(s.Me, new Vector3(0, 9, -16f), 0, Idle.Pose); for (int i = 0; i < 20; i++) { s.Step(Idle, Dt); r.Watch(s, s.Me, Dt); s.Events.Clear(); }
        foreach (Ape a in s.Apes) if (a.Id != 0) { a.Alive = false; a.Out = true; }
        for (int i = 0; i < 72 * 8; i++) { s.Step(Idle, Dt); r.Watch(s, s.Me, Dt); s.Events.Clear(); }
        Assert.True(s.Over); Assert.True(s.Me.Head.Y > 2f, "it should still hang in the air"); Assert.Equal(0, r.Peak[(int)Foul.Fly]); Assert.Equal(Foul.None, r.Out);
    }

    /// <summary>Past the gate, everybody else out of the way, and one ape right in front.</summary>
    static Ape Facing(Sim s, float far = 4f, ApeClass kind = ApeClass.Rusher)
    {
        for (int i = 0; i < 72 * 6; i++) s.Step(Idle, Dt);
        Vector3 clear = s.Map.Theme.Id == "skies" ? new Vector3(0, 0, -16f) : new Vector3(0, 0, -13f);
        for (int i = 2; i < s.Apes.Count; i++) { s.Apes[i].Head = new Vector3(-30 - i * 3, 40, 0); s.Apes[i].HopT = 1; s.Apes[i].HopFrom = s.Apes[i].Head; s.Apes[i].Wait = 1e6f; s.Apes[i].Fear = -1e6f; }
        s.Place(s.Me, clear, 0, Idle.Pose); Ape a = s.Apes[1]; a.Class = kind; s.Drop(a, clear + M.Forward * far); a.Wait = 9; s.Events.Clear(); return a;
    }

    [Theory] [InlineData(Foe.Cubey, 5f)] [InlineData(Foe.Disc, 5f)] [InlineData(Foe.Shreddy, 8f)] [InlineData(Foe.Marsh, 5f)] [InlineData(Foe.Bomby, 6f)] [InlineData(Foe.Corrupt, 7f)]
    public void Every_power_does_what_the_card_says(Foe kind, float far)
    {
        Sim s = Hunt("skies", kind); Ape a = Facing(s, far); float stun = 0; Vector3 was = s.Me.Head;
        PlayerInput p = Idle; p.Dive = true; p.Aim = M.Norm(a.Chest - s.Me.HandR, M.Forward); var ev = new List<Ev>(); float near = 99;
        for (int i = 0; i < 72 * 3; i++) { a.Wait = 1; a.Fear = -9; s.Step(p, Dt); p.Dive = false; stun = Math.Max(stun, a.Stun); near = Math.Min(near, (a.Head - s.Me.Head).Length()); ev.AddRange(s.Events); s.Events.Clear(); }
        _out.WriteLine($"{kind}: stun {stun:0.0}, arms {a.Arms}, sticky {a.Sticky:0.0}, closest {near:0.0}: " + string.Join(" ", ev.Select(e => e.Kind).Distinct()));
        Assert.Single(ev, e => e.Kind == EvKind.Power); Assert.True(s.PowerIn > 0);
        switch (kind)
        {
            case Foe.Cubey: case Foe.Bomby: Assert.True(stun > 1); break;
            case Foe.Disc: Assert.Equal(1, a.Arms); Assert.Empty(s.Shots); break;
            case Foe.Shreddy: Assert.True((s.Me.Head - was).Length() > 4 && near < 3 && stun > 1); break;
            case Foe.Marsh: Assert.True(a.Sticky > 1); break;
            default: Assert.True(near < 1.2f && stun > 0.5f); break;
        }
        p.Dive = true; s.Events.Clear(); s.Step(p, Dt); Assert.DoesNotContain(s.Events, e => e.Kind == EvKind.Power);
    }

    [Fact]
    public void Machines_cost_you_time_kills_buy_it_back_and_the_last_ape_gets_a_clock_of_its_own()
    {
        Sim s = Hunt("rust", Foe.Cubey); for (int i = 0; i < 72 * 6; i++) s.Step(Idle, Dt); s.Events.Clear();
        float t = s.Timer; s.Machines[0].Done = 0.9999f; s.Machines[0].Crew = 1; s.Step(Idle, Dt);
        Assert.True(s.Machines[0].Fixed); Assert.Contains(s.Events, e => e.Kind == EvKind.Fixed); Assert.InRange(t - s.Timer, Sim.FixCut - 0.1f, Sim.FixCut + 0.1f);
        t = s.Timer; s.Die(s.Apes[1], Cause.Beast, M.Up); Assert.True(s.Timer - t > Sim.KillGain - 0.1f); Assert.Equal(1, s.Kills); Assert.False(s.LastApe);
        for (int i = 2; i < s.Apes.Count - 1; i++) s.Die(s.Apes[i], Cause.Beast, M.Up);
        Ape last = s.Apes[^1]; s.RipArm(last, true, Cause.Beast, M.Up); s.Events.Clear(); s.Step(Idle, Dt);
        Assert.True(s.LastApe); Assert.Equal(2, last.Arms); Assert.InRange(s.Timer, Sim.LastTime - 0.1f, Sim.LastTime); Assert.Contains(s.Events, e => e.Kind == EvKind.LastApe && e.Ape == last.Id);
        Assert.False(s.Over); s.Die(last, Cause.Beast, M.Up); s.Step(Idle, Dt); Assert.True(s.Over && s.Won); Assert.Equal(Sim.Prey, s.Kills);
    }

    [Fact]
    public void Grab_a_diver_at_the_wrong_moment_and_you_are_the_one_who_sees_stars()
    {
        Sim s = Hunt("skies"); Ape a = Facing(s, 0.6f, ApeClass.Diver); bool dazed = false;
        for (int i = 0; i < 40 && !dazed; i++)
        {
            a.Parry = 0.5f; a.Wait = 1; Vector3 d = a.Chest - s.Me.Head;
            s.Step(new PlayerInput { Pose = new ApeInput { Left = d, Right = d, Look = M.Forward }, Aim = M.Forward, GripL = i > 5, GripR = i > 5 }, Dt);
            dazed = s.Events.Any(e => e.Kind == EvKind.FoeStun && e.Ape == 0); s.Events.Clear();
        }
        Assert.True(dazed); Assert.True(s.Me.Stun > 1); Assert.True(s.Me.Alive); Assert.Equal(2, a.Arms);
        var p = Idle; p.Dive = true; s.Step(p, Dt); Assert.DoesNotContain(s.Events, e => e.Kind == EvKind.Power);
    }

    static Game New(int level = 1)
    {
        var p = new Profile(); if (level > 1) { p.AddScrap(Profile.TotalFor(level)); p.BuyXp(Profile.TotalFor(level)); }
        Assert.Equal(level, p.Level); return new Game(p, 500, 5);
    }
    static void Run(Game g, float sec, Func<bool> until) { for (int i = 0; i < sec * 72 && !until(); i++) { g.Step(Idle, Dt); g.Events.Clear(); } }

    [Fact]
    public void You_pick_a_monster_on_the_wall_and_a_low_level_cannot_be_corrupt()
    {
        Game g = New(); Run(g, 0.5f, () => false);
        g.Press("monster5"); Assert.NotEqual(Mode.Monster, g.Mode); Assert.True(g.Find("monster5").Off); Assert.Equal("LEVEL 16", g.Find("monster5").Foot);
        g.Press("monster0"); Assert.Equal(Mode.Monster, g.Mode); Assert.True(g.Find("monster0").On && g.Find("mode4").On);
        g = New(16); Run(g, 0.5f, () => false); g.Press("monster5"); Assert.Equal(5, g.Me.Monster); Assert.Equal(5, g.Sim.Me.Monster); Assert.Equal(5, Profile.Load(g.Me.Save()).Monster);
        g.Press("mode0"); Run(g, 0.1f, () => false); Assert.Equal(-1, g.Sim.Me.Monster);
    }

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void A_whole_game_from_the_lobby_and_back_pays_for_every_kill(int map)
    {
        Game g = New(3); g.Press("monster1"); g.Press("vote" + map); Run(g, 40, () => g.Phase == Phase.Stage);
        Assert.Equal(Arenas.NameOf(Themes.All[g.Stage].Id), g.Sim.Map.Name); Assert.Equal(Sim.Prey + 1, g.Sim.Apes.Count); Assert.Equal(1, g.Sim.Me.Monster); Assert.True(g.Sim.Me.IsBeast);
        int bank = g.Me.Scrap; var h = new Hunter(); Sim s = g.Sim;
        for (int i = 0; i < 72 * 400 && g.Phase == Phase.Stage; i++) { g.Step(h.Step(g.Sim, Dt), Dt); g.Events.Clear(); }
        _out.WriteLine($"{s.Map.Name}: {s.Kills} kills, won {s.Won}, paid {g.Me.Scrap - bank}, clock {s.Clock:0}, over {s.Over}, referee {g.Ref.Out} {string.Join(" / ", g.FairLog)}"); Assert.Equal(Phase.Lobby, g.Phase);
        Assert.True(s.Kills > 0 && g.Me.Scrap - bank >= s.Kills * 25); Assert.Equal(s.Won ? 1 : 0, g.Me.MonsterWins); Assert.Equal(1, Profile.Load(g.Me.Save()).Monster);
    }
}
