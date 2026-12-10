using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 6 part 2: daily and weekly requests, the free swap, and live visitor wishes.</summary>
    public class RequestTests
    {
        private const int Monday = 9475; // a day number (days since 1 January 2000)

        private static World Tank(bool money = true)
        {
            var w = World.CreateStarterTank(606, 6, 30);
            if (money) w.Economy.StartMoneyMode();
            w.Requests.Today = Monday;
            return w;
        }

        private static int Dailies(World w) => w.Requests.Open.FindAll(r => !r.Weekly && !r.Live).Count;

        [Test]
        public void ThreeRequestsADay_AndOneForTheWeek()
        {
            var w = Tank();
            w.Requests.Refresh(w);
            Assert.AreEqual(3, Dailies(w));
            Assert.IsNotNull(w.Requests.WeeklyRequest);
            foreach (var r in w.Requests.Open)
            {
                Assert.Greater(r.Target, 0, r.Describe());
                Assert.GreaterOrEqual(r.Reward, 25f);
                Assert.Greater(r.Xp, 0);
                Assert.IsFalse(string.IsNullOrEmpty(r.Giver));
                Assert.IsFalse(r.Describe().Contains("odd"));
            }
            var kinds = new System.Collections.Generic.HashSet<RequestKind>();
            foreach (var r in w.Requests.Open) if (!r.Weekly) kinds.Add(r.Kind);
            Assert.AreEqual(3, kinds.Count, "three different things to do");

            // Same day again: nothing new.
            w.Requests.Refresh(w);
            Assert.AreEqual(3, Dailies(w));
        }

        [Test]
        public void SkippedDays_StackUpToThreeDays_AndOldOnesLeave()
        {
            var w = Tank();
            w.Requests.Refresh(w);
            w.Requests.Today = Monday + 1;
            w.Requests.Refresh(w);
            Assert.AreEqual(6, Dailies(w));
            w.Requests.Today = Monday + 10; // away for over a week
            w.Requests.Refresh(w);
            Assert.AreEqual(9, Dailies(w), "only the last three days' worth");
            foreach (var r in w.Requests.Open) if (!r.Weekly && !r.Live) Assert.Greater(r.Day, Monday + 7);
            w.Requests.Today = Monday + 11;
            w.Requests.Refresh(w);
            Assert.AreEqual(9, Dailies(w), "the oldest day's leave as a new day's arrive");
        }

        [Test]
        public void ClockGoingBackwards_HandsOutNothing()
        {
            var w = Tank();
            w.Requests.Refresh(w);
            int open = w.Requests.CountOpen;
            w.Requests.Today = Monday - 5;
            w.Requests.Refresh(w);
            Assert.AreEqual(open, w.Requests.CountOpen);
        }

        [Test]
        public void Sandbox_GetsNoRequests()
        {
            var w = Tank(money: false);
            w.Requests.Refresh(w);
            Assert.AreEqual(0, w.Requests.CountOpen);
        }

        [Test]
        public void OneFreeSwapADay()
        {
            var w = Tank();
            w.Requests.Refresh(w);
            var first = w.Requests.Open.Find(r => !r.Weekly);
            Assert.IsTrue(w.Requests.Reroll(w, first.Id, out string why), why);
            Assert.IsNull(w.Requests.Open.Find(r => r.Id == first.Id));
            Assert.AreEqual(3, Dailies(w));
            var second = w.Requests.Open.Find(r => !r.Weekly);
            Assert.IsFalse(w.Requests.Reroll(w, second.Id, out why));
            StringAssert.Contains("tomorrow", why);
            Assert.IsFalse(w.Requests.Reroll(w, w.Requests.WeeklyRequest.Id, out _), "the weekly one stays");
            w.Requests.Today = Monday + 1;
            Assert.IsTrue(w.Requests.Reroll(w, second.Id, out why), why);
        }

        [Test]
        public void FinishingARequest_PaysMoneyAndMastery()
        {
            var w = Tank();
            var r = new Request { Id = 50, Kind = RequestKind.Visitors, Target = 3, Day = Monday, Reward = 40f, Xp = 40, Research = 1, Giver = "Grandpa Joe" };
            w.Requests.Open.Add(r);
            double money = w.Economy.Money;
            int research = w.Economy.ResearchPoints;
            w.Requests.Note(w, RequestKind.Visitors, 2f);
            Assert.AreEqual(2f, r.Progress);
            Assert.AreEqual(money, w.Economy.Money);
            w.Requests.Note(w, RequestKind.Visitors);
            Assert.IsFalse(w.Requests.Open.Contains(r));
            Assert.AreEqual(money + 40.0, w.Economy.Money, 1e-6);
            Assert.AreEqual(40L, w.Build.Xp);
            Assert.AreEqual(research + 1, w.Economy.ResearchPoints);
            Assert.AreEqual(1, w.Requests.Completed);
            StringAssert.Contains("Grandpa Joe", w.News);
        }

        [Test]
        public void Visitors_CountThroughTheGameLoop()
        {
            var w = Tank();
            var r = new Request { Id = 51, Kind = RequestKind.Visitors, Target = 1000, Day = Monday, Reward = 30f, Xp = 40 };
            w.Requests.Open.Add(r);
            w.Economy.VisitorCarry = 2.5f;
            new EconomySystem().Tick(w, 1f);
            Assert.GreaterOrEqual(r.Progress, 2f);
        }

        [Test]
        public void Decorate_AndVariety_FollowTheTank()
        {
            var w = Tank();
            var deco = new Request { Id = 52, Kind = RequestKind.Decorate, Target = w.Parts.Count + 1, Day = Monday, Reward = 30f, Xp = 40 };
            w.Requests.Open.Add(deco);
            w.Requests.CheckConditions(w);
            Assert.IsTrue(w.Requests.Open.Contains(deco));
            Assert.IsNotNull(w.Parts.Place(new PlacedPart { Kind = PartKind.Rock, X = 0.5f, Z = 0.5f, Scale = 1f, R = 120, G = 120, B = 120 }, w.Terrain, out string why), why);
            w.Requests.CheckConditions(w);
            Assert.IsFalse(w.Requests.Open.Contains(deco));

            int species = RequestBoard.SpeciesPresent(w);
            var variety = new Request { Id = 53, Kind = RequestKind.Variety, Target = species + 1, Day = Monday, Reward = 30f, Xp = 40 };
            w.Requests.Open.Add(variety);
            w.Requests.CheckConditions(w);
            Assert.IsTrue(w.Requests.Open.Contains(variety));
            byte other = 0;
            while (RequestBoard.WishMet(w, other)) other++;
            w.AddFrog(1f, 1f, other, Sex.Female);
            w.Requests.CheckConditions(w);
            Assert.IsFalse(w.Requests.Open.Contains(variety));
        }

        [Test]
        public void Healthy_NeedsMinutesInARow()
        {
            var w = Tank();
            var r = new Request { Id = 54, Kind = RequestKind.Healthy, Target = 3, Day = Monday, Reward = 30f, Xp = 40 };
            w.Requests.Open.Add(r);
            w.Requests.HealthMinute(w, 90);
            w.Requests.HealthMinute(w, 90);
            w.Requests.HealthMinute(w, 50);
            Assert.AreEqual(0f, r.Progress, "the streak broke");
            for (int k = 0; k < 3; k++) w.Requests.HealthMinute(w, 85);
            Assert.IsFalse(w.Requests.Open.Contains(r));
        }

        [Test]
        public void Mutant_CountsWhenSuchAFrogGrowsUp()
        {
            var w = Tank();
            var r = new Request { Id = 55, Kind = RequestKind.Mutant, A = (byte)Mutation.Teeth, Target = 1, Day = Monday, Reward = 30f, Xp = 40 };
            w.Requests.Open.Add(r);
            int i = w.AddFrog(0f, 0f, 0, Sex.Female);
            w.Requests.NoteGrownUp(w, i);
            Assert.IsTrue(w.Requests.Open.Contains(r), "no teeth");
            var g = w.Agents.Genes[i];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, 2);
            w.Agents.Genes[i] = g;
            w.Requests.NoteGrownUp(w, i);
            Assert.IsFalse(w.Requests.Open.Contains(r));
        }

        [Test]
        public void VisitorWish_AsksForSomethingMissing_AndPaysATip()
        {
            var w = Tank();
            w.Economy.VisitorsPerMinute = 5f;
            w.Requests.WishTimer = 0.5f;
            w.Requests.UpdateWishes(w, 1f);
            var wish = w.Requests.LiveWish;
            Assert.IsNotNull(wish);
            Assert.IsFalse(RequestBoard.WishMet(w, wish.A), "it asks for something not in the tank");
            StringAssert.Contains("visitor", w.News);
            Assert.IsTrue(wish.A < 100 && w.Economy.SpeciesUnlocked(wish.A) || wish.A >= 100);

            float rep = w.Economy.Reputation;
            double money = w.Economy.Money;
            w.AddFrog(0f, 0f, wish.A, Sex.Male); // the starter tank has seen no mutations, so it is a species
            w.Requests.CheckConditions(w);
            Assert.IsNull(w.Requests.LiveWish);
            Assert.Greater(w.Economy.Money, money);
            Assert.Greater(w.Economy.Reputation, rep);
        }

        [Test]
        public void VisitorWish_RunsOut()
        {
            var w = Tank();
            w.Economy.VisitorsPerMinute = 5f;
            w.Requests.WishTimer = 0.5f;
            w.Requests.UpdateWishes(w, 1f);
            Assert.IsNotNull(w.Requests.LiveWish);
            var loop = new SimulationLoop(w);
            loop.AddSystem(new RequestSystem());
            for (int k = 0; k < (RequestBoard.WishSeconds + 5f) * 4; k++) loop.Advance(0.25);
            Assert.IsNull(w.Requests.LiveWish);
        }

        [Test]
        public void Requests_LeanTowardTheBuild()
        {
            var w = Tank();
            int plain = RequestBoard.Weight(w, RequestKind.Rides);
            w.Build.Nodes = (1UL << 30) | (1UL << 31); // Funhouse
            Assert.Greater(RequestBoard.Weight(w, RequestKind.Rides), plain);
            Assert.AreEqual(plain, RequestBoard.Weight(w, RequestKind.Mutant));
        }

        [Test]
        public void SameSaveAndDay_GiveTheSameRequests()
        {
            var a = Tank();
            var b = Tank();
            a.Requests.Refresh(a);
            b.Requests.Refresh(b);
            Assert.AreEqual(a.Requests.CountOpen, b.Requests.CountOpen);
            for (int k = 0; k < a.Requests.CountOpen; k++)
                Assert.AreEqual(a.Requests.Open[k].Describe(), b.Requests.Open[k].Describe());
        }

        [Test]
        public void Saves_KeepRequests()
        {
            var w = Tank();
            w.Requests.Refresh(w);
            w.Requests.Open[0].Progress = 2f;
            w.Economy.VisitorsPerMinute = 5f;
            w.Requests.WishTimer = 0.1f;
            w.Requests.UpdateWishes(w, 1f);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(w.Requests.CountOpen, back.Requests.CountOpen);
            for (int k = 0; k < w.Requests.CountOpen; k++)
            {
                Assert.AreEqual(w.Requests.Open[k].Describe(), back.Requests.Open[k].Describe());
                Assert.AreEqual(w.Requests.Open[k].Progress, back.Requests.Open[k].Progress);
                Assert.AreEqual(w.Requests.Open[k].Weekly, back.Requests.Open[k].Weekly);
                Assert.AreEqual(w.Requests.Open[k].Live, back.Requests.Open[k].Live);
            }
            Assert.AreEqual(w.Requests.LastDay, back.Requests.LastDay);
            Assert.AreEqual(w.Requests.Week, back.Requests.Week);
            Assert.AreEqual(w.Requests.NextId, back.Requests.NextId);
        }

        [Test]
        public void DayNumber_CountsFrom2000()
        {
            Assert.AreEqual(0, RequestBoard.DayNumber(new System.DateTime(2000, 1, 1, 18, 30, 0)));
            Assert.AreEqual(366, RequestBoard.DayNumber(new System.DateTime(2001, 1, 1)));
        }
    }
}
