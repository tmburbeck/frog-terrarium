using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The maths behind smooth movement on screen. The simulation moves everyone 30 times a
    /// second; the screen draws 60 or more times a second. Without help, frogs and crickets would
    /// stand still for a frame or two and then jump. These helpers let the game:
    ///
    /// - draw each agent part way between where it was one step ago and where it is now
    ///   ("interpolation"), unless it jumped far (a teleporter), when it is simply drawn where it is;
    /// - turn an animal smoothly towards the way it is going, and keep it facing that way when it stops;
    /// - make a hop travel through the air: the frog covers most of the ground while airborne and
    ///   only shuffles a little while it crouches, instead of gliding along at a steady speed.
    ///
    /// Drawing only: nothing here changes the simulation or the save file.
    /// </summary>
    public static class SmoothMotion
    {
        /// <summary>An agent that moved further than this in one step jumped (a teleporter, a ride ending): no sliding.</summary>
        public const float SnapDistance = 0.5f;

        /// <summary>Share of a hop's distance covered while airborne; the rest is a little slide while landing.</summary>
        public const float AirTravel = 0.85f;

        /// <summary>
        /// Where to draw agent i, <paramref name="alpha"/> (0 to 1) of the way from its position one
        /// movement step ago to its position now.
        /// </summary>
        public static void Smoothed(AgentStore a, int i, float alpha, out float x, out float y, out float z)
        {
            x = a.PosX[i]; y = a.PosY[i]; z = a.PosZ[i];
            float dx = x - a.PrevX[i], dy = y - a.PrevY[i], dz = z - a.PrevZ[i];
            if (dx * dx + dy * dy + dz * dz > SnapDistance * SnapDistance) return;
            float back = 1f - Clamp01(alpha);
            x -= dx * back; y -= dy * back; z -= dz * back;
        }

        /// <summary>The compass heading of a direction on the ground, in degrees (0 = +Z, 90 = +X), as Unity's yaw.</summary>
        public static float Heading(float dirX, float dirZ) => (float)(Math.Atan2(dirX, dirZ) * (180.0 / Math.PI));

        /// <summary>The shortest turn from one heading to another, -180 to 180 degrees.</summary>
        public static float TurnBetween(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            else if (d < -180f) d += 360f;
            return d;
        }

        /// <summary>
        /// Turns a heading towards a target heading the short way round, quickly at first and then
        /// easing in; it never overshoots. <paramref name="rate"/> is how brisk the turn is (about
        /// 10 turns most of the way in a quarter of a second).
        /// </summary>
        public static float TurnToward(float heading, float target, float dt, float rate)
        {
            float k = 1f - (float)Math.Exp(-rate * Math.Max(0f, dt));
            float h = heading + TurnBetween(heading, target) * k;
            h %= 360f;
            return h < 0f ? h + 360f : h;
        }

        /// <summary>Moves a number towards a target, easing in like <see cref="TurnToward"/>.</summary>
        public static float Ease(float value, float target, float dt, float rate) =>
            value + (target - value) * (1f - (float)Math.Exp(-rate * Math.Max(0f, dt)));

        /// <summary>
        /// How much of a hop's distance the frog has covered at this point in the hop (0 to 1):
        /// a steady flight while airborne (<see cref="FrogMoves.AirShare"/>), then a short slide
        /// as it lands and settles. Phase 0 and 1 are both the crouch between hops.
        /// </summary>
        public static float HopTravel(float phase)
        {
            phase = Wrap(phase);
            const float air = FrogMoves.AirShare;
            if (phase < air) return AirTravel * phase / air;
            float t = (phase - air) / (1f - air);
            float ease = 1f - (1f - t) * (1f - t);
            return AirTravel + (1f - AirTravel) * ease;
        }

        /// <summary>
        /// How far ahead of its simulated position a hopping frog is drawn, as a share of one hop.
        /// The simulation moves the frog at a steady speed; on screen it surges ahead in the air and
        /// waits during the crouch, so the two match at the start and end of every hop.
        /// </summary>
        public static float HopLead(float phase) => HopTravel(phase) - Wrap(phase);

        private static float Wrap(float phase)
        {
            phase %= 1f;
            return phase < 0f ? phase + 1f : phase;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
