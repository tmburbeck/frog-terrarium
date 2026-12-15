using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmark structures: frog-sized pieces inspired by buildings from around the world.
    /// Part 1 is the ancient world: a pyramid, an obelisk, a frog sphinx, a stepped temple and a ball
    /// court. They are inspired by real styles, not copies of real monuments. Each stands on y = 0
    /// centred on the part's middle, front (door or stair) at -Z. The main body takes the part's
    /// colour; trim, doors, paint and gold are fixed colours.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Gold = new V3(0.83f, 0.66f, 0.26f);
        private static readonly V3 Doorway = new V3(0.05f, 0.04f, 0.035f);

        // ---- Building blocks ----

        /// <summary>A flat four-cornered face, turned to face <paramref name="outward"/>.</summary>
        private static void Quad(ShapeBuilder b, V3 p0, V3 p1, V3 p2, V3 p3, V3 outward, Surface surface, V3 tint, float paint, float w = 0f)
        {
            b.BeginPiece();
            var up = Math.Abs(outward.Y) > 0.9f ? new V3(0f, 0f, 1f) : new V3(0f, 1f, 0f);
            var across = V3.Cross(up, outward).Normalised;
            int a = b.Add(p0, outward, tint, surface, V3.Dot(p0, across), V3.Dot(p0, up), w, paint);
            int c = b.Add(p1, outward, tint, surface, V3.Dot(p1, across), V3.Dot(p1, up), w, paint);
            int d = b.Add(p2, outward, tint, surface, V3.Dot(p2, across), V3.Dot(p2, up), w, paint);
            int e = b.Add(p3, outward, tint, surface, V3.Dot(p3, across), V3.Dot(p3, up), w, paint);
            b.Tri(a, c, d);
            b.Tri(a, d, e);
        }

        /// <summary>
        /// A square block that narrows upward (a pyramid step, a temple tier): half sizes
        /// <paramref name="hx0"/>,<paramref name="hz0"/> at the bottom and <paramref name="hx1"/>,<paramref name="hz1"/> at the top,
        /// centred on <paramref name="cx"/>,<paramref name="cz"/>. With a top lid.
        /// </summary>
        private static void Frustum(ShapeBuilder b, float cx, float cz, float y0, float y1, float hx0, float hz0, float hx1, float hz1,
            Surface surface, V3 tint, float paint, float w = 0f)
        {
            V3 P(float sx, float sz, bool top) => top ? new V3(cx + sx * hx1, y1, cz + sz * hz1) : new V3(cx + sx * hx0, y0, cz + sz * hz0);
            float[,] c = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4;
                var mid = new V3((c[k, 0] + c[n, 0]) * 0.5f, 0.3f, (c[k, 1] + c[n, 1]) * 0.5f);
                Quad(b, P(c[k, 0], c[k, 1], false), P(c[n, 0], c[n, 1], false), P(c[n, 0], c[n, 1], true), P(c[k, 0], c[k, 1], true),
                    mid, surface, tint, paint, w);
            }
            Quad(b, P(-1, -1, true), P(1, -1, true), P(1, 1, true), P(-1, 1, true), new V3(0f, 1f, 0f), surface, tint, paint, w);
        }

        /// <summary>A round shape turned on the vertical axis from (height, radius) pairs, bottom to top.</summary>
        private static void Lathe(ShapeBuilder b, V3 at, float[] heights, float[] radii, int segs, Surface surface, V3 tint, float paint, float w = 0f, bool capBottom = false)
        {
            var c = new List<V3>();
            var r = new List<float>();
            for (int k = 0; k < heights.Length; k++) { c.Add(at + new V3(0f, heights[k], 0f)); r.Add(Math.Max(0.0005f, radii[k])); }
            NatureShapes.Tube(b, c, r, segs, 0, 0f, 0f, capBottom, false, surface, tint, 0f, surface, paint, w);
        }

        /// <summary>
        /// A curved Asian-style roof with <paramref name="sides"/> sides: nearly flat at the eaves,
        /// steep near the top, with the corners turned up. <paramref name="radius"/> is the eave corner's
        /// distance from the middle; it rises <paramref name="rise"/> to a top <paramref name="topFraction"/> as wide.
        /// Drawn on both sides (frogs look up at it from underneath).
        /// </summary>
        private static void SweptRoof(ShapeBuilder b, V3 at, int sides, float radius, float rise, float topFraction, float lift, double turn,
            Surface surface, V3 tint, float paint, float w = 0f)
        {
            const int cols = 10, rows = 6;
            const float thick = 0.018f;
            for (int under = 0; under < 2; under++)
                for (int k = 0; k < sides; k++)
                {
                    double a0 = turn + 2 * Math.PI * k / sides, a1 = turn + 2 * Math.PI * (k + 1) / sides;
                    var c0 = new V3((float)Math.Sin(a0), 0f, (float)Math.Cos(a0));
                    var c1 = new V3((float)Math.Sin(a1), 0f, (float)Math.Cos(a1));
                    var face = (c0 + c1).Normalised;
                    b.BeginPiece();
                    int first = b.Count;
                    for (int i = 0; i < rows; i++)
                    {
                        float t = i / (float)(rows - 1);
                        float r = radius * (1f - t * (1f - topFraction));
                        for (int j = 0; j < cols; j++)
                        {
                            float s = j / (float)(cols - 1);
                            float e = Math.Abs(s * 2f - 1f);
                            var edge = c0 * (1f - s) + c1 * s;
                            float y = rise * t * t + lift * e * e * e * e * (1f - t) * (1f - t) - under * thick;
                            var p = at + edge * r + new V3(0f, y, 0f);
                            var outward = under == 0 ? face * 0.35f + new V3(0f, 1f, 0f) : new V3(0f, -1f, 0f);
                            b.Add(p, outward, under == 0 ? tint : tint * 0.7f, surface, s * r * 2f, t * rise, w, paint);
                        }
                    }
                    b.Grid(first, rows, cols);
                }
        }

        /// <summary>A dark opening on a wall facing <paramref name="facing"/> (a door or window), with a round or pointed top.</summary>
        private static void Opening(ShapeBuilder b, V3 bottomCentre, V3 facing, float width, float height, int top)
        {
            var across = V3.Cross(new V3(0f, 1f, 0f), facing).Normalised;
            float rect = top == 0 ? height : height - width * 0.5f;
            b.Box(bottomCentre + new V3(0f, rect * 0.5f, 0f), across, new V3(0f, 1f, 0f), facing, new V3(width * 0.5f, rect * 0.5f, 0.006f), Surface.Stone, Doorway, 0f, 1);
            if (top == 0) return;
            // The arch: a fan of small boxes (round) or a diamond (pointed).
            var c = bottomCentre + new V3(0f, rect, 0f);
            float r = width * 0.5f;
            if (top == 1)
            {
                for (int k = 0; k < 6; k++)
                {
                    double a = Math.PI * (k + 0.5) / 6;
                    float x = (float)Math.Cos(a) * r * 0.5f, y = (float)Math.Sin(a) * r * 0.5f;
                    b.Box(c + across * x + new V3(0f, y, 0f), across, new V3(0f, 1f, 0f), facing, new V3(r * 0.55f, r * 0.55f * (float)Math.Sin(a) + 0.002f, 0.006f), Surface.Stone, Doorway, 0f, 1);
                }
            }
            else
            {
                var d1 = (across + new V3(0f, 1f, 0f)).Normalised;
                var d2 = V3.Cross(facing, d1);
                b.Box(c, d1, d2, facing, new V3(r * 0.707f, r * 0.707f, 0.006f), Surface.Stone, Doorway, 0f, 1);
            }
        }

        /// <summary>Joins finished shapes into one, keeping their colours and surfaces.</summary>
        private static MeshData Join(params MeshData[] parts)
        {
            var pos = new List<V3>(); var nrm = new List<V3>(); var tint = new List<V3>();
            var extra = new List<float>(); var paint = new List<float>(); var tri = new List<int>();
            foreach (var m in parts)
            {
                int start = pos.Count;
                pos.AddRange(m.Positions); nrm.AddRange(m.Normals); tint.AddRange(m.Tints);
                extra.AddRange(m.Extras); paint.AddRange(m.Paint);
                foreach (int t in m.Triangles) tri.Add(start + t);
            }
            return new MeshData
            {
                Positions = pos.ToArray(), Normals = nrm.ToArray(), Triangles = tri.ToArray(),
                Tints = tint.ToArray(), Extras = extra.ToArray(), Paint = paint.ToArray(),
            };
        }

        // ---- Landmarks ----

        /// <summary>True for the themed landmark pieces.</summary>
        public static bool IsLandmark(PartKind kind) => kind >= PartKind.Pyramid && kind <= PartKind.Campfire;

        /// <summary>A landmark at scale 1, filling its part's size box.</summary>
        private static MeshData LandmarkPiece(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.Pyramid: return Pyramid(i.SizeX, i.SizeY);
                case PartKind.Obelisk: return Obelisk(i.SizeX, i.SizeY);
                case PartKind.FrogSphinx: return FrogSphinx(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.SteppedTemple: return SteppedTemple(i.SizeX, i.SizeY);
                case PartKind.BallCourt: return BallCourt(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Pagoda: return Pagoda(i.SizeX, i.SizeY);
                case PartKind.ToriiGate: return ToriiGate(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.MoonBridge: return MoonBridge(i.SizeX, i.SizeZ);
                case PartKind.StoneLantern: return StoneLantern(i.SizeX, i.SizeY);
                case PartKind.TeaHouse: return TeaHouse(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Pavilion: return Pavilion(i.SizeX, i.SizeY);
                case PartKind.MoonGate: return MoonGate(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.ZigzagBridge: return ZigzagBridge(i.SizeX, i.SizeZ);
                case PartKind.GreatWall: return GreatWall(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Watchtower: return Watchtower(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.GothicChapel: return GothicChapel(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.OnionChurch: return OnionChurch(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.BellTower: return BellTower(i.SizeX, i.SizeY);
                case PartKind.Cloister: return Cloister(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.LeaningTower: return LeaningTower(i.SizeZ, i.SizeY);
                case PartKind.LatticeTower: return LatticeTower(i.SizeX, i.SizeY);
                case PartKind.ClockTower: return ClockTower(i.SizeX, i.SizeY);
                case PartKind.StandingStones: return StandingStones(i.SizeX, i.SizeY);
                case PartKind.ArenaRuin: return ArenaRuin(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.StaveChurch: return StaveChurch(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Longhouse: return Longhouse(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Longship: return Longship(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.RuneStone: return RuneStone(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.FishingCabin: return FishingCabin(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.DomedPalace: return DomedPalace(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Minaret: return Minaret(i.SizeX, i.SizeY);
                case PartKind.CourtyardFountain: return CourtyardFountain(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.SoukStall: return SoukStall(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.DesertTent: return DesertTent(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Windcatcher: return Windcatcher(i.SizeX, i.SizeY);
                case PartKind.MissionChurch: return MissionChurch(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Hacienda: return Hacienda(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.PapelPicado: return PapelPicado(i.SizeX, i.SizeY);
                case PartKind.AndeanTerraces: return AndeanTerraces(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.StoneEnclosure: return StoneEnclosure(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.ThatchedHut: return ThatchedHut(i.SizeX, i.SizeY);
                case PartKind.PaintedWall: return PaintedWall(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.BaobabTreeHouse: return BaobabTreeHouse(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.ChhatriPalace: return ChhatriPalace(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Stepwell: return Stepwell(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.StiltHouse: return StiltHouse(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.TempleTower: return TempleTower(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.DutchWindmill: return DutchWindmill(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.SwissChalet: return SwissChalet(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.GreekChapel: return GreekChapel(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.VenetianBridge: return VenetianBridge(i.SizeX, i.SizeZ);
                case PartKind.MoaiHeads: return MoaiHeads(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.OverwaterHut: return OverwaterHut(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Saloon: return Saloon(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.GeneralStore: return GeneralStore(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.WaterTower: return WaterTower(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.HitchingRail: return HitchingRail(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.FrontierChapel: return FrontierChapel(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Saguaro: return Saguaro(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Tumbleweeds: return Tumbleweeds(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.CoveredWagon: return CoveredWagon(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.MineEntrance: return MineEntrance(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.WindPump: return WindPump(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.LogCabin: return LogCabin(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Campfire: return Campfire(i.SizeX, i.SizeY, i.SizeZ);
                default: return null;
            }
        }

        /// <summary>Height of a pyramid's face above the ground at a point, at scale 1 (0 outside it).</summary>
        public static float PyramidSurface(float sx, float sy, float x, float z)
        {
            float h = sx * 0.5f, d = Math.Max(Math.Abs(x), Math.Abs(z));
            return d >= h ? 0f : Math.Min(sy * 0.9f, sy * (1f - d / h));
        }

        /// <summary>The stepped temple's stair, at scale 1: from the ground at the front to the top platform.</summary>
        public static void TempleStair(float sx, float sy, out float footZ, out float topZ, out float topY)
        {
            float h = sx * 0.5f, shrineH = sy * 0.26f, step = h * 0.13f;
            footZ = -h;
            topZ = -(h - 4 * step - 0.04f);
            topY = sy - shrineH;
        }

        /// <summary>The frog sphinx: the top of its back and the tops of its front paws, at scale 1.</summary>
        public const float SphinxPlinth = 0.1f, SphinxBack = 0.43f, SphinxPaws = 0.17f;

        /// <summary>The ball court's floor, the height of its stone rings and how far out they hang, at scale 1.</summary>
        public const float CourtFloor = 0.03f, CourtRingY = 0.4f, CourtRingX = 0.27f, CourtRingRadius = 0.055f;
        /// <summary>The ball court's rubber ball: its radius.</summary>
        public const float CourtBall = 0.028f;

        /// <summary>
        /// A stone needle (inspired by Egyptian obelisks) on a stepped base, carved with made-up frog
        /// pictures, with a gold tip that catches the light.
        /// </summary>
        public static MeshData Obelisk(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float h = sx * 0.5f, baseH = 0.12f, tip = sy * 0.09f, top = sy - tip;
            Frustum(b, 0f, 0f, 0f, 0.06f, h, h, h, h, Surface.Stone, new V3(0.9f, 0.88f, 0.84f), 1f);
            Frustum(b, 0f, 0f, 0.06f, baseH, h * 0.78f, h * 0.78f, h * 0.74f, h * 0.74f, Surface.Stone, new V3(0.95f, 0.93f, 0.9f), 1f);
            float s0 = h * 0.6f, s1 = h * 0.42f;
            Frustum(b, 0f, 0f, baseH, top, s0, s0, s1, s1, Surface.Stone, White, 1f);
            Frustum(b, 0f, 0f, top, sy, s1, s1, 0.003f, 0.003f, Surface.Metal, Gold, 0f);
            // Carvings down each face: little frogs, ripples and suns, a column of them.
            var cut = new V3(0.62f, 0.58f, 0.52f);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var across = new V3(-n.Z, 0f, n.X);
                for (int k = 0; k < 7; k++)
                {
                    float y = top - 0.12f - k * (top - baseH - 0.25f) / 6.5f;
                    float t = (y - baseH) / (top - baseH);
                    float face = s0 + (s1 - s0) * t;
                    var c = n * (face + 0.002f) + new V3(0f, y, 0f);
                    // The face leans in a little: tip the carvings with it.
                    var up = (new V3(0f, top - baseH, 0f) - n * (s0 - s1)).Normalised;
                    int glyph = (k + f) % 3;
                    if (glyph == 0)
                    {
                        b.Box(c, across, up, n, new V3(face * 0.32f, 0.018f, 0.003f), Surface.Stone, cut, 1f, 1);
                        for (int e = -1; e <= 1; e += 2) b.Box(c + across * (e * face * 0.2f) + up * 0.026f, across, up, n, new V3(0.009f, 0.009f, 0.003f), Surface.Stone, cut, 1f, 1);
                        for (int e = -1; e <= 1; e += 2) b.Box(c + across * (e * face * 0.36f) - up * 0.02f, across, up, n, new V3(0.012f, 0.006f, 0.003f), Surface.Stone, cut, 1f, 1);
                    }
                    else if (glyph == 1)
                    {
                        for (int w = 0; w < 3; w++)
                            b.Box(c + across * ((w - 1) * face * 0.3f) + up * ((w % 2) * 0.008f), across, up, n, new V3(face * 0.13f, 0.005f, 0.003f), Surface.Stone, cut, 1f, 1);
                    }
                    else
                    {
                        b.Box(c, across, up, n, new V3(0.018f, 0.018f, 0.003f), Surface.Stone, cut, 1f, 1);
                        b.Box(c, (across + up).Normalised, V3.Cross(n, (across + up).Normalised), n, new V3(0.018f, 0.018f, 0.003f), Surface.Stone, cut, 1f, 1);
                    }
                }
            }
            return b.Build();
        }

        /// <summary>A ball made by turning a circle, squashed to <paramref name="squash"/> of its height.</summary>
        private static void Blob(ShapeBuilder b, V3 centre, float r, float squash, Surface surface, V3 tint, float paint, int segs = 18)
        {
            const int rows = 9;
            var hs = new float[rows + 1];
            var rs = new float[rows + 1];
            for (int k = 0; k <= rows; k++)
            {
                double a = Math.PI * k / rows;
                hs[k] = r * squash * (1f - (float)Math.Cos(a));
                rs[k] = r * (float)Math.Sin(a);
            }
            Lathe(b, centre - new V3(0f, r * squash, 0f), hs, rs, segs, surface, tint, paint);
        }

        /// <summary>
        /// A frog sphinx: a big stone frog lying on a plinth like the sphinx of Giza, front paws out,
        /// in a striped headcloth, with a wide frog grin. Frogs climb up and sit on its back.
        /// </summary>
        public static MeshData FrogSphinx(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hz = sz * 0.5f;
            b.Box(new V3(0f, SphinxPlinth * 0.5f, 0f), new V3(sx, SphinxPlinth, sz), Surface.Blocks, new V3(0.9f, 0.88f, 0.84f), 1f, 1, 0.05f);
            float y0 = SphinxPlinth;
            // The body: a long low hump, back legs folded at the sides.
            var body = new List<V3>(); var radius = new List<float>();
            float[] zs = { hz - 0.08f, hz - 0.2f, 0.15f, -0.05f, -0.22f };
            float[] rs = { 0.04f, 0.2f, 0.25f, 0.24f, 0.18f };
            for (int k = 0; k < zs.Length; k++) { body.Add(new V3(0f, y0 + 0.15f, zs[k])); radius.Add(rs[k]); }
            var bb = new ShapeBuilder();
            NatureShapes.Tube(bb, body, radius, 20, 0, 0f, 0f, false, true, Surface.Stone, White, 0f, Surface.Stone, 1f, 0f);
            for (int side = -1; side <= 1; side += 2)
                Blob(bb, new V3(side * 0.2f, y0 + 0.1f, hz - 0.3f), 0.14f, 0.75f, Surface.Stone, new V3(0.97f, 0.96f, 0.94f), 1f);
            var squashed = bb.Build();
            for (int k = 0; k < squashed.Positions.Length; k++)
            {
                var p = squashed.Positions[k];
                squashed.Positions[k] = new V3(p.X, p.Y > y0 ? y0 + (p.Y - y0) * 1.1f : Math.Max(p.Y, 0.002f), p.Z);
            }
            // Front paws stretched out on the plinth.
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(new V3(side * 0.15f, y0 + 0.035f, -hz + 0.3f), new V3(0.1f, 0.07f, 0.4f), Surface.Stone, new V3(0.96f, 0.95f, 0.92f), 1f, 2);
                for (int t = -1; t <= 1; t++)
                    Blob(b, new V3(side * 0.15f + t * 0.03f, y0 + 0.03f, -hz + 0.1f), 0.022f, 0.8f, Surface.Stone, White, 1f, 8);
            }
            // The head, with big frog eyes on top and a wide grin.
            var head = new V3(0f, y0 + 0.36f, -0.3f);
            Blob(b, head, 0.17f, 0.72f, Surface.Stone, White, 1f, 22);
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = head + new V3(side * 0.09f, 0.1f, -0.03f);
                Blob(b, eye, 0.052f, 1f, Surface.Stone, new V3(0.98f, 0.97f, 0.95f), 1f, 14);
                Blob(b, eye + new V3(side * 0.006f, 0.004f, -0.045f), 0.017f, 1f, Surface.Stone, Doorway, 0f, 8);
            }
            b.Box(head + new V3(0f, -0.045f, -0.168f), new V3(0.17f, 0.009f, 0.02f), Surface.Stone, new V3(0.35f, 0.3f, 0.26f), 0f, 0);
            // The headcloth: gold and blue stripes behind the head and down both sides to the chest.
            var gold = Gold; var blue = new V3(0.16f, 0.28f, 0.55f);
            for (int k = 0; k < 7; k++)
            {
                float y = head.Y + 0.14f - k * 0.04f;
                float w = 0.17f + k * 0.012f;
                b.Box(new V3(0f, y, head.Z + 0.1f), new V3(w * 2f, 0.04f, 0.1f), Surface.Plastic, k % 2 == 0 ? gold : blue, 0f, 0);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 5; k++)
                    b.Box(new V3(side * 0.16f, head.Y - 0.06f - k * 0.04f, head.Z - 0.04f), new V3(0.06f, 0.04f, 0.09f), Surface.Plastic, k % 2 == 0 ? gold : blue, 0f, 0);
            return Join(b.Build(), squashed);
        }

        /// <summary>
        /// A ball court (inspired by the Mesoamerican ball game): a long alley between two sloping stone
        /// banks, a stone ring high on each bank, and wider end zones. Two frogs bump a rubber ball
        /// back and forth; through a ring wins the point.
        /// </summary>
        public static MeshData BallCourt(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f, alley = 0.2f, bank = sz * 0.6f;
            var plaster = new V3(0.93f, 0.88f, 0.78f);
            b.Box(new V3(0f, CourtFloor * 0.5f, 0f), new V3(sx, CourtFloor, sz), Surface.Stone, plaster, 1f, 2);
            // The banks: a slope up from the alley, then an upright wall to a flat top.
            float slopeTop = CourtRingY - 0.12f, wallX = 0.36f;
            for (int side = -1; side <= 1; side += 2)
            {
                var prof = new[] {
                    new V3(side * alley, CourtFloor, 0f), new V3(side * hx, CourtFloor, 0f), new V3(side * hx, sy, 0f),
                    new V3(side * wallX, sy, 0f), new V3(side * wallX, slopeTop, 0f) };
                Extrude(b, prof, -bank * 0.5f, bank * 0.5f, Surface.Blocks, White, 1f, 0.05f);
                b.Box(new V3(side * (hx + wallX) * 0.5f, sy + 0.015f, 0f), new V3(hx - wallX + 0.03f, 0.03f, bank + 0.03f), Surface.Stone, plaster, 1f, 0);
                // The ring, standing out from the wall with its hole along the alley.
                var ring = new V3(side * CourtRingX, CourtRingY, 0f);
                b.Box(new V3(side * (wallX - 0.012f), CourtRingY, 0f), new V3(0.03f, 0.05f, 0.04f), Surface.Stone, new V3(0.85f, 0.82f, 0.76f), 1f, 0);
                Ring(b, ring, new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), CourtRingRadius, 0.016f, Surface.Stone, new V3(0.85f, 0.82f, 0.76f), 1f);
            }
            // Low walls across the far ends of the end zones, and three markers down the middle.
            for (int end = -1; end <= 1; end += 2)
                b.Box(new V3(0f, CourtFloor + 0.05f, end * (hz - 0.03f)), new V3(sx, 0.1f, 0.06f), Surface.Blocks, White, 1f, 1, 0.05f);
            for (int k = -1; k <= 1; k++)
                Disc(b, new V3(0f, CourtFloor, k * bank * 0.35f), 0.045f, 0.006f, Surface.Stone, new V3(0.55f, 0.32f, 0.24f), 0f);
            return b.Build();
        }

        /// <summary>A flat outline (X, Y; star-shaped round its second corner) pushed out along Z from <paramref name="z0"/> to <paramref name="z1"/>.</summary>
        private static void Extrude(ShapeBuilder b, V3[] outline, float z0, float z1, Surface surface, V3 tint, float paint, float w = 0f)
        {
            int n = outline.Length;
            var middle = new V3(0f, 0f, 0f);
            foreach (var p in outline) middle += p;
            middle = middle * (1f / n);
            for (int k = 0; k < n; k++)
            {
                var p = outline[k]; var q = outline[(k + 1) % n];
                var edge = q - p;
                var outward = new V3(edge.Y, -edge.X, 0f);
                if (V3.Dot(outward, (p + q) * 0.5f - middle) < 0f) outward = outward * -1f;
                Quad(b, new V3(p.X, p.Y, z0), new V3(q.X, q.Y, z0), new V3(q.X, q.Y, z1), new V3(p.X, p.Y, z1), outward.Normalised, surface, tint, paint, w);
            }
            for (int end = 0; end < 2; end++)
            {
                float z = end == 0 ? z0 : z1;
                var n0 = new V3(0f, 0f, end == 0 ? -1f : 1f);
                b.BeginPiece();
                int first = b.Count;
                foreach (var p in outline) b.Add(new V3(p.X, p.Y, z), n0, tint, surface, p.X, p.Y, w, paint);
                for (int k = 2; k < n; k++) b.Tri(first + 1, first + k, first + (k + 1) % n);
            }
        }

        /// <summary>
        /// A desert pyramid (ancient Egypt): four sloping faces of stone courses, a gold capstone and a
        /// small doorway porch at the front that frogs can shelter in.
        /// </summary>
        public static MeshData Pyramid(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float h = sx * 0.5f, cap = sy * 0.1f, capH = h * cap / sy;
            var top = new V3(0f, sy - cap, 0f);
            float[,] c = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4;
                var p0 = new V3(c[k, 0] * h, 0f, c[k, 1] * h);
                var p1 = new V3(c[n, 0] * h, 0f, c[n, 1] * h);
                var q0 = new V3(c[k, 0] * capH, sy - cap, c[k, 1] * capH);
                var q1 = new V3(c[n, 0] * capH, sy - cap, c[n, 1] * capH);
                var mid = new V3((c[k, 0] + c[n, 0]) * 0.5f, 0.5f, (c[k, 1] + c[n, 1]) * 0.5f);
                Quad(b, p0, p1, q1, q0, mid, Surface.Blocks, White, 1f, 0.07f);
            }
            Frustum(b, 0f, 0f, sy - cap, sy, capH, capH, 0.004f, 0.004f, Surface.Metal, Gold, 0f);
            // The porch: two blocks and a lintel around a dark doorway, at the foot of the front face.
            float pz = -h + 0.12f;
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * 0.13f, 0.14f, pz), new V3(0.08f, 0.28f, 0.22f), Surface.Stone, new V3(0.95f, 0.93f, 0.9f), 1f, 1);
            b.Box(new V3(0f, 0.31f, pz), new V3(0.36f, 0.06f, 0.24f), Surface.Stone, new V3(1.02f, 1f, 0.97f), 1f, 0);
            b.Box(new V3(0f, 0.14f, pz + 0.02f), new V3(0.18f, 0.28f, 0.2f), Surface.Stone, Doorway, 0f, 1);
            return b.Build();
        }

        /// <summary>
        /// A stepped temple pyramid (inspired by Mesoamerican temples): five sloping tiers with a
        /// painted band round each, a steep stair up the front between low side walls, and a small
        /// shrine house on top with a dark door and a carved crest.
        /// </summary>
        public static MeshData SteppedTemple(float sx, float sy)
        {
            var b = new ShapeBuilder();
            const int tiers = 5;
            float h = sx * 0.5f, shrineH = sy * 0.26f, tierH = (sy - shrineH) / tiers, step = h * 0.13f;
            var band = new V3(0.62f, 0.3f, 0.22f);
            for (int k = 0; k < tiers; k++)
            {
                float y0 = k * tierH, hk = h - k * step;
                Frustum(b, 0f, 0f, y0, y0 + tierH * 0.8f, hk, hk, hk - 0.04f, hk - 0.04f, Surface.Blocks, White, 1f, 0.05f);
                b.Box(new V3(0f, y0 + tierH * 0.9f, 0f), new V3((hk - 0.03f) * 2f, tierH * 0.2f, (hk - 0.03f) * 2f), Surface.Stone, band, 0f, 1);
            }
            // The stair: a wide flight up the front to the top platform.
            float topY = tiers * tierH, topH = h - (tiers - 1) * step - 0.04f, stairW = sx * 0.2f;
            const int steps = 18;
            float zFoot = -h, zTop = -topH;
            for (int k = 0; k < steps; k++)
            {
                float t0 = k / (float)steps, t1 = (k + 1) / (float)steps;
                float y = topY * t1, z = zFoot + (zTop - zFoot) * t0;
                b.Box(new V3(0f, y * 0.5f, z + (topH - z) * 0.5f - 0.001f), new V3(stairW, y, Math.Abs(topH - z)), Surface.Stone, new V3(0.98f, 0.96f, 0.92f), 1f, 1);
            }
            // Side walls of the stair: two sloping beams.
            for (int side = -1; side <= 1; side += 2)
            {
                var low = new V3(side * (stairW * 0.5f + 0.03f), 0.04f, zFoot + 0.04f);
                var high = new V3(side * (stairW * 0.5f + 0.03f), topY + 0.02f, zTop);
                var along = high - low;
                float len = along.Length;
                var az = along * (1f / len);
                var ax = new V3(1f, 0f, 0f);
                var ay = V3.Cross(az, ax);
                b.Box((low + high) * 0.5f, ax, ay, az, new V3(0.03f, 0.04f, len * 0.5f), Surface.Stone, new V3(0.9f, 0.88f, 0.84f), 1f, 2);
            }
            // The shrine on top.
            float sw = topH * 1.3f, sd = topH * 1.2f, wallH = shrineH * 0.55f;
            b.Box(new V3(0f, topY + wallH * 0.5f, 0.02f), new V3(sw, wallH, sd), Surface.Stone, new V3(0.93f, 0.9f, 0.85f), 1f, 1);
            Opening(b, new V3(0f, topY, 0.02f - sd * 0.5f - 0.003f), new V3(0f, 0f, -1f), sw * 0.32f, wallH * 0.75f, 0);
            b.Box(new V3(0f, topY + wallH + 0.025f, 0.02f), new V3(sw + 0.06f, 0.05f, sd + 0.06f), Surface.Stone, band, 0f, 0);
            // The crest: a pierced comb along the roof.
            float crestH = shrineH - wallH - 0.05f;
            for (int k = -2; k <= 2; k++)
                b.Box(new V3(k * sw * 0.18f, topY + wallH + 0.05f + crestH * 0.5f, 0.06f), new V3(sw * 0.1f, crestH, 0.05f), Surface.Stone, new V3(0.85f, 0.82f, 0.76f), 1f, 1);
            b.Box(new V3(0f, topY + wallH + 0.05f + crestH - 0.02f, 0.06f), new V3(sw * 0.86f, 0.04f, 0.06f), Surface.Stone, band, 0f, 0);
            return b.Build();
        }

    }
}
