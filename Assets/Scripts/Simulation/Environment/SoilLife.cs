using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Phase 8 part 4: bioactive soil. The tank's mess lives on the ground, cell by cell
    /// (0.5 m cells of the <see cref="EnvironmentField"/>), instead of being one number:
    ///
    /// * Frogs leave droppings where they sit, and crickets that die of old age are left lying
    ///   (<see cref="Deposit"/>). Together they are the cell's <see cref="EnvironmentField.Waste"/>.
    /// * Mold grows on waste in wet or very humid cells, and creeps into damp neighbours.
    /// * Springtails and isopods (the "cleanup crew") are a population per cell, not single animals.
    ///   They need damp soil or moss, are happiest under cover (plants, moss) and die off in dry,
    ///   sandy or hot spots. They eat the waste (isopods are the big eaters) and the mold
    ///   (springtails love it), so a tank with a healthy crew cleans itself.
    /// * The tank's <see cref="World.Dirt"/> (0 to 100) is worked out from the waste and mold, so the
    ///   comfort, visitor, alert and auto-clean rules that read it carry on unchanged. The Clean
    ///   button still works as a backup: it clears all waste and mold and leaves the crew alone.
    ///
    /// Runs once a second over a few hundred cells, so it costs next to nothing. Saved from version 59.
    /// </summary>
    public static class SoilLife
    {
        /// <summary>How much mold counts toward the dirt, compared with the same amount of waste.</summary>
        public const float MoldWeight = 1f;

        /// <summary>Springtails double about every 10 minutes when food and room allow; isopods breed slower.</summary>
        public const float SpringtailGrowth = 1f / 600f, IsopodGrowth = 1f / 1500f;
        /// <summary>How fast the crew dies off where it cannot live (dry, sandy, hot), per second.</summary>
        public const float DieOff = 1f / 300f;
        /// <summary>Waste a full cell of each crew eats per second (cell units).</summary>
        public const float SpringtailEats = 0.0003f, IsopodEats = 0.0009f;
        /// <summary>Mold a full cell of springtails eats per second.</summary>
        public const float SpringtailEatsMold = 0.002f;
        /// <summary>How fast mold grows on waste in a soaking cell (about 15 minutes to cover it).</summary>
        public const float MoldGrowth = 1f / 900f;
        /// <summary>How fast mold creeps from a moldy neighbour into a damp cell, per second.</summary>
        public const float MoldCreep = 0.0004f;
        /// <summary>How fast mold dies back in a dry cell, per second.</summary>
        public const float MoldDryUp = 1f / 1200f;
        /// <summary>How fast the crew wanders into neighbouring cells (share per second).</summary>
        public const float Spread = 0.02f;
        /// <summary>How many crew a bought culture puts in each cell that suits it.</summary>
        public const float CultureSeed = 0.15f;
        /// <summary>What a culture costs in money mode.</summary>
        public const float SpringtailCost = 8f, IsopodCost = 12f;
        /// <summary>Dirt an uneaten dead cricket adds where it lies.</summary>
        public const float CricketBody = 0.3f;
        /// <summary>Above this, a cell counts as moldy (alerts, the inspector).</summary>
        public const float Moldy = 0.3f;

        // ------------------------------------------------------------------ the tank's dirt

        /// <summary>The tank's dirt, 0 to 100: 100 x the average waste and mold per cell.</summary>
        public static float DirtOf(EnvironmentField env)
        {
            if (!env.SoilSumKnown)
            {
                double sum = 0;
                for (int i = 0; i < env.Waste.Length; i++) sum += env.Waste[i] + MoldWeight * env.Mold[i];
                env.SoilSum = sum;
                env.SoilSumKnown = true;
            }
            int n = env.Waste.Length;
            return n == 0 ? 0f : (float)Math.Min(100.0, 100.0 * env.SoilSum / n);
        }

        /// <summary>
        /// Sets the tank's dirt (used by cleaning, old saves and tests): 0 clears all waste and mold;
        /// otherwise the waste is scaled up or down to match, keeping where it lies (spread evenly if
        /// there was none). Mold is only ever scaled down.
        /// </summary>
        public static void SetDirt(EnvironmentField env, float dirt)
        {
            int n = env.Waste.Length;
            if (n == 0) return;
            dirt = Math.Max(0f, Math.Min(100f, dirt));
            if (dirt <= 0f)
            {
                Array.Clear(env.Waste, 0, n);
                Array.Clear(env.Mold, 0, n);
                env.SoilSum = 0;
                env.SoilSumKnown = true;
                return;
            }
            double want = dirt / 100.0 * n, waste = 0, mold = 0;
            for (int i = 0; i < n; i++) { waste += env.Waste[i]; mold += MoldWeight * env.Mold[i]; }
            if (mold >= want)
            {
                float k = (float)(want / mold);
                for (int i = 0; i < n; i++) { env.Mold[i] *= k; env.Waste[i] = 0f; }
            }
            else if (waste > 0)
            {
                float k = (float)((want - mold) / waste);
                for (int i = 0; i < n; i++) env.Waste[i] *= k;
            }
            else
            {
                float each = (float)((want - mold) / n);
                for (int i = 0; i < n; i++) env.Waste[i] = each;
            }
            env.SoilChanged();
        }

        /// <summary>Leaves this much dirt (in Dirt points, as if spread over the tank) on the cell at x, z.</summary>
        public static void Deposit(World world, float x, float z, float dirtPoints)
        {
            if (dirtPoints <= 0f || world.Has(SandboxRules.NoDirt)) return;
            var env = world.Environment;
            float now = DirtOf(env);
            if (now >= 100f) return;
            float add = Math.Min(dirtPoints, 100f - now) / 100f * env.Waste.Length;
            env.Waste[env.CellIndex(x, z)] += add;
            env.SoilSum += add;
        }

        // ------------------------------------------------------------------ living soil

        /// <summary>
        /// 0 to 1: how well the crew can live in cell i: damp soil or moss, best under plants or on
        /// moss; nothing on sand, rock, under water or where it is very hot or cold.
        /// </summary>
        public static float Habitat(World world, int i)
        {
            var env = world.Environment;
            float earth = 1f - env.Dry[i] - env.Water[i];
            if (earth <= 0f) return 0f;
            float t = env.Temperature[i];
            if (t > 32f || t < 10f) return 0f;
            float damp = Clamp01((env.Humidity[i] - 50f) / 30f);
            damp = Math.Max(damp, Clamp01(env.Wet[i] * 3f));
            if (damp <= 0f) return 0f;
            int cx = i % env.CellsX, cz = i / env.CellsX;
            float shade = world.Parts.ShadeAt(env.CellCentreX(cx), env.CellCentreZ(cz), world.HalfSizeX, world.HalfSizeZ);
            float cover = Math.Max(env.Moss[i], shade);
            return earth * damp * (0.4f + 0.6f * cover);
        }

        /// <summary>How damp a cell is for mold: puddles, or air above 80% humidity.</summary>
        public static float MoldDamp(EnvironmentField env, int i) =>
            Math.Max(env.Wet[i] >= 0.05f ? 1f : 0f, Clamp01((env.Humidity[i] - 80f) / 15f)) * (1f - env.Water[i]);

        /// <summary>One step of the soil: crew breeding, dying off and eating; mold growing and dying back.</summary>
        public static void Step(World world, float dt, ref float[] scratch)
        {
            var env = world.Environment;
            int n = env.Waste.Length;
            bool noDirt = world.Has(SandboxRules.NoDirt);
            bool anyCrew = false;
            for (int i = 0; i < n; i++)
            {
                float s = env.Springtails[i], p = env.Isopods[i], w = env.Waste[i], m = env.Mold[i];
                if (s <= 0f && p <= 0f && w <= 0f && m <= 0f) continue;
                if (s > 0f || p > 0f)
                {
                    float hab = Habitat(world, i);
                    // Plenty of food lets a cell hold more; with none they live on rotting leaves alone.
                    float food = Clamp01((w + m) * 4f);
                    s = Grow(s, SpringtailGrowth, hab * (0.35f + 0.65f * food), dt);
                    p = Grow(p, IsopodGrowth, hab * (0.35f + 0.65f * Clamp01(w * 4f)), dt);
                    float eaten = Math.Min(w, (s * SpringtailEats + p * IsopodEats) * dt);
                    w -= eaten;
                    m -= Math.Min(m, s * SpringtailEatsMold * dt);
                    env.Springtails[i] = s;
                    env.Isopods[i] = p;
                    anyCrew |= s > 0f || p > 0f;
                }
                if (!noDirt)
                {
                    float damp = MoldDamp(env, i);
                    if (damp > 0f && w > 0.02f) m += MoldGrowth * damp * Clamp01(w * 5f) * (0.05f + m) * (1f - m) * dt;
                    else if (damp <= 0f) m -= m * MoldDryUp * dt;
                }
                env.Waste[i] = Math.Max(0f, w);
                env.Mold[i] = Clamp01(m);
            }
            if (!noDirt) CreepMold(env, dt);
            if (anyCrew) Wander(world, dt, ref scratch);
            env.SoilChanged();
        }

        private static float Grow(float pop, float rate, float room, float dt)
        {
            if (pop <= 0f) return 0f;
            if (room <= 0.01f) pop -= pop * DieOff * dt;
            else pop += rate * pop * (1f - pop / room) * dt;
            return pop < 0.0001f ? 0f : Clamp01(pop);
        }

        // Mold creeps from a moldy cell into damp neighbours.
        private static void CreepMold(EnvironmentField env, float dt)
        {
            int w = env.CellsX, h = env.CellsZ;
            for (int cz = 0; cz < h; cz++)
                for (int cx = 0; cx < w; cx++)
                {
                    int i = cz * w + cx;
                    if (env.Mold[i] >= 0.5f) continue;
                    float near = 0f;
                    if (cx > 0) near = Math.Max(near, env.Mold[i - 1]);
                    if (cx < w - 1) near = Math.Max(near, env.Mold[i + 1]);
                    if (cz > 0) near = Math.Max(near, env.Mold[i - w]);
                    if (cz < h - 1) near = Math.Max(near, env.Mold[i + w]);
                    if (near < 0.5f) continue;
                    float damp = MoldDamp(env, i);
                    if (damp > 0f) env.Mold[i] = Math.Min(1f, env.Mold[i] + MoldCreep * damp * dt);
                }
        }

        // The crew wanders slowly into neighbouring cells that it can live in.
        private static void Wander(World world, float dt, ref float[] scratch)
        {
            var env = world.Environment;
            int n = env.Waste.Length, w = env.CellsX, h = env.CellsZ;
            if (scratch == null || scratch.Length != 3 * n) scratch = new float[3 * n];
            for (int i = 0; i < n; i++) scratch[2 * n + i] = env.Springtails[i] > 0f || env.Isopods[i] > 0f || HasCrewNear(env, i) ? Habitat(world, i) : 0f;
            float k = Math.Min(0.2f, Spread * dt);
            for (int pass = 0; pass < 2; pass++)
            {
                var pop = pass == 0 ? env.Springtails : env.Isopods;
                for (int cz = 0; cz < h; cz++)
                    for (int cx = 0; cx < w; cx++)
                    {
                        int i = cz * w + cx;
                        float v = pop[i], flow = 0f;
                        if (scratch[2 * n + i] > 0f)
                        {
                            if (cx > 0) flow += pop[i - 1] - v;
                            if (cx < w - 1) flow += pop[i + 1] - v;
                            if (cz > 0) flow += pop[i - w] - v;
                            if (cz < h - 1) flow += pop[i + w] - v;
                        }
                        scratch[pass * n + i] = flow > 0f ? Math.Min(1f, v + k * 0.25f * flow) : v;
                    }
            }
            Array.Copy(scratch, 0, env.Springtails, 0, n);
            Array.Copy(scratch, n, env.Isopods, 0, n);
        }

        private static bool HasCrewNear(EnvironmentField env, int i)
        {
            int w = env.CellsX, cx = i % w, cz = i / w;
            if (cx > 0 && (env.Springtails[i - 1] > 0f || env.Isopods[i - 1] > 0f)) return true;
            if (cx < w - 1 && (env.Springtails[i + 1] > 0f || env.Isopods[i + 1] > 0f)) return true;
            if (cz > 0 && (env.Springtails[i - w] > 0f || env.Isopods[i - w] > 0f)) return true;
            if (cz < env.CellsZ - 1 && (env.Springtails[i + w] > 0f || env.Isopods[i + w] > 0f)) return true;
            return false;
        }

        // ------------------------------------------------------------------ the player's side

        /// <summary>
        /// Adds a culture of springtails (or isopods) to every cell that suits them (paying for it in
        /// money mode). Returns false and why if it cannot.
        /// </summary>
        public static bool AddCulture(World world, bool isopods, out string why)
        {
            var env = world.Environment;
            var pop = isopods ? env.Isopods : env.Springtails;
            int cells = 0;
            for (int i = 0; i < pop.Length; i++) if (Habitat(world, i) > 0.05f) cells++;
            if (cells == 0)
            {
                why = "Nowhere in the tank suits them: they need damp soil or moss (mist the tank, add plants or moss).";
                return false;
            }
            if (!world.Economy.Spend(isopods ? IsopodCost : SpringtailCost, isopods ? "isopods" : "springtails", out why)) return false;
            for (int i = 0; i < pop.Length; i++)
                if (Habitat(world, i) > 0.05f) pop[i] = Math.Max(pop[i], CultureSeed);
            return true;
        }

        /// <summary>The average crew of each kind over the ground, 0 to 1, and the share of moldy cells.</summary>
        public static void Census(World world, out float springtails, out float isopods, out float moldyShare)
        {
            var env = world.Environment;
            double s = 0, p = 0;
            int ground = 0, moldy = 0;
            for (int i = 0; i < env.Waste.Length; i++)
            {
                if (env.Water[i] >= 1f) continue;
                ground++;
                s += env.Springtails[i];
                p += env.Isopods[i];
                if (env.Mold[i] >= Moldy) moldy++;
            }
            springtails = ground == 0 ? 0f : (float)(s / ground);
            isopods = ground == 0 ? 0f : (float)(p / ground);
            moldyShare = ground == 0 ? 0f : moldy / (float)ground;
        }

        /// <summary>A line for the health panel, such as "Cleanup crew: springtails 40%, isopods 25%".</summary>
        public static string Describe(World world)
        {
            Census(world, out float s, out float p, out float moldy);
            string crew = s <= 0f && p <= 0f ? "Cleanup crew: none (add springtails or isopods)"
                : "Cleanup crew: springtails " + Pct(s) + ", isopods " + Pct(p);
            if (moldy > 0f) crew += "; mold on " + Pct(moldy) + " of the ground";
            return crew;
        }

        private static string Pct(float v) => (v * 100f).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%";

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    /// <summary>Runs the bioactive soil (see <see cref="SoilLife"/>) once a second.</summary>
    public sealed class SoilSystem : ISimSystem
    {
        private float[] _scratch;
        public string Name => "Soil";
        public int TicksPerSecond => 1;
        public void Tick(World world, float dt) => SoilLife.Step(world, dt, ref _scratch);
    }
}
