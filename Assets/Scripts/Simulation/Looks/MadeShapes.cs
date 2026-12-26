using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The made things in the tank, built from numbers like the frog and the plants: the build
    /// pieces (stone wall, wooden post, deck and ramp), the playground pieces, the devices and the
    /// feeder crickets. Pieces that move (the air tunnel's fan, the elevator car and pulley, the
    /// teleporter's light ring, the feeder lid) are separate shapes so the game can move them.
    /// Sizes are in metres at scale 1, matching the part sizes in <see cref="Parts"/>; each shape
    /// stands on y = 0, centred on the part's middle, the same as the old placeholder shapes, so
    /// the frogs' ride paths still line up.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 White = new V3(1f, 1f, 1f);
        private static readonly V3 Steel = new V3(0.62f, 0.63f, 0.65f);
        private static readonly V3 DarkSteel = new V3(0.2f, 0.2f, 0.22f);

        /// <summary>True for the parts drawn with these shapes.</summary>
        public static bool IsMade(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Wall: case PartKind.Pillar: case PartKind.Platform: case PartKind.Ramp:
                case PartKind.Slide: case PartKind.SpiralStairs: case PartKind.AirTunnel: case PartKind.Elevator: case PartKind.Teleporter:
                case PartKind.Stage: case PartKind.Microphone: case PartKind.Guitar: case PartKind.BassGuitar: case PartKind.DrumKit:
                case PartKind.AirHockey: case PartKind.Foosball: case PartKind.PingPong: case PartKind.CupPong: case PartKind.SkeeBall:
                case PartKind.SteppingStones: case PartKind.GravelPath: case PartKind.PavedPath: case PartKind.Boardwalk:
                case PartKind.PicketFence: case PartKind.RailFence: case PartKind.IronFence: case PartKind.Hedge: case PartKind.Gate: case PartKind.WattleFence: case PartKind.BambooFence:
                case PartKind.LampPost: case PartKind.PathLight: case PartKind.StringLights: case PartKind.MushroomLamp:
                case PartKind.TallWall: case PartKind.RetainingWall: case PartKind.ArchedWall: case PartKind.RuinedWall: case PartKind.Steps:
                case PartKind.Brick: case PartKind.Column: case PartKind.Roof: case PartKind.Bridge: case PartKind.Well: case PartKind.Archway: case PartKind.Tower:
                case PartKind.WallLedge: case PartKind.VineNet: case PartKind.WallPlanter:
                case PartKind.WallWaterfall: case PartKind.WallCave: case PartKind.BaskingRock: case PartKind.CricketColony:
                case PartKind.Pyramid: case PartKind.Obelisk: case PartKind.FrogSphinx: case PartKind.SteppedTemple: case PartKind.BallCourt:
                case PartKind.Pagoda: case PartKind.ToriiGate: case PartKind.MoonBridge: case PartKind.StoneLantern: case PartKind.TeaHouse:
                case PartKind.Pavilion: case PartKind.MoonGate: case PartKind.ZigzagBridge: case PartKind.GreatWall: case PartKind.Watchtower:
                case PartKind.GothicChapel: case PartKind.OnionChurch: case PartKind.BellTower: case PartKind.Cloister:
                case PartKind.LeaningTower: case PartKind.LatticeTower: case PartKind.ClockTower: case PartKind.StandingStones: case PartKind.ArenaRuin:
                case PartKind.StaveChurch: case PartKind.Longhouse: case PartKind.Longship: case PartKind.RuneStone: case PartKind.FishingCabin:
                case PartKind.DomedPalace: case PartKind.Minaret: case PartKind.CourtyardFountain: case PartKind.SoukStall: case PartKind.DesertTent: case PartKind.Windcatcher:
                case PartKind.MissionChurch: case PartKind.Hacienda: case PartKind.PapelPicado: case PartKind.AndeanTerraces:
                case PartKind.StoneEnclosure: case PartKind.ThatchedHut: case PartKind.PaintedWall: case PartKind.BaobabTreeHouse:
                case PartKind.ChhatriPalace: case PartKind.Stepwell: case PartKind.StiltHouse: case PartKind.TempleTower:
                case PartKind.DutchWindmill: case PartKind.SwissChalet: case PartKind.GreekChapel: case PartKind.VenetianBridge: case PartKind.MoaiHeads: case PartKind.OverwaterHut:
                case PartKind.Saloon: case PartKind.GeneralStore: case PartKind.WaterTower: case PartKind.HitchingRail: case PartKind.FrontierChapel:
                case PartKind.Saguaro: case PartKind.Tumbleweeds: case PartKind.CoveredWagon: case PartKind.MineEntrance: case PartKind.WindPump: case PartKind.LogCabin: case PartKind.Campfire:
                case PartKind.RaceFlag:
                case PartKind.FrogToolStone: case PartKind.FrogHut: case PartKind.FrogForge: case PartKind.FrogWell: case PartKind.FrogDynamo:
                case PartKind.FrogLamp: case PartKind.FrogComputer: case PartKind.FrogThinker: case PartKind.DreamStone:
                case PartKind.RopeBridge: case PartKind.Gazebo:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The still body of a build or playground piece, or null for a natural part.</summary>
        public static MeshData Part(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.Wall: return Wall(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Pillar: return Pillar(i.SizeX, i.SizeY);
                case PartKind.Platform: return Platform(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Ramp: return Ramp(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Slide: return Slide(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.SpiralStairs: return SpiralStairs(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.AirTunnel: return AirTunnel(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Elevator: return Elevator(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Teleporter: return TeleporterBase(i.SizeX);
                case PartKind.RopeBridge: return RopeBridge(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Gazebo: return Gazebo(i.SizeX, i.SizeY);
                case PartKind.RaceFlag: return RaceFlag(i.SizeX, i.SizeY);
                case PartKind.FrogToolStone: case PartKind.FrogHut: case PartKind.FrogForge: case PartKind.FrogWell: case PartKind.FrogDynamo:
                case PartKind.FrogLamp: case PartKind.FrogComputer: case PartKind.FrogThinker: case PartKind.DreamStone:
                    return FrogBuilt(kind);
                case PartKind.SteppingStones: case PartKind.GravelPath: case PartKind.PavedPath: case PartKind.Boardwalk:
                    return PathPiece(kind);
                case PartKind.PicketFence: case PartKind.RailFence: case PartKind.IronFence: case PartKind.Hedge: case PartKind.Gate: case PartKind.WattleFence: case PartKind.BambooFence:
                    return FencePiece(kind);
                case PartKind.LampPost: case PartKind.PathLight: case PartKind.StringLights: case PartKind.MushroomLamp:
                    return LightPiece(kind);
                case PartKind.TallWall: case PartKind.RetainingWall: case PartKind.ArchedWall: case PartKind.RuinedWall: case PartKind.Steps:
                    return WallPiece(kind, PartMaterial.Classic, PartPattern.Running);
                case PartKind.Brick: return Brick(Parts.Info(kind));
                case PartKind.Column: case PartKind.Roof: case PartKind.Bridge: case PartKind.Well: case PartKind.Archway: case PartKind.Tower:
                    return StructurePiece(kind, PartMaterial.Classic, PartPattern.Running);
                case PartKind.WallLedge: case PartKind.VineNet: case PartKind.WallPlanter:
                    return ClimbingPiece(kind);
                case PartKind.WallWaterfall: case PartKind.WallCave: case PartKind.BaskingRock: case PartKind.CricketColony:
                    return WallFeature(kind);
                case PartKind.Pyramid: case PartKind.Obelisk: case PartKind.FrogSphinx: case PartKind.SteppedTemple: case PartKind.BallCourt:
                case PartKind.Pagoda: case PartKind.ToriiGate: case PartKind.MoonBridge: case PartKind.StoneLantern: case PartKind.TeaHouse:
                case PartKind.Pavilion: case PartKind.MoonGate: case PartKind.ZigzagBridge: case PartKind.GreatWall: case PartKind.Watchtower:
                case PartKind.GothicChapel: case PartKind.OnionChurch: case PartKind.BellTower: case PartKind.Cloister:
                case PartKind.LeaningTower: case PartKind.LatticeTower: case PartKind.ClockTower: case PartKind.StandingStones: case PartKind.ArenaRuin:
                case PartKind.StaveChurch: case PartKind.Longhouse: case PartKind.Longship: case PartKind.RuneStone: case PartKind.FishingCabin:
                case PartKind.DomedPalace: case PartKind.Minaret: case PartKind.CourtyardFountain: case PartKind.SoukStall: case PartKind.DesertTent: case PartKind.Windcatcher:
                case PartKind.MissionChurch: case PartKind.Hacienda: case PartKind.PapelPicado: case PartKind.AndeanTerraces:
                case PartKind.StoneEnclosure: case PartKind.ThatchedHut: case PartKind.PaintedWall: case PartKind.BaobabTreeHouse:
                case PartKind.ChhatriPalace: case PartKind.Stepwell: case PartKind.StiltHouse: case PartKind.TempleTower:
                case PartKind.DutchWindmill: case PartKind.SwissChalet: case PartKind.GreekChapel: case PartKind.VenetianBridge: case PartKind.MoaiHeads: case PartKind.OverwaterHut:
                case PartKind.Saloon: case PartKind.GeneralStore: case PartKind.WaterTower: case PartKind.HitchingRail: case PartKind.FrontierChapel:
                case PartKind.Saguaro: case PartKind.Tumbleweeds: case PartKind.CoveredWagon: case PartKind.MineEntrance: case PartKind.WindPump: case PartKind.LogCabin: case PartKind.Campfire:
                    return LandmarkPiece(kind);
                default: return FunPart(kind);
            }
        }

        // ---- Build pieces ----

        /// <summary>A dry-stone wall: blocks in courses (painted by the shader) under a row of capstones.</summary>
        public static MeshData Wall(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float cap = 0.05f;
            b.Box(new V3(0f, (sy - cap) * 0.5f, 0f), new V3(sx, sy - cap, sz), Surface.Blocks, White, 1f, 1);
            b.Box(new V3(0f, sy - cap * 0.5f, 0f), new V3(sx + 0.02f, cap, sz + 0.04f), Surface.Stone, new V3(1.08f, 1.08f, 1.08f), 1f, 0);
            return b.Build();
        }

        /// <summary>A square wooden post with a cap.</summary>
        public static MeshData Pillar(float sx, float sy)
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, (sy - 0.04f) * 0.5f, 0f), new V3(sx * 0.8f, sy - 0.04f, sx * 0.8f), Surface.Planks, White, 1f, 1);
            b.Box(new V3(0f, sy - 0.02f, 0f), new V3(sx, 0.04f, sx), Surface.Planks, new V3(0.85f, 0.85f, 0.85f), 1f, 0);
            return b.Build();
        }

        /// <summary>A wooden deck: boards with small gaps between, on two beams.</summary>
        public static MeshData Platform(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            const int boards = 6;
            float gap = 0.008f, board = (sx - gap * (boards - 1)) / boards, thick = sy * 0.56f;
            for (int k = 0; k < boards; k++)
            {
                float x = -sx * 0.5f + board * 0.5f + k * (board + gap);
                float shade = 0.9f + 0.18f * NatureShapes.Hash(77, k, 1);
                b.Box(new V3(x, sy - thick * 0.5f, 0f), new V3(board, thick, sz), Surface.Planks, new V3(shade, shade, shade), 1f, 2);
            }
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(0f, (sy - thick) * 0.5f, side * sz * 0.35f), new V3(sx * 0.96f, sy - thick, 0.08f), Surface.Planks, new V3(0.7f, 0.7f, 0.7f), 1f, 0);
            return b.Build();
        }

        /// <summary>A sloping board from the ground at the back up to the top at the front, with cleats for grip.</summary>
        public static MeshData Ramp(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float length = (float)Math.Sqrt(sz * sz + sy * sy);
            var az = new V3(0f, sy, sz) * (1f / length);
            var ax = new V3(1f, 0f, 0f);
            var ay = V3.Cross(az, ax);
            float thick = 0.03f;
            b.Box(new V3(0f, sy * 0.5f, 0f) - ay * (thick * 0.5f), ax, ay, az, new V3(sx * 0.5f, thick * 0.5f, length * 0.5f), Surface.Planks, White, 1f, 2);
            var start = new V3(0f, 0f, -sz * 0.5f);
            for (float t = 0.1f; t < length - 0.05f; t += 0.13f)
                b.Box(start + az * t + ay * 0.008f, ax, ay, az, new V3(sx * 0.44f, 0.008f, 0.012f), Surface.Planks, new V3(0.8f, 0.8f, 0.8f), 1f, 0);
            return b.Build();
        }

        // ---- Playground ----

        /// <summary>A ladder at the back up to a little deck, and a plastic chute down to the front.</summary>
        public static MeshData Slide(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float ladderZ = -sz * 0.45f, rail = sx * 0.4f;
            for (int side = -1; side <= 1; side += 2)
                Rod(b, new V3(side * rail, 0f, ladderZ), new V3(side * rail, sy + 0.08f, ladderZ), 0.018f, Surface.Metal, Steel, 0f);
            for (int k = 1; k <= 4; k++)
                Rod(b, new V3(-rail, sy * k / 5f, ladderZ), new V3(rail, sy * k / 5f, ladderZ), 0.012f, Surface.Metal, Steel, 0f);
            b.Box(new V3(0f, sy - 0.02f, -sz * 0.4f), new V3(sx * 0.85f, 0.04f, sz * 0.15f), Surface.Plastic, new V3(0.75f, 0.75f, 0.75f));

            // The chute: a U-shaped channel from the deck down to the front.
            float y0 = sy - 0.02f, z0 = -sz * 0.33f, y1 = 0.06f, z1 = sz * 0.5f;
            const int rows = 16, cols = 11;
            float half = sx * 0.4f, wall = 0.09f;
            b.BeginPiece();
            int first = b.Count;
            var edgeL = new List<V3>();
            var edgeR = new List<V3>();
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                // A gentle curve: steep at the top, levelling out at the bottom.
                float y = y0 + (y1 - y0) * (1f - (1f - t) * (1f - t) * 0.35f - 0.65f * (1f - t)) ;
                float z = z0 + (z1 - z0) * t;
                for (int j = 0; j < cols; j++)
                {
                    double a = Math.PI + Math.PI * j / (cols - 1);
                    float x = half * (float)Math.Cos(a);
                    float up = wall * (1f + (float)Math.Sin(a));
                    var p = new V3(x, y + up, z);
                    b.Add(p, new V3(-(float)Math.Cos(a) * 0.5f, 1f, 0f), White, Surface.Plastic, x, z, 0f);
                    if (j == 0) edgeL.Add(p);
                    if (j == cols - 1) edgeR.Add(p);
                }
            }
            b.Grid(first, rows + 1, cols);
            foreach (var edge in new[] { edgeL, edgeR })
            {
                var r = new List<float>();
                foreach (var _ in edge) r.Add(0.012f);
                NatureShapes.Tube(b, edge, r, 6, 1, 0f, 0f, true, true, Surface.Plastic, new V3(0.85f, 0.85f, 0.85f), 0f, Surface.Plastic, 1f, 0f);
            }
            // Two legs hold up the middle of the chute.
            float legZ = z0 + (z1 - z0) * 0.55f;
            float legTop = y0 + (y1 - y0) * (1f - 0.45f * 0.45f * 0.35f - 0.65f * 0.45f);
            for (int side = -1; side <= 1; side += 2)
                Rod(b, new V3(side * half * 0.8f, 0f, legZ), new V3(side * half * 0.8f, legTop + 0.01f, legZ), 0.014f, Surface.Metal, Steel, 0f);
            return b.Build();
        }

        /// <summary>A wooden post with steps winding one and a half times round it, a railing and a lookout on top.</summary>
        public static MeshData SpiralStairs(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            Rod(b, new V3(0f, 0f, 0f), new V3(0f, sy, 0f), sx * 0.08f, Surface.Planks, new V3(0.6f, 0.6f, 0.6f), 1f, 12);
            const int steps = 12;
            float k0 = 0.05f * (sy / 1.4f);
            var railPoints = new List<V3>();
            for (int k = 0; k <= steps; k++)
            {
                double a = Math.PI / 180.0 * (180.0 + 540.0 * k / steps);
                var radial = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                var across = new V3((float)Math.Cos(a), 0f, -(float)Math.Sin(a));
                float stepY = k0 + (sy - k0) * k / steps;
                float shade = k % 2 == 0 ? 1f : 0.88f;
                b.Box(radial * (sz * 0.25f) + new V3(0f, stepY - 0.02f, 0f), across, new V3(0f, 1f, 0f), radial,
                    new V3(sx * 0.11f, 0.02f, sz * 0.18f), Surface.Planks, new V3(shade, shade, shade), 1f, 2);
                var post = radial * (sz * 0.41f) + new V3(0f, stepY, 0f);
                Rod(b, post, post + new V3(0f, 0.17f, 0f), 0.008f, Surface.Metal, Steel, 0f, 5);
                railPoints.Add(post + new V3(0f, 0.17f, 0f));
            }
            var railR = new List<float>();
            foreach (var _ in railPoints) railR.Add(0.011f);
            NatureShapes.Tube(b, railPoints, railR, 6, 2, 0f, 0f, true, true, Surface.Metal, Steel, 0f, Surface.Metal, 0f, 0f);
            // The lookout: a round deck with a ring rail.
            Disc(b, new V3(0f, sy - 0.02f, 0f), sx * 0.25f, 0.04f, Surface.Planks, White, 1f);
            Ring(b, new V3(0f, sy + 0.16f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), sx * 0.25f, 0.01f, Surface.Metal, Steel, 0f);
            for (int k = 0; k < 6; k++)
            {
                double a = Math.PI * 2 * k / 6 + 0.3;
                var at = new V3((float)Math.Cos(a) * sx * 0.25f, sy, (float)Math.Sin(a) * sx * 0.25f);
                Rod(b, at, at + new V3(0f, 0.16f, 0f), 0.007f, Surface.Metal, Steel, 0f, 5);
            }
            return b.Build();
        }

        /// <summary>The air tunnel: a plastic tube with metal ribs, a flared mouth at the front and a fan housing at the back.</summary>
        public static MeshData AirTunnel(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.45f, cy = sy * 0.5f, half = sz * 0.48f;
            var c = new List<V3>();
            var rr = new List<float>();
            for (int i = 0; i <= 10; i++) { c.Add(new V3(0f, cy, -half + 2f * half * i / 10f)); rr.Add(r); }
            NatureShapes.Tube(b, c, rr, 24, 3, 0f, 0f, false, false, Surface.Plastic, White, 0f, Surface.Plastic, 1f, 0f);
            for (int k = 0; k < 5; k++)
            {
                float z = -half * 0.75f + half * 1.5f * k / 4f;
                Ring(b, new V3(0f, cy, z), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), r + 0.006f, 0.013f, Surface.Metal, Steel, 0f);
            }
            // The flared mouth at the front.
            var mouth = new List<V3> { new V3(0f, cy, half), new V3(0f, cy, half + 0.03f), new V3(0f, cy, half + 0.05f) };
            NatureShapes.Tube(b, mouth, new List<float> { r, r * 1.06f, r * 1.13f }, 24, 4, 0f, 0f, false, false, Surface.Plastic, new V3(0.85f, 0.85f, 0.85f), 0f, Surface.Plastic, 1f, 0f);
            // The fan housing at the back, with a grille across it.
            var housing = new List<V3> { new V3(0f, cy, -half - 0.03f), new V3(0f, cy, -half + 0.1f) };
            NatureShapes.Tube(b, housing, new List<float> { r * 1.1f, r * 1.1f }, 24, 5, 0f, 0f, false, false, Surface.Metal, DarkSteel, 0f, Surface.Metal, 0f, 0f);
            for (int k = -2; k <= 2; k++)
                Rod(b, new V3(-r, cy + k * r * 0.35f, -half - 0.025f), new V3(r, cy + k * r * 0.35f, -half - 0.025f), 0.006f, Surface.Metal, Steel, 0f, 5);
            // Feet.
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(0f, 0.02f, side * half * 0.6f), new V3(sx * 0.7f, 0.04f, 0.07f), Surface.Metal, DarkSteel, 0f, 0);
            return b.Build();
        }

        /// <summary>Where the air tunnel's fan spins, in the part's own space.</summary>
        public static V3 FanCentre(float sx, float sy, float sz) => new V3(0f, sy * 0.5f, -sz * 0.48f + 0.04f);

        /// <summary>The fan: a hub and five blades in the XY plane, spinning about Z.</summary>
        public static MeshData FanBlades(float radius)
        {
            var b = new ShapeBuilder();
            Rod(b, new V3(0f, 0f, -0.03f), new V3(0f, 0f, 0.03f), radius * 0.22f, Surface.Metal, DarkSteel, 0f, 10);
            for (int k = 0; k < 5; k++)
            {
                double a = Math.PI * 2 * k / 5;
                var along = new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
                var across = new V3(-(float)Math.Sin(a), (float)Math.Cos(a), 0f);
                // Pitched like a real fan blade.
                var tilted = (across * 0.85f + new V3(0f, 0f, 0.5f)).Normalised;
                var face = V3.Cross(along, tilted).Normalised;
                NatureShapes.Blade(b, along * (radius * 0.15f), along, tilted, face, radius * 0.8f, radius * 0.55f, 0f, 0f, Steel, Surface.Metal, 0f, 0f, false);
            }
            var m = b.Build();
            NoPaint(m);
            return m;
        }

        /// <summary>The elevator frame: four posts, the lookout deck on top with a railing, and the pulley bracket.</summary>
        public static MeshData Elevator(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                    Rod(b, new V3(cx * sx * 0.45f, 0f, cz * sz * 0.45f), new V3(cx * sx * 0.45f, sy, cz * sz * 0.45f), 0.022f, Surface.Metal, Steel, 0f, 8);
            b.Box(new V3(0f, sy - 0.025f, 0f), new V3(sx, 0.05f, sz), Surface.Planks, new V3(0.85f, 0.85f, 0.85f), 1f, 2);
            // Railing round the back and the sides of the lookout.
            float top = sy + 0.15f;
            var corners = new[] { new V3(-sx * 0.45f, top, sz * 0.45f), new V3(-sx * 0.45f, top, -sz * 0.45f), new V3(sx * 0.45f, top, -sz * 0.45f), new V3(sx * 0.45f, top, sz * 0.45f) };
            for (int k = 0; k < 3; k++) Rod(b, corners[k], corners[k + 1], 0.01f, Surface.Metal, Steel, 0f, 6);
            foreach (var c in corners) Rod(b, new V3(c.X, sy, c.Z), c, 0.01f, Surface.Metal, Steel, 0f, 6);
            // The pulley bracket.
            var pulley = PulleyCentre(sy);
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * 0.03f, (sy + pulley.Y) * 0.5f, 0f), new V3(0.012f, pulley.Y - sy, 0.05f), Surface.Metal, DarkSteel, 0f, 1);
            return b.Build();
        }

        /// <summary>Where the elevator's pulley wheel turns, in the part's own space.</summary>
        public static V3 PulleyCentre(float sy) => new V3(0f, sy + 0.1f, 0f);

        /// <summary>The pulley wheel: a disc with spokes, turning about X.</summary>
        public static MeshData Pulley()
        {
            var b = new ShapeBuilder();
            Ring(b, new V3(0f, 0f, 0f), new V3(0f, 1f, 0f), new V3(0f, 0f, 1f), 0.06f, 0.012f, Surface.Metal, Steel, 0f);
            for (int k = 0; k < 4; k++)
            {
                double a = Math.PI * k / 4;
                var d = new V3(0f, (float)Math.Cos(a), (float)Math.Sin(a)) * 0.06f;
                Rod(b, d * -1f, d, 0.006f, Surface.Metal, Steel, 0f, 5);
            }
            Rod(b, new V3(-0.02f, 0f, 0f), new V3(0.02f, 0f, 0f), 0.014f, Surface.Metal, DarkSteel, 0f, 8);
            var m = b.Build();
            NoPaint(m);
            return m;
        }

        /// <summary>The elevator car: a floor with a railing at the back and sides (the front opens to the tank).</summary>
        public static MeshData ElevatorCar(float sx, float sz)
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.02f, 0f), new V3(sx * 0.8f, 0.04f, sz * 0.8f), Surface.Plastic, White);
            float x = sx * 0.38f, z = sz * 0.38f, top = 0.22f;
            var corners = new[] { new V3(-x, top, z), new V3(-x, top, -z), new V3(x, top, -z), new V3(x, top, z) };
            for (int k = 0; k < 3; k++) Rod(b, corners[k], corners[k + 1], 0.01f, Surface.Metal, Steel, 0f, 6);
            foreach (var c in corners) Rod(b, new V3(c.X, 0.04f, c.Z), c, 0.01f, Surface.Metal, Steel, 0f, 6);
            // The cable hook above the car.
            Rod(b, new V3(0f, 0.04f, 0f), new V3(0f, 0.3f, 0f), 0.008f, Surface.Metal, DarkSteel, 0f, 6);
            return b.Build();
        }

        /// <summary>A unit cable (1 long, up from the origin), stretched by the game between the car and the pulley.</summary>
        public static MeshData Cable()
        {
            var b = new ShapeBuilder();
            Rod(b, new V3(0f, 0f, 0f), new V3(0f, 1f, 0f), 0.004f, Surface.Metal, DarkSteel, 0f, 5);
            return b.Build();
        }

        /// <summary>The teleporter's base: a metal disc with the pad on top (the light comes separately).</summary>
        public static MeshData TeleporterBase(float sx)
        {
            var b = new ShapeBuilder();
            Disc(b, new V3(0f, 0f, 0f), sx * 0.5f, 0.06f, Surface.Metal, DarkSteel, 0f);
            Disc(b, new V3(0f, 0.06f, 0f), sx * 0.43f, 0.025f, Surface.Plastic, White, 1f);
            return b.Build();
        }

        /// <summary>The teleporter's light: a glowing ring and centre on the pad, coloured by the game (bright while in use).</summary>
        public static MeshData TeleporterGlow(float sx)
        {
            var b = new ShapeBuilder();
            Ring(b, new V3(0f, 0.088f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), sx * 0.31f, 0.016f, Surface.Glow, White, 1f, 1f);
            Disc(b, new V3(0f, 0.085f, 0f), sx * 0.15f, 0.01f, Surface.Glow, White, 1f, 1f);
            return b.Build();
        }

        /// <summary>A thin glowing ring that hovers and turns above a paired teleporter.</summary>
        public static MeshData HoverRing(float sx)
        {
            var b = new ShapeBuilder();
            Ring(b, new V3(0f, 0f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), sx * 0.26f, 0.007f, Surface.Glow, White, 1f, 1f);
            return b.Build();
        }

        // ---- Devices ----

        /// <summary>The heater: a dark metal box with a grille on top (the glowing element comes separately).</summary>
        public static MeshData Heater()
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.09f, 0f), new V3(0.7f, 0.16f, 0.45f), Surface.Metal, DarkSteel, 0f, 0);
            for (int k = -6; k <= 6; k++)
                Rod(b, new V3(k * 0.045f, 0.19f, -0.2f), new V3(k * 0.045f, 0.19f, 0.2f), 0.008f, Surface.Metal, Steel, 0f, 5);
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * 0.33f, 0.18f, 0f), new V3(0.04f, 0.04f, 0.45f), Surface.Metal, DarkSteel, 0f, 2);
            foreach (var x in new[] { -0.3f, 0.3f })
                foreach (var z in new[] { -0.18f, 0.18f })
                    b.Box(new V3(x, 0.005f, z), new V3(0.05f, 0.01f, 0.05f), Surface.Plastic, new V3(0.1f, 0.1f, 0.1f), 0f);
            return b.Build();
        }

        /// <summary>The heater's element under the grille: glows orange while heating.</summary>
        public static MeshData HeaterGlow()
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.172f, 0f), new V3(0.6f, 0.016f, 0.38f), Surface.Glow, White, 1f, 0, 1f);
            return b.Build();
        }

        /// <summary>The mister: a weighted base, a steel pole, an arm and a nozzle, with its water pipe.</summary>
        public static MeshData Mister()
        {
            var b = new ShapeBuilder();
            Disc(b, new V3(0f, 0f, 0f), 0.12f, 0.03f, Surface.Plastic, new V3(0.18f, 0.18f, 0.2f), 0f);
            Rod(b, new V3(0f, 0.03f, 0f), new V3(0f, 1.15f, 0f), 0.022f, Surface.Metal, Steel, 0f, 10);
            Rod(b, new V3(0f, 1.15f, 0f), new V3(0.13f, 1.15f, 0f), 0.014f, Surface.Metal, Steel, 0f, 8);
            var nozzle = new List<V3> { new V3(0.13f, 1.17f, 0f), new V3(0.13f, 1.12f, 0f), new V3(0.13f, 1.08f, 0f) };
            NatureShapes.Tube(b, nozzle, new List<float> { 0.03f, 0.026f, 0.014f }, 10, 6, 0f, 0f, true, true, Surface.Plastic, new V3(0.9f, 0.9f, 0.88f), 0f, Surface.Plastic, 0f, 0f);
            // The water pipe, curling up the pole.
            var pipe = new List<V3>();
            var pr = new List<float>();
            for (int k = 0; k <= 24; k++)
            {
                float t = k / 24f;
                double a = t * Math.PI * 5;
                pipe.Add(new V3((float)Math.Cos(a) * 0.032f, 0.03f + 1.1f * t, (float)Math.Sin(a) * 0.032f));
                pr.Add(0.006f);
            }
            NatureShapes.Tube(b, pipe, pr, 5, 7, 0f, 0f, false, false, Surface.Plastic, new V3(0.12f, 0.12f, 0.13f), 0f, Surface.Plastic, 0f, 0f);
            return b.Build();
        }

        /// <summary>Where the mister's spray comes out.</summary>
        public static V3 NozzleTip => new V3(0.13f, 1.06f, 0f);

        /// <summary>The feeder: a wooden box of boards with a window to see the crickets and a little door (the lid comes separately).</summary>
        public static MeshData Feeder()
        {
            var b = new ShapeBuilder();
            var wood = new V3(0.62f, 0.45f, 0.28f);
            b.Box(new V3(0f, 0.19f, 0f), new V3(0.5f, 0.38f, 0.5f), Surface.Planks, wood, 1f, 0, 0.095f);
            b.Box(new V3(0f, 0.22f, 0.251f), new V3(0.3f, 0.16f, 0.004f), Surface.Plastic, new V3(0.08f, 0.1f, 0.1f), 0f);
            b.Box(new V3(0f, 0.035f, 0.27f), new V3(0.12f, 0.02f, 0.06f), Surface.Planks, wood * 0.8f, 1f, 2);
            return b.Build();
        }

        /// <summary>The feeder's lid, hinged at the origin (the back edge), lying along +Z.</summary>
        public static MeshData FeederLid()
        {
            var b = new ShapeBuilder();
            var wood = new V3(0.52f, 0.37f, 0.22f);
            b.Box(new V3(0f, 0.015f, 0.26f), new V3(0.54f, 0.03f, 0.54f), Surface.Planks, wood, 1f, 2, 0.135f);
            Rod(b, new V3(0f, 0.03f, 0.46f), new V3(0f, 0.06f, 0.46f), 0.018f, Surface.Metal, Steel, 0f, 8);
            return b.Build();
        }

        /// <summary>Where the feeder's lid is hinged.</summary>
        public static V3 LidHinge => new V3(0f, 0.38f, -0.26f);

        /// <summary>The smart controller: a plastic box with a screen and an aerial (the lights come separately).</summary>
        public static MeshData Controller()
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.15f, 0f), new V3(0.4f, 0.3f, 0.3f), Surface.Plastic, new V3(0.82f, 0.83f, 0.8f), 0f);
            b.Box(new V3(0f, 0.17f, 0.151f), new V3(0.28f, 0.14f, 0.004f), Surface.Plastic, new V3(0.04f, 0.05f, 0.06f), 0f);
            Rod(b, new V3(0.13f, 0.3f, 0f), new V3(0.13f, 0.52f, 0f), 0.007f, Surface.Metal, Steel, 0f, 6);
            return b.Build();
        }

        /// <summary>The controller's screen and the light on its aerial: lit while it is switched on.</summary>
        public static MeshData ControllerLights()
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.17f, 0.154f), new V3(0.24f, 0.1f, 0.003f), Surface.Glow, White, 1f, 1, 1f);
            NatureShapes.Ball(b, 8, 10, u => new V3(0.13f, 0.54f, 0f) + u * 0.025f, Surface.Glow, 1f, 0);
            return b.Build();
        }

        // ---- Building blocks ----

        /// <summary>A straight round rod with closed ends.</summary>
        internal static void Rod(ShapeBuilder b, V3 from, V3 to, float radius, Surface surface, V3 tint, float paint, int segs = 8)
        {
            NatureShapes.Tube(b, new List<V3> { from, to }, new List<float> { radius, radius }, segs, 0, 0f, 0f, true, true,
                surface, tint, 0f, surface, paint, 0f);
        }

        /// <summary>A flat round disc standing on <paramref name="bottom"/>.</summary>
        private static void Disc(ShapeBuilder b, V3 bottom, float radius, float height, Surface surface, V3 tint, float paint, float w = 0f)
        {
            NatureShapes.Tube(b, new List<V3> { bottom, bottom + new V3(0f, height, 0f) }, new List<float> { radius, radius }, 28, 0, 0f, 0f, true, true,
                surface, tint, 0f, surface, paint, w);
        }

        /// <summary>A ring (a thin tube bent into a circle) in the plane of e1 and e2.</summary>
        private static void Ring(ShapeBuilder b, V3 centre, V3 e1, V3 e2, float radius, float thickness, Surface surface, V3 tint, float paint, float w = 0f)
        {
            var pts = new List<V3>();
            var r = new List<float>();
            const int n = 32;
            for (int k = 0; k <= n + 1; k++)
            {
                double a = Math.PI * 2 * k / n;
                pts.Add(centre + e1 * ((float)Math.Cos(a) * radius) + e2 * ((float)Math.Sin(a) * radius));
                r.Add(thickness);
            }
            NatureShapes.Tube(b, pts, r, 6, 0, 0f, 0f, false, false, surface, tint, 0f, surface, paint, w);
        }

        private static void NoPaint(MeshData m)
        {
            for (int k = 0; k < m.Paint.Length; k++) m.Paint[k] = 0f;
        }
    }

    /// <summary>
    /// The house cricket, made from numbers: a body (head, eyes, the shield behind the head, a
    /// banded abdomen, folded wings, tail feelers and long antennae) and separate legs, so the
    /// game can swing them as the cricket walks and kick the big back legs when it jumps away.
    /// In "cricket units": the body is 1 long along +Z (head forward), standing on y = 0.
    /// </summary>
    public static class InsectShapes
    {
        /// <summary>Where each leg joins the body, for the right side (x &gt; 0); mirror x for the left.</summary>
        public static readonly V3[] Hips = { new V3(0.07f, 0.12f, 0.24f), new V3(0.08f, 0.11f, 0.12f), new V3(0.09f, 0.13f, 0f) };

        private static void Ellipsoid(ShapeBuilder b, V3 centre, V3 radii, V3 tint, int rows = 8, int cols = 12)
        {
            NatureShapes.Ball(b, rows, cols, u => centre + new V3(u.X * radii.X, u.Y * radii.Y, u.Z * radii.Z), Surface.Chitin, 0f, 0);
            // Ball paints with a plain tint: set this piece's tint, and v = how far along the body (for the bands).
            b.ChitinLast((rows + 1) * (cols + 1), tint);
        }

        public static MeshData CricketBody()
        {
            var b = new ShapeBuilder();
            Ellipsoid(b, new V3(0f, 0.15f, -0.1f), new V3(0.12f, 0.1f, 0.32f), new V3(1f, 1f, 1f), 10, 14);       // abdomen
            Ellipsoid(b, new V3(0f, 0.17f, 0.22f), new V3(0.115f, 0.1f, 0.09f), new V3(0.85f, 0.82f, 0.8f));     // shield
            Ellipsoid(b, new V3(0f, 0.17f, 0.36f), new V3(0.1f, 0.11f, 0.1f), new V3(0.75f, 0.7f, 0.66f));       // head
            for (int side = -1; side <= 1; side += 2)
            {
                Ellipsoid(b, new V3(side * 0.08f, 0.2f, 0.4f), new V3(0.035f, 0.04f, 0.035f), new V3(0.18f, 0.16f, 0.15f), 6, 8); // eye
                // Folded wings lying over the back.
                var wingBase = new V3(side * 0.035f, 0.245f, 0.17f);
                NatureShapes.Blade(b, wingBase, new V3(side * 0.05f, -0.06f, -1f).Normalised, new V3(1f, 0f, 0f), new V3(0f, 1f, 0f),
                    0.55f, 0.2f, 0.06f, 0.02f, new V3(1.15f, 1.1f, 0.95f), Surface.Wing, 0f, 0f, false);
                // Tail feelers.
                Feeler(b, new[] { new V3(side * 0.04f, 0.13f, -0.4f), new V3(side * 0.08f, 0.15f, -0.52f), new V3(side * 0.12f, 0.17f, -0.62f) }, 0.012f);
                // Antennae: long and arching back over the body.
                Feeler(b, new[]
                {
                    new V3(side * 0.04f, 0.22f, 0.44f), new V3(side * 0.08f, 0.3f, 0.58f), new V3(side * 0.18f, 0.36f, 0.66f),
                    new V3(side * 0.32f, 0.36f, 0.62f), new V3(side * 0.45f, 0.32f, 0.45f), new V3(side * 0.55f, 0.27f, 0.2f),
                }, 0.008f);
            }
            return b.Build();
        }

        private static void Feeler(ShapeBuilder b, V3[] points, float radius)
        {
            var c = new List<V3>(points);
            var r = new List<float>();
            for (int k = 0; k < points.Length; k++) r.Add(radius * (1f - 0.5f * k / (points.Length - 1)));
            NatureShapes.Tube(b, c, r, 4, 0, 0f, 0f, false, true, Surface.Chitin, new V3(0.7f, 0.66f, 0.6f), 0f, Surface.Chitin, 1f, 0f);
        }

        /// <summary>A front or middle leg from the hip (at the origin), out to the side and down to the ground. side = 1 right, -1 left.</summary>
        public static MeshData Leg(int side, float hipHeight)
        {
            var b = new ShapeBuilder();
            var c = new List<V3> { new V3(0f, 0f, 0f), new V3(side * 0.12f, 0.05f, 0.02f), new V3(side * 0.2f, -hipHeight * 0.5f, 0.04f), new V3(side * 0.24f, -hipHeight, 0.06f) };
            NatureShapes.Tube(b, c, new List<float> { 0.02f, 0.018f, 0.012f, 0.009f }, 5, 0, 0f, 0f, false, true, Surface.Chitin, new V3(0.9f, 0.86f, 0.8f), 0f, Surface.Chitin, 1f, 0f);
            return b.Build();
        }

        /// <summary>A big jumping back leg: a thick thigh up and back to the knee, then the shin down to the ground. side = 1 right, -1 left.</summary>
        public static MeshData HindLeg(int side, float hipHeight)
        {
            var b = new ShapeBuilder();
            var thigh = new List<V3> { new V3(0f, 0f, 0f), new V3(side * 0.05f, 0.05f, -0.12f), new V3(side * 0.08f, 0.11f, -0.3f) };
            NatureShapes.Tube(b, thigh, new List<float> { 0.035f, 0.042f, 0.02f }, 7, 0, 0f, 0f, true, true, Surface.Chitin, new V3(1f, 0.95f, 0.88f), 0f, Surface.Chitin, 1f, 0f);
            var shin = new List<V3> { new V3(side * 0.08f, 0.11f, -0.3f), new V3(side * 0.1f, 0.02f, -0.24f), new V3(side * 0.11f, -hipHeight, -0.17f) };
            NatureShapes.Tube(b, shin, new List<float> { 0.016f, 0.013f, 0.01f }, 5, 0, 0f, 0f, false, true, Surface.Chitin, new V3(0.85f, 0.8f, 0.74f), 0f, Surface.Chitin, 1f, 0f);
            return b.Build();
        }
    }
}
