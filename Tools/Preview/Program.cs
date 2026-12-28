using System;
using System.IO;
using System.Linq;
using Preview;
using Zurbax.Core;
using Zurbax.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using static Preview.Loop;
using Random = System.Random;

// dotnet run --project Tools/Preview -- <output folder> <scenario> ...
string dir = args.Length > 0 ? args[0] : "Tools/out"; Repo = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(Repo, "Assets"))) Repo = Path.GetDirectoryName(Repo);
Out = Path.GetFullPath(dir); Directory.CreateDirectory(Out); UnityEngine.Resources.Root = Path.Combine(Repo, "Assets/Zurbax/Resources");
if (args.Length > 1 && args[1] == "film") { Film.Make(args[2]); return 0; }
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
            foreach (string id in new[] { "vote1", "mode0,mode3", "levels,buyall", "server2", "quest1", "outfit4", "hat2", "class1", "records" })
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
        case "far0": case "far1": case "far2": Far(what[3] - '0'); break;
        case "glory": Glory(); break;
        case "lap": Demo(1, Mode.LastLap, 24, true); break;
        case "monster0": case "monster1": case "monster2": Monster(what[7] - '0'); break;
        case "hunt": for (int i = 0; i < 3; i++) Hunt(i); break;
        case "gore": Gore(); break;
        case "shop":
            for (int go = 0; go < 4 && (go == 0 || Now.Phase != Phase.Shop); go++) { Demo(0, Mode.DiveRun, 0, false); Tap('t'); Run(320, () => Now.Phase == Phase.Shop || Now.Phase == Phase.Lobby); Tap('t'); } Console.WriteLine("      " + Now.Phase + ", scrap " + Now.Sim.Scrap); Run(1.5f); Console.WriteLine($"      fade {Now.Fade:0.00}, vote {Now.VoteClock:0.0}, me {Now.Sim.Me.Head} alive {Now.Sim.Me.Alive}"); Shot("shop"); Button(true); Frame(); Button(false); Frame();
            foreach (string id in new[] { "up0", "curse1", "vote2" })
            {
                Pad p = Now.Find(id); Walk(p, 1.5f); int had = Now.Sim.Scrap; Vector3 to = U(p.Pos) - Loop.Rig.Eye.position; Turn(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector3(to.x, 0, to.z).magnitude) * Mathf.Rad2Deg); Run(0.2f); Shot("shop_" + id);
                Button(true); Frame(); Button(false); Run(0.3f); p = Now.Find(id); Console.WriteLine($"      {p.Title}: scrap {had} -> {Now.Sim.Scrap}, picked {p.On}, dots {p.Dots.Count}"); Shot("shop_" + id + "_done");
            }
            Vector3 room = new Vector3(0, 1.5f, 0.2f); Shot("shop_wall_up", room + new Vector3(-2.2f, 0.1f, 0), new Vector3(-6.8f, 1.5f, 0.2f), 60, "Messages,Wrist,Bars"); Shot("shop_wall_curse", room + new Vector3(2.2f, 0.1f, 0), new Vector3(6.8f, 1.5f, 0.2f), 60, "Messages,Wrist,Bars");
            Run(60, () => Now.Phase == Phase.Stage); Console.WriteLine("      next: " + Now.Phase + " " + Now.Sim.Map.Name + ", round " + Now.Round); Run(1.5f); Shot("shop_next"); break;
        case "ape":
            // The ape from every side, arms out like in the drawing it was made from.
            Boot(null); Run(0.5f); var stand = new System.Numerics.Vector3(-16.5f, 1.3f, 1.5f);
            var one = new Ape { Id = 90, Name = "MODEL", IsDummy = true, Fur = 5, Head = stand, Look = -System.Numerics.Vector3.UnitZ, Alive = true, Hp = 100 }; var view = new ApeView(one);
            void Pose(System.Numerics.Vector3 l, System.Numerics.Vector3 r) { one.HandL = stand + l; one.HandR = stand + r; for (int i = 0; i < 40; i++) view.Tick(Loop.Rig, Now.Sim, Loop.Field<Fx>("_fx"), 1 / 72f, true); }
            // Facing the camera, so its left is at +X.
            Pose(new(0.95f, -0.2f, 0), new(-0.95f, -0.2f, 0)); Vector3 belly = U(stand) + new Vector3(0, -0.2f, 0);
            Shot("ape_front", belly + new Vector3(0, 0.1f, -2.0f), belly, 52, "Messages,Wrist,Bars"); Shot("ape_side", belly + new Vector3(-1.2f, 0.25f, -1.5f), belly, 50, "Messages,Wrist,Bars"); Shot("ape_back", belly + new Vector3(0.7f, 0.3f, 1.8f), belly, 50, "Messages,Wrist,Bars");
            Pose(new(0.42f, -0.62f, -0.3f), new(-0.42f, -0.62f, -0.3f)); Shot("ape_walk", belly + new Vector3(-0.5f, 0.1f, -1.5f), belly, 50, "Messages,Wrist,Bars"); Shot("ape_face", U(stand) + new Vector3(0.05f, 0, -0.75f), U(stand), 45, "Messages,Wrist,Bars");
            one.Soak = 0.7f; one.StretchBody = 0.14f; one.StretchHead = 0.1f; one.LeftArm = false; Pose(new(0.42f, -0.62f, -0.3f), new(-0.62f, -0.2f, -0.3f)); Shot("ape_torn", belly + new Vector3(0.4f, 0.1f, -1.5f), belly, 50, "Messages,Wrist,Bars"); view.Free();
            // Your own body, looking down at it.
            Click(); Look(Loop.Rig.Eye.position + new Vector3(0, -1, 0.9f)); Run(0.4f); Shot("ape_you");
            Shot("ape_hands", Loop.Rig.Eye.position + new Vector3(0, 0.05f, 0.1f), Loop.Rig.Eye.position + new Vector3(0.12f, -0.55f, 0.5f), 60, "Messages,Wrist,Bars");
            Console.WriteLine($"      triangles: {ApeParts.ByBone.Sum(p => (p.Fur.Tris.Count + p.Rest.Tris.Count) / 3)}, blood {ApeParts.ByBone.Sum(p => p.Soak.Tris.Count / 3)}, dressed {ApeParts.Body(0xFFFFFF, 7).T.Sum(t => t.Length) / 3}");
            break;
        case "mouth":
            // One face, from shut to shouting, "ah" on top and "oo" below.
            Boot(null); Run(0.5f);
            { var crowd = Rack(10, i => new Ape { Fur = 5, Talk = i % 5 / 4f, TalkRound = i / 5, Hat = 0 }, i => new System.Numerics.Vector3(-15.1f - i % 5 * 0.46f, 1.75f - i / 5 * 0.46f, 1.5f), out _); Shot("mouth", new Vector3(-16.02f, 1.52f, -0.15f), new Vector3(-16.02f, 1.5f, 1.5f), 36, "Messages,Wrist,Bars"); }
            break;
        case "clothes":
            Boot(null); Run(0.5f);
            {
                Rack(9, i => new Ape { Fur = new[] { 5, 1, 2, 3, 4, 5, 6, 0, 7 }[i], Outfit = i, Hat = i == 0 ? 0 : i + 3 }, i => new System.Numerics.Vector3(-13.2f - i * 0.95f, 1.2f, 1.5f), out ApeView[] v);
                var c = new Vector3(-17.0f, 1.15f, 1.5f); Shot("clothes_front", c + new Vector3(0, 0.15f, -5.2f), c, 62, "Messages,Wrist,Bars"); Shot("clothes_back", c + new Vector3(0, 0.2f, 5.2f), c, 62, "Messages,Wrist,Bars");
                Shot("clothes_near", new Vector3(-14.6f, 1.2f, -0.5f), new Vector3(-14.6f, 1.1f, 1.5f), 60, "Messages,Wrist,Bars"); Shot("clothes_near2", new Vector3(-17.0f, 1.2f, -0.5f), new Vector3(-17.0f, 1.1f, 1.5f), 60, "Messages,Wrist,Bars"); Shot("clothes_near3", new Vector3(-19.8f, 1.2f, -0.5f), new Vector3(-19.8f, 1.1f, 1.5f), 60, "Messages,Wrist,Bars");
                // Torn, and bleeding through the cloth.
                int[] torn = { 3, 5, 7 }; for (int k = 0; k < 3; k++) { Ape a = v[torn[k]].Ape; a.Soak = 0.7f; a.Hp = 20; if (k == 0) { a.StretchBody = 0.16f; a.StretchHead = 0.08f; } if (k == 1) a.LeftArm = false; if (k == 2) a.StretchR = 0.12f; for (int i = 0; i < 20; i++) v[torn[k]].Tick(Loop.Rig, Now.Sim, Loop.Field<Fx>("_fx"), 1 / 72f, true); }
                Shot("clothes_torn", new Vector3(-17.95f, 1.25f, -1.4f), new Vector3(-17.95f, 1.05f, 1.5f), 70, "Messages,Wrist,Bars");
            }
            break;
        case "names":
            Boot(null); Run(1.2f); Now.Press("tab2"); foreach (char c in "BANANAMAN") { Now.Type(c); Run(0.05f); } Now.Me.Outfit = Now.Sim.Me.Outfit = 3; Now.Me.Hat = Now.Sim.Me.Hat = 9;
            {
                Pad k = Now.Find("keys"); Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(-0.9f, 0, -7.1f), 180); Click(); Turn(196, 6); Microphone.Talking = true; Run(0.42f); Shot("names_mirror");
                Shot("names_keys", U(k.Pos) + new Vector3(0, 0.1f, 1.5f), U(k.Pos), 66, "Messages,Wrist,Bars"); Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(0, 0, -7.7f), 180); Turn(180, 4);
                for (int i = 0; i < 3; i++) { Run(0.13f); Shot("names_talk" + i); } Console.WriteLine($"      mouth {Now.Sim.Me.Talk:0.00}, name {Now.Me.Name}, note \"{Now.MicNote}\""); Microphone.Talking = false; Run(1); Console.WriteLine($"      quiet again: {Now.Sim.Me.Talk:0.00}");
                Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(0, 0, -3f), 0); Turn(0, 2); Run(1.5f); Shot("names_lobby"); Shot("names_wall", new Vector3(6.2f, 1.6f, -4.4f), new Vector3(6.2f, 1.5f, -9), 80, "Messages,Wrist,Bars"); Shot("names_left", new Vector3(-5.6f, 1.6f, -4.4f), new Vector3(-5.6f, 1.5f, -9), 80, "Messages,Wrist,Bars");
            }
            break;
        case "computer":
            // The computer in the lobby, page by page, then the owner menu in the lobby and in a stage.
            Boot(null); Run(1.2f);
            {
                Pad pc = Now.Find("pc"); Vector3 c = U(pc.Pos); void Page(string n) { Run(0.4f); Shot("pc_" + n, new Vector3(c.x + 0.2f, 0.95f, c.z + 1.75f), new Vector3(c.x + 0.2f, 0.92f, c.z), 74, "Messages,Wrist,Bars"); }
                Shot("pc_room", new Vector3(6.4f, 1.5f, -4.6f), new Vector3(3.6f, 0.9f, -9), 72, "Messages,Wrist,Bars");
                foreach (char k in "MO7") Now.Type(k); Page("server"); Now.Press("tab1"); Now.Press("fur17"); Page("color"); Now.Press("tab2"); foreach (char k in "BANANAMAN") Now.Type(k); Page("name"); Now.Press("tab3"); Page("settings");
                Shot("pc_side", new Vector3(1.9f, 1.2f, -7.6f), new Vector3(3.0f, 1.0f, -8.8f), 66, "Messages,Wrist,Bars");
                Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(3.95f, 0, -6.6f), 180); Click(); Turn(180, -8); Run(0.5f); Shot("pc_eyes"); Turn(180, 20); Run(0.3f); Shot("pc_hands");
                // Typed with real clicks on the keys.
                Now.Press("tab0"); while (Now.Find("pc").Foot != "_") Now.Type('<'); foreach (char k in "GGWP>") { Look(U(Now.Find("keys").KeySpot(k))); Run(0.1f); Button(true); Frame(); Button(false); Run(0.12f); } Run(1); Console.WriteLine($"      typed my way to {Now.Server.Name}, {Now.Sim.Apes.Count(a => !a.IsDummy)} ape, mode {Now.Mode}"); Shot("pc_private");
                Now.Owner = new OwnerLock(OwnerLock.Make("BANANA-42", new byte[16], 1000)); Now.Press("button"); Page("owner"); foreach (char k in "BANANA-41>") Now.Type(k); Run(3, () => Now.Owner.Wrong); Page("wrong"); foreach (char k in "BANANA-42>") Now.Type(k); Run(3, () => Now.Owner.Open); Page("open");
                Now.Press("tab0"); Now.Press("random"); Run(1.2f); Console.WriteLine($"      now in {Now.Server.Name} with {Now.Sim.Apes.Count(a => !a.IsDummy)}"); Click(); Turn(20, 0); Run(0.3f); Tap('m'); Run(0.4f); Shot("own_me"); Now.Press("ownp1"); Now.Press("own2"); Run(0.3f); Shot("own_apes"); Now.Press("own5"); Run(0.6f); Now.Press("ownx"); Run(0.2f); Shot("own_brought");
                Demo(0, Mode.DiveRun, 3, false); Now.Owner = new OwnerLock(); Now.Owner.Unlock(); Tap('m'); Run(0.3f); Now.Press("ownp3"); Run(0.3f); Shot("own_foes"); Now.Press("own6"); Now.Press("own11"); Now.Press("ownx"); Run(1.0f); Shot("own_spawned"); Now.ToggleOwner(); Now.Press("ownp0"); Now.Press("own0"); Now.Press("own2"); Now.Press("ownp2"); Run(0.3f); Shot("own_world"); Now.Press("own4"); Run(1); Console.WriteLine($"      helped {Now.Helped}, over {Now.Sim.Over}");
            }
            break;
        case "online":
            // Three real games in one room, over a connection that only exists in memory: the boards, then a monster that is somebody else.
            Boot(null); Run(0.5f);
            {
                var net = new FakeNet { Loss = 0 }; var idle = new PlayerInput { Pose = new ApeInput { Left = new System.Numerics.Vector3(-0.28f, -0.26f, 0.22f), Right = new System.Numerics.Vector3(0.28f, -0.1f, 0.3f), Look = M.Forward }, Aim = M.Forward };
                var them = new[] { "KIKI", "MOSS", "OTTO" }.Select((n, i) => { var me = new Profile { Name = n, Fur = 3 + i * 4, Hat = 2 + i, Outfit = 1 + i }; me.AddScrap(Profile.TotalFor(40)); me.BuyXp(Profile.TotalFor(40)); me.Monster = (int)(i == 0 ? Foe.Corrupt : Foe.Cubey); return new Game(me, 5, (uint)(i + 4)); }).ToArray();
                bool Step() { net.Time += Dt; foreach (Game g in them) { g.Sim.Me.Talk = g == them[0] ? 0.8f : 0; g.Step(idle, Dt); } return false; }
                void Board(string n, string id, float back) { Pad p = Now.Find(id); Shot("online_" + n, U(p.Pos) + U(p.Normal) * back, U(p.Pos), 66, "Messages,Wrist,Bars"); }
                Now.Connect(net.Add("SAM")); foreach (Game g in them) g.Connect(net.Add("x")); them[2].Press("open"); Run(9, Step); Board("servers", "server2", 2.3f);
                Now.Press("open"); Run(1, Step); for (int i = 0; i < 2; i++) { them[i].Net.Enter(Now.Net.Room); Run(1, Step); } Run(9, Step); Board("servers_in", "server2", 2.3f); Click();
                for (int i = 0; i < 2; i++) them[i].Sim.Place(them[i].Sim.Me, new System.Numerics.Vector3(i * 1.4f - 0.7f, 0, 1f), 180); Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(0, 0, -1.4f), 0); Turn(0, -4); Run(1f, Step); Shot("online_lobby");
                Pad pc = Now.Find("pc"); foreach (int t in new[] { 4, 3, 0 }) { Now.Press("tab" + t); Run(0.4f, Step); Shot("online_pc" + t, U(pc.Pos) + new Vector3(0.2f, 0.05f, 1.75f), U(pc.Pos) + new Vector3(0.2f, 0, 0), 74, "Messages,Wrist,Bars"); }
                for (int k = 0; k < 8 && !(Now.Phase == Phase.Stage && Now.Sim.Boss.Net == them[0].Net.Me); k++) { if (Now.Phase == Phase.Stage) { Now.GoLobby(); foreach (Game g in them) g.GoLobby(); Run(2, Step); } Now.Press("mode4"); Now.Press("vote1"); for (int w = 0; w < 40 && Now.Phase != Phase.Stage; w++) Run(1, Step); }
                Console.WriteLine($"      the monster is {Now.Sim.Boss.Name}, apes {Now.Sim.Apes.Count}"); Run(14, Step); Sim his = them[0].Sim; System.Numerics.Vector3 at = Now.Sim.Me.Head; Now.Sim.Me.Safe = 9;
                System.Numerics.Vector3 way = M.Forward;
                // Somewhere with a floor and nothing in between.
                for (int i = 0; i < 16; i++) { var w = M.Rotate(M.Yaw(i * 22.5f), M.Forward); var to = at + w * 2.6f; float f = Now.Sim.FloorUnder(to); if (Math.Abs(f - Now.Sim.FloorUnder(at)) > 0.1f || Now.Sim.World.SphereCast(at, at + w * 4f, 0.5f, out _)) continue; way = w; at.Y = f + 1.6f; break; } his.Place(his.Me, at + way * 2.6f + M.Down * 1.6f, M.YawOf(-way)); Run(0.5f, Step); Look(U(at + way * 2f)); Run(0.4f, Step); Shot("online_monster");
            }
            break;
        case "icons":
            // The pictures on the wardrobe boards. node Tools/Preview/shot.js <folder> 512 512, then python3 Tools/Art/pixel.py <out> 96 96 20 <pictures>.
            Boot(null); Run(0.2f);
            foreach (bool hat in new[] { true, false })
                for (int i = 0; i < (hat ? Looks.Hats.Length : Looks.Outfits.Length); i++)
                {
                    var at = new System.Numerics.Vector3(-16, 3, 2); Rack(1, _ => new Ape { Fur = hat ? 5 : 6, Hat = hat ? i : 0, Outfit = hat ? 0 : i }, _ => at, out ApeView[] v); Only = v[0].Root;
                    if (hat) Shot("hat_" + Looks.Hats[i].Id, U(at) + new Vector3(0.62f, 0.2f, -1.25f), U(at) + new Vector3(0, i == 0 ? 0.02f : i == 5 ? 0.2f : i == 1 || i == 2 || i == 4 || i == 11 ? 0.15f : 0.09f, 0), i == 0 ? 17 : i == 5 ? 31 : i == 1 || i == 2 || i == 4 || i == 11 ? 27 : 23);
                    else Shot("outfit_" + Looks.Outfits[i].Id, U(at) + new Vector3(i == 6 ? 1.0f : 0.55f, 0.1f, i == 6 ? 1.0f : -1.3f), U(at) + new Vector3(0, -0.2f, 0), 33);
                    Only = null; v[0].Free();
                }
            break;
        case "foes":
            // All of them in two rows, then each one calm, about to strike and dazed.
            Boot(null); Run(0.2f);
            {
                var o = new System.Numerics.Vector3(-16, 4, 2); float[] at = { -8.6f, -5.1f, -1.9f, 1.9f, 5f, 8.4f }; Vector3 front = U(o) + new Vector3(0, 0.3f, -13);
                FoeView v = Foes(Enumerable.Range(0, 12).Select(i => (new System.Numerics.Vector3(o.X - at[i % 6], o.Y + (i < 6 ? 2.6f : -1.7f), o.Z), (Foe)i, i == (int)Foe.Lootie ? FoeState.Strike : FoeState.Drift, 0f)), front); Rack(1, _ => new Ape { Fur = 5 }, _ => o + new System.Numerics.Vector3(0, 0.55f, 0), out ApeView[] ape); Shot("group", front, U(o), 50, "Messages,Wrist,Bars"); ape[0].Free(); v.Clear(); Frame();
                // Knocked out on the floor, next to an ape.
                var on = Now.Sim.Me.Head; on.Y = Now.Sim.FloorUnder(on); Vector3 from = U(on) + new Vector3(0, 1.5f, -8.5f); v = Foes(new[] { (on + new System.Numerics.Vector3(-3.6f, 1.25f, 0), Foe.Marsh, FoeState.Rest, 5f), (on + M.Up * 1.25f, Foe.Corrupt, FoeState.Rest, 5f), (on + new System.Numerics.Vector3(3.4f, 1.25f, 0), Foe.Disc, FoeState.Rest, 5f) }, from);
                Rack(1, _ => new Ape { Fur = 5 }, _ => on + new System.Numerics.Vector3(1.9f, 0.8f, -0.8f), out ape); Shot("down", from, U(on) + Vector3.up * 1.6f, 56, "Messages,Wrist,Bars"); ape[0].Free(); v.Clear(); Frame(); if (Environment.GetEnvironmentVariable("FROM") == "down") break;
                for (int k = int.TryParse(Environment.GetEnvironmentVariable("FROM"), out int first) ? first : 0; k < 12; k++) for (int s = 0; s < 3; s++)
                {
                    Vector3 eye = U(o) + new Vector3(s == 1 ? 1.3f : s == 2 ? -1.6f : 0, 0.4f, -2.9f); v = Foes(new[] { (o, (Foe)k, s == 1 ? k == 2 ? FoeState.Hold : k >= 6 ? FoeState.Strike : FoeState.Warn : FoeState.Drift, s == 2 ? 5f : 0) }, eye); Shot(((Foe)k).ToString().ToLower() + "_" + s, eye, U(o) + Vector3.up * (k == 4 ? 0.2f : k == 5 ? 0.1f : 0), 42, "Messages,Wrist,Bars"); v.Clear(); Frame();
                }
            }
            break;
        case "worm":
            // Shreddy on a real stage: how big it is, how it swims, and both of its attacks.
            {
                Enemy e = Meet(0, Foe.Shreddy); e.Next = 999; int k = 0; Vector3 Side(float r, float up, float yaw) => Loop.Rig.Eye.position + Quaternion.Euler(0, yaw, 0) * new Vector3(0, up, -r);
                for (int i = 0; i < 6; i++) { for (int f = 0; f < 72 * 1.3f; f++) { Now.Sim.Me.Hp = 100; Frame(); } Shot("worm_swim" + k, Side(15, 6, 160), Loop.Rig.Eye.position, 60, "Messages,Wrist,Bars,Tag"); if (i % 2 == 1) { Look(U(e.Pos)); Shot("worm_eye" + k); } k++; }
                foreach (int trick in new[] { 0, 1 })
                {
                    for (int f = 0; f < 72 * 9 && (e.Pos - Now.Sim.Me.Head).Length() > 10; f++) { Now.Sim.Me.Hp = 100; e.Next = 9; Frame(); } e.Next = 0; e.Trick = trick; e.Shots = 0; e.Go(FoeState.Warn); int n = 0; for (int f = 0; f < 72 * 4 && n < 6; f++) { Now.Sim.Me.Hp = 100; Look(U(e.Pos)); if (trick == 1 ? e.State == FoeState.Warn && e.Shots == 2 && f % 24 == 0 || e.State == FoeState.Strike && f % 12 == 0 : (e.State == FoeState.Warn && e.T > 0.6f && f % 20 == 0 || e.State == FoeState.Strike && f % 6 == 0 || e.State == FoeState.Hold && f % 14 == 0)) { Shot($"worm_{(trick == 0 ? "grab" : "lunge")}{n}"); if (n % 2 == 1) Shot($"worm_{(trick == 0 ? "grab" : "lunge")}_out{n}", Side(9, 2, 100), Loop.Rig.Eye.position, 60, "Messages,Wrist,Bars,Tag"); n++; } }
                    for (int f = 0; f < 72 * 5; f++) { Now.Sim.Me.Hp = 100; Frame(); if (Now.Sim.Me.HeldBy >= 0) Now.Sim.StunFoe(0); } e.Stun = 0;
                }
            }
            break;
        case "bombs":
            // Everything Bomby does.
            foreach (var (trick, name) in new[] { (Sim.Throws, "throw"), (Sim.Rolls, "roll"), (Sim.Drops, "drop") })
            {
                Enemy e = Meet(2, Foe.Bomby); e.Trick = trick; e.Next = 0; int n = 0; for (int f = 0; f < 72 * 5 && n < 5; f++) { Now.Sim.Me.Hp = 100; Look(U(e.Here ? e.Pos : Now.Sim.Me.Head + System.Numerics.Vector3.UnitZ)); if (f > 60 && f % 22 == 0) { Shot("bomby_" + name + n); n++; } }
            }
            break;
        case "tricks":
            // What each of the others can do to you, seen with your own eyes.
            foreach (var (kind, stage, every, look, at) in new[] { (Foe.Cubey, 0, 16, true, 0.4f), (Foe.Toasty, 0, 30, true, 0.4f), (Foe.Lootie, 1, 20, true, 0f), (Foe.Magno, 2, 40, true, 0.6f), (Foe.Ticky, 2, 38, true, 0.3f), (Foe.Bulby, 1, 34, true, 0.6f), (Foe.Boxy, 1, 40, false, 0f) })
            {
                if (Environment.GetEnvironmentVariable("ONLY") is string only && only != "" && !only.Contains(kind.ToString())) continue;
                Enemy e = Meet(stage, kind); e.Next = 0; int n = 0; Ape me = Now.Sim.Me; System.Numerics.Vector3 ahead = me.Head + System.Numerics.Vector3.UnitZ * 3.4f; if (kind == Foe.Lootie || kind == Foe.Boxy) { ahead.Y = me.Head.Y - (kind == Foe.Boxy ? 0.1f : 0.25f); e.Pos = e.Spot = ahead; } if (kind == Foe.Lootie) Shot("lootie_hides", Loop.Rig.Eye.position, U(ahead), 60);
                if (kind == Foe.Lootie) { e.Go(FoeState.Warn); } for (int f = 0; f < 72 * 8 && n < 6; f++) { me.Hp = 100; Vector3 to = U(e.Pos) - Loop.Rig.Eye.position; Look(look || f % (every * 2) > every ? U(e.Pos) + Vector3.up * at : Loop.Rig.Eye.position - to); if ((e.State != FoeState.Drift || kind == Foe.Boxy && f % (every * 2) == every * 2 - 1 || Now.Sim.Blind > 0) && f % every == every - 1) { Shot(kind.ToString().ToLower() + "_" + n); n++; } }
            }
            break;
        case "dark":
            // The secret. Corrupt shows up, the lights go, and you have a torch.
            foreach (int stage in new[] { 0, 1 })
            {
                Enemy e = Meet(stage, Foe.Corrupt); e.Next = 999; void Hold(float t, float away, float yaw) { for (int f = 0; f < 72 * t; f++) { Now.Sim.Me.Hp = 100; System.Numerics.Vector3 h = Now.Sim.Me.Head; Vector3 o = Quaternion.Euler(0, yaw, 0) * Vector3.forward * away; e.Pos = h + new System.Numerics.Vector3(o.x, 0.3f, o.z); e.Vel = default; Frame(); } }
                Hold(1.5f, 5, 0); Look(U(e.Pos)); Shot($"dark{stage}_before"); Hold(3.9f, 5, 0); Console.WriteLine($"      dark {Now.Sim.Dark:0.00}, torch {Now.Sim.Torch}"); Look(U(e.Pos)); Hold(0.3f, 5, 0); Shot($"dark{stage}_corrupt"); Look(U(e.Pos) + new Vector3(-5, -2, 0)); Hold(0.3f, 5, 0); Shot($"dark{stage}_aside"); Hold(0.5f, 9, 150); Look(Loop.Rig.Eye.position + new Vector3(0, -0.15f, 1)); Hold(0.3f, 9, 150); Shot($"dark{stage}_alone");
                Shot($"dark{stage}_torch", Loop.Rig.Eye.position + new Vector3(1.2f, 0.4f, 1.2f), Loop.Rig.Eye.position - Vector3.up * 0.3f, 60, "Messages,Wrist,Bars,Tag");
            }
            break;
        case "foeicons":
            // The pictures on the curse boards. node Tools/Preview/shot.js <folder> 512 512, then python3 Tools/Art/pixel.py <out> 96 96 20 <pictures>.
            Boot(null); Run(0.2f);
            for (int k = 0; k < 12; k++) { var o = new System.Numerics.Vector3(-16, 6, 2); Vector3 eye = U(o) + new Vector3(0, 0.1f, -3); FoeView v = Foes(new[] { (o, (Foe)k, FoeState.Drift, 0f) }, eye); Only = v.Root; Shot("foe_" + Sim.FoeNames[k].ToLower(), eye, U(o) + Vector3.up * (k == 4 ? 0.2f : k == 5 ? 0.12f : k == 2 ? -0.16f : 0), k == 5 ? 47 : k == 2 ? 38 : k == 4 || k == 0 ? 34 : 29); Only = null; v.Clear(); Frame(); }
            break;
        case "posters":
            // The pictures on the vote wall. node Tools/Preview/shot.js <folder> 1024 800, then python3 Tools/Art/pixel.py <out> 256 200 160 <pictures>.
            foreach (var (k, name, eye, at, fov, roll, me, look, fur, hat, outfit, foe, foeAt, size) in new[]
            {
                (0, "map_skies", new Vector3(-3.2f, 4.4f, 11), new Vector3(1.5f, 4.6f, 30), 58f, -5f, new System.Numerics.Vector3(-0.72f, 4.85f, 14.4f), new System.Numerics.Vector3(-0.75f, -0.15f, -1), 5, 2, 6, Foe.Marsh, new Vector3(4.4f, 3.4f, 19), 1.7f),
                (1, "map_rust", new Vector3(0.6f, -13.6f, 93), new Vector3(0, -14.2f, 113), 60f, 5f, new System.Numerics.Vector3(1.45f, -13.35f, 95.6f), new System.Numerics.Vector3(-0.35f, 0, -1), 4, 1, 3, Foe.Corrupt, new Vector3(-1.0f, -13.5f, 101), 2.7f),
                (2, "map_burn", new Vector3(-1, 2.6f, 48), new Vector3(1, 2.6f, 80), 56f, -4f, new System.Numerics.Vector3(0.45f, 3.0f, 51.2f), new System.Numerics.Vector3(-0.5f, -0.1f, -1), 2, 6, 5, Foe.Disc, new Vector3(-2.2f, 2.5f, 54), 1.7f)
            })
            {
                Enter(k, Mode.DiveRun); foreach (Enemy e in Now.Sim.Enemies) e.Gone = true; foreach (Ape b in Now.Sim.Apes) if (b != Now.Sim.Me) b.Head = new System.Numerics.Vector3(0, -90, 0);
                Ape a = Rack(1, _ => new Ape { Fur = fur, Hat = hat, Outfit = outfit }, _ => me, out ApeView[] v)[0]; System.Numerics.Vector3 f = System.Numerics.Vector3.Normalize(look), side = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(System.Numerics.Vector3.UnitY, f));
                // Diving at you with both arms out.
                a.Look = f; a.Vel = f * 9; a.HandL = me - side * 0.62f + f * 0.42f + new System.Numerics.Vector3(0, 0.12f, 0); a.HandR = me + side * 0.66f + f * 0.3f + new System.Numerics.Vector3(0, -0.3f, 0); for (int i = 0; i < 90; i++) v[0].Tick(Loop.Rig, Now.Sim, Loop.Field<Fx>("_fx"), 1 / 72f, true);
FoeView o = Foes(new[] { (new System.Numerics.Vector3(foeAt.x, foeAt.y, foeAt.z), foe, FoeState.Warn, 0f) }, eye, size / 2.4f);
                Shot(name, eye, at, fov, "Messages,Wrist,Bars,Letters,Tag", roll); o.Clear(); v[0].Free();
            }
            break;
        case "site":
            // Apes for the website, one at a time with nothing behind them: nine dressed ones, the four rare furs, and two in the air.
            Boot(null); Run(0.5f);
            for (int k = 0; k < 15; k++)
            {
                var at = new System.Numerics.Vector3(-16.5f, 4.2f, 1.5f); bool air = k > 12;
                Ape a = Rack(1, _ => new Ape { Fur = k > 12 ? 5 : k > 8 ? k + 12 : new[] { 5, 1, 2, 3, 4, 5, 6, 0, 7 }[k], Outfit = k < 9 ? k : 0, Hat = k == 0 || k > 8 ? 0 : k + 3 }, _ => at, out ApeView[] v)[0];
                if (air) { a.Look = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(k == 13 ? 0.45f : -0.5f, -0.25f, -1)); a.Vel = a.Look * 9; a.HandL = at + new System.Numerics.Vector3(0.66f, k == 13 ? 0.35f : -0.1f, -0.35f); a.HandR = at + new System.Numerics.Vector3(-0.66f, k == 13 ? -0.15f : 0.4f, -0.35f); }
                else { a.HandL = at + new System.Numerics.Vector3(0.44f, -0.58f, -0.22f); a.HandR = at + new System.Numerics.Vector3(-0.44f, k % 2 == 0 ? -0.58f : 0.32f, -0.3f); }
                for (int i = 0; i < 90; i++) v[0].Tick(Loop.Rig, Now.Sim, Loop.Field<Fx>("_fx"), 1 / 72f, true);
                var c = U(at) + new Vector3(0, air ? -0.1f : -0.24f, 0); Only = v[0].Root; Shot($"ape{k:00}", c + new Vector3(air ? 0 : 0.35f, 0.25f, -2.1f), c, 46); Only = null; v[0].Free(); Frame();
            }
            break;
        case "cost":
            // What a frame costs in every mode, without the pictures. Run it on Mono too: that is what Unity's editor uses.
            foreach (var (n, stage, mode) in new[] { ("lobby", 0, Mode.DiveRun), ("dive skies", 0, Mode.DiveRun), ("dive rust", 1, Mode.DiveRun), ("lap burn", 2, Mode.LastLap), ("hunt rust", 1, Mode.Hunt), ("monster skies", 0, Mode.Monster) })
            {
                if (n == "lobby") { Boot(null); Run(1); } else { Enter(stage, mode); Tap('t'); }
                Run(1.5f); Loop.Cost(n, 5);
            }
            break;
        case "slow":
            // Plays a few rounds and prints every frame that took too long.
            Loop.Slow = 4; Boot(null); Console.WriteLine("SLOW up"); Run(40); Enter(0, Mode.DiveRun); Console.WriteLine("SLOW in " + Now.Sim.Map.Name); Tap('t'); Run(25); Tap('t'); Enter(1, Mode.Hunt); Console.WriteLine("SLOW in " + Now.Sim.Map.Name); Tap('t'); Run(25); Loop.Slow = 1e9; break;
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
        case "long": for (int i = 0; i < 6; i++) { Demo(i % 3, (Mode)(i % 5), 60, false); Console.WriteLine($"      {(Mode)(i % 5)}: {Now.Phase}, apes {Now.Sim.Apes.Count}"); } break;
        default: throw new Exception("no scenario called " + what);
    }
}

/// <summary>A real stage with you standing at its start and only this one enemy.</summary>
static Enemy Meet(int stage, Foe kind) { Enter(stage, Mode.DiveRun); Click(); Run(4, () => Now.Sim.Countdown <= 0); Now.Sim.Enemies.Clear(); foreach (Ape b in Now.Sim.Apes) if (b != Now.Sim.Me) b.Out = true; for (int i = 0; i < Now.Sim.Taken.Length; i++) if (Now.Sim.Map.Spots[i].Kind == SpotKind.Scrap) Now.Sim.Taken[i] = true; Enemy e = Now.Sim.AddFoe(kind); Now.Sim.Me.Safe = 0; return e; }

/// <summary>Enemies that belong to nobody, standing still for a picture.</summary>
static FoeView Foes(System.Collections.Generic.IEnumerable<(System.Numerics.Vector3 At, Foe Kind, FoeState State, float Stun)> who, Vector3 eye, float size = 0)
{
    var s = new Sim(Now.Sim.Map, Mode.DiveRun, new Mods(), 1, true); foreach (var w in who) { s.Enemies.Add(new Enemy { Kind = w.Kind, Pos = w.At, State = w.State, Stun = w.Stun, Size = size > 0 ? size : Sim.SizeOf(w.Kind), Aim = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(eye.x, eye.y, eye.z) - w.At), T = 0.5f }); Enemy n = s.Enemies[^1]; if (w.Kind == Foe.Shreddy) { n.Rings = new System.Numerics.Vector3[Sim.WormRings]; for (int i = 0; i < Sim.WormRings; i++) n.Rings[i] = w.At + new System.Numerics.Vector3(0.5f * MathF.Sin(i * 0.3f), -i * 0.25f, i * 0.33f); } }
    var v = new FoeView(); for (int i = 0; i < 60; i++) v.Tick(s, eye, Loop.Field<Fx>("_fx"), 1 / 72f, true); Loop.Field<Fx>("_fx").Clear(); return v;
}

/// <summary>A row of apes that belong to nobody, standing still for a picture.</summary>
static Ape[] Rack(int n, Func<int, Ape> make, Func<int, System.Numerics.Vector3> where, out ApeView[] views)
{
    var l = new Ape[n]; views = new ApeView[n];
    for (int i = 0; i < n; i++)
    {
        Ape a = l[i] = make(i); a.Id = 90 + i; if (a.Name == "APE") { a.Name = "MODEL"; a.IsDummy = true; } a.Head = where(i); a.Look = -System.Numerics.Vector3.UnitZ; a.HandL = a.Head + new System.Numerics.Vector3(0.34f, -0.6f, -0.24f); a.HandR = a.Head + new System.Numerics.Vector3(-0.34f, -0.6f, -0.24f);
        views[i] = new ApeView(a); for (int k = 0; k < 40; k++) views[i].Tick(Loop.Rig, Now.Sim, Loop.Field<Fx>("_fx"), 1 / 72f, true);
    }
    return l;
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

/// <summary>The far half of a stage, section by section, from behind and above its first stop, and a gold skull up close.</summary>
static void Far(int k)
{
    const string hide = "Messages,Wrist,Bars,Aim"; Enter(k, Mode.DiveRun); Run(0.4f); MapDef m = Now.Sim.Map;
    for (int c = 9; c < 16; c++)
    {
        int i = m.PathChunk.IndexOf(c), j = m.PathChunk.LastIndexOf(c); Vector3 a = U(m.Path[i]), b = U(m.Path[j]), d = (b - a).normalized; d.y = 0;
        bool inside = k == 1 && c != 14; Vector3 from = inside ? a + d * 1.0f + Vector3.up * (c == 12 ? 12f : 3.2f) : a - d * 9 + Vector3.up * 9f + new Vector3(d.z, 0, -d.x) * 7; Shot("far" + k + "_" + c, from, Vector3.Lerp(a, b, inside ? 0.7f : 0.45f), 78, hide);
    }
    foreach (Spot s in m.Spots) if (s.Kind == SpotKind.Skull && s.Variant == 2) { Vector3 to = U(s.Pos), way = to - U(m.SkullWays[2][m.SkullWays[2].Length - 1]); way.y = 0; Shot("far" + k + "_skull", to - (way.magnitude > 0.3f ? way.normalized : Vector3.forward) * 1.9f + Vector3.up * 0.7f, to, 62, hide); }
}

/// <summary>What the grind gets you: rare furs, stars, ranks, the mask, golden arms and the boards that keep count.</summary>
static void Glory()
{
    const string hide = "Messages,Wrist,Bars"; Boot(null); Run(0.3f); Profile p = Now.Me; var at = new System.Numerics.Vector3(-16, 3, 2);
    Ape Show(int i) => new Ape { Name = new[] { "goldie", "ICE KING", "boo", "taste it" }[i], Fur = Looks.Common + i, Hat = i == 1 ? Looks.SkullHat : 0, Level = 30 - i * 5, Rank = new[] { 1500, 2900, 950, 2100 }[i], Stars = i == 1 ? 5 : i == 3 ? 10 : i };
    Now.Sim.Place(Now.Sim.Me, at + new System.Numerics.Vector3(0, -1.4f, -4.6f), 0); Run(0.1f); Rack(4, Show, i => at + new System.Numerics.Vector3((i - 1.5f) * 1.15f, 0, 0), out ApeView[] v); Shot("rare", U(at) + new Vector3(0, 0.15f, -4.2f), U(at) + new Vector3(0, 0.1f, 0), 52, hide); foreach (ApeView x in v) x.Free();
    p.AddScrap(120000); p.BuyXp(Profile.TotalFor(32)); p.AddRank(1450); p.AddSkulls(0x7FF); p.BestTimes[0] = 96; for (int i = 0; i < 6; i++) p.MonsterKills[i] = 30 + i * 41; Now.GiveRare(0); Run(0.5f);
    void Wall(string id, float back, float fov = 62) { Pad q = Now.Find(id); Vector3 mid = U(q.Pos); Shot("wall_" + id, mid + U(q.Normal) * back, mid, fov, hide); }
    Wall("records", 3.6f, 52); Now.Press("top1"); Run(0.3f); Wall("records", 2.6f, 40); Wall("star", 2.6f, 66); Wall("monster3", 2.4f); Wall("hat4", 3.0f, 72); Now.Press("tab1"); Run(0.3f); Wall("fur10", 1.3f, 66); Wall("vote1", 6f);
}

/// <summary>You as the monster: the cards, the mirror, the arena from above, and the demo player at work.</summary>
static void Monster(int k)
{
    const string hide = "Messages,Wrist,Bars"; int kind = new[] { 5, 0, 2 }[k];
    var rich = new Profile(); rich.AddScrap(Profile.TotalFor(30) + 9000); rich.BuyXp(Profile.TotalFor(30)); Boot(SaveFile.Write(rich)); Run(1f); Now.Press("monster" + kind); Run(0.4f); Vector3 wall = U(Now.Find("mode2").Pos), off = U(Now.Find("mode2").Normal); Shot("cards", wall + off * 3.7f + Vector3.down * 0.25f, wall + Vector3.down * 0.35f, 60, hide);
    Vector3 glass = new Vector3(0, 1.2f, Rooms.MirrorZ); Now.Sim.Place(Now.Sim.Me, new System.Numerics.Vector3(0, 0, Rooms.MirrorZ + 1.7f), 180); Look(glass); Run(0.6f); Shot("mirror", new Vector3(0.9f, 1.5f, Rooms.MirrorZ + 2.4f), glass + new Vector3(0, 0, -1.6f), 60, hide);
    Now.Vote(0, k); Run(40, () => { if (Now.Phase == Phase.Lobby) for (int i = 0; i < Now.Sim.Apes.Count; i++) Now.Vote(i, k); return Now.Phase == Phase.Stage; });
    Console.WriteLine($"      {Now.Sim.Map.Name}, {Now.Sim.Apes.Count} apes, {Now.Sim.Machines.Count} machines, monster {(Foe)Now.Sim.Me.Monster}");
    Run(1f); Shot("gate"); Shot("above", new Vector3(16, 30, -30), new Vector3(0, 0, 0), 60, hide); Run(5f); Machine m = Now.Sim.Machines[0]; Vector3 at = U(m.Pos), front = U(m.Front) - at; Run(20, () => m.Crew > 0); Shot("machine", at + front * 3.2f + new Vector3(1.6f, 2f, 0), at + Vector3.up, 60, hide);
    Tap('t'); int shots = 0;
    for (int f = 0; f < 72 * 120 && shots < 7 && Now.Phase == Phase.Stage; f++)
    {
        Frame(); int was = shots;
        foreach (Ev e in Now.Events.ToArray())
        {
            if (was != shots) break;
            if (e.Kind == EvKind.Power && shots < 5) { Run(kind == 2 ? 1.0f : 0.25f); Shot($"power{shots++}"); }
            else if (e.Kind == EvKind.RipHalf || e.Kind == EvKind.RipHead || e.Kind == EvKind.Death && e.Ape > 0) { Run(0.1f); Shot($"kill{shots++}"); }
            else if (e.Kind == EvKind.LastApe) { Run(0.3f); Shot($"last{shots++}"); }
        }
    }
    Run(120, () => Now.Phase != Phase.Stage); Run(1.5f); Console.WriteLine("      " + Now.Banner.Replace("\n", " / ")); Shot("end");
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
