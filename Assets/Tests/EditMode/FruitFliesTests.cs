using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 7: prey. Fruit flies on rotting fruit, and crickets hiding by day (see FruitFlies).</summary>
    public class FruitFliesTests
    {
        private static World Tank(float temperature = 25f, float humidity = 70f, ulong seed = 1)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = temperature;
            w.Environment.AmbientHumidity = humidity;
            w.Environment.ResetToAmbient();
            w.Environment.RefreshFromTerrain(w.Terrain);
            return w;
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z)
        {
            var i = Parts.Info(kind);
            var placed = w.Parts.Place(new PlacedPart { Kind = kind, Scale = 1f, R = i.R, G = i.G, B = i.B, X = x, Z = z }, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        private static void Live(World w, float seconds)
        {
            float[] scratch = null;
            for (int s = 0; s < (int)seconds; s++) FruitFlies.Step(w, 1f, ref scratch);
        }

        private static T SystemOf<T>(SimulationLoop loop) where T : class, ISimSystem
        {
            foreach (var e in loop.Systems) if (e.System is T t) return t;
            return null;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            int frames = (int)(seconds * 30f);
            for (int i = 0; i < frames; i++) loop.Advance(1.0 / 30.0);
        }

        [Test]
        public void Fruit_RotsOverAboutHalfAnHour_FasterWhenWarm()
        {
            var cool = Tank(20f);
            var warm = Tank(30f);
            var a = Add(cool, PartKind.FruitDish, 0f, 0f);
            var b = Add(warm, PartKind.FruitDish, 0f, 0f);
            Live(cool, 600f);
            Live(warm, 600f);
            Assert.Greater(a.Growth, 0.1f);
            Assert.Greater(b.Growth, a.Growth * 1.5f, "warm fruit rots faster");
            Live(warm, 1800f);
            Assert.AreEqual(1f, b.Growth, 1e-4f, "spent after long enough");
        }

        [Test]
        public void WildFlies_FindRipeFruit_AndSwarmRoundTheDish()
        {
            // QA case LT-07: flies swarm near fruit.
            var w = Tank();
            Add(w, PartKind.FruitDish, 0f, 0f);
            Live(w, 300f);
            Assert.IsFalse(w.Environment.AnyFlies, "fresh fruit draws no flies yet");
            Live(w, 900f);
            var env = w.Environment;
            Assert.IsTrue(env.AnyFlies);
            float here = env.Flies[env.CellIndex(0f, 0f)];
            float far = env.Flies[env.CellIndex(2.5f, 2.5f)];
            Assert.Greater(here, 0.3f, "a swarm builds on the dish");
            Assert.Less(far, here * 0.05f, "and stays round it");
            Assert.Greater(FruitFlies.Count(w), 10);
        }

        [Test]
        public void Flies_DieOff_OnceTheFruitIsSpent_AndInTheCold()
        {
            var w = Tank();
            var dish = Add(w, PartKind.FruitDish, 0f, 0f);
            dish.Growth = 0.4f;
            Assert.IsTrue(FruitFlies.AddCulture(w, out string why), why);
            Live(w, 120f);
            Assert.Greater(FruitFlies.Count(w), 10);
            dish.Growth = 1f;
            Live(w, 900f);
            Assert.AreEqual(0, FruitFlies.Count(w));
            Assert.IsFalse(w.Environment.AnyFlies);

            var cold = Tank(10f);
            var d2 = Add(cold, PartKind.FruitDish, 0f, 0f);
            d2.Growth = 0.4f;
            Assert.IsTrue(FruitFlies.AddCulture(cold, out why), why);
            Live(cold, 600f);
            Assert.AreEqual(0, FruitFlies.Count(cold), "too cold to breed");
        }

        [Test]
        public void Culture_NeedsAFruitDish_AndFreshFruitStartsTheDishAgain()
        {
            var w = Tank();
            Assert.IsFalse(FruitFlies.AddCulture(w, out string why));
            StringAssert.Contains("fruit dish", why);
            var dish = Add(w, PartKind.FruitDish, 1f, 1f);
            Assert.IsTrue(FruitFlies.AddCulture(w, out why), why);
            Assert.GreaterOrEqual(w.Environment.Flies[w.Environment.CellIndex(1f, 1f)], FruitFlies.CultureSeed);
            dish.Growth = 1f;
            StringAssert.StartsWith("Spent", FruitFlies.Describe(dish));
            Assert.IsTrue(FruitFlies.FreshFruit(w, dish, out why), why);
            Assert.AreEqual(0f, dish.Growth);
            StringAssert.StartsWith("Fresh", FruitFlies.Describe(dish));
            Assert.IsFalse(FruitFlies.FreshFruit(w, Add(w, PartKind.Rock, -1f, -1f), out _));
        }

        [Test]
        public void RottingFruit_LeavesWasteOnTheSoil()
        {
            var w = Tank();
            var dish = Add(w, PartKind.FruitDish, 0f, 0f);
            dish.Growth = 0.6f;
            Assert.AreEqual(0f, w.Dirt);
            Live(w, 300f);
            Assert.Greater(w.Dirt, 0.3f);
            var env = w.Environment;
            Assert.Greater(env.Waste[env.CellIndex(0f, 0f)], env.Waste[env.CellIndex(2f, 2f)]);
        }

        [Test]
        public void HungryFrog_SnapsFliesOutOfTheSwarm()
        {
            // QA case LT-08: frogs eat the new feeder.
            var w = Tank(26f, 65f);
            var dish = Add(w, PartKind.FruitDish, 0f, 0f);
            dish.Growth = 0.4f;
            Assert.IsTrue(FruitFlies.AddCulture(w, out string why), why);
            for (int i = 0; i < w.Environment.Flies.Length; i++) if (w.Environment.Flies[i] > 0f) w.Environment.Flies[i] = 0.8f;
            int frog = w.AddFrog(1.2f, 0.6f);
            int id = w.Agents.Id[frog];
            w.Agents.Hunger[frog] = 0.8f;
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 60f);
            var brain = SystemOf<BrainSystem>(loop);
            Assert.Greater(brain.FlySnaps, 3, "it should have snapped at the flies");
            Assert.Less(w.Agents.Hunger[w.Agents.IndexOf(id)], 0.7f);
        }

        [Test]
        public void Froglet_PrefersFlies_ToACricket()
        {
            var w = Tank(26f, 65f);
            var dish = Add(w, PartKind.FruitDish, 0f, 0f);
            dish.Growth = 0.4f;
            Assert.IsTrue(FruitFlies.AddCulture(w, out string why), why);
            for (int i = 0; i < w.Environment.Flies.Length; i++) if (w.Environment.Flies[i] > 0f) w.Environment.Flies[i] = 0.8f;
            int frog = w.AddFrog(1.5f, 0f);
            var sp = SpeciesCatalog.FrogOf(w.Agents, frog);
            w.Agents.Growth[frog] = 0.5f * (sp.FrogletAt + sp.JuvenileAt);
            w.Agents.Stage[frog] = LifeStage.Froglet;
            w.Agents.Hunger[frog] = 0.8f;
            int id = w.Agents.Id[frog];
            w.AddInsect(2.3f, 0f, w.Random.Get("test"));
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 3f);
            int f = w.Agents.IndexOf(id);
            Assert.AreEqual(Goal.Eat, w.Agents.Goal[f]);
            Assert.AreEqual(BrainSystem.FlyPatch, w.Agents.TargetId[f], "the froglet goes for the flies, not the cricket");
        }

        [Test]
        public void Crickets_HideInLeafLitterByDay_WhereFrogsOnlySeeThemUpClose()
        {
            // QA case LT-06: crickets hide by day.
            var w = Tank(26f, 65f);
            w.DailyRhythm = true;
            w.Night = 0f;
            Add(w, PartKind.LeafLitter, 0f, 0f);
            Add(w, PartKind.CorkBark, 2f, -1.5f);
            var rng = w.Random.Get("test");
            for (int k = 0; k < 8; k++) w.AddInsect(-0.6f + 0.15f * k, 0.6f, rng);
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 60f);
            int hidden = 0;
            for (int i = 0; i < w.Agents.Count; i++)
                if (BrainSystem.HiddenInCover(w.Agents, i))
                {
                    hidden++;
                    Assert.IsTrue(w.Parts.CoverAt(w.Agents.TargetX[i], w.Agents.TargetZ[i], w.HalfSizeX, w.HalfSizeZ));
                }
            Assert.Greater(hidden, 2, "by day most crickets near the litter should be tucked into it");
        }

        [Test]
        public void HiddenCricket_IsMissedFromAfar_ButSeenUpClose()
        {
            var w = Tank(26f, 65f);
            w.DailyRhythm = true;
            w.Night = 0f;
            Add(w, PartKind.LeafLitter, 0f, 0f);
            int c = w.AddInsect(0f, 0f, w.Random.Get("test"));
            var a = w.Agents;
            a.TargetId[c] = -2; // in cover (see BrainSystem.CricketWander)
            a.Timer[c] = 60f;
            a.TargetX[c] = a.PosX[c];
            a.TargetZ[c] = a.PosZ[c];
            Assert.IsTrue(BrainSystem.HiddenInCover(a, c));
            int cricketId = a.Id[c];
            int far = w.AddFrog(2f, 0f);
            a.Hunger[far] = 0.8f;
            int farId = a.Id[far];
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 0.5f);
            Assert.AreNotEqual(cricketId, a.TargetId[a.IndexOf(farId)], "2 m away, a hidden cricket goes unseen");
            // Walk the frog right up to it.
            int f = a.IndexOf(farId);
            a.PosX[f] = a.PosX[a.IndexOf(cricketId)] + 0.3f;
            a.PosZ[f] = a.PosZ[a.IndexOf(cricketId)];
            a.TargetId[f] = 0;
            Run(loop, 0.2f);
            int ci = a.IndexOf(cricketId);
            Assert.IsTrue(ci < 0 || a.TargetId[a.IndexOf(farId)] == cricketId, "up close it is spotted (or already eaten)");
        }

        [Test]
        public void NewParts_HaveShapes_AndRottenFruitLooksDarker()
        {
            foreach (var kind in new[] { PartKind.LeafLitter, PartKind.CorkBark, PartKind.FruitDish })
            {
                Assert.IsTrue(NatureShapes.IsNatural(kind));
                var m = NatureShapes.Build(kind, 0);
                Assert.IsNotNull(m);
                Assert.Greater(m.TriangleCount, 20, kind.ToString());
            }
            Assert.IsTrue(Parts.Info(PartKind.LeafLitter).Cover);
            Assert.IsTrue(Parts.Info(PartKind.CorkBark).Cover);
            Assert.IsFalse(Walker.Solid(PartKind.LeafLitter), "frogs and the walker step over litter");

            float Fruit(MeshData m)
            {
                float sum = 0f; int n = 0;
                for (int i = 0; i < m.Tints.Length; i++) if (m.Paint[i] == 0f) { sum += m.Tints[i].X + m.Tints[i].Y + m.Tints[i].Z; n++; }
                return sum / n;
            }
            Assert.Less(Fruit(NatureShapes.FruitDish(NatureShapes.FruitSteps, 11)), Fruit(NatureShapes.FruitDish(0, 11)) * 0.8f);
        }

        [Test]
        public void FrozenSamples_V60HasNoFlies_V61HasASwarmOnItsDish()
        {
            var old = SaveSystem.FromBytes(System.Convert.FromBase64String(SaveCompatibilityTests.Version60Sample));
            Assert.IsFalse(old.Environment.AnyFlies);
            var w = SaveSystem.FromBytes(System.Convert.FromBase64String(SaveCompatibilityTests.Version61Sample));
            Assert.IsTrue(w.Environment.AnyFlies);
            PlacedPart dish = null;
            foreach (var p in w.Parts.All) if (p.Kind == PartKind.FruitDish) dish = p;
            Assert.IsNotNull(dish);
            Assert.Greater(dish.Growth, 0.45f);
            Assert.Greater(FruitFlies.At(w, dish.X, dish.Z), 0.2f);
        }

        [Test]
        public void Flies_AndFruitRot_SurviveSaveAndLoad()
        {
            var w = Tank();
            var dish = Add(w, PartKind.FruitDish, 0.5f, -0.5f);
            dish.Growth = 0.5f;
            Assert.IsTrue(FruitFlies.AddCulture(w, out string why), why);
            Live(w, 60f);
            float flies = w.Environment.Flies[w.Environment.CellIndex(0.5f, -0.5f)];
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.IsTrue(back.Environment.AnyFlies);
            Assert.AreEqual(flies, back.Environment.Flies[back.Environment.CellIndex(0.5f, -0.5f)], 1e-6f);
            PlacedPart loaded = null;
            foreach (var p in back.Parts.All) if (p.Kind == PartKind.FruitDish) loaded = p;
            Assert.IsNotNull(loaded);
            Assert.AreEqual(dish.Growth, loaded.Growth, 1f / 255f);
        }
    }
}
