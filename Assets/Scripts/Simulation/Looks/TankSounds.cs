using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Phase 8 part 9: where and how the tank's living sounds play, kept free of the engine so it
    /// can be tested. None of it changes the simulation; the game's sound player asks it what to do.
    ///
    /// * Drips: water falling somewhere real: a wall waterfall, a mister that is spraying, a pane of
    ///   glass streaming with condensation, or a soaked leaf.
    /// * Leaf rustle: a frog or cricket pushing through a plant or leaf litter.
    /// * A chorus that follows the warmth: like real frogs, a warm frog calls a little higher and
    ///   much more often; a cool one lower and slower.
    /// * The room through the glass: now and then a muffled sound from the room outside.
    ///
    /// Every sound is played only when something happens (no sound runs all the time), and all of
    /// them share the sound player's existing voices, so they never add to its limit.
    /// </summary>
    public static class TankSounds
    {
        /// <summary>The temperature the frog sounds were made for: here a call plays as it was made.</summary>
        public const float CallTemperature = 24f;

        /// <summary>
        /// How much higher (above 1) or lower a call sounds at this temperature. Real frogs' calls rise
        /// a few percent over ten degrees; here about 1.2% a degree, kept between 0.88 and 1.12.
        /// </summary>
        public static float ChorusPitch(float temperature) =>
            Math.Max(0.88f, Math.Min(1.12f, 1f + 0.012f * (temperature - CallTemperature)));

        /// <summary>
        /// How much more often (above 1) frogs call at this temperature. Call rate is the part that
        /// changes most in real frogs: about 6% a degree here, between half and 1.6 times as often.
        /// </summary>
        public static float ChorusTempo(float temperature) =>
            Math.Max(0.5f, Math.Min(MaxTempo, 1f + 0.06f * (temperature - CallTemperature)));

        /// <summary>The most <see cref="ChorusTempo"/> ever gives.</summary>
        public const float MaxTempo = 1.6f;

        /// <summary>Parts that rustle when pushed through: plants and leaf litter.</summary>
        public static bool IsLeafy(PartKind kind) => PlantLife.IsPlant(kind) || kind == PartKind.LeafLitter;

        /// <summary>The leafy part at a spot on the ground, or null.</summary>
        public static PlacedPart LeafyAt(World world, float x, float z)
        {
            foreach (var p in world.Parts.All)
                if (IsLeafy(p.Kind) && Parts.Contains(p, x, z, 0.05f)) return p;
            return null;
        }

        /// <summary>Moving at least this fast (metres a second) through leaves makes them rustle.</summary>
        public const float RustleSpeed = 0.15f;

        /// <summary>How loud (0 to 1) a rustle is for an animal of this size moving this fast; 0 for none.</summary>
        public static float RustleVolume(float speed, float size)
        {
            if (speed < RustleSpeed) return 0f;
            float pace = Math.Min(1f, (speed - RustleSpeed) / 1.5f);
            return Math.Min(1f, 0.25f + 0.45f * pace) * Math.Max(0.3f, Math.Min(1f, size * 3f));
        }

        /// <summary>Where water can drip from, for <see cref="FindDrip"/>.</summary>
        public enum DripSource : byte { None = 0, Waterfall = 1, Mister = 2, Glass = 3, Leaf = 4 }

        /// <summary>Wet leaves drip once the ground under them is at least this wet.</summary>
        public const float WetLeaf = 0.5f;

        /// <summary>
        /// Picks a place where water is falling right now: a wall waterfall, a mister that is spraying,
        /// glass running with drips, or a soaked leaf. <paramref name="pick"/> and
        /// <paramref name="along"/> (each 0 to 1, from the sound player's dice) choose between them
        /// and where along a streaming wall. Returns None (and the middle of the tank) if nothing drips.
        /// </summary>
        public static DripSource FindDrip(World world, float pick, float along, out float x, out float y, out float z)
        {
            x = y = z = 0f;
            int count = CountDrips(world);
            if (count == 0) return DripSource.None;
            int target = Math.Min(count - 1, (int)(Clamp01(pick) * count));
            float hx = world.HalfSizeX, hz = world.HalfSizeZ;

            foreach (var p in world.Parts.All)
            {
                if (p.Kind != PartKind.WallWaterfall && !(IsLeafy(p.Kind) && WetUnder(world, p.X, p.Z))) continue;
                if (target-- > 0) continue;
                x = p.X; z = p.Z;
                y = world.Terrain.HeightAt(x, z) + (p.Kind == PartKind.WallWaterfall ? 0.1f : 0.3f);
                return p.Kind == PartKind.WallWaterfall ? DripSource.Waterfall : DripSource.Leaf;
            }
            foreach (var d in world.Devices.All)
            {
                if (d.Kind != DeviceKind.Mister || !d.Active) continue;
                if (target-- > 0) continue;
                x = d.X + (along - 0.5f) * 1.2f; z = d.Z;
                x = Math.Max(-hx, Math.Min(hx, x));
                y = world.Terrain.HeightAt(x, z) + 0.05f;
                return DripSource.Mister;
            }
            var env = world.Environment;
            for (int wall = 0; wall < 4; wall++)
            {
                if (env == null || env.GlassFog[wall] < SurfaceWater.DripsFrom) continue;
                if (target-- > 0) continue;
                float t = (Clamp01(along) * 2f - 1f) * 0.9f;
                switch (wall)
                {
                    case SurfaceWater.Front: x = t * hx; z = -hz; break;
                    case SurfaceWater.Back: x = t * hx; z = hz; break;
                    case SurfaceWater.Left: x = -hx; z = t * hz; break;
                    default: x = hx; z = t * hz; break;
                }
                y = world.Terrain.HeightAt(Math.Max(-hx, Math.Min(hx, x)), Math.Max(-hz, Math.Min(hz, z))) + 0.05f;
                return DripSource.Glass;
            }
            return DripSource.None;
        }

        /// <summary>How many places are dripping right now (more places, more drips).</summary>
        public static int CountDrips(World world)
        {
            int n = 0;
            foreach (var p in world.Parts.All)
                if (p.Kind == PartKind.WallWaterfall || (IsLeafy(p.Kind) && WetUnder(world, p.X, p.Z))) n++;
            foreach (var d in world.Devices.All)
                if (d.Kind == DeviceKind.Mister && d.Active) n++;
            var env = world.Environment;
            if (env != null)
                for (int wall = 0; wall < 4; wall++)
                    if (env.GlassFog[wall] >= SurfaceWater.DripsFrom) n++;
            return n;
        }

        /// <summary>Seconds until the next drip: a dripping tank drips every second or two, faster the more places drip.</summary>
        public static float DripGap(int places) => places <= 0 ? 2f : Math.Max(0.35f, 2.4f / (float)Math.Sqrt(places));

        private static bool WetUnder(World world, float x, float z)
        {
            if (world.Environment == null) return false;
            return SurfaceWater.WetAt(world, x, z) >= WetLeaf;
        }

        /// <summary>
        /// Seconds until the next muffled sound from the room outside: rarer at night, when the house
        /// is quiet. <paramref name="roll"/> (0 to 1) spreads them out.
        /// </summary>
        public static float RoomGap(float night, float roll) => (40f + 80f * Clamp01(roll)) * (1f + 2f * Clamp01(night));

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
