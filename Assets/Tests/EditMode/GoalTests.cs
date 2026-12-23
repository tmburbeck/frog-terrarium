using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 9 part 1: the goal board, the bigger pack of choice cards and orders that need breeding.</summary>
    public class GoalTests
    {
        private static World Tank(bool money = false, ulong seed = 909)
        {
            var w = World.CreateStarterTank(seed, 8, 30);
            if (money) w.Economy.StartMoneyMode();
            return w;
        }

        private static TankGoal Give(World w, TankGoalKind kind, int target, int a = 0, int b = 0)
        {
            var g = new TankGoal { Kind = kind, Target = target, A = (byte)a, B = (byte)b, SinceId = w.Agents.NextId };
            w.Goals.Active[(int)g.Size] = g;
            return g;
        }

        private static PlacedPart Place(World w, PartKind kind, float x, float z)
        {
            var placed = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = 200, G = 80, B = 60 }, w.Terrain, out string why);
            Assert.IsNotNull(placed, why);
            return placed;
        }

        /// <summary>A grown frog that hatched here just now.</summary>
        private static int Bred(World w, byte species = 0)
        {
            int i = w.AddFrog(0f, 0f, species, Sex.Female);
            w.Agents.MotherId[i] = 1;
            return i;
        }

        [Test]
        public void Board_OffersThreeDifferentGoalsOfEachSize([Values(false, true)] bool money)
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var w = Tank(money, seed);
                w.Goals.Refresh(w);
                for (int s = 0; s < GoalBoard.Sizes; s++)
                {
                    Assert.AreEqual(GoalBoard.OffersEach, w.Goals.Offers[s].Count, (GoalSize)s + " seed " + seed);
                    var kinds = new HashSet<TankGoalKind>();
                    foreach (var g in w.Goals.Offers[s])
                    {
                        Assert.IsTrue(kinds.Add(g.Kind), "three different kinds");
                        Assert.AreEqual((GoalSize)s, g.Size);
                        Assert.IsNotEmpty(g.Describe(w));
                        Assert.IsTrue(g.DetailsFit);
                        Assert.Less(GoalBoard.Measure(w, g), g.Target, g.Describe(w) + " is already true");
                    }
                }
            }
        }

        [Test]
        public void EveryGoalKind_HasAWordingAndAMeasure()
        {
            var w = Tank();
            foreach (TankGoalKind kind in Enum.GetValues(typeof(TankGoalKind)))
            {
                var g = new TankGoal { Kind = kind, Target = 2, A = 0, B = 1 };
                Assert.IsNotEmpty(g.Describe(w), kind.ToString());
                Assert.IsNotNull(g.Hint());
                Assert.GreaterOrEqual(GoalBoard.Measure(w, g), 0f);
            }
        }

        [Test]
        public void PickingAGoal_KeepsItUntilItIsDone_AndPuttingItAsideIsFree()
        {
            var w = Tank(true);
            w.Goals.Refresh(w);
            var wanted = w.Goals.Offers[1][2];
            Assert.IsFalse(w.Goals.Pick(w, GoalSize.Session, 7), "no such offer");
            Assert.IsTrue(w.Goals.Pick(w, GoalSize.Session, 2));
            Assert.AreSame(wanted, w.Goals.Active[1]);
            Assert.AreEqual(0, w.Goals.Offers[1].Count);
            Assert.IsFalse(w.Goals.Pick(w, GoalSize.Session, 0), "one at a time");
            double money = w.Economy.Money;
            float reputation = w.Economy.Reputation;
            w.Goals.PutAside(w, GoalSize.Session);
            Assert.IsNull(w.Goals.Active[1]);
            Assert.AreEqual(GoalBoard.OffersEach, w.Goals.Offers[1].Count);
            Assert.IsTrue(w.Goals.Offers[1].TrueForAll(g => g.Kind != wanted.Kind), "something else this time");
            Assert.AreEqual(money, w.Economy.Money);
            Assert.AreEqual(reputation, w.Economy.Reputation);
        }

        [Test]
        public void FinishingAGoal_Pays_AndOffersMore()
        {
            var w = Tank(true);
            double money = w.Economy.Money;
            int research = w.Economy.ResearchPoints;
            long xp = w.Build.Xp;
            Give(w, TankGoalKind.PartKinds, 2);
            Place(w, PartKind.Slab, 0f, 0f);
            w.Goals.Update(w, 1f);
            Assert.AreEqual(1f, w.Goals.Active[0].Progress);
            Place(w, PartKind.Hide, 2f, 2f);
            w.Goals.Update(w, 1f);
            Assert.IsNull(w.Goals.Active[0]);
            Assert.AreEqual(1, w.Goals.Finished[0]);
            Assert.AreEqual(GoalBoard.OffersEach, w.Goals.Offers[0].Count);
            Assert.Greater(w.Economy.Money, money);
            Assert.AreEqual(research + GoalBoard.Research[0], w.Economy.ResearchPoints);
            Assert.GreaterOrEqual(w.Build.Xp, xp + GoalBoard.Xp[0]);
        }

        [Test]
        public void Sandbox_GoalsCountTowardTheRankOnly()
        {
            var w = Tank();
            double money = w.Economy.Money;
            Assert.AreEqual("New keeper", w.Goals.Rank);
            for (int k = 0; k < 5; k++)
            {
                Give(w, TankGoalKind.PartKinds, 1);
                if (k == 0) Place(w, PartKind.Slab, 0f, 0f);
                w.Goals.Update(w, 1f);
            }
            Assert.AreEqual(5, w.Goals.Points);
            Assert.AreEqual("Frog friend", w.Goals.Rank);
            Assert.AreEqual(10, w.Goals.ToNextRank);
            Assert.AreEqual(money, w.Economy.Money);
        }

        [Test]
        public void BreedingGoals_OnlyCountFrogsHatchedAfterThePick()
        {
            var w = Tank();
            int early = Bred(w);
            var g = w.Agents.Genes[early];
            g.Morphs = Morphs.WithCopies(0, Morph.Golden, 2);
            w.Agents.Genes[early] = g;
            Give(w, TankGoalKind.BreedMorph, 1, (int)Morph.Golden);
            w.Goals.Update(w, 1f);
            Assert.IsNotNull(w.Goals.Active[1], "that one was already here");

            int bought = w.AddFrog(1f, 1f, 0, Sex.Male);
            w.Agents.Genes[bought] = g;
            w.Goals.Update(w, 1f);
            Assert.IsNotNull(w.Goals.Active[1], "a frog from the shop is not bred");

            w.Agents.Genes[Bred(w)] = g;
            w.Goals.Update(w, 1f);
            Assert.IsNull(w.Goals.Active[1]);
            Assert.AreEqual(1, w.Goals.Finished[1]);
        }

        [Test]
        public void FamilyGoal_KeepsCountingWhenAFrogMovesOn()
        {
            var w = Tank();
            Give(w, TankGoalKind.Family, 3);
            Bred(w); int last = Bred(w);
            w.Goals.Update(w, 1f);
            w.Agents.RemoveAt(last);
            w.Goals.Update(w, 1f);
            Assert.AreEqual(2f, w.Goals.Active[1].Progress);
        }

        [Test]
        public void PhotoGoal_WantsTheRightMomentAndTwoStars()
        {
            var w = Tank();
            Give(w, TankGoalKind.Photo, 1, (int)ShotMoment.Leaping);
            w.Goals.NotePhoto(w, ShotMoment.Leaping, 1);
            w.Goals.NotePhoto(w, ShotMoment.Sleeping, 3);
            Assert.AreEqual(0, w.Goals.FinishedTotal);
            w.Goals.NotePhoto(w, ShotMoment.Leaping, 2);
            Assert.AreEqual(1, w.Goals.FinishedTotal);
        }

        [Test]
        public void HappyMix_StartsOverWhenTheSpeciesGo()
        {
            var w = Tank();
            var g = Give(w, TankGoalKind.HappyMix, 10, RequestBoard.SpeciesPresent(w));
            Assert.GreaterOrEqual(TankHealth.Compute(w).Score, GoalBoard.HappyScore, "the starter tank is a healthy one");
            for (int k = 0; k < 60; k++) w.Goals.Update(w, 1f);
            Assert.AreEqual(1f, g.Progress, 0.01f);
            g.A++;
            w.Goals.Update(w, 1f);
            Assert.AreEqual(0f, g.Progress);
        }

        [Test]
        public void OffersThatCameTrue_AreSwapped()
        {
            var w = Tank();
            w.Goals.Offers[0].Add(new TankGoal { Kind = TankGoalKind.PartKinds, Target = 1 });
            Place(w, PartKind.Slab, 0f, 0f);
            w.Goals.Refresh(w);
            Assert.AreEqual(GoalBoard.OffersEach, w.Goals.Offers[0].Count);
            Assert.IsFalse(w.Goals.Offers[0].Exists(g => g.Kind == TankGoalKind.PartKinds && g.Target == 1));
        }

        [Test]
        public void BreedingOff_OffersNoBreedingGoals()
        {
            var w = Tank();
            w.BreedingEnabled = false;
            var rng = new SeededRandom(5);
            foreach (GoalSize size in Enum.GetValues(typeof(GoalSize)))
            {
                var list = GoalBoard.Possible(w, size, rng);
                Assert.IsNotEmpty(list, size.ToString());
                foreach (var g in list)
                    Assert.That(g.Kind, Is.Not.EqualTo(TankGoalKind.BreedMorph).And.Not.EqualTo(TankGoalKind.Family)
                        .And.Not.EqualTo(TankGoalKind.BreedHybrid).And.Not.EqualTo(TankGoalKind.Lineage).And.Not.EqualTo(TankGoalKind.Register));
            }
        }

        [Test]
        public void EarlyStoryAndScenarios_HaveNoGoalBoard()
        {
            var story = Story.Start(12);
            story.Goals.Refresh(story);
            Assert.IsTrue(story.Goals.Blank);
            var scenario = Scenarios.Start(Scenarios.All[0]);
            scenario.Goals.Refresh(scenario);
            Assert.IsTrue(scenario.Goals.Blank);
        }

        [Test]
        public void OwnGoals_AreTrimmedAndLimited()
        {
            var b = new GoalBoard();
            Assert.IsFalse(b.AddOwn("   "));
            Assert.IsTrue(b.AddOwn("  Build a castle  "));
            Assert.AreEqual("Build a castle", b.Own[0]);
            Assert.IsTrue(b.AddOwn(new string('x', 200)));
            Assert.AreEqual(GoalBoard.MaxOwnLength, b.Own[1].Length);
            while (b.Own.Count < GoalBoard.MaxOwn) Assert.IsTrue(b.AddOwn("more"));
            Assert.IsFalse(b.AddOwn("one too many"));
            b.RemoveOwn(0);
            Assert.AreEqual(GoalBoard.MaxOwn - 1, b.Own.Count);
        }

        [Test]
        public void Goals_SurviveSaveAndLoad()
        {
            var w = Tank(true);
            w.Goals.Refresh(w);
            Assert.IsTrue(w.Goals.Pick(w, GoalSize.Long, 1));
            w.Goals.Active[2].Progress = 0.5f;
            w.Goals.Finished[1] = 4;
            w.Goals.AddOwn("Name every frog");
            byte[] bytes = SaveSystem.ToBytes(w);
            var back = SaveSystem.FromBytes(bytes);
            Assert.AreEqual(w.Goals.Active[2].Describe(w), back.Goals.Active[2].Describe(back));
            Assert.AreEqual(0.5f, back.Goals.Active[2].Progress);
            Assert.AreEqual(w.Goals.Active[2].SinceId, back.Goals.Active[2].SinceId);
            Assert.AreEqual(3, back.Goals.Offers[0].Count);
            Assert.AreEqual(w.Goals.Offers[0][1].Describe(w), back.Goals.Offers[0][1].Describe(back));
            Assert.AreEqual(4, back.Goals.Finished[1]);
            Assert.AreEqual("Name every frog", back.Goals.Own[0]);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(back));
        }

        [Test]
        public void DamagedGoals_AreRefused()
        {
            var w = Tank();
            Give(w, TankGoalKind.WholeTheme, 5, 250);
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(SaveSystem.ToBytes(w)));
        }

        // ------------------------------------------------------------------ choice cards

        [Test]
        public void ChoiceCards_ComeOnceEachBeforeAnyRepeats()
        {
            var w = Tank(true);
            w.Economy.Money = 100000f;
            var seen = new HashSet<ChoiceKind>();
            // The awakened cards need an awakened tank, the reporter only comes for a star, and the jar of eggs only if there is water.
            int pack = (int)ChoiceKind.FrogGift - 1 - (w.FindWater(new SeededRandom(1), out _, out _) ? 0 : 1);
            for (int k = 0; k < pack; k++)
            {
                w.Moments.ChoiceTimer = 0f;
                w.Moments.UpdateChoices(w, 1f);
                Assert.IsNotNull(w.Moments.Pending);
                Assert.IsTrue(seen.Add(w.Moments.Pending.Kind), w.Moments.Pending.Kind + " came twice");
                w.Moments.Answer(w, 1);
            }
        }

        [Test]
        public void JarOfEggs_AndTheBreeder_BringHiddenGenes()
        {
            var w = Tank(true);
            w.Economy.Money = 500f;
            int before = w.Agents.Count;
            w.Moments.Pending = new Choice { Kind = ChoiceKind.TravellingBreeder, A = 2, Expires = 1000.0 };
            w.Moments.Answer(w, 0);
            Assert.AreEqual(before + 1, w.Agents.Count);
            Assert.AreEqual(500f - MomentBoard.BreederCost, w.Economy.Money, 0.01);
            var genes = w.Agents.Genes[w.Agents.Count - 1];
            int copies = 0;
            for (int m = 0; m < Morphs.Count; m++) copies += Morphs.Copies(genes.Morphs, (Morph)m);
            Assert.GreaterOrEqual(copies, 2);

            Assert.IsTrue(w.FindWater(new SeededRandom(1), out _, out _), "the starter tank has a pool");
            before = w.Agents.Count;
            w.Moments.Pending = new Choice { Kind = ChoiceKind.MysteryEggs, A = 0, Expires = 1000.0 };
            w.Moments.Answer(w, 0);
            Assert.AreEqual(before + MomentBoard.JarEggs, w.Agents.Count);
            Assert.AreEqual(LifeStage.Egg, w.Agents.Stage[w.Agents.Count - 1]);
            Assert.AreNotEqual(0u, w.Agents.Genes[w.Agents.Count - 1].Alleles);
        }

        [Test]
        public void CardsYouCantPayFor_StayOnTheTable()
        {
            foreach (var kind in new[] { ChoiceKind.TravellingBreeder, ChoiceKind.LoudFrogs, ChoiceKind.MysteryCrate, ChoiceKind.SnackSpill, ChoiceKind.Busker })
            {
                var w = Tank(true);
                w.Economy.Money = 0f;
                w.Moments.Pending = new Choice { Kind = kind, Expires = 1000.0 };
                Assert.IsNotEmpty(w.Moments.Answer(w, 0));
                Assert.IsNotNull(w.Moments.Pending, kind.ToString());
                Assert.AreEqual(0, w.Moments.MarkOf(kind, 0), kind.ToString());
            }
        }

        // ------------------------------------------------------------------ orders that need breeding

        [Test]
        public void BreedingOrders_OnlyTakeFrogsRaisedHere()
        {
            var w = Tank(true);
            var raised = new Contract { Id = 1, Kind = ContractKind.Raised, A = 0, Needed = 2 };
            int shop = w.AddFrog(0f, 0f, 0, Sex.Female);
            w.Agents.Stage[shop] = LifeStage.Adult;
            Assert.IsFalse(raised.Matches(w, shop));
            int bred = Bred(w);
            w.Agents.Stage[bred] = LifeStage.Adult;
            Assert.IsTrue(raised.Matches(w, bred));
            StringAssert.Contains("raised in your tank", raised.Describe(w));

            var morph = new Contract { Id = 2, Kind = ContractKind.Morph, A = (byte)Morph.Red, Needed = 1 };
            Assert.IsFalse(morph.Matches(w, bred));
            var g = w.Agents.Genes[bred];
            g.Morphs = Morphs.WithCopies(0, Morph.Red, 2);
            w.Agents.Genes[bred] = g;
            Assert.IsTrue(morph.Matches(w, bred));
        }

        [Test]
        public void MissedBreedingOrders_CostNoReputation()
        {
            var w = Tank(true);
            var rep = new float[2];
            for (int k = 0; k < 2; k++)
            {
                w.Economy.Reputation = 50f;
                w.Economy.Contracts.Clear();
                w.Economy.ContractTimer = 10000f;
                w.Economy.Contracts.Add(new Contract { Id = 1, Kind = k == 0 ? ContractKind.Species : ContractKind.Raised, A = 0, Needed = 1, Deadline = w.SimTime - 1.0 });
                new EconomySystem().Tick(w, 0.01f);
                Assert.AreEqual(0, w.Economy.Contracts.Count);
                rep[k] = w.Economy.Reputation;
            }
            Assert.Greater(rep[1], rep[0] + 2.5f);
        }

        [Test]
        public void KnownShops_GetBreedingOrders()
        {
            int raised = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var w = Tank(true, seed);
                w.Economy.Sold = EconomySystem.KnownAfterSold;
                w.Economy.ContractTimer = 0f;
                new EconomySystem().Tick(w, 0.01f);
                foreach (var c in w.Economy.Contracts)
                {
                    if (!c.NeedsBreeding) continue;
                    raised++;
                    Assert.AreEqual(EconomySystem.BreedingSeconds, c.Deadline - w.SimTime, 1.0);
                    Assert.Greater(c.Reward, 0f);
                }
            }
            Assert.Greater(raised, 5);
        }
    }
}
