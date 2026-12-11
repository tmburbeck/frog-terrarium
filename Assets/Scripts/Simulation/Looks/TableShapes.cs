using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The table the tank stands on (see <see cref="TankLooks.Tables"/>):
    ///   0 Basic table: a plank top, a rail under it, square legs and low rails near the floor;
    ///   1 Aquarium cabinet: a closed cabinet with doors and steel handles along the front, a dark
    ///     base and a little blue filter light;
    ///   2 Rustic log table: thick rough planks on legs cut from whole logs, with log braces.
    /// Bigger tanks get longer tables: the basic and log tables add legs, and the cabinet adds doors.
    ///
    /// The shape is built in real metres (so wood grain and bark come out the right size) and
    /// drawn <see cref="UnitsPerMetre"/> times bigger. In the shape's own space the top of the table
    /// is at y = 0 (where the tank stands), the floor is below it, and the front of the tank faces -z.
    /// Drawing only: nothing here changes the simulation.
    /// </summary>
    public static class TableShapes
    {
        /// <summary>The tank is about 20 units wide and 0.9 m in real life, so a metre is about 22 units.</summary>
        public const float UnitsPerMetre = 22f;
        /// <summary>How far the table top reaches past the glass on the left and right, and front and back, in units.</summary>
        public const float OverhangX = 4.5f, OverhangZ = 3.5f;

        /// <summary>Half the table top's width and depth in units, for a tank whose glass is <paramref name="glassX"/> by <paramref name="glassZ"/> (half sizes).</summary>
        public static void TopHalf(float glassX, float glassZ, out float halfX, out float halfZ)
        {
            halfX = glassX + OverhangX;
            halfZ = glassZ + OverhangZ;
        }

        /// <summary>How many legs stand along each long side of a table this long (in metres): two, plus one more every 1.75 m.</summary>
        public static int LegsAlong(float lengthMetres) => 2 + Math.Max(0, (int)Math.Floor(lengthMetres / 1.75f));

        /// <summary>How many doors the cabinet has along its front: one for about every 40 cm, and always an even number.</summary>
        public static int Doors(float lengthMetres)
        {
            int n = Math.Max(2, (int)Math.Round(lengthMetres / 0.4f));
            return n % 2 == 0 ? n : n + 1;
        }

        /// <summary>The colour the shape's paintable parts take (sRGB, 0 to 1): the wood.</summary>
        public static V3 BaseColour(int table)
        {
            switch (table)
            {
                case 1: return new V3(0.27f, 0.18f, 0.13f); // dark walnut
                case 2: return new V3(0.6f, 0.43f, 0.28f);  // honey pine
                default: return new V3(0.64f, 0.47f, 0.31f); // oak
            }
        }

        /// <summary>
        /// The table for a tank whose glass is <paramref name="glassX"/> by <paramref name="glassZ"/>
        /// (half sizes, in units) and whose floor is <paramref name="height"/> units below the top.
        /// The result is in metres: scale it by <see cref="UnitsPerMetre"/>.
        /// </summary>
        public static MeshData Build(int table, float glassX, float glassZ, float height)
        {
            TopHalf(glassX, glassZ, out float hx, out float hz);
            float x = hx / UnitsPerMetre, z = hz / UnitsPerMetre, h = height / UnitsPerMetre;
            var b = new ShapeBuilder();
            switch (table)
            {
                case 1: Cabinet(b, x, z, h); break;
                case 2: LogTable(b, x, z, h); break;
                default: Basic(b, x, z, h); break;
            }
            return b.Build();
        }

        private static readonly V3 White = new V3(1f, 1f, 1f);

        /// <summary>Positions of the legs along x: evenly spread, the outer ones <paramref name="inset"/> in from the ends.</summary>
        private static List<float> LegXs(float halfX, float inset)
        {
            int n = LegsAlong(halfX * 2f);
            var xs = new List<float>();
            float span = halfX - inset;
            for (int i = 0; i < n; i++) xs.Add(-span + 2f * span * i / (n - 1));
            return xs;
        }

        private static void Basic(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.035f, leg = 0.055f, inset = 0.07f, apron = 0.09f, rail = 0.022f;
            // The top: boards running along the table.
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Planks, White, 1f, 0, 0.14f);
            float lx = x - inset - leg * 0.5f, lz = z - inset - leg * 0.5f;
            var xs = LegXs(x, inset + leg * 0.5f);
            float legTop = -top, legH = h - top;
            foreach (float px in xs)
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(px, legTop - legH * 0.5f, s * lz), new V3(leg, legH, leg), Surface.Planks, new V3(0.93f, 0.93f, 0.93f), 1f, 1);
            // The apron: a rail round the top between the legs.
            float ay = -top - apron * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(0f, ay, s * (lz + leg * 0.5f - rail * 0.5f)), new V3(lx * 2f, apron, rail), Surface.Planks, new V3(0.96f, 0.96f, 0.96f), 1f, 0);
                b.Box(new V3(s * (lx + leg * 0.5f - rail * 0.5f), ay, 0f), new V3(rail, apron, lz * 2f), Surface.Planks, new V3(0.96f, 0.96f, 0.96f), 1f, 2);
            }
            // Low rails across each pair of legs, near the floor.
            float ly = -h + 0.13f;
            foreach (float px in xs)
                b.Box(new V3(px, ly, 0f), new V3(rail * 1.2f, 0.035f, lz * 2f), Surface.Planks, new V3(0.9f, 0.9f, 0.9f), 1f, 2);
        }

        private static void Cabinet(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.03f, plinth = 0.08f, body = 0.018f, door = 0.016f, gap = 0.005f;
            var steel = new V3(0.74f, 0.75f, 0.78f);
            // The top: one solid board, slightly over the cabinet on every side.
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Planks, new V3(1.1f, 1.1f, 1.1f), 1f, 0);
            // The body, a little in from the top's edge.
            float bx = x - body, bz = z - body;
            float bodyTop = -top, bodyBottom = -h + plinth, bodyH = bodyTop - bodyBottom;
            b.Box(new V3(0f, (bodyTop + bodyBottom) * 0.5f, 0f), new V3(bx * 2f, bodyH, bz * 2f), Surface.Planks, White, 1f, 1);
            // The base: dark and set back, so the cabinet seems to float a little.
            b.Box(new V3(0f, -h + plinth * 0.5f, 0f), new V3(bx * 2f - 0.08f, plinth, bz * 2f - 0.08f), Surface.Plastic, new V3(0.07f, 0.07f, 0.07f), 0f);
            // The doors across the front, each with a steel bar handle next to the middle of its pair.
            int n = Doors(bx * 2f);
            float doorW = (bx * 2f - gap * (n + 1)) / n;
            float doorH = bodyH - 2f * gap - 0.02f;
            float doorY = (bodyTop + bodyBottom) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float cx = -bx + gap + doorW * 0.5f + i * (doorW + gap);
                b.Box(new V3(cx, doorY, -bz - door * 0.5f), new V3(doorW, doorH, door), Surface.Planks, new V3(1.05f, 1.05f, 1.05f), 1f, 1);
                // A raised panel in the middle of the door.
                b.Box(new V3(cx, doorY, -bz - door - 0.003f), new V3(doorW - 0.09f, doorH - 0.09f, 0.006f), Surface.Planks, new V3(0.95f, 0.95f, 0.95f), 1f, 1);
                float side = i % 2 == 0 ? 1f : -1f; // handles meet in the middle of each pair
                float hx = cx + side * (doorW * 0.5f - 0.035f);
                float hy = doorY + doorH * 0.5f - 0.13f;
                b.Box(new V3(hx, hy, -bz - door - 0.022f), new V3(0.012f, 0.14f, 0.012f), Surface.Metal, steel, 0f, 1);
                for (int e = -1; e <= 1; e += 2)
                    b.Box(new V3(hx, hy + e * 0.06f, -bz - door - 0.011f), new V3(0.01f, 0.01f, 0.022f), Surface.Metal, steel, 0f, 1);
            }
            // The filter light: a small blue glow low on the front, by the right-hand door.
            b.Box(new V3(bx - 0.06f, bodyBottom + 0.035f, -bz - door - 0.004f), new V3(0.018f, 0.008f, 0.006f), Surface.Glow, new V3(0.3f, 0.75f, 1f), 0f);
        }

        private static void LogTable(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.06f, radius = 0.06f, inset = 0.11f, brace = 0.038f;
            var bark = new V3(0.55f, 0.56f, 0.62f); // darker than the cut wood (the table's colour)
            // The top: thick, wide boards.
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Planks, White, 1f, 0, 0.22f);
            // A heavy beam under each long edge.
            float lz = z - inset;
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(0f, -top - 0.04f, s * lz), new V3(x * 2f - 0.12f, 0.08f, 0.09f), Surface.Planks, new V3(0.9f, 0.9f, 0.9f), 1f, 0);
            var xs = LegXs(x, inset);
            int seed = 4021;
            float legTop = -top - 0.08f;
            foreach (float px in xs)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    seed += 17;
                    var line = new List<V3>();
                    var rad = new List<float>();
                    const int rows = 6;
                    for (int i = 0; i <= rows; i++)
                    {
                        float t = (float)i / rows;
                        line.Add(new V3(px, -h + (legTop + h) * t, s * lz));
                        rad.Add(radius * (1.08f - 0.1f * t)); // a little wider at the foot
                    }
                    NatureShapes.Tube(b, line, rad, 12, seed, 0.12f, 0f, false, false, Surface.Bark, bark, 0f, Surface.CutWood, 1f);
                }
                // A log brace between the two legs, near the floor, with cut ends showing.
                var across = new List<V3> { new V3(px, -h + 0.16f, -lz - radius * 1.4f), new V3(px, -h + 0.16f, lz + radius * 1.4f) };
                NatureShapes.Tube(b, across, new List<float> { brace, brace }, 10, seed + 5, 0.1f, 0f, true, true, Surface.Bark, bark, 0f, Surface.CutWood, 1f);
            }
            // One long brace down the middle, joining the end braces.
            var along = new List<V3> { new V3(xs[0], -h + 0.16f + brace * 1.6f, 0f), new V3(xs[xs.Count - 1], -h + 0.16f + brace * 1.6f, 0f) };
            NatureShapes.Tube(b, along, new List<float> { brace, brace }, 10, seed + 9, 0.1f, 0f, false, false, Surface.Bark, bark, 0f, Surface.CutWood, 1f);
        }
    }
}
