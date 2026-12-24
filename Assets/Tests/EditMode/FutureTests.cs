using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Alternative reality, stage 6: the Hush, the visions, the Line and the last card.</summary>
    public class FutureTests
    {
        /// <summary>Stage 6 with a dream stone, and frogs that have a Spark from both parents if asked for.</summary>
        private static World Dreaming(int twins = 0)
        {
            var w = LateTank.At(6);
            w.Language.Step(w, 1f);
            for (int i = 0; i < twins; i++) SetTwin(w, i);
            for (int k = 0; k < TechState.Inventions; k++) w.Tech.Invented |= (ushort)(1 << k);
            return w;
        }

        private static void SetTwin(World w, int i)
        {
            var g = w.Agents.Genes[i];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 2);
            w.Agents.Genes[i] = g;
        }

        private static void WaitForOffers(World w)
        {
            for (int k = 0; k < 600 && w.Future.Offers.Count == 0; k++) w.Future.Step(w, 1f);
            Assert.That(w.Future.Offers.Count, Is.InRange(1, FutureState.OfferCount));
        }

        private static void Pick(World w, Vision v)
        {
            WaitForOffers(w);
            if (!w.Future.Offers.Contains(v)) w.Future.Offers.Add(v);
            Assert.IsTrue(w.Future.Choose(w, v));
            Assert.AreEqual(0, w.Future.VisionDone(w));
        }

        [Test]
        public void TheHush_CalmsAndComforts_ButNeverUpsets()
        {
            var w = Dreaming(4);
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++) { a.Stress[i] = i == 0 ? 0f : 0.6f; a.Social[i] = 0.8f; }
            w.Future.Step(w, 1f);
            Assert.AreEqual(4, w.Future.Hush.Count);
            Assert.AreEqual(0f, a.Stress[0]);
            for (int i = 1; i < 4; i++) { Assert.Less(a.Stress[i], 0.6f); Assert.AreEqual(0f, a.Social[i]); }
            Assert.AreEqual(0.6f, a.Stress[5]);
            Assert.AreEqual(0.8f, a.Social[5]);
            Assert.IsTrue(w.Future.HushFound);
        }

        [Test]
        public void OneFrogAlone_IsNotAHush()
        {
            var w = Dreaming(1);
            w.Future.Step(w, 1f);
            Assert.AreEqual(0, w.Future.Hush.Count);
            Assert.IsFalse(w.Future.HushFound);
        }

        [Test]
        public void TheStoneOffersFutures_AndOneCanComeTrue()
        {
            var w = Dreaming(2);
            w.Economy.Enabled = true;
            double money = w.Economy.Money;
            Pick(w, Vision.TwinSparks);
            Assert.AreEqual(0, w.Future.Offers.Count);
            SetTwin(w, 5);
            w.Future.Step(w, 1f);
            Assert.AreEqual(1, w.Future.VisionDone(w));
            SetTwin(w, 6);
            w.Future.Step(w, 1f);
            Assert.AreEqual(1, w.Future.Fulfilled);
            Assert.IsNull(w.Future.Current);
            Assert.Greater(w.Economy.Money, money);
            Assert.AreEqual(FutureState.VisionPoints, w.Future.Points);
        }

        [Test]
        public void EveryVision_CanBeFulfilled()
        {
            var w = Dreaming(2);
            Pick(w, Vision.Making);
            w.Culture.Styles[0].Made += FutureState.Target(Vision.Making);
            w.Future.Step(w, 1f);
            Pick(w, Vision.Words);
            w.Language.Learned += FutureState.Target(Vision.Words);
            w.Future.Step(w, 1f);
            Pick(w, Vision.Upright);
            for (int k = 0; k < FutureState.Target(Vision.Upright); k++) w.Tech.StandUp(w, w.Random.Get("tech"));
            w.Future.Step(w, 1f);
            Pick(w, Vision.Calm);
            for (int k = 0; k <= FutureState.Target(Vision.Calm) + 1; k++) w.Future.Step(w, 1f);
            Assert.AreEqual(4, w.Future.Fulfilled);
            Pick(w, Vision.Peace);
            var bond = w.Factions.Bond(w.Factions.Known[0].Id, w.Factions.Known[1].Id);
            bond.Allied = true;
            w.Future.Step(w, 1f);
            Assert.AreEqual(5, w.Future.Fulfilled);
        }

        [Test]
        public void AVisionLeftAlone_FadesAndCostsNothing()
        {
            var w = Dreaming();
            Pick(w, Vision.Words);
            int points = w.Goals.BonusPoints;
            for (int k = 0; k <= FutureState.VisionSeconds; k++) w.Future.Step(w, 1f);
            Assert.IsNull(w.Future.Current);
            Assert.AreEqual(0, w.Future.Fulfilled);
            Assert.AreEqual(points, w.Goals.BonusPoints);
            WaitForOffers(w);
        }

        [Test]
        public void TheLine_GuidesEggs_UntilFiveShowTheTrait_ThenTheLastCardComes()
        {
            var w = Dreaming();
            var s = w.Future;
            var f = w.Factions.Known[0];
            Assert.IsFalse(s.StartLine(w, f, Mutation.Teeth), "nobody carries it");
            int parent = w.Agents.IndexOf(f.Leader);
            var g = w.Agents.Genes[parent];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, 1);
            w.Agents.Genes[parent] = g;
            Assert.IsTrue(s.StartLine(w, f, Mutation.Teeth));

            int guided = 0;
            int egg = w.AddFrog(0f, 0f, f.Species, Sex.Male);
            for (int k = 0; k < 200; k++)
            {
                var e = w.Agents.Genes[egg];
                e.Alleles = Mutations.WithCopies(e.Alleles, Mutation.Teeth, 0);
                w.Agents.Genes[egg] = e;
                s.Guide(w, egg, parent, -1);
                if (Mutations.Copies(w.Agents.Genes[egg].Alleles, Mutation.Teeth) == 1) guided++;
            }
            Assert.That(guided / 200f, Is.EqualTo(FutureState.LineChance).Within(0.12f));

            s.Fulfilled = FutureState.VisionsToEnd;
            int made = 0;
            foreach (var kv in w.Factions.FamilyOf)
            {
                int i = kv.Value == f.Id ? w.Agents.IndexOf(kv.Key) : -1;
                if (i < 0 || made++ >= FutureState.LineTarget) continue;
                g = w.Agents.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, 2);
                w.Agents.Genes[i] = g;
            }
            s.Step(w, 1f);
            Assert.AreEqual(0, s.LineFaction);
            Assert.AreEqual(1, s.Lines.Count);
            StringAssert.Contains(f.Name, s.Lines[0]);
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.Epilogue));
        }

        [Test]
        public void TheFutureSavesAndLoads_AndGoesOnTheSame()
        {
            var w = Dreaming(3);
            var f = w.Factions.Known[0];
            Assert.IsTrue(w.Future.StartLine(w, f, Mutation.Spark) || FutureState.LineChoices(w, f).Count == 0);
            Pick(w, Vision.Calm);
            w.Future.Lines.Add("Teeth, kept by nobody");
            byte[] bytes = SaveSystem.ToBytes(w);
            var copy = SaveSystem.FromBytes(bytes);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(copy));
            Assert.AreEqual(Vision.Calm, copy.Future.Current);
            Assert.AreEqual(1, copy.Future.Lines.Count);
        }
    }
}
