using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 7 part 1: Alternative reality's base: awakening a tank, the Spark, leaps and the Era meter.</summary>
    public class AwakeningTests
    {
        private static World Tank() => World.CreateStarterTank(808, 6, 30);

        private static void Wait(World w, double seconds, params ISimSystem[] systems)
        {
            var loop = new SimulationLoop(w);
            foreach (var s in systems) loop.AddSystem(s);
            for (int k = 0; k < seconds * 4; k++) loop.Advance(0.25);
        }

        private static int Sparked(World w)
        {
            AwakeningState.CountSparked(w, out _, out int sparked);
            int young = 0;
            for (int i = 0; i < w.Agents.Count; i++)
                if (w.Agents.Kind[i] == AgentKind.Frog && w.Agents.Stage[i] < LifeStage.Juvenile && AwakeningState.HasSpark(w.Agents, i)) young++;
            return sparked + young;
        }

        [Test]
        public void ANormalTank_NeverWakesUp()
        {
            var w = Tank();
            Wait(w, 3600, new AwakeningSystem());
            Assert.IsFalse(w.Awakening.On);
            Assert.AreEqual(0, w.Awakening.Leaps);
            Assert.AreEqual(0, Sparked(w));
        }

        [Test]
        public void TheSpark_NeverComesAsAnOrdinaryMutation()
        {
            var rng = new SeededRandom(5, 7);
            for (int k = 0; k < 5000; k++)
            {
                Mutations.AddRandom(0u, rng, out var picked);
                Assert.AreNotEqual(Mutation.Spark, picked);
            }
        }

        [Test]
        public void Awakening_ShowsTheWink_ThenTheFirstLeapComesWithinMinutes()
        {
            var w = Tank();
            AwakeningState.Start(w);
            Assert.IsTrue(w.Awakening.On);
            Assert.AreEqual(AwakeningCard.Prologue, w.Awakening.PendingCard.Id);
            Assert.AreEqual(0, w.Awakening.Stage);
            w.Awakening.Dismiss();

            Wait(w, 20 * 60, new AwakeningSystem());
            Assert.GreaterOrEqual(w.Awakening.Leaps, 1, "a first leap within 20 minutes");
            Assert.AreEqual(1, w.Awakening.Stage, "Sudden leaps");
            Assert.GreaterOrEqual(w.Awakening.FirstLeapTime, 0.0);
            Assert.AreEqual(1, Sparked(w));
            Assert.AreEqual(AwakeningCard.FirstLeap, w.Awakening.PendingCard.Id);
            Assert.IsTrue((w.DiscoveredMutations & (1 << (int)Mutation.Spark)) != 0, "the Spark is in the catalogue now");
            Assert.IsTrue(w.Moments.Highlights.Exists(h => h.Kind == HighlightKind.Leap), "a highlight ping to fly to");
        }

        [Test]
        public void InAStoryTank_PipWakesFirst()
        {
            var w = Story.Start(42);
            w.Story.Ended = true;
            AwakeningState.Start(w);
            Assert.AreEqual(w.Story.PipId, w.Awakening.FirstFrog);
            w.Awakening.Charge = w.Awakening.NextLeap;
            Assert.IsTrue(w.Awakening.Leap(w));
            int pip = w.Agents.IndexOf(w.Story.PipId);
            Assert.IsTrue(AwakeningState.HasSpark(w.Agents, pip));
            StringAssert.Contains(SpeciesCatalog.FrogName(w.Story.PipId), w.Awakening.Fill("{pip}"));
        }

        [Test]
        public void LaterLeaps_AreLongCalmStretchesApart()
        {
            var w = Tank();
            AwakeningState.Start(w);
            w.Awakening.Charge = w.Awakening.NextLeap;
            Wait(w, 1, new AwakeningSystem());
            Assert.AreEqual(1, w.Awakening.Leaps);
            Assert.GreaterOrEqual(w.Awakening.NextLeap, AwakeningState.LeapMin);
            Assert.GreaterOrEqual(w.Awakening.SecondsToLeap(w), AwakeningState.LeapMin / 2.5f, "no sooner than about twelve minutes even in a great tank");
        }

        [Test]
        public void ChaosMode_DoublesHowFastLeapsCome()
        {
            var w = Tank();
            AwakeningState.Start(w);
            float calm = w.Awakening.LeapRate(w);
            w.Chaos = true;
            Assert.AreEqual(calm * 2f, w.Awakening.LeapRate(w), 1e-4f);
        }

        [Test]
        public void TheSpark_IsDominant_AndPassesToTheYoung()
        {
            uint parent = Mutations.WithCopies(0u, Mutation.Spark, 1);
            Assert.IsTrue(Mutations.Shows(Mutations.Visible(parent), Mutation.Spark), "one copy is enough");
            var rng = new SeededRandom(9, 11);
            int sparked = 0;
            for (int k = 0; k < 1000; k++)
                if (Mutations.Shows(Mutations.Visible(Mutations.Inherit(parent, 0u, rng)), Mutation.Spark)) sparked++;
            Assert.That(sparked, Is.InRange(400, 600), "about half the young of one sparked parent");
        }

        [Test]
        public void ASparkedFrog_HasAGlintInItsEyes()
        {
            var plain = Genome.Default;
            var sparked = plain;
            sparked.Alleles = Mutations.WithCopies(0u, Mutation.Spark, 1);
            var sp = SpeciesCatalog.Frog;
            var a = FrogSkin.For(sp, plain, 1, false).Iris;
            var b = FrogSkin.For(SpeciesCatalog.FrogFor(0, sparked), sparked, 1, false).Iris;
            Assert.Greater(b.B, a.B, "a paler, bluer glint");
        }

        [Test]
        public void AQuarterSparked_OpensCulture()
        {
            var w = Tank();
            AwakeningState.Start(w);
            w.Awakening.Dismiss();
            w.Awakening.Charge = w.Awakening.NextLeap;
            Wait(w, 1, new AwakeningSystem());
            w.Awakening.Dismiss();
            Assert.Less(AwakeningState.CultureProgress(w), 1f);

            // Spark every grown frog by hand (at least four of them).
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile) continue;
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 1);
                a.Genes[i] = g;
                n++;
            }
            Assume.That(n, Is.GreaterThanOrEqualTo(AwakeningState.CultureMinSparked));
            Assert.AreEqual(1f, AwakeningState.CultureProgress(w));
            Wait(w, 1, new AwakeningSystem());
            Assert.AreEqual(AwakeningCard.CultureReady, w.Awakening.PendingCard.Id);
        }

        [Test]
        public void AnAwakeTank_SavesAndLoads_AndPlaysOnTheSame()
        {
            var w = Tank();
            AwakeningState.Start(w);
            Wait(w, 600, new AwakeningSystem());
            var copy = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.IsTrue(copy.Awakening.On);
            Assert.AreEqual(w.Awakening.Leaps, copy.Awakening.Leaps);
            Assert.AreEqual(w.Awakening.Charge, copy.Awakening.Charge);
            Assert.AreEqual(w.Awakening.CardsSeen, copy.Awakening.CardsSeen);

            Wait(w, 900, new AwakeningSystem());
            Wait(copy, 900, new AwakeningSystem());
            Assert.AreEqual(w.Awakening.Leaps, copy.Awakening.Leaps);
            Assert.AreEqual(w.Awakening.Charge, copy.Awakening.Charge, 1e-3f);
        }
    }
}
