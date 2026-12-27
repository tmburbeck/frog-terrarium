using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// How a frog's body is held at one moment: how far its back legs are stretched (0 folded up
    /// sitting, 1 straight out behind), how far the front legs reach, how high it is off the ground
    /// and how its body tips. The game turns this into leg bones every frame.
    /// </summary>
    public struct FrogPose
    {
        /// <summary>0 = back legs folded under the body (sitting), 1 = stretched out straight behind.</summary>
        public float Stretch;
        /// <summary>0 = front legs propping the body up, 1 = reaching forward to land.</summary>
        public float Reach;
        /// <summary>Height above the ground, in frog lengths.</summary>
        public float Lift;
        /// <summary>Nose up (negative) or down (positive), in degrees.</summary>
        public float Pitch;
        /// <summary>Legs kicking out to the sides (swimming) rather than straight back.</summary>
        public float Splay;
        /// <summary>How flat the body is pressed down (sleeping), 0 = normal.</summary>
        public float Squash;
        /// <summary>Rolled over sideways, in degrees (180 = flat on its back).</summary>
        public float Roll;
        /// <summary>How far the body is blown up with air, 0 = normal.</summary>
        public float Puff;
    }

    /// <summary>
    /// The frog's moves, as numbers that are easy to test: a hop, a swimming kick, breathing,
    /// blinking and a calling throat. Everything is a smooth function of a phase from 0 to 1, so
    /// a frog never snaps from one pose to another.
    /// </summary>
    public static class FrogMoves
    {
        /// <summary>Part of a hop spent in the air; the rest is the crouch before the next one.</summary>
        public const float AirShare = 0.65f;
        /// <summary>How high a hop goes, in body lengths.</summary>
        public const float HopHeight = 0.55f;
        /// <summary>How far one hop carries a frog, in body lengths (long legs go further).</summary>
        public const float HopLength = 2.6f;

        /// <summary>The sitting pose: legs folded, front legs propping the head up a little.</summary>
        public static FrogPose Sitting => new FrogPose { Pitch = SittingPitch };
        private const float SittingPitch = -17f, LandingPitch = 9f;

        /// <summary>
        /// One hop: push off with the back legs, fly with them stretched behind and front legs
        /// reaching, land nose down, fold back up. Phase 0 and 1 are both the sitting pose.
        /// </summary>
        public static FrogPose Hop(float phase)
        {
            phase = Wrap(phase);
            var p = Sitting;
            if (phase < AirShare)
            {
                float t = phase / AirShare;                       // 0..1 through the air
                p.Lift = HopHeight * (float)Math.Sin(Math.PI * t);
                p.Stretch = Rise(t, 0f, 0.25f) * (1f - Rise(t, 0.7f, 1f));
                p.Reach = Rise(t, 0.35f, 0.85f) * (1f - Rise(t, 0.92f, 1f) * 0.5f);
                p.Pitch = t < 0.1f ? Lerp(SittingPitch, -28f, Rise(t, 0f, 0.1f)) : Lerp(-28f, LandingPitch, Rise(t, 0.1f, 0.95f));
            }
            else
            {
                float t = (phase - AirShare) / (1f - AirShare);    // 0..1 settling back down
                p.Reach = 0.5f * (1f - Rise(t, 0f, 0.6f));
                p.Pitch = Lerp(LandingPitch, SittingPitch, Rise(t, 0f, 0.7f));
            }
            return p;
        }

        /// <summary>
        /// Swimming: a frog kick. The back legs fold out to the sides and shove straight back, the
        /// front legs stay tucked. Phase 0 and 1 are the glide with legs together behind.
        /// </summary>
        public static FrogPose Swim(float phase)
        {
            phase = Wrap(phase);
            var p = new FrogPose { Pitch = -4f, Reach = 0.15f };
            // Draw the legs up and out (0 to 0.55), then kick back hard (0.55 to 0.75), then glide.
            float draw = Rise(phase, 0f, 0.55f) * (1f - Rise(phase, 0.55f, 0.75f));
            p.Stretch = 1f - draw;
            p.Splay = draw;
            return p;
        }

        /// <summary>Asleep: legs tucked, body pressed flat, nose down a little.</summary>
        public static FrogPose Sleeping => new FrogPose { Pitch = 4f, Squash = 0.3f };

        /// <summary>Frozen with fright: pressed low and quite still, legs tucked in ready to jump.</summary>
        public static FrogPose Frozen => new FrogPose { Pitch = 2f, Squash = 0.18f };

        /// <summary>
        /// The "unken reflex" of fire-bellied and yellow-bellied toads: back hollowed, head and rear
        /// raised and legs lifted and turned out, so the bright warning colours underneath show.
        /// </summary>
        public static FrogPose Unken => new FrogPose { Pitch = -28f, Reach = 0.85f, Stretch = 0.45f, Splay = 0.7f, Lift = 0.05f, Squash = 0.1f };

        /// <summary>Playing dead, like mossy frogs: rolled over on its back with its legs folded in.</summary>
        public static FrogPose PlayingDead => new FrogPose { Roll = 165f };

        /// <summary>A horned frog standing its ground: up on its legs and blown up like a balloon.</summary>
        public static FrogPose PuffedUp => new FrogPose { Pitch = -6f, Lift = 0.04f, Puff = 0.22f };

        // ------------------------------------------------------------------ on two legs

        /// <summary>How far an upright frog's body is tipped back, in degrees (nose up).</summary>
        public const float UprightPitch = -52f;
        /// <summary>How far one pair of steps carries an upright frog, in body lengths.</summary>
        public const float StrideLength = 1.1f;
        /// <summary>The length of its thigh and of its shin, in body lengths (long legs are longer).</summary>
        public const float LegBone = 0.42f;

        /// <summary>
        /// Whether a frog that walks upright is doing it now: on land, grown, and in no hurry. To hunt,
        /// hide, flee or sleep it drops down on all fours like any other frog.
        /// </summary>
        public static bool StandsUp(World w, int i)
        {
            var a = w.Agents;
            if (!Mutations.Shows(a.Genes[i].Visible, Mutation.Upright) || a.Stage[i] < LifeStage.Juvenile || a.RidePart[i] != 0) return false;
            switch (a.Goal[i])
            {
                case Goal.Idle: case Goal.Wander: case Goal.SeekComfort: case Goal.Socialise: case Goal.Play: case Goal.Disperse: break;
                default: return false;
            }
            return MovementSystem.WaterDepth(w, a.PosX[i], a.PosZ[i]) < 0.02f;
        }

        /// <summary>
        /// One back leg of an upright frog, as directions with +Y straight up and +Z the way it walks (for
        /// the right leg; the left one is mirrored). <paramref name="walk"/> is 0 standing still, 1 walking.
        /// </summary>
        public static void UprightLeg(float phase, int side, float walk, out V3 thigh, out V3 shin, out V3 foot)
        {
            double at = 2.0 * Math.PI * (phase + (side > 0 ? 0f : 0.5f));
            float swing = 0.45f * walk * (float)Math.Sin(at);                       // forward and back
            float lift = 0.5f * walk * Math.Max(0f, (float)Math.Cos(at));           // the knee bends while the leg comes forward
            thigh = Tip(new V3(0.35f, -0.66f, 0.62f), -swing - 0.4f * lift).Normalised;
            shin = Tip(new V3(-0.08f, -0.86f, -0.45f), -0.7f * swing + lift).Normalised;
            foot = Tip(new V3(0.28f, -0.04f, 0.95f), 0.6f * lift).Normalised;
        }

        /// <summary>One arm of an upright frog, the same way: hanging and swinging against the legs, or folded behind its back.</summary>
        public static void UprightArm(float phase, int side, float walk, bool behind, out V3 upper, out V3 lower)
        {
            if (behind)
            {
                upper = new V3(0.42f, -0.72f, -0.5f).Normalised;
                lower = new V3(-0.75f, -0.35f, -0.55f).Normalised;
                return;
            }
            float swing = -0.5f * walk * (float)Math.Sin(2.0 * Math.PI * (phase + (side > 0 ? 0f : 0.5f)));
            upper = Tip(new V3(0.4f, -0.9f, 0.1f), -swing).Normalised;
            lower = Tip(new V3(0.12f, -0.75f, 0.6f), -swing).Normalised;
        }

        /// <summary>How high the hips of an upright frog are so that the lower of its two feet is on the ground, in body lengths.</summary>
        public static float UprightHips(float phase, float walk, float legScale)
        {
            float most = 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                UprightLeg(phase, side, walk, out var thigh, out var shin, out _);
                most = Math.Max(most, -(thigh.Y + shin.Y) * LegBone * legScale);
            }
            return most + 0.03f;
        }

        /// <summary>Turns a direction about the side-to-side axis, in radians (positive brings something that hangs down backwards).</summary>
        private static V3 Tip(V3 v, float angle)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            return new V3(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c);
        }

        /// <summary>Breathing: the body swells by about 2% and back, a bit under once a second.</summary>
        public static float Breath(float seconds, int id) => 1f + 0.02f * (float)Math.Sin(seconds * 5.2f + id * 1.7f);

        /// <summary>How long one "look at you" window lasts, in seconds.</summary>
        public const float LookWindow = 6f;

        /// <summary>
        /// Alternative reality: a sparked frog sitting still now and then turns to look straight back at
        /// the player. True in about one window in five, at each frog's own times.
        /// </summary>
        public static bool LooksAtYou(float seconds, int id)
        {
            long window = (long)Math.Floor((seconds + id * 1.37f) / LookWindow);
            uint h = (uint)id * 2654435761u ^ (uint)window * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return h % 5u == 0u;
        }

        /// <summary>How open the eyes are (1 open, 0 shut). Each frog blinks every few seconds, at its own times.</summary>
        public static float EyesOpen(float seconds, int id)
        {
            float period = 3.5f + (id % 7) * 0.45f;
            float t = (seconds + id * 2.39f) % period;
            const float blink = 0.16f;
            if (t > blink) return 1f;
            return Math.Abs(t / blink * 2f - 1f); // shut in the middle of the blink
        }

        /// <summary>
        /// The throat sac while calling, from 0 (flat) to 1 (full): it swells for each pulse of the
        /// call. <paramref name="callTime"/> is seconds since the call began; outside a call it is flat.
        /// </summary>
        public static float Throat(float callTime, float callLength, float pulsesPerSecond)
        {
            if (callTime < 0f || callTime > callLength) return 0f;
            float s = (float)Math.Sin(Math.PI * Math.Min(1f, callTime * pulsesPerSecond % 1f));
            float fade = Math.Min(1f, Math.Min(callTime, callLength - callTime) * 12f);
            return s * fade;
        }

        /// <summary>The tadpole's tail swish for a piece along the tail (0 at the body, 1 at the tip), in degrees.</summary>
        public static float TailSwish(float seconds, int id, float piece, float speed)
        {
            float beat = 7f + 6f * Math.Min(1f, speed * 4f);
            float wave = (float)Math.Sin(seconds * beat - piece * 2.2f + id);
            return wave * (12f + 22f * piece) * (0.4f + 0.6f * Math.Min(1f, speed * 4f));
        }

        private static float Wrap(float phase)
        {
            phase %= 1f;
            return phase < 0f ? phase + 1f : phase;
        }

        private static float Rise(float t, float from, float to)
        {
            float k = (t - from) / (to - from);
            k = k < 0f ? 0f : k > 1f ? 1f : k;
            return k * k * (3f - 2f * k);
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
