using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The decorated panel standing behind the back glass of the tank, like the foam rock and cork
    /// backgrounds real terrarium keepers fit. There are thirteen kinds (see <see cref="Name"/>):
    ///   0 rock face with ledges, 1 slabs of cork bark with moss, 2 layered sandstone,
    ///   3 rounded river stones, 4 rough ridged lava rock (each style set has one of these five),
    ///   and, from the room upgrades, 5 jungle roots over dark earth, 6 temple ruins (stone blocks,
    ///   pillars and a carved frog face), 7 a dark cave with glowing mushrooms, 8 a rock face
    ///   with waterfalls running down it, and four painted scenes with cut-out pieces in front (see
    ///   <see cref="BackWallScenes"/>): 9 a sunken ship, 10 a city skyline, 11 outer space, 12 a cartoon meadow.
    /// The panel's front is shaped in depth (it is not a flat picture), so it shifts and catches
    /// the light differently as the camera turns. In the shape's own space x runs along the back
    /// glass (centred), y goes up from the bottom of the tank, and z goes back away from the glass
    /// (0 = touching the glass).
    /// Drawing only: nothing here changes the simulation.
    /// </summary>
    public static class BackWallShapes
    {
        /// <summary>How far the panel reaches back from the glass at its deepest.</summary>
        public const float Depth = 0.6f;
        /// <summary>How far back the panel reaches in deep relief (bolder rock with big outcrops and hollows).</summary>
        public const float DeepDepth = 1.4f;
        /// <summary>How much further back than its theme the wall brush can carve (see <see cref="WallSculpt"/>).</summary>
        public const float CarveDepth = 0.8f;
        /// <summary>Distance between the corners of the panel's surface.</summary>
        public const float Step = 0.16f;
        /// <summary>How many kinds of panel there are.</summary>
        public const int KindCount = 13;
        public const int RockFace = 0, CorkBark = 1, Sandstone = 2, RiverStones = 3, LavaRock = 4,
            JungleRoots = 5, TempleRuins = 6, MushroomCave = 7, WaterfallRock = 8,
            SunkenShip = 9, CitySkyline = 10, OuterSpace = 11, Cartoon = 12;

        /// <summary>Whether a kind is a painted scene: it has all its own colours, and pieces standing in layers in front.</summary>
        public static bool IsScene(int kind) => kind >= SunkenShip && kind <= Cartoon;

        /// <summary>The panel kind each style set comes with (Moonlit and Snowy peaks have the rock face).</summary>
        public static int ForStyle(int style)
        {
            switch (style)
            {
                case 6: return RiverStones;  // Zen garden
                case 8: case 9: return Sandstone; // Red rock, Savanna
                case TankLooks.CloudForestStyle: return WaterfallRock;
                case TankLooks.MangroveStyle: return JungleRoots;
                case TankLooks.CavernStyle: return MushroomCave;
                default: return style >= 1 && style <= 4 ? style : RockFace;
            }
        }

        /// <summary>What the panel is called in the menus.</summary>
        public static string Name(int kind)
        {
            switch (kind)
            {
                case CorkBark: return "Cork bark";
                case Sandstone: return "Sandstone layers";
                case RiverStones: return "River stones";
                case LavaRock: return "Lava rock";
                case JungleRoots: return "Jungle roots";
                case TempleRuins: return "Temple ruins";
                case MushroomCave: return "Mushroom cave";
                case WaterfallRock: return "Waterfall rock";
                case SunkenShip: return "Sunken ship";
                case CitySkyline: return "City skyline";
                case OuterSpace: return "Outer space";
                case Cartoon: return "Cartoon meadow";
                default: return "Rock face";
            }
        }

        /// <summary>
        /// The panel's main colour (sRGB, 0 to 1). The rock face, sandstone, river stones and lava rock
        /// take the style set's stone colour; cork and the newer kinds have their own.
        /// </summary>
        public static V3 BaseColour(int kind, int style)
        {
            switch (kind)
            {
                case CorkBark: return new V3(0.36f, 0.25f, 0.17f);
                case JungleRoots: return new V3(0.27f, 0.2f, 0.14f);   // dark earth
                case TempleRuins: return new V3(0.66f, 0.58f, 0.45f);  // weathered sandstone blocks
                case MushroomCave: return new V3(0.2f, 0.2f, 0.24f);   // dark cave rock
                case SunkenShip: return new V3(0.16f, 0.36f, 0.42f);   // the scenes paint themselves: this is
                case CitySkyline: return new V3(0.36f, 0.26f, 0.48f);  // only for the panel's edges and back
                case OuterSpace: return new V3(0.12f, 0.1f, 0.2f);
                case Cartoon: return new V3(0.45f, 0.75f, 0.92f);
            }
            var styles = TankLooks.Styles;
            var s = styles[style >= 0 && style < styles.Length ? style : 0];
            var c = new V3(s.Ground[9] / 255f, s.Ground[10] / 255f, s.Ground[11] / 255f);
            if (kind == Sandstone) return (c + new V3(0.86f, 0.62f, 0.42f)) * 0.5f; // lighter and warmer
            if (kind == LavaRock) return (c + new V3(0.12f, 0.11f, 0.11f)) * 0.5f;  // nearly black
            return c;
        }

        /// <summary>The surface the panel itself is made of.</summary>
        private static Surface SurfaceOf(int kind) =>
            kind == CorkBark ? Surface.Bark : kind == TempleRuins ? Surface.Blocks
            : IsScene(kind) && kind != SunkenShip ? Surface.Paint : Surface.Stone;

        /// <summary>
        /// A panel of the given kind, <paramref name="width"/> wide and <paramref name="height"/> tall,
        /// coloured for <paramref name="style"/> where the kind follows the style set.
        /// <paramref name="variant"/> picks another layout of the same kind (0 is the usual one).
        /// <paramref name="sculpt"/>, if given, is the player's own shaping at a point of the panel
        /// (x, y in the panel's space; -1 carved back by up to <see cref="CarveDepth"/>, 1 pushed out
        /// to the glass), on top of the theme's relief.
        /// </summary>
        public static MeshData Build(int kind, int style, float width, float height, bool deep = false, bool living = false, int variant = 0,
            Func<float, float, float> sculpt = null)
        {
            float depth = deep ? DeepDepth : Depth;
            if (kind < 0 || kind >= KindCount) kind = RockFace;
            var b = new ShapeBuilder();
            int cols = Math.Max(2, (int)Math.Ceiling(width / Step) + 1);
            int rows = Math.Max(2, (int)Math.Ceiling(height / Step) + 1);
            var toTank = new V3(0f, 0f, -1f);
            var surface = SurfaceOf(kind);
            bool scene = IsScene(kind);
            // The last number: moss (cork), lichen (stone), or the block pattern (temple: running bond, dry stone).
            float w = kind == CorkBark ? 0.55f : kind == Sandstone ? 0.05f : kind == LavaRock ? 0.1f
                : kind == TempleRuins ? 0f : kind == JungleRoots || kind == MushroomCave ? 0.6f : 0.35f;
            // Temple blocks are laid in "metres" by the shader: scale the wall down so blocks come out big.
            float uv = kind == TempleRuins ? 0.3f : 1f;
            // A different variant (each section of a split wall has its own) shuffles the rock, so two
            // sections of the same theme side by side never look copied.
            int seed = 7919 + kind * 131 + variant * 977;

            // The shaped front.
            b.BeginPiece();
            int first = b.Count;
            var front = new float[rows, cols];
            for (int i = 0; i < rows; i++)
            {
                float y = Math.Min(height, i * Step);
                for (int j = 0; j < cols; j++)
                {
                    float x = Math.Min(width, j * Step) - width * 0.5f;
                    Relief(kind, seed, x, y, out float r, out float shade, width, height);
                    if (deep && !scene) // (a scene keeps its layers in order: they only spread out)
                    {
                        // Deep relief: stronger shapes, plus big outcrops and hollows across the wall.
                        float big = NatureShapes.Noise3(new V3(x * 0.32f, y * 0.32f, kind * 1.3f), seed + 5) - 0.5f;
                        r = NatureShapes.Clamp01(0.5f + (r - 0.5f) * 1.4f + big * 0.7f);
                        shade *= 0.88f + 0.24f * r; // hollows a little darker
                    }
                    // Thin out the relief near the edges, so it meets the frame neatly.
                    float edge = Math.Min(Math.Min(x + width * 0.5f, width * 0.5f - x), y) / 0.5f;
                    r *= Math.Max(0f, Math.Min(1f, edge)) * 0.85f + 0.15f;
                    float z = (1f - r) * depth;
                    if (sculpt != null)
                    {
                        float s = Math.Max(-1f, Math.Min(1f, sculpt(x, y)));
                        // Pushed out: towards the glass (but never touching it). Carved: further back, and darker in the hollow.
                        z = s >= 0f ? z + (0.04f - z) * s : z - s * CarveDepth;
                        shade *= 1f + 0.3f * Math.Min(0f, s) + 0.08f * Math.Max(0f, s);
                    }
                    front[i, j] = z;
                    var tint = new V3(shade, shade, shade);
                    if (scene) tint = BackWallScenes.PanelTint(kind, seed, x, y, height, shade);
                    if (kind == Sandstone) tint = new V3(shade * 1.04f, shade, shade * 0.95f);
                    // Damp at the bottom: a little moss (cork) or lichen (stone) low down.
                    float damp = surface == Surface.Blocks ? w : scene ? BackWallScenes.PanelLight(kind) : w * (0.6f + 0.4f * (1f - Math.Min(1f, y / height)));
                    b.Add(new V3(x, y, z), toTank, tint, surface, x * uv, y * uv, damp, scene ? 0f : 1f);
                }
            }
            b.Grid(first, rows, cols);
            if (scene) w = 0f;

            // The top edge, the two sides and the flat back, so the panel looks solid from any angle.
            float back = depth + (sculpt != null ? CarveDepth : 0f) + 0.05f;
            var plain = new V3(0.8f, 0.8f, 0.8f);
            b.BeginPiece();
            first = b.Count;
            for (int j = 0; j < cols; j++)
            {
                float x = Math.Min(width, j * Step) - width * 0.5f;
                b.Add(new V3(x, height, front[rows - 1, j]), new V3(0f, 1f, 0f), plain, surface, x * uv, 0f, w);
                b.Add(new V3(x, height, back), new V3(0f, 1f, 0f), plain, surface, x * uv, back * uv, w);
            }
            b.Grid(first, cols, 2);
            for (int side = 0; side < 2; side++)
            {
                int j = side == 0 ? 0 : cols - 1;
                float x = side == 0 ? -width * 0.5f : width * 0.5f;
                var outward = new V3(side == 0 ? -1f : 1f, 0f, 0f);
                b.BeginPiece();
                first = b.Count;
                for (int i = 0; i < rows; i++)
                {
                    float y = Math.Min(height, i * Step);
                    b.Add(new V3(x, y, front[i, j]), outward, plain, surface, 0f, y * uv, w);
                    b.Add(new V3(x, y, back), outward, plain, surface, back * uv, y * uv, w);
                }
                b.Grid(first, rows, 2);
            }
            b.Box(new V3(0f, height * 0.5f, back + 0.02f), new V3(width, height, 0.04f), Surface.Stone, new V3(0.5f, 0.5f, 0.5f));

            // Things standing out from the panel.
            float FrontAt(float x, float y)
            {
                int j = Math.Max(0, Math.Min(cols - 1, (int)Math.Round((x + width * 0.5f) / Step)));
                int i = Math.Max(0, Math.Min(rows - 1, (int)Math.Round(y / Step)));
                return front[i, j];
            }
            switch (kind)
            {
                case JungleRoots: Roots(b, seed, width, height, FrontAt); break;
                case MushroomCave: Mushrooms(b, seed, width, height, FrontAt); break;
                case WaterfallRock: Waterfalls(b, width, height, FrontAt); break;
            }
            if (scene)
            {
                int triangles = b.TriangleCount;
                BackWallScenes.Add(b, kind, seed, width, height, depth, sculpt);
                // The living wall's plants grow in front of the scene's pieces too.
                if (living) b.BringForward(front, triangles, -width * 0.5f, Step);
            }
            if (living) Living(b, seed, width, height, FrontAt);
            return b.Build();
        }

        /// <summary>
        /// The living wall: cushions of moss, clumps of ferns and trailing vines growing all over the
        /// panel. Everything stays behind the glass (z above 0) and below the panel's top. The colours
        /// are the plants' own, whatever the rock.
        /// </summary>
        private static void Living(ShapeBuilder b, int seed, float width, float height, Func<float, float, float> frontAt)
        {
            seed += 333;
            float left = -width * 0.5f + 0.3f, span = width - 0.6f;
            // Moss: flattened cushions, more of them low down where it is damp.
            int mosses = Math.Max(10, (int)(width * 2f));
            for (int k = 0; k < mosses; k++)
            {
                float rx = 0.25f + 0.35f * NatureShapes.Hash(seed, k, 3), ry = rx * (0.45f + 0.3f * NatureShapes.Hash(seed, k, 4));
                float x = -width * 0.5f + rx + 0.1f + (width - 2f * rx - 0.2f) * NatureShapes.Hash(seed, k, 1);
                float t = NatureShapes.Hash(seed, k, 2);
                float y = height * (0.08f + 0.8f * t * t);
                y = Math.Min(height - ry - 0.02f, Math.Max(ry + 0.02f, y));
                float z = Math.Max(0.08f, frontAt(x, y) + 0.02f);
                var c = new V3(x, y, z);
                const int rows = 6, cols = 10;
                NatureShapes.Ball(b, rows, cols, u => c + new V3(u.X * rx, u.Y * ry, u.Z * 0.07f), Surface.Moss, 0f, seed + k);
                float g = 0.85f + 0.3f * NatureShapes.Hash(seed, k, 5);
                b.TintLast((rows + 1) * (cols + 1), new V3(0.3f * g, 0.5f * g, 0.18f * g), 0f);
            }

            // Ferns: clumps of fronds fanning out from a crack in the rock.
            int ferns = Math.Max(4, (int)(width / 1.1f));
            for (int k = 0; k < ferns; k++)
            {
                float x = -width * 0.5f + 1.3f + (width - 2.6f) * (k + 0.2f + 0.6f * NatureShapes.Hash(seed, k, 11)) / ferns;
                float y = Math.Max(0.3f, Math.Min(height - 1.2f, height * (0.25f + 0.5f * NatureShapes.Hash(seed, k, 12))));
                float baseZ = Math.Max(0.12f, frontAt(x, y));
                var at = new V3(x, y, baseZ);
                int fronds = 8 + (int)(4f * NatureShapes.Hash(seed, k, 13));
                for (int f = 0; f < fronds; f++)
                {
                    // Spread over the top half of a circle, so they arch up and out and droop at the tips.
                    double a = Math.PI * (0.08 + 0.84 * (f + 0.5) / fronds) + (NatureShapes.Hash(seed, k * 17 + f, 14) - 0.5) * 0.3;
                    float len = 0.6f + 0.45f * NatureShapes.Hash(seed, k * 17 + f, 15);
                    float outward = Math.Min(0.35f, (baseZ - 0.08f) / len);
                    var along = new V3((float)Math.Cos(a), (float)Math.Sin(a) * 0.9f, -outward).Normalised;
                    var across = V3.Cross(along, new V3(0f, 0f, -1f)).Normalised;
                    var up = V3.Cross(across, along).Normalised;
                    if (up.Z > 0f) up = up * -1f; // the leaf's face looks out into the tank
                    float shade = 0.85f + 0.3f * NatureShapes.Hash(seed, k * 17 + f, 16);
                    NatureShapes.Blade(b, at, along, across, up, len, len * 0.3f, 0.12f, 0.04f, new V3(1f, 1f, 1f), Surface.Fern, 0.1f, 0.9f, false);
                    b.TintLast(4 * 3, new V3(0.28f * shade, 0.52f * shade, 0.2f * shade), 0f);
                }
            }

            // Vines: trailing down from the top edge, with leaves along them.
            int vines = Math.Max(4, (int)(width / 1.8f));
            for (int k = 0; k < vines; k++)
            {
                float x0 = left + span * (k + 0.5f) / vines + 0.6f * (NatureShapes.Hash(seed, k, 21) - 0.5f);
                float drop = height * (0.35f + 0.45f * NatureShapes.Hash(seed, k, 22));
                var line = new System.Collections.Generic.List<V3>();
                var radius = new System.Collections.Generic.List<float>();
                const int steps = 12;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    float y = height - 0.06f - drop * t;
                    float x = x0 + 0.25f * (float)Math.Sin(t * 4f + k);
                    x = Math.Max(left, Math.Min(left + span, x));
                    line.Add(new V3(x, y, Math.Max(0.06f, frontAt(x, y) - 0.02f)));
                    radius.Add(0.022f * (1f - 0.5f * t));
                }
                NatureShapes.Tube(b, line, radius, 6, seed + k, 0f, 0f, false, false, Surface.Stem, new V3(0.4f, 0.5f, 0.25f), 0.6f, Surface.Stem, 0f);
                for (int i = 1; i <= steps; i++)
                {
                    var p = line[i];
                    float side = i % 2 == 0 ? 1f : -1f;
                    float len = 0.17f + 0.08f * NatureShapes.Hash(seed, k * 31 + i, 23);
                    float outward = Math.Min(0.4f, (p.Z - 0.05f) / len);
                    var along = new V3(side * 0.8f, -0.45f, -outward).Normalised;
                    var across = V3.Cross(along, new V3(0f, 0f, -1f)).Normalised;
                    var up = V3.Cross(across, along).Normalised;
                    if (up.Z > 0f) up = up * -1f;
                    float shade = 0.85f + 0.3f * NatureShapes.Hash(seed, k * 31 + i, 24);
                    NatureShapes.Blade(b, p, along, across, up, len, len * 0.7f, 0.05f, 0.03f, new V3(1f, 1f, 1f), Surface.Leaf, 0.3f, 0.9f, false);
                    b.TintLast(4 * 3, new V3(0.25f * shade, 0.48f * shade, 0.18f * shade), 0f);
                }
            }
        }

        /// <summary>Where the waterfalls run: one for about every 12 units of wall, evenly spread.</summary>
        public static float[] WaterfallXs(float width)
        {
            int n = Math.Max(1, (int)Math.Round(width / 12f));
            var xs = new float[n];
            for (int k = 0; k < n; k++) xs[k] = -width * 0.5f + width * (k + 0.5f) / n;
            return xs;
        }

        /// <summary>
        /// Roots hanging from the top of the wall and snaking down it, thick at the top and thinning
        /// out, with a few side roots. They lie half sunk into the earth behind them.
        /// </summary>
        private static void Roots(ShapeBuilder b, int seed, float width, float height, Func<float, float, float> frontAt)
        {
            var bark = new V3(0.36f, 0.27f, 0.19f);
            int count = Math.Max(3, (int)Math.Round(width / 1.6f));
            for (int k = 0; k < count; k++)
            {
                float x0 = -width * 0.5f + width * (k + 0.2f + 0.6f * NatureShapes.Hash(seed, k, 1)) / count;
                float reach = height * (0.55f + 0.45f * NatureShapes.Hash(seed, k, 2));
                float thick = 0.09f + 0.08f * NatureShapes.Hash(seed, k, 3);
                var line = new System.Collections.Generic.List<V3>();
                var radius = new System.Collections.Generic.List<float>();
                const int steps = 16;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    float y = height - reach * t;
                    float x = x0 + 0.5f * (float)Math.Sin(t * 5f + k) * t + 0.25f * (NatureShapes.Noise3(new V3(k * 3.1f, t * 3f, 0f), seed) - 0.5f);
                    x = Math.Max(-width * 0.5f + 0.2f, Math.Min(width * 0.5f - 0.2f, x));
                    float rr = thick * (1f - 0.65f * t);
                    float z = Math.Max(rr + 0.03f, frontAt(x, y) - rr * 0.4f);
                    line.Add(new V3(x, Math.Min(height - rr * 1.3f - 0.01f, y), z));
                    radius.Add(rr);
                }
                NatureShapes.Tube(b, line, radius, 9, seed + k, 0.15f, 0.45f, false, true, Surface.Bark, bark, 0f, Surface.Bark, 0f);
                // One side root branching off part way down.
                float at = 0.3f + 0.4f * NatureShapes.Hash(seed, k, 4);
                int from = (int)(at * steps);
                var start = line[from];
                float dir = NatureShapes.Hash(seed, k, 5) < 0.5f ? -1f : 1f;
                var side = new System.Collections.Generic.List<V3>();
                var sideR = new System.Collections.Generic.List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f;
                    float x = start.X + dir * 0.9f * t;
                    float y = start.Y - 0.7f * t * t;
                    x = Math.Max(-width * 0.5f + 0.2f, Math.Min(width * 0.5f - 0.2f, x));
                    float rr = radius[from] * 0.55f * (1f - 0.6f * t);
                    side.Add(new V3(x, Math.Max(0.05f, y), Math.Max(rr + 0.03f, frontAt(x, y) - rr * 0.4f)));
                    sideR.Add(rr);
                }
                NatureShapes.Tube(b, side, sideR, 7, seed + 50 + k, 0.15f, 0.45f, false, true, Surface.Bark, bark, 0f, Surface.Bark, 0f);
            }
        }

        /// <summary>Clusters of mushrooms growing out of the cave wall, their caps glowing teal, violet or amber.</summary>
        private static void Mushrooms(ShapeBuilder b, int seed, float width, float height, Func<float, float, float> frontAt)
        {
            var glows = new[] { new V3(0.3f, 1f, 0.85f), new V3(0.75f, 0.45f, 1f), new V3(1f, 0.7f, 0.25f) };
            var stalk = new V3(0.85f, 0.83f, 0.78f);
            int clusters = Math.Max(2, (int)Math.Round(width / 2.2f));
            for (int c = 0; c < clusters; c++)
            {
                float cx = -width * 0.5f + width * (c + 0.15f + 0.7f * NatureShapes.Hash(seed, c, 11)) / clusters;
                float cy = height * (0.08f + 0.55f * NatureShapes.Hash(seed, c, 12));
                var colour = glows[(int)(NatureShapes.Hash(seed, c, 13) * glows.Length) % glows.Length];
                int count = 3 + (int)(NatureShapes.Hash(seed, c, 14) * 4f);
                for (int m = 0; m < count; m++)
                {
                    float size = 1f + 0.9f * NatureShapes.Hash(seed, c * 7 + m, 15);
                    float x = cx + (NatureShapes.Hash(seed, c * 7 + m, 16) - 0.5f) * 1.4f;
                    float y = Math.Max(0.15f, Math.Min(height - 1.2f, cy + (NatureShapes.Hash(seed, c * 7 + m, 17) - 0.5f) * 0.9f));
                    float wall = frontAt(x, y) + 0.04f;
                    // The stalk grows out from the wall towards the glass and curls upward.
                    var tip = new V3(x, y + 0.16f * size, Math.Max(0.18f * size + 0.04f, wall - 0.2f * size));
                    NatureShapes.Tube(b, new System.Collections.Generic.List<V3> { new V3(x, y, wall), new V3(x, y + 0.06f * size, (wall + tip.Z) * 0.5f), tip },
                        new System.Collections.Generic.List<float> { 0.035f * size, 0.03f * size, 0.028f * size }, 7, seed + m, 0f, 0f, false, false,
                        Surface.Plastic, stalk, 0f, Surface.Plastic, 0f);
                    // The cap: a dome on the end of the stalk, facing out and up.
                    var axis = new V3(0f, 0.8f, -0.6f);
                    var line = new System.Collections.Generic.List<V3>();
                    var r = new System.Collections.Generic.List<float>();
                    float[] profile = { 0.6f, 1f, 0.95f, 0.7f, 0.001f };
                    for (int i = 0; i < profile.Length; i++)
                    {
                        line.Add(tip + axis * (0.035f * size * i));
                        r.Add(0.11f * size * profile[i]);
                    }
                    NatureShapes.Tube(b, line, r, 10, seed + 3 * m, 0f, 0f, true, false, Surface.Glow, colour, 0f, Surface.Glow, 0f);
                }
            }
        }

        /// <summary>Sheets of water running down the channels in the rock, with white water at the foot.</summary>
        private static void Waterfalls(ShapeBuilder b, float width, float height, Func<float, float, float> frontAt)
        {
            var water = new V3(0.72f, 0.86f, 0.95f);
            var foam = new V3(0.95f, 0.97f, 1f);
            foreach (float cx in WaterfallXs(width))
            {
                const int across = 7;
                int down = Math.Max(2, (int)Math.Ceiling(height / Step) + 1);
                b.BeginPiece();
                int first = b.Count;
                for (int i = 0; i < down; i++)
                {
                    float y = Math.Min(height - 0.05f, i * Step);
                    for (int j = 0; j < across; j++)
                    {
                        float t = j / (float)(across - 1);
                        float spread = 0.45f + 0.25f * (1f - y / height); // wider at the foot
                        float x = cx + (t - 0.5f) * 2f * spread;
                        float bulge = (float)Math.Sin(t * Math.PI) * 0.05f;
                        float z = Math.Max(0.02f, frontAt(x, y) - 0.05f - bulge);
                        bool white = y < 0.35f;
                        float ripple = 0.92f + 0.08f * (float)Math.Sin(y * 9f + t * 11f + cx);
                        b.Add(new V3(x, y, z), new V3(0f, 0f, -1f), white ? foam : water * ripple, Surface.Plastic, x, y, 0f, 0f);
                    }
                }
                b.Grid(first, down, across);
            }
        }

        /// <summary>
        /// How far forward the panel comes at (x, y), 0 (flat at the back) to 1 (touching the glass),
        /// and how light or dark it is there (a colour multiplier around 1).
        /// </summary>
        public static void Relief(int kind, int seed, float x, float y, out float r, out float shade, float width = 20f, float height = 5f)
        {
            switch (kind)
            {
                case 1:
                {
                    // Cork bark: upright slabs, each bulging out in the middle, furrowed along its length.
                    float wobble = (Fbm(0f, y * 0.35f, seed, 2) - 0.5f) * 0.6f;
                    float across = (x + wobble) / 1.3f;
                    float k = (float)Math.Floor(across);
                    float s = across - k;
                    float bulge = (float)Math.Sqrt(Math.Max(0.0, Math.Sin(s * Math.PI)));
                    float own = NatureShapes.Hash(seed, (int)k, 1);
                    float furrows = Fbm(x * 3.2f, y * 0.6f, seed + 1, 2);
                    r = 0.2f + 0.6f * bulge * (0.75f + 0.25f * own) + 0.12f * furrows;
                    shade = (0.8f + 0.3f * own) * (0.75f + 0.25f * bulge);
                    break;
                }
                case 2:
                {
                    // Sandstone: horizontal layers, each sticking out a different amount, with soft ledges.
                    float layer = y * 1.5f + (Fbm(x * 0.25f, 0f, seed, 2) - 0.5f) * 1.2f;
                    float band = (float)Math.Floor(layer);
                    float f = layer - band;
                    float own = NatureShapes.Hash(seed, (int)band, 2);
                    float ledge = Smooth(0f, 0.25f, f) * (1f - Smooth(0.8f, 1f, f) * 0.4f);
                    r = 0.2f + 0.5f * own * ledge + 0.15f * Fbm(x * 0.9f, y * 0.9f, seed + 2, 3);
                    shade = 0.8f + 0.35f * NatureShapes.Hash(seed, (int)band, 3);
                    break;
                }
                case 3:
                {
                    // River stones: rounded bumps packed together, each its own shade of grey.
                    const float cell = 1.1f;
                    float best = 9f, bestShade = 1f;
                    int cx = (int)Math.Floor(x / cell), cy = (int)Math.Floor(y / cell);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int gx = cx + dx, gy = cy + dy;
                            float px = (gx + 0.2f + 0.6f * NatureShapes.Hash(seed, gx, gy * 3 + 1)) * cell;
                            float py = (gy + 0.2f + 0.6f * NatureShapes.Hash(seed, gx, gy * 3 + 2)) * cell;
                            float radius = cell * (0.55f + 0.2f * NatureShapes.Hash(seed, gx, gy * 3 + 3));
                            float d = (float)Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py)) / radius;
                            if (d < best) { best = d; bestShade = 0.75f + 0.45f * NatureShapes.Hash(seed + 5, gx, gy); }
                        }
                    float dome = (float)Math.Sqrt(Math.Max(0f, 1f - best * best));
                    r = 0.15f + 0.8f * dome;
                    shade = bestShade * (0.7f + 0.3f * dome);
                    break;
                }
                case 4:
                {
                    // Lava rock: sharp ridges and deep holes.
                    float n = Fbm(x * 0.55f, y * 0.55f, seed, 4);
                    float ridge = 1f - Math.Abs(2f * n - 1f);
                    float holes = Smooth(0.62f, 0.75f, Fbm(x * 1.7f, y * 1.7f, seed + 3, 2));
                    r = 0.15f + 0.8f * ridge * ridge * (1f - holes * 0.6f);
                    shade = (0.7f + 0.5f * ridge) * (1f - holes * 0.5f);
                    break;
                }
                case JungleRoots:
                {
                    // Dark earth: soft, low swells, so the roots stand out in front of it.
                    float n = Fbm(x * 0.35f, y * 0.35f, seed, 3);
                    r = 0.05f + 0.55f * Smooth(0.25f, 0.75f, n) + 0.08f * Fbm(x * 2.2f, y * 2.2f, seed + 4, 2);
                    shade = 0.75f + 0.35f * Fbm(x * 0.8f, y * 0.8f, seed + 6, 2);
                    break;
                }
                case TempleRuins:
                {
                    // A flat stone wall with pillars every 7 units, a ledge along the top, a carved frog
                    // face between each pair of pillars, and holes where the stones have fallen out.
                    float px = x / 7f + 0.5f;
                    float inPillar = Math.Abs(px - (float)Math.Round(px)) * 7f; // distance to the nearest pillar
                    float pillar = 1f - Smooth(0.45f, 0.6f, inPillar);
                    float ledge = Smooth(height - 0.55f, height - 0.45f, y) * (1f - Smooth(height - 0.2f, height - 0.1f, y));
                    // The frog face: a round head with two bulging eyes, halfway between pillars.
                    float fx = x - ((float)Math.Floor(x / 7f) * 7f + 3.5f) + 0f;
                    float fy = y - height * 0.55f;
                    float face = 1f - Smooth(0.7f, 0.9f, (float)Math.Sqrt(fx * fx + fy * fy * 1.4f));
                    float eyeL = 1f - Smooth(0.18f, 0.26f, (float)Math.Sqrt((fx + 0.38f) * (fx + 0.38f) + (fy - 0.45f) * (fy - 0.45f)));
                    float eyeR = 1f - Smooth(0.18f, 0.26f, (float)Math.Sqrt((fx - 0.38f) * (fx - 0.38f) + (fy - 0.45f) * (fy - 0.45f)));
                    float mouth = (1f - Smooth(0.02f, 0.06f, Math.Abs(fy + 0.25f + fx * fx * 0.25f))) * (1f - Smooth(0.4f, 0.5f, Math.Abs(fx)));
                    float carving = Math.Max(face * 0.35f, Math.Max(eyeL, eyeR) * 0.55f) - mouth * 0.25f;
                    float fallen = Smooth(0.6f, 0.66f, Fbm(x * 0.45f, y * 0.45f, seed, 3)) * (1f - pillar);
                    r = 0.2f + 0.65f * pillar + 0.35f * ledge + 1.4f * carving * (1f - pillar) - 0.2f * fallen;
                    shade = (0.85f + 0.2f * Fbm(x * 0.6f, y * 0.6f, seed + 2, 2)) * (1f - 0.3f * fallen);
                    break;
                }
                case MushroomCave:
                {
                    // A cave wall: deep hollows and rounded bulges.
                    float n = Fbm(x * 0.3f, y * 0.3f, seed, 4);
                    float hollow = Smooth(0.45f, 0.3f, n);
                    r = 0.2f + 0.65f * Smooth(0.3f, 0.75f, n) - 0.1f * hollow + 0.06f * Fbm(x * 2f, y * 2f, seed + 5, 2);
                    shade = (0.7f + 0.45f * n) * (1f - 0.35f * hollow);
                    break;
                }
                case WaterfallRock:
                {
                    // A rock face like the first kind, with a smooth worn channel under each waterfall.
                    float n = Fbm(x * 0.4f, y * 0.4f, seed, 4);
                    r = 0.2f + 0.7f * n + 0.08f * Fbm(x * 1.8f, y * 1.8f, seed + 7, 2);
                    shade = 0.8f + 0.3f * Fbm(x * 0.9f, y * 0.9f, seed + 9, 2);
                    foreach (float cx in WaterfallXs(width))
                    {
                        float d = Math.Abs(x - cx);
                        float channel = 1f - Smooth(0.6f, 1.1f, d);
                        r = r * (1f - channel) + 0.2f * channel;
                        shade *= 1f - 0.25f * channel; // wet rock is darker
                    }
                    break;
                }
                // The scenes' panels stay in the back 0.42 of the depth, so every cut-out piece fits in front.
                case SunkenShip:
                {
                    // Dim reef rock, far off in the water.
                    float n = Fbm(x * 0.5f, y * 0.5f, seed, 4);
                    r = 0.42f * Smooth(0.35f, 0.65f, n);
                    shade = 0.75f + 0.4f * n;
                    break;
                }
                case CitySkyline:
                {
                    // Broad, soft swells (the clouds are painted on: sharp ones would throw black shadows).
                    r = 0.42f * Smooth(0.3f, 0.7f, Fbm(x * 0.16f, y * 0.32f, seed, 1));
                    shade = 1f;
                    break;
                }
                case OuterSpace:
                {
                    // Billows of gas.
                    float n = Fbm(x * 0.28f, y * 0.4f, seed, 4);
                    r = 0.42f * Smooth(0.35f, 0.65f, n);
                    shade = 0.8f + 0.4f * n;
                    break;
                }
                case Cartoon:
                {
                    // Soft waves across the sky, like quilted card.
                    r = 0.21f + 0.21f * (float)Math.Sin(y * 1.5f + 0.7f * Math.Sin(x * 0.6f + seed));
                    shade = 1f;
                    break;
                }
                default:
                {
                    // A rock face: broad lumps broken into ledges.
                    float n = Fbm(x * 0.4f, y * 0.4f, seed, 4);
                    float steps = n * 4f;
                    float k = (float)Math.Floor(steps);
                    float terrace = (k + Smooth(0.55f, 1f, steps - k)) / 4f;
                    r = 0.15f + 0.75f * (0.6f * terrace + 0.4f * n) + 0.08f * Fbm(x * 1.8f, y * 1.8f, seed + 7, 2);
                    shade = 0.82f + 0.3f * Fbm(x * 0.9f, y * 0.9f, seed + 9, 2);
                    break;
                }
            }
            r = Math.Max(0f, Math.Min(1f, r));
        }

        internal static float Fbm(float x, float y, int seed, int octaves)
        {
            float sum = 0f, amp = 0.5f, total = 0f, f = 1f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * NatureShapes.Noise3(new V3(x * f, y * f, o * 7.3f), seed + o);
                total += amp;
                amp *= 0.5f;
                f *= 2.03f;
            }
            return sum / total;
        }

        internal static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }
    }
}
