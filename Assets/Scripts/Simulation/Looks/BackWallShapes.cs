using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The decorated panel standing behind the back glass of the tank, like the foam rock and cork
    /// backgrounds real terrarium keepers fit. Each style set has its own:
    ///   Classic and Moonlit: a rock face with ledges;
    ///   Rainforest: slabs of cork bark with moss;
    ///   Desert: layered sandstone;
    ///   Riverbank: rounded river stones;
    ///   Volcanic: rough, ridged lava rock.
    /// The panel's front is shaped in depth (it is not a flat picture), so it shifts and catches
    /// the light differently as the camera turns. In the shape's own space x runs along the back
    /// glass (centred), y goes up from the bottom of the tank, and z goes back away from the glass
    /// (0 = touching the glass).
    /// Drawing only: nothing here changes the simulation or the save file.
    /// </summary>
    public static class BackWallShapes
    {
        /// <summary>How far the panel reaches back from the glass at its deepest.</summary>
        public const float Depth = 0.6f;
        /// <summary>Distance between the corners of the panel's surface.</summary>
        public const float Step = 0.16f;

        /// <summary>What the panel is called in the style menus.</summary>
        public static string Name(int style)
        {
            switch (style)
            {
                case 1: return "Cork bark";
                case 2: return "Sandstone layers";
                case 3: return "River stones";
                case 4: return "Lava rock";
                default: return "Rock face";
            }
        }

        /// <summary>The panel's main colour (sRGB, 0 to 1): the style's stone, or cork brown.</summary>
        public static V3 BaseColour(int style)
        {
            if (style == 1) return new V3(0.36f, 0.25f, 0.17f);
            var styles = TankLooks.Styles;
            var s = styles[style >= 0 && style < styles.Length ? style : 0];
            var c = new V3(s.Ground[9] / 255f, s.Ground[10] / 255f, s.Ground[11] / 255f);
            if (style == 2) return (c + new V3(0.86f, 0.62f, 0.42f)) * 0.5f; // sandstone: lighter and warmer
            if (style == 4) return (c + new V3(0.12f, 0.11f, 0.11f)) * 0.5f; // lava rock: nearly black
            return c;
        }

        /// <summary>The panel for a style set, <paramref name="width"/> wide and <paramref name="height"/> tall.</summary>
        public static MeshData Build(int style, float width, float height)
        {
            var b = new ShapeBuilder();
            int cols = Math.Max(2, (int)Math.Ceiling(width / Step) + 1);
            int rows = Math.Max(2, (int)Math.Ceiling(height / Step) + 1);
            var toTank = new V3(0f, 0f, -1f);
            var surface = style == 1 ? Surface.Bark : Surface.Stone;
            float w = style == 1 ? 0.55f : style == 2 ? 0.05f : style == 4 ? 0.1f : 0.35f;
            int seed = 7919 + style * 131;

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
                    Relief(style, seed, x, y, out float r, out float shade);
                    // Thin out the relief near the edges, so it meets the frame neatly.
                    float edge = Math.Min(Math.Min(x + width * 0.5f, width * 0.5f - x), y) / 0.5f;
                    r *= Math.Max(0f, Math.Min(1f, edge)) * 0.85f + 0.15f;
                    float z = (1f - r) * Depth;
                    front[i, j] = z;
                    var tint = new V3(shade, shade, shade);
                    if (style == 2) tint = new V3(shade * 1.04f, shade, shade * 0.95f);
                    // Damp at the bottom: a little moss (cork) or lichen (stone) low down.
                    float damp = w * (0.6f + 0.4f * (1f - Math.Min(1f, y / height)));
                    b.Add(new V3(x, y, z), toTank, tint, surface, x, y, damp);
                }
            }
            b.Grid(first, rows, cols);

            // The top edge, the two sides and the flat back, so the panel looks solid from any angle.
            const float back = Depth + 0.05f;
            var plain = new V3(0.8f, 0.8f, 0.8f);
            b.BeginPiece();
            first = b.Count;
            for (int j = 0; j < cols; j++)
            {
                float x = Math.Min(width, j * Step) - width * 0.5f;
                b.Add(new V3(x, height, front[rows - 1, j]), new V3(0f, 1f, 0f), plain, surface, x, 0f, w);
                b.Add(new V3(x, height, back), new V3(0f, 1f, 0f), plain, surface, x, back, w);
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
                    b.Add(new V3(x, y, front[i, j]), outward, plain, surface, 0f, y, w);
                    b.Add(new V3(x, y, back), outward, plain, surface, back, y, w);
                }
                b.Grid(first, rows, 2);
            }
            b.Box(new V3(0f, height * 0.5f, back + 0.02f), new V3(width, height, 0.04f), Surface.Stone, new V3(0.5f, 0.5f, 0.5f));
            return b.Build();
        }

        /// <summary>
        /// How far forward the panel comes at (x, y), 0 (flat at the back) to 1 (touching the glass),
        /// and how light or dark it is there (a colour multiplier around 1).
        /// </summary>
        public static void Relief(int style, int seed, float x, float y, out float r, out float shade)
        {
            switch (style)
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

        private static float Fbm(float x, float y, int seed, int octaves)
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

        private static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }
    }
}
