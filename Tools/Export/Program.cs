using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Zurbax.Core;

// dotnet run --project Tools/Export -- <folder>     the ape, its hats and its outfits as OBJ files you can open in Blender
static class Program
{
    static int Main(string[] a)
    {
        if (a.Length < 1) { Console.WriteLine("usage: <folder>"); return 1; }
        Directory.CreateDirectory(a[0]); int files = 0;
        void Save(string name, params (string, MeshData)[] parts)
        {
            var b = new StringBuilder("# ZURBAX ape, made by Tools/Export from Assets/Zurbax/Core/Art/ApeModel.cs\n"); int o = 1;
            foreach (var (n, m) in parts.Where(p => p.Item2.Tris.Count > 0))
            {
                b.Append("o ").Append(n).Append('\n');
                // Blender is right-handed, so X is flipped and so is the order of the corners.
                for (int i = 0; i < m.Pos.Count; i++) b.AppendFormat(CultureInfo.InvariantCulture, "v {0:0.#####} {1:0.#####} {2:0.#####} {3:0.###} {4:0.###} {5:0.###}\n", -m.Pos[i].X, m.Pos[i].Y, m.Pos[i].Z, m.Col[i].X, m.Col[i].Y, m.Col[i].Z);
                for (int i = 0; i < m.Tris.Count; i += 3) b.Append("f ").Append(o + m.Tris[i]).Append(' ').Append(o + m.Tris[i + 2]).Append(' ').Append(o + m.Tris[i + 1]).Append('\n');
                o += m.Pos.Count;
            }
            File.WriteAllText(Path.Combine(a[0], name + ".obj"), b.ToString()); files++;
        }
        void Part(string name, PartMesh p, params (string, MeshData)[] more) => Save(name, new[] { ("fur", p.Fur), ("skin_and_outline", p.Rest), ("stump", p.Stump) }.Concat(more).ToArray());
        Part("ape_head", ApeModel.Head(), ("mouth", ApeModel.Mouth()), ("mouth_open", ApeModel.Mouth(1))); Part("ape_chest", ApeModel.Chest()); Part("ape_hips", ApeModel.Hips());
        Part("ape_upper", ApeModel.UpperArm()); Part("ape_fore", ApeModel.ForeArm()); Part("ape_hand", ApeModel.Hand());
        foreach (OutfitInfo o in Looks.Outfits.Skip(1)) foreach (Bone b in new[] { Bone.Chest, Bone.Hips, Bone.UpperR, Bone.ForeR }) { PartMesh p = ApeModel.Outfit(o.Id, b, o.Covers); if (p != null) Save(o.Id + "_" + b.ToString().ToLowerInvariant(), ("cloth", p.Fur), ("rest", p.Rest)); }
        foreach (HatInfo h in Looks.Hats.Skip(1)) Save("hat_" + h.Id, (h.Id, ApeModel.Hat(h.Id)));
        Console.WriteLine(files + " files"); return 0;
    }
}
