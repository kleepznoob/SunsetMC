using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Zurbax.Core;
using Xunit;
using Xunit.Abstractions;

/// <summary>The anti-cheat: never bothers anybody who plays normally, always gets the ones who do not.</summary>
public class FairTests
{
    readonly ITestOutputHelper _out;
    public FairTests(ITestOutputHelper o) { _out = o; }
    static PlayerInput Idle => new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.3f, -0.2f, 0.2f), Right = new Vector3(0.3f, -0.2f, 0.2f), Look = M.Forward }, Aim = M.Forward };
    static Game New(Profile p = null, uint seed = 3) => new Game(p ?? new Profile(), 500, seed);

    static Sim Race(string id, Mods mods, ApeClass cls, uint seed, Mode mode = Mode.DiveRun)
    {
        MapDef map = Stages.Build(id); var s = new Sim(map, mode, mods, seed, false);
        s.AddPlayer("me", 0, 0, 1, cls); s.Place(s.Me, map.Spawn, map.SpawnYaw, default);
        return s;
    }

    static string Heat(Referee r) => string.Join(" ", Enumerable.Range(1, (int)Foul.Count - 1).Where(i => r.Peak[i] > 0).Select(i => $"{(Foul)i} {r.Peak[i]:0.00}"));

    // ------------------------------------------------------------------ honest play

    public static IEnumerable<object[]> Runs() =>
        from id in new[] { "skies", "rust", "burn" } from cls in new[] { ApeClass.Diver, ApeClass.Rusher, ApeClass.Floater } select new object[] { id, cls };

    [Theory] [MemberData(nameof(Runs))]
    public void Honest_runs_never_look_like_cheating(string id, ApeClass cls)
    {
        // Normal, every upgrade at once, and every curse that changes how you move. At good and bad frame rates.
        var all = Shop.Build(Shop.Upgrades.SelectMany(u => Enumerable.Repeat(u.Id, 3)).ToList(), new List<string>());
        var bad = Shop.Build(new List<string>(), Shop.Curses.Select(c => c.Id).ToList());
        var rng = new Random(5); float worst = 0; string notes = "";
        foreach (var (mods, name) in new[] { (new Mods(), "plain"), (all, "upgraded"), (bad, "cursed") })
            foreach (float fps in new[] { 30f, 72f, 120f })
            {
                Sim s = Race(id, mods, cls, 7); s.Spares = 99; var pilot = new Autopilot(); var r = new Referee(); s.AddFoe(Foe.Stormy); s.AddFoe(Foe.Chunk); s.AddFoe(Foe.Mitts); float dt = 1 / fps; int hold = 0;
                while (!s.Over && s.Clock < 100f)
                {
                    PlayerInput p = pilot.Step(s, dt);
                    // Mash the buttons too.
                    if (hold-- < -10 && rng.Next((int)(fps * 0.8f)) == 0) hold = 4;
                    if (hold > 0) { p.Dive = true; p.Aim = M.Norm(s.Me.Look + M.Up * (float)rng.NextDouble(), M.Forward); }
                    p.Super |= rng.Next((int)fps) == 0; p.GripL = rng.Next(3) == 0; p.GripR = rng.Next(3) == 0;
                    s.Step(p, dt); r.Watch(s, s.Me, dt); s.Events.Clear();
                }
                worst = Math.Max(worst, r.Peak.Max()); notes += $"{name}@{fps:0}: {s.Clock:0}s {Heat(r)}\n";
                Assert.True(r.Out == Foul.None, $"{id} {cls} {name} at {fps} fps: {r.Out} after {s.Clock:0.0}s\n{notes}");
            }
        _out.WriteLine(notes); Assert.True(worst < 0.7f, "too close to a false alarm\n" + notes);
    }

    [Theory] [InlineData(Mode.LastLap)] [InlineData(Mode.Hunt)]
    public void Honest_rounds_with_a_crowd_never_look_like_cheating(Mode mode)
    {
        for (uint seed = 1; seed <= 3; seed++)
        {
            Sim s = Race(new[] { "skies", "rust", "burn" }[seed - 1], new Mods(), ApeClass.Diver, seed, mode); var pilot = new Autopilot(); var r = new Referee(); int lap = 1;
            for (int i = 0; i < 5; i++) s.AddBot("b" + i, i, 0, 1, i / 4f);
            if (mode == Mode.Hunt) { s.Timer = 130; s.Apes[(int)seed - 1].IsBeast = true; s.Apes[(int)seed - 1].LateStart = 5; }
            while (!s.Over && s.Clock < 200f) { PlayerInput p = pilot.Step(s, 1 / 72f); if (s.Lap != lap && s.Intermission <= 0) { lap = s.Lap; pilot.Next = 1; } s.Step(p, 1 / 72f); r.Watch(s, s.Me, 1 / 72f); s.Events.Clear(); }
            _out.WriteLine($"{mode} {seed}: {s.Clock:0}s {Heat(r)}"); Assert.True(r.Out == Foul.None && r.Peak.Max() < 0.7f, $"{mode} {seed}: {r.Out} {Heat(r)}");
        }
    }

    [Theory] [InlineData(1u)] [InlineData(2u)] [InlineData(3u)] [InlineData(4u)]
    public void Flailing_about_like_a_maniac_is_allowed(uint seed)
    {
        // Real arms, really badly used, in the lobby and in every stage.
        foreach (string id in new[] { "lobby", "skies", "rust", "burn" })
        {
            MapDef map = id == "lobby" ? Rooms.Lobby() : Stages.Build(id); var s = new Sim(map, Mode.DiveRun, new Mods(), seed, id == "lobby") { Spares = 999 };
            s.AddPlayer("me", 0, 0, 1, (ApeClass)(seed % 3)); s.Place(s.Me, map.Spawn, map.SpawnYaw, default); var r = new Referee(); var rng = new Random((int)seed);
            Vector3 V(float k) => new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1) * k;
            Vector3 l = V(0.8f), rr = V(0.8f), hd = default, l0 = l, r0 = rr, h0 = default; float t = 0, next = 0.2f, yaw = 0;
            for (int i = 0; i < 72 * 90; i++)
            {
                t += 1 / 72f;
                if (t > next) { t = 0; next = 0.1f + 0.3f * (float)rng.NextDouble(); l0 = l; r0 = rr; h0 = hd; l = V(0.9f); rr = V(0.9f); l.Y -= 0.35f; rr.Y -= 0.35f; hd = V(0.25f); yaw += (float)rng.NextDouble() * 60 - 30; }
                float k = t / next; k = k * k * (3 - 2 * k);
                var p = new PlayerInput { Pose = new ApeInput { Head = Vector3.Lerp(h0, hd, k), Left = Vector3.Lerp(l0, l, k), Right = Vector3.Lerp(r0, rr, k), Look = M.Rotate(M.Yaw(yaw), M.Forward), Super = rng.Next(9) == 0 }, Aim = M.Rotate(M.Yaw(yaw), M.Norm(new Vector3(0, 0.5f, 1), M.Up)), Dive = rng.Next(60) == 0, Super = rng.Next(9) == 0 };
                s.Step(p, 1 / 72f); r.Watch(s, s.Me, 1 / 72f); s.Events.Clear();
                Assert.True(r.Out == Foul.None, $"{id}: {r.Out} at {i / 72f:0.0}s, {s.Me.Head} going {s.Me.Vel}, {Heat(r)}");
            }
            _out.WriteLine($"{id}: {Heat(r)}"); Assert.True(r.Peak.Max() < 0.75f, id + " " + Heat(r));
        }
    }

    [Fact]
    public void Lobby_bots_that_behave_are_left_alone_and_never_walk_through_things()
    {
        for (uint seed = 1; seed <= 4; seed++)
        {
            Game g = New(seed: seed); int inside = 0, high = 0, court = 0, looks = 0; string where = "";
            for (int i = 0; i < 72 * 150; i++)
            {
                g.Step(Idle, 1 / 72f); if (i % 6 != 0) continue;
                foreach (Ape a in g.Sim.Apes.Where(a => a.IsBot && !a.IsDummy))
                {
                    looks++; float d = g.Sim.World.Nearest(a.Head, 0.3f, out Hit h); if (d < 0.1f) { inside++; where = $"{a.Head} {h.Mat}"; }
                    if (a.Head.Y > 3.6f) high++; if (a.Head.X < -12) court++;
                    Assert.True(a.Alive && a.Head.Y > 0.4f, $"{a.Name} fell out at {a.Head}");
                }
            }
            _out.WriteLine($"seed {seed}: {looks} looks, {inside} inside things {where}, {high} in the loft, {court} on the court");
            Assert.Empty(g.FairLog); Assert.Equal(0, inside); Assert.True(high > 0 && court > 0, "bots use the whole place");
        }
    }

    [Fact]
    public void Every_spot_in_the_lobby_can_be_reached_by_bots()
    {
        var s = new Sim(Rooms.Lobby(), Mode.DiveRun, new Mods(), 1, true); int from = s.Route.Nearest(s.Map.Spawn, 0);
        for (int i = 0; i < s.Route.Stops.Count; i++) Assert.True(s.Nav.Joined(from, i), $"no way to {s.Route.Stops[i].Pos}");
    }

    [Fact]
    public void Resetting_the_headset_or_a_tracking_jump_does_not_move_you()
    {
        Game g = New(); for (int i = 0; i < 72; i++) g.Step(Idle, 1 / 72f);
        Vector3 at = g.Sim.Me.Head; PlayerInput p = Idle; p.Pose.Head += new Vector3(1.8f, 0.6f, -1.2f); p.Pose.Left += new Vector3(1.8f, 0.6f, -1.2f); p.Pose.Right += new Vector3(1.8f, 0.6f, -1.2f);
        for (int i = 0; i < 144; i++) g.Step(p, 1 / 72f);
        Assert.True((g.Sim.Me.Head - at).Length() < 0.1f, $"moved {(g.Sim.Me.Head - at)}"); Assert.Empty(g.FairLog); Assert.Equal(1, g.Sim.Me.Motor.Recentred);
    }

    // ------------------------------------------------------------------ cheats

    static Game OnStage(uint seed = 3)
    {
        Game g = New(seed: seed); g.Press("vote0"); for (int i = 0; i < 72 * 40 && g.Phase != Phase.Stage; i++) g.Step(Idle, 1 / 72f);
        Assert.Equal(Phase.Stage, g.Phase); for (int i = 0; i < 72 * 4; i++) g.Step(Idle, 1 / 72f); return g;
    }

    public static IEnumerable<object[]> Cheats() => new[] { "fly", "speed", "gallop", "blink", "walls", "stamina", "nohurt", "clock", "scrap", "super" }.Select(c => new object[] { c });

    [Theory] [MemberData(nameof(Cheats))]
    public void Cheats_get_a_run_thrown_out(string cheat)
    {
        Game g = OnStage(); float t = 0; const float dt = 1 / 72f; double wall = 0; Sim s = g.Sim; ApeMotor m = s.Me.Motor; bool sawFoul = false; int banked = g.Me.Scrap; s.Scrap = 90; int hp = 0;
        var way = new List<Vector3>(); for (int i = 0; i < s.Route.Stops.Count; i++) way.Add(s.Route.At(i, 0) + M.Up * 1.4f); int leg = 1;
        void Put(Vector3 head) { m.Teleport(head, m.RigYaw, s.RealPose); s.Me.Head = head; }
        // Turning collision off is what a noclip cheat does. The referee still has the real map.
        var nothing = new CollisionWorld(new MapDef());
        while (g.Phase == Phase.Stage && t < 25f)
        {
            PlayerInput p = Idle; Vector3 at = m.Head;
            switch (cheat)
            {
                case "fly": m.Velocity = new Vector3(0, 1.2f, 3f); break;
                case "speed": m.Velocity = new Vector3(m.Velocity.X, 0.4f, 24f); break;
                case "gallop": Vector3 go = way[leg] - at; if (go.Length() < 0.6f && leg < way.Count - 1) leg++; Put(at + M.ClampMag(go, 17f * dt)); break;
                case "blink": if ((int)(t / 1.2f) != (int)((t - dt) / 1.2f) && leg < way.Count - 4) Put(way[leg += 4]); break;
                case "walls": m.World = nothing; m.Velocity = new Vector3(0, at.Y > s.Map.Spawn.Y - 1.2f ? -2f : 0.2f, 4f); break;
                case "stamina": s.Me.Stamina = 100; p.Dive = (int)(t * 6) % 2 == 0; p.Aim = M.Up; break;
                case "nohurt": if ((int)(t / 1.5f) != (int)((t - dt) / 1.5f)) s.Hurt(s.Me, 20, Cause.Thorn, Vector3.Zero, out _); s.Me.Hp = 100; break;
                case "clock": wall += dt / 1.6; g.CheckClock(dt, 1000 + wall); break;
                case "scrap": if (hp++ == 0) Poke(s, "_scrap", 999999); break;
                case "super": m.Tuning.MaxPush *= 3; m.Kick(new Vector3(0, 0, 26)); break;
            }
            g.Step(p, dt); t += dt; sawFoul |= g.Events.Any(e => e.Kind == EvKind.Foul);
            // Nobody else may trigger it: health for the ones that are not about health.
            if (g.Phase == Phase.Stage && cheat != "nohurt") g.Sim.Me.Hp = Math.Max(g.Sim.Me.Hp, 60);
        }
        _out.WriteLine($"{cheat}: caught after {t:0.0}s, {string.Join("; ", g.FairLog)}");
        Assert.True(sawFoul, cheat + " was not caught"); Assert.Equal(Phase.Lobby, g.Phase); Assert.Equal(banked, g.Me.Scrap); Assert.Equal(1, g.Me.Strikes); Assert.Single(g.FairLog);
        Assert.Contains("thrown out", g.Find("run").Body.Length > 0 ? g.Find("run").Body.ToLowerInvariant() : ""); Assert.Equal(0, g.Me.BestRounds);
    }

    /// <summary>What a memory editor does: finds the bytes and writes over them, without asking anybody.</summary>
    static void Poke(object o, string field, int to)
    {
        var f = o.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); object box = f.GetValue(o);
        typeof(Guarded).GetField("_a", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(box, to); f.SetValue(o, box);
    }

    [Fact]
    public void Three_strikes_puts_you_in_the_penalty_box_until_tomorrow()
    {
        Game g = New();
        for (int k = 1; k <= 3; k++)
        {
            for (int i = 0; i < 72 * 6 && g.Me.Strikes < k; i++) { g.Sim.Me.Motor.Velocity = new Vector3(0, 1.5f, 0); g.Step(Idle, 1 / 72f); }
            Assert.Equal(k, g.Me.Strikes);
        }
        for (int i = 0; i < 72; i++) g.Step(Idle, 1 / 72f);
        Assert.True(g.Boxed); Assert.Equal("PENALTY BOX", g.Server.Name);
        g.Press("server1"); Assert.Equal("PENALTY BOX", g.Server.Name);
        // Closing the game or winding the clock back does not help.
        Profile same = Profile.Load(g.Me.Save()); Assert.True(new Game(same, 500, 1).Boxed); Assert.True(new Game(Profile.Load(g.Me.Save()), 490, 1).Boxed);
        var next = new Game(same, 501, 1); Assert.False(next.Boxed); next.Press("server1"); Assert.NotEqual("PENALTY BOX", next.Server.Name); Assert.False(g.Me.Honest == false);
    }

    [Fact]
    public void A_finish_nobody_could_run_is_thrown_out()
    {
        Game g = OnStage(); g.Sim.Finish(g.Sim.Me); for (int i = 0; i < 72 * 6 && g.Phase == Phase.Stage; i++) g.Step(Idle, 1 / 72f);
        Assert.Equal(Phase.Lobby, g.Phase); Assert.Equal(0, g.Me.BestTimes[g.Stage]); Assert.Contains("IMPOSSIBLE", g.FairLog[0]);
    }

    // ------------------------------------------------------------------ numbers and saves

    [Fact]
    public void Numbers_cannot_be_edited_in_memory()
    {
        var v = new Guarded(1234); Assert.True(v.Ok); Assert.Equal(1234, v.Value); Assert.True(default(Guarded).Ok); Assert.Equal(0, default(Guarded).Value);
        foreach (int n in new[] { 0, -1, 1, int.MaxValue, int.MinValue, 77 }) { v.Value = n; Assert.True(v.Ok); Assert.Equal(n, v.Value); }
        foreach (string f in new[] { "_a", "_b", "_key", "_check" })
        {
            object box = new Guarded(500); typeof(Guarded).GetField(f, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(box, 999999);
            var got = (Guarded)box; Assert.False(got.Ok, f); Assert.True(got.Value == 500 || got.Value == 0, $"{f} gave {got.Value}");
        }
        var p = new Profile(); p.AddScrap(300); Poke(p, "_earned", 5000000); Assert.False(p.Honest); Assert.Equal(300, p.Scrap); p.Balance(); Assert.True(p.Honest); Assert.Equal(300, p.Scrap);
        // Handing yourself a hat does not balance either.
        p.Hats |= 1L << 8; Assert.False(p.Honest); p.Balance(); Assert.False(p.Owns(8)); Assert.True(p.Honest);
    }

    [Fact]
    public void Edited_saves_go_back_to_the_last_real_one()
    {
        var p = new Profile { Name = "mo" }; p.AddScrap(900); p.BuyXp(300); string good = SaveFile.Write(p); p.AddScrap(50); string newer = SaveFile.Write(p);
        Assert.Equal(950, SaveFile.Open(newer, good, out SaveState st).LifetimeScrap); Assert.Equal(SaveState.Good, st);
        string edited = newer.Replace("earned=950", "earned=99999"); Assert.NotEqual(newer, edited);
        Assert.Equal(900, SaveFile.Open(edited, good, out st).LifetimeScrap); Assert.Equal(SaveState.Restored, st);
        Profile none = SaveFile.Open(edited, null, out st); Assert.Equal(SaveState.Refused, st); Assert.Equal(1, none.Level); Assert.Equal(0, none.Scrap); Assert.Equal("mo", none.Name);
        Assert.Equal(900, SaveFile.Open(newer.Substring(0, 60), good, out st).LifetimeScrap); Assert.Equal(SaveState.Restored, st);
        Assert.Equal(950, SaveFile.Open(newer.Replace("\n", "\r\n"), null, out st).LifetimeScrap); Assert.Equal(SaveState.Good, st);
        SaveFile.Open(null, "", out st); Assert.Equal(SaveState.New, st);
        // Saves from before there were signatures come along once, if they look like something somebody played for.
        Profile old = SaveFile.Open("v=1\nlevel=4\nxp=20\nscrap=70\nlife=900\n", null, out st); Assert.Equal(SaveState.Old, st); Assert.Equal(4, old.Level); Assert.Equal(70, old.Scrap);
        SaveFile.Open("v=1\nlevel=99\nxp=0\nscrap=70\n", null, out st); Assert.Equal(SaveState.Refused, st);
        SaveFile.Open("v=1\nlevel=4\nxp=20\nscrap=70\n", good, out st); Assert.Equal(SaveState.Restored, st);
        // Taking the signature off a new one does not make it an old one.
        SaveFile.Open(edited.Substring(0, edited.IndexOf("sig=")), null, out st); Assert.Equal(SaveState.Refused, st);
    }

    [Fact]
    public void The_clock_check_ignores_lag_and_only_that()
    {
        bool Runs(Func<int, (float Game, double Real)> f, int n = 72 * 60) { var c = new ClockWatch(); double t = 50; for (int i = 0; i < n; i++) { var (g, r) = f(i); t += r; if (c.Tick(g, t)) return true; } return false; }
        var rng = new Random(1);
        Assert.False(Runs(i => (1 / 72f, 1 / 72.0)));
        Assert.False(Runs(i => { float d = 0.005f + 0.05f * (float)rng.NextDouble(); return (d, d); }), "bad frame rate");
        Assert.False(Runs(i => i % 200 == 0 ? (0.1f, 0.7) : (1 / 72f, 1 / 72.0)), "stutter");
        Assert.False(Runs(i => i == 900 ? (1 / 72f, -3600) : i == 2000 ? (1 / 72f, 7200) : (1 / 72f, 1 / 72.0)), "summer time");
        Assert.True(Runs(i => (1.3f / 72f, 1 / 72.0)), "speeding up"); Assert.True(Runs(i => (0.5f / 72f, 1 / 72.0)), "slow motion");
    }

    [Fact]
    public void Winding_the_date_back_does_not_give_new_quests()
    {
        var p = new Profile(); Game g = New(p); for (int i = 0; i < 3; i++) { p.QuestCount[i] = 9999; Assert.True(Quests.Claim(p, i) > 0); }
        Assert.Equal(1, p.Streak); g.NewDay(499); for (int i = 0; i < 3; i++) { p.QuestCount[i] = 9999; Assert.Equal(0, Quests.Claim(p, i)); }
        g.NewDay(500); Assert.Equal(0, p.Streak); Assert.False(p.QuestPaid[0] && p.QuestPaid[1] && p.QuestPaid[2] && p.Streak > 0);
    }
}
