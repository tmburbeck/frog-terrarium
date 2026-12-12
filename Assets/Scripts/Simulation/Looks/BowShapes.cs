using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The curve of a bowfront tank's front glass (buildable backdrop part 5). The glass bows out in
    /// front of the flat front line, most in the middle and not at all at the corners, like a real
    /// bowfront aquarium. Looks only: the frogs' ground is still the rectangle inside, and the space
    /// in front of it is drawn as a strip of sand and pebbles.
    /// </summary>
    public static class BowShapes
    {
        /// <summary>How far a gentle and a deep bow reach out, as a share of the tank's half length.</summary>
        public const float GentleShare = 0.1f, DeepShare = 0.18f;
        /// <summary>The most a gentle and a deep bow reach out (units), so the glass stays on the table top.</summary>
        public const float GentleMax = 1.8f, DeepMax = 3.1f;
        /// <summary>How many straight pieces the curved glass and frame are drawn with.</summary>
        public const int Segments = 32;

        /// <summary>How far the middle of the front glass sits in front of the flat front line (0 for a flat front).</summary>
        public static float Depth(float halfX, int bow)
        {
            if (bow <= 0 || halfX <= 0f) return 0f;
            return bow == 1 ? Math.Min(halfX * GentleShare, GentleMax) : Math.Min(halfX * DeepShare, DeepMax);
        }

        /// <summary>
        /// How far the glass at <paramref name="x"/> sits in front of the flat front line: the whole
        /// <paramref name="depth"/> in the middle, falling smoothly to 0 at the corners (x = ±halfX).
        /// </summary>
        public static float Offset(float x, float halfX, float depth)
        {
            if (depth <= 0f || halfX <= 0f) return 0f;
            float k = x / halfX;
            return k <= -1f || k >= 1f ? 0f : depth * (1f - k * k);
        }

        /// <summary>
        /// Which way the glass at <paramref name="x"/> faces, outwards (x, z; z is negative towards the
        /// front), as a unit vector. Straight forward (0, -1) for a flat front.
        /// </summary>
        public static void Outward(float x, float halfX, float depth, out float nx, out float nz)
        {
            // The glass runs along z = -(front + Offset(x)); its slope dz/dx is 2 depth x / halfX².
            float slope = depth > 0f && halfX > 0f && Math.Abs(x) < halfX ? 2f * depth * x / (halfX * halfX) : 0f;
            float len = (float)Math.Sqrt(1f + slope * slope);
            nx = slope / len;
            nz = -1f / len;
        }

        /// <summary>The x of point <paramref name="i"/> of <see cref="Segments"/> + 1 along the front, from -halfX to +halfX.</summary>
        public static float PointX(int i, float halfX) => -halfX + 2f * halfX * i / Segments;
    }
}
