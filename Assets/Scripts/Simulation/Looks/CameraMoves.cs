using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The sums behind the orbit camera's zoom. The camera looks at a target from some distance, along
    /// a forward direction. Kept free of Unity so they can be tested with plain .NET.
    /// </summary>
    public static class CameraMoves
    {
        /// <summary>
        /// Zooms by <paramref name="factor"/> (under 1 = closer) while the point (px, py, pz) stays under
        /// the mouse. First the target slides along the line of sight until it is as deep as that point
        /// (which moves nothing on screen), so zooming in always ends up right at the point, however far
        /// it was. Then the camera and its target both move towards or away from the point.
        /// The target never leaves the tank by zooming.
        /// </summary>
        public static void ZoomToward(ref float tx, ref float ty, ref float tz, ref float distance,
                                      float fx, float fy, float fz, float px, float py, float pz,
                                      float factor, float min, float max, float halfX, float halfZ, float top)
        {
            float cx = tx - fx * distance, cy = ty - fy * distance, cz = tz - fz * distance;
            float depth = Clamp((px - cx) * fx + (py - cy) * fy + (pz - cz) * fz, min, max);
            float next = Clamp(depth * factor, min, max);
            float k = next / depth;
            float ax = cx + fx * depth, ay = cy + fy * depth, az = cz + fz * depth;
            tx = Keep(px + (ax - px) * k, ax, -halfX, halfX);
            ty = Keep(py + (ay - py) * k, ay, 0f, top);
            tz = Keep(pz + (az - pz) * k, az, -halfZ, halfZ);
            distance = next;
        }

        /// <summary>How far back the camera stands to see the whole tank (18 for the standard one, as the game starts).</summary>
        public static float WholeTankDistance(float halfX) => Math.Max(18f, halfX * 1.8f);

        /// <summary>The same for a tank of any shape: a deep (round) or tall one needs a little more.</summary>
        public static float WholeTankDistance(float halfX, float halfZ, float glass) =>
            Math.Max(WholeTankDistance(halfX), halfZ * 2.4f) + Math.Max(0f, glass - TankLooks.GlassHeights[0]) * 1.6f;

        /// <summary>The height the camera looks at to see the whole tank: a little higher in a tall one.</summary>
        public static float WholeTankHeight(float glass) => 1f + 0.4f * Math.Max(0f, glass - TankLooks.GlassHeights[0]);

        /// <summary>Keeps a value between two limits, but never pulls it back from where it already was.</summary>
        private static float Keep(float v, float was, float lo, float hi) => Clamp(v, Math.Min(lo, was), Math.Max(hi, was));

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
    }

    /// <summary>Spots a double-click: two presses close together in time and on the screen.</summary>
    public sealed class DoubleClick
    {
        public const float Seconds = 0.35f;
        private bool _waiting;
        private float _time, _x, _y;

        /// <summary>True if a press here and now would be the second half of a double-click.</summary>
        public bool WouldComplete(float time, float x, float y, float reach) =>
            _waiting && time - _time <= Seconds && Math.Abs(x - _x) <= reach && Math.Abs(y - _y) <= reach;

        /// <summary>Records a press. Returns true if it completes a double-click (the next press then starts afresh).</summary>
        public bool Press(float time, float x, float y, float reach)
        {
            bool done = WouldComplete(time, x, y, reach);
            _waiting = !done;
            _time = time; _x = x; _y = y;
            return done;
        }

        public void Forget() => _waiting = false;
    }
}
