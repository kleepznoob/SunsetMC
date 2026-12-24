using System;
using System.Linq;
using System.Numerics;
using Xunit;
using Xunit.Abstractions;
using Zurbax.Core;

/// <summary>The things worth grinding for, and that nobody gets them without grinding.</summary>
public class GloryTests
{
    const float Dt = 1f / 72f;
    readonly ITestOutputHelper _out;
    public GloryTests(ITestOutputHelper o) { _out = o; }
    static PlayerInput Idle => new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.28f, -0.26f, 0.22f), Right = new Vector3(0.28f, -0.26f, 0.22f), Look = M.Forward }, Aim = M.Forward };
    static Profile Rich(int level) { var p = new Profile(); p.AddScrap(Profile.TotalFor(level)); p.BuyXp(Profile.TotalFor(level)); return p; }
    static void Run(Game g, float sec, Func<bool> until = null) { for (int i = 0; i < sec * 72 && !(until != null && until()); i++) { g.Step(Idle, Dt); g.Events.Clear(); } }

    static Game OnStage(Profile p, int map = 1)
    {
        var g = new Game(p, 500, 5); g.Press("mode0"); g.Press("vote" + map); Run(g, 40, () => g.Phase == Phase.Stage && g.Sim.Countdown <= 0); Assert.Equal(Phase.Stage, g.Phase); return g;
    }
    static int Spot(Game g, int k) => g.Sim.Map.Spots.FindIndex(s => s.Kind == SpotKind.Skull && s.Variant == k);
    /// <summary>Puts you next to a skull the way the game itself would, so the referee has nothing against it.</summary>
    static void Take(Game g, int k) { int i = Spot(g, k); g.Sim.Place(g.Sim.Me, g.Sim.Map.Spots[i].Pos + new Vector3(0, 0.15f, 0), 0); Run(g, 1, () => g.Sim.Taken[i]); Assert.True(g.Sim.Taken[i], $"skull {k} at {g.Sim.Map.Spots[i].Pos}, me {g.Sim.Me.Head}, alive {g.Sim.Me.Alive}, phase {g.Phase}, over {g.Sim.Over}"); }
    static void End(Game g) { g.Sim.Won = false; g.Sim.Over = true; g.Sim.OverCause = Cause.Water; Run(g, 12, () => g.Phase == Phase.Lobby); Assert.Equal(Phase.Lobby, g.Phase); }

    [Fact]
    public void A_skull_is_yours_when_the_run_ends_and_is_gone_from_the_map_after_that()
    {
        Game g = OnStage(new Profile()); int map = g.Stage; Take(g, 0); Assert.Equal(0, g.Me.Skulls); Assert.Contains("1 OF 5", g.Banner);
        End(g); Assert.True(g.Me.HasSkull(map, 0)); Assert.Equal(1, g.Me.SkullsOn(map)); Assert.True(g.Me.Scrap >= Game.SkullPay); Assert.Contains("SKULLS 1/5", g.Find("vote" + map).Foot);
        g = OnStage(Profile.Load(g.Me.Save()), map); if (g.Stage == map) { Assert.True(g.Sim.Taken[Spot(g, 0)]); Assert.False(g.Sim.Taken[Spot(g, 1)]); }
    }

    [Fact]
    public void All_fifteen_bring_the_mask_and_nothing_else_does()
    {
        var p = Rich(40); p.AddScrap(100000); var g = new Game(p, 500, 5); int mask = Looks.SkullHat; Assert.Equal("15 SKULLS", g.Find("hat" + mask).Foot); g.Press("hat" + mask); Assert.False(g.Me.Owns(mask));
        for (int i = 0; i < 15; i++) if (i != 5) p.AddSkulls(1 << i); Assert.False(p.Owns(mask));
        g = OnStage(p, 1); Assert.Equal(1, g.Stage); Take(g, 0); End(g); Assert.True(p.Owns(mask)); Assert.Equal(mask, p.Hat); Assert.True(p.Honest); Assert.Equal(mask, Profile.Load(p.Save()).Hat);
        // Written into a save by hand.
        string fake = new Profile().Save().Replace("\nhats=1\n", "\nhats=" + (1L | 1L << mask) + "\n").Replace("\nhat=0\n", "\nhat=" + mask + "\n"); Assert.Equal(0, Profile.Load(fake).Hat); Assert.False(Profile.Load(fake).Owns(mask));
    }

    [Fact]
    public void Flying_to_one_costs_you_the_skull_and_a_hundred_rank()
    {
        var p = new Profile(); p.AddRank(250); Game g = OnStage(p); Take(g, 1);
        g.Ref.Suspect(Foul.Fly, 2); Run(g, 12, () => g.Phase == Phase.Lobby); Assert.Equal(0, p.Skulls); Assert.Equal(150, p.Rank); Assert.Equal(1, p.Strikes);
    }

    [Fact]
    public void Rare_furs_come_as_often_as_the_wall_says()
    {
        var p = new Profile(); var g = new Game(p, 500, 5); var got = new int[4]; const int n = 400000;
        for (int i = 0; i < n; i++) { int before = p.LifetimeScrap; bool had = p.HasRare(0) && p.HasRare(1) && p.HasRare(2) && p.HasRare(3); g.RollFur(); if (!had) continue; int d = p.LifetimeScrap - before; int k = Array.IndexOf(Looks.RareOdds, d); if (k >= 0) got[k]++; }
        _out.WriteLine(string.Join(" ", got)); for (int k = 0; k < 4; k++) Assert.InRange(got[k] * (double)Looks.RareOdds[k] / n, k < 2 ? 0.85 : 0.55, k < 2 ? 1.15 : 1.4);
        Assert.True(p.Honest); Assert.True(p.OwnsFur(p.Fur));
    }

    [Fact]
    public void You_cannot_pick_a_fur_you_never_ripped_for()
    {
        var p = new Profile(); var g = new Game(p, 500, 5); Run(g, 0.4f); g.Press("tab1"); int gold = Looks.Common; g.Press("fur" + gold); Assert.Equal(0, p.Fur); Assert.Equal("1 IN 250", g.Find("fur" + gold).Foot);
        g.GiveRare(0); Assert.Equal(gold, p.Fur); Assert.Equal(gold, g.Sim.Me.Fur); g.Press("fur2"); g.Press("fur" + gold); Assert.Equal(gold, p.Fur); Assert.Equal(gold, Profile.Load(p.Save()).Fur);
        Assert.Equal(0, Profile.Load(new Profile().Save().Replace("\nfur=0\n", "\nfur=24\n")).Fur);
        p.Fur = gold + 3; Assert.False(p.Honest); p.Balance(); Assert.Equal(0, p.Fur); Assert.True(p.Honest);
        // Nobody else in the room has one by accident.
        Assert.All(g.Sim.Apes.Skip(1), a => Assert.True(a.Fur < Looks.Common));
    }

    [Fact]
    public void Thirty_levels_buy_one_star_and_the_books_still_balance()
    {
        var p = Rich(29); var g = new Game(p, 500, 5); g.Press("star"); g.Press("star"); Assert.Equal(0, p.Stars);
        p.AddScrap(Profile.TotalFor(31)); p.BuyXp(Profile.TotalFor(31) - Profile.TotalFor(29)); p.Class = ApeClass.Floater; p.Monster = 5; Assert.Equal(31, p.Level);
        g.Press("star"); Assert.Equal(0, p.Stars); Assert.Contains("AGAIN", g.Banner); g.Press("star"); Assert.Equal(1, p.Stars); Assert.Equal(1, g.Sim.Me.Stars);
        Assert.Equal(Profile.TotalFor(31) - Profile.TotalFor(30), Profile.TotalFor(p.Level) + p.Xp); Assert.Equal(8, p.Level); Assert.Equal(ApeClass.Diver, p.Class); Assert.Equal(0, p.Monster);
        Assert.True(p.Honest); Assert.Equal(1, Profile.Load(p.Save()).Stars);
        // Stars that were never paid for.
        Assert.Equal(1, Profile.Load(p.Save().Replace("\nstars=1\n", "\nstars=9\n")).Stars); Assert.Equal(0, Profile.Load(new Profile().Save().Replace("\nstars=0\n", "\nstars=9\n")).Stars);
    }

    [Fact]
    public void Rank_goes_up_for_winning_down_for_losing_and_faster_down_from_the_top()
    {
        Assert.Equal(30, Ladder.Change(Mode.LastLap, true, 1, 0, 0)); Assert.Equal(-20, Ladder.Change(Mode.LastLap, false, 6, 0, 0)); Assert.True(Ladder.Change(Mode.LastLap, false, 6, 0, 3000) < -40);
        Assert.Equal(0, Ladder.Change(Mode.DiveRun, true, 1, 0, 500)); Assert.Equal(0, Ladder.Change(Mode.Daily, true, 1, 0, 500)); Assert.True(Ladder.Change(Mode.Monster, false, 0, 5, 0) > Ladder.Change(Mode.Monster, false, 0, 1, 0));
        for (int t = 0; t < Ladder.Tiers.Length; t++) Assert.Equal(t, Ladder.TierOf(Ladder.TierAt[t]));
        var p = new Profile(); Assert.Equal(0, p.AddRank(-50)); Assert.Equal(0, p.Rank);
    }

    [Fact]
    public void The_board_puts_you_where_you_belong_and_admits_the_rest_are_bots()
    {
        var p = new Profile { Name = "ZED" }; var g = new Game(p, 500, 5); Pad b = g.Find("records"); Run(g, 0.4f); Assert.Contains("BOTS", b.Foot);
        Assert.Equal(11, b.Body.TrimEnd('\n').Split('\n').Length); Assert.StartsWith("YOU", b.Body.TrimEnd('\n').Split('\n')[10]);
        p.AddRank(9000); Run(g, 0.4f); Assert.StartsWith("1.  ZED (YOU)", b.Body); Assert.Equal(10, b.Body.TrimEnd('\n').Split('\n').Length);
        g.Press("top1"); Assert.Contains("NO TIME YET", b.Body); p.BestTimes[0] = 60; g.Press("top1"); g.Press("top1"); g.Press("top1"); Assert.StartsWith("1.  ZED (YOU)   1:00", b.Body); g.Press("top2"); Assert.Contains("KILLS", b.Title);
        for (int t = 0; t < 3; t++) for (int m = 0; m < 3; m++) for (int day = 0; day < 70; day += 7)
            {
                var v = Ladder.Board((Ladder.Tab)t, m, new Profile(), day).Split('\n').Take(10).Select(r => r.Split("   ")[1].Split(' ')[0]).Select(x => x.Contains(':') ? -(float.Parse(x.Split(':')[0]) * 60 + float.Parse(x.Split(':')[1])) : float.Parse(x)).ToArray();
                for (int i = 1; i < 10; i++) Assert.True(v[i] <= v[i - 1], $"tab {t} map {m} day {day}: {string.Join(" ", v)}");
            }
    }

    [Fact]
    public void A_hundred_apes_turn_that_monsters_arms_to_gold()
    {
        var p = new Profile(); p.MonsterKills[0] = 99; var g = new Game(p, 500, 5); g.Press("monster0"); Assert.Equal("SPLIT 99/100", g.Find("monster0").Foot); g.Press("vote0"); Run(g, 40, () => g.Phase == Phase.Stage); Assert.False(g.Sim.Me.Gold);
        g.Sim.Kills = 2; End(g); Assert.Equal(101, p.MonsterKills[0]); Assert.True(p.GoldArms(0)); Assert.False(p.GoldArms(1)); Assert.Equal("GOLD 101", g.Find("monster0").Foot); Assert.True(g.Sim.Me.Gold); Assert.Equal(101, Profile.Load(p.Save()).MonsterKills[0]);
    }

    [Fact]
    public void Owner_powers_earn_none_of_it()
    {
        var p = new Profile(); Game g = OnStage(p); g.Can.NoHurt = true; Take(g, 2); for (int i = 0; i < 20000; i++) g.RollFur(); End(g); g.Can.NoHurt = false; Assert.Equal(0, p.Skulls); Assert.Equal(0, p.Rank); for (int k = 0; k < 4; k++) Assert.False(p.HasRare(k));
    }

    [Fact]
    public void Forgetting_forgets_all_of_it()
    {
        var p = Rich(30); p.AddStar(); p.AddRank(700); p.AddSkulls(Profile.AllSkulls); p.AddRare(3); p.Fur = Looks.Common + 3; p.Hat = Looks.SkullHat; p.MonsterKills[2] = 500; Assert.True(p.Honest);
        p.Forget(); Assert.True(p.Honest); Assert.Equal(0, p.Stars + p.Rank + p.Skulls + p.Fur + p.Hat + p.AllKills); Assert.False(p.HasRare(3));
    }
}
