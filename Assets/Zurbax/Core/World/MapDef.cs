using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    public enum SpotKind : byte
    {
        Scrap, ScrapBag, Beacon, Bomb, Thorn, BoostRing, VoltTile, Exit, Dummy, Recycler, Prop, Hoop, Bin, Machine, Skull
    }

    /// <summary>Something placed in a map that is not a solid block.</summary>
    public struct Spot
    {
        public SpotKind Kind;
        public Vector3 Pos;
        public Vector3 Dir;
        public float Size;
        public int Chunk;
        public int Variant;
    }

    /// <summary>A level as plain data: blocks, pickups, hazards and the route through it.</summary>
    public sealed class MapDef
    {
        public string Name = "";
        public Theme Theme = Themes.All[0];
        public readonly List<Shape> Shapes = new List<Shape>();
        public readonly List<Mover> Movers = new List<Mover>();
        public readonly List<Spot> Spots = new List<Spot>();
        /// <summary>Centre line of the route, at floor height. Bots, enemies and the timer all read it.</summary>
        public readonly List<Vector3> Path = new List<Vector3>();
        /// <summary>Which chunk each path point belongs to.</summary>
        public readonly List<int> PathChunk = new List<int>();
        /// <summary>The way up to each gold skull, hold by hold, so a test can climb every one of them.</summary>
        public readonly List<Vector3[]> SkullWays = new List<Vector3[]>();
        public Vector3 Spawn;
        public float SpawnYaw;
        public Vector3 Exit;
        public float WaterY = -14f;
        public bool HasWater = true;
        /// <summary>Number of sections. The track falls away section by section on later laps.</summary>
        public int Chunks;
        public int Groups;
        /// <summary>Which section each group of blocks belongs to.</summary>
        public readonly List<int> GroupChunk = new List<int> { -1 };
        public float Length;
        /// <summary>Rooms only: the block group that opens under your feet, and where it is.</summary>
        public int Hatch;
        public Vector3 HatchAt;
        public float HatchHalf;

        public void Measure()
        {
            Length = 0;
            for (int i = 1; i < Path.Count; i++) Length += (Path[i] - Path[i - 1]).Length();
        }

        /// <summary>Point on the route a given distance from the start.</summary>
        public Vector3 At(float distance, out Vector3 dir)
        {
            dir = M.Forward;
            if (Path.Count == 0) return Spawn;
            float left = Math.Max(0, distance);
            for (int i = 1; i < Path.Count; i++)
            {
                Vector3 d = Path[i] - Path[i - 1];
                float l = d.Length();
                if (l < 1e-4f) continue;
                dir = d / l;
                if (left <= l) return Path[i - 1] + dir * left;
                left -= l;
            }
            return Path[Path.Count - 1];
        }

        /// <summary>How far along the route a point is, and how far it has strayed.</summary>
        public float Progress(Vector3 p, out float stray)
        {
            float best = 0, walked = 0; stray = 1e9f;
            for (int i = 1; i < Path.Count; i++)
            {
                Vector3 a = Path[i - 1], d = Path[i] - a;
                float l = d.Length();
                if (l < 1e-4f) continue;
                float t = M.Clamp(Vector3.Dot(p - a, d / l), 0, l);
                float off = (p - (a + d / l * t)).Length();
                if (off < stray) { stray = off; best = walked + t; }
                walked += l;
            }
            return best;
        }
    }

    /// <summary>Places blocks relative to a moving origin, so a chunk can be built facing any way.</summary>
    public sealed class MapBuilder
    {
        public readonly MapDef Map;
        public Vector3 Origin;
        public float Yaw;
        public int Chunk;
        public int Group;

        public MapBuilder(MapDef map) { Map = map; }

        public Vector3 W(float x, float y, float z) => Origin + M.Rotate(M.Yaw(Yaw), new Vector3(x, y, z));
        public Vector3 Dir(float x, float y, float z) => M.Rotate(M.Yaw(Yaw), new Vector3(x, y, z));
        public int NewGroup() { Map.GroupChunk.Add(Chunk); return ++Map.Groups; }

        /// <summary>Starts a new section of track at a point, facing a direction.</summary>
        public void Section(float x, float y, float z, float yaw)
        {
            Chunk = Map.Chunks++;
            Origin = new Vector3(x, y, z); Yaw = yaw;
            Group = NewGroup();
        }

        /// <summary>Starts a new section where the last one ended, turned from the way it was going.</summary>
        public void After(float x, float y, float z, float turn) { Vector3 at = W(x, y, z); Section(at.X, at.Y, at.Z, Yaw + turn); }

        /// <summary>Hides a gold skull standing on something, and notes the holds that lead up to it.</summary>
        public void Skull(float x, float top, float z, params float[] way)
        {
            Spot(SpotKind.Skull, x, top + 0.35f, z, 0.4f, Map.SkullWays.Count);
            var holds = new Vector3[way.Length / 3 + 1]; for (int i = 0; i < way.Length / 3; i++) holds[i] = W(way[i * 3], way[i * 3 + 1], way[i * 3 + 2]);
            holds[way.Length / 3] = W(x, top, z); Map.SkullWays.Add(holds);
        }

        private void Add(Shape s, int mover)
        {
            s.Mover = mover; s.Group = Group;
            Map.Shapes.Add(s);
        }

        /// <summary>A box given its centre and full size.</summary>
        public void Box(float x, float y, float z, float w, float h, float d, Mat mat, ShapeFlags f = ShapeFlags.None, float yaw = 0, float pitch = 0, float roll = 0, int mover = -1)
        {
            Quaternion q = M.Yaw(Yaw) * M.Euler(pitch, yaw, roll);
            Add(Shape.Make(ShapeKind.Box, W(x, y, z), q, new Vector3(w, h, d) * 0.5f, mat, f), mover);
        }

        /// <summary>A box given the height of its top face, which is how platforms are easiest to think about.</summary>
        public void Slab(float x, float top, float z, float w, float h, float d, Mat mat, ShapeFlags f = ShapeFlags.None, float yaw = 0, int mover = -1)
            => Box(x, top - h * 0.5f, z, w, h, d, mat, f, yaw, 0, 0, mover);

        public void Cyl(float x, float y, float z, float r, float h, Mat mat, ShapeFlags f = ShapeFlags.None, float pitch = 0, float roll = 0, int mover = -1)
        {
            Quaternion q = M.Yaw(Yaw) * M.Euler(pitch, 0, roll);
            Add(Shape.Make(ShapeKind.Cylinder, W(x, y, z), q, new Vector3(r, h * 0.5f, r), mat, f), mover);
        }

        public void Ball(float x, float y, float z, float r, Mat mat, ShapeFlags f = ShapeFlags.None)
            => Add(Shape.Make(ShapeKind.Sphere, W(x, y, z), M.Yaw(Yaw), new Vector3(r, r, r), mat, f), -1);

        public int Mover(float dx, float dy, float dz, float period, float phase)
        {
            Map.Movers.Add(new Mover { Travel = Dir(dx, dy, dz), Period = period, Phase = phase });
            return Map.Movers.Count - 1;
        }

        public void Spot(SpotKind k, float x, float y, float z, float size = 1f, int variant = 0, Vector3? dir = null)
        {
            Map.Spots.Add(new Spot { Kind = k, Pos = W(x, y, z), Dir = dir ?? Dir(0, 0, 1), Size = size, Chunk = Chunk, Variant = variant });
        }

        public void Path(float x, float y, float z) { Map.Path.Add(W(x, y, z)); Map.PathChunk.Add(Chunk); }
    }
}
