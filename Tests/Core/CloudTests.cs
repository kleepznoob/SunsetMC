using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using Zurbax.Core;

/// <summary>Only when a room server is running: ZURBAX_SERVER=http://127.0.0.1:8787 (cd server, npm run dev).</summary>
public sealed class CloudFact : FactAttribute { public static readonly string At = Environment.GetEnvironmentVariable("ZURBAX_SERVER") ?? ""; public CloudFact() { if (At == "") Skip = "ZURBAX_SERVER is not set"; } }

/// <summary>Whole games that find each other through the real server, on the real clock.</summary>
public class CloudTests
{
    const float Dt = 1f / 72f;
    readonly ITestOutputHelper _out;
    public CloudTests(ITestOutputHelper o) { _out = o; }
    static PlayerInput Idle => new PlayerInput { Pose = new ApeInput { Left = new System.Numerics.Vector3(-0.28f, -0.26f, 0.22f), Right = new System.Numerics.Vector3(0.28f, -0.26f, 0.22f), Look = M.Forward }, Aim = M.Forward };

    sealed class Line : IDisposable
    {
        // A cable between the games and the server that can be pulled out.
        readonly Uri _to; TcpListener _door; readonly List<TcpClient> _all = new List<TcpClient>(); public string Address; int _port;
        public Line(string to) { _to = new Uri(to); In(); Address = "http://127.0.0.1:" + _port; }
        public void In() { _door = new TcpListener(IPAddress.Loopback, _port); _door.Start(); _port = ((IPEndPoint)_door.LocalEndpoint).Port; _ = Answer(_door); }
        async Task Answer(TcpListener door) { try { while (true) { TcpClient a = await door.AcceptTcpClientAsync(), b = new TcpClient(); await b.ConnectAsync(_to.Host, _to.Port); a.NoDelay = b.NoDelay = true; lock (_all) { _all.Add(a); _all.Add(b); } _ = Pour(a, b); _ = Pour(b, a); } } catch (Exception) { } }
        static async Task Pour(TcpClient a, TcpClient b) { try { await a.GetStream().CopyToAsync(b.GetStream()); } catch (Exception) { } a.Close(); b.Close(); }
        public void Out() { _door.Stop(); lock (_all) { foreach (TcpClient c in _all) c.Close(); _all.Clear(); } }
        public void Dispose() => Out();
    }

    sealed class Friends : IDisposable
    {
        public readonly List<Game> G = new List<Game>(); public readonly List<CloudWire> W = new List<CloudWire>(); public readonly List<Func<Game, float, PlayerInput>> Play = new List<Func<Game, float, PlayerInput>>();
        public void Add(string at, bool join) { int i = G.Count; var me = new Profile { Name = "ape" + i, Fur = i }; me.AddScrap(Profile.TotalFor(40)); me.BuyXp(Profile.TotalFor(40)); var g = new Game(me, 5, (uint)(11 + i)); var w = new CloudWire(at); g.Connect(w, join); G.Add(g); W.Add(w); Play.Add((x, dt) => Idle); }
        public bool Run(float seconds, Func<bool> until = null)
        {
            var c = Stopwatch.StartNew(); for (int f = 0; f < seconds * 72; f++) { for (int k = 0; k < G.Count; k++) G[k].Step(Play[k](G[k], Dt), Dt); if (until != null && until()) return true; double ahead = f / 72.0 - c.Elapsed.TotalSeconds; if (ahead > 0.002) Thread.Sleep((int)(ahead * 1000)); }
            return until == null;
        }
        public bool Together => G.All(g => g.Online && g.Server.Name == G[0].Server.Name && g.Peers.Count(p => p.Known && p.Quiet < 1f) == G.Count - 1);
        public void Dispose() { foreach (CloudWire w in W) w.Dispose(); }
    }

    [CloudFact]
    public void Strangers_end_up_in_one_room_and_play_a_round()
    {
        using var f = new Friends(); for (int i = 0; i < 3; i++) f.Add(CloudFact.At, true);
        Assert.True(f.Run(30, () => f.Together), string.Join(" | ", f.G.Select(g => g.Server.Name + " " + g.Banner + " " + g.Peers.Count))); f.Run(2);
        Assert.Equal(1, f.G.Count(g => g.Sim.Keeper)); Assert.Equal(3, f.W.Select(w => w.Me).Distinct().Count());
        for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) if (i != k) { Ape a = f.G[i].Sim.ByNet(f.W[k].Me); Assert.NotNull(a); Assert.Equal("ape" + k, a.Name); Assert.True((a.Head - f.G[k].Sim.Me.Head).Length() < 0.5f); }

        // Somebody says something, and it is still the same when it gets there.
        var said = new short[1000]; for (int i = 0; i < 1000; i++) said[i] = (short)(9000 * Math.Sin(i * 0.2)); var packed = new byte[1100]; int at = 40, n = Squeeze.Pack(said, 1000, packed, ref at); byte[] heard = null; ulong who = 0; f.G[1].OnVoice = (w, b, c) => { who = w; heard = b; };
        f.G[0].Talk(packed, n); Assert.True(f.Run(2, () => heard != null)); Assert.Equal(f.W[0].Me, who); Assert.Equal(packed.Take(n), heard);

        int keeper = f.G.FindIndex(g => g.Sim.Keeper); for (int k = 0; k < 3; k++) f.Play[k] = NetTests.Pilot();
        f.G[keeper].Press("mode1"); f.G[keeper].Mode = Mode.LastLap; f.G[keeper].Press("vote1"); Assert.True(f.Run(40, () => f.G.All(g => g.Phase == Phase.Stage)), string.Join(" ", f.G.Select(g => g.Phase)));
        f.Run(3); int[] sent = f.W.Select(w => w.Sent).ToArray(); f.Run(8); for (int k = 0; k < 3; k++) { float rate = (f.W[k].Sent - sent[k]) / 8f; _out.WriteLine($"ape{k}: {rate:0.0} bundles a second, there and back {f.W[k].Ping(0)} ms, {f.G[k].Banner}"); Assert.InRange(rate, 9f, 13.5f); }
        foreach (Game g in f.G) { Assert.Empty(g.FairLog); Assert.All(g.Peers, p => Assert.False(p.Caught)); }
        for (int k = 0; k < 3; k++) { Ape a = f.G[(k + 1) % 3].Sim.ByNet(f.W[k].Me), me = f.G[k].Sim.Me; if (a != null && a.Alive && me.Alive) { _out.WriteLine($"ape{k} is drawn {(a.Head - me.Head).Length():0.00} m from where it is, going {me.Vel.Length():0.0} m/s"); Assert.True((a.Head - me.Head).Length() < 3.5f); } }
        // The one who runs the bots goes home, and somebody else carries on.
        f.W[keeper].Dispose(); f.G.RemoveAt(keeper); f.W.RemoveAt(keeper); f.Play.RemoveAt(keeper); Assert.True(f.Run(6, () => f.G.All(g => g.Peers.Count == 1) && f.G.Count(g => g.Sim.Keeper) == 1)); f.Run(1); Assert.All(f.G, g => Assert.Equal(Phase.Stage, g.Phase));
    }

    [CloudFact]
    public void Friends_meet_with_a_code_and_come_back_after_the_line_broke()
    {
        using var line = new Line(CloudFact.At); using var f = new Friends(); f.Add(line.Address, false); f.Add(line.Address, false); f.Add(line.Address, true);
        Assert.True(f.Run(20, () => f.G.All(g => g.Net.Ready) && f.G[2].Online)); foreach (Game g in f.G.Take(2)) { Assert.False(g.Online); g.Press("tab0"); foreach (char c in "MONKE5") g.Type(c); g.Type('>'); }
        Assert.True(f.Run(10, () => f.G.Take(2).All(g => g.Online && g.Peers.Any(p => p.Known)))); Assert.All(f.G.Take(2), g => { Assert.Equal("MONKE5", g.Server.Code); Assert.True(g.Server.Private); }); Assert.DoesNotContain(f.G[2].Net.Rooms, r => r.Code == "MONKE5"); Assert.NotEqual("MONKE5", f.G[2].Server.Code);
        // Pulled out: everybody is back with the bots, and the game goes on.
        line.Out(); Assert.True(f.Run(5, () => f.G.All(g => !g.Online)), string.Join(" ", f.G.Select(g => g.Online))); Assert.True(f.Run(15, () => f.G.All(g => !g.Net.Ready))); Assert.All(f.G, g => Assert.Equal("NO LINE TO THE SERVER", g.Net.Note)); Assert.True(f.G[0].Sim.Apes.Count(a => a.IsBot) > 0);
        // And back in: whoever was in a public room looks for one again by itself.
        line.In(); Assert.True(f.Run(40, () => f.G[2].Online), f.W[2].Why); Assert.All(f.G.Take(2), g => Assert.False(g.Online));
    }
}
