using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The wall features (buildable backdrop part 4): a wall waterfall with its basin, a wall cave, a
    /// heated basking rock and a cricket colony. Like the climbing wall pieces they hang on the back
    /// wall: in their own space the wall is at +Z (half their depth back) and they face out towards
    /// -Z. Rock and bark take the part's colour; water, moss and the glow keep their own.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 WaterBlue = new V3(0.62f, 0.8f, 0.92f);
        private static readonly V3 Foam = new V3(0.95f, 0.97f, 1f);
        private static readonly V3 WarmGlow = new V3(1f, 0.45f, 0.15f);

        /// <summary>True for the wall features.</summary>
        public static bool IsWallFeature(PartKind kind) =>
            kind == PartKind.WallWaterfall || kind == PartKind.WallCave || kind == PartKind.BaskingRock || kind == PartKind.CricketColony;

        private static MeshData WallFeature(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.WallWaterfall: return WallWaterfall(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.WallCave: return WallCave(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.BaskingRock: return BaskingRock(i.SizeX, i.SizeY, i.SizeZ);
                default: return CricketColony(i.SizeX, i.SizeY, i.SizeZ);
            }
        }

        /// <summary>The water line in the wall waterfall's basin, above the piece's base (at scale 1).</summary>
        public const float BasinWater = 0.16f;
        /// <summary>The height of the mossy bed inside the wall cave, where frogs curl up (at scale 1).</summary>
        public const float CaveBed = 0.16f;
        /// <summary>Where a frog sits on the basking rock's shelf, above the piece's base (at scale 1).</summary>
        public const float BaskTop = 1.02f;

        /// <summary>A rock face with a lip at the top; a sheet of water falls from it into a stone basin at the foot.</summary>
        public static MeshData WallWaterfall(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float back = sz * 0.5f;
            // The rock behind the water, and the lip the water pours over.
            Lump(b, new V3(0f, sy * 0.5f, back - 0.07f), new V3(sx * 0.46f, sy * 0.48f, 0.065f), 70, Surface.Stone, White, 0.35f, 1f, 3f, 0.14f);
            Lump(b, new V3(0f, sy - 0.22f, back - 0.2f), new V3(sx * 0.3f, 0.1f, 0.14f), 71, Surface.Stone, new V3(1.05f, 1.05f, 1.05f), 0.5f, 1f, 3.5f, 0.12f);
            // The basin: a ring of rounded stones round a pool, at the foot.
            for (int k = 0; k < 7; k++)
            {
                float a = (float)(Math.PI * (k / 6.0));
                var c = new V3((float)Math.Cos(a) * sx * 0.38f, 0.12f, back - 0.36f - (float)Math.Sin(a) * 0.3f);
                float r = 0.1f + 0.03f * NatureShapes.Hash(72, k, 1);
                Lump(b, c, new V3(r * 1.3f, 0.1f, r), 73 + k, Surface.Stone, new V3(0.9f, 0.9f, 0.9f), 0.4f, 1f, 2.2f, 0.2f);
            }
            b.Box(new V3(0f, 0.04f, back - 0.36f), new V3(sx * 0.7f, 0.08f, 0.5f), Surface.Stone, new V3(0.45f, 0.45f, 0.45f), 1f);
            // The pool's surface, and the falling sheet of water (wider and whiter at the foot).
            b.Box(new V3(0f, BasinWater, back - 0.36f), new V3(sx * 0.62f, 0.01f, 0.46f), Surface.Plastic, WaterBlue, 0f);
            const int across = 6, down = 16;
            b.BeginPiece();
            int first = b.Count;
            float top = sy - 0.3f;
            for (int i = 0; i < down; i++)
            {
                float t = i / (float)(down - 1);
                float y = top - t * (top - BasinWater);
                for (int j = 0; j < across; j++)
                {
                    float u = j / (float)(across - 1);
                    float spread = 0.16f + 0.12f * t;
                    float x = (u - 0.5f) * 2f * spread;
                    // Out from the lip in a curve, then straight down into the pool.
                    float z = back - 0.32f - 0.12f * (float)Math.Sqrt(t) - (float)Math.Sin(u * Math.PI) * 0.02f;
                    bool white = t > 0.85f;
                    float ripple = 0.9f + 0.1f * (float)Math.Sin(y * 11f + u * 7f);
                    b.Add(new V3(x, y, z), new V3(0f, 0f, -1f), white ? Foam : WaterBlue * ripple, Surface.Plastic, x, y, 0f, 0f);
                }
            }
            b.Grid(first, down, across);
            // A little foam where it lands, and moss round the rock.
            int before = b.Count;
            NatureShapes.Ball(b, 5, 9, u => new V3(u.X * 0.22f, BasinWater + 0.02f + Math.Max(0f, u.Y) * 0.05f, back - 0.42f + u.Z * 0.12f), Surface.Plastic, 0f, 74);
            b.TintLast(b.Count - before, Foam, 0f);
            for (int k = 0; k < 4; k++)
            {
                float x = (k < 2 ? -1f : 1f) * sx * (0.3f + 0.08f * (k % 2));
                before = b.Count;
                Lump(b, new V3(x, 0.4f + 0.45f * k, back - 0.14f), new V3(0.13f, 0.06f, 0.05f), 80 + k, Surface.Moss, MossGreen, 0f, 0f, 2.5f, 0.3f);
                b.TintLast(b.Count - before, MossGreen, 0f);
            }
            return b.Build();
        }

        /// <summary>A rock arch at the foot of the wall over a dark hollow, with moss on top.</summary>
        public static MeshData WallCave(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float back = sz * 0.5f;
            // The dark back of the hollow, then the two sides and the roof.
            b.Box(new V3(0f, sy * 0.45f, back - 0.03f), new V3(sx * 0.9f, sy * 0.9f, 0.05f), Surface.Stone, new V3(0.25f, 0.24f, 0.23f), 1f);
            Lump(b, new V3(-sx * 0.35f, sy * 0.44f, back - sz * 0.45f), new V3(sx * 0.15f, sy * 0.38f, sz * 0.36f), 90, Surface.Stone, White, 0.4f, 1f, 2.4f, 0.2f);
            Lump(b, new V3(sx * 0.35f, sy * 0.43f, back - sz * 0.45f), new V3(sx * 0.15f, sy * 0.37f, sz * 0.36f), 91, Surface.Stone, new V3(0.95f, 0.95f, 0.95f), 0.4f, 1f, 2.4f, 0.2f);
            Lump(b, new V3(0f, sy - 0.17f, back - sz * 0.45f), new V3(sx * 0.48f, 0.16f, sz * 0.38f), 92, Surface.Stone, new V3(1.05f, 1.05f, 1.05f), 0.6f, 1f, 3f, 0.15f);
            // A shadowy floor inside, and moss over the roof.
            b.Box(new V3(0f, 0.01f, back - sz * 0.42f), new V3(sx * 0.42f, 0.02f, sz * 0.7f), Surface.Stone, new V3(0.3f, 0.28f, 0.26f), 1f);
            int before = b.Count;
            Lump(b, new V3(0.05f, sy - 0.03f, back - sz * 0.45f), new V3(sx * 0.36f, 0.04f, sz * 0.3f), 93, Surface.Moss, MossGreen, 0f, 0f, 2.5f, 0.3f);
            b.TintLast(b.Count - before, MossGreen, 0f);
            // A low mossy bed of rock inside, where frogs curl up out of sight.
            Lump(b, new V3(0.05f, CaveBed * 0.5f, back - sz * 0.32f), new V3(sx * 0.2f, CaveBed * 0.5f, sz * 0.2f), 94, Surface.Stone, new V3(0.7f, 0.7f, 0.7f), 0.3f, 1f, 3f, 0.1f);
            before = b.Count;
            Lump(b, new V3(0.05f, CaveBed, back - sz * 0.32f), new V3(sx * 0.17f, 0.02f, sz * 0.17f), 95, Surface.Moss, MossGreen, 0f, 0f, 2.5f, 0.3f);
            b.TintLast(b.Count - before, MossGreen * 0.8f, 0f);
            return b.Build();
        }

        /// <summary>Stepped rocks up to a flat shelf, with the warm glow of a heating cable under its lip.</summary>
        public static MeshData BaskingRock(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float back = sz * 0.5f;
            Lump(b, new V3(0f, sy * 0.5f, back - 0.06f), new V3(sx * 0.46f, sy * 0.48f, 0.055f), 100, Surface.Stone, new V3(0.9f, 0.9f, 0.9f), 0.3f, 1f, 3f, 0.12f);
            // Steps up on the left, then the shelf.
            Lump(b, new V3(-sx * 0.3f, 0.17f, back - 0.4f), new V3(0.17f, 0.17f, 0.2f), 101, Surface.Stone, White, 0.4f, 1f, 2.6f, 0.2f);
            Lump(b, new V3(-sx * 0.27f, 0.55f, back - 0.3f), new V3(0.15f, 0.15f, 0.17f), 102, Surface.Stone, White, 0.4f, 1f, 2.6f, 0.2f);
            Lump(b, new V3(0.06f, BaskTop - 0.1f, back - 0.3f), new V3(sx * 0.4f, 0.1f, 0.28f), 103, Surface.Stone, new V3(1.08f, 1.05f, 1f), 0.6f, 1f, 4f, 0.1f);
            // The heating cable's glow under the shelf's front lip.
            b.Box(new V3(0.06f, BaskTop - 0.22f, back - 0.52f), new V3(sx * 0.6f, 0.025f, 0.025f), Surface.Glow, WarmGlow, 0f);
            return b.Build();
        }

        /// <summary>A bark box with breathing holes, a lid and a twig ramp down to the ground for the crickets.</summary>
        public static MeshData CricketColony(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float back = sz * 0.5f, boxY = sy * 0.62f;
            b.Box(new V3(0f, boxY, back - sz * 0.42f), new V3(sx * 0.9f, sy * 0.55f, sz * 0.8f), Surface.Bark, White, 1f, 1, 0.3f);
            b.Box(new V3(0f, boxY + sy * 0.29f, back - sz * 0.42f), new V3(sx * 0.98f, 0.05f, sz * 0.86f), Surface.Planks, new V3(0.8f, 0.8f, 0.8f), 1f);
            // Breathing holes and the door the crickets come out of.
            for (int k = 0; k < 6; k++)
            {
                float x = -sx * 0.28f + (k % 3) * sx * 0.28f, y = boxY + 0.08f + (k / 3) * 0.12f;
                b.Box(new V3(x, y, back - sz * 0.83f), new V3(0.05f, 0.05f, 0.01f), Surface.Stone, new V3(0.08f, 0.07f, 0.06f), 0f);
            }
            b.Box(new V3(sx * 0.22f, boxY - sy * 0.2f, back - sz * 0.83f), new V3(0.12f, 0.1f, 0.01f), Surface.Stone, new V3(0.06f, 0.05f, 0.04f), 0f);
            // The twig ramp from the door down to the ground.
            var ramp = new List<V3> { new V3(sx * 0.22f, boxY - sy * 0.26f, back - sz * 0.84f), new V3(sx * 0.3f, boxY * 0.45f, back - sz * 0.9f), new V3(sx * 0.38f, 0.01f, back - sz * 0.98f) };
            NatureShapes.Tube(b, ramp, new List<float> { 0.025f, 0.022f, 0.02f }, 6, 110, 0.1f, 0.1f, true, true, Surface.Bark, White, 0f, Surface.CutWood, 1f);
            return b.Build();
        }
    }
}
