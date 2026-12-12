using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 5, famous landmarks in miniature: a leaning bell tower, an iron lattice
    /// tower, a clock tower, a ring of standing stones and a ruined arena. Each is "inspired by" a
    /// famous place, made in code. Front at -Z, standing on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Marble = new V3(0.95f, 0.93f, 0.88f);

        /// <summary>Turns a finished shape over by <paramref name="degrees"/> about the Z axis, around the base point x = <paramref name="pivotX"/>, y = 0.</summary>
        private static void Lean(MeshData m, float degrees, float pivotX)
        {
            for (int k = 0; k < m.Positions.Length; k++)
            {
                m.Positions[k] = Leaned(m.Positions[k], degrees, pivotX);
                var n = m.Normals[k];
                double a = degrees * Math.PI / 180.0;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                m.Normals[k] = new V3(n.X * c - n.Y * s, n.X * s + n.Y * c, n.Z);
            }
        }

        private static V3 Leaned(V3 p, float degrees, float pivotX)
        {
            double a = degrees * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            float x = p.X - pivotX;
            return new V3(pivotX + x * c - p.Y * s, x * s + p.Y * c, p.Z);
        }

        // ---- Leaning tower ----

        /// <summary>How far the leaning tower leans, in degrees (towards -X), and its galleries.</summary>
        public const float TowerLean = 4f;
        public const int TowerGalleries = 6;

        private static void LeaningSizes(float sx, float sy, out float r, out float plinth, out float baseH, out float belfry, out float gH)
        {
            r = sx * 0.3f; plinth = 0.05f; baseH = sy * 0.16f; belfry = sy * 0.12f;
            gH = (sy - plinth - baseH - belfry - 0.06f) / TowerGalleries;
        }

        /// <summary>
        /// A point on the leaning tower's gallery <paramref name="gallery"/> (0 the lowest), at angle
        /// <paramref name="degrees"/> round it (0 the front), on the walkway behind the columns (or just
        /// outside them), as the tower leans. Frogs walk its galleries.
        /// </summary>
        public static V3 TowerGalleryPoint(float sx, float sy, int gallery, double degrees, bool outside = false)
        {
            LeaningSizes(sx, sy, out float r, out float plinth, out float baseH, out _, out float gH);
            double a = degrees * Math.PI / 180.0;
            float d = outside ? r + 0.04f : r * 0.9f;
            var p = new V3((float)Math.Sin(a) * d, plinth + baseH + gallery * gH + 0.022f, -(float)Math.Cos(a) * d);
            return Leaned(p, TowerLean, -r - 0.02f);
        }

        /// <summary>
        /// A leaning bell tower (inspired by the famous one in Pisa): a round marble drum with six
        /// storeys of open arcades, a smaller belfry on top, leaning over on a low plinth.
        /// </summary>
        public static MeshData LeaningTower(float sx, float sy)
        {
            var t = new ShapeBuilder();
            LeaningSizes(sx, sy, out float r, out float plinth, out float baseH, out float belfry, out float gH);
            const int cols = 16;
            float y = plinth;
            Lathe(t, new V3(0f, y, 0f), new[] { 0f, baseH }, new[] { r, r }, 32, Surface.Stone, White, 1f, 0f, true);
            for (int k = 0; k < cols; k += 2)
            {
                double a = Math.PI * 2 * k / cols;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                Opening(t, new V3(0f, y + baseH * 0.2f, 0f) + n * (r + 0.002f), n, r * 0.2f, baseH * 0.6f, 1);
            }
            y += baseH;
            for (int g = 0; g < TowerGalleries; g++)
            {
                Lathe(t, new V3(0f, y, 0f), new[] { 0f, 0.022f }, new[] { r + 0.025f, r + 0.025f }, 32, Surface.Stone, White * 1.03f, 1f, 0f, true);
                Lathe(t, new V3(0f, y + 0.021f, 0f), new[] { 0f, 0.0005f }, new[] { r + 0.025f, 0.0005f }, 32, Surface.Stone, White, 1f);
                Lathe(t, new V3(0f, y, 0f), new[] { 0f, gH }, new[] { r * 0.8f, r * 0.8f }, 28, Surface.Stone, White * 0.86f, 1f);
                for (int k = 0; k < cols; k++)
                {
                    double a = Math.PI * 2 * k / cols;
                    var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                    Rod(t, n * r + new V3(0f, y + 0.02f, 0f), n * r + new V3(0f, y + gH - 0.02f, 0f), 0.011f, Surface.Stone, White, 1f, 6);
                    Opening(t, new V3(0f, y + gH * 0.25f, 0f) + n * (r * 0.8f + 0.002f), n, r * 0.12f, gH * 0.55f, 0);
                }
                Lathe(t, new V3(0f, y + gH - 0.022f, 0f), new[] { 0f, 0.022f }, new[] { r + 0.02f, r + 0.02f }, 32, Surface.Stone, White * 1.02f, 1f);
                y += gH;
            }
            Lathe(t, new V3(0f, y, 0f), new[] { 0f, 0.03f }, new[] { r + 0.03f, r + 0.03f }, 32, Surface.Stone, White, 1f, 0f, true);
            y += 0.03f;
            Lathe(t, new V3(0f, y, 0f), new[] { 0f, belfry, belfry + 0.02f, belfry + 0.021f }, new[] { r * 0.66f, r * 0.66f, r * 0.7f, 0.001f }, 28, Surface.Stone, White, 1f);
            for (int k = 0; k < 8; k++)
            {
                double a = Math.PI * 2 * k / 8;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                Opening(t, new V3(0f, y + belfry * 0.2f, 0f) + n * (r * 0.66f + 0.002f), n, r * 0.22f, belfry * 0.62f, 1);
            }
            var tower = t.Build();
            Lean(tower, TowerLean, -r - 0.02f);
            var p = new ShapeBuilder();
            var grey = new V3(0.75f, 0.74f, 0.7f);
            Lathe(p, new V3(0f, 0f, 0f), new[] { 0f, plinth + 0.01f }, new[] { r + 0.1f, r + 0.08f }, 32, Surface.Stone, grey, 0f, 0f, false);
            Lathe(p, new V3(0f, plinth + 0.009f, 0f), new[] { 0f, 0.0005f }, new[] { r + 0.08f, 0.0005f }, 32, Surface.Stone, grey, 0f);
            return Join(p.Build(), tower);
        }

        // ---- Iron lattice tower ----

        /// <summary>The lattice tower's two decks, at scale 1.</summary>
        public const float LatticeDeck1 = 0.5f, LatticeDeck2 = 1.2f;

        /// <summary>Half the width between the lattice tower's legs at height y (they curve in as they rise).</summary>
        public static float LatticeHalf(float sx, float sy, float y)
        {
            float u = 1f - y / sy;
            return (sx * 0.5f - 0.06f) * u * u + 0.035f;
        }

        /// <summary>
        /// An iron lattice tower (inspired by the famous one in Paris): four curving legs of criss-cross
        /// ironwork that meet as they rise, great arches between the legs, two decks and a little top
        /// cabin with a beacon that lights up at night. Frogs climb a leg to the first deck.
        /// </summary>
        public static MeshData LatticeTower(float sx, float sy)
        {
            var b = new ShapeBuilder();
            const int levels = 16;
            float top = sy - 0.22f;
            var levelY = new float[levels + 1];
            // Spread the levels evenly but a little closer at the bottom, where the legs are wide.
            for (int k = 0; k <= levels; k++) levelY[k] = 0.012f + (top - 0.012f) * (float)Math.Pow((double)k / levels, 1.15);
            V3 Corner(int i, int j, float y) { float h = LatticeHalf(sx, sy, y); return new V3(i * h, y, j * h); }
            for (int k = 0; k < levels; k++)
            {
                float y0 = levelY[k], y1 = levelY[k + 1];
                float thick = 0.016f * (1f - 0.6f * k / levels);
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        Rod(b, Corner(i, j, y0), Corner(i, j, y1), thick, Surface.Metal, White, 1f, 6);
                // Criss-cross bracing on each face, and a ring at each level.
                for (int f = 0; f < 4; f++)
                {
                    int i0 = f == 0 ? -1 : f == 1 ? 1 : f == 2 ? 1 : -1;
                    int j0 = f == 0 ? -1 : f == 1 ? -1 : f == 2 ? 1 : 1;
                    int i1 = f == 0 ? 1 : f == 1 ? 1 : f == 2 ? -1 : -1;
                    int j1 = f == 0 ? -1 : f == 1 ? 1 : f == 2 ? 1 : -1;
                    Rod(b, Corner(i0, j0, y0), Corner(i1, j1, y1), thick * 0.45f, Surface.Metal, White, 1f, 4);
                    Rod(b, Corner(i1, j1, y0), Corner(i0, j0, y1), thick * 0.45f, Surface.Metal, White, 1f, 4);
                    Rod(b, Corner(i0, j0, y1), Corner(i1, j1, y1), thick * 0.5f, Surface.Metal, White, 1f, 4);
                }
            }
            // The great arches between the legs, under the first deck.
            for (int f = 0; f < 4; f++)
            {
                double fa = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(fa), 0f, -(float)Math.Cos(fa));
                var across = new V3(-n.Z, 0f, n.X);
                const int segs = 10;
                V3 prev = default;
                for (int k = 0; k <= segs; k++)
                {
                    double t = Math.PI * k / segs;
                    float y = 0.06f + (LatticeDeck1 - 0.14f) * (float)Math.Sin(t);
                    float h = LatticeHalf(sx, sy, y);
                    var p = n * h + across * (-(float)Math.Cos(t) * h);
                    p = new V3(p.X, y, p.Z);
                    if (k > 0) Rod(b, prev, p, 0.009f, Surface.Metal, White, 1f, 6);
                    prev = p;
                }
            }
            // The decks: a slab with a railing.
            void Deck(float y, float extra)
            {
                float h = LatticeHalf(sx, sy, y) + extra;
                b.Box(new V3(0f, y - 0.02f, 0f), new V3(h * 2f, 0.04f, h * 2f), Surface.Metal, White * 0.9f, 1f, 0);
                for (int f = 0; f < 4; f++)
                {
                    double fa = Math.PI * 0.5 * f;
                    var n = new V3((float)Math.Sin(fa), 0f, -(float)Math.Cos(fa));
                    var across = new V3(-n.Z, 0f, n.X);
                    b.Box(new V3(0f, y + 0.045f, 0f) + n * h, across, new V3(0f, 1f, 0f), n, new V3(h, 0.006f, 0.006f), Surface.Metal, White * 0.8f, 1f, 0);
                }
            }
            Deck(LatticeDeck1, 0.03f);
            Deck(LatticeDeck2, 0.02f);
            // The top cabin, its beacon and the aerial.
            float cab = LatticeHalf(sx, sy, top) + 0.01f;
            b.Box(new V3(0f, top + 0.03f, 0f), new V3(cab * 2f, 0.06f, cab * 2f), Surface.Metal, White * 0.9f, 1f, 1);
            Lathe(b, new V3(0f, top + 0.06f, 0f), new[] { 0f, 0.04f, 0.05f }, new[] { 0.022f, 0.022f, 0.0f }, 10, Surface.Glow, new V3(1f, 0.9f, 0.6f), 0f, NightGlow + 2f);
            Rod(b, new V3(0f, top + 0.1f, 0f), new V3(0f, sy, 0f), 0.006f, Surface.Metal, new V3(0.4f, 0.4f, 0.42f), 0f, 6);
            return b.Build();
        }

        // ---- Clock tower ----

        /// <summary>
        /// The clock tower's clock faces: the middle's height and the face's radius, at scale 1. The
        /// hands are drawn by the game, at the real time.
        /// </summary>
        public const float ClockY = 1.42f, ClockRadius = 0.17f;

        /// <summary>How far in front of the tower's middle the clock hands turn, for a tower <paramref name="sx"/> wide.</summary>
        public static float ClockHandsOut(float sx) => sx * 0.4f + 0.03f + 0.014f;

        /// <summary>
        /// A tall clock tower (inspired by the famous one in London): a square shaft with long panelled
        /// windows, a clock stage with a big clock face on every side (they glow at night), a belfry and
        /// a tall spire with gold pinnacles. The game turns its hands to show the real time.
        /// </summary>
        public static MeshData ClockTower(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float h = sx * 0.4f, stage0 = ClockY - ClockRadius - 0.08f, stage1 = ClockY + ClockRadius + 0.08f;
            var gold = Gold;
            b.Box(new V3(0f, 0.04f, 0f), new V3(sx - 0.02f, 0.08f, sx - 0.02f), Surface.Stone, new V3(0.8f, 0.78f, 0.7f), 1f, 0);
            Frustum(b, 0f, 0f, 0.08f, stage0, h, h, h, h, Surface.Blocks, White, 1f, 0.04f);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                // Tall panelled windows up each face, and thin ribs between them.
                for (int k = -1; k <= 1; k += 2)
                {
                    Opening(b, new V3(0f, 0.3f, 0f) + n * (h + 0.003f) + across * (k * h * 0.4f), n, h * 0.32f, stage0 - 0.45f, 2);
                    b.Box(new V3(0f, (0.08f + stage0) * 0.5f, 0f) + n * (h + 0.006f) + across * (k * h * 0.85f), across, new V3(0f, 1f, 0f), n,
                        new V3(0.012f, (stage0 - 0.08f) * 0.5f, 0.008f), Surface.Stone, White * 1.05f, 1f, 1);
                }
            }
            // The clock stage: a little wider, with a face on each side.
            float hs = h + 0.03f;
            Frustum(b, 0f, 0f, stage0, stage1, hs, hs, hs, hs, Surface.Blocks, White * 1.02f, 1f, 0.04f);
            var faceCream = new V3(0.96f, 0.93f, 0.82f);
            var ink = new V3(0.12f, 0.12f, 0.14f);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                var up = new V3(0f, 1f, 0f);
                var c = new V3(0f, ClockY, 0f) + n * (hs + 0.004f);
                b.Box(c - n * 0.002f, across, up, n, new V3(ClockRadius + 0.03f, ClockRadius + 0.03f, 0.004f), Surface.Metal, gold * 0.8f, 0f, 1);
                // The face: a glowing disc, with twelve hour marks round it.
                b.BeginPiece();
                int mid = b.Add(c + n * 0.004f, n, faceCream, Surface.Glow, 0f, 0f, NightGlow + 1f, 0f);
                const int segs = 32;
                int first = b.Count;
                for (int k = 0; k <= segs; k++)
                {
                    double t = Math.PI * 2 * k / segs;
                    b.Add(c + n * 0.004f + across * ((float)Math.Cos(t) * ClockRadius) + up * ((float)Math.Sin(t) * ClockRadius), n, faceCream, Surface.Glow, 0f, 0f, NightGlow + 1f, 0f);
                }
                for (int k = 0; k < segs; k++) b.Tri(mid, first + k, first + k + 1);
                for (int k = 0; k < 12; k++)
                {
                    double t = Math.PI * 2 * k / 12;
                    var d = across * (float)Math.Cos(t) + up * (float)Math.Sin(t);
                    var side = V3.Cross(n, d);
                    b.Box(c + n * 0.007f + d * (ClockRadius * 0.84f), d, side, n, new V3(ClockRadius * (k % 3 == 0 ? 0.1f : 0.06f), 0.006f, 0.002f), Surface.Metal, ink, 0f, 0);
                }
                Ring(b, c + n * 0.006f, across, up, ClockRadius, 0.008f, Surface.Metal, gold, 0f);
            }
            // The belfry, then the spire with its four pinnacles.
            float bel = stage1 + 0.22f;
            Frustum(b, 0f, 0f, stage1, bel, h, h, h * 0.95f, h * 0.95f, Surface.Blocks, White, 1f, 0.04f);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                for (int k = -1; k <= 1; k++)
                    Opening(b, new V3(0f, stage1 + 0.04f, 0f) + n * (h * 0.97f + 0.003f) + across * (k * h * 0.55f), n, h * 0.22f, 0.15f, 2);
            }
            var slate = new V3(0.26f, 0.3f, 0.32f);
            Frustum(b, 0f, 0f, bel, sy - 0.12f, h + 0.02f, h + 0.02f, 0.01f, 0.01f, Surface.Metal, slate, 0f, 0.03f);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Frustum(b, i * h, j * h, bel, bel + 0.18f, 0.025f, 0.025f, 0.002f, 0.002f, Surface.Metal, gold, 0f);
            Lathe(b, new V3(0f, sy - 0.13f, 0f), new[] { 0f, 0.03f, 0.05f, 0.08f, 0.13f }, new[] { 0.02f, 0.03f, 0.015f, 0.01f, 0.001f }, 10, Surface.Metal, gold, 0f);
            return b.Build();
        }

        /// <summary>A clock hand, pointing up (+Y) from its pivot, 1 long; the game scales it for the hour and minute hands.</summary>
        public static MeshData ClockHand()
        {
            var b = new ShapeBuilder();
            var ink = new V3(0.1f, 0.1f, 0.12f);
            b.Box(new V3(0f, 0.4f, 0f), new V3(0.08f, 1f, 0.03f), Surface.Metal, ink, 0f, 1);
            b.Box(new V3(0f, 0f, 0f), new V3(0.14f, 0.14f, 0.035f), Surface.Metal, ink, 0f, 1);
            return b.Build();
        }

        /// <summary>
        /// The clock hands' angles, in degrees clockwise from twelve, at a time of day (hours from
        /// midnight, with fractions). The game calls it with the real clock.
        /// </summary>
        public static void ClockHands(double hours, out float hourHand, out float minuteHand)
        {
            hours = ((hours % 24.0) + 24.0) % 24.0;
            hourHand = (float)(hours % 12.0 * 30.0);
            minuteHand = (float)(hours % 1.0 * 360.0);
        }

        // ---- Standing stones ----

        /// <summary>The altar stone's top in the middle of the standing stones, at scale 1.</summary>
        public const float AltarTop = 0.12f;

        /// <summary>A rough stone block: a box with its corners nudged by a fixed pattern (no randomness).</summary>
        private static void RoughStone(ShapeBuilder b, V3 centre, V3 ax, V3 half, int seed, V3 tint)
        {
            var up = new V3(0f, 1f, 0f);
            var az = V3.Cross(ax, up);
            float tilt = ((seed * 37) % 7 - 3) * 0.012f;
            var ay = (up + ax * tilt).Normalised;
            float shrink = 1f - ((seed * 53) % 5) * 0.03f;
            b.Box(centre, ax, ay, az, new V3(half.X * shrink, half.Y, half.Z), Surface.Stone, tint * (0.92f + ((seed * 29) % 5) * 0.02f), 1f, 1);
            // A rounded cap so the top is not dead flat.
            b.Box(centre + ay * (half.Y + 0.008f), ax, ay, az, new V3(half.X * shrink * 0.85f, 0.01f, half.Z * 0.8f), Surface.Stone, tint * 0.95f, 1f, 1);
        }

        /// <summary>
        /// A ring of standing stones with stone lintels across their tops (inspired by the famous ring on
        /// Salisbury Plain), a horseshoe of great trilithons inside and a flat altar stone in the middle.
        /// Frogs wander in and sit on the altar stone; climbers sit on the lintels.
        /// </summary>
        public static MeshData StandingStones(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float R = sx * 0.5f - 0.08f, H = sy * 0.62f;
            const int ring = 14;
            var grey = White;
            for (int k = 0; k < ring; k++)
            {
                // One gap at the front, where frogs walk in; one fallen stone at the back right.
                if (k == 0) continue;
                double a = Math.PI * 2 * k / ring;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var tangent = new V3(-n.Z, 0f, n.X);
                if (k == 5)
                {
                    b.Box(n * (R + 0.08f) + new V3(0f, 0.04f, 0f), n, new V3(0f, 1f, 0f), tangent, new V3(H * 0.45f, 0.04f, 0.07f), Surface.Stone, grey * 0.9f, 1f, 1);
                    continue;
                }
                RoughStone(b, n * R + new V3(0f, H * 0.5f, 0f), tangent, new V3(0.08f, H * 0.5f, 0.06f), k, grey);
                // Lintels join neighbours (not over the gap, nor next to the fallen stone).
                if (k + 1 < ring && k != 4 && k != 5)
                {
                    double a2 = Math.PI * 2 * (k + 1) / ring;
                    var n2 = new V3((float)Math.Sin(a2), 0f, -(float)Math.Cos(a2));
                    var mid = (n + n2) * 0.5f * R;
                    var along = (n2 - n).Normalised;
                    float len = (n2 - n).Length * R * 0.5f + 0.05f;
                    b.Box(mid + new V3(0f, H + 0.045f, 0f), along, new V3(0f, 1f, 0f), V3.Cross(along, new V3(0f, 1f, 0f)), new V3(len, 0.035f, 0.05f), Surface.Stone, grey * 0.97f, 1f, 1);
                }
            }
            // The inner horseshoe of five great trilithons, open to the front.
            float r2 = R * 0.55f;
            for (int k = 0; k < 5; k++)
            {
                double a = Math.PI * (0.25 + 1.5 * k / 4.0);
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var tangent = new V3(-n.Z, 0f, n.X);
                float tall = sy - 0.1f - (k == 2 ? 0f : 0.08f);
                for (int s = -1; s <= 1; s += 2)
                    RoughStone(b, n * r2 + tangent * (s * 0.08f) + new V3(0f, tall * 0.5f, 0f), tangent, new V3(0.05f, tall * 0.5f, 0.06f), k * 3 + s + 20, grey);
                b.Box(n * r2 + new V3(0f, tall + 0.04f, 0f), tangent, new V3(0f, 1f, 0f), n, new V3(0.16f, 0.04f, 0.055f), Surface.Stone, grey * 0.95f, 1f, 1);
            }
            // The altar stone, lying flat in the middle.
            b.Box(new V3(0f, AltarTop * 0.5f, 0.05f), new V3(0.34f, AltarTop, 0.14f), Surface.Stone, new V3(0.72f, 0.68f, 0.6f), 0f, 1);
            return b.Build();
        }

        // ---- Arena ruin ----

        /// <summary>The arena's sandy floor, at scale 1.</summary>
        public const float ArenaFloor = 0.03f;

        /// <summary>
        /// A ruined oval arena (inspired by the famous one in Rome): an outer wall of three tiers of
        /// arches and an attic, standing full height at the back but crumbled down at the front, stepped
        /// seating inside and a sandy floor. Frogs walk in through an arch and run laps of the floor.
        /// </summary>
        public static MeshData ArenaRuin(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float R = sx * 0.5f - 0.02f;
            const int segs = 28;
            float tier = (sy - 0.1f) / 3f;
            var travertine = White;
            for (int k = 0; k < segs; k++)
            {
                double a0 = Math.PI * 2 * k / segs, a1 = Math.PI * 2 * (k + 1) / segs, am = (a0 + a1) * 0.5;
                var n = new V3((float)Math.Sin(am), 0f, -(float)Math.Cos(am));
                var tangent = new V3(-n.Z, 0f, n.X);
                float width = (float)(2 * Math.PI * R / segs) * 0.5f + 0.004f;
                // How much of the wall still stands: all of it at the back, one tier at the front left.
                double front = Math.Cos(am - 0.5);
                int tiers = front > 0.75 ? 1 : front > 0.35 ? 2 : 3;
                bool attic = tiers == 3 && front < 0.0;
                float hgt = tiers * tier + (attic ? 0.1f : 0f);
                // A broken top: the last tier of a crumbled stretch ends ragged.
                if (tiers < 3) hgt -= ((k * 7) % 4) * 0.025f;
                b.Box(n * (R - 0.04f) + new V3(0f, hgt * 0.5f, 0f), tangent, new V3(0f, 1f, 0f), n, new V3(width, hgt * 0.5f, 0.04f), Surface.Blocks, travertine, 1f, 1, 0.05f);
                for (int t = 0; t < tiers; t++)
                {
                    if (t == tiers - 1 && tiers < 3 && (k * 7) % 4 > 1) break;
                    Opening(b, n * (R + 0.002f) + new V3(0f, t * tier + 0.03f, 0f), n, width * 1.1f, tier * 0.72f, 1);
                    b.Box(n * (R + 0.004f) + new V3(0f, (t + 1) * tier - 0.012f, 0f), tangent, new V3(0f, 1f, 0f), n, new V3(width, 0.012f, 0.008f), Surface.Stone, travertine * 1.05f, 1f, 0);
                }
            }
            // Stepped seating rising from the floor to the wall, and the sandy floor.
            var seats = new V3(0.82f, 0.78f, 0.7f);
            const int steps = 5;
            for (int s = 0; s < steps; s++)
            {
                float r0 = R * (0.6f + 0.06f * s), y = ArenaFloor + 0.06f * (s + 1);
                Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, y, y }, new[] { r0 + 0.06f * R, r0 + 0.06f * R, r0 }, 40, Surface.Stone, seats, 1f);
            }
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, ArenaFloor, ArenaFloor }, new[] { R * 0.6f, R * 0.6f, 0.001f }, 40, Surface.Stone, new V3(0.86f, 0.74f, 0.52f), 0f);
            var m = b.Build();
            // Squash the round arena into an oval.
            float squash = sz / sx;
            for (int k = 0; k < m.Positions.Length; k++)
            {
                var p = m.Positions[k]; m.Positions[k] = new V3(p.X, p.Y, p.Z * squash);
                var q = m.Normals[k]; m.Normals[k] = new V3(q.X, q.Y, q.Z / squash).Normalised;
            }
            return m;
        }
    }
}
