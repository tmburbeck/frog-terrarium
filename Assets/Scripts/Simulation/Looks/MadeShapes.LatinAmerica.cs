using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 8, world tour: Mexico and Latin America. A mission church with a bell
    /// gable, a hacienda round a tiled fountain, strings of papel picado with lights, and Andean stone
    /// terraces (with a llama). Front at -Z, standing on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Terracotta = new V3(0.72f, 0.36f, 0.22f);
        private static readonly V3 Talavera = new V3(0.16f, 0.3f, 0.66f);

        /// <summary>A pitched tile roof with its ridge along X, from the eave height up to the ridge.</summary>
        private static void GableAlongX(ShapeBuilder b, V3 centre, float halfAlong, float halfAcross, float eaveY, float ridgeY, V3 tint)
        {
            const float thick = 0.025f;
            for (int side = -1; side <= 1; side += 2)
            {
                var top = new V3(centre.X, ridgeY, centre.Z);
                var low = new V3(centre.X, eaveY, centre.Z + side * halfAcross);
                var along = low - top;
                float length = along.Length;
                var ax = along * (1f / length);
                var az = new V3(1f, 0f, 0f);
                var ay = V3.Cross(az, ax);
                if (ay.Y < 0f) ay = ay * -1f;
                b.Box((top + low) * 0.5f + ay * (thick * 0.5f), ax, ay, az, new V3(length * 0.5f, thick * 0.5f, halfAlong), Surface.Blocks, tint, 0f, 0, 0.02f);
            }
        }

        // ---- Mission church ----

        /// <summary>
        /// A whitewashed mission church (inspired by the old missions of Mexico and the Americas):
        /// thick adobe walls with sloping buttresses, a curving front gable, a wooden door under a round
        /// arch, a little round window, and a bell gable on top with three bells hanging in open arches
        /// and a cross above. Shy frogs shelter inside.
        /// </summary>
        public static MeshData MissionChurch(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.36f, hz = sz * 0.46f, wall = 0.6f;
            b.Box(new V3(0f, wall * 0.5f, 0.02f), new V3(hx * 2f, wall, hz * 2f - 0.04f), Surface.Stone, White, 1f, 1);
            Gable(b, hx + 0.03f, -hz + 0.06f, hz + 0.02f, wall - 0.01f, wall + 0.14f, Surface.Blocks, Terracotta, 0f, 0.02f);
            GableEnd(b, hx, hz - 0.02f, wall, wall + 0.13f, Surface.Stone, White, 1f);
            // Sloping buttresses down each side.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    float z = -hz + 0.25f + k * (2f * hz - 0.4f) / 2f;
                    Frustum(b, s * (hx + 0.03f), z, 0f, wall * 0.85f, 0.06f, 0.05f, 0.02f, 0.04f, Surface.Stone, White, 1f);
                    if (k < 2) Opening(b, new V3(s * (hx + 0.003f), wall * 0.45f, z + 0.22f), new V3(s, 0f, 0f), 0.06f, 0.14f, 1);
                }
            // The front: a wall a little wider and taller than the nave, with a curving top.
            float fw = hx + 0.06f, ft = wall + 0.22f, fz = -hz;
            var outline = new System.Collections.Generic.List<V3> { new V3(-fw, 0f, 0f), new V3(fw, 0f, 0f), new V3(fw, wall + 0.04f, 0f) };
            const int curve = 10;
            for (int k = 0; k <= curve; k++)
            {
                // From the right shoulder, a scroll up to the middle and down to the left shoulder.
                float u = 1f - 2f * k / curve;
                float y = wall + 0.04f + (ft - wall - 0.04f) * (float)Math.Pow(Math.Cos(u * Math.PI * 0.5), 0.6);
                outline.Add(new V3(u * fw * 0.85f, y, 0f));
            }
            outline.Add(new V3(-fw, wall + 0.04f, 0f));
            Extrude(b, outline.ToArray(), fz - 0.04f, fz + 0.04f, Surface.Stone, White, 1f);
            var wood = new V3(0.42f, 0.27f, 0.15f);
            Opening(b, new V3(0f, 0f, fz - 0.043f), new V3(0f, 0f, -1f), 0.2f, 0.34f, 1);
            b.Box(new V3(0f, 0.13f, fz - 0.046f), new V3(0.18f, 0.26f, 0.004f), Surface.Planks, wood, 0f, 1);
            b.Box(new V3(0f, 0.13f, fz - 0.049f), new V3(0.006f, 0.26f, 0.004f), Surface.Planks, wood * 0.7f, 0f, 1);
            Ring(b, new V3(0f, 0.18f, fz - 0.048f), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), 0.115f, 0.012f, Surface.Stone, White * 0.92f, 1f);
            Ring(b, new V3(0f, wall * 0.78f, fz - 0.044f), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), 0.045f, 0.01f, Surface.Stone, White * 0.9f, 1f);
            b.Box(new V3(0f, wall * 0.78f, fz - 0.043f), new V3(0.07f, 0.07f, 0.002f), Surface.Stone, Doorway, 0f, 1);
            // The bell gable: a sill, three open arches with bells, a curved cap and the cross.
            float sill = ft - 0.03f, spring = sill + 0.16f, bay = 0.14f, gTop = spring + 0.1f;
            b.Box(new V3(0f, sill + 0.01f, fz), new V3(bay * 3f + 0.1f, 0.02f, 0.08f), Surface.Stone, White, 1f, 1);
            for (int k = 0; k <= 3; k++)
            {
                float x = -1.5f * bay + k * bay;
                float w = k == 0 || k == 3 ? 0.05f : 0.03f;
                float off = k == 0 ? -0.025f + 0.01f : k == 3 ? 0.025f - 0.01f : 0f;
                b.Box(new V3(x + off, (sill + spring) * 0.5f + 0.01f, fz), new V3(w, spring - sill, 0.08f), Surface.Stone, White, 1f, 1);
            }
            for (int k = 0; k < 3; k++)
            {
                float x = -bay + k * bay;
                ArchFace(b, new V3(x, 0f, fz), new V3(1f, 0f, 0f), new V3(0f, 0f, -1f), bay * 0.5f - 0.015f, bay * 0.5f, spring, gTop, 0.08f, White, 1f, Surface.Stone);
                Lathe(b, new V3(x, spring - 0.08f, fz), new[] { 0f, 0.01f, 0.035f, 0.065f, 0.08f, 0.085f }, new[] { 0.045f, 0.042f, 0.032f, 0.026f, 0.022f, 0f }, 14, Surface.Metal, Bronze, 0f, 0f, true);
                Rod(b, new V3(x, spring, fz), new V3(x, spring - 0.0f + 0.01f, fz), 0.004f, Surface.Metal, Bronze, 0f, 4);
            }
            // A rounded cap over the arches.
            var cap = new System.Collections.Generic.List<V3>();
            float cw = bay * 1.5f + 0.025f;
            for (int k = 0; k <= 10; k++)
            {
                double a = Math.PI * k / 10;
                cap.Add(new V3((float)Math.Cos(a) * cw, gTop + (float)Math.Sin(a) * 0.08f, 0f));
            }
            Extrude(b, cap.ToArray(), fz - 0.04f, fz + 0.04f, Surface.Stone, White, 1f);
            LatinCross(b, new V3(0f, gTop + 0.075f, fz), sy - gTop - 0.075f, new V3(0.3f, 0.24f, 0.18f));
            return b.Build();
        }

        // ---- Hacienda ----

        /// <summary>The hacienda's fountain rim, at scale 1.</summary>
        public const float HaciendaRim = 0.11f;

        /// <summary>
        /// A hacienda (inspired by the old ranch houses of Mexico): three whitewashed wings with red tile
        /// roofs round a courtyard, a shaded porch of wooden posts along the inside, and a fountain of
        /// blue-and-white tiles in the middle. Frogs drink from the fountain and sit on its rim.
        /// </summary>
        public static MeshData Hacienda(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.08f, hz = sz * 0.5f - 0.04f, wing = 0.3f, wall = sy * 0.52f, ridge = sy - 0.02f;
            var wood = new V3(0.45f, 0.3f, 0.18f);
            var roofs = new List<MeshData>();
            b.Box(new V3(0f, 0.01f, 0f), new V3(sx - 0.04f, 0.02f, sz - 0.04f), Surface.Stone, new V3(0.78f, 0.62f, 0.48f), 0f, 2);
            // The back wing, along X.
            float bz = hz - wing * 0.5f;
            b.Box(new V3(0f, wall * 0.5f, bz), new V3(hx * 2f, wall, wing), Surface.Stone, White, 1f, 1);
            GableAlongX(b, new V3(0f, 0f, bz - 0.04f), hx + 0.03f, wing * 0.5f + 0.08f, wall - 0.03f, ridge, Terracotta);
            // The two side wings, along Z.
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = s * (hx - wing * 0.5f), z0 = -hz, z1 = bz - wing * 0.5f;
                b.Box(new V3(cx, wall * 0.5f, (z0 + z1) * 0.5f), new V3(wing, wall, z1 - z0), Surface.Stone, White, 1f, 1);
                var gb = new ShapeBuilder();
                Gable(gb, wing * 0.5f + 0.08f, z0 - 0.03f, z1 + 0.02f, wall - 0.03f, ridge - 0.04f, Surface.Blocks, Terracotta, 0f, 0.02f);
                GableEnd(gb, wing * 0.5f, z0, wall, ridge - 0.06f, Surface.Stone, White, 1f);
                var m = gb.Build();
                for (int k = 0; k < m.Positions.Length; k++)
                {
                    var p = m.Positions[k];
                    m.Positions[k] = new V3(p.X + cx, p.Y, p.Z);
                }
                roofs.Add(m);
                // Windows on the outside, a door and porch posts on the courtyard side.
                for (int k = 0; k < 2; k++)
                {
                    float z = z0 + (z1 - z0) * (0.3f + 0.4f * k);
                    Opening(b, new V3(cx + s * (wing * 0.5f + 0.003f), wall * 0.3f, z), new V3(s, 0f, 0f), 0.07f, 0.12f, 0);
                    Rod(b, new V3(cx - s * (wing * 0.5f + 0.06f), 0.02f, z), new V3(cx - s * (wing * 0.5f + 0.06f), wall - 0.02f, z), 0.012f, Surface.Planks, wood, 0f, 6);
                }
                Opening(b, new V3(cx - s * (wing * 0.5f + 0.003f), 0.02f, (z0 + z1) * 0.5f), new V3(-s, 0f, 0f), 0.1f, 0.22f, 1);
            }
            for (int k = -1; k <= 1; k++)
            {
                Opening(b, new V3(k * hx * 0.4f, 0.02f, bz - wing * 0.5f - 0.003f), new V3(0f, 0f, -1f), k == 0 ? 0.12f : 0.07f, k == 0 ? 0.24f : 0.14f, k == 0 ? 1 : 0);
                Rod(b, new V3(k * hx * 0.4f + 0.12f, 0.02f, bz - wing * 0.5f - 0.08f), new V3(k * hx * 0.4f + 0.12f, wall - 0.02f, bz - wing * 0.5f - 0.08f), 0.012f, Surface.Planks, wood, 0f, 6);
            }
            // The tiled fountain in the courtyard.
            float fz = -0.08f, fr = 0.15f;
            Lathe(b, new V3(0f, 0f, fz), new[] { 0f, HaciendaRim, HaciendaRim }, new[] { fr + 0.025f, fr + 0.025f, fr }, 16, Surface.Blocks, Talavera, 0f, 0.015f);
            Lathe(b, new V3(0f, HaciendaRim - 0.025f, fz), new[] { 0f, 0.0005f }, new[] { fr, 0.0005f }, 16, Surface.Plastic, new V3(0.25f, 0.55f, 0.7f), 0f);
            Lathe(b, new V3(0f, HaciendaRim - 0.025f, fz), new[] { 0f, 0.1f, 0.11f, 0.13f, 0.17f, 0.2f }, new[] { 0.02f, 0.016f, 0.06f, 0.05f, 0.01f, 0.002f }, 12, Surface.Stone, new V3(0.95f, 0.93f, 0.88f), 0f);
            // A few potted plants in the corners of the courtyard.
            for (int s = -1; s <= 1; s += 2)
            {
                var pot = new V3(s * (hx - wing - 0.1f), 0.02f, bz - wing * 0.5f - 0.1f);
                Lathe(b, pot, new[] { 0f, 0.06f, 0.07f }, new[] { 0.03f, 0.04f, 0.045f }, 10, Surface.Stone, Terracotta, 0f);
                Blob(b, pot + new V3(0f, 0.1f, 0f), 0.05f, 1f, Surface.Leaf, new V3(0.25f, 0.5f, 0.2f), 0f, 10);
            }
            roofs.Insert(0, b.Build());
            return Join(roofs.ToArray());
        }

        // ---- Papel picado ----

        /// <summary>
        /// Strings of papel picado (bright cut-paper flags, as hung for fiestas in Mexico) between two
        /// poles, with little lights between the flags that glow at night. Drag to string them across
        /// the tank like string lights.
        /// </summary>
        public static MeshData PapelPicado(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float half = sx * 0.5f - 0.03f, top = sy - 0.06f, sag = 0.18f;
            var pole = new V3(0.5f, 0.38f, 0.26f);
            for (int end = -1; end <= 1; end += 2)
            {
                Rod(b, new V3(end * half, 0f, 0f), new V3(end * half, sy - 0.01f, 0f), 0.016f, Surface.Planks, pole, 0f, 6);
                b.Box(new V3(end * half, sy - 0.01f, 0f), new V3(0.04f, 0.02f, 0.04f), Surface.Planks, pole, 0f, 1);
            }
            const int segs = 16;
            V3 Wire(float t) => new V3(-half + 2f * half * t, top - sag * 4f * t * (1f - t), 0f);
            for (int k = 0; k < segs; k++)
                Rod(b, Wire(k / (float)segs), Wire((k + 1) / (float)segs), 0.003f, Surface.Plastic, new V3(0.9f, 0.88f, 0.8f), 0f, 4);
            var colours = new[] { new V3(0.95f, 0.25f, 0.55f), new V3(1f, 0.55f, 0.1f), new V3(1f, 0.85f, 0.15f), new V3(0.2f, 0.7f, 0.3f), new V3(0.2f, 0.5f, 0.9f), new V3(0.6f, 0.25f, 0.75f) };
            const int flags = 10;
            float fw = 2f * half / flags * 0.42f, fh = 0.13f;
            for (int k = 0; k < flags; k++)
            {
                var at = Wire((k + 0.5f) / flags);
                var colour = colours[k % colours.Length];
                for (int side = -1; side <= 1; side += 2)
                {
                    // A flag with a zigzag bottom edge and a small cut-out diamond, drawn on both sides.
                    var n = new V3(0f, 0f, side);
                    float z = side * 0.0015f;
                    b.BeginPiece();
                    int mid = b.Add(at + new V3(0f, -fh * 0.45f, z), n, colour, Surface.Plastic, 0f, 0f, 0f, 0f);
                    var rim = new System.Collections.Generic.List<V3> { new V3(-fw, 0f, z), new V3(fw, 0f, z), new V3(fw, -fh, z) };
                    const int teeth = 4;
                    for (int t = 1; t <= teeth * 2; t++)
                    {
                        float x = fw - 2f * fw * t / (teeth * 2);
                        rim.Add(new V3(x, t % 2 == 1 ? -fh + 0.02f : -fh, z));
                    }
                    int first = b.Count;
                    foreach (var p in rim) b.Add(at + p, n, colour, Surface.Plastic, 0f, 0f, 0f, 0f);
                    for (int t = 0; t < rim.Count; t++) b.Tri(mid, first + t, first + (t + 1) % rim.Count);
                    // The cut-out: a little dark-backed diamond.
                    b.Box(at + new V3(0f, -fh * 0.5f, z * 2f), new V3(0.5f, 0.5f, 0f).Normalised, new V3(-0.5f, 0.5f, 0f).Normalised, n, new V3(fw * 0.2f, fw * 0.2f, 0.0005f), Surface.Plastic, colour * 0.45f, 0f, 0);
                }
                // A small bulb between this flag and the next.
                if (k < flags - 1)
                    Bead(b, Wire((k + 1f) / flags) - new V3(0f, 0.02f, 0f), new V3(0.012f, 0.016f, 0.012f), Surface.Glow, new V3(1f, 0.8f, 0.5f), 0f, NightGlow + 1.1f, 4, 6);
            }
            return b.Build();
        }

        // ---- Andean terraces ----

        /// <summary>How many terraces, how high each step is, and how deep, at scale 1.</summary>
        public const int TerraceSteps = 4;
        public const float TerraceRise = 0.15f;

        /// <summary>The top of terrace <paramref name="k"/> (0 the lowest) and where its front edge is, for a piece <paramref name="sz"/> deep.</summary>
        public static void TerraceAt(float sz, int k, out float top, out float frontZ)
        {
            float hz = sz * 0.5f - 0.1f, depth = (sz - 0.13f) / TerraceSteps;
            top = TerraceRise * (k + 1);
            frontZ = -hz + depth * k;
        }

        /// <summary>
        /// Stone farming terraces (inspired by those of the Andes): curving dry-stone walls stepping up
        /// a hillside, green crop rows on each level, a stone stair up the middle and a llama at the top.
        /// Frogs climb the stair to the top terrace.
        /// </summary>
        public static MeshData AndeanTerraces(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.02f;
            var green = new V3(0.36f, 0.52f, 0.22f);
            const int segs = 10;
            for (int k = 0; k < TerraceSteps; k++)
            {
                TerraceAt(sz, k, out float top, out float front);
                float back = sz * 0.5f - 0.03f;
                for (int s = 0; s < segs; s++)
                {
                    float x0 = -hx + 2f * hx * s / segs, x1 = x0 + 2f * hx / segs, xm = (x0 + x1) * 0.5f;
                    // The walls curve back at the ends, like a hillside's contour.
                    float bend = 0.08f * (xm / hx) * (xm / hx);
                    float z = front + bend;
                    b.Box(new V3(xm, top * 0.5f, (z + back) * 0.5f), new V3(x1 - x0 + 0.004f, top, back - z), Surface.Blocks, White, 1f, 1, 0.04f);
                    b.Box(new V3(xm, top + 0.006f, (z + 0.02f + back) * 0.5f), new V3(x1 - x0 + 0.004f, 0.012f, back - z - 0.02f), Surface.Stone, green, 0f, 0);
                    // Crop rows: little green ridges.
                    if (k < TerraceSteps - 1 && Math.Abs(xm) > 0.12f)
                    {
                        TerraceAt(sz, k + 1, out _, out float nextFront);
                        for (float rz = z + 0.06f; rz < nextFront + 0.08f * (xm / hx) * (xm / hx) - 0.03f; rz += 0.06f)
                            b.Box(new V3(xm, top + 0.02f, rz), new V3(x1 - x0 - 0.01f, 0.018f, 0.02f), Surface.Leaf, new V3(0.25f, 0.5f, 0.18f), 0f, 0);
                    }
                }
                // A stone step up the middle, in front of each wall.
                b.Box(new V3(0f, top - TerraceRise * 0.5f + 0.0f, front - 0.05f), new V3(0.16f, TerraceRise * 0.5f, 0.1f), Surface.Blocks, White * 0.92f, 1f, 1, 0.04f);
                b.Box(new V3(0f, (top - TerraceRise * 0.5f) * 0.5f, front - 0.05f), new V3(0.16f, top - TerraceRise * 0.5f, 0.1f), Surface.Blocks, White * 0.92f, 1f, 1, 0.04f);
            }
            // A llama on the top terrace.
            TerraceAt(sz, TerraceSteps - 1, out float t3, out float f3);
            var wool = new V3(0.92f, 0.88f, 0.8f);
            var llama = new V3(0.3f, t3 + 0.12f, f3 + 0.15f);
            Blob(b, llama, 0.07f, 0.7f, Surface.Plastic, wool, 0f, 12);
            Rod(b, llama + new V3(0f, 0.02f, -0.05f), llama + new V3(0f, 0.15f, -0.07f), 0.022f, Surface.Plastic, wool, 0f, 8);
            Blob(b, llama + new V3(0f, 0.16f, -0.09f), 0.03f, 0.8f, Surface.Plastic, wool, 0f, 10);
            for (int i = -1; i <= 1; i += 2)
            {
                b.Box(llama + new V3(i * 0.012f, 0.2f, -0.07f), new V3(0.008f, 0.03f, 0.008f), Surface.Plastic, wool, 0f, 1);
                for (int j = -1; j <= 1; j += 2)
                    Rod(b, llama + new V3(i * 0.03f, -0.03f, j * 0.035f), llama + new V3(i * 0.03f, -0.12f, j * 0.035f), 0.01f, Surface.Plastic, wool * 0.9f, 0f, 6);
            }
            b.Box(llama + new V3(0f, 0.04f, 0f), new V3(0.08f, 0.012f, 0.06f), Surface.Plastic, new V3(0.75f, 0.15f, 0.2f), 0f, 1);
            _ = sy;
            return b.Build();
        }
    }
}
