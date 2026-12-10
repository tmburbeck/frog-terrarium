using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The light pieces (infrastructure part 4): lamp post, path light, string lights and mushroom
    /// lamp. The glowing bits use the Glow surface with w = <see cref="NightGlow"/> + strength, which
    /// the shader turns up as the room gets dark (and keeps faint by day). The real light they throw
    /// is a few small point lights the game adds near the camera at night.
    /// </summary>
    public static partial class MadeShapes
    {
        /// <summary>Glow w values from this up mean "a lamp": glows by night, only faintly by day.</summary>
        public const float NightGlow = 10f;

        private static readonly V3 WarmGlass = new V3(1f, 0.82f, 0.5f);
        private static readonly V3 Iron = new V3(0.16f, 0.17f, 0.17f);

        public static bool IsLight(PartKind kind)
            => kind == PartKind.LampPost || kind == PartKind.PathLight || kind == PartKind.StringLights || kind == PartKind.MushroomLamp;

        /// <summary>The light piece for a kind.</summary>
        public static MeshData LightPiece(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.LampPost: return LampPost(i.SizeX, i.SizeY);
                case PartKind.PathLight: return PathLight(i.SizeX, i.SizeY);
                case PartKind.StringLights: return StringLights(i.SizeX, i.SizeY);
                case PartKind.MushroomLamp: return MushroomLamp(i.SizeX, i.SizeY);
                default: return null;
            }
        }

        /// <summary>A small ball with its own tint (paint 0) or the part's colour (paint 1).</summary>
        /// <param name="lowest">The ball is cut flat below this height on the unit ball (-1 = a whole ball, -0.2 = a dome).</param>
        private static void Bead(ShapeBuilder b, V3 centre, V3 radius, Surface surface, V3 tint, float paint, float w, int rows = 5, int cols = 8, float lowest = -1f)
        {
            b.BeginPiece();
            int first = b.Count;
            for (int r = 0; r <= rows; r++)
            {
                double th = Math.PI * r / rows;
                for (int c = 0; c <= cols; c++)
                {
                    double ph = 2 * Math.PI * (c % cols) / cols;
                    var u = new V3((float)(Math.Sin(th) * Math.Sin(ph)), (float)Math.Cos(th), (float)(Math.Sin(th) * Math.Cos(ph)));
                    var p = centre + new V3(u.X * radius.X, Math.Max(u.Y, lowest) * radius.Y, u.Z * radius.Z);
                    b.Add(p, u, tint, surface, c / (float)cols, r / (float)rows, w, paint);
                }
            }
            b.Grid(first, rows + 1, cols + 1);
        }

        /// <summary>An old street lamp: a stepped base, a tall post, a glass lantern with a little roof.</summary>
        public static MeshData LampPost(float sx, float sy)
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.03f, 0f), new V3(sx * 0.75f, 0.06f, sx * 0.75f), Surface.Metal, White, 1f, 1, 0f);
            b.Box(new V3(0f, 0.09f, 0f), new V3(sx * 0.45f, 0.06f, sx * 0.45f), Surface.Metal, White, 1f, 1, 0f);
            Rod(b, new V3(0f, 0.1f, 0f), new V3(0f, sy - 0.2f, 0f), 0.022f, Surface.Metal, White, 1f, 10);
            b.Box(new V3(0f, sy - 0.19f, 0f), new V3(0.09f, 0.02f, 0.09f), Surface.Metal, White, 1f, 1, 0f);
            // The lantern: glowing glass with dark corner bars.
            float lh = 0.14f, lw = 0.1f, ly = sy - 0.18f + lh * 0.5f;
            b.Box(new V3(0f, ly, 0f), new V3(lw, lh, lw), Surface.Glow, WarmGlass, 0f, 1, NightGlow + 1f);
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                    b.Box(new V3(cx * lw * 0.5f, ly, cz * lw * 0.5f), new V3(0.012f, lh, 0.012f), Surface.Metal, White, 1f, 1, 0f);
            // The roof, in two steps, and a finial.
            b.Box(new V3(0f, sy - 0.035f, 0f), new V3(lw * 1.5f, 0.02f, lw * 1.5f), Surface.Metal, White, 1f, 1, 0f);
            b.Box(new V3(0f, sy - 0.018f, 0f), new V3(lw * 0.9f, 0.018f, lw * 0.9f), Surface.Metal, White, 1f, 1, 0f);
            Bead(b, new V3(0f, sy - 0.005f, 0f), new V3(0.012f, 0.012f, 0.012f), Surface.Metal, White, 1f, 0f, 4, 6);
            return b.Build();
        }

        /// <summary>A low capped post with a glowing band under the cap.</summary>
        public static MeshData PathLight(float sx, float sy)
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, (sy - 0.07f) * 0.5f - 0.02f, 0f), new V3(sx * 0.5f, sy - 0.07f + 0.04f, sx * 0.5f), Surface.Metal, White, 1f, 1, 0f);
            b.Box(new V3(0f, sy - 0.05f, 0f), new V3(sx * 0.55f, 0.04f, sx * 0.55f), Surface.Glow, WarmGlass, 0f, 1, NightGlow + 1f);
            b.Box(new V3(0f, sy - 0.015f, 0f), new V3(sx, 0.03f, sx), Surface.Metal, White, 1f, 1, 0f);
            return b.Build();
        }

        /// <summary>Two poles with a sagging wire between them, and warm bulbs hanging off it.</summary>
        public static MeshData StringLights(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float half = sx * 0.5f - 0.03f, top = sy - 0.06f, sag = 0.2f;
            for (int end = -1; end <= 1; end += 2)
            {
                Rod(b, new V3(end * half, -0.03f, 0f), new V3(end * half, sy - 0.01f, 0f), 0.018f, Surface.Bark, White, 1f, 6);
                Bead(b, new V3(end * half, sy - 0.01f, 0f), new V3(0.02f, 0.012f, 0.02f), Surface.Bark, White, 1f, 0f, 3, 6);
            }
            // The wire hangs in a gentle curve: highest at the poles, lowest in the middle.
            const int segs = 16;
            V3 Wire(float t) => new V3(-half + 2f * half * t, top - sag * 4f * t * (1f - t), 0f);
            for (int k = 0; k < segs; k++)
                Rod(b, Wire(k / (float)segs), Wire((k + 1) / (float)segs), 0.004f, Surface.Metal, DarkSteel, 0f, 4);
            var colours = new[] { new V3(1f, 0.78f, 0.42f), new V3(1f, 0.6f, 0.35f), new V3(1f, 0.86f, 0.6f) };
            const int bulbs = 12;
            for (int k = 0; k < bulbs; k++)
            {
                var at = Wire((k + 0.5f) / bulbs);
                b.Box(at - new V3(0f, 0.012f, 0f), new V3(0.012f, 0.016f, 0.012f), Surface.Metal, DarkSteel, 0f, 1, 0f);
                Bead(b, at - new V3(0f, 0.032f, 0f), new V3(0.013f, 0.019f, 0.013f), Surface.Glow, colours[k % colours.Length], 0f, NightGlow + 1.2f, 4, 6);
            }
            return b.Build();
        }

        /// <summary>A toadstool whose spotted cap glows in the part's colour.</summary>
        public static MeshData MushroomLamp(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float capY = sy * 0.62f, capR = sx * 0.48f;
            Rod(b, new V3(0f, -0.02f, 0f), new V3(0.01f, capY, 0.005f), sx * 0.13f, Surface.Plastic, new V3(0.92f, 0.9f, 0.82f), 0f, 10);
            // The cap: a squashed half ball, glowing in the player's colour.
            Bead(b, new V3(0f, capY, 0f), new V3(capR, sy - capY, capR), Surface.Glow, White, 1f, NightGlow + 0.7f, 8, 14, -0.25f);
            // The gills underneath, and white spots on top.
            Bead(b, new V3(0f, capY - 0.005f, 0f), new V3(capR * 0.96f, 0.02f, capR * 0.96f), Surface.Plastic, new V3(0.85f, 0.8f, 0.7f), 0f, 0f, 3, 14);
            for (int k = 0; k < 7; k++)
            {
                double a = 2 * Math.PI * k / 7 + 0.4 * NatureShapes.Hash(163, k, 1);
                float ring = k == 0 ? 0f : 0.62f;
                float x = (float)Math.Cos(a) * capR * ring, z = (float)Math.Sin(a) * capR * ring;
                float y = capY + (sy - capY) * (float)Math.Sqrt(Math.Max(0.0, 1.0 - ring * ring)) + 0.002f;
                float s = 0.012f + 0.008f * NatureShapes.Hash(163, k, 2);
                Bead(b, new V3(x, y, z), new V3(s, 0.006f, s), Surface.Glow, new V3(1f, 0.97f, 0.9f), 0f, NightGlow + 0.9f, 3, 6);
            }
            return b.Build();
        }
    }
}
