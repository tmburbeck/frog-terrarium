using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The things sparked frogs make (see <see cref="CultureState"/>), built from numbers like the
    /// other natural parts, so there is no licence to track. Real materials at frog size: pebbles,
    /// snail shells, leaves, bark and beetles. The part's colour is the natural dye.
    /// </summary>
    public static class FrogArtShapes
    {
        private const float Tau = 6.2831853f;

        /// <summary>One river pebble: a squashed, slightly lumpy ball.</summary>
        private static void Pebble(ShapeBuilder b, V3 centre, V3 radii, float turn, int seed, float shade)
        {
            float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn);
            int first = b.Count;
            NatureShapes.Ball(b, 7, 11, u =>
            {
                float lump = 1f + 0.18f * (NatureShapes.Noise3(u * 1.3f + new V3(seed % 89, 0f, 0f), seed) - 0.5f);
                float x = u.X * radii.X * lump, z = u.Z * radii.Z * lump;
                return centre + new V3(x * c + z * s, u.Y * radii.Y * lump, -x * s + z * c);
            }, Surface.Stone, 0f, seed);
            b.TintLast(b.Count - first, new V3(shade, shade, shade), 1f);
        }

        /// <summary>Five or six pebbles balanced on each other, getting smaller, each a little off centre.</summary>
        public static MeshData PebbleStack(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            int n = 5 + (int)(NatureShapes.Hash(seed, 1, 0) * 2f);
            // Heights shrink evenly and fill the part's height exactly.
            float sum = 0f;
            for (int k = 0; k < n; k++) sum += 1f - 0.11f * k;
            float y = 0f, x = 0f, z = 0f;
            for (int k = 0; k < n; k++)
            {
                float h = height * (1f - 0.11f * k) / sum;
                float r = size * 0.5f * (1f - 0.62f * k / (n - 1f)) * (0.88f + 0.1f * NatureShapes.Hash(seed, k, 1));
                if (k > 0)
                {
                    x += (NatureShapes.Hash(seed, k, 2) - 0.5f) * r * 0.35f;
                    z += (NatureShapes.Hash(seed, k, 3) - 0.5f) * r * 0.35f;
                }
                // A little taller than its share, so neighbours touch.
                Pebble(b, new V3(x, y + h * 0.5f, z), new V3(r, h * 0.54f, r * (0.78f + 0.2f * NatureShapes.Hash(seed, k, 4))),
                    NatureShapes.Hash(seed, k, 5) * Tau, seed + k, 0.75f + 0.45f * NatureShapes.Hash(seed, k, 6));
                y += h;
            }
            return b.Build();
        }

        /// <summary>Pebbles along a spiral, growing outwards. Dark and light ones take turns in some.</summary>
        public static MeshData PebbleSpiral(int seed, float size)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f, dir = NatureShapes.Hash(seed, 1, 0) < 0.5f ? -1f : 1f;
            bool striped = NatureShapes.Hash(seed, 1, 1) < 0.5f;
            float turns = 2.2f + 0.5f * NatureShapes.Hash(seed, 1, 2), ang = 0f;
            for (int k = 0; k < 60; k++)
            {
                float t = ang / (turns * Tau);
                if (t > 1f) break;
                float r = half * (0.05f + 0.82f * t), pebble = half * (0.05f + 0.065f * t);
                float az = dir * ang;
                float shade = striped ? (k % 2 == 0 ? 0.6f : 1.2f) : 0.8f + 0.35f * NatureShapes.Hash(seed, k, 3);
                Pebble(b, new V3((float)Math.Cos(az) * r, pebble * 0.45f, (float)Math.Sin(az) * r), new V3(pebble, pebble * 0.6f, pebble * 0.85f), -az, seed + k, shade);
                ang += 2.05f * pebble / Math.Max(r, pebble);
            }
            return b.Build();
        }

        /// <summary>A snail shell lying on its side: a tube wound flat, narrowing to the middle.</summary>
        private static void Shell(ShapeBuilder b, V3 at, float radius, float turn, int seed, float shade)
        {
            var pts = new List<V3>();
            var rad = new List<float>();
            const int steps = 26;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float r = radius * (0.66f * (1f - t) * (1f - t) + 0.02f), az = turn + 2.4f * Tau * t;
                float tube = radius * (0.34f * (1f - t) + 0.05f);
                // The middle turns stand up a little, like a real shell's point.
                pts.Add(at + new V3((float)Math.Cos(az) * r, radius * (0.3f + 0.22f * t), (float)Math.Sin(az) * r));
                rad.Add(tube);
            }
            NatureShapes.Tube(b, pts, rad, 7, seed, 0f, 0f, true, true, Surface.Plastic, new V3(shade, shade, shade), 0f, Surface.Plastic, 1f, 0f);
        }

        /// <summary>Snail shells in a circle round one big shell.</summary>
        public static MeshData ShellRing(int seed, float size)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            int n = 7 + (int)(NatureShapes.Hash(seed, 1, 0) * 3f);
            Shell(b, new V3(0f, 0f, 0f), half * 0.38f, NatureShapes.Hash(seed, 1, 1) * Tau, seed, 1f);
            for (int k = 0; k < n; k++)
            {
                float az = Tau * k / n, r = half * 0.77f;
                float small = half * (0.17f + 0.04f * NatureShapes.Hash(seed, k, 2));
                Shell(b, new V3((float)Math.Cos(az) * r, 0f, (float)Math.Sin(az) * r), small, az + 1.2f, seed + k, 0.72f + 0.4f * NatureShapes.Hash(seed, k, 3));
            }
            return b.Build();
        }

        /// <summary>Two rings of leaves pointing outwards round a pebble.</summary>
        public static MeshData LeafFan(int seed, float size)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            int n = 9 + (int)(NatureShapes.Hash(seed, 1, 0) * 4f);
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < n; k++)
                {
                    float az = Tau * (k + 0.5f * ring) / n;
                    var along = new V3((float)Math.Cos(az), ring == 0 ? 0.03f : 0.12f, (float)Math.Sin(az)).Normalised;
                    var across = V3.Cross(new V3(0f, 1f, 0f), along).Normalised;
                    var up = V3.Cross(along, across).Normalised;
                    if (up.Y < 0f) up = up * -1f;
                    float len = half * (ring == 0 ? 0.8f : 0.52f);
                    float shade = (ring == 0 ? 0.8f : 1.2f) * (0.92f + 0.16f * NatureShapes.Hash(seed, k, 2 + ring));
                    NatureShapes.Blade(b, along * (half * 0.14f) + new V3(0f, 0.006f + 0.008f * ring, 0f), along, across, up, len, len * (ring == 0 ? 0.42f : 0.5f),
                        0.02f, 0.12f, new V3(shade, shade, shade * 0.9f), Surface.Leaf, 0f, 0f, false);
                }
            Pebble(b, new V3(0f, 0.015f, 0f), new V3(half * 0.17f, 0.03f, half * 0.17f), 0f, seed, 0.7f);
            return b.Build();
        }

        /// <summary>A round bark plate with beetles in a ring and one in the middle.</summary>
        public static MeshData InsectDish(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f, plate = height * 0.35f;
            NatureShapes.Tube(b, new List<V3> { new V3(0f, 0f, 0f), new V3(0f, plate, 0f) }, new List<float> { half * 0.9f, half * 0.97f }, 22, seed, 0.06f, 0.1f, true, true);
            int n = 5 + (int)(NatureShapes.Hash(seed, 1, 0) * 3f);
            for (int k = 0; k <= n; k++)
            {
                float az = Tau * k / n, r = k == n ? 0f : half * 0.6f;
                var c = new V3((float)Math.Cos(az) * r, plate, (float)Math.Sin(az) * r);
                float len = half * 0.2f, cs = (float)Math.Cos(az), sn = (float)Math.Sin(az);
                int first = b.Count;
                NatureShapes.Ball(b, 6, 9, u => c + new V3(cs * u.Z * len - sn * u.X * len * 0.6f, (u.Y * 0.5f + 0.5f) * (height - plate), sn * u.Z * len + cs * u.X * len * 0.6f),
                    Surface.Chitin, 0f, seed + k);
                // Beetles keep their own colours, whatever the plate is stained with.
                float g = NatureShapes.Hash(seed, k, 2);
                b.TintLast(b.Count - first, new V3(0.16f + 0.25f * g, 0.13f + 0.12f * (1f - g), 0.07f), 0f);
            }
            return b.Build();
        }
    }
}
