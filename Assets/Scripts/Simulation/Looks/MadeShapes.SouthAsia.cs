using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 10, world tour: South and Southeast Asia. A sandstone palace with
    /// chhatris (inspired by the palaces of Rajasthan), a stepwell, a Thai house on stilts and a temple
    /// tower inspired by Angkor. Shapes are built at scale 1, door or front at -Z.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Sandstone = new V3(0.86f, 0.62f, 0.5f);
        private static readonly V3 Teak = new V3(0.42f, 0.26f, 0.14f);
        private static readonly V3 ThaiRoof = new V3(0.7f, 0.22f, 0.14f);

        /// <summary>A chhatri: a little domed pavilion on four slim pillars, standing on <paramref name="foot"/>.</summary>
        private static void Chhatri(ShapeBuilder b, V3 foot, float size, V3 tint, float paint)
        {
            float h = size * 1.1f, half = size * 0.5f;
            b.Box(foot + new V3(0f, 0.01f, 0f), new V3(size + 0.02f, 0.02f, size + 0.02f), Surface.Stone, tint, paint, 1);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    b.Box(foot + new V3(i * (half - 0.012f), 0.02f + h * 0.5f, j * (half - 0.012f)), new V3(0.018f, h, 0.018f), Surface.Stone, tint, paint, 1);
            // A wide overhanging slab (chhajja) and the dome.
            b.Box(foot + new V3(0f, 0.02f + h + 0.01f, 0f), new V3(size + 0.05f, 0.02f, size + 0.05f), Surface.Stone, tint, paint, 1);
            Blob(b, foot + new V3(0f, 0.04f + h, 0f), half * 0.95f, 1.05f, Surface.Stone, tint, paint, 14);
            Rod(b, foot + new V3(0f, 0.04f + h + half, 0f), foot + new V3(0f, 0.06f + h + half * 1.3f, 0f), 0.006f, Surface.Metal, Gold, 0f, 6);
        }

        // ---- Palace with chhatris ----

        /// <summary>The palace's roof terrace, at scale 1.</summary>
        public const float PalaceTerrace = 0.5f;

        /// <summary>
        /// A pink sandstone palace (inspired by the palaces of Rajasthan): two storeys with rows of
        /// arched windows and little overhanging balconies, a broad stair up the front to the roof
        /// terrace, a white dome in the middle and chhatris at the corners. Frogs climb the stair and sit
        /// on the terrace; shy ones shelter in the arches below.
        /// </summary>
        public static MeshData ChhatriPalace(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.06f, hz = sz * 0.5f - 0.16f, t = PalaceTerrace;
            b.Box(new V3(0f, t * 0.5f, 0.05f), new V3(hx * 2f, t, hz * 2f), Surface.Blocks, White, 1f, 1, 0.04f);
            b.Box(new V3(0f, t + 0.01f, 0.05f), new V3(hx * 2f + 0.03f, 0.02f, hz * 2f + 0.03f), Surface.Stone, White * 0.9f, 1f, 1);
            // Two rows of arched windows on the front and sides, with balconies on the upper row.
            float fz = 0.05f - hz;
            for (int row = 0; row < 2; row++)
            {
                float y = 0.05f + row * 0.22f;
                for (int k = -3; k <= 3; k++)
                {
                    if (row == 0 && Math.Abs(k) <= 1) continue; // the stair covers the middle of the bottom row
                    float x = k * hx / 3.6f;
                    Opening(b, new V3(x, y, fz - 0.004f), new V3(0f, 0f, -1f), 0.07f, 0.13f, 1);
                    if (row == 1 && k % 2 != 0)
                    {
                        // A jharokha: an overhanging balcony with a little curved roof.
                        b.Box(new V3(x, y - 0.01f, fz - 0.04f), new V3(0.12f, 0.02f, 0.08f), Surface.Stone, White, 1f, 1);
                        b.Box(new V3(x, y + 0.03f, fz - 0.075f), new V3(0.12f, 0.06f, 0.01f), Surface.Stone, White * 0.95f, 1f, 1);
                        Blob(b, new V3(x, y + 0.17f, fz - 0.04f), 0.055f, 0.6f, Surface.Stone, White, 1f, 12);
                    }
                }
                for (int s = -1; s <= 1; s += 2)
                    for (int k = -2; k <= 2; k++)
                        Opening(b, new V3(s * (hx + 0.004f), y, 0.05f + k * hz / 2.6f), new V3(s, 0f, 0f), 0.07f, 0.13f, 1);
            }
            // The front stair up to the terrace.
            const int steps = 8;
            float sw = 0.36f, run = (fz - (-sz * 0.5f + 0.02f)) / steps;
            for (int k = 0; k < steps; k++)
            {
                float top = t * (k + 1) / steps;
                float z = -sz * 0.5f + 0.02f + run * (k + 0.5f);
                b.Box(new V3(0f, top * 0.5f, z), new V3(sw, top, run + 0.002f), Surface.Blocks, White * 0.95f, 1f, 1, 0.04f);
            }
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(s * (sw * 0.5f + 0.02f), t * 0.5f + 0.02f, (fz - sz * 0.5f) * 0.5f + 0.01f), new V3(0.04f, t + 0.04f, -sz * 0.5f - fz + 0.02f), Surface.Stone, White * 0.9f, 1f, 1);
            // The parapet round the terrace, with a gap at the stair.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(s * hx, t + 0.05f, 0.05f), new V3(0.03f, 0.08f, hz * 2f), Surface.Stone, White, 1f, 1);
                b.Box(new V3(s * (hx + sw * 0.5f + 0.04f) * 0.5f, t + 0.05f, fz), new V3(hx - sw * 0.5f - 0.04f, 0.08f, 0.03f), Surface.Stone, White, 1f, 1);
            }
            b.Box(new V3(0f, t + 0.05f, 0.05f + hz), new V3(hx * 2f, 0.08f, 0.03f), Surface.Stone, White, 1f, 1);
            // The central dome on its drum, towards the back, and chhatris at the corners.
            var dome = new V3(0f, t, 0.05f + hz * 0.35f);
            Lathe(b, dome, new[] { 0f, 0.16f }, new[] { 0.22f, 0.2f }, 20, Surface.Blocks, White, 1f, 0.04f);
            Blob(b, dome + new V3(0f, 0.16f + 0.2f, 0f), 0.22f, 1.05f, Surface.Stone, new V3(0.96f, 0.95f, 0.92f), 0f, 22);
            Lathe(b, dome + new V3(0f, 0.16f + 0.42f, 0f), new[] { 0f, 0.04f, 0.07f, sy - t - 0.58f - 0.02f }, new[] { 0.035f, 0.03f, 0.012f, 0.004f }, 10, Surface.Metal, Gold, 0f);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Chhatri(b, new V3(i * (hx - 0.1f), t, 0.05f + j * (hz - 0.1f)), 0.14f, White, 1f);
            return b.Build();
        }

        // ---- Stepwell ----

        /// <summary>The stepwell's rim and its water, at scale 1.</summary>
        public const float StepwellRim = 0.3f;
        public const float StepwellWater = 0.05f;
        public const int StepwellFlights = 4;

        /// <summary>The top of step flight <paramref name="k"/> (0 at the rim) and how far in from the edge it is, for a well <paramref name="sz"/> deep.</summary>
        public static void StepwellStep(float sz, int k, out float top, out float inset)
        {
            float half = sz * 0.5f - 0.1f;
            top = StepwellRim - (StepwellRim - StepwellWater) * (k + 1) / (StepwellFlights + 1);
            inset = 0.1f + (half - 0.25f) * (k + 1) / (StepwellFlights + 1);
        }

        /// <summary>
        /// A stepwell (inspired by the great stepwells of Gujarat and Rajasthan): a square stone tank
        /// with rings of steps going down on every side to green water at the bottom, and a little
        /// pillared pavilion at the back. Thirsty frogs hop down the steps to drink; it keeps the air damp.
        /// </summary>
        public static MeshData Stepwell(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float half = sz * 0.5f - 0.1f, rim = StepwellRim, wallT = 0.1f;
            // The outer walls (a square ring) up to the rim.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(0f, rim * 0.5f, s * (half + wallT * 0.5f)), new V3(half * 2f + wallT * 2f, rim, wallT), Surface.Blocks, White, 1f, 1, 0.04f);
                b.Box(new V3(s * (half + wallT * 0.5f), rim * 0.5f, 0f), new V3(wallT, rim, half * 2f), Surface.Blocks, White, 1f, 1, 0.04f);
            }
            // The rings of steps: each ring is a square frame, lower and further in than the one above.
            float outer = half;
            for (int k = 0; k < StepwellFlights; k++)
            {
                StepwellStep(sz, k, out float top, out float inset);
                float inner = half - inset;
                for (int s = -1; s <= 1; s += 2)
                {
                    float w = outer - inner;
                    b.Box(new V3(0f, top * 0.5f, s * (inner + w * 0.5f)), new V3(outer * 2f, top, w), Surface.Blocks, White * (0.96f - k * 0.04f), 1f, 1, 0.04f);
                    b.Box(new V3(s * (inner + w * 0.5f), top * 0.5f, 0f), new V3(w, top, inner * 2f), Surface.Blocks, White * (0.96f - k * 0.04f), 1f, 1, 0.04f);
                }
                outer = inner;
            }
            // The water at the bottom.
            b.Box(new V3(0f, StepwellWater * 0.5f, 0f), new V3(outer * 2f, StepwellWater, outer * 2f), Surface.Plastic, new V3(0.22f, 0.42f, 0.32f), 0f, 1);
            // A pillared pavilion on the back rim, with a small dome.
            float pz = half;
            for (int i = -1; i <= 1; i += 2)
                b.Box(new V3(i * 0.18f, rim + 0.12f, pz), new V3(0.03f, 0.24f, 0.03f), Surface.Stone, White, 1f, 1);
            b.Box(new V3(0f, rim + 0.25f, pz), new V3(0.46f, 0.03f, 0.12f), Surface.Stone, White, 1f, 1);
            Blob(b, new V3(0f, rim + 0.27f, pz), 0.1f, 1f, Surface.Stone, White, 1f, 14);
            Rod(b, new V3(0f, rim + 0.37f, pz), new V3(0f, sy - 0.01f, pz), 0.006f, Surface.Metal, Gold, 0f, 6);
            // Carved niches round the outside.
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k++)
                    Opening(b, new V3(s * (half + wallT + 0.004f), 0.06f, k * half * 0.6f), new V3(s, 0f, 0f), 0.06f, 0.14f, 2);
            _ = sx;
            return b.Build();
        }

        // ---- Thai stilt house ----

        /// <summary>The stilt house's veranda floor, at scale 1.</summary>
        public const float StiltFloor = 0.35f;

        /// <summary>
        /// A teak house on stilts (inspired by traditional Thai houses): a raised floor with a veranda at
        /// the front and a ladder up to it, panelled walls leaning slightly inward, and a steep two-tier
        /// red roof with curling finials at the gable tips. Frogs climb the ladder to the veranda; shy ones
        /// shelter underneath.
        /// </summary>
        public static MeshData StiltHouse(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.3f, hz = sz * 0.5f - 0.04f, f = StiltFloor;
            float houseZ0 = -hz + 0.3f, houseZ1 = hz - 0.04f;
            // Stilts.
            for (int i = -1; i <= 1; i += 2)
                for (int k = 0; k < 4; k++)
                {
                    float z = -hz + 0.04f + k * (2f * hz - 0.08f) / 3f;
                    Rod(b, new V3(i * (hx + 0.02f), 0f, z), new V3(i * (hx + 0.02f), f, z), 0.018f, Surface.Planks, Teak, 0f, 8);
                }
            // The floor and veranda.
            b.Box(new V3(0f, f - 0.015f, 0f), new V3(hx * 2f + 0.1f, 0.03f, hz * 2f), Surface.Planks, Teak * 1.25f, 0f, 0, 0.02f);
            for (int i = -1; i <= 1; i += 2)
            {
                b.Box(new V3(i * (hx + 0.045f), f + 0.06f, (-hz + houseZ0) * 0.5f), new V3(0.012f, 0.012f, houseZ0 + hz), Surface.Planks, Teak, 0f, 1);
                for (int k = 0; k < 3; k++)
                    Rod(b, new V3(i * (hx + 0.045f), f, -hz + 0.02f + k * 0.12f), new V3(i * (hx + 0.045f), f + 0.06f, -hz + 0.02f + k * 0.12f), 0.006f, Surface.Planks, Teak, 0f, 5);
            }
            // The house: panelled walls, leaning in a little.
            float wall = 0.3f;
            Frustum(b, 0f, (houseZ0 + houseZ1) * 0.5f, f, f + wall, hx, (houseZ1 - houseZ0) * 0.5f, hx - 0.03f, (houseZ1 - houseZ0) * 0.5f - 0.02f, Surface.Planks, White, 1f, 0.02f);
            Opening(b, new V3(0f, f, houseZ0 - 0.004f), new V3(0f, 0f, -1f), 0.1f, 0.2f, 0);
            for (int i = -1; i <= 1; i += 2)
                Opening(b, new V3(i * (hx + 0.004f), f + 0.1f, (houseZ0 + houseZ1) * 0.5f), new V3(i, 0f, 0f), 0.1f, 0.1f, 0);
            // The steep two-tier roof and its gable ends.
            float eave = f + wall - 0.02f, ridge = sy - 0.08f;
            Gable(b, hx + 0.1f, houseZ0 - 0.06f, houseZ1 + 0.03f, eave, eave + (ridge - eave) * 0.45f, Surface.Blocks, ThaiRoof, 0f, 0.02f);
            Gable(b, hx * 0.62f, houseZ0 - 0.02f, houseZ1 + 0.01f, eave + (ridge - eave) * 0.3f, ridge, Surface.Blocks, ThaiRoof * 0.9f, 0f, 0.02f);
            GableEnd(b, hx - 0.03f, houseZ0 - 0.01f, eave, ridge - 0.03f, Surface.Planks, Teak * 1.2f, 0f);
            GableEnd(b, hx - 0.03f, houseZ1 - 0.01f, eave, ridge - 0.03f, Surface.Planks, Teak * 1.2f, 0f);
            // Curling finials (chofa) at the gable tips, and along the barge boards.
            foreach (float z in new[] { houseZ0 - 0.02f, houseZ1 + 0.01f })
            {
                float outZ = z < 0f ? -1f : 1f;
                var tip = new V3(0f, ridge + 0.01f, z);
                var up = tip + new V3(0f, 0.06f, outZ * 0.015f);
                var hook = up + new V3(0f, 0.015f, -outZ * 0.025f);
                Rod(b, tip, up, 0.009f, Surface.Metal, Gold, 0f, 6);
                Rod(b, up, hook, 0.007f, Surface.Metal, Gold, 0f, 6);
                for (int i = -1; i <= 1; i += 2)
                {
                    var eaveEnd = new V3(i * (hx * 0.62f), eave + (ridge - eave) * 0.3f, z);
                    Rod(b, eaveEnd, eaveEnd + new V3(i * 0.02f, 0.04f, 0f), 0.006f, Surface.Metal, Gold, 0f, 5);
                }
            }
            // The ladder up to the veranda.
            float lz = -hz + 0.02f;
            for (int i = -1; i <= 1; i += 2)
                Rod(b, new V3(i * 0.05f, 0f, lz - 0.06f), new V3(i * 0.05f, f, lz + 0.02f), 0.007f, Surface.Planks, Teak, 0f, 5);
            for (int k = 1; k < 5; k++)
            {
                float t = k / 5f;
                b.Box(new V3(0f, f * t, lz - 0.06f + 0.08f * t), new V3(0.1f, 0.012f, 0.02f), Surface.Planks, Teak, 0f, 1);
            }
            // Potted plants on the veranda.
            for (int i = -1; i <= 1; i += 2)
            {
                var pot = new V3(i * (hx - 0.02f), f, -hz + 0.08f);
                Lathe(b, pot, new[] { 0f, 0.05f, 0.055f }, new[] { 0.025f, 0.032f, 0.035f }, 10, Surface.Stone, Clay, 0f);
                Blob(b, pot + new V3(0f, 0.09f, 0f), 0.045f, 1f, Surface.Leaf, new V3(0.25f, 0.5f, 0.2f), 0f, 10);
            }
            return b.Build();
        }

        // ---- Temple tower ----

        /// <summary>The temple tower's terraces: how many, and how high each is, at scale 1.</summary>
        public const int TempleTerraces = 3;
        public const float TempleTerraceRise = 0.14f;

        /// <summary>The half-width of terrace <paramref name="k"/> (0 the lowest), for a temple <paramref name="sx"/> wide.</summary>
        public static float TempleTerraceHalf(float sx, int k) => sx * 0.5f - 0.04f - k * 0.12f;

        /// <summary>
        /// A temple tower (inspired by Angkor Wat in Cambodia): three stepped sandstone terraces with a
        /// steep stair up the front, a tall lotus-bud tower in the middle ringed with carved tiers, and
        /// four smaller towers at the corners of the top terrace. Frogs climb the stair to the top terrace.
        /// </summary>
        public static MeshData TempleTower(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float rise = TempleTerraceRise;
            for (int k = 0; k < TempleTerraces; k++)
            {
                float h = TempleTerraceHalf(sx, k), y0 = k * rise;
                Frustum(b, 0f, 0f, y0, y0 + rise, h, h, h - 0.02f, h - 0.02f, Surface.Blocks, White, 1f, 0.04f);
                // A carved band near the top of each terrace.
                b.Box(new V3(0f, y0 + rise - 0.02f, 0f), new V3(2f * h - 0.02f, 0.016f, 2f * h - 0.02f), Surface.Stone, White * 0.85f, 1f, 1);
            }
            float top = TempleTerraces * rise;
            // The stair up the front, through all the terraces.
            float zFront = -TempleTerraceHalf(sx, 0), zTop = -TempleTerraceHalf(sx, TempleTerraces - 1) + 0.02f;
            const int steps = 9;
            for (int k = 0; k < steps; k++)
            {
                float y = top * (k + 1) / steps;
                float z0 = zFront - 0.04f + (zTop - zFront + 0.04f) * k / steps;
                b.Box(new V3(0f, y * 0.5f, z0 + (zTop - zFront) / steps * 0.5f), new V3(0.16f, y, (zTop - zFront) / steps + 0.004f), Surface.Blocks, White * 0.95f, 1f, 1, 0.04f);
            }
            // The towers: lotus-bud shaped, in tiers.
            void Tower(V3 at, float r, float height)
            {
                const int tiers = 6;
                var hs = new float[tiers * 2 + 2];
                var rs = new float[tiers * 2 + 2];
                hs[0] = 0f; rs[0] = r;
                for (int t = 0; t < tiers; t++)
                {
                    float f0 = (float)t / tiers, f1 = (t + 0.8f) / tiers;
                    // Bulging out a little in the lower middle, then drawing in to a point, like a lotus bud.
                    float bulge(float f) => r * (float)(1.0 + 0.18 * Math.Sin(f * Math.PI * 1.1)) * (1f - f * f * 0.85f);
                    hs[t * 2 + 1] = height * f0 + 0.002f; rs[t * 2 + 1] = bulge(f0) * 1.06f;
                    hs[t * 2 + 2] = height * f1; rs[t * 2 + 2] = bulge(f1) * 0.96f;
                }
                hs[tiers * 2 + 1] = height; rs[tiers * 2 + 1] = 0.004f;
                Lathe(b, at, hs, rs, 16, Surface.Blocks, White, 1f, 0.03f);
            }
            float th = TempleTerraceHalf(sx, TempleTerraces - 1);
            Frustum(b, 0f, 0.06f, top, top + 0.12f, 0.17f, 0.17f, 0.15f, 0.15f, Surface.Blocks, White, 1f, 0.04f);
            Opening(b, new V3(0f, top, 0.06f - 0.17f - 0.004f), new V3(0f, 0f, -1f), 0.07f, 0.11f, 1);
            Tower(new V3(0f, top + 0.12f, 0.06f), 0.15f, sy - top - 0.12f);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    var c = new V3(i * (th - 0.07f), top, j * (th - 0.07f) + 0.02f);
                    Frustum(b, c.X, c.Z, top, top + 0.06f, 0.06f, 0.06f, 0.055f, 0.055f, Surface.Blocks, White, 1f, 0.04f);
                    Tower(c + new V3(0f, 0.06f, 0f), 0.06f, (sy - top) * 0.5f);
                }
            _ = sz;
            return b.Build();
        }
    }
}
