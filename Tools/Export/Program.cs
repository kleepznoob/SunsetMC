using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using RipDive.Core;

// dotnet run --project Tools/Export -- json <folder>   meshes, maps and boards for the browser preview
// dotnet run --project Tools/Export -- obj  <folder>   the ape as OBJ files you can open in Blender
static class Program
{
    static int Main(string[] a)
    {
        if (a.Length < 2) { Console.WriteLine("usage: json|obj <folder>"); return 1; }
        Directory.CreateDirectory(a[1]);
        if (a[0] == "obj") Obj(a[1]); else Json(a[1]);
        return 0;
    }

    static string B64(IEnumerable<float> f) { var x = f.ToArray(); var b = new byte[x.Length * 4]; Buffer.BlockCopy(x, 0, b, 0, b.Length); return Convert.ToBase64String(b); }
    static object Pack(MeshData m)
    {
        var t = m.Tris.ToArray(); var b = new byte[t.Length * 4]; Buffer.BlockCopy(t, 0, b, 0, b.Length);
        return new { p = B64(m.Pos.SelectMany(v => new[] { v.X, v.Y, v.Z })), c = B64(m.Col.SelectMany(v => new[] { v.X, v.Y, v.Z })), u = B64(m.Uv.SelectMany(v => new[] { v.X, v.Y })), i = Convert.ToBase64String(b) };
    }
    static object Pack(PartMesh p) => new { fur = Pack(p.Fur), rest = Pack(p.Rest), stump = Pack(p.Stump), soak = Pack(p.Soak), wound = Pack(p.Wound) };
    static object Pose(PartPose b) => new { p = V(b.Pos), q = new[] { b.Rot.X, b.Rot.Y, b.Rot.Z, b.Rot.W }, s = V(b.Scale) };

    /// <summary>Everything alive or in pieces right now.</summary>
    static object Snap(Game g, string map, Vector3 eye, Vector3 at)
    {
        MeshData d = new MeshData(), s = new MeshData(), m = new MeshData(), r = new MeshData();
        GoreMesher.Drops(g.Gore, d); GoreMesher.Stains(g.Gore, s); GoreMesher.Mist(g.Gore, m, eye); GoreMesher.Ropes(g.Gore, r);
        var apes = new List<object>();
        foreach (Ape x in g.Sim.Apes)
        {
            if (!x.Alive) continue;
            var p = new ApePose { StretchL = x.StretchL, StretchR = x.StretchR, StretchHead = x.StretchHead, StretchBody = x.StretchBody };
            p.Solve(x.Head, ApePose.Look(M.Norm(x.Look, M.Forward), M.Up), x.HandL, x.HandR, null, null, x.Vel, 1);
            apes.Add(new { fur = x.Fur, hat = Looks.Hats[x.Hat].Id, noL = !x.LeftArm, noR = !x.RightArm, soak = x.Soak, hp = x.Hp, sl = x.StretchL, sr = x.StretchR, sh = x.StretchHead, sb = x.StretchBody, bones = p.Bones.Select(Pose) });
        }
        return new
        {
            map, eye = V(eye), at = V(at), apes, drops = Pack(d), stains = Pack(s), mist = Pack(m), ropes = Pack(r), limpL = ApePose.LimpArm(true).Select(Pose), limpR = ApePose.LimpArm(false).Select(Pose),
            gibs = g.Sim.Gibs.Select(x => new { part = x.Part.ToString(), fur = x.Fur, p = V(x.Pos), q = new[] { x.Rot.X, x.Rot.Y, x.Rot.Z, x.Rot.W }, spine = x.Spine })
        };
    }

    /// <summary>Plays the real game to a gory moment and freezes it there.</summary>
    static void Gore(Action<string, object> save)
    {
        const float dt = 1f / 72;
        var idle = new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.3f, -0.2f, 0.2f), Right = new Vector3(0.3f, -0.2f, 0.2f), Look = M.Forward }, Aim = M.Forward };
        PlayerInput Reach(Ape me, Vector3 look, Vector3 l, Vector3 r, bool gl, bool gr) => new PlayerInput { Pose = new ApeInput { Left = l - me.Head, Right = r - me.Head, Look = look }, Aim = look, GripL = gl, GripR = gr };
        foreach (string what in new[] { "arm", "head", "half" })
        {
            var g = new Game(new Profile { Fur = 2, Hat = 1, Hats = 3 }, 500, 4); for (int i = 0; i < 30; i++) g.Step(idle, dt);
            Ape d = g.Sim.Apes.First(a => a.IsDummy), me = g.Sim.Me; d.Fur = 5;
            foreach (Ape a in g.Sim.Apes) if (a.IsBot && !a.IsDummy) { a.Alive = false; a.Out = true; }
            g.Sim.Place(me, M.Flat(d.Head) + d.Look * 0.8f + M.Up * 0.12f, 0, idle.Pose);
            Vector3 side = Vector3.Cross(M.Up, d.Look), look = -d.Look, rest = me.Head + look * 0.3f + M.Down * 0.3f, eye = M.Flat(d.Head) + d.Look * 0.9f + side * 1.75f + M.Up * 1.05f, at = M.Flat(d.Head) + d.Look * 0.32f + M.Up * 0.62f;
            Vector3 l0 = what == "arm" ? d.HandR : what == "head" ? d.Head + d.Look * 0.1f - side * 0.12f : d.Chest + d.Look * 0.1f, r0 = what == "half" ? d.Chest + d.Look * 0.1f + M.Down * 0.12f : rest;
            bool mid = false; int after = -1;
            for (int i = 0; i < 400; i++)
            {
                float k = Math.Max(0, i - 20) * 0.013f; Vector3 pull = what == "arm" ? d.Look * k * 0.7f - side * k * 0.8f + M.Up * k * 0.5f : M.Up * k + d.Look * k * 0.2f;
                if (what == "half") pull = M.Up * k * 0.55f;
                k = Math.Min(k, 0.75f); if (after > 0) pull = what == "half" ? M.Up * 0.42f + d.Look * 0.1f : pull = M.ClampMag(pull, 0.65f);
                g.Step(Reach(me, look, l0 + pull, what == "half" ? r0 - (after > 0 ? M.Up * 0.2f - d.Look * 0.1f : pull) : r0, i > 10, i > 10 && what == "half"), dt);
                float s = Math.Max(Math.Max(d.StretchL, d.StretchR), Math.Max(d.StretchHead, d.StretchBody));
                if (!mid && s > 0.24f) { mid = true; save("gore_" + what + "0", Snap(g, "lobby", eye, at)); }
                if (after < 0 && g.Events.Any(e => e.Kind == EvKind.RipArm || e.Kind == EvKind.RipHead || e.Kind == EvKind.RipHalf)) after = 0;
                if (after < 0) continue;
                after++;
                if (after == 7) save("gore_" + what + "1", Snap(g, "lobby", eye, at));
                if (after == 150) { save("gore_" + what + "2", Snap(g, "lobby", eye + M.Up * 0.35f, at - M.Up * 0.25f)); break; }
            }
            Console.WriteLine($"{what}: stretched {mid}, torn {after > 0}, stains {g.Gore.Stains.Count}, drops {g.Gore.Drops.Count}, soak {me.Soak:0.00}");
        }
    }

    static float[] V(Vector3 v) => new[] { v.X, v.Y, v.Z };

    static object Posed(int fur, int hat, Vector3 head, Vector3 look, Vector3 l, Vector3 r, Vector3 vel, bool noLeft = false)
    {
        var p = new ApePose(); p.Solve(head, ApePose.Look(M.Norm(look, M.Forward), M.Up), l, r, null, null, vel, 1);
        return new { fur, hat = Looks.Hats[hat].Id, noLeft, bones = p.Bones.Select(b => new { p = V(b.Pos), q = new[] { b.Rot.X, b.Rot.Y, b.Rot.Z, b.Rot.W }, s = V(b.Scale) }) };
    }

    static Dictionary<string, PartMesh> Parts() => new Dictionary<string, PartMesh>
    { ["head"] = ApeModel.Head(), ["chest"] = ApeModel.Chest(), ["hips"] = ApeModel.Hips(), ["upper"] = ApeModel.UpperArm(), ["fore"] = ApeModel.ForeArm(), ["hand"] = ApeModel.Hand() };

    static void Json(string dir)
    {
        void Save(string n, object o) => File.WriteAllText(Path.Combine(dir, n + ".json"), JsonSerializer.Serialize(o));
        var props = new Dictionary<string, object> { ["nut"] = Pack(ApeModel.ScrapNut()), ["bag"] = Pack(ApeModel.ScrapBag()), ["bomb"] = Pack(ApeModel.Bomb()), ["ring"] = Pack(ApeModel.Ring(0x3FA9F5)), ["thorn"] = Pack(ApeModel.ThornFlower()), ["ice"] = Pack(ApeModel.IceShard()), ["socketL"] = Pack(ApeModel.Socket(true)), ["socketR"] = Pack(ApeModel.Socket(false)), ["neck"] = Pack(ApeModel.NeckStump()), ["spine"] = Pack(Flesh.HeadSpine()) };
        foreach (Part o in new[] { Part.Heart, Part.Guts, Part.Meat, Part.Bone, Part.Eye, Part.Brain }) props[o.ToString()] = Pack(Flesh.Organ(o));
        Save("ape", new { parts = Parts().ToDictionary(k => k.Key, k => Pack(k.Value)), hats = Looks.Hats.ToDictionary(h => h.Id, h => Pack(ApeModel.Hat(h.Id))), props, furs = Looks.Furs, line = new[] {
            Posed(0, 0, new Vector3(-2.4f, 0.59f, 0), new Vector3(0, 0, 1), new Vector3(-2.75f, 0.06f, 0.25f), new Vector3(-2.05f, 0.06f, 0.25f), Vector3.Zero),
            Posed(2, 1, new Vector3(-1.2f, 0.75f, 0), new Vector3(0.4f, 0, 1), new Vector3(-1.6f, 1.25f, 0.3f), new Vector3(-0.8f, 0.06f, 0.35f), Vector3.Zero),
            Posed(4, 5, new Vector3(0, 0.95f, 0), new Vector3(-0.2f, -0.2f, 1), new Vector3(-0.45f, 0.45f, -0.5f), new Vector3(0.45f, 0.45f, -0.5f), new Vector3(0, 0, 9)),
            Posed(6, 8, new Vector3(1.2f, 0.59f, 0), new Vector3(-1f, 0.1f, 0.6f), new Vector3(0.8f, 0.06f, 0.2f), new Vector3(1.5f, 0.06f, 0.4f), Vector3.Zero, true),
            Posed(8, 7, new Vector3(2.4f, 0.59f, 0), new Vector3(1, 0, 0.1f), new Vector3(2.5f, 0.06f, 0.4f), new Vector3(2.6f, 0.06f, -0.4f), Vector3.Zero) } });
        Gore(Save);
        foreach (string id in new[] { "skies", "rust", "burn", "lobby", "shop" })
        {
            var g = new Game(new Profile { Name = "you", Level = 7, Xp = 260, Scrap = 1240, Fur = 2 }, 500, 9);
            MapDef m = id == "lobby" ? Rooms.Lobby() : id == "shop" ? Rooms.ShopRoom() : Stages.Build(id);
            List<Pad> pads = new List<Pad>(); var apes = new List<object>();
            if (id == "lobby") { for (int i = 0; i < 40; i++) g.Step(default, 0.02f); g.Press("vote0"); for (int i = 0; i < 400; i++) g.Step(default, 0.02f); pads = g.Pads; }
            if (id == "shop") { g.Press("vote0"); for (int i = 0; i < 4000 && g.Phase != Phase.Stage; i++) g.Step(default, 0.02f); g.Sim.Countdown = 0; g.Sim.Finish(g.Sim.Me); for (int i = 0; i < 1000 && g.Phase != Phase.Shop; i++) g.Step(default, 0.02f); g.Press("curse1"); g.Press("vote2"); for (int i = 0; i < 200; i++) g.Step(default, 0.02f); pads = g.Pads; }
            foreach (Ape x in g.Sim.Apes) if (pads.Count > 0 && x.Alive) apes.Add(Posed(x.Fur, x.Hat, x.Head, x.Look, x.HandL, x.HandR, Vector3.Zero));
            var pieces = MapMesher.Build(m);
            Console.WriteLine($"{id}: {pieces.Count} pieces, {pieces.Sum(p => p.Mesh.Tris.Count) / 3} triangles");
            Save(id, new
            {
                name = m.Name, water = m.HasWater ? m.WaterY : -999f, spawn = V(m.Spawn), spawnYaw = m.SpawnYaw,
                theme = new { m.Theme.Id, m.Theme.SkyTop, m.Theme.SkyLow, m.Theme.Fog, m.Theme.FogStart, m.Theme.FogEnd, m.Theme.Water, m.Theme.Accent, m.Theme.Indoor },
                pieces = pieces.Select(p => new { g = p.Group, m = p.Mover, mesh = Pack(p.Mesh) }),
                path = m.Path.Select(V), apes,
                spots = m.Spots.Select(s => new { k = s.Kind.ToString(), p = V(s.Pos), d = V(s.Dir), s = s.Size, v = s.Variant }),
                pads = pads.Select(p => { PadFace f = PadSkin.Draw(p); return new { p.Id, pos = V(p.Pos), p.Yaw, mesh = Pack(f.Mesh), img = f.Image, at = new[] { f.ImageAt.X, f.ImageAt.Y, f.ImageSize.X, f.ImageSize.Y }, uv = new[] { f.UvMin.X, f.UvMin.Y, f.UvMax.X, f.UvMax.Y }, light = f.ImageLight, text = f.Texts.Select(t => new { t.Text, x = t.At.X, y = t.At.Y, w = t.Box.X, h = t.Box.Y, t.Size, t.Color, t.Align, t.Fat }) }; })
            });
        }
        foreach (var k in Parts()) Console.WriteLine($"{k.Key}: fur {k.Value.Fur.Tris.Count / 3}, rest {k.Value.Rest.Tris.Count / 3} triangles");
    }

    static void Obj(string dir)
    {
        void Save(string name, params (string, MeshData)[] parts)
        {
            var b = new StringBuilder("# RIPDIVE ape, made by Tools/Export from Assets/RipDive/Core/Art/ApeModel.cs\n"); int o = 1;
            foreach (var (n, m) in parts)
            {
                b.Append("o ").Append(n).Append('\n');
                // OBJ is right-handed, so X is mirrored and the winding turned round.
                for (int i = 0; i < m.Pos.Count; i++) b.AppendFormat(CultureInfo.InvariantCulture, "v {0:0.#####} {1:0.#####} {2:0.#####} {3:0.###} {4:0.###} {5:0.###}\n", -m.Pos[i].X, m.Pos[i].Y, m.Pos[i].Z, m.Col[i].X, m.Col[i].Y, m.Col[i].Z);
                for (int i = 0; i < m.Tris.Count; i += 3) b.Append("f ").Append(o + m.Tris[i]).Append(' ').Append(o + m.Tris[i + 2]).Append(' ').Append(o + m.Tris[i + 1]).Append('\n');
                o += m.Pos.Count;
            }
            File.WriteAllText(Path.Combine(dir, name + ".obj"), b.ToString());
        }
        foreach (var p in Parts()) Save("ape_" + p.Key, ("fur", p.Value.Fur), ("skin_and_outline", p.Value.Rest), ("stump", p.Value.Stump));
        foreach (HatInfo h in Looks.Hats) { MeshData m = ApeModel.Hat(h.Id); if (m.Pos.Count > 0) Save("hat_" + h.Id, (h.Id, m)); }
    }
}
