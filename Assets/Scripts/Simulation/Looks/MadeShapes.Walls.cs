using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The walls and steps of infrastructure part 5: tall wall, retaining wall, arched wall, ruined
    /// wall and steps. Each comes in every material (classic is dry stone laid in the pattern,
    /// timber is boards), keeps the piece's size box and stands on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        /// <summary>The new wall kinds (not the original wall, which keeps its own shapes).</summary>
        public static bool IsWallKind(PartKind kind)
            => kind == PartKind.TallWall || kind == PartKind.RetainingWall || kind == PartKind.ArchedWall || kind == PartKind.RuinedWall;

        /// <summary>The arch's opening: half its width and the height of its top, at scale 1.</summary>
        public const float ArchHalfWidth = 0.21f, ArchTop = 0.5f;

        /// <summary>A part 5 piece in a material.</summary>
        private static MeshData WallPiece(PartKind kind, PartMaterial material, PartPattern pattern)
        {
            var i = Parts.Info(kind);
            float code = PartMaterials.BlockCode(material, pattern);
            bool boards = material == PartMaterial.Timber;
            bool blockCap = material != PartMaterial.Classic;
            switch (kind)
            {
                case PartKind.TallWall:
                    return boards ? BoardWall(i.SizeX, i.SizeY, i.SizeZ) : Wall(i.SizeX, i.SizeY, i.SizeZ, code, blockCap);
                case PartKind.RetainingWall: return RetainingWall(i.SizeX, i.SizeY, i.SizeZ, code, boards);
                case PartKind.ArchedWall: return ArchedWall(i.SizeX, i.SizeY, i.SizeZ, code, boards);
                case PartKind.RuinedWall: return RuinedWall(i.SizeX, i.SizeY, i.SizeZ, code, boards);
                case PartKind.Steps: return Steps(i.SizeX, i.SizeY, i.SizeZ, code, boards);
                default: return null;
            }
        }

        private static Surface WallSurface(bool boards) => boards ? Surface.Planks : Surface.Blocks;
        private static float WallW(bool boards, float code) => boards ? 0.1f : code;

        /// <summary>
        /// A thick wall leaning back a little, with a heavy coping and drain holes along the bottom
        /// of the front (local -Z). The soil of a terrace sits behind it.
        /// </summary>
        public static MeshData RetainingWall(float sx, float sy, float sz, float code, bool boards)
        {
            var b = new ShapeBuilder();
            float cap = 0.06f;
            // Two courses: a wider footing and the wall above, so the face steps back like a real one.
            b.Box(new V3(0f, 0.09f, 0f), new V3(sx, 0.18f, sz), WallSurface(boards), new V3(0.92f, 0.92f, 0.92f), 1f, 1, WallW(boards, code));
            b.Box(new V3(0f, (0.18f + sy - cap) * 0.5f, 0.02f), new V3(sx, sy - cap - 0.18f, sz - 0.04f), WallSurface(boards), White, 1f, 1, WallW(boards, code));
            b.Box(new V3(0f, sy - cap * 0.5f, 0f), new V3(sx + 0.02f, cap, sz + 0.02f), boards ? Surface.Planks : Surface.Stone, new V3(1.05f, 1.05f, 1.05f), 1f, 0);
            // Drain holes: dark little squares on the front face.
            for (int k = -1; k <= 1; k += 2)
                b.Box(new V3(k * sx * 0.25f, 0.24f, -sz * 0.5f + 0.015f), new V3(0.04f, 0.04f, 0.012f), Surface.Stone, new V3(0.12f, 0.11f, 0.1f), 0f, 0);
            return b.Build();
        }

        /// <summary>A wall with a round-topped arch through the middle, edged with a ring of wedge stones.</summary>
        public static MeshData ArchedWall(float sx, float sy, float sz, float code, bool boards)
        {
            var b = new ShapeBuilder();
            ArchedWall(b, sx, sy, sz, code, boards, ArchHalfWidth, ArchTop);
            return b.Build();
        }

        /// <summary>Adds a wall with an arch of half-width r whose top is at archTop.</summary>
        private static void ArchedWall(ShapeBuilder b, float sx, float sy, float sz, float code, bool boards, float r, float archTop)
        {
            var surface = WallSurface(boards);
            float w = WallW(boards, code), cap = 0.05f, spring = archTop - r, wallTop = sy - cap;
            // The two sides of the arch, full height.
            float pier = sx * 0.5f - r;
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * (r + pier * 0.5f), wallTop * 0.5f, 0f), new V3(pier, wallTop, sz), surface, White, 1f, 1, w);
            // Over the opening: thin upright slices down to the curve of the arch.
            const int slices = 10;
            for (int k = 0; k < slices; k++)
            {
                float x0 = -r + 2f * r * k / slices, x1 = -r + 2f * r * (k + 1) / slices, xm = (x0 + x1) * 0.5f;
                float under = spring + (float)Math.Sqrt(Math.Max(0.0, r * r - xm * xm));
                b.Box(new V3(xm, (under + wallTop) * 0.5f, 0f), new V3(x1 - x0 + 0.002f, wallTop - under, sz), surface, White, 1f, 1, w);
            }
            // The ring of wedge stones round the arch, standing a little proud of both faces.
            const int stones = 9;
            for (int k = 0; k < stones; k++)
            {
                double a = Math.PI * (k + 0.5) / stones;
                float cx = (float)Math.Cos(a) * (r + 0.035f), cy = spring + (float)Math.Sin(a) * (r + 0.035f);
                var radial = new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
                var tangent = new V3(-radial.Y, radial.X, 0f);
                float shade = 0.95f + 0.12f * NatureShapes.Hash(171, k, 1);
                b.Box(new V3(cx, cy, 0f), tangent, radial, new V3(0f, 0f, 1f), new V3(0.032f, 0.036f, sz * 0.5f + 0.008f),
                    boards ? Surface.Planks : Surface.Stone, new V3(shade, shade, shade), 1f, 1, 0f);
            }
            b.Box(new V3(0f, sy - cap * 0.5f, 0f), new V3(sx + 0.02f, cap, sz + 0.03f), boards ? Surface.Planks : Surface.Stone, new V3(1.06f, 1.06f, 1.06f), 1f, 0);
        }

        /// <summary>How many uprights a ruined wall is made of.</summary>
        public const int RuinSlices = 8;

        /// <summary>0 for a ruined wall's middle uprights, 1 for the ones at its ends.</summary>
        private static float RuinEdge(int k) => Math.Abs(k - (RuinSlices - 1) * 0.5f) / ((RuinSlices - 1) * 0.5f);

        /// <summary>The height of a ruined wall's upright: taller at the ends, crumbling in the middle, with a little randomness.</summary>
        private static float RuinStump(int k, float sy)
        {
            float edge = RuinEdge(k);
            return Math.Min(sy * (0.35f + 0.5f * edge * edge + 0.18f * NatureShapes.Hash(173, k, 1)), sy - 0.03f);
        }

        /// <summary>The height of a ruined wall's top at x along it (at scale 1), with the loose stone if there is one.</summary>
        public static float RuinTopAt(float x)
        {
            var i = Parts.Info(PartKind.RuinedWall);
            int k = (int)((x / i.SizeX + 0.5f) * RuinSlices);
            k = k < 0 ? 0 : (k >= RuinSlices ? RuinSlices - 1 : k);
            return RuinStump(k, i.SizeY) + (NatureShapes.Hash(173, k, 3) > 0.45f ? 0.042f : 0f);
        }

        /// <summary>A broken old wall: uprights of different heights, a few loose stones on top, moss in the gaps.</summary>
        public static MeshData RuinedWall(float sx, float sy, float sz, float code, bool boards)
        {
            var b = new ShapeBuilder();
            var surface = WallSurface(boards);
            float w = WallW(boards, code);
            const int slices = RuinSlices;
            float width = sx / slices;
            for (int k = 0; k < slices; k++)
            {
                float edge = RuinEdge(k), h = RuinStump(k, sy);
                float x = -sx * 0.5f + width * (k + 0.5f);
                b.Box(new V3(x, h * 0.5f, 0f), new V3(width + 0.002f, h, sz * (0.9f + 0.1f * NatureShapes.Hash(173, k, 2))), surface, White, 1f, 1, w);
                // A loose stone on some of the tops, set at an angle.
                if (NatureShapes.Hash(173, k, 3) > 0.45f)
                {
                    double a = (NatureShapes.Hash(173, k, 4) - 0.5) * 0.6;
                    var ax = new V3((float)Math.Cos(a), (float)Math.Sin(a) * 0.3f, (float)Math.Sin(a));
                    ax = ax * (1f / ax.Length);
                    var ay = V3.Cross(new V3(0f, 0f, 1f), ax);
                    ay = ay * (1f / ay.Length);
                    var az = V3.Cross(ax, ay);
                    b.Box(new V3(x, h + 0.022f, 0f), ax, ay, az, new V3(width * 0.4f, 0.02f, sz * 0.38f),
                        boards ? Surface.Planks : Surface.Stone, new V3(0.95f, 0.95f, 0.95f), 1f, 0, 0f);
                }
                // Moss on the lower, wetter tops.
                if (edge < 0.6f)
                    b.Box(new V3(x, h + 0.006f, 0f), new V3(width * 0.8f, 0.014f, sz * 0.8f), Surface.Moss, new V3(0.33f, 0.5f, 0.2f), 0f, 2, 0f);
            }
            return b.Build();
        }

        /// <summary>Three steps rising towards the back (local +Z), each a solid block down to the ground.</summary>
        public static MeshData Steps(float sx, float sy, float sz, float code, bool boards)
        {
            var b = new ShapeBuilder();
            const int n = 3;
            float tread = sz / n, rise = sy / n;
            for (int k = 0; k < n; k++)
            {
                float z0 = -sz * 0.5f + tread * k, h = rise * (k + 1);
                float shade = 0.92f + 0.08f * k;
                // Each step is its own block from the ground up, so no faces overlap. vAxis 2 lays the
                // pattern flat on the tread.
                b.Box(new V3(0f, h * 0.5f, z0 + tread * 0.5f), new V3(sx, h, tread), WallSurface(boards), new V3(shade, shade, shade), 1f, 2, WallW(boards, code));
                // A nosing: the front edge of each step stands out a little.
                b.Box(new V3(0f, h - 0.012f, z0 + 0.012f), new V3(sx + 0.01f, 0.024f, 0.03f), boards ? Surface.Planks : Surface.Stone, new V3(1.05f, 1.05f, 1.05f), 1f, 0);
            }
            return b.Build();
        }
    }
}
