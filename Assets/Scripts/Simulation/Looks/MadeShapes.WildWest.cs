using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 13: the wild West out on the open range. Saguaro cacti, a patch of desert
    /// scrub with a tumbleweed rolling to and fro in the wind (a moving bit the game rolls), a covered
    /// wagon, a mine entrance with an ore cart on its rails, a wind pump filling a water trough (its
    /// wheel is a moving bit the game spins), a log cabin homestead and a campfire.
    /// Shapes are built at scale 1, door or front at -Z.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Canvas = new V3(0.93f, 0.9f, 0.8f);
        private static readonly V3 DryGrass = new V3(0.72f, 0.6f, 0.38f);
        private static readonly V3 Bleached = new V3(0.92f, 0.89f, 0.8f);

        // ---- Saguaro cacti ----

        /// <summary>
        /// A tall saguaro cactus with two arms raised, its ribs running up it and white flowers on its
        /// tips, with a small barrel cactus and a prickly pear at its foot on a patch of sand.
        /// </summary>
        public static MeshData Saguaro(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            var sand = new V3(0.86f, 0.74f, 0.55f);
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, 0.012f, 0.012f }, new[] { sz * 0.5f - 0.02f, sz * 0.5f - 0.04f, 0f }, 20, Surface.Stone, sand, 0f, 0f, true);
            // The trunk: a ribbed column, rounded at the top.
            var foot = new V3(0.04f, 0f, 0.03f);
            float top = sy - 0.035f;
            Lathe(b, foot, new[] { 0f, 0.04f, top - 0.08f, top - 0.04f, top - 0.012f, top }, new[] { 0.066f, 0.07f, 0.07f, 0.062f, 0.04f, 0f }, 14, Surface.Stem, White, 1f);
            for (int k = 0; k < 14; k++)
            {
                double a = Math.PI * 2 * (k + 0.5) / 14;
                var n = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                Rod(b, foot + n * 0.068f + new V3(0f, 0.04f, 0f), foot + n * 0.066f + new V3(0f, top - 0.07f, 0f), 0.006f, Surface.Stem, White * 0.82f, 1f, 4);
            }
            // Two arms: out from the trunk, a rounded elbow, then up.
            Arm(b, foot, -1f, 0.38f, 0.2f, 0.74f, 0.045f);
            Arm(b, foot, 1f, 0.55f, 0.17f, 0.86f, 0.042f);
            // Flowers and red fruit on the tips.
            var bloom = new V3(0.97f, 0.95f, 0.86f);
            for (int k = 0; k < 4; k++)
            {
                double a = Math.PI * 0.5 * k + 0.4;
                Bead(b, foot + new V3((float)Math.Sin(a) * 0.028f, top - 0.012f, (float)Math.Cos(a) * 0.028f), new V3(0.014f, 0.012f, 0.014f), Surface.Leaf, k == 2 ? new V3(0.75f, 0.15f, 0.2f) : bloom, 0f, 0f, 4, 6);
            }
            // A small barrel cactus with a crown of yellow flowers.
            var barrel = new V3(-0.17f, 0f, -0.13f);
            Lathe(b, barrel, new[] { 0f, 0.03f, 0.08f, 0.11f, 0.125f }, new[] { 0.05f, 0.06f, 0.055f, 0.035f, 0f }, 16, Surface.Stem, White * 0.9f, 1f);
            for (int k = 0; k < 5; k++)
            {
                double a = Math.PI * 2 * k / 5;
                Bead(b, barrel + new V3((float)Math.Sin(a) * 0.022f, 0.118f, (float)Math.Cos(a) * 0.022f), new V3(0.011f, 0.01f, 0.011f), Surface.Leaf, new V3(0.95f, 0.75f, 0.15f), 0f, 0f, 4, 6);
            }
            // A prickly pear: flat pads growing out of each other.
            var pear = new V3(0.19f, 0f, -0.12f);
            var padTint = new V3(0.42f, 0.6f, 0.32f);
            Bead(b, pear + new V3(0f, 0.065f, 0f), new V3(0.05f, 0.065f, 0.014f), Surface.Leaf, padTint, 0f, 0f, 6, 10);
            Bead(b, pear + new V3(-0.035f, 0.16f, 0f), new V3(0.014f, 0.05f, 0.04f), Surface.Leaf, padTint * 1.08f, 0f, 0f, 6, 10);
            Bead(b, pear + new V3(0.04f, 0.15f, 0.01f), new V3(0.04f, 0.045f, 0.012f), Surface.Leaf, padTint * 0.95f, 0f, 0f, 6, 10);
            Bead(b, pear + new V3(0.06f, 0.205f, 0.01f), new V3(0.011f, 0.014f, 0.011f), Surface.Leaf, new V3(0.7f, 0.12f, 0.3f), 0f, 0f, 4, 6);
            // A few stones.
            for (int k = 0; k < 3; k++)
                RoughStone(b, new V3(-0.06f + k * 0.12f, 0.02f, 0.16f - k * 0.05f), new V3((float)Math.Cos(k), 0f, (float)Math.Sin(k)), new V3(0.03f, 0.02f, 0.022f), k + 3, new V3(0.7f, 0.6f, 0.5f));
            return b.Build();
        }

        /// <summary>One saguaro arm: out sideways from the trunk at <paramref name="y0"/>, then up to <paramref name="y1"/>.</summary>
        private static void Arm(ShapeBuilder b, V3 foot, float side, float y0, float reach, float y1, float r)
        {
            var from = foot + new V3(0f, y0, 0f);
            var elbow = foot + new V3(side * reach, y0 + 0.03f, 0f);
            var tip = foot + new V3(side * reach, y1, 0f);
            Rod(b, from, elbow, r * 0.95f, Surface.Stem, White, 1f, 12);
            Blob(b, elbow, r, 1f, Surface.Stem, White, 1f, 12);
            Rod(b, elbow, tip, r, Surface.Stem, White, 1f, 12);
            Blob(b, tip, r, 1f, Surface.Stem, White, 1f, 12);
            Bead(b, tip + new V3(0f, r * 0.95f, 0f), new V3(0.013f, 0.011f, 0.013f), Surface.Leaf, new V3(0.97f, 0.95f, 0.86f), 0f, 0f, 4, 6);
        }

        // ---- Tumbleweeds ----

        /// <summary>How big the rolling tumbleweed is (its radius) and the line it rolls along, at scale 1.</summary>
        public const float TumbleR = 0.09f;
        public const float TumbleZ = -0.12f;

        /// <summary>
        /// A strip of dry desert scrub: tufts of dry grass, a dead bush, a bleached skull on a rock and a
        /// tumbleweed caught in the bush. Another tumbleweed (see <see cref="TumbleweedBall"/>) rolls to
        /// and fro along the front, blown by the wind.
        /// </summary>
        public static MeshData Tumbleweeds(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f;
            // A low bank of sand along the back.
            Lathe(b, new V3(-hx * 0.45f, 0f, 0.12f), new[] { 0f, 0.02f, 0.03f }, new[] { 0.16f, 0.12f, 0f }, 14, Surface.Stone, White, 1f, 0f, true);
            Lathe(b, new V3(hx * 0.5f, 0f, 0.13f), new[] { 0f, 0.015f, 0.025f }, new[] { 0.13f, 0.1f, 0f }, 14, Surface.Stone, White, 1f, 0f, true);
            // Tufts of dry grass.
            for (int k = 0; k < 7; k++)
            {
                var at = new V3(-hx + 0.1f + k * (sx - 0.2f) / 6f, 0f, 0.06f + 0.1f * ((k * 7) % 3) / 2f);
                Tuft(b, at, 0.07f + 0.02f * (k % 3), k);
            }
            // A dead bush: a twisted snag of grey branches, with a tumbleweed caught against it.
            var snag = new V3(hx * 0.15f, 0f, 0.15f);
            var grey = new V3(0.62f, 0.58f, 0.52f);
            Rod(b, snag, snag + new V3(0.02f, 0.14f, 0f), 0.014f, Surface.Bark, grey, 0f, 6);
            Rod(b, snag + new V3(0.02f, 0.14f, 0f), snag + new V3(-0.08f, sy - 0.005f, -0.02f), 0.008f, Surface.Bark, grey, 0f, 5);
            Rod(b, snag + new V3(0.02f, 0.14f, 0f), snag + new V3(0.1f, sy - 0.04f, 0.03f), 0.008f, Surface.Bark, grey, 0f, 5);
            Rod(b, snag + new V3(0.01f, 0.08f, 0f), snag + new V3(0.09f, 0.16f, -0.03f), 0.006f, Surface.Bark, grey, 0f, 5);
            Rod(b, snag + new V3(-0.05f, 0.24f, -0.015f), snag + new V3(-0.1f, 0.27f, 0.03f), 0.005f, Surface.Bark, grey, 0f, 5);
            Tangle(b, snag + new V3(-0.09f, 0.07f, 0.02f), 0.07f, DryGrass * 0.9f);
            // A rock with a bleached longhorn skull on it.
            var rock = new V3(-hx + 0.16f, 0f, 0.14f);
            RoughStone(b, rock + new V3(0f, 0.035f, 0f), new V3(1f, 0f, 0.3f).Normalised, new V3(0.07f, 0.035f, 0.05f), 4, new V3(0.66f, 0.56f, 0.46f));
            var skull = rock + new V3(0f, 0.09f, -0.01f);
            Bead(b, skull, new V3(0.024f, 0.02f, 0.03f), Surface.Stone, Bleached, 0f, 0f);
            Bead(b, skull + new V3(0f, -0.008f, -0.03f), new V3(0.013f, 0.012f, 0.022f), Surface.Stone, Bleached, 0f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(b, skull + new V3(s * 0.02f, 0.01f, 0.005f), skull + new V3(s * 0.07f, 0.02f, 0f), 0.006f, Surface.Stone, Bleached * 0.95f, 0f, 5);
                Rod(b, skull + new V3(s * 0.07f, 0.02f, 0f), skull + new V3(s * 0.085f, 0.045f, -0.01f), 0.004f, Surface.Stone, Bleached * 0.95f, 0f, 5);
                Bead(b, skull + new V3(s * 0.01f, 0.004f, -0.024f), new V3(0.005f, 0.005f, 0.003f), Surface.Stone, Doorway, 0f, 0f, 3, 5);
            }
            return b.Build();
        }

        /// <summary>A tuft of dry grass blades fanning out from one spot.</summary>
        private static void Tuft(ShapeBuilder b, V3 at, float h, int seed)
        {
            for (int k = 0; k < 7; k++)
            {
                double a = Math.PI * 2 * k / 7 + seed;
                float lean = 0.3f + 0.15f * ((k + seed) % 3);
                var tip = at + new V3((float)Math.Sin(a) * h * lean, h * (0.75f + 0.08f * (k % 4)), (float)Math.Cos(a) * h * lean);
                Rod(b, at + new V3(0f, 0.004f, 0f), tip, 0.0035f, Surface.Fern, DryGrass * (0.9f + 0.04f * (k % 3)), 1f, 3);
            }
        }

        /// <summary>A tumbleweed: a loose ball of tangled dry twigs round <paramref name="centre"/>, made the same way every time.</summary>
        private static void Tangle(ShapeBuilder b, V3 centre, float r, V3 tint)
        {
            const int n = 22;
            var pts = new V3[n];
            double golden = Math.PI * (3 - Math.Sqrt(5));
            for (int k = 0; k < n; k++)
            {
                float y = 1f - 2f * (k + 0.5f) / n;
                float ring = (float)Math.Sqrt(1 - y * y);
                double a = golden * k;
                float rr = r * (0.82f + 0.18f * ((k * 5) % 4) / 3f);
                pts[k] = centre + new V3((float)Math.Cos(a) * ring, y, (float)Math.Sin(a) * ring) * rr;
            }
            for (int k = 0; k < n; k++)
                for (int step = 3; step <= 8; step += 5)
                {
                    var to = pts[(k + step) % n];
                    // Bow each twig outwards a little so the ball looks round, not faceted.
                    var mid = (pts[k] + to) * 0.5f;
                    var bowed = centre + (mid - centre).Normalised * (r * 0.9f);
                    Rod(b, pts[k], bowed, 0.0032f, Surface.Bark, tint, 0f, 3);
                    Rod(b, bowed, to, 0.0032f, Surface.Bark, tint, 0f, 3);
                }
        }

        /// <summary>The rolling tumbleweed, centred on the origin, <see cref="TumbleR"/> across.</summary>
        public static MeshData TumbleweedBall()
        {
            var b = new ShapeBuilder();
            Tangle(b, new V3(0f, 0f, 0f), TumbleR, DryGrass);
            return b.Build();
        }

        /// <summary>
        /// Where the rolling tumbleweed is after <paramref name="seconds"/>: blown one way and back again
        /// along the strip (<paramref name="sx"/> long at scale 1), bouncing a little as it goes, and
        /// turned (degrees about Z) as far as it has rolled.
        /// </summary>
        public static void TumbleweedRoll(double seconds, float sx, out float x, out float y, out float turn)
        {
            float run = sx * 0.5f - TumbleR - 0.02f;
            double phase = seconds * Math.PI * 2 / 14.0;
            x = run * (float)Math.Sin(phase);
            y = TumbleR + 0.03f * (float)Math.Abs(Math.Sin(seconds * 3.7));
            turn = (float)(-x / TumbleR * 180.0 / Math.PI);
        }

        // ---- Covered wagon ----

        /// <summary>The wagon's floor, at scale 1.</summary>
        public const float WagonFloor = 0.17f;

        /// <summary>
        /// A pioneer's covered wagon: a plank wagon bed on big spoked wheels, a white canvas bonnet over
        /// wooden bows, a driver's bench, a water barrel and a lantern hanging at the back. It points along
        /// X, tongue to the left. Frogs climb in at the back and ride in it; shy ones shelter inside.
        /// </summary>
        public static MeshData CoveredWagon(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hz = sz * 0.5f, bx0 = -0.3f, bx1 = 0.38f, bz = 0.17f;
            // The bed: a floor and plank sides.
            b.Box(new V3((bx0 + bx1) * 0.5f, WagonFloor - 0.01f, 0f), new V3(bx1 - bx0, 0.02f, bz * 2f), Surface.Planks, OldTimber, 0f, 0, 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3((bx0 + bx1) * 0.5f, WagonFloor + 0.045f, s * (bz + 0.008f)), new V3(bx1 - bx0, 0.11f, 0.016f), Surface.Planks, new V3(0.32f, 0.42f, 0.55f), 0f, 0, 0.03f);
                b.Box(new V3(bx0 + 0.008f + (s > 0 ? bx1 - bx0 - 0.016f : 0f), WagonFloor + 0.045f, 0f), new V3(0.016f, 0.11f, bz * 2f), Surface.Planks, new V3(0.32f, 0.42f, 0.55f), 0f, 2, 0.03f);
            }
            // The running gear: axles under the bed, and four spoked wheels, bigger at the back.
            float wz = hz - 0.03f;
            Wheel(b, new V3(0.24f, 0.14f, -wz), 0.14f);
            Wheel(b, new V3(0.24f, 0.14f, wz), 0.14f);
            Wheel(b, new V3(-0.2f, 0.11f, -wz), 0.11f);
            Wheel(b, new V3(-0.2f, 0.11f, wz), 0.11f);
            Rod(b, new V3(0.24f, 0.14f, -wz), new V3(0.24f, 0.14f, wz), 0.012f, Surface.Planks, DarkTimber, 0f, 6);
            Rod(b, new V3(-0.2f, 0.11f, -wz), new V3(-0.2f, 0.11f, wz), 0.012f, Surface.Planks, DarkTimber, 0f, 6);
            b.Box(new V3(0.02f, 0.135f, 0f), new V3(0.5f, 0.02f, 0.04f), Surface.Planks, DarkTimber, 0f, 0);
            // The tongue and the yoke at its end.
            Rod(b, new V3(-0.24f, 0.115f, 0f), new V3(-sx * 0.5f + 0.02f, 0.08f, 0f), 0.012f, Surface.Planks, DarkTimber, 0f, 6);
            Rod(b, new V3(-sx * 0.5f + 0.03f, 0.085f, -0.1f), new V3(-sx * 0.5f + 0.03f, 0.085f, 0.1f), 0.01f, Surface.Planks, DarkTimber, 0f, 6);
            // The driver's bench at the front, with a footboard.
            b.Box(new V3(bx0 + 0.04f, WagonFloor + 0.12f, 0f), new V3(0.08f, 0.015f, bz * 2f - 0.02f), Surface.Planks, OldTimber, 0f, 2);
            b.Box(new V3(bx0 - 0.03f, WagonFloor + 0.03f, 0f), new V3(0.06f, 0.012f, bz * 2f - 0.04f), Surface.Planks, OldTimber, 0f, 2);
            // The canvas bonnet over its bows, open at both ends, puffed between the bows.
            float y0 = WagonFloor + 0.09f, rise = sy - 0.02f - y0, cz = bz + 0.01f;
            float cx0 = bx0 + 0.05f, cx1 = bx1 + 0.02f;
            for (int inside = 0; inside <= 1; inside++)
            {
                b.BeginPiece();
                int first = b.Count;
                const int along = 13, round = 12;
                for (int i = 0; i < along; i++)
                {
                    float f = i / (float)(along - 1);
                    float x = cx0 + (cx1 - cx0) * f;
                    float puff = 1f + 0.035f * (float)Math.Abs(Math.Sin(f * Math.PI * 4));
                    // The ends flare out a little, as on a real bonnet.
                    float flare = 1f + 0.08f * (float)Math.Pow(Math.Abs(f * 2 - 1), 4);
                    for (int j = 0; j < round; j++)
                    {
                        double a = Math.PI * j / (round - 1);
                        float sh = inside == 1 ? 0.985f : 1f;
                        var p = new V3(x, y0 + rise * (float)Math.Sin(a) * puff * sh * Math.Min(flare, 1.04f), -cz * (float)Math.Cos(a) * puff * flare * sh);
                        var o = new V3(0f, (float)Math.Sin(a), -(float)Math.Cos(a));
                        b.Add(p, inside == 1 ? o * -1f : o, inside == 1 ? Canvas * 0.7f : Canvas, Surface.Plastic, x, j / (float)(round - 1), 0f, 1f);
                    }
                }
                b.Grid(first, along, round);
            }
            for (int k = 0; k < 4; k++)
            {
                float x = cx0 + (cx1 - cx0) * (0.08f + 0.84f * k / 3f);
                V3 prev = new V3(x, y0, -cz - 0.004f);
                for (int j = 1; j <= 8; j++)
                {
                    double a = Math.PI * j / 8;
                    var p = new V3(x, y0 + (rise + 0.005f) * (float)Math.Sin(a) * 1.035f, -(cz + 0.004f) * (float)Math.Cos(a) * 1.035f);
                    Rod(b, prev, p, 0.005f, Surface.Planks, DarkTimber, 0f, 4);
                    prev = p;
                }
            }
            // A water barrel lashed to the side and a lantern hanging at the back.
            Lathe(b, new V3(0.05f, WagonFloor - 0.02f, -bz - 0.05f), new[] { 0f, 0.03f, 0.07f, 0.1f }, new[] { 0.035f, 0.042f, 0.042f, 0.035f }, 12, Surface.Planks, OldTimber, 0f, 0f, true);
            b.Box(new V3(0.05f, WagonFloor - 0.025f, -bz - 0.03f), new V3(0.08f, 0.01f, 0.06f), Surface.Planks, DarkTimber, 0f, 0);
            Rod(b, new V3(bx1 + 0.01f, sy - 0.12f, 0.04f), new V3(bx1 + 0.04f, sy - 0.12f, 0.04f), 0.003f, Surface.Metal, Iron, 0f, 4);
            Bead(b, new V3(bx1 + 0.045f, sy - 0.16f, 0.04f), new V3(0.013f, 0.02f, 0.013f), Surface.Glow, new V3(1f, 0.8f, 0.5f), 0f, NightGlow + 1f);
            return b.Build();
        }

        /// <summary>A wooden wagon wheel facing along Z: an iron tyre, a felloe, spokes and a hub.</summary>
        private static void Wheel(ShapeBuilder b, V3 centre, float r)
        {
            var e1 = new V3(1f, 0f, 0f);
            var e2 = new V3(0f, 1f, 0f);
            Ring(b, centre, e1, e2, r - 0.008f, 0.008f, Surface.Metal, Iron, 0f);
            Ring(b, centre, e1, e2, r - 0.02f, 0.008f, Surface.Planks, OldTimber, 0f);
            for (int k = 0; k < 10; k++)
            {
                double a = Math.PI * 2 * k / 10;
                var d = new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
                Rod(b, centre + d * 0.02f, centre + d * (r - 0.024f), 0.0045f, Surface.Planks, OldTimber, 0f, 4);
            }
            Rod(b, centre + new V3(0f, 0f, -0.018f), centre + new V3(0f, 0f, 0.018f), 0.022f, Surface.Planks, DarkTimber, 0f, 10);
        }

        // ---- Mine entrance ----

        /// <summary>The top of the ore in the mine cart, at scale 1.</summary>
        public const float CartTop = 0.13f;
        /// <summary>Where the mine cart stands on its rails, at scale 1.</summary>
        public const float CartZ = -0.31f;

        /// <summary>
        /// A mine entrance dug into a rocky hill: a timber-framed tunnel mouth, rails running out of it
        /// with an ore cart on them, a lantern on a post that glows at night and a plank sign. Frogs hop
        /// into the cart and sit on the ore, or peek into the tunnel; shy ones shelter inside.
        /// </summary>
        public static MeshData MineEntrance(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.02f, hz = sz * 0.5f - 0.02f, face = -0.14f, peak = sy - 0.06f;
            // The hill: a height field that rises steeply behind the tunnel mouth.
            b.BeginPiece();
            int first = b.Count;
            const int cols = 21, rows = 13;
            float z0 = face - 0.04f;
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    float x = -hx + 2f * hx * i / (cols - 1), z = z0 + (hz - z0) * j / (rows - 1);
                    float h = HillY(x, z, hx, z0, hz, peak);
                    float dx = (HillY(x + 0.01f, z, hx, z0, hz, peak) - HillY(x - 0.01f, z, hx, z0, hz, peak)) / 0.02f;
                    float dz = (HillY(x, z + 0.01f, hx, z0, hz, peak) - HillY(x, z - 0.01f, hx, z0, hz, peak)) / 0.02f;
                    b.Add(new V3(x, h, z), new V3(-dx, 1f, -dz).Normalised, White, Surface.Stone, x, z, 0.2f, 1f);
                }
            b.Grid(first, rows, cols);
            // Boulders on the slopes and a rocky crown on top.
            for (int k = 0; k < 9; k++)
            {
                float x = -hx * 0.85f + hx * 1.7f * ((k * 5) % 9) / 8f, z = z0 + 0.1f + (hz - z0 - 0.15f) * ((k * 4) % 7) / 6f;
                if (Math.Abs(x) < 0.2f && z < 0.05f) continue; // keep the tunnel mouth clear
                float s = 0.03f + 0.012f * (k % 3);
                RoughStone(b, new V3(x, HillY(x, z, hx, z0, hz, peak) + s * 0.4f, z), new V3((float)Math.Cos(k * 1.3), 0f, (float)Math.Sin(k * 1.3)), new V3(s * 1.3f, s, s), k + 1, new V3(0.8f, 0.68f, 0.56f));
            }
            RoughStone(b, new V3(0.02f, peak + 0.03f, 0.14f), new V3(0.9f, 0f, 0.4f).Normalised, new V3(0.08f, 0.035f, 0.06f), 2, new V3(0.75f, 0.64f, 0.52f));
            // The tunnel: a dark hole into the hill, framed with timber.
            float th = 0.27f, tw = 0.12f;
            b.Box(new V3(0f, th * 0.5f, face + 0.09f), new V3(tw * 2f, th, 0.18f), Surface.Stone, Doorway, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(s * (tw + 0.018f), (th + 0.03f) * 0.5f, face - 0.005f), new V3(0.036f, th + 0.03f, 0.04f), Surface.Planks, DarkTimber, 0f, 1);
            b.Box(new V3(0f, th + 0.035f, face - 0.005f), new V3(tw * 2f + 0.1f, 0.04f, 0.045f), Surface.Planks, DarkTimber, 0f, 0);
            b.Box(new V3(0f, th + 0.1f, face - 0.03f), new V3(0.18f, 0.06f, 0.008f), Surface.Planks, OldTimber, 0f, 0, 0.02f);
            // Rails from deep in the tunnel out to the front, on sleepers.
            float rz0 = face + 0.15f, rz1 = -hz + 0.01f;
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(s * 0.045f, 0.022f, (rz0 + rz1) * 0.5f), new V3(0.008f, 0.012f, rz0 - rz1), Surface.Metal, Iron * 1.6f, 0f, 2);
            for (float z = rz1 + 0.02f; z < rz0; z += 0.055f)
                b.Box(new V3(0f, 0.008f, z), new V3(0.14f, 0.016f, 0.025f), Surface.Planks, DarkTimber, 0f, 0);
            // The ore cart: an iron tub on four little wheels, heaped with ore.
            var cart = new V3(0f, 0f, CartZ);
            b.Box(cart + new V3(0f, 0.05f, 0f), new V3(0.13f, 0.012f, 0.12f), Surface.Metal, Iron * 1.5f, 0f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(cart + new V3(s * 0.07f, 0.085f, 0f), new V3(0.01f, 0.07f, 0.13f), Surface.Metal, new V3(0.45f, 0.2f, 0.12f), 0f, 1);
                b.Box(cart + new V3(0f, 0.085f, s * 0.065f), new V3(0.14f, 0.07f, 0.01f), Surface.Metal, new V3(0.45f, 0.2f, 0.12f), 0f, 1);
                for (int t = -1; t <= 1; t += 2)
                    Rod(b, cart + new V3(s * 0.045f + s * 0.004f, 0.028f, t * 0.04f), cart + new V3(s * 0.045f - s * 0.008f, 0.028f, t * 0.04f), 0.024f, Surface.Metal, Iron, 0f, 10);
            }
            for (int k = 0; k < 5; k++)
            {
                double a = k * 1.9;
                RoughStone(b, cart + new V3((float)Math.Sin(a) * 0.03f, CartTop - 0.02f, (float)Math.Cos(a) * 0.03f), new V3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), new V3(0.025f, 0.012f, 0.02f), k, k == 2 ? Gold : new V3(0.4f, 0.37f, 0.34f));
            }
            // A lantern on a post beside the mouth.
            var post = new V3(-tw - 0.13f, 0f, face - 0.06f);
            Rod(b, post, post + new V3(0f, 0.3f, 0f), 0.012f, Surface.Planks, DarkTimber, 0f, 6);
            Rod(b, post + new V3(0f, 0.29f, 0f), post + new V3(0.05f, 0.29f, 0f), 0.006f, Surface.Planks, DarkTimber, 0f, 5);
            Bead(b, post + new V3(0.05f, 0.255f, 0f), new V3(0.014f, 0.02f, 0.014f), Surface.Glow, new V3(1f, 0.8f, 0.5f), 0f, NightGlow + 1f);
            // A pick leaning by the other post.
            var pick = new V3(tw + 0.08f, 0f, face - 0.04f);
            Rod(b, pick, pick + new V3(-0.02f, 0.17f, 0.03f), 0.006f, Surface.Planks, OldTimber, 0f, 5);
            Rod(b, pick + new V3(-0.06f, 0.16f, 0.03f), pick + new V3(0.02f, 0.18f, 0.03f), 0.006f, Surface.Metal, Iron * 2f, 0f, 5);
            return b.Build();
        }

        /// <summary>The height of the mine's hill: steep behind the tunnel mouth, falling away to the sides and back.</summary>
        private static float HillY(float x, float z, float hx, float z0, float hz, float peak)
        {
            float fx = Math.Abs(x) / hx;
            float across = fx >= 1f ? 0f : (float)Math.Pow(1f - fx * fx, 0.8);
            float front = Math.Min(1f, Math.Max(0f, (z - z0) / 0.12f));
            float fb = (z - 0.12f) / (hz - 0.12f);
            float back = z <= 0.12f ? 1f : Math.Max(0f, 1f - fb * fb);
            float bumps = 1f + 0.06f * (float)(Math.Sin(x * 23) * Math.Cos(z * 19));
            return Math.Max(0f, peak * (float)Math.Sqrt(front) * across * back * bumps);
        }

        // ---- Wind pump ----

        /// <summary>The wind pump's wheel: its hub, how far it sits in front of the tower, and its radius, at scale 1.</summary>
        public const float PumpHubY = 1.22f;
        public const float PumpHubZ = 0.02f;
        public const float PumpWheel = 0.22f;
        private const float PumpTowerZ = 0.14f;

        /// <summary>
        /// A ranch wind pump: a braced steel lattice tower with a tail vane on top, pumping water through a
        /// pipe into a round-ended trough at its foot. Its many-bladed wheel is a separate moving bit (see
        /// <see cref="PumpWheelBlades"/>) that the game spins. Thirsty frogs drink from the trough.
        /// </summary>
        public static MeshData WindPump(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hz = sz * 0.5f, top = PumpHubY - 0.08f, steel = 0.006f;
            var tz = PumpTowerZ;
            // Four legs leaning in to a small platform, with braces between them.
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Rod(b, new V3(i * 0.17f, 0.012f, tz + j * 0.17f), new V3(i * 0.035f, top, tz + j * 0.035f), 0.009f, Surface.Metal, White, 1f, 6);
            const int bays = 5;
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var t = new V3(-n.Z, 0f, n.X);
                for (int k = 0; k < bays; k++)
                {
                    float y0 = Math.Max(0.012f, top * k / bays), y1 = top * (k + 1) / bays;
                    float s0 = 0.17f - 0.135f * y0 / top, s1 = 0.17f - 0.135f * y1 / top;
                    var c = new V3(0f, 0f, tz);
                    Rod(b, c + n * s0 + t * s0 + new V3(0f, y0, 0f), c + n * s1 - t * s1 + new V3(0f, y1, 0f), steel, Surface.Metal, White, 1f, 4);
                    Rod(b, c + n * s1 + t * s1 + new V3(0f, y1, 0f), c + n * s1 - t * s1 + new V3(0f, y1, 0f), steel, Surface.Metal, White, 1f, 4);
                }
            }
            // The head: a gearbox, the wheel shaft out of its front and the tail vane out of its back.
            b.Box(new V3(0f, PumpHubY, tz), new V3(0.06f, 0.06f, 0.12f), Surface.Metal, White * 0.8f, 1f, 2);
            Rod(b, new V3(0f, top, tz), new V3(0f, PumpHubY - 0.03f, tz), 0.012f, Surface.Metal, White * 0.8f, 1f, 6);
            Rod(b, new V3(0f, PumpHubY, tz - 0.06f), new V3(0f, PumpHubY, PumpHubZ), 0.01f, Surface.Metal, Iron, 0f, 6);
            Rod(b, new V3(0f, PumpHubY, tz + 0.06f), new V3(0f, PumpHubY + 0.03f, hz - 0.12f), 0.006f, Surface.Metal, White * 0.8f, 1f, 5);
            b.Box(new V3(0f, PumpHubY + 0.06f, hz - 0.08f), new V3(0.006f, 0.2f, 0.1f), Surface.Metal, new V3(0.7f, 0.15f, 0.12f), 0f, 1);
            // The pump rod down the middle, a pump stand at the foot and a pipe over to the trough.
            Rod(b, new V3(0f, top, tz), new V3(0f, 0.18f, tz), 0.004f, Surface.Metal, Iron, 0f, 4);
            Lathe(b, new V3(0f, 0f, tz), new[] { 0f, 0.03f, 0.2f, 0.22f }, new[] { 0.035f, 0.025f, 0.02f, 0.025f }, 10, Surface.Metal, Iron * 1.4f, 0f, 0f, true);
            Rod(b, new V3(0f, 0.16f, tz - 0.02f), new V3(0f, 0.16f, -0.1f), 0.008f, Surface.Metal, Iron * 1.4f, 0f, 6);
            Rod(b, new V3(0f, 0.16f, -0.1f), new V3(0f, 0.12f, -0.13f), 0.008f, Surface.Metal, Iron * 1.4f, 0f, 6);
            // The trough: a long galvanised tank with round ends, full of water.
            float trZ = -hz + 0.16f, trX = 0.24f, trR = 0.12f;
            var tin = new V3(0.62f, 0.64f, 0.64f);
            var water = new V3(0.24f, 0.42f, 0.48f);
            for (int s = -1; s <= 1; s += 2)
            {
                Lathe(b, new V3(s * (trX - trR), 0f, trZ), new[] { 0f, 0.11f }, new[] { trR, trR }, 18, Surface.Metal, tin, 0f, 0f, true);
                Lathe(b, new V3(s * (trX - trR), 0.1f, trZ), new[] { 0f, 0f }, new[] { trR - 0.004f, 0f }, 18, Surface.Plastic, water, 0f);
            }
            b.Box(new V3(0f, 0.045f, trZ), new V3((trX - trR) * 2f, 0.09f, trR * 2f - 0.01f), Surface.Metal, tin, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(0f, 0.055f, trZ + s * (trR - 0.003f)), new V3((trX - trR) * 2f, 0.11f, 0.006f), Surface.Metal, tin, 0f, 1);
            b.Box(new V3(0f, 0.1f, trZ), new V3((trX - trR) * 2f + 0.01f, 0.004f, trR * 2f - 0.008f), Surface.Plastic, water, 0f, 0);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(0f, 0.11f, trZ + s * trR), new V3((trX - trR) * 2f, 0.012f, 0.012f), Surface.Metal, tin, 0f, 0);
            _ = sx; _ = sy;
            return b.Build();
        }

        /// <summary>
        /// The wind pump's wheel, centred on its hub at the origin and turning about Z: a ring of curved
        /// steel blades between an inner and an outer rim.
        /// </summary>
        public static MeshData PumpWheelBlades()
        {
            var b = new ShapeBuilder();
            var steel = new V3(0.72f, 0.72f, 0.7f);
            Ring(b, new V3(0f, 0f, 0f), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), PumpWheel - 0.006f, 0.006f, Surface.Metal, steel, 0f);
            Ring(b, new V3(0f, 0f, 0f), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), PumpWheel * 0.42f, 0.005f, Surface.Metal, steel, 0f);
            Blob(b, new V3(0f, 0f, -0.01f), 0.03f, 1f, Surface.Metal, Iron, 0f, 10);
            const int blades = 18;
            double tilt = 0.45;
            for (int k = 0; k < blades; k++)
            {
                double a = Math.PI * 2 * k / blades;
                var along = new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
                var side = new V3(-along.Y, along.X, 0f);
                var ay = (side * (float)Math.Cos(tilt) + new V3(0f, 0f, (float)Math.Sin(tilt))).Normalised;
                var az = V3.Cross(along, ay);
                b.Box(along * (PumpWheel * 0.7f), along, ay, az, new V3(PumpWheel * 0.29f, 0.024f, 0.0015f), Surface.Metal, steel * (k % 2 == 0 ? 1f : 0.9f), 0f, 0);
                if (k % 3 == 0) Rod(b, new V3(0f, 0f, -0.012f), along * (PumpWheel * 0.42f), 0.003f, Surface.Metal, steel, 0f, 4);
            }
            return b.Build();
        }

        /// <summary>How far the pump's wheel has turned (degrees) after <paramref name="seconds"/>: briskly, a turn every 4 seconds.</summary>
        public static float PumpTurn(double seconds) => (float)(seconds * 90.0 % 360.0);

        // ---- Log cabin ----

        /// <summary>The top of the woodpile by the cabin, at scale 1.</summary>
        public const float WoodpileTop = 0.17f;

        /// <summary>
        /// A homesteader's log cabin: walls of round logs notched at the corners, a plank roof, a stone
        /// chimney up one side, a porch with a rocking chair, windows that glow at night, and a woodpile
        /// and chopping block beside it. Frogs sit on the woodpile; shy ones shelter inside.
        /// </summary>
        public static MeshData LogCabin(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = 0.36f, front = -sz * 0.5f + 0.24f, back = sz * 0.5f - 0.06f, wall = 0.42f, ridge = 0.68f;
            float cz = (front + back) * 0.5f;
            const float r = 0.028f;
            var log = new V3(0.62f, 0.46f, 0.32f);
            // The log walls: courses along X (front and back) and along Z (sides), half a log apart,
            // with the ends sticking out past the corners.
            int courses = (int)(wall / (r * 2f));
            for (int k = 0; k < courses; k++)
            {
                float y = r + k * r * 2f;
                var tint = log * (0.92f + 0.05f * (k % 3));
                if (k % 2 == 0)
                {
                    Rod(b, new V3(-hx - 0.05f, y, front), new V3(hx + 0.05f, y, front), r, Surface.Bark, tint, 1f, 8);
                    Rod(b, new V3(-hx - 0.05f, y, back), new V3(hx + 0.05f, y, back), r, Surface.Bark, tint, 1f, 8);
                }
                else
                {
                    Rod(b, new V3(-hx, y, front - 0.05f), new V3(-hx, y, back + 0.05f), r, Surface.Bark, tint, 1f, 8);
                    Rod(b, new V3(hx, y, front - 0.05f), new V3(hx, y, back + 0.05f), r, Surface.Bark, tint, 1f, 8);
                }
            }
            // Solid walls behind the logs, so there are no gaps.
            b.Box(new V3(0f, wall * 0.5f, cz), new V3(hx * 2f - 0.02f, wall, back - front - 0.02f), Surface.Planks, log * 0.7f, 1f, 1);
            // The roof and its gable ends.
            Gable(b, hx + 0.07f, front - 0.06f, back + 0.06f, wall - 0.03f, ridge, Surface.Planks, DarkTimber * 1.2f, 0f, 0.03f);
            GableEnd(b, hx, front, wall - 0.01f, ridge - 0.03f, Surface.Planks, log * 0.85f, 1f, 0.03f);
            GableEnd(b, hx, back, wall - 0.01f, ridge - 0.03f, Surface.Planks, log * 0.85f, 1f, 0.03f);
            // The door and windows, which glow at night.
            Opening(b, new V3(0f, 0f, front - r - 0.004f), new V3(0f, 0f, -1f), 0.11f, 0.24f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(s * 0.2f, 0.19f, front - r - 0.002f), new V3(0.1f, 0.09f, 0.006f), Surface.Glow, new V3(1f, 0.78f, 0.45f), 0f, 1, NightGlow + 0.8f);
                b.Box(new V3(s * 0.2f, 0.19f, front - r - 0.007f), new V3(0.008f, 0.09f, 0.004f), Surface.Planks, DarkTimber, 0f, 1);
                b.Box(new V3(s * 0.2f, 0.19f, front - r - 0.007f), new V3(0.1f, 0.008f, 0.004f), Surface.Planks, DarkTimber, 0f, 1);
            }
            b.Box(new V3(-hx - r - 0.002f, 0.2f, cz), new V3(0.006f, 0.09f, 0.1f), Surface.Glow, new V3(1f, 0.78f, 0.45f), 0f, 1, NightGlow + 0.8f);
            // The stone chimney up the right side.
            float chx = hx + 0.07f;
            for (int k = 0; k < 9; k++)
            {
                float y = 0.05f + k * 0.085f, w = k < 5 ? 0.075f : 0.05f;
                RoughStone(b, new V3(chx - (k < 5 ? 0f : 0.015f), y, cz + 0.02f), new V3(1f, 0f, 0f), new V3(w, 0.045f, k < 5 ? 0.09f : 0.06f), k, new V3(0.6f, 0.57f, 0.53f));
            }
            // The porch: plank floor, posts and a lean-to roof, with a rocking chair.
            Porch(b, -hx - 0.03f, hx + 0.03f, front - r, 0.2f, 0.36f);
            var chair = new V3(0.22f, 0.05f, front - 0.12f);
            b.Box(chair + new V3(0f, 0.06f, 0f), new V3(0.07f, 0.01f, 0.07f), Surface.Planks, OldTimber, 0f, 0);
            b.Box(chair + new V3(0f, 0.12f, 0.035f), new V3(0.07f, 0.11f, 0.01f), Surface.Planks, OldTimber, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                Ring(b, chair + new V3(s * 0.032f, 0.06f, 0f), new V3(0f, 0f, 1f), new V3(0f, 1f, 0f), 0.06f, 0.004f, Surface.Planks, DarkTimber, 0f);
                Rod(b, chair + new V3(s * 0.032f, 0.012f, 0f), chair + new V3(s * 0.032f, 0.06f, 0f), 0.004f, Surface.Planks, DarkTimber, 0f, 4);
            }
            // The woodpile against the left wall and a chopping block with an axe in it.
            float px = -hx - 0.1f;
            for (int layer = 0; layer < 3; layer++)
                for (int k = 0; k < 2; k++)
                {
                    float x = px - 0.03f + k * 0.06f + (layer % 2) * 0.01f, y = 0.025f + layer * 0.05f;
                    Rod(b, new V3(x, y, front + 0.04f), new V3(x, y, back - 0.12f), 0.026f, Surface.Bark, log * 0.95f, 1f, 7);
                }
            var block = new V3(-hx - 0.04f, 0f, front - 0.18f);
            Lathe(b, block, new[] { 0f, 0.07f }, new[] { 0.045f, 0.045f }, 12, Surface.Bark, log, 1f);
            Lathe(b, block + new V3(0f, 0.07f, 0f), new[] { 0f, 0f }, new[] { 0.045f, 0f }, 12, Surface.CutWood, log, 1f);
            Rod(b, block + new V3(0.01f, 0.07f, 0f), block + new V3(0.06f, 0.14f, -0.02f), 0.005f, Surface.Planks, OldTimber, 0f, 5);
            b.Box(block + new V3(0.005f, 0.075f, 0f), new V3(0.03f, 0.022f, 0.004f), Surface.Metal, Iron * 2f, 0f, 1);
            _ = sx; _ = sy;
            return b.Build();
        }

        // ---- Campfire ----

        /// <summary>The top of the log seats by the campfire, at scale 1.</summary>
        public const float CampSeat = 0.11f;

        /// <summary>
        /// A campfire in a ring of stones: crossed logs, flames that always flicker, embers that glow red
        /// at night, a cooking pot hanging from a tripod, and two logs to sit on. It lights the ground at
        /// night, warms the ground round it, and frogs sit on the logs by the fire.
        /// </summary>
        public static MeshData Campfire(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f;
            var log = new V3(0.55f, 0.4f, 0.28f);
            // A ring of stones.
            for (int k = 0; k < 11; k++)
            {
                double a = Math.PI * 2 * k / 11;
                var n = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                RoughStone(b, n * 0.12f + new V3(0f, 0.022f, 0f), new V3(-n.Z, 0f, n.X), new V3(0.03f, 0.022f, 0.024f), k, new V3(0.58f, 0.56f, 0.53f));
            }
            // Ashes, then the logs leaning together in a little cone, and the embers.
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, 0.008f, 0.012f }, new[] { 0.1f, 0.09f, 0f }, 14, Surface.Stone, new V3(0.2f, 0.19f, 0.18f), 0f, 0f, true);
            for (int k = 0; k < 5; k++)
            {
                double a = Math.PI * 2 * k / 5 + 0.3;
                var n = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                Rod(b, n * 0.085f + new V3(0f, 0.014f, 0f), n * 0.012f + new V3(0f, 0.1f, 0f), 0.014f, Surface.Bark, log * 0.6f, 0f, 6);
            }
            for (int k = 0; k < 6; k++)
            {
                double a = Math.PI * 2 * k / 6;
                Bead(b, new V3((float)Math.Sin(a) * 0.05f, 0.014f, (float)Math.Cos(a) * 0.05f), new V3(0.018f, 0.008f, 0.018f), Surface.Glow, new V3(1f, 0.3f, 0.08f), 0f, NightGlow + 1.5f, 4, 6);
            }
            // The flames: tongues of fire, always lit.
            var flame = new V3(1f, 0.55f, 0.15f);
            Lathe(b, new V3(0f, 0.012f, 0f), new[] { 0f, 0.04f, 0.09f, 0.15f }, new[] { 0.05f, 0.045f, 0.022f, 0f }, 10, Surface.Glow, flame, 0f, 1.1f);
            for (int k = 0; k < 4; k++)
            {
                double a = Math.PI * 0.5 * k + 0.7;
                var at = new V3((float)Math.Sin(a) * 0.035f, 0.012f, (float)Math.Cos(a) * 0.035f);
                Lathe(b, at, new[] { 0f, 0.03f, 0.1f - 0.012f * k }, new[] { 0.022f, 0.018f, 0f }, 8, Surface.Glow, new V3(1f, 0.78f, 0.25f), 0f, 1.3f);
            }
            // The tripod and the pot hanging over the fire.
            for (int k = 0; k < 3; k++)
            {
                double a = Math.PI * 2 * k / 3 + 0.5;
                var n = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                Rod(b, n * 0.17f + new V3(0f, 0.004f, 0f), new V3(0f, sy - 0.012f, 0f) + n * 0.008f, 0.007f, Surface.Bark, log * 0.8f, 0f, 5);
            }
            Rod(b, new V3(0f, sy - 0.015f, 0f), new V3(0f, 0.24f, 0f), 0.0025f, Surface.Metal, Iron, 0f, 4);
            Lathe(b, new V3(0f, 0.17f, 0f), new[] { 0f, 0.012f, 0.045f, 0.06f, 0.064f }, new[] { 0.02f, 0.04f, 0.045f, 0.04f, 0.043f }, 14, Surface.Metal, Iron, 0f, 0f, true);
            Ring(b, new V3(0f, 0.235f, 0f), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), 0.04f, 0.0025f, Surface.Metal, Iron, 0f);
            // Two logs to sit on, at the front and the right, with their cut ends showing.
            Seat(b, new V3(0f, 0f, -hz + 0.1f), new V3(1f, 0f, 0f), 0.2f, log);
            Seat(b, new V3(hx - 0.1f, 0f, 0.02f), new V3(0f, 0f, 1f), 0.18f, log);
            return b.Build();
        }

        /// <summary>A log lying on the ground along <paramref name="along"/>, its top at <see cref="CampSeat"/>.</summary>
        private static void Seat(ShapeBuilder b, V3 centre, V3 along, float half, V3 tint)
        {
            float r = CampSeat * 0.5f;
            var c = centre + new V3(0f, r, 0f);
            Rod(b, c - along * half, c + along * half, r, Surface.Bark, tint, 1f, 12);
        }
    }
}
