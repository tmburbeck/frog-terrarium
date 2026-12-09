using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The frog band's stage and instruments and the rec room games, made from numbers like the
    /// other made pieces. Bits that move (speaker cones, stage lights, guitars, cymbals, pucks,
    /// balls, paddles, rods, cups, the skee-ball button) are separate shapes so the game can move
    /// them; where they sit is given here too (see the <c>...At</c> fields), so the game and the
    /// shapes always agree. Frog-sized: an adult frog is about 0.25 m long.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Black = new V3(0.06f, 0.06f, 0.07f);
        private static readonly V3 Brass = new V3(0.86f, 0.66f, 0.3f);
        private static readonly V3 Paper = new V3(0.93f, 0.93f, 0.9f);
        private static readonly V3 Maple = new V3(0.82f, 0.62f, 0.38f);
        private static readonly V3 Rubber = new V3(0.75f, 0.08f, 0.08f);

        /// <summary>The still body of a band or rec room piece, or null.</summary>
        public static MeshData FunPart(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.Stage: return Stage(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.Microphone: return Microphone();
                case PartKind.Guitar: return GuitarStand();
                case PartKind.BassGuitar: return GuitarStand();
                case PartKind.DrumKit: return DrumKit();
                case PartKind.AirHockey: return AirHockey();
                case PartKind.Foosball: return Foosball();
                case PartKind.PingPong: return PingPong();
                case PartKind.CupPong: return CupPong();
                case PartKind.SkeeBall: return SkeeBall();
                default: return null;
            }
        }

        // ---- Frog band ----

        /// <summary>Speaker cones on the stage: centre (on the cabinet front) and radius, at scale 1.</summary>
        public static readonly (V3 At, float Radius)[] StageCones =
        {
            (new V3(-1.0f, 0.24f, -0.549f), 0.07f), (new V3(-1.0f, 0.42f, -0.549f), 0.05f),
            (new V3(1.0f, 0.24f, -0.549f), 0.07f), (new V3(1.0f, 0.42f, -0.549f), 0.05f),
        };

        /// <summary>Where the stage lamps' lenses are, at scale 1 (the lens shape already points down at the stage).</summary>
        public static readonly V3[] StageLamps =
        {
            new V3(-0.9f, 0.86f, -0.66f), new V3(-0.45f, 0.86f, -0.66f), new V3(0f, 0.86f, -0.66f), new V3(0.45f, 0.86f, -0.66f), new V3(0.9f, 0.86f, -0.66f),
        };

        private static readonly V3 LampAim = new V3(0f, -0.75f, 0.66f).Normalised;

        /// <summary>A wooden stage on a black skirt, with speaker stacks at the back corners and a lighting rig above.</summary>
        public static MeshData Stage(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float deck = 0.035f;
            b.Box(new V3(0f, (sy - deck) * 0.5f, 0f), new V3(sx - 0.04f, sy - deck, sz - 0.04f), Surface.Plastic, Black, 0f, 1);
            const int boards = 10;
            float gap = 0.006f, board = (sz - gap * (boards - 1)) / boards;
            for (int k = 0; k < boards; k++)
            {
                float z = -sz * 0.5f + board * 0.5f + k * (board + gap);
                float shade = 0.85f + 0.25f * NatureShapes.Hash(91, k, 3);
                b.Box(new V3(0f, sy - deck * 0.5f, z), new V3(sx, deck, board), Surface.Planks, new V3(shade, shade, shade), 1f, 0);
            }
            // Speaker stacks: a black cabinet in each back corner, cones (moving) on the front.
            for (int side = -1; side <= 1; side += 2)
            {
                var c = new V3(side * 1.0f, sy + 0.21f, -0.67f);
                b.Box(c, new V3(0.28f, 0.42f, 0.24f), Surface.Plastic, Black, 0f, 1);
                foreach (var cone in StageCones)
                    if (Math.Sign(cone.At.X) == side)
                        Ring(b, cone.At + new V3(0f, 0f, 0.002f), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), cone.Radius + 0.006f, 0.006f, Surface.Metal, DarkSteel, 0f);
            }
            // The lighting rig: two posts and a double bar, with a lamp can for each light.
            float rigZ = -sz * 0.5f + 0.06f, top = 0.95f;
            for (int side = -1; side <= 1; side += 2)
                Rod(b, new V3(side * (sx * 0.5f - 0.06f), sy, rigZ), new V3(side * (sx * 0.5f - 0.06f), top + 0.03f, rigZ), 0.018f, Surface.Metal, DarkSteel, 0f, 8);
            Rod(b, new V3(-sx * 0.5f + 0.06f, top, rigZ), new V3(sx * 0.5f - 0.06f, top, rigZ), 0.014f, Surface.Metal, DarkSteel, 0f, 8);
            Rod(b, new V3(-sx * 0.5f + 0.06f, top - 0.07f, rigZ), new V3(sx * 0.5f - 0.06f, top - 0.07f, rigZ), 0.01f, Surface.Metal, DarkSteel, 0f, 6);
            foreach (var lamp in StageLamps)
            {
                var back = lamp - LampAim * 0.09f;
                Rod(b, new V3(lamp.X, top, rigZ), back, 0.006f, Surface.Metal, DarkSteel, 0f, 5);
                NatureShapes.Tube(b, new List<V3> { back, lamp - LampAim * 0.004f }, new List<float> { 0.03f, 0.036f }, 12, 0, 0f, 0f, true, false,
                    Surface.Metal, Black, 0f, Surface.Metal, 0f, 0f);
            }
            return b.Build();
        }

        /// <summary>A speaker cone facing +Z, centred on the origin, radius 1 (the game sizes it and pushes it in and out with the beat).</summary>
        public static MeshData SpeakerCone()
        {
            var b = new ShapeBuilder();
            NatureShapes.Tube(b, new List<V3> { new V3(0f, 0f, 0f), new V3(0f, 0f, -0.25f), new V3(0f, 0f, -0.3f) }, new List<float> { 0.95f, 0.35f, 0.2f }, 18, 0, 0f, 0f, false, true,
                Surface.Plastic, new V3(0.13f, 0.13f, 0.14f), 0f, Surface.Plastic, 0f, 0f);
            int start = b.Count;
            NatureShapes.Ball(b, 6, 10, u => new V3(u.X * 0.28f, u.Y * 0.28f, -0.22f + Math.Max(0f, u.Z) * 0.18f), Surface.Plastic, 0f, 0);
            b.TintLast(b.Count - start, new V3(0.2f, 0.2f, 0.22f), 0f);
            return b.Build();
        }

        /// <summary>A stage lamp's lens: a glowing disc pointing down at the stage (coloured by the game; dark until the band plays).</summary>
        public static MeshData LampLens()
        {
            var b = new ShapeBuilder();
            NatureShapes.Tube(b, new List<V3> { LampAim * -0.004f, new V3(0f, 0f, 0f) }, new List<float> { 0.032f, 0.032f }, 14, 0, 0f, 0f, true, true,
                Surface.Glow, new V3(1f, 1f, 1f), 0f, Surface.Glow, 1f, 1f);
            return b.Build();
        }

        /// <summary>Where the microphone's stand is.</summary>
        public static readonly V3 MicStandAt = new V3(0f, 0f, 0.16f);

        /// <summary>A microphone on a stand with a short boom, angled at the singer's mouth, and its cable.</summary>
        public static MeshData Microphone()
        {
            var b = new ShapeBuilder();
            var s = MicStandAt;
            Disc(b, s, 0.055f, 0.012f, Surface.Metal, DarkSteel, 0f);
            Rod(b, s + new V3(0f, 0.012f, 0f), s + new V3(0f, 0.12f, 0f), 0.005f, Surface.Metal, new V3(1f, 1f, 1f), 1f, 7);
            var boomEnd = new V3(0f, 0.128f, 0.085f);
            Rod(b, s + new V3(0f, 0.115f, 0f), boomEnd, 0.004f, Surface.Metal, new V3(1f, 1f, 1f), 1f, 6);
            var head = new V3(0f, 0.122f, 0.05f);
            Rod(b, boomEnd, head + new V3(0f, 0f, 0.012f), 0.008f, Surface.Plastic, Black, 0f, 8);
            int start = b.Count;
            NatureShapes.Ball(b, 7, 10, u => head + u * 0.015f, Surface.Metal, 0f, 0);
            b.TintLast(b.Count - start, Steel, 0f);
            // The cable snakes off the back of the stand.
            var cable = new List<V3>();
            var r = new List<float>();
            for (int k = 0; k <= 10; k++)
            {
                float t = k / 10f;
                cable.Add(new V3(0.06f * (float)Math.Sin(t * 5f), 0.004f, s.Z - 0.04f - 0.17f * t));
                r.Add(0.0035f);
            }
            NatureShapes.Tube(b, cable, r, 5, 0, 0f, 0f, true, true, Surface.Plastic, Black, 0f, Surface.Plastic, 0f, 0f);
            return b.Build();
        }

        /// <summary>Where a guitar rests on its stand when nobody is playing it (the bottom of its body).</summary>
        public static readonly V3 GuitarRestAt = new V3(-0.1f, 0.08f, 0.14f);
        /// <summary>Where a guitar is held while a frog plays it (the middle of its body), relative to the part.</summary>
        public static readonly V3 GuitarHeldAt = new V3(-0.02f, 0.085f, 0.07f);
        /// <summary>Where the little amp sits.</summary>
        public static readonly V3 AmpAt = new V3(0.13f, 0f, 0.1f);

        /// <summary>A guitar stand and a little amp (the guitar itself is a moving bit: see <see cref="Guitar"/>).</summary>
        public static MeshData GuitarStand()
        {
            var b = new ShapeBuilder();
            var g = GuitarRestAt;
            // An A-frame stand: two legs forward, one back, a cradle and a neck rest.
            Rod(b, new V3(g.X - 0.04f, 0f, g.Z + 0.03f), new V3(g.X, g.Y - 0.035f, g.Z - 0.005f), 0.0035f, Surface.Metal, DarkSteel, 0f, 5);
            Rod(b, new V3(g.X + 0.04f, 0f, g.Z + 0.03f), new V3(g.X, g.Y - 0.035f, g.Z - 0.005f), 0.0035f, Surface.Metal, DarkSteel, 0f, 5);
            Rod(b, new V3(g.X, 0f, g.Z - 0.07f), new V3(g.X, g.Y + 0.2f, g.Z - 0.035f), 0.0035f, Surface.Metal, DarkSteel, 0f, 5);
            Rod(b, new V3(g.X - 0.035f, g.Y - 0.035f, g.Z), new V3(g.X + 0.035f, g.Y - 0.035f, g.Z), 0.005f, Surface.Plastic, Black, 0f, 5);
            // The amp: a black box with a grille cloth front, a handle and two knobs.
            var a = AmpAt;
            b.Box(a + new V3(0f, 0.065f, 0f), new V3(0.13f, 0.13f, 0.08f), Surface.Plastic, Black, 0f, 1);
            b.Box(a + new V3(0f, 0.055f, 0.041f), new V3(0.11f, 0.085f, 0.003f), Surface.Plastic, new V3(0.22f, 0.18f, 0.14f), 0f, 1);
            b.Box(a + new V3(0f, 0.115f, 0.0415f), new V3(0.11f, 0.018f, 0.003f), Surface.Metal, Steel, 0f, 0);
            for (int k = -1; k <= 1; k += 2)
                Rod(b, a + new V3(k * 0.03f, 0.115f, 0.043f), a + new V3(k * 0.03f, 0.115f, 0.05f), 0.006f, Surface.Plastic, Paper, 0f, 8);
            Rod(b, a + new V3(-0.035f, 0.135f, 0f), a + new V3(0.035f, 0.135f, 0f), 0.005f, Surface.Plastic, Black, 0f, 5);
            // The lead from the amp to where the guitar is played.
            var lead = new List<V3> { a + new V3(-0.05f, 0.004f, -0.02f), new V3(0.04f, 0.004f, -0.03f), new V3(-0.02f, 0.004f, -0.06f), new V3(-0.06f, 0.004f, 0.0f) };
            NatureShapes.Tube(b, lead, new List<float> { 0.003f, 0.003f, 0.003f, 0.003f }, 5, 0, 0f, 0f, true, true, Surface.Plastic, Black, 0f, Surface.Plastic, 0f, 0f);
            return b.Build();
        }

        /// <summary>
        /// A guitar (or a bass, with a longer neck and four strings), lying in the XY plane with the
        /// strings facing +Z and the neck along +X, the middle of its body at the origin.
        /// </summary>
        public static MeshData Guitar(bool bass)
        {
            var b = new ShapeBuilder();
            float lower = bass ? 0.06f : 0.055f, upper = bass ? 0.045f : 0.042f, thick = 0.016f;
            int start = b.Count;
            NatureShapes.Ball(b, 8, 16, u => new V3(-0.015f + u.X * lower, u.Y * lower * 0.95f, u.Z * thick), Surface.Plastic, 0f, 0);
            NatureShapes.Ball(b, 8, 16, u => new V3(0.045f + u.X * upper, u.Y * upper * 0.9f + (bass ? 0.008f : 0f), u.Z * thick * 0.95f), Surface.Plastic, 0f, 0);
            b.TintLast(b.Count - start, new V3(1f, 1f, 1f), 1f);
            float neckEnd = bass ? 0.29f : 0.23f;
            var wood = new V3(0.52f, 0.33f, 0.18f);
            b.Box(new V3((0.07f + neckEnd) * 0.5f, 0f, 0.004f), new V3(neckEnd - 0.07f, 0.017f, 0.01f), Surface.Planks, wood, 0f, 0);
            b.Box(new V3(neckEnd + 0.018f, 0f, 0.003f), new V3(0.036f, 0.028f, 0.008f), Surface.Planks, wood * 0.7f, 0f, 0);
            // Pickups, the bridge and the strings.
            for (int k = 0; k < (bass ? 1 : 2); k++)
                b.Box(new V3(-0.015f + k * 0.035f, 0f, thick + 0.001f), new V3(0.012f, 0.03f, 0.004f), Surface.Plastic, Black, 0f, 1);
            b.Box(new V3(-0.045f, 0f, thick + 0.001f), new V3(0.008f, 0.032f, 0.004f), Surface.Metal, Steel, 0f, 1);
            int strings = bass ? 4 : 6;
            for (int k = 0; k < strings; k++)
            {
                float y = (k - (strings - 1) * 0.5f) * (bass ? 0.0045f : 0.0028f);
                Rod(b, new V3(-0.045f, y, thick + 0.004f), new V3(neckEnd, y * 0.9f, 0.0105f), bass ? 0.0011f : 0.0008f, Surface.Metal, Steel, 0f, 3);
            }
            return b.Build();
        }

        /// <summary>Where the hi-hat and crash cymbals hang (they wobble when hit).</summary>
        public static readonly V3 HiHatAt = new V3(-0.24f, 0.2f, -0.08f), CrashAt = new V3(0.21f, 0.29f, 0.08f);

        /// <summary>A drum kit: bass drum, snare, two rack toms, a floor tom, cymbal stands and the drummer's stool.</summary>
        public static MeshData DrumKit()
        {
            var b = new ShapeBuilder();
            // Stool.
            var stool = new V3(0f, 0f, -0.24f);
            for (int k = 0; k < 3; k++)
            {
                double a = k * Math.PI * 2 / 3;
                Rod(b, stool + new V3((float)Math.Sin(a) * 0.045f, 0f, (float)Math.Cos(a) * 0.045f), stool + new V3(0f, 0.05f, 0f), 0.004f, Surface.Metal, Steel, 0f, 5);
            }
            Rod(b, stool + new V3(0f, 0.05f, 0f), stool + new V3(0f, 0.085f, 0f), 0.006f, Surface.Metal, Steel, 0f, 6);
            Disc(b, stool + new V3(0f, 0.085f, 0f), 0.05f, 0.015f, Surface.Plastic, Black, 0f);

            Drum(b, new V3(0f, 0.095f, -0.05f), new V3(0f, 0.095f, 0.07f), 0.09f);               // bass drum, on its side
            Drum(b, new V3(-0.13f, 0.12f, -0.12f), new V3(-0.13f, 0.16f, -0.12f), 0.05f);         // snare
            Drum(b, new V3(-0.055f, 0.2f, 0.02f), new V3(-0.055f, 0.24f, 0f), 0.04f);              // rack toms, tipped at the drummer
            Drum(b, new V3(0.055f, 0.2f, 0.02f), new V3(0.055f, 0.24f, 0f), 0.042f);
            Drum(b, new V3(0.15f, 0.05f, -0.12f), new V3(0.15f, 0.14f, -0.12f), 0.055f);          // floor tom
            Rod(b, new V3(-0.13f, 0f, -0.12f), new V3(-0.13f, 0.12f, -0.12f), 0.004f, Surface.Metal, Steel, 0f, 5);
            for (int k = 0; k < 3; k++)
            {
                double a = k * Math.PI * 2 / 3 + 0.5;
                var foot = new V3(0.15f + (float)Math.Sin(a) * 0.065f, 0f, -0.12f + (float)Math.Cos(a) * 0.065f);
                Rod(b, foot, foot + new V3(0f, 0.09f, 0f), 0.003f, Surface.Metal, Steel, 0f, 4);
            }
            Rod(b, new V3(-0.055f, 0.185f, 0.01f), new V3(0f, 0.17f, 0.01f), 0.004f, Surface.Metal, Steel, 0f, 5);
            Rod(b, new V3(0.055f, 0.185f, 0.01f), new V3(0f, 0.17f, 0.01f), 0.004f, Surface.Metal, Steel, 0f, 5);
            // Cymbal stands (the cymbals are moving bits).
            Rod(b, new V3(HiHatAt.X, 0f, HiHatAt.Z), HiHatAt, 0.004f, Surface.Metal, Steel, 0f, 5);
            Rod(b, new V3(CrashAt.X, 0f, CrashAt.Z), CrashAt, 0.004f, Surface.Metal, Steel, 0f, 5);
            foreach (var at in new[] { HiHatAt, CrashAt })
                for (int k = 0; k < 3; k++)
                {
                    double a = k * Math.PI * 2 / 3;
                    Rod(b, new V3(at.X + (float)Math.Sin(a) * 0.04f, 0f, at.Z + (float)Math.Cos(a) * 0.04f), new V3(at.X, 0.05f, at.Z), 0.0025f, Surface.Metal, Steel, 0f, 4);
                }
            return b.Build();
        }

        /// <summary>A drum: a painted shell between two points, white heads and steel rims.</summary>
        private static void Drum(ShapeBuilder b, V3 from, V3 to, float radius)
        {
            NatureShapes.Tube(b, new List<V3> { from, to }, new List<float> { radius, radius }, 20, 0, 0f, 0f, false, false, Surface.Plastic, new V3(1f, 1f, 1f), 0f, Surface.Plastic, 1f, 0f);
            var axis = (to - from).Normalised;
            foreach (var end in new[] { from, to })
            {
                var sign = end.Equals(from) ? -1f : 1f;
                NatureShapes.Tube(b, new List<V3> { end - axis * (sign * 0.002f), end + axis * (sign * 0.001f) }, new List<float> { radius * 0.99f, radius * 0.99f }, 20, 0, 0f, 0f, true, true,
                    Surface.Plastic, Paper, 0f, Surface.Plastic, 0f, 0f);
                var e1 = V3.Cross(axis, Math.Abs(axis.Y) < 0.9f ? new V3(0f, 1f, 0f) : new V3(1f, 0f, 0f)).Normalised;
                var e2 = V3.Cross(axis, e1);
                Ring(b, end, e1, e2, radius + 0.002f, 0.003f, Surface.Metal, Steel, 0f);
            }
        }

        /// <summary>A cymbal: a shallow brass dome, centred on the origin, radius 1.</summary>
        public static MeshData Cymbal()
        {
            var b = new ShapeBuilder();
            NatureShapes.Tube(b, new List<V3> { new V3(0f, -0.01f, 0f), new V3(0f, 0.03f, 0f), new V3(0f, 0.08f, 0f), new V3(0f, 0.11f, 0f) },
                new List<float> { 1f, 0.75f, 0.25f, 0.08f }, 24, 0, 0f, 0f, false, true, Surface.Metal, Brass, 0f, Surface.Metal, 0f, 0f);
            return b.Build();
        }

        // ---- Rec room ----

        /// <summary>Four legs and a step stool at each end where the frogs stand.</summary>
        private static void TableBase(ShapeBuilder b, float legX, float legZ, float top, float stoolZ, float stoolTop)
        {
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                    Rod(b, new V3(cx * legX, 0f, cz * legZ), new V3(cx * legX, top, cz * legZ), 0.012f, Surface.Metal, DarkSteel, 0f, 6);
            if (stoolZ <= 0f) return;
            for (int end = -1; end <= 1; end += 2)
                b.Box(new V3(0f, stoolTop * 0.5f, end * stoolZ), new V3(0.17f, stoolTop, 0.13f), Surface.Planks, Maple * 0.85f, 0f, 0, 0.04f);
        }

        /// <summary>The air hockey surface height (where the puck slides).</summary>
        public const float AirHockeySurface = 0.183f;

        /// <summary>An air hockey table: a painted body, a white playing field with markings, rails and a goal at each end.</summary>
        public static MeshData AirHockey()
        {
            var b = new ShapeBuilder();
            TableBase(b, 0.25f, 0.48f, 0.13f, 0.68f, 0.08f);
            b.Box(new V3(0f, 0.155f, 0f), new V3(0.6f, 0.05f, 1.1f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 2);
            b.Box(new V3(0f, 0.181f, 0f), new V3(0.54f, 0.004f, 1.04f), Surface.Plastic, Paper, 0f, 2);
            var red = new V3(0.8f, 0.1f, 0.1f);
            b.Box(new V3(0f, 0.1832f, 0f), new V3(0.54f, 0.001f, 0.008f), Surface.Plastic, red, 0f, 0);
            Ring(b, new V3(0f, 0.1832f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), 0.07f, 0.002f, Surface.Plastic, red, 0f);
            for (int end = -1; end <= 1; end += 2)
            {
                Ring(b, new V3(0f, 0.1832f, end * 0.52f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), 0.09f, 0.002f, Surface.Plastic, new V3(0.15f, 0.25f, 0.8f), 0f);
                b.Box(new V3(0f, 0.19f, end * 0.535f), new V3(0.16f, 0.014f, 0.03f), Surface.Plastic, Black, 0f, 0);
                for (int side = -1; side <= 1; side += 2)
                    b.Box(new V3(side * 0.19f, 0.195f, end * 0.535f), new V3(0.22f, 0.03f, 0.03f), Surface.Plastic, new V3(1.1f, 1.1f, 1.1f), 1f, 0);
            }
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * 0.285f, 0.195f, 0f), new V3(0.03f, 0.03f, 1.1f), Surface.Plastic, new V3(1.1f, 1.1f, 1.1f), 1f, 2);
            return b.Build();
        }

        /// <summary>An air hockey puck, standing on the origin.</summary>
        public static MeshData Puck()
        {
            var b = new ShapeBuilder();
            Disc(b, new V3(0f, 0f, 0f), 0.022f, 0.008f, Surface.Plastic, new V3(0.85f, 0.1f, 0.1f), 0f);
            return b.Build();
        }

        /// <summary>An air hockey mallet (painted in the game), standing on the origin.</summary>
        public static MeshData Mallet()
        {
            var b = new ShapeBuilder();
            Disc(b, new V3(0f, 0f, 0f), 0.03f, 0.012f, Surface.Plastic, new V3(1f, 1f, 1f), 1f);
            Rod(b, new V3(0f, 0.012f, 0f), new V3(0f, 0.035f, 0f), 0.01f, Surface.Plastic, new V3(1f, 1f, 1f), 1f, 8);
            int start = b.Count;
            NatureShapes.Ball(b, 6, 8, u => new V3(0f, 0.037f, 0f) + u * 0.012f, Surface.Plastic, 0f, 0);
            b.TintLast(b.Count - start, new V3(1f, 1f, 1f), 1f);
            return b.Build();
        }

        /// <summary>The foosball field height (where the ball rolls) and the rods' height and places along the table, with how many players each has.</summary>
        public const float FoosballField = 0.145f, FoosballRodY = 0.225f;
        public static readonly (float Z, int Players, int Team)[] FoosballRods =
        {
            (-0.36f, 1, 0), (-0.12f, 3, 1), (0.12f, 3, 0), (0.36f, 1, 1),
        };

        /// <summary>A foosball table: a green field in a wooden box with a goal at each end.</summary>
        public static MeshData Foosball()
        {
            var b = new ShapeBuilder();
            TableBase(b, 0.24f, 0.42f, 0.125f, 0.62f, 0.12f);
            var turf = new V3(0.17f, 0.5f, 0.2f);
            b.Box(new V3(0f, FoosballField - 0.01f, 0f), new V3(0.5f, 0.02f, 0.92f), Surface.Plastic, turf, 0f, 2);
            b.Box(new V3(0f, FoosballField + 0.0005f, 0f), new V3(0.5f, 0.001f, 0.006f), Surface.Plastic, Paper, 0f, 0);
            Ring(b, new V3(0f, FoosballField + 0.001f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), 0.06f, 0.002f, Surface.Plastic, Paper, 0f);
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * 0.27f, 0.185f, 0f), new V3(0.04f, 0.12f, 0.96f), Surface.Planks, new V3(1f, 1f, 1f), 1f, 2, 0.04f);
            for (int end = -1; end <= 1; end += 2)
            {
                b.Box(new V3(0f, 0.185f, end * 0.47f), new V3(0.5f, 0.12f, 0.03f), Surface.Planks, new V3(1f, 1f, 1f), 1f, 0, 0.04f);
                b.Box(new V3(0f, 0.165f, end * 0.4535f), new V3(0.14f, 0.04f, 0.003f), Surface.Plastic, Black, 0f, 0);
            }
            return b.Build();
        }

        /// <summary>A foosball rod with its little players (painted in their team's colour by the game), across X, centred on the origin.</summary>
        public static MeshData FoosballRod(int players)
        {
            var b = new ShapeBuilder();
            Rod(b, new V3(-0.33f, 0f, 0f), new V3(0.33f, 0f, 0f), 0.005f, Surface.Metal, Steel, 0f, 6);
            for (int side = -1; side <= 1; side += 2)
                Rod(b, new V3(side * 0.3f, 0f, 0f), new V3(side * 0.37f, 0f, 0f), 0.01f, Surface.Plastic, Black, 0f, 8);
            for (int k = 0; k < players; k++)
            {
                float x = (k - (players - 1) * 0.5f) * 0.14f;
                b.Box(new V3(x, -0.02f, 0f), new V3(0.022f, 0.045f, 0.014f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 1);
                b.Box(new V3(x, -0.055f, 0f), new V3(0.016f, 0.025f, 0.022f), Surface.Plastic, new V3(0.9f, 0.9f, 0.9f), 1f, 1);
                int start = b.Count;
                NatureShapes.Ball(b, 6, 8, u => new V3(x, 0.012f, 0f) + u * 0.011f, Surface.Plastic, 0f, 0);
                b.TintLast(b.Count - start, new V3(0.95f, 0.8f, 0.65f), 0f);
            }
            return b.Build();
        }

        /// <summary>A small ball (ping pong, cup pong, foosball), centred on the origin, radius 1, in the given colour.</summary>
        public static MeshData Ball(V3 colour)
        {
            var b = new ShapeBuilder();
            NatureShapes.Ball(b, 8, 12, u => u, Surface.Plastic, 0f, 0);
            b.TintLast(b.Count, colour, 0f);
            return b.Build();
        }

        /// <summary>The ping pong table's top (where the ball bounces).</summary>
        public const float PingPongTop = 0.18f;

        /// <summary>A ping pong table: a painted top with white lines, and a net.</summary>
        public static MeshData PingPong()
        {
            var b = new ShapeBuilder();
            TableBase(b, 0.26f, 0.5f, 0.16f, 0.82f, 0.06f);
            b.Box(new V3(0f, PingPongTop - 0.01f, 0f), new V3(0.6f, 0.02f, 1.2f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 2);
            float line = PingPongTop + 0.0005f;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(new V3(side * 0.294f, line, 0f), new V3(0.012f, 0.001f, 1.2f), Surface.Plastic, Paper, 0f, 2);
                b.Box(new V3(0f, line, side * 0.594f), new V3(0.6f, 0.001f, 0.012f), Surface.Plastic, Paper, 0f, 0);
            }
            b.Box(new V3(0f, line, 0f), new V3(0.004f, 0.001f, 1.2f), Surface.Plastic, Paper, 0f, 2);
            b.Box(new V3(0f, PingPongTop + 0.02f, 0f), new V3(0.64f, 0.036f, 0.003f), Surface.Plastic, new V3(0.12f, 0.12f, 0.13f), 0f, 0);
            b.Box(new V3(0f, PingPongTop + 0.039f, 0f), new V3(0.64f, 0.005f, 0.005f), Surface.Plastic, Paper, 0f, 0);
            for (int side = -1; side <= 1; side += 2)
                Rod(b, new V3(side * 0.32f, PingPongTop - 0.02f, 0f), new V3(side * 0.32f, PingPongTop + 0.04f, 0f), 0.004f, Surface.Metal, Steel, 0f, 5);
            return b.Build();
        }

        /// <summary>A ping pong paddle standing up, its face towards +Z, the middle of the blade at the origin.</summary>
        public static MeshData Paddle()
        {
            var b = new ShapeBuilder();
            NatureShapes.Tube(b, new List<V3> { new V3(0f, 0f, -0.004f), new V3(0f, 0f, 0.004f) }, new List<float> { 0.042f, 0.042f }, 20, 0, 0f, 0f, true, true,
                Surface.Plastic, Rubber, 0f, Surface.Plastic, 0f, 0f);
            b.Box(new V3(0f, -0.06f, 0f), new V3(0.016f, 0.045f, 0.012f), Surface.Planks, Maple, 0f, 1);
            return b.Build();
        }

        /// <summary>The cup pong table's top.</summary>
        public const float CupPongTop = 0.18f;

        /// <summary>Where the six cups stand at one end (end = -1 or 1), apex pointing at the middle.</summary>
        public static V3 CupAt(int end, int k)
        {
            // Rows of 3, 2 and 1 cups, back to front.
            int row = k < 3 ? 0 : k < 5 ? 1 : 2;
            int inRow = row == 0 ? k : row == 1 ? k - 3 : 0;
            int count = 3 - row;
            const float step = 0.047f;
            float x = (inRow - (count - 1) * 0.5f) * step;
            float z = end * (0.54f - row * step * 0.87f);
            return new V3(x, CupPongTop, z);
        }

        /// <summary>A cup pong table: a wooden top with a painted trim (the cups are moving bits, so they can go when hit).</summary>
        public static MeshData CupPong()
        {
            var b = new ShapeBuilder();
            TableBase(b, 0.21f, 0.5f, 0.16f, 0.72f, 0.06f);
            b.Box(new V3(0f, CupPongTop - 0.01f, 0f), new V3(0.5f, 0.02f, 1.2f), Surface.Planks, Maple, 0f, 2, 0.08f);
            for (int side = -1; side <= 1; side += 2)
                b.Box(new V3(side * 0.255f, CupPongTop - 0.01f, 0f), new V3(0.012f, 0.026f, 1.22f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 2);
            for (int end = -1; end <= 1; end += 2)
                b.Box(new V3(0f, CupPongTop - 0.01f, end * 0.605f), new V3(0.52f, 0.026f, 0.012f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 0);
            return b.Build();
        }

        /// <summary>A red party cup with a white rim, standing on the origin.</summary>
        public static MeshData Cup()
        {
            var b = new ShapeBuilder();
            NatureShapes.Tube(b, new List<V3> { new V3(0f, 0f, 0f), new V3(0f, 0.036f, 0f), new V3(0f, 0.042f, 0f) }, new List<float> { 0.015f, 0.0205f, 0.021f }, 16, 0, 0f, 0f, true, false,
                Surface.Plastic, new V3(0.85f, 0.07f, 0.07f), 0f, Surface.Plastic, 0f, 0f);
            Ring(b, new V3(0f, 0.042f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), 0.021f, 0.0015f, Surface.Plastic, Paper, 0f);
            return b.Build();
        }

        /// <summary>Skee-ball: the lane from the button up to the ramp, the button, and the hoops on the backboard.</summary>
        public static readonly V3 SkeeButtonAt = new V3(0f, 0.09f, -0.56f);
        public static readonly V3[] SkeeHoops = { new V3(-0.11f, 0.3f, 0.55f), new V3(0.11f, 0.3f, 0.55f), new V3(0f, 0.4f, 0.55f) };
        public const float SkeeHoopRadius = 0.04f;
        /// <summary>Where the lane starts (where the ball pops out) and where it ends at the ramp, at the lane's surface.</summary>
        public static readonly V3 SkeeLaneStart = new V3(0f, 0.1f, -0.48f), SkeeLaneEnd = new V3(0f, 0.2f, 0.36f);

        /// <summary>A skee-ball lane: painted cabinet, a maple lane rising to a ramp, a button console at the front, and three basketball hoops.</summary>
        public static MeshData SkeeBall()
        {
            var b = new ShapeBuilder();
            var s = SkeeLaneStart;
            var e = SkeeLaneEnd;
            // Cabinet sides: low rails that follow the lane up, so the frog can see the ball roll.
            for (int side = -1; side <= 1; side += 2)
                SlopedSlab(b, side * 0.19f, 0.026f, s.Z - 0.04f, 0.4f, s.Y + 0.035f, e.Y + 0.045f, new V3(1.1f, 1.1f, 1.1f));
            // The lane: a tilted maple board.
            var along = (e - s);
            float length = along.Length;
            var az = along.Normalised;
            var ax = new V3(1f, 0f, 0f);
            var ay = V3.Cross(az, ax);
            b.Box((s + e) * 0.5f - ay * 0.01f, ax, ay, az, new V3(0.17f, 0.01f, length * 0.5f), Surface.Planks, Maple, 0f, 2);
            SlopedSlab(b, 0f, 0.34f, s.Z + 0.02f, e.Z, s.Y - 0.02f, e.Y - 0.02f, Black, 0f);
            // The ramp bump at the top of the lane.
            var bump = new List<V3>();
            var radii = new List<float>();
            for (int k = -1; k <= 1; k += 2) { bump.Add(new V3(k * 0.17f, e.Y - 0.005f, e.Z + 0.01f)); radii.Add(0.025f); }
            NatureShapes.Tube(b, bump, radii, 10, 0, 0f, 0f, true, true, Surface.Plastic, Black, 0f, Surface.Plastic, 0f, 0f);
            // Under the hoops: a catch tray.
            b.Box(new V3(0f, 0.11f, 0.5f), new V3(0.4f, 0.22f, 0.22f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 1);
            // Backboard on posts.
            for (int side = -1; side <= 1; side += 2)
                Rod(b, new V3(side * 0.17f, 0.2f, 0.66f), new V3(side * 0.17f, 0.5f, 0.66f), 0.008f, Surface.Metal, DarkSteel, 0f, 6);
            b.Box(new V3(0f, 0.365f, 0.65f), new V3(0.4f, 0.26f, 0.015f), Surface.Plastic, Paper, 0f, 1);
            b.Box(new V3(0f, 0.365f, 0.659f), new V3(0.42f, 0.28f, 0.004f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 1);
            var orange = new V3(0.95f, 0.4f, 0.1f);
            foreach (var h in SkeeHoops)
            {
                b.Box(new V3(h.X, h.Y + 0.03f, 0.641f), new V3(0.07f, 0.05f, 0.003f), Surface.Plastic, orange, 0f, 1);
                Ring(b, h, new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), SkeeHoopRadius, 0.003f, Surface.Metal, orange, 0f);
                Rod(b, h + new V3(0f, 0f, SkeeHoopRadius), new V3(h.X, h.Y, 0.642f), 0.003f, Surface.Metal, orange, 0f, 4);
                // A net: a short white sleeve narrowing downwards.
                NatureShapes.Tube(b, new List<V3> { h, h - new V3(0f, 0.025f, 0f), h - new V3(0f, 0.05f, 0f) }, new List<float> { SkeeHoopRadius * 0.97f, SkeeHoopRadius * 0.82f, SkeeHoopRadius * 0.62f },
                    12, 0, 0f, 0f, false, false, Surface.Plastic, Paper, 0f, Surface.Plastic, 0f, 0f);
            }
            // The button console in front of the frog.
            b.Box(new V3(0f, 0.04f, SkeeButtonAt.Z), new V3(0.24f, 0.08f, 0.08f), Surface.Plastic, new V3(1f, 1f, 1f), 1f, 1);
            Ring(b, SkeeButtonAt - new V3(0f, 0.008f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), 0.03f, 0.006f, Surface.Metal, Steel, 0f);
            return b.Build();
        }

        /// <summary>
        /// A slab standing on the ground along Z, centred on x, whose top slopes from
        /// <paramref name="top0"/> at z0 to <paramref name="top1"/> at z1 (a side of the skee-ball lane).
        /// </summary>
        private static void SlopedSlab(ShapeBuilder b, float x, float thick, float z0, float z1, float top0, float top1, V3 tint, float paint = 1f)
        {
            float h = thick * 0.5f;
            V3 C(int sx, int up, int sz) => new V3(x + sx * h, up == 0 ? 0f : (sz < 0 ? top0 : top1), sz < 0 ? z0 : z1);
            void Face(V3 a, V3 bb, V3 c, V3 d, V3 outward, int vAxis)
            {
                b.BeginPiece();
                int first = b.Count;
                foreach (var v in new[] { a, bb, c, d })
                    b.Add(v, outward, tint, Surface.Plastic, vAxis == 2 ? v.X + v.Y : v.X + v.Z, vAxis == 2 ? v.Z : v.Y, 0f, paint);
                b.Grid(first, 2, 2);
            }
            var up = new V3(0f, z1 - z0, -(top1 - top0)).Normalised;
            Face(C(-1, 0, -1), C(-1, 0, 1), C(-1, 1, -1), C(-1, 1, 1), new V3(-1f, 0f, 0f), 2);
            Face(C(1, 0, -1), C(1, 0, 1), C(1, 1, -1), C(1, 1, 1), new V3(1f, 0f, 0f), 2);
            Face(C(-1, 1, -1), C(-1, 1, 1), C(1, 1, -1), C(1, 1, 1), up, 2);
            Face(C(-1, 0, -1), C(-1, 1, -1), C(1, 0, -1), C(1, 1, -1), new V3(0f, 0f, -1f), 0);
            Face(C(-1, 0, 1), C(-1, 1, 1), C(1, 0, 1), C(1, 1, 1), new V3(0f, 0f, 1f), 0);
        }

        /// <summary>The big skee-ball button: a red dome on the origin (the game presses it down).</summary>
        public static MeshData SkeeButton()
        {
            var b = new ShapeBuilder();
            NatureShapes.Ball(b, 6, 14, u => new V3(u.X * 0.026f, Math.Max(0f, u.Y) * 0.02f, u.Z * 0.026f), Surface.Plastic, 0f, 0);
            b.TintLast(b.Count, new V3(0.9f, 0.08f, 0.06f), 0f);
            return b.Build();
        }

        /// <summary>The skee-ball score light along the top of the backboard (flashes when the ball goes in).</summary>
        public static MeshData SkeeLight()
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.508f, 0.65f), new V3(0.34f, 0.022f, 0.022f), Surface.Glow, new V3(1f, 1f, 1f), 1f, 0, 1f);
            return b.Build();
        }
    }
}
