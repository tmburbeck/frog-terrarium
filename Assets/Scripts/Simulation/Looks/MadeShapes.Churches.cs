using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 4, old churches: a Gothic stone chapel, an onion-dome church, a bell
    /// tower and a run of cloister arches. Inspired by old Catholic and Orthodox churches, each with
    /// the cross of its own tradition. Front at -Z, standing on y = 0.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 SlateRoof = new V3(0.3f, 0.32f, 0.36f);
        private static readonly V3 Bronze = new V3(0.55f, 0.4f, 0.2f);

        // ---- Shared helpers ----

        /// <summary>A pitched roof with its ridge along Z, from the eave height up to the ridge.</summary>
        private static void Gable(ShapeBuilder b, float hx, float z0, float z1, float eaveY, float ridgeY, Surface surface, V3 tint, float paint, float w = 0f)
        {
            const float thick = 0.03f;
            float hz = (z1 - z0) * 0.5f, cz = (z0 + z1) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                var top = new V3(0f, ridgeY, cz);
                var low = new V3(side * hx, eaveY, cz);
                var along = low - top;
                float length = along.Length;
                var ax = along * (1f / length);
                var az = new V3(0f, 0f, 1f);
                var ay = V3.Cross(az, ax);
                if (ay.Y < 0f) ay = ay * -1f;
                b.Box((top + low) * 0.5f + ay * (thick * 0.5f), ax, ay, az, new V3(length * 0.5f, thick * 0.5f, hz), surface, tint, paint, 0, w);
            }
        }

        /// <summary>A gable end wall (a triangle) at z, under a roof from eave to ridge, drawn on both sides.</summary>
        private static void GableEnd(ShapeBuilder b, float hx, float z, float eaveY, float ridgeY, Surface surface, V3 tint, float paint, float w = 0f)
        {
            for (int facing = -1; facing <= 1; facing += 2)
            {
                b.BeginPiece();
                var n = new V3(0f, 0f, facing);
                int p = b.Add(new V3(-hx, eaveY, z), n, tint, surface, -hx, eaveY, w, paint);
                int q = b.Add(new V3(hx, eaveY, z), n, tint, surface, hx, eaveY, w, paint);
                int r = b.Add(new V3(0f, ridgeY, z), n, tint, surface, 0f, ridgeY, w, paint);
                if (facing > 0) b.Tri(p, q, r); else b.Tri(p, r, q);
            }
        }

        /// <summary>
        /// A Latin cross (the cross of the Catholic and other Western churches) standing on
        /// <paramref name="foot"/>, <paramref name="height"/> tall, facing along Z.
        /// </summary>
        private static void LatinCross(ShapeBuilder b, V3 foot, float height, V3 tint)
        {
            float t = height * 0.1f;
            b.Box(foot + new V3(0f, height * 0.5f, 0f), new V3(t, height, t), Surface.Metal, tint, 0f, 1);
            b.Box(foot + new V3(0f, height * 0.7f, 0f), new V3(height * 0.6f, t, t), Surface.Metal, tint, 0f, 1);
        }

        /// <summary>
        /// The three-bar Orthodox cross: a short bar for the inscription at the top, the main bar, and
        /// a slanted footrest near the bottom (higher on its viewer's left from the front).
        /// </summary>
        private static void OrthodoxCross(ShapeBuilder b, V3 foot, float height, V3 tint)
        {
            float t = height * 0.08f;
            b.Box(foot + new V3(0f, height * 0.5f, 0f), new V3(t, height, t), Surface.Metal, tint, 0f, 1);
            b.Box(foot + new V3(0f, height * 0.86f, 0f), new V3(height * 0.3f, t, t), Surface.Metal, tint, 0f, 1);
            b.Box(foot + new V3(0f, height * 0.68f, 0f), new V3(height * 0.56f, t, t), Surface.Metal, tint, 0f, 1);
            // Seen from the front, looking along +Z, the viewer's left is -X: that end is the higher one.
            double slant = 0.4;
            var ax = new V3((float)Math.Cos(slant), -(float)Math.Sin(slant), 0f);
            b.Box(foot + new V3(0f, height * 0.25f, 0f), ax, new V3((float)Math.Sin(slant), (float)Math.Cos(slant), 0f), new V3(0f, 0f, 1f),
                new V3(height * 0.17f, t * 0.5f, t * 0.5f), Surface.Metal, tint, 0f, 1);
        }

        // ---- Gothic chapel ----

        /// <summary>The chapel nave's eaves and its ridge, at scale 1, for the frogs' roof climb.</summary>
        public const float ChapelWall = 0.6f, ChapelRidge = 1.1f;

        /// <summary>
        /// A small stone chapel (inspired by old Gothic churches): a nave with buttresses and pointed
        /// windows, a rose window of coloured glass over the pointed door, and a square tower with a tall
        /// slate spire topped by a cross. A second cross stands on the east gable.
        /// </summary>
        public static MeshData GothicChapel(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.36f, hz = sz * 0.5f, wallH = ChapelWall, ridge = ChapelRidge;
            float th = sx * 0.2f, tz = -hz + th + 0.04f, towerH = sy * 0.55f;
            b.Box(new V3(0f, wallH * 0.5f, 0.05f), new V3(hx * 2f, wallH, hz * 2f - 0.1f), Surface.Blocks, White, 1f, 1, 0.05f);
            Gable(b, hx + 0.05f, -hz + 0.05f, hz - 0.02f, wallH - 0.02f, ridge, Surface.Blocks, SlateRoof, 0f, 0.02f);
            GableEnd(b, hx, hz - 0.05f, wallH, ridge - 0.03f, Surface.Blocks, White, 1f, 0.05f);
            LatinCross(b, new V3(0f, ridge - 0.01f, hz - 0.05f), 0.16f, new V3(0.86f, 0.84f, 0.8f));
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 4; k++)
                {
                    float z = -hz + th * 2f + 0.08f + k * (hz * 2f - th * 2f - 0.16f) / 3.5f;
                    b.Box(new V3(side * (hx + 0.03f), wallH * 0.45f, z), new V3(0.06f, wallH * 0.9f, 0.06f), Surface.Blocks, new V3(0.95f, 0.95f, 0.95f), 1f, 1, 0.05f);
                    if (k < 3) Opening(b, new V3(side * (hx + 0.003f), wallH * 0.25f, z + 0.13f), new V3(side, 0f, 0f), 0.07f, wallH * 0.6f, 2);
                }
            // The tower at the front: a pointed door, a rose window, belfry openings and a spire.
            b.Box(new V3(0f, towerH * 0.5f, tz), new V3(th * 2f, towerH, th * 2f), Surface.Blocks, White, 1f, 1, 0.05f);
            Opening(b, new V3(0f, 0f, tz - th - 0.003f), new V3(0f, 0f, -1f), th * 0.7f, towerH * 0.3f, 2);
            var rose = new V3(0f, towerH * 0.47f, tz - th - 0.02f);
            Ring(b, rose, new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), th * 0.33f, 0.016f, Surface.Stone, new V3(0.92f, 0.9f, 0.86f), 1f);
            var glass = new[] { new V3(0.7f, 0.15f, 0.12f), new V3(0.15f, 0.3f, 0.65f), new V3(0.8f, 0.6f, 0.15f) };
            const int petals = 12;
            for (int k = 0; k < petals; k++)
            {
                // The rose window's coloured glass, as a ring of wedges; it glows a little at night.
                double a0 = Math.PI * 2 * k / petals, a1 = Math.PI * 2 * (k + 0.8) / petals;
                float rr = th * 0.3f;
                var c = rose - new V3(0f, 0f, 0.003f);
                var p = c + new V3((float)Math.Cos(a0) * rr, (float)Math.Sin(a0) * rr, 0f);
                var q = c + new V3((float)Math.Cos(a1) * rr, (float)Math.Sin(a1) * rr, 0f);
                b.BeginPiece();
                var n = new V3(0f, 0f, -1f);
                int i0 = b.Add(c, n, glass[k % 3], Surface.Glow, 0f, 0f, 1f, 0f);
                int i1 = b.Add(p, n, glass[k % 3], Surface.Glow, 0f, 0f, 1f, 0f);
                int i2 = b.Add(q, n, glass[k % 3], Surface.Glow, 0f, 0f, 1f, 0f);
                b.Tri(i0, i2, i1);
            }
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                Opening(b, new V3(0f, towerH * 0.72f, tz) + n * (th + 0.003f), n, th * 0.45f, towerH * 0.2f, 2);
            }
            b.Box(new V3(0f, towerH + 0.02f, tz), new V3(th * 2f + 0.05f, 0.04f, th * 2f + 0.05f), Surface.Stone, new V3(0.95f, 0.95f, 0.95f), 1f, 0);
            float spireTop = sy - 0.2f;
            Frustum(b, 0f, tz, towerH + 0.04f, spireTop, th * 0.85f, th * 0.85f, 0.004f, 0.004f, Surface.Blocks, SlateRoof, 0f, 0.02f);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Frustum(b, i * th * 0.88f, tz + j * th * 0.88f, towerH + 0.04f, towerH + 0.2f, 0.03f, 0.03f, 0.002f, 0.002f, Surface.Stone, new V3(0.9f, 0.9f, 0.9f), 1f);
            Lathe(b, new V3(0f, spireTop - 0.03f, tz), new[] { 0f, 0.02f, 0.035f }, new[] { 0.012f, 0.02f, 0.01f }, 10, Surface.Metal, Gold, 0f);
            LatinCross(b, new V3(0f, spireTop, tz), sy - spireTop, Gold);
            return b.Build();
        }

        // ---- Onion-dome church ----

        /// <summary>The onion church's wall top, at scale 1.</summary>
        public const float OnionWall = 0.62f;

        /// <summary>
        /// A white church with onion domes (inspired by old Russian Orthodox churches): a nave under a
        /// steep green roof, a tall drum with a big blue onion dome in the middle and four small gold
        /// domes round it, each crowned with a gold three-bar Orthodox cross, an arched door at the front
        /// and tall windows.
        /// </summary>
        public static MeshData OnionChurch(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.4f, hz = sz * 0.5f - 0.04f, wallH = OnionWall, ridge = wallH + hx * 0.9f;
            b.Box(new V3(0f, wallH * 0.5f, 0f), new V3(hx * 2f, wallH, hz * 2f), Surface.Stone, White, 1f, 1);
            var roof = new V3(0.24f, 0.42f, 0.32f);
            Gable(b, hx + 0.04f, -hz - 0.03f, hz + 0.03f, wallH - 0.02f, ridge, Surface.Metal, roof, 0f);
            for (int e = -1; e <= 1; e += 2) GableEnd(b, hx, e * hz, wallH, ridge - 0.02f, Surface.Stone, White, 1f);
            // A little porch roof over the arched door, and tall windows down each side.
            Opening(b, new V3(0f, 0f, -hz - 0.003f), new V3(0f, 0f, -1f), hx * 0.5f, wallH * 0.62f, 1);
            b.Box(new V3(0f, wallH * 0.7f, -hz - 0.03f), new V3(hx * 0.8f, 0.03f, 0.06f), Surface.Metal, roof, 0f, 0);
            Opening(b, new V3(0f, wallH * 0.78f, -hz - 0.003f), new V3(0f, 0f, -1f), 0.05f, 0.1f, 1);
            for (int side = -1; side <= 1; side += 2)
                for (int k = -1; k <= 1; k++)
                    Opening(b, new V3(side * (hx + 0.003f), wallH * 0.35f, k * hz * 0.55f), new V3(side, 0f, 0f), 0.06f, wallH * 0.45f, 1);
            void Dome(float x, float z, float y0, float drumH, float r, V3 colour, float crossH)
            {
                Lathe(b, new V3(x, y0, z), new[] { 0f, drumH }, new[] { r, r }, 20, Surface.Stone, White, 1f);
                Lathe(b, new V3(x, y0 + drumH - 0.005f, z), new[] { 0f, 0.025f }, new[] { r * 1.12f, r * 1.08f }, 20, Surface.Stone, new V3(0.9f, 0.9f, 0.88f), 1f);
                for (int k = 0; k < 6; k++)
                {
                    double a = Math.PI * 2 * k / 6;
                    var n = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                    Opening(b, new V3(x, y0 + drumH * 0.25f, z) + n * (r + 0.002f), n, r * 0.25f, drumH * 0.5f, 1);
                }
                float yo = y0 + drumH + 0.02f;
                float[] hs = { 0f, 0.3f, 0.55f, 0.8f, 1.05f, 1.3f, 1.55f, 1.75f };
                float[] rs = { 1f, 1.22f, 1.28f, 1.15f, 0.85f, 0.48f, 0.18f, 0.04f };
                var hh = new float[hs.Length]; var rr = new float[rs.Length];
                for (int k = 0; k < hs.Length; k++) { hh[k] = hs[k] * r; rr[k] = rs[k] * r; }
                Lathe(b, new V3(x, yo, z), hh, rr, 24, Surface.Metal, colour, 0f);
                float neck = yo + r * 1.72f;
                Lathe(b, new V3(x, neck, z), new[] { 0f, r * 0.12f, r * 0.2f }, new[] { r * 0.08f, r * 0.12f, r * 0.05f }, 10, Surface.Metal, Gold, 0f);
                OrthodoxCross(b, new V3(x, neck + r * 0.18f, z), crossH, Gold);
            }
            float big = hx * 0.5f, bigY = ridge - 0.12f, bigDrum = 0.3f;
            float bigCross = sy - (bigY + bigDrum + 0.02f + big * 1.9f);
            Dome(0f, 0.05f, bigY, bigDrum, big, new V3(0.18f, 0.32f, 0.62f), bigCross);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Dome(i * hx * 0.62f, 0.05f + j * hz * 0.5f, wallH + 0.04f, 0.19f, hx * 0.24f, Gold, 0.11f);
            return b.Build();
        }

        // ---- Bell tower ----

        /// <summary>The bell tower's belfry floor and its arches' top, at scale 1.</summary>
        public const float BelfryFloor = 1.1f, BelfryTop = 1.42f;

        /// <summary>
        /// A square stone bell tower (inspired by old Italian church towers): a plain shaft with slit
        /// windows and a little clock-less roundel, an open belfry with round arches and a bronze bell
        /// hanging in it, a low pyramid roof and a cross on top. Frogs climb up and sit by the bell.
        /// </summary>
        public static MeshData BellTower(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float h = sx * 0.5f - 0.02f;
            Frustum(b, 0f, 0f, 0f, BelfryFloor, h, h, h - 0.02f, h - 0.02f, Surface.Blocks, White, 1f, 0.05f);
            Opening(b, new V3(0f, 0f, -h - 0.003f), new V3(0f, 0f, -1f), 0.16f, 0.3f, 1);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                for (int k = 1; k <= 2; k++)
                    Opening(b, new V3(0f, BelfryFloor * (0.25f + k * 0.22f), 0f) + n * (h - 0.012f * k + 0.002f), n, 0.035f, 0.13f, 1);
            }
            // A string course, then the belfry: four corner piers and round arches, open all round.
            var trim = new V3(0.93f, 0.92f, 0.88f);
            float hb = h - 0.01f;
            b.Box(new V3(0f, BelfryFloor + 0.015f, 0f), new V3(hb * 2f + 0.04f, 0.03f, hb * 2f + 0.04f), Surface.Stone, trim, 1f, 0);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    b.Box(new V3(i * (hb - 0.04f), (BelfryFloor + BelfryTop) * 0.5f, j * (hb - 0.04f)), new V3(0.08f, BelfryTop - BelfryFloor, 0.08f), Surface.Blocks, White, 1f, 1, 0.05f);
            float spring = BelfryTop - 0.1f, ar = hb - 0.08f;
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                ArchFace(b, n * (hb - 0.04f), across, n, ar, ar, spring, BelfryTop + 0.02f, 0.04f, White, 1f);
            }
            b.Box(new V3(0f, BelfryTop + 0.04f, 0f), new V3(hb * 2f + 0.04f, 0.04f, hb * 2f + 0.04f), Surface.Stone, trim, 1f, 0);
            // The bell on its beam.
            b.Box(new V3(0f, spring + 0.02f, 0f), new V3(hb * 2f - 0.1f, 0.03f, 0.03f), Surface.Planks, new V3(0.4f, 0.28f, 0.18f), 0f, 0);
            Lathe(b, new V3(0f, spring - 0.13f, 0f), new[] { 0f, 0.015f, 0.05f, 0.1f, 0.13f, 0.14f }, new[] { 0.085f, 0.08f, 0.06f, 0.05f, 0.045f, 0f }, 18, Surface.Metal, Bronze, 0f, 0f, true);
            // Low pyramid roof and the cross.
            float roofTop = sy - 0.18f;
            Frustum(b, 0f, 0f, BelfryTop + 0.06f, roofTop, hb + 0.03f, hb + 0.03f, 0.01f, 0.01f, Surface.Blocks, new V3(0.62f, 0.3f, 0.2f), 0f, 0.03f);
            LatinCross(b, new V3(0f, roofTop - 0.01f, 0f), sy - roofTop + 0.01f, new V3(0.25f, 0.24f, 0.22f));
            return b.Build();
        }

        /// <summary>
        /// The face of a wall with a round arch through it, centred at <paramref name="at"/> (x, z) and
        /// running along <paramref name="across"/>: the part above the arch, <paramref name="halfWidth"/>
        /// each way and from the spring line up to <paramref name="top"/>, with the arch's underside.
        /// <paramref name="thick"/> is the wall's depth.
        /// </summary>
        private static void ArchFace(ShapeBuilder b, V3 at, V3 across, V3 facing, float radius, float halfWidth, float spring, float top, float thick, V3 tint, float paint, Surface surface = Surface.Blocks)
        {
            const int n = 12;
            var up = new V3(0f, 1f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                var normal = facing * side;
                var c = new V3(at.X, spring, at.Z) + facing * (side * thick * 0.5f);
                b.BeginPiece();
                int first = b.Count;
                for (int k = 0; k <= n; k++)
                {
                    double a = Math.PI * k / n;
                    float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                    // Where the ray from the arch's middle leaves the face's outline.
                    float tx = Math.Abs(dx) > 1e-5f ? halfWidth / Math.Abs(dx) : float.MaxValue;
                    float ty = dy > 1e-5f ? (top - spring) / dy : float.MaxValue;
                    float t = Math.Min(tx, ty);
                    var inner = c + across * (dx * radius) + up * (dy * radius);
                    var outer = c + across * (dx * t) + up * (dy * t);
                    b.Add(inner, normal, tint, surface, dx * radius, inner.Y, 0.05f, paint);
                    b.Add(outer, normal, tint, surface, dx * t, outer.Y, 0.05f, paint);
                }
                for (int k = 0; k < n; k++)
                {
                    int i0 = first + k * 2;
                    b.Tri(i0, i0 + 1, i0 + 3);
                    b.Tri(i0, i0 + 3, i0 + 2);
                }
                // Fill the top corners, which the rays cut across.
                int tr = b.Add(c + across * halfWidth + up * (top - spring), normal, tint, surface, halfWidth, top, 0.05f, paint);
                int tl = b.Add(c + across * -halfWidth + up * (top - spring), normal, tint, surface, -halfWidth, top, 0.05f, paint);
                int right = first + 1, middle = first + n + 1, left = first + n * 2 + 1;
                b.Tri(right, tr, middle);
                b.Tri(left, middle, tl);
            }
            // The arch's underside.
            b.BeginPiece();
            int s = b.Count;
            for (int k = 0; k <= n; k++)
            {
                double a = Math.PI * k / n;
                var d = across * (float)Math.Cos(a) + up * (float)Math.Sin(a);
                var p = new V3(at.X, spring, at.Z) + d * radius;
                b.Add(p - facing * (thick * 0.5f), d * -1f, tint * 0.9f, surface, k * 0.05f, 0f, 0.05f, paint);
                b.Add(p + facing * (thick * 0.5f), d * -1f, tint * 0.9f, surface, k * 0.05f, thick, 0.05f, paint);
            }
            for (int k = 0; k < n; k++)
            {
                int i0 = s + k * 2;
                b.Tri(i0, i0 + 3, i0 + 1);
                b.Tri(i0, i0 + 2, i0 + 3);
            }
        }

        // ---- Cloister arches ----

        /// <summary>The cloister walk's arches: where they spring and its back wall's top, at scale 1.</summary>
        public const float CloisterSpring = 0.36f, CloisterTop = 0.62f;

        /// <summary>
        /// A section of cloister walk (inspired by the covered walks round monastery gardens): a row of
        /// round arches on slim columns at the front, a back wall and a sloping tiled roof between them.
        /// Draw it in runs round a garden; frogs walk and shelter under it.
        /// </summary>
        public static MeshData Cloister(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f;
            const int bays = 3;
            float bay = sx / bays, r = bay * 0.5f - 0.035f, frontZ = -hz + 0.05f, archTop = CloisterSpring + r + 0.07f;
            var stone = new V3(0.9f, 0.88f, 0.84f);
            b.Box(new V3(0f, 0.015f, 0f), new V3(sx, 0.03f, sz - 0.02f), Surface.Stone, stone * 0.85f, 0f, 2);
            for (int k = 0; k <= bays; k++)
            {
                float x = -hx + k * bay;
                x = Math.Max(-hx + 0.035f, Math.Min(hx - 0.035f, x));
                Lathe(b, new V3(x, 0.03f, frontZ), new[] { 0f, 0.03f, 0.04f, CloisterSpring - 0.08f, CloisterSpring - 0.06f, CloisterSpring - 0.03f }, new[] { 0.032f, 0.03f, 0.022f, 0.02f, 0.03f, 0.032f }, 10, Surface.Stone, White, 1f);
                b.Box(new V3(x, CloisterSpring - 0.015f, frontZ), new V3(0.07f, 0.03f, 0.08f), Surface.Stone, White, 1f, 1);
            }
            for (int k = 0; k < bays; k++)
                ArchFace(b, new V3(-hx + (k + 0.5f) * bay, 0f, frontZ), new V3(1f, 0f, 0f), new V3(0f, 0f, -1f), r, bay * 0.5f, CloisterSpring, archTop, 0.07f, stone, 0f, Surface.Stone);
            // The back wall, with a small round window in each bay.
            b.Box(new V3(0f, CloisterTop * 0.5f, hz - 0.03f), new V3(sx, CloisterTop, 0.06f), Surface.Blocks, White, 1f, 1, 0.05f);
            for (int k = 0; k < bays; k++)
                Opening(b, new V3(-hx + (k + 0.5f) * bay, CloisterSpring, hz - 0.063f), new V3(0f, 0f, -1f), 0.06f, 0.1f, 1);
            // The roof: tiles sloping from the back wall's top down over the arches.
            var high = new V3(0f, CloisterTop + 0.02f, hz);
            var low = new V3(0f, archTop + 0.01f, -hz);
            var along = low - high;
            float length = along.Length;
            var az = along * (1f / length);
            var ax = new V3(1f, 0f, 0f);
            var ay = V3.Cross(az, ax);
            if (ay.Y < 0f) ay = ay * -1f;
            b.Box((high + low) * 0.5f, ax, ay, az, new V3(hx, 0.012f, length * 0.5f), Surface.Blocks, new V3(0.66f, 0.32f, 0.22f), 0f, 2, 0.03f);
            _ = sy;
            return b.Build();
        }
    }
}
