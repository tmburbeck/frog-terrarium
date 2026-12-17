using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 2: water that wets, runs, pools and dries, and fog on the glass (see SurfaceWater).</summary>
    public class SurfaceWaterTests
    {
        private static World Tank(float temperature, float humidity, ulong seed = 1)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = temperature;
            w.Environment.AmbientHumidity = humidity;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static void RunEnvironment(World w, float seconds)
        {
            var sys = new EnvironmentSystem();
            float dt = 1f / EnvironmentSystem.Rate;
            for (float t = 0f; t < seconds; t += dt) sys.Tick(w, dt);
        }

        /// <summary>A mister that sprays once for <paramref name="seconds"/> and then not again for a long time.</summary>
        private static Device SprayOnce(World w, float x, float z, float seconds)
        {
            var m = w.Devices.Add(DeviceKind.Mister, x, z);
            m.Setting = 100000f;
            m.Setting2 = seconds;
            m.Timer = 0f;
            return m;
        }

        [Test]
        public void Misting_WetsTheGroundUnderTheSpray()
        {
            var w = Tank(25f, 60f);
            SprayOnce(w, 0f, 0f, 20f);
            RunEnvironment(w, 20f);
            Assert.Greater(SurfaceWater.WetAt(w, 0f, 0f), 0.5f);
            Assert.AreEqual(0f, SurfaceWater.WetAt(w, 6f, 2.5f), 1e-4f, "far from the spray stays dry");
        }

        [Test]
        public void Water_RunsDownhillAndPools()
        {
            var w = Tank(25f, 60f);
            // A dip at x = 2 (still above the water line), with a wet spot up its slope at x = 1.1.
            TerrainBrush.Apply(w.Terrain, BrushMode.Lower, 2f, 0f, 1.5f, 0.25f, 1f);
            Assert.IsFalse(w.Terrain.IsWater(2f, 0f));
            w.Environment.RefreshFromTerrain(w.Terrain);
            int top = w.Environment.CellIndex(1.1f, 0f), dip = w.Environment.CellIndex(2f, 0f);
            w.Environment.Wet[top] = 1f;
            RunEnvironment(w, 10f);
            Assert.Greater(w.Environment.Wet[dip], 0.05f, "water reached the dip");
            Assert.Less(w.Environment.Wet[top], 0.5f, "and left the high spot");
        }

        [Test]
        public void Water_JoinsAPond()
        {
            var w = Tank(25f, 60f);
            TerrainBrush.Apply(w.Terrain, BrushMode.Lower, 0f, 0f, 1.5f, 1f, 1f);
            Assert.IsTrue(w.Terrain.IsWater(0f, 0f));
            SprayOnce(w, 0f, 0f, 10f);
            RunEnvironment(w, 10f);
            Assert.AreEqual(0f, w.Environment.Wet[w.Environment.CellIndex(0f, 0f)], 1e-5f);
        }

        /// <summary>QA LT-01: a misted tank wets, the heater side dries first, and it is all gone within 10 minutes.</summary>
        [Test]
        public void MistedTank_DriesWithinTenMinutes_HeaterSideFirst()
        {
            float RemainingAfter(bool heater, float seconds, out float peak)
            {
                var w = Tank(24f, 60f);
                SprayOnce(w, 0f, 0f, 30f);
                if (heater) w.Devices.Add(DeviceKind.Heater, 0.5f, 0f).Setting = 32f;
                RunEnvironment(w, 30f);
                peak = SurfaceWater.Total(w.Environment);
                RunEnvironment(w, seconds);
                return SurfaceWater.Total(w.Environment);
            }
            float cool = RemainingAfter(false, 90f, out float peak);
            float warm = RemainingAfter(true, 90f, out _);
            Assert.Greater(peak, 5f, "the spray left plenty of water about");
            Assert.Less(warm, cool, "the heated tank dries faster");
            Assert.Less(RemainingAfter(false, 600f, out _), peak * 0.01f, "dry again within 10 minutes");
        }

        /// <summary>QA LT-02: the same misted tank wets and dries the same way every time.</summary>
        [Test]
        public void Water_IsDeterministic()
        {
            float[] Run()
            {
                var w = Tank(26f, 65f);
                TerrainBrush.Apply(w.Terrain, BrushMode.Raise, -1f, 1f, 2f, 0.3f, 1f);
                SprayOnce(w, -1f, 0.5f, 25f);
                w.Devices.Add(DeviceKind.Heater, 3f, 0f);
                RunEnvironment(w, 120f);
                return (float[])w.Environment.Wet.Clone();
            }
            CollectionAssert.AreEqual(Run(), Run());
        }

        [Test]
        public void Evaporation_RaisesTheHumidity()
        {
            var a = Tank(26f, 50f);
            var b = Tank(26f, 50f);
            for (int i = 0; i < b.Environment.Wet.Length; i++) b.Environment.Wet[i] = 0.5f;
            RunEnvironment(a, 20f);
            RunEnvironment(b, 20f);
            Assert.Greater(b.Environment.HumidityAt(0f, 0f), a.Environment.HumidityAt(0f, 0f) + 1f);
        }

        [Test]
        public void Glass_FogsInDampWarmAir_AndClearsWhenDry()
        {
            var w = Tank(22f, 97f);
            w.Devices.Add(DeviceKind.Heater, 0f, 0f).Setting = 30f;
            RunEnvironment(w, 5f);
            // Keep the air saturated while the heater warms it (as a sealed, misted tank would).
            for (int s = 0; s < 120; s++)
            {
                for (int i = 0; i < w.Environment.Humidity.Length; i++) w.Environment.Humidity[i] = 98f;
                RunEnvironment(w, 1f);
            }
            float fogged = w.Environment.GlassFog[SurfaceWater.Front];
            Assert.Greater(fogged, 0.3f);

            w.Environment.AmbientHumidity = 30f;
            for (int s = 0; s < 400; s++)
            {
                for (int i = 0; i < w.Environment.Humidity.Length; i++) w.Environment.Humidity[i] = 30f;
                RunEnvironment(w, 1f);
            }
            Assert.Less(w.Environment.GlassFog[SurfaceWater.Front], 0.05f);
        }

        [Test]
        public void Spray_BeadsTheGlassItHits()
        {
            var w = Tank(24f, 50f);
            var m = w.Devices.Add(DeviceKind.Mister, 0f, -w.HalfSizeZ + 0.5f);
            m.Setting = 100000f; m.Setting2 = 100000f; m.Timer = 0f;
            RunEnvironment(w, 60f);
            Assert.Greater(w.Environment.GlassFog[SurfaceWater.Front], 0.5f);
            Assert.Less(w.Environment.GlassFog[SurfaceWater.Back], w.Environment.GlassFog[SurfaceWater.Front]);
        }

        [Test]
        public void DewPoint_MatchesKnownValues()
        {
            Assert.AreEqual(25f, SurfaceWater.DewPoint(25f, 100f), 0.05f);
            Assert.AreEqual(13.9f, SurfaceWater.DewPoint(25f, 50f), 0.3f);
        }

        [Test]
        public void ThirstyFrog_DrinksFromAPuddle()
        {
            float ThirstAfter(bool puddle)
            {
                var w = Tank(26f, 70f);
                int frog = w.AddFrog(0f, 0f, 0, Sex.Female);
                int id = w.Agents.Id[frog];
                w.Agents.Thirst[frog] = 0.8f;
                w.Agents.Social[frog] = 0f;
                var loop = SimulationFactory.CreateDefault(w);
                for (int f = 0; f < 150; f++)
                {
                    int k = w.Agents.IndexOf(id);
                    if (puddle) { w.Environment.Wet[w.Environment.CellIndex(w.Agents.PosX[k], w.Agents.PosZ[k])] = 1f; }
                    loop.Advance(1.0 / 30.0);
                }
                return w.Agents.Thirst[w.Agents.IndexOf(id)];
            }
            Assert.Less(ThirstAfter(true), ThirstAfter(false) - 0.02f);
        }
    }
}
