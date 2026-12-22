using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 9 part 2: clients' commissions, the judge and opening nights.</summary>
    public class CommissionTests
    {
        private static World Tank(bool money = false, ulong seed = 911)
        {
            var w = World.CreateStarterTank(seed, 8, 30);
            if (money) w.Economy.StartMoneyMode();
            return w;
        }

        private static BriefLine Line(BriefNeed need, int target, int a = 0) => new BriefLine { Need = need, Target = target, A = (byte)a };

        private static Commission Give(World w, params BriefLine[] lines)
        {
            var c = new Commission { Client = 1, SincePart = w.Parts.NextId };
            c.Brief.AddRange(lines);
            w.Commissions.Active = c;
            return c;
        }

        private static PlacedPart Place(World w, PartKind kind, float x, float z, byte r = 200, byte g = 60, byte b = 50)
        {
            var placed = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 0.5f, R = r, G = g, B = b }, w.Terrain, out string why);
            Assert.IsNotNull(placed, why);
            return placed;
        }

        /// <summary>Lets time go by with nothing else happening.</summary>
        private static void Pass(World w, double seconds)
        {
            var clock = new SimulationLoop(w);
            for (int k = 0; k < seconds * 4; k++) clock.Advance(0.25);
        }

        private static void RunOpening(World w)
        {
            for (int k = 0; k <= CommissionBoard.OpeningSeconds; k++)
            {
                Pass(w, 1.0);
                w.Commissions.Update(w, 1f);
            }
        }

        [Test]
        public void ThreeClients_BringBriefsTheTankCanDo([Values(false, true)] bool money)
        {
            for (ulong seed = 1; seed <= 15; seed++)
            {
                var w = Tank(money, seed);
                w.Commissions.Stars = seed > 7 ? CommissionBoard.GrandAt : 0;
                w.Commissions.Refresh(w);
                Assert.AreEqual(CommissionBoard.OffersAtOnce, w.Commissions.Offers.Count, "seed " + seed);
                var clients = new HashSet<byte>();
                foreach (var c in w.Commissions.Offers)
                {
                    Assert.IsTrue(clients.Add(c.Client), "three different clients");
                    Assert.LessOrEqual(c.Size, w.Commissions.TopSize);
                    Assert.GreaterOrEqual(c.Brief.Count, 2);
                    foreach (var line in c.Brief)
                    {
                        Assert.IsTrue(line.Fits);
                        Assert.IsNotEmpty(line.Describe());
                    }
                    Assert.IsNotEmpty(CommissionBoard.RewardText(w, c.Size, 3));
                }
            }
        }

        [Test]
        public void OnlyNewPiecesNearTheMiddle_Count()
        {
            var w = Tank();
            Place(w, PartKind.Slab, 0f, 0f); // was here before
            var c = Give(w, Line(BriefNeed.Colour, 3, (int)BriefColour.Red));
            Place(w, PartKind.Slab, 1f, 0f);
            Place(w, PartKind.Slab, 2f, 0f);
            Place(w, PartKind.Slab, 3f, 0f, 60, 60, 220); // blue
            Place(w, PartKind.Slab, -8f, 0f);
            var report = w.Commissions.Look(w);
            Assert.AreEqual(3, report.Pieces);
            Assert.AreEqual(1, report.Outside);
            Assert.AreEqual(2, report.Have[0]);
            Assert.AreEqual(0, report.LinesMet);
            Place(w, PartKind.Slab, 2f, 1.5f);
            Assert.AreEqual(1, w.Commissions.Look(w).LinesMet);
            Assert.AreSame(c, w.Commissions.Active);
        }

        [Test]
        public void Colours_AreWhatPeopleCallThem()
        {
            Assert.AreEqual((int)BriefColour.Red, CommissionBoard.ColourOf(200, 40, 40));
            Assert.AreEqual((int)BriefColour.Gold, CommissionBoard.ColourOf(230, 180, 40));
            Assert.AreEqual((int)BriefColour.Green, CommissionBoard.ColourOf(60, 150, 60));
            Assert.AreEqual((int)BriefColour.Blue, CommissionBoard.ColourOf(50, 90, 200));
            Assert.AreEqual((int)BriefColour.Purple, CommissionBoard.ColourOf(150, 60, 190));
            Assert.AreEqual((int)BriefColour.White, CommissionBoard.ColourOf(240, 240, 235));
            Assert.AreEqual(-1, CommissionBoard.ColourOf(110, 75, 45), "brown");
            Assert.AreEqual(-1, CommissionBoard.ColourOf(90, 90, 95), "grey");
        }

        [Test]
        public void FrogLines_WantFrogsRaisedHere()
        {
            var w = Tank();
            Give(w, Line(BriefNeed.RaisedFrogs, 1, 0), Line(BriefNeed.MorphFrogs, 1, (int)Morph.Golden));
            int i = w.AddFrog(0f, 0f, 0, Sex.Female);
            w.Agents.Stage[i] = LifeStage.Adult;
            var genes = w.Agents.Genes[i];
            genes.Morphs = Morphs.WithCopies(0, Morph.Golden, 2);
            w.Agents.Genes[i] = genes;
            Assert.AreEqual(0, w.Commissions.Look(w).LinesMet, "from the shop");
            w.Agents.MotherId[i] = 1;
            Assert.AreEqual(2, w.Commissions.Look(w).LinesMet);
        }

        [Test]
        public void Opening_NeedsHalfTheBrief_ThenTheJudgeScoresIt_AndItCanBeImproved()
        {
            var w = Tank();
            var c = Give(w, Line(BriefNeed.Colour, 2, (int)BriefColour.Red), Line(BriefNeed.Paths, 40));
            Assert.IsFalse(w.Commissions.Open(w, OpeningAct.Show, out _), "nothing built yet");
            Place(w, PartKind.Slab, 0f, 0f);
            Assert.IsFalse(w.Commissions.Open(w, OpeningAct.Show, out _), "less than half");
            Place(w, PartKind.Slab, 1.5f, 0f);
            Assert.IsTrue(w.Commissions.Open(w, OpeningAct.Show, out string why), why);
            Assert.IsFalse(w.Commissions.Open(w, OpeningAct.Show, out _), "open already");
            w.Commissions.Drop(w);
            Assert.AreSame(c, w.Commissions.Active, "not while the judge is here");
            RunOpening(w);
            Assert.IsFalse(c.IsOpen);
            Assert.That(c.LastScore, Is.InRange(1, 100));
            Assert.AreEqual(c.LastScore, c.BestScore);
            Assert.IsNotNull(w.Commissions.LastNight);
            Assert.IsFalse(w.Commissions.Open(w, OpeningAct.Show, out _), "the judge needs a moment");
            Pass(w, CommissionBoard.OpeningCooldown + 1f);
            Assert.IsTrue(w.Commissions.Open(w, OpeningAct.QuietEvening, out why), why);
        }

        [Test]
        public void TheFullPoints_AddUpToAHundred()
        {
            var w = Tank();
            var c = Give(w, Line(BriefNeed.Colour, 2));
            Place(w, PartKind.Slab, 0f, 0f);
            var report = w.Commissions.Look(w);
            int before = 0, all = 0;
            foreach (var n in report.Notes) before += n.Most;
            CommissionBoard.NightNotes(w, c, report);
            foreach (var n in report.Notes) all += n.Most;
            Assert.AreEqual(80, before, "the window says so");
            Assert.AreEqual(100, all);
        }

        [Test]
        public void TheRightAct_AndFrogsAtTheExhibit_ScoreMore()
        {
            var w = Tank();
            var c = Give(w, Line(BriefNeed.Colour, 1));
            c.Client = 0; // the museum likes a quiet evening
            int Night(OpeningAct act, float guests)
            {
                c.Act = act; c.Guests = guests * 100f; c.Seconds = 100f;
                var r = new ExhibitReport();
                CommissionBoard.NightNotes(w, c, r);
                return r.Points;
            }
            Assert.AreEqual(20, Night(OpeningAct.QuietEvening, 6f));
            Assert.Less(Night(OpeningAct.Show, 6f), 20);
            Assert.Less(Night(OpeningAct.QuietEvening, 0.5f), Night(OpeningAct.QuietEvening, 2f));
        }

        [Test]
        public void FeedingTime_LetsCricketsOut()
        {
            var w = Tank();
            Give(w, Line(BriefNeed.Colour, 1));
            Place(w, PartKind.Slab, 0f, 0f);
            int before = w.Agents.Count;
            Assert.IsTrue(w.Commissions.Open(w, OpeningAct.Feeding, out string why), why);
            Assert.AreEqual(before + CommissionBoard.FeedingCrickets, w.Agents.Count);
        }

        [Test]
        public void HandingOver_PaysForTheBestNight([Values(false, true)] bool money)
        {
            var w = Tank(money);
            var c = Give(w, Line(BriefNeed.Colour, 1));
            c.LastScore = 40; c.BestScore = 40;
            Assert.IsFalse(w.Commissions.Finish(w), "no star yet");
            c.BestScore = 95;
            double cash = w.Economy.Money;
            int points = w.Goals.Points;
            Assert.IsTrue(w.Commissions.Finish(w));
            Assert.IsNull(w.Commissions.Active);
            Assert.AreEqual(3, w.Commissions.Stars);
            Assert.AreEqual(3, w.Commissions.Past[0].Stars);
            Assert.AreEqual(1, w.Commissions.TopSize, "bigger clients come now");
            Assert.AreEqual(points + CommissionBoard.RankPoints[3], w.Goals.Points);
            Assert.AreEqual(CommissionBoard.OffersAtOnce, w.Commissions.Offers.Count);
            if (money) Assert.Greater(w.Economy.Money, cash); else Assert.AreEqual(cash, w.Economy.Money);
        }

        [Test]
        public void Dropping_IsFree_AndScenariosHaveNoClients()
        {
            var w = Tank(true);
            w.Commissions.Refresh(w);
            Assert.IsTrue(w.Commissions.Take(w, 0));
            double cash = w.Economy.Money;
            w.Commissions.Drop(w);
            Assert.IsNull(w.Commissions.Active);
            Assert.AreEqual(cash, w.Economy.Money);
            Assert.AreEqual(CommissionBoard.OffersAtOnce, w.Commissions.Offers.Count);

            var s = Scenarios.Start(Scenarios.All[0]);
            s.Commissions.Refresh(s);
            Assert.IsTrue(s.Commissions.Blank);
        }

        [Test]
        public void Commissions_SurviveSaveAndLoad_EvenDuringAnOpening()
        {
            var w = Tank(true);
            var c = Give(w, Line(BriefNeed.Colour, 1), Line(BriefNeed.Water, 1));
            Place(w, PartKind.Slab, 0f, 0f);
            Assert.IsTrue(w.Commissions.Open(w, OpeningAct.Show, out string why), why);
            Pass(w, 1.0);
            w.Commissions.Update(w, 1f);
            c.BestScore = 61;
            w.Commissions.Points = 9;
            w.Commissions.Past.Add(new PastCommission { Client = 4, Size = 2, Stars = 1 });
            byte[] bytes = SaveSystem.ToBytes(w);
            var back = SaveSystem.FromBytes(bytes);
            var b = back.Commissions.Active;
            Assert.IsTrue(b.IsOpen);
            Assert.AreEqual(c.OpenUntil, b.OpenUntil);
            Assert.AreEqual(c.SincePart, b.SincePart);
            Assert.AreEqual(61, b.BestScore);
            Assert.AreEqual(BriefNeed.Water, b.Brief[1].Need);
            Assert.AreEqual(4, back.Commissions.Past[0].Client);
            Assert.AreEqual(w.Goals.Points + 9, back.Goals.Points);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(back));

            c.Client = 200;
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(SaveSystem.ToBytes(w)));
        }
    }
}
