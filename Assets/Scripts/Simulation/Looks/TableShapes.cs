using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The table the tank stands on (see <see cref="TankLooks.Tables"/>):
    ///   0 Basic table: a plank top, a rail under it, square legs and low rails near the floor;
    ///   1 Aquarium cabinet: a closed cabinet with doors and steel handles along the front, a dark
    ///     base and a little blue filter light;
    ///   2 Rustic log table: thick rough planks on legs cut from whole logs, with log braces;
    ///   3 Modern white table: a glossy white slab on thin black steel legs, with a shelf below;
    ///   4 Stack of books: a board laid across piles of old books;
    ///   5 to 10 the Mastery reward tables (see TableShapes.Rewards.cs): museum plinth, lab bench,
    ///     tree stump, arcade cabinet, gear stand and frog statue;
    ///   11 to 16 the third set (see TableShapes.More.cs): potting bench, travel trunks, treasure
    ///     barrels, grand piano, giant toadstools and diner counter.
    /// Each can have a finish (see <see cref="Finishes"/>) and add-ons standing on the table top
    /// beside the tank (see <see cref="AddOnNames"/>).
    /// Bigger tanks get longer tables: the basic and log tables add legs, and the cabinet adds doors.
    ///
    /// The shape is built in real metres (so wood grain and bark come out the right size) and
    /// drawn <see cref="UnitsPerMetre"/> times bigger. In the shape's own space the top of the table
    /// is at y = 0 (where the tank stands), the floor is below it, and the front of the tank faces -z.
    /// Drawing only: nothing here changes the simulation.
    /// </summary>
    public static partial class TableShapes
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

        /// <summary>The finishes a table can have. 0 keeps the table's own colour. Never reorder: saves store the number.</summary>
        public static readonly string[] Finishes = { "Natural", "Dark stain", "Light wash", "Painted sage", "Painted black" };

        /// <summary>The add-ons that can stand on the table top beside the tank, one bit each. Never reorder: saves store the bits.</summary>
        public static readonly string[] AddOnNames = { "Desk lamp", "Potted plant", "Coffee mug", "Cricket tub", "Spray bottle" };
        public const int AddOnCount = 5;
        public const int AllAddOns = (1 << AddOnCount) - 1;

        /// <summary>The colour the shape's paintable parts take (sRGB, 0 to 1): the wood, or its finish.</summary>
        public static V3 BaseColour(int table, int finish = 0)
        {
            V3 own;
            switch (table)
            {
                case 1: own = new V3(0.27f, 0.18f, 0.13f); break; // dark walnut
                case 2: own = new V3(0.6f, 0.43f, 0.28f); break;  // honey pine
                case 3: own = new V3(0.92f, 0.92f, 0.9f); break;  // gloss white
                case 4: own = new V3(0.55f, 0.4f, 0.27f); break;  // an old pine board
                case 5: own = new V3(0.9f, 0.89f, 0.86f); break;  // white marble
                case 6: own = new V3(0.62f, 0.66f, 0.68f); break; // grey steel
                case 7: own = new V3(0.58f, 0.43f, 0.29f); break; // weathered oak
                case 8: own = new V3(0.36f, 0.16f, 0.58f); break; // arcade purple
                case 9: own = new V3(0.78f, 0.6f, 0.28f); break;  // brass
                case 10: own = new V3(0.58f, 0.62f, 0.54f); break; // mossy stone
                case 11: own = new V3(0.66f, 0.57f, 0.45f); break; // weathered cedar
                case 12: own = new V3(0.46f, 0.3f, 0.18f); break; // old leather brown
                case 13: own = new V3(0.5f, 0.35f, 0.22f); break; // ship's oak
                case 14: own = new V3(0.05f, 0.05f, 0.055f); break; // black lacquer
                case 15: own = new V3(0.5f, 0.39f, 0.27f); break; // driftwood
                case 16: own = new V3(0.72f, 0.09f, 0.1f); break; // cherry red
                default: own = new V3(0.64f, 0.47f, 0.31f); break; // oak
            }
            switch (finish)
            {
                case 1: return new V3(0.22f, 0.14f, 0.1f);
                case 2: return (own + new V3(0.9f, 0.86f, 0.78f)) * 0.5f;
                case 3: return new V3(0.55f, 0.64f, 0.52f);
                case 4: return new V3(0.1f, 0.1f, 0.11f);
                default: return own;
            }
        }

        /// <summary>
        /// The table for a tank whose glass is <paramref name="glassX"/> by <paramref name="glassZ"/>
        /// (half sizes, in units) and whose floor is <paramref name="height"/> units below the top.
        /// The result is in metres: scale it by <see cref="UnitsPerMetre"/>.
        /// </summary>
        public static MeshData Build(int table, float glassX, float glassZ, float height, int addOns = 0)
        {
            TopHalf(glassX, glassZ, out float hx, out float hz);
            float x = hx / UnitsPerMetre, z = hz / UnitsPerMetre, h = height / UnitsPerMetre;
            var b = new ShapeBuilder();
            switch (table)
            {
                case 1: Cabinet(b, x, z, h); break;
                case 2: LogTable(b, x, z, h); break;
                case 3: Modern(b, x, z, h); break;
                case 4: Books(b, x, z, h); break;
                case 5: Plinth(b, x, z, h); break;
                case 6: LabBench(b, x, z, h); break;
                case 7: Stumps(b, x, z, h); break;
                case 8: Arcade(b, x, z, h); break;
                case 9: GearStand(b, x, z, h); break;
                case 10: FrogStatues(b, x, z, h); break;
                case 11: PottingBench(b, x, z, h); break;
                case 12: Trunks(b, x, z, h); break;
                case 13: Barrels(b, x, z, h); break;
                case 14: Piano(b, x, z, h); break;
                case 15: Toadstools(b, x, z, h); break;
                case 16: Diner(b, x, z, h); break;
                default: Basic(b, x, z, h); break;
            }
            if (addOns != 0) AddOns(b, glassX / UnitsPerMetre, glassZ / UnitsPerMetre, addOns);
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

        private static void Modern(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.03f, leg = 0.025f, inset = 0.05f;
            var steel = new V3(0.07f, 0.07f, 0.08f);
            // A glossy slab (it takes the table's colour, white unless refinished).
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Plastic, White, 1f, 0);
            // A black steel frame just under the slab, thin square legs, and a shelf low down.
            float lx = x - inset, lz = z - inset;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(0f, -top - 0.015f, s * lz), new V3(lx * 2f, 0.03f, leg), Surface.Metal, steel, 0f, 0);
                b.Box(new V3(s * lx, -top - 0.015f, 0f), new V3(leg, 0.03f, lz * 2f), Surface.Metal, steel, 0f, 2);
            }
            var xs = LegXs(x, inset);
            float legH = h - top;
            foreach (float px in xs)
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(px, -top - legH * 0.5f, s * lz), new V3(leg, legH, leg), Surface.Metal, steel, 0f, 1);
            float shelfY = -h + 0.16f;
            b.Box(new V3(0f, shelfY, 0f), new V3(lx * 2f - leg, 0.02f, lz * 2f - leg), Surface.Plastic, new V3(0.96f, 0.96f, 0.96f), 1f, 0);
            foreach (float px in xs)
                b.Box(new V3(px, shelfY - 0.015f, 0f), new V3(leg, 0.012f, lz * 2f), Surface.Metal, steel, 0f, 2);
        }

        /// <summary>Old cloth and leather colours for book covers.</summary>
        private static readonly V3[] BookColours =
        {
            new V3(0.45f, 0.12f, 0.1f), new V3(0.12f, 0.22f, 0.4f), new V3(0.16f, 0.32f, 0.2f), new V3(0.55f, 0.42f, 0.22f),
            new V3(0.3f, 0.18f, 0.12f), new V3(0.62f, 0.55f, 0.42f), new V3(0.2f, 0.2f, 0.22f), new V3(0.5f, 0.28f, 0.35f),
        };

        private static void Books(ShapeBuilder b, float x, float z, float h)
        {
            const float top = 0.03f, inset = 0.2f;
            // The board across the piles.
            b.Box(new V3(0f, -top * 0.5f, 0f), new V3(x * 2f, top, z * 2f), Surface.Planks, White, 1f, 0, 0.2f);
            var xs = LegXs(x, inset);
            float lz = z - inset;
            int pile = 0;
            foreach (float px in xs)
                for (int s = -1; s <= 1; s += 2)
                {
                    pile++;
                    float y = -h;
                    int k = 0;
                    while (y < -top - 0.005f && k < 60)
                    {
                        float r1 = NatureShapes.Hash(7300 + pile, k, 1), r2 = NatureShapes.Hash(7300 + pile, k, 2), r3 = NatureShapes.Hash(7300 + pile, k, 3);
                        float thick = 0.025f + 0.035f * r1;
                        if (y + thick > -top) thick = -top - y; // the last book fills the gap to the board
                        float w = 0.2f + 0.1f * r2, d = 0.15f + 0.08f * r3;
                        if (k % 2 == 1) { float t = w; w = d + 0.04f; d = t - 0.04f; } // every other book lies the other way
                        double turn = (NatureShapes.Hash(7300 + pile, k, 4) - 0.5f) * 0.25f;
                        var ax = new V3((float)Math.Cos(turn), 0f, (float)Math.Sin(turn));
                        var az = new V3(-(float)Math.Sin(turn), 0f, (float)Math.Cos(turn));
                        var c = new V3(px + (r2 - 0.5f) * 0.02f, y + thick * 0.5f, s * lz + (r3 - 0.5f) * 0.02f);
                        var cover = BookColours[(int)(NatureShapes.Hash(7300 + pile, k, 5) * BookColours.Length) % BookColours.Length];
                        // The cover all round, and the cream page block showing on three sides.
                        b.Box(c, ax, new V3(0f, 1f, 0f), az, new V3(w * 0.5f, thick * 0.5f, d * 0.5f), Surface.Plastic, cover, 0f, 0);
                        b.Box(c + ax * 0.006f, ax, new V3(0f, 1f, 0f), az, new V3(w * 0.5f - 0.002f, thick * 0.5f - 0.004f, d * 0.5f + 0.002f), Surface.Planks, new V3(0.88f, 0.84f, 0.72f), 0f, 0);
                        y += thick;
                        k++;
                    }
                }
        }

        /// <summary>
        /// Where each add-on stands, on the table top beside the glass (metres, in the table's space):
        /// left and right of the tank, near the back or the front.
        /// </summary>
        public static V3 AddOnSpot(int addOn, float glassX, float glassZ)
        {
            float side = OverhangX / UnitsPerMetre * 0.5f;
            float back = glassZ - 0.08f, front = -glassZ + 0.08f;
            switch (addOn)
            {
                case 0: return new V3(-glassX - side, 0f, back);          // desk lamp, left at the back
                case 1: return new V3(glassX + side, 0f, back);           // potted plant, right at the back
                case 2: return new V3(glassX + side, 0f, front);          // coffee mug, right at the front
                case 3: return new V3(-glassX - side, 0f, front);         // cricket tub, left at the front
                default: return new V3(glassX + side, 0f, front + 0.17f); // spray bottle, right, behind the mug
            }
        }

        private static void AddOns(ShapeBuilder b, float glassX, float glassZ, int addOns)
        {
            for (int k = 0; k < AddOnCount; k++)
            {
                if ((addOns & (1 << k)) == 0) continue;
                var at = AddOnSpot(k, glassX, glassZ);
                switch (k)
                {
                    case 0: Lamp(b, at); break;
                    case 1: Plant(b, at); break;
                    case 2: Mug(b, at); break;
                    case 3: Tub(b, at); break;
                    default: Spray(b, at); break;
                }
            }
        }

        private static void Cylinder(ShapeBuilder b, V3 bottom, float height, float r0, float r1, Surface surface, V3 tint, int seed, bool capTop = true)
        {
            var line = new List<V3> { bottom, bottom + new V3(0f, height, 0f) };
            NatureShapes.Tube(b, line, new List<float> { r0, r1 }, 16, seed, 0f, 0f, true, capTop, surface, tint, 0f, surface, 0f);
        }

        private static void Lamp(ShapeBuilder b, V3 at)
        {
            var black = new V3(0.08f, 0.08f, 0.09f);
            Cylinder(b, at, 0.015f, 0.055f, 0.05f, Surface.Metal, black, 1);
            // The arm: up, then leaning over towards the tank.
            var arm = new List<V3> { at + new V3(0f, 0.01f, 0f), at + new V3(0f, 0.26f, 0f), at + new V3(0.06f, 0.33f, -0.02f), at + new V3(0.13f, 0.34f, -0.04f) };
            NatureShapes.Tube(b, arm, new List<float> { 0.007f, 0.007f, 0.007f, 0.007f }, 8, 2, 0f, 0f, false, false, Surface.Metal, black, 0f, Surface.Metal, 0f);
            // The shade, a cone opening downwards, with a warm bulb glowing inside.
            var tip = at + new V3(0.15f, 0.345f, -0.045f);
            var shade = new List<V3> { tip + new V3(0f, 0.02f, 0f), tip + new V3(0f, -0.06f, 0f) };
            NatureShapes.Tube(b, shade, new List<float> { 0.015f, 0.055f }, 16, 3, 0f, 0f, true, false, Surface.Metal, new V3(0.15f, 0.35f, 0.3f), 0f, Surface.Metal, 0f);
            Cylinder(b, tip + new V3(0f, -0.055f, 0f), 0.03f, 0.02f, 0.02f, Surface.Glow, new V3(1f, 0.85f, 0.55f), 4);
        }

        private static void Plant(ShapeBuilder b, V3 at)
        {
            Cylinder(b, at, 0.12f, 0.05f, 0.065f, Surface.Plastic, new V3(0.62f, 0.32f, 0.2f), 5); // terracotta
            b.Box(at + new V3(0f, 0.115f, 0f), new V3(0.1f, 0.01f, 0.1f), Surface.Stone, new V3(0.16f, 0.12f, 0.09f), 0f);
            for (int k = 0; k < 9; k++)
            {
                double a = k * 2.39996;
                var outDir = new V3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var along = (outDir * 0.4f + new V3(0f, 0.9f, 0f)).Normalised;
                var across = V3.Cross(new V3(0f, 1f, 0f), outDir).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                int before = b.Count;
                float len = 0.08f + 0.05f * NatureShapes.Hash(6, k, 1);
                NatureShapes.Blade(b, at + new V3(outDir.X * 0.01f, 0.12f, outDir.Z * 0.01f), along, across, up, len, len * 0.6f, 0.3f, 0.1f, White, Surface.Leaf, 0.2f, 0.5f, true);
                float g = 0.85f + 0.3f * NatureShapes.Hash(6, k, 2);
                b.TintLast(b.Count - before, new V3(0.22f * g, 0.45f * g, 0.16f * g), 0f);
            }
        }

        private static void Mug(ShapeBuilder b, V3 at)
        {
            var glaze = new V3(0.2f, 0.42f, 0.55f);
            Cylinder(b, at, 0.09f, 0.04f, 0.042f, Surface.Plastic, glaze, 7, false);
            b.Box(at + new V3(0f, 0.075f, 0f), new V3(0.06f, 0.004f, 0.06f), Surface.Plastic, new V3(0.18f, 0.1f, 0.05f), 0f); // the coffee
            var handle = new List<V3>();
            for (int k = 0; k <= 8; k++)
            {
                double a = -Math.PI / 2 + Math.PI * k / 8;
                handle.Add(at + new V3(0.042f + 0.025f * (float)Math.Cos(a), 0.045f + 0.025f * (float)Math.Sin(a), 0f));
            }
            var r = new List<float>();
            foreach (var _ in handle) r.Add(0.007f);
            NatureShapes.Tube(b, handle, r, 8, 8, 0f, 0f, false, false, Surface.Plastic, glaze, 0f, Surface.Plastic, 0f);
        }

        private static void Tub(ShapeBuilder b, V3 at)
        {
            // A clear tub of crickets with an air-holed lid, and feeding tweezers beside it.
            b.Box(at + new V3(0f, 0.04f, 0f), new V3(0.11f, 0.08f, 0.08f), Surface.Plastic, new V3(0.75f, 0.8f, 0.78f), 0f);
            b.Box(at + new V3(0f, 0.084f, 0f), new V3(0.115f, 0.01f, 0.085f), Surface.Plastic, new V3(0.15f, 0.45f, 0.25f), 0f);
            for (int k = 0; k < 4; k++)
                b.Box(at + new V3(-0.03f + 0.02f * k, 0.03f, -0.043f), new V3(0.012f, 0.006f, 0.008f), Surface.Chitin, new V3(0.35f, 0.25f, 0.15f), 0f);
            // The tweezers lie in front of the tub.
            b.Box(at + new V3(0f, 0.003f, -0.065f), new V3(0.12f, 0.004f, 0.01f), Surface.Metal, new V3(0.7f, 0.7f, 0.72f), 0f);
        }

        private static void Spray(ShapeBuilder b, V3 at)
        {
            Cylinder(b, at, 0.15f, 0.035f, 0.033f, Surface.Plastic, new V3(0.65f, 0.82f, 0.85f), 9);
            b.Box(at + new V3(0f, 0.175f, 0f), new V3(0.03f, 0.05f, 0.045f), Surface.Plastic, new V3(0.9f, 0.9f, 0.88f), 0f);
            b.Box(at + new V3(0f, 0.19f, -0.035f), new V3(0.012f, 0.012f, 0.04f), Surface.Plastic, new V3(0.9f, 0.9f, 0.88f), 0f);
            b.Box(at + new V3(0f, 0.155f, -0.03f), new V3(0.012f, 0.04f, 0.012f), Surface.Plastic, new V3(0.85f, 0.2f, 0.2f), 0f); // the trigger
        }
    }
}
