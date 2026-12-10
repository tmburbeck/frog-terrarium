using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The bricks and structures of infrastructure part 6: a single brick, a column, a roof, a
    /// footbridge, a well, an archway and a tower. Each structure comes in every material (classic is
    /// dressed stone or clay tiles, timber is boards or shingles), keeps the piece's size box and
    /// stands on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        /// <summary>The structure kinds that take materials (not the single brick).</summary>
        public static bool IsStructureKind(PartKind kind)
            => kind == PartKind.Column || kind == PartKind.Roof || kind == PartKind.Bridge || kind == PartKind.Well
            || kind == PartKind.Archway || kind == PartKind.Tower;

        /// <summary>The archway's opening: half its width and the height of its top, at scale 1. Tall enough for the builder.</summary>
        public const float ArchwayHalfWidth = 0.3f, ArchwayTop = 0.98f;

        /// <summary>The bridge deck: how high it is at the ends and how much higher in the middle, at scale 1.</summary>
        public const float BridgeEnd = 0.05f, BridgeRise = 0.17f;
        /// <summary>How high the low walls along the bridge stand above the deck, and how thick they are.</summary>
        public const float BridgeParapet = 0.12f, BridgeWall = 0.06f;

        /// <summary>Height of the bridge deck above its base at t (0 = one end, 1 = the other), at scale 1.</summary>
        public static float BridgeDeck(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return BridgeEnd + BridgeRise * (float)Math.Sin(Math.PI * t);
        }

        /// <summary>A structure in a material.</summary>
        private static MeshData StructurePiece(PartKind kind, PartMaterial material, PartPattern pattern)
        {
            var i = Parts.Info(kind);
            float code = PartMaterials.BlockCode(material, pattern);
            bool boards = material == PartMaterial.Timber;
            bool classic = material == PartMaterial.Classic;
            switch (kind)
            {
                case PartKind.Column: return Column(i.SizeX, i.SizeY, code, boards, classic);
                case PartKind.Roof: return Roof(i.SizeX, i.SizeY, i.SizeZ, classic ? PartMaterials.BlockCode(PartMaterial.Brick, pattern) : code, boards);
                case PartKind.Bridge: return Bridge(i.SizeX, i.SizeZ, code, boards);
                case PartKind.Well: return Well(i.SizeX, i.SizeY, code, boards);
                case PartKind.Archway: return Archway(i.SizeX, i.SizeY, i.SizeZ, code, boards);
                case PartKind.Tower: return Tower(i.SizeX, i.SizeY, code, boards);
                default: return null;
            }
        }

        /// <summary>One brick, a hair smaller than its box so a stack shows its joints.</summary>
        public static MeshData Brick(PartInfo i)
        {
            var b = new ShapeBuilder();
            const float joint = 0.004f;
            b.Box(new V3(0f, (i.SizeY - joint) * 0.5f, 0f), new V3(i.SizeX - joint, i.SizeY - joint, i.SizeZ - joint), Surface.Stone, White, 1f, 1, 0f);
            return b.Build();
        }

        /// <summary>A round upright with no lid, in a material (or plain stone).</summary>
        private static void Drum(ShapeBuilder b, float y0, float y1, float r0, float r1, Surface surface, V3 tint, float w, int segs, bool capTop)
        {
            NatureShapes.Tube(b, new List<V3> { new V3(0f, y0, 0f), new V3(0f, y1, 0f) }, new List<float> { r0, r1 }, segs, 0, 0f, 0f,
                false, capTop, surface, tint, 0f, surface == Surface.Blocks ? Surface.Stone : surface, 1f, w);
        }

        /// <summary>A classical column: a square plinth, a round base, a tapering shaft, a capital and a square top.</summary>
        public static MeshData Column(float sx, float sy, float code, bool boards, bool classic)
        {
            var b = new ShapeBuilder();
            var surface = classic ? Surface.Stone : WallSurface(boards);
            float w = classic ? 0f : WallW(boards, code);
            var trim = boards ? Surface.Planks : Surface.Stone;
            float r = sx * 0.33f;
            b.Box(new V3(0f, 0.03f, 0f), new V3(sx, 0.06f, sx), trim, new V3(0.95f, 0.95f, 0.95f), 1f, 1, 0f);
            Drum(b, 0.06f, 0.1f, r * 1.25f, r * 1.15f, trim, White, 0f, 20, true);
            Drum(b, 0.1f, sy - 0.1f, r, r * 0.88f, surface, White, w, 20, false);
            Drum(b, sy - 0.1f, sy - 0.06f, r * 0.92f, r * 1.25f, trim, White, 0f, 20, true);
            b.Box(new V3(0f, sy - 0.03f, 0f), new V3(sx, 0.06f, sx), trim, new V3(1.04f, 1.04f, 1.04f), 1f, 1, 0f);
            return b.Build();
        }

        /// <summary>
        /// A pitched roof with its ridge along X: two tiled slopes from the ridge down past the edges,
        /// filled gable ends and a ridge cap. Open underneath, so frogs shelter in it.
        /// </summary>
        public static MeshData Roof(float sx, float sy, float sz, float code, bool boards)
        {
            var b = new ShapeBuilder();
            float hz = sz * 0.5f, thick = 0.035f, eave = 0.02f;
            var tiles = boards ? Surface.Planks : Surface.Blocks;
            float w = boards ? 0.06f : code;
            for (int side = -1; side <= 1; side += 2)
            {
                var top = new V3(0f, sy - thick * 0.6f, 0f);
                var low = new V3(0f, eave, side * hz);
                var along = low - top;
                float length = along.Length;
                var az = along * (1f / length);
                var ax = new V3(1f, 0f, 0f);
                var ay = V3.Cross(az, ax);
                if (ay.Y < 0f) ay = ay * -1f;
                b.Box((top + low) * 0.5f, ax, ay, az, new V3(sx * 0.5f, thick * 0.5f, length * 0.5f), tiles, White, 1f, 2, w);
            }
            // Gable ends, a little in from the edges so the tiles overhang them.
            var gable = boards ? Surface.Planks : Surface.Stone;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (sx * 0.5f - 0.04f);
                var n = new V3(side, 0f, 0f);
                var tint = new V3(0.82f, 0.78f, 0.74f);
                b.BeginPiece();
                int a = b.Add(new V3(x, eave, -hz + thick), n, tint, gable, -hz, 0f, 0.05f, 1f);
                int c = b.Add(new V3(x, eave, hz - thick), n, tint, gable, hz, 0f, 0.05f, 1f);
                int d = b.Add(new V3(x, sy - thick * 1.5f, 0f), n, tint, gable, 0f, sy, 0.05f, 1f);
                b.Tri(a, c, d);
            }
            Rod(b, new V3(-sx * 0.5f, sy - 0.02f, 0f), new V3(sx * 0.5f, sy - 0.02f, 0f), 0.022f, boards ? Surface.Planks : Surface.Stone, new V3(0.85f, 0.85f, 0.85f), 1f, 8);
            return b.Build();
        }

        /// <summary>
        /// A humpbacked footbridge along Z: an arched deck from end to end with a low wall along each
        /// side, solid down to the arch underneath.
        /// </summary>
        public static MeshData Bridge(float sx, float sz, float code, bool boards)
        {
            var b = new ShapeBuilder();
            var surface = WallSurface(boards);
            float w = WallW(boards, code);
            const int slices = 16;
            float wall = BridgeWall, inner = sx * 0.5f - wall;
            for (int k = 0; k < slices; k++)
            {
                float t0 = k / (float)slices, t1 = (k + 1) / (float)slices, tm = (t0 + t1) * 0.5f;
                float z0 = -sz * 0.5f + sz * t0, z1 = -sz * 0.5f + sz * t1;
                float deck = BridgeDeck(tm);
                // The underside: an arch, touching the ground only at the ends.
                float under = Math.Max(0f, deck - 0.06f - 0.03f * (1f - (float)Math.Sin(Math.PI * tm)));
                under = Math.Min(under, BridgeRise * 0.75f * (float)Math.Sin(Math.PI * tm));
                float len = z1 - z0 + 0.004f;
                float shade = 0.94f + 0.08f * NatureShapes.Hash(181, k, 1);
                // The deck, laid flat (pattern on the top), and the two side walls.
                b.Box(new V3(0f, (under + deck) * 0.5f, (z0 + z1) * 0.5f), new V3(inner * 2f, deck - under, len), surface, new V3(shade, shade, shade), 1f, 2, w);
                for (int side = -1; side <= 1; side += 2)
                    b.Box(new V3(side * (inner + wall * 0.5f), (under + deck + BridgeParapet) * 0.5f, (z0 + z1) * 0.5f),
                        new V3(wall, deck + BridgeParapet - under, len), surface, White, 1f, 1, w);
            }
            // Coping stones along the tops of the side walls.
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < slices; k++)
                {
                    float tm = (k + 0.5f) / slices;
                    b.Box(new V3(side * (inner + wall * 0.5f), BridgeDeck(tm) + BridgeParapet + 0.008f, -sz * 0.5f + sz * tm),
                        new V3(wall + 0.012f, 0.016f, sz / slices + 0.004f), boards ? Surface.Planks : Surface.Stone, new V3(1.06f, 1.06f, 1.06f), 1f, 0, 0f);
                }
            return b.Build();
        }

        /// <summary>A round well: a stone ring with a rim, dark water inside, two posts, a winch, a bucket and a little roof.</summary>
        public static MeshData Well(float sx, float sy, float code, bool boards)
        {
            var b = new ShapeBuilder();
            var surface = WallSurface(boards);
            float w = WallW(boards, code);
            float r = sx * 0.45f, ringTop = 0.3f;
            Drum(b, 0f, ringTop, r, r, surface, White, w, 22, false);
            Drum(b, 0.05f, ringTop, r - 0.05f, r - 0.05f, surface, new V3(0.7f, 0.7f, 0.7f), w, 22, false);
            Ring(b, new V3(0f, ringTop, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), r - 0.025f, 0.032f, boards ? Surface.Planks : Surface.Stone, new V3(1.05f, 1.05f, 1.05f), 1f);
            // Water, deep down.
            Disc(b, new V3(0f, 0.18f, 0f), r - 0.05f, 0.004f, Surface.Plastic, new V3(0.05f, 0.1f, 0.12f), 0f);
            // Posts, winch and rope.
            var wood = new V3(0.55f, 0.4f, 0.26f);
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * (r - 0.02f), (ringTop + sy - 0.14f) * 0.5f, 0f), new V3(0.035f, sy - 0.14f - ringTop, 0.035f), Surface.Planks, wood, 0f, 1, 0f);
            float winch = sy - 0.24f;
            Rod(b, new V3(-r, winch, 0f), new V3(r, winch, 0f), 0.022f, Surface.Planks, wood, 0f, 10);
            Rod(b, new V3(0f, winch, 0f), new V3(0f, 0.42f, 0f), 0.004f, Surface.Planks, new V3(0.75f, 0.68f, 0.5f), 0f, 5);
            Disc(b, new V3(0f, 0.36f, 0f), 0.04f, 0.06f, Surface.Metal, new V3(0.45f, 0.44f, 0.42f), 0f);
            // The roof: two little slopes over the winch.
            for (int side = -1; side <= 1; side += 2)
            {
                var top = new V3(0f, sy - 0.01f, 0f);
                var low = new V3(0f, sy - 0.15f, side * (r + 0.03f));
                var along = low - top;
                float length = along.Length;
                var az = along * (1f / length);
                var ax = new V3(1f, 0f, 0f);
                var ay = V3.Cross(az, ax);
                if (ay.Y < 0f) ay = ay * -1f;
                b.Box((top + low) * 0.5f, ax, ay, az, new V3(r + 0.04f, 0.012f, length * 0.5f), Surface.Planks, new V3(0.5f, 0.36f, 0.24f), 0f, 2, 0.05f);
            }
            return b.Build();
        }

        /// <summary>A free-standing gateway: two piers with a tall arch between, a cornice and plinths.</summary>
        public static MeshData Archway(float sx, float sy, float sz, float code, bool boards)
        {
            var b = new ShapeBuilder();
            float cornice = 0.06f;
            ArchedWall(b, sx, sy - cornice, sz, code, boards, ArchwayHalfWidth, ArchwayTop);
            var trim = boards ? Surface.Planks : Surface.Stone;
            b.Box(new V3(0f, sy - cornice * 0.5f, 0f), new V3(sx + 0.04f, cornice, sz + 0.05f), trim, new V3(1.08f, 1.08f, 1.08f), 1f, 0);
            float pier = sx * 0.5f - ArchwayHalfWidth;
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * (ArchwayHalfWidth + pier * 0.5f), 0.04f, 0f), new V3(pier + 0.03f, 0.08f, sz + 0.03f), trim, new V3(0.94f, 0.94f, 0.94f), 1f, 1, 0f);
            return b.Build();
        }

        /// <summary>A round tower: a stone drum with a corbelled band, battlements, slit windows and a door at the front (-Z).</summary>
        public static MeshData Tower(float sx, float sy, float code, bool boards)
        {
            var b = new ShapeBuilder();
            var surface = WallSurface(boards);
            float w = WallW(boards, code);
            float r = sx * 0.44f, body = sy - 0.24f;
            Drum(b, 0f, body, r * 1.04f, r, surface, White, w, 28, true);
            var trim = boards ? Surface.Planks : Surface.Stone;
            Drum(b, body - 0.04f, body + 0.04f, r, r * 1.12f, trim, new V3(1.05f, 1.05f, 1.05f), 0f, 28, true);
            // Battlements: square stones round the top with gaps between.
            const int merlons = 8;
            float mr = r * 1.06f;
            for (int k = 0; k < merlons; k++)
            {
                double a = 2 * Math.PI * k / merlons;
                var radial = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                var tangent = new V3(radial.Z, 0f, -radial.X);
                b.Box(new V3(radial.X * mr, body + 0.04f + 0.08f, radial.Z * mr), tangent, new V3(0f, 1f, 0f), radial,
                    new V3(0.075f, 0.08f, 0.05f), surface, White, 1f, 1, w);
            }
            // A dark door at the front and slit windows up the sides.
            var dark = new V3(0.07f, 0.06f, 0.05f);
            b.Box(new V3(0f, 0.15f, -r - 0.005f), new V3(0.16f, 0.3f, 0.02f), Surface.Planks, new V3(0.32f, 0.22f, 0.14f), 0f, 1, 0.04f);
            b.Box(new V3(0f, 0.33f, -r - 0.008f), new V3(0.2f, 0.05f, 0.025f), trim, new V3(1.05f, 1.05f, 1.05f), 1f, 0);
            for (int k = 0; k < 4; k++)
            {
                double a = 2 * Math.PI * (k + 0.5) / 4;
                var radial = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                var tangent = new V3(radial.Z, 0f, -radial.X);
                float y = body * (k % 2 == 0 ? 0.48f : 0.72f);
                b.Box(new V3(radial.X * (r * 0.99f), y, radial.Z * (r * 0.99f)), tangent, new V3(0f, 1f, 0f), radial,
                    new V3(0.018f, 0.07f, 0.012f), Surface.Stone, dark, 0f, 1, 0f);
            }
            return b.Build();
        }
    }
}
