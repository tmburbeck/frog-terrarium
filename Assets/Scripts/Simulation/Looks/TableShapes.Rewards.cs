using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The Mastery reward tables (5 to 10), one per school, unlocked by that school's keystone.
    /// Built like the other tables: in metres, the top at y = 0, the floor at -h, the front at -z.
    /// </summary>
    public static partial class TableShapes
    {
        private static void Cylinder(ShapeBuilder b, V3 from, V3 to, float radius, Surface surface, V3 tint, float paint, int segs = 16)
        {
            NatureShapes.Tube(b, new List<V3> { from, to }, new List<float> { radius, radius }, segs, 0, 0f, 0f, true, true,
                surface, tint, 0f, surface, paint);
        }

        private static void Ellipsoid(ShapeBuilder b, V3 centre, V3 radii, Surface surface, V3 tint, float paint, float extraW = 0f, int rows = 10, int cols = 16)
        {
            NatureShapes.Ball(b, rows, cols, u => centre + new V3(u.X * radii.X, u.Y * radii.Y, u.Z * radii.Z), surface, extraW, 0);
            b.TintLast((rows + 1) * (cols + 1), tint, paint);
        }

        /// <summary>Centres along x of pieces spread evenly along a table top of half length <paramref name="x"/>, one for every <paramref name="every"/> metres (at least one).</summary>
        private static List<float> Spread(float x, float every)
        {
            int n = Math.Max(1, (int)(x * 2f / every));
            var at = new List<float>();
            for (int i = 0; i < n; i++) at.Add(-x + x * 2f * (i + 0.5f) / n);
            return at;
        }

        /// <summary>Showroom: a marble plinth with a cornice, pilasters, a stepped base and a brass plaque.</summary>
        private static void Plinth(ShapeBuilder b, float x, float z, float h)
        {
            var brass = new V3(0.8f, 0.62f, 0.3f);
            // The cornice: a thick slab and a narrower moulding under it.
            b.Box(new V3(0f, -0.025f, 0f), new V3(x * 2f, 0.05f, z * 2f), Surface.Stone, White, 1f, 2, 0.05f);
            b.Box(new V3(0f, -0.065f, 0f), new V3(x * 2f - 0.05f, 0.03f, z * 2f - 0.05f), Surface.Stone, new V3(0.95f, 0.95f, 0.95f), 1f, 2, 0.05f);
            // The body, set in, and the stepped base.
            float bx = x - 0.07f, bz = z - 0.07f, top = -0.08f, bottom = -h + 0.13f;
            b.Box(new V3(0f, (top + bottom) * 0.5f, 0f), new V3(bx * 2f, top - bottom, bz * 2f), Surface.Stone, White, 1f, 2, 0.05f);
            b.Box(new V3(0f, -h + 0.095f, 0f), new V3(x * 2f - 0.06f, 0.07f, z * 2f - 0.06f), Surface.Stone, new V3(0.93f, 0.93f, 0.93f), 1f, 2, 0.05f);
            b.Box(new V3(0f, -h + 0.03f, 0f), new V3(x * 2f, 0.06f, z * 2f), Surface.Stone, new V3(0.88f, 0.88f, 0.88f), 1f, 2, 0.05f);
            // Pilasters: flat columns standing out a little from the front and back.
            foreach (float px in LegXs(bx, 0.06f))
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(px, (top + bottom) * 0.5f, s * (bz + 0.012f)), new V3(0.08f, top - bottom, 0.024f), Surface.Stone, new V3(1.04f, 1.04f, 1.04f), 1f, 1, 0.05f);
            // The brass plaque on the front, with three dark lines of "writing".
            float py = (top + bottom) * 0.5f + 0.08f;
            b.Box(new V3(0f, py, -bz - 0.006f), new V3(0.32f, 0.12f, 0.012f), Surface.Metal, brass, 0f, 0);
            for (int k = 0; k < 3; k++)
                b.Box(new V3(0f, py + 0.03f - k * 0.03f, -bz - 0.013f), new V3(k == 0 ? 0.22f : 0.16f, 0.008f, 0.004f), Surface.Plastic, new V3(0.25f, 0.18f, 0.1f), 0f, 0);
        }

        /// <summary>Breeder's Lab: a black epoxy top on steel drawer pedestals, with glowing test tubes in a rack below.</summary>
        private static void LabBench(ShapeBuilder b, float x, float z, float h)
        {
            var black = new V3(0.07f, 0.07f, 0.08f);
            var steel = new V3(0.8f, 0.81f, 0.84f);
            b.Box(new V3(0f, -0.0175f, 0f), new V3(x * 2f, 0.035f, z * 2f), Surface.Plastic, black, 0f, 0);
            float bz = z - 0.03f, top = -0.035f, kick = 0.06f;
            const float pedW = 0.38f;
            var xs = LegXs(x - 0.02f, pedW * 0.5f);
            foreach (float px in xs)
            {
                // A pedestal: a steel box with three drawers and a dark kick plate.
                float pTop = top, pBottom = -h + kick, pH = pTop - pBottom;
                b.Box(new V3(px, (pTop + pBottom) * 0.5f, 0f), new V3(pedW, pH, bz * 2f), Surface.Metal, White, 1f, 1);
                b.Box(new V3(px, -h + kick * 0.5f, 0.01f), new V3(pedW - 0.03f, kick, bz * 2f - 0.04f), Surface.Plastic, black, 0f, 0);
                float dh = (pH - 0.04f) / 3f;
                for (int k = 0; k < 3; k++)
                {
                    float dy = pTop - 0.02f - dh * (k + 0.5f);
                    b.Box(new V3(px, dy, -bz - 0.008f), new V3(pedW - 0.03f, dh - 0.012f, 0.016f), Surface.Metal, new V3(1.06f, 1.06f, 1.06f), 1f, 0);
                    b.Box(new V3(px, dy + dh * 0.25f, -bz - 0.024f), new V3(0.14f, 0.012f, 0.016f), Surface.Metal, steel, 0f, 0);
                }
            }
            // Between the pedestals: a steel rail under the top, and a shelf low down with a rack of glowing tubes.
            var tubeColours = new[] { new V3(0.35f, 1f, 0.45f), new V3(0.3f, 0.75f, 1f), new V3(1f, 0.4f, 0.8f), new V3(1f, 0.85f, 0.3f) };
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float x0 = xs[i] + pedW * 0.5f, x1 = xs[i + 1] - pedW * 0.5f, cx = (x0 + x1) * 0.5f, w = x1 - x0;
                if (w < 0.1f) continue;
                b.Box(new V3(cx, top - 0.03f, bz - 0.02f), new V3(w, 0.06f, 0.02f), Surface.Metal, White, 1f, 0);
                float shelfY = -h + 0.14f;
                b.Box(new V3(cx, shelfY, 0.05f), new V3(w, 0.02f, bz * 2f - 0.1f), Surface.Metal, White, 1f, 0);
                // The rack: a little steel frame with tubes standing in it.
                int n = Math.Max(3, (int)(w / 0.06f) - 2);
                float rackW = n * 0.05f;
                b.Box(new V3(cx, shelfY + 0.06f, -0.05f), new V3(rackW + 0.04f, 0.012f, 0.06f), Surface.Metal, steel, 0f, 0);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(cx + s * (rackW * 0.5f + 0.02f), shelfY + 0.04f, -0.05f), new V3(0.012f, 0.06f, 0.06f), Surface.Metal, steel, 0f, 0);
                for (int k = 0; k < n; k++)
                {
                    float tx = cx - rackW * 0.5f + 0.025f + k * 0.05f;
                    var c = tubeColours[(k + i) % tubeColours.Length];
                    Cylinder(b, new V3(tx, shelfY + 0.012f, -0.05f), new V3(tx, shelfY + 0.012f + 0.06f + 0.03f * NatureShapes.Hash(811, k, i), -0.05f), 0.011f, Surface.Glow, c, 0f, 10);
                    Cylinder(b, new V3(tx, shelfY + 0.1f, -0.05f), new V3(tx, shelfY + 0.13f, -0.05f), 0.012f, Surface.Plastic, new V3(0.85f, 0.9f, 0.95f), 0f, 10);
                }
            }
        }

        /// <summary>Wild Habitat: a thick slab on mossy old tree stumps, roots spreading over the floor.</summary>
        private static void Stumps(ShapeBuilder b, float x, float z, float h)
        {
            var bark = new V3(0.55f, 0.56f, 0.62f);
            b.Box(new V3(0f, -0.035f, 0f), new V3(x * 2f, 0.07f, z * 2f), Surface.Planks, White, 1f, 0, 0f);
            float radius = Math.Min(z - 0.08f, 0.24f);
            // One big stump under a small tank, and another for about every 1.1 m of a longer one.
            var at = Spread(x, 1.1f);
            int seed = 6100;
            foreach (float px in at)
            {
                seed += 31;
                var line = new List<V3>();
                var rad = new List<float>();
                const int rows = 7;
                for (int i = 0; i <= rows; i++)
                {
                    float t = (float)i / rows;
                    line.Add(new V3(px + 0.015f * (float)Math.Sin(t * 3f + seed), -h + (h - 0.07f) * t, 0f));
                    rad.Add(radius * (1f + 0.3f * (1f - t) * (1f - t) * (1f - t)));
                }
                NatureShapes.Tube(b, line, rad, 16, seed, 0.18f, 0.55f, false, true, Surface.Bark, bark, 0f, Surface.CutWood, 1f);
                // Roots: five tapering tubes curving out and down into the floor.
                for (int r = 0; r < 5; r++)
                {
                    double a = Math.PI * 2 * (r + 0.3f * NatureShapes.Hash(seed, r, 1)) / 5;
                    var dir = new V3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                    float reach = Math.Min(0.14f, z - radius * 1.35f - 0.04f);
                    var root = new List<V3>
                    {
                        new V3(px, -h + 0.12f, 0f) + dir * (radius * 0.8f),
                        new V3(px, -h + 0.05f, 0f) + dir * (radius + reach * 0.5f),
                        new V3(px, -h + 0.005f, 0f) + dir * (radius + reach),
                    };
                    NatureShapes.Tube(b, root, new List<float> { 0.05f, 0.032f, 0.012f }, 8, seed + r, 0.15f, 0.3f, false, false, Surface.Bark, bark, 0f, Surface.CutWood, 1f);
                }
            }
        }

        /// <summary>Funhouse: an arcade cabinet with glowing trim, joysticks, buttons and coin doors.</summary>
        private static void Arcade(ShapeBuilder b, float x, float z, float h)
        {
            var black = new V3(0.06f, 0.06f, 0.07f);
            var trim = new V3(1f, 0.3f, 0.75f);
            // A black top with a glowing pink edge strip along the front.
            b.Box(new V3(0f, -0.015f, 0f), new V3(x * 2f, 0.03f, z * 2f), Surface.Plastic, black, 0f, 0);
            b.Box(new V3(0f, -0.015f, -z - 0.004f), new V3(x * 2f, 0.03f, 0.008f), Surface.Glow, trim, 0f, 0);
            // The cabinet body, set back to leave room for the control panel.
            float bx = x - 0.02f, back = z - 0.02f, front = -(z - 0.14f);
            float top = -0.03f, bottom = -h + 0.07f;
            b.Box(new V3(0f, (top + bottom) * 0.5f, (back + front) * 0.5f), new V3(bx * 2f, top - bottom, back - front), Surface.Plastic, White, 1f, 1);
            b.Box(new V3(0f, -h + 0.035f, (back + front) * 0.5f), new V3(bx * 2f - 0.02f, 0.07f, back - front - 0.02f), Surface.Metal, new V3(0.2f, 0.2f, 0.22f), 0f, 0);
            // Stripes along the front and down each end.
            b.Box(new V3(0f, top - 0.06f, front - 0.003f), new V3(bx * 2f, 0.025f, 0.006f), Surface.Plastic, new V3(0.2f, 0.85f, 0.95f), 0f, 0);
            b.Box(new V3(0f, top - 0.095f, front - 0.003f), new V3(bx * 2f, 0.015f, 0.006f), Surface.Plastic, new V3(1f, 0.85f, 0.2f), 0f, 0);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(s * (bx + 0.003f), (top + bottom) * 0.5f, (back + front) * 0.5f), new V3(0.006f, (top - bottom) * 0.8f, 0.05f), Surface.Glow, trim, 0f, 1);
            // The control panel: a ledge sticking out the front, one player station per 60 cm.
            float panelY = top - 0.2f, panelZ = (front + -z + 0.01f) * 0.5f, panelD = front - (-z + 0.01f);
            b.Box(new V3(0f, panelY, panelZ), new V3(bx * 2f - 0.04f, 0.05f, panelD), Surface.Plastic, black, 0f, 0);
            int players = Math.Max(1, (int)(bx * 2f / 0.6f));
            var buttons = new[] { new V3(1f, 0.25f, 0.25f), new V3(0.3f, 0.9f, 0.35f), new V3(0.3f, 0.6f, 1f), new V3(1f, 0.9f, 0.25f) };
            for (int p = 0; p < players; p++)
            {
                float cx = -bx + bx * 2f * (p + 0.5f) / players;
                float pTop = panelY + 0.025f;
                // The joystick: a steel stick with a red ball.
                Cylinder(b, new V3(cx - 0.08f, pTop, panelZ), new V3(cx - 0.08f, pTop + 0.07f, panelZ), 0.006f, Surface.Metal, new V3(0.75f, 0.75f, 0.78f), 0f, 8);
                Ellipsoid(b, new V3(cx - 0.08f, pTop + 0.08f, panelZ), new V3(0.018f, 0.018f, 0.018f), Surface.Plastic, new V3(0.85f, 0.1f, 0.1f), 0f, 0f, 6, 10);
                for (int k = 0; k < 4; k++)
                {
                    float bxk = cx + 0.01f + k * 0.035f;
                    Cylinder(b, new V3(bxk, pTop, panelZ), new V3(bxk, pTop + 0.008f, panelZ), 0.012f, Surface.Glow, buttons[k], 0f, 12);
                }
                // A coin door below, with two glowing coin slots.
                float doorY = bottom + 0.2f;
                b.Box(new V3(cx, doorY, front - 0.006f), new V3(0.2f, 0.22f, 0.012f), Surface.Metal, new V3(0.15f, 0.15f, 0.17f), 0f, 0);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(cx + s * 0.045f, doorY + 0.05f, front - 0.013f), new V3(0.035f, 0.05f, 0.004f), Surface.Glow, new V3(1f, 0.55f, 0.15f), 0f, 0);
            }
        }

        /// <summary>Clockwork: a brass top on an iron frame, with big meshing gears on the front and back.</summary>
        private static void GearStand(ShapeBuilder b, float x, float z, float h)
        {
            var iron = new V3(0.16f, 0.16f, 0.18f);
            const float leg = 0.05f, inset = 0.05f;
            b.Box(new V3(0f, -0.0125f, 0f), new V3(x * 2f, 0.025f, z * 2f), Surface.Metal, White, 1f, 0);
            float lx = x - inset, lz = z - inset;
            var xs = LegXs(x, inset + leg * 0.5f);
            foreach (float px in xs)
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(px, -0.025f - (h - 0.025f) * 0.5f, s * lz), new V3(leg, h - 0.025f, leg), Surface.Metal, iron, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(0f, -0.05f, s * lz), new V3(lx * 2f, 0.05f, 0.03f), Surface.Metal, iron, 0f, 0);
                b.Box(new V3(0f, -h + 0.1f, s * lz), new V3(lx * 2f, 0.04f, 0.03f), Surface.Metal, iron, 0f, 0);
                b.Box(new V3(s * lx, -h + 0.1f, 0f), new V3(0.03f, 0.04f, lz * 2f), Surface.Metal, iron, 0f, 2);
            }
            // The gears: alternating big and small along each side, touching as if they mesh.
            for (int side = -1; side <= 1; side += 2)
            {
                float gz = side * (lz + leg * 0.5f - 0.005f);
                float midY = (-0.075f + -h + 0.12f) * 0.5f;
                float cx = -lx + 0.05f;
                int k = 0;
                while (true)
                {
                    float r = k % 2 == 0 ? Math.Min(0.15f, (h - 0.25f) * 0.25f) : 0.09f;
                    if (cx + r * 2f > lx - 0.03f) break;
                    float gx = cx + r;
                    float gy = midY + (k % 2 == 0 ? 0.04f : -0.06f);
                    Gear(b, new V3(gx, gy, gz), r, side, k * 0.3f, k % 3 == 1 ? new V3(0.85f, 0.85f, 0.88f) : White, k % 3 == 1 ? 0f : 1f);
                    cx = gx + r + 0.01f;
                    k++;
                }
            }
        }

        /// <summary>A gear facing out along z (<paramref name="side"/> -1 front, +1 back): a disc, teeth, a hub and holes.</summary>
        private static void Gear(ShapeBuilder b, V3 centre, float radius, int side, float phase, V3 tint, float paint)
        {
            var dz = new V3(0f, 0f, side * 0.012f);
            Cylinder(b, centre - dz, centre + dz, radius, Surface.Metal, tint, paint, 28);
            int teeth = Math.Max(8, (int)(radius * 2f * Math.PI / 0.035f));
            for (int t = 0; t < teeth; t++)
            {
                double a = phase + Math.PI * 2 * t / teeth;
                var r = new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
                var tan = new V3(-(float)Math.Sin(a), (float)Math.Cos(a), 0f);
                b.Box(centre + r * (radius + 0.011f), r, tan, new V3(0f, 0f, 1f), new V3(0.012f, 0.009f, 0.011f), Surface.Metal, tint, paint, 0);
            }
            // A dark hub, and darker "holes" between the spokes.
            Cylinder(b, centre + dz * 0.5f, centre + dz * 2.2f, radius * 0.22f, Surface.Metal, new V3(0.2f, 0.2f, 0.22f), 0f, 16);
            for (int k = 0; k < 4; k++)
            {
                double a = phase + Math.PI * 0.5 * k + Math.PI * 0.25;
                var at = centre + new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f) * (radius * 0.58f) + dz * 1.05f;
                Cylinder(b, at - dz * 0.1f, at, radius * 0.2f, Surface.Metal, new V3(0.08f, 0.08f, 0.09f), 0f, 14);
            }
        }

        /// <summary>Chaos: crouching stone frogs holding the slab up on their backs, with glowing eyes.</summary>
        private static void FrogStatues(ShapeBuilder b, float x, float z, float h)
        {
            const float lichen = 0.35f;
            b.Box(new V3(0f, -0.025f, 0f), new V3(x * 2f, 0.05f, z * 2f), Surface.Stone, White, 1f, 2, lichen);
            float rz = Math.Min(0.26f, z - 0.2f), rx = Math.Min(0.2f, rz * 0.9f);
            float ry = (h - 0.17f) * 0.5f, cy = -0.05f - ry;
            // Two frogs under a standard tank, and another for about every 62 cm of a longer one.
            var at = Spread(x, 0.62f);
            var glow = new V3(1f, 0.35f, 0.12f);
            foreach (float px in at)
            {
                // A low stone base.
                b.Box(new V3(px, -h + 0.03f, 0f), new V3(rx * 2f + 0.16f, 0.06f, Math.Min(z * 2f - 0.02f, rz * 2f + 0.3f)), Surface.Stone, new V3(0.85f, 0.85f, 0.85f), 1f, 2, lichen);
                float baseTop = -h + 0.06f;
                // The body: a tall, crouched egg shape with the slab resting on its back.
                Ellipsoid(b, new V3(px, cy, 0.02f), new V3(rx, ry, rz), Surface.Stone, White, 1f, lichen, 12, 18);
                // Haunches: the folded back legs bulging at the sides, and big flat feet.
                for (int s = -1; s <= 1; s += 2)
                {
                    Ellipsoid(b, new V3(px + s * rx * 0.85f, baseTop + ry * 0.55f, rz * 0.25f), new V3(rx * 0.45f, ry * 0.55f, rz * 0.65f), Surface.Stone, new V3(0.95f, 0.95f, 0.95f), 1f, lichen);
                    Ellipsoid(b, new V3(px + s * rx * 1.05f, baseTop + 0.02f, -rz * 0.3f), new V3(0.07f, 0.025f, 0.11f), Surface.Stone, new V3(0.92f, 0.92f, 0.92f), 1f, lichen, 6, 10);
                    // Front legs: straight down from the chest to the base, with little feet.
                    var shoulder = new V3(px + s * rx * 0.55f, cy - ry * 0.45f, -rz * 0.7f);
                    var foot = new V3(px + s * rx * 0.6f, baseTop + 0.02f, -rz * 0.95f);
                    NatureShapes.Tube(b, new List<V3> { shoulder, foot }, new List<float> { 0.05f, 0.035f }, 10, 0, 0f, 0f, false, false, Surface.Stone, White, 0f, Surface.Stone, 1f, lichen);
                    Ellipsoid(b, foot + new V3(0f, 0f, -0.03f), new V3(0.05f, 0.02f, 0.06f), Surface.Stone, White, 1f, lichen, 6, 10);
                }
                // The head, poking forward below the slab, with bulging eyes that glow.
                var head = new V3(px, -0.05f - ry * 0.45f, -rz - 0.04f);
                Ellipsoid(b, head, new V3(rx * 0.8f, ry * 0.3f, 0.13f), Surface.Stone, White, 1f, lichen);
                for (int s = -1; s <= 1; s += 2)
                {
                    var eye = head + new V3(s * rx * 0.48f, ry * 0.24f, 0.02f);
                    Ellipsoid(b, eye, new V3(0.045f, 0.045f, 0.045f), Surface.Stone, White, 1f, lichen, 8, 12);
                    Ellipsoid(b, eye + new V3(0f, 0f, -0.035f), new V3(0.02f, 0.024f, 0.014f), Surface.Glow, glow, 0f, 0f, 6, 10);
                }
                // A wide stone smile.
                b.Box(head + new V3(0f, -ry * 0.08f, -0.125f), new V3(rx * 1.0f, 0.008f, 0.01f), Surface.Plastic, new V3(0.15f, 0.15f, 0.14f), 0f, 0);
            }
        }
    }
}
