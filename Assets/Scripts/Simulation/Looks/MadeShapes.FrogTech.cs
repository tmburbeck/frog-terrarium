using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// What frogs build in the technology ages (Alternative reality, stage 5; see <see cref="TechState"/>):
    /// frog-sized, a little crooked, and made of what a frog could find. Each one faces the front glass (-Z).
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 Handle = new V3(0.5f, 0.36f, 0.22f), Flint = new V3(0.3f, 0.31f, 0.34f), Twine = new V3(0.72f, 0.62f, 0.42f);
        private static readonly V3 Copper = new V3(0.8f, 0.45f, 0.25f), Ember = new V3(1f, 0.42f, 0.1f), Leafy = new V3(0.42f, 0.52f, 0.24f);
        private static readonly V3 ScreenGreen = new V3(0.45f, 1f, 0.6f), DreamBlue = new V3(0.6f, 0.75f, 1f), InkBlack = new V3(0.13f, 0.13f, 0.14f);

        public static MeshData FrogBuilt(PartKind kind)
        {
            var i = Parts.Info(kind);
            switch (kind)
            {
                case PartKind.FrogToolStone: return ToolStone(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.FrogHut: return FrogHut(i.SizeX, i.SizeY);
                case PartKind.FrogForge: return FrogForge(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.FrogWell: return FrogWell(i.SizeX, i.SizeY);
                case PartKind.FrogDynamo: return FrogDynamo(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.FrogLamp: return FrogLamp(i.SizeX, i.SizeY);
                case PartKind.FrogComputer: return FrogComputer(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.FrogThinker: return ThinkingMachine(i.SizeX, i.SizeY, i.SizeZ);
                case PartKind.DreamStone: return DreamStone(i.SizeX, i.SizeY);
                default: return null;
            }
        }

        /// <summary>A flat boulder to work on, with a hammer, an axe and chips of flint sorted by size.</summary>
        private static MeshData ToolStone(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float top = sy * 0.55f;
            Bead(b, new V3(0f, 0.02f, 0f), new V3(sx * 0.5f, top - 0.02f, sz * 0.5f), Surface.Stone, White, 1f, 0.3f, 8, 14, -0.2f);
            b.Box(new V3(0f, top - 0.012f, 0f), new V3(sx * 0.62f, 0.024f, sz * 0.6f), Surface.Stone, White * 1.08f, 1f, 1);
            // The axe leans against the front, the hammer stands head down on top.
            Rod(b, new V3(0.13f, 0f, -sz * 0.47f), new V3(0.05f, sy * 0.86f, -sz * 0.24f), 0.011f, Surface.Bark, Handle, 0f, 6);
            Bead(b, new V3(0.055f, sy * 0.82f, -sz * 0.25f), new V3(0.05f, 0.028f, 0.014f), Surface.Stone, Flint, 0f, 0f, 5, 8);
            Rod(b, new V3(-0.08f, top, 0.02f), new V3(-0.05f, sy * 1.0f, 0.05f), 0.011f, Surface.Bark, Handle, 0f, 6);
            Bead(b, new V3(-0.08f, top + 0.02f, 0.02f), new V3(0.045f, 0.026f, 0.028f), Surface.Stone, Flint * 1.3f, 0f, 0f, 5, 8);
            for (int k = 0; k < 2; k++) Ring(b, new V3(-0.078f + 0.006f * k, top + 0.045f + 0.012f * k, 0.022f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), 0.012f, 0.004f, Surface.Bark, Twine, 0f);
            for (int k = 0; k < 5; k++)
                Bead(b, new V3(-0.1f + 0.045f * k, top + 0.008f, -sz * 0.14f), new V3(0.008f + 0.003f * k, 0.007f + 0.002f * k, 0.012f + 0.003f * k), Surface.Stone, Flint * (0.9f + 0.1f * k), 0f, 0f, 4, 6);
            return b.Build();
        }

        /// <summary>A round mud hut on a ring of pebbles, with a dark door, a window and a roof of leaves in rows.</summary>
        private static MeshData FrogHut(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.38f, wall = sy * 0.5f;
            for (int k = 0; k < 13; k++)
            {
                double a = 2 * Math.PI * (k + 0.5) / 13;
                if (k == 6) continue; // the doorstep
                Bead(b, new V3((float)Math.Sin(a) * r, 0.02f, (float)Math.Cos(a) * r), new V3(0.055f, 0.045f, 0.045f), Surface.Stone, new V3(0.6f, 0.58f, 0.54f) * (0.85f + 0.06f * (k % 4)), 0f, 0.3f, 4, 7);
            }
            Lathe(b, new V3(0f, 0f, 0f), new[] { 0f, wall * 0.35f, wall * 0.75f, wall }, new[] { r, r * 1.02f, r * 0.97f, r * 0.88f }, 24, Surface.Stone, White, 1f, 0.1f);
            // The door: a dark arch with a wooden frame, and a round window beside it.
            float dz = -r * 0.985f;
            Bead(b, new V3(0f, wall * 0.36f, dz + 0.02f), new V3(0.095f, wall * 0.4f, 0.035f), Surface.Stone, new V3(0.07f, 0.05f, 0.04f), 0f, 0f, 8, 12);
            Ring(b, new V3(0f, wall * 0.36f, dz - 0.004f), new V3(1f, 0f, 0f), new V3(0f, wall * 0.4f / 0.095f, 0f), 0.1f, 0.013f, Surface.Bark, Handle, 0f);
            b.Box(new V3(0f, 0.012f, dz - 0.05f), new V3(0.2f, 0.024f, 0.09f), Surface.Stone, new V3(0.62f, 0.6f, 0.56f), 0f, 1);
            Bead(b, new V3(r * 0.66f, wall * 0.6f, -r * 0.7f), new V3(0.045f, 0.045f, 0.045f), Surface.Glow, WarmGlass, 0f, NightGlow + 0.5f, 6, 10);
            // The roof: rows of leaves over a cone, the lower row sticking out.
            float eave = wall * 0.86f, peak = sy - 0.02f;
            Lathe(b, new V3(0f, 0f, 0f), new[] { eave, eave + 0.012f, eave + (peak - eave) * 0.55f, peak }, new[] { r * 0.7f, r * 1.16f, r * 0.56f, 0.02f }, 22, Surface.Moss, Leafy * 0.8f, 0f, 0f, true);
            for (int row = 0; row < 4; row++)
            {
                float t = row / 4f, y = eave + 0.02f + (peak - eave) * t, rr = r * 1.18f * (1f - t);
                int n = 15 - 3 * row;
                for (int k = 0; k < n; k++)
                {
                    double a = 2 * Math.PI * (k + 0.5 * (row % 2)) / n;
                    var o = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                    var down = (o * (r * 1.18f) + new V3(0f, -(peak - eave), 0f)).Normalised;
                    var side = new V3(o.Z, 0f, -o.X);
                    var outward = V3.Cross(side, down).Normalised;
                    if (outward.Y < 0f) outward = outward * -1f;
                    float shade = 0.85f + 0.08f * ((k * 5 + row * 3) % 5);
                    b.Box(o * (rr * 0.93f) + new V3(0f, y + 0.012f, 0f), side, down, V3.Cross(side, down), new V3(rr * 2.2f / n + 0.012f, 0.062f, 0.005f), Surface.Leaf, Leafy * shade, 0f, 1);
                }
            }
            Rod(b, new V3(0f, peak - 0.05f, 0f), new V3(0.012f, sy + 0.05f, 0f), 0.012f, Surface.Bark, Handle, 0f, 6);
            return b.Build();
        }

        /// <summary>A round clay oven with a glowing mouth and a chimney, an anvil on a stump, and tongs.</summary>
        private static MeshData FrogForge(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            var oven = new V3(-sx * 0.16f, 0f, sz * 0.06f);
            b.Box(oven + new V3(0f, 0.03f, 0f), new V3(sx * 0.62f, 0.06f, sz * 0.8f), Surface.Blocks, new V3(0.62f, 0.6f, 0.57f), 0f, 1);
            Bead(b, oven + new V3(0f, 0.06f, 0f), new V3(sx * 0.29f, sy * 0.5f, sz * 0.37f), Surface.Stone, White, 1f, 0f, 9, 18, 0f);
            // The mouth, with coals.
            float front = -sz * 0.36f;
            Bead(b, oven + new V3(0f, 0.13f, front + 0.03f), new V3(0.085f, 0.075f, 0.03f), Surface.Glow, Ember, 0f, 1.4f, 6, 12);
            Ring(b, oven + new V3(0f, 0.13f, front), new V3(1f, 0f, 0f), new V3(0f, 0.9f, 0f), 0.092f, 0.017f, Surface.Stone, White * 0.75f, 1f);
            Lathe(b, oven + new V3(0f, 0f, 0.04f), new[] { sy * 0.45f, sy * 0.8f, sy * 0.96f, sy }, new[] { 0.075f, 0.055f, 0.052f, 0.064f }, 14, Surface.Stone, White * 0.85f, 1f);
            Disc(b, oven + new V3(0f, sy - 0.012f, 0.04f), 0.05f, 0.01f, Surface.Stone, InkBlack, 0f);
            // The anvil on its stump, and a hammer lying on it.
            var stump = new V3(sx * 0.33f, 0f, -sz * 0.18f);
            Rod(b, stump + new V3(0f, -0.01f, 0f), stump + new V3(0f, 0.13f, 0f), 0.065f, Surface.Bark, Handle, 0f, 12);
            b.Box(stump + new V3(0f, 0.15f, 0f), new V3(0.05f, 0.04f, 0.05f), Surface.Metal, DarkSteel, 0f, 1);
            b.Box(stump + new V3(0.005f, 0.185f, 0f), new V3(0.13f, 0.035f, 0.065f), Surface.Metal, Steel * 0.7f, 0f, 1);
            Rod(b, stump + new V3(-0.03f, 0.212f, -0.02f), stump + new V3(0.06f, 0.212f, 0.03f), 0.007f, Surface.Bark, Handle, 0f, 6);
            b.Box(stump + new V3(-0.03f, 0.215f, -0.02f), new V3(0.03f, 0.022f, 0.036f), Surface.Metal, Steel, 0f, 1);
            return b.Build();
        }

        /// <summary>A ring of stones round dark water, with a crank, a rope and an iron bucket under a crossbar.</summary>
        private static MeshData FrogWell(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float r = sx * 0.4f;
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 11; k++)
                {
                    double a = 2 * Math.PI * (k + 0.5 * (row % 2)) / 11;
                    Bead(b, new V3((float)Math.Sin(a) * r, 0.03f + 0.055f * row, (float)Math.Cos(a) * r), new V3(0.056f, 0.034f, 0.042f), Surface.Stone,
                        White * (0.85f + 0.06f * ((k * 7 + row * 3) % 4)), 1f, 0.3f, 4, 7);
                }
            Disc(b, new V3(0f, 0.02f, 0f), r * 0.9f, 0.08f, Surface.Plastic, new V3(0.08f, 0.17f, 0.2f), 0f);
            float bar = sy - 0.05f;
            for (int side = -1; side <= 1; side += 2) Rod(b, new V3(side * r, 0f, 0f), new V3(side * r * 0.96f, sy, 0f), 0.017f, Surface.Bark, Handle, 0f, 7);
            Rod(b, new V3(-r - 0.03f, bar, 0f), new V3(r + 0.03f, bar, 0f), 0.02f, Surface.Bark, Handle * 0.9f, 0f, 8);
            Rod(b, new V3(r + 0.03f, bar, 0f), new V3(r + 0.035f, bar - 0.07f, -0.01f), 0.008f, Surface.Metal, DarkSteel, 0f, 6);
            for (int k = 0; k < 4; k++) Ring(b, new V3(-0.02f + 0.013f * k, bar, 0f), new V3(0f, 1f, 0f), new V3(0f, 0f, 1f), 0.023f, 0.006f, Surface.Bark, Twine, 0f);
            Rod(b, new V3(0f, bar, -0.02f), new V3(0f, 0.3f, -0.02f), 0.005f, Surface.Bark, Twine, 0f, 5);
            Lathe(b, new V3(0f, 0.2f, -0.02f), new[] { 0f, 0.08f }, new[] { 0.036f, 0.048f }, 12, Surface.Metal, Steel * 0.8f, 0f, 0f, true);
            Disc(b, new V3(0f, 0.262f, -0.02f), 0.044f, 0.006f, Surface.Plastic, new V3(0.2f, 0.4f, 0.46f), 0f);
            Ring(b, new V3(0f, 0.275f, -0.02f), new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), 0.044f, 0.004f, Surface.Metal, DarkSteel, 0f);
            return b.Build();
        }

        /// <summary>A coil of copper on a wooden frame, a flywheel with a crank, and two bulbs.</summary>
        private static MeshData FrogDynamo(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.025f, 0f), new V3(sx, 0.05f, sz), Surface.Planks, Handle * 1.3f, 0f, 0, 0.07f);
            float y = sy * 0.5f;
            for (int side = -1; side <= 1; side += 2) b.Box(new V3(side * sx * 0.27f - 0.05f, y * 0.62f, 0f), new V3(0.03f, y * 1.1f, sz * 0.4f), Surface.Planks, Handle, 0f, 1);
            Rod(b, new V3(-sx * 0.38f, y, 0f), new V3(sx * 0.4f, y, 0f), 0.013f, Surface.Metal, Steel, 0f, 8);
            Rod(b, new V3(-sx * 0.27f, y, 0f), new V3(sx * 0.12f, y, 0f), 0.075f, Surface.Metal, DarkSteel, 0f, 14);
            for (int k = 0; k < 11; k++)
                Ring(b, new V3(-sx * 0.26f + k * sx * 0.036f, y, 0f), new V3(0f, 1f, 0f), new V3(0f, 0f, 1f), 0.083f, 0.011f, Surface.Metal, White, 1f);
            // The flywheel, four spokes and a crank.
            float wx = sx * 0.38f, wr = sy * 0.38f;
            Ring(b, new V3(wx, y, 0f), new V3(0f, 1f, 0f), new V3(0f, 0f, 1f), wr, 0.018f, Surface.Metal, DarkSteel, 0f);
            for (int k = 0; k < 2; k++)
            {
                double a = Math.PI * (0.2 + 0.5 * k);
                var d = new V3(0f, (float)Math.Cos(a), (float)Math.Sin(a)) * wr;
                Rod(b, new V3(wx, y, 0f) - d, new V3(wx, y, 0f) + d, 0.009f, Surface.Metal, Steel, 0f, 6);
            }
            Rod(b, new V3(wx, y + wr * 0.55f, wr * 0.3f), new V3(wx + 0.06f, y + wr * 0.55f, wr * 0.3f), 0.01f, Surface.Bark, Handle, 0f, 6);
            // Two bulbs on the frame, and the wires to them.
            for (int k = 0; k < 2; k++)
            {
                var at = new V3(-sx * 0.36f + 0.1f * k, 0.05f, -sz * 0.36f);
                Rod(b, at, at + new V3(0f, 0.05f, 0f), 0.016f, Surface.Metal, Copper, 0f, 8);
                Bead(b, at + new V3(0f, 0.078f, 0f), new V3(0.027f, 0.034f, 0.027f), Surface.Glow, WarmGlass, 0f, 1f, 6, 10);
                Rod(b, at + new V3(0f, 0.03f, 0f), new V3(-sx * 0.2f + 0.08f * k, y - 0.07f, -0.04f), 0.005f, Surface.Plastic, InkBlack, 0f, 5);
            }
            return b.Build();
        }

        /// <summary>A bent iron pole with a bulb in a wire cage hanging from it.</summary>
        private static MeshData FrogLamp(float sx, float sy)
        {
            var b = new ShapeBuilder();
            for (int k = 0; k < 5; k++)
            {
                double a = 2 * Math.PI * k / 5;
                Bead(b, new V3((float)Math.Sin(a) * 0.055f, 0.012f, (float)Math.Cos(a) * 0.055f), new V3(0.036f, 0.028f, 0.032f), Surface.Stone, new V3(0.6f, 0.58f, 0.54f) * (0.85f + 0.07f * (k % 3)), 0f, 0.3f, 4, 7);
            }
            float reach = -sx * 0.32f;
            Rod(b, new V3(0f, -0.02f, 0f), new V3(0.01f, sy * 0.86f, 0.012f), 0.012f, Surface.Metal, White, 1f, 8);
            Rod(b, new V3(0.01f, sy * 0.855f, 0.012f), new V3(0.004f, sy * 0.985f, reach * 0.45f), 0.011f, Surface.Metal, White, 1f, 8);
            Rod(b, new V3(0.004f, sy * 0.985f, reach * 0.45f), new V3(0f, sy * 0.955f, reach), 0.01f, Surface.Metal, White, 1f, 8);
            var bulb = new V3(0f, sy * 0.86f, reach);
            Lathe(b, new V3(0f, sy * 0.86f, reach), new[] { 0.036f, 0.05f, 0.068f }, new[] { 0.055f, 0.04f, 0.012f }, 14, Surface.Metal, White, 1f, 0f, true);
            Bead(b, bulb, new V3(0.032f, 0.038f, 0.032f), Surface.Glow, WarmGlass, 0f, NightGlow + 1.2f, 7, 12);
            for (int k = 0; k < 2; k++)
                Ring(b, bulb, k == 0 ? new V3(1f, 0f, 0f) : new V3(0f, 0f, 1f), new V3(0f, 1f, 0f), 0.045f, 0.0035f, Surface.Metal, DarkSteel, 0f);
            Ring(b, bulb, new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), 0.045f, 0.0035f, Surface.Metal, DarkSteel, 0f);
            return b.Build();
        }

        /// <summary>A boxy little computer on a stump: a glowing screen with lines of croaks, four big keys and a snail for a mouse.</summary>
        private static MeshData FrogComputer(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float desk = 0.09f;
            Rod(b, new V3(0f, -0.01f, 0.04f), new V3(0f, desk - 0.012f, 0.04f), sx * 0.3f, Surface.Bark, Handle, 0f, 14);
            b.Box(new V3(0f, desk, 0f), new V3(sx, 0.024f, sz), Surface.Planks, Handle * 1.35f, 0f, 0, 0.08f);
            float y0 = desk + 0.012f, h = sy - y0, back = sz * 0.2f;
            b.Box(new V3(0f, y0 + h * 0.52f, back - 0.03f), new V3(sx * 0.72f, h * 0.84f, sz * 0.46f), Surface.Plastic, White, 1f, 1);
            b.Box(new V3(0f, y0 + h * 0.05f, back - 0.03f), new V3(sx * 0.5f, h * 0.1f, sz * 0.36f), Surface.Plastic, White * 0.8f, 1f, 1);
            float face = back - 0.03f - sz * 0.23f;
            b.Box(new V3(0f, y0 + h * 0.56f, face - 0.002f), new V3(sx * 0.6f, h * 0.6f, 0.01f), Surface.Plastic, InkBlack, 0f, 1);
            b.Box(new V3(0f, y0 + h * 0.56f, face - 0.007f), new V3(sx * 0.54f, h * 0.52f, 0.008f), Surface.Glow, new V3(0.05f, 0.22f, 0.12f), 0f, 1, 0.6f);
            for (int k = 0; k < 4; k++)
            {
                float wide = sx * (k == 3 ? 0.1f : 0.36f - 0.07f * ((k * 2) % 3));
                b.Box(new V3(-sx * 0.22f + wide * 0.5f, y0 + h * (0.72f - 0.105f * k), face - 0.012f), new V3(wide, h * 0.045f, 0.004f), Surface.Glow, ScreenGreen, 0f, 1, 1.3f);
            }
            // The aerial, the keys and the snail.
            Rod(b, new V3(sx * 0.2f, sy - 0.03f, back), new V3(sx * 0.28f, sy + 0.05f, back), 0.004f, Surface.Metal, Steel, 0f, 5);
            Bead(b, new V3(sx * 0.28f, sy + 0.05f, back), new V3(0.009f, 0.009f, 0.009f), Surface.Glow, Ember, 0f, 1.2f, 4, 6);
            b.Box(new V3(-sx * 0.08f, y0 + 0.008f, -sz * 0.36f), new V3(sx * 0.56f, 0.018f, sz * 0.2f), Surface.Plastic, White * 0.7f, 1f, 1);
            var keys = new[] { new V3(0.85f, 0.35f, 0.3f), new V3(0.95f, 0.8f, 0.35f), new V3(0.45f, 0.7f, 0.4f), new V3(0.4f, 0.6f, 0.85f) };
            for (int k = 0; k < 4; k++)
                b.Box(new V3(-sx * 0.08f + (k - 1.5f) * sx * 0.13f, y0 + 0.022f, -sz * 0.36f), new V3(sx * 0.1f, 0.014f, sz * 0.13f), Surface.Plastic, keys[k], 0f, 1);
            var snail = new V3(sx * 0.37f, y0, -sz * 0.33f);
            Bead(b, snail + new V3(0f, 0.01f, -0.012f), new V3(0.014f, 0.01f, 0.036f), Surface.Plastic, new V3(0.8f, 0.7f, 0.55f), 0f, 0f, 5, 8);
            Bead(b, snail + new V3(0f, 0.026f, 0.006f), new V3(0.013f, 0.021f, 0.022f), Surface.Plastic, new V3(0.6f, 0.38f, 0.24f), 0f, 0f, 6, 10);
            return b.Build();
        }

        /// <summary>A tall dark cabinet with a round eye, rows of little lights, a grille and pipes up the sides.</summary>
        private static MeshData ThinkingMachine(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            b.Box(new V3(0f, 0.025f, 0f), new V3(sx, 0.05f, sz), Surface.Metal, DarkSteel, 0f, 0);
            float w = sx * 0.76f, front = -sz * 0.4f;
            b.Box(new V3(0f, 0.05f + (sy - 0.13f) * 0.5f, 0.01f), new V3(w, sy - 0.13f, sz * 0.8f), Surface.Metal, White, 1f, 1);
            b.Box(new V3(0f, sy - 0.05f, 0.01f), new V3(w * 0.86f, 0.06f, sz * 0.66f), Surface.Metal, White * 0.85f, 1f, 1);
            Bead(b, new V3(0f, sy - 0.03f, 0.01f), new V3(0.07f, 0.05f, 0.07f), Surface.Glow, DreamBlue, 0f, 1.2f, 6, 12, 0f);
            // The eye.
            var eye = new V3(0f, sy * 0.72f, front + 0.006f);
            Bead(b, eye, new V3(0.082f, 0.082f, 0.02f), Surface.Plastic, InkBlack, 0f, 0f, 8, 16);
            Bead(b, eye + new V3(0f, 0f, -0.012f), new V3(0.052f, 0.052f, 0.02f), Surface.Glow, new V3(1f, 0.72f, 0.3f), 0f, 1.5f, 8, 16);
            Bead(b, eye + new V3(0f, 0f, -0.028f), new V3(0.036f, 0.01f, 0.008f), Surface.Plastic, InkBlack, 0f, 0f, 5, 10); // a frog's pupil lies flat
            // Rows of lights, some on and some off.
            var on = new[] { ScreenGreen, new V3(1f, 0.75f, 0.35f), DreamBlue, new V3(1f, 0.45f, 0.4f) };
            for (int row = 0; row < 5; row++)
                for (int k = 0; k < 8; k++)
                {
                    int h = (k * 7 + row * 11 + k * row * 3) % 10;
                    var at = new V3((k - 3.5f) * w * 0.105f, sy * (0.54f - 0.045f * row), front + 0.009f);
                    b.Box(at, new V3(w * 0.06f, sy * 0.022f, 0.012f), h < 6 ? Surface.Glow : Surface.Plastic, h < 6 ? on[h % 4] : InkBlack, 0f, 1, h < 6 ? 1.2f : 0f);
                }
            for (int k = 0; k < 5; k++) b.Box(new V3(0f, sy * (0.12f + 0.035f * k), front + 0.007f), new V3(w * 0.8f, sy * 0.014f, 0.012f), Surface.Metal, DarkSteel, 0f, 0);
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 2; k++)
                    Rod(b, new V3(side * (w * 0.5f + 0.022f), 0.04f, -0.05f + 0.1f * k), new V3(side * (w * 0.5f + 0.022f), sy * (0.8f - 0.12f * k), -0.05f + 0.1f * k), 0.018f, Surface.Metal, Copper, 0f, 8);
            return b.Build();
        }

        /// <summary>A tall dark leaning stone in a ring of pebbles, with a winding line of light up its face.</summary>
        private static MeshData DreamStone(float sx, float sy)
        {
            var b = new ShapeBuilder();
            const int ring = 11;
            for (int k = 0; k < ring; k++)
            {
                double a = 2 * Math.PI * k / ring;
                var at = new V3((float)Math.Sin(a) * sx * 0.43f, 0.015f, (float)Math.Cos(a) * sx * 0.43f);
                Bead(b, at, new V3(0.045f, 0.035f, 0.04f), Surface.Stone, new V3(0.66f, 0.65f, 0.66f) * (0.85f + 0.06f * (k % 3)), 0f, 0.2f, 4, 7);
                if (k % 3 == 0) Bead(b, at + new V3(0f, 0.045f, 0f), new V3(0.018f, 0.014f, 0.018f), Surface.Glow, DreamBlue, 0f, 1f, 4, 7);
            }
            // The stone: wide at the foot, narrowing, with a rounded top. Flat front and back.
            float[] hs = { -0.02f, 0.08f, 0.3f, 0.6f, 0.82f, 0.94f, 1f }, rs = { 0.2f, 0.195f, 0.18f, 0.155f, 0.115f, 0.06f, 0.004f };
            const int segs = 18;
            b.BeginPiece();
            int first = b.Count;
            for (int r = 0; r < hs.Length; r++)
                for (int c = 0; c <= segs; c++)
                {
                    double a = 2 * Math.PI * (c % segs) / segs;
                    var o = new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                    b.Add(new V3(o.X * rs[r] + 0.03f * hs[r], hs[r] * sy, o.Z * rs[r] * 0.5f), new V3(o.X, 0.25f + (r >= 5 ? 1.5f : 0f), o.Z * 2f), White * (0.9f + 0.03f * r), Surface.Stone, c * 0.05f, hs[r] * sy, 0.05f);
                }
            for (int r = 0; r + 1 < hs.Length; r++)
                for (int c = 0; c < segs; c++)
                {
                    int p = first + r * (segs + 1) + c, q = p + segs + 1;
                    b.Tri(p, q, q + 1);
                    b.Tri(p, q + 1, p + 1);
                }
            // The line of light: a slow wave up the front, ending in a small spiral.
            V3 Line(float t)
            {
                float h = 0.12f + 0.56f * t, half = 0.5f * (0.2f - 0.09f * h);
                float x = 0.055f * (float)Math.Sin(t * 9.0) * (1f - 0.4f * t);
                float bulge = (float)Math.Sqrt(Math.Max(0.1, 1.0 - x * x / (4f * half * half)));
                return new V3(x + 0.03f * h, h * sy, -half * bulge - 0.002f);
            }
            for (int k = 0; k < 18; k++) Rod(b, Line(k / 18f), Line((k + 1) / 18f), 0.008f, Surface.Glow, DreamBlue, 0f, 5);
            var top = Line(1f);
            Bead(b, top + new V3(0f, 0.03f, 0.004f), new V3(0.026f, 0.026f, 0.012f), Surface.Glow, DreamBlue * 1.1f, 0f, 1.4f, 6, 10);
            return b.Build();
        }
    }
}
