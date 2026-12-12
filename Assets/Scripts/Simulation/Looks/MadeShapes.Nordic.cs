using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 6, the first stop of the world tour: the Nordic lands. A stave church,
    /// a Viking longhouse, a longship that floats on a pond, a rune stone and a red fishing cabin on
    /// stilts. Inspired by Norway, Sweden, Denmark and Iceland; front at -Z, standing on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Tar = new V3(0.22f, 0.15f, 0.1f);
        private static readonly V3 Turf = new V3(0.34f, 0.5f, 0.22f);
        private static readonly V3 TrimWhite = new V3(0.95f, 0.95f, 0.92f);

        /// <summary>A carved dragon head on a curling neck, rising from <paramref name="from"/> out along <paramref name="outward"/>.</summary>
        private static void DragonHead(ShapeBuilder b, V3 from, V3 outward, float size, V3 tint, float paint)
        {
            var up = new V3(0f, 1f, 0f);
            V3 prev = from;
            const int segs = 5;
            for (int k = 1; k <= segs; k++)
            {
                double t = (double)k / segs;
                var p = from + outward * (float)(Math.Sin(t * 1.4) * size) + up * (float)((1 - Math.Cos(t * 1.6)) * size * 1.1);
                Rod(b, prev, p, size * 0.09f * (1.2f - 0.5f * (float)t), Surface.Planks, tint, paint, 6);
                prev = p;
            }
            // The head: a snout pointing out, and a jaw.
            var side = V3.Cross(up, outward).Normalised;
            b.Box(prev + outward * (size * 0.12f), outward, up, side, new V3(size * 0.2f, size * 0.07f, size * 0.07f), Surface.Planks, tint, paint, 0);
            b.Box(prev + outward * (size * 0.1f) - up * (size * 0.08f), outward, up, side, new V3(size * 0.15f, size * 0.03f, size * 0.05f), Surface.Planks, tint, paint, 0);
        }

        // ---- Stave church ----

        /// <summary>
        /// A wooden stave church (inspired by the old ones of Norway): dark tarred walls of upright
        /// staves, a roofed gallery all round the bottom, steep shingle roofs stacked in tiers with
        /// carved dragon heads at the gable ends, and a little tower with a cross on top.
        /// </summary>
        public static MeshData StaveChurch(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f;
            var shingle = new V3(0.2f, 0.16f, 0.12f);
            b.Box(new V3(0f, 0.025f, 0f), new V3(sx - 0.1f, 0.05f, sz - 0.1f), Surface.Stone, new V3(0.6f, 0.58f, 0.55f), 0f, 0);
            // The gallery: low walls all round under a lean-to roof.
            float g = 0.3f, gx = hx - 0.08f, gz = hz - 0.08f;
            b.Box(new V3(0f, 0.05f + g * 0.5f, 0f), new V3(gx * 2f, g, gz * 2f), Surface.Planks, White, 1f, 1);
            Frustum(b, 0f, 0f, 0.05f + g, 0.05f + g + 0.14f, gx + 0.06f, gz + 0.06f, gx - 0.1f, gz - 0.1f, Surface.Blocks, shingle, 0f, 0.02f);
            Opening(b, new V3(0f, 0.05f, -gz - 0.003f), new V3(0f, 0f, -1f), 0.12f, 0.24f, 1);
            // The nave: taller walls and a steep gable roof with dragons at each end.
            float nx = gx - 0.12f, nz = gz - 0.08f, eave = 0.78f, ridge = 1.12f;
            b.Box(new V3(0f, (0.4f + eave) * 0.5f, 0f), new V3(nx * 2f, eave - 0.4f, nz * 2f), Surface.Planks, White, 1f, 1);
            Gable(b, nx + 0.06f, -nz - 0.04f, nz + 0.04f, eave - 0.02f, ridge, Surface.Blocks, shingle, 0f, 0.02f);
            for (int e = -1; e <= 1; e += 2)
            {
                GableEnd(b, nx, e * nz, eave, ridge - 0.02f, Surface.Planks, White, 1f);
                DragonHead(b, new V3(0f, ridge, e * (nz + 0.04f)), new V3(0f, 0f, e), 0.1f, Tar, 0f);
                for (int s = -1; s <= 1; s += 2)
                    Opening(b, new V3(s * nx * 0.45f, 0.5f, e * (nz + 0.003f)), new V3(0f, 0f, e), 0.035f, 0.1f, 1);
            }
            // The tower on the ridge: a belfry, a pyramid roof, a lantern and a spire with a cross.
            float t = 0.14f;
            b.Box(new V3(0f, 1.05f + 0.15f, 0f), new V3(t * 2f, 0.3f, t * 2f), Surface.Planks, White, 1f, 1);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                Opening(b, new V3(0f, 1.2f, 0f) + n * (t + 0.003f), n, 0.06f, 0.1f, 1);
            }
            Frustum(b, 0f, 0f, 1.35f, 1.5f, t + 0.06f, t + 0.06f, 0.06f, 0.06f, Surface.Blocks, shingle, 0f, 0.02f);
            b.Box(new V3(0f, 1.54f, 0f), new V3(0.1f, 0.08f, 0.1f), Surface.Planks, White, 1f, 1);
            Frustum(b, 0f, 0f, 1.58f, sy - 0.15f, 0.07f, 0.07f, 0.004f, 0.004f, Surface.Blocks, shingle, 0f, 0.02f);
            LatinCross(b, new V3(0f, sy - 0.16f, 0f), 0.16f, new V3(0.75f, 0.6f, 0.3f));
            return b.Build();
        }

        // ---- Viking longhouse ----

        /// <summary>The longhouse's turf ridge, at scale 1.</summary>
        public const float LonghouseRidge = 0.72f;

        /// <summary>
        /// A Viking longhouse: long plank walls on a stone footing under a thick turf roof, crossed
        /// carved boards at the gable ends, a smoke hole on the ridge and a door at the front. Frogs
        /// climb onto the grassy roof and sit along the ridge.
        /// </summary>
        public static MeshData Longhouse(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.4f, hz = sz * 0.5f - 0.06f, wall = 0.3f, ridge = LonghouseRidge;
            b.Box(new V3(0f, 0.025f, 0f), new V3(hx * 2f + 0.06f, 0.05f, hz * 2f + 0.06f), Surface.Stone, new V3(0.58f, 0.56f, 0.52f), 0f, 0);
            b.Box(new V3(0f, wall * 0.5f, 0f), new V3(hx * 2f, wall, hz * 2f), Surface.Planks, White, 1f, 1);
            // The thick turf roof, reaching down nearly to the ground.
            Gable(b, sx * 0.5f, -hz - 0.04f, hz + 0.04f, wall - 0.1f, ridge, Surface.Stone, Turf, 0f);
            Gable(b, sx * 0.5f - 0.02f, -hz - 0.03f, hz + 0.03f, wall - 0.13f, ridge - 0.04f, Surface.Planks, Tar * 1.5f, 0f);
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * (hz + 0.02f);
                GableEnd(b, hx, z, wall, ridge - 0.04f, Surface.Planks, White, 1f);
                // Crossed carved boards along the roof's edge, ending in dragon heads above the ridge.
                for (int s = -1; s <= 1; s += 2)
                {
                    var low = new V3(s * (sx * 0.5f - 0.02f), wall - 0.08f, z + e * 0.03f);
                    var top = new V3(-s * 0.06f, ridge + 0.06f, z + e * 0.03f);
                    var along = (top - low).Normalised;
                    b.Box((low + top) * 0.5f, along, new V3(0f, 0f, 1f), V3.Cross(along, new V3(0f, 0f, 1f)), new V3((top - low).Length * 0.5f, 0.012f, 0.02f), Surface.Planks, Tar, 0f, 0);
                    b.Box(top + along * 0.03f + new V3(0f, 0.01f, 0f), along, new V3(0f, 0f, 1f), V3.Cross(along, new V3(0f, 0f, 1f)), new V3(0.035f, 0.012f, 0.025f), Surface.Planks, Tar, 0f, 0);
                }
            }
            Opening(b, new V3(0f, 0.05f, -hz - 0.023f), new V3(0f, 0f, -1f), 0.12f, 0.22f, 0);
            b.Box(new V3(0f, ridge + 0.01f, 0.1f), new V3(0.08f, 0.04f, 0.1f), Surface.Stone, Doorway, 0f, 0);
            _ = sy;
            return b.Build();
        }

        // ---- Longship ----

        /// <summary>How deep the longship's keel sits in water, and its deck, at scale 1.</summary>
        public const float LongshipDraught = 0.07f, LongshipDeck = 0.11f;

        private static float LongshipHalfWidth(float t) => 0.2f * (float)Math.Pow(Math.Max(0.0, 1.0 - t * t), 0.6) + 0.01f;
        private static float LongshipSheer(float t) => 0.2f + 0.1f * t * t * t * t;
        private static float LongshipKeel(float t) => 0.12f * t * t * t * t;

        /// <summary>
        /// A Viking longship: a clinker-built hull curving up to a dragon-head prow and a curled stern,
        /// a row of painted shields down each side, oars, and a mast with a red-and-white striped sail.
        /// It floats on a pond (its base stays at the water line); on dry land it sits beached.
        /// </summary>
        public static MeshData Longship(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hz = sz * 0.5f - 0.2f;
            const int sections = 24, around = 8;
            // The hull, as two skins: an outer one facing out and an inner one facing in.
            for (int skin = 0; skin < 2; skin++)
            {
                b.BeginPiece();
                int first = b.Count;
                for (int i = 0; i <= sections; i++)
                {
                    float t = -1f + 2f * i / sections;
                    float w = LongshipHalfWidth(t), top = LongshipSheer(t), keel = LongshipKeel(t);
                    for (int j = 0; j <= around; j++)
                    {
                        double a = Math.PI * j / around; // round the bottom, from one gunwale to the other
                        float x = -(float)Math.Cos(a) * w;
                        float depth = (float)Math.Sin(a);
                        float y = top - (top - keel) * (float)Math.Pow(depth, 0.7);
                        var p = new V3(x, y, t * hz);
                        var outward = new V3(x, -depth * 0.6f, 0f);
                        if (skin == 1) { p = new V3(x * 0.94f, y + 0.008f, t * hz); outward = outward * -1f; }
                        // Clinker planks: darker stripes along the hull.
                        float stripe = (j % 2 == 0) ? 1f : 0.85f;
                        b.Add(p, outward, White * stripe, Surface.Planks, t * hz, y, 0f, 1f);
                    }
                }
                b.Grid(first, sections + 1, around + 1);
            }
            // The deck boards, a mast, a yard and the striped sail.
            for (int i = 2; i < sections - 2; i++)
            {
                float t = -1f + 2f * (i + 0.5f) / sections;
                float w = LongshipHalfWidth(t) * 0.78f;
                b.Box(new V3(0f, LongshipDeck, t * hz), new V3(w * 2f, 0.012f, 2f * hz / sections + 0.004f), Surface.Planks, new V3(0.62f, 0.48f, 0.32f), 0f, 0);
            }
            float mastTop = sy - 0.02f;
            Rod(b, new V3(0f, LongshipDeck, 0f), new V3(0f, mastTop, 0f), 0.012f, Surface.Planks, new V3(0.5f, 0.36f, 0.22f), 0f, 8);
            float sailTop = mastTop - 0.06f, sailBottom = 0.34f, sailHalf = 0.26f;
            Rod(b, new V3(-sailHalf - 0.02f, sailTop, 0.01f), new V3(sailHalf + 0.02f, sailTop, 0.01f), 0.008f, Surface.Planks, new V3(0.5f, 0.36f, 0.22f), 0f, 6);
            const int stripes = 6;
            for (int k = 0; k < stripes; k++)
            {
                float x0 = -sailHalf + 2f * sailHalf * k / stripes, x1 = x0 + 2f * sailHalf / stripes;
                var colour = k % 2 == 0 ? new V3(0.72f, 0.12f, 0.1f) : new V3(0.94f, 0.92f, 0.86f);
                // A slight belly: the sail bows forward in the middle.
                float bow0 = -0.05f * (1f - (x0 / sailHalf) * (x0 / sailHalf)), bow1 = -0.05f * (1f - (x1 / sailHalf) * (x1 / sailHalf));
                for (int side = -1; side <= 1; side += 2)
                    Quad(b, new V3(x0, sailBottom, 0.01f + bow0), new V3(x1, sailBottom, 0.01f + bow1), new V3(x1, sailTop, 0.01f + bow1 * 0.3f), new V3(x0, sailTop, 0.01f + bow0 * 0.3f),
                        new V3(0f, 0f, side), Surface.Plastic, colour, 0f);
            }
            // Shields along the gunwales, and oars poking out below them.
            var shieldColours = new[] { new V3(0.75f, 0.14f, 0.1f), new V3(0.92f, 0.78f, 0.2f), new V3(0.9f, 0.9f, 0.85f), new V3(0.15f, 0.3f, 0.55f) };
            for (int side = -1; side <= 1; side += 2)
            {
                var n = new V3(side, 0f, 0f);
                for (int k = 0; k < 7; k++)
                {
                    float t = -0.6f + 1.2f * k / 6f;
                    float w = LongshipHalfWidth(t), y = LongshipSheer(t) - 0.03f;
                    var c = new V3(side * (w + 0.008f), y, t * hz);
                    b.BeginPiece();
                    int mid = b.Add(c + n * 0.004f, n, shieldColours[k % 4], Surface.Planks, 0f, 0f, 0f, 0f);
                    int first = b.Count;
                    const int segs = 12;
                    for (int s = 0; s <= segs; s++)
                    {
                        double a = Math.PI * 2 * s / segs;
                        b.Add(c + new V3(0f, (float)Math.Sin(a) * 0.04f, (float)Math.Cos(a) * 0.04f), n, shieldColours[k % 4], Surface.Planks, 0f, 0f, 0f, 0f);
                    }
                    for (int s = 0; s < segs; s++) b.Tri(mid, first + s, first + s + 1);
                    b.Box(c + n * 0.008f, new V3(0.012f, 0.012f, 0.012f), Surface.Metal, new V3(0.6f, 0.58f, 0.5f), 0f, 0);
                    if (k < 6)
                    {
                        float to = t + 0.1f;
                        var oarIn = new V3(side * LongshipHalfWidth(to) * 0.8f, LongshipSheer(to) - 0.07f, to * hz);
                        var oarOut = oarIn + new V3(side * 0.3f, -0.13f, -0.04f);
                        Rod(b, oarIn, oarOut, 0.006f, Surface.Planks, new V3(0.55f, 0.42f, 0.28f), 0f, 5);
                    }
                }
            }
            // The dragon-head prow at the front and a curled tail at the back.
            DragonHead(b, new V3(0f, LongshipSheer(-1f) - 0.02f, -hz), new V3(0f, 0f, -1f), 0.16f, Tar * 1.6f, 0f);
            DragonHead(b, new V3(0f, LongshipSheer(1f) - 0.02f, hz), new V3(0f, 0f, 1f), 0.12f, Tar * 1.6f, 0f);
            return b.Build();
        }

        // ---- Rune stone ----

        /// <summary>
        /// A rune stone: a tall rounded slab of granite with a red-painted serpent band carved round
        /// its edge, rows of runes inside the band and a cross in the middle, as on many old stones
        /// of Sweden and Denmark.
        /// </summary>
        public static MeshData RuneStone(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.45f, hz = sz * 0.5f, body = sy - hx;
            // The outline: straight sides up to a rounded top.
            var outline = new System.Collections.Generic.List<V3> { new V3(-hx * 0.96f, 0f, 0f), new V3(hx * 0.96f, 0f, 0f) };
            const int arc = 12;
            for (int k = 0; k <= arc; k++)
            {
                double a = Math.PI * k / arc;
                outline.Add(new V3((float)Math.Cos(a) * hx, body + (float)Math.Sin(a) * hx * 0.95f, 0f));
            }
            Extrude(b, outline.ToArray(), -hz, hz, Surface.Stone, White, 1f);
            var red = new V3(0.7f, 0.16f, 0.12f);
            var ink = new V3(0.15f, 0.13f, 0.12f);
            for (int face = -1; face <= 1; face += 2)
            {
                var n = new V3(0f, 0f, face);
                float z = face * (hz + 0.003f);
                // The serpent band: up one side, over the top, down the other, its head and tail at the foot.
                float ri = hx * 0.78f, bodyTop = body;
                var path = new System.Collections.Generic.List<V3>();
                for (int k = 0; k <= 6; k++) path.Add(new V3(-ri, 0.06f + (bodyTop - 0.06f) * k / 6f, z));
                for (int k = 1; k < arc; k++)
                {
                    double a = Math.PI - Math.PI * k / arc;
                    path.Add(new V3((float)Math.Cos(a) * ri, bodyTop + (float)Math.Sin(a) * ri * 0.95f, z));
                }
                for (int k = 6; k >= 0; k--) path.Add(new V3(ri, 0.06f + (bodyTop - 0.06f) * k / 6f, z));
                for (int k = 0; k + 1 < path.Count; k++)
                {
                    var p = path[k]; var q = path[k + 1];
                    var along = (q - p).Normalised;
                    var across = V3.Cross(n, along);
                    b.Box((p + q) * 0.5f, along, across, n, new V3((q - p).Length * 0.5f + 0.004f, 0.022f, 0.002f), Surface.Stone, red, 0f, 0);
                    // Runes: little upright strokes along the band.
                    if (k % 2 == 0) b.Box((p + q) * 0.5f + n * 0.002f, along, across, n, new V3(0.003f, 0.014f, 0.0015f), Surface.Stone, ink, 0f, 0);
                }
                // The head, curling in at the foot.
                b.Box(new V3(-ri + 0.03f, 0.06f, z), new V3(0.07f, 0.035f, 0.004f), Surface.Stone, red, 0f, 0);
                // A cross in the middle of the stone.
                float cy = body * 0.62f;
                b.Box(new V3(0f, cy, z), new V3(0.03f, 0.16f, 0.004f), Surface.Stone, red, 0f, 0);
                b.Box(new V3(0f, cy + 0.02f, z), new V3(0.11f, 0.03f, 0.004f), Surface.Stone, red, 0f, 0);
            }
            return b.Build();
        }

        // ---- Red fishing cabin ----

        /// <summary>The fishing cabin's deck, at scale 1.</summary>
        public const float CabinDeck = 0.17f;

        /// <summary>
        /// A red fishing cabin on stilts at the water's edge (inspired by the fishermen's cabins of the
        /// Norwegian coast): red plank walls with white trim and windows, a dark roof, a deck out front
        /// and a rack of drying fish. Frogs sit at the edge of the deck as if fishing.
        /// </summary>
        public static MeshData FishingCabin(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.03f, hz = sz * 0.5f - 0.03f;
            var post = new V3(0.4f, 0.32f, 0.24f);
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j += 2)
                    Rod(b, new V3(i * (hx - 0.04f), 0f, j * (hz - 0.04f)), new V3(i * (hx - 0.04f), CabinDeck - 0.02f, j * (hz - 0.04f)), 0.025f, Surface.Planks, post, 0f, 8);
            b.Box(new V3(0f, CabinDeck - 0.01f, 0f), new V3(hx * 2f, 0.02f, hz * 2f), Surface.Planks, new V3(0.56f, 0.44f, 0.32f), 0f, 0);
            // The cabin, set back on the deck, with its gable end facing the water.
            float cx = hx - 0.12f, z0 = -0.05f, z1 = hz - 0.02f, eave = CabinDeck + 0.38f, ridge = sy - 0.08f;
            b.Box(new V3(0f, (CabinDeck + eave) * 0.5f, (z0 + z1) * 0.5f), new V3(cx * 2f, eave - CabinDeck, z1 - z0), Surface.Planks, White, 1f, 1);
            GableEnd(b, cx, z0, eave, ridge - 0.02f, Surface.Planks, White, 1f);
            GableEnd(b, cx, z1, eave, ridge - 0.02f, Surface.Planks, White, 1f);
            Gable(b, cx + 0.05f, z0 - 0.04f, z1 + 0.04f, eave - 0.02f, ridge, Surface.Blocks, new V3(0.16f, 0.16f, 0.18f), 0f, 0.02f);
            // White trim: corner boards and barge boards.
            for (int i = -1; i <= 1; i += 2)
                for (int j = 0; j < 2; j++)
                    b.Box(new V3(i * (cx + 0.004f), (CabinDeck + eave) * 0.5f, j == 0 ? z0 : z1), new V3(0.02f, eave - CabinDeck, 0.02f), Surface.Planks, TrimWhite, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                var low = new V3(s * (cx + 0.05f), eave - 0.02f, z0 - 0.045f);
                var top = new V3(0f, ridge + 0.005f, z0 - 0.045f);
                var along = (top - low).Normalised;
                b.Box((low + top) * 0.5f, along, new V3(0f, 0f, 1f), V3.Cross(along, new V3(0f, 0f, 1f)), new V3((top - low).Length * 0.5f, 0.012f, 0.006f), Surface.Planks, TrimWhite, 0f, 0);
            }
            // A door and windows with white frames.
            Opening(b, new V3(-cx * 0.4f, CabinDeck, z0 - 0.003f), new V3(0f, 0f, -1f), 0.1f, 0.26f, 0);
            void Window(V3 at, V3 n, float w, float h)
            {
                var across = V3.Cross(new V3(0f, 1f, 0f), n).Normalised;
                b.Box(at + new V3(0f, h * 0.5f, 0f) + n * 0.004f, across, new V3(0f, 1f, 0f), n, new V3(w * 0.5f + 0.012f, h * 0.5f + 0.012f, 0.003f), Surface.Planks, TrimWhite, 0f, 0);
                b.Box(at + new V3(0f, h * 0.5f, 0f) + n * 0.007f, across, new V3(0f, 1f, 0f), n, new V3(w * 0.5f, h * 0.5f, 0.003f), Surface.Glow, new V3(0.95f, 0.8f, 0.45f), 0f, 0, NightGlow + 1f);
                b.Box(at + new V3(0f, h * 0.5f, 0f) + n * 0.01f, across, new V3(0f, 1f, 0f), n, new V3(0.004f, h * 0.5f, 0.002f), Surface.Planks, TrimWhite, 0f, 0);
                b.Box(at + new V3(0f, h * 0.5f, 0f) + n * 0.01f, across, new V3(0f, 1f, 0f), n, new V3(w * 0.5f, 0.004f, 0.002f), Surface.Planks, TrimWhite, 0f, 0);
            }
            Window(new V3(cx * 0.4f, CabinDeck + 0.14f, z0), new V3(0f, 0f, -1f), 0.1f, 0.12f);
            Window(new V3(0f, eave + 0.04f, z0), new V3(0f, 0f, -1f), 0.06f, 0.07f);
            for (int s = -1; s <= 1; s += 2)
                Window(new V3(s * cx, CabinDeck + 0.14f, (z0 + z1) * 0.5f), new V3(s, 0f, 0f), 0.1f, 0.12f);
            // A rack of drying fish at the front corner of the deck.
            float rx = -hx + 0.1f, rz = -hz + 0.12f;
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(b, new V3(rx - 0.05f, CabinDeck, rz + s * 0.08f), new V3(rx, CabinDeck + 0.3f, rz + s * 0.08f), 0.008f, Surface.Planks, post, 0f, 5);
                Rod(b, new V3(rx + 0.05f, CabinDeck, rz + s * 0.08f), new V3(rx, CabinDeck + 0.3f, rz + s * 0.08f), 0.008f, Surface.Planks, post, 0f, 5);
            }
            Rod(b, new V3(rx, CabinDeck + 0.29f, rz - 0.1f), new V3(rx, CabinDeck + 0.29f, rz + 0.1f), 0.007f, Surface.Planks, post, 0f, 5);
            for (int k = 0; k < 5; k++)
            {
                float z = rz - 0.07f + 0.035f * k;
                b.Box(new V3(rx + (k % 2 == 0 ? 0.012f : -0.012f), CabinDeck + 0.23f, z), new V3(0.012f, 0.1f, 0.018f), Surface.Planks, new V3(0.75f, 0.68f, 0.55f), 0f, 1);
            }
            return b.Build();
        }
    }
}
