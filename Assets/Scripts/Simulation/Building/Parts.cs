using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The decoration and building parts a player can place in the tank. Never reorder: saves and
    /// blueprints store the number. Add new parts to the end.
    /// </summary>
    public enum PartKind : byte
    {
        Rock = 0,
        Slab = 1,
        Log = 2,
        Branch = 3,
        Hide = 4,
        Plant = 5,
        Fern = 6,
        MossPad = 7,
        Wall = 8,
        Pillar = 9,
        Platform = 10,
        Ramp = 11,
        // Frog playground pieces (Phase 5). Frogs ride them on their own; see Playground.
        Slide = 12,
        SpiralStairs = 13,
        AirTunnel = 14,
        Elevator = 15,
        Teleporter = 16,
        // Frog band (a stage and instruments) and rec room games. Frogs gather at them: see Playground.
        Stage = 17,
        Microphone = 18,
        Guitar = 19,
        BassGuitar = 20,
        DrumKit = 21,
        AirHockey = 22,
        Foosball = 23,
        PingPong = 24,
        CupPong = 25,
        SkeeBall = 26,
        // Paths (infrastructure part 2). They lie along the ground, can be drawn in runs, and frogs like walking on them.
        SteppingStones = 27,
        GravelPath = 28,
        PavedPath = 29,
        Boardwalk = 30,
        // Fences and gates (infrastructure part 3). Long along their own X like walls, drawn in runs;
        // a fence or wall between a frog's home and a rival is the edge of his territory.
        PicketFence = 31,
        RailFence = 32,
        IronFence = 33,
        Hedge = 34,
        Gate = 35,
        // Lights (infrastructure part 4). They glow when the room is dark, and insects gather round them at night.
        LampPost = 36,
        PathLight = 37,
        StringLights = 38,
        MushroomLamp = 39,
        // Walls and steps (infrastructure part 5). All take materials like the wall.
        TallWall = 40,
        RetainingWall = 41,
        ArchedWall = 42,
        RuinedWall = 43,
        Steps = 44,
        // Bricks and structures (infrastructure part 6). A single brick to build anything block by
        // block, a column and a roof, and bigger set pieces: a bridge, a well, an archway and a tower.
        Brick = 45,
        Column = 46,
        Roof = 47,
        Bridge = 48,
        Well = 49,
        Archway = 50,
        Tower = 51,
        // Climbing wall (room upgrades, Backdrops 2). They hang on the back wall, inside the glass, and
        // frogs climb up to them by themselves like playground pieces: see Playground.
        WallLedge = 52,
        VineNet = 53,
        WallPlanter = 54,
        // Wall features (buildable backdrop part 4): they hang on the back wall like the climbing wall
        // pieces, and each does something for the frogs.
        WallWaterfall = 55,
        WallCave = 56,
        BaskingRock = 57,
        CricketColony = 58,
        // Themed landmarks part 1: pyramids and temples. Frog-sized pieces inspired by ancient
        // Egypt and Mesoamerica; frogs climb them by themselves (see Playground).
        Pyramid = 59,
        Obelisk = 60,
        FrogSphinx = 61,
        SteppedTemple = 62,
        BallCourt = 63,
        // Themed landmarks part 2: the Japanese garden.
        Pagoda = 64,
        ToriiGate = 65,
        MoonBridge = 66,
        StoneLantern = 67,
        TeaHouse = 68,
        // Themed landmarks part 3: the Chinese garden.
        Pavilion = 69,
        MoonGate = 70,
        ZigzagBridge = 71,
        GreatWall = 72,
        Watchtower = 73,
        // Themed landmarks part 4: old churches.
        GothicChapel = 74,
        OnionChurch = 75,
        BellTower = 76,
        Cloister = 77,
        // Themed landmarks part 5: famous landmarks in miniature.
        LeaningTower = 78,
        LatticeTower = 79,
        ClockTower = 80,
        StandingStones = 81,
        ArenaRuin = 82,
        // Themed landmarks part 6, world tour: the Nordic lands.
        StaveChurch = 83,
        Longhouse = 84,
        Longship = 85,
        RuneStone = 86,
        FishingCabin = 87,
        // Themed landmarks part 7, world tour: the Middle East and North Africa.
        DomedPalace = 88,
        Minaret = 89,
        CourtyardFountain = 90,
        SoukStall = 91,
        DesertTent = 92,
        Windcatcher = 93,
        // Themed landmarks part 8, world tour: Mexico and Latin America.
        MissionChurch = 94,
        Hacienda = 95,
        PapelPicado = 96,
        AndeanTerraces = 97,
        // Themed landmarks part 9, world tour: Africa.
        StoneEnclosure = 98,
        ThatchedHut = 99,
        PaintedWall = 100,
        BaobabTreeHouse = 101,
        // Themed landmarks part 10, world tour: South and Southeast Asia.
        ChhatriPalace = 102,
        Stepwell = 103,
        StiltHouse = 104,
        TempleTower = 105,
        // Themed landmarks part 11, world tour: Europe and the Pacific.
        DutchWindmill = 106,
        SwissChalet = 107,
        GreekChapel = 108,
        VenetianBridge = 109,
        MoaiHeads = 110,
        OverwaterHut = 111,
        // Themed landmarks part 12: a Western frontier town.
        Saloon = 112,
        GeneralStore = 113,
        WaterTower = 114,
        HitchingRail = 115,
        FrontierChapel = 116,
        // Themed landmarks part 13: the wild West out on the open range.
        Saguaro = 117,
        Tumbleweeds = 118,
        CoveredWagon = 119,
        MineEntrance = 120,
        WindPump = 121,
        LogCabin = 122,
        Campfire = 123,
        // Phase 8 part 3: living plants.
        Vine = 124,
        // Phase 8 part 7: prey and where it hides.
        LeafLitter = 125,
        CorkBark = 126,
        FruitDish = 127,
        // Alternative reality, culture: made by sparked frogs only, not in the Build menu (see CultureState).
        PebbleStack = 128,
        PebbleSpiral = 129,
        ShellRing = 130,
        LeafFan = 131,
        InsectDish = 132,
        // Only expeditions find these (see ExpeditionBoard).
        Bromeliad = 133,
        Amber = 134,
        LivingStones = 135,
        DesertRose = 136,
        PitcherPlant = 137,
        Ammonite = 138,
        BeachOrchid = 139,
        ClamShell = 140,
        GlowFungus = 141,
        Geode = 142,
        // Frog derby (from save version 69).
        RaceFlag = 143,
        // Alternative reality, technology ages: built by frogs only (see TechState), in the order of Invention.
        FrogToolStone = 144,
        FrogHut = 145,
        FrogForge = 146,
        FrogWell = 147,
        FrogDynamo = 148,
        FrogLamp = 149,
        FrogComputer = 150,
        FrogThinker = 151,
        DreamStone = 152,
        // The last two pieces of the infrastructure list (from save version 78).
        RopeBridge = 153,
        Gazebo = 154,
        // The two fences the list left for later (from save version 80).
        WattleFence = 155,
        BambooFence = 156,
    }

    /// <summary>
    /// A snap point on a part, in the part's own space (before rotation and scale): where it is and
    /// which way it faces. Two parts snap together when a socket of one meets a socket of the other
    /// facing the opposite way.
    /// </summary>
    public struct Socket
    {
        public float X, Y, Z;
        /// <summary>Facing, as a direction on the ground (0,1 = forward, 1,0 = right).</summary>
        public float DirX, DirZ;

        public Socket(float x, float y, float z, float dirX, float dirZ)
        {
            X = x; Y = y; Z = z; DirX = dirX; DirZ = dirZ;
        }
    }

    /// <summary>What a kind of part is and does.</summary>
    public sealed class PartInfo
    {
        public PartKind Kind;
        public string Name;
        /// <summary>Plain words for the build panel.</summary>
        public string Description;
        /// <summary>Size in metres at scale 1: width (X), height (Y) and depth (Z).</summary>
        public float SizeX, SizeY, SizeZ;
        /// <summary>Default colour.</summary>
        public byte R, G, B;
        /// <summary>
        /// 0..1. How much shade it gives the ground under and around it: shaded ground stays up to
        /// 1.5 °C cooler than the room.
        /// </summary>
        public float Shade;
        /// <summary>Humidity points per second it adds around it (living plants and moss breathe out water).</summary>
        public float Damp;
        /// <summary>Frogs feel safe under or next to it: stress fades faster and comfort is a little higher.</summary>
        public bool Cover;
        /// <summary>Tree frogs like to sit up on it.</summary>
        public bool Perch;
        /// <summary>Other parts can be stacked on top of it.</summary>
        public bool Stackable;
        /// <summary>
        /// A path: it lies along the ground, following the slope under its whole footprint rather
        /// than just its middle, can be drawn in runs, and frogs like to walk along it.
        /// </summary>
        public bool Path;
        /// <summary>
        /// A fence (or hedge): drawn in runs, gets a gate by itself where a run crosses a path, and a
        /// territorial frog treats it as the edge of his patch. Gates are not fences: they let frogs through.
        /// </summary>
        public bool Fence;
        /// <summary>
        /// A light: how far (metres) it lights the ground at night and draws insects from. 0 = not a light.
        /// </summary>
        public float LightRange;
        /// <summary>How high the light itself is above the part's base, in metres at scale 1.</summary>
        public float LightY;
        /// <summary>
        /// It hangs on the back wall: it always faces out into the tank with its back against the back
        /// glass (see <see cref="PartStore.Snap"/>), and cannot stand on other parts.
        /// </summary>
        public bool OnBackWall;
        /// <summary>How many °C it warms the ground under and just in front of it above the room (a heated rock). 0 = none.</summary>
        public float Warmth;
        /// <summary>Frogs can drink from it (a waterfall's basin): thirsty frogs come to it as well as to pools.</summary>
        public bool Drink;
        /// <summary>A cricket colony: it lets out a grown cricket now and then by itself while the tank is short of food.</summary>
        public bool Colony;
        /// <summary>Snap points on its sides.</summary>
        public Socket[] Sockets;
        /// <summary>What it costs at normal size in money mode. Bigger parts cost more (by area).</summary>
        public float Cost = 10f;
    }

    /// <summary>One part placed in the tank. Saved.</summary>
    public sealed class PlacedPart
    {
        public int Id;
        public PartKind Kind;
        /// <summary>Centre of the part on the ground, in metres.</summary>
        public float X, Z;
        /// <summary>Turn around the vertical axis, in degrees (0 to 360).</summary>
        public float Rotation;
        /// <summary>Size compared to normal (0.5 to 2).</summary>
        public float Scale = 1f;
        /// <summary>The player's colour for it.</summary>
        public byte R, G, B;
        /// <summary>The part it sits on top of (0 = it stands on the ground).</summary>
        public int OnPartId;
        /// <summary>What it is made of (walls, posts, slabs, decks and ramps only; see <see cref="PartMaterials"/>). From save version 19.</summary>
        public PartMaterial Material;
        /// <summary>How its blocks are laid, where it is made of blocks. From save version 19.</summary>
        public PartPattern Pattern;
        /// <summary>
        /// How weathered it is, 0 (new) to 1 (mossy or rusty all over). Grows slowly in damp spots; only a
        /// look (see <see cref="Ageing"/>). From save version 27.
        /// </summary>
        public float Wear;
        /// <summary>The player froze its look: it no longer weathers. From save version 27.</summary>
        public bool KeepLook;
        /// <summary>
        /// Plants only (see <see cref="PlantLife"/>): how far it has grown, 0 to 1 (a vine's length, or how
        /// filled out a plant is). From save version 58. For a fruit dish: how far its fruit has rotted,
        /// 0 fresh to 1 spent (see <see cref="FruitFlies"/>), saved from version 61.
        /// </summary>
        public float Growth;
        /// <summary>Plants only: how healthy it is, 0 (sickly) to 1 (thriving). From save version 58.</summary>
        public float Vigor = 1f;
        /// <summary>Plants only: what is (or last was) wrong with it. From save version 58.</summary>
        public PlantTrouble Trouble;

        public PartInfo Info => Parts.Info(Kind);
        public float SizeX => Info.SizeX * Scale;
        public float SizeY => Info.SizeY * Scale;
        public float SizeZ => Info.SizeZ * Scale;

        public PlacedPart Clone() => (PlacedPart)MemberwiseClone();
    }

    /// <summary>
    /// The catalogue of parts and the geometry rules for placing them: snapping, stacking and
    /// whether a spot is allowed. No Unity code, so it is tested with the rest of the simulation.
    /// </summary>
    public static class Parts
    {
        public const float MinScale = 0.5f, MaxScale = 2f;
        /// <summary>Grid spacing for grid placement, in metres.</summary>
        public const float GridStep = 0.25f;
        /// <summary>Rotation step for grid placement, in degrees.</summary>
        public const float GridAngle = 45f;
        /// <summary>A socket this close to a matching socket snaps to it, in metres.</summary>
        public const float SnapRadius = 0.35f;
        /// <summary>Parts may touch: overlaps smaller than this are allowed, in metres.</summary>
        public const float Touch = 0.03f;

        private static Socket[] Sides(float x, float z) => new[]
        {
            new Socket(x, 0f, 0f, 1f, 0f), new Socket(-x, 0f, 0f, -1f, 0f),
            new Socket(0f, 0f, z, 0f, 1f), new Socket(0f, 0f, -z, 0f, -1f),
        };

        private static Socket[] Ends(float z) => new[] { new Socket(0f, 0f, z, 0f, 1f), new Socket(0f, 0f, -z, 0f, -1f) };

        public static readonly PartInfo[] All =
        {
            new PartInfo { Kind = PartKind.Rock, Cost = 8f, Name = "Rock", Description = "A rounded stone. Gives a little shade.",
                SizeX = 0.6f, SizeY = 0.4f, SizeZ = 0.5f, R = 120, G = 116, B = 108, Shade = 0.3f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Slab, Cost = 10f, Name = "Stone slab", Description = "A flat stone. Stack things on it or line them up.",
                SizeX = 1f, SizeY = 0.15f, SizeZ = 1f, R = 140, G = 134, B = 122, Shade = 0.5f, Stackable = true, Sockets = Sides(0.5f, 0.5f) },
            new PartInfo { Kind = PartKind.Log, Cost = 12f, Name = "Log", Description = "A fallen log. Frogs hide beside it; tree frogs sit on it.",
                SizeX = 0.35f, SizeY = 0.35f, SizeZ = 1.4f, R = 110, G = 80, B = 52, Shade = 0.4f, Cover = true, Perch = true, Sockets = Ends(0.7f) },
            new PartInfo { Kind = PartKind.Branch, Cost = 6f, Name = "Branch", Description = "A raised climbing branch. Tree frogs love a perch.",
                SizeX = 0.12f, SizeY = 0.9f, SizeZ = 1.6f, R = 128, G = 96, B = 64, Shade = 0.1f, Perch = true, Sockets = Ends(0.8f) },
            new PartInfo { Kind = PartKind.Hide, Cost = 15f, Name = "Hide", Description = "A little cave. Frogs calm down faster inside.",
                SizeX = 0.6f, SizeY = 0.35f, SizeZ = 0.6f, R = 150, G = 110, B = 80, Shade = 0.9f, Cover = true, Stackable = true, Sockets = Sides(0.3f, 0.3f) },
            new PartInfo { Kind = PartKind.Plant, Cost = 12f, Name = "Leafy plant", Description = "A broad-leaved plant. Shade, damp air, cover and a perch.",
                SizeX = 0.7f, SizeY = 0.8f, SizeZ = 0.7f, R = 60, G = 130, B = 55, Shade = 0.6f, Damp = 3f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Fern, Cost = 8f, Name = "Fern", Description = "A low feathery fern. Damp air and cover.",
                SizeX = 0.6f, SizeY = 0.4f, SizeZ = 0.6f, R = 70, G = 150, B = 70, Shade = 0.4f, Damp = 2f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.MossPad, Cost = 5f, Name = "Moss pad", Description = "A cushion of live moss. Keeps the air around it damp.",
                SizeX = 0.8f, SizeY = 0.08f, SizeZ = 0.8f, R = 80, G = 120, B = 50, Damp = 2.5f, Sockets = Sides(0.4f, 0.4f) },
            new PartInfo { Kind = PartKind.Wall, Cost = 10f, Name = "Wall", Description = "A stone wall section. Snaps end to end and to pillars.",
                SizeX = 1f, SizeY = 0.6f, SizeZ = 0.15f, R = 150, G = 140, B = 125, Shade = 0.3f, Sockets = new[] { new Socket(0.5f, 0f, 0f, 1f, 0f), new Socket(-0.5f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.Pillar, Cost = 6f, Name = "Pillar", Description = "A post. Walls and platforms snap to its sides.",
                SizeX = 0.2f, SizeY = 0.9f, SizeZ = 0.2f, R = 130, G = 120, B = 110, Stackable = true, Sockets = Sides(0.1f, 0.1f) },
            new PartInfo { Kind = PartKind.Platform, Cost = 14f, Name = "Platform", Description = "A wooden deck. Stack it on pillars or hides to build up.",
                SizeX = 1f, SizeY = 0.08f, SizeZ = 1f, R = 150, G = 115, B = 75, Shade = 0.7f, Cover = true, Stackable = true, Sockets = Sides(0.5f, 0.5f) },
            new PartInfo { Kind = PartKind.Ramp, Cost = 8f, Name = "Ramp", Description = "A sloping board from the ground up to a platform.",
                SizeX = 0.5f, SizeY = 0.35f, SizeZ = 1f, R = 150, G = 115, B = 75, Shade = 0.2f, Perch = true, Sockets = Ends(0.5f) },
            new PartInfo { Kind = PartKind.Slide, Cost = 30f, Name = "Slide", Description = "Playground. Frogs climb the ladder and slide down the front. Point it at a pool for a splash.",
                SizeX = 0.5f, SizeY = 1f, SizeZ = 2f, R = 225, G = 90, B = 60, Shade = 0.2f, Sockets = Ends(1f) },
            new PartInfo { Kind = PartKind.SpiralStairs, Cost = 35f, Name = "Spiral staircase", Description = "Playground. Frogs climb round and round to the top, look about, then leap off the front.",
                SizeX = 0.9f, SizeY = 1.4f, SizeZ = 0.9f, R = 160, G = 140, B = 120, Shade = 0.3f, Cover = true, Sockets = Ends(0.45f) },
            new PartInfo { Kind = PartKind.AirTunnel, Cost = 45f, Name = "Air tunnel", Description = "Playground. A fan sucks frogs in at the back and whooshes them out the front, tumbling. Uses a little power per ride.",
                SizeX = 0.45f, SizeY = 0.45f, SizeZ = 2.4f, R = 90, G = 170, B = 200, Shade = 0.3f, Sockets = Ends(1.2f) },
            new PartInfo { Kind = PartKind.Elevator, Cost = 60f, Name = "Elevator", Description = "Playground. A little lift that goes up to a lookout ledge and back down on its own. Holds three frogs, who may squabble over space. Uses power while frogs ride.",
                SizeX = 0.7f, SizeY = 1.6f, SizeZ = 0.7f, R = 200, G = 170, B = 70, Shade = 0.4f, Cover = true, Sockets = Ends(0.35f) },
            new PartInfo { Kind = PartKind.Teleporter, Cost = 80f, Name = "Teleporter pad", Description = "Playground. Place two: a frog that steps on one pops out of the other, anywhere in the tank. Pads pair up in the order you place them. Uses power per trip.",
                SizeX = 0.7f, SizeY = 0.1f, SizeZ = 0.7f, R = 150, G = 90, B = 220, Sockets = Ends(0.35f) },
            new PartInfo { Kind = PartKind.Stage, Cost = 50f, Name = "Stage", Description = "Frog band. A wooden stage with speakers and lights. Put a microphone, guitar, bass and drums on it: when every instrument has a frog, the band plays a song. Front is the audience side.",
                SizeX = 2.6f, SizeY = 0.12f, SizeZ = 1.6f, R = 60, G = 50, B = 48, Shade = 0.6f, Cover = true, Stackable = true, Sockets = Sides(1.3f, 0.8f) },
            new PartInfo { Kind = PartKind.Microphone, Cost = 20f, Name = "Microphone", Description = "Frog band. A frog sings into it. Its voice is its species' own call.",
                SizeX = 0.3f, SizeY = 0.15f, SizeZ = 0.45f, R = 40, G = 40, B = 44, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Guitar, Cost = 30f, Name = "Guitar", Description = "Frog band. An electric guitar and a little amp.",
                SizeX = 0.45f, SizeY = 0.25f, SizeZ = 0.5f, R = 200, G = 40, B = 40, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.BassGuitar, Cost = 30f, Name = "Bass guitar", Description = "Frog band. A bass guitar (four strings, long neck) and a little amp.",
                SizeX = 0.45f, SizeY = 0.25f, SizeZ = 0.5f, R = 40, G = 90, B = 200, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.DrumKit, Cost = 40f, Name = "Drum kit", Description = "Frog band. Bass drum, snare, toms and cymbals, with a stool.",
                SizeX = 0.75f, SizeY = 0.3f, SizeZ = 0.7f, R = 185, G = 30, B = 45, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.AirHockey, Cost = 45f, Name = "Air hockey", Description = "Rec room. Two frogs, one at each end, knock a puck about on a cushion of air. Uses power while they play.",
                SizeX = 0.7f, SizeY = 0.2f, SizeZ = 1.5f, R = 40, G = 110, B = 210, Shade = 0.3f, Sockets = Ends(0.75f) },
            new PartInfo { Kind = PartKind.Foosball, Cost = 40f, Name = "Foosball", Description = "Rec room. Two frogs spin the rods and kick the little ball about.",
                SizeX = 0.7f, SizeY = 0.24f, SizeZ = 1.4f, R = 150, G = 100, B = 60, Shade = 0.3f, Sockets = Ends(0.7f) },
            new PartInfo { Kind = PartKind.PingPong, Cost = 40f, Name = "Ping pong", Description = "Rec room. Two frogs knock a ball back and forth over the net.",
                SizeX = 0.8f, SizeY = 0.2f, SizeZ = 1.8f, R = 30, G = 110, B = 70, Shade = 0.4f, Sockets = Ends(0.9f) },
            new PartInfo { Kind = PartKind.CupPong, Cost = 30f, Name = "Cup pong", Description = "Rec room. Six red cups at each end. Two frogs take turns tossing a ball into the other's cups.",
                SizeX = 0.6f, SizeY = 0.2f, SizeZ = 1.6f, R = 120, G = 90, B = 60, Shade = 0.3f, Sockets = Ends(0.8f) },
            new PartInfo { Kind = PartKind.SkeeBall, Cost = 45f, Name = "Skee-ball", Description = "Rec room. A frog presses the big button, a ball rolls up the lane and flies at the hoops. One frog at a time. Uses power while it plays.",
                SizeX = 0.5f, SizeY = 0.5f, SizeZ = 1.6f, R = 220, G = 120, B = 30, Shade = 0.3f, Sockets = Ends(0.8f) },
            new PartInfo { Kind = PartKind.SteppingStones, Cost = 5f, Name = "Stepping stones", Description = "Path. Two flat stones set into the ground. Drag to lay a trail.",
                SizeX = 0.6f, SizeY = 0.05f, SizeZ = 0.6f, R = 132, G = 128, B = 120, Path = true, Sockets = Ends(0.3f) },
            new PartInfo { Kind = PartKind.GravelPath, Cost = 3f, Name = "Gravel path", Description = "Path. Loose pea gravel between wooden edging boards. Drag to lay a path.",
                SizeX = 0.6f, SizeY = 0.04f, SizeZ = 0.6f, R = 176, G = 166, B = 148, Path = true, Sockets = Ends(0.3f) },
            new PartInfo { Kind = PartKind.PavedPath, Cost = 6f, Name = "Paved path", Description = "Path. Laid blocks with a kerb each side; pick brick, cobble, slate or timber and a pattern. Drag to lay a path.",
                SizeX = 0.6f, SizeY = 0.05f, SizeZ = 0.6f, R = 150, G = 144, B = 134, Path = true, Sockets = Ends(0.3f) },
            new PartInfo { Kind = PartKind.Boardwalk, Cost = 8f, Name = "Boardwalk", Description = "Path. Planks on little posts; it stays level above water, so frogs can cross a pond without swimming. Drag to lay one.",
                SizeX = 0.6f, SizeY = 0.1f, SizeZ = 0.6f, R = 150, G = 112, B = 72, Path = true, Sockets = Ends(0.3f) },
            new PartInfo { Kind = PartKind.PicketFence, Cost = 6f, Name = "Picket fence", Description = "Fence. Painted pointed pickets on two rails. Drag to fence off a garden; a gate goes in where it crosses a path.",
                SizeX = 1f, SizeY = 0.35f, SizeZ = 0.06f, R = 236, G = 232, B = 220, Fence = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.RailFence, Cost = 5f, Name = "Rail fence", Description = "Fence. Rough split rails between round posts, like a farm field. Drag to lay a run.",
                SizeX = 1f, SizeY = 0.32f, SizeZ = 0.08f, R = 140, G = 104, B = 68, Fence = true, Perch = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.IronFence, Cost = 9f, Name = "Iron railings", Description = "Fence. Black iron bars with spear tips and little ball finials. Drag to lay a run.",
                SizeX = 1f, SizeY = 0.4f, SizeZ = 0.05f, R = 38, G = 38, B = 42, Fence = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.Hedge, Cost = 7f, Name = "Hedge", Description = "Fence. A clipped living hedge: shade, damp air and cover along its length. Drag to plant a row.",
                SizeX = 1f, SizeY = 0.4f, SizeZ = 0.28f, R = 58, G = 112, B = 48, Shade = 0.4f, Damp = 1f, Cover = true, Fence = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.Gate, Cost = 10f, Name = "Gate", Description = "A garden gate that snaps between fence pieces. Frogs (and you, walking in first person) go through it. Fence runs put one in by themselves where they cross a path.",
                SizeX = 1f, SizeY = 0.38f, SizeZ = 0.08f, R = 236, G = 232, B = 220, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.LampPost, Cost = 18f, Name = "Lamp post", Description = "Light. An old street lamp with a glass lantern. It glows when the room gets dark, and moths and crickets gather under it at night. Drag to line a path with them.",
                SizeX = 0.24f, SizeY = 1.1f, SizeZ = 0.24f, R = 36, G = 40, B = 38, LightRange = 2.2f, LightY = 0.98f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.PathLight, Cost = 6f, Name = "Path light", Description = "Light. A little capped post that lights the ground round it at night. Drag along a path to set a row of them.",
                SizeX = 0.12f, SizeY = 0.2f, SizeZ = 0.12f, R = 50, G = 52, B = 50, LightRange = 0.9f, LightY = 0.15f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.StringLights, Cost = 14f, Name = "String lights", Description = "Light. A strand of warm bulbs hung between two poles. Drag to string them across the tank, pole to pole.",
                SizeX = 2f, SizeY = 0.9f, SizeZ = 0.06f, R = 60, G = 50, B = 40, LightRange = 1.6f, LightY = 0.72f, Sockets = FenceEnds2 },
            new PartInfo { Kind = PartKind.MushroomLamp, Cost = 10f, Name = "Mushroom lamp", Description = "Light. A glowing toadstool with a spotted cap. Frogs like to sit beside it; at night it draws insects.",
                SizeX = 0.3f, SizeY = 0.3f, SizeZ = 0.3f, R = 210, G = 70, B = 60, Cover = true, LightRange = 1.1f, LightY = 0.22f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.TallWall, Cost = 16f, Name = "Tall wall", Description = "A wall twice as high: a courtyard, a castle, a maze. Takes any material. Drag to lay a run.",
                SizeX = 1f, SizeY = 1.2f, SizeZ = 0.2f, R = 150, G = 140, B = 125, Shade = 0.5f, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.RetainingWall, Cost = 14f, Name = "Retaining wall", Description = "A thick wall that holds up a raised bed of soil. Select it and press Fill terrace to raise the ground behind it (and behind the walls it joins) to its top.",
                SizeX = 1f, SizeY = 0.6f, SizeZ = 0.25f, R = 140, G = 132, B = 118, Shade = 0.3f, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.ArchedWall, Cost = 18f, Name = "Arched wall", Description = "A wall with an arch through it. Frogs (and you at frog size in first person) walk through the arch.",
                SizeX = 1f, SizeY = 0.9f, SizeZ = 0.18f, R = 160, G = 150, B = 135, Shade = 0.4f, Cover = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.RuinedWall, Cost = 10f, Name = "Ruined wall", Description = "An old broken wall with a ragged top and moss in the gaps. Tree frogs perch on the stumps.",
                SizeX = 1f, SizeY = 0.7f, SizeZ = 0.18f, R = 150, G = 145, B = 130, Shade = 0.3f, Perch = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.Steps, Cost = 12f, Name = "Steps", Description = "Three steps up, rising to the back. Walk up them in first person; put them against a terrace or a platform.",
                SizeX = 0.6f, SizeY = 0.45f, SizeZ = 0.75f, R = 150, G = 144, B = 134, Sockets = Ends(0.375f) },
            new PartInfo { Kind = PartKind.Brick, Cost = 1f, Name = "Brick", Description = "One brick. Bricks snap side by side and stack on each other, so you can build anything block by block (first person makes it easy).",
                SizeX = 0.24f, SizeY = 0.12f, SizeZ = 0.12f, R = 172, G = 84, B = 62, Stackable = true, Sockets = Sides(0.12f, 0.06f) },
            new PartInfo { Kind = PartKind.Column, Cost = 12f, Name = "Column", Description = "A classical column with a base and a capital. Put a platform or a roof on top of a few for a temple or a porch.",
                SizeX = 0.3f, SizeY = 1f, SizeZ = 0.3f, R = 214, G = 206, B = 190, Stackable = true, Sockets = Sides(0.15f, 0.15f) },
            new PartInfo { Kind = PartKind.Roof, Cost = 16f, Name = "Roof", Description = "A pitched tiled roof. Stand it on a platform, a tower or the ground; frogs shelter under it. Takes any material (brick = clay tiles, slate = slates, timber = shingles).",
                SizeX = 1f, SizeY = 0.45f, SizeZ = 1f, R = 168, G = 78, B = 56, Shade = 0.8f, Cover = true, Sockets = Sides(0.5f, 0.5f) },
            new PartInfo { Kind = PartKind.Bridge, Cost = 30f, Name = "Bridge", Description = "A humpbacked footbridge with low walls. Lay it across a stream: frogs like it as much as a path and walk over the top.",
                SizeX = 0.6f, SizeY = 0.4f, SizeZ = 1.8f, R = 150, G = 142, B = 128, Shade = 0.3f, Path = true, Sockets = Ends(0.9f) },
            new PartInfo { Kind = PartKind.Well, Cost = 35f, Name = "Well", Description = "A round stone well with a little roof and a bucket. Damp air around it; frogs sit in its shade.",
                SizeX = 0.6f, SizeY = 0.8f, SizeZ = 0.6f, R = 140, G = 134, B = 122, Shade = 0.5f, Damp = 1.5f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Archway, Cost = 22f, Name = "Archway", Description = "A free-standing gateway arch. Frogs, and you in first person at either size, walk through it. Put one where a path crosses a wall.",
                SizeX = 1f, SizeY = 1.2f, SizeZ = 0.3f, R = 160, G = 150, B = 135, Shade = 0.2f, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.Tower, Cost = 60f, Name = "Tower", Description = "A round castle tower with battlements, slit windows and a door. Tree frogs perch on it; stack a roof or a lamp on top.",
                SizeX = 0.8f, SizeY = 1.8f, SizeZ = 0.8f, R = 150, G = 142, B = 128, Shade = 0.6f, Cover = true, Perch = true, Stackable = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.WallLedge, Cost = 40f, Name = "Wall ledge", Description = "Climbing wall. A mossy shelf high on the back wall with a vine up to it. Frogs climb up, sit and look out over the tank, then leap down.",
                SizeX = 1f, SizeY = 2.2f, SizeZ = 0.6f, R = 128, G = 118, B = 104, Shade = 0.3f, OnBackWall = true, Sockets = new[] { new Socket(0.5f, 0f, 0f, 1f, 0f), new Socket(-0.5f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.VineNet, Cost = 45f, Name = "Vine net", Description = "Climbing wall. A net of vines across the back wall. Frogs climb up one side, clamber across and climb down the other.",
                SizeX = 2f, SizeY = 1.8f, SizeZ = 0.3f, R = 112, G = 86, B = 58, Shade = 0.2f, OnBackWall = true, Sockets = new[] { new Socket(1f, 0f, 0f, 1f, 0f), new Socket(-1f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.WallPlanter, Cost = 35f, Name = "Wall planter", Description = "Climbing wall. A bark pocket of ferns on the back wall, with a twig ladder. Frogs climb in to rest hidden in the leaves. Keeps the air damp.",
                SizeX = 0.9f, SizeY = 1.7f, SizeZ = 0.55f, R = 120, G = 88, B = 60, Shade = 0.4f, Damp = 2f, Cover = true, OnBackWall = true, Sockets = new[] { new Socket(0.45f, 0f, 0f, 1f, 0f), new Socket(-0.45f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.WallWaterfall, Cost = 90f, Name = "Wall waterfall", Description = "Wall feature. Water spills from a rock lip into a basin at its foot. Thirsty frogs drink there, bored ones sit under the spray, and it keeps the whole corner damp.",
                SizeX = 1.4f, SizeY = 2.4f, SizeZ = 0.8f, R = 120, G = 118, B = 112, Shade = 0.3f, Damp = 5f, Drink = true, OnBackWall = true, Sockets = new[] { new Socket(0.7f, 0f, 0f, 1f, 0f), new Socket(-0.7f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.WallCave, Cost = 60f, Name = "Wall cave", Description = "Wall feature. A dark rock hollow at the foot of the wall. Shy frogs crawl in to hide and nap; cool and safe inside.",
                SizeX = 1.4f, SizeY = 1.1f, SizeZ = 0.9f, R = 112, G = 106, B = 100, Shade = 0.8f, Damp = 0.5f, Cover = true, OnBackWall = true, Sockets = new[] { new Socket(0.7f, 0f, 0f, 1f, 0f), new Socket(-0.7f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.BaskingRock, Cost = 70f, Name = "Basking rock", Description = "Wall feature. A flat rock shelf on the wall with a heating cable inside. Frogs climb up and bask; the ground in front of it stays a few degrees warmer.",
                SizeX = 1.2f, SizeY = 1.3f, SizeZ = 0.75f, R = 150, G = 120, B = 96, Warmth = 3f, Perch = true, OnBackWall = true, Sockets = new[] { new Socket(0.6f, 0f, 0f, 1f, 0f), new Socket(-0.6f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.CricketColony, Cost = 120f, Name = "Cricket colony", Description = "Wall feature. A bark box where crickets breed. While there are too few crickets for the frogs, a grown one climbs out every half minute: no refilling, ever.",
                SizeX = 0.8f, SizeY = 1.2f, SizeZ = 0.5f, R = 118, G = 86, B = 58, Colony = true, OnBackWall = true, Sockets = new[] { new Socket(0.4f, 0f, 0f, 1f, 0f), new Socket(-0.4f, 0f, 0f, -1f, 0f) } },
            new PartInfo { Kind = PartKind.Pyramid, Cost = 150f, Name = "Pyramid", Description = "Landmark. A desert pyramid of stone blocks with a gold capstone. Bored frogs climb to the top, sit a while and slide down the side; shy ones hide in the doorway.",
                SizeX = 2.4f, SizeY = 1.5f, SizeZ = 2.4f, R = 214, G = 190, B = 140, Shade = 0.7f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Obelisk, Cost = 40f, Name = "Obelisk", Description = "Landmark. A tall stone needle with a gold tip, carved with little frog pictures. Line a path with a pair of them.",
                SizeX = 0.3f, SizeY = 1.6f, SizeZ = 0.3f, R = 200, G = 176, B = 132, Shade = 0.1f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogSphinx, Cost = 90f, Name = "Frog sphinx", Description = "Landmark. A great stone frog lying on a plinth in a striped headcloth, grinning. Frogs climb up and sit on its back.",
                SizeX = 0.7f, SizeY = 0.65f, SizeZ = 1.3f, R = 206, G = 182, B = 136, Shade = 0.4f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.SteppedTemple, Cost = 160f, Name = "Stepped temple", Description = "Landmark. A temple pyramid of five painted tiers (inspired by Aztec and Maya temples) with a steep stair to a little shrine on top. Frogs climb the stair and rest in the shrine.",
                SizeX = 2.2f, SizeY = 1.6f, SizeZ = 2.2f, R = 196, G = 186, B = 164, Shade = 0.7f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.BallCourt, Cost = 80f, Name = "Ball court", Description = "Landmark. A long court between sloping stone banks, with a stone ring on each. Two frogs bump a rubber ball back and forth; through a ring wins the point.",
                SizeX = 1f, SizeY = 0.55f, SizeZ = 1.8f, R = 190, G = 176, B = 150, Shade = 0.2f, Sockets = Ends(0.9f) },
            new PartInfo { Kind = PartKind.Pagoda, Cost = 140f, Name = "Pagoda", Description = "Landmark. A five-storey red pagoda with curved tiled roofs and a bronze spire (inspired by Japanese temple towers). Bored frogs hop up it from roof to roof and leap off the top.",
                SizeX = 1f, SizeY = 2.6f, SizeZ = 1f, R = 178, G = 52, B = 38, Shade = 0.6f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.ToriiGate, Cost = 30f, Name = "Torii gate", Description = "Landmark. A red gate like those at Japanese shrines. Frogs, and you in first person, walk through it; stand one over a path.",
                SizeX = 1.1f, SizeY = 1.3f, SizeZ = 0.2f, R = 196, G = 52, B = 36, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.MoonBridge, Cost = 45f, Name = "Moon bridge", Description = "Landmark. A tall round wooden bridge with red railings. Over a pond, it and its reflection make a full moon. Frogs walk up and over it like a path.",
                SizeX = 0.45f, SizeY = 0.6f, SizeZ = 1.6f, R = 186, G = 50, B = 38, Shade = 0.2f, Path = true, Sockets = Ends(0.8f) },
            new PartInfo { Kind = PartKind.StoneLantern, Cost = 20f, Name = "Stone lantern", Description = "Landmark and light. A Japanese stone garden lantern with a curled roof. Its windows glow at night and draw insects.",
                SizeX = 0.3f, SizeY = 0.6f, SizeZ = 0.3f, R = 150, G = 148, B = 142, LightRange = 1.3f, LightY = 0.4f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.TeaHouse, Cost = 110f, Name = "Tea house", Description = "Landmark. A little tea house on short posts with paper screens and a curved roof. Frogs sit on the veranda; shy ones shelter underneath.",
                SizeX = 1.3f, SizeY = 1f, SizeZ = 1f, R = 214, G = 200, B = 170, Shade = 0.8f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Pavilion, Cost = 100f, Name = "Garden pavilion", Description = "Landmark. A six-sided pavilion on red columns with benches and an upswept tiled roof (inspired by Chinese garden pavilions). Frogs hop in and sit on the benches in the shade.",
                SizeX = 1.2f, SizeY = 1.3f, SizeZ = 1.2f, R = 176, G = 48, B = 36, Shade = 0.7f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.MoonGate, Cost = 50f, Name = "Moon gate", Description = "Landmark. A white garden wall with a perfectly round doorway and a tiled top. Frogs hop through the circle; draw a run of it as a garden wall.",
                SizeX = 1.2f, SizeY = 1f, SizeZ = 0.24f, R = 232, G = 226, B = 212, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.ZigzagBridge, Cost = 40f, Name = "Zigzag bridge", Description = "Landmark. A low plank bridge that zigzags across water, with red rails. Frogs walk over it like a path (the old saying is that spirits only go in straight lines).",
                SizeX = 0.86f, SizeY = 0.17f, SizeZ = 1.8f, R = 150, G = 112, B = 72, Path = true, Sockets = Ends(0.9f) },
            new PartInfo { Kind = PartKind.GreatWall, Cost = 45f, Name = "Great wall section", Description = "Landmark. A stretch of battlemented stone wall with a walkway on top (inspired by the Great Wall of China). Draw it in long runs over hills; it marks territory like other walls.",
                SizeX = 1f, SizeY = 0.85f, SizeZ = 0.35f, R = 170, G = 160, B = 140, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.Watchtower, Cost = 90f, Name = "Watchtower", Description = "Landmark. A square stone watchtower with a little red lookout on top. Frogs climb up to the lookout and gaze over the tank; shy ones hide in the doorway. Stand one in a wall run.",
                SizeX = 0.7f, SizeY = 1.4f, SizeZ = 0.7f, R = 168, G = 158, B = 138, Shade = 0.5f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.GothicChapel, Cost = 160f, Name = "Gothic chapel", Description = "Landmark. A small stone chapel (inspired by old Gothic churches) with pointed windows, buttresses, a rose window of coloured glass and a spire with a cross. Frogs climb a buttress and sit on the roof ridge; shy ones shelter inside.",
                SizeX = 1.1f, SizeY = 2f, SizeZ = 1.8f, R = 196, G = 188, B = 172, Shade = 0.9f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.OnionChurch, Cost = 170f, Name = "Onion-dome church", Description = "Landmark. A white church with a big blue onion dome and four little gold ones (inspired by old Russian Orthodox churches), each crowned with a three-bar Orthodox cross. Shy frogs shelter inside.",
                SizeX = 1.2f, SizeY = 1.9f, SizeZ = 1.6f, R = 238, G = 234, B = 224, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.BellTower, Cost = 90f, Name = "Bell tower", Description = "Landmark. A square stone bell tower (inspired by old Italian church towers) with a bronze bell in its open belfry and a cross on top. Bored frogs climb up and sit by the bell.",
                SizeX = 0.6f, SizeY = 1.8f, SizeZ = 0.6f, R = 214, G = 196, B = 168, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Cloister, Cost = 50f, Name = "Cloister arches", Description = "Landmark. A covered walk with round arches on slim columns, like those round monastery gardens. Draw it in runs round a garden; frogs walk and shelter under it.",
                SizeX = 1f, SizeY = 0.68f, SizeZ = 0.5f, R = 226, G = 218, B = 200, Shade = 0.8f, Cover = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.LeaningTower, Cost = 150f, Name = "Leaning tower", Description = "Landmark. A round marble bell tower with six storeys of arcades, leaning over (inspired by the famous one in Pisa). Bold frogs climb up and walk round its galleries.",
                SizeX = 0.9f, SizeY = 2.2f, SizeZ = 0.8f, R = 240, G = 234, B = 220, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.LatticeTower, Cost = 150f, Name = "Iron lattice tower", Description = "Landmark. A tall tower of criss-cross ironwork on four curving legs (inspired by the famous one in Paris), with a beacon that shines at night. Frogs climb a leg to the first deck.",
                SizeX = 1f, SizeY = 2.6f, SizeZ = 1f, R = 120, G = 92, B = 66, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.ClockTower, Cost = 140f, Name = "Clock tower", Description = "Landmark. A tall clock tower with a clock face on every side (inspired by the famous one in London). Its hands show the real time, and the faces glow at night.",
                SizeX = 0.6f, SizeY = 2.4f, SizeZ = 0.6f, R = 214, G = 196, B = 150, Shade = 0.2f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.StandingStones, Cost = 110f, Name = "Standing stones", Description = "Landmark. A ring of great standing stones with lintels across their tops (inspired by the famous ring on Salisbury Plain). Frogs wander in and sit on the altar stone in the middle.",
                SizeX = 2f, SizeY = 0.8f, SizeZ = 2f, R = 176, G = 172, B = 160, Shade = 0.2f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.ArenaRuin, Cost = 170f, Name = "Arena ruin", Description = "Landmark. A ruined oval arena with tiers of arches, crumbled at the front (inspired by the famous one in Rome). Frogs walk in through an arch and run laps of the sandy floor.",
                SizeX = 2.2f, SizeY = 1f, SizeZ = 1.8f, R = 222, G = 206, B = 172, Shade = 0.3f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.StaveChurch, Cost = 160f, Name = "Stave church", Description = "Landmark. A dark wooden church with tiers of steep shingle roofs, carved dragon heads and a cross on its little tower (inspired by the stave churches of Norway). Shy frogs shelter in its gallery.",
                SizeX = 1f, SizeY = 1.9f, SizeZ = 1.2f, R = 92, G = 60, B = 40, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Longhouse, Cost = 110f, Name = "Viking longhouse", Description = "Landmark. A long plank hall under a thick grassy turf roof, with carved boards crossed at each end. Frogs climb onto the turf and sit along the ridge; shy ones shelter inside.",
                SizeX = 0.9f, SizeY = 0.85f, SizeZ = 1.8f, R = 120, G = 84, B = 56, Shade = 0.9f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Longship, Cost = 120f, Name = "Longship", Description = "Landmark. A Viking longship with a dragon-head prow, a row of painted shields and a striped sail. Put it on a pond and it floats; frogs climb aboard and sit on the deck.",
                SizeX = 0.95f, SizeY = 0.95f, SizeZ = 1.8f, R = 150, G = 108, B = 70, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.RuneStone, Cost = 30f, Name = "Rune stone", Description = "Landmark. A tall granite slab with a red serpent band of runes carved round its edge and a cross in the middle, like the old stones of Sweden and Denmark.",
                SizeX = 0.4f, SizeY = 0.7f, SizeZ = 0.14f, R = 168, G = 160, B = 150, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FishingCabin, Cost = 90f, Name = "Red fishing cabin", Description = "Landmark. A red cabin with white trim on stilts at the water's edge (inspired by the fishermen's cabins of the Norwegian coast), with a deck and a rack of drying fish. Frogs sit at the edge of the deck as if fishing; its windows glow at night.",
                SizeX = 1f, SizeY = 0.9f, SizeZ = 1f, R = 168, G = 40, B = 32, Shade = 0.8f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.DomedPalace, Cost = 170f, Name = "Domed palace", Description = "Landmark. A pale palace with pointed windows, a tall tiled entrance, a great turquoise dome with a gold crescent and four little white domes (inspired by Persian and Arab palaces and mosques). Shy frogs shelter inside.",
                SizeX = 1.6f, SizeY = 1.45f, SizeZ = 1.4f, R = 234, G = 222, B = 196, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Minaret, Cost = 80f, Name = "Minaret", Description = "Landmark. A slender tower with bands of blue tile, two balconies and a gold crescent on top, like those beside mosques. Frogs climb up and walk round the balcony.",
                SizeX = 0.4f, SizeY = 2.2f, SizeZ = 0.4f, R = 236, G = 226, B = 204, Shade = 0.2f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.CourtyardFountain, Cost = 120f, Name = "Courtyard fountain", Description = "Landmark. A tiled courtyard with an eight-sided fountain under horseshoe arches (inspired by Moorish and Moroccan courtyards). Thirsty frogs drink from it, and it keeps the air damp.",
                SizeX = 1.4f, SizeY = 0.75f, SizeZ = 1.4f, R = 238, G = 230, B = 214, Shade = 0.3f, Damp = 3f, Drink = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.SoukStall, Cost = 50f, Name = "Souk stall", Description = "Landmark. A market stall with a striped awning, cones of coloured spices, rugs and brass lanterns that glow at night. Frogs hop up and sit among the spices.",
                SizeX = 0.8f, SizeY = 0.8f, SizeZ = 0.6f, R = 176, G = 128, B = 80, Shade = 0.5f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.DesertTent, Cost = 60f, Name = "Desert tent", Description = "Landmark. A long low tent of dark woven goat hair on poles, with a rug and cushions inside (inspired by Bedouin tents). Frogs lounge on the cushions in the shade.",
                SizeX = 1.2f, SizeY = 0.53f, SizeZ = 0.9f, R = 62, G = 50, B = 44, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Windcatcher, Cost = 70f, Name = "Windcatcher", Description = "Landmark. A tall mud-brick tower with a slotted top that catches the breeze (inspired by the windcatchers of Persian desert towns). It keeps the air around it cool.",
                SizeX = 0.5f, SizeY = 1.5f, SizeZ = 0.5f, R = 200, G = 166, B = 120, Shade = 1.2f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.MissionChurch, Cost = 150f, Name = "Mission church", Description = "Landmark. A whitewashed adobe church with a curved front, buttresses and a bell gable of three bronze bells under a cross (inspired by the old Spanish missions of Mexico and California). Shy frogs shelter inside.",
                SizeX = 1.2f, SizeY = 1.5f, SizeZ = 1.6f, R = 240, G = 230, B = 210, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Hacienda, Cost = 160f, Name = "Hacienda", Description = "Landmark. A ranch house of three white wings with red tile roofs round a courtyard, a porch of wooden posts and a fountain of blue-and-white tiles. Thirsty frogs drink at the fountain and sit on its rim; shy ones shelter under the porch.",
                SizeX = 1.6f, SizeY = 0.8f, SizeZ = 1.3f, R = 242, G = 234, B = 218, Shade = 0.8f, Cover = true, Damp = 2f, Drink = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.PapelPicado, Cost = 18f, Name = "Papel picado", Description = "Light. Strings of bright cut-paper flags, as hung for fiestas in Mexico, with little bulbs between them that glow at night. Drag to string them across the tank, pole to pole.",
                SizeX = 2f, SizeY = 0.9f, SizeZ = 0.06f, R = 90, G = 70, B = 50, LightRange = 1.4f, LightY = 0.7f, Sockets = FenceEnds2 },
            new PartInfo { Kind = PartKind.AndeanTerraces, Cost = 120f, Name = "Andean terraces", Description = "Landmark. Curving dry-stone farm terraces stepping up a hillside, with crop rows on each level, a stone stair up the middle and a llama at the top (inspired by the terraces of the Andes). Frogs climb the stair to the top.",
                SizeX = 1.6f, SizeY = 0.95f, SizeZ = 1.4f, R = 150, G = 140, B = 124, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.StoneEnclosure, Cost = 160f, Name = "Stone enclosure", Description = "Landmark. A great curving wall of dry-laid granite with a chevron band, round a tall conical stone tower (inspired by the Great Enclosure of Great Zimbabwe). Frogs walk in and sit on the stone platform in the middle.",
                SizeX = 2f, SizeY = 0.9f, SizeZ = 1.6f, R = 184, G = 168, B = 148, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.ThatchedHut, Cost = 60f, Name = "Round thatched hut", Description = "Landmark. A round mud-walled hut with a painted band and a tall cone of golden thatch (inspired by the rondavels of southern Africa). Shy frogs shelter inside.",
                SizeX = 0.75f, SizeY = 0.8f, SizeZ = 0.75f, R = 186, G = 112, B = 76, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.PaintedWall, Cost = 25f, Name = "Painted wall", Description = "Landmark. A wall painted with bold geometric shapes outlined in black (inspired by the house painting of Ndebele women in South Africa). Drag to draw it in a run, like garden walls.",
                SizeX = 1f, SizeY = 0.6f, SizeZ = 0.12f, R = 244, G = 240, B = 232, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.BaobabTreeHouse, Cost = 140f, Name = "Baobab tree house", Description = "Landmark. A huge bottle-shaped baobab tree with a little thatched hut on a deck among its stubby branches and a rope ladder down the front. Frogs climb up and sit on the deck.",
                SizeX = 1.2f, SizeY = 1.6f, SizeZ = 1.2f, R = 158, G = 134, B = 118, Shade = 0.8f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.ChhatriPalace, Cost = 180f, Name = "Palace with chhatris", Description = "Landmark. A pink sandstone palace with rows of arched windows and little balconies, a white dome and domed pavilions (chhatris) at its corners (inspired by the palaces of Rajasthan). Frogs climb the front stair to the roof terrace; shy ones shelter below.",
                SizeX = 1.6f, SizeY = 1.4f, SizeZ = 1.3f, R = 222, G = 160, B = 130, Shade = 0.9f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Stepwell, Cost = 130f, Name = "Stepwell", Description = "Landmark. A square stone tank with rings of steps going down on every side to water at the bottom (inspired by the stepwells of India). Thirsty frogs hop down the steps to drink, and it keeps the air damp.",
                SizeX = 1.4f, SizeY = 0.7f, SizeZ = 1.4f, R = 214, G = 182, B = 140, Shade = 0.2f, Damp = 3f, Drink = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.StiltHouse, Cost = 100f, Name = "Thai stilt house", Description = "Landmark. A teak house raised on stilts, with a veranda, a ladder and a steep two-tier red roof with curling gold finials (inspired by traditional Thai houses). Frogs climb to the veranda; shy ones shelter underneath.",
                SizeX = 1f, SizeY = 1.1f, SizeZ = 1f, R = 168, G = 110, B = 70, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.TempleTower, Cost = 180f, Name = "Temple tower", Description = "Landmark. Three stepped sandstone terraces with a tall lotus-bud tower in the middle and four smaller ones at the corners (inspired by Angkor Wat in Cambodia). Frogs climb the steep front stair to the top terrace.",
                SizeX = 1.4f, SizeY = 1.8f, SizeZ = 1.4f, R = 190, G = 176, B = 150, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.DutchWindmill, Cost = 150f, Name = "Dutch windmill", Description = "Landmark. A tall eight-sided windmill with a wooden gallery round its middle and four great sails that turn slowly in the breeze. Frogs climb the ladder and walk round the gallery.",
                SizeX = 1.3f, SizeY = 1.7f, SizeZ = 0.95f, R = 70, G = 80, B = 72, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.SwissChalet, Cost = 120f, Name = "Swiss chalet", Description = "Landmark. A pine chalet on a stone ground floor, with a wide low roof, green shutters and a balcony full of red flowers (inspired by the chalets of the Alps). Frogs climb the outside stair to the balcony; shy ones shelter inside.",
                SizeX = 1.1f, SizeY = 1f, SizeZ = 1f, R = 176, G = 120, B = 70, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.GreekChapel, Cost = 90f, Name = "Greek island chapel", Description = "Landmark. A little whitewashed chapel with a blue barrel roof, a blue dome with a cross and a bell gable (inspired by the chapels of the Greek islands). Shy frogs shelter inside.",
                SizeX = 0.8f, SizeY = 1.1f, SizeZ = 0.9f, R = 250, G = 250, B = 246, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.VenetianBridge, Cost = 60f, Name = "Venetian bridge", Description = "Landmark. A white stone footbridge with a single arch, a stepped deck up and over, balustrades and little lamps that glow at night (inspired by the bridges of Venice). Frogs hop up the steps and over it like a path.",
                SizeX = 0.5f, SizeY = 0.65f, SizeZ = 1.4f, R = 214, G = 200, B = 176, Shade = 0.2f, Path = true, Sockets = Ends(0.7f) },
            new PartInfo { Kind = PartKind.MoaiHeads, Cost = 110f, Name = "Moai heads", Description = "Landmark. Three great stone heads with heavy brows and red topknots, standing in a row on a stone platform (inspired by the moai of Rapa Nui, Easter Island). Frogs hop up and sit at their feet.",
                SizeX = 1.4f, SizeY = 0.95f, SizeZ = 0.45f, R = 120, G = 112, B = 106, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.OverwaterHut, Cost = 100f, Name = "Overwater hut", Description = "Landmark. A thatched hut on tall stilts with a deck all round and a ladder down to the water (inspired by the overwater huts of Polynesia). Build it in a pond. Frogs climb up and sit on the deck; its lantern glows at night.",
                SizeX = 0.9f, SizeY = 1.05f, SizeZ = 0.9f, R = 214, G = 186, B = 140, Shade = 0.8f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Saloon, Cost = 150f, Name = "Saloon", Description = "Landmark. A two-storey timber saloon with a tall false front, swinging half-doors, a porch, and a balcony along the upper floor with a stair up the side. Frogs climb to the balcony; shy ones shelter inside. Its porch lamp glows at night.",
                SizeX = 1.3f, SizeY = 1.3f, SizeZ = 1f, R = 168, G = 132, B = 98, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.GeneralStore, Cost = 130f, Name = "General store and sheriff's office", Description = "Landmark. Two timber shops under their own false fronts: a general store with barrels and crates on the porch, and a sheriff's office with a barred window and a gold star. Frogs sit on the barrels; shy ones shelter inside.",
                SizeX = 1.5f, SizeY = 0.9f, SizeZ = 0.9f, R = 186, G = 150, B = 112, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.WaterTower, Cost = 90f, Name = "Water tower", Description = "Landmark. A round wooden water tank bound with iron hoops, high on a braced timber trestle, with a ladder up to the walkway round it and a spout for the trains. Frogs climb up and sit on the walkway.",
                SizeX = 0.7f, SizeY = 1.4f, SizeZ = 0.7f, R = 150, G = 112, B = 80, Shade = 0.4f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.HitchingRail, Cost = 15f, Name = "Hitching rail", Description = "Landmark. A length of plank boardwalk with a hitching rail along the front, as outside every shop in a frontier town. Drag it out in runs along the street.",
                SizeX = 1f, SizeY = 0.28f, SizeZ = 0.3f, R = 170, G = 140, B = 104, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.FrontierChapel, Cost = 110f, Name = "Frontier chapel", Description = "Landmark. A little white clapboard chapel with a steep shingle roof and a bell tower over the door, topped with a steeple and a cross. Shy frogs shelter inside.",
                SizeX = 0.8f, SizeY = 1.4f, SizeZ = 1.1f, R = 246, G = 244, B = 236, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Saguaro, Cost = 40f, Name = "Saguaro cacti", Description = "Landmark. A tall ribbed saguaro cactus with its arms raised and flowers on its tips, with a barrel cactus and a prickly pear at its foot.",
                SizeX = 0.6f, SizeY = 1.1f, SizeZ = 0.5f, R = 110, G = 150, B = 92, Shade = 0.2f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Tumbleweeds, Cost = 30f, Name = "Tumbleweeds", Description = "Landmark. A strip of dry desert scrub with a dead bush, a bleached skull on a rock, and a tumbleweed that rolls to and fro in the wind.",
                SizeX = 1.2f, SizeY = 0.3f, SizeZ = 0.5f, R = 214, G = 186, B = 140, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.CoveredWagon, Cost = 90f, Name = "Covered wagon", Description = "Landmark. A pioneer's wagon with a white canvas cover, big spoked wheels and a lantern at the back. Frogs climb in at the back and ride along; shy ones shelter inside.",
                SizeX = 1f, SizeY = 0.6f, SizeZ = 0.55f, R = 238, G = 232, B = 214, Shade = 0.6f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.MineEntrance, Cost = 120f, Name = "Mine entrance", Description = "Landmark. A timber-framed tunnel dug into a rocky hill, with rails running out of it and an ore cart full of rock (and a little gold). Frogs hop into the cart; shy ones shelter in the tunnel. Its lantern glows at night.",
                SizeX = 1.2f, SizeY = 0.7f, SizeZ = 0.9f, R = 200, G = 150, B = 108, Shade = 0.7f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.WindPump, Cost = 100f, Name = "Wind pump", Description = "Landmark. A ranch wind pump: a steel lattice tower whose bladed wheel spins in the wind, pumping water into a trough at its foot. Thirsty frogs drink from the trough.",
                SizeX = 0.7f, SizeY = 1.5f, SizeZ = 0.8f, R = 196, G = 196, B = 190, Shade = 0.2f, Damp = 1.5f, Drink = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.LogCabin, Cost = 130f, Name = "Log cabin", Description = "Landmark. A homesteader's cabin of round logs with a stone chimney, a porch with a rocking chair and a woodpile. Frogs sit on the woodpile; shy ones shelter inside. Its windows glow at night.",
                SizeX = 1.1f, SizeY = 0.85f, SizeZ = 0.9f, R = 176, G = 130, B = 92, Shade = 0.9f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Campfire, Cost = 40f, Name = "Campfire", Description = "Landmark. A campfire in a ring of stones with a pot on a tripod and logs to sit on. It lights the ground at night, warms the ground round it, and frogs sit by the fire.",
                SizeX = 0.7f, SizeY = 0.35f, SizeZ = 0.7f, R = 150, G = 110, B = 80, LightRange = 1.2f, LightY = 0.12f, Warmth = 3f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Vine, Cost = 10f, Name = "Climbing vine", Description = "A young vine. It grows longer over time, faster in good light, and reaches toward the nearest lamp. Trim it to keep it tidy. A perch once grown.",
                SizeX = 0.35f, SizeY = 1.2f, SizeZ = 0.35f, R = 70, G = 140, B = 60, Shade = 0.25f, Damp = 1f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.LeafLitter, Cost = 4f, Name = "Leaf litter", Description = "A scatter of dry leaves. Crickets creep under it by day, springtails and isopods love it, and frogs walk right over it.",
                SizeX = 0.8f, SizeY = 0.05f, SizeZ = 0.8f, R = 150, G = 108, B = 66, Shade = 0.35f, Damp = 0.5f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.CorkBark, Cost = 9f, Name = "Cork bark", Description = "A curved slab of cork bark lying on the ground. Crickets and shy frogs hide under it; tree frogs sit on top.",
                SizeX = 0.5f, SizeY = 0.16f, SizeZ = 0.8f, R = 120, G = 88, B = 62, Shade = 0.8f, Cover = true, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FruitDish, Cost = 6f, Name = "Fruit dish", Description = "A little dish of banana and mango. As it ripens, fruit flies breed on it and swarm round it: small prey froglets love. Give it fresh fruit when it is spent.",
                SizeX = 0.3f, SizeY = 0.1f, SizeZ = 0.3f, R = 232, G = 226, B = 214, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.PebbleStack, Cost = 12f, Name = "Pebble stack", Description = "Frog-made. River pebbles balanced one on another, biggest at the bottom. Nobody saw how they did it.",
                SizeX = 0.22f, SizeY = 0.3f, SizeZ = 0.22f, R = 158, G = 153, B = 145, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.PebbleSpiral, Cost = 12f, Name = "Pebble spiral", Description = "Frog-made. Stained pebbles laid in a spiral, from tiny ones in the middle to big ones outside.",
                SizeX = 0.5f, SizeY = 0.05f, SizeZ = 0.5f, R = 168, G = 160, B = 148, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.ShellRing, Cost = 12f, Name = "Shell ring", Description = "Frog-made. Snail shells set in a circle round one big one. Frogs seem to find it very moving.",
                SizeX = 0.45f, SizeY = 0.09f, SizeZ = 0.45f, R = 230, G = 217, B = 194, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.LeafFan, Cost = 12f, Name = "Leaf fan", Description = "Frog-made. Leaves laid out like the rays of the sun, with a mossy pebble in the middle.",
                SizeX = 0.5f, SizeY = 0.05f, SizeZ = 0.5f, R = 128, G = 148, B = 76, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.InsectDish, Cost = 12f, Name = "Insect dish", Description = "Frog-made. A bark plate with beetles arranged just so. Frogs nearby share the first helping.",
                SizeX = 0.32f, SizeY = 0.08f, SizeZ = 0.32f, R = 140, G = 112, B = 76, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Bromeliad, Cost = 28f, Name = "Bromeliad", Description = "Expedition find, from the cloud forest. A rosette of arching leaves round a red heart that holds water. Damp air and cover.",
                SizeX = 0.5f, SizeY = 0.32f, SizeZ = 0.5f, R = 78, G = 140, B = 62, Damp = 2f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Amber, Cost = 35f, Name = "Amber", Description = "Expedition find, from the cloud forest. Tree resin set hard millions of years ago, with a beetle caught in it.",
                SizeX = 0.22f, SizeY = 0.2f, SizeZ = 0.22f, R = 226, G = 142, B = 34, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.LivingStones, Cost = 22f, Name = "Living stones", Description = "Expedition find, from the red desert. Plants that pass for pebbles, until one flowers. They need no care at all.",
                SizeX = 0.4f, SizeY = 0.1f, SizeZ = 0.4f, R = 158, G = 142, B = 112, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.DesertRose, Cost = 35f, Name = "Desert rose", Description = "Expedition find, from the red desert. Crystals grown in wet sand in the shape of a flower.",
                SizeX = 0.32f, SizeY = 0.24f, SizeZ = 0.32f, R = 206, G = 164, B = 126, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.PitcherPlant, Cost = 28f, Name = "Pitcher plant", Description = "Expedition find, from the great river. Tall pitchers with red lips. Damp air around it; insects should keep clear.",
                SizeX = 0.4f, SizeY = 0.5f, SizeZ = 0.4f, R = 122, G = 156, B = 66, Damp = 1.5f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Ammonite, Cost = 35f, Name = "Ammonite", Description = "Expedition find, from the great river. A sea creature's coiled shell, turned to stone, still in its rock.",
                SizeX = 0.36f, SizeY = 0.34f, SizeZ = 0.2f, R = 176, G = 140, B = 104, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.BeachOrchid, Cost = 28f, Name = "Beach orchid", Description = "Expedition find, from the lost islands. Long sprays of flowers in any colour you like.",
                SizeX = 0.45f, SizeY = 0.6f, SizeZ = 0.45f, R = 214, G = 120, B = 196, Damp = 1f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.ClamShell, Cost = 40f, Name = "Giant clam shell", Description = "Expedition find, from the lost islands. As wide as three frogs, and a favourite place to sit.",
                SizeX = 0.6f, SizeY = 0.32f, SizeZ = 0.42f, R = 226, G = 214, B = 194, Shade = 0.3f, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.GlowFungus, Cost = 28f, Name = "Glow fungus", Description = "Expedition find, from the sleeping volcano. Little caps on old wood that shine in the dark.",
                SizeX = 0.45f, SizeY = 0.24f, SizeZ = 0.2f, R = 96, G = 232, B = 168, Damp = 0.5f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.Geode, Cost = 40f, Name = "Geode", Description = "Expedition find, from the sleeping volcano. A dull stone, until somebody broke it open.",
                SizeX = 0.36f, SizeY = 0.32f, SizeZ = 0.36f, R = 150, G = 88, B = 196, Perch = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.RaceFlag, Cost = 4f, Name = "Race flag", Description = "Marks out a course for the frog derby. Racers go from flag to flag in the order you put them down, so the first is the start and the last is the finish.",
                SizeX = 0.12f, SizeY = 0.7f, SizeZ = 0.12f, R = 214, G = 60, B = 52, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogToolStone, Cost = 20f, Name = "Tool stone", Description = "Frog-built. A flat stone with a hammer, an axe and a row of chips sorted by size. They made the tools to make the tools.",
                SizeX = 0.42f, SizeY = 0.2f, SizeZ = 0.32f, R = 150, G = 144, B = 134, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogHut, Cost = 40f, Name = "Frog hut", Description = "Frog-built. Mud and pebble walls, a round door and a roof of leaves. The first thing any frog has called home on purpose.",
                SizeX = 0.8f, SizeY = 0.72f, SizeZ = 0.8f, R = 178, G = 142, B = 98, Shade = 0.7f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogForge, Cost = 60f, Name = "Frog forge", Description = "Frog-built. A clay oven with a chimney, an anvil and a very small hammer. It smells of hot pebbles.",
                SizeX = 0.62f, SizeY = 0.62f, SizeZ = 0.5f, R = 156, G = 96, B = 74, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogWell, Cost = 60f, Name = "Frog well", Description = "Frog-built. A ring of stones with an iron bucket on a crank. They dug it themselves and are very proud of the hole.",
                SizeX = 0.46f, SizeY = 0.56f, SizeZ = 0.46f, R = 150, G = 150, B = 146, Damp = 0.5f, Drink = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogDynamo, Cost = 90f, Name = "Frog dynamo", Description = "Frog-built. Copper wire, a flywheel and two bulbs that flicker. It hums in B flat, which is where the band came in.",
                SizeX = 0.6f, SizeY = 0.46f, SizeZ = 0.42f, R = 196, G = 122, B = 66, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogLamp, Cost = 50f, Name = "Frog lamp", Description = "Frog-built. A bulb in an iron cage on a bent pole. Moths, dinner and conversation all come to it.",
                SizeX = 0.2f, SizeY = 0.68f, SizeZ = 0.2f, R = 74, G = 78, B = 84, LightRange = 1.3f, LightY = 0.6f, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogComputer, Cost = 120f, Name = "Frog computer", Description = "Frog-built. A bright green screen, a keyboard with four big keys and a mouse, which is a snail. It prints what they say, so you can read along.",
                SizeX = 0.42f, SizeY = 0.42f, SizeZ = 0.4f, R = 214, G = 204, B = 178, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.FrogThinker, Cost = 160f, Name = "Thinking machine", Description = "Frog-built. A dark cabinet with rows of lights that blink in no order anyone can find. They ask it things. It asks them things back.",
                SizeX = 0.62f, SizeY = 0.95f, SizeZ = 0.46f, R = 52, G = 60, B = 72, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.DreamStone, Cost = 200f, Name = "Dream stone", Description = "Frog-built. A tall dark stone in a ring of small ones, with a line of light that moves when nobody looks. It shows what could be.",
                SizeX = 0.62f, SizeY = 0.95f, SizeZ = 0.62f, R = 70, G = 66, B = 96, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.RopeBridge, Cost = 34f, Name = "Rope bridge", Description = "Worn planks lashed to two ropes, slung between log posts. Hang it over a wide stream or a gully: it dips in the middle, and frogs cross it like a path.",
                SizeX = 0.7f, SizeY = 0.7f, SizeZ = 2.6f, R = 146, G = 118, B = 88, Shade = 0.2f, Path = true, Sockets = Ends(1.3f) },
            new PartInfo { Kind = PartKind.Gazebo, Cost = 95f, Name = "Gazebo", Description = "An eight-sided garden house of painted wood with a shingled roof, benches round the back and a rose climbing the front. Frogs hop up the steps and sit in the shade. The colour is the paint.",
                SizeX = 1.7f, SizeY = 1.9f, SizeZ = 1.7f, R = 232, G = 228, B = 216, Shade = 0.7f, Cover = true, Sockets = new Socket[0] },
            new PartInfo { Kind = PartKind.WattleFence, Cost = 6f, Name = "Wattle fence", Description = "Fence. Hazel rods woven in and out of a row of stakes, the way farm hurdles have been made for thousands of years. Drag to lay a run; a gate goes in where it crosses a path.",
                SizeX = 1f, SizeY = 0.36f, SizeZ = 0.07f, R = 130, G = 107, B = 82, Fence = true, Perch = true, Sockets = FenceEnds },
            new PartInfo { Kind = PartKind.BambooFence, Cost = 8f, Name = "Bamboo fence", Description = "Fence. Upright bamboo canes between bamboo rails, tied with dark twine as in a Japanese garden. Drag to lay a run; a gate goes in where it crosses a path.",
                SizeX = 1f, SizeY = 0.4f, SizeZ = 0.09f, R = 186, G = 150, B = 104, Fence = true, Sockets = FenceEnds },
        };

        /// <summary>True for the parts only frogs can make: their art, and what they build in the technology ages.</summary>
        public static bool FrogsOnly(PartKind kind) => CultureState.IsFrogMade(kind) || TechState.IsFrogBuilt(kind);

        private static Socket[] FenceEnds2 => new[] { new Socket(1f, 0f, 0f, 1f, 0f), new Socket(-1f, 0f, 0f, -1f, 0f) };

        private static Socket[] FenceEnds => new[] { new Socket(0.5f, 0f, 0f, 1f, 0f), new Socket(-0.5f, 0f, 0f, -1f, 0f) };

        public static PartInfo Info(PartKind kind) => All[(int)kind < All.Length ? (int)kind : 0];

        /// <summary>Turns a point in a part's own space into tank space (scale, then rotate, then move).</summary>
        public static void ToWorld(PlacedPart p, float lx, float lz, out float wx, out float wz)
        {
            double a = p.Rotation * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            lx *= p.Scale; lz *= p.Scale;
            // Clockwise when seen from above, like a compass: 90° turns forward (+Z) to the right (+X).
            wx = p.X + lx * c + lz * s;
            wz = p.Z - lx * s + lz * c;
        }

        /// <summary>Turns a direction in a part's own space into tank space.</summary>
        public static void DirToWorld(float rotation, float dx, float dz, out float wx, out float wz)
        {
            double a = rotation * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            wx = dx * c + dz * s;
            wz = -dx * s + dz * c;
        }

        /// <summary>The four corners of a part's footprint on the ground, in tank space.</summary>
        public static void Corners(PlacedPart p, float[] xs, float[] zs)
        {
            float hx = 0.5f * p.Info.SizeX, hz = 0.5f * p.Info.SizeZ;
            ToWorld(p, -hx, -hz, out xs[0], out zs[0]);
            ToWorld(p, hx, -hz, out xs[1], out zs[1]);
            ToWorld(p, hx, hz, out xs[2], out zs[2]);
            ToWorld(p, -hx, hz, out xs[3], out zs[3]);
        }

        /// <summary>True if a point on the ground is inside a part's footprint (grown by margin metres).</summary>
        public static bool Contains(PlacedPart p, float x, float z, float margin = 0f)
        {
            float dx = x - p.X, dz = z - p.Z;
            double a = -p.Rotation * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            float lx = dx * c + dz * s, lz = -dx * s + dz * c;
            return Math.Abs(lx) <= 0.5f * p.SizeX + margin && Math.Abs(lz) <= 0.5f * p.SizeZ + margin;
        }

        private static readonly float[] Ax = new float[4], Az = new float[4], Bx = new float[4], Bz = new float[4];

        /// <summary>
        /// True if two parts' footprints overlap by more than a touch (separating axis test on the two
        /// rotated rectangles).
        /// </summary>
        public static bool FootprintsOverlap(PlacedPart a, PlacedPart b)
        {
            lock (Ax)
            {
                Corners(a, Ax, Az);
                Corners(b, Bx, Bz);
                return !Separated(Ax, Az, Bx, Bz) && !Separated(Bx, Bz, Ax, Az);
            }
        }

        private static bool Separated(float[] px, float[] pz, float[] qx, float[] qz)
        {
            for (int e = 0; e < 2; e++)
            {
                float nx = -(pz[e + 1] - pz[e]), nz = px[e + 1] - px[e];
                float len = (float)Math.Sqrt(nx * nx + nz * nz);
                if (len < 1e-6f) continue;
                nx /= len; nz /= len;
                float pMin = float.MaxValue, pMax = float.MinValue, qMin = float.MaxValue, qMax = float.MinValue;
                for (int k = 0; k < 4; k++)
                {
                    float d = px[k] * nx + pz[k] * nz;
                    if (d < pMin) pMin = d;
                    if (d > pMax) pMax = d;
                    float f = qx[k] * nx + qz[k] * nz;
                    if (f < qMin) qMin = f;
                    if (f > qMax) qMax = f;
                }
                if (pMax - Touch <= qMin || qMax - Touch <= pMin) return true;
            }
            return false;
        }

        /// <summary>Rounds a spot and turn to the build grid.</summary>
        public static void ToGrid(ref float x, ref float z, ref float rotation)
        {
            x = (float)Math.Round(x / GridStep) * GridStep;
            z = (float)Math.Round(z / GridStep) * GridStep;
            rotation = NormaliseAngle((float)Math.Round(rotation / GridAngle) * GridAngle);
        }

        public static float NormaliseAngle(float degrees)
        {
            degrees %= 360f;
            if (degrees < 0f) degrees += 360f;
            return degrees;
        }

        public static float ClampScale(float s) => s < MinScale ? MinScale : (s > MaxScale ? MaxScale : s);
    }
}
