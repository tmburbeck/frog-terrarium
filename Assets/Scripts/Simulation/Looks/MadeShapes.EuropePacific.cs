using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 11, world tour: Europe and the Pacific. A Dutch windmill whose sails turn
    /// (the sails are a moving bit the game spins), a Swiss chalet, a white Greek chapel with a blue
    /// dome, a stepped Venetian bridge, a row of moai heads on their platform and an overwater hut.
    /// Shapes are built at scale 1, door or front at -Z.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 AegeanBlue = new V3(0.1f, 0.32f, 0.7f);
        private static readonly V3 Pine = new V3(0.52f, 0.34f, 0.18f);
        private static readonly V3 Tuff = new V3(0.95f, 0.9f, 0.86f);

        // ---- Dutch windmill ----

        /// <summary>The windmill's gallery (the walkway round its middle) and its sail hub, at scale 1.</summary>
        public const float MillGallery = 0.55f;
        public const float MillHubY = 1.3f;
        public const float MillHubZ = -0.24f;
        /// <summary>How long each sail is, from the hub, at scale 1.</summary>
        public const float MillSail = 0.6f;

        private static float MillRadius(float y) => 0.3f - 0.1f * (y / 1.3f);

        /// <summary>
        /// A Dutch smock windmill: an eight-sided tower that narrows as it rises, a wooden gallery round
        /// its middle, a turning cap with a thatched roof, and a red door. The four sails are a separate
        /// moving bit (see <see cref="WindmillSails"/>) that the game turns. Frogs climb to the gallery
        /// and walk round it.
        /// </summary>
        public static MeshData DutchWindmill(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            // A brick base, then the eight-sided tower.
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, 0.28f }, new[] { MillRadius(0f) + 0.03f, MillRadius(0.28f) + 0.03f }, 8, Surface.Blocks, new V3(0.62f, 0.3f, 0.22f), 0f, 0.04f);
            Lathe(b, new V3(0f, 0.28f, 0f), new[] { 0f, MillHubY - 0.28f }, new[] { MillRadius(0.28f), MillRadius(MillHubY) }, 8, Surface.Planks, White, 1f, 0.02f);
            // The gallery round the middle, with railings.
            float gr = MillRadius(MillGallery) + 0.16f;
            Lathe(b, new V3(0f, MillGallery - 0.025f, 0f), new[] { 0f, 0.025f, 0.025f }, new[] { gr, gr, 0f }, 16, Surface.Planks, Pine, 0f, 0f, true);
            Ring(b, new V3(0f, MillGallery + 0.08f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), gr - 0.01f, 0.006f, Surface.Planks, Pine, 0f);
            for (int k = 0; k < 16; k++)
            {
                double a = Math.PI * 2 * k / 16;
                var p = new V3((float)Math.Sin(a) * (gr - 0.01f), MillGallery, -(float)Math.Cos(a) * (gr - 0.01f));
                Rod(b, p, p + new V3(0f, 0.08f, 0f), 0.005f, Surface.Planks, Pine, 0f, 5);
                // Struts under the gallery.
                if (k % 2 == 0) Rod(b, p * 0.98f + new V3(0f, -0.02f, 0f), new V3(p.X * 0.55f, 0.3f, p.Z * 0.55f), 0.008f, Surface.Planks, Pine, 0f, 5);
            }
            // A ladder from the ground to the gallery at the front.
            float lz = -gr + 0.02f;
            for (int i = -1; i <= 1; i += 2)
                Rod(b, new V3(i * 0.05f, 0f, lz - 0.05f), new V3(i * 0.05f, MillGallery, lz), 0.006f, Surface.Planks, Pine, 0f, 5);
            for (int k = 1; k < 5; k++)
                b.Box(new V3(0f, MillGallery * k / 5f, lz - 0.05f * (1f - k / 5f)), new V3(0.1f, 0.012f, 0.02f), Surface.Planks, Pine, 0f, 1);
            // Doors and windows.
            Opening(b, new V3(0f, 0f, -MillRadius(0f) - 0.031f), new V3(0f, 0f, -1f), 0.1f, 0.2f, 1);
            for (int k = 0; k < 4; k++)
            {
                double a = Math.PI * 0.5 * k + Math.PI * 0.25;
                float y = 0.85f, r = MillRadius(y) * 0.93f + 0.004f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                Opening(b, n * r + new V3(0f, y, 0f), n, 0.06f, 0.08f, 0);
            }
            // The cap: a boat-shaped thatched hood leaning forward to the hub.
            float capR = MillRadius(MillHubY) + 0.04f;
            Lathe(b, new V3(0f, MillHubY - 0.04f, 0.02f), new[] { 0f, 0.08f, 0.2f, 0.27f }, new[] { capR, capR * 0.95f, capR * 0.5f, 0.02f }, 16, Surface.Fern, new V3(0.4f, 0.34f, 0.3f), 0f, 0f, true);
            // The shaft out to the hub.
            Rod(b, new V3(0f, MillHubY, 0.02f), new V3(0f, MillHubY, MillHubZ + 0.02f), 0.035f, Surface.Planks, Pine * 0.8f, 0f, 10);
            // A weathervane on the cap.
            Rod(b, new V3(0f, MillHubY + 0.2f, 0.02f), new V3(0f, sy - 0.01f, 0.02f), 0.006f, Surface.Metal, new V3(0.15f, 0.15f, 0.15f), 0f, 6);
            b.Box(new V3(0f, sy - 0.05f, 0.05f), new V3(0.006f, 0.04f, 0.07f), Surface.Metal, new V3(0.15f, 0.15f, 0.15f), 0f, 1);
            _ = sx; _ = sz;
            return b.Build();
        }

        /// <summary>
        /// The windmill's four sails round their hub, centred on the hub at the origin and turning about
        /// Z: lattice frames with canvas on one side, as on Dutch mills.
        /// </summary>
        public static MeshData WindmillSails()
        {
            var b = new ShapeBuilder();
            var frame = new V3(0.35f, 0.24f, 0.16f);
            var canvas = new V3(0.92f, 0.88f, 0.78f);
            Blob(b, new V3(0f, 0f, -0.02f), 0.045f, 1f, Surface.Planks, frame, 0f, 10);
            for (int k = 0; k < 4; k++)
            {
                double a = Math.PI * 0.5 * k;
                var along = new V3((float)Math.Sin(a), (float)Math.Cos(a), 0f);
                var side = new V3(along.Y, -along.X, 0f);
                // The stock (the long arm) and the lattice.
                b.Box(along * (MillSail * 0.5f), along, side, new V3(0f, 0f, 1f), new V3(MillSail * 0.5f, 0.012f, 0.012f), Surface.Planks, frame, 0f, 0);
                for (int r = 1; r <= 6; r++)
                {
                    float d = 0.1f + (MillSail - 0.1f) * r / 6f;
                    b.Box(along * d + side * 0.05f, along, side, new V3(0f, 0f, 1f), new V3(0.005f, 0.06f, 0.005f), Surface.Planks, frame, 0f, 0);
                }
                b.Box(along * (MillSail * 0.55f + 0.05f) + side * 0.105f, along, side, new V3(0f, 0f, 1f), new V3(MillSail * 0.45f, 0.004f, 0.006f), Surface.Planks, frame, 0f, 0);
                // The canvas on one side of the lattice.
                b.Box(along * (MillSail * 0.55f + 0.05f) + side * 0.055f + new V3(0f, 0f, 0.01f), along, side, new V3(0f, 0f, 1f), new V3(MillSail * 0.42f, 0.045f, 0.002f), Surface.Plastic, canvas, 0f, 0);
            }
            return b.Build();
        }

        /// <summary>How far the sails have turned (degrees) after <paramref name="seconds"/>: slowly, a turn every 12 seconds.</summary>
        public static float SailTurn(double seconds) => (float)(seconds * 30.0 % 360.0);

        // ---- Swiss chalet ----

        /// <summary>The chalet's balcony floor, at scale 1.</summary>
        public const float ChaletBalcony = 0.4f;

        /// <summary>
        /// A Swiss chalet: a stone ground floor, a pine upper storey with a balcony across the front and
        /// boxes of red flowers, and a wide, low roof with deep eaves, its gable facing the front. Frogs
        /// climb the outside stair to the balcony; shy ones shelter inside.
        /// </summary>
        public static MeshData SwissChalet(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.36f, hz = sz * 0.5f - 0.14f, ground = ChaletBalcony - 0.02f, upper = 0.3f;
            b.Box(new V3(0f, ground * 0.5f, 0.06f), new V3(hx * 2f, ground, hz * 2f), Surface.Blocks, new V3(0.85f, 0.83f, 0.8f), 0f, 1, 0.04f);
            b.Box(new V3(0f, ground + upper * 0.5f, 0.06f), new V3(hx * 2f, upper, hz * 2f), Surface.Planks, White, 1f, 1, 0.03f);
            float eave = ground + upper, ridge = sy - 0.02f;
            // The roof: ridge along Z (gable to the front), deep eaves.
            Gable(b, hx + 0.12f, 0.06f - hz - 0.12f, 0.06f + hz + 0.06f, eave - 0.03f, ridge, Surface.Planks, Pine * 0.7f, 0f, 0.03f);
            GableEnd(b, hx, 0.06f - hz, eave, ridge - 0.04f, Surface.Planks, Pine, 0f);
            GableEnd(b, hx, 0.06f + hz, eave, ridge - 0.04f, Surface.Planks, Pine, 0f);
            // Doors, windows with green shutters.
            Opening(b, new V3(-hx * 0.45f, 0f, 0.06f - hz - 0.004f), new V3(0f, 0f, -1f), 0.1f, 0.2f, 0);
            var shutter = new V3(0.2f, 0.45f, 0.25f);
            for (int k = -1; k <= 1; k += 2)
            {
                float x = k * hx * 0.5f, y = ground + 0.08f, z = 0.06f - hz - 0.004f;
                Opening(b, new V3(x, y, z), new V3(0f, 0f, -1f), 0.08f, 0.12f, 0);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(x + s * 0.065f, y + 0.06f, z - 0.004f), new V3(0.04f, 0.12f, 0.006f), Surface.Planks, shutter, 0f, 1);
            }
            Opening(b, new V3(hx * 0.4f, 0.1f, 0.06f - hz - 0.004f), new V3(0f, 0f, -1f), 0.08f, 0.1f, 0);
            // The balcony across the front of the upper storey, with flower boxes.
            float bz = 0.06f - hz - 0.07f;
            b.Box(new V3(0f, ChaletBalcony - 0.01f, bz), new V3(hx * 2f + 0.06f, 0.02f, 0.14f), Surface.Planks, Pine, 0f, 0);
            b.Box(new V3(0f, ChaletBalcony + 0.07f, bz - 0.065f), new V3(hx * 2f + 0.06f, 0.012f, 0.012f), Surface.Planks, Pine, 0f, 1);
            for (int k = 0; k <= 10; k++)
            {
                float x = -hx - 0.03f + (2f * hx + 0.06f) * k / 10f;
                b.Box(new V3(x, ChaletBalcony + 0.035f, bz - 0.065f), new V3(0.018f, 0.07f, 0.006f), Surface.Planks, Pine * 1.1f, 0f, 1);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                var box = new V3(k * hx * 0.5f, ChaletBalcony + 0.085f, bz - 0.075f);
                b.Box(box, new V3(0.16f, 0.03f, 0.03f), Surface.Planks, Pine * 0.8f, 0f, 1);
                for (int f = 0; f < 5; f++)
                    Blob(b, box + new V3(-0.06f + f * 0.03f, 0.03f, 0f), 0.018f, 1f, Surface.Leaf, f % 2 == 0 ? new V3(0.85f, 0.12f, 0.12f) : new V3(0.25f, 0.5f, 0.2f), 0f, 8);
            }
            // The outside stair up the right side to the balcony.
            const int steps = 6;
            for (int k = 0; k < steps; k++)
            {
                float y = ChaletBalcony * (k + 1) / steps;
                b.Box(new V3(hx + 0.08f, y - 0.01f, bz + 0.3f - 0.3f * (k + 1) / steps), new V3(0.12f, 0.02f, 0.06f), Surface.Planks, Pine, 0f, 0);
            }
            // A stack of firewood and the chimney.
            b.Box(new V3(-hx - 0.05f, 0.08f, 0.1f), new V3(0.08f, 0.16f, 0.3f), Surface.Bark, Pine * 0.9f, 0f, 1);
            b.Box(new V3(hx * 0.5f, ridge - 0.05f, 0.25f), new V3(0.07f, 0.2f, 0.07f), Surface.Blocks, new V3(0.8f, 0.78f, 0.75f), 0f, 1);
            return b.Build();
        }

        // ---- Greek chapel ----

        /// <summary>
        /// A little whitewashed chapel of the Greek islands: a white block with a blue barrel roof, a
        /// round blue dome with a cross, a bell gable with one bell and its own cross, and a blue door.
        /// Shy frogs shelter inside.
        /// </summary>
        public static MeshData GreekChapel(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.34f, hz = sz * 0.5f - 0.08f, wall = 0.38f;
            b.Box(new V3(0f, 0.015f, 0f), new V3(sx - 0.04f, 0.03f, sz - 0.04f), Surface.Stone, new V3(0.85f, 0.85f, 0.82f), 0f, 1);
            b.Box(new V3(0f, wall * 0.5f, 0.03f), new V3(hx * 2f, wall, hz * 2f - 0.06f), Surface.Stone, White, 1f, 1);
            // A blue barrel roof along Z.
            const int arc = 8;
            for (int k = 0; k < arc; k++)
            {
                double a0 = Math.PI * k / arc, a1 = Math.PI * (k + 1) / arc, am = (a0 + a1) * 0.5;
                var n = new V3((float)Math.Cos(am), (float)Math.Sin(am), 0f);
                var c = new V3((float)Math.Cos(am) * hx * 0.98f, wall + (float)Math.Sin(am) * hx * 0.5f, 0.03f);
                var t = new V3(-(float)Math.Sin(am) * hx, (float)Math.Cos(am) * hx * 0.5f, 0f).Normalised;
                float half = (float)(hx * 0.8 * Math.PI / arc / 2) + 0.01f;
                b.Box(c, t, n, new V3(0f, 0f, 1f), new V3(half, 0.012f, hz - 0.03f), Surface.Stone, AegeanBlue, 0f, 1);
            }
            // The dome on a drum, over the back.
            var dome = new V3(0f, wall + hx * 0.4f, hz * 0.35f);
            Lathe(b, dome, new[] { 0f, 0.12f }, new[] { 0.15f, 0.15f }, 18, Surface.Stone, White, 1f);
            for (int k = 0; k < 6; k++)
            {
                double a = Math.PI * 2 * k / 6;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                Opening(b, dome + n * 0.152f + new V3(0f, 0.03f, 0f), n, 0.04f, 0.07f, 1);
            }
            Blob(b, dome + new V3(0f, 0.12f + 0.15f, 0f), 0.16f, 1f, Surface.Stone, AegeanBlue, 0f, 20);
            LatinCross(b, dome + new V3(0f, 0.27f + 0.15f, 0f), sy - (dome.Y + 0.42f), new V3(0.9f, 0.88f, 0.85f));
            // The front: a stepped gable wall with an open arch holding the bell, and the blue door.
            float fz = 0.03f - hz + 0.03f;
            b.Box(new V3(0f, wall + 0.05f, fz - 0.02f), new V3(hx * 2f, 0.1f, 0.04f), Surface.Stone, White, 1f, 1);
            float gTop = wall + 0.34f;
            b.Box(new V3(0f, (wall + 0.1f + gTop) * 0.5f, fz - 0.02f), new V3(0.2f, gTop - wall - 0.1f, 0.04f), Surface.Stone, White, 1f, 1);
            Opening(b, new V3(0f, wall + 0.14f, fz - 0.043f), new V3(0f, 0f, -1f), 0.1f, 0.13f, 1);
            Lathe(b, new V3(0f, wall + 0.17f, fz - 0.02f), new[] { 0f, 0.01f, 0.04f, 0.06f, 0.065f }, new[] { 0.035f, 0.032f, 0.022f, 0.016f, 0f }, 12, Surface.Metal, Bronze, 0f, 0f, true);
            LatinCross(b, new V3(0f, gTop, fz - 0.02f), 0.12f, new V3(0.9f, 0.88f, 0.85f));
            Opening(b, new V3(0f, 0.03f, fz - 0.044f), new V3(0f, 0f, -1f), 0.11f, 0.2f, 1);
            b.Box(new V3(0f, 0.11f, fz - 0.047f), new V3(0.1f, 0.15f, 0.004f), Surface.Planks, AegeanBlue, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
                Opening(b, new V3(s * (hx + 0.004f), 0.15f, 0.03f), new V3(s, 0f, 0f), 0.06f, 0.1f, 1);
            // A pot of red geraniums by the door.
            var pot = new V3(0.14f, 0.03f, fz - 0.08f);
            Lathe(b, pot, new[] { 0f, 0.05f, 0.055f }, new[] { 0.025f, 0.032f, 0.035f }, 10, Surface.Stone, White, 0f);
            Blob(b, pot + new V3(0f, 0.08f, 0f), 0.04f, 0.9f, Surface.Leaf, new V3(0.85f, 0.15f, 0.15f), 0f, 10);
            return b.Build();
        }

        // ---- Venetian bridge ----

        /// <summary>The Venetian bridge's deck: its ends and the rise to its top, and how many steps up each side, at scale 1.</summary>
        public const float VeniceEnd = 0.04f, VeniceRise = 0.3f;
        public const int VeniceSteps = 7;

        /// <summary>Height of the Venetian bridge's stepped deck at t (0 = one end, 1 = the other), at scale 1.</summary>
        public static float VeniceDeck(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            float up = 1f - Math.Abs(t * 2f - 1f);              // 0 at the ends, 1 in the middle
            int step = Math.Min(VeniceSteps, (int)(up * 1.25f * VeniceSteps));
            return VeniceEnd + VeniceRise * step / VeniceSteps;
        }

        /// <summary>
        /// A stone footbridge as in Venice: a single arch over the water with a stepped deck up and over,
        /// white stone balustrades and little lamp posts at the top. Frogs hop up the steps and over.
        /// </summary>
        public static MeshData VenetianBridge(float sx, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.03f, hz = sz * 0.5f;
            var istrian = new V3(0.95f, 0.94f, 0.9f);
            const int slices = 30;
            for (int k = 0; k < slices; k++)
            {
                float t = (k + 0.5f) / slices, z = -hz + sz * t;
                float top = VeniceDeck(t);
                // The arch's underside: a curve from the banks up to just below the top.
                float under = 0.24f * (float)Math.Sin(Math.PI * t);
                float bottom = Math.Max(0f, under);
                b.Box(new V3(0f, (top + bottom) * 0.5f, z), new V3(hx * 2f - 0.06f, top - bottom, sz / slices + 0.002f), Surface.Blocks, White, 1f, 1, 0.04f);
                // Balustrades either side: a rail on little posts.
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(new V3(s * (hx - 0.015f), top + 0.06f, z), new V3(0.03f, 0.012f, sz / slices + 0.002f), Surface.Stone, istrian, 0f, 1);
                    b.Box(new V3(s * (hx - 0.015f), (top + bottom) * 0.5f, z), new V3(0.03f, top - bottom, sz / slices + 0.002f), Surface.Blocks, White, 1f, 1, 0.04f);
                    if (k % 2 == 0)
                        Lathe(b, new V3(s * (hx - 0.015f), top, z), new[] { 0f, 0.015f, 0.03f, 0.055f }, new[] { 0.008f, 0.013f, 0.008f, 0.01f }, 6, Surface.Stone, istrian, 0f);
                }
                // A white stone edge on each tread.
                b.Box(new V3(0f, top - 0.003f, z), new V3(hx * 2f - 0.08f, 0.008f, sz / slices * 0.4f), Surface.Stone, istrian, 0f, 1);
            }
            // The arch ring on both faces.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 12; k++)
                {
                    float t = (k + 0.5f) / 12f, z = -hz * 0.8f + hz * 1.6f * t;
                    float y = 0.24f * (float)Math.Sin(Math.PI * (0.1f + 0.8f * t));
                    b.Box(new V3(s * (hx + 0.003f), y + 0.02f, z), new V3(0.006f, 0.035f, hz * 1.6f / 12f), Surface.Stone, istrian, 0f, 1);
                }
            // Lamp posts at the top.
            for (int s = -1; s <= 1; s += 2)
            {
                var foot = new V3(s * (hx - 0.015f), VeniceDeck(0.5f) + 0.06f, 0f);
                Rod(b, foot, foot + new V3(0f, 0.18f, 0f), 0.006f, Surface.Metal, new V3(0.15f, 0.15f, 0.15f), 0f, 6);
                Bead(b, foot + new V3(0f, 0.2f, 0f), new V3(0.018f, 0.025f, 0.018f), Surface.Glow, new V3(1f, 0.85f, 0.55f), 0f, NightGlow + 1f);
            }
            return b.Build();
        }

        // ---- Moai ----

        /// <summary>The top of the moai's stone platform (the ahu), at scale 1.</summary>
        public const float AhuTop = 0.12f;

        /// <summary>
        /// A row of three moai: great stone heads with long faces, heavy brows and red stone topknots,
        /// standing on a stone platform (inspired by those of Rapa Nui, Easter Island). Frogs hop up and
        /// sit on the platform at their feet.
        /// </summary>
        public static MeshData MoaiHeads(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.03f, hz = sz * 0.5f - 0.03f;
            for (int k = 0; k < 8; k++)
            {
                float x = -hx + 2f * hx * (k + 0.5f) / 8f;
                RoughStone(b, new V3(x, AhuTop * 0.5f, 0f), new V3(1f, 0f, 0f), new V3(hx / 8f + 0.004f, AhuTop * 0.5f, hz), k + 11, new V3(0.62f, 0.6f, 0.58f));
            }
            var topknot = new V3(0.6f, 0.26f, 0.18f);
            for (int m = -1; m <= 1; m++)
            {
                float x = m * hx * 0.62f, z = 0.06f, h = sy - AhuTop - 0.12f - (m == 0 ? 0f : 0.06f);
                float y0 = AhuTop;
                // The body and head: a tall block narrowing at the neck, then the long head.
                Frustum(b, x, z, y0, y0 + h * 0.4f, 0.13f, 0.09f, 0.11f, 0.08f, Surface.Stone, Tuff, 1f);
                Frustum(b, x, z, y0 + h * 0.4f, y0 + h, 0.1f, 0.09f, 0.09f, 0.08f, Surface.Stone, Tuff, 1f);
                float face = z - 0.09f;
                // The heavy brow, the long nose, the pursed lips and the ears.
                b.Box(new V3(x, y0 + h * 0.8f, face - 0.015f), new V3(0.17f, 0.04f, 0.04f), Surface.Stone, Tuff, 1f, 1);
                b.Box(new V3(x, y0 + h * 0.67f, face - 0.03f), new V3(0.045f, h * 0.22f, 0.05f), Surface.Stone, Tuff, 1f, 1);
                b.Box(new V3(x, y0 + h * 0.52f, face - 0.01f), new V3(0.09f, 0.025f, 0.03f), Surface.Stone, Tuff * 0.9f, 1f, 1);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(new V3(x + s * 0.095f, y0 + h * 0.7f, z), new V3(0.02f, h * 0.25f, 0.05f), Surface.Stone, Tuff, 1f, 1);
                    b.Box(new V3(x + s * 0.045f, y0 + h * 0.74f, face - 0.002f), new V3(0.04f, 0.02f, 0.01f), Surface.Stone, Tuff * 0.6f, 1f, 1);
                    // Arms carved down the sides, hands meeting on the belly.
                    b.Box(new V3(x + s * 0.11f, y0 + h * 0.22f, z - 0.01f), new V3(0.02f, h * 0.3f, 0.12f), Surface.Stone, Tuff * 0.95f, 1f, 1);
                }
                // The red topknot (pukao).
                Lathe(b, new V3(x, y0 + h, z + 0.01f), new[] { 0f, 0.1f, 0.12f }, new[] { 0.08f, 0.08f, 0.06f }, 14, Surface.Stone, topknot, 0f, 0f, true);
            }
            return b.Build();
        }

        // ---- Overwater hut ----

        /// <summary>The overwater hut's deck, at scale 1.</summary>
        public const float OverwaterDeck = 0.4f;

        /// <summary>
        /// A thatched hut on tall stilts (inspired by the overwater huts of Polynesia), with a deck all
        /// round, a ladder down to the water and a steep palm-thatch roof. Build it in a pond. Frogs climb
        /// to the deck and sit at the edge; shy ones shelter inside.
        /// </summary>
        public static MeshData OverwaterHut(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.04f, hz = sz * 0.5f - 0.04f, d = OverwaterDeck;
            var stilt = new V3(0.4f, 0.32f, 0.24f);
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    Rod(b, new V3(i * (hx - 0.05f), 0f, j * (hz - 0.05f)), new V3(i * (hx - 0.05f), d, j * (hz - 0.05f)), 0.02f, Surface.Bark, stilt, 0f, 8);
            b.Box(new V3(0f, d - 0.015f, 0f), new V3(hx * 2f, 0.03f, hz * 2f), Surface.Planks, Pine * 1.2f, 0f, 0, 0.02f);
            // The hut in the middle of the deck: woven walls, door to the front.
            float wx = hx * 0.62f, wz = hz * 0.62f, wall = 0.22f;
            b.Box(new V3(0f, d + wall * 0.5f, 0.04f), new V3(wx * 2f, wall, wz * 2f), Surface.Planks, White, 1f, 1, 0.02f);
            Opening(b, new V3(0f, d, 0.04f - wz - 0.004f), new V3(0f, 0f, -1f), 0.1f, 0.17f, 0);
            for (int s = -1; s <= 1; s += 2)
                Opening(b, new V3(s * (wx + 0.004f), d + 0.08f, 0.04f), new V3(s, 0f, 0f), 0.08f, 0.08f, 0);
            // A steep hipped roof of palm thatch.
            Frustum(b, 0f, 0.04f, d + wall - 0.02f, sy - 0.03f, wx + 0.12f, wz + 0.12f, 0.03f, 0.03f, Surface.Fern, Thatch, 0f);
            Blob(b, new V3(0f, sy - 0.03f, 0.04f), 0.035f, 0.8f, Surface.Fern, Thatch * 0.7f, 0f, 10);
            // A railing round the deck, open at the front for the ladder.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(s * (hx - 0.01f), d + 0.07f, 0f), new V3(0.012f, 0.012f, hz * 2f), Surface.Planks, stilt, 0f, 1);
                b.Box(new V3(0f, d + 0.07f, s * (hz - 0.01f)), new V3(hx * 2f, 0.012f, 0.012f), Surface.Planks, stilt, 0f, 1);
            }
            // The ladder down from the front.
            float lz = -hz - 0.02f;
            for (int i = -1; i <= 1; i += 2)
                Rod(b, new V3(i * 0.05f, 0f, lz - 0.04f), new V3(i * 0.05f, d, lz + 0.02f), 0.006f, Surface.Planks, stilt, 0f, 5);
            for (int k = 1; k < 5; k++)
                b.Box(new V3(0f, d * k / 5f, lz - 0.04f + 0.06f * k / 5f), new V3(0.1f, 0.012f, 0.02f), Surface.Planks, stilt, 0f, 1);
            // A paddle board leaning on the rail and a hanging lantern that glows at night.
            Bead(b, new V3(wx + 0.05f, d + wall - 0.03f, 0.04f - wz - 0.05f), new V3(0.02f, 0.03f, 0.02f), Surface.Glow, new V3(1f, 0.8f, 0.5f), 0f, NightGlow + 1f);
            return b.Build();
        }
    }
}
