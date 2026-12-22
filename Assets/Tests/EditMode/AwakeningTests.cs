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
            Assert.AreEqual(2, w.Awakening.Stage, "stage 2 is open");
            w.Awakening.Dismiss();
            Wait(w, 5, new AwakeningSystem());
            Assert.IsNull(w.Awakening.PendingCard, "the card shows once");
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

        // ---------------------------------------------------------------- part 2: clever sparked frogs

        private static void Spark(World w, int i)
        {
            var g = w.Agents.Genes[i];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 1);
            w.Agents.Genes[i] = g;
        }

        private static void Rested(World w)
        {
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                a.Hunger[i] = 0f; a.Thirst[i] = 0f; a.Fatigue[i] = 0f;
            }
        }

        [Test]
        public void AtNight_SparkedFrogsGatherInACircle_RoundTheFirstToWake()
        {
            var w = World.CreateStarterTank(909, 8, 0);
            AwakeningState.Start(w);
            w.Awakening.Charge = w.Awakening.NextLeap;
            Assert.IsTrue(w.Awakening.Leap(w));
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
                if (a.Kind[i] == AgentKind.Frog && a.Stage[i] >= LifeStage.Juvenile) { Spark(w, i); n++; }
            Assume.That(n, Is.GreaterThanOrEqualTo(BrainSystem.CircleMin));
            w.Night = 1f;
            var brain = new BrainSystem();
            var loop = new SimulationLoop(w);
            loop.AddSystem(brain);
            loop.AddSystem(new MovementSystem());
            for (int k = 0; k < 90 * 4; k++) { Rested(w); loop.Advance(0.25); }

            int leader = a.IndexOf(w.Awakening.FirstFrog);
            Assert.IsTrue(brain.InCircle(w.Awakening.FirstFrog));
            float r = System.Math.Min(1.2f, 0.25f + 0.05f * n);
            int onRing = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (i == leader || !brain.InCircle(a.Id[i])) continue;
                float dx = a.PosX[i] - a.PosX[leader], dz = a.PosZ[i] - a.PosZ[leader];
                float d = (float)System.Math.Sqrt(dx * dx + dz * dz);
                if (System.Math.Abs(d - r) < 0.25f) onRing++;
            }
            Assert.GreaterOrEqual(onRing, 2, "frogs sitting in a ring round the first to wake");
            Assert.IsTrue(w.Moments.Highlights.Exists(h => h.Kind == HighlightKind.NightCircle));

            w.Night = 0f;
            loop.Advance(0.25);
            Assert.IsFalse(brain.InCircle(w.Awakening.FirstFrog), "no circle by day");
        }

        [Test]
        public void InANormalTank_ThereIsNoNightCircle()
        {
            var w = World.CreateStarterTank(909, 8, 0);
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Frog) Spark(w, i); // even with the Spark (not possible in play)
            w.Night = 1f;
            var brain = new BrainSystem();
            var loop = new SimulationLoop(w);
            loop.AddSystem(brain);
            loop.Advance(0.25);
            for (int i = 0; i < a.Count; i++) Assert.IsFalse(brain.InCircle(a.Id[i]));
        }

        [Test]
        public void AHungrySparkedFrog_HeadsForWhereTheCricketsAre()
        {
            var w = World.CreateStarterTank(910, 0, 0);
            AwakeningState.Start(w);
            float half = w.HalfSizeX;
            int f = w.AddFrog(-half + 1f, 0f);
            Spark(w, f);
            var rng = new SeededRandom(3, 5);
            for (int k = 0; k < 6; k++) w.AddInsect(-half + 1f + BrainSystem.ThinkAhead + rng.Range(-0.3f, 0.3f), rng.Range(-0.3f, 0.3f), rng);
            var a = w.Agents;
            a.Hunger[f] = 1f; a.Thirst[f] = 0f; a.Fatigue[f] = 0f;
            float sense = SpeciesCatalog.FrogOf(a, f).SenseRadius;
            Assume.That(BrainSystem.ThinkAhead - 0.6f, Is.GreaterThan(sense), "the crickets are out of sight");

            var loop = new SimulationLoop(w);
            loop.AddSystem(new BrainSystem());
            loop.Advance(0.25);
            Assert.AreEqual(Goal.Eat, a.Goal[f]);
            Assert.Greater(a.TargetX[f], a.PosX[f] + BrainSystem.ThinkAhead - 1f, "it heads for the crickets, not anywhere");
        }

        [Test]
        public void SparkedFrogs_LookBackAtYou_NowAndThen_ForAWholeWindow()
        {
            int looking = 0, windows = 0;
            for (int id = 1; id <= 50; id++)
                for (int k = 0; k < 40; k++)
                {
                    float start = k * FrogMoves.LookWindow - id * 1.37f;
                    bool look = FrogMoves.LooksAtYou(start + 0.1f, id);
                    Assert.AreEqual(look, FrogMoves.LooksAtYou(start + FrogMoves.LookWindow - 0.1f, id), "the same all through a window");
                    windows++;
                    if (look) looking++;
                }
            Assert.That(looking / (float)windows, Is.InRange(0.12f, 0.28f), "about one window in five");
        }
    }
}
