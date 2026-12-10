using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The path pieces (infrastructure part 2): stepping stones, gravel, paved paths and the
    /// boardwalk. Each runs along its own Z, stands with its walking surface at its size's height,
    /// and reaches a little below y = 0 so it still meets the ground where a path crosses a slope.
    /// </summary>
    public static partial class MadeShapes
    {
        /// <summary>How far below its base a path piece reaches, to tuck into sloping ground.</summary>
        public const float PathSkirt = 0.08f;

        private static readonly V3 EdgingWood = new V3(0.42f, 0.31f, 0.2f);

        /// <summary>The path piece for a kind, in its classic look.</summary>
        public static MeshData PathPiece(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.SteppingStones: return SteppingStones(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.GravelPath: return GravelPath(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.PavedPath: return PavedPath(i.SizeX, i.SizeY, i.SizeZ, PartMaterial.Classic, PartPattern.Running);
                case PartKind.Boardwalk: return Boardwalk(i.SizeX, i.SizeY, i.SizeZ);
                default: return null;
            }
        }

        /// <summary>Two flat, slightly ragged stones, staggered along the path.</summary>
        public static MeshData SteppingStones(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            for (int k = 0; k < 2; k++)
            {
                float cx = (k == 0 ? -1f : 1f) * sx * 0.1f, cz = (k == 0 ? -1f : 1f) * sz * 0.24f;
                float shade = 0.9f + 0.2f * NatureShapes.Hash(31, k, 2);
                FlatStone(b, cx, cz, sx * 0.22f, sz * 0.2f, sy, -PathSkirt, 11 + k, new V3(shade, shade, shade));
            }
            return b.Build();
        }

        /// <summary>Pea gravel on a bed, between two wooden edging boards.</summary>
        public static MeshData GravelPath(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float inner = sx * 0.42f, bed = sy * 0.55f;
            b.Box(new V3(0f, (bed - PathSkirt) * 0.5f, 0f), new V3(inner * 2f, bed + PathSkirt, sz), Surface.Stone, new V3(0.8f, 0.8f, 0.8f), 1f, 2, 0f);
            // Pebbles scattered over the bed, each its own tint.
            for (int k = 0; k < 56; k++)
            {
                float x = (NatureShapes.Hash(57, k, 1) * 2f - 1f) * (inner - 0.02f);
                float z = (NatureShapes.Hash(57, k, 2) * 2f - 1f) * (sz * 0.5f - 0.02f);
                float s = 0.018f + 0.016f * NatureShapes.Hash(57, k, 3);
                float shade = 0.75f + 0.45f * NatureShapes.Hash(57, k, 4);
                var axis = new V3((float)Math.Cos(k * 1.7), 0f, (float)Math.Sin(k * 1.7));
                b.Box(new V3(x, bed + s * 0.3f, z), axis, new V3(0f, 1f, 0f), V3.Cross(axis, new V3(0f, 1f, 0f)),
                    new V3(s * 0.6f, s * 0.35f, s * 0.5f), Surface.Stone, new V3(shade, shade * 0.98f, shade * 0.94f), 1f, 2, 0f);
            }
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * (inner + 0.015f), (sy - PathSkirt) * 0.5f, 0f), new V3(0.03f, sy + PathSkirt, sz), Surface.Planks, EdgingWood, 0f, 2, 0f);
            return b.Build();
        }

        /// <summary>Blocks laid in a pattern between two kerbs; timber is boards laid across instead.</summary>
        public static MeshData PavedPath(float sx, float sy, float sz, PartMaterial material, PartPattern pattern)
        {
            var b = new ShapeBuilder();
            float inner = sx * 0.4f, top = sy * 0.85f;
            if (material == PartMaterial.Timber)
                b.Box(new V3(0f, (top - PathSkirt) * 0.5f, 0f), new V3(inner * 2f, top + PathSkirt, sz), Surface.Planks, White, 1f, 0, 0.1f);
            else
                b.Box(new V3(0f, (top - PathSkirt) * 0.5f, 0f), new V3(inner * 2f, top + PathSkirt, sz), Surface.Blocks, White, 1f, 2,
                    PartMaterials.BlockCode(material, pattern));
            float kerb = (sx * 0.5f - inner);
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * (inner + kerb * 0.5f), (sy - PathSkirt) * 0.5f, 0f), new V3(kerb, sy + PathSkirt, sz), Surface.Stone, new V3(0.62f, 0.62f, 0.6f), 0f, 2, 0f);
            return b.Build();
        }

        /// <summary>Planks laid across two stringers on four posts that reach down to a pond bed.</summary>
        public static MeshData Boardwalk(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            const int boards = 5;
            float gap = 0.008f, board = (sz - gap * boards) / boards, thick = 0.025f;
            for (int k = 0; k < boards; k++)
            {
                float z = -sz * 0.5f + gap * 0.5f + board * 0.5f + k * (board + gap);
                float shade = 0.88f + 0.2f * NatureShapes.Hash(91, k, 1);
                b.Box(new V3(0f, sy - thick * 0.5f, z), new V3(sx, thick, board), Surface.Planks, new V3(shade, shade, shade), 1f, 0, 0f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(new V3(side * sx * 0.36f, sy - thick - 0.025f, 0f), new V3(0.04f, 0.05f, sz), Surface.Planks, new V3(0.7f, 0.7f, 0.7f), 1f, 2, 0f);
                for (int end = -1; end <= 1; end += 2)
                {
                    float postTop = sy - thick - 0.05f, postBottom = -0.45f;
                    b.Box(new V3(side * sx * 0.36f, (postTop + postBottom) * 0.5f, end * sz * 0.38f), new V3(0.05f, postTop - postBottom, 0.05f),
                        Surface.Bark, new V3(0.6f, 0.6f, 0.6f), 1f, 1, 0.3f);
                }
            }
            return b.Build();
        }

        /// <summary>A low, many-sided flat stone with a ragged rim, its top at <paramref name="top"/>.</summary>
        private static void FlatStone(ShapeBuilder b, float cx, float cz, float rx, float rz, float top, float bottom, int seed, V3 tint)
        {
            const int sides = 11;
            var rim = new V3[sides];
            for (int k = 0; k < sides; k++)
            {
                double a = 2.0 * Math.PI * k / sides;
                float wobble = 0.85f + 0.3f * NatureShapes.Hash(seed, k, 5);
                rim[k] = new V3(cx + (float)Math.Cos(a) * rx * wobble, 0f, cz + (float)Math.Sin(a) * rz * wobble);
            }
            var up = new V3(0f, 1f, 0f);
            b.BeginPiece();
            int centre = b.Add(new V3(cx, top, cz), up, tint, Surface.Stone, cx, cz, 0.35f);
            int first = b.Count;
            foreach (var r in rim) b.Add(new V3(r.X, top, r.Z), up, tint, Surface.Stone, r.X, r.Z, 0.35f);
            for (int k = 0; k < sides; k++) b.Tri(centre, first + k, first + (k + 1) % sides);
            // The sides, down into the ground.
            for (int k = 0; k < sides; k++)
            {
                var p0 = rim[k]; var p1 = rim[(k + 1) % sides];
                var outward = new V3((p0.X + p1.X) * 0.5f - cx, 0f, (p0.Z + p1.Z) * 0.5f - cz);
                b.BeginPiece();
                float run = (float)Math.Sqrt((p1.X - p0.X) * (p1.X - p0.X) + (p1.Z - p0.Z) * (p1.Z - p0.Z));
                int s = b.Add(new V3(p0.X, top, p0.Z), outward, tint * 0.9f, Surface.Stone, 0f, top, 0f);
                b.Add(new V3(p1.X, top, p1.Z), outward, tint * 0.9f, Surface.Stone, run, top, 0f);
                b.Add(new V3(p0.X, bottom, p0.Z), outward, tint * 0.9f, Surface.Stone, 0f, bottom, 0f);
                b.Add(new V3(p1.X, bottom, p1.Z), outward, tint * 0.9f, Surface.Stone, run, bottom, 0f);
                b.Tri(s, s + 2, s + 1);
                b.Tri(s + 1, s + 2, s + 3);
            }
        }
    }
}
