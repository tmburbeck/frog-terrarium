using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Alternative reality, stage 5: inventions, ages, building sites and frogs that walk upright.</summary>
    public class TechTests
    {
        /// <summary>Puts the builders in their places until something is finished.</summary>
        internal static void BuildOne(World w, int most = 2000)
        {
            var s = w.Tech;
            int built = s.Built.Count;
            var a = w.Agents;
            for (int k = 0; k < most && s.Built.Count == built; k++)
            {
                for (int i = 0; i < a.Count; i++)
                {
                    a.Goal[i] = Goal.Wander;
                    a.Stress[i] = a.Hunger[i] = a.Thirst[i] = 0f;
                    if (s.PlaceFor(a.Id[i], out float x, out float z, out _, out _)) { a.PosX[i] = x; a.PosZ[i] = z; }
                }
                s.Step(w, 1f);
            }
            Assert.AreEqual(built + 1, s.Built.Count, "they finished something");
        }

        [Test]
        public void WordsAndWorks_OpenTheStage()
        {
            var w = LateTank.At(4);
            w.Language.Learned = TechState.WordsNeeded;
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(4, w.Awakening.Stage, "they have to be good with their hands too");
            w.Culture.Styles[0].Made = TechState.WorksNeeded;
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(5, w.Awakening.Stage);
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.TechReady));
        }

        [Test]
        public void TwoInventionsMakeAnAge_UpToTheThinkingMachine()
        {
            var w = LateTank.At(5);
            var s = w.Tech;
            s.Copies = false;
            for (int k = 0; k < 8; k++)
            {
                Assert.AreEqual((TechAge)(k / 2), s.Age);
                Assert.IsFalse(s.CanWorkOn(w, Invention.DreamStone));
                BuildOne(w);
                w.Awakening.Dismiss();
                Assert.AreEqual(k + 1, TankBuild.Bits(s.Invented));
            }
            Assert.IsTrue(s.Has(Invention.ThinkingMachine));
            Assert.IsTrue(s.Electric);
            foreach (var b in s.Built) Assert.IsTrue(TechState.IsFrogBuilt(w.Parts.Find(b.PartId).Kind));
            for (int k = 0; k < 8; k++) Assert.Greater(s.Inventor[k], 0);
            Assert.AreEqual(8 * TechState.InventionPoints + 4 * TechState.AgePoints, s.Points);
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.IronAge));
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.ModernAge));
            TechState.CountUpright(w, out _, out int upright);
            Assert.Greater(upright, 0, "the Iron age brings a first frog on two legs");
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(6, w.Awakening.Stage);
            Assert.IsTrue(s.CanWorkOn(w, Invention.DreamStone));
        }

        [Test]
        public void ThePlayer_PicksWhatAndWhere()
        {
            var w = LateTank.At(5);
            var s = w.Tech;
            s.Ask(w, Invention.Computer);
            Assert.AreEqual(0, s.Want, "not in the stone age");
            s.Ask(w, Invention.Hut);
            var f = w.Factions.Known[0];
            Assert.IsTrue(s.PickSpot(w, f.X, f.Z, out string why), why);
            BuildOne(w);
            Assert.IsTrue(s.Has(Invention.Hut));
            var p = w.Parts.Find(s.Built[0].PartId);
            Assert.Less(Math.Abs(p.X - f.X) + Math.Abs(p.Z - f.Z), 5.1f);
            Assert.AreEqual(0, s.Want);
            Assert.IsFalse(s.SpotSet);
        }

        [Test]
        public void LendingAHand_CostsMoneyAndSavesAQuarter()
        {
            var w = LateTank.At(5);
            var s = w.Tech;
            Assert.IsFalse(s.LendHand(w, out _), "nothing to help with");
            for (int k = 0; k < 60 && s.Project == null; k++) s.Step(w, 1f);
            Assert.IsNotNull(s.Project);
            w.Economy.Enabled = true;
            w.Economy.Money = 0;
            Assert.IsFalse(s.LendHand(w, out string why));
            Assert.IsNotEmpty(why);
            w.Economy.Money = 100;
            float before = s.ShareDone(s.Project.What);
            Assert.IsTrue(s.LendHand(w, out why), why);
            Assert.AreEqual(before + TechState.HandShare, s.ShareDone(s.Project.What), 1e-3f);
            Assert.AreEqual(100 - TechState.HandCost, w.Economy.Money, 0.01);
            Assert.IsFalse(s.LendHand(w, out _), "a rest in between");
        }

        [Test]
        public void WorkIsKept_WhenTheBuildersGoAway()
        {
            var w = LateTank.At(5);
            var s = w.Tech;
            for (int k = 0; k < 60 && s.Project == null; k++) s.Step(w, 1f);
            var what = s.Project.What;
            s.Done[(int)what] = 30f;
            for (int i = 0; i < w.Agents.Count; i++) w.Agents.Goal[i] = Goal.Eat;
            for (int k = 0; k <= TechState.GiveUpSeconds + 1 && s.Project != null; k++) s.Step(w, 1f);
            Assert.IsNull(s.Project);
            Assert.AreEqual(30f, s.Done[(int)what], 1e-3f);
        }

        [Test]
        public void UprightRunsInTheFamily_AndIsNeverRandom()
        {
            var w = LateTank.At(5);
            Assert.IsTrue(w.Tech.StandUp(w, w.Random.Get("tech")));
            TechState.CountUpright(w, out int grown, out int upright);
            Assert.AreEqual(16, grown);
            Assert.AreEqual(1, upright);
            Assert.GreaterOrEqual((int)Mutation.Upright, Mutations.RandomCount);
            Assert.IsTrue((w.DiscoveredMutations & (1 << (int)Mutation.Upright)) != 0);
        }

        [Test]
        public void OnlyFrogsCanBuildThem_AndTheyDontPay()
        {
            for (int k = 0; k < TechState.Inventions; k++)
            {
                var kind = TechState.KindOf((Invention)k);
                Assert.IsTrue(Parts.FrogsOnly(kind));
                Assert.AreEqual((Invention)k, TechState.InventionOf(kind));
                Assert.IsNotEmpty(TechState.Effects[k]);
            }
        }

        [Test]
        public void TechSavesAndLoads_AndGoesOnTheSame()
        {
            var w = LateTank.At(5);
            BuildOne(w);
            for (int k = 0; k < 600 && w.Tech.Project == null; k++) w.Tech.Step(w, 1f);
            Assert.IsNotNull(w.Tech.Project);
            w.Tech.PickSpot(w, 1f, 1f, out _);
            byte[] bytes = SaveSystem.ToBytes(w);
            var copy = SaveSystem.FromBytes(bytes);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(copy));
            for (int k = 0; k < 900; k++) { w.Tech.Step(w, 1f); copy.Tech.Step(copy, 1f); }
            CollectionAssert.AreEqual(SaveSystem.ToBytes(w), SaveSystem.ToBytes(copy));
        }

        [Test]
        public void InTheRealSimulation_TheyInventByThemselves()
        {
            var w = LateTank.At(5);
            LateTank.Play(w, 15 * 60);
            Assert.GreaterOrEqual(TankBuild.Bits(w.Tech.Invented), 2, "stone tools and a hut within a quarter of an hour");
        }
    }
}
