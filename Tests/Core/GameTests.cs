using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Zurbax.Core;
using Xunit;
using Xunit.Abstractions;

public class GameTests
{
    const float Dt = 1f / 72f;
    readonly ITestOutputHelper _out;
    public GameTests(ITestOutputHelper o) { _out = o; }

    static Game New(Profile p = null, uint seed = 3) => new Game(p ?? new Profile(), 500, seed);
    /// <summary>Somebody who has been playing for a while.</summary>
    static Profile Rich(int scrap, int level = 1)
    {
        var p = new Profile(); p.AddScrap(Profile.TotalFor(level) + scrap); p.BuyXp(Profile.TotalFor(level));
        Assert.Equal(level, p.Level); Assert.Equal(scrap, p.Scrap); Assert.True(p.Honest); return p;
    }
    static PlayerInput Idle => new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.3f, -0.2f, 0.2f), Right = new Vector3(0.3f, -0.2f, 0.2f), Look = M.Forward }, Aim = M.Forward };

    static void Run(Game g, float seconds, Func<PlayerInput> input = null, Func<bool> until = null)
    {
        for (int i = 0; i < seconds * 72; i++) { g.Step(input == null ? Idle : input(), Dt); if (until != null && until()) return; }
    }

    /// <summary>Stands in front of a pad and pokes it with the right hand, the way a player does.</summary>
    static void Poke(Game g, string id)
    {
        Pad p = g.Find(id); ApeMotor m = g.Sim.Me.Motor;
        Vector3 stand = p.Pos + p.Normal * 0.75f; stand.Y = 0.05f;
        g.Sim.Place(g.Sim.Me, stand, 0, Idle.Pose);
        for (int i = 0; i < 60; i++)
        {
            float t = i < 20 ? 0 : i < 40 ? (i - 20) / 20f : 1;
            Vector3 h = Vector3.Lerp(new Vector3(0.2f, -0.2f, 0) + p.Normal * -0.1f, p.Pos - m.Head - p.Normal * 0.03f, t);
            var input = Idle; input.Pose.Right = h; input.Pose.Look = -p.Normal;
            g.Step(input, Dt);
        }
        Run(g, 0.4f);
    }

    [Fact]
    public void Touching_a_map_votes_turns_its_frame_white_and_puts_a_dot_in_it()
    {
        Game g = New();
        Run(g, 1.5f);
        Assert.All(new[] { 0, 1, 2 }, i => { Assert.Equal(PadKind.Poster, g.Find("vote" + i).Kind); Assert.False(g.Find("vote" + i).On); Assert.Empty(g.Find("vote" + i).Dots); });
        Assert.True(g.VoteClock < 0, "nothing counts down until somebody votes");

        Poke(g, "vote2");
        Assert.True(g.Find("vote2").On);
        Assert.Contains(Looks.Furs[0], g.Find("vote2").Dots);
        Assert.InRange(g.VoteClock, 10f, Game.VoteTime);

        Poke(g, "vote0");
        Assert.True(g.Find("vote0").On); Assert.False(g.Find("vote2").On);
        Assert.Contains(Looks.Furs[0], g.Find("vote0").Dots);
        Assert.DoesNotContain(Looks.Furs[0], g.Find("vote2").Dots);
        Run(g, 8f);
        int votes = Enumerable.Range(0, 3).Sum(i => g.Find("vote" + i).Dots.Count), voters = g.Sim.Apes.Count(a => !a.IsDummy);
        Assert.Equal(voters, votes);
        _out.WriteLine($"{votes} votes: " + string.Join(" ", Enumerable.Range(0, 3).Select(i => g.Find("vote" + i).Dots.Count)));
    }

    [Fact]
    public void The_vote_opens_the_hatch_and_drops_you_into_the_winning_map()
    {
        Game g = New();
        Run(g, 1f); g.Press("vote1");
        Run(g, 16f, until: () => g.Sim.World.IsGone(g.Sim.Map.Hatch));
        Assert.True(g.Sim.World.IsGone(g.Sim.Map.Hatch));
        int winner = g.Winner();
        g.Sim.Place(g.Sim.Me, g.Sim.Map.HatchAt + M.Up, 0, Idle.Pose);
        Run(g, 4f, until: () => g.Phase == Phase.Stage);
        Assert.Equal(Phase.Stage, g.Phase);
        Assert.Equal(winner, g.Stage);
        Assert.Equal(Themes.All[winner].Name, g.Sim.Map.Name);
        Assert.Equal(4, g.Sim.Apes.Count);
        Assert.Single(g.Sim.Enemies);
    }

    [Fact]
    public void Only_three_stages_exist() => Assert.Equal(3, Themes.All.Select(t => Stages.Build(t.Id).Name).Distinct().Count());

    static void StartMode(Game g, Mode m, int map = 0)
    {
        Run(g, 0.5f); g.Press("mode" + (int)m); g.Press("vote" + map);
        Run(g, 40f, until: () => g.Phase == Phase.Stage);
        Assert.Equal(Phase.Stage, g.Phase); Assert.Equal(m, g.Mode);
    }

    [Fact]
    public void A_run_goes_stage_shop_stage_and_banks_scrap_at_the_end()
    {
        Game g = New(); StartMode(g, Mode.DiveRun);
        Run(g, 3f); g.Sim.Scrap = 300; g.Sim.Clock = 90; g.Sim.Finish(g.Sim.Me);
        Run(g, 8f, until: () => g.Phase == Phase.Shop);
        Assert.Equal(Phase.Shop, g.Phase);
        int had = g.Sim.Scrap; Assert.True(had >= 340);

        Assert.Equal(4, g.Pads.Count(p => p.Id.StartsWith("up") && p.Kind == PadKind.Card));
        g.Press("ready"); Assert.False(g.Find("ready").On);
        g.Press("up0");
        Assert.Single(g.Upgrades); Assert.True(g.Sim.Scrap < had);
        g.Press("up0"); Assert.Single(g.Upgrades);
        g.Press("curse1"); g.Press("curse2"); Assert.Single(g.Curses);
        g.Press("vote2"); g.Press("ready");
        Run(g, 20f, until: () => g.Phase == Phase.Stage);
        Assert.Equal(2, g.Round);

        Run(g, 3f); int carry = g.Sim.Scrap; g.Sim.Spares = 0; g.Sim.Die(g.Sim.Me, Cause.Bomb, M.Up);
        Run(g, 8f, until: () => g.Phase == Phase.Lobby);
        Assert.Equal(Phase.Lobby, g.Phase);
        Assert.Equal(carry + 25, g.Me.Scrap);
        Assert.Empty(g.Upgrades); Assert.Empty(g.Curses);
        Assert.Equal(1, g.Me.BestRounds);
    }

    [Fact]
    public void The_shop_forces_a_curse_on_you_if_you_stall()
    {
        Game g = New(); StartMode(g, Mode.DiveRun); Run(g, 3f); g.Sim.Clock = 90; g.Sim.Finish(g.Sim.Me);
        Run(g, 8f, until: () => g.Phase == Phase.Shop);
        Run(g, 70f, until: () => g.Phase == Phase.Stage);
        Assert.Equal(Phase.Stage, g.Phase); Assert.Single(g.Curses);
    }

    [Fact]
    public void Scrap_buys_levels()
    {
        var p = Rich(650);
        Game g = New(p);
        g.Press("buy100"); Assert.Equal(2, p.Level); Assert.Equal(550, p.Scrap);
        g.Press("buynext"); Assert.Equal(3, p.Level); Assert.Equal(350, p.Scrap);
        g.Press("buyall"); Assert.Equal(4, p.Level); Assert.Equal(50, p.Xp); Assert.Equal(0, p.Scrap);
        g.Press("buyall"); Assert.Equal(4, p.Level);
        var rich = Rich(100000000); rich.BuyXp(int.MaxValue); Assert.Equal(Profile.MaxLevel, rich.Level); Assert.True(rich.Scrap > 0);
        Assert.Equal(19000, Enumerable.Range(1, 19).Sum(Profile.CostOf));
    }

    [Fact]
    public void Quests_change_daily_pay_once_and_keep_a_streak()
    {
        var p = new Profile(); Quests.Roll(p, 10);
        for (int d = 1; d < 400; d++) Assert.Equal(3, Enumerable.Range(0, 3).Select(i => Quests.Of(d, i).Stat).Distinct().Count());
        Assert.True(Enumerable.Range(1, 30).Select(d => Quests.Of(d, 0).Text).Distinct().Count() > 2);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(0, Quests.Claim(p, i));
            Quests.Count(p, Quests.Of(10, i).Stat, 9999);
            Assert.True(Quests.Claim(p, i) > 0); Assert.Equal(0, Quests.Claim(p, i));
        }
        Assert.Equal(1, p.Streak);
        Quests.Roll(p, 11); Assert.Equal(1, p.Streak); Assert.False(p.QuestPaid[0]);
        Quests.Roll(p, 13); Assert.Equal(0, p.Streak);
    }

    [Fact]
    public void Saves_survive_a_round_trip_and_junk()
    {
        var p = Rich(77 + 250 + 340, 12); p.BuyXp(340); Assert.True(p.Spend(250));
        p.Name = "mo=nk\ne"; p.Fur = 4; p.Hat = 2; p.Hats = 5; p.Class = ApeClass.Floater; p.Volume = 0.4f; p.Streak = 6;
        p.BestTimes[1] = 88.5f;
        Profile q = Profile.Load(p.Save());
        Assert.Equal(p.Save(), q.Save()); Assert.Equal(12, q.Level); Assert.Equal(340, q.Xp); Assert.Equal(77, q.Scrap);
        Profile old = Profile.Load("v=1\nlevel=12\nxp=340\nscrap=77\nlife=9000\nhats=5\nhat=2\n"); Assert.Equal(12, old.Level); Assert.Equal(77, old.Scrap); Assert.Equal(2, old.Hat); Assert.True(old.Honest);
        foreach (string junk in new[] { null, "", "level=-5\nxp=999999\nhat=3\nfur=99\nvol=NaN", "=\n==\nlevel=abc", "level=9999999999999" })
        {
            Profile j = Profile.Load(junk);
            Assert.InRange(j.Level, 1, Profile.MaxLevel); Assert.InRange(j.Fur, 0, Looks.Furs.Length - 1); Assert.True(j.Owns(j.Hat)); Assert.True(j.Xp < Profile.CostOf(j.Level));
            New(j);
        }
    }

    [Fact]
    public void Bots_give_you_room_in_the_lobby()
    {
        Game g = New(); Vector3[] spots = { new Vector3(2.8f, 0.7f, 10.6f), new Vector3(-7.4f, 0.7f, -2.6f), new Vector3(0, 0.7f, -1.2f), new Vector3(-17.4f, 0.7f, 0.6f) }; int close = 0, seen = 0; float least = 99;
        foreach (Vector3 spot in spots)
        {
            // One lands right on top of you, and all of them want to stand where you stand.
            g.Sim.Place(g.Sim.Me, spot, 0); var bots = g.Sim.Apes.Where(a => a.IsBot && !a.IsDummy).ToList();
            g.Sim.Drop(bots[0], new Vector3(spot.X, 0, spot.Z)); Run(g, 0.6f);
            for (int i = 0; i < 40; i++)
            {
                if (i % 8 == 0) foreach (Ape a in bots) g.Sim.SendBot(a, new Vector3(spot.X, 0, spot.Z), new Vector3(0, 1, 11));
                Run(g, 0.5f);
                foreach (Ape a in g.Sim.Apes.Where(a => a.IsBot && !a.IsDummy))
                {
                    seen++; Vector3 d = a.Head - g.Sim.Me.Head; d.Y = 0; least = Math.Min(least, d.Length()); if (d.Length() < 0.8f) close++;
                    Assert.True(a.Head.X > -21 && a.Head.X < 11 && a.Head.Z > -9 && a.Head.Z < 13 && a.Head.Y > 0.3f, $"{a.Name} left the room at {a.Head}");
                    Assert.True(g.Sim.World.Nearest(a.Head, 0.3f, out Hit wall) > 0.05f, $"{a.Name} is inside {wall.Mat} at {a.Head}");
                }
            }
        }
        _out.WriteLine($"{seen} looks, {close} too close, nearest {least:0.00} m");
        Assert.True(seen > 100 && close < seen / 100, $"{close} of {seen} looks had a bot in your face");
    }

    [Fact]
    public void Public_servers_can_be_joined_and_fill_the_lobby_with_bots()
    {
        Game g = New();
        var list = Servers.List(0, 0);
        int pick = list.FindIndex(1, s => s.Players < s.Max);
        g.Press("server" + pick);
        Assert.Equal(list[pick].Name, g.Server.Name); Assert.Equal(list[pick].Mode, g.Mode);
        Assert.InRange(g.Sim.Apes.Count(a => a.IsBot && !a.IsDummy), 2, 7);
        for (double t = 0; t < 2000; t += 7) Assert.All(Servers.List(1, t), s => Assert.InRange(s.Players, 1, s.Max));
    }

    [Fact]
    public void Hats_cost_scrap_and_need_a_level()
    {
        var p = Rich(1000); Game g = New(p);
        g.Press("hat3"); Assert.Equal(0, p.Hat);
        g.Press("hat1"); Assert.Equal(1, p.Hat); Assert.Equal(850, p.Scrap);
        g.Press("hat0"); g.Press("hat1"); Assert.Equal(850, p.Scrap);
        g.Press("class1"); Assert.Equal(ApeClass.Diver, p.Class); p.AddScrap(1000); p.BuyXp(1000); Assert.Equal(5, p.Level); g.Press("class1"); Assert.Equal(ApeClass.Rusher, p.Class);
    }

    [Fact]
    public void Outfits_cost_scrap_need_a_level_and_stay_yours()
    {
        var p = Rich(2000); Game g = New(p);
        g.Press("outfit3"); Assert.Equal(0, p.Outfit); Assert.Equal(2000, p.Scrap);
        g.Press("outfit1"); Assert.Equal(1, p.Outfit); Assert.Equal(1, g.Sim.Me.Outfit); Assert.Equal(1880, p.Scrap);
        g.Press("outfit0"); g.Press("outfit1"); Assert.Equal(1880, p.Scrap); Assert.True(p.Honest);
        Profile q = Profile.Load(p.Save()); Assert.Equal(1, q.Outfit); Assert.True(q.OwnsOutfit(1)); Assert.False(q.OwnsOutfit(3)); Assert.True(q.Honest);
        // Writing one into the save by hand does not make it yours.
        p.Outfits |= 1L << 8; Assert.False(p.Honest); p.Balance(); Assert.False(p.OwnsOutfit(8)); Assert.True(p.OwnsOutfit(1)); Assert.True(p.Honest);
        Profile j = Profile.Load("v=1\nlevel=3\noutfit=99\nhat=-4\n"); Assert.True(j.OwnsOutfit(j.Outfit)); Assert.True(j.Owns(j.Hat));
    }

    [Fact]
    public void Bots_only_wear_what_their_level_could_buy()
    {
        var seen = new HashSet<int>();
        for (uint seed = 1; seed < 40; seed++)
        {
            Game g = New(Rich(0, 1 + (int)seed % 30), seed);
            foreach (Ape a in g.Sim.Apes) if (!a.IsDummy && a != g.Sim.Me) { Assert.InRange(Looks.Hats[a.Hat].Level, 0, a.Level); Assert.InRange(Looks.Outfits[a.Outfit].Level, 0, a.Level); seen.Add(a.Outfit); }
        }
        Assert.True(seen.Count >= 4, seen.Count + " different outfits");
    }

    [Fact]
    public void The_keyboard_writes_your_name_over_your_head()
    {
        var p = new Profile(); Game g = New(p); g.Press("tab2"); Assert.Equal(Profile.NoName, p.Name);
        g.Type('<'); Assert.Equal(Profile.NoName, p.Name);
        foreach (char c in "MO 7") g.Type(c); Assert.Equal("MO 7", p.Name); Assert.Equal("MO 7", g.Sim.Me.Name);
        foreach (char c in "ABCDEFGHIJKL") g.Type(c); Assert.Equal(Profile.NameMax, p.Name.Length); Assert.Equal(p.Name, Profile.Load(p.Save()).Name);
        for (int i = 0; i < 20; i++) g.Type('<'); Assert.Equal(Profile.NoName, p.Name); Assert.Equal(Profile.NoName, g.Sim.Me.Name);
        // Every key can be found with a finger.
        Pad k = g.Find("keys"); foreach (char c in Pad.Keys) Assert.Equal(c, k.KeyUnder(k.KeySpot(c)));
    }

    [Fact]
    public void Talking_and_getting_hurt_open_the_mouth_and_it_shuts_again()
    {
        Game g = New(); Ape me = g.Sim.Me; Run(g, 0.2f); Assert.Equal(0, me.Mouth);
        me.Talk = 0.6f; Assert.Equal(0.6f, me.Mouth, 3); me.Talk = 0; Assert.Equal(0, me.Mouth);
        me.Safe = 0; Assert.True(g.Sim.Hurt(me, 5, Cause.Disc, Vector3.Zero, out _)); Assert.True(me.Mouth > 0.4f, me.Mouth.ToString()); Run(g, 1f); Assert.Equal(0, me.Mouth);
    }

    [Fact]
    public void A_voice_opens_the_mouth_and_a_fan_does_not()
    {
        const int rate = 16000, n = 256; const float dt = n / (float)rate; var v = new Voice(); var rng = new Rng(5); float t = 0;
        float Sound(float seconds, float loud, float pitch, float noise) { float most = 0; for (float s = 0; s < seconds; s += dt) { var b = new float[n]; for (int i = 0; i < n; i++, t += 1f / rate) b[i] = loud * M.Sin(t * pitch * 6.2832f) + noise * rng.Range(-1, 1); v.Hear(b, n, rate, dt); most = Math.Max(most, v.Open); } return most; }
        Assert.Equal(0, Sound(2, 0, 200, 0)); Sound(3, 0, 200, 0.02f); Assert.True(Sound(3, 0, 200, 0.02f) < 0.05f);
        float wide = Sound(0.4f, 0.4f, 700, 0.02f), ah = v.Round; Assert.True(wide > 0.6f, $"ah {wide}"); wide = Sound(0.4f, 0.4f, 220, 0.02f); Assert.True(wide > 0.6f, $"oo {wide}"); Assert.True(v.Round > ah + 0.4f, $"{ah} {v.Round}");
        Sound(5, 0.45f, 500, 0.02f); Assert.True(v.Open > 0.5f, $"five seconds of screaming {v.Open}");
        Sound(0.6f, 0, 200, 0.02f); Assert.True(v.Open < 0.05f, $"after {v.Open}");
        for (int i = 0; i < 60; i++) v.Hush(0.016f); Assert.Equal(0, v.Open); v.Hear(new[] { float.NaN, 1 }, 2, rate, dt); v.Hear(new float[0], 0, rate, dt); Assert.True(M.Finite(v.Open) && M.Finite(v.Round));
    }

    // ---------------------------------------------------------------- ripping

    static PlayerInput Reach(Ape me, Vector3 left, Vector3 right, bool gl, bool gr) => new PlayerInput
    {
        Pose = new ApeInput { Left = left - me.Head, Right = right - me.Head, Look = me.Look }, Aim = me.Look, GripL = gl, GripR = gr
    };

    [Fact]
    public void Grabbing_the_practice_apes_arm_and_pulling_rips_it_off_into_your_hand()
    {
        Game g = New(); Run(g, 0.5f);
        Sim s = g.Sim; Ape d = s.Apes.First(a => a.IsDummy), me = s.Me;
        s.Place(me, M.Flat(d.Head) + d.Look * 0.75f + M.Up * 0.1f, 0, Idle.Pose);
        Vector3 rest = me.Head + new Vector3(0, -0.2f, 0);
        Vector3 grab = d.HandL;
        for (int i = 0; i < 20; i++) g.Step(Reach(me, rest, grab, false, false), Dt);
        g.Step(Reach(me, rest, grab, false, true), Dt);
        Assert.Equal(Sim.Hold.Limb, s.Holding(false));
        bool ripped = false; float most = 0;
        for (int i = 0; i < 40 && !ripped; i++)
        {
            Vector3 pull = grab + d.Look * (i * 0.025f) + M.Up * (i * 0.01f);
            g.Step(Reach(me, rest, pull, false, true), Dt);
            most = Math.Max(most, d.StretchL);
            ripped = g.Events.Any(e => e.Kind == EvKind.RipArm);
        }
        Assert.True(ripped, "stretched " + most); Assert.True(most > 0.25f, "the arm stretches first");
        Assert.False(d.LeftArm); Assert.True(d.Alive);
        Assert.Equal(Sim.Hold.Gib, s.Holding(false));
        Assert.Equal(Part.ArmL, s.Gibs.Single(x => x.HeldBy == 1).Part);
        Run(g, 8f); Assert.True(d.LeftArm, "the dummy grows it back");
    }

    [Fact]
    public void Your_own_torn_arm_can_be_stuck_back_on_and_you_can_move_without_it()
    {
        Game g = New(); Run(g, 0.5f); Sim s = g.Sim; Ape me = s.Me;
        s.RipArm(me, true, Cause.Shreddy, M.Up);
        Assert.False(me.LeftArm); Assert.True(me.Bleed > 0);
        Gib arm = s.Gibs.Single(x => x.Part == Part.ArmL && x.Owner == 0);
        Run(g, 1.5f);
        s.Place(me, M.Flat(arm.Pos) + new Vector3(0, 0.05f, -0.2f), 0, Idle.Pose);
        for (int i = 0; i < 20; i++) g.Step(Reach(me, me.Head, arm.Pos, false, i > 10), Dt);
        Assert.Equal(1, arm.HeldBy);
        for (int i = 0; i < 60 && !me.LeftArm; i++) g.Step(Reach(me, me.Head, Vector3.Lerp(me.HandR, me.Shoulder(true), 0.2f), false, true), Dt);
        Assert.True(me.LeftArm);
    }

    static Sim Arena(Mode mode = Mode.DiveRun)
    {
        MapDef map = Stages.Build("skies");
        var s = new Sim(map, mode, new Mods(), 5, false);
        s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, map.Spawn, 0, Idle.Pose);
        for (int i = 0; i < 40; i++) s.Step(Idle, Dt);
        s.Events.Clear();
        return s;
    }

    [Fact]
    public void Diving_into_an_attack_parries_it_and_a_stunned_enemy_can_be_torn_in_half()
    {
        Sim s = Arena(); Ape me = s.Me;
        s.AddFoe(Foe.Corrupt); Enemy e = s.Enemies[0];
        e.Pos = me.Chest + M.Forward * 1.5f; e.Aim = -M.Forward; e.Go(FoeState.Strike);
        var dive = Idle; dive.Dive = true;
        for (int i = 0; i < 20 && e.Stun <= 0; i++) s.Step(dive, Dt);
        Assert.True(e.Stun > 5f, "parry stuns"); Assert.Equal(1, me.Parries); Assert.Equal(100, me.Hp); Assert.True(me.LeftArm && me.RightArm);

        s.Place(me, s.Map.Spawn - M.Up * 0.7f, 0, Idle.Pose);
        for (int i = 0; i < 20; i++) { e.Pos = me.Head + M.Forward * 0.5f; e.Vel = Vector3.Zero; s.Step(Idle, Dt); }
        int scrap = s.Scrap;
        for (int i = 0; i < 60 && !e.Gone; i++)
        {
            float w = 0.15f + Math.Max(0, i - 10) * 0.02f;
            e.Pos = me.Head + M.Forward * 0.5f;
            s.Step(Reach(me, e.Pos - M.Right * w, e.Pos + M.Right * w, i > 5, i > 5), Dt);
        }
        Assert.True(e.Gone); Assert.Equal(scrap + Sim.FoePay[(int)Foe.Corrupt], s.Scrap); Assert.Contains(s.Events, x => x.Kind == EvKind.FoeRip);
    }

    [Fact]
    public void A_missed_parry_hurts_and_corrupt_takes_an_arm()
    {
        Sim s = Arena(); s.AddFoe(Foe.Corrupt); Enemy e = s.Enemies[0];
        e.Pos = s.Me.Chest + M.Forward * 1.5f; e.Aim = -M.Forward; e.Go(FoeState.Strike);
        for (int i = 0; i < 20 && s.Me.Hp >= 100; i++) s.Step(Idle, Dt);
        Assert.InRange(s.Me.Hp, 50, 70); Assert.Equal(1, s.Me.Arms); Assert.Contains(s.Gibs, g => g.Part == Part.ArmL || g.Part == Part.ArmR);
    }

    [Fact]
    public void Easy_enemies_hurt_less_than_hard_ones_and_leave_your_arms_on()
    {
        foreach (Foe f in new[] { Foe.Cubey, Foe.Disc })
        {
            Sim s = Arena(); Enemy e = s.AddFoe(f); e.Pos = s.Me.Chest + M.Forward * 1.5f; e.Aim = -M.Forward; e.Go(FoeState.Strike);
            for (int i = 0; i < 20 && s.Me.Hp >= 100; i++) s.Step(Idle, Dt);
            Assert.InRange(s.Me.Hp, 80, 95); Assert.Equal(2, s.Me.Arms);
        }
    }

    [Fact]
    public void Disc_comes_back_the_way_it_came()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Disc); e.Pos = s.Me.Chest + new Vector3(5, 3, -4); Vector3 from = e.Pos; e.Aim = M.Forward; e.Go(FoeState.Strike); float far = 0;
        for (int i = 0; i < 400 && e.State != FoeState.Drift; i++) { s.Step(Idle, Dt); far = Math.Max(far, (e.Pos - from).Length()); }
        Assert.True(far > 10, "flew " + far); Assert.True((e.Pos - from).Length() < 1f, "ended " + (e.Pos - from).Length());
    }

    [Fact]
    public void Standing_still_brings_shreddy_up_and_it_takes_an_arm_unless_you_dive()
    {
        foreach (bool dive in new[] { false, true })
        {
            Sim s = Arena(); Enemy e = s.AddFoe(Foe.Shreddy); e.Next = 0; bool held = false;
            for (int i = 0; i < 72 * 12 && s.Me.Arms == 2 && !(dive && held && s.Me.HeldBy == -1); i++) { var p = Idle; p.Dive = dive && s.Me.HeldFor > 0.3f; s.Step(p, Dt); held |= s.Me.HeldBy == 0; s.Me.Hp = 100; }
            Assert.True(held, "never bit"); Assert.Equal(dive ? 2 : 1, s.Me.Arms);
        }
    }

    [Fact]
    public void Marsh_goo_slows_you_and_wears_off()
    {
        Sim s = Arena(); s.Shots.Add(new Shot { Pos = s.Me.Chest + M.Forward * 2, Vel = -M.Forward * 12, Life = 2 });
        for (int i = 0; i < 20; i++) s.Step(Idle, Dt);
        Assert.True(s.Me.Sticky > 1.5f); Assert.Equal(88, s.Me.Hp); for (int i = 0; i < 72 * 3; i++) s.Step(Idle, Dt); Assert.True(s.Me.Sticky <= 0);
    }

    [Fact]
    public void Shreddy_is_huge_never_stops_moving_and_hangs_together()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Shreddy); e.Next = 999; e.Bump = 999; float path = 0, up = -99, down = 99; Vector3 last = e.Pos; bool dug = false;
        for (int i = 0; i < 72 * 14; i++)
        {
            s.Step(Idle, Dt); path += (e.Pos - last).Length(); last = e.Pos; s.Me.Hp = 100; up = Math.Max(up, e.Pos.Y - s.Me.Head.Y); down = Math.Min(down, e.Pos.Y - s.Me.Head.Y); dug |= s.Events.Any(x => x.Kind == EvKind.Dig); s.Events.Clear();
            for (int k = 1; k < e.Rings.Length; k++) Assert.InRange((e.Rings[k] - e.Rings[k - 1]).Length(), Sim.WormGap - 0.01f, Sim.WormGap + 0.01f);
        }
        Assert.True((Sim.WormRings - 1) * Sim.WormGap > 12, "twelve metres of worm"); Assert.True(path > 90, "swam " + path); Assert.True(up > 0.5f && down < -2f, $"over and under you: {up} {down}"); Assert.True(dug, "through the ground");
    }

    [Fact]
    public void Shreddys_body_pushes_you_and_a_moving_player_gets_lunged_at()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Shreddy); e.Next = 999; e.Pos = s.Me.Chest + new Vector3(4, 0, 0); for (int k = 0; k < e.Rings.Length; k++) e.Rings[k] = e.Pos - M.Right * (k * Sim.WormGap); s.Step(Idle, Dt);
        Assert.Contains(s.Events, x => x.Kind == EvKind.Shove); Assert.Equal(100, s.Me.Hp);

        // Before it lunges it stands up in front of you, neck in the air and the rest in its hole, wherever it came from.
        foreach (Vector3 from in new[] { new Vector3(12, -4, 0), new Vector3(-9, 3, -9), new Vector3(0, -8, 14), new Vector3(3, 6, -12) })
        {
            s = Arena(); e = s.AddFoe(Foe.Shreddy); e.Pos = s.Me.Head + from; e.Vel = M.Norm(from, M.Up) * 5; for (int k = 0; k < e.Rings.Length; k++) e.Rings[k] = e.Pos + M.Down * (k * Sim.WormGap); e.Trick = 1; e.Shots = 0; e.Bump = 99; e.Go(FoeState.Warn); s.Map.At(s.Me.Distance, out Vector3 track); Vector3 fwd = M.Norm(M.Flat(track), M.Forward); float t = 0;
            while (e.State == FoeState.Warn && t < 6) { s.Me.Hp = 100; s.Step(Idle, Dt); t += Dt; }
            Vector3 d = e.Pos - s.Me.Head; Assert.True(e.State == FoeState.Strike, $"from {from}: {e.State} after {t:0.00}s, phase {e.Shots}, {d}"); Assert.InRange(d.Length(), 3.5f, 8f); Assert.True(Vector3.Dot(M.Norm(M.Flat(d), M.Up), fwd) > 0.8f, $"in front: {d}"); Assert.True(d.Y > 0.5f && e.Rings[12].Y < e.Pos.Y - 3, "stands up"); Assert.InRange(t, 1, 4.2f);
        }

        s = Arena(); e = s.AddFoe(Foe.Shreddy); e.Pos = s.Me.Chest + M.Forward * 1.8f; e.Aim = -M.Forward; e.Trick = 1; e.Go(FoeState.Strike); for (int i = 0; i < 20 && s.Me.Hp >= 100; i++) s.Step(Idle, Dt); Assert.Equal(76, s.Me.Hp); Assert.Equal(2, s.Me.Arms);
    }

    private static Enemy Bomby(Sim s, int trick, float away) { Enemy e = s.AddFoe(Foe.Bomby); e.Next = 0; e.Trick = trick; e.Pos = s.Me.Chest + M.Forward * away; return e; }

    [Fact]
    public void Bomby_throws_three_bombs_that_go_off()
    {
        Sim s = Arena(); Enemy e = Bomby(s, Sim.Throws, 7); int thrown = 0, bangs = 0;
        for (int i = 0; i < 72 * 5; i++) { s.Step(Idle, Dt); thrown += s.Events.Count(x => x.Kind == EvKind.Toss); bangs += s.Events.Count(x => x.Kind == EvKind.Boom); s.Events.Clear(); e.Next = Math.Max(e.Next, 1); }
        Assert.Equal(3, thrown); Assert.Equal(3, bangs); Assert.True(s.Me.Hp < 100, "they land where you are"); Assert.True(e.Here && e.Stun <= 0, "its own bombs do not bother it"); Assert.NotEqual(Sim.Throws, e.Trick);
        Assert.All(Enumerable.Range(s.Map.Spots.Count, Sim.Thrown), i => Assert.True(s.Blasts[i].Gone));
    }

    [Fact]
    public void A_bomb_you_catch_and_throw_back_stuns_bomby()
    {
        Sim s = Arena(); Enemy e = Bomby(s, Sim.Throws, 6); e.Next = 999; int at = s.Map.Spots.Count; Ape me = s.Me;
        s.Blasts[at] = new Blast { Pos = me.HandR, Fuse = 2, Lit = true, Loose = true, HeldBy = -1, By = 1 };
        for (int i = 0; i < 3; i++) { s.Blasts[at].Pos = me.HandR; s.Blasts[at].Vel = Vector3.Zero; s.Step(Reach(me, me.HandL, me.HandR, false, true), Dt); }
        Assert.True(s.Blasts[at].HeldBy >= 0, "caught"); Assert.Equal(0, s.Blasts[at].By);
        s.Blasts[at].HeldBy = -1; s.Blasts[at].Loose = true; s.Blasts[at].Pos = me.Chest + M.Forward * 2; for (int i = 0; i < 72 && e.Stun <= 0; i++) { s.Blasts[at].Vel = M.Norm(e.Pos - s.Blasts[at].Pos, M.Forward) * 14; s.Step(Idle, Dt); }
        Assert.True(e.Stun > 0);
    }

    [Fact]
    public void Bomby_rolls_into_you_and_drops_on_your_head()
    {
        Sim s = Arena(); Enemy e = Bomby(s, Sim.Rolls, 6); bool rolled = false; for (int i = 0; i < 72 * 4 && s.Me.Hp >= 100; i++) { s.Step(Idle, Dt); rolled |= s.Events.Any(x => x.Kind == EvKind.Roll); }
        Assert.True(rolled); Assert.Equal(80, s.Me.Hp); Assert.True(e.Here);

        s = Arena(); e = Bomby(s, Sim.Drops, 6); bool boom = false; float high = 0;
        for (int i = 0; i < 72 * 6 && !boom; i++) { s.Step(Idle, Dt); if (e.State == FoeState.Warn) high = Math.Max(high, e.Pos.Y - s.Me.Head.Y); boom = s.Events.Any(x => x.Kind == EvKind.Boom); s.Events.Clear(); }
        Assert.True(boom && high > 4, "jumped " + high); Assert.True(s.Me.Hp < 100); Assert.False(e.Here); for (int i = 0; i < 72 * 7; i++) s.Step(Idle, Dt); Assert.True(e.Here, "back again");

        s = Arena(); e = Bomby(s, Sim.Drops, 2); for (int i = 0; i < 40; i++) s.Step(Idle, Dt); Assert.Equal(FoeState.Warn, e.State);
        s.StunFoe(0); s.Events.Clear(); for (int i = 0; i < 72 * 3; i++) s.Step(Idle, Dt); Assert.DoesNotContain(s.Events, x => x.Kind == EvKind.Boom); Assert.Equal(100, s.Me.Hp);
    }

    [Fact]
    public void Corrupt_puts_the_lights_out_once_and_you_get_a_torch()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Corrupt); int out_ = 0, torch = 0, on = 0; float dark = 0;
        void Go(float t) { for (int i = 0; i < 72 * t; i++) { e.Pos = s.Me.Head + M.Forward * 6; e.Next = 9; s.Me.Hp = 100; s.Step(Idle, Dt); if (s.Dark > 0.9f) dark += Dt; foreach (Ev v in s.Events) { if (v.Kind == EvKind.LightsOut) out_++; if (v.Kind == EvKind.TorchOn) torch++; if (v.Kind == EvKind.LightsOn) on++; } s.Events.Clear(); } }
        Go(2); Assert.Equal(0, out_); Assert.False(s.Blackout); Go(3); Assert.Equal(1, out_); Assert.Equal(1, torch); Assert.True(s.Torch); Assert.Equal(1, s.Dark);
        Go(Sim.DarkTime); Assert.Equal(1, on); Assert.False(s.Torch); Assert.Equal(0, s.Dark); Assert.InRange(dark, Sim.DarkTime - 2, Sim.DarkTime + 1); Go(20); Assert.Equal(1, out_);

        // Putting it down brings the light back early, and nobody else can do this.
        s = Arena(); e = s.AddFoe(Foe.Corrupt); out_ = torch = on = 0; Go(6); Assert.True(s.Torch); s.StunFoe(0); Go(1); Assert.Equal(1, on); Assert.Equal(0, s.Dark);
        foreach (Foe f in new[] { Foe.Cubey, Foe.Disc, Foe.Marsh }) { s = Arena(); e = s.AddFoe(f); out_ = 0; Go(8); Assert.Equal(0, out_); }
    }

    [Fact]
    public void Every_enemy_is_drawn_in_every_state_from_every_side_facing_you()
    {
        Assert.Equal(60, (int)Cut.Fire4); Assert.Equal(101, (int)Cut.BoxyDazed); var art = new FoeArt(); var rng = new Rng(3);
        foreach (bool blood in new[] { true, false }) for (Foe f = 0; f < Foe.Count; f++) foreach (FoeState st in Enum.GetValues<FoeState>()) foreach (float stun in new[] { 0f, 3f }) for (int k = 0; k < 12; k++)
        {
            var e = new Enemy { Kind = f, State = st, Stun = stun, Pull = stun > 0 ? k * 0.09f : 0, Size = Sim.SizeOf(f), T = k * 0.11f, Trick = k % 3, Shots = k % 4, Late = k == 5, Aim = M.Norm(new Vector3(rng.Range(-1, 1), rng.Range(-1, 1), rng.Range(-1, 1)), M.Up) };
            if (f == Foe.Shreddy) { e.Rings = new Vector3[Sim.WormRings]; for (int i = 0; i < e.Rings.Length; i++) e.Rings[i] = -e.Aim * (i * Sim.WormGap); }
            Vector3 eye = k == 11 ? new Vector3(0, 6, 0) : k == 10 ? new Vector3(0.001f, 0, 0) : M.Norm(new Vector3(rng.Range(-1, 1), rng.Range(-0.7f, 0.7f), rng.Range(-1, 1)), M.Up) * 5; art.Blood = blood; art.Begin(eye, k * 0.73f, Dt); art.Draw(e, k);
            bool glows = f == Foe.Bulby && stun <= 0 && (st == FoeState.Strike || st == FoeState.Angry || st == FoeState.Warn && e.T > 0.4f); Assert.True(art.Ink.Tris.Count > 0 != glows); Assert.Equal(f == Foe.Corrupt || glows, art.Fire.Tris.Count > 0); Assert.Equal(f == Foe.Corrupt, art.FireHeat > 0);
            foreach (MeshData m in new[] { art.Ink, art.Fire })
            {
                Assert.All(m.Tris, i => Assert.InRange(i, 0, m.Pos.Count - 1)); Assert.All(m.Uv, u => Assert.True(u.X >= 0 && u.X <= 1 && u.Y >= 0 && u.Y <= 1)); Assert.All(m.Pos, p => Assert.True(M.Finite(p) && p.Length() < (f == Foe.Shreddy ? 21 : 8.2f), $"{f} {st} {p}"));
                if (k < 10 && f != Foe.Shreddy) for (int i = 0; i < m.Tris.Count; i += 3) { Vector3 a = m.Pos[m.Tris[i]], n = Vector3.Cross(m.Pos[m.Tris[i + 1]] - a, m.Pos[m.Tris[i + 2]] - a); Assert.True(Math.Abs(Vector3.Dot(M.Norm(n, M.Up), M.Norm(eye, M.Up))) > 0.75f, $"{f} {st} is seen from the side"); }
            }
        }
        MeshData coat = ApeModel.Coat(); Assert.All(coat.Tris, i => Assert.InRange(i, 0, coat.Pos.Count - 1)); Assert.All(coat.Pos, p => Assert.True(M.Finite(p)));
    }

    [Fact]
    public void Dying_bursts_the_body_and_a_spare_brings_you_back_whole()
    {
        Sim s = Arena(); s.Hurt(s.Me, 500, Cause.Bomb, M.Up, out _);
        Assert.False(s.Me.Alive); Assert.Equal(5, s.Gibs.Count(g => g.Owner == 0)); Assert.Equal(1, s.Spares);
        for (int i = 0; i < 72 * 4; i++) s.Step(Idle, Dt);
        Assert.True(s.Me.Alive && s.Me.LeftArm && s.Me.RightArm); Assert.False(s.Over);
        s.Spares = 0; s.Me.Safe = 0; s.Hurt(s.Me, 500, Cause.Bomb, M.Up, out _); Assert.True(s.Over); Assert.False(s.Won);
    }

    [Fact]
    public void Running_out_of_time_brings_corrupt_and_nothing_stops_it()
    {
        Sim s = Arena(); s.Timer = 0.01f; s.Spares = 0;
        for (int i = 0; i < 72 * 60 && !s.Over; i++) { var d = Idle; d.Dive = i % 20 < 10; s.Step(d, Dt); }
        Assert.True(s.Over); Assert.Equal(Cause.TimeUp, s.OverCause);
        Assert.Contains(s.Enemies, e => e.Kind == Foe.Corrupt && e.Late);
    }

    [Fact]
    public void As_the_beast_you_can_rip_arms_and_tear_apes_in_half()
    {
        Sim s = Arena(Mode.Hunt); s.Me.IsBeast = true; s.Timer = 100;
        Ape v = s.AddBot("victim", 1, 0, 1, 0.5f); s.AddBot("other", 2, 0, 1, 0.5f);
        void Close() { s.Place(s.Me, s.Map.Spawn + new Vector3(0, -0.7f, 0), 0, Idle.Pose); v.Stun = 60; v.Head = s.Me.Head + new Vector3(0, 0, 0.62f); v.Look = -M.Forward; }
        Close();
        for (int i = 0; i < 60 && v.Arms == 2; i++) { v.Stun = 60; v.HandL = v.Shoulder(true) + new Vector3(0, -0.2f, -0.2f); Vector3 h = v.Shoulder(true) + new Vector3(0, -0.1f, -0.1f - Math.Max(0, i - 8) * 0.03f); s.Step(Reach(s.Me, h, s.Me.Head - M.Up * 0.2f, i > 5, false), Dt); }
        Assert.Equal(1, v.Arms); Assert.Equal(1, s.Me.Rips); Assert.InRange(v.Hp, 55, 70);
        for (int i = 0; i < 30; i++) s.Step(Idle, Dt);
        Close();
        for (int i = 0; i < 60 && v.Alive; i++) { v.Stun = 60; float w = 0.05f + Math.Max(0, i - 8) * 0.025f; s.Step(Reach(s.Me, v.Chest - M.Right * w, v.Chest + M.Right * w, i > 5, i > 5), Dt); }
        Assert.False(v.Alive); Assert.True(v.Out); Assert.Contains(s.Events, e => e.Kind == EvKind.RipHalf);
    }

    // ---------------------------------------------------------------- whole rounds

    [Theory]
    [InlineData("skies")] [InlineData("rust")] [InlineData("burn")]
    public void Bots_can_finish_every_stage(string id)
    {
        MapDef map = Stages.Build(id);
        var s = new Sim(map, Mode.LastLap, new Mods(), 11, false);
        s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, map.Spawn, 0, Idle.Pose);
        for (int i = 0; i < 5; i++) s.AddBot("b" + i, i, 0, 1, i / 4f);
        var times = new List<float>();
        for (int i = 0; i < 72 * 200 && s.Lap == 1 && !s.Over; i++) { s.Step(Idle, Dt); foreach (Ev e in s.Events) if (e.Kind == EvKind.Finish) times.Add(s.Clock); s.Events.Clear(); }
        _out.WriteLine(id + ": " + string.Join(" ", times.Select(t => t.ToString("0"))));
        Assert.True(times.Count >= 3, "only " + times.Count);
        Assert.True(s.Over && !s.Won, "standing still loses");
        Assert.InRange(times[0], 40, 130);
    }

    [Fact]
    public void Last_lap_cuts_the_slowest_each_lap_until_one_is_left()
    {
        Sim s = Arena(Mode.LastLap); for (int i = 0; i < 5; i++) s.AddBot("b" + i, i, 0, 1, i / 4f);
        var left = new List<int>(); int lap = 0;
        for (int i = 0; i < 72 * 600 && !s.Over; i++)
        {
            if (s.Lap != lap && s.Countdown <= 0 && s.Intermission <= 0) { lap = s.Lap; left.Add(s.Alive); }
            if (!s.Me.Finished && s.Me.Alive && s.Countdown <= 0 && s.Intermission <= 0 && i % 2000 == 1999) s.Finish(s.Me);
            s.Step(Idle, Dt);
        }
        Assert.Equal(new[] { 6, 4, 2 }, left); Assert.True(s.Won); Assert.Equal(1, s.Alive);
    }

    [Fact]
    public void Last_lap_works_with_the_autopilot_racing()
    {
        MapDef map = Stages.Build("rust");
        var s = new Sim(map, Mode.LastLap, new Mods { Hp = 1e6f }, 4, false) { Countdown = 1 };
        s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, map.Spawn, 0, Idle.Pose);
        for (int i = 0; i < 5; i++) s.AddBot("b" + i, i, 0, 1, 0.05f);
        var pilot = new Autopilot(); int lap = 1, cuts = 0;
        for (int i = 0; i < 72 * 1000 && !s.Over; i++)
        {
            PlayerInput p = pilot.Step(s, Dt);
            cuts += s.Events.Count(e => e.Kind == EvKind.Cut); s.Events.Clear();
            if (s.Lap != lap && s.Intermission <= 0) { lap = s.Lap; pilot.Next = 1; _out.WriteLine($"lap {lap} at {s.Clock:0}, {s.Alive} left"); }
            s.Step(p, Dt);
        }
        cuts += s.Events.Count(e => e.Kind == EvKind.Cut);
        _out.WriteLine($"over {s.Over} won {s.Won} lap {s.Lap} cuts {cuts} place {s.Me.Place} clock {s.Clock:0}");
        Assert.True(s.Over); Assert.True(cuts >= 2);
    }

    [Fact]
    public void A_bot_beast_catches_and_rips_somebody_and_the_hunt_ends()
    {
        int rips = 0, ended = 0;
        for (uint seed = 1; seed <= 6; seed++)
        {
            MapDef map = Stages.Build("burn");
            var s = new Sim(map, Mode.Hunt, new Mods(), seed, false) { Timer = 130 };
            s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, map.Spawn, 0, Idle.Pose);
            for (int i = 0; i < 5; i++) s.AddBot("b" + i, i, 0, 1, i / 4f);
            s.Apes[1].IsBeast = true; s.Apes[1].LateStart = 5;
            for (int i = 0; i < 72 * 135 && !s.Over; i++) { s.Step(Idle, Dt); rips += s.Events.Count(e => e.Kind is EvKind.RipArm or EvKind.RipHalf); s.Events.Clear(); }
            if (s.Over) ended++;
            Assert.True(s.Me.Out, "an ape that stands still gets eaten");
        }
        Assert.Equal(6, ended); Assert.True(rips >= 12, "rips " + rips);
    }

    [Theory]
    [InlineData(Mode.DiveRun)] [InlineData(Mode.LastLap)] [InlineData(Mode.Hunt)] [InlineData(Mode.Daily)] [InlineData(Mode.Monster)]
    public void Ten_minutes_of_flailing_never_breaks_anything(Mode mode)
    {
        Game g = New(Rich(5000, 12), 21); var r = new Random(4);
        Vector3 V(float s) => new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1) * s;
        Vector3 l = V(1), rr = V(1); int stages = 0, rooms = g.RoomNumber;
        StartMode(g, mode, 1);
        for (int i = 0; i < 72 * 600; i++)
        {
            if (i % 9 == 0) { l = V(1.1f); rr = V(1.1f); }
            var p = new PlayerInput { Pose = new ApeInput { Left = Vector3.Lerp(l, rr, (i % 9) / 9f), Right = Vector3.Lerp(rr, l, (i % 9) / 9f), Look = V(1), Super = r.Next(5) == 0 }, Aim = V(1), Dive = r.Next(20) == 0, GripL = r.Next(8) != 0, GripR = r.Next(8) != 0, Super = r.Next(5) == 0 };
            g.Step(p, Dt);
            if (g.RoomNumber != rooms) { rooms = g.RoomNumber; if (g.Phase == Phase.Stage) stages++; }
            if (g.Phase == Phase.Stage && r.Next(6000) == 0) { g.Sim.Clock = Math.Max(g.Sim.Clock, 90); g.Sim.Finish(g.Sim.Me); }
            if (g.Phase == Phase.Lobby && g.VoteClock < 0 && r.Next(300) == 0) g.Press("vote" + r.Next(3));
            if (g.Phase != Phase.Stage && r.Next(200) == 0) g.Press(g.Pads[r.Next(g.Pads.Count)].Id);
            foreach (Ape a in g.Sim.Apes) Assert.True(M.Finite(a.Head) && M.Finite(a.HandL) && M.Finite(a.HandR) && M.Finite(a.Vel) && M.Finite(a.Hp), $"{a.Name} broke at step {i}");
            foreach (Enemy e in g.Sim.Enemies) Assert.True(M.Finite(e.Pos), e.Kind + " broke");
            Assert.InRange(g.Sim.Gibs.Count, 0, 140); Assert.InRange(g.Fade, 0f, 1f);
        }
        _out.WriteLine($"{mode}: {stages} stages, bank {g.Me.Scrap}, level {g.Me.Level}");
        Assert.True(stages >= 1);
        Assert.Equal(g.Me.Save(), Profile.Load(g.Me.Save()).Save());
    }

    // ---------------------------------------------------------------- gore

    static Gore Slaughter(int style, out Sim s, Action<Sim> act, float seconds)
    {
        s = Arena(); var g = new Gore { Style = style }; act(s);
        for (int i = 0; i < seconds * 72; i++) { g.Step(s, s.Events, Dt); s.Events.Clear(); s.Step(Idle, Dt); Assert.InRange(g.Drops.Count, 0, Gore.MaxDrops); Assert.InRange(g.Stains.Count, 0, Gore.MaxStains); }
        return g;
    }

    [Fact]
    public void Blood_flies_lands_sticks_and_an_arm_stump_keeps_spurting()
    {
        Gore g = Slaughter(0, out Sim s, x => x.RipArm(x.Me, true, Cause.Shreddy, M.Right * 3), 2f);
        Assert.True(g.Stains.Count > 40, "stains " + g.Stains.Count); Assert.True(s.Me.Soak > 0.3f); Assert.True(g.Lens >= 0);
        foreach (Gore.Stain t in g.Stains) { Assert.True(s.World.Nearest(t.Pos, 0.2f, out _) < 0.05f, "a stain is floating"); Assert.InRange(t.Normal.Length(), 0.99f, 1.01f); }
        int before = g.Stains.Count + g.Drops.Count; for (int i = 0; i < 72; i++) { g.Step(s, s.Events, Dt); s.Events.Clear(); s.Step(Idle, Dt); }
        Assert.True(g.Drops.Count > 0 || g.Stains.Count > before, "the stump still bleeds");
    }

    [Fact]
    public void Tearing_somebody_in_half_leaves_a_half_in_each_hand_with_guts_between()
    {
        Game g = New(); Run(g, 0.5f); Sim s = g.Sim; Ape d = s.Apes.First(a => a.IsDummy), me = s.Me;
        s.Place(me, M.Flat(d.Head) + d.Look * 0.75f + M.Up * 0.1f, 0, Idle.Pose);
        Vector3 c = d.Chest + d.Look * 0.1f; float stretched = 0;
        for (int i = 0; i < 120 && d.Alive; i++) { Vector3 w = M.Up * Math.Max(0, i - 15) * 0.012f; g.Step(Reach(me, c - M.Up * 0.1f - w, c + w, i > 10, i > 10), Dt); stretched = Math.Max(stretched, d.StretchBody); }
        Assert.False(d.Alive); Assert.True(stretched > 0.2f, "it stretches first");
        Assert.Equal(Part.Hips, s.Gibs.Single(x => x.HeldBy == 0).Part); Assert.Equal(Part.Chest, s.Gibs.Single(x => x.HeldBy == 1).Part);
        Assert.Contains(s.Gibs, x => x.Part == Part.Heart); Assert.Contains(s.Gibs, x => x.Part == Part.Guts);
        Assert.Equal(2, g.Gore.Ropes.Count);
        for (int i = 0; i < 100; i++) { g.Step(Reach(me, c - M.Up * 0.3f, c + M.Up * 0.3f, true, true), Dt); foreach (Gore.Rope r in g.Gore.Ropes) foreach (Vector3 p in r.P) Assert.True(M.Finite(p)); }
        var mesh = new MeshData(); GoreMesher.Ropes(g.Gore, mesh); Assert.True(mesh.Tris.Count > 1000);
        GoreMesher.Stains(g.Gore, mesh); Assert.True(mesh.Tris.Count > 100); foreach (Vector2 uv in mesh.Uv) { Assert.InRange(uv.X, 0, 1); Assert.InRange(uv.Y, 0, 1); }
    }

    [Fact]
    public void Pulling_a_head_off_brings_the_spine()
    {
        Game g = New(); Run(g, 0.5f); Sim s = g.Sim; Ape d = s.Apes.First(a => a.IsDummy), me = s.Me;
        s.Place(me, M.Flat(d.Head) + d.Look * 0.75f + M.Up * 0.1f, 0, Idle.Pose); Vector3 h = d.Head + d.Look * 0.12f;
        for (int i = 0; i < 120 && d.Alive; i++) g.Step(Reach(me, me.Head - M.Up * 0.2f, h + M.Up * Math.Max(0, i - 15) * 0.012f, false, i > 10), Dt);
        Gib head = s.Gibs.Single(x => x.HeldBy == 1); Assert.Equal(Part.Head, head.Part); Assert.True(head.Spine);
    }

    [Fact]
    public void Gore_never_changes_the_game_and_can_be_confetti_or_off()
    {
        Gore off = Slaughter(2, out Sim a, x => x.Die(x.Me, Cause.Bomb, M.Up), 1.5f), paper = Slaughter(1, out Sim b, x => x.Die(x.Me, Cause.Bomb, M.Up), 1.5f), red = Slaughter(0, out Sim c, x => x.Die(x.Me, Cause.Bomb, M.Up), 1.5f);
        Assert.Empty(off.Drops); Assert.Empty(off.Stains); Assert.NotEmpty(paper.Stains); Assert.Empty(paper.Mist);
        Assert.Equal(a.Gibs.Count, c.Gibs.Count); for (int i = 0; i < a.Gibs.Count; i++) { Assert.Equal(a.Gibs[i].Pos, c.Gibs[i].Pos); Assert.Equal(a.Gibs[i].Pos, b.Gibs[i].Pos); }
        var m = new MeshData(); GoreMesher.Ropes(paper, m); Assert.Empty(m.Pos);
    }

    [Fact]
    public void Every_mesh_is_whole()
    {
        void Check(string n, MeshData m)
        {
            Assert.True(m.Tris.Count > 0 && m.Tris.Count % 3 == 0, n); Assert.True(m.Pos.Count < 65000, n + " " + m.Pos.Count); Assert.Equal(m.Pos.Count, m.Col.Count); Assert.Equal(m.Pos.Count, m.Uv.Count);
            Assert.All(m.Pos, p => Assert.True(M.Finite(p), n)); Assert.All(m.Tris, t => Assert.InRange(t, 0, m.Pos.Count - 1));
        }
        foreach (var (n, p) in new[] { ("head", ApeModel.Head()), ("chest", ApeModel.Chest()), ("hips", ApeModel.Hips()), ("upper", ApeModel.UpperArm()), ("fore", ApeModel.ForeArm()), ("hand", ApeModel.Hand()) }) { if (n == "hand") Assert.Empty(p.Fur.Tris); else Check(n, p.Fur); Check(n, p.Rest); Check(n, p.Soak); if (n == "head" || n == "chest") Check(n, p.Wound); if (p.Stump.Pos.Count > 0) Check(n, p.Stump); }
        for (Part p = Part.Heart; p <= Part.Brain; p++) Check(p.ToString(), Flesh.Organ(p));
        foreach (HatInfo h in Looks.Hats) if (h.Id != "none") Check(h.Id, ApeModel.Hat(h.Id));
        for (int i = 0; i <= 4; i++) Check("mouth " + i, ApeModel.Mouth(i / 4f, i % 2));
        foreach (OutfitInfo o in Looks.Outfits)
        {
            PartMesh[] on = new[] { Bone.Chest, Bone.Hips, Bone.UpperR, Bone.ForeR, Bone.HandR, Bone.Head }.Select(b => ApeModel.Outfit(o.Id, b, o.Covers)).ToArray();
            Assert.Null(on[4]); Assert.Null(on[5]); Assert.Equal(o.Id == "none", on.All(m => m == null));
            foreach (PartMesh m in on) if (m != null) { Check(o.Id, m.Rest); if (m.Fur.Tris.Count > 0) Check(o.Id, m.Fur); if (o.Covers) Check(o.Id, m.Soak); else Assert.Empty(m.Soak.Tris); }
            if (o.Covers) { Check(o.Id, on[0].Fur); Check(o.Id, on[1].Fur); Check(o.Id, on[2].Fur); }
        }
        foreach (Theme t in Themes.All) foreach (MapPiece p in MapMesher.Build(Stages.Build(t.Id))) Check(t.Id, p.Mesh);
        foreach (MapDef d in new[] { Rooms.Lobby(), Rooms.ShopRoom() }) foreach (MapPiece p in MapMesher.Build(d)) Check(d.Name, p.Mesh);
    }

    [Fact]
    public void Respawning_ignores_where_you_stand_in_your_real_room_and_faces_you_down_the_track()
    {
        Game g = New(); Vector3 off = new Vector3(0.9f, 1.55f, -0.7f); const float real = 120f;
        PlayerInput Real()
        {
            // A headset only knows the play space: 0.9 m off centre, turned 120 degrees.
            Quaternion q = M.Yaw(real); float world = real + g.Sim.Me.Motor.RigYaw;
            return new PlayerInput { Pose = new ApeInput { Head = off, Left = off + M.Rotate(q, new Vector3(-0.3f, -0.2f, 0.2f)), Right = off + M.Rotate(q, new Vector3(0.3f, -0.2f, 0.2f)), Look = M.Rotate(M.Yaw(world), M.Forward) }, Aim = M.Forward };
        }
        void Check(string when)
        {
            Vector3 at = g.Sim.Me.Head; g.Step(Real(), Dt); Ape me = g.Sim.Me;
            Assert.True((me.Head - at).Length() < 0.15f, when + ": thrown " + (me.Head - at).Length() + " m by the first frame");
            Assert.True(Math.Abs(M.Wrap(M.YawOf(me.Look) - g.Sim.Map.SpawnYaw)) < 1f, when + ": facing " + M.YawOf(me.Look));
        }
        Run(g, 0.5f, Real);
        g.Press("mode0"); g.Press("vote0"); Run(g, 60, Real, () => g.Phase == Phase.Stage);
        Assert.Equal(Phase.Stage, g.Phase); Check("new stage");
        Run(g, 4, Real); g.Sim.Me.Motor.Teleport(new Vector3(40, g.Sim.Map.WaterY + 0.2f, 0), g.Sim.Me.Motor.RigYaw, Real().Pose);
        bool back = false; Run(g, 2, Real, () => back = g.Events.Any(e => e.Kind == EvKind.Respawn && e.Ape == 0));
        Assert.True(back); Check("after a fall");
    }
}
