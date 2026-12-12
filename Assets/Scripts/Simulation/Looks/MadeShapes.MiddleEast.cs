using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 7, world tour: the Middle East and North Africa. A domed palace, a
    /// minaret, a courtyard fountain under horseshoe arches, a souk stall, a desert tent and a
    /// windcatcher tower. Inspired by Persian, Arab, Moorish and Moroccan building; front at -Z.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Turquoise = new V3(0.12f, 0.55f, 0.58f);
        private static readonly V3 TileBlue = new V3(0.12f, 0.28f, 0.62f);

        /// <summary>A gold crescent on a little stem, horns up, facing along Z: the finial of many domes and minarets.</summary>
        private static void CrescentFinial(ShapeBuilder b, V3 foot, float height)
        {
            float r = height * 0.32f;
            Lathe(b, foot, new[] { 0f, height * 0.15f, height * 0.25f, height * 0.4f }, new[] { r * 0.25f, r * 0.4f, r * 0.2f, r * 0.12f }, 10, Surface.Metal, Gold, 0f);
            var c = foot + new V3(0f, height - r, 0f);
            V3 prev = default;
            const int segs = 10;
            for (int k = 0; k <= segs; k++)
            {
                // From one horn, down round the bottom, up to the other.
                double a = -Math.PI * 0.5 + (k - segs * 0.5) / segs * Math.PI * 1.45;
                var p = c + new V3((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0f);
                if (k > 0)
                {
                    float fat = (float)Math.Sin(Math.PI * k / segs) * r * 0.28f + r * 0.04f;
                    Rod(b, prev, p, fat, Surface.Metal, Gold, 0f, 6);
                }
                prev = p;
            }
        }

        /// <summary>
        /// A stretch of wall with a horseshoe arch through it (an arch that curves in again below its
        /// widest point): <paramref name="halfWidth"/> each side of <paramref name="at"/>, from the ground
        /// to <paramref name="top"/>, with the arch's middle at <paramref name="spring"/>. The arch's
        /// feet sit <paramref name="over"/> radians below its widest point.
        /// </summary>
        private static void HorseshoeBay(ShapeBuilder b, V3 at, V3 across, V3 facing, float radius, float halfWidth, float spring, float top, float thick, double over, V3 tint, float paint, Surface surface)
        {
            const int n = 16;
            var up = new V3(0f, 1f, 0f);
            float foot = spring - radius * (float)Math.Sin(over), jamb = radius * (float)Math.Cos(over);
            var basePoint = new V3(at.X, 0f, at.Z);
            // The wall each side of the opening, from the ground to the arch's feet.
            for (int s = -1; s <= 1; s += 2)
            {
                float w = halfWidth - jamb;
                b.Box(basePoint + across * (s * (jamb + w * 0.5f)) + up * (foot * 0.5f), across, up, facing, new V3(w * 0.5f, foot * 0.5f, thick * 0.5f), surface, tint, paint, 1);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var normal = facing * side;
                var c = new V3(at.X, spring, at.Z) + facing * (side * thick * 0.5f);
                b.BeginPiece();
                int first = b.Count;
                for (int k = 0; k <= n; k++)
                {
                    double a = -over + (Math.PI + 2 * over) * k / n;
                    float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                    float tx = Math.Abs(dx) > 1e-5f ? halfWidth / Math.Abs(dx) : float.MaxValue;
                    float ty = dy > 1e-5f ? (top - spring) / dy : dy < -1e-5f ? (foot - spring) / dy : float.MaxValue;
                    float t = Math.Min(tx, ty);
                    var inner = c + across * (dx * radius) + up * (dy * radius);
                    var outer = c + across * (dx * t) + up * (dy * t);
                    b.Add(inner, normal, tint, surface, dx * radius, inner.Y, 0.05f, paint);
                    b.Add(outer, normal, tint, surface, dx * t, outer.Y, 0.05f, paint);
                }
                for (int k = 0; k < n; k++)
                {
                    int i0 = first + k * 2;
                    b.Tri(i0, i0 + 1, i0 + 3);
                    b.Tri(i0, i0 + 3, i0 + 2);
                }
                // The corners the rays cut across: up each side and along the top.
                int tr = b.Add(c + across * halfWidth + up * (top - spring), normal, tint, surface, halfWidth, top, 0.05f, paint);
                int tl = b.Add(c + across * -halfWidth + up * (top - spring), normal, tint, surface, -halfWidth, top, 0.05f, paint);
                int br = b.Add(c + across * halfWidth + up * (foot - spring), normal, tint, surface, halfWidth, foot, 0.05f, paint);
                int bl = b.Add(c + across * -halfWidth + up * (foot - spring), normal, tint, surface, -halfWidth, foot, 0.05f, paint);
                int middle = first + n + 1, right = first + 1, left = first + n * 2 + 1;
                b.Tri(right, br, tr);
                b.Tri(right, tr, middle);
                b.Tri(left, middle, tl);
                b.Tri(left, tl, bl);
            }
            // The arch's underside.
            b.BeginPiece();
            int s0 = b.Count;
            for (int k = 0; k <= n; k++)
            {
                double a = -over + (Math.PI + 2 * over) * k / n;
                var d = across * (float)Math.Cos(a) + up * (float)Math.Sin(a);
                var p = new V3(at.X, spring, at.Z) + d * radius;
                b.Add(p - facing * (thick * 0.5f), d * -1f, tint * 0.9f, surface, k * 0.05f, 0f, 0.05f, paint);
                b.Add(p + facing * (thick * 0.5f), d * -1f, tint * 0.9f, surface, k * 0.05f, thick, 0.05f, paint);
            }
            for (int k = 0; k < n; k++)
            {
                int i0 = s0 + k * 2;
                b.Tri(i0, i0 + 3, i0 + 1);
                b.Tri(i0, i0 + 2, i0 + 3);
            }
        }

        /// <summary>A pointed dome (as on Persian and Arab domes) on top of a drum at <paramref name="at"/>.</summary>
        private static void PointedDome(ShapeBuilder b, V3 at, float r, V3 tint, float paint, Surface surface)
        {
            float[] hs = { 0f, 0.25f, 0.5f, 0.72f, 0.9f, 1.05f, 1.18f, 1.28f };
            float[] rs = { 1f, 1.04f, 0.98f, 0.84f, 0.64f, 0.42f, 0.2f, 0.02f };
            var hh = new float[hs.Length]; var rr = new float[rs.Length];
            for (int k = 0; k < hs.Length; k++) { hh[k] = hs[k] * r; rr[k] = rs[k] * r; }
            Lathe(b, at, hh, rr, 24, surface, tint, paint);
        }

        // ---- Domed palace ----

        /// <summary>
        /// A domed palace (inspired by Persian and Arab palaces and mosques): a pale block with pointed
        /// windows and a stepped parapet, a tall tiled entrance portal, a big turquoise dome on a drum,
        /// four small white domes at the corners and a gold crescent on top. Shy frogs shelter inside.
        /// </summary>
        public static MeshData DomedPalace(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.4f, hz = sz * 0.36f, h = 0.58f;
            b.Box(new V3(0f, 0.025f, 0f), new V3(hx * 2f + 0.12f, 0.05f, hz * 2f + 0.12f), Surface.Stone, new V3(0.85f, 0.8f, 0.72f), 1f, 0);
            b.Box(new V3(0f, 0.05f + h * 0.5f, 0f), new V3(hx * 2f, h, hz * 2f), Surface.Stone, White, 1f, 1);
            float top = 0.05f + h;
            // The stepped parapet round the roof.
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                float half = f % 2 == 0 ? hx : hz, depth = f % 2 == 0 ? hz : hx;
                int count = (int)(half / 0.07f);
                for (int k = 0; k < count; k++)
                {
                    float u = -half + (k + 0.5f) * 2f * half / count;
                    b.Box(new V3(0f, top + 0.03f, 0f) + n * (depth - 0.015f) + across * u, across, new V3(0f, 1f, 0f), n, new V3(0.022f, 0.03f, 0.015f), Surface.Stone, White, 1f, 1);
                    b.Box(new V3(0f, top + 0.07f, 0f) + n * (depth - 0.015f) + across * u, across, new V3(0f, 1f, 0f), n, new V3(0.012f, 0.012f, 0.015f), Surface.Stone, White, 1f, 1);
                }
                // Pointed windows: two rows on the sides and back.
                if (f == 0) continue;
                int wins = (int)(half / 0.16f);
                for (int k = 0; k < wins; k++)
                {
                    float u = -half + (k + 0.5f) * 2f * half / wins;
                    Opening(b, new V3(0f, 0.14f, 0f) + n * (depth + 0.003f) + across * u, n, 0.07f, 0.16f, 2);
                    Opening(b, new V3(0f, 0.4f, 0f) + n * (depth + 0.003f) + across * u, n, 0.05f, 0.1f, 2);
                }
            }
            // The entrance portal (an iwan): a tall block at the front with a deep pointed arch, framed in blue tiles.
            float pw = 0.3f, ph = h + 0.28f, pz = -hz - 0.05f;
            b.Box(new V3(0f, 0.05f + ph * 0.5f, pz), new V3(pw * 2f, ph, 0.1f), Surface.Stone, White, 1f, 1);
            Opening(b, new V3(0f, 0.05f, pz - 0.053f), new V3(0f, 0f, -1f), pw * 1.1f, ph * 0.78f, 2);
            var n0 = new V3(0f, 0f, -1f);
            b.Box(new V3(0f, 0.05f + ph * 0.5f, pz - 0.052f), new V3(pw * 2f - 0.02f, ph - 0.02f, 0.002f), Surface.Blocks, TileBlue, 0f, 1, 0.02f);
            b.Box(new V3(0f, 0.05f + ph * 0.45f, pz - 0.054f), new V3(pw * 1.5f, ph * 0.86f, 0.002f), Surface.Stone, White * 0.98f, 1f, 1);
            Opening(b, new V3(0f, 0.05f, pz - 0.058f), n0, pw * 1.1f, ph * 0.78f, 2);
            b.Box(new V3(0f, 0.05f + ph - 0.05f, pz - 0.056f), new V3(pw * 1.7f, 0.035f, 0.002f), Surface.Stone, Turquoise, 0f, 1);
            // The great dome on its drum, the small corner domes, and the crescent.
            float dr = hx * 0.5f, drumTop = top + 0.16f;
            Lathe(b, new V3(0f, top, 0f), new[] { 0f, 0.16f }, new[] { dr * 0.98f, dr * 0.98f }, 24, Surface.Stone, White, 1f);
            for (int k = 0; k < 8; k++)
            {
                double a = Math.PI * 2 * k / 8;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                Opening(b, new V3(0f, top + 0.03f, 0f) + n * (dr * 0.98f + 0.002f), n, 0.04f, 0.1f, 2);
            }
            Lathe(b, new V3(0f, drumTop - 0.01f, 0f), new[] { 0f, 0.025f }, new[] { dr * 1.05f, dr * 1.05f }, 24, Surface.Blocks, TileBlue, 0f, 0.02f);
            PointedDome(b, new V3(0f, drumTop, 0f), dr, Turquoise, 0f, Surface.Metal);
            float domeTop = drumTop + dr * 1.28f;
            CrescentFinial(b, new V3(0f, domeTop - 0.01f, 0f), sy - domeTop + 0.01f);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    var c = new V3(i * (hx - 0.1f), top, j * (hz - 0.1f));
                    Lathe(b, c, new[] { 0f, 0.07f }, new[] { 0.07f, 0.07f }, 16, Surface.Stone, White, 1f);
                    PointedDome(b, c + new V3(0f, 0.07f, 0f), 0.07f, White, 1f, Surface.Stone);
                    Lathe(b, c + new V3(0f, 0.07f + 0.088f, 0f), new[] { 0f, 0.03f, 0.04f }, new[] { 0.008f, 0.006f, 0f }, 6, Surface.Metal, Gold, 0f);
                }
            return b.Build();
        }

        // ---- Minaret ----

        /// <summary>The minaret's lower balcony, at scale 1.</summary>
        public const float MinaretBalcony = 1.05f;

        /// <summary>
        /// A slender minaret (inspired by those of mosques across the Middle East and North Africa): a
        /// square base, a tall eight-sided shaft with bands of blue tile, two balconies with railings, a
        /// little lantern of columns, a pointed cap and a gold crescent. Frogs climb to the balcony.
        /// </summary>
        public static MeshData Minaret(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.3f;
            b.Box(new V3(0f, 0.2f, 0f), new V3(sx - 0.04f, 0.4f, sx - 0.04f), Surface.Stone, White, 1f, 1);
            Opening(b, new V3(0f, 0f, -(sx * 0.5f - 0.02f) - 0.003f), new V3(0f, 0f, -1f), 0.1f, 0.22f, 2);
            b.Box(new V3(0f, 0.41f, 0f), new V3(sx, 0.02f, sx), Surface.Stone, White * 1.04f, 1f, 0);
            Lathe(b, new V3(0f, 0.42f, 0f), new[] { 0f, MinaretBalcony - 0.42f }, new[] { r, r * 0.94f }, 8, Surface.Stone, White, 1f);
            for (int k = 0; k < 3; k++)
                Lathe(b, new V3(0f, 0.55f + k * 0.16f, 0f), new[] { 0f, 0.03f }, new[] { r * (0.99f - 0.02f * k) + 0.004f, r * (0.98f - 0.02f * k) + 0.004f }, 8, Surface.Blocks, TileBlue, 0f, 0.02f);
            void Balcony(float y, float rr)
            {
                Lathe(b, new V3(0f, y - 0.05f, 0f), new[] { 0f, 0.05f, 0.05f }, new[] { r * 0.95f, rr, rr }, 16, Surface.Stone, White * 1.02f, 1f, 0f, true);
                Lathe(b, new V3(0f, y, 0f), new[] { 0f, 0.0005f }, new[] { rr, 0.0005f }, 16, Surface.Stone, White, 1f);
                for (int k = 0; k < 12; k++)
                {
                    double a = Math.PI * 2 * k / 12;
                    var p = new V3((float)Math.Sin(a) * (rr - 0.01f), y, -(float)Math.Cos(a) * (rr - 0.01f));
                    Rod(b, p, p + new V3(0f, 0.06f, 0f), 0.004f, Surface.Metal, new V3(0.3f, 0.26f, 0.2f), 0f, 4);
                }
                Lathe(b, new V3(0f, y + 0.058f, 0f), new[] { 0f, 0.006f }, new[] { rr - 0.008f, rr - 0.008f }, 16, Surface.Metal, new V3(0.3f, 0.26f, 0.2f), 0f);
            }
            Balcony(MinaretBalcony, r + 0.07f);
            float upper = MinaretBalcony + 0.45f;
            Lathe(b, new V3(0f, MinaretBalcony, 0f), new[] { 0f, upper - MinaretBalcony }, new[] { r * 0.8f, r * 0.75f }, 8, Surface.Stone, White, 1f);
            Lathe(b, new V3(0f, MinaretBalcony + 0.2f, 0f), new[] { 0f, 0.03f }, new[] { r * 0.79f + 0.004f, r * 0.78f + 0.004f }, 8, Surface.Blocks, TileBlue, 0f, 0.02f);
            Balcony(upper, r * 0.75f + 0.05f);
            // The lantern: a ring of slim columns under a pointed cap.
            float lr = r * 0.6f, lanternTop = upper + 0.18f;
            for (int k = 0; k < 6; k++)
            {
                double a = Math.PI * 2 * k / 6;
                var p = new V3((float)Math.Sin(a) * lr, upper, -(float)Math.Cos(a) * lr);
                Rod(b, p, p + new V3(0f, lanternTop - upper, 0f), 0.009f, Surface.Stone, White, 1f, 6);
            }
            Lathe(b, new V3(0f, lanternTop, 0f), new[] { 0f, 0.02f }, new[] { lr + 0.02f, lr + 0.02f }, 12, Surface.Stone, White, 1f);
            float capTop = sy - 0.15f;
            Lathe(b, new V3(0f, lanternTop + 0.02f, 0f), new[] { 0f, (capTop - lanternTop) * 0.3f, (capTop - lanternTop) * 0.65f, capTop - lanternTop - 0.02f }, new[] { lr + 0.02f, lr * 0.8f, lr * 0.4f, 0.004f }, 12, Surface.Metal, Turquoise, 0f);
            CrescentFinial(b, new V3(0f, capTop - 0.02f, 0f), sy - capTop + 0.02f);
            return b.Build();
        }

        // ---- Courtyard fountain ----

        /// <summary>The fountain basin's rim and water, at scale 1.</summary>
        public const float FountainRim = 0.13f, FountainWater = 0.1f;

        /// <summary>
        /// A tiled courtyard with a fountain (inspired by Moorish and Moroccan courtyards): a floor of
        /// coloured tiles, an eight-sided basin with a tiered fountain in the middle, and horseshoe arches
        /// round the back and sides. Thirsty frogs drink here and it keeps the air damp.
        /// </summary>
        public static MeshData CourtyardFountain(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f;
            b.Box(new V3(0f, 0.01f, 0f), new V3(sx, 0.02f, sz), Surface.Stone, new V3(0.92f, 0.9f, 0.84f), 0f, 2);
            // A border of green, blue and white tiles round the basin.
            var tiles = new[] { new V3(0.1f, 0.45f, 0.3f), TileBlue, new V3(0.95f, 0.94f, 0.9f), new V3(0.75f, 0.6f, 0.2f) };
            for (int i = -5; i <= 5; i++)
                for (int j = -5; j <= 5; j++)
                {
                    if (Math.Max(Math.Abs(i), Math.Abs(j)) < 4) continue;
                    b.Box(new V3(i * 0.06f, 0.021f, j * 0.06f - 0.05f), new V3(0.054f, 0.002f, 0.054f), Surface.Stone, tiles[(i + j + 20) % 4], 0f, 0);
                }
            // The basin, its water and the fountain.
            float br = 0.27f;
            Lathe(b, new V3(0f, 0f, -0.05f), new[] { 0f, FountainRim, FountainRim }, new[] { br + 0.03f, br + 0.03f, br }, 8, Surface.Stone, White, 1f);
            Lathe(b, new V3(0f, 0f, -0.05f), new[] { 0f, FountainRim }, new[] { br, br }, 8, Surface.Blocks, TileBlue, 0f, 0.02f);
            Lathe(b, new V3(0f, FountainWater, -0.05f), new[] { 0f, 0.0005f }, new[] { br, 0.0005f }, 8, Surface.Plastic, new V3(0.25f, 0.55f, 0.7f), 0f);
            Lathe(b, new V3(0f, FountainWater, -0.05f), new[] { 0f, 0.1f, 0.12f, 0.14f, 0.16f, 0.22f, 0.24f, 0.26f, 0.3f }, new[] { 0.025f, 0.02f, 0.09f, 0.08f, 0.015f, 0.012f, 0.05f, 0.04f, 0.005f }, 14, Surface.Stone, White, 1f);
            Lathe(b, new V3(0f, FountainWater + 0.3f, -0.05f), new[] { 0f, 0.06f }, new[] { 0.008f, 0.0f }, 8, Surface.Plastic, new V3(0.7f, 0.85f, 0.95f), 0f);
            // Horseshoe arches along the back and both sides.
            float top = sy - 0.02f;
            const int bays = 3;
            for (int f = 1; f <= 3; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                float half = f == 2 ? hx : hz, depth = (f == 2 ? hz : hx) - 0.04f;
                float bay = 2f * half / bays;
                for (int k = 0; k < bays; k++)
                {
                    var at = n * depth + across * (-half + (k + 0.5f) * bay);
                    HorseshoeBay(b, at, across, n * -1f, bay * 0.32f, bay * 0.5f, sy * 0.48f, top, 0.07f, 0.45, White, 1f, Surface.Stone);
                }
                b.Box(n * depth + new V3(0f, top + 0.015f, 0f), across, new V3(0f, 1f, 0f), n, new V3(half, 0.015f, 0.05f), Surface.Blocks, new V3(0.2f, 0.45f, 0.3f), 0f, 0, 0.02f);
                b.Box(n * depth + new V3(0f, top - 0.06f, 0f) - n * 0.036f, across, new V3(0f, 1f, 0f), n, new V3(half - 0.04f, 0.018f, 0.002f), Surface.Stone, TileBlue, 0f, 0);
            }
            return b.Build();
        }

        // ---- Souk stall ----

        /// <summary>The souk stall's counter top, at scale 1.</summary>
        public const float SoukCounter = 0.28f;

        /// <summary>
        /// A market stall from a souk: a wooden frame, a striped awning, a counter heaped with cones of
        /// coloured spices, rugs hung at the back and brass lanterns that glow at night. Frogs hop up
        /// and sit among the spices.
        /// </summary>
        public static MeshData SoukStall(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.02f, hz = sz * 0.5f - 0.02f;
            var wood = new V3(0.5f, 0.36f, 0.22f);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Rod(b, new V3(i * hx, 0f, j * hz * 0.9f), new V3(i * hx, j < 0 ? sy - 0.2f : sy - 0.06f, j * hz * 0.9f), 0.015f, Surface.Planks, wood, 0f, 6);
            // The counter at the front, and the back wall hung with rugs.
            b.Box(new V3(0f, SoukCounter * 0.5f, -hz + 0.12f), new V3(hx * 2f - 0.02f, SoukCounter, 0.2f), Surface.Planks, White, 1f, 1);
            b.Box(new V3(0f, (sy - 0.08f) * 0.5f, hz * 0.9f), new V3(hx * 2f, sy - 0.08f, 0.02f), Surface.Planks, White * 0.8f, 1f, 1);
            var rugs = new[] { new V3(0.6f, 0.12f, 0.1f), new V3(0.15f, 0.22f, 0.5f), new V3(0.7f, 0.45f, 0.12f) };
            for (int k = 0; k < 3; k++)
            {
                float x = -hx + (k + 0.5f) * 2f * hx / 3f;
                b.Box(new V3(x, 0.4f, hz * 0.9f - 0.013f), new V3(2f * hx / 3f - 0.04f, 0.36f, 0.004f), Surface.Plastic, rugs[k], 0f, 1);
                b.Box(new V3(x, 0.4f, hz * 0.9f - 0.016f), new V3(2f * hx / 3f - 0.1f, 0.28f, 0.004f), Surface.Plastic, rugs[(k + 1) % 3], 0f, 1);
                b.Box(new V3(x, 0.4f, hz * 0.9f - 0.019f), new V3(0.06f, 0.06f, 0.004f), Surface.Plastic, new V3(0.9f, 0.85f, 0.7f), 0f, 1);
            }
            // The striped awning, sloping down over the counter.
            var back = new V3(0f, sy - 0.06f, hz * 0.9f + 0.02f);
            var front = new V3(0f, sy - 0.22f, -hz - 0.02f);
            var along = front - back;
            float length = along.Length;
            var az = along * (1f / length);
            var ax = new V3(1f, 0f, 0f);
            var ay = V3.Cross(az, ax);
            if (ay.Y < 0f) ay = ay * -1f;
            const int stripes = 8;
            for (int k = 0; k < stripes; k++)
            {
                float x = -hx - 0.02f + (k + 0.5f) * (2f * hx + 0.04f) / stripes;
                b.Box((back + front) * 0.5f + ax * x, ax, ay, az, new V3((hx + 0.02f) / stripes, 0.006f, length * 0.5f), Surface.Plastic, k % 2 == 0 ? new V3(0.75f, 0.15f, 0.12f) : new V3(0.95f, 0.92f, 0.82f), 0f, 2);
            }
            // Cones of spices on the counter.
            var spices = new[] { new V3(0.85f, 0.45f, 0.1f), new V3(0.7f, 0.12f, 0.08f), new V3(0.9f, 0.75f, 0.15f), new V3(0.4f, 0.5f, 0.15f), new V3(0.5f, 0.3f, 0.18f) };
            for (int k = 0; k < 5; k++)
            {
                if (k == 2) continue; // a gap in the middle, where frogs sit
                var c = new V3(-hx + 0.1f + k * (2f * hx - 0.2f) / 4f, SoukCounter, -hz + 0.12f);
                Lathe(b, c, new[] { 0f, 0.015f }, new[] { 0.06f, 0.06f }, 12, Surface.Metal, new V3(0.7f, 0.55f, 0.25f), 0f);
                Lathe(b, c + new V3(0f, 0.015f, 0f), new[] { 0f, 0.07f }, new[] { 0.05f, 0.002f }, 12, Surface.Stone, spices[k], 0f);
            }
            // Brass lanterns hanging under the awning.
            for (int s = -1; s <= 1; s += 2)
            {
                var top = new V3(s * hx * 0.5f, sy - 0.16f, -hz * 0.2f);
                Rod(b, top, top - new V3(0f, 0.06f, 0f), 0.002f, Surface.Metal, new V3(0.2f, 0.18f, 0.15f), 0f, 4);
                Lathe(b, top - new V3(0f, 0.14f, 0f), new[] { 0f, 0.02f, 0.06f, 0.08f }, new[] { 0.01f, 0.03f, 0.03f, 0.008f }, 8, Surface.Glow, new V3(1f, 0.7f, 0.3f), 0f, NightGlow + 1f);
                Lathe(b, top - new V3(0f, 0.065f, 0f), new[] { 0f, 0.01f }, new[] { 0.012f, 0.004f }, 8, Surface.Metal, Gold, 0f);
            }
            return b.Build();
        }

        // ---- Desert tent ----

        /// <summary>The desert tent's rug, at scale 1.</summary>
        public const float TentRug = 0.02f, TentCushion = 0.12f;

        /// <summary>
        /// A desert tent of dark woven goat hair (inspired by Bedouin tents): a long low roof held up on
        /// poles and pegged out with ropes, a back wall, a patterned rug and cushions inside, open at the
        /// front. Frogs lounge on the cushions in the shade.
        /// </summary>
        public static MeshData DesertTent(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.04f, hz = sz * 0.5f - 0.04f;
            var cloth = White;
            const int cols = 9, rows = 5;
            // The roof: high along the poles, sagging between them, lower at the front and back edges.
            float Height(float u, float v)
            {
                float poles = 0.5f + 0.5f * (float)Math.Cos(u * Math.PI * 4f); // peaks at the poles
                float edge = 1f - 0.45f * v * v;
                return (sy * 0.68f + sy * 0.22f * poles) * edge;
            }
            for (int skin = 0; skin < 2; skin++)
            {
                b.BeginPiece();
                int first = b.Count;
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < cols; i++)
                    {
                        float u = -1f + 2f * i / (cols - 1), v = -1f + 2f * j / (rows - 1);
                        var p = new V3(u * hx, Height(u * 0.5f, v) - (skin == 1 ? 0.006f : 0f), v * hz);
                        var stripe = (i % 3 == 0) ? 0.8f : 1f;
                        b.Add(p, new V3(0f, skin == 0 ? 1f : -1f, 0f), cloth * stripe, Surface.Plastic, u * hx, v * hz, 0f, 1f);
                    }
                b.Grid(first, rows, cols);
            }
            // Poles under the peaks, and the back wall hanging down.
            var pole = new V3(0.45f, 0.34f, 0.22f);
            for (int i = -2; i <= 2; i += 2)
                for (int j = -1; j <= 1; j++)
                {
                    float u = i / 4f, v = j * 0.6f;
                    Rod(b, new V3(u * hx * 2f, 0f, v * hz), new V3(u * hx * 2f, Height(u, v) - 0.01f, v * hz), 0.01f, Surface.Planks, pole, 0f, 5);
                }
            float backY = Height(0f, 1f);
            b.Box(new V3(0f, backY * 0.45f, hz - 0.01f), new V3(hx * 2f, backY * 0.9f, 0.01f), Surface.Plastic, cloth * 0.9f, 1f, 1);
            // Guy ropes out to pegs at the front and back corners.
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    var corner = new V3(i * hx, Height(i, j) - 0.01f, j * hz);
                    var peg = new V3(i * (hx + 0.03f), 0.01f, j * (hz + 0.03f));
                    Rod(b, corner, peg, 0.003f, Surface.Plastic, new V3(0.75f, 0.68f, 0.55f), 0f, 4);
                    b.Box(peg + new V3(0f, 0.01f, 0f), new V3(0.012f, 0.03f, 0.012f), Surface.Planks, pole, 0f, 1);
                }
            // A rug and cushions inside.
            b.Box(new V3(0f, TentRug * 0.5f, 0.05f), new V3(hx * 1.4f, TentRug, hz * 1.3f), Surface.Plastic, new V3(0.62f, 0.12f, 0.1f), 0f, 0);
            b.Box(new V3(0f, TentRug + 0.001f, 0.05f), new V3(hx * 1.1f, 0.002f, hz * 1.0f), Surface.Plastic, new V3(0.85f, 0.65f, 0.2f), 0f, 0);
            b.Box(new V3(0f, TentRug + 0.002f, 0.05f), new V3(hx * 0.9f, 0.002f, hz * 0.8f), Surface.Plastic, new V3(0.55f, 0.1f, 0.12f), 0f, 0);
            var cushions = new[] { new V3(0.15f, 0.3f, 0.55f), new V3(0.8f, 0.55f, 0.12f), new V3(0.45f, 0.15f, 0.4f) };
            for (int k = 0; k < 3; k++)
                Blob(b, new V3(-hx * 0.5f + k * hx * 0.5f, TentRug + 0.05f, hz * 0.55f), 0.08f, 0.6f, Surface.Plastic, cushions[k], 0f, 12);
            return b.Build();
        }

        // ---- Windcatcher ----

        /// <summary>
        /// A windcatcher tower (inspired by the badgirs of Persian desert towns): a tall mud-brick tower
        /// whose top is cut into slots on every side to catch the breeze and send it down into the house
        /// below, with wooden beams sticking out. It keeps the air round it cool.
        /// </summary>
        public static MeshData Windcatcher(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float h = sx * 0.4f, shaftTop = sy * 0.68f;
            Frustum(b, 0f, 0f, 0f, shaftTop, h + 0.02f, h + 0.02f, h, h, Surface.Stone, White, 1f, 0.02f);
            Opening(b, new V3(0f, 0f, -h - 0.02f - 0.003f), new V3(0f, 0f, -1f), 0.12f, 0.24f, 2);
            var beam = new V3(0.45f, 0.33f, 0.2f);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                for (int k = -1; k <= 1; k += 2)
                    Rod(b, new V3(0f, shaftTop * 0.55f, 0f) + n * (h - 0.02f) + across * (k * h * 0.5f), new V3(0f, shaftTop * 0.55f, 0f) + n * (h + 0.06f) + across * (k * h * 0.5f), 0.012f, Surface.Planks, beam, 0f, 5);
            }
            // The slotted top: thin fins at each corner and along each side, with dark gaps between.
            float slotTop = sy - 0.1f;
            const int fins = 4;
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                for (int k = 0; k <= fins; k++)
                {
                    float u = -h + 2f * h * k / fins;
                    b.Box(new V3(0f, (shaftTop + slotTop) * 0.5f, 0f) + n * (h - 0.02f) + across * u, across, new V3(0f, 1f, 0f), n, new V3(0.018f, (slotTop - shaftTop) * 0.5f, 0.02f), Surface.Stone, White, 1f, 1);
                }
            }
            // The dark inside of the shaft, and the inner cross walls that split the wind.
            b.Box(new V3(0f, (shaftTop + slotTop) * 0.5f, 0f), new V3(h * 2f - 0.06f, slotTop - shaftTop, h * 2f - 0.06f), Surface.Stone, Doorway, 0f, 1);
            b.Box(new V3(0f, (shaftTop + slotTop) * 0.5f, 0f), new V3(h * 2f - 0.02f, slotTop - shaftTop, 0.02f), Surface.Stone, White * 0.9f, 1f, 1);
            b.Box(new V3(0f, (shaftTop + slotTop) * 0.5f, 0f), new V3(0.02f, slotTop - shaftTop, h * 2f - 0.02f), Surface.Stone, White * 0.9f, 1f, 1);
            // The cap: a slab with a little stepped rim.
            b.Box(new V3(0f, slotTop + 0.03f, 0f), new V3(h * 2f + 0.06f, 0.06f, h * 2f + 0.06f), Surface.Stone, White, 1f, 1);
            b.Box(new V3(0f, slotTop + 0.08f, 0f), new V3(h * 2f - 0.04f, 0.04f, h * 2f - 0.04f), Surface.Stone, White, 1f, 1);
            return b.Build();
        }
    }
}
