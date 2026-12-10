using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The walls, posts, slabs, decks and ramps in each material and pattern (infrastructure part 1).
    /// Every shape keeps the piece's size box from <see cref="Parts"/> and stands on y = 0, so
    /// snapping, stacking and the frogs' paths work the same whatever it is made of.
    /// </summary>
    public static partial class MadeShapes
    {
        /// <summary>
        /// A piece in a material, or null when its classic look is the usual shape (the natural slab
        /// and the classic wooden pieces are drawn as they always were).
        /// </summary>
        public static MeshData Piece(PartKind kind, PartMaterial material, PartPattern pattern)
        {
            if (!PartMaterials.Takes(kind)) return null;
            var i = Parts.Info(kind);
            float code = PartMaterials.BlockCode(material, pattern);
            bool blocks = PartMaterials.Info(material).Blocks;
            switch (kind)
            {
                case PartKind.Wall:
                    if (material == PartMaterial.Timber) return BoardWall(i.SizeX, i.SizeY, i.SizeZ);
                    return Wall(i.SizeX, i.SizeY, i.SizeZ, code, material != PartMaterial.Classic);
                case PartKind.Pillar:
                    return blocks ? BlockPillar(i.SizeX, i.SizeY, code) : null;
                case PartKind.Slab:
                    if (blocks) return PavingSlab(i.SizeX, i.SizeY, i.SizeZ, code);
                    return material == PartMaterial.Timber ? BoardSlab(i.SizeX, i.SizeY, i.SizeZ) : null;
                case PartKind.Platform:
                    return blocks ? PavingSlab(i.SizeX, i.SizeY, i.SizeZ, code) : null;
                case PartKind.Ramp:
                    return blocks ? PavedRamp(i.SizeX, i.SizeY, i.SizeZ, code) : null;
                case PartKind.PavedPath:
                    return PavedPath(i.SizeX, i.SizeY, i.SizeZ, material, pattern);
                case PartKind.TallWall: case PartKind.RetainingWall: case PartKind.ArchedWall: case PartKind.RuinedWall: case PartKind.Steps:
                    return WallPiece(kind, material, pattern);
                case PartKind.Column: case PartKind.Roof: case PartKind.Bridge: case PartKind.Well: case PartKind.Archway: case PartKind.Tower:
                    return StructurePiece(kind, material, pattern);
                default:
                    return null;
            }
        }

        /// <summary>A wall of blocks under a row of capstones. code = the block layout (see <see cref="PartMaterials.BlockCode"/>).</summary>
        public static MeshData Wall(float sx, float sy, float sz, float code, bool blockCap)
        {
            var b = new ShapeBuilder();
            float cap = 0.05f;
            b.Box(new V3(0f, (sy - cap) * 0.5f, 0f), new V3(sx, sy - cap, sz), Surface.Blocks, White, 1f, 1, code);
            if (blockCap)
                // Bricks, cobbles and slates get a coping course of the same material laid on edge.
                b.Box(new V3(0f, sy - cap * 0.5f, 0f), new V3(sx + 0.02f, cap, sz + 0.03f), Surface.Blocks, new V3(0.88f, 0.88f, 0.88f), 1f, 1,
                    PartMaterials.BlockCode(PartMaterial.Classic, PartPattern.Stacked) + (code - (float)Math.Floor(code + 0.01f)));
            else
                b.Box(new V3(0f, sy - cap * 0.5f, 0f), new V3(sx + 0.02f, cap, sz + 0.04f), Surface.Stone, new V3(1.08f, 1.08f, 1.08f), 1f, 0);
            return b.Build();
        }

        /// <summary>A wall of upright boards between two rails, with a capping board.</summary>
        public static MeshData BoardWall(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float cap = 0.04f;
            b.Box(new V3(0f, (sy - cap) * 0.5f, 0f), new V3(sx, sy - cap, sz * 0.7f), Surface.Planks, White, 1f, 1, 0.1f);
            for (int side = -1; side <= 1; side += 2)
                foreach (float y in new[] { sy * 0.2f, sy * 0.7f })
                    b.Box(new V3(0f, y, side * sz * 0.42f), new V3(sx, 0.06f, sz * 0.16f), Surface.Planks, new V3(0.8f, 0.8f, 0.8f), 1f, 0);
            b.Box(new V3(0f, sy - cap * 0.5f, 0f), new V3(sx + 0.02f, cap, sz + 0.02f), Surface.Planks, new V3(0.9f, 0.9f, 0.9f), 1f, 0);
            return b.Build();
        }

        /// <summary>A square column of blocks with a flat cap stone.</summary>
        public static MeshData BlockPillar(float sx, float sy, float code)
        {
            var b = new ShapeBuilder();
            float cap = 0.04f;
            b.Box(new V3(0f, (sy - cap) * 0.5f, 0f), new V3(sx * 0.9f, sy - cap, sx * 0.9f), Surface.Blocks, White, 1f, 1, code);
            b.Box(new V3(0f, sy - cap * 0.5f, 0f), new V3(sx, cap, sx), Surface.Stone, new V3(1.05f, 1.05f, 1.05f), 1f, 0);
            return b.Build();
        }

        /// <summary>A flat square of paving: blocks on top laid in the pattern, a plain edge course round the sides.</summary>
        public static MeshData PavingSlab(float sx, float sy, float sz, float code)
        {
            var b = new ShapeBuilder();
            // vAxis 2 puts the top face's u along X and v along Z, so the pattern lies flat.
            b.Box(new V3(0f, sy * 0.5f, 0f), new V3(sx, sy, sz), Surface.Blocks, White, 1f, 2, code);
            return b.Build();
        }

        /// <summary>A flat stone-sized bed of boards.</summary>
        public static MeshData BoardSlab(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, sy * 0.5f, 0f), new V3(sx, sy, sz), Surface.Planks, White, 1f, 2, 0.12f);
            return b.Build();
        }

        /// <summary>A sloping paved ramp from the ground at the back up to the top at the front, on a solid wedge.</summary>
        public static MeshData PavedRamp(float sx, float sy, float sz, float code)
        {
            var b = new ShapeBuilder();
            float length = (float)Math.Sqrt(sz * sz + sy * sy);
            var az = new V3(0f, sy, sz) * (1f / length);
            var ax = new V3(1f, 0f, 0f);
            var ay = V3.Cross(az, ax);
            float thick = 0.03f;
            b.Box(new V3(0f, sy * 0.5f, 0f) - ay * (thick * 0.5f), ax, ay, az, new V3(sx * 0.5f, thick * 0.5f, length * 0.5f), Surface.Blocks, White, 1f, 2, code);
            // Three stepped blocks underneath, so it does not look like a floating board from the side.
            for (int k = 0; k < 3; k++)
            {
                float z0 = -sz * 0.5f + sz * (k + 1) / 4f, h = sy * (k + 1) / 4f - thick;
                if (h <= 0.01f) continue;
                b.Box(new V3(0f, h * 0.5f, z0 + sz * 0.125f), new V3(sx * 0.96f, h, sz * 0.25f), Surface.Blocks, new V3(0.85f, 0.85f, 0.85f), 1f, 1, code);
            }
            return b.Build();
        }
    }
}
