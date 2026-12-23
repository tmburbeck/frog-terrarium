using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The plants and curios expeditions bring home (see <see cref="ExpeditionBoard"/>), built from
    /// numbers like the other natural parts, so there is no licence to track.
    /// </summary>
    public static class FindShapes
    {
        private const float Tau = 6.2831853f;
        private static readonly V3 White = new V3(1f, 1f, 1f), Up = new V3(0f, 1f, 0f);

        private static float H(int seed, int a, int b) => NatureShapes.Hash(seed, a, b);
        private static V3 Out(float az) => new V3((float)Math.Cos(az), 0f, (float)Math.Sin(az));

        /// <summary>A squashed ball in one colour. Paint 1 takes the part's colour, 0 keeps the tint.</summary>
        private static void Blob(ShapeBuilder b, V3 at, V3 radii, Surface surface, V3 tint, float paint, int seed, int rows = 7, int cols = 11)
        {
            int first = b.Count;
            NatureShapes.Ball(b, rows, cols, u => at + new V3(u.X * radii.X, u.Y * radii.Y, u.Z * radii.Z), surface, 0f, seed);
            b.TintLast(b.Count - first, tint, paint);
        }

        /// <summary>A leaf or petal from a point, along a direction.</summary>
        private static void Leaf(ShapeBuilder b, V3 at, V3 along, float len, float width, float droop, V3 tint, float paint, Surface surface = Surface.Leaf, float sway = 0.4f)
        {
            along = along.Normalised;
            var across = V3.Cross(Math.Abs(along.Y) > 0.95f ? new V3(1f, 0f, 0f) : Up, along).Normalised;
            var up = V3.Cross(along, across).Normalised;
            if (up.Y < 0f) up = up * -1f;
            int first = b.Count;
            NatureShapes.Blade(b, at, along, across, up, len, width, droop, 0.12f, tint, surface, 0f, sway, false);
            b.TintLast(b.Count - first, tint, paint);
        }

        /// <summary>A rosette of arching strap leaves with a flushed heart that holds water.</summary>
        public static MeshData Bromeliad(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            for (int ring = 0; ring < 4; ring++)
            {
                int n = 9 - ring;
                for (int k = 0; k < n; k++)
                {
                    float az = Tau * (k + 0.5f * ring + 0.3f * H(seed, ring, k)) / n, rise = 0.35f + 0.6f * ring;
                    float len = Math.Min(half * 0.92f * (float)Math.Sqrt(1f + rise * rise), height * 1.0f * (float)Math.Sqrt(1f + 1f / (rise * rise))) * (0.88f + 0.12f * H(seed, k, 7 + ring));
                    float shade = 0.85f + 0.3f * H(seed, k, 3 + ring);
                    bool heart = ring == 3;
                    Leaf(b, Out(az) * (half * 0.05f), Out(az) + Up * rise, len * (heart ? 0.7f : 1f), size * 0.13f, 0.12f,
                        heart ? new V3(0.85f, 0.16f, 0.25f) : White * shade, heart ? 0f : 1f);
                }
            }
            return b.Build();
        }

        /// <summary>A lump of amber with a beetle caught at the top.</summary>
        public static MeshData Amber(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f, h = height * 0.88f;
            NatureShapes.Ball(b, 14, 20, u =>
            {
                float lump = 0.8f + 0.36f * (NatureShapes.Noise3(u * 1.7f + new V3(seed % 89, 0f, 0f), seed) - 0.3f);
                lump = Math.Min(1f, lump);
                return new V3(u.X * half * lump, (u.Y * 0.5f + 0.5f) * h, u.Z * half * 0.85f * lump);
            }, Surface.Plastic, 0f, seed);
            int first = b.Count;
            var at = new V3(0f, h * 0.97f, 0f);
            float len = half * 0.4f, turn = H(seed, 2, 2) * Tau, c = (float)Math.Cos(turn), s = (float)Math.Sin(turn);
            NatureShapes.Ball(b, 7, 10, u => at + new V3((u.X * 0.55f * c + u.Z * s) * len, u.Y * (height - h) * 0.9f, (-u.X * 0.55f * s + u.Z * c) * len), Surface.Chitin, 0f, seed);
            b.TintLast(b.Count - first, new V3(0.1f, 0.07f, 0.04f), 0f);
            for (int k = 0; k < 6; k++)
            {
                float az = turn + (k < 3 ? 0f : Tau * 0.5f) + (k % 3 - 1) * 0.7f;
                NatureShapes.Tube(b, new List<V3> { at, at + Out(az) * (len * 1.1f) + new V3(0f, 0.002f, 0f) }, new List<float> { len * 0.06f, len * 0.03f }, 4, seed + k, 0f, 0f,
                    false, true, Surface.Chitin, new V3(0.1f, 0.07f, 0.04f), 0f, Surface.Chitin, 0f, 0f);
            }
            return b.Build();
        }

        /// <summary>Pairs of fat leaves that look just like pebbles, among real pebbles; some in flower.</summary>
        public static MeshData LivingStones(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            for (int k = 0; k < 8; k++)
            {
                float az = k == 0 ? 0f : Tau * (k + 0.3f * H(seed, k, 1)) / 7f, r = k == 0 ? 0f : half * 0.64f;
                var at = Out(az) * r;
                float w = half * (0.17f + 0.05f * H(seed, k, 2)), h = height * (0.5f + 0.2f * H(seed, k, 3)), turn = H(seed, k, 4) * Tau;
                var side = Out(turn);
                var tint = White * (0.8f + 0.35f * H(seed, k, 5));
                for (int s = -1; s <= 1; s += 2)
                {
                    int first = b.Count;
                    NatureShapes.Ball(b, 8, 12, u =>
                    {
                        // Half a squashed ball each side of the slit, with a flat top.
                        float along = Math.Max(0f, u.X) * w * 0.95f + w * 0.07f;
                        var across = new V3(-side.Z, 0f, side.X);
                        return at + side * (s * along) + across * (u.Z * w) + new V3(0f, Math.Min(0.8f, u.Y * 0.6f + 0.5f) / 0.8f * h, 0f);
                    }, Surface.Moss, 0f, seed + k);
                    b.TintLast(b.Count - first, tint, 1f);
                }
                if (H(seed, k, 6) < 0.3f || k == 1)
                    for (int p = 0; p < 12; p++)
                        Leaf(b, at + new V3(0f, h, 0f), Out(Tau * p / 12f) + Up * 0.35f, w * 0.85f, w * 0.26f, 0.05f, new V3(1f, 0.93f, 0.7f), 0f, Surface.Leaf, 0f);
            }
            for (int k = 0; k < 14; k++)
            {
                float az = Tau * (k + H(seed, k, 8) * 0.4f) / 14f, r = half * (k % 2 == 0 ? 0.36f : 0.9f), p = half * (0.05f + 0.04f * H(seed, k, 9));
                Blob(b, Out(az) * r + new V3(0f, p * 0.5f, 0f), new V3(p, p * 0.6f, p), Surface.Stone, new V3(0.6f, 0.52f, 0.45f) * (0.8f + 0.4f * H(seed, k, 10)), 0f, seed + k, 5, 7);
            }
            return b.Build();
        }

        /// <summary>A desert rose: flat crystal petals grown through each other.</summary>
        public static MeshData DesertRose(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            for (int k = 0; k < 24; k++)
            {
                float az = Tau * k * 0.382f, t = k / 24f, lift = 0.15f + 1.2f * t;
                var n = (Out(az + 1.2f + 0.6f * H(seed, k, 1)) + Up * (0.25f + 0.35f * H(seed, k, 2))).Normalised;
                var ax = V3.Cross(Up, n).Normalised;
                var ay = V3.Cross(n, ax).Normalised;
                float r = half * (0.46f + 0.12f * H(seed, k, 3)) * (1f - 0.3f * t);
                var at = Out(az) * (half * 0.5f * (1f - 0.75f * t)) + new V3(0f, height * (0.24f + 0.4f * t), 0f);
                float reach = height * 0.98f - at.Y, down = at.Y;
                int first = b.Count;
                NatureShapes.Ball(b, 6, 14, u =>
                {
                    var p = at + ax * (u.X * r) + ay * (u.Z * r) + n * (u.Y * r * 0.09f);
                    float y = Math.Max(at.Y - down, Math.Min(at.Y + reach, p.Y));
                    return new V3(p.X, y, p.Z);
                }, Surface.Stone, 0f, seed + k);
                b.TintLast(b.Count - first, White * (0.8f + 0.35f * H(seed, k, 4)), 1f);
            }
            return b.Build();
        }

        /// <summary>Upright pitchers with red lips and a lid each. Flies go in; they don't come out.</summary>
        public static MeshData PitcherPlant(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            int n = 6 + (int)(H(seed, 1, 0) * 3f);
            for (int k = 0; k < n; k++)
            {
                float az = Tau * (k + 0.4f * H(seed, k, 1)) / n;
                var o = Out(az);
                float h = height * (k == 0 ? 0.85f : 0.5f + 0.32f * H(seed, k, 2)), lean = half * (k == 0 ? 0.15f : 0.6f), mouth = half * 0.16f * (0.6f + 0.6f * h / height);
                V3 At(float t) => o * (half * 0.06f + lean * t * t) + new V3(0f, h * t, 0f);
                var c = new List<V3>();
                var r = new List<float>();
                for (int i = 0; i <= 8; i++) { float t = i / 8f; c.Add(At(t)); r.Add(mouth * (0.22f + 0.78f * t * t * (1.5f - 0.5f * t))); }
                NatureShapes.Tube(b, c, r, 10, seed + k, 0f, 0f, false, true, Surface.Stem, White * (0.85f + 0.3f * H(seed, k, 3)), 0.3f, Surface.Stem, 1f, 0f);
                // The rolled lip, the dark inside and the lid.
                var top = At(1f);
                var lip = new List<V3>();
                var lipR = new List<float>();
                for (int i = 0; i <= 12; i++) { lip.Add(top + Out(Tau * i / 12f) * mouth); lipR.Add(mouth * 0.17f); }
                NatureShapes.Tube(b, lip, lipR, 5, seed, 0f, 0f, false, false, Surface.Plastic, new V3(0.62f, 0.1f, 0.14f), 0f, Surface.Plastic, 0f, 0f);
                Blob(b, top + new V3(0f, mouth * 0.03f, 0f), new V3(mouth * 0.9f, mouth * 0.05f, mouth * 0.9f), Surface.Stem, new V3(0.12f, 0.05f, 0.05f), 0f, seed, 4, 10);
                Leaf(b, top + o * (mouth * -0.9f), Up * 0.9f + o * 0.75f, Math.Min(mouth * 2.2f, (height - h) * 1.15f), mouth * 1.8f, 0.1f, new V3(0.72f, 0.3f, 0.22f), 0f);
            }
            return b.Build();
        }

        /// <summary>A ribbed ammonite standing in the piece of rock it was found in.</summary>
        public static MeshData Ammonite(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f, R = height * 0.47f, cy = height - R;
            var pts = new List<V3>();
            var rad = new List<float>();
            const int steps = 110;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, shrink = (float)Math.Pow(0.09, t), az = -0.6f - 3.1f * Tau * t;
                float rib = 1f + 0.13f * (i % 3 == 0 ? 1f : -0.3f);
                float r = R * 0.72f * shrink, tube = R * 0.27f * shrink * rib;
                pts.Add(new V3((float)Math.Cos(az) * r, cy + (float)Math.Sin(az) * r, 0f));
                rad.Add(tube);
            }
            NatureShapes.Tube(b, pts, rad, 9, seed, 0f, 0f, true, true, Surface.Stone, White, 0f, Surface.Stone, 1f, 0f);
            int first = b.Count;
            NatureShapes.Ball(b, 10, 16, u =>
            {
                float lump = 0.85f + 0.3f * (NatureShapes.Noise3(u * 2f, seed) - 0.5f);
                return new V3(u.X * half * lump, Math.Max(0f, u.Y) * height * 0.24f * lump, u.Z * half * 0.5f * lump);
            }, Surface.Stone, 0f, seed);
            b.TintLast(b.Count - first, new V3(0.4f, 0.4f, 0.42f), 0f);
            return b.Build();
        }

        /// <summary>Strap leaves and arching sprays of flowers.</summary>
        public static MeshData BeachOrchid(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            for (int k = 0; k < 7; k++)
            {
                var o = Out(Tau * (k + 0.5f * H(seed, k, 1)) / 7f);
                Leaf(b, o * 0.01f, o + Up * (0.5f + 0.4f * H(seed, k, 2)), half * 1.05f, size * 0.13f, 0.14f, new V3(0.24f, 0.44f, 0.18f) * (0.85f + 0.3f * H(seed, k, 3)), 0f);
            }
            int stems = 2 + (H(seed, 1, 0) < 0.5f ? 0 : 1);
            for (int s = 0; s < stems; s++)
            {
                var o = Out(Tau * (s + 0.3f * H(seed, s, 4)) / stems + H(seed, 2, 2) * Tau);
                float h = height * (0.92f - 0.1f * s);
                V3 At(float t) => o * (half * 0.72f * t * t) + new V3(0f, h * (1.55f * t - 0.62f * t * t), 0f);
                var c = new List<V3>();
                var r = new List<float>();
                for (int i = 0; i <= 10; i++) { c.Add(At(i / 10f)); r.Add(0.007f - 0.004f * i / 10f); }
                NatureShapes.Tube(b, c, r, 5, seed + s, 0f, 0f, false, true, Surface.Stem, new V3(0.35f, 0.4f, 0.2f), 0.4f, Surface.Stem, 0f);
                for (int f = 0; f < 6; f++)
                {
                    float t = 0.5f + 0.09f * f, petal = half * 0.2f * (1f - 0.07f * f);
                    var side = new V3(-o.Z, 0f, o.X) * (f % 2 == 0 ? 1f : -1f);
                    var face = (side + o * 0.4f).Normalised;
                    var at = At(t) + side * (petal * 0.25f);
                    var ax = V3.Cross(Up, face).Normalised;
                    for (int p = 0; p < 5; p++)
                    {
                        float a = Tau * p / 5f + 0.25f * Tau;
                        var dir = ax * (float)Math.Cos(a) + Up * (float)Math.Sin(a) + face * 0.25f;
                        Leaf(b, at, dir, petal, petal * (p % 5 == 0 ? 0.6f : 0.85f), 0.05f, White * (1f + 0.12f * H(seed, f, p)), 1f, Surface.Leaf, 0.4f);
                    }
                    Blob(b, at + face * (petal * 0.2f), new V3(petal, petal, petal) * 0.2f, Surface.Leaf, new V3(0.95f, 0.75f, 0.2f), 0f, seed, 4, 6);
                }
            }
            return b.Build();
        }

        /// <summary>A giant clam, a little open, with its bright frilled lips showing.</summary>
        public static MeshData ClamShell(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f, mid = height * 0.5f;
            float Frill(float az) => (float)Math.Sin(az * 5f + 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                int first = b.Count;
                NatureShapes.Ball(b, 12, 40, u =>
                {
                    // Fluted half shells: open at the front (+Z), hinged at the back.
                    float az = (float)Math.Atan2(u.X, u.Z), rim = (float)Math.Sqrt(u.X * u.X + u.Z * u.Z);
                    float flute = 1f + 0.05f * (float)Math.Cos(az * 10f) * rim;
                    float gap = height * 0.17f * (0.5f + 0.5f * u.Z);
                    float dome = Math.Max(0f, u.Y * s) * (mid - gap - height * 0.03f) * flute / 1.05f;
                    float edge = height * 0.075f * Frill(az) * rim * rim * rim * (0.5f + 0.5f * u.Z);
                    return new V3(u.X * half * flute / 1.05f, mid + edge + s * (gap + dome), u.Z * half * 0.68f * flute / 1.05f);
                }, Surface.Plastic, 0f, seed);
                b.TintLast(b.Count - first, White * (s > 0 ? 1f : 0.88f), 1f);
            }
            var lip = new List<V3>();
            var lipR = new List<float>();
            for (int i = 0; i <= 40; i++)
            {
                float az = (i / 40f - 0.5f) * Tau * 0.62f;
                lip.Add(new V3((float)Math.Sin(az) * half * 0.86f, mid + height * 0.05f * Frill(az), (float)Math.Cos(az) * half * 0.58f));
                lipR.Add(height * 0.13f * (0.4f + 0.6f * (float)Math.Cos(az * 0.8f)));
            }
            var mantle = H(seed, 1, 1) < 0.5f ? new V3(0.1f, 0.38f, 0.75f) : new V3(0.35f, 0.16f, 0.62f);
            NatureShapes.Tube(b, lip, lipR, 7, seed, 0f, 0f, true, true, Surface.Plastic, mantle, 0f, Surface.Plastic, 0f, 0f);
            return b.Build();
        }

        /// <summary>Little glowing caps on a bit of old wood.</summary>
        public static MeshData GlowFungus(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f, log = height * 0.17f;
            NatureShapes.Tube(b, new List<V3> { new V3(-half * 0.92f, log, 0f), new V3(0f, log, half * 0.08f), new V3(half * 0.92f, log, 0f) },
                new List<float> { log * 0.9f, log, log * 0.8f }, 12, seed, 0.12f, 0.5f, true, true, Surface.Bark, new V3(0.3f, 0.22f, 0.16f), 0f, Surface.CutWood, 0f);
            for (int k = 0; k < 11; k++)
            {
                float x = half * (-0.75f + 1.5f * (k + 0.5f * H(seed, k, 1)) / 11f), z = log * (H(seed, k, 2) - 0.5f) * 1.6f;
                float h = height * (0.5f + 0.42f * H(seed, k, 3)), cap = half * (0.12f + 0.1f * H(seed, k, 4));
                var foot = new V3(x, log * 1.4f, z);
                var top = new V3(x + (H(seed, k, 5) - 0.5f) * cap, h, z * 2.4f);
                NatureShapes.Tube(b, new List<V3> { foot, (foot + top) * 0.5f + new V3(0f, 0f, z * 0.3f), top }, new List<float> { cap * 0.16f, cap * 0.13f, cap * 0.12f }, 6, seed + k, 0f, 0f,
                    false, true, Surface.Stem, new V3(0.75f, 0.85f, 0.7f), 0f, Surface.Stem, 0f);
                int first = b.Count;
                NatureShapes.Ball(b, 7, 12, u => top + new V3(u.X * cap, u.Y > 0f ? u.Y * height * 0.075f : u.Y * height * 0.015f, u.Z * cap), Surface.Glow, MadeShapes.NightGlow + 0.6f, seed + k);
                b.TintLast(b.Count - first, White * (0.75f + 0.25f * H(seed, k, 6)), 1f);
            }
            return b.Build();
        }

        /// <summary>A dull round stone, broken open: crystals inside.</summary>
        public static MeshData Geode(int seed, float size, float height)
        {
            var b = new ShapeBuilder();
            float half = size * 0.5f;
            // The broken face looks up and to the front.
            var n = new V3(0f, 0.72f, 0.69f).Normalised;
            var ax = new V3(1f, 0f, 0f);
            var ay = V3.Cross(n, ax).Normalised;
            var c = new V3(0f, height * 0.5f, 0f);
            V3 Shell(V3 u)
            {
                float lump = 0.92f + 0.16f * (NatureShapes.Noise3(u * 1.8f, seed) - 0.5f);
                return new V3(u.X * half * lump, u.Y * height * 0.5f * lump, u.Z * half * 0.92f * lump);
            }
            int first = b.Count;
            NatureShapes.Ball(b, 16, 24, u =>
            {
                var p = Shell(u);
                float over = V3.Dot(p, n) - height * 0.06f;
                return c + (over > 0f ? p - n * over : p);
            }, Surface.Stone, 0f, seed);
            b.TintLast(b.Count - first, new V3(0.42f, 0.39f, 0.36f), 0f);
            // A pale band just inside the rim, then crystals pointing out of the face.
            float face = Math.Min(half, height * 0.5f) * 0.74f;
            first = b.Count;
            NatureShapes.Ball(b, 5, 22, u => c + n * (height * 0.065f + u.Y * 0.003f) + ax * (u.X * face) + ay * (u.Z * face), Surface.Stone, 0f, seed);
            b.TintLast(b.Count - first, new V3(0.9f, 0.88f, 0.92f), 0f);
            for (int k = 0; k < 46; k++)
            {
                float az = k * 2.39996f, r = face * 0.86f * (float)Math.Sqrt((k + 0.5f) / 46f);
                var at = c + n * (height * 0.06f) + ax * ((float)Math.Cos(az) * r) + ay * ((float)Math.Sin(az) * r);
                var dir = (n * 1.6f + ax * (H(seed, k, 1) - 0.5f) + ay * (H(seed, k, 2) - 0.5f)).Normalised;
                float len = face * (0.2f + 0.26f * H(seed, k, 3)), w = face * (0.1f + 0.05f * H(seed, k, 4));
                NatureShapes.Tube(b, new List<V3> { at, at + dir * (len * 0.65f), at + dir * len }, new List<float> { w, w, w * 0.08f }, 6, seed + k, 0f, 0f,
                    false, true, Surface.Plastic, White * (0.75f + 0.5f * H(seed, k, 5)), 0f, Surface.Plastic, 1f, 0f);
            }
            return b.Build();
        }
    }
}
