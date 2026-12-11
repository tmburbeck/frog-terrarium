using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The climbing wall pieces (room upgrades, Backdrops 2): a wall ledge, a vine net and a wall
    /// planter. They hang on the back wall, inside the glass: in their own space the wall is at
    /// +Z (half their depth back), and they face out towards -Z. Rock and bark take the part's
    /// colour; leaves, moss and vines keep their own greens.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 LeafGreen = new V3(0.24f, 0.42f, 0.16f);
        private static readonly V3 VineGreen = new V3(0.27f, 0.3f, 0.15f);
        private static readonly V3 MossGreen = new V3(0.3f, 0.45f, 0.17f);

        /// <summary>True for the pieces that hang on the back wall.</summary>
        public static bool IsClimbing(PartKind kind) =>
            kind == PartKind.WallLedge || kind == PartKind.VineNet || kind == PartKind.WallPlanter;

        private static MeshData ClimbingPiece(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.WallLedge: return WallLedge(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.VineNet: return VineNet(i.SizeX, i.SizeY, i.SizeZ);
                default: return WallPlanter(i.SizeX, i.SizeY, i.SizeZ);
            }
        }

        /// <summary>Where a frog sits on the wall ledge's shelf, above the piece's base (at scale 1).</summary>
        public const float LedgeTop = 1.97f;

        /// <summary>A rock shelf high on a stone plate, a moss cushion on top, and a leafy vine up to it.</summary>
        public static MeshData WallLedge(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float back = sz * 0.5f;
            // The plate fixed to the wall, the bracket under the shelf, and the shelf itself (flat on top).
            Lump(b, new V3(0f, sy - 0.48f, back - 0.04f), new V3(sx * 0.46f, 0.44f, 0.035f), 11, Surface.Stone, White, 0.3f, 1f, 3f, 0.12f);
            Lump(b, new V3(0.02f, LedgeTop - 0.3f, back - 0.12f), new V3(sx * 0.3f, 0.17f, 0.09f), 12, Surface.Stone, new V3(0.9f, 0.9f, 0.9f), 0.4f, 1f, 2.6f, 0.2f);
            Lump(b, new V3(0.02f, LedgeTop - 0.09f, back - 0.27f), new V3(sx * 0.44f, 0.09f, 0.26f), 13, Surface.Stone, new V3(1.05f, 1.05f, 1.05f), 0.8f, 1f, 4f, 0.12f);
            // A cushion of moss on the shelf, where the frogs sit.
            int before = b.Count;
            Lump(b, new V3(0.12f, LedgeTop + 0.005f, back - 0.3f), new V3(0.22f, 0.025f, 0.14f), 14, Surface.Moss, MossGreen, 0f, 0f, 2.5f, 0.3f);
            b.TintLast(b.Count - before, MossGreen, 0f);

            // The vine: from the ground up the wall beside the shelf, with leaves all the way.
            var line = new List<V3>();
            var radius = new List<float>();
            const int steps = 14;
            for (int k = 0; k <= steps; k++)
            {
                float t = (float)k / steps;
                float y = 0.005f + t * (LedgeTop + 0.05f);
                line.Add(new V3(-0.32f + 0.05f * (float)Math.Sin(t * 9f), y, back - 0.07f - 0.03f * (float)Math.Sin(t * 5f + 1f)));
                radius.Add(0.034f - 0.014f * t);
            }
            NatureShapes.Tube(b, line, radius, 7, 15, 0.12f, 0.2f, true, true, Surface.Bark, VineGreen, 0f, Surface.CutWood, 0f);
            Leaves(b, line, 16, 0.11f, 21);
            // A few tendrils hanging from the shelf's lip.
            for (int k = 0; k < 3; k++)
            {
                float x = -0.15f + 0.22f * k, len = 0.25f + 0.15f * NatureShapes.Hash(17, k, 1);
                var t2 = new List<V3> { new V3(x, LedgeTop - 0.12f, back - 0.5f), new V3(x + 0.02f, LedgeTop - 0.12f - len * 0.5f, back - 0.49f), new V3(x - 0.01f, LedgeTop - 0.12f - len, back - 0.47f) };
                NatureShapes.Tube(b, t2, new List<float> { 0.01f, 0.008f, 0.005f }, 5, 18 + k, 0f, 0f, false, true, Surface.Stem, VineGreen, 0.6f, Surface.Stem, 0f);
            }
            return b.Build();
        }

        /// <summary>Two branches fixed to the wall with a net of vines strung between them, leafy here and there.</summary>
        public static MeshData VineNet(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float back = sz * 0.5f, half = sx * 0.5f - 0.05f, z = back - 0.09f;
            for (int side = -1; side <= 1; side += 2)
            {
                var line = new List<V3>();
                var radius = new List<float>();
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    line.Add(new V3(side * (half - 0.02f * (float)Math.Sin(t * 6f)), 0.005f + t * (sy - 0.06f), z));
                    radius.Add(0.045f - 0.015f * t);
                }
                NatureShapes.Tube(b, line, radius, 8, 30 + side, 0.15f, 0.3f, true, true, Surface.Bark, White, 0f, Surface.CutWood, 1f);
            }
            // Strands across (sagging a little), and two sets of diagonals.
            var strands = new List<(V3 a, V3 c)>();
            for (int row = 0; row < 4; row++)
            {
                float y = 0.35f + row * 0.4f;
                strands.Add((new V3(-half, y, z - 0.02f), new V3(half, y + 0.03f * (row % 2), z - 0.02f)));
            }
            for (int k = 0; k < 3; k++)
            {
                float x0 = -half + k * half * 0.6f;
                strands.Add((new V3(x0, 0.15f, z - 0.04f), new V3(x0 + half * 0.8f, sy - 0.2f, z - 0.04f)));
                strands.Add((new V3(-x0, 0.15f, z - 0.05f), new V3(-x0 - half * 0.8f, sy - 0.2f, z - 0.05f)));
            }
            int seed = 40;
            foreach (var (a, c) in strands)
            {
                var line = new List<V3>();
                var radius = new List<float>();
                for (int k = 0; k <= 10; k++)
                {
                    float t = k / 10f;
                    var p = a + (c - a) * t;
                    p.Y -= 0.06f * (float)Math.Sin(Math.PI * t);
                    line.Add(p);
                    radius.Add(0.016f);
                }
                NatureShapes.Tube(b, line, radius, 5, seed, 0.1f, 0f, false, false, Surface.Bark, VineGreen, 0.1f, Surface.CutWood, 0f);
                Leaves(b, line, 4, 0.09f, seed + 100);
                seed++;
            }
            return b.Build();
        }

        /// <summary>Where a frog rests in the wall planter, above the piece's base (at scale 1).</summary>
        public const float PlanterSeat = 1.42f;

        /// <summary>A bark pocket on a bark plate, full of ferns, with a twig ladder up its side.</summary>
        public static MeshData WallPlanter(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float back = sz * 0.5f;
            b.Box(new V3(0.05f, PlanterSeat - 0.18f, back - 0.025f), new V3(sx * 0.7f, 0.62f, 0.05f), Surface.Bark, new V3(0.85f, 0.85f, 0.85f), 1f, 1, 0.4f);
            Lump(b, new V3(0.05f, PlanterSeat - 0.14f, back - 0.2f), new V3(0.31f, 0.15f, 0.19f), 50, Surface.Bark, White, 0.5f, 1f, 3f, 0.15f);
            // Dark soil in the top of the pocket.
            b.Box(new V3(0.05f, PlanterSeat, back - 0.2f), new V3(0.5f, 0.02f, 0.3f), Surface.Stone, new V3(0.16f, 0.12f, 0.09f), 0f);
            // Ferns arching up and out of the pocket (never back into the wall).
            for (int k = 0; k < 9; k++)
            {
                float a = (float)(Math.PI * (0.08 + 0.84 * k / 8.0));
                var outDir = new V3((float)Math.Cos(a), 0f, -(float)Math.Sin(a) * 0.8f - 0.2f).Normalised;
                var along = (outDir * 0.75f + new V3(0f, 0.66f, 0f)).Normalised;
                var across = V3.Cross(new V3(0f, 1f, 0f), outDir).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                float len = 0.22f + 0.07f * NatureShapes.Hash(51, k, 1);
                int before = b.Count;
                NatureShapes.Blade(b, new V3(0.05f + outDir.X * 0.08f, PlanterSeat + 0.01f, back - 0.2f + outDir.Z * 0.08f), along, across, up,
                    len, len * 0.32f, 0.5f, 0.05f, White, Surface.Fern, 0.3f, 0.7f, false);
                float shade = 0.85f + 0.3f * NatureShapes.Hash(51, k, 2);
                b.TintLast(b.Count - before, LeafGreen * shade, 0f);
            }
            // The twig ladder.
            float lx = -0.3f, lz = back - 0.16f;
            for (int side = -1; side <= 1; side += 2)
            {
                var rail = new List<V3> { new V3(lx + side * 0.06f, 0.005f, lz), new V3(lx + side * 0.065f, PlanterSeat * 0.5f, lz + 0.01f), new V3(lx + side * 0.06f, PlanterSeat + 0.06f, lz) };
                NatureShapes.Tube(b, rail, new List<float> { 0.016f, 0.015f, 0.013f }, 6, 52 + side, 0.1f, 0.1f, true, true, Surface.Bark, White, 0f, Surface.CutWood, 1f);
            }
            for (float y = 0.16f; y < PlanterSeat; y += 0.17f)
            {
                var rung = new List<V3> { new V3(lx - 0.07f, y, lz - 0.005f), new V3(lx + 0.07f, y + 0.01f, lz - 0.005f) };
                NatureShapes.Tube(b, rung, new List<float> { 0.011f, 0.011f }, 5, 60 + (int)(y * 10f), 0.1f, 0f, true, true, Surface.Bark, White, 0f, Surface.CutWood, 1f);
            }
            return b.Build();
        }

        /// <summary>Small leaves along a vine, on alternating sides.</summary>
        private static void Leaves(ShapeBuilder b, List<V3> line, int count, float size, int seed)
        {
            for (int k = 0; k < count; k++)
            {
                float f = (k + 0.5f) / count * (line.Count - 1);
                int i = Math.Min(line.Count - 2, (int)f);
                var at = line[i] + (line[i + 1] - line[i]) * (f - i);
                var dir = (line[i + 1] - line[i]).Normalised;
                float side = k % 2 == 0 ? 1f : -1f;
                // Out to the side and towards the tank, never into the wall.
                var sideways = V3.Cross(dir, new V3(0f, 0f, 1f)).Normalised * side;
                var along = (sideways * 0.7f + new V3(0f, 0f, -0.55f) + dir * 0.25f).Normalised;
                var across = V3.Cross(along, new V3(0f, 0f, -1f)).Normalised;
                if (across.Length < 0.5f) across = new V3(0f, 1f, 0f);
                var up = V3.Cross(along, across).Normalised;
                if (up.Z > 0f) up = up * -1f;
                float len = size * (0.8f + 0.4f * NatureShapes.Hash(seed, k, 1));
                int before = b.Count;
                NatureShapes.Blade(b, at, along, across, up, len, len * 0.6f, 0.2f, 0.1f, White, Surface.Leaf, 0.2f, 0.5f, true);
                float shade = 0.8f + 0.35f * NatureShapes.Hash(seed, k, 2);
                b.TintLast(b.Count - before, LeafGreen * shade, 0f);
            }
        }

        /// <summary>
        /// A rough rounded lump (a rounded box pushed in and out by noise), centred on c with the
        /// given half sizes. Bigger power = boxier and flatter-topped.
        /// </summary>
        private static void Lump(ShapeBuilder b, V3 c, V3 half, int seed, Surface surface, V3 tint, float w, float paint, float power, float rough)
        {
            const int rows = 10, cols = 18;
            b.BeginPiece();
            int first = b.Count;
            for (int i = 0; i <= rows; i++)
            {
                double lat = -Math.PI / 2 + Math.PI * i / rows;
                for (int j = 0; j <= cols; j++)
                {
                    double lon = 2 * Math.PI * (j % cols) / cols;
                    var d = new V3((float)(Math.Cos(lat) * Math.Cos(lon)), (float)Math.Sin(lat), (float)(Math.Cos(lat) * Math.Sin(lon)));
                    double sum = Math.Pow(Math.Abs(d.X), power) + Math.Pow(Math.Abs(d.Y), power) + Math.Pow(Math.Abs(d.Z), power);
                    var p = d * (float)Math.Pow(sum, -1.0 / power);
                    float bump = 1f + rough * (NatureShapes.Noise3(d * 2.2f + new V3(seed * 1.7f, 0f, 0f), seed) - 0.5f);
                    // Keep the top flat-ish (things sit on it) by bumping the top less.
                    if (d.Y > 0.6f) bump = 1f + (bump - 1f) * 0.3f;
                    var pos = c + new V3(p.X * half.X * bump, p.Y * half.Y * (d.Y > 0.6f ? 1f : bump), p.Z * half.Z * bump);
                    b.Add(pos, d, tint, surface, pos.X + pos.Z, pos.Y, w, paint);
                }
            }
            b.Grid(first, rows + 1, cols + 1);
        }
    }
}
