using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 4: bioactive soil, with waste, mold, springtails and isopods (see SoilLife).</summary>
    public class SoilLifeTests
    {
        private static World Tank(float temperature, float humidity, ulong seed = 1)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = temperature;
            w.Environment.AmbientHumidity = humidity;
            w.Environment.ResetToAmbient();
            w.Environment.RefreshFromTerrain(w.Terrain);
            return w;
        }

        private static void Live(World w, float seconds)
        {
            var env = w.Environment;
            float t0 = env.AmbientTemperature, h0 = env.AmbientHumidity;
            float[] scratch = null;
            for (int s = 0; s < (int)seconds; s++)
            {
                System.Array.Fill(env.Temperature, t0);
                System.Array.Fill(env.Humidity, h0);
                SoilLife.Step(w, 1f, ref scratch);
            }
        }

        private static float Sum(float[] a)
        {
            float s = 0f;
            foreach (var v in a) s += v;
            return s;
        }

        [Test]
        public void Dirt_IsWorkedOutFromTheWasteOnTheGround()
        {
            var w = Tank(24f, 60f);
            Assert.AreEqual(0f, w.Dirt);
            w.Dirt = 40f;
            Assert.AreEqual(40f, w.Dirt, 0.01f);
            SoilLife.Deposit(w, 0f, 0f, 5f);
            Assert.AreEqual(45f, w.Dirt, 0.01f);
            // It lies where it was dropped.
            int here = w.Environment.CellIndex(0f, 0f);
            Assert.Greater(w.Environment.Waste[here], w.Environment.Waste[0]);
            Assert.IsTrue(w.CleanTank(out _));
            Assert.AreEqual(0f, w.Dirt);
            Assert.AreEqual(0f, Sum(w.Environment.Waste));
        }

        [Test]
        public void Dirt_NeverGoesAboveOneHundred()
        {
            var w = Tank(24f, 60f);
            for (int k = 0; k < 50; k++) SoilLife.Deposit(w, 0.3f, 0.2f, 10f);
            Assert.AreEqual(100f, w.Dirt, 0.01f);
        }

        [Test]
        public void CleanupCrew_InADampTank_EatsTheWaste()
        {
            var w = Tank(24f, 80f);
            w.Dirt = 40f;
            Assert.IsTrue(SoilLife.AddCulture(w, false, out string why), why);
            Assert.IsTrue(SoilLife.AddCulture(w, true, out why), why);
            Live(w, 3600f);
            Assert.Less(w.Dirt, 5f);
            SoilLife.Census(w, out float springtails, out float isopods, out _);
            // Once the waste is gone a smaller crew lives on, on rotting leaves.
            Assert.Greater(springtails, 0.1f);
            Assert.Greater(isopods, 0.1f);
            StringAssert.Contains("springtails", SoilLife.Describe(w));
        }

        [Test]
        public void WithoutACrew_TheWasteStays()
        {
            var w = Tank(24f, 70f);
            w.Dirt = 40f;
            Live(w, 3600f);
            Assert.AreEqual(40f, w.Dirt, 0.5f);
        }

        [Test]
        public void Mold_GrowsOnWasteInWetAir_AndSpringtailsEatIt()
        {
            var w = Tank(24f, 95f);
            w.Dirt = 30f;
            Live(w, 1800f);
            Assert.Greater(Sum(w.Environment.Mold) / w.Environment.Mold.Length, 0.1f, "mold grows on the waste");

            Assert.IsTrue(SoilLife.AddCulture(w, false, out string why), why);
            float mold = Sum(w.Environment.Mold);
            Live(w, 2400f);
            Assert.Less(Sum(w.Environment.Mold), mold * 0.5f, "springtails eat the mold");
        }

        [Test]
        public void Mold_DoesNotGrowInDryAir()
        {
            var w = Tank(24f, 50f);
            w.Dirt = 30f;
            Live(w, 1800f);
            Assert.AreEqual(0f, Sum(w.Environment.Mold));
        }

        [Test]
        public void DryTank_HasNowhereForACrew_AndACrewDiesOffWhenItDriesOut()
        {
            var dry = Tank(24f, 30f);
            Assert.IsFalse(SoilLife.AddCulture(dry, false, out string why));
            StringAssert.Contains("damp", why);

            var w = Tank(24f, 80f);
            Assert.IsTrue(SoilLife.AddCulture(w, true, out why), why);
            w.Environment.AmbientHumidity = 30f;
            Live(w, 3600f);
            SoilLife.Census(w, out _, out float isopods, out _);
            Assert.AreEqual(0f, isopods, 0.01f);
        }

        [Test]
        public void Crew_SpreadsIntoDampNeighbours()
        {
            var w = Tank(24f, 80f);
            var env = w.Environment;
            int i = env.CellIndex(0f, 0f);
            env.Springtails[i] = 0.4f;
            Live(w, 600f);
            Assert.Greater(env.Springtails[i + 1], 0.01f);
            Assert.Greater(env.Springtails[i + env.CellsX], 0.01f);
        }

        [Test]
        public void NoDirtRule_KeepsTheTankSpotless()
        {
            var w = Tank(24f, 95f);
            w.Rules |= SandboxRules.NoDirt;
            SoilLife.Deposit(w, 0f, 0f, 10f);
            Assert.AreEqual(0f, w.Dirt);
        }

        [Test]
        public void ResizingTheTank_KeepsTheDirt()
        {
            var w = Tank(24f, 80f);
            w.Dirt = 35f;
            Assert.IsTrue(w.ResizeTank(w.HalfSizeX + 0.5f, w.HalfSizeZ));
            Assert.AreEqual(35f, w.Dirt, 0.05f);
        }

        [Test]
        public void Soil_SurvivesSaveAndLoad()
        {
            var w = Tank(24f, 90f);
            w.Dirt = 25f;
            SoilLife.Deposit(w, 0.5f, 0.5f, 4f);
            Assert.IsTrue(SoilLife.AddCulture(w, false, out string why), why);
            Live(w, 600f);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(w.Dirt, back.Dirt, 1e-3f);
            CollectionAssert.AreEqual(w.Environment.Waste, back.Environment.Waste);
            CollectionAssert.AreEqual(w.Environment.Mold, back.Environment.Mold);
            CollectionAssert.AreEqual(w.Environment.Springtails, back.Environment.Springtails);
            CollectionAssert.AreEqual(w.Environment.Isopods, back.Environment.Isopods);
        }
    }
}
