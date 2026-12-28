using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using Xunit.Abstractions;
using Zurbax.Core;

/// <summary>Several whole games in one room, with a bad connection between them.</summary>
public class NetTests
{
    const float Dt = 1f / 72f;
    readonly ITestOutputHelper _out;
    public NetTests(ITestOutputHelper o) { _out = o; }
    static PlayerInput Idle => new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.28f, -0.26f, 0.22f), Right = new Vector3(0.28f, -0.26f, 0.22f), Look = M.Forward }, Aim = M.Forward };

    internal sealed class Party
    {
        public readonly FakeNet Net = new FakeNet(); public readonly List<Game> G = new List<Game>(); public readonly List<Func<Game, float, PlayerInput>> Play = new List<Func<Game, float, PlayerInput>>(); public readonly List<Ev>[] Seen;
        public Party(int n, int monster = 0)
        {
            Seen = new List<Ev>[n];
            for (int i = 0; i < n; i++) { var me = new Profile { Name = "ape" + i, Fur = i }; me.AddScrap(Profile.TotalFor(40)); me.BuyXp(Profile.TotalFor(40)); me.Monster = monster; var g = new Game(me, 5, (uint)(11 + i)); g.Connect(Net.Add("nick" + i)); G.Add(g); Play.Add((x, dt) => Idle); Seen[i] = new List<Ev>(); }
            G[0].Press("open"); Run(0.5f); Assert.True(G[0].Online);
            for (int i = 1; i < n; i++) { G[i].Press("random"); Run(0.6f); Assert.True(G[i].Online); }
            Run(2.5f);
        }
        public bool Run(float seconds, Func<bool> until = null)
        {
            for (int i = 0; i < seconds * 72; i++)
            {
                Net.Time += Dt; for (int k = 0; k < G.Count; k++) { G[k].Step(Play[k](G[k], Dt), Dt); foreach (Ev e in G[k].Events) Seen[k].Add(e); }
                if (until != null && until()) return true;
            }
            return until == null;
        }
        public Ape Of(int who, int seenBy) => G[seenBy].Sim.ByNet(G[who].Net.Me);
        public int Keepers => G.Count(g => g.Sim.Keeper);
        public void Start(Mode m) { G[0].Press("mode" + (int)m); G[0].Mode = m; G[0].Press("vote1"); Assert.True(Run(40, () => G.All(g => g.Phase == Phase.Stage))); }
        public void Quiet() { foreach (Game g in G) { Assert.Empty(g.FairLog); foreach (Peer p in g.Peers) Assert.False(p.Caught); } }
    }

    internal static Func<Game, float, PlayerInput> Pilot() { var a = new Autopilot(); Sim last = null; return (g, dt) => { if (g.Sim != last) { last = g.Sim; a = new Autopilot(); a.Sync(g.Sim); } return g.Phase == Phase.Stage ? a.Step(g.Sim, dt) : Idle; }; }

    [Fact]
    public void Everybody_in_the_lobby_sees_everybody_and_the_same_bots()
    {
        var p = new Party(3); Assert.Equal(1, p.Keepers); Assert.True(p.G[0].Sim.Keeper);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(2, p.G[i].Peers.Count);
            for (int k = 0; k < 3; k++) if (k != i) { Ape a = p.Of(k, i); Assert.NotNull(a); Assert.True(a.Alive && !a.Out && a.Far); Assert.Equal("ape" + k, a.Name); Assert.Equal(k, a.Fur); Assert.True((a.Head - p.G[k].Sim.Me.Head).Length() < 0.4f); }
            Assert.Equal(6, p.G[i].Sim.Apes.Count(a => !a.IsDummy && !a.Out));
            foreach (Ape b in p.G[0].Sim.Apes.Where(a => a.IsBot && !a.IsDummy && !a.Out)) { Ape o = p.G[i].Sim.ByNet(b.Net); Assert.Equal(b.Name, o.Name); Assert.Equal(b.Fur, o.Fur); Assert.True((o.Head - b.Head).Length() < 1.2f, b.Name + " " + (o.Head - b.Head).Length()); }
        }
        // Only the one who opened it picks the game, and the others see what they picked.
        p.G[1].Press("mode1"); Assert.Equal(Mode.DiveRun, p.G[1].Mode); p.G[0].Press("mode1"); p.Run(0.5f); Assert.All(p.G, g => Assert.Equal(Mode.LastLap, g.Mode));
        p.G[0].Press("mode3"); Assert.Equal(Mode.LastLap, p.G[0].Mode);
        // The one who opened it leaves, and somebody else carries on with the same bots.
        p.G[0].Press("open"); Assert.False(p.G[0].Online); p.G.RemoveAt(0); p.Run(2f); Assert.Equal(1, p.Keepers); Assert.All(p.G, g => Assert.Single(g.Peers)); Assert.All(p.G, g => Assert.Equal(6, g.Sim.Apes.Count(a => !a.IsDummy && !a.Out)));
        p.Quiet();
    }

    [Fact]
    public void Sound_comes_out_of_a_quarter_of_the_bytes_almost_as_it_went_in()
    {
        var sound = new short[1000]; var packed = new byte[1100]; var got = new byte[2000]; int at = 0; double off = 0, all = 0;
        for (int p = 0; p < 12; p++)
        {
            for (int i = 0; i < 1000; i++) { double t = (p * 1000 + i) / 16000.0; sound[i] = (short)(12000 * Math.Sin(t * 2 * Math.PI * 180) * (0.6 + 0.4 * Math.Sin(t * 9)) + 3000 * Math.Sin(t * 2 * Math.PI * 900)); }
            int n = Squeeze.Pack(sound, 1000, packed, ref at); Assert.Equal(503, n); Assert.Equal(2000, Squeeze.Unpack(packed, n, got));
            if (p > 0) for (int i = 0; i < 1000; i++) { double d = (short)(got[i * 2] | got[i * 2 + 1] << 8) - sound[i]; off += d * d; all += (double)sound[i] * sound[i]; }
        }
        double clear = 10 * Math.Log10(all / off); _out.WriteLine($"{clear:0} dB"); Assert.True(clear > 20);
        // Whatever somebody sends, it is only noise.
        var rnd = new Random(5); for (int i = 0; i < 2000; i++) { var b = new byte[rnd.Next(0, 1300)]; rnd.NextBytes(b); Assert.InRange(Squeeze.Unpack(b, b.Length, got), 0, got.Length); } Assert.Equal(0, Squeeze.Unpack(packed, 5000, got));
    }

    [Theory]
    [InlineData("BANANA JOE", true)] [InlineData("Class Clown", true)] [InlineData("Peacock 7", true)] [InlineData("NIGERIA 1", true)] [InlineData("sh1t", false)] [InlineData("F.U.C.K", false)] [InlineData("xX fuuuck Xx", false)] [InlineData("N4Z1", false)]
    public void Names_nobody_wants_to_see_are_replaced(string name, bool fine) => Assert.Equal(fine ? name : "APE", Words.Clean(name, "APE"));

    [Fact]
    public void A_voice_is_played_once_and_in_order_even_when_it_comes_late()
    {
        const int rate = 24000; var line = new VoiceLine(rate); var rnd = new Random(3); double head = 0; int next = 1, sent = 0, got = 0; bool wrong = false; var ring = new float[rate]; float wait = 0; int last = 0;
        for (int f = 0; f < 72 * 6; f++)
        {
            // Three seconds of talking in bits of a twentieth of a second, up to 60 ms late, and then quiet.
            wait -= Dt; if (wait <= 0 && f < 72 * 3) { var pcm = new byte[2400]; for (int i = 0; i < 1200; i++) { short v = (short)(next++ % 30000 + 1); pcm[i * 2] = (byte)v; pcm[i * 2 + 1] = (byte)(v >> 8); } line.Add(pcm, pcm.Length); sent += 1200; wait += 0.05f + (float)rnd.NextDouble() * 0.06f - 0.03f; }
            line.Step((int)head % rate); if (line.Fresh) { line.Fresh = false; Array.Copy(line.Ring, ring, rate); }
            for (int n = (int)(rate * Dt), i = 0; i < n; i++) { float x = ring[((int)head + i) % rate]; if (x == 0) continue; int v = (int)Math.Round(x * 32768); if (v <= last && last - v < 20000) wrong = true; last = v; got++; }
            head += (int)(rate * Dt);
        }
        Assert.False(wrong, "heard twice or in the wrong order"); Assert.True(got > sent * 0.97, got + " of " + sent); Assert.False(line.Talking); Assert.All(line.Ring, x => Assert.Equal(0f, x));
    }

    static void Go(FakeNet net, float s, params Game[] all) { for (int i = 0; i < s * 72; i++) { net.Time += Dt; foreach (Game g in all) g.Step(Idle, Dt); } }

    [Fact]
    public void Starting_the_game_puts_you_in_a_public_room_with_the_others()
    {
        var net = new FakeNet(); Game New(string n) { var g = new Game(new Profile { Name = n }, 5, (uint)n[0]); g.Connect(net.Add(n), true); return g; }
        // Two at the very same moment, a third one later. Nobody presses anything.
        Game a = New("ann"), b = New("bob"); Go(net, 15, a, b); Assert.True(a.Online && b.Online); Assert.Equal(a.Net.Room, b.Net.Room); Assert.Single(net.Rooms); Assert.False(a.Server.Private);
        Game c = New("cas"); Go(net, 4, a, b, c); Assert.Equal(a.Net.Room, c.Net.Room); Assert.All(new[] { a, b, c }, g => { Assert.Equal(2, g.Peers.Count); Assert.Equal(6, g.Sim.Apes.Count(x => !x.IsDummy && !x.Out)); });
        // Who leaves stays out, and a room somebody opened on purpose is not left for another one.
        c.Press("open"); Go(net, 20, a, b, c); Assert.False(c.Online); c.Press("open"); Go(net, 20, a, b, c); Assert.True(c.Online); Assert.NotEqual(a.Net.Room, c.Net.Room); Assert.Empty(c.Peers);
    }

    [Fact]
    public void A_room_that_is_gone_when_you_get_there_is_no_dead_end()
    {
        var net = new FakeNet(); var a = new Game(new Profile { Name = "ann" }, 5, 1); a.Connect(net.Add("ann")); a.Press("open"); Go(net, 1, a);
        var b = new Game(new Profile { Name = "bob" }, 5, 2); b.Connect(net.Add("bob"), true); for (int i = 0; i < 72 && !b.Net.Busy; i++) Go(net, Dt, a, b);
        a.Press("open"); Go(net, 3, a, b); Assert.False(a.Online); Assert.True(b.Online); Assert.NotEqual(0ul, b.Net.Room);
    }

    [Fact]
    public void A_code_gets_a_friend_into_a_private_room()
    {
        var net = new FakeNet(); var a = new Game(new Profile { Name = "a" }, 5, 1); var b = new Game(new Profile(), 5, 2); a.Connect(net.Add("anna")); b.Connect(net.Add("Bob The Builder Jr"));
        foreach (Game g in new[] { a, b }) { g.Press("tab0"); foreach (char c in "KIWI") g.Type(c); g.Press("join"); for (int i = 0; i < 40; i++) { net.Time += Dt; a.Step(Idle, Dt); b.Step(Idle, Dt); } }
        for (int i = 0; i < 100; i++) { net.Time += Dt; a.Step(Idle, Dt); b.Step(Idle, Dt); }
        Assert.True(a.Online && b.Online && a.Server.Private); Assert.Equal("KIWI", b.Server.Code); Assert.Equal(b.Net.Room, a.Net.Room); Assert.Empty(a.Net.Rooms);
        // Whoever has not typed a name goes by the one they have outside.
        Assert.Equal("Bob The Buil", a.Peers[0].Card.Name); Assert.Equal(2, a.Sim.Apes.Count(x => !x.IsDummy && !x.Out));
        b.Press("tab4"); Assert.Equal("a", b.Find("peer0").Title); b.Press("peer0"); Assert.True(b.Peers[0].Muted);
    }

    [Fact]
    public void Three_people_dive_shop_and_dive_again_together()
    {
        var p = new Party(3); for (int i = 0; i < 3; i++) p.Play[i] = Pilot(); p.Start(Mode.DiveRun);
        Assert.Single(p.G.Select(g => g.Sim.Map.Name).Distinct()); Assert.True(p.Run(12, () => p.G.All(g => g.Sim.Countdown <= 0)));
        Assert.True(p.G.Max(g => g.Sim.Clock) < 1.0f); for (int i = 0; i < 3; i++) Assert.Equal(4, p.G[i].Sim.Apes.Count(a => !a.Out)); Assert.Equal(1, p.Keepers);
        foreach (Game g in p.G) g.Sim.Spares = 99;
        float far = 0; int n = 0; while (p.G.All(g => g.Phase == Phase.Stage && !g.Sim.Over) && n++ < 72 * 40) { p.Run(Dt); if (n > 72 && n % 10 == 0) for (int i = 0; i < 3; i++) { Ape o = p.Of(i, (i + 1) % 3), a = p.G[i].Sim.Me; if (a.Alive && o.Alive && a.Vel.Length() < 20) far = Math.Max(far, (o.Head - a.Head).Length()); } Assert.True(p.G.All(g => g.Sim.Enemies.Count == p.G[0].Sim.Enemies.Count)); }
        _out.WriteLine($"furthest off {far:0.0} m, biggest message {p.Net.Biggest}, {p.Net.Bytes / 1024 / p.Net.Time / 3:0} KB/s each");
        p.Run(5f); foreach (Game g in p.G) g.Sim.Finish(g.Sim.Me); Assert.True(p.Run(10, () => p.G.All(g => g.Phase == Phase.Shop)), string.Join(" ", p.G.Select(g => g.Phase + " " + g.Banner))); p.Run(1f);
        Assert.All(p.G, g => Assert.Equal(1, g.Round)); Assert.All(p.G, g => Assert.Equal(2, g.Sim.Apes.Count(a => a.Far && !a.IsBot && !a.Out)));
        Assert.Single(p.G.Select(g => g.Find("curse0").Title).Distinct()); p.G[2].Press("curse1"); p.Run(0.5f); Assert.All(p.G, g => Assert.True(g.Find("curse1").On));
        foreach (Game g in p.G) { g.Press("vote2"); g.Press("ready"); }
        Assert.True(p.Run(20, () => p.G.All(g => g.Phase == Phase.Stage))); Assert.All(p.G, g => Assert.Equal(2, g.Round)); Assert.All(p.G, g => Assert.Single(g.Curses)); Assert.Single(p.G.Select(g => g.Sim.Map.Name + g.Curses[0]).Distinct()); Assert.True(p.Net.Biggest < 1200);
        p.Quiet();
    }

    [Fact]
    public void Who_dies_on_the_way_waits_and_comes_along_from_the_shop()
    {
        var p = new Party(2); p.Play[0] = Pilot(); p.Start(Mode.DiveRun); p.G[0].Sim.Spares = 99; p.G[1].Sim.Spares = 0; p.Run(36f); p.G[1].Sim.Die(p.G[1].Sim.Me, Cause.Water, Vector3.Zero);
        Assert.True(p.Run(1f, () => !p.Of(1, 0).Alive)); Assert.Contains(p.Seen[0], e => e.Kind == EvKind.Death && e.Ape == p.Of(1, 0).Id);
        Assert.True(p.Run(6, () => p.G[1].Phase == Phase.Lobby)); p.Run(2f); Assert.True(p.G[1].Sim.Keeper); Assert.True(p.G[0].Sim.Keeper); Assert.Contains("STILL OUT THERE", p.G[1].Find("sign").Title);
        p.G[0].Sim.Finish(p.G[0].Sim.Me); Assert.True(p.Run(12, () => p.G[0].Phase == Phase.Shop)); Assert.True(p.Run(3, () => p.G[1].Phase == Phase.Shop)); p.Run(1.5f); Assert.Equal(1, p.Keepers); Assert.True(p.Of(1, 0).Alive && p.Of(0, 1).Alive); p.Quiet();
    }

    /// <summary>Puts two apes next to each other and has the first reach for a limb of the second and pull.</summary>
    static void Rip(Party p, int by, int victim, int limb, Func<bool> done, out bool ok)
    {
        Sim s = p.G[by].Sim; int v = p.Of(victim, by).Id; float t = 0, near = 0; bool grabbed = false;
        p.Play[by] = (g, dt) =>
        {
            Ape o = g.Sim.Apes[v]; Vector3 head = g.Sim.Me.Motor.Head, at = limb == 0 ? o.HandL : limb == 1 ? o.HandR : o.Head; Quaternion back = Quaternion.Conjugate(M.Yaw(g.Sim.Me.Motor.RigYaw)); PlayerInput q = Idle; q.Pose.Look = M.Rotate(back, M.Norm(M.Flat(o.Head - head), M.Forward));
            grabbed |= g.Sim.Holding(false) == Sim.Hold.Limb; if (grabbed) t += dt; Vector3 reach = M.Rotate(back, at - g.Sim.Me.Head), pull = M.Norm(new Vector3(-reach.X, 0.35f, -reach.Z - 0.2f), M.Up);
            near = Math.Min(1, near + dt * 1.2f); q.Pose.Right = grabbed ? reach * Math.Max(0, 1 - t * 3) + pull * Math.Min(0.75f, t * 1.4f) : Vector3.Lerp(Idle.Pose.Right, M.ClampMag(reach, 0.95f), near); q.GripR = t > 0 || near >= 1; return q;
        };
        ok = p.Run(6, done); p.Play[by] = (g, dt) => { PlayerInput q = Idle; q.GripR = true; return q; };
    }

    static void Beside(Party p, int a, int b) { Ape o = p.G[b].Sim.Me; Vector3 f = M.Norm(M.Flat(o.Look), M.Forward); p.G[a].Sim.Place(p.G[a].Sim.Me, o.Head + f * 0.75f + M.Down * 0.75f, M.YawOf(-f)); }

    [Fact]
    public void The_beast_rips_a_real_players_arm_off_and_everybody_sees_it()
    {
        var p = new Party(3); p.Start(Mode.Hunt); Assert.True(p.Run(12, () => p.G.All(g => g.Sim.Countdown <= 0))); Assert.All(p.G, g => Assert.Equal(1, g.Sim.Apes.Count(a => a.IsBeast))); Assert.Single(p.G.Select(g => g.Sim.Apes.First(a => a.IsBeast).Net == 0 ? 0 : g.Sim.Apes.First(a => a.IsBeast).Net).Distinct());
        int by = Enumerable.Range(0, 3).FirstOrDefault(i => p.G[i].Sim.Me.IsBeast, -1); if (by < 0) { foreach (Game g in p.G) foreach (Ape a in g.Sim.Apes) a.IsBeast = a.Net == p.G[1].Net.Me; by = 1; }
        int vic = (by + 1) % 3, other = (by + 2) % 3; p.Run(5.5f); Sim vs = p.G[vic].Sim; vs.Place(vs.Me, vs.Map.At(9, out _), vs.Map.SpawnYaw); Beside(p, by, vic); p.Run(0.5f);
        Rip(p, by, vic, 1, () => p.G[vic].Sim.Me.Arms == 1, out bool ok); Assert.True(ok, $"still on: arms {p.G[vic].Sim.Me.LeftArm} {p.G[vic].Sim.Me.RightArm} alive {p.G[vic].Sim.Me.Alive} holding {p.G[by].Sim.Holding(false)} grasp {p.G[vic].Sim.Me.Grasp} apart {(p.G[by].Sim.Me.Head - p.G[vic].Sim.Me.Head).Length()} stretch {p.G[vic].Sim.Me.StretchR}"); Assert.True(p.G[by].Sim.Holding(false) != Sim.Hold.None, $"not in hand: arms seen {p.Of(vic, by).Arms} asleep {p.G[by].Sim.Me.Alive} apart {(p.G[by].Sim.Me.Head - p.G[vic].Sim.Me.Head).Length()} last {p.G[vic].Sim.Me.LastHurt} hp {p.G[vic].Sim.Me.Hp}");
        Assert.True(p.Run(1, () => p.Of(vic, by).Arms == 1 && p.Of(vic, other).Arms == 1)); p.Run(0.3f); Assert.Equal(Sim.Hold.Gib, p.G[by].Sim.Holding(false)); Assert.Equal(1, p.G[by].Sim.Me.Rips);
        Assert.Contains(p.Seen[other], e => e.Kind == EvKind.RipArm && e.Ape == p.Of(vic, other).Id);
        // The third one sees the arm in the beast's hand.
        Assert.Contains(p.G[other].Sim.Gibs, g => g.HeldBy >= 2 && g.Part == Part.ArmR && (g.Pos - p.Of(by, other).HandR).Length() < 0.2f); p.Quiet();
    }

    [Fact]
    public void A_dive_gets_a_real_player_out_of_the_beasts_hand()
    {
        var p = new Party(2); p.Start(Mode.Hunt); p.Run(4f); foreach (Game g in p.G) { foreach (Ape a in g.Sim.Apes) { a.IsBeast = a.Net == p.G[0].Net.Me; a.LateStart = 0; } g.Sim.Countdown = 0; }
        Beside(p, 0, 1); p.Run(0.5f); int held = 0; Ape v = p.G[1].Sim.Me; p.Play[1] = (g, dt) => { PlayerInput q = Idle; if (g.Sim.Me.Grasp >= 0) held++; q.Dive = held > 10 && held < 16 || held >= 16 && false; q.Aim = M.Up; return q; };
        Rip(p, 0, 1, 1, () => held > 10 && v.Grasp < 0, out bool ok); Assert.True(ok, $"not out: held {held} grasp {v.Grasp} apart {(v.Head - p.G[0].Sim.Me.Head).Length()} holding {p.G[0].Sim.Holding(false)}"); Assert.Equal(2, v.Arms); Assert.True(p.Run(1, () => p.G[0].Sim.Holding(false) == Sim.Hold.None)); p.Quiet();
    }

    [Fact]
    public void One_is_the_monster_and_the_others_run_from_it()
    {
        var p = new Party(3, (int)Foe.Corrupt); p.Start(Mode.Monster); Assert.True(p.Run(12, () => p.G.All(g => g.Sim.Countdown <= 0))); int boss = Enumerable.Range(0, 3).Single(i => p.G[i].Sim.Me.IsBeast);
        Assert.All(p.G, g => Assert.Equal(p.G[boss].Net.Me, g.Sim == p.G[boss].Sim ? g.Net.Me : g.Sim.Boss.Net)); Assert.All(p.G, g => Assert.Equal(8, g.Sim.Apes.Count(a => !a.Out))); Assert.All(p.G, g => Assert.Equal((int)Foe.Corrupt, g.Sim.Boss.Monster));
        for (int i = 0; i < 3; i++) for (int k = i + 1; k < 3; k++) Assert.True((p.G[i].Sim.Me.Head - p.G[k].Sim.Me.Head).Length() > 1.5f);
        // A real player fixes a machine by standing at it.
        int one = (boss + 1) % 3, two = (boss + 2) % 3; Game a = p.G[one]; Machine m = a.Sim.Machines[0]; a.Sim.Place(a.Sim.Me, m.Front + M.Up * 0.1f, 0); Assert.True(p.Run(28, () => p.G.All(g => g.Sim.Machines[0].Fixed)) || a.Sim.Me.Out); Assert.True(a.Sim.Machines[0].Fixed);
        // Corrupt's arm gets hold of the other one from far away.
        Sim s = p.G[boss].Sim; Ape v = p.G[two].Sim.Me; p.G[two].Sim.Place(v, s.Map.Spawn + M.Up * 0.2f, 0); Vector3 at = s.Map.Path.OrderBy(x => Math.Abs((x - s.Map.Spawn).Length() - 5f)).First(x => !s.World.SphereCast(x + M.Up * 0.8f, s.Map.Spawn + M.Up * 0.8f, 0.2f, out _)); s.Place(s.Me, at + M.Up * 0.1f, M.YawOf(s.Map.Spawn - at)); p.Run(1.2f); v.Safe = 0; p.Run(0.3f);
        bool fired = false; p.Play[boss] = (g, dt) => { PlayerInput q = Idle; q.Dive = !fired; fired = true; q.Aim = M.Norm(p.Of(two, boss).Chest - g.Sim.Me.Head, M.Forward); return q; };
        Assert.True(p.Run(1, () => v.Grasp >= 0), $"not grabbed, reached {s.Reached} power {s.PowerIn} over {s.Over} stun {s.Me.Stun} apart {(v.Head - s.Me.Head).Length()} alive {v.Alive} safe {v.Safe}"); Assert.True(p.Run(2, () => (v.Head - s.Me.Head).Length() < 2f)); Assert.True(p.Run(2, () => v.Grasp < 0), "not let go"); Assert.True(v.Stun > 0.5f, $"not dazed {v.Stun} {v.Safe} {(v.Head - s.Me.Head).Length()}"); p.Quiet();
        // It gets them all. That ends it for each of them as they go, and for it at the end.
        foreach (int i in new[] { two, one }) { p.G[i].Sim.Die(p.G[i].Sim.Me, Cause.Beast, Vector3.Zero); Assert.True(p.G[i].Sim.Me.Out); } p.Run(1.5f); Assert.True(p.G[one].Sim.Over, "not over"); Assert.Equal(2, s.Kills - s.Apes.Count(x => x.IsBot && x.Out)); Assert.True(p.Run(8, () => p.G[one].Phase == Phase.Lobby && p.G[two].Phase == Phase.Lobby), "not in the lobby"); p.Run(1f); Assert.True(s.Keeper, "not keeper");
        foreach (Ape b in s.Apes) if (b.IsBot) s.Die(b, Cause.Beast, Vector3.Zero); p.Run(0.2f); Assert.True(s.Over && s.Won, $"not won {s.Over} {s.Won} {s.Kills} timer {s.Timer}");
    }

    [Fact]
    public void Last_lap_cuts_the_same_apes_for_everybody_and_goes_on_without_the_keeper()
    {
        var p = new Party(3); for (int i = 0; i < 2; i++) p.Play[i] = Pilot(); p.Start(Mode.LastLap); p.Run(9f); Assert.All(p.G, g => Assert.Equal(6, g.Sim.Apes.Count(a => !a.Out)));
        Assert.True(p.Run(260, () => p.G.Any(g => g.Sim.Lap == 2 || g.Phase != Phase.Stage)), string.Join(" | ", p.G.Select(g => $"not lap two: lap {g.Sim.Lap} front {g.Sim.FrontAt:0} keeper {g.Sim.Keeper} " + string.Join(" ", g.Sim.Apes.Select(a => $"{a.Net}:{(a.Finished ? "F" : a.Out ? "O" : a.Alive ? "a" : "d")}{a.Distance:0}"))))); p.Run(1f);
        foreach (Game g in p.G) if (g.Phase == Phase.Stage) { Assert.Equal(2, g.Sim.Lap); Assert.InRange(g.Sim.Apes.Count(a => !a.Out), 1, 4); }
        Assert.Single(p.G.Where(g => g.Phase == Phase.Stage).Select(g => string.Join(",", g.Sim.Apes.Where(a => !a.Out).Select(a => a == g.Sim.Me ? g.Net.Me : a.Net).OrderBy(x => x))).Distinct()); Assert.True(p.G[2].Sim.Me.Out || p.G[2].Phase == Phase.Lobby);
        p.G[0].Press("open"); if (p.G[0].Online) p.G[0].Net.Leave(); Game last = p.G[1]; p.G[0] = p.G[2]; p.Play[0] = p.Play[2]; p.Run(5f); if (last.Phase == Phase.Stage && !last.Sim.Over) { Assert.True(last.Sim.Keeper); Assert.True(p.Run(150, () => last.Sim.Over)); }
        Assert.True(p.Run(8, () => last.Phase == Phase.Lobby)); p.Quiet();
    }

    [Fact]
    public void Enemies_are_shared_out_and_a_stun_counts_for_everybody()
    {
        var p = new Party(3); p.Start(Mode.DiveRun); p.Run(5f); foreach (Game g in p.G) { g.Sim.Timer = 500; g.Sim.AddFoe(Foe.Cubey); g.Sim.AddFoe(Foe.Marsh); g.Sim.AddFoe(Foe.Shreddy); } p.Run(1.5f);
        int n = p.G[0].Sim.Enemies.Count; for (int i = 0; i < n; i++) { Assert.Equal(1, p.G.Count(g => g.Sim.Mine(g.Sim.Enemies[i]))); foreach (Game g in p.G) Assert.True((g.Sim.Enemies[i].Pos - p.G.First(x => x.Sim.Mine(x.Sim.Enemies[i])).Sim.Enemies[i].Pos).Length() < 3f); }
        Assert.All(p.G, g => Assert.Contains(g.Sim.Enemies, g.Sim.Mine));
        int k = Enumerable.Range(0, n).First(i => !p.G[0].Sim.Mine(p.G[0].Sim.Enemies[i]) && p.G[0].Sim.Enemies[i].Here); p.G[0].Sim.StunFoe(k); Assert.True(p.Run(1, () => p.G.All(g => g.Sim.Enemies[k].Stun > 3))); p.Run(1); Assert.All(p.G, g => Assert.True(g.Sim.Enemies[k].Stun > 2));
        p.Run(10f); p.Quiet();
    }

    [Fact]
    public void Two_real_hands_clap()
    {
        var p = new Party(2); Beside(p, 0, 1); p.Run(1f); int before = p.G[0].Me.Rips;
        for (int i = 0; i < 2; i++) { int o = 1 - i; float t = 0; p.Play[i] = (g, dt) => { t += dt; PlayerInput q = Idle; Vector3 mid = (p.G[0].Sim.Me.Head + p.G[1].Sim.Me.Head) * 0.5f + M.Down * 0.05f, d = M.Rotate(Quaternion.Conjugate(M.Yaw(g.Sim.Me.Motor.RigYaw)), mid - g.Sim.Me.Head); if (t > 1) q.Pose.Right = d * Math.Min(1.05f, (t - 1) * 4); q.Pose.Look = M.Norm(M.Flat(d), M.Forward); return q; }; }
        Assert.True(p.Run(3, () => p.G.Any(g => g.Sim.Me.Fives > 0))); p.Run(0.5f); Assert.All(p.Seen, s => Assert.Contains(s, e => e.Kind == EvKind.Clap)); p.Quiet();
    }

    [Fact]
    public void Junk_and_lies_do_nothing()
    {
        var p = new Party(2); var rnd = new Random(3); var w = (FakeWire)p.G[0].Net; ulong from = p.G[1].Net.Me;
        for (int i = 0; i < 4000; i++) { var b = new byte[rnd.Next(1, 300)]; rnd.NextBytes(b); b[0] = (byte)rnd.Next(0, 8); if (i % 3 == 0 && b.Length > 5) Array.Clear(b, 1, 4); w.Push(from, b); if (i % 40 == 0) p.Run(Dt * 2); }
        p.Run(1f); foreach (Ape a in p.G[0].Sim.Apes) Assert.True(M.Finite(a.Head.X + a.Head.Y + a.Head.Z) && a.Head.Length() < 3100); Assert.Empty(p.G[0].FairLog); Assert.Equal(Phase.Lobby, p.G[0].Phase); Assert.True(p.G[0].Sim.Me.Alive && p.G[0].Sim.Me.Arms == 2);
        // Somebody who is no beast cannot take your arm off, and nobody can do it from the other side of the room.
        Ape far = p.Of(1, 0); if (far == null || !far.Shown) return; Sim s = p.G[0].Sim; s.Hear(new Note { Kind = NoteKind.Rip, Who = s.Self, A = 0 }, far, true); Assert.Equal(2, s.Me.Arms); far.IsBeast = true; far.Head = s.Me.Head + M.Forward * 9; s.Hear(new Note { Kind = NoteKind.Rip, Who = s.Self, A = 0 }, far, true); Assert.Equal(2, s.Me.Arms);
    }

    [Theory] [InlineData("speed")] [InlineData("clock")] [InlineData("blink")]
    public void A_cheater_disappears_from_your_game(string how)
    {
        var p = new Party(2); Game c = p.G[1]; float t = 0; bool Caught() => p.G[0].Peers[0].Caught;
        for (int i = 0; i < 72 * 40 && !Caught(); i++)
        {
            // Their own referee would have thrown them out long ago, so that one is switched off.
            c.Ref.Clear(); t += Dt; Ape a = c.Sim.Me; if (how == "speed") { a.Motor.Shift(new Vector3(M.Sin(t * 0.8f) > 0 ? 45 : -45, 0, 0) * Dt); } if (how == "clock") c.Step(Idle, Dt); if (how == "blink" && i % 9 == 0) c.Sim.Place(a, c.Sim.Map.Spawn + new Vector3(i % 4, 0, i % 7 * 0.5f), 0); p.Run(Dt);
        }
        Assert.True(Caught()); _out.WriteLine($"{how} {t:0} s"); p.Run(0.5f); Assert.True(p.Of(1, 0).Out); Assert.Contains("CHEATING", p.G[0].Banner);
    }
}
