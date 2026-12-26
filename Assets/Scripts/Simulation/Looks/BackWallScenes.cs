using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The four scene back walls: a sunken ship, a city skyline, outer space and a cartoon meadow. Each
    /// is a painted panel (<see cref="PanelTint"/>) with cut-out pieces standing in front of it in
    /// layers, so the scene shifts as the camera turns. Used by <see cref="BackWallShapes.Build"/>.
    ///
    /// A piece's distance back is given as a share of the panel's depth (0 at the glass, 1 at the
    /// back), so deep relief simply spreads the same layers further apart. At the end
    /// <see cref="Settle"/> moves every piece with the player's wall shaping and trims it to the
    /// panel. Everything grows and shrinks with the panel's height and width.
    /// </summary>
    internal sealed class BackWallScenes
    {
        /// <summary>The corners a piece gets for each length of wall when the player has shaped the wall, so it can bend.</summary>
        private const float BendStep = 0.3f;

        private readonly ShapeBuilder _b;
        private readonly int _seed;
        private readonly float _w, _h, _depth;
        private readonly bool _bends;
        /// <summary>About where the tank's soil ends: scenes stand on this line.</summary>
        private readonly float _ground;

        private BackWallScenes(ShapeBuilder b, int seed, float width, float height, float depth, bool bends)
        {
            _b = b; _seed = seed; _w = width; _h = height; _depth = depth; _bends = bends;
            _ground = GroundLine(height);
        }

        private static float GroundLine(float height) => Math.Min(0.95f, height * 0.3f);

        /// <summary>Adds the pieces of a scene in front of its panel.</summary>
        public static void Add(ShapeBuilder b, int kind, int seed, float width, float height, float depth, Func<float, float, float> sculpt)
        {
            int first = b.Count;
            var s = new BackWallScenes(b, seed, width, height, depth, sculpt != null);
            switch (kind)
            {
                case BackWallShapes.SunkenShip: s.SunkenShip(); break;
                case BackWallShapes.CitySkyline: s.City(); break;
                case BackWallShapes.OuterSpace: s.Space(); break;
                case BackWallShapes.Cartoon: s.Cartoon(); break;
            }
            b.MoveFrom(first, p => Settle(p, width, height, depth, sculpt));
        }

        /// <summary>Moves a corner with the wall shaping (the same way the panel moves, staying in front of it) and keeps it on the panel.</summary>
        private static V3 Settle(V3 p, float width, float height, float depth, Func<float, float, float> sculpt)
        {
            float x = Math.Max(-width * 0.5f + 0.01f, Math.Min(width * 0.5f - 0.01f, p.X));
            float y = Math.Max(0.005f, Math.Min(height - 0.005f, p.Y));
            float z = Math.Max(0.01f, p.Z);
            if (sculpt != null)
            {
                float s = Math.Max(-1f, Math.Min(1f, sculpt(x, y)));
                z = s >= 0f ? z + (0.006f + 0.03f * Math.Min(1f, z / depth) - z) * s : z - s * BackWallShapes.CarveDepth;
            }
            return new V3(x, y, z);
        }

        // ---- The painted panels ----

        /// <summary>The colour painted on a scene's panel at (x, y). <paramref name="shade"/> is the relief's own light and dark.</summary>
        public static V3 PanelTint(int kind, int seed, float x, float y, float height, float shade)
        {
            float t = NatureShapes.Clamp01((y - GroundLine(height)) / Math.Max(0.1f, height - GroundLine(height)));
            switch (kind)
            {
                case BackWallShapes.SunkenShip:
                {
                    // Deep water: dark below, lighter above, with slanting shafts of light from the surface.
                    var c = Mix(Rgb(18, 52, 70), Rgb(58, 140, 150), t);
                    float ray = BackWallShapes.Fbm((x + y * 0.45f) * 0.7f, 0f, seed + 21, 2);
                    return Mix(c, Rgb(150, 215, 205), 0.55f * BackWallShapes.Smooth(0.52f, 0.75f, ray) * t) * shade;
                }
                case BackWallShapes.CitySkyline:
                {
                    // Just after sunset: orange at the horizon, then pink, then deep blue.
                    var c = t < 0.35f ? Mix(Rgb(250, 160, 92), Rgb(214, 100, 122), t / 0.35f)
                        : t < 0.7f ? Mix(Rgb(214, 100, 122), Rgb(92, 66, 136), (t - 0.35f) / 0.35f)
                        : Mix(Rgb(92, 66, 136), Rgb(32, 36, 88), (t - 0.7f) / 0.3f);
                    float cloud = Cloud(seed, x, y);
                    return Mix(c, Mix(Rgb(255, 196, 150), Rgb(150, 100, 160), t), 0.5f * cloud) * shade;
                }
                case BackWallShapes.OuterSpace:
                {
                    // Nearly black, with clouds of violet and teal gas.
                    var c = Rgb(12, 13, 34);
                    float violet = BackWallShapes.Smooth(0.45f, 0.75f, BackWallShapes.Fbm(x * 0.28f, y * 0.4f, seed, 4));
                    float teal = BackWallShapes.Smooth(0.5f, 0.78f, BackWallShapes.Fbm(x * 0.24f + 9f, y * 0.35f, seed + 13, 4));
                    c = Mix(c, Rgb(112, 52, 150), 0.6f * violet);
                    return Mix(c, Rgb(30, 122, 150), 0.65f * teal) * shade;
                }
                default:
                    // A clear painted sky, paler towards the hills.
                    return Mix(Rgb(196, 236, 246), Rgb(70, 170, 232), t) * shade;
            }
        }

        /// <summary>How much a scene's panel shines by itself (see <see cref="Surface.Paint"/>), so a sky never goes quite black at night.</summary>
        public static float PanelLight(int kind) => kind == BackWallShapes.OuterSpace ? 0.35f : kind == BackWallShapes.CitySkyline ? 0.12f : 0.03f;

        /// <summary>How much long evening cloud there is over the city at (x, y), 0 to 1.</summary>
        public static float Cloud(int seed, float x, float y) => BackWallShapes.Smooth(0.5f, 0.68f, BackWallShapes.Fbm(x * 0.2f, y * 0.9f, seed + 3, 3));

        // ---- Sunken ship ----

        private void SunkenShip()
        {
            var sand = Rgb(150, 142, 108);
            float Floor(float x) => _ground + 0.22f + 0.28f * BackWallShapes.Fbm(x * 0.5f, 0f, _seed + 40, 2);
            Strip(Floor, x => 0f, 0.13f, 0.5f, sand, Surface.Stone);

            int ships = Math.Max(1, (int)Math.Round(_w / 18f));
            for (int i = 0; i < ships; i++)
            {
                float cx = -_w * 0.5f + _w * (i + 0.5f) / ships;
                float k = Math.Min((_h - _ground + 0.4f) / 4.6f, _w / ships / 12.6f);
                Ship(cx, k, i % 2 == 0 ? 1f : -1f, i);
            }

            // Kelp, corals, starfish and fish along the sea floor, leaving the ship in view.
            float size = Math.Min(1f, (_h - _ground) / 4f);
            int kelp = Math.Max(3, (int)(_w * 0.8f));
            for (int i = 0; i < kelp; i++)
            {
                float x = At(i, kelp, 1);
                float near = Math.Abs(H(i, 2) - 0.5f) * 2f;
                Kelp(x, Floor(x) - 0.1f, size * (0.7f + 1.7f * near * near), 0.08f + 0.05f * H(i, 3), i);
            }
            var corals = new[] { Rgb(236, 110, 120), Rgb(244, 150, 70), Rgb(190, 100, 200), Rgb(240, 200, 90) };
            int coral = Math.Max(2, (int)(_w * 0.3f));
            for (int i = 0; i < coral; i++)
            {
                float x = At(i, coral, 5);
                Coral(x, Floor(x) - 0.05f, size * (0.45f + 0.35f * H(i, 6)), corals[Pick(i, 7, corals.Length)], i);
            }
            int fish = Math.Max(2, (int)(_w * 0.5f));
            for (int i = 0; i < fish; i++)
            {
                float x = At(i, fish, 9), y = _ground + (_h - _ground) * (0.35f + 0.55f * H(i, 10)), s = size * (0.12f + 0.09f * H(i, 11));
                float dir = H(i, 12) < 0.5f ? -1f : 1f, f = 0.05f + 0.03f * H(i, 13);
                var c = corals[Pick(i, 14, corals.Length)];
                Poly(f, c, x - dir * s * 0.7f, y, x - dir * s * 1.6f, y + s * 0.6f, x - dir * s * 1.6f, y - s * 0.6f);
                Disc(x, y, s, s * 0.55f, f, c, 10, 0.02f);
                Disc(x + dir * s * 0.55f, y + s * 0.1f, s * 0.13f, s * 0.13f, f - 0.03f, Rgb(15, 15, 20), 6);
            }
        }

        /// <summary>A wrecked wooden ship about 11 long at size 1, leaning over, its middle on <paramref name="cx"/>.</summary>
        private void Ship(float cx, float k, float dir, int n)
        {
            const float lean = 0.09f;
            float y0 = _ground - 0.3f * k;
            float cos = (float)Math.Cos(lean), sin = (float)Math.Sin(lean);
            V3 T(float a, float h, float f) => P(cx + dir * k * (a * cos - h * sin), y0 + k * (a * sin + h * cos), f);
            var wood = Rgb(120, 84, 54);
            var darkWood = Rgb(74, 52, 36);
            var brass = Rgb(196, 152, 72);

            // The hull: from keel to rail, bulging towards the glass, with a high stern and a rising bow.
            float Keel(float a) { float t = a / 5f; return t > 0.5f ? 1.9f * (float)Math.Pow((t - 0.5f) / 0.5f, 2.2) : t < -0.6f ? 0.6f * (float)Math.Pow((-t - 0.6f) / 0.4f, 2.0) : 0f; }
            float Rail(float a) { float t = a / 5f; return 1.85f + 0.75f * t * t + 0.95f * BackWallShapes.Smooth(-2.55f, -2.75f, a) + 0.3f * BackWallShapes.Smooth(3.05f, 3.2f, a); }
            V3 Hull(float a, float v, float front = 0f)
            {
                float t = a / 5f;
                float bulge = (1f - 0.8f * (float)Math.Pow(Math.Abs(t), 2.5)) * (float)Math.Sin(Math.PI * (0.12f + 0.62f * v));
                return T(a, Keel(a) + (Rail(a) - Keel(a)) * v, 0.5f - 0.33f * bulge - front);
            }
            bool Hole(float a, float v)
            {
                float dx = (a - 1.35f) / 1.15f, dy = (v - 0.58f) / 0.3f;
                return dx * dx + dy * dy < 0.75f + 0.5f * NatureShapes.Noise3(new V3(a * 2.6f, v * 9f, n), _seed + 50);
            }
            const int rows = 13, cols = 51;
            _b.BeginPiece();
            int first = _b.Count;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    float a = -5f + 10f * j / (cols - 1), v = i / (float)(rows - 1);
                    float band = i == rows - 3 ? 0.6f : 1f;
                    var c = Mix(Rgb(70, 92, 62), wood, BackWallShapes.Smooth(0.1f, 0.65f, v + 0.35f * (NatureShapes.Noise3(new V3(a, v * 3f, 1f), _seed + 51) - 0.5f))) * band;
                    _b.Add(Hull(a, v), Front, c, Surface.Planks, v * 2.2f, a, 0.2f, 0f);
                }
            for (int i = 0; i < rows - 1; i++)
                for (int j = 0; j < cols - 1; j++)
                {
                    if (Hole(-5f + 10f * (j + 0.5f) / (cols - 1), (i + 0.5f) / (rows - 1))) continue;
                    int p = first + i * cols + j;
                    _b.Tri(p, p + cols, p + 1);
                    _b.Tri(p + 1, p + cols, p + cols + 1);
                }
            // Inside the hole: the dark hold and the ship's ribs.
            Quad(T(-0.2f, 0.3f, 0.52f), T(2.9f, 0.3f, 0.52f), T(2.9f, 1.85f, 0.52f), T(-0.2f, 1.85f, 0.52f), Rgb(14, 16, 20));
            for (int r = 0; r < 5; r++)
            {
                float a = 0.35f + 0.5f * r;
                Rod(darkWood, k * 0.055f, 5, Surface.Bark, T(a, 0.2f, 0.4f), T(a, 0.7f, 0.33f), T(a, 1.3f, 0.33f), T(a, 1.85f, 0.42f));
            }
            // The rail along the deck, and a gilded line under it.
            for (int s = 0; s < 24; s++)
            {
                float a = -5f + 10f * s / 24f, a2 = -5f + 10f * (s + 1) / 24f;
                Quad(Hull(a, 0.95f, 0.02f), Hull(a2, 0.95f, 0.02f), Hull(a2, 1.0f, 0.02f), Hull(a, 1.0f, 0.02f), brass, Surface.Metal);
                if (a > -2.5f && a < 2.9f && s % 2 == 0) Line(T(a, Rail(a), 0.36f), T(a, Rail(a) + 0.3f, 0.36f), 0.05f * k, darkWood);
            }
            Line(T(-2.6f, Rail(-2.4f) + 0.3f, 0.35f), T(0.3f, Rail(0f) + 0.31f, 0.35f), 0.06f * k, darkWood);
            Line(T(1.6f, Rail(1.6f) + 0.3f, 0.35f), T(3f, Rail(2.9f) + 0.3f, 0.35f), 0.06f * k, darkWood);

            // Lantern-lit stern windows and brass portholes: somebody is still home.
            for (int i = 0; i < 3; i++)
            {
                float a = -4.35f + 0.62f * i;
                Quad(Hull(a - 0.2f, 0.66f, 0.03f), Hull(a + 0.2f, 0.66f, 0.03f), Hull(a + 0.2f, 0.88f, 0.03f), Hull(a - 0.2f, 0.88f, 0.03f), darkWood);
                Quad(Hull(a - 0.14f, 0.69f, 0.045f), Hull(a + 0.14f, 0.69f, 0.045f), Hull(a + 0.14f, 0.85f, 0.045f), Hull(a - 0.14f, 0.85f, 0.045f), Rgb(255, 196, 96), Surface.Glow, 0.45f);
                Line(Hull(a, 0.69f, 0.055f), Hull(a, 0.85f, 0.055f), 0.03f * k, darkWood);
            }
            foreach (float a in new[] { -2.2f, -1.2f, -0.2f, 3.1f })
            {
                var c = Hull(a, 0.55f, 0.03f);
                Disc(c.X, c.Y, 0.2f * k, 0.2f * k, c.Z / _depth, brass, 14, 0.015f, Surface.Metal);
                Disc(c.X, c.Y, 0.13f * k, 0.13f * k, c.Z / _depth - 0.025f, Rgb(120, 235, 215), 12, 0f, Surface.Glow, 0.45f);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = -4.4f + 8.4f * H(i + n * 31, 60), v = 0.3f + 0.3f * H(i + n * 31, 61);
                if (Hole(a, v)) continue;
                var c = Hull(a, v, 0.012f);
                float r = k * (0.05f + 0.05f * H(i, 62));
                Disc(c.X, c.Y, r, r, c.Z / _depth, Rgb(200, 200, 184), 7, 0.04f, Surface.Stone);
            }

            // Masts: the main one still stands, the fore one has snapped.
            Rod(wood, 0.1f * k, 8, Surface.Bark, T(-1f, 1.6f, 0.44f), T(-0.95f, 4.45f, 0.44f));
            Rod(wood, 0.1f * k, 8, Surface.Bark, T(2.75f, 1.8f, 0.44f), T(2.85f, 3.1f, 0.44f));
            Rod(wood, 0.085f * k, 8, Surface.Bark, T(2.95f, 3.1f, 0.4f), T(4.7f, 2.45f, 0.3f));
            Rod(wood, 0.08f * k, 7, Surface.Bark, T(4.5f, 2.75f, 0.42f), T(6.1f, 3.5f, 0.42f));
            Rod(wood, 0.06f * k, 7, Surface.Bark, T(-2.75f, 3.72f, 0.38f), T(0.85f, 3.84f, 0.38f));
            // The crow's nest.
            Quad(T(-1.3f, 3.98f, 0.33f), T(-0.62f, 3.98f, 0.33f), T(-0.52f, 4.25f, 0.33f), T(-1.4f, 4.25f, 0.33f), darkWood, Surface.Planks, 0.12f);
            // The sail: grey canvas full of holes, with a ragged bottom.
            const int sr = 9, sc = 21;
            _b.BeginPiece();
            first = _b.Count;
            for (int i = 0; i < sr; i++)
                for (int j = 0; j < sc; j++)
                {
                    float u = j / (float)(sc - 1), d = i / (float)(sr - 1);
                    float drop = 1.35f * (0.72f + 0.55f * NatureShapes.Noise3(new V3(u * 9f, 0f, n), _seed + 53));
                    _b.Add(T(-2.6f + 3.3f * u, 3.72f + 0.11f * u - drop * d, 0.35f - 0.12f * (float)Math.Sin(Math.PI * d) * (float)Math.Sin(Math.PI * u)), Front,
                        Rgb(196, 200, 176) * (1f - 0.35f * d), Surface.Paint, u, d, 0f, 0f);
                }
            for (int i = 0; i < sr - 1; i++)
                for (int j = 0; j < sc - 1; j++)
                {
                    if (i > 1 && NatureShapes.Noise3(new V3(j * 0.55f, i * 0.8f, 3f + n), _seed + 54) > 0.72f) continue;
                    int p = first + i * sc + j;
                    _b.Tri(p, p + sc, p + 1);
                    _b.Tri(p + 1, p + sc, p + sc + 1);
                }
            // Rigging.
            var rope = Rgb(120, 106, 78);
            foreach (var end in new[] { T(-4.9f, 3.5f, 0.42f), T(-2.4f, 2.2f, 0.42f), T(0.6f, 2f, 0.42f), T(2.85f, 3.05f, 0.42f) })
                Rod(rope, 0.016f * k, 4, Surface.Stem, T(-0.95f, 4.3f, 0.43f), end);
            Rod(rope, 0.016f * k, 4, Surface.Stem, T(2.85f, 3f, 0.43f), T(6f, 3.45f, 0.43f));

            // The flag: a frog's skull over crossed flies' wings, or something like it.
            var flag = T(-0.35f, 4.36f, 0.3f);
            float fw = 0.55f * k, fh = 0.26f * k;
            Poly(0.3f, Rgb(24, 24, 28), flag.X - fw, flag.Y - fh, flag.X + fw, flag.Y - fh * 0.8f, flag.X + fw * 0.8f, flag.Y, flag.X + fw, flag.Y + fh * 1.05f, flag.X - fw, flag.Y + fh);
            Skull(flag.X - fw * 0.08f, flag.Y - fh * 0.05f, fh * 0.95f, 0.28f);

            // The treasure, spilled out on the sand under the hole.
            Chest(cx + dir * k * 3.9f, _ground + 0.34f, 0.62f * Math.Max(k, 0.5f), 0.1f);
            // Bubbles rising from the hold.
            for (int i = 0; i < 9; i++)
            {
                var p = T(1.3f + 0.35f * (float)Math.Sin(i * 1.7f), 2.2f + 0.24f * i, 0.2f);
                float r = k * (0.035f + 0.04f * H(i, 64));
                Disc(p.X, p.Y, r, r, 0.2f, Rgb(200, 240, 245), 8, 0.04f, Surface.Plastic);
            }
        }

        /// <summary>A round white frog's skull with big empty eyes.</summary>
        private void Skull(float x, float y, float r, float f)
        {
            var bone = Rgb(236, 234, 220);
            var dark = Rgb(24, 24, 28);
            Disc(x, y - r * 0.1f, r * 0.8f, r * 0.52f, f, bone, 14);
            foreach (float side in new[] { -1f, 1f })
            {
                Disc(x + side * r * 0.45f, y + r * 0.4f, r * 0.33f, r * 0.33f, f, bone, 10);
                Disc(x + side * r * 0.45f, y + r * 0.4f, r * 0.2f, r * 0.2f, f - 0.012f, dark, 8);
            }
            Quad(P(x - r * 0.5f, y - r * 0.3f, f - 0.012f), P(x + r * 0.5f, y - r * 0.3f, f - 0.012f), P(x + r * 0.5f, y - r * 0.2f, f - 0.012f), P(x - r * 0.5f, y - r * 0.2f, f - 0.012f), dark);
        }

        private void Chest(float x, float y, float s, float f)
        {
            var wood = Rgb(128, 74, 40);
            var gold = Rgb(255, 200, 60);
            Slab(x, s * 1.3f, y, y + s * 0.55f, f, 0.12f, wood, Surface.Planks, 0.14f);
            // The open lid, leaning back.
            Slab(x, s * 1.3f, y + s * 0.62f, y + s * 1.05f, f + 0.1f, 0.05f, wood * 0.8f, Surface.Planks, 0.14f);
            foreach (float side in new[] { -0.48f, 0f, 0.48f })
                Quad(P(x + s * (side - 0.05f), y, f - 0.012f), P(x + s * (side + 0.05f), y, f - 0.012f), P(x + s * (side + 0.05f), y + s * 0.55f, f - 0.012f), P(x + s * (side - 0.05f), y + s * 0.55f, f - 0.012f), Rgb(206, 170, 80), Surface.Metal);
            for (int i = 0; i < 14; i++)
            {
                float t = i / 13f * 2f - 1f;
                Disc(x + s * 0.55f * t, y + s * (0.55f + 0.2f * (1f - t * t) * H(i, 66)), s * 0.1f, s * 0.1f, f - 0.02f + 0.05f * H(i, 67), gold, 6, 0.02f, Surface.Glow, 0.3f);
            }
        }

        private void Kelp(float x, float y, float tall, float f, int n)
        {
            const int steps = 9;
            var c = Mix(Rgb(40, 96, 58), Rgb(112, 132, 50), H(n, 70));
            _b.BeginPiece();
            int first = _b.Count;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float bend = 0.16f * (float)Math.Sin(t * 6f + n * 1.7f) * t * Math.Min(1f, tall);
                float half = 0.075f * (1f - 0.85f * t * t) * (i % 2 == 0 ? 1.25f : 0.8f);
                _b.Add(P(x + bend - half, y + tall * t, f), Front, c * (0.6f + 0.6f * t), Surface.Stem, 0f, t, t, 0f);
                _b.Add(P(x + bend + half, y + tall * t, f + 0.03f), Front, c * (0.6f + 0.6f * t), Surface.Stem, 0.1f, t, t, 0f);
            }
            _b.Grid(first, steps + 1, 2);
        }

        private void Coral(float x, float y, float tall, V3 colour, int n)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = -0.9f + 0.45f * i + 0.2f * (H(n * 7 + i, 72) - 0.5f), len = tall * (0.7f + 0.5f * H(n * 7 + i, 73));
                float ex = x + len * (float)Math.Sin(a), ey = y + len * (float)Math.Cos(a);
                Rod(colour, 0.05f * (0.5f + tall), 4, Surface.Stone, P(x, y, 0.09f), P(x + (ex - x) * 0.4f, y + (ey - y) * 0.6f, 0.08f), P(ex, ey, 0.07f));
                Disc(ex, ey, 0.065f * (0.5f + tall), 0.065f * (0.5f + tall), 0.055f, colour * 1.15f, 7, 0.02f, Surface.Stone);
            }
        }

        // ---- City skyline ----

        private void City()
        {
            float room = _h - _ground;
            float quay = _ground + 0.22f * Math.Min(1f, room / 3f);
            // The moon, low over the roofs.
            float mr = 0.17f * room, mx = _w * 0.27f, my = _ground + room * 0.76f;
            Disc(mx, my, mr, mr, 0.555f, Rgb(255, 240, 208), 28, 0f, Surface.Glow, 0.42f);
            foreach (var c in new[] { new V3(-0.35f, 0.25f, 0.2f), new V3(0.3f, -0.1f, 0.26f), new V3(-0.1f, -0.5f, 0.16f), new V3(0.25f, 0.5f, 0.12f) })
                Disc(mx + mr * c.X, my + mr * c.Y, mr * c.Z, mr * c.Z, 0.54f, Rgb(240, 215, 180), 12, 0f, Surface.Glow, 0.36f);

            // Three rows of towers, hazier the further away they are.
            Row(quay, room, 1.0f, 0.24f, 0.46f, 0.5f, Rgb(146, 88, 126), 0f, 100);
            Row(quay, room, 1.15f, 0.2f, 0.56f, 0.4f, Rgb(84, 62, 112), 0.4f, 200);
            int marks = Math.Max(1, (int)Math.Round(_w / 6.5f));
            for (int i = 0; i < marks; i++) Landmark(At(i, marks, 90, 0.3f), quay, room, i, marks);
            Row(quay, room, 1.5f, 0.1f, 0.36f, 0.24f, Rgb(38, 36, 70), 0.55f, 300);

            // The river, with the lights lying on it.
            Strip(x => quay, x => 0f, 0.1f, 2f, Rgb(34, 44, 88), Surface.Plastic);
            int glints = (int)(_w * 3f);
            for (int i = 0; i < glints; i++)
            {
                float x = At(i, glints, 95), y = quay - 0.03f - 0.24f * H(i, 96), w = 0.05f + 0.13f * H(i, 97);
                Lamp(x, y, w, 0.018f, 0.085f, WindowColour(i), 0.5f);
            }
            int bridges = (int)Math.Round(_w / 22f);
            for (int i = 0; i < bridges; i++) Bridge(-_w * 0.5f + _w * (i + 0.5f) / bridges - _w / bridges * 0.18f, quay, Math.Min(1f, room / 4f));
        }

        private V3 WindowColour(int i)
        {
            float h = H(i, 98);
            return h < 0.6f ? Rgb(255, 206, 120) : h < 0.85f ? Rgb(255, 232, 186) : Rgb(150, 220, 255);
        }

        /// <summary>A little light that comes on at night (see <see cref="MadeShapes.NightGlow"/>).</summary>
        private void Lamp(float x, float y, float halfW, float halfH, float f, V3 colour, float bright) =>
            Quad(P(x - halfW, y - halfH, f), P(x + halfW, y - halfH, f), P(x + halfW, y + halfH, f), P(x - halfW, y + halfH, f), colour, Surface.Glow, MadeShapes.NightGlow + bright);

        /// <summary>One row of plain buildings side by side, with some windows lit.</summary>
        private void Row(float foot, float room, float wide, float low, float high, float f, V3 colour, float lit, int salt)
        {
            int count = Math.Max(2, (int)Math.Round(_w / wide));
            for (int i = 0; i < count; i++)
            {
                float x = -_w * 0.5f + _w * (i + 0.5f) / count, w = _w / count * (0.78f + 0.3f * H(i, salt + 1));
                x = Math.Max(-_w * 0.5f + w * 0.5f + 0.02f, Math.Min(_w * 0.5f - w * 0.5f - 0.02f, x));
                float top = foot + room * (low + (high - low) * H(i, salt + 2));
                float own = f + 0.03f * H(i, salt + 3);
                var c = colour * (0.85f + 0.3f * H(i, salt + 4));
                Slab(x, w, 0.02f, top, own, 0.09f, c, Surface.Paint, 0.04f);
                float roof = H(i, salt + 5);
                if (roof < 0.3f) Slab(x, w * 0.55f, top, top + 0.045f * room, own + 0.01f, 0.06f, c, Surface.Paint, 0.04f);
                else if (roof < 0.5f) Line(P(x, top, own + 0.02f), P(x, top + 0.09f * room, own + 0.02f), 0.03f, c);
                else if (roof < 0.62f && lit > 0.5f)
                {
                    // A rooftop water tank on legs.
                    float s = 0.05f * room;
                    Line(P(x - s * 0.6f, top, own + 0.02f), P(x - s * 0.6f, top + s, own + 0.02f), 0.03f, c);
                    Line(P(x + s * 0.6f, top, own + 0.02f), P(x + s * 0.6f, top + s, own + 0.02f), 0.03f, c);
                    Slab(x, s * 1.7f, top + s, top + s * 2.4f, own + 0.01f, 0.04f, c, Surface.Paint, 0.04f);
                    Poly(own + 0.01f, c, x - s, top + s * 2.4f, x + s, top + s * 2.4f, x, top + s * 3.1f);
                }
                if (lit <= 0f) continue;
                Windows(x, w, foot + 0.1f, top - 0.08f, own - 0.012f, lit, salt * 7 + i * 61);
            }
        }

        private void Windows(float x, float w, float bottom, float top, float f, float lit, int salt)
        {
            const float dx = 0.19f, dy = 0.23f;
            int cols = Math.Min(8, (int)((w - 0.08f) / dx)), rows = Math.Min(16, (int)((top - bottom) / dy));
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int id = salt + r * 11 + c;
                    if (H(id, 99) > lit) continue;
                    Lamp(x + (c - (cols - 1) * 0.5f) * dx, top - (r + 0.5f) * dy, 0.045f, 0.062f, f, WindowColour(id), 0.45f + 0.4f * H(id, 94));
                }
        }

        /// <summary>The towers people would put on a postcard: a stepped spire, the Frog Tower, a radio mast, a glass egg and a clock tower.</summary>
        private void Landmark(float x, float foot, float room, int i, int marks)
        {
            const float f = 0.33f;
            var c = Rgb(58, 48, 96);
            float U(float share) => foot + room * share;
            float s = room / 4f;
            x = Math.Max(-_w * 0.5f + 0.75f * s, Math.Min(_w * 0.5f - 0.75f * s, x));
            switch (((i - marks / 2) % 5 + 5) % 5) // the middle one is always the Frog Tower
            {
                case 0: // the Frog Tower: two round eyes on top, a wide smile of lights below
                    Slab(x, 1.0f * s, 0.02f, U(0.66f), f, 0.1f, c, Surface.Paint, 0.04f);
                    Windows(x, 1.0f * s, foot + 0.1f, U(0.6f), f - 0.012f, 0.5f, 900 + i * 67);
                    var green = Rgb(74, 150, 84);
                    Disc(x, U(0.72f), 0.72f * s, 0.4f * s, f - 0.03f, green, 20, 0.05f);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Disc(x + side * 0.4f * s, U(0.82f), 0.23f * s, 0.23f * s, f - 0.05f, green, 14, 0.03f);
                        Disc(x + side * 0.4f * s, U(0.825f), 0.15f * s, 0.15f * s, f - 0.1f, Rgb(255, 236, 150), 12, 0f, Surface.Glow, MadeShapes.NightGlow + 0.8f);
                        Disc(x + side * 0.4f * s, U(0.825f), 0.055f * s, 0.11f * s, f - 0.115f, Rgb(20, 18, 34), 8);
                    }
                    for (int k = 0; k < 9; k++)
                    {
                        float t = k / 4f - 1f;
                        Lamp(x + 0.46f * s * t, U(0.67f) + 0.12f * s * t * t, 0.03f * s, 0.03f * s, f - 0.09f, Rgb(255, 236, 150), 0.8f);
                    }
                    break;
                case 1: // a stepped tower with a spire
                    float[] wide = { 1.15f, 0.85f, 0.55f, 0.28f }, up = { 0.42f, 0.6f, 0.72f, 0.8f };
                    for (int k = 0; k < 4; k++) Slab(x, wide[k] * s, k == 0 ? 0.02f : U(up[k - 1]), U(up[k]), f + 0.012f * k, 0.08f, c, Surface.Paint, 0.04f);
                    Poly(f + 0.05f, c, x - 0.09f * s, U(0.8f), x + 0.09f * s, U(0.8f), x, U(0.97f));
                    Windows(x, 1.15f * s, foot + 0.1f, U(0.4f), f - 0.012f, 0.55f, 1100 + i * 67);
                    Windows(x, 0.85f * s, U(0.43f), U(0.58f), f - 0.006f, 0.7f, 1300 + i * 67);
                    Windows(x, 0.55f * s, U(0.61f), U(0.71f), f + 0.006f, 0.9f, 1400 + i * 67);
                    break;
                case 2: // a radio mast with red lights
                    Line(P(x - 0.42f * s, foot, f), P(x - 0.05f * s, U(0.88f), f), 0.055f, c);
                    Line(P(x + 0.42f * s, foot, f), P(x + 0.05f * s, U(0.88f), f), 0.055f, c);
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k / 7f, b2 = (k + 1) / 7f, wa = 0.42f - 0.37f * a, wb = 0.42f - 0.37f * b2;
                        float ya = foot + (U(0.88f) - foot) * a, yb = foot + (U(0.88f) - foot) * b2;
                        Line(P(x - wa * s, ya, f), P(x + wb * s, yb, f), 0.03f, c);
                        Line(P(x + wa * s, ya, f), P(x - wb * s, yb, f), 0.03f, c);
                    }
                    Slab(x, 0.5f * s, U(0.5f), U(0.55f), f - 0.02f, 0.06f, c, Surface.Paint, 0.04f);
                    Line(P(x, U(0.86f), f), P(x, U(0.97f), f), 0.03f, c);
                    foreach (float y in new[] { 0.525f, 0.74f, 0.97f }) Lamp(x, U(y), 0.05f * s, 0.05f * s, f - 0.04f, Rgb(255, 70, 60), 1f);
                    break;
                case 3: // a glass egg
                    var pts = new List<float>();
                    for (int k = 0; k <= 12; k++) { float t = k / 12f; pts.Add(x + s * EggHalf(t)); pts.Add(foot + (U(0.78f) - foot) * t); }
                    for (int k = 11; k >= 0; k--) { float t = k / 12f; pts.Add(x - s * EggHalf(t)); pts.Add(foot + (U(0.78f) - foot) * t); }
                    Poly(f, Rgb(64, 84, 140), pts.ToArray());
                    for (int k = 1; k < 10; k++)
                    {
                        float t = k / 11f, half = s * EggHalf(t) * 0.92f, y = foot + (U(0.78f) - foot) * t;
                        Lamp(x, y, half, 0.016f, f - 0.012f, Rgb(150, 220, 255), 0.45f);
                    }
                    break;
                default: // a clock tower
                    Slab(x, 0.6f * s, 0.02f, U(0.6f), f, 0.1f, c, Surface.Paint, 0.04f);
                    Slab(x, 0.74f * s, U(0.6f), U(0.77f), f - 0.02f, 0.1f, c * 1.15f, Surface.Paint, 0.04f);
                    Poly(f, c, x - 0.37f * s, U(0.77f), x + 0.37f * s, U(0.77f), x, U(0.94f));
                    Disc(x, U(0.685f), 0.27f * s, 0.27f * s, f - 0.035f, Rgb(255, 240, 200), 18, 0f, Surface.Glow, MadeShapes.NightGlow + 0.8f);
                    Line(P(x, U(0.685f), f - 0.05f), P(x, U(0.685f) + 0.21f * s, f - 0.05f), 0.03f * s, Rgb(20, 18, 34));
                    Line(P(x, U(0.685f), f - 0.05f), P(x + 0.14f * s, U(0.685f) - 0.05f * s, f - 0.05f), 0.035f * s, Rgb(20, 18, 34));
                    Windows(x, 0.6f * s, foot + 0.1f, U(0.55f), f - 0.012f, 0.4f, 1700 + i * 67);
                    break;
            }
        }

        private static float EggHalf(float t) => 0.52f * (float)Math.Sqrt(Math.Max(0f, Math.Sin(Math.PI * (0.18f + 0.82f * t))));

        /// <summary>A hanging bridge over the river, strung with lamps.</summary>
        private void Bridge(float cx, float water, float s)
        {
            var red = Rgb(176, 62, 54);
            const float f = 0.16f;
            float deck = water + 0.3f * s, top = water + 1.45f * s, half = 3.4f * s, tower = 1.7f * s;
            Slab(cx, half * 2f, deck, deck + 0.09f * s, f, 0.05f, red, Surface.Paint, 0.04f);
            foreach (float side in new[] { -1f, 1f }) Slab(cx + side * tower, 0.15f * s, 0.02f, top, f - 0.01f, 0.06f, red, Surface.Paint, 0.04f);
            float Cable(float x)
            {
                float a = Math.Abs(x);
                float t = a < tower ? a / tower : (half - a) / (half - tower);
                return deck + 0.12f * s + (top - deck - 0.14f * s) * t * t;
            }
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a = -half + 2f * half * i / n, b2 = -half + 2f * half * (i + 1) / n;
                Line(P(cx + a, Cable(a), f), P(cx + b2, Cable(b2), f), 0.035f * s, red);
                if (i > 0) Line(P(cx + a, deck, f + 0.01f), P(cx + a, Cable(a), f + 0.01f), 0.014f * s, red);
                if (i % 2 == 0) Lamp(cx + a, Cable(a), 0.03f * s, 0.03f * s, f - 0.02f, Rgb(255, 226, 150), 0.9f);
            }
        }

        // ---- Outer space ----

        private void Space()
        {
            float room = _h - _ground;
            int stars = (int)(_w * 5f);
            for (int i = 0; i < stars; i++)
            {
                float x = At(i, stars, 110), y = _ground + 0.3f + (room - 0.35f) * H(i, 111), big = H(i, 112);
                float r = 0.014f + 0.022f * big * big;
                var c = big > 0.8f ? Rgb(255, 224, 170) : big > 0.6f ? Rgb(170, 210, 255) : Rgb(255, 255, 255);
                if (big > 0.94f)
                {
                    // The brightest ones twinkle with four points.
                    Quad(P(x - 0.1f, y, 0.57f), P(x, y - 0.018f, 0.57f), P(x + 0.1f, y, 0.57f), P(x, y + 0.018f, 0.57f), c, Surface.Glow, 0.9f);
                    Quad(P(x, y - 0.13f, 0.565f), P(x + 0.018f, y, 0.565f), P(x, y + 0.13f, 0.565f), P(x - 0.018f, y, 0.565f), c, Surface.Glow, 0.9f);
                }
                else Quad(P(x - r, y, 0.57f), P(x, y - r, 0.57f), P(x + r, y, 0.57f), P(x, y + r, 0.57f), c, Surface.Glow, 0.4f + 0.4f * big);
            }

            // One set of sights for about every 10 units of wall, each arranged differently.
            int sets = Math.Max(1, (int)Math.Round(_w / 10f));
            float wide = _w / sets;
            for (int i = 0; i < sets; i++)
            {
                float cx = -_w * 0.5f + wide * (i + 0.5f), d = i % 2 == 0 ? 1f : -1f;
                float s = Math.Min(Math.Min(1f, room / 4.05f), wide / 9.4f), up = room / 4.05f;
                float X(float x) => cx + d * x * wide / 10f;
                float Y(float y) => _ground + y * up;
                int look = i + Pick(1, 113, 3);
                switch (look % 3)
                {
                    case 0: Ringed(X(-2.7f), Y(2.75f), 0.82f * s, Rgb(222, 172, 116), Rgb(176, 108, 74), Rgb(236, 208, 160)); break;
                    case 1: Ringed(X(-2.7f), Y(2.75f), 0.82f * s, Rgb(120, 190, 214), Rgb(70, 120, 184), Rgb(196, 224, 236)); break;
                    default: Ringed(X(-2.7f), Y(2.75f), 0.82f * s, Rgb(206, 140, 206), Rgb(128, 84, 178), Rgb(240, 196, 226)); break;
                }
                // A green and blue home world, and a small red one.
                int seed = _seed + 120 + i;
                Planet(X(3.3f), Y(3.05f), 0.55f * s, 0.46f, u =>
                {
                    float land = BackWallShapes.Fbm(u.X * 1.7f + 5f, u.Y * 1.7f, seed, 3);
                    float cloud = BackWallShapes.Fbm(u.X * 1.6f, u.Y * 4f + 9f, seed + 3, 3);
                    var c = land > 0.52f ? Rgb(86, 160, 78) : Rgb(42, 104, 190);
                    return Mix(c, Rgb(255, 255, 255), 0.85f * BackWallShapes.Smooth(0.55f, 0.65f, cloud));
                });
                Planet(X(0.7f), Y(3.55f), 0.24f * s, 0.48f, u => Mix(Rgb(176, 74, 48), Rgb(224, 130, 84), BackWallShapes.Fbm(u.X * 3f, u.Y * 3f, seed + 7, 2)));
                // A shooting star.
                float sx = X(1.5f), sy = Y(2.0f);
                Poly(0.5f, Rgb(170, 214, 255), new[] { sx, sy - 0.035f * s, sx + d * 1.3f * s, sy + 0.42f * s, sx, sy + 0.035f * s }, Surface.Glow, 0.3f);
                Disc(sx, sy, 0.06f * s, 0.06f * s, 0.485f, Rgb(255, 255, 255), 10, 0f, Surface.Glow, 0.9f);
                if (i % 2 == 0) { Saucer(X(-0.15f), Y(2.35f), 0.55f * s); Astronaut(X(2.35f), Y(1.25f), 0.62f * s, d); }
                else { Astronaut(X(0.1f), Y(2.2f), 0.62f * s, d); Saucer(X(2.6f), Y(1.75f), 0.5f * s); }
            }

            // The moon the tank stands on: two grey ridges with craters, and a flag.
            float Back(float x) => _ground + room * (0.1f + 0.13f * BackWallShapes.Fbm(x * 0.45f, 0f, _seed + 130, 3));
            float Fore(float x) => _ground + room * (0.03f + 0.09f * BackWallShapes.Fbm(x * 0.6f, 4f, _seed + 131, 3));
            Strip(Back, x => 0f, 0.3f, 0.25f, Rgb(104, 104, 118), Surface.Stone);
            Strip(Fore, x => 0f, 0.17f, 0.25f, Rgb(150, 150, 160), Surface.Stone);
            int craters = Math.Max(2, (int)(_w * 0.6f));
            for (int i = 0; i < craters; i++)
            {
                bool far = i % 3 == 0;
                float x = At(i, craters, 132), r = 0.09f + 0.13f * H(i, 133), f = far ? 0.285f : 0.155f;
                float y = (far ? Back(x) : Fore(x)) - r * 0.45f - 0.03f;
                Disc(x, y, r, r * 0.3f, f, far ? Rgb(136, 136, 150) : Rgb(190, 190, 198), 12, 0f, Surface.Stone);
                Disc(x, y - r * 0.03f, r * 0.76f, r * 0.2f, f - 0.012f, far ? Rgb(70, 70, 84) : Rgb(98, 98, 110), 12, 0f, Surface.Stone);
            }
            float px = -_w * 0.5f + wide * 0.38f, py = Fore(px) - 0.04f, k = 0.2f * room;
            Line(P(px, py, 0.14f), P(px, py + k * 1.35f, 0.14f), 0.035f, Rgb(210, 214, 220));
            Quad(P(px, py + k * 0.72f, 0.135f), P(px + k * 1.05f, py + k * 0.72f, 0.135f), P(px + k * 1.05f, py + k * 1.33f, 0.135f), P(px, py + k * 1.33f, 0.135f), Rgb(60, 150, 90));
            FrogFace(px + k * 0.52f, py + k * 0.98f, k * 0.25f, 0.12f, Rgb(170, 226, 120), 0.01f);
        }

        /// <summary>The front half of a planet, painted by a colour for each direction (x and y from -1 to 1).</summary>
        private void Planet(float x, float y, float r, float f, Func<V3, V3> colour)
        {
            int rings = r > 0.6f ? 8 : 6, segs = r > 0.6f ? 22 : 16;
            const float bulge = 0.16f;
            _b.BeginPiece();
            int first = _b.Count;
            for (int i = 0; i <= rings; i++)
            {
                double a = Math.PI * 0.5 * i / rings;
                for (int j = 0; j <= segs; j++)
                {
                    double t = 2 * Math.PI * (j % segs) / segs;
                    var u = new V3((float)(Math.Sin(a) * Math.Cos(t)), (float)(Math.Sin(a) * Math.Sin(t)), -(float)Math.Cos(a));
                    // Lit from the upper left: the far edge falls into shadow.
                    float light = NatureShapes.Clamp01(0.62f - 0.45f * u.X + 0.35f * u.Y - 0.35f * u.Z);
                    _b.Add(P(x + r * u.X, y + r * u.Y, f + bulge * u.Z), u, colour(u) * (0.2f + 0.8f * light), Surface.Paint, u.X, u.Y, 0.25f, 0f);
                }
            }
            _b.Grid(first, rings + 1, segs + 1);
        }

        private void Ringed(float x, float y, float r, V3 light, V3 dark, V3 ring)
        {
            const float f = 0.4f;
            const float tilt = 0.32f;
            Planet(x, y, r, f, u =>
            {
                float lat = u.Y * (float)Math.Cos(tilt) - u.X * (float)Math.Sin(tilt) + 0.05f * (float)Math.Sin(u.X * 6f);
                return Mix(light, dark, 0.5f + 0.5f * (float)Math.Sin(lat * 13f + 1.5f * (float)Math.Sin(lat * 5f)));
            });
            // The rings go behind the planet above and in front of it below.
            for (int band = 0; band < 2; band++)
            {
                float inner = band == 0 ? 1.3f : 1.7f, outer = band == 0 ? 1.64f : 1.92f;
                const int segs = 44;
                _b.BeginPiece();
                int first = _b.Count;
                for (int j = 0; j <= segs; j++)
                {
                    double t = 2 * Math.PI * (j % segs) / segs;
                    float cx = (float)Math.Cos(t), sy = (float)Math.Sin(t) * 0.24f;
                    float z = sy > 0f ? f + 0.03f : f - 0.19f;
                    foreach (float rr in new[] { inner, outer })
                    {
                        float ex = cx * rr * r, ey = sy * rr * r;
                        _b.Add(P(x + ex * (float)Math.Cos(tilt) - ey * (float)Math.Sin(tilt), y + ex * (float)Math.Sin(tilt) + ey * (float)Math.Cos(tilt), z), Front,
                            ring * (band == 0 ? 0.85f : 0.6f), Surface.Paint, 0f, 0f, 0.3f, 0f);
                    }
                }
                _b.Grid(first, segs + 1, 2);
            }
        }

        private void Saucer(float x, float y, float s)
        {
            var metal = Rgb(176, 184, 198);
            Poly(0.28f, Rgb(120, 240, 190), new[] { x - 0.28f * s, y - 0.1f * s, x + 0.28f * s, y - 0.1f * s, x + 0.62f * s, y - 1.25f * s, x - 0.62f * s, y - 1.25f * s }, Surface.Glow, 0.06f);
            Disc(x, y + 0.22f * s, 0.46f * s, 0.42f * s, 0.25f, Rgb(130, 214, 220), 18, 0.05f, Surface.Plastic);
            FrogFace(x, y + 0.3f * s, 0.24f * s, 0.18f, Rgb(120, 200, 90), 0.01f);
            Disc(x, y, s, 0.27f * s, 0.2f, metal, 26, 0.09f, Surface.Metal);
            for (int i = 0; i < 5; i++)
            {
                float t = i / 2f - 1f;
                Disc(x + 0.74f * s * t, y - 0.06f * s + 0.05f * s * t * t, 0.07f * s, 0.07f * s, 0.1f, i % 2 == 0 ? Rgb(255, 210, 90) : Rgb(255, 110, 120), 9, 0f, Surface.Glow, 0.7f);
            }
        }

        /// <summary>A frog in a white space suit, floating on a line.</summary>
        private void Astronaut(float x, float y, float s, float d)
        {
            var suit = Rgb(232, 234, 240);
            var grey = Rgb(150, 156, 170);
            Slab(x, 0.95f * s, y - 0.62f * s, y + 0.12f * s, 0.29f, 0.05f, grey, Surface.Paint, 0.1f);
            foreach (float side in new[] { -1f, 1f })
            {
                Rod(suit, 0.14f * s, 8, Surface.Paint, P(x + side * 0.3f * s, y - 0.15f * s, 0.24f), P(x + side * 0.68f * s, y - 0.2f * s, 0.22f), P(x + side * 0.9f * s, y + (side * d > 0f ? 0.3f : -0.4f) * s, 0.2f));
                Rod(suit, 0.16f * s, 8, Surface.Paint, P(x + side * 0.2f * s, y - 0.6f * s, 0.24f), P(x + side * 0.52f * s, y - 0.8f * s, 0.21f), P(x + side * 0.34f * s, y - 1.12f * s, 0.23f));
                Disc(x + side * 0.42f * s, y - 1.16f * s, 0.24f * s, 0.12f * s, 0.18f, grey, 10, 0.03f);
                Disc(x + side * 0.92f * s, y + (side * d > 0f ? 0.36f : -0.46f) * s, 0.14f * s, 0.14f * s, 0.18f, grey, 10, 0.03f);
            }
            Disc(x, y - 0.36f * s, 0.44f * s, 0.46f * s, 0.2f, suit, 18, 0.08f);
            Quad(P(x - 0.2f * s, y - 0.5f * s, 0.105f), P(x + 0.2f * s, y - 0.5f * s, 0.105f), P(x + 0.2f * s, y - 0.28f * s, 0.105f), P(x - 0.2f * s, y - 0.28f * s, 0.105f), grey);
            Lamp3(x - 0.1f * s, y - 0.39f * s, 0.04f * s, 0.09f, Rgb(255, 90, 80));
            Lamp3(x + 0.1f * s, y - 0.39f * s, 0.04f * s, 0.09f, Rgb(110, 240, 130));
            Disc(x, y + 0.3f * s, 0.56f * s, 0.5f * s, 0.17f, suit, 22, 0.05f);
            Disc(x, y + 0.3f * s, 0.45f * s, 0.38f * s, 0.105f, Rgb(40, 58, 96), 20);
            FrogFace(x, y + 0.24f * s, 0.3f * s, 0.09f, Rgb(110, 190, 80), 0.01f);
            Rod(grey, 0.022f * s, 4, Surface.Stem, P(x - d * 0.45f * s, y - 0.4f * s, 0.27f), P(x - d * 0.95f * s, y - 0.75f * s, 0.27f), P(x - d * 1.4f * s, y - 0.45f * s, 0.27f), P(x - d * 1.75f * s, y - 0.85f * s, 0.27f));
        }

        private void Lamp3(float x, float y, float r, float f, V3 colour) => Disc(x, y, r, r, f, colour, 8, 0f, Surface.Glow, 0.6f);

        // ---- Cartoon meadow ----

        private static readonly V3 Ink = Rgb(38, 34, 52);

        private void Cartoon()
        {
            float room = _h - _ground, s = Math.Min(1f, room / 4f);

            // Rainbows and suns, one of each for about every 24 units of wall.
            int skies = Math.Max(1, (int)Math.Round(_w / 24f));
            for (int i = 0; i < skies; i++)
            {
                float mid = -_w * 0.5f + _w * (i + 0.5f) / skies, part = _w / skies;
                float r = Math.Min(3.1f * s, part * 0.3f);
                if (r > room * 0.5f) Rainbow(mid + part * 0.2f, _ground + room * 0.12f, r); // (a small one would hide behind the hills)
                Sun(mid - part * 0.24f, _ground + room * 0.76f, Math.Min(0.55f * s, part * 0.09f));
            }
            int clouds = Math.Max(1, (int)Math.Round(_w / 5.5f));
            for (int i = 0; i < clouds; i++)
            {
                float x = At(i, clouds, 140, 0.5f), size = s * (0.5f + 0.3f * H(i, 142));
                if (Nearest(x, skies, -0.24f) < 0.8f * s + 1.3f * size) continue; // never over the sun's face
                CloudPuff(x, _ground + room * (0.62f + 0.28f * H(i, 141)), size, 0.36f + 0.02f * (i % 3));
            }

            // Three rolling hills, one in front of the other.
            float Far(float x) => _ground + room * (0.36f + 0.09f * (float)Math.Sin(x * 0.62f + _seed) + 0.03f * (float)Math.Sin(x * 1.5f));
            float Middle(float x) => _ground + room * (0.21f + 0.075f * (float)Math.Sin(x * 0.5f + 2.1f + _seed) + 0.02f * (float)Math.Sin(x * 1.9f));
            float Near(float x) => _ground + room * (0.07f + 0.045f * (float)Math.Sin(x * 0.8f + 4f + _seed));
            Hill(Far, 0.31f, Rgb(120, 200, 150));
            Hill(Middle, 0.235f, Rgb(104, 196, 84));
            Hill(Near, 0.12f, Rgb(70, 160, 62));

            int trees = Math.Max(2, (int)(_w / 3.4f));
            for (int i = 0; i < trees; i++)
            {
                float x = At(i, trees, 145);
                bool far = i % 2 == 0;
                Tree(x, far ? Far(x) : Middle(x), s * (far ? 0.55f : 0.8f) * (0.85f + 0.3f * H(i, 146)), far ? 0.29f : 0.21f, i);
            }
            // Somebody is watching from behind the front hill.
            int frogs = Math.Max(1, (int)Math.Round(_w / 13f));
            for (int i = 0; i < frogs; i++)
            {
                float x = FrogX(i, frogs), r = 0.82f * s;
                PeekingFrog(x, Near(x) + 0.28f * r, r, 0.185f, i);
                float hx = x + (i % 2 == 0 ? -1f : 1f) * Math.Min(3.1f, _w / frogs * 0.34f);
                Toadstool(hx, Near(hx) - 0.06f, 0.95f * s, 0.1f, i);
            }
            var petals = new[] { Rgb(255, 120, 150), Rgb(255, 214, 80), Rgb(255, 255, 255), Rgb(176, 130, 240), Rgb(255, 150, 70) };
            int flowers = Math.Max(3, (int)(_w * 0.35f));
            for (int i = 0; i < flowers; i++)
            {
                float x = At(i, flowers, 150);
                bool hides = false; // no flowers across a frog's face
                for (int k = 0; k < frogs; k++) hides |= Math.Abs(x - FrogX(k, frogs)) < 1.05f * s;
                if (hides) continue;
                Flower(x, Near(x) - 0.04f, s * (0.34f + 0.3f * H(i, 151)), 0.055f, petals[Pick(i, 152, petals.Length)]);
            }
            int flies = Math.Max(1, (int)(_w / 9f));
            for (int i = 0; i < flies; i++)
            {
                float x = At(i, flies, 155), y = _ground + room * (0.38f + 0.22f * H(i, 156)), r = 0.13f * s;
                var c = petals[Pick(i, 157, petals.Length)];
                foreach (float side in new[] { -1f, 1f })
                {
                    Inked(x + side * r * 0.8f, y + r * 0.45f, r * 0.75f, r * 0.7f, 0.08f, c, 9, 0f, 0.025f);
                    Inked(x + side * r * 0.6f, y - r * 0.5f, r * 0.5f, r * 0.5f, 0.08f, c * 0.8f, 8, 0f, 0.025f);
                }
                Disc(x, y, r * 0.16f, r * 0.85f, 0.06f, Ink, 7);
            }
        }

        /// <summary>Where a peeking frog sits: near the middle of its share of the wall.</summary>
        private float FrogX(int i, int frogs) => -_w * 0.5f + _w * (i + 0.5f) / frogs + (i % 2 == 0 ? 0.12f : -0.12f) * _w / frogs;

        /// <summary>How far x is from the nearest of <paramref name="parts"/> points, one in each equal part of the wall, <paramref name="off"/> of a part from its middle.</summary>
        private float Nearest(float x, int parts, float off)
        {
            float best = float.MaxValue;
            for (int i = 0; i < parts; i++) best = Math.Min(best, Math.Abs(x + _w * 0.5f - _w * (i + 0.5f + off) / parts));
            return best;
        }

        /// <summary>A disc with a dark drawn outline round it.</summary>
        private void Inked(float x, float y, float rx, float ry, float f, V3 colour, int segs = 16, float dome = 0f, float ink = 0.045f)
        {
            // Only a rim, tucked just under the edge: a whole dark disc behind would show through where the wall is shaped.
            _b.BeginPiece();
            int first = _b.Count;
            for (int j = 0; j <= segs; j++)
            {
                double a = 2 * Math.PI * (j % segs) / segs;
                float cx = (float)Math.Cos(a), sy = (float)Math.Sin(a);
                _b.Add(P(x + rx * 0.9f * cx, y + ry * 0.9f * sy, f + 0.012f), Front, Ink, Surface.Paint, 0f, 0f, 0f, 0f);
                _b.Add(P(x + (rx + ink) * cx, y + (ry + ink) * sy, f + 0.012f), Front, Ink, Surface.Paint, 0f, 0f, 0f, 0f);
            }
            _b.Grid(first, segs + 1, 2);
            Disc(x, y, rx, ry, f, colour, segs, dome);
        }

        private void Hill(Func<float, float> top, float f, V3 colour)
        {
            Strip(x => top(x) + 0.05f, x => top(x) - 0.06f, f + 0.012f, 0.45f, Ink, Surface.Paint);
            Strip(top, x => 0f, f, 0.45f, colour, Surface.Paint);
        }

        private void Rainbow(float x, float y, float r)
        {
            var colours = new[] { Rgb(240, 84, 84), Rgb(250, 156, 64), Rgb(252, 220, 84), Rgb(110, 204, 100), Rgb(84, 160, 236), Rgb(160, 110, 220) };
            const int segs = 22;
            void Arc(float inner, float outer, float f, V3 c)
            {
                _b.BeginPiece();
                int first = _b.Count;
                for (int j = 0; j <= segs; j++)
                {
                    double t = Math.PI * j / segs;
                    foreach (float rr in new[] { inner, outer }) _b.Add(P(x + rr * (float)Math.Cos(t), y + rr * (float)Math.Sin(t), f), Front, c, Surface.Paint, 0f, 0f, 0f, 0f);
                }
                _b.Grid(first, segs + 1, 2);
            }
            float band = r * 0.065f;
            Arc(r - 0.05f, r + 0.045f, 0.53f, Ink);
            Arc(r - band * 6f - 0.045f, r - band * 6f + 0.05f, 0.53f, Ink);
            for (int i = 0; i < colours.Length; i++) Arc(r - band * (i + 1), r - band * i, 0.515f, colours[i]);
        }

        private void Sun(float x, float y, float r)
        {
            for (int i = 0; i < 12; i++)
            {
                double a = 2 * Math.PI * i / 12, half = 0.17;
                float len = r * (i % 2 == 0 ? 1.75f : 1.5f);
                float ax = (float)Math.Cos(a - half), ay = (float)Math.Sin(a - half), bx = (float)Math.Cos(a + half), by = (float)Math.Sin(a + half);
                Poly(0.51f, i % 2 == 0 ? Rgb(255, 176, 50) : Rgb(255, 214, 80), x + ax * r * 1.12f, y + ay * r * 1.12f, x + len * (float)Math.Cos(a), y + len * (float)Math.Sin(a), x + bx * r * 1.12f, y + by * r * 1.12f);
            }
            Inked(x, y, r, r, 0.48f, Rgb(255, 216, 70), 28, 0.05f);
            Face(x, y, r, 0.42f, true);
        }

        /// <summary>Two eyes, a smile and rosy cheeks on something round.</summary>
        private void Face(float x, float y, float r, float f, bool cheeks)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Disc(x + side * r * 0.32f, y + r * 0.2f, r * 0.11f, r * 0.17f, f, Ink, 10);
                Disc(x + side * r * 0.32f + r * 0.03f, y + r * 0.27f, r * 0.04f, r * 0.05f, f - 0.012f, Rgb(255, 255, 255), 6);
                if (cheeks) Disc(x + side * r * 0.58f, y - r * 0.12f, r * 0.14f, r * 0.09f, f, Rgb(255, 140, 110), 10);
            }
            Smile(x, y - r * 0.1f, r * 0.38f, r * 0.32f, r * 0.08f, f);
        }

        private void Smile(float x, float y, float half, float deep, float thick, float f)
        {
            const int n = 10;
            _b.BeginPiece();
            int first = _b.Count;
            for (int i = 0; i <= n; i++)
            {
                float t = 2f * i / n - 1f, yy = y - deep * (1f - t * t), th = thick * (0.35f + 0.65f * (1f - t * t));
                _b.Add(P(x + half * t, yy - th * 0.5f, f), Front, Ink, Surface.Paint, 0f, 0f, 0f, 0f);
                _b.Add(P(x + half * t, yy + th * 0.5f, f), Front, Ink, Surface.Paint, 0f, 0f, 0f, 0f);
            }
            _b.Grid(first, n + 1, 2);
        }

        private void CloudPuff(float x, float y, float s, float f)
        {
            var white = Rgb(255, 255, 255);
            foreach (var p in new[] { new V3(-0.85f, -0.08f, 0.38f), new V3(-0.33f, 0.14f, 0.54f), new V3(0.32f, 0.18f, 0.6f), new V3(0.9f, -0.05f, 0.42f) })
                Inked(x + p.X * s, y + p.Y * s, p.Z * s * 1.12f, p.Z * s, f, white, 13, 0.04f);
        }

        private void Tree(float x, float y, float s, float f, int n)
        {
            var leaf = Pick(n, 147, 3) == 0 ? Rgb(255, 160, 180) : Pick(n, 147, 3) == 1 ? Rgb(60, 160, 90) : Rgb(150, 210, 70);
            Line(P(x, y - 0.1f, f + 0.012f), P(x, y + 0.75f * s, f + 0.012f), 0.16f * s + 0.07f, Ink);
            Line(P(x, y - 0.1f, f), P(x, y + 0.75f * s, f), 0.16f * s, Rgb(158, 104, 62));
            Inked(x, y + 1.02f * s, 0.48f * s, 0.52f * s, f - 0.02f, leaf, 15, 0.03f);
            Disc(x - 0.15f * s, y + 1.2f * s, 0.15f * s, 0.12f * s, f - 0.055f, Mix(leaf, Rgb(255, 255, 255), 0.45f), 10);
        }

        private void Flower(float x, float y, float tall, float f, V3 petal)
        {
            Line(P(x, y, f + 0.024f), P(x, y + tall, f + 0.024f), 0.05f, Rgb(40, 110, 48));
            float r = 0.085f + 0.1f * tall;
            for (int i = 0; i < 5; i++)
            {
                double a = Math.PI * 2 * i / 5 + 0.3;
                Inked(x + r * (float)Math.Cos(a), y + tall + r * (float)Math.Sin(a), r * 0.62f, r * 0.62f, f, petal, 6, 0f, 0.022f);
            }
            Disc(x, y + tall, r * 0.55f, r * 0.55f, f - 0.015f, Rgb(255, 200, 60), 9);
        }

        private void PeekingFrog(float x, float y, float r, float f, int n)
        {
            var green = n % 3 == 1 ? Rgb(90, 190, 220) : n % 3 == 2 ? Rgb(250, 160, 80) : Rgb(130, 214, 74);
            foreach (float side in new[] { -1f, 1f }) Inked(x + side * 0.5f * r, y + 0.55f * r, 0.36f * r, 0.36f * r, f + 0.004f, green, 16, 0.02f);
            Inked(x, y, r * 1.02f, r * 0.68f, f, green, 24, 0.03f);
            foreach (float side in new[] { -1f, 1f })
            {
                Disc(x + side * 0.5f * r, y + 0.6f * r, 0.25f * r, 0.26f * r, f - 0.04f, Rgb(255, 255, 255), 16);
                Disc(x + side * 0.5f * r + 0.05f * r, y + 0.58f * r, 0.13f * r, 0.17f * r, f - 0.052f, Ink, 12);
                Disc(x + side * 0.5f * r + 0.01f * r, y + 0.68f * r, 0.05f * r, 0.06f * r, f - 0.064f, Rgb(255, 255, 255), 8);
                Disc(x + side * 0.72f * r, y + 0.02f * r, 0.13f * r, 0.08f * r, f - 0.04f, Rgb(255, 150, 140), 10);
                Disc(x + side * 0.1f * r, y + 0.26f * r, 0.025f * r, 0.035f * r, f - 0.04f, Ink, 6);
            }
            Smile(x, y + 0.16f * r, 0.56f * r, 0.26f * r, 0.07f * r, f - 0.04f);
        }

        /// <summary>A toadstool somebody lives in.</summary>
        private void Toadstool(float x, float y, float s, float f, int n)
        {
            var cream = Rgb(250, 236, 206);
            var red = n % 2 == 0 ? Rgb(230, 66, 60) : Rgb(150, 90, 210);
            var stalk = new[] { x - 0.34f * s, y, x + 0.34f * s, y, x + 0.24f * s, y + 0.72f * s, x - 0.24f * s, y + 0.72f * s };
            Poly(f + 0.012f, Ink, stalk[0] - 0.05f, stalk[1], stalk[2] + 0.05f, stalk[3], stalk[4] + 0.05f, stalk[5], stalk[6] - 0.05f, stalk[7]);
            Poly(f, cream, stalk);
            // The door and a lit window.
            Inked(x - 0.06f * s, y + 0.3f * s, 0.12f * s, 0.19f * s, f - 0.02f, Rgb(140, 90, 54), 12, 0f, 0.03f);
            Disc(x - 0.01f * s, y + 0.28f * s, 0.02f * s, 0.02f * s, f - 0.035f, Rgb(255, 210, 80), 6);
            Inked(x + 0.16f * s, y + 0.5f * s, 0.07f * s, 0.07f * s, f - 0.02f, Rgb(255, 226, 130), 10, 0f, 0.025f);
            // The cap: the top half of a big disc, with spots.
            var cap = new List<float>();
            var edge = new List<float>();
            for (int i = 0; i <= 18; i++)
            {
                double a = Math.PI * i / 18;
                float cx = (float)Math.Cos(a), sy = (float)Math.Sin(a);
                cap.Add(x + 0.68f * s * cx); cap.Add(y + 0.66f * s + 0.55f * s * sy);
                edge.Add(x + (0.68f * s + 0.05f) * cx); edge.Add(y + 0.66f * s + (0.55f * s + 0.05f) * sy - (sy < 0.01f ? 0.05f : 0f));
            }
            Poly(f - 0.03f, Ink, edge.ToArray());
            Poly(f - 0.042f, red, cap.ToArray());
            foreach (var p in new[] { new V3(-0.36f, 0.84f, 0.1f), new V3(0f, 1.02f, 0.12f), new V3(0.36f, 0.86f, 0.1f), new V3(-0.14f, 0.76f, 0.06f), new V3(0.18f, 0.75f, 0.05f) })
                Disc(x + p.X * s, y + p.Y * s, p.Z * s, p.Z * s * 0.85f, f - 0.054f, Rgb(255, 255, 255), 10);
        }

        /// <summary>A small, simple frog's face: a wide head, two eyes on top and a smile.</summary>
        private void FrogFace(float x, float y, float r, float f, V3 green, float step)
        {
            Disc(x, y, r, r * 0.68f, f, green, 16);
            foreach (float side in new[] { -1f, 1f })
            {
                Disc(x + side * r * 0.52f, y + r * 0.52f, r * 0.36f, r * 0.36f, f, green, 12);
                Disc(x + side * r * 0.52f, y + r * 0.56f, r * 0.25f, r * 0.25f, f - step, Rgb(255, 255, 255), 10);
                Disc(x + side * r * 0.52f, y + r * 0.56f, r * 0.12f, r * 0.15f, f - step * 2f, Ink, 8);
            }
            Smile(x, y + r * 0.02f, r * 0.55f, r * 0.26f, r * 0.12f, f - step);
        }

        // ---- Building blocks ----

        /// <summary>Which way the scenes face: out through the glass into the tank.</summary>
        private static readonly V3 Front = new V3(0f, 0f, -1f);

        /// <summary>A point on the wall, <paramref name="f"/> of the way back from the glass.</summary>
        private V3 P(float x, float y, float f) => new V3(x, y, f * _depth);

        private float H(int a, int b) => NatureShapes.Hash(_seed, a, b);
        private int Pick(int a, int b, int count) => Math.Min(count - 1, (int)(H(a, b) * count));

        /// <summary>Where thing <paramref name="i"/> of <paramref name="count"/> goes along the wall: evenly spread, each a little off its place.</summary>
        private float At(int i, int count, int salt, float loose = 0.9f) => -_w * 0.5f + 0.1f + (_w - 0.2f) * (i + 0.5f + loose * (H(i, salt) - 0.5f)) / count;

        /// <summary>A colour as picked on a screen (0 to 255), turned into the light the renderer works in.</summary>
        private static V3 Rgb(int r, int g, int b) => new V3(Lin(r), Lin(g), Lin(b));
        private static float Lin(int v) => (float)Math.Pow(v / 255.0, 2.2);
        private static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * NatureShapes.Clamp01(t);

        private void Quad(V3 a, V3 b, V3 c, V3 d, V3 colour, Surface surface = Surface.Paint, float w = 0f)
        {
            _b.BeginPiece();
            int i = _b.Add(a, Front, colour, surface, a.X, a.Y, w, 0f);
            _b.Add(b, Front, colour, surface, b.X, b.Y, w, 0f);
            _b.Add(c, Front, colour, surface, c.X, c.Y, w, 0f);
            _b.Add(d, Front, colour, surface, d.X, d.Y, w, 0f);
            _b.Tri(i, i + 1, i + 2);
            _b.Tri(i, i + 2, i + 3);
        }

        /// <summary>A flat bar from one point to another.</summary>
        private void Line(V3 a, V3 b, float thick, V3 colour)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, len = Math.Max(1e-5f, (float)Math.Sqrt(dx * dx + dy * dy));
            var side = new V3(-dy / len * thick * 0.5f, dx / len * thick * 0.5f, 0f);
            Quad(a - side, b - side, b + side, a + side, colour);
        }

        /// <summary>A round or oval cut-out; with a dome it swells towards the glass in the middle.</summary>
        private void Disc(float x, float y, float rx, float ry, float f, V3 colour, int segs, float dome = 0f, Surface surface = Surface.Paint, float w = 0f)
        {
            _b.BeginPiece();
            int mid = _b.Add(P(x, y, f - dome), Front, colour, surface, x, y, w, 0f);
            int inner = mid;
            bool ring = dome > 0f || _bends; // a ring half way out lets it swell, or bend with the wall
            if (ring)
            {
                inner = _b.Count;
                for (int j = 0; j < segs; j++) Rim(j, 0.7f, dome * 0.71f);
                for (int j = 0; j < segs; j++) _b.Tri(mid, inner + j, inner + (j + 1) % segs);
            }
            int outer = _b.Count;
            for (int j = 0; j < segs; j++) Rim(j, 1f, 0f);
            for (int j = 0; j < segs; j++)
            {
                int k = (j + 1) % segs;
                if (ring) { _b.Tri(inner + j, outer + j, inner + k); _b.Tri(inner + k, outer + j, outer + k); }
                else _b.Tri(mid, outer + j, outer + k);
            }

            void Rim(int j, float share, float up)
            {
                double a = 2 * Math.PI * j / segs;
                float px = x + rx * share * (float)Math.Cos(a), py = y + ry * share * (float)Math.Sin(a);
                _b.Add(P(px, py, f - up), Front, colour, surface, px, py, w, 0f);
            }
        }

        /// <summary>A flat cut-out with the given corners (x, y, x, y...), which must all be in sight of their middle.</summary>
        private void Poly(float f, V3 colour, params float[] xy) => Poly(f, colour, xy, Surface.Paint, 0f);

        private void Poly(float f, V3 colour, float[] xy, Surface surface, float w)
        {
            int n = xy.Length / 2;
            float mx = 0f, my = 0f;
            for (int i = 0; i < n; i++) { mx += xy[2 * i] / n; my += xy[2 * i + 1] / n; }
            _b.BeginPiece();
            int mid = _b.Add(P(mx, my, f), Front, colour, surface, mx, my, w, 0f);
            for (int i = 0; i < n; i++) _b.Add(P(xy[2 * i], xy[2 * i + 1], f), Front, colour, surface, xy[2 * i], xy[2 * i + 1], w, 0f);
            for (int i = 0; i < n; i++) _b.Tri(mid, mid + 1 + i, mid + 1 + (i + 1) % n);
        }

        /// <summary>A band running the whole length of the wall between two lines: hills, sand, water.</summary>
        private void Strip(Func<float, float> top, Func<float, float> bottom, float f, float step, V3 colour, Surface surface)
        {
            if (_bends) step = Math.Min(step, BendStep);
            int cols = Math.Max(2, (int)Math.Ceiling(_w / step) + 1);
            int rows = _bends ? 2 + (int)Math.Ceiling((_h * 0.4f) / BendStep) : 2;
            _b.BeginPiece();
            int first = _b.Count;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    float x = -_w * 0.5f + _w * j / (cols - 1), low = bottom(x), y = low + (top(x) - low) * i / (rows - 1);
                    _b.Add(P(x, y, f), Front, colour, surface, x, y, 0f, 0f);
                }
            _b.Grid(first, rows, cols);
        }

        /// <summary>A block standing <paramref name="thick"/> out from what is behind it: its front, top and two sides.</summary>
        private void Slab(float x, float wide, float y0, float y1, float f, float thick, V3 colour, Surface surface, float w)
        {
            float a = x - wide * 0.5f, b = x + wide * 0.5f;
            int rows = _bends ? 1 + Math.Max(1, (int)Math.Ceiling((y1 - y0) / BendStep)) : 2, cols = _bends ? 1 + Math.Max(1, (int)Math.Ceiling(wide / BendStep)) : 2;
            _b.BeginPiece();
            int first = _b.Count;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    float px = a + (b - a) * j / (cols - 1), py = y0 + (y1 - y0) * i / (rows - 1);
                    _b.Add(P(px, py, f), Front, colour, surface, py, px, w, 0f);
                }
            _b.Grid(first, rows, cols);
            Side(new V3(-1f, 0f, 0f), P(a, y0, f), P(a, y1, f));
            Side(new V3(1f, 0f, 0f), P(b, y0, f), P(b, y1, f));
            Side(new V3(0f, 1f, 0f), P(a, y1, f), P(b, y1, f));

            void Side(V3 outward, V3 p, V3 q)
            {
                var back = new V3(0f, 0f, thick * _depth);
                _b.BeginPiece();
                int i = _b.Add(p, outward, colour, surface, p.Y, 0f, w, 0f);
                _b.Add(q, outward, colour, surface, q.Y, 0f, w, 0f);
                _b.Add(p + back, outward, colour, surface, p.Y, back.Z, w, 0f);
                _b.Add(q + back, outward, colour, surface, q.Y, back.Z, w, 0f);
                _b.Grid(i, 2, 2);
            }
        }

        /// <summary>A round pole, rope or limb through the given points.</summary>
        private void Rod(V3 colour, float radius, int segs, Surface surface, params V3[] points)
        {
            var r = new List<float>();
            foreach (var _ in points) r.Add(radius);
            NatureShapes.Tube(_b, new List<V3>(points), r, segs, _seed, 0f, 0f, segs > 4, segs > 4, surface, colour, 0f, surface, 0f, 0f);
        }
    }
}
