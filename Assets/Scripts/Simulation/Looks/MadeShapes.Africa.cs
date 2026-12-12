using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 9, world tour: Africa. A curving dry-stone enclosure with a conical tower
    /// (inspired by Great Zimbabwe), a round thatched hut, a boldly painted wall (inspired by Ndebele
    /// house painting) and a tree house in a baobab. Shapes are built at scale 1, door or front at -Z.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Granite = new V3(0.72f, 0.66f, 0.58f);
        private static readonly V3 Thatch = new V3(0.72f, 0.58f, 0.34f);
        private static readonly V3 Clay = new V3(0.72f, 0.46f, 0.3f);

        // ---- Stone enclosure ----

        /// <summary>The low stone platform inside the enclosure that frogs sit on, at scale 1.</summary>
        public const float EnclosurePlatform = 0.13f;

        /// <summary>Where the enclosure's platform is, at scale 1 (in the open middle, left of the tower).</summary>
        public static readonly V3 EnclosurePlatformAt = new V3(-0.2f, 0f, 0.05f);

        /// <summary>
        /// A great curving wall of dry-laid granite blocks with a chevron band near its top and an
        /// opening at the front, round a tall solid conical tower (inspired by the Great Enclosure of
        /// Great Zimbabwe). Frogs walk in and sit on a low stone platform in the middle.
        /// </summary>
        public static MeshData StoneEnclosure(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float rx = sx * 0.5f - 0.06f, rz = sz * 0.5f - 0.06f, wallH = sy * 0.6f, thick = 0.09f;
            const int segs = 40;
            for (int k = 0; k < segs; k++)
            {
                double a0 = Math.PI * 2 * k / segs, a1 = Math.PI * 2 * (k + 1) / segs, am = (a0 + a1) * 0.5;
                // The opening at the front (-Z).
                if (Math.Abs(Math.Sin(am)) < 0.17 && Math.Cos(am) > 0) continue;
                var p0 = new V3((float)Math.Sin(a0) * rx, 0f, -(float)Math.Cos(a0) * rz);
                var p1 = new V3((float)Math.Sin(a1) * rx, 0f, -(float)Math.Cos(a1) * rz);
                var mid = (p0 + p1) * 0.5f;
                var along = (p1 - p0).Normalised;
                var outward = V3.Cross(along, new V3(0f, 1f, 0f));
                if (V3.Dot(outward, mid) < 0f) outward = outward * -1f;
                float len = (p1 - p0).Length * 0.5f + 0.006f;
                // The wall leans in a little as it rises (wider at the foot).
                b.Box(mid + new V3(0f, wallH * 0.5f, 0f), along, new V3(0f, 1f, 0f), outward, new V3(len, wallH * 0.5f, thick * 0.5f), Surface.Blocks, Granite, 1f, 1, 0.03f);
                b.Box(mid + new V3(0f, 0.04f, 0f), along, new V3(0f, 1f, 0f), outward, new V3(len, 0.04f, thick * 0.5f + 0.02f), Surface.Blocks, Granite * 0.95f, 1f, 1, 0.03f);
                // A chevron band near the top on the outside: little tilted stones, alternating.
                var tilt = (new V3(0f, 1f, 0f) + along * (k % 2 == 0 ? 0.9f : -0.9f)).Normalised;
                var across = V3.Cross(outward, tilt);
                b.Box(mid + outward * (thick * 0.5f + 0.004f) + new V3(0f, wallH * 0.82f, 0f), across, tilt, outward,
                    new V3(len * 0.62f, 0.012f, 0.006f), Surface.Stone, Granite * 0.72f, 1f, 1);
                // Rounded coping.
                b.Box(mid + new V3(0f, wallH + 0.01f, 0f), along, new V3(0f, 1f, 0f), outward, new V3(len, 0.012f, thick * 0.5f - 0.01f), Surface.Stone, Granite * 0.9f, 1f, 1);
            }
            // Rounded ends at the opening.
            for (int s = -1; s <= 1; s += 2)
            {
                double a = s * 0.17;
                var end = new V3((float)Math.Sin(a) * rx, 0f, -(float)Math.Cos(a) * rz);
                Lathe(b, end, new[] { 0f, wallH, wallH + 0.02f }, new[] { thick * 0.6f, thick * 0.55f, 0.01f }, 10, Surface.Blocks, Granite, 1f, 0.03f);
            }
            // The conical tower, towards the back right, and a smaller one beside it.
            var tower = new V3(rx * 0.42f, 0f, rz * 0.35f);
            Lathe(b, tower, new[] { 0f, sy * 0.55f, sy * 0.95f, sy - 0.01f }, new[] { 0.16f, 0.13f, 0.09f, 0.06f }, 18, Surface.Blocks, Granite, 1f, 0.03f, true);
            Lathe(b, tower + new V3(0.22f, 0f, 0.08f), new[] { 0f, sy * 0.4f, sy * 0.45f }, new[] { 0.08f, 0.06f, 0.03f }, 14, Surface.Blocks, Granite, 1f, 0.03f, true);
            // The platform frogs sit on.
            Lathe(b, EnclosurePlatformAt, new[] { 0f, EnclosurePlatform, EnclosurePlatform }, new[] { 0.13f, 0.12f, 0f }, 16, Surface.Blocks, Granite * 0.95f, 1f, 0.03f);
            // A few loose stones and a clay pot.
            for (int k = 0; k < 4; k++)
                RoughStone(b, new V3(-rx * 0.5f + k * 0.12f, 0.025f, -rz * 0.2f + (k % 2) * 0.1f), new V3(1f, 0f, 0f), new V3(0.03f, 0.025f, 0.025f), k + 3, Granite);
            Lathe(b, new V3(-rx * 0.5f, 0f, rz * 0.45f), new[] { 0f, 0.03f, 0.08f, 0.11f, 0.12f }, new[] { 0.03f, 0.06f, 0.06f, 0.03f, 0.035f }, 12, Surface.Stone, Clay, 0f);
            return b.Build();
        }

        // ---- Round thatched hut ----

        /// <summary>
        /// A round hut of red-brown mud walls with a painted band and a tall cone of golden thatch, a
        /// low doorway at the front and a clay pot by the door (inspired by the rondavels of southern
        /// Africa). Shy frogs shelter inside.
        /// </summary>
        public static MeshData ThatchedHut(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.5f - 0.1f, wall = sy * 0.4f;
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, 0.03f, 0.03f }, new[] { r + 0.04f, r + 0.04f, 0f }, 22, Surface.Stone, Clay * 0.85f, 0f);
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, wall }, new[] { r, r - 0.01f }, 22, Surface.Stone, White, 1f);
            // A painted band round the wall: alternating light and dark triangles, as little tilted tiles.
            const int band = 16;
            for (int k = 0; k < band; k++)
            {
                double a = Math.PI * 2 * (k + 0.5) / band;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var t = new V3(-n.Z, 0f, n.X);
                var c = n * (r - 0.004f) + new V3(0f, wall * 0.55f, 0f);
                var d1 = (t + new V3(0f, 1f, 0f)).Normalised;
                var d2 = V3.Cross(n, d1);
                b.Box(c, d1, d2, n, new V3(0.035f, 0.035f, 0.006f), Surface.Stone, k % 2 == 0 ? new V3(0.95f, 0.92f, 0.85f) : new V3(0.2f, 0.14f, 0.1f), 0f, 1);
            }
            // The door.
            Opening(b, new V3(0f, 0.03f, -r + 0.004f), new V3(0f, 0f, -1f), 0.11f, 0.2f, 1);
            // The thatch: a cone with a ragged eave and rings of binding, topped with a little knot.
            float eave = wall - 0.04f, overhang = 0.08f, top = sy - 0.03f;
            Lathe(b, new V3(0f, eave, 0f), new[] { 0f, 0.03f, (top - eave) * 0.55f, top - eave },
                new[] { r + overhang, r + overhang - 0.01f, (r + overhang) * 0.42f, 0.015f }, 24, Surface.Fern, Thatch, 0f, 0f, true);
            for (int k = 1; k <= 3; k++)
            {
                float f = k / 4f;
                Ring(b, new V3(0f, eave + 0.03f + (top - eave - 0.03f) * f * 0.9f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f),
                    (r + overhang) * (1f - f * 0.95f) + 0.004f, 0.006f, Surface.Bark, Thatch * 0.6f, 0f);
            }
            Blob(b, new V3(0f, top + 0.01f, 0f), 0.025f, 1.1f, Surface.Bark, Thatch * 0.6f, 0f, 10);
            // A clay pot by the door.
            Lathe(b, new V3(0.17f, 0f, -r - 0.04f), new[] { 0f, 0.03f, 0.07f, 0.09f, 0.1f }, new[] { 0.025f, 0.05f, 0.05f, 0.025f, 0.03f }, 12, Surface.Stone, Clay, 0f);
            return b.Build();
        }

        // ---- Painted wall ----

        /// <summary>
        /// A wall painted with bold geometric patterns outlined in black: stepped shapes, chevrons and
        /// blocks of strong colour (inspired by the house painting of Ndebele women in South Africa).
        /// It can be drawn in runs, like garden walls.
        /// </summary>
        public static MeshData PaintedWall(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.004f, wall = sy * 0.82f, hz = sz * 0.5f;
            var black = new V3(0.08f, 0.07f, 0.07f);
            var colours = new[] { new V3(0.9f, 0.2f, 0.15f), new V3(0.15f, 0.4f, 0.75f), new V3(0.98f, 0.78f, 0.15f), new V3(0.2f, 0.55f, 0.3f) };
            b.Box(new V3(0f, wall * 0.5f, 0f), new V3(hx * 2f, wall, sz - 0.02f), Surface.Stone, White, 1f, 1);
            // A stepped top in the middle and plain coping either side.
            b.Box(new V3(0f, wall + 0.005f, 0f), new V3(hx * 2f, 0.01f, sz), Surface.Stone, black, 0f, 1);
            for (int k = 0; k < 3; k++)
            {
                float w = 0.34f - k * 0.11f, h = (sy - wall) / 3f;
                b.Box(new V3(0f, wall + h * (k + 0.5f), 0f), new V3(w, h, sz - 0.02f), Surface.Stone, White, 1f, 1);
                b.Box(new V3(0f, wall + h * (k + 1) - 0.004f, 0f), new V3(w + 0.006f, 0.008f, sz), Surface.Stone, black, 0f, 1);
            }
            // The patterns: the same on both faces, panels side by side.
            for (int s = -1; s <= 1; s += 2)
            {
                var n = new V3(0f, 0f, s);
                float z = s * (hz - 0.01f + 0.003f);
                const int panels = 3;
                float pw = hx * 2f / panels;
                for (int p = 0; p < panels; p++)
                {
                    float cx = -hx + pw * (p + 0.5f);
                    var col = colours[(p + (s > 0 ? 1 : 0)) % colours.Length];
                    var col2 = colours[(p + 2) % colours.Length];
                    // A black frame round each panel.
                    b.Box(new V3(cx, wall * 0.5f, z), new V3(pw - 0.03f, wall - 0.08f, 0.004f), Surface.Stone, black, 0f, 1);
                    b.Box(new V3(cx, wall * 0.5f, z + s * 0.002f), new V3(pw - 0.05f, wall - 0.1f, 0.004f), Surface.Stone, White, 1f, 1);
                    if (p == 1)
                    {
                        // The middle panel: a stepped "house" shape in colour, outlined in black.
                        for (int k = 0; k < 3; k++)
                        {
                            float w = (pw - 0.12f) * (1f - k * 0.28f), y0 = 0.06f + k * 0.08f;
                            b.Box(new V3(cx, y0 + 0.045f, z + s * 0.004f), new V3(w + 0.016f, 0.098f, 0.004f), Surface.Stone, black, 0f, 1);
                            b.Box(new V3(cx, y0 + 0.045f, z + s * 0.006f), new V3(w, 0.082f, 0.004f), Surface.Stone, k == 1 ? col2 : col, 0f, 1);
                        }
                    }
                    else
                    {
                        // Side panels: chevrons stacked up the panel.
                        for (int k = 0; k < 3; k++)
                        {
                            float y = 0.1f + k * 0.11f;
                            for (int d = -1; d <= 1; d += 2)
                            {
                                var dir = new V3(d * 0.7f, 0.7f, 0f).Normalised;
                                var up2 = V3.Cross(n, dir) * (float)s;
                                var at = new V3(cx + d * 0.05f, y, z + s * 0.004f);
                                b.Box(at, dir, up2, n, new V3(0.075f, 0.022f, 0.003f), Surface.Stone, black, 0f, 1);
                                b.Box(at + n * 0.002f, dir, up2, n, new V3(0.065f, 0.013f, 0.003f), Surface.Stone, k == 1 ? col2 : col, 0f, 1);
                            }
                        }
                    }
                }
            }
            return b.Build();
        }

        // ---- Baobab tree house ----

        /// <summary>The tree house deck in the baobab, at scale 1.</summary>
        public const float BaobabDeck = 0.95f;

        /// <summary>
        /// A huge bottle-shaped baobab with stubby root-like branches and a little thatched tree house on
        /// a deck among them, with a rope ladder down the front. Frogs climb the ladder and sit on the deck.
        /// </summary>
        public static MeshData BaobabTreeHouse(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            var bark = new V3(0.62f, 0.52f, 0.46f);
            var wood = new V3(0.5f, 0.34f, 0.2f);
            float r = sx * 0.2f;
            // The fat trunk, swelling in the middle and narrowing to the crown.
            Lathe(b, new V3(0f, 0f, 0.05f), new[] { 0f, 0.08f, 0.3f, 0.6f, 0.85f, BaobabDeck + 0.12f },
                new[] { r + 0.05f, r + 0.01f, r * 1.05f, r * 0.95f, r * 0.7f, r * 0.5f }, 20, Surface.Bark, bark, 1f, 0f, false);
            // Stubby branches spreading from the crown, with tufts of leaves.
            const int branches = 7;
            float crown = BaobabDeck + 0.1f;
            for (int k = 0; k < branches; k++)
            {
                double a = Math.PI * 2 * (k + 0.3) / branches;
                var dir = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var from = new V3(0f, crown, 0.05f) + dir * (r * 0.3f);
                var mid = from + dir * 0.18f + new V3(0f, 0.18f, 0f);
                var tip = mid + dir * 0.12f + new V3(0f, 0.16f + (k % 3) * 0.04f, 0f);
                if (tip.Y > sy - 0.06f) tip = new V3(tip.X, sy - 0.06f, tip.Z);
                Rod(b, from, mid, 0.045f, Surface.Bark, bark, 1f, 8);
                Rod(b, mid, tip, 0.03f, Surface.Bark, bark, 1f, 8);
                Blob(b, tip + new V3(0f, 0.01f, 0f), 0.06f, 0.55f, Surface.Leaf, new V3(0.34f, 0.5f, 0.2f), 0f, 10);
            }
            // The deck round the trunk and the hut on it, towards the back.
            float deckR = sx * 0.5f - 0.08f;
            Lathe(b, new V3(0f, BaobabDeck - 0.03f, 0f), new[] { 0f, 0.03f, 0.03f }, new[] { deckR, deckR, 0f }, 18, Surface.Planks, wood, 0f, 0f, true);
            for (int k = 0; k < 10; k++)
            {
                double a = Math.PI * 2 * k / 10 + 0.3;
                var p = new V3((float)Math.Sin(a) * (deckR - 0.02f), BaobabDeck, -(float)Math.Cos(a) * (deckR - 0.02f));
                if (Math.Abs(Math.Sin(a)) < 0.4 && Math.Cos(a) > 0) continue; // the gap for the ladder
                Rod(b, p, p + new V3(0f, 0.08f, 0f), 0.008f, Surface.Planks, wood, 0f, 6);
            }
            Ring(b, new V3(0f, BaobabDeck + 0.08f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), deckR - 0.02f, 0.006f, Surface.Planks, wood, 0f);
            // Struts under the deck.
            for (int k = 0; k < 4; k++)
            {
                double a = Math.PI * 0.5 * k + 0.78;
                var outer = new V3((float)Math.Sin(a) * (deckR - 0.04f), BaobabDeck - 0.03f, -(float)Math.Cos(a) * (deckR - 0.04f));
                Rod(b, outer, new V3(outer.X * 0.3f, BaobabDeck - 0.28f, outer.Z * 0.3f + 0.05f), 0.012f, Surface.Planks, wood, 0f, 6);
            }
            // The little hut on the deck, behind the trunk.
            var hut = new V3(0f, BaobabDeck, deckR * 0.48f);
            Lathe(b, hut, new[] { 0f, 0.14f }, new[] { 0.12f, 0.115f }, 14, Surface.Planks, wood * 1.2f, 0f, 0f, false);
            Lathe(b, hut + new V3(0f, 0.12f, 0f), new[] { 0f, 0.02f, 0.14f }, new[] { 0.17f, 0.165f, 0.01f }, 16, Surface.Fern, Thatch, 0f, 0f, true);
            Opening(b, hut + new V3(0.12f * 0.7f, 0f, -0.12f * 0.7f), new V3(0.7f, 0f, -0.7f).Normalised, 0.06f, 0.1f, 1);
            // The rope ladder down the front.
            float lz = -deckR + 0.01f;
            for (int s = -1; s <= 1; s += 2)
                Rod(b, new V3(s * 0.05f, 0f, lz - 0.02f), new V3(s * 0.05f, BaobabDeck, lz), 0.006f, Surface.Bark, Thatch * 0.7f, 0f, 5);
            for (int k = 1; k < 9; k++)
            {
                float f = k / 9f;
                b.Box(new V3(0f, BaobabDeck * f, lz - 0.02f * (1f - f)), new V3(0.1f, 0.01f, 0.018f), Surface.Planks, wood, 0f, 1);
            }
            _ = sz;
            return b.Build();
        }
    }
}
