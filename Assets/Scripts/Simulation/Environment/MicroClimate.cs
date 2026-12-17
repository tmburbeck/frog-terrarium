using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>Where in the tank a small animal sits, for <see cref="MicroClimate"/>.</summary>
    public enum MicroZone : byte
    {
        /// <summary>On open ground: the air of the tank grid as it is.</summary>
        Open,
        /// <summary>On the ground under a plant, log or hide: cooler and damper.</summary>
        Shaded,
        /// <summary>Up on a perch (a branch, log or plant top), out in the warm air under the lights: warmer and drier.</summary>
        PerchTop,
    }

    /// <summary>
    /// Phase 8 part 1: small-scale climate. The tank's temperature and humidity grid
    /// (<see cref="EnvironmentField"/>, 0.5 m cells) is the "big" weather. Real terrariums also have
    /// small pockets inside each cell, and frogs use them to keep their body at a good temperature:
    /// <list type="bullet">
    /// <item>The top of a branch is up in the warm air that rises toward the lid, and in the light of the
    /// tank lamps by day, so it is warmer, and therefore drier, than the ground.</item>
    /// <item>The ground under a fern or log is shaded and sits on damp soil and leaf litter, so it is cooler
    /// and damper than open ground.</item>
    /// <item>A heater radiates: a spot close to it and out in the open is warmer than the air around it.</item>
    /// </list>
    /// Humidity follows the warmth the way real air does: the same water in warmer air is a lower
    /// relative humidity (worked out with the same Tetens formula as <see cref="Physiology"/>).
    ///
    /// It is worked out on the spot when an animal needs it, never stored, so it needs no save change.
    /// No randomness. Open ground at ground level is exactly the tank grid, so older tanks behave the
    /// same until frogs find the warm and cool pockets.
    /// </summary>
    public static class MicroClimate
    {
        /// <summary>°C warmer up on a perch: warm air rises toward the lid.</summary>
        public const float WarmAirRise = 1f;
        /// <summary>°C added on an open perch top in full daylight by the tank's lamps.</summary>
        public const float LampOnPerch = 1.5f;
        /// <summary>°C of radiant warmth from a working heater, right next to it, on an open perch top.</summary>
        public const float HeaterRadiant = 2.5f;
        /// <summary>Share of <see cref="HeaterRadiant"/> that reaches an animal down on the ground.</summary>
        public const float HeaterRadiantGround = 0.4f;
        /// <summary>°C cooler on the ground under full shade.</summary>
        public const float ShadeCooling = 3f;
        /// <summary>Humidity points added on the ground under full shade (more over moss or by water).</summary>
        public const float ShadeDamp = 8f;
        /// <summary>Below this shade a spot counts as open ground.</summary>
        public const float ShadedFrom = 0.05f;

        /// <summary>Which zone an animal of this species is in at (x, z): perching species sit up on perches.</summary>
        public static MicroZone ZoneAt(World world, bool climbs, float x, float z)
        {
            var parts = world.Parts;
            if (parts.Count == 0) return MicroZone.Open;
            if (climbs && parts.PerchAt(x, z, world.HalfSizeX, world.HalfSizeZ)) return MicroZone.PerchTop;
            return parts.ShadeAt(x, z, world.HalfSizeX, world.HalfSizeZ) >= ShadedFrom ? MicroZone.Shaded : MicroZone.Open;
        }

        /// <summary>
        /// The zone a frog or cricket is in now. A climbing frog on a spot with both a perch and shade (a
        /// leafy plant) sits wherever it is comfier: on top in the warmth, or underneath in the cool.
        /// Crickets, non-climbers, tadpoles and eggs stay on the ground.
        /// </summary>
        public static MicroZone ZoneOf(World world, AgentStore a, int i)
        {
            if (a.Kind[i] != AgentKind.Frog || a.Stage[i] <= LifeStage.Tadpole) return ZoneAt(world, false, a.PosX[i], a.PosZ[i]);
            return BestZone(world, SpeciesCatalog.FrogOf(a, i), a.Genes[i], a.PosX[i], a.PosZ[i]);
        }

        /// <summary>
        /// The zone this frog would pick at (x, z): up on a perch if there is one and it likes perches,
        /// unless the ground there (in the shade or open) suits it better.
        /// </summary>
        public static MicroZone BestZone(World world, FrogSpecies sp, in Genome genes, float x, float z)
        {
            var ground = ZoneAt(world, false, x, z);
            if (!sp.LikesPerches || world.Parts.Count == 0 || !world.Parts.PerchAt(x, z, world.HalfSizeX, world.HalfSizeZ)) return ground;
            At(world, MicroZone.PerchTop, x, z, out float tt, out float th);
            At(world, ground, x, z, out float gt, out float gh);
            // Ties go to the perch: tree frogs like to be up high.
            return sp.ComfortFor(tt, th, genes) >= sp.ComfortFor(gt, gh, genes) ? MicroZone.PerchTop : ground;
        }

        /// <summary>The temperature (°C) and humidity (%) a frog or cricket feels where it is now.</summary>
        public static void OfAgent(World world, AgentStore a, int i, out float temperature, out float humidity) =>
            At(world, ZoneOf(world, a, i), a.PosX[i], a.PosZ[i], out temperature, out humidity);

        /// <summary>The temperature an agent feels where it is now (see <see cref="OfAgent"/>).</summary>
        public static float TemperatureOf(World world, AgentStore a, int i)
        {
            OfAgent(world, a, i, out float t, out _);
            return t;
        }

        /// <summary>The temperature (°C) and humidity (%) at (x, z) for a given zone.</summary>
        public static void At(World world, MicroZone zone, float x, float z, out float temperature, out float humidity)
        {
            var env = world.Environment;
            float t0 = env.TemperatureAt(x, z), h0 = env.HumidityAt(x, z);
            float shade = zone == MicroZone.Shaded ? world.Parts.ShadeAt(x, z, world.HalfSizeX, world.HalfSizeZ) : 0f;
            float heat = HeaterWarmth(world, x, z);
            float dT, dampAdd = 0f;
            switch (zone)
            {
                case MicroZone.PerchTop:
                    float day = 1f - Clamp01(world.Night);
                    dT = WarmAirRise + LampOnPerch * day + HeaterRadiant * heat;
                    break;
                case MicroZone.Shaded:
                {
                    int c = env.CellIndex(x, z);
                    float wet = Clamp01(env.Moss[c] + env.Water[c]);
                    dT = -ShadeCooling * shade + HeaterRadiant * HeaterRadiantGround * heat * (1f - shade);
                    dampAdd = ShadeDamp * shade * (0.5f + 0.5f * wet);
                    break;
                }
                default:
                    dT = HeaterRadiant * HeaterRadiantGround * heat;
                    break;
            }
            if (dT == 0f && dampAdd == 0f) { temperature = t0; humidity = h0; return; }
            float t1 = t0 + dT;
            if (t1 < EnvironmentField.MinTemperature) t1 = EnvironmentField.MinTemperature;
            else if (t1 > EnvironmentField.MaxTemperature) t1 = EnvironmentField.MaxTemperature;
            // The same water in warmer air is a lower relative humidity (and higher in cooler air).
            float h1 = h0 * Physiology.SaturationPressure(t0) / Physiology.SaturationPressure(t1) + dampAdd;
            temperature = t1;
            humidity = h1 < 0f ? 0f : (h1 > 100f ? 100f : h1);
        }

        /// <summary>0 to 1: how strongly working heaters shine on (x, z) (1 right beside one, fading to 0 at half its reach).</summary>
        public static float HeaterWarmth(World world, float x, float z)
        {
            float best = 0f;
            const float reach = 0.5f * DeviceStore.HeaterRadius;
            foreach (var d in world.Devices.All)
            {
                if (d.Kind != DeviceKind.Heater || !d.Active) continue;
                float dx = d.X - x, dz = d.Z - z;
                float d2 = dx * dx + dz * dz;
                if (d2 >= reach * reach) continue;
                float f = 1f - (float)Math.Sqrt(d2) / reach;
                if (f > best) best = f;
            }
            return best;
        }

        /// <summary>A short name for a zone, for the frog card.</summary>
        public static string Describe(MicroZone zone)
        {
            switch (zone)
            {
                case MicroZone.PerchTop: return "up on a perch";
                case MicroZone.Shaded: return "in the shade";
                default: return "in the open";
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
