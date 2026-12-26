using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>One of the planted tanks behind the title screen.</summary>
    public sealed class ShowcaseInfo
    {
        public string Name;
        /// <summary>Species that live in it, a pair of each in turn (see <see cref="SpeciesCatalog"/>).</summary>
        public byte[] Species;
        public Func<World> Build;
    }

    /// <summary>
    /// The finished tanks on the title screen, a different one each time the game starts: they show new
    /// players what a tank can grow into, and "Play this tank" really plays the one on screen. They
    /// are ordinary sandbox tanks (everything unlocked, no money), made from a fixed map and a fixed
    /// list of pieces, so each looks the same on every computer. No more shape detail than the speed
    /// test tank, so the title stays smooth on a slow laptop.
    /// </summary>
    public static class Showcase
    {
        // Rooms (see RoomLooks.RoomNames): only furnished ones, so the title keeps its furniture.
        private const byte Home = 1, Cabin = 7, Library = 11;
        // Back walls (see TankLooks.BackWalls).
        private const byte RiverStones = 4, JungleRoots = 6;
        // Tables (see TankLooks.Tables).
        private const byte LogTable = 2;
        private const byte LampAndMug = 0b00101; // (see TableShapes.AddOns)

        public const int Frogs = 12, Insects = 30;

        public static readonly ShowcaseInfo[] All =
        {
            // White's, red-eyed, yellow-banded dart and blue dart frogs.
            new ShowcaseInfo { Name = "The riverside garden", Species = new byte[] { 0, 1, 6, 7 }, Build = Garden },
            // Mossy, Morelet's and pied warty frogs.
            new ShowcaseInfo { Name = "The cloud forest", Species = new byte[] { 8, 4, 9 }, Build = CloudForest },
            // Fire-bellied toads, blue darts and white-lipped tree frogs.
            new ShowcaseInfo { Name = "The Japanese garden", Species = new byte[] { 2, 7, 3 }, Build = JapaneseGarden },
        };

        /// <summary>Which tank a run of the game shows: they take turns.</summary>
        public static ShowcaseInfo ForRun(int runs) => All[Math.Max(0, runs) % All.Length];

        /// <summary>Makes a showcase tank with its animals in it.</summary>
        public static World Create(ShowcaseInfo info)
        {
            var w = info.Build();
            w.SpawnStartingPopulation(Frogs, Insects, info.Species);
            return w;
        }

        // ---------------------------------------------------------------- the tanks

        /// <summary>A stream with a rope bridge over it, a white gazebo, a wattle-fenced bed and lots of green.</summary>
        private static World Garden()
        {
            var w = Tank(2, Biome.Riverbank, 1.3f, 0, Home, RiverStones, 0);
            Put(w, PartKind.Gazebo, -1.4f, 3f, 150f, 1.6f);
            Put(w, PartKind.RopeBridge, 2.2f, -2.3f, 0f, 1.5f);
            Put(w, PartKind.WallWaterfall, 5.6f, 5f, 0f, 1.3f);
            Put(w, PartKind.WallPlanter, -5.6f, 5f, 0f, 1.4f);
            Line(w, PartKind.SteppingStones, 2.2f, 0.3f, 0.2f, 1.5f, 1.2f);
            Line(w, PartKind.WattleFence, 4.6f, -4.9f, 8.4f, -4.9f, 1.2f);
            Line(w, PartKind.WattleFence, -8.8f, -4.8f, -5.2f, -4.8f, 1.2f);
            Put(w, PartKind.LampPost, 3.9f, 0.2f, 0f, 1.5f);
            Put(w, PartKind.LampPost, -4.6f, 0.9f, 0f, 1.5f);
            Put(w, PartKind.Log, 6.4f, 2.6f, 70f, 1.9f);
            Put(w, PartKind.Branch, -7.6f, -2.6f, 40f, 1.9f);
            Put(w, PartKind.MushroomLamp, 7.6f, -3.4f, 0f, 1.6f);
            Greenery(w, PartKind.Plant, 20, 1.4f, 2f);
            Greenery(w, PartKind.Fern, 20, 1.6f, 2f);
            Greenery(w, PartKind.Rock, 9, 0.9f, 1.9f);
            Greenery(w, PartKind.BeachOrchid, 4, 1.4f, 1.8f);
            Greenery(w, PartKind.MossPad, 6, 1.2f, 1.8f);
            Greenery(w, PartKind.LeafLitter, 5, 1.2f, 1.8f);
            return w;
        }

        /// <summary>A tall round tank: misty terraces, a tree house, a waterfall down the wall and a rope bridge over a pool.</summary>
        private static World CloudForest()
        {
            var w = Tank(102, Biome.CloudForest, 1f, TankLooks.CloudForestStyle, Cabin, JungleRoots, LogTable);
            TankLooks.SetRound(w, true, out _);
            TankLooks.SetGlass(w, 1, out _);
            Put(w, PartKind.WallWaterfall, 1f, 9f, 0f, 1.7f);
            Put(w, PartKind.VineNet, -5f, 8f, 0f, 1.5f);
            Put(w, PartKind.WallPlanter, 5f, 8f, 0f, 1.7f);
            Put(w, PartKind.BaobabTreeHouse, -3.4f, 3f, 160f, 2f);
            Put(w, PartKind.RopeBridge, 3.4f, -2.1f, 90f, 1.4f);
            Put(w, PartKind.Log, 5.6f, 2.4f, 60f, 2f);
            Put(w, PartKind.Log, -5.4f, -4.6f, 120f, 1.7f);
            Put(w, PartKind.Branch, 0.6f, 4.4f, 100f, 2f);
            Put(w, PartKind.CorkBark, 1.2f, -5.4f, 30f, 1.8f);
            Greenery(w, PartKind.Vine, 5, 1.6f, 2f);
            Greenery(w, PartKind.Bromeliad, 13, 1.4f, 2f);
            Greenery(w, PartKind.Fern, 20, 1.6f, 2f);
            Greenery(w, PartKind.Plant, 16, 1.5f, 2f);
            Greenery(w, PartKind.PitcherPlant, 3, 1.5f, 2f);
            Greenery(w, PartKind.MushroomLamp, 4, 1.2f, 1.8f);
            Greenery(w, PartKind.Rock, 9, 1f, 2f);
            Greenery(w, PartKind.MossPad, 8, 1.3f, 2f);
            return w;
        }

        /// <summary>A pagoda and a tea house on an island in a bend of the stream, with a moon bridge and a bamboo fence.</summary>
        private static World JapaneseGarden()
        {
            var w = Tank(202, Biome.Riverbank, 1f, TankLooks.ZenStyle, Library, RiverStones, 0);
            Put(w, PartKind.Pagoda, -5.2f, 3.6f, 160f, 1.3f);
            Put(w, PartKind.TeaHouse, 0.2f, -1.6f, 150f, 1.7f);
            Put(w, PartKind.MoonBridge, -5.8f, -2.2f, 0f, 1.9f);
            Put(w, PartKind.ZigzagBridge, 6.1f, 0.2f, 0f, 1.9f);
            Put(w, PartKind.ToriiGate, 6.1f, 3.4f, 0f, 1.7f);
            Line(w, PartKind.BambooFence, 3.6f, -5.1f, 8.4f, -5.1f, 1.2f);
            Line(w, PartKind.SteppingStones, 4.6f, -2f, 2.2f, -2.2f, 1.2f);
            Put(w, PartKind.StoneLantern, 3.8f, -3.4f, 0f, 1.7f);
            Put(w, PartKind.StoneLantern, -3f, -0.6f, 0f, 1.7f);
            Put(w, PartKind.StoneLantern, 4.4f, 3.2f, 0f, 1.7f);
            Put(w, PartKind.WallWaterfall, 0.4f, 5f, 0f, 1.4f);
            Greenery(w, PartKind.Fern, 18, 1.6f, 2f);
            Greenery(w, PartKind.Plant, 16, 1.4f, 2f);
            Greenery(w, PartKind.Rock, 12, 0.9f, 2f);
            Greenery(w, PartKind.MossPad, 9, 1.3f, 2f);
            Greenery(w, PartKind.BeachOrchid, 5, 1.3f, 1.8f);
            return w;
        }

        // ---------------------------------------------------------------- putting them together

        private static World Tank(ulong seed, Biome biome, float water, int style, byte room, byte wall, byte table)
        {
            var map = MapSettings.For(biome, seed);
            map.Plants = 1.6f;
            map.Water = water;
            var w = World.CreateTank(map, 0, 0);
            w.Style = (byte)style;
            w.Room = room;
            w.BackWall = wall;
            w.BackWallDeep = true;
            w.Table = table;
            w.TableAddOns = LampAndMug;
            return w;
        }

        private static PlacedPart Part(PartKind kind, float x, float z, float turn, float scale)
        {
            var info = Parts.Info(kind);
            return new PlacedPart { Kind = kind, X = x, Z = z, Rotation = Parts.NormaliseAngle(turn), Scale = scale, R = info.R, G = info.G, B = info.B };
        }

        /// <summary>Places one piece (a wall piece goes to the nearest spot on the back wall).</summary>
        private static bool Put(World w, PartKind kind, float x, float z, float turn, float scale)
        {
            var p = Part(kind, x, z, turn, scale);
            if (p.Info.OnBackWall) PartStore.ToBackWall(p, w.Terrain);
            var placed = w.Parts.Place(p, w.Terrain, out _);
            if (placed == null) return false;
            if (kind == PartKind.Vine) placed.Growth = 1f;
            return true;
        }

        private static void Line(World w, PartKind kind, float x0, float z0, float x1, float z1, float scale) =>
            Runs.Place(w.Parts, w.Terrain, Runs.Lay(Part(kind, x0, z0, 0f, scale), x0, z0, x1, z1, false), null, out _);

        /// <summary>Scatters plants, stones and the like over dry ground, wherever there is room.</summary>
        private static void Greenery(World w, PartKind kind, int count, float small, float big)
        {
            var rng = w.Random.Get("showcase");
            for (int tries = count * 12; count > 0 && tries > 0; tries--)
            {
                float x = rng.Range(-w.HalfSizeX, w.HalfSizeX), z = rng.Range(-w.HalfSizeZ, w.HalfSizeZ);
                float turn = rng.Range(0f, 360f), scale = rng.Range(small, big);
                if (w.Terrain.IsWater(x, z)) continue;
                if (Put(w, kind, x, z, turn, scale)) count--;
            }
        }
    }
}
