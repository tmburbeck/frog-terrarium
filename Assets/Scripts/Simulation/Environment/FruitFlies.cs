using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Phase 8 part 7: fruit flies, a second kind of prey. Like the cleanup crew (see
    /// <see cref="SoilLife"/>) they are a number per 0.5 m cell of the <see cref="EnvironmentField"/>,
    /// not single animals, so a swarm costs next to nothing:
    ///
    /// * A fruit dish's fruit ripens and rots over about half an hour (faster when warm). Its
    ///   <see cref="PlacedPart.Growth"/> holds how far, 0 fresh to 1 spent.
    /// * Ripe fruit feeds flies on its own cell and, a little less, the cells around it. Flies breed
    ///   quickly where there is fruit and the air is between about 18 and 30 °C, and die off within a
    ///   couple of minutes anywhere else, so the swarm stays round the dish.
    /// * Once fruit is properly ripe a few wild flies find it by themselves; a bought culture starts a
    ///   swarm at every dish straight away.
    /// * Rotting fruit leaves a little waste on the soil (mold and the cleanup crew take it from there).
    /// * Frogs snap flies out of the swarm (see BrainSystem). A fly is a much smaller meal than a
    ///   cricket, but froglets prefer them, as in real tanks where young dart frogs start on flies.
    ///
    /// No randomness. Runs once a second. Saved from version 61 (flies per cell; each dish's rot).
    /// </summary>
    public static class FruitFlies
    {
        /// <summary>Seconds for fruit to go from fresh to spent at 25 °C.</summary>
        public const float RotSeconds = 1800f;
        /// <summary>How fast flies multiply where there is fruit (a small swarm roughly doubles every minute).</summary>
        public const float Growth = 1f / 60f;
        /// <summary>How fast flies die off where there is no fruit, per second.</summary>
        public const float DieOff = 1f / 90f;
        /// <summary>How fast flies drift into neighbouring cells (share per second).</summary>
        public const float Spread = 0.004f;
        /// <summary>Fruit this ripe draws in a few wild flies, if none are there yet.</summary>
        public const float WildFrom = 0.3f;
        /// <summary>How many flies the wild ones, and a bought culture, start a swarm with.</summary>
        public const float WildSeed = 0.05f, CultureSeed = 0.3f;
        /// <summary>What a fly culture and fresh fruit cost in money mode.</summary>
        public const float CultureCost = 5f, FreshFruitCost = 2f;
        /// <summary>Dirt (in tank Dirt points) a rotting dish drops on the soil per second once past half rotten.</summary>
        public const float RotWaste = 0.002f;
        /// <summary>A cell needs at least this many flies to be worth hunting in.</summary>
        public const float Swarm = 0.08f;
        /// <summary>Flies one snap of the tongue takes out of the cell.</summary>
        public const float Bite = 0.04f;
        /// <summary>One snap is worth this share of a cricket meal.</summary>
        public const float Meal = 0.25f;
        /// <summary>How many flies a full cell is shown and counted as.</summary>
        public const float PerCell = 60f;

        /// <summary>True for the part flies breed on.</summary>
        public static bool IsFruit(PartKind kind) => kind == PartKind.FruitDish;

        /// <summary>How much a dish feeds flies at this much rot: nothing while fresh, most while ripe, nothing once spent.</summary>
        public static float Food(float rot) => Clamp01(rot * 4f) * Clamp01((1f - rot) * 6f);

        /// <summary>How well flies do at this temperature: 1 from 20 to 30 °C, none below 12 or above 34.</summary>
        public static float Climate(float temperature)
        {
            if (temperature <= 12f || temperature >= 34f) return 0f;
            if (temperature < 20f) return (temperature - 12f) / 8f;
            if (temperature > 30f) return (34f - temperature) / 4f;
            return 1f;
        }

        /// <summary>How much faster fruit rots at this temperature than at 25 °C (doubles every 10 °C).</summary>
        public static float RotPace(float temperature) =>
            TerrainGrid.Clamp((float)Math.Pow(2.0, (temperature - 25f) / 10f), 0.3f, 2f);

        /// <summary>One second of fruit and flies.</summary>
        public static void Step(World world, float dt, ref float[] scratch)
        {
            var env = world.Environment;
            int n = env.Flies.Length;
            if (scratch == null || scratch.Length != 2 * n) scratch = new float[2 * n];
            var food = scratch;
            Array.Clear(food, n, n);
            bool anyFruit = false;
            foreach (var p in world.Parts.All)
            {
                if (!IsFruit(p.Kind)) continue;
                anyFruit = true;
                float t = env.TemperatureAt(p.X, p.Z);
                float before = p.Growth;
                p.Growth = Math.Min(1f, p.Growth + dt / RotSeconds * RotPace(t));
                int cell = env.CellIndex(p.X, p.Z);
                // Wild flies find properly ripe fruit.
                if (before < WildFrom && p.Growth >= WildFrom && env.Flies[cell] < WildSeed) env.Flies[cell] = WildSeed;
                if (p.Growth > 0.5f) SoilLife.Deposit(world, p.X, p.Z, RotWaste * dt);
                float f = Food(p.Growth);
                if (f <= 0f) continue;
                int w = env.CellsX, cx = cell % w, cz = cell / w;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx, z = cz + dz;
                        if (x < 0 || z < 0 || x >= w || z >= env.CellsZ) continue;
                        food[n + z * w + x] += dx == 0 && dz == 0 ? f : 0.5f * f;
                    }
            }
            if (!anyFruit && !env.AnyFlies) return;

            bool any = false;
            for (int i = 0; i < n; i++)
            {
                float v = env.Flies[i];
                if (v <= 0f) continue;
                float room = Math.Min(1f, food[n + i]) * Climate(env.Temperature[i]) * (1f - env.Water[i]);
                if (room > 0.05f) v += Growth * v * (1f - v / room) * dt;
                else v -= v * DieOff * dt;
                v = v < 0.0005f ? 0f : Clamp01(v);
                env.Flies[i] = v;
                any |= v > 0f;
            }
            if (any) Drift(env, dt, food);
            env.AnyFlies = any;
        }

        // Flies drift into the cells around them (and die off there unless there is fruit).
        private static void Drift(EnvironmentField env, float dt, float[] scratch)
        {
            int n = env.Flies.Length, w = env.CellsX, h = env.CellsZ;
            float k = Math.Min(0.2f, Spread * dt);
            var pop = env.Flies;
            for (int cz = 0; cz < h; cz++)
                for (int cx = 0; cx < w; cx++)
                {
                    int i = cz * w + cx;
                    float v = pop[i], flow = 0f;
                    if (cx > 0) flow += pop[i - 1] - v;
                    if (cx < w - 1) flow += pop[i + 1] - v;
                    if (cz > 0) flow += pop[i - w] - v;
                    if (cz < h - 1) flow += pop[i + w] - v;
                    scratch[i] = Clamp01(v + k * 0.25f * flow);
                }
            Array.Copy(scratch, 0, pop, 0, n);
        }

        /// <summary>Sets <see cref="EnvironmentField.AnyFlies"/> from the cells (after loading or editing them).</summary>
        public static void Recount(EnvironmentField env)
        {
            env.AnyFlies = false;
            for (int i = 0; i < env.Flies.Length && !env.AnyFlies; i++) env.AnyFlies = env.Flies[i] > 0f;
        }

        // ------------------------------------------------------------------ frogs

        /// <summary>The flies in the cell at x, z (0 to 1).</summary>
        public static float At(World world, float x, float z) =>
            world.Environment.AnyFlies ? world.Environment.Flies[world.Environment.CellIndex(x, z)] : 0f;

        /// <summary>
        /// The best swarm to hunt within reach of x, z: the cell with the most flies, nearer ones
        /// preferred. False if no cell in reach has a swarm.
        /// </summary>
        public static bool FindSwarm(World world, float x, float z, float reach, out float sx, out float sz)
        {
            sx = x; sz = z;
            var env = world.Environment;
            if (!env.AnyFlies) return false;
            int lo = env.CellIndex(x - reach, z - reach), hi = env.CellIndex(x + reach, z + reach);
            int x0 = lo % env.CellsX, z0 = lo / env.CellsX, x1 = hi % env.CellsX, z1 = hi / env.CellsX;
            float best = 0f;
            bool found = false;
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    float v = env.Flies[cz * env.CellsX + cx];
                    if (v < Swarm) continue;
                    float px = env.CellCentreX(cx), pz = env.CellCentreZ(cz);
                    float d = (float)Math.Sqrt((px - x) * (px - x) + (pz - z) * (pz - z));
                    if (d > reach + env.CellSize * 0.5f) continue;
                    float score = v - 0.15f * d;
                    if (found && score <= best) continue;
                    best = score; found = true; sx = px; sz = pz;
                }
            return found;
        }

        /// <summary>A frog snaps at the swarm at x, z: takes a bite of flies out of the cell. False if there were too few.</summary>
        public static bool Snap(World world, float x, float z)
        {
            var env = world.Environment;
            if (!env.AnyFlies) return false;
            int cell = env.CellIndex(x, z);
            if (env.Flies[cell] < Swarm * 0.5f) return false;
            env.Flies[cell] = Math.Max(0f, env.Flies[cell] - Bite);
            return true;
        }

        // ------------------------------------------------------------------ the player's side

        /// <summary>Puts a culture of flies on every fruit dish (paying for it in money mode). False and why if it cannot.</summary>
        public static bool AddCulture(World world, out string why)
        {
            int dishes = 0;
            foreach (var p in world.Parts.All) if (IsFruit(p.Kind)) dishes++;
            if (dishes == 0)
            {
                why = "Fruit flies need fruit: place a fruit dish first (Build, Parts).";
                return false;
            }
            if (!world.Economy.Spend(CultureCost, "fruit flies", out why)) return false;
            var env = world.Environment;
            foreach (var p in world.Parts.All)
            {
                if (!IsFruit(p.Kind)) continue;
                int cell = env.CellIndex(p.X, p.Z);
                env.Flies[cell] = Math.Max(env.Flies[cell], CultureSeed);
                // Fresh fruit is no use to them yet: the culture comes with its own ripe fruit.
                if (p.Growth < 0.25f) p.Growth = 0.25f;
            }
            env.AnyFlies = true;
            return true;
        }

        /// <summary>Gives a dish fresh fruit (paying for it in money mode). False and why if it cannot.</summary>
        public static bool FreshFruit(World world, PlacedPart p, out string why)
        {
            why = "";
            if (!IsFruit(p.Kind)) { why = "Only a fruit dish takes fruit."; return false; }
            if (!world.Economy.Spend(FreshFruitCost, "fruit", out why)) return false;
            p.Growth = 0f;
            return true;
        }

        /// <summary>About how many flies there are in the whole tank.</summary>
        public static int Count(World world)
        {
            var env = world.Environment;
            if (!env.AnyFlies) return 0;
            double sum = 0;
            for (int i = 0; i < env.Flies.Length; i++) sum += env.Flies[i];
            return (int)Math.Round(sum * PerCell);
        }

        /// <summary>A line for the health panel, such as "Fruit flies: about 40, on 2 fruit dishes".</summary>
        public static string Describe(World world)
        {
            int dishes = 0, spent = 0;
            foreach (var p in world.Parts.All)
            {
                if (!IsFruit(p.Kind)) continue;
                dishes++;
                if (p.Growth >= 1f) spent++;
            }
            int flies = Count(world);
            string line = flies == 0 ? "Fruit flies: none" : "Fruit flies: about " + flies;
            line += dishes == 0 ? " (place a fruit dish for them to breed on)"
                : ", " + dishes + (dishes == 1 ? " fruit dish" : " fruit dishes");
            if (spent > 0) line += "; " + spent + " spent (give fresh fruit)";
            return line;
        }

        /// <summary>Plain words for the inspector, such as "Ripe: flies are breeding on it".</summary>
        public static string Describe(PlacedPart p)
        {
            float rot = p.Growth;
            if (rot < 0.25f) return "Fresh fruit: flies will come once it ripens";
            if (rot < 0.6f) return "Ripe: flies breed on it";
            if (rot < 1f) return "Overripe: the swarm is at its peak, but it will soon be spent";
            return "Spent: give it fresh fruit";
        }

        /// <summary>The rot step a dish is drawn at (see NatureShapes.FruitDish).</summary>
        public static int LookStep(PlacedPart p) => (int)Math.Round(Clamp01(p.Growth) * NatureShapes.FruitSteps);

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    /// <summary>Runs the fruit and fruit flies (see <see cref="FruitFlies"/>) once a second.</summary>
    public sealed class FruitFlySystem : ISimSystem
    {
        private float[] _scratch;
        public string Name => "Fruit flies";
        public int TicksPerSecond => 1;
        public void Tick(World world, float dt) => FruitFlies.Step(world, dt, ref _scratch);
    }
}
