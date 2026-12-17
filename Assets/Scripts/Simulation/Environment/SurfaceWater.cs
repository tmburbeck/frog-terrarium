using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Phase 8 part 2: water you can watch. Misting wets the ground under the spray; water then runs
    /// downhill over the terrain, gathers in low spots as puddles, soaks into the substrate and slowly
    /// evaporates back into the air (faster where it is warm and dry, so the heater side dries first).
    /// The tank glass fogs up when the air inside is damp enough to condense on it, beads where the
    /// spray hits it, and runs with drips when it is heavily fogged.
    ///
    /// It is a tiny "cellular automaton" on the same 0.5 m cells as the temperature and humidity grid,
    /// run five times a second on the CPU by <see cref="EnvironmentSystem"/>: a few multiplies per cell,
    /// nothing a slow laptop notices. No randomness, so the same tank always wets and dries the same
    /// way. Nothing here is saved.
    /// </summary>
    public static class SurfaceWater
    {
        /// <summary>Glass walls, for <see cref="EnvironmentField.GlassFog"/>.</summary>
        public const int Front = 0, Back = 1, Left = 2, Right = 3;

        /// <summary>Most water a cell can hold (a full puddle).</summary>
        public const float Full = 1f;
        /// <summary>Water added per second right under a spraying mister (less toward the edge of the spray).</summary>
        public const float SprayWet = 0.1f;
        /// <summary>Water a cell holds before the rest starts to run downhill.</summary>
        public const float Hold = 0.12f;
        /// <summary>How fast extra water runs downhill: share of the extra per second for each 10 cm drop per cell.</summary>
        public const float RunSpeed = 2.5f;
        /// <summary>Water evaporating per second at the "normal" dryness of 25 °C and 60% humidity.</summary>
        public const float Evaporation = 0.0025f;
        /// <summary>Humidity points one whole unit of evaporating water adds to its cell.</summary>
        public const float EvaporationHumidity = 30f;
        /// <summary>Water soaking into soil per second (sand drinks it fastest, moss slowly, rock not at all).</summary>
        public const float SoilSoak = 0.004f, SandSoak = 0.01f, MossSoak = 0.0015f;
        /// <summary>At or above this much water a cell has a puddle that frogs can drink from.</summary>
        public const float PuddleFrom = 0.4f;
        /// <summary>Share of its in-water drinking speed a frog gets from a puddle.</summary>
        public const float PuddleDrinking = 0.5f;

        /// <summary>Fog gained per second toward its target (fogging up takes about a minute).</summary>
        public const float FogUp = 1f / 45f;
        /// <summary>Fog lost per second toward its target (clearing takes a couple of minutes).</summary>
        public const float FogDown = 1f / 120f;
        /// <summary>Above this much fog the glass runs with drips.</summary>
        public const float DripsFrom = 0.6f;
        /// <summary>A spraying mister this close to a wall (metres) beads the glass directly.</summary>
        public const float SprayOnGlass = 1.8f;

        /// <summary>One step of the water: spray, run-off, soaking in, evaporation, then the glass.</summary>
        public static void Step(World world, float dt, ref float[] scratch)
        {
            var env = world.Environment;
            var wet = env.Wet;
            int n = wet.Length;
            if (scratch == null || scratch.Length != n) scratch = new float[n];

            Spray(world, dt);
            RunDownhill(env, dt, scratch);

            var T = env.Temperature;
            var H = env.Humidity;
            for (int i = 0; i < n; i++)
            {
                // Water standing in a pond or stream has simply joined it.
                if (env.Water[i] >= 0.5f) { wet[i] = 0f; continue; }
                float w = wet[i];
                if (w <= 0f) continue;
                float soak = (SandSoak * env.Dry[i] + MossSoak * env.Moss[i] + SoilSoak * (1f - env.Dry[i] - env.Moss[i] - env.Water[i])) * dt;
                float evaporate = Evaporation * Physiology.WaterLoss(T[i], H[i]) * dt;
                float lost = soak + evaporate;
                if (lost > w) { evaporate *= w / lost; lost = w; }
                wet[i] = w - lost;
                if (H[i] < 100f) H[i] = Math.Min(100f, H[i] + evaporate * EvaporationHumidity);
                T[i] -= evaporate * 4f; // evaporation cools a little
                if (wet[i] < 1e-4f) wet[i] = 0f;
            }

            UpdateGlass(world, dt);
        }

        private static void Spray(World world, float dt)
        {
            var env = world.Environment;
            float radius = DeviceStore.MisterRadius * Rain.SprayReach;
            foreach (var d in world.Devices.All)
            {
                if (d.Kind != DeviceKind.Mister || !d.Active) continue;
                int c0x = Math.Max(0, (int)((d.X - radius + env.HalfSizeX) / env.CellSize)), c1x = Math.Min(env.CellsX - 1, (int)((d.X + radius + env.HalfSizeX) / env.CellSize));
                int c0z = Math.Max(0, (int)((d.Z - radius + env.HalfSizeZ) / env.CellSize)), c1z = Math.Min(env.CellsZ - 1, (int)((d.Z + radius + env.HalfSizeZ) / env.CellSize));
                for (int cz = c0z; cz <= c1z; cz++)
                    for (int cx = c0x; cx <= c1x; cx++)
                    {
                        float f = TerrainBrush.Falloff(env.CellCentreX(cx) - d.X, env.CellCentreZ(cz) - d.Z, radius);
                        if (f <= 0f) continue;
                        int i = cz * env.CellsX + cx;
                        env.Wet[i] = Math.Min(Full, env.Wet[i] + SprayWet * f * dt);
                    }
            }
        }

        /// <summary>Water above <see cref="Hold"/> runs to lower neighbours, more where the slope is steeper.</summary>
        private static void RunDownhill(EnvironmentField env, float dt, float[] next)
        {
            var wet = env.Wet;
            var g = env.Ground;
            int w = env.CellsX, h = env.CellsZ;
            Array.Copy(wet, next, wet.Length);
            float perDrop = RunSpeed * dt / (0.1f * env.CellSize / 0.5f);
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    float extra = wet[i] - Hold;
                    if (extra <= 0f) continue;
                    // The water surface is the ground plus the water on it (1 unit of water ~ 2 cm).
                    float level = g[i] + wet[i] * 0.02f;
                    float dl = x > 0 ? level - (g[i - 1] + wet[i - 1] * 0.02f) : 0f;
                    float dr = x < w - 1 ? level - (g[i + 1] + wet[i + 1] * 0.02f) : 0f;
                    float dd = z > 0 ? level - (g[i - w] + wet[i - w] * 0.02f) : 0f;
                    float du = z < h - 1 ? level - (g[i + w] + wet[i + w] * 0.02f) : 0f;
                    if (dl < 0f) dl = 0f;
                    if (dr < 0f) dr = 0f;
                    if (dd < 0f) dd = 0f;
                    if (du < 0f) du = 0f;
                    float drop = dl + dr + dd + du;
                    if (drop <= 0f) continue;
                    float move = extra * Math.Min(1f, perDrop * drop);
                    float k = move / drop;
                    next[i] -= move;
                    if (dl > 0f) next[i - 1] += dl * k;
                    if (dr > 0f) next[i + 1] += dr * k;
                    if (dd > 0f) next[i - w] += dd * k;
                    if (du > 0f) next[i + w] += du * k;
                }
            }
            for (int i = 0; i < wet.Length; i++) wet[i] = next[i] > Full ? Full : next[i];
        }

        /// <summary>
        /// Glass fogs when the air beside it is damp enough to condense on it. The glass sits between
        /// the tank air and the room, so it is about half way between their temperatures; when the dew
        /// point of the air inside is above that, water condenses. Spray landing on a wall beads it too.
        /// </summary>
        private static void UpdateGlass(World world, float dt)
        {
            var env = world.Environment;
            for (int wall = 0; wall < 4; wall++)
            {
                float t = 0f, hum = 0f;
                int count = 0;
                bool alongX = wall == Front || wall == Back;
                int length = alongX ? env.CellsX : env.CellsZ;
                for (int k = 0; k < length; k++)
                {
                    int cx = alongX ? k : (wall == Left ? 0 : env.CellsX - 1);
                    int cz = alongX ? (wall == Front ? 0 : env.CellsZ - 1) : k;
                    int i = cz * env.CellsX + cx;
                    t += env.Temperature[i];
                    hum += env.Humidity[i];
                    count++;
                }
                t /= count;
                hum /= count;
                float glass = 0.5f * (t + env.AmbientTemperature);
                float target = Clamp01((DewPoint(t, hum) - glass + 2f) / 3f);
                float spray = SprayNear(world, wall);
                if (spray > target) target = spray;
                float f = env.GlassFog[wall];
                f += f < target ? Math.Min(target - f, FogUp * dt) : -Math.Min(f - target, FogDown * dt);
                env.GlassFog[wall] = f;
            }
        }

        /// <summary>0 to 1: how much a spraying mister is hitting this wall.</summary>
        private static float SprayNear(World world, int wall)
        {
            float best = 0f;
            foreach (var d in world.Devices.All)
            {
                if (d.Kind != DeviceKind.Mister || !d.Active) continue;
                float dist = wall == Front ? d.Z + world.HalfSizeZ
                           : wall == Back ? world.HalfSizeZ - d.Z
                           : wall == Left ? d.X + world.HalfSizeX
                           : world.HalfSizeX - d.X;
                float f = 1f - dist / SprayOnGlass;
                if (f > best) best = f;
            }
            return best > 1f ? 1f : best;
        }

        /// <summary>The dew point (°C) of air at this temperature and humidity (Magnus formula).</summary>
        public static float DewPoint(float temperature, float humidity)
        {
            float rh = humidity < 1f ? 1f : (humidity > 100f ? 100f : humidity);
            double g = Math.Log(rh / 100.0) + 17.27 * temperature / (237.3 + temperature);
            return (float)(237.3 * g / (17.27 - g));
        }

        /// <summary>How much water is lying at (x, z), 0 to 1 (blended between cells).</summary>
        public static float WetAt(World world, float x, float z) => world.Environment.Sample(world.Environment.Wet, x, z);

        /// <summary>True if there is a puddle at (x, z) deep enough to drink from.</summary>
        public static bool PuddleAt(World world, float x, float z) =>
            world.Environment.Wet[world.Environment.CellIndex(x, z)] >= PuddleFrom;

        /// <summary>All the water lying on the ground of the tank (for tests and the inspector).</summary>
        public static float Total(EnvironmentField env)
        {
            float sum = 0f;
            for (int i = 0; i < env.Wet.Length; i++) sum += env.Wet[i];
            return sum;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
