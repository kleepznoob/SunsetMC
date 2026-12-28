using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>A place on a wall: boards are laid out from its middle, to the right and up as you read them.</summary>
    public struct Wall
    {
        public Vector3 At;
        /// <summary>Direction the boards face, in degrees.</summary>
        public float Yaw;
        public Wall(float x, float z, float yaw) { At = new Vector3(x, 0, z); Yaw = yaw; }
        public Vector3 Normal => M.Rotate(M.Yaw(Yaw), M.Forward);
        public Vector3 Right { get { Vector3 n = Normal; return new Vector3(-n.Z, 0, n.X); } }
        /// <summary>A point on the wall. "off" is how far it stands out from it.</summary>
        public Vector3 On(float right, float up, float off = 0) => At + Right * right + M.Up * up + Normal * off;
    }

    /// <summary>
    /// The lobby: a clubhouse hanging in the sky. You spawn looking straight at the vote wall, with the games on its left
    /// and the servers on its right. One side is open: that is the court, where heads go in the hoop.
    /// Every block here was placed by hand, like the stages.
    /// </summary>
    public static partial class Rooms
    {
        public static readonly Wall VoteWall = new Wall(0, 12.84f, 180), Games = new Wall(-7.7f, 8.3f, 135), ServersWall = new Wall(7.7f, 8.3f, 225),
            QuestWall = new Wall(10.99f, 3.0f, -90), LevelWall = new Wall(10.99f, -1.0f, -90), Wardrobe = new Wall(0, -8.99f, 0), CourtWall = new Wall(-18.2f, 5.42f, 180);
        /// <summary>Front of the computer in the lobby, the middle of its keyboard, and the side of it with the button.</summary>
        public static readonly Wall Screen = new Wall(3.95f, -8.26f, 0), Button = new Wall(2.74f, -8.68f, -90);
        public static readonly Vector3 KeysAt = new Vector3(3.95f, 0.35f, -7.79f);
        public const float KeysWide = 2.2f, KeysHigh = 0.9f, KeysTilt = 56f, KeyGive = 0.1f;
        /// <summary>Glass of the mirror. Behind it is a real little room where your twin lives.</summary>
        public const float MirrorZ = -9.12f, MirrorWide = 1.75f, MirrorDeep = 3.1f, LoftY = 3.5f;
        /// <summary>Middle of the hoop.</summary>
        public static readonly Vector3 Hoop = new Vector3(-19.55f, 2.7f, 0.4f);
        /// <summary>The gongs in the order you hit them. The first is also the finish.</summary>
        public static readonly Wall[] Gongs = { new Wall(3.2f, -3.3f, -50), new Wall(-10.78f, -7.0f, 90), new Wall(10.78f, -7.4f, -90), new Wall(0, 12.72f, 180), new Wall(-20.2f, 0.4f, 90) };
        public static readonly float[] GongY = { 1.25f, 4.6f, 4.6f, 4.5f, 4.62f };

        public static MapDef Lobby()
        {
            var map = new MapDef { Name = "THE LOBBY", Theme = Themes.Base, HasWater = true, WaterY = -30f, Chunks = 1 };
            var b = new MapBuilder(map);
            Floor(b, -11, 11, -9, 13, 7.4f, 1.7f, Mat.Tile);
            map.Spawn = new Vector3(0, 0, -1.2f); map.SpawnYaw = 0;
            Hall(b); North(b); Panels(b); Loft(b); Mirror(b); Computer(b); Court(b); Outside(b); Playground(b);
            map.Spots.Add(new Spot { Kind = SpotKind.Hoop, Pos = Hoop, Dir = M.Right, Size = 0.46f });
            foreach (Vector3 p in Walks) b.Path(p.X, p.Y, p.Z);
            map.Measure();
            return map;
        }

        /// <summary>Where everybody hangs around, as one long stroll. Bots find their own way between these.</summary>
        private static readonly Vector3[] Walks =
        {
            new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3.4f), new Vector3(-3.0f, 0, 5.0f), new Vector3(-3.2f, 0, 9.4f), new Vector3(-2.8f, 0, 11.3f), new Vector3(0, 0, 11.4f), new Vector3(2.8f, 0, 11.3f), new Vector3(3.2f, 0, 9.4f), new Vector3(3.0f, 0, 5.0f),
            new Vector3(3.4f, 0, 1.8f), new Vector3(4.6f, 0, 0.2f), new Vector3(8.7f, 0, -0.6f), new Vector3(8.6f, 0, -6.4f), new Vector3(6.2f, 0, -6.2f), new Vector3(3.9f, 0, -6.4f), new Vector3(1.0f, 0, -7.0f), new Vector3(-1.0f, 0, -6.4f), new Vector3(-4.0f, 0, -7.1f), new Vector3(-7.4f, 0, -7.0f),
            new Vector3(-7.4f, 0, -3.2f), new Vector3(-9.9f, 0, 0.4f), new Vector3(-12.6f, 0, 0.4f), new Vector3(-17.4f, 0, 0.4f), new Vector3(-15.8f, 0, 4.2f), new Vector3(-12.6f, 0, 2.4f), new Vector3(-9.0f, 0, 3.0f), new Vector3(-6.0f, 0, 5.4f), new Vector3(-3.6f, 0, 1.6f),
            new Vector3(-8.0f, LoftY, -6.6f), new Vector3(-4.0f, LoftY, -5.9f), new Vector3(1.0f, LoftY, -5.9f), new Vector3(6.3f, LoftY, -6.3f)
        };

        /// <summary>Walls with a band of open windows on top, and a roof with two long gaps to let the sky in.</summary>
        private static void Hall(MapBuilder b)
        {
            const float sill = 4.7f, top = 7.4f;
            b.Box(0, sill * 0.5f, 13.25f, 23, sill, 0.5f, Mat.Concrete); b.Box(11.25f, sill * 0.5f, 2, 0.5f, sill, 22, Mat.Concrete);
            // The west wall stops for the court.
            b.Box(-11.25f, sill * 0.5f, 9.25f, 0.5f, sill, 7.5f, Mat.Concrete); b.Box(-11.25f, sill * 0.5f, -6.9f, 0.5f, sill, 4.2f, Mat.Concrete);
            b.Box(-11.25f, 5.0f, 0.35f, 0.62f, 0.8f, 10.3f, Mat.Hazard); b.Cyl(-11.25f, 2.3f, 5.3f, 0.32f, 4.6f, Mat.Red); b.Cyl(-11.25f, 2.3f, -4.6f, 0.32f, 4.6f, Mat.Red);
            // Posts between the windows, a beam along the top, a sill you can sit on.
            foreach (float x in new[] { -11.25f, -5.6f, 0, 5.6f, 11.25f }) b.Box(x, 6.05f, 13.25f, 0.5f, 2.7f, 0.5f, Mat.Blue);
            foreach (float z in new[] { 6.2f, -0.6f }) { b.Box(11.25f, 6.05f, z, 0.5f, 2.7f, 0.5f, Mat.Blue); b.Box(-11.25f, 6.05f, z, 0.5f, 2.7f, 0.5f, Mat.Blue); }
            b.Box(0, sill + 0.02f, 13.1f, 22.4f, 0.16f, 0.9f, Mat.Wood); b.Box(11.1f, sill + 0.02f, 1.9f, 0.9f, 0.16f, 21.2f, Mat.Wood); b.Box(-11.1f, sill + 0.02f, 9.1f, 0.9f, 0.16f, 6.9f, Mat.Wood);
            b.Box(0, top, 13.2f, 23.2f, 0.5f, 0.8f, Mat.Metal); b.Box(11.2f, top, 2, 0.8f, 0.5f, 21.6f, Mat.Metal); b.Box(-11.2f, top, 2, 0.8f, 0.5f, 21.6f, Mat.Metal);
            // Back wall, all the way up, with a hole for the mirror.
            const float hole = 2.7f, wide = 1.65f;
            b.Box(-(11.5f + wide) * 0.5f, 3.7f, -9.25f, 11.5f - wide, 7.4f, 0.5f, Mat.Concrete); b.Box((11.5f + wide) * 0.5f, 3.7f, -9.25f, 11.5f - wide, 7.4f, 0.5f, Mat.Concrete); b.Box(0, (7.4f + hole) * 0.5f, -9.25f, wide * 2, 7.4f - hole, 0.5f, Mat.Concrete);
            // Roof strips with sky in between, held up by beams good for swinging.
            foreach (float x in new[] { -10.05f, 0, 10.05f }) b.Box(x, 7.95f, 2, x == 0 ? 11.0f : 3.3f, 0.4f, 23.6f, Mat.Wood);
            foreach (float z in new[] { -5.0f, 1.0f, 7.0f }) b.Box(0, 7.55f, z, 21.6f, 0.36f, 0.4f, Mat.Red);
            foreach (float x in new[] { -9.9f, -3.2f, 3.2f, 9.9f }) foreach (float z in new[] { -2.0f, 4.0f, 10.0f }) b.Lamp(x, 7.62f, z, 2.2f);
            // Pipes at two heights to get about without touching the floor.
            b.PipeAcross(0, 4.55f, 1.4f, 0.2f, 22, Mat.Blue); b.PipeAcross(0, 5.6f, -2.2f, 0.16f, 22, Mat.Red); b.PipeAlong(-6.6f, 5.1f, 2.3f, 0.18f, 21.2f, Mat.Pipe); b.PipeAlong(6.6f, 5.1f, 2.3f, 0.18f, 21.2f, Mat.Yellow);
            b.Cyl(4.4f, 3.7f, 4.4f, 0.16f, 7.4f, Mat.Pipe);
            // The runway from where you spawn to the hole you leave by.
            for (int i = 0; i < 3; i++) { b.Box(-0.34f, 0.012f, 0.9f + i * 1.45f, 0.9f, 0.03f, 0.26f, Mat.Accent, ShapeFlags.Decor | ShapeFlags.NoInk, -42); b.Box(0.34f, 0.012f, 0.9f + i * 1.45f, 0.9f, 0.03f, 0.26f, Mat.Accent, ShapeFlags.Decor | ShapeFlags.NoInk, 42); }
        }

        /// <summary>The vote wall, with a ledge above it and the big sign over that.</summary>
        private static void North(MapBuilder b)
        {
            b.Box(0, 1.85f, 12.96f, 10.6f, 3.7f, 0.1f, Mat.Dark, ShapeFlags.Decor);
            b.Box(0, 3.78f, 12.72f, 10.8f, 0.18f, 0.62f, Mat.Hazard); b.Lamp(-3.5f, 3.62f, 12.45f, 2.0f); b.Lamp(0, 3.62f, 12.45f, 2.0f); b.Lamp(3.5f, 3.62f, 12.45f, 2.0f);
            b.Cyl(-5.75f, 2.35f, 12.65f, 0.26f, 4.7f, Mat.Yellow); b.Cyl(5.75f, 2.35f, 12.65f, 0.26f, 4.7f, Mat.Yellow);
            // Two ways up, tucked in behind the big boards.
            b.Shelf(9.3f, 0, 11.6f, 2.8f, 0, 3); b.Crate(-9.9f, 0, 11.8f, 1.7f, 5); b.Crate(-8.1f, 0, 12.1f, 1.4f, -8); b.Crate(-9.7f, 1.7f, 11.9f, 1.3f, 20); b.Crate(-7.0f, 0, 11.9f, 0.9f, 30);
        }

        /// <summary>Two big standing boards, turned so both face you when you spawn.</summary>
        private static void Panels(MapBuilder b)
        {
            foreach (Wall w in new[] { Games, ServersWall })
            {
                float wide = w.Yaw < 180 ? 7.3f : 6.7f; Vector3 c = w.On(0, 1.6f, -0.14f);
                b.Box(c.X, c.Y, c.Z, wide, 3.2f, 0.2f, Mat.Dark, ShapeFlags.None, w.Yaw);
                for (int s = -1; s <= 1; s += 2) { Vector3 p = w.On(s * (wide * 0.5f + 0.1f), 1.7f, -0.14f); b.Cyl(p.X, p.Y, p.Z, 0.15f, 3.4f, s < 0 ? Mat.Red : Mat.Blue); }
                Vector3 t = w.On(0, 3.28f, -0.14f); b.Box(t.X, t.Y, t.Z, wide + 0.3f, 0.16f, 0.42f, Mat.Hazard, ShapeFlags.None, w.Yaw);
            }
            // Dark plates behind the boards on the solid walls, and a post for the first gong.
            void Plate(Wall w, float right, float up, float wide, float high) { Vector3 c = w.On(right, up, 0.01f); b.Box(c.X, c.Y, c.Z, wide, high, 0.08f, Mat.Dark, ShapeFlags.Decor, w.Yaw); }
            Plate(QuestWall, 0, 1.6f, 3.8f, 2.7f); Plate(LevelWall, 0, 1.6f, 3.5f, 2.7f);
            Plate(Wardrobe, 4.76f, 1.35f, 4.79f, 2.4f); Plate(Wardrobe, 8.8f, 1.35f, 2.95f, 2.4f); Plate(Wardrobe, -8.0f, 1.35f, 3.7f, 2.1f);
            Vector3 g = Gongs[0].On(0, 0, -0.16f); b.Cyl(g.X, 1.4f, g.Z, 0.1f, 2.8f, Mat.Red); b.Cyl(g.X, 0.06f, g.Z, 0.4f, 0.12f, Mat.Dark);
            foreach (int i in new[] { 1, 2, 3, 4 }) { Vector3 p = Gongs[i].On(0, GongY[i], -0.02f); b.Box(p.X, p.Y, p.Z, 0.3f, 1.3f, 0.12f, Mat.Red, ShapeFlags.None, Gongs[i].Yaw); }
        }

        /// <summary>A floor above the wardrobe, with the top of the slide. Up by the crates, a rope or the trampoline.</summary>
        private static void Loft(MapBuilder b)
        {
            b.Slab(0, LoftY, -6.9f, 21.9f, 0.3f, 4.1f, Mat.Wood); b.Box(0, LoftY - 0.13f, -4.82f, 21.9f, 0.4f, 0.16f, Mat.Hazard);
            foreach (float x in new[] { -5.4f, -2.2f, 2.2f, 5.4f }) b.Cyl(x, 1.6f, -5.1f, 0.15f, 3.2f, x * x > 9 ? Mat.Red : Mat.Pipe);
            // A low rail with gaps where people climb.
            foreach (float x in new[] { -3.9f, 2.0f }) { b.Box(x, LoftY + 0.55f, -4.95f, 3.0f, 0.12f, 0.12f, Mat.Yellow); b.Box(x - 1.3f, LoftY + 0.26f, -4.95f, 0.12f, 0.52f, 0.12f, Mat.Yellow); b.Box(x + 1.3f, LoftY + 0.26f, -4.95f, 0.12f, 0.52f, 0.12f, Mat.Yellow); }
            b.Crate(9.9f, 0, -3.7f, 1.3f, 4); b.Crate(9.8f, 1.3f, -3.75f, 1.05f, -12);
            foreach (float x in new[] { -8.6f, -5.2f, 0, 4.8f, 8.6f }) b.Lamp(x, 3.12f, -6.8f, 1.7f);
        }

        /// <summary>
        /// The mirror is a trick: a bright little room behind the wall, and an ape in it that copies everything you do.
        /// </summary>
        private static void Mirror(MapBuilder b)
        {
            const float w = 2.7f, h = 2.9f; float z = MirrorZ - MirrorDeep * 0.5f - 0.35f, back = MirrorZ - MirrorDeep - 0.25f;
            b.Box(0, h * 0.5f, back, w * 2, h, 0.3f, Mat.Glass); b.Box(-w, h * 0.5f, z, 0.3f, h, MirrorDeep, Mat.White); b.Box(w, h * 0.5f, z, 0.3f, h, MirrorDeep, Mat.White);
            b.Slab(0, 0, z, w * 2, 0.4f, MirrorDeep, Mat.Tile); b.Slab(0, h + 0.3f, z, w * 2 + 0.3f, 0.3f, MirrorDeep + 0.3f, Mat.White); b.Lamp(-1.3f, h - 0.14f, z, 1.8f); b.Lamp(1.3f, h - 0.14f, z, 1.8f);
            // Nothing gets through the glass.
            b.Box(0, 1.35f, MirrorZ, 3.3f, 2.7f, 0.2f, Mat.Glass, ShapeFlags.Hidden | ShapeFlags.SeeThrough);
            // A frame with light bulbs, like backstage.
            b.Box(0, 2.78f, -8.95f, 3.7f, 0.24f, 0.2f, Mat.Wood); b.Box(-1.74f, 1.35f, -8.95f, 0.24f, 2.7f, 0.2f, Mat.Wood); b.Box(1.74f, 1.35f, -8.95f, 0.24f, 2.7f, 0.2f, Mat.Wood);
            for (int i = 0; i < 7; i++) b.Ball(-1.5f + i * 0.5f, 2.78f, -8.82f, 0.07f, Mat.Glow, ShapeFlags.Decor);
            for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) b.Ball(s * 1.74f, 0.5f + i * 0.48f, -8.82f, 0.07f, Mat.Glow, ShapeFlags.Decor);
        }

        /// <summary>A fat old monitor on a low desk, with the keyboard leaning against the front of it so nobody has to stand up to see the screen.</summary>
        private static void Computer(MapBuilder b)
        {
            float x = Screen.At.X, z = Screen.At.Z;
            b.Slab(x, 0.58f, -8.59f, 2.9f, 0.58f, 0.78f, Mat.Wood); b.Box(x, 1.245f, z - 0.36f, 2.38f, 1.29f, 0.7f, Mat.White); b.Box(x, 1.2f, z - 0.36f, 2.42f, 0.1f, 0.5f, Mat.Dark, ShapeFlags.Decor);
            // The keyboard leans on a block. What stops a hand is further in than what you see: keys give way, and typing must not shove you off.
            Vector3 n = M.Rotate(M.Euler(-KeysTilt, 0, 0), M.Forward), k = KeysAt - n * 0.075f, stop = KeysAt - n * (0.05f + KeyGive);
            b.Box(k.X, k.Y, k.Z, KeysWide + 0.06f, KeysHigh + 0.05f, 0.1f, Mat.Dark, ShapeFlags.Decor, 0, -KeysTilt); b.Box(stop.X, stop.Y, stop.Z, KeysWide + 0.06f, KeysHigh + 0.05f, 0.1f, Mat.Dark, ShapeFlags.Hidden, 0, -KeysTilt);
        }

        /// <summary>Outside: a wooden court over nothing at all. Practice apes on one side, the hoop at the far end.</summary>
        private static void Court(MapBuilder b)
        {
            b.Slab(-16.1f, 0, 0.4f, 9.2f, 0.4f, 10.6f, Mat.Wood); b.Slab(-16.1f, -0.4f, 0.4f, 8.4f, 0.8f, 9.6f, Mat.Metal); b.Slab(-16.1f, -1.2f, 0.4f, 4.6f, 1.6f, 5.0f, Mat.Rock); b.Slab(-16.4f, -2.8f, 0.2f, 2.2f, 1.6f, 2.6f, Mat.Rock, ShapeFlags.None, 14);
            // Painted lines.
            const ShapeFlags paint = ShapeFlags.Decor | ShapeFlags.NoInk;
            b.Box(-16.1f, 0.012f, 4.9f, 8.4f, 0.03f, 0.1f, Mat.White, paint); b.Box(-16.1f, 0.012f, -4.1f, 8.4f, 0.03f, 0.1f, Mat.White, paint); b.Box(-20.25f, 0.012f, 0.4f, 0.1f, 0.03f, 8.9f, Mat.White, paint); b.Box(-11.95f, 0.012f, 0.4f, 0.1f, 0.03f, 8.9f, Mat.White, paint);
            b.Box(-18.7f, 0.012f, 1.9f, 3.0f, 0.03f, 0.1f, Mat.White, paint); b.Box(-18.7f, 0.012f, -1.1f, 3.0f, 0.03f, 0.1f, Mat.White, paint); b.Box(-17.2f, 0.012f, 0.4f, 0.1f, 0.03f, 2.9f, Mat.White, paint);
            // A kerb, so nothing good rolls off.
            b.Box(-16.1f, 0.2f, 5.6f, 9.4f, 0.4f, 0.2f, Mat.Yellow); b.Box(-16.1f, 0.2f, -4.8f, 9.4f, 0.4f, 0.2f, Mat.Yellow); b.Box(-20.6f, 0.2f, 0.4f, 0.2f, 0.4f, 10.2f, Mat.Yellow);
            // The hoop: a pole, a board and a ring you can hang off.
            Vector3 h = Hoop;
            b.Cyl(h.X - 0.95f, 1.55f, h.Z, 0.14f, 3.1f, Mat.Pipe); b.Box(h.X - 0.74f, 3.2f, h.Z, 0.3f, 0.2f, 0.2f, Mat.Metal);
            b.Box(h.X - 0.6f, 3.2f, h.Z, 0.12f, 1.5f, 2.2f, Mat.White); b.Box(h.X - 0.54f, 3.05f, h.Z, 0.05f, 0.62f, 0.85f, Mat.Red, ShapeFlags.Decor); b.Box(h.X - 0.52f, 3.05f, h.Z, 0.05f, 0.44f, 0.66f, Mat.White, ShapeFlags.Decor);
            for (int i = 0; i < 10; i++) { float a = i * 36f, r = a * 0.0174533f; b.Box(h.X + M.Cos(r) * 0.5f, h.Y, h.Z + M.Sin(r) * 0.5f, 0.07f, 0.07f, 0.34f, Mat.Red, ShapeFlags.None, -a); }
            b.Box(h.X - 0.52f, h.Y, h.Z, 0.2f, 0.08f, 0.2f, Mat.Red);
            // The scoreboard.
            b.Box(-18.2f, 2.35f, 5.5f, 3.6f, 1.7f, 0.14f, Mat.Dark); b.Cyl(-19.7f, 0.8f, 5.55f, 0.12f, 1.6f, Mat.Red); b.Cyl(-16.7f, 0.8f, 5.55f, 0.12f, 1.6f, Mat.Red);
            // Somebody to take apart, and the grinder that eats what is left.
            b.Slab(-13.9f, 0.05f, -2.7f, 2.0f, 0.06f, 2.0f, Mat.Hazard, ShapeFlags.Decor); b.Slab(-13.9f, 0.05f, 3.5f, 2.0f, 0.06f, 2.0f, Mat.Hazard, ShapeFlags.Decor);
            b.Spot(SpotKind.Dummy, -13.9f, 0.05f, -2.7f, 1f, 0, Vector3.Normalize(new Vector3(0.75f, 0, 0.6f))); b.Spot(SpotKind.Dummy, -13.9f, 0.05f, 3.5f, 1f, 0, Vector3.Normalize(new Vector3(0.75f, 0, -0.6f)));
            b.Box(-19.6f, 0.6f, -3.8f, 1.2f, 1.2f, 1.2f, Mat.Metal); b.Box(-19.6f, 1.3f, -3.8f, 1.36f, 0.26f, 1.36f, Mat.Hazard); b.Slab(-19.6f, 1.45f, -3.8f, 0.95f, 0.05f, 0.95f, Mat.Ink, ShapeFlags.Decor);
            b.Spot(SpotKind.Recycler, -19.6f, 1.55f, -3.8f, 0.7f);
        }

        /// <summary>What holds it all up, and the long way down.</summary>
        private static void Outside(MapBuilder b)
        {
            // What the whole clubhouse sits on.
            b.Slab(0, -0.6f, 2, 21, 0.7f, 21, Mat.Metal, ShapeFlags.Decor); b.Slab(-7.0f, -1.3f, 0, 7.5f, 2.6f, 15, Mat.Rock, ShapeFlags.Decor); b.Slab(7.0f, -1.3f, 1, 7.5f, 3.0f, 14, Mat.Rock, ShapeFlags.Decor, 6); b.Slab(-6.6f, -3.9f, 0, 4, 2.6f, 8, Mat.Rock, ShapeFlags.Decor, 12); b.Slab(7.2f, -4.3f, 1, 4, 3.0f, 7, Mat.Rock, ShapeFlags.Decor, -9);
            // Far away and only for looking at.
            foreach (Vector3 c in new[] { new Vector3(-44, -4, 6), new Vector3(-38, 9, -20), new Vector3(-52, 14, 30), new Vector3(22, 12, 52), new Vector3(-14, 15, 58), new Vector3(46, 8, 14), new Vector3(8, -16, 26), new Vector3(-9, -19, 4) })
            {
                b.Ball(c.X, c.Y, c.Z, 4.2f, Mat.White, ShapeFlags.Decor); b.Ball(c.X + 4.4f, c.Y - 0.6f, c.Z + 0.6f, 3.1f, Mat.White, ShapeFlags.Decor); b.Ball(c.X - 4.2f, c.Y - 0.8f, c.Z - 0.5f, 2.8f, Mat.White, ShapeFlags.Decor);
            }
        }
    }
}
