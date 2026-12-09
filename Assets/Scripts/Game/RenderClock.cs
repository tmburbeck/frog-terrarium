using FrogTerrarium.Simulation;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Where the screen is between two movement steps of the simulation (which moves everyone 30
    /// times a second). The simulation runner sets it each frame, right after advancing; everything
    /// that draws agents reads it so frogs, crickets, rides, bands and games all move smoothly and
    /// stay in step with each other. See <see cref="SmoothMotion"/>.
    /// </summary>
    public static class RenderClock
    {
        /// <summary>0 just after a movement step, nearly 1 just before the next one.</summary>
        public static float Alpha { get; private set; } = 1f;

        /// <summary>Simulated seconds since the last movement step (0 to 1/30).</summary>
        public static float SinceStep => Alpha / MovementSystem.Rate;

        public static void Set(float alpha) => Alpha = alpha < 0f ? 0f : alpha > 1f ? 1f : alpha;

        /// <summary>Where to draw agent i this frame (see <see cref="SmoothMotion.Smoothed"/>).</summary>
        public static UnityEngine.Vector3 PositionOf(AgentStore a, int i)
        {
            SmoothMotion.Smoothed(a, i, Alpha, out float x, out float y, out float z);
            return new UnityEngine.Vector3(x, y, z);
        }
    }
}
