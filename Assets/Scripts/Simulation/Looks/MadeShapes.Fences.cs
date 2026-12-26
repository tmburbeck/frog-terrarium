using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The fence pieces (infrastructure part 3): picket fence, rail fence, iron railings, hedge and
    /// gate. Each is long along its own X like a wall, stands on y = 0 and has a post at each end, so
    /// pieces laid end to end share their posts. Painted parts take the player's colour.
    /// </summary>
    public static partial class MadeShapes
    {
        public static bool IsFence(PartKind kind)
            => kind == PartKind.PicketFence || kind == PartKind.RailFence || kind == PartKind.IronFence || kind == PartKind.Hedge || kind == PartKind.Gate
            || kind == PartKind.WattleFence || kind == PartKind.BambooFence;

        /// <summary>The fence piece for a kind.</summary>
        public static MeshData FencePiece(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.PicketFence: return PicketFence(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.RailFence: return RailFence(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.IronFence: return IronFence(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Hedge: return Hedge(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Gate: return Gate(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.WattleFence: return WattleFence(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.BambooFence: return BambooFence(i.SizeX, i.SizeY, i.SizeZ);
                default: return null;
            }
        }

        /// <summary>A square post with a little pyramid-ish cap, centred at x.</summary>
        private static void FencePost(ShapeBuilder b, float x, float height, float width, Surface surface, float paint)
        {
            b.Box(new V3(x, height * 0.5f, 0f), new V3(width, height, width), surface, White, paint, 1, 0f);
            b.Box(new V3(x, height + 0.008f, 0f), new V3(width * 1.25f, 0.016f, width * 1.25f), surface, new V3(0.92f, 0.92f, 0.92f), paint, 0, 0f);
        }

        /// <summary>A small square turned 45° about the run's axis: the point of a picket or a spear tip.</summary>
        private static void Point(ShapeBuilder b, V3 centre, float size, float thick, Surface surface, V3 tint, float paint)
        {
            const float r = 0.70710678f;
            b.Box(centre, new V3(r, r, 0f), new V3(-r, r, 0f), new V3(0f, 0f, 1f), new V3(size * 0.5f, size * 0.5f, thick * 0.5f), surface, tint, paint, 1, 0f);
        }

        /// <summary>Pointed pickets nailed to two rails between end posts.</summary>
        public static MeshData PicketFence(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float post = 0.055f;
            for (int end = -1; end <= 1; end += 2) FencePost(b, end * (sx * 0.5f - post * 0.5f), sy, post, Surface.Planks, 1f);
            float inner = sx - 2f * post;
            for (int k = 0; k < 2; k++)
                b.Box(new V3(0f, sy * (k == 0 ? 0.25f : 0.72f), -sz * 0.2f), new V3(inner, 0.03f, 0.018f), Surface.Planks, new V3(0.9f, 0.9f, 0.9f), 1f, 0, 0f);
            const int pickets = 8;
            float width = 0.055f, gap = (inner - pickets * width) / pickets;
            for (int k = 0; k < pickets; k++)
            {
                float x = -inner * 0.5f + gap * 0.5f + width * 0.5f + k * (width + gap);
                float shade = 0.94f + 0.1f * NatureShapes.Hash(131, k, 1);
                float top = sy - 0.035f;
                b.Box(new V3(x, (top + 0.01f) * 0.5f, sz * 0.15f), new V3(width, top - 0.01f, 0.016f), Surface.Planks, new V3(shade, shade, shade), 1f, 1, 0f);
                Point(b, new V3(x, top, sz * 0.15f), width * 0.7071f, 0.016f, Surface.Planks, new V3(shade, shade, shade), 1f);
            }
            return b.Build();
        }

        /// <summary>Split rails between round posts, each rail a little crooked.</summary>
        public static MeshData RailFence(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float post = 0.035f;
            for (int end = -1; end <= 1; end += 2)
                Rod(b, new V3(end * (sx * 0.5f - post), -0.03f, 0f), new V3(end * (sx * 0.5f - post), sy, 0f), post, Surface.Bark, White, 1f, 8);
            for (int k = 0; k < 3; k++)
            {
                float y = sy * (0.3f + 0.28f * k);
                float sag = 0.012f * (NatureShapes.Hash(137, k, 1) - 0.5f), twist = 0.01f * (NatureShapes.Hash(137, k, 2) - 0.5f);
                float shade = 0.85f + 0.2f * NatureShapes.Hash(137, k, 3);
                Rod(b, new V3(-sx * 0.5f + post * 0.4f, y + sag, twist), new V3(sx * 0.5f - post * 0.4f, y - sag, -twist), 0.016f, Surface.Bark, new V3(shade, shade, shade), 1f, 6);
            }
            return b.Build();
        }

        /// <summary>Iron bars with spear tips between square posts topped with balls.</summary>
        public static MeshData IronFence(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float post = 0.04f;
            for (int end = -1; end <= 1; end += 2)
            {
                float x = end * (sx * 0.5f - post * 0.5f);
                FencePost(b, x, sy - 0.03f, post, Surface.Metal, 1f);
                NatureShapes.Ball(b, 6, 8, u => new V3(x, sy - 0.005f, 0f) + u * 0.022f, Surface.Metal, 1f, 0);
            }
            float inner = sx - 2f * post;
            for (int k = 0; k < 2; k++)
                b.Box(new V3(0f, k == 0 ? 0.05f : sy - 0.09f, 0f), new V3(inner, 0.015f, 0.02f), Surface.Metal, White, 1f, 0, 0f);
            const int bars = 11;
            for (int k = 0; k < bars; k++)
            {
                float x = -inner * 0.5f + inner * (k + 0.5f) / bars;
                float top = sy - 0.05f;
                Rod(b, new V3(x, 0.02f, 0f), new V3(x, top, 0f), 0.006f, Surface.Metal, White, 1f, 6);
                Point(b, new V3(x, top + 0.008f, 0f), 0.02f, 0.008f, Surface.Metal, White, 1f);
            }
            return b.Build();
        }

        /// <summary>A clipped hedge: a few overlapping leafy lumps over short woody stems.</summary>
        public static MeshData Hedge(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            for (int k = 0; k < 4; k++)
            {
                float x = -sx * 0.375f + sx * 0.25f * k;
                Rod(b, new V3(x, -0.02f, 0f), new V3(x, sy * 0.3f, 0f), 0.012f, Surface.Bark, new V3(0.55f, 0.5f, 0.45f), 0f, 5);
            }
            // The main body, then lumps along the top and sides that break up its outline.
            b.Box(new V3(0f, sy * 0.52f, 0f), new V3(sx * 0.96f, sy * 0.72f, sz * 0.8f), Surface.Moss, White, 1f, 2, 0f);
            for (int k = 0; k < 10; k++)
            {
                float x = -sx * 0.45f + sx * 0.9f * (k + 0.5f) / 10f + (NatureShapes.Hash(149, k, 1) - 0.5f) * sx * 0.06f;
                float h = sy * (0.3f + 0.12f * NatureShapes.Hash(149, k, 2));
                float d = sz * (0.86f + 0.14f * NatureShapes.Hash(149, k, 3));
                float wdt = sx * (0.13f + 0.05f * NatureShapes.Hash(149, k, 4));
                float shade = 0.85f + 0.25f * NatureShapes.Hash(149, k, 5);
                float y = sy - h * 0.5f - 0.01f * NatureShapes.Hash(149, k, 6);
                b.Box(new V3(x, y, (NatureShapes.Hash(149, k, 7) - 0.5f) * (sz - d)), new V3(wdt, h, d), Surface.Moss, new V3(shade, shade, shade), 1f, 2, 0f);
                // A second, lower lump on alternate sides, so the sides are not flat either.
                float side = (k & 1) == 0 ? 1f : -1f;
                b.Box(new V3(x, sy * 0.4f, side * sz * 0.08f), new V3(wdt * 1.1f, sy * 0.35f, sz * 0.86f), Surface.Moss, new V3(shade * 0.92f, shade * 0.92f, shade * 0.92f), 1f, 2, 0f);
            }
            return b.Build();
        }

        /// <summary>Two posts and a picket door with a Z brace and a latch, standing a little off the ground.</summary>
        public static MeshData Gate(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float post = 0.06f;
            for (int end = -1; end <= 1; end += 2) FencePost(b, end * (sx * 0.5f - post * 0.5f), sy - 0.01f, post, Surface.Planks, 1f);
            float inner = sx - 2f * post - 0.03f, bottom = 0.04f, top = sy - 0.02f;
            float low = bottom + 0.05f, high = top - 0.09f;
            for (int k = 0; k < 2; k++)
                b.Box(new V3(0f, k == 0 ? low : high, -sz * 0.2f), new V3(inner, 0.035f, 0.02f), Surface.Planks, new V3(0.9f, 0.9f, 0.9f), 1f, 0, 0f);
            // The brace from the bottom on the hinge side up to the top on the latch side.
            float dx = inner - 0.08f, dy = high - low, len = (float)Math.Sqrt(dx * dx + dy * dy);
            var along = new V3(dx / len, dy / len, 0f);
            var across = new V3(-dy / len, dx / len, 0f);
            b.Box(new V3(0f, (low + high) * 0.5f, -sz * 0.2f), along, across, new V3(0f, 0f, 1f), new V3(len * 0.5f, 0.016f, 0.01f), Surface.Planks, new V3(0.85f, 0.85f, 0.85f), 1f, 0, 0f);
            const int pickets = 7;
            float width = 0.06f, gap = (inner - pickets * width) / pickets;
            for (int k = 0; k < pickets; k++)
            {
                float x = -inner * 0.5f + gap * 0.5f + width * 0.5f + k * (width + gap);
                float h = top - 0.035f - 0.03f * (float)Math.Cos((k - (pickets - 1) * 0.5f) / (pickets - 1) * Math.PI); // a gentle dip in the middle
                b.Box(new V3(x, (h + bottom) * 0.5f, sz * 0.15f), new V3(width, h - bottom, 0.016f), Surface.Planks, White, 1f, 1, 0f);
                Point(b, new V3(x, h, sz * 0.15f), width * 0.7071f, 0.016f, Surface.Planks, White, 1f);
            }
            // The latch.
            b.Box(new V3(inner * 0.5f - 0.01f, (low + high) * 0.5f, sz * 0.4f), new V3(0.05f, 0.012f, 0.012f), Surface.Metal, DarkSteel, 0f, 0, 0f);
            return b.Build();
        }
    }
}
