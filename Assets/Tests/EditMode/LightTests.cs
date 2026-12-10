using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Infrastructure part 4: lamp posts, path lights, string lights and the mushroom lamp, and night.</summary>
    public class LightTests
    {
        private static readonly PartKind[] LightKinds = { PartKind.LampPost, PartKind.PathLight, PartKind.StringLights, PartKind.MushroomLamp };

        private static PlacedPart Template(PartKind kind)
        {
            var i = Parts.Info(kind);
            return new PlacedPart { Kind = kind, Scale = 1f, R = i.R, G = i.G, B = i.B };
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z)
        {
            var p = Template(kind);
            p.X = x; p.Z = z;
            var placed = w.Parts.Place(p, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        [Test]
        public void Lights_AreLights_RunnableAndMade_WithANightGlow()
        {
            foreach (var kind in LightKinds)
            {
                var i = Parts.Info(kind);
                Assert.Greater(i.LightRange, 0f, kind.ToString());
                Assert.Greater(i.LightY, 0f, kind.ToString());
                Assert.LessOrEqual(i.LightY, i.SizeY, kind + " light inside the piece");
                Assert.IsTrue(Runs.Takes(kind), kind.ToString());
                Assert.IsTrue(MadeShapes.IsMade(kind), kind.ToString());
                var m = MadeShapes.Part(kind);
                bool nightGlow = false;
                for (int v = 0; v < m.Positions.Length; v++)
                {
                    var p = m.Positions[v];
                    Assert.LessOrEqual(System.Math.Abs(p.X), i.SizeX * 0.5f + 0.02f, kind + " x");
                    Assert.LessOrEqual(System.Math.Abs(p.Z), i.SizeZ * 0.5f + 0.02f, kind + " z");
                    Assert.LessOrEqual(p.Y, i.SizeY + 0.02f, kind + " top");
                    Assert.GreaterOrEqual(p.Y, -0.05f, kind + " bottom");
                    if ((int)m.Extras[v * 4] == (int)Surface.Glow && m.Extras[v * 4 + 3] >= MadeShapes.NightGlow) nightGlow = true;
                }
                Assert.IsTrue(nightGlow, kind + " has a part that glows at night");
            }
            Assert.AreEqual(0f, Parts.Info(PartKind.Wall).LightRange);
        }

        [Test]
        public void LampRuns_AreSpacedSoTheirLightJustMeets()
        {
            Assert.AreEqual(Parts.Info(PartKind.LampPost).LightRange * 0.8f, Runs.Step(PartKind.LampPost, 1f), 1e-4f);
            Assert.AreEqual(2f, Runs.Step(PartKind.StringLights, 1f), 1e-4f, "string lights hang pole to pole");
            var lamps = Runs.Lay(Template(PartKind.PathLight), 0f, 0f, 3.6f, 0f, grid: false);
            Assert.AreEqual(6, lamps.Count);
        }

        [Test]
        public void ALight_MayStandOnAPath()
        {
            var w = new World(1, 6f, 4f);
            Add(w, PartKind.GravelPath, 0f, 0f);
            Assert.IsTrue(w.Parts.Check(Template(PartKind.PathLight), w.Terrain, out string why), why);
            var rock = Template(PartKind.Rock);
            Assert.IsFalse(w.Parts.Check(rock, w.Terrain, out _), "other parts still can't");
        }

        [Test]
        public void LightNear_FindsTheNearestLightInReach()
        {
            var w = new World(1, 6f, 4f);
            Assert.IsNull(w.Parts.LightNear(0f, 0f, 1f));
            var lamp = Add(w, PartKind.LampPost, 2f, 0f);
            var small = Add(w, PartKind.PathLight, -1f, 0f);
            Assert.AreEqual(2, w.Parts.Lights.Count);
            Assert.AreSame(small, w.Parts.LightNear(-0.5f, 0f, 0f));
            Assert.AreSame(lamp, w.Parts.LightNear(1f, 0f, 0f));
            Assert.IsNull(w.Parts.LightNear(-4f, 0f, 0.5f), "too far from the little light");
            w.Parts.Remove(lamp.Id);
            Assert.AreEqual(1, w.Parts.Lights.Count, "the list notices a removed light");
        }

        /// <summary>Crickets scattered round a lamp for a minute; returns how many end up near it, and where all of them are.</summary>
        private static int Gathered(float night, bool lamp, out float[] where)
        {
            var w = new World(5, 6f, 4f);
            w.Environment.AmbientTemperature = 25f;
            w.Environment.AmbientHumidity = 65f;
            w.Environment.ResetToAmbient();
            if (lamp) Add(w, PartKind.LampPost, 0f, 0f);
            w.Night = night;
            var rng = w.Random.Get("test");
            for (int k = 0; k < 30; k++)
            {
                double a = k * 2.399;
                float r = 1.2f + 1.6f * (k % 5) / 4f;
                w.AddInsect((float)System.Math.Cos(a) * r, (float)System.Math.Sin(a) * r, rng);
            }
            var loop = SimulationFactory.CreateDefault(w);
            for (int s = 0; s < 600; s++) loop.Advance(0.1);
            var ag = w.Agents;
            int near = 0;
            where = new float[ag.Count * 2];
            for (int i = 0; i < ag.Count; i++)
            {
                where[i * 2] = ag.PosX[i]; where[i * 2 + 1] = ag.PosZ[i];
                if (ag.Kind[i] == AgentKind.Insect && ag.PosX[i] * ag.PosX[i] + ag.PosZ[i] * ag.PosZ[i] < 0.8f * 0.8f) near++;
            }
            return near;
        }

        [Test]
        public void AtNight_InsectsGatherRoundALamp()
        {
            int night = Gathered(1f, true, out _);
            int day = Gathered(0f, true, out _);
            Assert.Greater(night, 10, "most of the crickets flutter round the lamp at night");
            Assert.Greater(night, day * 2 + 4, "far more than by day");
        }

        [Test]
        public void ByDay_ALampChangesNothing()
        {
            Gathered(0f, true, out var withLamp);
            Gathered(0f, false, out var without);
            CollectionAssert.AreEqual(without, withLamp, "daytime insects ignore lamps, so the dice fall the same");
            Gathered(1f, false, out var nightNoLamp);
            CollectionAssert.AreEqual(without, nightNoLamp, "night without lights plays as before");
        }
    }
}
