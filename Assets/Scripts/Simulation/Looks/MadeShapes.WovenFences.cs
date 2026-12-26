using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The wattle and the bamboo fence. Like the other fences they are long along X, stand on y = 0
    /// and have a post at each end. A run can be dozens of pieces long, so both are built from
    /// slim tubes with few corners and leave the fine detail to the shader (see Surface.Cane).
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 DarkTwine = new V3(0.05f, 0.036f, 0.026f);

        /// <summary>
        /// Hazel rods woven in and out of a row of stakes, each row passing the stakes on the other
        /// side from the one below. Some rows are one long rod and some are two that meet at a stake,
        /// where their cut ends stick out.
        /// </summary>
        public static MeshData WattleFence(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            const int stakes = 8;
            const float endStake = 0.018f, stake = 0.013f, thick = 0.0074f, pitch = 0.0116f, foot = 0.012f;
            float first = -sx * 0.5f + endStake + 0.004f, gap = -2f * first / (stakes - 1);
            float H(int a, int k) => NatureShapes.Hash(701, a, k);

            for (int s = 0; s < stakes; s++)
            {
                bool end = s == 0 || s == stakes - 1;
                float x = first + gap * s, r = end ? endStake : stake * (0.9f + 0.2f * H(s, 1));
                float top = end ? sy - 0.004f * H(s, 2) : sy - 0.012f - 0.03f * H(s, 2);
                float lean = end ? 0f : (H(s, 3) - 0.5f) * 0.012f, shade = 0.75f + 0.3f * H(s, 4);
                NatureShapes.Tube(b, new List<V3> { new V3(x, -0.03f, 0f), new V3(x + lean * 0.5f, top * 0.5f, 0f), new V3(x + lean, top, 0f) },
                    new List<float> { r, r * 0.97f, r * 0.92f }, 8, s, 0.08f, 0f, false, true, Surface.Bark, new V3(shade, shade * 0.98f, shade * 0.95f));
            }

            // One rod of a row, from one place along the fence to another (counted in stakes).
            void Rod(int row, float from, float to, float y, float radius, int seed)
            {
                var pts = new List<V3>();
                var r = new List<float>();
                bool butt = H(seed, 5) < 0.5f; // which end is the thick one
                void At(float q)
                {
                    int near = (int)Math.Round(q);
                    bool atEnd = near <= 0 || near >= stakes - 1;
                    float reach = (atEnd ? endStake : stake) + radius * 0.75f;
                    float z = Math.Max(-reach, Math.Min(reach, 1.25f * reach * (float)Math.Cos(Math.PI * (q + row)))); // flat against the stake, straight between
                    // The ends spring a little away from the fence.
                    float x = Math.Max(-sx * 0.5f, Math.Min(sx * 0.5f, first + gap * q));
                    float t = (q - from) / Math.Max(0.01f, to - from);
                    float wander = 0.007f * (NatureShapes.Noise3(new V3(q * 0.8f, row * 0.35f, 2f), 71) - 0.5f)
                        + 0.006f * (NatureShapes.Noise3(new V3(q * 1.3f, seed * 3.7f, 5f), 73) - 0.5f);
                    pts.Add(new V3(x, y + wander, z));
                    r.Add(radius * (butt ? 1.12f - 0.3f * t : 0.82f + 0.3f * t));
                }
                At(from);
                for (int s = 0; s < stakes; s++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float q = s + side * 0.2f;
                        if (q - from > 0.1f && to - q > 0.1f) At(q);
                    }
                At(to);
                // Hazel bark: from olive through red-brown to old silver.
                float shade = 0.42f + 0.72f * H(seed, 6), red = H(seed, 7), silver = H(seed, 8) * H(seed, 9);
                var tint = new V3(shade * (0.97f + 0.12f * red), shade * (1.02f - 0.08f * red), shade * (1f - 0.12f * red));
                tint = tint * (1f - 0.55f * silver) + new V3(0.8f, 0.95f, 1.2f) * (0.55f * silver);
                NatureShapes.Tube(b, pts, r, 5, seed, 0f, 0f, true, true, Surface.Cane, tint, 0f, Surface.CutWood, 1f, 1f);
            }

            int rows = (int)((sy - 0.05f - foot) / pitch);
            for (int row = 0; row < rows; row++)
            {
                float y = foot + pitch * row, radius = thick * (0.86f + 0.26f * H(row, 10));
                float left = -0.22f - 0.03f * H(row, 11), right = stakes - 1 + 0.22f + 0.03f * H(row, 12);
                if (H(row, 13) < 0.42f)
                {
                    // Two rods, overlapping behind one stake.
                    float meet = 2 + (int)(H(row, 14) * (stakes - 4));
                    Rod(row, left, meet + 0.34f + 0.16f * H(row, 15), y - 0.002f, radius, 100 + row * 2);
                    Rod(row, meet - 0.34f - 0.16f * H(row, 16), right, y + 0.003f, radius * 0.92f, 101 + row * 2);
                }
                else Rod(row, left, right, y, radius, 100 + row * 2);
            }
            return b.Build();
        }

        /// <summary>
        /// A straight piece of bamboo: slim between its joints, each joint a raised ring with a pale
        /// bloom above it and a dark scar below. The top end can be cut open to show it is hollow.
        /// </summary>
        private static void Culm(ShapeBuilder b, V3 from, V3 to, float radius, int segs, float spacing, int seed, V3 tint, bool open)
        {
            var axis = to - from;
            float length = axis.Length;
            axis = axis * (1f / length);
            var e1 = V3.Cross(axis, Math.Abs(axis.Y) < 0.9f ? Upward : new V3(1f, 0f, 0f)).Normalised;
            var e2 = V3.Cross(axis, e1);
            b.BeginPiece();
            int start = b.Count, rings = 0;
            void Ring(float d, float r, V3 colour)
            {
                for (int j = 0; j <= segs; j++)
                {
                    double a = 2 * Math.PI * (j % segs) / segs;
                    var dir = e1 * (float)Math.Cos(a) + e2 * (float)Math.Sin(a);
                    b.Add(from + axis * d + dir * r, dir, colour, Surface.Cane, (float)(2 * Math.PI) * j / segs * radius + seed * 0.37f, d + seed * 0.61f, 0f, 1f);
                }
                rings++;
            }
            float taper = 0.1f / Math.Max(0.4f, length);
            float R(float d) => radius * (1f - taper * d);
            Ring(0f, radius, tint);
            for (float d = spacing * (0.35f + 0.55f * NatureShapes.Hash(711, seed, 1)); d < length - 0.012f; d += spacing * (0.88f + 0.24f * NatureShapes.Hash(712, seed, rings)))
            {
                Ring(d - 0.0045f, R(d) * 0.98f, tint * 0.72f);
                Ring(d, R(d) * 1.12f, tint * 0.6f);
                Ring(d + 0.0055f, R(d) * 0.99f, tint * 1.28f);
            }
            Ring(length, R(length), tint);
            b.Grid(start, rings, segs + 1);
            // The cut end: a pale rim, and the dark inside.
            float edge = R(length);
            for (int part = 0; part < (open ? 2 : 1); part++)
            {
                b.BeginPiece();
                int at = b.Count;
                float outer = part == 0 ? edge : edge * 0.7f, inner = part == 0 && open ? edge * 0.7f : 0f;
                var colour = part == 0 ? new V3(0.5f, 0.4f, 0.22f) : new V3(0.05f, 0.035f, 0.02f);
                for (int i = 0; i < 2; i++)
                    for (int j = 0; j <= segs; j++)
                    {
                        double a = 2 * Math.PI * (j % segs) / segs;
                        var off = (e1 * (float)Math.Cos(a) + e2 * (float)Math.Sin(a)) * (i == 0 ? outer : inner);
                        b.Add(to + off, axis, colour, Surface.Cane, V3.Dot(off, e1), V3.Dot(off, e2), 0f, 0f);
                    }
                b.Grid(at, 2, segs + 1);
            }
        }

        /// <summary>
        /// Upright bamboo canes held between two pairs of bamboo rails, tied with dark palm twine:
        /// a cross over the rail at every few canes, with a knot and its two loose ends in front.
        /// </summary>
        public static MeshData BambooFence(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            const float post = 0.026f, rail = 0.0115f, cane = 0.0198f;
            float H(int a, int k) => NatureShapes.Hash(721, a, k);
            // Straw gold, some canes still a little green and some gone grey.
            V3 Tint(int seed)
            {
                float shade = 0.8f + 0.32f * H(seed, 1), green = 0.22f * H(seed, 2) * H(seed, 3), grey = 0.5f * H(seed, 4) * H(seed, 5);
                var t = new V3(shade * (1f - green), shade, shade * (1f - green * 0.5f));
                return t * (1f - grey) + new V3(0.72f, 0.82f, 1.2f) * grey;
            }
            for (int end = -1; end <= 1; end += 2)
            {
                float x = end * (sx * 0.5f - post - 0.002f);
                Culm(b, new V3(x, -0.03f, 0f), new V3(x, sy, 0f), post, 10, 0.13f, 3 + end, Tint(3 + end) * 0.88f, true);
            }
            float inner = sx - 4f * post - 0.006f;
            const int canes = 21;
            float step = inner / canes;
            for (int k = 0; k < canes; k++)
            {
                float x = -inner * 0.5f + step * (k + 0.5f), r = cane * (0.9f + 0.17f * H(k, 6));
                var foot = new V3(x + (H(k, 7) - 0.5f) * 0.004f, -0.015f, (H(k, 8) - 0.5f) * 0.006f);
                var top = new V3(x + (H(k, 9) - 0.5f) * 0.006f, sy - 0.018f - 0.02f * H(k, 10), (H(k, 11) - 0.5f) * 0.006f);
                Culm(b, foot, top, r, 7, 0.115f, 10 + k, Tint(10 + k), true);
            }
            float railZ = cane + rail - 0.002f, half = sx * 0.5f - post;
            for (int level = 0; level < 2; level++)
            {
                float y = sy * (level == 0 ? 0.24f : 0.76f);
                for (int side = -1; side <= 1; side += 2)
                {
                    int seed = 40 + level * 2 + side;
                    float way = H(seed, 12) < 0.5f ? 1f : -1f;
                    Culm(b, new V3(-way * half, y, side * railZ), new V3(way * half, y + 0.003f, side * railZ), rail, 7, 0.17f, seed, Tint(seed) * 0.94f, false);
                }
                // The ties, round both rails between the canes.
                for (int k = 1 + level; k < canes; k += 4)
                {
                    float x = -inner * 0.5f + step * (k + 0.5f), d = step * 0.5f, zOut = railZ + rail + 0.0015f;
                    for (int side = -1; side <= 1; side += 2)
                        for (int way = -1; way <= 1; way += 2)
                            NatureShapes.Tube(b, new List<V3>
                            {
                                new V3(x - way * d, y - 0.019f, side * (cane * 0.55f)), new V3(x - way * d * 0.5f, y - 0.0095f, side * (zOut - 0.0025f)),
                                new V3(x + way * d * 0.5f, y + 0.0095f, side * (zOut - 0.0025f)), new V3(x + way * d, y + 0.019f, side * (cane * 0.55f)),
                            }, new List<float> { 0.0032f, 0.0032f, 0.0032f, 0.0032f }, 4, 0, 0f, 0f, false, false, Surface.Rope, DarkTwine, 0f, Surface.Rope, 0f, 0.0032f);
                    // The knot, and its ends.
                    var knot = new V3(x, y, -zOut - 0.001f);
                    int at = b.Count;
                    NatureShapes.Ball(b, 4, 6, u => knot + new V3(u.X * 0.0068f, u.Y * 0.0062f, u.Z * 0.0045f), Surface.Rope, 0.003f, 0);
                    b.TintLast(b.Count - at, DarkTwine, 0f);
                    for (int way = -1; way <= 1; way += 2)
                    {
                        float drop = 0.02f + 0.012f * H(k * 2 + way, 13 + level);
                        NatureShapes.Tube(b, new List<V3> { knot, knot + new V3(way * 0.007f, -0.007f, -0.003f), knot + new V3(way * (0.009f + 0.004f * H(k, 15)), -drop, 0.001f) },
                            new List<float> { 0.0024f, 0.0024f, 0.002f }, 4, 0, 0f, 0f, false, true, Surface.Rope, DarkTwine, 0f, Surface.Rope, 0f, 0.0024f);
                    }
                }
            }
            return b.Build();
        }
    }
}
