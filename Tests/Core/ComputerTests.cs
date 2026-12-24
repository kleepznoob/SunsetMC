using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using Zurbax.Core;
using Xunit;

/// <summary>The computer in the lobby, and the menu behind the button on its side.</summary>
public class ComputerTests
{
    const float Dt = 1f / 72f;
    static Game New(Profile p = null, uint seed = 3) => new Game(p ?? new Profile(), 500, seed);
    static PlayerInput Idle => new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.3f, -0.2f, 0.2f), Right = new Vector3(0.3f, -0.2f, 0.2f), Look = M.Forward }, Aim = M.Forward };
    static void Run(Game g, float seconds, Func<PlayerInput> input = null, Func<bool> until = null) { for (int i = 0; i < seconds * 72; i++) { g.Step(input == null ? Idle : input(), Dt); if (until != null && until()) return; } }
    static void Write(Game g, string s) { foreach (char c in s) g.Type(c); }
    static int Here(Game g) => g.Sim.Apes.Count(a => !a.IsDummy && !a.Out);

    /// <summary>A game with the owner menu unlocked the proper way.</summary>
    static Game Owned(Profile p = null)
    {
        Game g = New(p); g.Owner = new OwnerLock(OwnerLock.Make("BANANA-42", new byte[] { 1, 2, 3, 4 }, 500));
        g.Press("button"); Write(g, "BANANA-42>"); Settle(g); Assert.True(g.Owner.Open); return g;
    }
    static void Settle(Game g) { for (int i = 0; i < 500 && g.Owner.Busy; i++) { Thread.Sleep(2); g.Step(Idle, Dt); } }

    /// <summary>Picks a row of the owner menu by what it says.</summary>
    static void Pick(Game g, string page, string row)
    {
        if (!g.OwnerOpen) g.ToggleOwner(); Assert.True(g.OwnerOpen);
        g.Press(g.Pads.First(p => p.Id.StartsWith("ownp") && p.Title == page).Id); g.Press(g.Pads.First(p => p.Id.StartsWith("own") && !p.Hidden && p.Title == row).Id);
    }
    static void IntoStage(Game g, Mode m = Mode.DiveRun) { g.Mode = m; g.Press("vote0"); Run(g, 40, null, () => g.Phase == Phase.Stage); Assert.Equal(Phase.Stage, g.Phase); Run(g, 4); }

    // ---------------------------------------------------------------- the computer

    [Fact]
    public void Fingers_find_the_buttons_the_screen_and_every_key()
    {
        Game g = New(); Run(g, 1f);
        // The keyboard lies on the desk; every key is found right above it and not half a metre away.
        Pad k = g.Find("keys"); foreach (char c in Pad.Keys) { Vector3 at = k.KeySpot(c) + k.Normal * 0.05f; Assert.True(k.Hit(at), c.ToString()); Assert.Equal(c, k.KeyUnder(at)); Assert.False(k.Hit(at + M.Up * 0.4f)); }
        Assert.All("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", c => Assert.Contains(c, Pad.Keys));
        // A hand put on a key stops there and types it once, however long it rests.
        g.Sim.Place(g.Sim.Me, new Vector3(Rooms.Screen.At.X, 0, -6.8f), 0, Idle.Pose);
        PlayerInput Hand(Vector3 to) { PlayerInput i = Idle; i.Pose.Look = -M.Forward; i.Pose.Right = to - g.Sim.Me.Motor.Rig; return i; }
        Vector3 key = k.KeySpot('G'); for (int i = 0; i < 40; i++) g.Step(Hand(key + M.Up * (0.5f - i * 0.0125f)), Dt); Run(g, 0.5f, () => Hand(key));
        Assert.Equal("G_", g.Find("pc").Foot); Run(g, 0.3f, () => Hand(key + M.Up * 0.5f)); Run(g, 0.3f, () => Hand(key)); Assert.Equal("GG_", g.Find("pc").Foot);
        // Nothing on the screen or the buttons overlaps something else you can touch.
        for (int page = 0; page < 5; page++)
        {
            g.Press(page < 4 ? "tab" + page : "button"); Pad[] p = g.Pads.Where(x => !x.Hidden && x.Touchable && x.Kind != PadKind.Keys && Vector3.Dot(x.Normal, M.Forward) > 0.9f && Math.Abs(x.Pos.X - Rooms.Screen.At.X) < 1.4f).ToArray(); Assert.True(p.Length >= 4, page + ": " + p.Length);
            foreach (Pad a in p) foreach (Pad b in p) if (a != b) Assert.False(Math.Abs(a.Pos.X - b.Pos.X) < (a.W + b.W) / 2 - 0.001f && Math.Abs(a.Pos.Y - b.Pos.Y) < (a.H + b.H) / 2 - 0.001f, a.Id + " over " + b.Id);
        }
    }

    [Fact]
    public void Typing_a_whole_name_does_not_push_you_off_the_keyboard()
    {
        Game g = New(); Run(g, 1f); g.Press("tab2"); while (g.Me.Name.Length > 0 && g.Me.Name != Profile.NoName) g.Type('<'); Pad k = g.Find("keys");
        g.Sim.Place(g.Sim.Me, new Vector3(Rooms.Screen.At.X, 0, -7.0f), 0, Idle.Pose); PlayerInput Hand(Vector3 to) { PlayerInput i = Idle; i.Pose.Look = -M.Forward; i.Pose.Right = to - g.Sim.Me.Motor.Rig; return i; }
        Run(g, 0.5f, () => Hand(k.Pos + k.Normal * 0.2f)); Vector3 from = g.Sim.Me.Head;
        foreach (char c in "GORILLA") { Vector3 at = k.KeySpot(c); for (int i = 0; i < 24; i++) g.Step(Hand(at + k.Normal * (0.16f - 0.18f * M.Sin(i / 23f * 3.1416f))), Dt); }
        Assert.EndsWith("GORILLA", g.Me.Name); Assert.True(M.FlatDist(from, g.Sim.Me.Head) < 0.03f, "pushed " + M.FlatDist(from, g.Sim.Me.Head));
    }

    [Fact]
    public void No_board_or_button_is_drawn_inside_the_wall_it_hangs_on()
    {
        foreach (bool shop in new[] { false, true })
        {
            Game g = New(); Run(g, 0.5f); if (shop) typeof(Game).GetMethod("GoShop", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(g, null);
            Shape[] walls = g.Sim.Map.Shapes.Where(s => (s.Flags & ShapeFlags.Hidden) == 0 && s.Mat != Mat.Leaf).Select(MapMesher.Drawn).ToArray(); Assert.True(g.Pads.Count > 8);
            foreach (Pad p in g.Pads)
                for (int i = 0; i < 25; i++)
                {
                    Vector3 at = p.Pos + p.Normal * 0.001f + p.Right * (p.W * (i % 5 / 4f - 0.5f) * 0.96f) + p.Up * (p.H * (i / 5 / 4f - 0.5f) * 0.96f);
                    foreach (Shape s in walls) Assert.True(s.Distance(at, out _) > 0, p.Id + " is inside something " + s.Mat + " at spot " + i + ", " + s.Kind + " " + s.Pos + " by " + s.Distance(at, out _));
                }
        }
    }

    [Fact]
    public void Only_the_page_you_picked_is_there()
    {
        Game g = New(); Assert.Equal(Game.Page.Server, g.Screen); Assert.False(g.Find("join").Hidden); Assert.True(g.Find("fur0").Hidden); Assert.True(g.Find("turn").Hidden);
        g.Press("fur3"); Assert.Equal(0, g.Me.Fur);
        g.Press("tab1"); Assert.True(g.Find("join").Hidden); g.Press("fur3"); Assert.Equal(3, g.Me.Fur); Assert.Equal(3, g.Sim.Me.Fur); Assert.StartsWith(Looks.FurNames[3], g.Find("pc").Body);
        Assert.Equal(Looks.Furs.Length, Looks.FurNames.Length); Assert.Equal(Looks.Furs.Length, Looks.Furs.Distinct().Count()); g.Press("fur" + Looks.Common); Assert.Equal(3, g.Me.Fur); g.Press("fur" + (Looks.Common - 1)); Assert.Equal(Looks.Common - 1, g.Me.Fur); Assert.Equal(g.Me.Fur, Profile.Load(g.Me.Save()).Fur);
        g.Press("tab3"); g.Press("turn"); Assert.Equal(45, g.Me.SnapTurn); g.Press("gore"); Assert.Equal(1, g.Me.Gore); g.Press("vig"); Assert.False(g.Me.Vignette);
        g.Press("vol"); Assert.Equal(1f, g.Me.Volume, 3); g.Press("vol"); Assert.Equal(0, g.Me.Volume); g.Press("music"); Assert.InRange(g.Me.Music, 0.55f, 0.65f); g.Press("mic"); Assert.False(g.Me.Mic);
        // Typing there does nothing to your name.
        string name = g.Me.Name; Write(g, "HELLO"); Assert.Equal(name, g.Me.Name);
    }

    [Fact]
    public void A_code_takes_you_to_the_same_place_every_time()
    {
        // Every public server has its own.
        var all = new List<ServerInfo>(); for (int p = 0; p < Servers.Pages; p++) all.AddRange(Servers.List(p, 0));
        Assert.Equal(all.Count, all.Select(s => s.Code).Distinct().Count()); Assert.All(all, s => { Assert.Equal(4, s.Code.Length); Assert.All(s.Code, c => Assert.Contains(c, Pad.Keys)); Assert.Equal(s.Code, Servers.CodeOf(s.Name)); });
        Game g = New(); ServerInfo to = all.First(s => s.Name != g.Server.Name && s.Players < s.Max - 1);
        Write(g, to.Code); Assert.Contains(to.Code, g.Find("pc").Foot); g.Press("join"); Assert.Equal(to.Name, g.Server.Name); Assert.True(Here(g) > 1); Run(g, 1); Assert.Contains(to.Code, g.Find("pc").Body);
        // A made-up one is a room of your own: nobody in it, and it still plays.
        Write(g, "ap!-e s7<8>"); Assert.True(g.Server.Private); Assert.Equal("APES8", g.Server.Code.ToUpperInvariant()); Assert.Equal(1, Here(g)); Run(g, 2); Assert.Contains("PRIVATE", g.Find("pc").Body); Assert.Contains("1/8", g.Find("pc").Body);
        g.Press("mode0"); g.Press("vote1"); Run(g, 40, null, () => g.Phase == Phase.Stage); Assert.Equal(Phase.Stage, g.Phase); g.GoLobby(); Assert.True(g.Server.Private); Assert.Equal(1, Here(g));
    }

    [Fact]
    public void Codes_have_to_be_long_enough_and_random_never_keeps_you_where_you_are()
    {
        Game g = New(); string first = g.Server.Name; int room = g.RoomNumber;
        g.Press("join"); Write(g, "AB>"); Assert.Equal(first, g.Server.Name); Assert.Equal(room, g.RoomNumber); Assert.True(g.Find("join").Off);
        Write(g, "CDEFGHIJKLMN"); Assert.Equal("ABCDEFGH_", g.Find("pc").Foot); for (int i = 0; i < 12; i++) g.Type('<'); Assert.Equal("_", g.Find("pc").Foot);
        Write(g, g.Server.Code + ">"); Assert.Equal(room, g.RoomNumber);
        var seen = new HashSet<string>(); for (int i = 0; i < 30; i++) { string was = g.Server.Name; g.Press("random"); Assert.NotEqual(was, g.Server.Name); Assert.True(g.Server.Players < g.Server.Max); Assert.False(g.Server.Private); seen.Add(g.Server.Name); Run(g, 0.1f); }
        Assert.True(seen.Count > 6, seen.Count.ToString());
        // Nobody gets out of the penalty box this way.
        g.Me.Strikes = Game.StrikesOut; g.Me.StrikeDay = g.Today; g.GoLobby(); string box = g.Server.Name; g.Press("random"); Write(g, "ABCD>"); Assert.Equal(box, g.Server.Name);
    }

    // ---------------------------------------------------------------- the owner

    [Fact]
    public void The_password_opens_it_and_nothing_else_does()
    {
        string line = OwnerLock.Make("Banana-42", new byte[] { 9, 9 }, 300); Assert.DoesNotContain("BANANA", line.ToUpperInvariant());
        Game g = New(); g.Owner = new OwnerLock(line); g.ToggleOwner(); Assert.False(g.OwnerOpen); Assert.Null(g.Find("own"));
        g.Press("button"); Assert.Equal(Game.Page.Owner, g.Screen); Write(g, "BANANA-4"); Assert.Equal("********_", g.Find("pc").Foot); Assert.DoesNotContain("BANANA", g.Find("pc").Body);
        g.Type('>'); Settle(g); Assert.True(g.Owner.Wrong); Assert.False(g.Owner.Open); g.ToggleOwner(); Assert.False(g.OwnerOpen); g.Press("own0"); Assert.False(g.Can.Any);
        // Guessing gets slow, then slower.
        for (int i = 0; i < 4; i++) { Write(g, "WRONG" + i + ">"); Settle(g); } Assert.True(g.Owner.Waiting > OwnerLock.Wait - 5); Write(g, "BANANA-42>"); Settle(g); Assert.False(g.Owner.Open);
        Run(g, OwnerLock.Wait + 1); for (int i = 0; i < 5; i++) { Write(g, "WRONG" + i + ">"); Settle(g); } Assert.True(g.Owner.Waiting > OwnerLock.Wait * 2 - 5); for (int i = 0; i < 25; i++) g.Owner.Step(10);
        Write(g, "BANANA-42>"); Settle(g); Assert.True(g.Owner.Open); g.Press("enter"); Assert.True(g.OwnerOpen); g.Press("ownx"); Assert.False(g.OwnerOpen);
        Pick(g, "ME", "FLY"); Assert.True(g.Can.Fly); g.Press("lock"); Assert.False(g.Can.Any); Assert.False(g.Owner.Open); g.ToggleOwner(); Assert.False(g.OwnerOpen);
    }

    [Fact]
    public void A_game_without_a_password_stays_shut_outside_the_editor()
    {
        foreach (string s in new[] { null, "", "junk", "5 !!! ???", "0 AAAA AAAA" }) { var l = new OwnerLock(s); Assert.False(l.Set); l.Try("x"); Assert.False(l.Busy); }
        Game g = New(); g.Press("button"); Write(g, "ANYTHING>"); g.Press("enter"); Run(g, 0.5f); Assert.False(g.Owner.Open); Assert.Contains("WITHOUT", g.Find("pc").Body);
        Game e = New(); e.OwnerFree = true; e.Press("button"); Assert.True(e.Owner.Open);
        var set = new OwnerLock(OwnerLock.Make("LONG ENOUGH", new byte[8], 100)); set.Unlock(); Assert.False(set.Open);
        Assert.NotEqual("", OwnerLock.Problem("SHORT")); Assert.NotEqual("", OwnerLock.Problem("LONG_ENOUGH")); Assert.NotEqual("", OwnerLock.Problem("ENTER>>>>>")); Assert.NotEqual("", OwnerLock.Problem(new string('A', 40))); Assert.Equal("", OwnerLock.Problem("Mango-Pie-77!"));
        // The numbers match everybody else's PBKDF2.
        using var other = new System.Security.Cryptography.Rfc2898DeriveBytes("MANGO", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, 777, System.Security.Cryptography.HashAlgorithmName.SHA256); Assert.EndsWith(Convert.ToBase64String(other.GetBytes(32)), OwnerLock.Make("mango", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, 777));
    }

    [Fact]
    public void The_menu_hangs_in_reach_wherever_you_look_and_goes_when_you_leave()
    {
        Game g = Owned(); Run(g, 1);
        foreach (float yaw in new[] { 0f, 77f, 190f })
        {
            g.Sim.Me.Look = M.Rotate(M.Yaw(yaw), M.Forward); g.ToggleOwner(); Assert.True(g.OwnerOpen);
            foreach (Pad p in g.Pads.Where(p => p.Id.StartsWith("own") && !p.Hidden)) { Vector3 d = p.Pos - g.Sim.Me.Head; Assert.InRange(d.Length(), 0.6f, 1.25f); Assert.True(Vector3.Dot(d, p.Normal) < 0, p.Id); Assert.True(p.Hit(p.Pos)); }
            Pad[] all = g.Pads.Where(p => p.Id.StartsWith("own") && p.Touchable && !p.Hidden).ToArray(); foreach (Pad a in all) foreach (Pad b in all) if (a != b) Assert.False(a.Hit(b.Pos), a.Id + " over " + b.Id);
            g.ToggleOwner(); Assert.False(g.OwnerOpen); Assert.True(g.Find("own0").Hidden);
        }
        g.ToggleOwner(); g.Sim.Place(g.Sim.Me, new Vector3(0, 0, 9), 0); Run(g, 0.1f); Assert.False(g.OwnerOpen);
    }

    [Fact]
    public void Flying_goes_where_you_point_and_hangs_there_when_you_let_go()
    {
        Game g = Owned(); Run(g, 1); Pick(g, "ME", "FLY"); g.ToggleOwner(); Vector3 from = g.Sim.Me.Head;
        PlayerInput Up() { PlayerInput i = Idle; i.Dive = true; i.Aim = M.Up; return i; }
        Run(g, 0.4f, Up); Assert.True(g.Sim.Me.Head.Y > from.Y + 1.5f, g.Sim.Me.Head.Y.ToString()); Run(g, 2); float y = g.Sim.Me.Head.Y; Run(g, 2); Assert.InRange(g.Sim.Me.Head.Y, y - 0.1f, y + 0.1f);
        // Switched off you fall, and nobody calls it cheating.
        Pick(g, "ME", "FLY"); g.ToggleOwner(); Run(g, 3); Assert.True(g.Sim.Me.Head.Y < y - 1); Assert.False(g.Helped); Assert.Empty(g.FairLog);
    }

    [Fact]
    public void A_stage_with_powers_on_is_fun_but_worth_nothing()
    {
        var p = new Profile(); Game g = Owned(p); int day = p.QuestCount.Sum(); IntoStage(g);
        Pick(g, "ME", "NEVER HURT"); Pick(g, "WORLD", "STOP THE CLOCK"); Pick(g, "WORLD", "LOW GRAVITY"); Assert.True(g.Helped); Sim s = g.Sim; float left = s.Timer;
        foreach (Foe f in Enum.GetValues(typeof(Foe)).Cast<Foe>().Where(f => f != Foe.Count)) Pick(g, "ENEMIES", Sim.FoeNames[(int)f]); Assert.True(s.Enemies.Count >= 13);
        g.ToggleOwner(); Run(g, 12); Assert.Equal(left, s.Timer); Assert.True(s.Me.Alive); Assert.Equal(2, s.Me.Arms); Assert.False(s.Over); s.Die(s.Me, Cause.TimeUp, Vector3.Zero); s.RipArm(s.Me, true, Cause.Corrupt, Vector3.Zero); Assert.True(s.Me.Alive && s.Me.LeftArm);
        Pick(g, "WORLD", "NO ENEMIES"); Assert.All(s.Enemies, e => Assert.True(e.Gone)); Pick(g, "ME", "+500 SCRAP"); Assert.True(s.Scrap >= 500); Run(g, 6); Assert.Equal(0, s.Dark); Pick(g, "WORLD", "LIGHTS OUT"); Run(g, 1); Assert.True(s.Dark > 0);
        Pick(g, "WORLD", "WIN THE STAGE"); Run(g, 8, null, () => g.Phase == Phase.Shop); Assert.Equal(Phase.Shop, g.Phase); Assert.True(g.Sim.Scrap >= 500);
        Assert.Equal(0, p.BestTimes[0]); Assert.Equal(0, p.BestRounds); Pick(g, "WORLD", "BACK TO LOBBY"); Assert.Equal(Phase.Lobby, g.Phase); Run(g, 1);
        Assert.Equal(0, p.LifetimeScrap); Assert.Equal(day, p.QuestCount.Sum()); Assert.Empty(g.FairLog); Assert.Equal(0, p.Strikes);
        // Everything off and back in the lobby: from here on it counts again.
        g.Press("lock"); Assert.False(g.Helped); IntoStage(g); Assert.False(g.Helped); Assert.Equal(g.Sim.TimeLimit - g.Sim.Clock, g.Sim.Timer, 1);
    }

    [Fact]
    public void Turning_a_power_off_again_does_not_save_the_run()
    {
        var p = new Profile(); Game g = Owned(p); IntoStage(g); Pick(g, "ME", "FAST"); Pick(g, "ME", "FAST"); Assert.False(g.Can.Any); Assert.True(g.Helped);
        g.Sim.Win(); Run(g, 8, null, () => g.Phase == Phase.Shop); g.GoLobby(); Assert.Equal(0, p.LifetimeScrap); Assert.Equal(0, p.BestRounds); Assert.False(g.Helped);
    }

    [Fact]
    public void Apes_can_be_kicked_frozen_brought_and_visited()
    {
        Game g = Owned(); Run(g, 2); int n = Here(g); Ape[] all = g.Sim.Apes.Where(a => !a.IsDummy && a != g.Sim.Me).ToArray(); Ape x = all[1];
        Pick(g, "APES", x.Name); Pick(g, "APES", "BRING HERE"); Assert.True((x.Head - g.Sim.Me.Head).Length() < 2.6f, (x.Head - g.Sim.Me.Head).Length().ToString());
        Pick(g, "APES", "FREEZE"); Vector3 at = x.Head; Run(g, 6); Assert.Equal(at, x.Head); Pick(g, "APES", "FREEZE"); Run(g, 12); Assert.NotEqual(at, x.Head);
        Pick(g, "APES", "GO TO"); Assert.True((x.Head - g.Sim.Me.Head).Length() < 2f); Run(g, 1);
        Pick(g, "APES", "KICK"); Assert.Equal(n - 1, Here(g)); Run(g, 5); Assert.Equal(n - 1, Here(g)); Assert.DoesNotContain(g.Pads, p => p.Id.StartsWith("own") && p.Title == x.Name); Assert.DoesNotContain(x.Name, g.Find("records").Body);
        // The vote goes on without it.
        g.Press("vote0"); Run(g, 10); Assert.Equal(-1, g.Votes[x.Id]); Assert.Empty(g.FairLog);
    }

    [Fact]
    public void The_beast_and_the_laps_survive_a_kick()
    {
        foreach (Mode m in new[] { Mode.Hunt, Mode.LastLap })
        {
            Game g = Owned(); IntoStage(g, m); if (!g.OwnerOpen) g.ToggleOwner(); g.Press("ownp1");
            foreach (Ape a in g.Sim.Apes.Skip(1).Take(3).ToArray()) { Pick(g, "APES", a.Name); Pick(g, "APES", "KICK"); } g.ToggleOwner(); Run(g, 160, null, () => g.Phase == Phase.Lobby); Assert.Equal(Phase.Lobby, g.Phase); Assert.Empty(g.FairLog);
        }
    }
}
