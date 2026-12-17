using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 3: living plants and creeping moss (see PlantLife).</summary>
    public class PlantLifeTests
    {
        private static World Tank(float temperature, float humidity, ulong seed = 1)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = temperature;
            w.Environment.AmbientHumidity = humidity;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z)
        {
            var i = Parts.Info(kind);
            var placed = w.Parts.Place(new PlacedPart { Kind = kind, Scale = 1f, R = i.R, G = i.G, B = i.B, X = x, Z = z }, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        private static void Live(World w, float seconds, bool keepAir = true)
        {
            float t0 = w.Environment.AmbientTemperature, h0 = w.Environment.AmbientHumidity;
            for (int s = 0; s < (int)seconds; s++)
            {
                if (keepAir) { System.Array.Fill(w.Environment.Temperature, t0); System.Array.Fill(w.Environment.Humidity, h0); }
                PlantLife.Step(w, 1f);
            }
        }

        [Test]
        public void HappyPlant_StaysHealthy_AndFillsOut()
        {
            var w = Tank(25f, 70f);
            var plant = Add(w, PartKind.Plant, 0f, 0f);
            Live(w, 1800f);
            Assert.AreEqual(1f, plant.Vigor, 1e-4f);
            Assert.AreEqual(PlantTrouble.None, plant.Trouble);
            Assert.AreEqual(0.5f, plant.Growth, 0.01f);
            Assert.Greater(PlantLife.DrawScale(plant), 1.09f);
        }

        [Test]
        public void DryAir_WiltsAPlant_AndItRecoversWhenDamp()
        {
            var w = Tank(25f, 25f);
            var fern = Add(w, PartKind.Fern, 0f, 0f);
            Live(w, 300f);
            Assert.AreEqual(PlantTrouble.Dry, fern.Trouble);
            Assert.Less(fern.Vigor, 0.6f);
            StringAssert.Contains("dry", PlantLife.Describe(fern));

            w.Environment.AmbientHumidity = 80f;
            Live(w, 600f);
            Assert.AreEqual(PlantTrouble.None, fern.Trouble);
            Assert.AreEqual(1f, fern.Vigor, 1e-4f);
        }

        [Test]
        public void StandingInAPuddle_YellowsAPlant()
        {
            var w = Tank(25f, 70f);
            var plant = Add(w, PartKind.Plant, 0f, 0f);
            for (int s = 0; s < 300; s++)
            {
                System.Array.Fill(w.Environment.Wet, 1f);
                PlantLife.Step(w, 1f);
            }
            Assert.AreEqual(PlantTrouble.Soggy, plant.Trouble);
            Assert.Less(plant.Vigor, 0.8f);
        }

        [Test]
        public void NextToAHeater_APlantScorches()
        {
            var w = Tank(25f, 70f);
            var plant = Add(w, PartKind.Plant, 0f, 0f);
            w.Devices.Add(DeviceKind.Heater, 0.6f, 0f).Active = true;
            Live(w, 120f);
            Assert.AreEqual(PlantTrouble.Scorched, plant.Trouble);
            Assert.Less(plant.Vigor, 0.7f);
        }

        [Test]
        public void Vine_GrowsFasterNearALamp_AndTurnsToFaceIt()
        {
            var lit = Tank(25f, 70f);
            var vine = Add(lit, PartKind.Vine, 0f, 0f);
            Add(lit, PartKind.PathLight, 2f, 0f);
            var dark = Tank(25f, 70f);
            var plain = Add(dark, PartKind.Vine, 0f, 0f);
            Live(lit, 300f);
            Live(dark, 300f);
            Assert.AreEqual(90f, vine.Rotation, 1f, "faces the lamp at +X");
            Assert.Greater(vine.Growth, plain.Growth * 1.4f);
            Assert.Greater(plain.Growth, 0.15f);
        }

        [Test]
        public void Trim_CutsAPlantBack()
        {
            var w = Tank(25f, 70f);
            var vine = Add(w, PartKind.Vine, 0f, 0f);
            var plant = Add(w, PartKind.Plant, 2f, 0f);
            vine.Growth = 0.9f; plant.Growth = 0.7f;
            PlantLife.Trim(vine);
            PlantLife.Trim(plant);
            Assert.AreEqual(PlantLife.TrimTo, vine.Growth, 1e-5f);
            Assert.AreEqual(0f, plant.Growth, 1e-5f);
        }

        [Test]
        public void KeptLook_FreezesAPlant()
        {
            var w = Tank(25f, 20f);
            var plant = Add(w, PartKind.Plant, 0f, 0f);
            plant.KeepLook = true;
            Live(w, 300f);
            Assert.AreEqual(1f, plant.Vigor);
        }

        [Test]
        public void Moss_CreepsOverDampGround_ButNotDry()
        {
            int MossPoints(World w)
            {
                int n = 0;
                foreach (var l in w.Terrain.Layer) if (l == GroundLayer.Moss) n++;
                return n;
            }
            var damp = Tank(24f, 92f);
            TerrainBrush.Apply(damp.Terrain, BrushMode.Paint, 0f, 0f, 0.6f, 1f, 0.1f, GroundLayer.Moss);
            int before = MossPoints(damp);
            Assert.Greater(before, 0);
            for (int k = 0; k < 10; k++) PlantLife.CreepMoss(damp);
            Assert.AreEqual(before + 10 * PlantLife.CreepPerStep, MossPoints(damp));

            var dry = Tank(24f, 40f);
            TerrainBrush.Apply(dry.Terrain, BrushMode.Paint, 0f, 0f, 0.6f, 1f, 0.1f, GroundLayer.Moss);
            int dryBefore = MossPoints(dry);
            for (int k = 0; k < 10; k++) PlantLife.CreepMoss(dry);
            Assert.AreEqual(dryBefore, MossPoints(dry));
        }

        [Test]
        public void MossCreep_RunsEveryHalfMinuteOfSimTime()
        {
            Assert.IsTrue(PlantLife.CreepDue(29.9, 30.1));
            Assert.IsFalse(PlantLife.CreepDue(30.1, 31.1));
        }

        [Test]
        public void PlantState_SurvivesSaving()
        {
            var w = Tank(25f, 70f);
            var vine = Add(w, PartKind.Vine, 0f, 0f);
            vine.Growth = 0.6f; vine.Vigor = 0.4f; vine.Trouble = PlantTrouble.Scorched;
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            PlacedPart loaded = null;
            foreach (var p in back.Parts.All) if (p.Kind == PartKind.Vine) loaded = p;
            Assert.IsNotNull(loaded);
            Assert.AreEqual(0.6f, loaded.Growth, 0.005f);
            Assert.AreEqual(0.4f, loaded.Vigor, 0.005f);
            Assert.AreEqual(PlantTrouble.Scorched, loaded.Trouble);
        }

        [Test]
        public void VineShape_GetsLongerAsItGrows()
        {
            float Top(int step)
            {
                var m = NatureShapes.Vine(step, 7);
                float top = 0f;
                foreach (var p in m.Positions) if (p.Y > top) top = p.Y;
                return top;
            }
            Assert.Greater(Top(NatureShapes.VineSteps), Top(0) * 4f);
            Assert.Greater(Top(4), Top(0));
        }
    }
}
