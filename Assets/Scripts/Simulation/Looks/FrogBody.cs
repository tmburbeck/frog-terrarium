using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Phase 8 part 6: the maths behind livelier frog bodies, kept free of the engine so it can be
    /// tested. None of it changes the simulation; the frog renderer uses it to draw.
    ///
    /// * Feet that plant: a sitting frog tilts to match the slope under it, and each front foot
    ///   reaches down (or folds up) to touch the ground or the part it sits on (two-bone IK).
    /// * A springy tongue: it shoots out past its target, wobbles, sticks and reels back in,
    ///   drawn as a short chain of points that sags a little.
    /// * Squish: a frog that bumps into the glass, or lands from a hop, squashes and springs back.
    /// * Wet skin: frogs look glossy and a touch darker when wet (swimming, misted, humid air) and
    ///   slowly dry duller and paler in dry air or when thirsty.
    /// </summary>
    public static class FrogBody
    {
        // ------------------------------------------------------------------ feet

        /// <summary>The steepest slope a sitting frog leans to match, in degrees.</summary>
        public const float MaxTilt = 25f;

        /// <summary>
        /// How far to tip a sitting frog to lie along the ground: pitch (nose down positive, as
        /// FrogPose.Pitch) and roll (left side down positive), from ground heights a span apart.
        /// </summary>
        public static void GroundTilt(float front, float back, float left, float right, float span, out float pitch, out float roll)
        {
            span = Math.Max(1e-4f, span);
            pitch = Clamp(Deg((float)Math.Atan2(back - front, span)), -MaxTilt, MaxTilt);
            roll = Clamp(Deg((float)Math.Atan2(right - left, span)), -MaxTilt, MaxTilt);
        }

        /// <summary>
        /// Two-bone reach (a leg from shoulder to elbow to wrist): puts the end as close to the target
        /// as the bones allow, bending the joint towards the hint direction. Returns true if it reached.
        /// </summary>
        public static bool TwoBone(V3 start, V3 target, float upper, float lower, V3 bendHint, out V3 joint, out V3 end)
        {
            var toTarget = target - start;
            float dist = toTarget.Length;
            var dir = toTarget.Normalised;
            float reach = upper + lower;
            bool reached = dist <= reach && dist >= Math.Abs(upper - lower);
            dist = Clamp(dist, Math.Abs(upper - lower) + 1e-4f, reach - 1e-4f);
            // The joint sits where two circles meet (law of cosines).
            float along = (upper * upper - lower * lower + dist * dist) / (2f * dist);
            float up = (float)Math.Sqrt(Math.Max(0f, upper * upper - along * along));
            // The bend direction: the hint with the part along the leg taken out.
            var bend = bendHint - dir * V3.Dot(bendHint, dir);
            if (bend.Length < 1e-5f) bend = V3.Cross(dir, new V3(1f, 0f, 0f));
            bend = bend.Normalised;
            joint = start + dir * along + bend * up;
            end = start + dir * dist;
            return reached;
        }

        // ------------------------------------------------------------------ tongue

        /// <summary>How long a strike lasts, out and back, in seconds.</summary>
        public const float TongueSeconds = 0.28f;
        /// <summary>How many points the tongue is drawn with.</summary>
        public const int TonguePoints = 7;

        /// <summary>
        /// How far out the tongue is, as a share of the distance to its target: it overshoots a
        /// little (about 1.1), wobbles while it sticks, then reels back to 0.
        /// </summary>
        public static float TongueOut(float since)
        {
            if (since <= 0f || since >= TongueSeconds) return 0f;
            float shoot = 0.09f, hold = 0.06f;
            if (since < shoot)
            {
                // A spring released towards 1: overshoots and rings.
                float u = since / shoot;
                return 1f - (float)(Math.Exp(-3.2f * u) * Math.Cos(4.4f * u));
            }
            if (since < shoot + hold)
            {
                float u = (since - shoot) / hold;
                return 1f + 0.06f * (float)(Math.Exp(-3f * u) * Math.Sin(12f * u));
            }
            // Reeling in, quick at first, easing at the end.
            float r = (since - shoot - hold) / (TongueSeconds - shoot - hold);
            return (1f - r) * (1f - r);
        }

        /// <summary>
        /// The tongue's points from the mouth to its tip (which is out share of the way to the target),
        /// sagging under its own weight in the middle and wobbling a little side to side.
        /// </summary>
        public static void Tongue(V3 mouth, V3 target, float share, float wobble, V3[] into)
        {
            int n = into.Length;
            var tip = mouth + (target - mouth) * share;
            float len = (tip - mouth).Length;
            var dir = (tip - mouth).Normalised;
            var side = V3.Cross(dir, new V3(0f, 1f, 0f)).Normalised;
            for (int k = 0; k < n; k++)
            {
                float t = n == 1 ? 1f : k / (float)(n - 1);
                float bow = 4f * t * (1f - t);
                into[k] = mouth + (tip - mouth) * t + new V3(0f, -0.12f * len * bow, 0f) + side * (wobble * 0.08f * len * bow);
            }
        }

        // ------------------------------------------------------------------ squish

        /// <summary>
        /// One step of a squish spring: amount 0 is round, 1 fully squashed. A bump sets the speed;
        /// it squashes in, then springs back with a little wobble, settling in about half a second.
        /// </summary>
        public static void SquishStep(ref float amount, ref float speed, float dt)
        {
            const float stiffness = 260f, damping = 14f;
            if (dt <= 0f) return;
            dt = Math.Min(dt, 0.05f);
            speed += (-stiffness * amount - damping * speed) * dt;
            amount += speed * dt;
            amount = Clamp(amount, -0.35f, 0.6f);
            if (Math.Abs(amount) < 1e-3f && Math.Abs(speed) < 1e-2f) { amount = 0f; speed = 0f; }
        }

        /// <summary>
        /// True if a frog at x, z moving at vx, vz is pressing into a glass wall of a box tank, with the
        /// wall's outward direction and how hard it pushes (its speed into the wall).
        /// </summary>
        public static bool AgainstGlass(float halfX, float halfZ, float x, float z, float vx, float vz, float size,
                                        out float nx, out float nz, out float push, bool round = false)
        {
            nx = nz = push = 0f;
            float near = size * 0.7f;
            if (round)
            {
                float r = (float)Math.Sqrt(x * x + z * z);
                if (r < 1e-3f || r <= halfX - near) return false;
                nx = x / r; nz = z / r;
                push = Math.Max(0f, vx * nx + vz * nz);
                return push > 0.02f;
            }
            if (x > halfX - near && vx > 0f) { nx = 1f; push = vx; }
            else if (x < -halfX + near && vx < 0f) { nx = -1f; push = -vx; }
            if (z > halfZ - near && vz > push) { nx = 0f; nz = 1f; push = vz; }
            else if (z < -halfZ + near && -vz > push) { nx = 0f; nz = -1f; push = -vz; }
            return push > 0.02f;
        }

        // ------------------------------------------------------------------ wet skin

        /// <summary>
        /// How wet a frog's skin should be, 0 dry to 1 dripping: in water or rain it is soaked; otherwise
        /// damp air keeps it moist and a thirsty frog dries out.
        /// </summary>
        public static float WetTarget(float humidity, float rain, float groundWet, float thirst, bool inWater)
        {
            if (inWater) return 1f;
            float air = Clamp01((humidity - 40f) / 50f);
            float wet = Math.Max(Clamp01(rain * 1.2f), Clamp01(groundWet * 2f));
            float moist = 0.2f + 0.65f * air;
            return Clamp01(Math.Max(wet, moist) * (1f - 0.6f * Clamp01(thirst)));
        }

        /// <summary>Moves skin wetness toward its target: soaking in fast (2 s), drying slowly (a minute).</summary>
        public static float EaseWet(float now, float target, float dt)
        {
            float rate = target > now ? 1f / 2f : 1f / 60f;
            float step = rate * Math.Max(0f, dt);
            return target > now ? Math.Min(target, now + step) : Math.Max(target, now - step);
        }

        /// <summary>Wet skin is glossier and a touch darker; dry skin is dull and a little paler.</summary>
        public static void ApplyWet(ref SkinLook look, float wet)
        {
            wet = Clamp01(wet);
            look.Gloss = Clamp01(look.Gloss * (0.45f + 0.8f * wet));
            float dark = 1f - 0.08f * wet;
            float pale = 0.1f * (1f - wet);
            var grey = new Rgb(0.62f, 0.6f, 0.55f);
            look.Back = Rgb.Lerp(look.Back.Times(dark), grey, pale);
            look.Belly = Rgb.Lerp(look.Belly, grey, pale * 0.5f);
        }

        private static float Deg(float radians) => radians * (180f / (float)Math.PI);
        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
