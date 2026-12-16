using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Realistic behaviour part 1: body heat, skin water loss and the daily rhythm (see Physiology).</summary>
    public class EcologyTests
    {
        private static World Tank(float temperature, float humidity, ulong seed = 1)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = temperature;
            w.Environment.AmbientHumidity = humidity;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            int frames = (int)(seconds * 30f);
            for (int i = 0; i < frames; i++) loop.Advance(1.0 / 30.0);
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z)
        {
            var i = Parts.Info(kind);
            var p = new PlacedPart { Kind = kind, Scale = 1f, R = i.R, G = i.G, B = i.B, X = x, Z = z };
            var placed = w.Parts.Place(p, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        private static readonly FrogSpecies Whites = SpeciesCatalog.FrogOf(0);
        private static readonly FrogSpecies FireBellied = SpeciesCatalog.FrogOf(2);

        [Test]
        public void Performance_IsFullWhenComfortable_AndFallsWithCold()
        {
            Assert.AreEqual(1f, Physiology.Performance(Whites, Genome.Default, 26f), 1e-4f);
            // White's like 22-30 °C: 4 °C too cold is half way down the slope to 0.2.
            Assert.AreEqual(0.6f, Physiology.Performance(Whites, Genome.Default, 18f), 1e-4f);
            Assert.AreEqual(Physiology.SlowestPerformance, Physiology.Performance(Whites, Genome.Default, 5f), 1e-4f);
            Assert.Less(Physiology.Performance(Whites, Genome.Default, 34f), 0.5f, "heat hurts fast");
            Assert.IsTrue(Physiology.Torpid(Whites, Genome.Default, 15f));
            Assert.IsFalse(Physiology.Torpid(FireBellied, Genome.Default, 15f), "fire-bellied toads like it cool");
        }

        [Test]
        public void Metabolism_DoublesEveryTenDegrees()
        {
            float mid = Physiology.Metabolism(Whites, Genome.Default, 26f);
            Assert.AreEqual(1f, mid, 1e-4f);
            Assert.AreEqual(0.5f, Physiology.Metabolism(Whites, Genome.Default, 16f), 1e-3f);
            Assert.AreEqual(Physiology.MaxMetabolism, Physiology.Metabolism(Whites, Genome.Default, 40f), 1e-4f);
        }

        [Test]
        public void SkinWaterLoss_FollowsTheDrynessOfTheAir()
        {
            Assert.AreEqual(1f, Physiology.WaterLoss(25f, 60f), 1e-4f);
            Assert.Greater(Physiology.WaterLoss(30f, 30f), 2f, "warm dry air");
            Assert.Less(Physiology.WaterLoss(22f, 90f), 0.3f, "cool damp air");
            Assert.Greater(Physiology.WaterLoss(30f, 60f), Physiology.WaterLoss(20f, 60f), "same humidity, warmer air dries more");
        }

        [Test]
        public void CricketChirps_SpeedUpWithWarmth_AndStopInTheCold()
        {
            Assert.AreEqual(0f, Physiology.ChirpRate(10f));
            Assert.Greater(Physiology.ChirpRate(30f), Physiology.ChirpRate(22f));
            Assert.AreEqual(2f, Physiology.ChirpRate(26f), 1e-4f);
        }

        [Test]
        public void ColdFrog_GoesTorpidAndSitsStill()
        {
            var w = Tank(13f, 70f);
            int frog = w.AddFrog(0f, 0f, 0, Sex.Female);
            int id = w.Agents.Id[frog];
            w.Agents.Hunger[frog] = 0.7f;
            var rng = w.Random.Get("test");
            for (int k = 0; k < 3; k++) w.AddInsect(1.5f + k * 0.4f, 0.5f * k, rng);
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 20f);
            int f = w.Agents.IndexOf(id);
            Assert.AreEqual(Goal.Sleep, w.Agents.Goal[f]);
            Assert.IsTrue(BrainSystem.IsTorpid(w, w.Agents, f));
            Assert.Less(w.Agents.PosX[f] * w.Agents.PosX[f] + w.Agents.PosZ[f] * w.Agents.PosZ[f], 0.01f, "it stayed put");
        }

        [Test]
        public void ColdFrog_IsSlowerThanAWarmOne()
        {
            float Travelled(float temperature)
            {
                var w = Tank(temperature, 70f);
                int frog = w.AddFrog(-5f, 0f, 2, Sex.Female); // fire-bellied: not torpid until 12 °C
                int id = w.Agents.Id[frog];
                w.Agents.Social[frog] = 1f; // lonely, so it heads off to find company
                w.AddFrog(5f, 0f, 2, Sex.Female);
                var loop = SimulationFactory.CreateDefault(w);
                Run(loop, 5f);
                return w.Agents.PosX[w.Agents.IndexOf(id)] + 5f;
            }
            float warm = Travelled(21f), cold = Travelled(14f);
            Assert.Greater(warm, 0.5f);
            Assert.Less(cold, warm * 0.75f);
        }

        [Test]
        public void HotFrog_GoesToSoakInTheWater()
        {
            var w = Tank(35f, 70f);
            TerrainBrush.Apply(w.Terrain, BrushMode.Lower, 4f, 0f, 2.5f, 1f, 1f);
            int frog = w.AddFrog(-3f, 0f, 0, Sex.Female);
            int id = w.Agents.Id[frog];
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 40f);
            int f = w.Agents.IndexOf(id);
            Assert.IsTrue(w.Terrain.IsWater(w.Agents.PosX[f], w.Agents.PosZ[f]), "it went to cool off in the pool");
        }

        [Test]
        public void DryAir_DriesAFrogOutFaster()
        {
            float ThirstAfter(float humidity)
            {
                var w = Tank(27f, humidity);
                int frog = w.AddFrog(0f, 0f, 0, Sex.Female);
                int id = w.Agents.Id[frog];
                var loop = SimulationFactory.CreateDefault(w);
                Run(loop, 60f);
                return w.Agents.Thirst[w.Agents.IndexOf(id)];
            }
            Assert.Greater(ThirstAfter(30f), ThirstAfter(85f) * 2f);
        }

        /// <summary>Share of 6 minutes a lone, well-fed frog of a species spends asleep, by day or by night.</summary>
        private static float SleepShare(byte species, float night, bool rhythm = true)
        {
            var sp = SpeciesCatalog.FrogOf(species);
            var w = Tank(0.5f * (sp.MinTemperature + sp.MaxTemperature), 0.5f * (sp.MinHumidity + sp.MaxHumidity));
            w.DailyRhythm = rhythm;
            w.Night = night;
            int frog = w.AddFrog(0f, 0f, species, Sex.Female);
            int id = w.Agents.Id[frog];
            var loop = SimulationFactory.CreateDefault(w);
            int asleep = 0, steps = 0;
            for (int s = 0; s < 6 * 60 * 2; s++)
            {
                Run(loop, 0.5f);
                steps++;
                int f = w.Agents.IndexOf(id);
                if (w.Agents.Goal[f] == Goal.Sleep) asleep++;
                w.Agents.Hunger[f] = 0f; // well fed and watered, so only tiredness and the time of day count
                w.Agents.Thirst[f] = 0f;
            }
            return asleep / (float)steps;
        }

        [Test]
        public void NightFrog_DozesByDay_AndIsAboutAtNight()
        {
            float day = SleepShare(0, 0f), night = SleepShare(0, 1f);
            Assert.Greater(day, 0.45f, "a White's tree frog spends much of the day asleep");
            Assert.Less(night, 0.2f);
        }

        [Test]
        public void DayFrog_IsAboutByDay_AndSleepsAtNight()
        {
            Assert.Greater(SleepShare(2, 1f), SleepShare(2, 0f) + 0.25f);
        }

        [Test]
        public void WithoutDailyRhythm_DayAndNightDoNotMatter()
        {
            Assert.AreEqual(SleepShare(0, 0f, false), SleepShare(0, 1f, false), 1e-6f);
        }

        /// <summary>How many of 12 crickets are under cover after two minutes, by day or by night.</summary>
        private static int CricketsInCover(float night)
        {
            var w = Tank(27f, 60f);
            w.DailyRhythm = true;
            w.Night = night;
            Add(w, PartKind.Hide, 0f, 0f);
            Add(w, PartKind.Hide, 2f, 0f);
            var rng = w.Random.Get("test");
            for (int k = 0; k < 12; k++) w.AddInsect(rng.Range(-1.5f, 3.5f), rng.Range(-1.5f, 1.5f), rng);
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 120f);
            int n = 0;
            for (int i = 0; i < w.Agents.Count; i++)
                if (w.Agents.Kind[i] == AgentKind.Insect && w.Parts.CoverAt(w.Agents.PosX[i], w.Agents.PosZ[i], w.HalfSizeX, w.HalfSizeZ)) n++;
            return n;
        }

        [Test]
        public void Crickets_HideInCoverByDay()
        {
            int day = CricketsInCover(0f), night = CricketsInCover(1f);
            Assert.GreaterOrEqual(day, 6);
            Assert.Greater(day, night + 2);
        }
    }
}
