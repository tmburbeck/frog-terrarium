using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The realistic pictures for the back wall: a sunken ship, a city at dusk and outer space. Each is a
    /// 48 by 5 unit picture whose left edge meets its right edge, painted by tools/BackWallPainter and
    /// kept in Resources/FrogTerrarium/Walls. The painter also knows how far away everything in the
    /// picture is; that is kept here, in small, so the panel can be raised where things are near.
    /// </summary>
    public static partial class BackWallPictures
    {
        /// <summary>The size of a picture, in tank units.</summary>
        public const float Width = 48f, Height = 5f;
        /// <summary>The line in the picture that stays put when the wall is lower than the picture (about where the soil ends).</summary>
        public const float Ground = 0.9f;
        /// <summary>The smallest a low wall shrinks its picture; lower still, and the top is cut off.</summary>
        public const float SmallestScale = 0.6f;
        private const int Cols = 240, Rows = 25;

        private static readonly byte[][] _near = new byte[3][];

        /// <summary>The picture's file in Resources, or null for the other kinds of back wall.</summary>
        public static string Resource(int kind)
        {
            switch (kind)
            {
                case BackWallShapes.SunkenShip: return "FrogTerrarium/Walls/SunkenShip";
                case BackWallShapes.CitySkyline: return "FrogTerrarium/Walls/CitySkyline";
                case BackWallShapes.OuterSpace: return "FrogTerrarium/Walls/OuterSpace";
                default: return null;
            }
        }

        /// <summary>How much a picture shines by itself, so it can still be seen at night.</summary>
        public static float Light(int kind) => kind == BackWallShapes.SunkenShip ? 0.18f : kind == BackWallShapes.CitySkyline ? 0.24f : 0.26f;

        /// <summary>
        /// Which part of the picture (u and v, 0 to 1 across and up it) is at a point of a panel.
        /// The middle of a one-piece wall shows the middle of the picture; the sections of a split wall
        /// (<paramref name="variant"/> 1 to 4) carry the picture on from one to the next, and the
        /// side walls (7 and 8) show other parts of it.
        /// </summary>
        public static void Place(float x, float y, float width, float height, int variant, out float u, out float v)
        {
            float scale = Math.Max(SmallestScale, (height - Ground) / (Height - Ground));
            float middle = variant == 7 ? -15f : variant == 8 ? 15f : variant > 0 ? (variant - 2) * width / scale : 0f;
            u = 0.5f + (x / scale + middle) / Width;
            v = Math.Max(0f, Math.Min(1f, (Ground + (y - Ground) / scale) / Height));
        }

        /// <summary>How near the thing in the picture is at u, v: 0 the sky, almost 1 right in front.</summary>
        public static float Near(int kind, float u, float v)
        {
            int k = kind - BackWallShapes.SunkenShip;
            if (k < 0 || k >= _near.Length) return 0f;
            var map = _near[k] ?? (_near[k] = Convert.FromBase64String(k == 0 ? SunkenShipNear : k == 1 ? CitySkylineNear : OuterSpaceNear));
            float gx = (u - (float)Math.Floor(u)) * Cols - 0.5f, gy = Math.Max(0f, Math.Min(Rows - 1, v * Rows - 0.5f));
            int j = (int)Math.Floor(gx), i = Math.Min(Rows - 2, (int)gy);
            float fx = gx - j, fy = gy - i;
            int j0 = (j + Cols) % Cols, j1 = (j + 1) % Cols;
            float low = map[i * Cols + j0] * (1f - fx) + map[i * Cols + j1] * fx;
            float high = map[(i + 1) * Cols + j0] * (1f - fx) + map[(i + 1) * Cols + j1] * fx;
            return (low * (1f - fy) + high * fy) / 255f * 0.94f; // (never quite touching the glass)
        }
    }
}
