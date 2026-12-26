using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The rope bridge and the gazebo, the last two pieces on the infrastructure list. Both are built
    /// board by board, the way the real things are made: no two planks or shingles are quite alike.
    /// The woodwork takes the part's colour; ropes, roof shingles and leaves keep their own.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Hemp = new V3(0.42f, 0.31f, 0.18f);
        private static readonly V3 Upward = new V3(0f, 1f, 0f);

        // ---- Shared helpers ----

        /// <summary>A twisted rope along some points. The shader draws its strands; w tells it how thick the rope is.</summary>
        private static void Rope(ShapeBuilder b, List<V3> pts, float radius, V3 tint, int segs = 6, bool ends = true)
        {
            var r = new List<float>(pts.Count);
            for (int k = 0; k < pts.Count; k++) r.Add(radius);
            NatureShapes.Tube(b, pts, r, segs, 0, 0f, 0f, ends, ends, Surface.Rope, tint, 0f, Surface.Rope, 0f, radius);
        }

        /// <summary>Rope wound round a post or another rope: <paramref name="turns"/> turns of a coil along <paramref name="axis"/>.</summary>
        private static void Coil(ShapeBuilder b, V3 at, V3 axis, float around, float radius, float turns, V3 tint)
        {
            axis = axis.Normalised;
            var e1 = V3.Cross(axis, Math.Abs(axis.Y) < 0.9f ? Upward : new V3(1f, 0f, 0f)).Normalised;
            var e2 = V3.Cross(axis, e1);
            int steps = Math.Max(6, (int)(turns * 10f));
            var pts = new List<V3>(steps + 1);
            for (int k = 0; k <= steps; k++)
            {
                double a = 2 * Math.PI * turns * k / steps;
                pts.Add(at + axis * (radius * 1.9f * turns * (k / (float)steps - 0.5f)) + (e1 * (float)Math.Cos(a) + e2 * (float)Math.Sin(a)) * (around + radius * 0.8f));
            }
            Rope(b, pts, radius, tint, 5);
        }

        /// <summary>An uneven stone.</summary>
        private static void FieldStone(ShapeBuilder b, V3 at, V3 radii, int seed, V3 tint)
        {
            int first = b.Count;
            NatureShapes.Ball(b, 7, 10, u =>
            {
                float lump = 1f + 0.35f * (NatureShapes.Noise3(u * 1.6f + new V3(seed, 0f, 0f), seed) - 0.5f);
                return at + new V3(u.X * radii.X * lump, u.Y * radii.Y * lump, u.Z * radii.Z * lump);
            }, Surface.Stone, 0.5f, seed);
            b.TintLast(b.Count - first, tint, 0f);
        }

        // ---- Rope bridge ----

        /// <summary>The rope bridge's deck, at scale 1: its ends, its top at the posts, and how far it hangs down between them.</summary>
        public const float RopeEnd = 0.03f, RopeTop = 0.22f, RopeSag = 0.16f;
        /// <summary>The share of the bridge at each end that is the ramp up to the posts.</summary>
        public const float RopeLanding = 0.12f;

        /// <summary>
        /// Height of the rope bridge's deck at t (0 = one end, 1 = the other), at scale 1: up a short
        /// ramp to the posts, then down and up again along the hanging ropes.
        /// </summary>
        public static float RopeDeck(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            float s = Math.Min(t, 1f - t);
            if (s < RopeLanding) return RopeEnd + (RopeTop - RopeEnd) * s / RopeLanding;
            float q = (t - RopeLanding) / (1f - 2f * RopeLanding);
            return RopeTop - RopeSag * 4f * q * (1f - q);
        }

        /// <summary>
        /// A rope bridge along Z: worn planks lashed to two hanging ropes, laced up to rope handrails,
        /// slung between two pairs of log posts that are stayed back to pegs, with stones round their feet.
        /// </summary>
        public static MeshData RopeBridge(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float half = sz * 0.5f, zPost = sz * (0.5f - RopeLanding);
            float cable = 0.2f, plankHalf = 0.235f, postX = sx * 0.5f - 0.075f;
            const float thick = 0.016f;
            float Deck(float z) => RopeDeck(z / sz + 0.5f);
            V3 Along(float z) => new V3(0f, Deck(z + 0.01f) - Deck(z - 0.01f), 0.02f).Normalised;

            // One plank across the bridge at z: a little crooked, a little long or short, some greyer than others.
            void Plank(float z, float width, int seed)
            {
                float H(int k) => NatureShapes.Hash(601, seed, k) - 0.5f;
                var along = Along(z);
                var across = (new V3(1f, 0f, 0f) + along * (H(1) * 0.09f) + Upward * (H(2) * 0.035f)).Normalised;
                var up = V3.Cross(along, across).Normalised;
                if (up.Y < 0f) up = up * -1f;
                along = V3.Cross(across, up).Normalised;
                float shade = 0.78f + 0.4f * NatureShapes.Hash(602, seed, 1), grey = 0.12f * NatureShapes.Hash(603, seed, 1);
                var tint = new V3(shade, shade * (1f + grey * 0.6f), shade * (1f + grey * 2f));
                var c = new V3(H(3) * 0.018f, Deck(z) - thick * 0.5f + H(4) * 0.003f, z);
                b.Box(c, across, up, along, new V3(plankHalf + H(5) * 0.022f, thick * 0.5f, width * 0.5f), Surface.Planks, tint, 1f, 0, 0f);
            }

            // The hanging deck.
            const int planks = 23;
            float pitch = 2f * zPost / planks;
            for (int k = 0; k < planks; k++)
            {
                float z = -zPost + pitch * (k + 0.5f), width = pitch * (0.8f + 0.1f * NatureShapes.Hash(604, k, 1));
                Plank(z, width, k);
                // Lashings: two turns of cord over each end, down round the rope underneath.
                var along = Along(z);
                for (int side = -1; side <= 1; side += 2)
                    for (int turn = 0; turn < 2; turn++)
                    {
                        float x = side * cable + (turn - 0.5f) * 0.011f, over = Deck(z) + 0.003f, w = width * 0.5f + 0.003f;
                        var mid = new V3(x, over, z);
                        Rope(b, new List<V3>
                        {
                            mid - along * w - Upward * 0.03f, mid - along * w - Upward * 0.002f, mid - along * (w * 0.8f) + Upward * 0.002f,
                            mid + along * (w * 0.8f) + Upward * 0.002f, mid + along * w - Upward * 0.002f, mid + along * w - Upward * 0.03f,
                        }, 0.0042f, Hemp * 0.85f, 5, false);
                    }
            }

            // The ramps at the ends: boards on two bearers.
            for (int end = -1; end <= 1; end += 2)
            {
                var low = new V3(0f, 0.004f, end * (half - 0.015f));
                var high = new V3(0f, RopeTop - 0.035f, end * zPost);
                var run = high - low;
                var az = run.Normalised;
                var ax = new V3(1f, 0f, 0f);
                var ay = V3.Cross(az, ax);
                if (ay.Y < 0f) ay = ay * -1f;
                for (int side = -1; side <= 1; side += 2)
                    b.Box((low + high) * 0.5f + new V3(side * 0.17f, 0f, 0f), ax, ay, az, new V3(0.017f, 0.016f, run.Length * 0.5f), Surface.Planks, White * 0.6f, 1f, 2);
                for (int k = 0; k < 4; k++) Plank(end * (zPost + (half - zPost) * (k + 0.5f) / 4f), 0.066f, 40 + k + end * 7);
                // The log the bridge hangs from, lashed to the posts.
                var beam = new List<V3> { new V3(-postX - 0.055f, RopeTop - 0.05f, end * zPost), new V3(-postX * 0.4f, RopeTop - 0.046f, end * zPost), new V3(postX * 0.4f, RopeTop - 0.05f, end * zPost), new V3(postX + 0.055f, RopeTop - 0.046f, end * zPost) };
                NatureShapes.Tube(b, beam, new List<float> { 0.025f, 0.027f, 0.026f, 0.024f }, 10, 31 + end, 0.12f, 0.3f, true, true, Surface.Bark, White * 0.8f);
            }

            // Posts, their rope wrappings, the stays behind them and the stones round their feet.
            float grip = 0.565f;
            V3 PostAt(int side, int end, float y) => new V3(side * (postX + 0.012f * y / sy), y, end * (zPost + 0.03f * y / sy));
            for (int end = -1; end <= 1; end += 2)
                for (int side = -1; side <= 1; side += 2)
                {
                    int seed = 50 + end * 2 + side;
                    float top = sy - 0.03f * NatureShapes.Hash(605, seed, 1);
                    var c = new List<V3>();
                    var r = new List<float>();
                    for (int k = 0; k <= 6; k++)
                    {
                        float y = -0.03f + (top + 0.03f) * k / 6f;
                        c.Add(PostAt(side, end, y) + new V3((NatureShapes.Hash(606, seed, k) - 0.5f) * 0.008f, 0f, (NatureShapes.Hash(607, seed, k) - 0.5f) * 0.008f));
                        r.Add(0.039f - 0.007f * k / 6f);
                    }
                    NatureShapes.Tube(b, c, r, 14, seed, 0.14f, 0.25f, false, true, Surface.Bark, White * 0.85f);
                    Coil(b, PostAt(side, end, grip), Upward, 0.034f, 0.0085f, 3.5f, Hemp);
                    Coil(b, PostAt(side, end, RopeTop - 0.03f), Upward, 0.039f, 0.008f, 3.5f, Hemp * 0.9f);
                    // The stay, pegged into the ground.
                    var peg = new V3(side * (postX + 0.02f), 0f, end * (half - 0.03f));
                    var from = PostAt(side, end, grip) + new V3(0f, 0f, end * 0.035f);
                    var to = peg + new V3(0f, 0.045f, 0f);
                    Rope(b, new List<V3> { from, (from + to) * 0.5f - Upward * 0.008f, to }, 0.0075f, Hemp);
                    Rod(b, peg + new V3(0f, -0.03f, -end * 0.012f), peg + new V3(0f, 0.08f, end * 0.012f), 0.011f, Surface.Bark, White * 0.7f, 1f, 8);
                    Coil(b, to, Upward, 0.011f, 0.006f, 2f, Hemp);
                    for (int k = 0; k < 5; k++)
                    {
                        double a = 2 * Math.PI * (k + 0.6 * NatureShapes.Hash(608, seed, k)) / 5;
                        float size = 0.024f + 0.018f * NatureShapes.Hash(609, seed, k), shade = 0.07f + 0.08f * NatureShapes.Hash(610, seed, k);
                        float x = side * postX + (float)Math.Cos(a) * 0.05f, z = end * zPost + (float)Math.Sin(a) * 0.056f;
                        x = Math.Max(-sx * 0.5f + size, Math.Min(sx * 0.5f - size, x));
                        FieldStone(b, new V3(x, size * 0.35f, z), new V3(size, size * 0.75f, size * 1.1f), seed * 7 + k, new V3(shade * 1.04f, shade, shade * 0.92f));
                    }
                }

            // The ropes: two under the deck, two handrails, and the lacing between them.
            const int bits = 26;
            for (int side = -1; side <= 1; side += 2)
            {
                V3 Hand(float q)
                {
                    float hang = 4f * q * (1f - q);
                    var ends = PostAt(side, -1, grip);
                    return new V3(ends.X - side * (0.03f + 0.022f * hang), grip - 0.27f * hang, ends.Z * (1f - 2f * q));
                }
                var hand = new List<V3>();
                var foot = new List<V3>();
                for (int k = 0; k <= bits; k++)
                {
                    float q = k / (float)bits, z = -zPost + 2f * zPost * q;
                    hand.Add(Hand(q));
                    foot.Add(new V3(side * cable, Deck(z) - thick - 0.009f, z));
                }
                Rope(b, hand, 0.0105f, Hemp, 8);
                Rope(b, foot, 0.011f, Hemp * 0.9f, 8);
                const int laces = 12;
                for (int k = 0; k < laces; k++)
                {
                    float q = (k + 0.5f) / laces;
                    var top = Hand(q);
                    Coil(b, top, Hand(q + 0.01f) - Hand(q - 0.01f), 0.0105f, 0.0046f, 2.5f, Hemp * 0.85f);
                    for (int way = -1; way <= 1; way += 2)
                    {
                        float qq = q + way * 0.46f / laces, z = -zPost + 2f * zPost * qq;
                        var low = new V3(side * (cable + 0.012f), Deck(z) - thick, z);
                        var mid = (top + low) * 0.5f + new V3(side * 0.006f, 0f, 0f);
                        Rope(b, new List<V3> { top, mid, low }, 0.0046f, Hemp * (0.9f + 0.2f * NatureShapes.Hash(611, k, way + side * 3)), 5, false);
                    }
                }
            }
            return b.Build();
        }

        // ---- Gazebo ----

        /// <summary>The gazebo's floor and its bench seats, at scale 1.</summary>
        public const float GazeboFloor = 0.15f, GazeboBench = 0.26f;

        private static readonly float OctIn = (float)Math.Cos(Math.PI / 8), OctSide = (float)Math.Sin(Math.PI / 8);
        /// <summary>The side of the gazebo with the steps, facing -Z.</summary>
        private const int GazeboFront = 3;

        /// <summary>One side of an eight-sided shape: which way it faces, and along it.</summary>
        private static void OctFace(int side, out V3 outward, out V3 along)
        {
            double a = Math.PI / 4 * (side + 1);
            outward = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
            along = new V3(outward.Z, 0f, -outward.X);
        }

        private static V3 OctCorner(int k, float radius)
        {
            double a = Math.PI / 8 + Math.PI / 4 * k;
            return new V3((float)Math.Sin(a) * radius, 0f, (float)Math.Cos(a) * radius);
        }

        /// <summary>A four-cornered board face with its own grain: v runs along <paramref name="grain"/>, u across it.</summary>
        private static void Board(ShapeBuilder b, V3 p0, V3 p1, V3 p2, V3 p3, V3 outward, V3 grain, Surface surface, V3 tint, float paint, float shift = 0f)
        {
            b.BeginPiece();
            var across = V3.Cross(outward, grain).Normalised;
            int A(V3 p) => b.Add(p, outward, tint, surface, V3.Dot(p, across) + shift, V3.Dot(p, grain) + shift * 3f, 0f, paint);
            int a = A(p0), c = A(p1), d = A(p2), e = A(p3);
            b.Tri(a, c, d);
            b.Tri(a, d, e);
        }

        /// <summary>
        /// An eight-sided roof laid with wooden shingles, one by one, in overlapping rows with uneven
        /// ends, a boarded ceiling underneath and a capped ridge down each corner.
        /// </summary>
        private static void ShingleRoof(ShapeBuilder b, float eave, float radius, float topRadius, float rise, int rows, float shingle, int seed)
        {
            // The slope steepens a little towards the top, like a bell.
            float R(float t) => radius + (topRadius - radius) * t;
            float Y(float t) => eave + rise * (0.82f * t + 0.18f * t * t);
            var cedar = new V3(0.2f, 0.145f, 0.1f);
            for (int side = 0; side < 8; side++)
            {
                OctFace(side, out var outward, out var along);
                V3 P(float x, float t, float lift, V3 n) => outward * (R(t) * OctIn) + along * x + Upward * Y(t) + n * lift;
                for (int row = 0; row < rows; row++)
                {
                    float t0 = row / (float)rows, t1 = Math.Min(1f, (row + 1.25f) / rows);
                    var slope = (outward * ((R(t1) - R(t0)) * OctIn) + Upward * (Y(t1) - Y(t0))).Normalised;
                    var n = V3.Cross(slope, along).Normalised;
                    if (n.Y < 0f) n = n * -1f;
                    float w0 = R(t0) * OctSide, w1 = R(t1) * OctSide;
                    // The felt under the shingles, dark in the gaps, and the ceiling boards.
                    Board(b, P(-w0, t0, -0.002f, n), P(w0, t0, -0.002f, n), P(w1, t1, -0.002f, n), P(-w1, t1, -0.002f, n), n, slope, Surface.Planks, cedar * 0.25f, 0f);
                    Board(b, P(-w0, t0, -0.012f, n), P(w0, t0, -0.012f, n), P(w1, t1, -0.012f, n), P(-w1, t1, -0.012f, n), n * -1f, along, Surface.Planks, White * (0.7f + 0.12f * NatureShapes.Hash(seed, side, row)), 1f, row * 0.31f);
                    int count = Math.Max(2, (int)Math.Round(2f * w0 / shingle));
                    float step = 2f * w0 / count, offset = row % 2 == 0 ? 0f : 0.5f;
                    for (int k = 0; k <= count; k++)
                    {
                        float x0 = -w0 + step * (k - offset) + 0.0015f, x1 = x0 + step - 0.003f;
                        x0 = Math.Max(x0, -w0); x1 = Math.Min(x1, w0);
                        if (x1 - x0 < 0.006f) continue;
                        int id = row * 64 + k + side * 1024;
                        float h = NatureShapes.Hash(seed + 1, id, 1), g = NatureShapes.Hash(seed + 2, id, 1);
                        float down = t0 - (h - 0.3f) * 0.22f / rows, lift = 0.007f + 0.004f * g;
                        if (row == 0) down = t0;
                        float X(float x) => Math.Max(-w1, Math.Min(w1, x));
                        var a0 = P(x0, down, lift, n); var a1 = P(x1, down, lift, n);
                        var c1 = P(X(x1), t1, 0.001f, n); var c0 = P(X(x0), t1, 0.001f, n);
                        // Old cedar: brown to silver.
                        var tint = cedar * (0.65f + 0.75f * NatureShapes.Hash(seed + 3, id, 1));
                        float silver = 0.55f * NatureShapes.Hash(seed + 4, id, 1), light = (tint.X + tint.Y + tint.Z) / 3f * 1.15f;
                        tint = tint * (1f - silver) + new V3(light, light, light) * silver;
                        Board(b, a0, a1, c1, c0, n, slope, Surface.Planks, tint, 0f, h * 2f);
                        // Its thick lower edge.
                        Board(b, a0, a1, a1 - n * (lift + 0.001f), a0 - n * (lift + 0.001f), slope * -1f, along, Surface.Planks, tint * 0.55f, 0f, h);
                    }
                }
                // Ridge caps down the corner, overlapping like the shingles.
                var axis = OctCorner(side, 1f);
                int caps = rows;
                for (int k = 0; k < caps; k++)
                {
                    float t0 = k / (float)caps, t1 = (k + 1.15f) / caps;
                    if (t1 > 1f) t1 = 1f;
                    var p0 = axis * R(t0) + Upward * (Y(t0) + 0.012f); var p1 = axis * R(t1) + Upward * (Y(t1) + 0.007f);
                    var dir = (p1 - p0).Normalised;
                    var acrossCap = V3.Cross(Upward, axis).Normalised;
                    var up = V3.Cross(dir, acrossCap).Normalised;
                    if (up.Y < 0f) up = up * -1f;
                    // Folded over the corner: a face each side of it, and the thick lower end.
                    var tint = cedar * (0.7f + 0.5f * NatureShapes.Hash(seed + 5, side, k));
                    var drop = up * -0.013f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var wing = acrossCap * (s * shingle * 0.34f) + drop;
                        Board(b, p0, p0 + wing, p1 + wing, p1, (up + acrossCap * (s * 0.4f)).Normalised, dir, Surface.Planks, tint, 0f, k * 0.23f);
                        Board(b, p0, p0 + wing, p0 + wing + drop, p0 + drop, dir * -1f, acrossCap, Surface.Planks, tint * 0.55f, 0f);
                    }
                }
                // The board along the eaves.
                float edge = radius * OctIn - 0.012f;
                b.Box(outward * edge + Upward * (eave - 0.012f), along, Upward, outward, new V3(radius * OctSide - 0.004f, 0.017f, 0.006f), Surface.Planks, White, 1f, 0);
            }
        }

        /// <summary>A flat sawn curve of wood in the plane of e1 and e2: a quarter circle (or any part of one) as a strip.</summary>
        private static void SawnArc(ShapeBuilder b, V3 centre, V3 e1, V3 e2, float radius, double from, double to, float wide, float deep, int bits)
        {
            var n = V3.Cross(e1, e2).Normalised;
            // Four long strips: the front, the back, and the inner and outer edges.
            for (int face = 0; face < 4; face++)
            {
                b.BeginPiece();
                int first = b.Count;
                for (int k = 0; k <= bits; k++)
                {
                    double a = from + (to - from) * k / bits;
                    var radial = e1 * (float)Math.Cos(a) + e2 * (float)Math.Sin(a);
                    var facing = face < 2 ? n * (face == 0 ? 1f : -1f) : radial * (face == 2 ? 1f : -1f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float rr = radius + (face < 2 ? s : face == 2 ? 1f : -1f) * wide * 0.5f, z = (face < 2 ? facing.X * n.X + facing.Y * n.Y + facing.Z * n.Z : s) * deep * 0.5f;
                        b.Add(centre + radial * rr + n * z, facing, White, Surface.Planks, s * wide * 0.5f, radius * (float)a, 0f, 1f);
                    }
                }
                b.Grid(first, bits + 1, 2);
            }
        }

        /// <summary>
        /// A garden gazebo with eight sides: a boarded floor on a latticed base, turned posts and
        /// balusters, fretwork under the eaves, benches round the back, a shingled roof with a
        /// little louvred lantern on top, and a rose climbing the front. The steps are at -Z.
        /// </summary>
        public static MeshData Gazebo(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.41f, floor = GazeboFloor, postTop = 0.95f, eaves = sx * 0.5f;
            float inner = r * OctIn, halfSide = r * OctSide, rail = floor + 0.25f, clear = halfSide - 0.03f;

            for (int side = 0; side < 8; side++)
            {
                OctFace(side, out var o, out var a);
                bool front = side == GazeboFront;

                // The base: dark behind, crossed laths in front, a frame round them.
                var back = o * (inner - 0.02f);
                Board(b, back - a * halfSide, back + a * halfSide, back + a * halfSide + Upward * (floor - 0.03f), back - a * halfSide + Upward * (floor - 0.03f), o, a, Surface.Planks, front ? White * 0.9f : new V3(0.02f, 0.017f, 0.014f), front ? 1f : 0f);
                float laceH = floor - 0.05f, lath = 0.05f;
                if (!front)
                    for (int way = -1; way <= 1; way += 2)
                        for (float x = -halfSide + 0.02f; x + laceH < halfSide - 0.01f; x += lath)
                        {
                            float x0 = way > 0 ? x : -x, x1 = x0 + way * laceH;
                            var p0 = o * (inner + (way > 0 ? 0f : 0.005f)) + a * x0 + Upward * 0.015f; var p1 = p0 + a * (x1 - x0) + Upward * laceH;
                            var dir = (p1 - p0).Normalised;
                            var wide = V3.Cross(dir, o) * 0.0065f;
                            Board(b, p0 - wide, p0 + wide, p1 + wide, p1 - wide, o, dir, Surface.Planks, White * (way > 0 ? 0.85f : 1f), 1f, x);
                        }
                b.Box(o * (inner + 0.006f) + Upward * 0.011f, a, Upward, o, new V3(halfSide + 0.004f, 0.011f, 0.011f), Surface.Planks, White * 0.92f, 1f, 0);
                b.Box(o * (inner + 0.006f) + Upward * (floor - 0.027f), a, Upward, o, new V3(halfSide + 0.004f, 0.016f, 0.011f), Surface.Planks, White, 1f, 0);

                // The floor: boards laid round the middle, mitred at the corners, with a rounded lip.
                const int boards = 9;
                float outer = r + 0.028f;
                for (int k = 0; k < boards; k++)
                {
                    float r0 = outer * k / boards + 0.0016f, r1 = outer * (k + 1) / boards - 0.0016f;
                    float shade = 0.5f + 0.16f * NatureShapes.Hash(621, side, k);
                    V3 F(float rr, int s) => o * (rr * OctIn) + a * (s * (rr * OctSide - 0.001f)) + Upward * floor;
                    Board(b, F(r0, -1), F(r0, 1), F(r1, 1), F(r1, -1), Upward, a, Surface.Planks, new V3(shade, shade * 0.86f, shade * 0.7f), 1f, k * 0.37f + side);
                }
                Board(b, o * (outer * OctIn) - a * (outer * OctSide) + Upward * (floor - 0.004f), o * (outer * OctIn) + a * (outer * OctSide) + Upward * (floor - 0.004f), a * (0.001f) + Upward * (floor - 0.004f), a * (-0.001f) + Upward * (floor - 0.004f),
                    Upward, a, Surface.Planks, new V3(0.03f, 0.025f, 0.02f), 0f);
                b.Box(o * (outer * OctIn - 0.004f) + Upward * (floor - 0.0075f), a, Upward, o, new V3(outer * OctSide, 0.007f, 0.004f), Surface.Planks, White * 0.75f, 1f, 0);

                // The railing: two rails with turned balusters.
                var line = o * inner;
                if (!front)
                {
                    b.Box(line + Upward * (floor + 0.035f), a, Upward, o, new V3(clear + 0.006f, 0.008f, 0.011f), Surface.Planks, White, 1f, 0);
                    b.Box(line + Upward * (rail - 0.014f), a, Upward, o, new V3(clear + 0.006f, 0.007f, 0.012f), Surface.Planks, White, 1f, 0);
                    b.Box(line + Upward * (rail - 0.003f), a, Upward, o, new V3(clear + 0.006f, 0.006f, 0.02f), Surface.Planks, White, 1f, 0);
                    const int balusters = 7;
                    float h = rail - 0.02f - (floor + 0.043f);
                    for (int k = 0; k < balusters; k++)
                        Lathe(b, line + a * (-clear + 2f * clear * (k + 0.5f) / balusters) + Upward * (floor + 0.043f),
                            new[] { 0f, h * 0.12f, h * 0.17f, h * 0.38f, h * 0.7f, h * 0.84f, h * 0.89f, h }, new[] { 0.0085f, 0.0085f, 0.005f, 0.0105f, 0.0055f, 0.005f, 0.0085f, 0.0085f }, 7, Surface.Planks, White, 1f);
                }

                // The header and the fretwork under it: spindles between two rails, and a sawn bracket at each post.
                b.Box(line + Upward * (postTop - 0.022f), a, Upward, o, new V3(halfSide, 0.022f, 0.018f), Surface.Planks, White, 1f, 0);
                float frieze = postTop - 0.125f;
                b.Box(line + Upward * frieze, a, Upward, o, new V3(clear + 0.006f, 0.007f, 0.01f), Surface.Planks, White, 1f, 0);
                const int spindles = 11;
                float sh = postTop - 0.044f - frieze - 0.007f;
                for (int k = 0; k < spindles; k++)
                    Lathe(b, line + a * (-clear + 2f * clear * (k + 0.5f) / spindles) + Upward * (frieze + 0.007f),
                        new[] { 0f, sh * 0.3f, sh * 0.5f, sh * 0.7f, sh }, new[] { 0.0035f, 0.0035f, 0.0085f, 0.0035f, 0.0035f }, 5, Surface.Planks, White, 1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    // A quarter arch from the post up to the rail, with a scroll in its corner.
                    var corner = line + a * (s * clear) + Upward * (frieze - 0.007f);
                    var into = a * -s;
                    SawnArc(b, corner + into * 0.125f - Upward * 0.125f, into * -1f, Upward, 0.121f, 0.02, Math.PI * 0.5, 0.013f, 0.013f, 7);
                    SawnArc(b, corner + into * 0.034f - Upward * 0.034f, into, Upward, 0.021f, 0, Math.PI * 2, 0.008f, 0.011f, 11);
                }

                // Benches round the back five sides: three slats on little legs, and a back rest.
                if (Math.Abs(side - GazeboFront) > 1)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float at = inner - 0.045f - k * 0.036f;
                        b.Box(o * at + Upward * (GazeboBench - 0.007f), a, Upward, o, new V3(at * OctSide / OctIn - 0.003f, 0.007f, 0.016f), Surface.Planks, new V3(0.62f, 0.55f, 0.46f) * (0.95f + 0.12f * NatureShapes.Hash(622, side, k)), 1f, 0);
                    }
                    for (int s = -1; s <= 1; s += 2)
                        b.Box(o * (inner - 0.11f) + a * (s * 0.12f) + Upward * ((floor + GazeboBench - 0.014f) * 0.5f), a, Upward, o, new V3(0.009f, (GazeboBench - 0.014f - floor) * 0.5f, 0.012f), Surface.Planks, White * 0.9f, 1f, 1);
                }

                // The post at this side's first corner: square foot, turned shaft, square head.
                var foot = OctCorner(side, r);
                var facing = foot.Normalised;
                var edgeways = new V3(facing.Z, 0f, -facing.X);
                float shaft0 = rail + 0.02f, shaft1 = frieze - 0.02f, sl = shaft1 - shaft0;
                b.Box(foot + Upward * ((floor + shaft0) * 0.5f), edgeways, Upward, facing, new V3(0.024f, (shaft0 - floor) * 0.5f, 0.024f), Surface.Planks, White, 1f, 1);
                b.Box(foot + Upward * (floor + 0.012f), edgeways, Upward, facing, new V3(0.03f, 0.012f, 0.03f), Surface.Planks, White, 1f, 0);
                Lathe(b, foot + Upward * (shaft0 - 0.002f), new[] { 0f, 0.012f, 0.018f, 0.03f, 0.042f, 0.05f, sl * 0.35f, sl - 0.06f, sl - 0.048f, sl - 0.036f, sl - 0.02f, sl - 0.012f, sl + 0.004f },
                    new[] { 0.024f, 0.022f, 0.015f, 0.022f, 0.015f, 0.019f, 0.021f, 0.0155f, 0.022f, 0.0155f, 0.022f, 0.016f, 0.024f }, 14, Surface.Planks, White, 1f);
                b.Box(foot + Upward * ((shaft1 + postTop) * 0.5f), edgeways, Upward, facing, new V3(0.024f, (postTop - shaft1) * 0.5f, 0.024f), Surface.Planks, White, 1f, 1);
            }

            // Two steps up at the front.
            float face = -inner - 0.03f;
            for (int k = 0; k < 2; k++)
            {
                float y = floor * (2 - k) / 3f, z = face - 0.032f - 0.064f * k;
                b.Box(new V3(0f, y - 0.007f, z - 0.004f), new V3(0.4f, 0.014f, 0.074f), Surface.Planks, new V3(0.6f, 0.52f, 0.43f), 1f, 0);
                b.Box(new V3(0f, (y - 0.014f) * 0.5f, z - 0.024f), new V3(0.37f, y - 0.014f, 0.01f), Surface.Planks, White * 0.95f, 1f, 0);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new V3(s * 0.182f, (y - 0.014f) * 0.5f, z), new V3(0.014f, y - 0.014f, 0.064f), Surface.Planks, White * 0.95f, 1f, 2);
            }

            // The roof, the louvred lantern on it, its own little roof and a bronze finial.
            float eave = postTop - 0.012f, top = 1.42f, lantern = 0.115f;
            ShingleRoof(b, eave, eaves, lantern, top - eave, 11, 0.067f, 630);
            float lantern0 = top - 0.04f, lantern1 = top + 0.12f;
            for (int side = 0; side < 8; side++)
            {
                OctFace(side, out var o, out var a);
                float li = lantern * OctIn, ls = lantern * OctSide;
                Board(b, o * (li - 0.02f) - a * ls + Upward * lantern0, o * (li - 0.02f) + a * ls + Upward * lantern0, o * (li - 0.02f) + a * ls + Upward * lantern1, o * (li - 0.02f) - a * ls + Upward * lantern1, o, a, Surface.Planks, new V3(0.02f, 0.017f, 0.014f), 0f);
                var tilt = (Upward - o * 0.7f).Normalised;
                for (int k = 0; k < 5; k++)
                {
                    var slat = o * (li - 0.004f) + Upward * (top + 0.024f + k * 0.018f);
                    Board(b, slat - a * ls - tilt * 0.0105f, slat + a * ls - tilt * 0.0105f, slat + a * ls + tilt * 0.0105f, slat - a * ls + tilt * 0.0105f, (o + Upward * 0.7f).Normalised, a, Surface.Planks, White, 1f, k * 0.2f);
                }
                b.Box(o * li + Upward * (top + 0.004f), a, Upward, o, new V3(ls + 0.003f, 0.012f, 0.009f), Surface.Planks, White, 1f, 0);
                b.Box(o * li + Upward * (lantern1 - 0.006f), a, Upward, o, new V3(ls + 0.003f, 0.01f, 0.009f), Surface.Planks, White, 1f, 0);
                var post = OctCorner(side, lantern);
                b.Box(post + Upward * ((lantern0 + lantern1) * 0.5f), new V3(0.013f, lantern1 - lantern0, 0.013f), Surface.Planks, White, 1f, 1);
            }
            ShingleRoof(b, lantern1, 0.165f, 0.012f, 0.15f, 5, 0.044f, 640);
            float tip = lantern1 + 0.14f, fin = sy - tip;
            Lathe(b, new V3(0f, tip, 0f), new[] { 0f, fin * 0.1f, fin * 0.16f, fin * 0.24f, fin * 0.34f, fin * 0.44f, fin * 0.52f, fin * 0.58f, fin }, new[] { 0.026f, 0.02f, 0.009f, 0.02f, 0.026f, 0.02f, 0.008f, 0.006f, 0.0008f }, 14, Surface.Metal, new V3(0.3f, 0.2f, 0.1f), 0f);

            ClimbingRose(b, OctCorner(GazeboFront, r), OctCorner(GazeboFront + 1, r), floor, postTop, 1);
            ClimbingRose(b, OctCorner(GazeboFront + 1, r), OctCorner(GazeboFront, r), floor, postTop * 0.8f, 2);
            return b.Build();
        }

        /// <summary>A rose winding up a post and, if it gets to the top, a little way along the beam towards the next one.</summary>
        private static void ClimbingRose(ShapeBuilder b, V3 post, V3 next, float floor, float height, int seed)
        {
            var stem = new List<V3>();
            var thick = new List<float>();
            const int steps = 40;
            var outward = post.Normalised;
            var over = next - post;
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps, climb = Math.Min(1f, t / 0.8f), along = Math.Max(0f, (t - 0.8f) / 0.2f);
                double a = seed + 9.5 * climb;
                float round = 0.031f + 0.004f * NatureShapes.Hash(651, seed, k);
                var p = post + over * (0.42f * along) + new V3((float)Math.Sin(a) * round, 0f, (float)Math.Cos(a) * round) * (1f - along) + outward * (0.03f * along);
                p.Y = height * climb + (climb >= 1f ? 0.012f * (float)Math.Sin(along * 7f) : 0f);
                if (p.Y < floor) p = p + outward * (0.035f * (1f - p.Y / floor));
                stem.Add(p);
                thick.Add(0.0065f - 0.004f * t);
            }
            NatureShapes.Tube(b, stem, thick, 6, seed, 0.1f, 0f, true, true, Surface.Bark, new V3(0.09f, 0.075f, 0.04f), 0f, Surface.Bark, 0f);

            void Petal(V3 at, V3 along, V3 up, float len, float width, V3 tint, Surface surface)
            {
                var across = V3.Cross(up, along).Normalised;
                up = V3.Cross(along, across).Normalised;
                int first = b.Count;
                NatureShapes.Blade(b, at, along, across, up, len, width, 0.18f, 0.12f, White, surface, 0f, 0.25f, false);
                b.TintLast(b.Count - first, tint, 0f);
            }

            const int sprays = 58;
            for (int k = 0; k < sprays; k++)
            {
                float H(int n) => NatureShapes.Hash(652 + seed, k, n);
                var at = stem[Math.Min(steps, 3 + (int)((steps - 3) * (k + H(0)) / sprays))];
                // Leaves lie like tiles over the post: they point sideways and down, and face away from it.
                double turnTo = Math.Atan2(outward.X, outward.Z) + (H(1) - 0.5) * 4.4;
                var away = new V3((float)Math.Sin(turnTo), 0f, (float)Math.Cos(turnTo));
                double swing = (H(2) - 0.5) * 4.2;
                var dir = (new V3(away.Z, 0f, -away.X) * (float)Math.Sin(swing) - Upward * (0.75f * (float)Math.Cos(swing)) + away * 0.45f).Normalised;
                var up = (away + Upward * 0.45f).Normalised;
                at = at + away * 0.006f;
                var sideways = V3.Cross(up, dir).Normalised;
                float size = 0.036f + 0.018f * H(3), shade = 0.7f + 0.6f * H(4);
                var green = new V3(0.055f + 0.03f * H(5), 0.13f, 0.03f) * shade;
                // Three leaflets on a short stalk.
                Petal(at + dir * 0.012f, dir, up, size, size * 0.62f, green, Surface.Leaf);
                Petal(at + dir * 0.012f, (dir * 0.5f + sideways).Normalised, up, size * 0.75f, size * 0.48f, green * 0.9f, Surface.Leaf);
                Petal(at + dir * 0.012f, (dir * 0.5f - sideways).Normalised, up, size * 0.75f, size * 0.48f, green * 1.08f, Surface.Leaf);
                if (k % 8 != 2) continue;
                // A small open rose: two rings of petals round a yellow heart.
                var heart = at + away * 0.024f;
                var hx = new V3(away.Z, 0f, -away.X);
                for (int ring = 0; ring < 2; ring++)
                    for (int j = 0; j < 5; j++)
                    {
                        double q = 6.283 * (j + ring * 0.5) / 5;
                        var spread = hx * (float)Math.Cos(q) + Upward * (float)Math.Sin(q);
                        Petal(heart, (spread + away * (0.35f + ring * 0.8f)).Normalised, away, 0.017f - ring * 0.004f, 0.016f - ring * 0.003f, new V3(0.78f, 0.5f - ring * 0.12f, 0.47f - ring * 0.1f), Surface.Fern);
                    }
                Blob(b, heart + away * 0.004f, 0.0035f, 1f, Surface.Moss, new V3(0.6f, 0.42f, 0.08f), 0f, 6);
            }
        }
    }
}
