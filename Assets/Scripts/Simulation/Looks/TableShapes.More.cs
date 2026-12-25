using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The third set of tables (11 to 16): potting bench, travel trunks, treasure barrels, grand
    /// piano, giant toadstools and diner counter. Bought like the first five.
    /// Built like the other tables: in metres, the top at y = 0, the floor at -h, the front at -z.
    /// Only the front may stick out past the top, and only by a few centimetres.
    /// </summary>
    public static partial class TableShapes
    {
        private static readonly V3 Brass = new V3(0.82f, 0.63f, 0.3f), Chrome = new V3(0.84f, 0.86f, 0.89f);

        /// <summary>A tube through the given points, each with its own radius.</summary>
        private static void Turned(ShapeBuilder b, List<V3> line, List<float> radii, Surface surface, V3 tint, float paint, int segs = 14) =>
            NatureShapes.Tube(b, line, radii, segs, 0, 0f, 0f, true, true, surface, tint, 0f, surface, paint);

        /// <summary>A leafy tuft of blades standing at <paramref name="at"/>.</summary>
        private static void Tuft(ShapeBuilder b, V3 at, int blades, float length, V3 colour, int seed)
        {
            for (int k = 0; k < blades; k++)
            {
                double a = k * 2.39996 + seed;
                var outDir = new V3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var along = (outDir * 0.55f + new V3(0f, 0.8f, 0f)).Normalised;
                var across = V3.Cross(new V3(0f, 1f, 0f), outDir).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                float len = length * (0.75f + 0.5f * NatureShapes.Hash(seed, k, 1)), g = 0.85f + 0.3f * NatureShapes.Hash(seed, k, 2);
                int before = b.Count;
                NatureShapes.Blade(b, at, along, across, up, len, len * 0.55f, 0.3f, 0.1f, White, Surface.Leaf, 0f, 0f, true);
                b.TintLast(b.Count - before, colour * g, 0f);
            }
        }

        /// <summary>A gardener's bench: a slatted top and shelf, with clay pots, seedlings, a watering can and a sack of soil below.</summary>
        private static void PottingBench(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.03f, leg = 0.06f, inset = 0.05f, gap = 0.008f;
            var clay = new V3(0.68f, 0.34f, 0.21f);
            var green = new V3(0.25f, 0.5f, 0.2f);
            // The top: boards with thin gaps to let water through, on a darker board so the gaps look deep.
            int boards = Math.Max(5, (int)Math.Round(z * 2f / 0.12f));
            float w = (z * 2f - gap * (boards - 1)) / boards;
            for (int k = 0; k < boards; k++)
            {
                float shade = 0.9f + 0.2f * NatureShapes.Hash(1101, k, 1);
                b.Box(new V3(0f, -top * 0.5f, -z + w * 0.5f + k * (w + gap)), new V3(x * 2f, top, w), Surface.Planks, White * shade, 1f, 0);
            }
            b.Box(new V3(0f, -top - 0.006f, 0f), new V3(x * 2f - 0.04f, 0.012f, z * 2f - 0.04f), Surface.Planks, new V3(0.45f, 0.45f, 0.45f), 1f, 0);
            float lx = x - inset - leg * 0.5f, lz = z - inset - leg * 0.5f, shelfY = -h + 0.17f;
            var xs = LegXs(x, inset + leg * 0.5f);
            foreach (float px in xs)
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(px, -top - (h - top) * 0.5f, s * lz), new V3(leg, h - top, leg), Surface.Planks, White * 0.95f, 1f, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(0f, -top - 0.055f, s * (lz + leg * 0.5f - 0.012f)), new V3(lx * 2f, 0.085f, 0.024f), Surface.Planks, White, 1f, 0);
                b.Box(new V3(0f, shelfY - 0.03f, s * lz), new V3(lx * 2f, 0.05f, 0.03f), Surface.Planks, White * 0.9f, 1f, 0);
            }
            // The shelf's slats run front to back.
            int slats = Math.Max(6, (int)(lx * 2f / 0.1f));
            for (int k = 0; k < slats; k++)
                b.Box(new V3(-lx + lx * 2f * (k + 0.5f) / slats, shelfY, 0f), new V3(lx * 2f / slats - 0.014f, 0.016f, lz * 2f + 0.03f), Surface.Planks, White * (0.88f + 0.2f * NatureShapes.Hash(1102, k, 1)), 1f, 2);
            float on = shelfY + 0.008f;
            // Each stretch between legs gets a row of things along the front, taking turns.
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float a = xs[i] + leg, span = xs[i + 1] - xs[i] - leg * 2f;
                int spots = Math.Max(3, (int)(span / 0.21f));
                for (int k = 0; k < spots; k++)
                {
                    float px = a + span * (k + 0.5f) / spots, pz = -lz * 0.45f + 0.05f * (NatureShapes.Hash(1103, k, i) - 0.5f);
                    switch ((k + i) % 5)
                    {
                        case 0: // a pot with a seedling
                            Cylinder(b, new V3(px, on, pz), 0.12f, 0.05f, 0.07f, Surface.Plastic, clay, 1);
                            Cylinder(b, new V3(px, on + 0.1f, pz), 0.028f, 0.075f, 0.077f, Surface.Plastic, clay * 1.08f, 2);
                            Tuft(b, new V3(px, on + 0.125f, pz), 7, 0.1f, green, k + 3);
                            break;
                        case 1: // empty pots stacked inside each other
                            for (int j = 0; j < 4; j++)
                            {
                                Cylinder(b, new V3(px, on + j * 0.035f, pz), 0.09f, 0.045f, 0.062f, Surface.Plastic, clay * (0.9f + 0.06f * j), 3, false);
                                Cylinder(b, new V3(px, on + 0.075f + j * 0.035f, pz), 0.02f, 0.066f, 0.067f, Surface.Plastic, clay * (0.95f + 0.06f * j), 4);
                            }
                            break;
                        case 2: // a watering can
                        {
                            var can = new V3(0.35f, 0.56f, 0.5f);
                            Cylinder(b, new V3(px, on, pz), 0.15f, 0.065f, 0.058f, Surface.Metal, can, 5);
                            Turned(b, new List<V3> { new V3(px + 0.05f, on + 0.04f, pz), new V3(px + 0.1f, on + 0.12f, pz), new V3(px + 0.13f, on + 0.18f, pz) },
                                new List<float> { 0.013f, 0.011f, 0.018f }, Surface.Metal, can, 0f, 10);
                            Turned(b, new List<V3> { new V3(px - 0.05f, on + 0.14f, pz), new V3(px - 0.03f, on + 0.21f, pz), new V3(px + 0.03f, on + 0.21f, pz), new V3(px + 0.05f, on + 0.14f, pz) },
                                new List<float> { 0.007f, 0.007f, 0.007f, 0.007f }, Surface.Metal, can * 0.9f, 0f, 8);
                            break;
                        }
                        case 3: // a taller pot with a fuller plant
                            Cylinder(b, new V3(px, on, pz), 0.14f, 0.06f, 0.075f, Surface.Plastic, new V3(0.32f, 0.45f, 0.58f), 6);
                            Tuft(b, new V3(px, on + 0.14f, pz), 12, 0.14f, new V3(0.36f, 0.52f, 0.18f), k + 9);
                            break;
                        default: // a tied sack of soil
                            Ellipsoid(b, new V3(px, on + 0.1f, pz), new V3(0.085f, 0.1f, 0.075f), Surface.Stone, new V3(0.62f, 0.5f, 0.34f), 0f);
                            Ellipsoid(b, new V3(px, on + 0.2f, pz), new V3(0.03f, 0.035f, 0.03f), Surface.Stone, new V3(0.66f, 0.54f, 0.38f), 0f, 0f, 6, 10);
                            break;
                    }
                }
            }
            // A trowel and a hand fork hanging from the front rail by the left leg.
            for (int k = 0; k < 2; k++)
            {
                float px = -lx + 0.1f + k * 0.06f, fz = -(lz + leg * 0.5f) - 0.008f;
                Cylinder(b, new V3(px, -0.17f, fz), new V3(px, -0.07f, fz), 0.009f, Surface.Planks, new V3(0.7f, 0.25f, 0.16f), 0f, 8);
                b.Box(new V3(px, -0.215f, fz), new V3(k == 0 ? 0.034f : 0.028f, 0.09f, 0.004f), Surface.Metal, Chrome * 0.85f, 0f, 1);
            }
        }

        private static readonly V3[] TrunkColours =
        {
            new V3(0.42f, 0.2f, 0.12f), new V3(0.16f, 0.3f, 0.33f), new V3(0.6f, 0.42f, 0.22f),
            new V3(0.22f, 0.32f, 0.2f), new V3(0.45f, 0.13f, 0.14f), new V3(0.2f, 0.2f, 0.3f),
        };

        /// <summary>One old trunk between two corners (centre and half size), with wooden bands, brass corners, a latch, a handle and stickers.</summary>
        private static void Trunk(ShapeBuilder b, V3 c, V3 half, V3 colour, int seed)
        {
            b.Box(c, half * 2f, Surface.Plastic, colour, 0f, 0);
            var wood = new V3(0.62f, 0.44f, 0.26f);
            float front = c.Z - half.Z;
            // The gap under the lid, two bands from front to back, and an edge strip along the top and bottom.
            float lid = c.Y + half.Y * 0.45f;
            b.Box(new V3(c.X, lid, c.Z), new V3(half.X * 2f + 0.004f, 0.008f, half.Z * 2f + 0.004f), Surface.Plastic, colour * 0.35f, 0f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(c.X + s * half.X * 0.55f, c.Y, c.Z), new V3(0.035f, half.Y * 2f, half.Z * 2f + 0.014f), Surface.Planks, wood, 0f, 1);
                b.Box(new V3(c.X, c.Y + s * (half.Y - 0.01f), c.Z), new V3(half.X * 2f + 0.004f, 0.02f, half.Z * 2f + 0.01f), Surface.Planks, wood * 0.8f, 0f, 0);
                for (int t = -1; t <= 1; t += 2)
                    b.Box(new V3(c.X + s * (half.X - 0.022f), c.Y + t * (half.Y - 0.022f), c.Z), new V3(0.052f, 0.052f, half.Z * 2f + 0.02f), Surface.Metal, Brass, 0f, 0);
                // A strap handle on each side of the latch.
                b.Box(new V3(c.X + s * half.X * 0.55f, lid, front - 0.011f), new V3(0.026f, 0.05f, 0.01f), Surface.Metal, Brass, 0f, 1);
            }
            b.Box(new V3(c.X, lid - 0.01f, front - 0.008f), new V3(0.06f, 0.075f, 0.016f), Surface.Metal, Brass, 0f, 1);
            b.Box(new V3(c.X, lid - 0.022f, front - 0.0175f), new V3(0.01f, 0.022f, 0.003f), Surface.Plastic, new V3(0.05f, 0.04f, 0.03f), 0f, 1);
            // Travel stickers from far-off ponds: a round one and a square one, tilted.
            for (int k = 0; k < 2; k++)
            {
                float r1 = NatureShapes.Hash(seed, k, 1), r2 = NatureShapes.Hash(seed, k, 2), r3 = NatureShapes.Hash(seed, k, 3);
                var paper = new V3(0.35f + 0.6f * r1, 0.35f + 0.55f * r2, 0.3f + 0.5f * r3);
                float px = c.X + (k == 0 ? -0.29f : 0.27f) * half.X, py = c.Y - half.Y * (0.15f + 0.3f * r2);
                if (k == 0)
                {
                    Cylinder(b, new V3(px, py, front - 0.003f), new V3(px, py, front + 0.002f), 0.036f, Surface.Plastic, paper, 0f, 20);
                    Cylinder(b, new V3(px, py, front - 0.005f), new V3(px, py, front), 0.02f, Surface.Plastic, new V3(0.25f, 0.55f, 0.25f), 0f, 14);
                }
                else
                {
                    double a = (r3 - 0.5f) * 0.6f;
                    var ax = new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
                    var ay = new V3(-(float)Math.Sin(a), (float)Math.Cos(a), 0f);
                    b.Box(new V3(px, py, front - 0.002f), ax, ay, new V3(0f, 0f, 1f), new V3(0.04f, 0.026f, 0.003f), Surface.Plastic, paper, 0f, 0);
                    b.Box(new V3(px, py, front - 0.004f), ax, ay, new V3(0f, 0f, 1f), new V3(0.032f, 0.008f, 0.003f), Surface.Plastic, new V3(0.95f, 0.93f, 0.85f), 0f, 0);
                }
            }
        }

        /// <summary>Old travel trunks piled two or three high under a leather-edged board.</summary>
        private static void Trunks(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.03f;
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Planks, White, 1f, 0, 0.2f);
            float full = h - top;
            var at = Spread(x, 0.62f);
            float room = x / at.Count;
            for (int i = 0; i < at.Count; i++)
            {
                // Two tall trunks, or three flatter ones, each a slightly different size and nudged about.
                float[] shares = i % 2 == 0 ? new[] { 0.55f, 0.45f } : new[] { 0.4f, 0.27f, 0.33f };
                float y = -h;
                for (int k = 0; k < shares.Length; k++)
                {
                    float tall = full * shares[k], r1 = NatureShapes.Hash(1201 + i, k, 1), r2 = NatureShapes.Hash(1201 + i, k, 2);
                    float hx = room - 0.02f - 0.05f * r1 * (k + 1), hz = z - 0.035f - 0.045f * r2;
                    var c = new V3(at[i] + (r2 - 0.5f) * 0.03f * k, y + tall * 0.5f, -(z - 0.025f - hz) + 0.02f * r1);
                    Trunk(b, c, new V3(hx, tall * 0.5f, hz), TrunkColours[(i * 2 + k) % TrunkColours.Length], 1220 + i * 7 + k);
                    y += tall;
                }
            }
        }

        /// <summary>A ship's barrel standing on the floor: bulging staves, iron hoops and a bung.</summary>
        private static void Barrel(ShapeBuilder b, float px, float pz, float bottom, float topY, float r)
        {
            var line = new List<V3>();
            var radii = new List<float>();
            const int rows = 10;
            float tall = topY - bottom;
            for (int k = 0; k <= rows; k++)
            {
                float t = (float)k / rows, bulge = 1f - (2f * t - 1f) * (2f * t - 1f);
                line.Add(new V3(px, bottom + tall * t, pz));
                radii.Add(r * (0.8f + 0.2f * bulge));
            }
            Turned(b, line, radii, Surface.Planks, White * 0.85f, 1f, 20);
            // Dark seams between the staves.
            for (int s = 0; s < 12; s++)
            {
                double a = 2 * Math.PI * (s + 0.5) / 12;
                var d = new V3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var seam = new List<V3>();
                var thin = new List<float>();
                for (int k = 0; k <= rows; k += 2) { seam.Add(line[k] + d * (radii[k] * 0.988f)); thin.Add(0.0035f); }
                NatureShapes.Tube(b, seam, thin, 4, 0, 0f, 0f, false, false, Surface.Planks, White * 0.35f, 0f, Surface.Planks, 1f);
            }
            foreach (float t in new[] { 0.06f, 0.27f, 0.73f, 0.94f })
            {
                float bulge = 1f - (2f * t - 1f) * (2f * t - 1f), rr = r * (0.8f + 0.2f * bulge) + 0.004f;
                Cylinder(b, new V3(px, bottom + tall * t - 0.014f, pz), new V3(px, bottom + tall * t + 0.014f, pz), rr, Surface.Metal, new V3(0.24f, 0.23f, 0.24f), 0f, 20);
            }
            Cylinder(b, new V3(px, bottom + tall * 0.5f, pz - r + 0.01f), new V3(px, bottom + tall * 0.5f, pz - r - 0.012f), 0.022f, Surface.Planks, new V3(0.35f, 0.24f, 0.15f), 0f, 12);
        }

        /// <summary>Deck planks on ship's barrels, with an open treasure chest glinting between them.</summary>
        private static void Barrels(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.045f;
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Planks, White, 1f, 0, 0.16f);
            float r = Math.Min(0.19f, z * 0.45f), inset = r + 0.02f, lz = z - inset;
            var xs = LegXs(x, inset);
            foreach (float px in xs)
                for (int s = -1; s <= 1; s += 2) Barrel(b, px, s * lz, -h, -top, r);
            // Rope lashed round the edge of the planks.
            for (int s = -1; s <= 1; s += 2)
                Cylinder(b, new V3(-x + 0.03f, -top - 0.012f, s * (z - 0.03f)), new V3(x - 0.03f, -top - 0.012f, s * (z - 0.03f)), 0.014f, Surface.Bark, new V3(1f, 0.86f, 0.6f), 0f, 8);
            for (int i = 0; i + 1 < xs.Count; i++)
                Chest(b, (xs[i] + xs[i + 1]) * 0.5f, -z + 0.2f, -h, Math.Min(0.19f, (xs[i + 1] - xs[i]) * 0.5f - r - 0.02f), i);
        }

        private static void Chest(ShapeBuilder b, float px, float pz, float floor, float half, int seed)
        {
            const float tall = 0.19f, deep = 0.125f;
            var wood = new V3(0.36f, 0.2f, 0.11f);
            var gold = new V3(1f, 0.74f, 0.2f);
            b.Box(new V3(px, floor + tall * 0.5f, pz), new V3(half * 2f, tall, deep * 2f), Surface.Planks, wood, 0f, 0, 0.06f);
            for (int s = -1; s <= 1; s++)
                b.Box(new V3(px + s * (half - 0.02f), floor + tall * 0.5f, pz), new V3(0.03f, tall + 0.006f, deep * 2f + 0.01f), Surface.Metal, Brass, 0f, 1);
            // The lid leans back, open.
            double a = 1.2;
            var up = new V3(0f, (float)Math.Sin(a), (float)Math.Cos(a));
            var face = V3.Cross(new V3(1f, 0f, 0f), up);
            var hinge = new V3(px, floor + tall, pz + deep);
            b.Box(hinge + up * 0.1f, new V3(1f, 0f, 0f), up, face, new V3(half, 0.1f, 0.018f), Surface.Planks, wood * 1.15f, 0f, 0);
            for (int s = -1; s <= 1; s += 2)
                b.Box(hinge + up * 0.1f + new V3(s * (half - 0.02f), 0f, 0f), new V3(1f, 0f, 0f), up, face, new V3(0.015f, 0.102f, 0.022f), Surface.Metal, Brass, 0f, 0);
            // The hoard: a heap of coins with a few gems, and coins spilled on the floor.
            Ellipsoid(b, new V3(px, floor + tall - 0.02f, pz), new V3(half - 0.03f, 0.075f, deep - 0.02f), Surface.Metal, gold, 0f);
            var gems = new[] { new V3(1f, 0.15f, 0.2f), new V3(0.2f, 1f, 0.45f), new V3(0.3f, 0.5f, 1f) };
            for (int k = 0; k < 26; k++)
            {
                float r1 = NatureShapes.Hash(1301 + seed, k, 1) * 2f - 1f, r2 = NatureShapes.Hash(1301 + seed, k, 2) * 2f - 1f;
                if (k >= 20)
                {
                    // On the floor in front.
                    var spill = new V3(px + r1 * half * 1.1f, floor + 0.004f, pz - deep - 0.035f - 0.01f * r2);
                    Cylinder(b, spill, spill + new V3(0f, 0.005f, 0f), 0.014f, Surface.Metal, gold, 0f, 10);
                    continue;
                }
                float u = r1 * 0.85f, v = r2 * 0.75f, up2 = 1f - u * u - v * v;
                if (up2 < 0.05f) continue;
                var at = new V3(px + u * (half - 0.03f), floor + tall - 0.02f + 0.075f * (float)Math.Sqrt(up2), pz + v * (deep - 0.02f));
                if (k % 6 == 5) Ellipsoid(b, at, new V3(0.013f, 0.013f, 0.013f), Surface.Glow, gems[k / 6 % gems.Length] * 0.8f, 0f, 0f, 4, 6);
                else
                {
                    var tilt = new V3(u * 0.8f, 0.6f, v * 0.8f - 0.25f).Normalised;
                    Cylinder(b, at, at + tilt * 0.006f, 0.015f, Surface.Metal, gold * (0.85f + 0.3f * Math.Abs(r1)), 0f, 10);
                }
            }
        }

        /// <summary>A lacquered grand piano: the keyboard under the front edge, brass-tipped turned legs and three pedals.</summary>
        private static void Piano(ShapeBuilder b, float x, float z, float h)
        {
            var ivory = new V3(0.95f, 0.93f, 0.86f);
            var ebony = new V3(0.04f, 0.04f, 0.045f);
            const float top = 0.03f, bedY = -0.17f, reach = 0.2f, cheek = 0.05f;
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Plastic, White, 1f, 0);
            // The case behind the keyboard, with a brass line along its foot.
            float front = -z + reach, back = z - 0.015f, foot = -0.33f, cx = x - 0.015f;
            b.Box(new V3(0f, (-top + foot) * 0.5f, (front + back) * 0.5f), new V3(cx * 2f, -top - foot, back - front), Surface.Plastic, White, 1f, 0);
            b.Box(new V3(0f, foot + 0.012f, (front + back) * 0.5f), new V3(cx * 2f + 0.006f, 0.006f, back - front + 0.006f), Surface.Metal, Brass, 0f, 0);
            // The key bed and the cheeks at its ends; it sticks out a little past the top so the keys catch the light.
            float bedFront = -z - 0.035f, bedD = front - bedFront, bedZ = (front + bedFront) * 0.5f;
            b.Box(new V3(0f, bedY - 0.03f, bedZ), new V3(cx * 2f, 0.05f, bedD), Surface.Plastic, White, 1f, 0);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(s * (cx - cheek * 0.5f), bedY + 0.02f, bedZ + 0.01f), new V3(cheek, 0.1f, bedD - 0.02f), Surface.Plastic, White, 1f, 0);
            b.Box(new V3(0f, bedY + 0.012f, front - 0.012f), new V3((cx - cheek) * 2f, 0.035f, 0.012f), Surface.Stone, new V3(0.5f, 0.06f, 0.08f), 0f, 0); // the red felt
            // The keys: ivory ones side by side, and black ones in twos and threes.
            float keysX = cx - cheek - 0.004f, keyFront = bedFront + 0.012f, keyBack = front - 0.02f;
            int keys = Math.Max(14, (int)(keysX * 2f / 0.028f));
            float kw = keysX * 2f / keys;
            for (int k = 0; k < keys; k++)
            {
                float kx = -keysX + kw * (k + 0.5f);
                b.Box(new V3(kx, bedY + 0.004f, (keyFront + keyBack) * 0.5f), new V3(kw - 0.003f, 0.018f, keyBack - keyFront), Surface.Plastic, ivory, 0f, 2);
                int note = k % 7;
                if (note != 2 && note != 6 && k + 1 < keys)
                    b.Box(new V3(kx + kw * 0.5f, bedY + 0.019f, keyBack - 0.05f), new V3(kw * 0.5f, 0.016f, 0.1f), Surface.Plastic, ebony, 0f, 2);
            }
            // The maker's name in brass, a little over the keys.
            b.Box(new V3(0f, -0.085f, front - 0.002f), new V3(0.16f, 0.014f, 0.004f), Surface.Metal, Brass, 0f, 0);
            // Turned legs on brass casters.
            float lz = z - 0.12f;
            foreach (float px in LegXs(x, 0.11f))
                for (int s = -1; s <= 1; s += 2)
                {
                    float pz = s < 0 ? -lz + 0.09f : lz, bottom = -h + 0.05f, tall = foot - bottom;
                    var line = new List<V3>();
                    var radii = new List<float>();
                    float[] turn = { 0.022f, 0.03f, 0.026f, 0.034f, 0.045f, 0.056f, 0.04f, 0.06f, 0.062f };
                    for (int k = 0; k < turn.Length; k++) { line.Add(new V3(px, bottom + tall * k / (turn.Length - 1), pz)); radii.Add(turn[k]); }
                    Turned(b, line, radii, Surface.Plastic, White, 1f, 16);
                    Cylinder(b, new V3(px, -h + 0.03f, pz), new V3(px, -h + 0.055f, pz), 0.027f, Surface.Metal, Brass, 0f, 14);
                    Cylinder(b, new V3(px - 0.012f, -h + 0.02f, pz), new V3(px + 0.012f, -h + 0.02f, pz), 0.02f, Surface.Metal, Brass, 0f, 14);
                }
            // The pedals hang on two rods in the middle.
            float pedalZ = -lz + 0.2f;
            for (int s = -1; s <= 1; s += 2)
                Cylinder(b, new V3(s * 0.06f, -h + 0.07f, pedalZ), new V3(s * 0.045f, foot, pedalZ), 0.01f, Surface.Plastic, White, 1f, 10);
            b.Box(new V3(0f, -h + 0.07f, pedalZ), new V3(0.2f, 0.045f, 0.07f), Surface.Plastic, White, 1f, 0);
            for (int k = -1; k <= 1; k++)
                b.Box(new V3(k * 0.055f, -h + 0.055f, pedalZ - 0.07f), new V3(0.024f, 0.008f, 0.09f), Surface.Metal, Brass, 0f, 2);
        }

        /// <summary>A toadstool: a curved stem, pale gills, and a domed cap with white spots. The top of the cap is at <paramref name="topY"/>.</summary>
        private static void Toadstool(ShapeBuilder b, V3 foot, float topY, float cap, float stem, V3 colour, int seed, bool glow)
        {
            var pale = new V3(0.92f, 0.87f, 0.74f);
            float dome = cap * 0.62f, rim = topY - dome;
            float lean = (NatureShapes.Hash(seed, 1, 1) - 0.5f) * stem * 1.2f;
            var mid = new V3(foot.X + lean, (foot.Y + rim) * 0.5f, foot.Z);
            var head = new V3(foot.X, rim, foot.Z);
            Turned(b, new List<V3> { foot, foot + new V3(0f, 0.012f, 0f), foot + new V3(lean * 0.4f, (rim - foot.Y) * 0.15f, 0f), mid, head, head + new V3(0f, dome * 0.3f, 0f) },
                new List<float> { stem * 1.35f, stem * 1.32f, stem * 1.15f, stem * 0.9f, stem * 0.85f, stem * 0.8f }, Surface.Stem, pale, 0f, cap > 0.1f ? 16 : 8);
            // The frill round the stem.
            Cylinder(b, new V3(head.X, rim - (rim - foot.Y) * 0.14f, head.Z), (rim - foot.Y) * 0.05f, stem * 1.7f, stem * 0.9f, Surface.Plastic, pale, 1, false);
            // The cap: a full dome above the rim, and a shallow, paler underside.
            int rows = cap > 0.1f ? 12 : 7, cols = cap > 0.1f ? 22 : 12;
            NatureShapes.Ball(b, rows, cols, u => head + new V3(u.X * cap, u.Y * (u.Y > 0f ? dome : cap * 0.1f), u.Z * cap), Surface.Plastic, 0f, 0);
            b.TintLast((rows + 1) * (cols + 1), colour, 0f);
            Cylinder(b, head + new V3(0f, -cap * 0.105f, 0f), cap * 0.05f, cap * 0.62f, cap * 0.86f, glow ? Surface.Glow : Surface.Plastic, glow ? new V3(0.35f, 0.75f, 0.6f) : pale * 0.95f, 2, false);
            // The spots, scattered over the dome.
            int spots = cap > 0.1f ? 16 : 5;
            for (int k = 0; k < spots; k++)
            {
                double a = k * 2.39996 + seed;
                float up = 0.12f + 0.68f * (k + 0.5f) / spots, flat = (float)Math.Sqrt(1f - up * up);
                var on = head + new V3((float)Math.Cos(a) * flat * cap, up * dome, (float)Math.Sin(a) * flat * cap);
                float r = cap * (0.06f + 0.07f * NatureShapes.Hash(seed, k, 3));
                Ellipsoid(b, on, new V3(r, r * 0.7f, r), Surface.Stone, new V3(0.97f, 0.95f, 0.88f), 0f, 0f, cap > 0.1f ? 5 : 3, cap > 0.1f ? 9 : 6);
            }
        }

        /// <summary>A slab of old wood on giant toadstools, with little glowing ones and moss round their feet.</summary>
        private static void Toadstools(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.055f;
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Planks, White, 1f, 0, 0.3f);
            // Moss creeping over the edges of the slab.
            int tufts = (int)(x * 2f / 0.16f);
            for (int k = 0; k < tufts; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float r = NatureShapes.Hash(1501, k, s + 2);
                    if (r < 0.35f) continue;
                    // On the front it bulges over the edge; at the back it hangs just under it.
                    var at = new V3(-x + 0.09f + (x * 2f - 0.18f) * (k + r) / (tufts + 1), s < 0 ? -0.03f - 0.012f * r : -0.055f, s * (z - (s < 0 ? 0f : 0.022f)));
                    Ellipsoid(b, at, new V3(0.05f + 0.03f * r, 0.024f, 0.02f), Surface.Moss, new V3(0.3f, 0.46f, 0.16f), 0f, 0f, 6, 10);
                }
            float cap = Math.Min(0.215f, z * 0.5f - 0.005f), inset = cap + 0.01f, lz = z - inset;
            var reds = new[] { new V3(0.78f, 0.1f, 0.07f), new V3(0.85f, 0.32f, 0.08f), new V3(0.62f, 0.09f, 0.16f) };
            var xs = LegXs(x, inset);
            int n = 0;
            foreach (float px in xs)
                for (int s = -1; s <= 1; s += 2)
                {
                    n++;
                    var foot = new V3(px, -h, s * lz);
                    // The cap's crown presses a little way into the slab, so it holds it up and doesn't just touch it.
                    Toadstool(b, foot, -top + 0.02f, cap, 0.06f, reds[n % reds.Length], 1510 + n, false);
                    // A mound of moss, flat on the floor.
                    NatureShapes.Ball(b, 8, 14, u => foot + new V3(u.X * 0.13f, Math.Max(0f, u.Y) * 0.045f, u.Z * 0.12f), Surface.Moss, 0f, 0);
                    b.TintLast(9 * 15, new V3(0.28f, 0.44f, 0.15f), 0f);
                    // Two or three small glowing ones at its foot.
                    for (int k = 0; k < 3; k++)
                    {
                        double a = k * 1.9 + n;
                        float d = 0.13f + 0.03f * NatureShapes.Hash(1502, n, k), size = 0.035f + 0.025f * NatureShapes.Hash(1503, n, k);
                        float sx = Math.Max(-x + 0.07f, Math.Min(x - 0.07f, px + d * (float)Math.Cos(a))), sz = Math.Max(-z + 0.07f, Math.Min(z - 0.07f, s * lz + d * (float)Math.Sin(a)));
                        Toadstool(b, new V3(sx, -h, sz), -h + 0.1f + size * 1.6f, size, size * 0.28f, new V3(0.3f, 0.62f, 0.66f), 1550 + n * 3 + k, true);
                    }
                }
        }

        /// <summary>A 1950s diner counter: padded panels between chrome strips, a checkered kick plate, a neon line, and a jukebox front in the middle.</summary>
        private static void Diner(ShapeBuilder b, float x, float z, float h)
        {
            var cream = new V3(0.94f, 0.92f, 0.85f);
            const float top = 0.045f, kick = 0.11f;
            // A cream top with a ribbed chrome edge.
            b.Box(new V3(0f, -0.006f, 0f), new V3(x * 2f, 0.012f, z * 2f), Surface.Plastic, cream, 0f, 0);
            b.Box(new V3(0f, -0.028f, 0f), new V3(x * 2f - 0.006f, 0.034f, z * 2f - 0.006f), Surface.Metal, Chrome * 0.75f, 0f, 0);
            for (int k = 0; k < 3; k++)
                b.Box(new V3(0f, -0.017f - k * 0.011f, 0f), new V3(x * 2f, 0.005f, z * 2f), Surface.Metal, Chrome, 0f, 0);
            float bx = x - 0.05f, bz = z - 0.05f, bodyTop = -top, bodyBottom = -h + kick, mid = (bodyTop + bodyBottom) * 0.5f, tall = bodyTop - bodyBottom;
            b.Box(new V3(0f, mid, 0f), new V3(bx * 2f, tall, bz * 2f), Surface.Plastic, White, 1f, 0);
            // The neon line under the edge, all the way round.
            var neon = new V3(1f, 0.25f, 0.55f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(0f, bodyTop - 0.02f, s * (bz + 0.008f)), new V3(bx * 2f + 0.03f, 0.012f, 0.012f), Surface.Glow, neon, 0f, 0);
                b.Box(new V3(s * (bx + 0.008f), bodyTop - 0.02f, 0f), new V3(0.012f, 0.012f, bz * 2f + 0.03f), Surface.Glow, neon, 0f, 2);
            }
            // The kick plate: black with cream squares, two rows.
            float kx = bx - 0.03f, kz = bz - 0.03f, sq = kick * 0.5f;
            b.Box(new V3(0f, -h + kick * 0.5f, 0f), new V3(kx * 2f, kick, kz * 2f), Surface.Plastic, new V3(0.05f, 0.05f, 0.055f), 0f, 0);
            for (int side = 0; side < 4; side++)
            {
                float run = side < 2 ? kx : kz;
                int squares = (int)Math.Round(run * 2f / sq);
                for (int k = 0; k < squares; k++)
                {
                    float at = -run + run * 2f * (k + 0.5f) / squares, y = -h + sq * (k % 2 == 0 ? 0.5f : 1.5f), w = run * 2f / squares;
                    int s = side % 2 == 0 ? -1 : 1;
                    if (side < 2) b.Box(new V3(at, y, s * (kz + 0.001f)), new V3(w, sq, 0.004f), Surface.Plastic, cream, 0f, 0);
                    else b.Box(new V3(s * (kx + 0.001f), y, at), new V3(0.004f, sq, w), Surface.Plastic, cream, 0f, 0);
                }
            }
            // Padded panels between chrome strips, front, back and ends; the jukebox takes the middle of the front.
            const float juke = 0.17f;
            float padTop = bodyTop - 0.045f, padBottom = bodyBottom + 0.02f;
            for (int side = 0; side < 4; side++)
            {
                float run = side < 2 ? bx : bz;
                int s = side % 2 == 0 ? -1 : 1;
                int pads = Math.Max(2, (int)Math.Round(run * 2f / 0.15f));
                float w = run * 2f / pads;
                for (int k = 0; k <= pads; k++)
                {
                    float edge = -run + w * k;
                    if (!(side == 0 && Math.Abs(edge) < juke))
                    {
                        var c = side < 2 ? new V3(edge, mid, s * (bz + 0.004f)) : new V3(s * (bx + 0.004f), mid, edge);
                        b.Box(c, side < 2 ? new V3(0.016f, tall, 0.018f) : new V3(0.018f, tall, 0.016f), Surface.Metal, Chrome, 0f, 1);
                    }
                    if (k == pads) break;
                    float px = edge + w * 0.5f;
                    if (side == 0 && Math.Abs(px) < juke) continue;
                    for (int q = 0; q < 3; q++)
                    {
                        float step = (padTop - padBottom) / 3f, y = padBottom + step * (q + 0.5f);
                        var c = side < 2 ? new V3(px, y, s * bz) : new V3(s * bx, y, px);
                        var r = side < 2 ? new V3(w * 0.46f, step * 0.5f, 0.022f) : new V3(0.022f, step * 0.5f, w * 0.46f);
                        Ellipsoid(b, c, r, Surface.Plastic, White * 1.1f, 1f, 0f, 6, 10);
                    }
                }
            }
            Jukebox(b, juke, -bz, bodyBottom, padTop);
        }

        /// <summary>The front of a jukebox: a chrome arch, glowing tubes in three colours, a lit window with records, and song buttons.</summary>
        private static void Jukebox(ShapeBuilder b, float half, float z, float bottom, float top)
        {
            var wood = new V3(0.38f, 0.17f, 0.08f);
            float shoulder = top - half;
            b.Box(new V3(0f, (bottom + shoulder) * 0.5f, z - 0.02f), new V3(half * 2f, shoulder - bottom, 0.04f), Surface.Planks, wood, 0f, 1);
            Cylinder(b, new V3(0f, shoulder, z), new V3(0f, shoulder, z - 0.04f), half, Surface.Planks, wood, 0f, 36);
            // Each tube goes up one side, over the arch and down the other.
            var glows = new[] { new V3(1f, 0.6f, 0.15f), new V3(1f, 0.2f, 0.35f), new V3(0.3f, 0.8f, 1f) };
            for (int k = 0; k < 4; k++)
            {
                float r = half - 0.014f - k * 0.021f;
                var line = new List<V3> { new V3(-r, bottom + 0.03f, z - 0.043f) };
                for (int j = 0; j <= 16; j++)
                {
                    double a = Math.PI - Math.PI * j / 16;
                    line.Add(new V3(r * (float)Math.Cos(a), shoulder + r * (float)Math.Sin(a), z - 0.043f));
                }
                line.Add(new V3(r, bottom + 0.03f, z - 0.043f));
                var radii = new List<float>();
                foreach (var _ in line) radii.Add(k == 3 ? 0.006f : 0.009f);
                Turned(b, line, radii, k == 3 ? Surface.Metal : Surface.Glow, k == 3 ? Chrome : glows[k], 0f, 8);
            }
            // The lit window, with three records standing in it.
            float inner = half - 0.09f;
            b.Box(new V3(0f, shoulder + 0.005f, z - 0.041f), new V3(inner * 2f, 0.1f, 0.006f), Surface.Glow, new V3(1f, 0.85f, 0.55f) * 0.7f, 0f, 0);
            for (int k = -1; k <= 1; k++)
            {
                var c = new V3(k * inner * 0.6f, shoulder, z - 0.044f);
                Cylinder(b, c, c - new V3(0f, 0f, 0.004f), 0.026f, Surface.Plastic, new V3(0.04f, 0.04f, 0.045f), 0f, 18);
                Cylinder(b, c, c - new V3(0f, 0f, 0.006f), 0.009f, Surface.Plastic, glows[k + 1], 0f, 12);
            }
            // Song buttons and the speaker grille.
            float by = shoulder - 0.075f;
            for (int k = 0; k < 6; k++)
                b.Box(new V3(-inner + inner * 2f * (k + 0.5f) / 6f, by, z - 0.043f), new V3(inner * 0.26f, 0.014f, 0.01f), Surface.Plastic, k % 2 == 0 ? new V3(0.95f, 0.92f, 0.85f) : new V3(0.85f, 0.15f, 0.15f), 0f, 0);
            float gTop = by - 0.025f, gBottom = bottom + 0.04f;
            b.Box(new V3(0f, (gTop + gBottom) * 0.5f, z - 0.041f), new V3(inner * 2f, gTop - gBottom, 0.004f), Surface.Plastic, new V3(0.16f, 0.09f, 0.06f), 0f, 0);
            for (int k = 0; k < 5; k++)
                b.Box(new V3(-inner + inner * 2f * (k + 0.5f) / 5f, (gTop + gBottom) * 0.5f, z - 0.045f), new V3(0.007f, gTop - gBottom, 0.006f), Surface.Metal, Chrome, 0f, 1);
        }
    }
}
