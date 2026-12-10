using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// What a build piece is made of (infrastructure part 1). Classic is the look each piece always
    /// had: a dry-stone wall, wooden posts, decks and ramps, and a natural stone slab.
    /// </summary>
    public enum PartMaterial : byte
    {
        Classic = 0,
        Brick = 1,
        Cobble = 2,
        Slate = 3,
        Timber = 4,
    }

    /// <summary>How blocks, bricks and paving are laid.</summary>
    public enum PartPattern : byte
    {
        /// <summary>Each row shifted half a block, like most brick walls.</summary>
        Running = 0,
        /// <summary>Blocks straight on top of each other, in a neat grid.</summary>
        Stacked = 1,
        /// <summary>Zig-zag rows of blocks at right angles.</summary>
        Herringbone = 2,
        /// <summary>Pairs of blocks turning one way, then the other, like a woven basket.</summary>
        Basket = 3,
    }

    /// <summary>What a material is and looks like.</summary>
    public sealed class MaterialInfo
    {
        public PartMaterial Material;
        public string Name;
        /// <summary>Plain words for the build panel.</summary>
        public string Description;
        /// <summary>Its natural colour.</summary>
        public byte R, G, B;
        /// <summary>Price compared to the classic piece in money mode.</summary>
        public float CostFactor = 1f;
        /// <summary>Laid in blocks, so it takes a pattern (timber is boards, so it does not).</summary>
        public bool Blocks;
    }

    /// <summary>
    /// The materials and patterns, and which pieces take them. The choice is saved with each part
    /// (save version 19) and travels in blueprints and share files. No Unity code.
    /// </summary>
    public static class PartMaterials
    {
        public static readonly MaterialInfo[] All =
        {
            new MaterialInfo { Material = PartMaterial.Classic, Name = "Classic", Description = "The piece's own look: dry stone for walls, wood for posts, decks and ramps, a natural stone slab.", CostFactor = 1f },
            new MaterialInfo { Material = PartMaterial.Brick, Name = "Brick", Description = "Small fired-clay bricks with pale mortar.", R = 166, G = 82, B = 60, CostFactor = 1.2f, Blocks = true },
            new MaterialInfo { Material = PartMaterial.Cobble, Name = "Cobble", Description = "Rounded grey cobbles, a little uneven.", R = 128, G = 124, B = 116, CostFactor = 1.1f, Blocks = true },
            new MaterialInfo { Material = PartMaterial.Slate, Name = "Slate", Description = "Thin dark slates in long layers.", R = 78, G = 84, B = 92, CostFactor = 1.4f, Blocks = true },
            new MaterialInfo { Material = PartMaterial.Timber, Name = "Timber", Description = "Sawn wooden boards.", R = 150, G = 112, B = 72, CostFactor = 1f },
        };

        public static readonly string[] PatternNames = { "Running", "Stacked", "Herringbone", "Basket" };

        public const int PatternCount = 4;

        public static MaterialInfo Info(PartMaterial m) => All[(int)m < All.Length ? (int)m : 0];

        /// <summary>The pieces that can be made of other materials (walls of every kind, posts, slabs, decks, ramps, paved paths, steps and the structures; not the single brick).</summary>
        public static bool Takes(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Wall: case PartKind.Pillar: case PartKind.Slab: case PartKind.Platform: case PartKind.Ramp:
                case PartKind.PavedPath:
                case PartKind.TallWall: case PartKind.RetainingWall: case PartKind.ArchedWall: case PartKind.RuinedWall: case PartKind.Steps:
                case PartKind.Column: case PartKind.Roof: case PartKind.Bridge: case PartKind.Well: case PartKind.Archway: case PartKind.Tower:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True when the piece is laid in blocks, so its pattern shows (the classic stone wall too).</summary>
        public static bool ShowsPattern(PartKind kind, PartMaterial material)
        {
            if (!Takes(kind)) return false;
            if (material == PartMaterial.Classic) return kind == PartKind.Wall || kind == PartKind.PavedPath || MadeShapes.IsWallKind(kind)
                    || (MadeShapes.IsStructureKind(kind) && kind != PartKind.Column);
            return Info(material).Blocks;
        }

        /// <summary>The natural colour of a piece in a material.</summary>
        public static void NaturalColour(PartKind kind, PartMaterial material, out byte r, out byte g, out byte b)
        {
            if (material == PartMaterial.Classic || !Takes(kind))
            {
                var p = Parts.Info(kind);
                r = p.R; g = p.G; b = p.B;
                return;
            }
            var m = Info(material);
            r = m.R; g = m.G; b = m.B;
        }

        /// <summary>A material and pattern this game knows and the piece can take; anything else becomes Classic, Running.</summary>
        public static void Clean(PlacedPart p)
        {
            if (!Takes(p.Kind) || (int)p.Material >= All.Length) p.Material = PartMaterial.Classic;
            if ((int)p.Pattern >= PatternCount || !ShowsPattern(p.Kind, p.Material)) p.Pattern = PartPattern.Running;
        }

        /// <summary>True when a part is not in its classic look (so files need to carry the choice).</summary>
        public static bool IsCustom(PlacedPart p) => p.Material != PartMaterial.Classic || p.Pattern != PartPattern.Running;

        /// <summary>A short description for the inspector, such as "Brick, herringbone".</summary>
        public static string Describe(PlacedPart p)
        {
            string s = Info(p.Material).Name;
            if (ShowsPattern(p.Kind, p.Material)) s += ", " + PatternNames[(int)p.Pattern].ToLowerInvariant();
            return s;
        }

        /// <summary>
        /// The block layout code the Nature shader reads from a Blocks surface's extra w: the pattern
        /// (0 to 3) plus a tenth for each block size (0 dry stone, 1 brick, 2 cobble, 3 slate).
        /// </summary>
        public static float BlockCode(PartMaterial material, PartPattern pattern)
        {
            int size;
            switch (material)
            {
                case PartMaterial.Brick: size = 1; break;
                case PartMaterial.Cobble: size = 2; break;
                case PartMaterial.Slate: size = 3; break;
                default: size = 0; break;
            }
            return (int)pattern + 0.1f * size;
        }

        /// <summary>Reads a block code back (for tests and the shader preview).</summary>
        public static void FromBlockCode(float code, out int pattern, out int size)
        {
            pattern = (int)Math.Floor(code + 0.01f);
            size = (int)Math.Round((code - pattern) * 10f);
        }
    }
}
