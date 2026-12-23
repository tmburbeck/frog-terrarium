using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Alternative reality tied into tank builds, requests, goals, commissions, choice cards, photos and rides.</summary>
    public class AwakenedTiesTests
    {
        /// <summary>A tank in the culture stage where every frog has the Spark.</summary>
        private static World Tank(bool money = false, ulong seed = 33, int frogs = 12)
        {
            var w = World.CreateStarterTank(seed, frogs, 0);
            if (money) { w.Economy.StartMoneyMode(); w.Economy.Money = 1000f; }
            AwakeningState.Start(w);
            w.Awakening.Dismiss();
            for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.Kind[i] == AgentKind.Frog) Spark(w, i);
            w.Awakening.Leaps = 1;
            w.Awakening.Stage = 2;
            return w;
        }

        private static void Spark(World w, int i, int copies = 2)
        {
            var g = w.Agents.Genes[i];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, copies);
            w.Agents.Genes[i] = g;
        }

        private static void Take(World w, BuildSchool school, int nodes = TankBuild.AwakenedNeeds) =>
            w.Build.Nodes |= ((1UL << nodes) - 1) << ((int)school * TankBuild.NodesPerSchool);

        /// <summary>A piece the frogs made.</summary>
        private static ArtWork Piece(World w, ArtForm form, float x, float z, bool kept)
        {
            var p = w.Parts.Place(new PlacedPart { Kind = CultureState.KindOf(form), X = x, Z = z, R = 200, G = 60, B = 60 }, w.Terrain, out string why);
            Assert.IsNotNull(p, why);
            var a = new ArtWork { PartId = p.Id, Maker = 1, Species = 0, Hue = 0.5f, Kept = kept };
            w.Culture.Works.Add(a);
            return a;
        }

        private static void Dress(World w, int count, Wearable wear = Wearable.LeafHat)
        {
            for (int i = 0; i < w.Agents.Count && count > 0; i++)
            {
                if (!CultureState.CanWear(w, w.Agents.Id[i])) continue;
                w.Culture.Dressed[w.Agents.Id[i]] = new Outfit { Wear = wear, Hue = 0.3f, R = 90, G = 140, B = 60 };
                count--;
            }
            Assert.AreEqual(0, count, "enough grown frogs");
        }

        // ------------------------------------------------------------------ tank builds

        [Test]
        public void SchoolEffects_NeedThreeNodes_AndAnAwakenedTank()
        {
            foreach (var school in TankBuild.Schools)
            {
                Assert.IsNotEmpty(school.AwakeName);
                Assert.IsNotEmpty(school.AwakeText);
                var w = Tank();
                Take(w, school.Id, 2);
                Assert.IsFalse(w.Build.Awakened(w, school.Id));
                Take(w, school.Id);
                Assert.IsTrue(w.Build.Awakened(w, school.Id));
                w.Awakening.On = false;
                Assert.IsFalse(w.Build.Awakened(w, school.Id), "an ordinary tank plays as before");
            }
        }

        [Test]
        public void BreedersLab_BringsLeapsSooner_AndChaosWakesTwo()
        {
            var w = Tank();
            float before = w.Awakening.LeapRate(w);
            Take(w, BuildSchool.BreedersLab);
            Assert.AreEqual(1.5f * before, w.Awakening.LeapRate(w), 0.001f);

            for (int i = 0; i < w.Agents.Count; i++) Spark(w, i, 0);
            w.Awakening.Leaps = 4;
            Take(w, BuildSchool.Chaos);
            w.Awakening.Charge = w.Awakening.NextLeap = 100f;
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(6, w.Awakening.Leaps);
        }

        [Test]
        public void Clockwork_HalvesThePriceOfAnOrder_AndGivesBackWhatWasPaid()
        {
            var w = Tank(true);
            Take(w, BuildSchool.Clockwork);
            float money = (float)w.Economy.Money;
            Assert.IsTrue(w.Culture.OrderArt(w, ArtForm.LeafFan, 1, 0, 0f, 0f, out string why), why);
            Assert.AreEqual(money - 0.5f * CultureState.SizeCost[1], (float)w.Economy.Money, 0.01f);
            w.Culture.CancelOrder(w);
            Assert.AreEqual(money, (float)w.Economy.Money, 0.01f);
        }

        [Test]
        public void Showroom_KeptPiecesDrawVisitors()
        {
            var w = Tank();
            Piece(w, ArtForm.ShellRing, 0f, 0f, true);
            Piece(w, ArtForm.ShellRing, 2f, 0f, false);
            float before = w.Culture.Appeal(w);
            Take(w, BuildSchool.Showroom);
            Assert.AreEqual(before + 1.5f, w.Culture.Appeal(w), 0.001f, "only the kept one counts");
        }

        // ------------------------------------------------------------------ requests and wishes

        [Test]
        public void AwakenedRequests_OnlyComeToAnAwakenedTank_AndCountWhatHappens()
        {
            var plain = World.CreateStarterTank(5, 8, 0);
            plain.Economy.StartMoneyMode();
            Assert.IsFalse(RequestBoard.Possible(plain, false).Exists(k => k >= RequestKind.Leap));

            var w = Tank(true);
            Dress(w, 4);
            Spark(w, 0, 0);
            var kinds = RequestBoard.Possible(w, false);
            for (var k = RequestKind.Leap; k <= RequestKind.FashionShow; k++)
            {
                CollectionAssert.Contains(kinds, k);
                Assert.IsNotEmpty(new Request { Kind = k, Target = 2 }.Describe());
            }
            w.Requests.Open.Clear();
            w.Requests.Open.Add(new Request { Id = 1, Kind = RequestKind.Leap, Target = 1, Reward = 10f, Giver = "Mo" });
            Assert.IsTrue(w.Awakening.Leap(w));
            Assert.AreEqual(1, w.Requests.Completed);
        }

        [Test]
        public void ResearchersWishes_AreMetByWhatTheFrogsMade()
        {
            var w = Tank(true);
            w.Economy.VisitorsPerMinute = 5f;
            bool outfit = false, art = false;
            for (int k = 0; k < 60; k++)
            {
                w.Requests.Open.Clear();
                w.Requests.WishTimer = 0f;
                w.Requests.UpdateWishes(w, 1f);
                var wish = w.Requests.LiveWish;
                if (wish == null || wish.A < RequestBoard.WishOutfit) continue;
                Assert.AreEqual("A researcher", wish.Giver);
                Assert.IsTrue(wish.DetailsFit);
                if (wish.A >= RequestBoard.WishArt) art = true; else outfit = true;
            }
            Assert.IsTrue(outfit && art, "both sorts turn up");

            byte crown = (byte)(RequestBoard.WishOutfit + (int)Wearable.PetalCrown - 1), ring = (byte)(RequestBoard.WishArt + (int)ArtForm.ShellRing);
            StringAssert.Contains("petal crown", RequestBoard.WishName(crown));
            StringAssert.Contains("shell ring", RequestBoard.WishName(ring));
            Assert.IsFalse(RequestBoard.WishMet(w, crown));
            Dress(w, 1, Wearable.PetalCrown);
            Assert.IsTrue(RequestBoard.WishMet(w, crown));
            Assert.IsFalse(RequestBoard.WishMet(w, ring));
            Piece(w, ArtForm.ShellRing, 0f, 0f, false);
            Assert.IsTrue(RequestBoard.WishMet(w, ring));
        }

        // ------------------------------------------------------------------ goals

        [Test]
        public void GoalBoard_AlwaysOffersOneAwakenedGoal_AndNeverInAPlainTank()
        {
            for (ulong seed = 1; seed <= 8; seed++)
            {
                var w = Tank(seed: seed);
                w.Culture.StyleOf(w, w.Agents.Species[0], w.Random.Get("culture"));
                w.Goals.Refresh(w);
                for (int s = 0; s < GoalBoard.Sizes; s++)
                {
                    Assert.AreEqual(GoalBoard.OffersEach, w.Goals.Offers[s].Count);
                    Assert.IsTrue(w.Goals.Offers[s].Exists(g => g.NeedsAwakening), (GoalSize)s + " seed " + seed);
                    foreach (var g in w.Goals.Offers[s])
                    {
                        Assert.AreEqual((GoalSize)s, g.Size);
                        Assert.IsTrue(g.DetailsFit);
                        Assert.Less(GoalBoard.Measure(w, g), g.Target, g.Describe(w));
                    }
                }
                var plain = World.CreateStarterTank(seed, 12, 0);
                plain.Goals.Refresh(plain);
                foreach (var offers in plain.Goals.Offers) Assert.IsFalse(offers.Exists(g => g.NeedsAwakening));
            }
        }

        [Test]
        public void AwakenedGoals_MeasureTheRightThings()
        {
            var w = Tank();
            Piece(w, ArtForm.ShellRing, 0f, 0f, true);
            Piece(w, ArtForm.LeafFan, 1f, 0f, true);
            Piece(w, ArtForm.LeafFan, 2f, 0f, true);
            Piece(w, ArtForm.PebbleStack, 1f, 1f, false);
            Piece(w, ArtForm.LeafFan, -7f, 0f, true);
            float Now(TankGoalKind kind, byte a = 0, byte b = 0) => GoalBoard.Measure(w, new TankGoal { Kind = kind, A = a, B = b, Target = 5 });
            Assert.AreEqual(2f, Now(TankGoalKind.KeepForms));
            Assert.AreEqual(3f, Now(TankGoalKind.Gallery));
            Assert.AreEqual(0f, Now(TankGoalKind.SparkedFamily), "bought frogs were not bred here");
            Assert.GreaterOrEqual(Now(TankGoalKind.SparkedKinds), 1f);

            byte species = w.Agents.Species[0];
            var style = w.Culture.StyleOf(w, species, w.Random.Get("culture"));
            byte other = (byte)(((int)style.Favourite + 1) % CultureState.Forms);
            Assert.AreEqual(0f, Now(TankGoalKind.TeachStyle, species, other));
            style.Taste[other] = 2f;
            Assert.AreEqual(1f, Now(TankGoalKind.TeachStyle, species, other));
        }

        [Test]
        public void ShowAndPhotoGoals_FinishWhenTheRightThingHappens()
        {
            var w = Tank();
            w.Goals.Active[1] = new TankGoal { Kind = TankGoalKind.ShowStars, Target = 2 };
            w.Goals.NoteShow(w, 1);
            w.Goals.Update(w, 1f);
            Assert.IsNotNull(w.Goals.Active[1]);
            w.Goals.NoteShow(w, 2);
            Assert.IsNull(w.Goals.Active[1]);

            w.Goals.Active[0] = new TankGoal { Kind = TankGoalKind.AwakePhoto, A = (byte)AwakeShot.ByArt, Target = 1 };
            w.Goals.NotePhoto(w, ShotMoment.Portrait, 3, 1 << (int)AwakeShot.DressedUp);
            w.Goals.NotePhoto(w, ShotMoment.Portrait, 1, 1 << (int)AwakeShot.ByArt);
            Assert.IsNotNull(w.Goals.Active[0], "the wrong thing, then a poor shot");
            w.Goals.NotePhoto(w, ShotMoment.Portrait, 2, 1 << (int)AwakeShot.ByArt);
            Assert.IsNull(w.Goals.Active[0]);
        }

        // ------------------------------------------------------------------ commissions

        [Test]
        public void AwakenedClients_OnlyComeInTheCultureStage()
        {
            var w = Tank();
            var plain = World.CreateStarterTank(33, 12, 0);
            bool came = false;
            for (int k = 0; k < 40; k++)
            {
                w.Commissions.MakeOffers(w);
                plain.Commissions.MakeOffers(plain);
                came |= w.Commissions.Offers.Exists(c => c.Info.Awake);
                Assert.IsFalse(plain.Commissions.Offers.Exists(c => c.Info.Awake));
            }
            Assert.IsTrue(came);
        }

        [Test]
        public void FrogArtCountsInAnExhibit_OnceItIsKept()
        {
            var w = Tank();
            var c = new Commission { Client = 0, SincePart = w.Parts.NextId };
            c.Brief.Add(new BriefLine { Need = BriefNeed.FrogArt, Target = 2 });
            c.Brief.Add(new BriefLine { Need = BriefNeed.DressedFrogs, Target = 3 });
            c.Brief.Add(new BriefLine { Need = BriefNeed.SparkFrogs, Target = 1 });
            foreach (var line in c.Brief) { Assert.IsTrue(line.Fits); Assert.IsNotEmpty(line.Describe()); }
            w.Commissions.Active = c;
            Piece(w, ArtForm.ShellRing, 0f, 0f, true);
            var loose = Piece(w, ArtForm.LeafFan, 1f, 0f, false);
            Dress(w, 3);
            var report = w.Commissions.Look(w);
            CollectionAssert.AreEqual(new[] { 1, 3, 0 }, report.Have);
            w.Culture.Keep(w, loose.PartId);
            for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) { w.Agents.MotherId[i] = 999; break; }
            CollectionAssert.AreEqual(new[] { 2, 3, 1 }, w.Commissions.Look(w).Have);
        }

        // ------------------------------------------------------------------ choice cards

        [Test]
        public void AwakenedCards_TurnUp_AndDoWhatTheySay()
        {
            var w = Tank(true);
            w.Culture.StyleOf(w, (byte)AwakeningState.LeadingColony(w), w.Random.Get("culture"));
            Dress(w, 2);
            Piece(w, ArtForm.ShellRing, 0f, 0f, false);
            var seen = new HashSet<ChoiceKind>();
            for (int k = 0; k < 24; k++)
            {
                w.Moments.ChoiceTimer = 0f;
                w.Moments.UpdateChoices(w, 1f);
                var c = w.Moments.Pending;
                if (c.Kind < ChoiceKind.FrogGift) { w.Moments.Marks[(int)c.Kind * 2 + 1]++; w.Moments.Pending = null; continue; }
                seen.Add(c.Kind);
                if (c.Kind == ChoiceKind.ArtCollector)
                {
                    w.Moments.Answer(w, 1);
                    Assert.IsTrue(w.Culture.Works[0].Kept);
                    w.Culture.Works[0].Kept = false;
                }
                else if (c.Kind == ChoiceKind.FashionScout)
                {
                    w.Culture.Cooldown = 400f;
                    w.Moments.Answer(w, 1);
                    Assert.AreEqual(0f, w.Culture.Cooldown);
                }
                else w.Moments.Answer(w, 0);
            }
            Assert.AreEqual(4, seen.Count, "all four came");

            double money = w.Economy.Money;
            w.Moments.Pending = new Choice { Kind = ChoiceKind.ArtCollector, Expires = 1e9 };
            w.Moments.Answer(w, 0);
            Assert.AreEqual(0, w.Culture.Works.Count);
            Assert.AreEqual(money + MomentBoard.ArtPrice, w.Economy.Money, 0.01);
        }

        // ------------------------------------------------------------------ photos

        [Test]
        public void AwakeShots_FillTheAwakeningChapter()
        {
            var w = Tank();
            Dress(w, 1);
            int i = w.Agents.IndexOf(new List<int>(w.Culture.Dressed.Keys)[0]);
            Assert.AreEqual(1 << (int)AwakeShot.DressedUp, AwakeShots.Of(w, i));
            Piece(w, ArtForm.ShellRing, 0f, 0f, false);
            w.Agents.PosX[i] = 0.2f; w.Agents.PosZ[i] = 0f;
            byte bits = AwakeShots.Of(w, i);
            Assert.AreEqual((1 << (int)AwakeShot.DressedUp) | (1 << (int)AwakeShot.ByArt), bits);

            var shot = new PhotoSubject { Id = 1, Stage = LifeStage.Adult, X = 0.5f, Y = 0.5f, Size = 0.3f, Awake = bits };
            var result = PhotoJudge.Judge(new[] { shot });
            Assert.Contains(AwakeShots.Page(AwakeShot.DressedUp), result.Pages);
            Assert.Contains(AwakeShots.Page(AwakeShot.ByArt), result.Pages);
            StringAssert.Contains("dressed up", result.Caption);
            foreach (AwakeShot s in Enum.GetValues(typeof(AwakeShot)))
            {
                Assert.AreEqual(AwakeShots.Name(s), PhotoJudge.PageName(AwakeShots.Page(s)));
                Assert.IsNotEmpty(AwakeShots.Hint(s));
                CollectionAssert.Contains(PhotoJournal.AllPages(), AwakeShots.Page(s));
                CollectionAssert.DoesNotContain(PhotoJournal.WantablePages(), AwakeShots.Page(s), "an ordinary tank can't get it");
            }
        }

        // ------------------------------------------------------------------ riding on purpose

        /// <summary>One hungry frog, an elevator nearby and a cricket too far away to see. True if it rode the elevator.</summary>
        private static bool RidesToLook(bool sparked)
        {
            var w = World.CreateStarterTank(12, 1, 0);
            w.Awakening.On = true;
            w.Awakening.NextLeap = 1e9f; // no leap of its own
            var a = w.Agents;
            Spark(w, 0, sparked ? 2 : 0);
            Assert.IsNotNull(w.Parts.Place(new PlacedPart { Kind = PartKind.Elevator, X = a.PosX[0] + 2f, Z = a.PosZ[0] }, w.Terrain, out string why), why);
            var sim = SimulationFactory.CreateDefault(w);
            for (int s = 0; s < 90 * 4; s++)
            {
                a.Hunger[0] = 0.9f; a.Thirst[0] = 0f; a.Fatigue[0] = 0f; a.Stress[0] = 0f; a.Play[0] = 0f; a.Social[0] = 0f;
                sim.Advance(0.25);
                if (a.RidePart[0] != 0) return true;
            }
            return false;
        }

        [Test]
        public void AHungrySparkedFrog_TakesTheElevatorToLookForFood()
        {
            Assert.IsTrue(RidesToLook(true));
            Assert.IsFalse(RidesToLook(false), "an ordinary frog only rides for fun");
        }

        [Test]
        public void FromUpThere_ItSeesTheFarCricket()
        {
            var w = World.CreateStarterTank(12, 1, 0);
            w.Awakening.On = true;
            w.Awakening.NextLeap = 1e9f;
            var a = w.Agents;
            Spark(w, 0);
            a.PosX[0] = -4f; a.PosZ[0] = 0f;
            w.AddInsect(5f, 0f, new SeededRandom(1, 1));
            a.Goal[0] = Goal.Eat; a.Hunger[0] = 0.9f;
            a.Fun[0] = 1f; // just been up
            var sim = new SimulationLoop(w);
            sim.AddSystem(new BrainSystem());
            sim.Advance(0.25);
            Assert.AreEqual(5f, a.TargetX[0], 0.5f);
        }

        // ------------------------------------------------------------------ saves

        [Test]
        public void AwakenedTies_SaveAndLoad_ButNotInAnOlderSave()
        {
            var w = Tank(true);
            w.Goals.Active[1] = new TankGoal { Kind = TankGoalKind.TeachStyle, A = 1, B = 3, Target = 1 };
            var bytes = SaveSystem.ToBytes(w);
            var back = SaveSystem.FromBytes(bytes);
            Assert.AreEqual(TankGoalKind.TeachStyle, back.Goals.Active[1].Kind);
            bytes[4] = 65; // pretend it is from the version before
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(bytes));
        }
    }
}
