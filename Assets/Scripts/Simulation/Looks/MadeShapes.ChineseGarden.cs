using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 3, the Chinese garden: a six-sided pavilion, a moon gate wall, a
    /// zigzag bridge, a Great Wall section and its watchtower. Inspired by Chinese garden and
    /// wall styles; front at -Z, standing on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 TileGrey = new V3(0.26f, 0.3f, 0.34f);

        /// <summary>The pavilion's bench seats and its floor, at scale 1.</summary>
        public const float PavilionFloor = 0.1f, PavilionBench = 0.212f;

        /// <summary>
        /// A six-sided garden pavilion (inspired by Chinese garden pavilions): a stone base with steps,
        /// red columns and benches, a carved beam band and a swept roof rising to a gold finial.
        /// Frogs sit on the benches inside.
        /// </summary>
        public static MeshData Pavilion(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.42f, baseH = 0.1f, colH = sy * 0.48f;
            var stone = new V3(0.78f, 0.76f, 0.72f);
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, baseH }, new[] { r + 0.06f, r + 0.06f }, 6, Surface.Stone, stone, 0f, 0f, false);
            Lathe(b, new V3(0f, baseH - 0.001f, 0f), new[] { 0f, 0.0005f }, new[] { r + 0.06f, 0.0005f }, 6, Surface.Stone, stone, 0f);
            // Two steps up at the front.
            for (int k = 0; k < 2; k++)
                b.Box(new V3(0f, baseH * (1 - k * 0.5f) * 0.5f, -(r + 0.06f) * 0.866f - 0.04f - k * 0.04f), new V3(0.3f, baseH * (1 - k * 0.5f), 0.08f), Surface.Stone, stone * 0.95f, 0f, 1);
            var red = White;
            var green = new V3(0.2f, 0.42f, 0.36f);
            var corners = new V3[6];
            for (int k = 0; k < 6; k++)
            {
                double a = Math.PI / 6 + Math.PI / 3 * k;
                corners[k] = new V3((float)Math.Sin(a) * r, 0f, (float)Math.Cos(a) * r);
                Rod(b, corners[k] + new V3(0f, baseH, 0f), corners[k] + new V3(0f, baseH + colH, 0f), 0.025f, Surface.Planks, red, 1f, 10);
            }
            for (int k = 0; k < 6; k++)
            {
                var p = corners[k]; var q = corners[(k + 1) % 6];
                var mid = (p + q) * 0.5f;
                var along = (q - p).Normalised;
                var outward = mid.Normalised;
                float len = (q - p).Length;
                // Beam band under the roof (green with a red edge), and benches on all but the front.
                b.Box(mid + new V3(0f, baseH + colH - 0.04f, 0f), along, new V3(0f, 1f, 0f), outward, new V3(len * 0.5f, 0.04f, 0.018f), Surface.Planks, green, 0f, 0);
                b.Box(mid + new V3(0f, baseH + colH - 0.1f, 0f), along, new V3(0f, 1f, 0f), outward, new V3(len * 0.5f, 0.02f, 0.012f), Surface.Planks, red, 1f, 0);
                if (Math.Abs(mid.X) < 0.01f && mid.Z < 0f) continue;
                b.Box(mid * 0.96f + new V3(0f, baseH + 0.1f, 0f), along, new V3(0f, 1f, 0f), outward, new V3(len * 0.5f - 0.02f, 0.012f, 0.05f), Surface.Planks, red * 0.9f, 1f, 0);
                b.Box(mid + new V3(0f, baseH + 0.15f, 0f), along, new V3(0f, 1f, 0f), outward, new V3(len * 0.5f - 0.02f, 0.015f, 0.012f), Surface.Planks, red * 0.8f, 1f, 0);
            }
            float roofY = baseH + colH;
            SweptRoof(b, new V3(0f, roofY, 0f), 6, sx * 0.5f - 0.01f, sy - roofY - 0.12f, 0.08f, 0.07f, Math.PI / 6, Surface.Blocks, new V3(0.26f, 0.3f, 0.34f), 0f, 0.04f);
            Lathe(b, new V3(0f, sy - 0.14f, 0f), new[] { 0f, 0.03f, 0.06f, 0.08f, 0.1f, 0.13f, 0.14f }, new[] { 0.04f, 0.035f, 0.05f, 0.03f, 0.035f, 0.01f, 0f }, 12, Surface.Metal, Gold, 0f);
            return b.Build();
        }

        // ---- Moon gate ----

        /// <summary>The moon gate's round opening: its middle's height and radius, at scale 1.</summary>
        public const float MoonGateY = 0.44f, MoonGateRadius = 0.36f;

        /// <summary>The part of the circle a frog fits through: half its width and its top, at scale 1 (the builder does not fit).</summary>
        public const float MoonGateHalfWidth = 0.22f, MoonGateTop = 0.7f;

        /// <summary>
        /// A white garden wall with a round moon gate through it, grey tiles along the top. Frogs hop
        /// through the circle; draw it in runs like a wall.
        /// </summary>
        public static MeshData MoonGate(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f, wallTop = sy - 0.1f;
            const int n = 48;
            var c = new V3(0f, MoonGateY, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                var normal = new V3(0f, 0f, side);
                b.BeginPiece();
                int first = b.Count;
                for (int k = 0; k <= n; k++)
                {
                    double a = 2 * Math.PI * k / n;
                    float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                    // Where the ray from the circle's middle leaves the wall's outline.
                    float tx = Math.Abs(dx) > 1e-5f ? (dx > 0f ? hx : -hx) / dx : float.MaxValue;
                    float ty = Math.Abs(dy) > 1e-5f ? (dy > 0f ? wallTop - MoonGateY : -MoonGateY) / dy : float.MaxValue;
                    float t = Math.Min(tx, ty);
                    var inner = c + new V3(dx * MoonGateRadius, dy * MoonGateRadius, side * hz);
                    var outer = c + new V3(dx * t, dy * t, side * hz);
                    b.Add(inner, normal, White, Surface.Stone, inner.X, inner.Y, 0f, 1f);
                    b.Add(outer, normal, White, Surface.Stone, outer.X, outer.Y, 0f, 1f);
                }
                for (int k = 0; k < n; k++)
                {
                    int i0 = first + k * 2;
                    b.Tri(i0, i0 + 1, i0 + 3);
                    b.Tri(i0, i0 + 3, i0 + 2);
                }
            }
            // The ends, the top and the inside of the circle (a grey stone rim).
            for (int end = -1; end <= 1; end += 2)
                Quad(b, new V3(end * hx, 0f, -hz), new V3(end * hx, 0f, hz), new V3(end * hx, wallTop, hz), new V3(end * hx, wallTop, -hz), new V3(end, 0f, 0f), Surface.Stone, White, 1f);
            b.BeginPiece();
            int start = b.Count;
            for (int k = 0; k <= n; k++)
            {
                double a = 2 * Math.PI * k / n;
                var d = new V3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
                var p = c + d * MoonGateRadius;
                b.Add(p + new V3(0f, 0f, -hz), d * -1f, new V3(0.7f, 0.7f, 0.68f), Surface.Stone, k * 0.05f, -hz, 0f, 0f);
                b.Add(p + new V3(0f, 0f, hz), d * -1f, new V3(0.7f, 0.7f, 0.68f), Surface.Stone, k * 0.05f, hz, 0f, 0f);
            }
            for (int k = 0; k < n; k++)
            {
                int i0 = start + k * 2;
                b.Tri(i0, i0 + 1, i0 + 3);
                b.Tri(i0, i0 + 3, i0 + 2);
            }
            for (int side = -1; side <= 1; side += 2)
                Ring(b, c + new V3(0f, 0f, side * (hz + 0.004f)), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), MoonGateRadius + 0.012f, 0.014f, Surface.Stone, new V3(0.6f, 0.6f, 0.58f), 0f);
            // A little tiled roof along the top.
            b.Box(new V3(0f, wallTop + 0.015f, 0f), new V3(sx, 0.03f, sz + 0.02f), Surface.Stone, new V3(0.75f, 0.74f, 0.72f), 0f, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                var top = new V3(0f, sy - 0.01f, 0f);
                var low = new V3(0f, wallTop + 0.025f, side * (hz + 0.02f));
                var along = low - top;
                float length = along.Length;
                var az = along * (1f / length);
                var ax = new V3(1f, 0f, 0f);
                var ay = V3.Cross(az, ax);
                if (ay.Y < 0f) ay = ay * -1f;
                b.Box((top + low) * 0.5f, ax, ay, az, new V3(hx, 0.012f, length * 0.5f), Surface.Blocks, TileGrey, 0f, 2, 0.03f);
            }
            Rod(b, new V3(-hx, sy - 0.012f, 0f), new V3(hx, sy - 0.012f, 0f), 0.016f, Surface.Stone, TileGrey, 0f, 8);
            return b.Build();
        }

        // ---- Zigzag bridge ----

        /// <summary>The zigzag bridge's deck height above its base, at scale 1.</summary>
        public const float ZigzagDeck = 0.09f;

        /// <summary>
        /// A zigzag bridge of flat stone slabs on short posts, with low railings, turning this way and
        /// that across a pond. Frogs walk over it like a path.
        /// </summary>
        public static MeshData ZigzagBridge(float sx, float sz)
        {
            var b = new ShapeBuilder();
            const int legs = 4;
            float w = 0.24f, span = sz - 0.1f, legLen = span / legs, offset = (sx - w) * 0.5f - 0.02f;
            var stone = new V3(0.82f, 0.8f, 0.76f);
            for (int k = 0; k < legs; k++)
            {
                // Each leg runs from one side to the other while it goes forward.
                float z0 = -span * 0.5f + legLen * k, z1 = z0 + legLen;
                float x0 = (k % 2 == 0 ? -1f : 1f) * offset, x1 = -x0;
                if (k == 0) x0 = 0f;
                if (k == legs - 1) x1 = 0f;
                var p0 = new V3(x0, 0f, z0 + (k == 0 ? w * 0.5f : 0f)); var p1 = new V3(x1, 0f, z1 - (k == legs - 1 ? w * 0.5f : 0f));
                var along = (p1 - p0).Normalised;
                var across = new V3(along.Z, 0f, -along.X);
                float len = (p1 - p0).Length * 0.5f + w * 0.5f;
                var mid = (p0 + p1) * 0.5f;
                b.Box(mid + new V3(0f, ZigzagDeck - 0.02f, 0f), across, new V3(0f, 1f, 0f), along, new V3(w * 0.5f, 0.02f, len), Surface.Stone, White, 1f, 2);
                for (int e = -1; e <= 1; e += 2)
                {
                    var post = mid + along * (e * (len - 0.05f));
                    b.Box(post + new V3(0f, (ZigzagDeck - 0.04f) * 0.5f, 0f), new V3(0.08f, ZigzagDeck - 0.04f, 0.08f), Surface.Stone, stone * 0.85f, 0f, 1);
                }
                // Low railings: a post at each end and a bar along each side.
                for (int side = -1; side <= 1; side += 2)
                {
                    var off = across * (side * (w * 0.5f - 0.012f));
                    b.Box(mid + off + new V3(0f, ZigzagDeck + 0.06f, 0f), across, new V3(0f, 1f, 0f), along, new V3(0.01f, 0.008f, len - 0.06f), Surface.Stone, stone, 0f, 2);
                    for (int e = -1; e <= 1; e += 2)
                        b.Box(mid + off + along * (e * (len - 0.07f)) + new V3(0f, ZigzagDeck + 0.035f, 0f), new V3(0.022f, 0.07f, 0.022f), Surface.Stone, stone, 0f, 1);
                }
            }
            return b.Build();
        }

        // ---- Great Wall ----

        /// <summary>The Great Wall section's walkway, at scale 1.</summary>
        public const float GreatWallWalk = 0.62f;

        /// <summary>
        /// A section of a great stone wall (inspired by the Great Wall of China): sloping brick sides,
        /// a paved walkway on top, battlements on the outer (back) side and a low parapet on the
        /// inner one. Draw it in runs across the tank; frogs treat it as a border.
        /// </summary>
        public static MeshData GreatWall(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f, walk = GreatWallWalk;
            Extrude(b, new[] { new V3(-hz, 0f, 0f), new V3(hz, 0f, 0f), new V3(hz - 0.03f, walk, 0f), new V3(-hz + 0.03f, walk, 0f) }, -hx, hx, Surface.Blocks, White, 1f, 0.05f);
            // The extruded outline runs across Z; turn it so the wall runs along X.
            var m = b.Build();
            for (int k = 0; k < m.Positions.Length; k++)
            {
                var p = m.Positions[k]; m.Positions[k] = new V3(p.Z, p.Y, p.X);
                var n = m.Normals[k]; m.Normals[k] = new V3(n.Z, n.Y, n.X);
            }
            var t = new ShapeBuilder();
            var paving = new V3(0.72f, 0.7f, 0.66f);
            t.Box(new V3(0f, walk + 0.005f, 0f), new V3(sx, 0.01f, sz - 0.06f), Surface.Blocks, paving, 0f, 0, 0.05f);
            // Battlements on the back: tall merlons with gaps.
            const int merlons = 4;
            float mw = sx / merlons;
            for (int k = 0; k < merlons; k++)
                t.Box(new V3(-hx + mw * (k + 0.5f), walk + (sy - walk) * 0.5f, hz - 0.05f), new V3(mw * 0.62f, sy - walk, 0.07f), Surface.Blocks, White, 1f, 1, 0.05f);
            t.Box(new V3(0f, walk + 0.04f, hz - 0.05f), new V3(sx, 0.08f, 0.07f), Surface.Blocks, White, 1f, 1, 0.05f);
            // A low parapet on the front.
            t.Box(new V3(0f, walk + 0.04f, -hz + 0.05f), new V3(sx, 0.08f, 0.06f), Surface.Blocks, White, 1f, 1, 0.05f);
            return Join(m, t.Build());
        }

        // ---- Watchtower ----

        /// <summary>The watchtower's roof deck, at scale 1.</summary>
        public const float WatchtowerDeck = 1.05f;

        /// <summary>
        /// A square watchtower for the great wall: brick sides with arched windows, a door at the
        /// front, battlements round a roof deck and a little tiled lookout on top. Frogs climb the
        /// stair inside and look out from the deck.
        /// </summary>
        public static MeshData Watchtower(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float h = sx * 0.5f, deck = WatchtowerDeck;
            Frustum(b, 0f, 0f, 0f, deck, h, h, h - 0.03f, h - 0.03f, Surface.Blocks, White, 1f, 0.05f);
            b.Box(new V3(0f, deck - 0.02f, 0f), new V3(sx - 0.02f, 0.04f, sx - 0.02f), Surface.Stone, new V3(0.85f, 0.84f, 0.8f), 1f, 0);
            Opening(b, new V3(0f, 0f, -h - 0.003f), new V3(0f, 0f, -1f), 0.16f, 0.3f, 1);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                for (int k = -1; k <= 1; k++)
                {
                    if (f == 0 && k == 0) continue;
                    Opening(b, new V3(0f, deck * 0.55f, 0f) + n * (h - 0.012f) + across * (k * h * 0.55f), n, 0.08f, 0.16f, 1);
                }
            }
            // Battlements round the deck.
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                for (int k = 0; k < 4; k++)
                {
                    float u = -h + 0.06f + k * (2f * h - 0.12f) / 3f;
                    b.Box(new V3(0f, deck + 0.08f, 0f) + n * (h - 0.06f) + across * u, across, new V3(0f, 1f, 0f), n, new V3(0.05f, 0.08f, 0.03f), Surface.Blocks, White, 1f, 1, 0.05f);
                }
                b.Box(new V3(0f, deck + 0.025f, 0f) + n * (h - 0.06f), across, new V3(0f, 1f, 0f), n, new V3(h - 0.03f, 0.025f, 0.03f), Surface.Blocks, White, 1f, 1, 0.05f);
            }
            // The lookout: four red posts and a little curved roof, at the back of the deck.
            float lz = h * 0.3f, lh = sy - deck - 0.2f;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Rod(b, new V3(i * 0.12f, deck, lz + j * 0.1f), new V3(i * 0.12f, deck + lh, lz + j * 0.1f), 0.013f, Surface.Planks, new V3(0.66f, 0.16f, 0.12f), 0f, 8);
            SweptRoof(b, new V3(0f, deck + lh, lz), 4, 0.25f, sy - deck - lh - 0.01f, 0.1f, 0.03f, Math.PI * 0.25, Surface.Blocks, TileGrey, 0f, 0.03f);
            return b.Build();
        }
    }
}
