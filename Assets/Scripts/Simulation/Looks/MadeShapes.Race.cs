namespace FrogTerrarium.Simulation
{
    /// <summary>The frog derby's race flag.</summary>
    public static partial class MadeShapes
    {
        /// <summary>A pole on a small round foot, with a banner in the player's colour over a strip of black and white squares.</summary>
        public static MeshData RaceFlag(float sx, float sy)
        {
            var b = new ShapeBuilder();
            float pole = 0.012f, wide = 0.26f, tall = 0.15f, square = wide / 6f;
            Disc(b, new V3(0f, -0.02f, 0f), sx * 0.5f, 0.045f, Surface.Metal, DarkSteel, 0f);
            Rod(b, new V3(0f, 0f, 0f), new V3(0f, sy - 0.02f, 0f), pole, Surface.Metal, Steel, 0f);
            Bead(b, new V3(0f, sy - 0.015f, 0f), new V3(0.022f, 0.022f, 0.022f), Surface.Metal, White, 1f, 0f);
            b.Box(new V3(pole + wide * 0.5f, sy - 0.05f - tall * 0.5f, 0f), new V3(wide, tall, 0.012f), Surface.Plastic, White, 1f, 1, 0f);
            for (int row = 0; row < 2; row++)
                for (int k = 0; k < 6; k++)
                    b.Box(new V3(pole + (k + 0.5f) * square, sy - 0.05f - tall - (row + 0.5f) * square, 0f), new V3(square, square, 0.012f), Surface.Plastic,
                        (k + row) % 2 == 0 ? White : DarkSteel, 0f, 1, 0f);
            return b.Build();
        }
    }
}
