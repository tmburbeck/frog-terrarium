using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Buildable backdrop part 4: wall features that do something for the frogs.</summary>
    public class WallFeatureTests
    {
        private static readonly PartKind[] Features = { PartKind.WallWaterfall, PartKind.WallCave, PartKind.BaskingRock, PartKind.CricketColony };

        private static World Flat(ulong seed = 5)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = 24f;
            w.Environment.AmbientHumidity = 55f;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static PlacedPart Hang(World w, PartKind kind, float x)
        {
            var ghost = new PlacedPart { Kind = kind, X = x, Z = 0f, Rotation = 0f, Scale = 1f, R = 120, G = 110, B = 100 };
            w.Parts.Snap(ghost, w.Terrain, true);
            var p = w.Parts.Place(ghost, w.Terrain, out string why);
            Assert.IsNotNull(p, why);
            return p;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            int frames = (int)(seconds * 10f);
            for (int k = 0; k < frames; k++) loop.Advance(0.1);
        }

        [Test]
        public void Features_HangOnTheBackWall_FacingOut()
        {
            var w = Flat();
            float x = -6f;
            foreach (var kind in Features)
            {
                Assert.IsTrue(Parts.Info(kind).OnBackWall, kind.ToString());
                var p = Hang(w, kind, x);
                x += 3.5f;
                Assert.IsTrue(PartStore.OnTheBackWall(p, w.Terrain), kind + " sits against the back glass");
            }
        }

        [Test]
        public void Shapes_FitTheirFootprints_AndStayOutOfTheWall()
        {
            foreach (var kind in Features)
            {
                var info = Parts.Info(kind);
                Assert.IsTrue(MadeShapes.IsMade(kind));
                var m = MadeShapes.Part(kind);
                string name = kind.ToString();
                Assert.Greater(m.TriangleCount, 100, name);
                Assert.Less(m.Positions.Length, 65000, name);
                foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, name + " normals are unit length");
                m.Bounds(out var min, out var max);
                Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - 0.02f), name);
                Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + 0.02f), name);
                Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - 0.03f), name);
                Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + 0.005f), name + " never pokes through the back glass");
                Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.015f), name + " stands on the ground");
                Assert.That(max.Y, Is.InRange(info.SizeY * 0.8f, info.SizeY + 0.05f), name + " is about as tall as its size");
            }
        }

        [Test]
        public void MoneyMode_NeedsTheWallFeaturesResearch()
        {
            var w = Flat();
            w.Economy.StartMoneyMode();
            foreach (var kind in Features)
            {
                Assert.IsFalse(w.Economy.PartUnlocked(kind), kind.ToString());
                Assert.AreEqual("Wall features", Economy.UnlockedBy(kind));
            }
            w.Economy.Researched |= 1u << (int)Research.WallFeatures;
            foreach (var kind in Features) Assert.IsTrue(w.Economy.PartUnlocked(kind));
        }

        [Test]
        public void AThirstyFrog_DrinksAtTheWallWaterfall()
        {
            var w = Flat();
            Assert.IsFalse(w.Terrain.IsWater(0f, 0f), "no pool in this tank");
            var fall = Hang(w, PartKind.WallWaterfall, 0f);
            int i0 = w.AddFrog(-2f, -2f, 0, Sex.Female);
            int id = w.Agents.Id[i0];
            w.Agents.Thirst[i0] = 0.9f;
            var loop = SimulationFactory.CreateDefault(w);
            float lowest = 1f;
            for (int s = 0; s < 300; s++)
            {
                var a = w.Agents;
                int i = a.IndexOf(id);
                a.Hunger[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f;
                Run(loop, 0.1f);
                lowest = System.Math.Min(lowest, a.Thirst[a.IndexOf(id)]);
            }
            Assert.Less(lowest, 0.3f, "it found the basin and drank");
            Assert.IsTrue(w.Parts.DrinkAt(fall.X, fall.Z - 0.5f * fall.SizeZ - 0.15f, w.HalfSizeX, w.HalfSizeZ));
            Assert.IsFalse(w.Parts.DrinkAt(fall.X + 4f, fall.Z - 1f, w.HalfSizeX, w.HalfSizeZ), "not away from it");
        }

        [Test]
        public void TheWaterfall_KeepsTheAirDamp_AndTheBaskingRock_WarmsTheGround()
        {
            var w = Flat();
            var fall = Hang(w, PartKind.WallWaterfall, -5f);
            var rock = Hang(w, PartKind.BaskingRock, 5f);
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 60f);
            var env = w.Environment;
            float front = w.HalfSizeZ - 1.1f;
            Assert.Greater(env.HumidityAt(fall.X, front), env.HumidityAt(0f, -4f) + 5f, "damp air by the waterfall");
            Assert.Greater(env.TemperatureAt(rock.X, front), env.TemperatureAt(0f, -4f) + 1f, "warm ground in front of the basking rock");
        }

        [Test]
        public void TheCricketColony_FeedsTheTank_OnlyWhenFoodIsShort()
        {
            var w = Flat();
            Hang(w, PartKind.CricketColony, 0f);
            w.AddFrog(-3f, -2f, 0, Sex.Female);
            w.AddFrog(3f, -2f, 0, Sex.Male);
            var loop = SimulationFactory.CreateDefault(w);
            CricketColonySystem colony = null;
            foreach (var e in loop.Systems) if (e.System is CricketColonySystem c) colony = c;
            Assert.IsNotNull(colony, "the colony system runs in every game");
            int Crickets()
            {
                int n = 0;
                for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.Kind[i] == AgentKind.Insect) n++;
                return n;
            }
            Assert.AreEqual(0, Crickets());
            Run(loop, 95f);
            Assert.That(colony.Released, Is.InRange(2, 4), "about one every half minute while short");
            Assert.Greater(Crickets(), 0);

            // Plenty of crickets: the colony waits.
            var rng = w.Random.Get("test");
            for (int k = 0; k < 10; k++) w.AddInsect(0f, -3f, rng);
            int before = colony.Released;
            Run(loop, 65f);
            Assert.AreEqual(before, colony.Released, "no more while there is plenty");
        }

        [Test]
        public void TheCave_IsCover_AndEveryFeatureButTheColony_IsSomethingToDo()
        {
            var w = Flat();
            var cave = Hang(w, PartKind.WallCave, 0f);
            Assert.IsTrue(w.Parts.CoverAt(cave.X, cave.Z - 0.5f * cave.SizeZ - 0.1f, w.HalfSizeX, w.HalfSizeZ), "frogs feel safe in front of it");
            Assert.IsNotNull(Playground.InfoOf(PartKind.WallWaterfall));
            Assert.IsNotNull(Playground.InfoOf(PartKind.WallCave));
            Assert.IsNotNull(Playground.InfoOf(PartKind.BaskingRock));
            Assert.IsNull(Playground.InfoOf(PartKind.CricketColony));
        }
    }
}
