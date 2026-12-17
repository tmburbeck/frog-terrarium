using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 1: small-scale climate zones (see MicroClimate).</summary>
    public class MicroClimateTests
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
            var p = new PlacedPart { Kind = kind, Scale = 1f, R = i.R, G = i.G, B = i.B, X = x, Z = z };
            var placed = w.Parts.Place(p, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            int frames = (int)(seconds * 30f);
            for (int i = 0; i < frames; i++) loop.Advance(1.0 / 30.0);
        }

        private static readonly FrogSpecies Whites = SpeciesCatalog.FrogOf(0);

        [Test]
        public void OpenGround_IsExactlyTheTankGrid()
        {
            var w = Tank(24f, 65f);
            EnvironmentSystem.WarmUp(w, 30f);
            Assert.AreEqual(MicroZone.Open, MicroClimate.ZoneAt(w, true, 1f, 1f));
            MicroClimate.At(w, MicroZone.Open, 1f, 1f, out float t, out float h);
            Assert.AreEqual(w.Environment.TemperatureAt(1f, 1f), t, 1e-5f);
            Assert.AreEqual(w.Environment.HumidityAt(1f, 1f), h, 1e-5f);
        }

        [Test]
        public void UnderAFern_IsCoolerAndDamperThanOpenGround()
        {
            var w = Tank(26f, 60f);
            Add(w, PartKind.Fern, 0f, 0f);
            Assert.AreEqual(MicroZone.Shaded, MicroClimate.ZoneAt(w, false, 0f, 0f));
            MicroClimate.At(w, MicroZone.Shaded, 0f, 0f, out float shadeT, out float shadeH);
            MicroClimate.At(w, MicroZone.Open, 0f, 0f, out float openT, out float openH);
            Assert.Less(shadeT, openT - 1f);
            Assert.Greater(shadeH, openH + 4f);
        }

        [Test]
        public void WarmerAir_HoldsTheSameWaterAtALowerHumidity()
        {
            var w = Tank(25f, 60f);
            Add(w, PartKind.Branch, 0f, 0f);
            MicroClimate.At(w, MicroZone.PerchTop, 0f, 0f, out float t, out float h);
            Assert.Greater(t, 25f);
            float expected = 60f * Physiology.SaturationPressure(25f) / Physiology.SaturationPressure(t);
            Assert.AreEqual(expected, h, 1e-3f);
        }

        [Test]
        public void PerchTop_LosesTheLampWarmthAtNight()
        {
            var w = Tank(25f, 60f);
            Add(w, PartKind.Branch, 0f, 0f);
            w.Night = 0f;
            MicroClimate.At(w, MicroZone.PerchTop, 0f, 0f, out float day, out _);
            w.Night = 1f;
            MicroClimate.At(w, MicroZone.PerchTop, 0f, 0f, out float night, out _);
            Assert.AreEqual(MicroClimate.LampOnPerch, day - night, 1e-4f);
            Assert.AreEqual(25f + MicroClimate.WarmAirRise, night, 1e-4f);
        }

        /// <summary>QA LT-03: the top of a branch near a heater is at least 4 °C warmer and 15 points drier than under a fern.</summary>
        [Test]
        public void LitBranchTop_IsMuchHotterAndDrierThanUnderAFern()
        {
            var w = Tank(24f, 70f);
            w.Devices.Add(DeviceKind.Heater, 0f, 0f).Setting = 30f;
            Add(w, PartKind.Branch, 0.8f, 0f);
            TerrainBrush.Apply(w.Terrain, BrushMode.Paint, -3f, 0f, 1f, 1f, 0.1f, GroundLayer.Moss);
            Add(w, PartKind.Fern, -3f, 0f);
            EnvironmentSystem.WarmUp(w, 60f);

            Assert.AreEqual(MicroZone.PerchTop, MicroClimate.ZoneAt(w, true, 0.8f, 0f));
            MicroClimate.At(w, MicroZone.PerchTop, 0.8f, 0f, out float topT, out float topH);
            MicroClimate.At(w, MicroZone.Shaded, -3f, 0f, out float fernT, out float fernH);
            Assert.GreaterOrEqual(topT - fernT, 4f, "branch top " + topT + " °C, under fern " + fernT + " °C");
            Assert.GreaterOrEqual(fernH - topH, 15f, "branch top " + topH + "%, under fern " + fernH + "%");
        }

        [Test]
        public void ClimbingFrog_SitsOnTopOrUnderneath_WhicheverIsComfier()
        {
            // A leafy plant is both a perch and shade. In a cool tank a White's tree frog sits up top
            // in the warmth; in a hot one it sits underneath in the cool.
            var cool = Tank(21f, 70f);
            Add(cool, PartKind.Plant, 0f, 0f);
            Assert.AreEqual(MicroZone.PerchTop, MicroClimate.BestZone(cool, Whites, Genome.Default, 0f, 0f));

            var hot = Tank(31f, 70f);
            Add(hot, PartKind.Plant, 0f, 0f);
            Assert.AreEqual(MicroZone.Shaded, MicroClimate.BestZone(hot, Whites, Genome.Default, 0f, 0f));
        }

        /// <summary>QA LT-04: a frog that is too warm moves to a cool pocket on its own.</summary>
        [Test]
        public void TooWarmFrog_FindsTheShadeOfAPlant()
        {
            var w = Tank(33.5f, 70f);
            var plant = Add(w, PartKind.Plant, 3f, 0f);
            int frog = w.AddFrog(0f, 0f, 0, Sex.Female);
            int id = w.Agents.Id[frog];
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 15f);
            // Like a real frog it shuttles: it cools off in the shade, wanders out, and comes back
            // when it warms up again. Over the next minute it should spend most of its time in the cool.
            int cool = 0;
            for (int s = 0; s < 60; s++)
            {
                Run(loop, 1f);
                int f = w.Agents.IndexOf(id);
                float x = w.Agents.PosX[f], z = w.Agents.PosZ[f];
                if (MicroClimate.ZoneOf(w, w.Agents, f) == MicroZone.Shaded && Parts.Contains(plant, x, z, 0.3f)
                    && MicroClimate.TemperatureOf(w, w.Agents, f) < w.Environment.TemperatureAt(x, z) - 1f) cool++;
            }
            Assert.Greater(cool, 30, "seconds spent in the shade of the plant");
        }

        [Test]
        public void Heater_WarmsNearbyOpenGroundALittle_AndOnlyWhenOn()
        {
            var w = Tank(22f, 60f);
            var heater = w.Devices.Add(DeviceKind.Heater, 0f, 0f);
            heater.Active = true;
            MicroClimate.At(w, MicroZone.Open, 0.3f, 0f, out float on, out _);
            heater.Active = false;
            MicroClimate.At(w, MicroZone.Open, 0.3f, 0f, out float off, out _);
            Assert.Greater(on, off + 0.3f);
            Assert.Less(on, off + MicroClimate.HeaterRadiant);
        }
    }
}
