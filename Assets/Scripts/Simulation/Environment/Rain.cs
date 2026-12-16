namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Rain in the tank (realistic behaviour part 2). There is no weather inside a terrarium, so the
    /// mister plays the part of rain: right under a spraying mister it is pouring, and afterwards the
    /// air stays damp for a while, which counts as the wet spell after a shower. Rain is worked out on
    /// the spot from the misters and the humidity field, so nothing new is saved.
    ///
    /// Field studies of frogs keep finding the same thing: rain and very humid nights bring them out.
    /// Males call much more (a "rain chorus"), frogs forage more, many species, including fire-bellied
    /// toads and Australian tree frogs, breed after rain, and tree frogs soak up water from wet leaves
    /// and condensation. House crickets, on the other hand, keep out of the spray.
    /// </summary>
    public static class Rain
    {
        /// <summary>Air this damp (%) starts to count as a wet spell...</summary>
        public const float DampFrom = 80f;
        /// <summary>...and this damp counts as full rain.</summary>
        public const float SoakedAt = 95f;
        /// <summary>Under a spraying mister, within this share of its reach, it is pouring.</summary>
        public const float SprayReach = 0.6f;
        /// <summary>How much rain cuts a frog's urge to rest in its resting hours (frogs come out in the rain).</summary>
        public const float Wakes = 0.8f;
        /// <summary>In the rain a frog hunts even when only a little hungry, this keen at full rain.</summary>
        public const float HuntScore = 0.35f;
        /// <summary>Breeding pairs form this many times more often (plus one) at full rain.</summary>
        public const float Breeding = 2f;
        /// <summary>Share of its in-water drinking speed a frog gets from wet surfaces at full rain (dew and droplets).</summary>
        public const float DewDrinking = 0.12f;
        /// <summary>Males call this many times more often (plus one) at full rain.</summary>
        public const float Chorus = 2f;

        /// <summary>
        /// 0 to 1: how much it is raining at a spot. 1 under a spraying mister; otherwise from how damp
        /// the air is, 0 below 80% humidity and 1 from 95%.
        /// </summary>
        public static float At(World world, float x, float z)
        {
            float r2 = DeviceStore.MisterRadius * SprayReach;
            r2 *= r2;
            foreach (var d in world.Devices.All)
            {
                if (d.Kind != DeviceKind.Mister || !d.Active) continue;
                float dx = d.X - x, dz = d.Z - z;
                if (dx * dx + dz * dz < r2) return 1f;
            }
            float h = world.Environment.HumidityAt(x, z);
            float r = (h - DampFrom) / (SoakedAt - DampFrom);
            return r < 0f ? 0f : (r > 1f ? 1f : r);
        }

        /// <summary>A spraying mister whose spray reaches this spot, or null.</summary>
        public static Device SprayOver(World world, float x, float z)
        {
            float r2 = DeviceStore.MisterRadius * SprayReach;
            r2 *= r2;
            foreach (var d in world.Devices.All)
            {
                if (d.Kind != DeviceKind.Mister || !d.Active) continue;
                float dx = d.X - x, dz = d.Z - z;
                if (dx * dx + dz * dz < r2) return d;
            }
            return null;
        }
    }
}
