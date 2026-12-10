using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Infrastructure part 7: built pieces weather (moss, lichen, rust) in damp spots.</summary>
    public class AgeingTests
    {
        private static World Tank(float humidity)
        {
            var w = new World(7, 6f, 4f); // flat ground at 1 m, no water
            w.Environment.AmbientHumidity = humidity;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z)
        {
            var i = Parts.Info(kind);
            var p = w.Parts.Place(new PlacedPart { Kind = kind, Scale = 1f, X = x, Z = z, R = i.R, G = i.G, B = i.B }, w.Terrain, out string why);
            Assert.IsNotNull(p, kind + ": " + why);
            return p;
        }

        private static void Run(World w, float seconds)
        {
            var sys = new AgeingSystem();
            for (int k = 0; k < (int)seconds; k++) sys.Tick(w, 1f);
        }

        [Test]
        public void DampPieces_Weather_ButADryTankStaysClean()
        {
            var wet = Tank(85f);
            var wall = Add(wet, PartKind.Wall, 0f, 0f);
            Run(wet, Ageing.FullSeconds * 0.5f);
            Assert.AreEqual(0.5f, wall.Wear, 0.01f, "half way after half the time in very damp air");
            Run(wet, Ageing.FullSeconds);
            Assert.AreEqual(1f, wall.Wear, "it stops at fully weathered");

            var dry = Tank(40f);
            var dryWall = Add(dry, PartKind.Wall, 0f, 0f);
            Run(dry, 3600f);
            Assert.AreEqual(0f, dryWall.Wear, "no weathering in dry air");
            Assert.AreEqual(0f, Ageing.Rate(dry, dryWall));
        }

        [Test]
        public void PiecesByWater_WeatherFaster()
        {
            var w = Tank(65f);
            var t = w.Terrain;
            for (int pz = 0; pz <= t.CellsZ; pz++)
                for (int px = 0; px <= t.CellsX; px++)
                    if (t.PointX(px) > 1.5f) t.Height[t.Index(px, pz)] = 0.3f; // a pond on the right
            t.MarkAllChanged();
            var far = Add(w, PartKind.Pillar, -2f, 0f);
            var near = Add(w, PartKind.Pillar, 1.2f, 0f);
            Assert.IsTrue(Ageing.NearWater(t, near));
            Assert.IsFalse(Ageing.NearWater(t, far));
            Assert.AreEqual(Ageing.Rate(w, far) * Ageing.WaterBonus, Ageing.Rate(w, near), 1e-9f);
        }

        [Test]
        public void KeptLooks_PlantsAndPlaygroundPieces_NeverWeather()
        {
            var w = Tank(90f);
            var kept = Add(w, PartKind.TallWall, 0f, 0f);
            kept.Wear = 0.3f;
            kept.KeepLook = true;
            var plant = Add(w, PartKind.Plant, 2f, 1f);
            var slide = Add(w, PartKind.Slide, -2f, 0f);
            var hedge = Add(w, PartKind.Hedge, 2f, -1.5f);
            var fence = Add(w, PartKind.IronFence, 0f, 1.5f);
            Run(w, 600f);
            Assert.AreEqual(0.3f, kept.Wear, "a kept look never changes");
            Assert.AreEqual(0f, plant.Wear);
            Assert.AreEqual(0f, slide.Wear);
            Assert.AreEqual(0f, hedge.Wear);
            Assert.Greater(fence.Wear, 0f, "iron railings rust");
            Assert.IsTrue(Ageing.Rusts(PartKind.IronFence));
            StringAssert.StartsWith("Spotted with rust", Ageing.Describe(new PlacedPart { Kind = PartKind.IronFence, Wear = 0.2f }));
            StringAssert.StartsWith("Overgrown", Ageing.Describe(new PlacedPart { Kind = PartKind.Wall, Wear = 0.9f }));
        }

        [Test]
        public void TheWholeSimulation_WeathersPieces_AndSavesTheirLook()
        {
            var w = Tank(90f);
            var wall = Add(w, PartKind.Wall, 0f, 0f);
            var kept = Add(w, PartKind.Bridge, 2f, 0f);
            kept.KeepLook = true;
            kept.Wear = 0.6f;
            var sim = SimulationFactory.CreateDefault(w);
            for (int k = 0; k < 120 * 10; k++) sim.Advance(0.1);
            Assert.Greater(wall.Wear, 0f, "the ageing system runs in a normal game");
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            var wall2 = back.Parts.Find(wall.Id);
            Assert.AreEqual(wall.Wear, wall2.Wear, 0.5f / 255f);
            Assert.IsTrue(back.Parts.Find(kept.Id).KeepLook);
            Assert.AreEqual(0.6f, back.Parts.Find(kept.Id).Wear, 0.5f / 255f);
        }
    }
}
