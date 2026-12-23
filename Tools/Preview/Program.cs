using System;
using System.IO;
using System.Linq;
using Preview;
using Zurbax.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using static Preview.Loop;
using Random = System.Random;

// dotnet run --project Tools/Preview -- <output folder> <scenario> ...
string dir = args.Length > 0 ? args[0] : "Tools/out"; Repo = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(Repo, "Assets"))) Repo = Path.GetDirectoryName(Repo);
Out = Path.GetFullPath(dir); Directory.CreateDirectory(Out); UnityEngine.Resources.Root = Path.Combine(Repo, "Assets/Zurbax/Resources");
foreach (string what in args.Skip(1)) { Console.WriteLine("== " + what); Play(what); Console.WriteLine("      referee: " + (Now == null || Now.FairLog.Count == 0 ? "no fouls" : string.Join(", ", Now.FairLog))); }
Report(); return Debug.Said.Keys.Any(k => !k.StartsWith("WARNING")) ? 1 : 0;

static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

static void Look(Vector3 at)
{
    Vector3 d = at - Loop.Rig.Eye.position; Turn(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg);
}
static void Turn(float yaw, float pitch)
{
    Quaternion r = Loop.Rig.Eye.rotation; Vector3 f = r * Vector3.forward; float y = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, p = -Mathf.Atan2(f.y, Mathf.Sqrt(f.x * f.x + f.z * f.z)) * Mathf.Rad2Deg;
    Mouse.current.delta.V = new Vector2(Mathf.DeltaAngle(y, yaw) / 0.09f, -(pitch - p) / 0.09f); Frame();
}

static void Play(string what)
{
    switch (what)
    {
        case "lobby":
            Boot(null); Run(1.2f); Shot("lobby");
            Click(); Turn(120, 5); Run(0.3f); Shot("lobby_right"); Turn(240, 5); Run(0.3f); Shot("lobby_left"); Turn(180, 5); Run(0.3f); Shot("lobby_back");
            foreach (var (n, eye, at) in new[] { ("lobby_hall", new Vector3(8.5f, 3.2f, -3.5f), new Vector3(-4, 1.4f, 8)), ("lobby_court", new Vector3(-10.2f, 1.5f, 2.6f), new Vector3(-20, 1.9f, 0.4f)), ("lobby_loft", new Vector3(1.5f, 3.4f, 3.0f), new Vector3(-0.5f, 2.6f, -9)), ("lobby_tower", new Vector3(1.2f, 1.5f, -1.5f), new Vector3(7, 2.0f, 3.2f)), ("lobby_tree", new Vector3(1.0f, 1.4f, -0.5f), new Vector3(-6, 2.6f, 4.4f)), ("lobby_out", new Vector3(-30, 9, -14), new Vector3(-6, 1, 3)), ("lobby_down", new Vector3(2.5f, 6.6f, -3.2f), new Vector3(0, 0, 6.5f)) }) Shot(n, eye, at, 78, "Messages,Wrist,Bars");
            Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(0.3f, 0, -7.6f), 180); Turn(180, 4); Run(0.4f); Shot("lobby_mirror"); Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(-14.5f, 0, 2.2f), 270); Turn(262, 0); Run(0.4f); Now.Press("gong0"); Run(1.2f); Shot("lobby_gong");
            Shot("lobby_bin", new Vector3(-13.6f, 1.6f, 3.2f), new Vector3(-12.6f, 0.3f, 4.8f), 70, "Messages,Wrist,Bars");
                        break;
        case "boot":
            Boot(null, false); Run(0.12f); Shot("boot_0"); Run(0.3f); Shot("boot_1"); Run(0.2f); Shot("boot_2"); Run(3, () => Field<bool>("_ready")); Run(0.16f); Shot("boot_3"); Run(0.3f); Shot("boot_4"); Run(0.8f); Shot("boot_5");
            Zurbax.View.Integrity.Pretend = Inspector.Check(new Evidence { BuildTags = "test-keys" }); Run(0.9f); Shot("boot_late");
            Boot(null, false); Run(1.4f); Shot("boot_root");
            Zurbax.View.Integrity.Pretend = Inspector.Check(new Evidence { Assemblies = new[] { "MelonLoader" } }); Boot(null, false); Run(2f); Shot("boot_mods"); Zurbax.View.Integrity.Pretend = default; break;
        case "boards":
            Boot(null); Run(1.5f);
            foreach (string id in new[] { "vote1", "mode0,mode3", "levels,buyall", "server2", "quest1", "fur2,hat4", "class1,turn", "records" })
            {
                Pad[] l = id.Split(',').Select(n => Now.Pads.First(p => p.Id == n)).ToArray(); Vector3 mid = default; foreach (Pad p in l) mid += U(p.Pos) / l.Length;
                Shot("board_" + l[0].Id, mid + U(l[0].Normal) * (id == "vote1" ? 4.2f : id.StartsWith("mode") ? 3.6f : 2.1f), mid, 66, "Messages,Wrist,Bars");
            }
            break;
        case "vote":
            Boot(null); Run(1.5f); Click();
            foreach (int k in new[] { 0, 2 })
            {
                Pad v = Now.Pads.First(p => p.Id == "vote" + k); Walk(v, 2.2f); Look(U(v.Pos)); Click(); Console.WriteLine("      my vote: " + Now.Votes[0] + ", clock " + Now.VoteClock); Run(k == 0 ? 0.5f : 6f); Look(U(Now.Pads.First(p => p.Id == "vote1").Pos)); Shot("vote" + k);
            }
            Shot("vote_wall", new Vector3(0, 1.7f, 6.4f), new Vector3(0, 1.6f, 10.8f), 60, "Messages,Wrist,Bars"); Run(20, () => Now.Phase == Phase.Stage); Console.WriteLine("      now in " + Now.Phase + " " + Now.Sim.Map.Name + " after the vote"); Run(1.5f); Shot("vote_result");
            break;
        case "stage0": case "stage1": case "stage2":
            Demo(what[5] - '0', Mode.DiveRun, 26, true); break;
        case "lap": Demo(1, Mode.LastLap, 24, true); break;
        case "hunt": for (int i = 0; i < 3; i++) Hunt(i); break;
        case "gore": Gore(); break;
        case "shop":
            for (int go = 0; go < 4 && (go == 0 || Now.Phase != Phase.Shop); go++) { Demo(0, Mode.DiveRun, 0, false); Tap('t'); Run(200, () => Now.Phase == Phase.Shop || Now.Phase == Phase.Lobby); Tap('t'); } Console.WriteLine("      " + Now.Phase + ", scrap " + Now.Sim.Scrap); Run(1.5f); Console.WriteLine($"      fade {Now.Fade:0.00}, vote {Now.VoteClock:0.0}, me {Now.Sim.Me.Head} alive {Now.Sim.Me.Alive}"); Shot("shop"); Button(true); Frame(); Button(false); Frame();
            foreach (string id in new[] { "up0", "curse1", "vote2" })
            {
                Pad p = Now.Find(id); Walk(p, 1.5f); int had = Now.Sim.Scrap; Vector3 to = U(p.Pos) - Loop.Rig.Eye.position; Turn(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector3(to.x, 0, to.z).magnitude) * Mathf.Rad2Deg); Run(0.2f); Shot("shop_" + id);
                Button(true); Frame(); Button(false); Run(0.3f); p = Now.Find(id); Console.WriteLine($"      {p.Title}: scrap {had} -> {Now.Sim.Scrap}, picked {p.On}, dots {p.Dots.Count}"); Shot("shop_" + id + "_done");
            }
            Vector3 room = new Vector3(0, 1.5f, 0.2f); Shot("shop_wall_up", room + new Vector3(-2.2f, 0.1f, 0), new Vector3(-6.8f, 1.5f, 0.2f), 60, "Messages,Wrist,Bars"); Shot("shop_wall_curse", room + new Vector3(2.2f, 0.1f, 0), new Vector3(6.8f, 1.5f, 0.2f), 60, "Messages,Wrist,Bars");
            Run(60, () => Now.Phase == Phase.Stage); Console.WriteLine("      next: " + Now.Phase + " " + Now.Sim.Map.Name + ", round " + Now.Round); Run(1.5f); Shot("shop_next"); break;
        case "clock":
            // The whole game at true speed and then sped up by half, against the real clock of this computer.
            foreach (float speed in new[] { 1f, 1.5f })
            {
                Boot(null); Run(1); Loop.TrueSpeed = true; long from = System.Diagnostics.Stopwatch.GetTimestamp(); int n = 0;
                double Gone() => (System.Diagnostics.Stopwatch.GetTimestamp() - from) / (double)System.Diagnostics.Stopwatch.Frequency;
                while (n < 72 * 18 * speed && Now.FairLog.Count == 0) { Frame(); n++; double wait = n / (72.0 * speed) - Gone(); if (wait > 0) System.Threading.Thread.Sleep((int)(wait * 1000)); }
                Loop.TrueSpeed = false; Console.WriteLine($"      speed {speed}: {n / 72f:0.0} s of game in {Gone():0.0} s, caught: {(Now.FairLog.Count > 0 ? Now.FairLog[0] : "nothing")}");
            }
            break;
        case "who": Boot(null); Run(2); Console.WriteLine("    lobby"); Loop.Who(); Demo(0, Mode.DiveRun, 9, false); Console.WriteLine("    stage"); Loop.Who(); Demo(1, Mode.Hunt, 14, false); Console.WriteLine("    hunt"); Loop.Who(); break;
        case "vr": Vr(); break;
        case "long": for (int i = 0; i < 6; i++) { Demo(i % 3, (Mode)(i % 4), 60, false); Console.WriteLine($"      {(Mode)(i % 4)}: {Now.Phase}, apes {Now.Sim.Apes.Count}"); } break;
        default: throw new Exception("no scenario called " + what);
    }
}

static void Walk(Pad v, float away) { Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(v.Pos.X, 0, v.Pos.Z) + v.Normal * away, 0); Run(0.4f); }

static void Enter(int stage, Mode mode)
{
    Boot(null); Run(0.7f); Now.Mode = mode; Now.Vote(0, stage); Run(40, () => { if (Now.Phase == Phase.Lobby) for (int i = 0; i < Now.Sim.Apes.Count; i++) Now.Vote(i, stage); return Now.Phase == Phase.Stage; });
    Console.WriteLine($"      {mode} on {Now.Sim.Map.Name}, {Now.Sim.Apes.Count} apes, {Now.Sim.Enemies.Count} enemies");
}

static void Demo(int stage, Mode mode, float seconds, bool shots)
{
    Enter(stage, mode); if (seconds <= 0) return;
    if (shots) { Run(1.2f); Shot(mode + "_" + stage + "_start"); }
    Tap('t'); int n = shots ? 6 : 1;
    for (int i = 0; i < n; i++) { Run(seconds / n); if (shots) { Shot(mode + "_" + stage + "_" + i); if (i % 2 == 1) { Vector3 e = Loop.Rig.Eye.position; Shot(mode + "_" + stage + "_" + i + "out", e + new Vector3(4, 3.5f, -7), e, 65, "Messages,Wrist,Letters"); } } }
    Tap('t');
}

static void Hunt(int k)
{
    // The game tosses a coin for who is the beast. The demo player does not rip, so toss again until it is a bot.
    int tosses = 0; do Enter(k, Mode.Hunt); while (Now.Sim.Me.IsBeast && ++tosses < 12);
    Console.WriteLine($"      you were the beast {tosses} times first"); Tap('t'); int shots = 0;
    for (int f = 0; f < 72 * 60 && shots < 3 && Now.Phase == Phase.Stage; f++)
    {
        Frame();
        foreach (Ev e in Now.Events)
            if (e.Kind == EvKind.RipArm || e.Kind == EvKind.RipHead || e.Kind == EvKind.RipHalf)
            {
                Vector3 at = U(e.Pos); Run(0.12f); Vector3 side = new Vector3(1.5f, 0.6f, -1.5f); Shot($"hunt{k}_{shots}_{e.Kind}", at + side, at, 60, "Messages,Wrist,Letters,Tunnel,Fade,Blood in eyes"); Run(1f); Shot($"hunt{k}_{shots}_{e.Kind}_later", at + side * 1.2f, at, 60, "Messages,Wrist,Letters,Tunnel,Fade,Blood in eyes"); shots++; break;
            }
    }
    Tap('t');
}

// Rips the practice dummy apart with real hands, the way a player with a mouse would.
static void Gore()
{
    Boot(null); Run(1.5f); Click(); Ape d = Now.Sim.Apes.First(a => a.IsDummy); Console.WriteLine("      dummy at " + d.Head);
    for (int i = 0; i < 3; i++)
    {
        var to = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(-d.Head.X, 0, -d.Head.Z)); Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(d.Head.X, 0, d.Head.Z) + to * 0.62f, 0); Run(0.3f);
        Look(U(d.Head) + new Vector3(i == 1 ? 0.25f : 0, i == 0 ? 0 : -0.3f, 0)); Key('f', true); bool done = false; for (int f = 0; f < 72 * 4 && !done; f++) { Frame(); if (f == 60) Shot("gore_pull" + i); foreach (Ev e in Now.Events) if (e.Kind.ToString().StartsWith("Rip")) { done = true; Console.WriteLine("      " + e.Kind); } }
        Run(0.1f); Shot("gore_mine" + i); Vector3 at = U(d.Head); Shot("gore_side" + i, at + new Vector3(1.3f, 0.3f, 0.9f), at - Vector3.up * 0.3f, 60, "Messages,Wrist,Letters,Tunnel,Fade,Blood in eyes"); Run(1.2f); Shot("gore_after" + i); Key('f', false); Run(6, () => d.Alive && d.LeftArm && d.RightArm && d.Hp > 90);
    }
}

// A headset, with hands that play the way the autopilot does.
static void Vr()
{
    Loop.Headset = true; Loop.Quest = true; Boot(null); var pilot = new Autopilot(); int room = -1; float turn = 40; var bases = new System.Numerics.Vector3(0.4f, 0, 0.3f);
    string L = "<XRController>{LeftHand}/", R = "<XRController>{RightHand}/";
    void Put(PlayerInput p, Quaternion head)
    {
        Device["<XRHMD>/centerEyePosition"] = U(p.Pose.Head + bases); Device["<XRHMD>/centerEyeRotation"] = head; Device[L + "devicePosition"] = U(p.Pose.Left + bases); Device[R + "devicePosition"] = U(p.Pose.Right + bases);
        Device[L + "pointerRotation"] = head * Quaternion.Euler(35, 10, 0); Device[R + "pointerRotation"] = head * Quaternion.Euler(35, -10, 0); Device[R + "{TriggerButton}"] = p.Dive; Device[L + "{TriggerButton}"] = p.Super; Device[L + "{GripButton}"] = p.GripL; Device[R + "{GripButton}"] = p.GripR;
    }
    Quaternion look = Quaternion.Euler(8, turn, 0); var rest = new PlayerInput { Pose = new ApeInput { Head = new System.Numerics.Vector3(0, 1.5f, 0), Left = new System.Numerics.Vector3(-0.1f, 1.1f, 0.4f), Right = new System.Numerics.Vector3(0.35f, 1.15f, 0.2f) } };
    Put(rest, look); Run(1.5f); Console.WriteLine($"      head {Now.Sim.Me.Head}, turned {Now.Sim.Me.Motor.RigYaw:0}"); Shot("vr_lobby");
    Device[R + "{Primary2DAxis}"] = new Vector2(1, 0); Run(0.3f); Device[R + "{Primary2DAxis}"] = new Vector2(0, 0); Run(0.2f); Console.WriteLine($"      after a turn {Now.Sim.Me.Motor.RigYaw:0}"); Shot("vr_turned");
    Now.Vote(0, 0); Run(40, () => Now.Phase == Phase.Stage); Run(1f); Shot("vr_start");
    for (int f = 0; f < 72 * 30 && Now.Phase == Phase.Stage; f++)
    {
        if (room != Now.RoomNumber) { room = Now.RoomNumber; pilot = new Autopilot(); }
        PlayerInput p = pilot.Step(Now.Sim, Dt); Vector3 v = U(Now.Sim.Me.Vel); float want = v.x * v.x + v.z * v.z > 1 ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : Mathf.Atan2(Now.Sim.Me.Look.X, Now.Sim.Me.Look.Z) * Mathf.Rad2Deg;
        turn = Mathf.LerpAngle(turn, want - Now.Sim.Me.Motor.RigYaw, 0.05f); Put(p, Quaternion.Euler(6, turn, 0)); Frame(); if (f % 400 == 300) Shot("vr_run" + f / 400);
    }
    Console.WriteLine($"      got to stop {pilot.Next} of {Now.Sim.Route.Stops.Count}, falls {pilot.Falls}, buzzes {XRControllerWithRumble.Buzzes}"); Loop.Headset = false; Loop.Quest = false;
}
