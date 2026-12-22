using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 6 part 3: highlight pings, choice events, star frogs, the favourite, shows and the collection.</summary>
    public class MomentTests
    {
        private static World Tank(bool money = true)
        {
            var w = World.CreateStarterTank(707, 6, 30);
            if (money) w.Economy.StartMoneyMode();
            return w;
        }

        private static int AFrog(World w)
        {
            for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) return i;
            Assert.Fail("The starter tank has no grown frogs.");
            return -1;
        }

        private static void Wait(World w, double seconds, params ISimSystem[] systems)
        {
            var loop = new SimulationLoop(w);
            foreach (var s in systems) loop.AddSystem(s);
            for (int k = 0; k < seconds * 4; k++) loop.Advance(0.25);
        }

        private static PlacedPart Place(World w, PartKind kind, float x, float z)
        {
            var placed = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = 200, G = 80, B = 60 }, w.Terrain, out string why);
            Assert.IsNotNull(placed, why);
            return placed;
        }

        [Test]
        public void SameKindOfHighlight_IsThrottled()
        {
            var w = Tank();
            var m = w.Moments;
            Assert.IsNotNull(m.Ping(w, HighlightKind.Squabble, "one", 0f, 0f));
            Assert.IsNull(m.Ping(w, HighlightKind.Squabble, "two", 0f, 0f));
            Assert.IsNotNull(m.Ping(w, HighlightKind.Escape, "other kind", 0f, 0f));
            Wait(w, MomentBoard.GapOf(HighlightKind.Squabble) + 1);
            Assert.IsNotNull(m.Ping(w, HighlightKind.Squabble, "three", 0f, 0f));
        }

        [Test]
        public void WatchingAHighlight_GivesMasteryOnce()
        {
            var w = Tank();
            var h = w.Moments.Ping(w, HighlightKind.Show, "show", 0f, 0f);
            long xp = w.Build.Xp;
            Assert.IsTrue(w.Moments.Watch(w, h.Id));
            Assert.AreEqual(xp + MomentBoard.XpPerWatch, w.Build.Xp);
            Assert.IsFalse(w.Moments.Watch(w, h.Id));
            Assert.AreEqual(xp + MomentBoard.XpPerWatch, w.Build.Xp);
        }

        [Test]
        public void Highlights_FadeAfterAMinute()
        {
            var w = Tank();
            w.Moments.Ping(w, HighlightKind.Show, "show", 0f, 0f);
            Wait(w, MomentBoard.HighlightSeconds + 2, new MomentSystem());
            Assert.AreEqual(0, w.Moments.Highlights.Count);
        }

        [Test]
        public void FirstRideOnAPiece_IsAHighlight_AndCounts()
        {
            var w = Tank();
            var slide = Place(w, PartKind.Slide, 0f, 0f);
            int i = AFrog(w);
            w.Moments.NoteRide(w, i, slide);
            w.Moments.NoteRide(w, i, slide);
            Assert.AreEqual(1, w.Moments.Highlights.FindAll(h => h.Kind == HighlightKind.FirstRide).Count);
            Assert.AreEqual(2, w.Moments.Find(w.Agents.Id[i]).Rides);
        }

        [Test]
        public void NotableFrog_BecomesAStar_WithATitle()
        {
            var w = Tank();
            int i = AFrog(w);
            int id = w.Agents.Id[i];
            for (int k = 0; k < 9; k++) w.Moments.NoteShowPlayed(w, i);
            Assert.IsFalse(w.Moments.Find(id).IsStar);
            w.Moments.NoteShowPlayed(w, i);
            var r = w.Moments.Find(id);
            Assert.IsTrue(r.IsStar);
            Assert.AreEqual("the Rock Star", r.Title);
            Assert.AreEqual("played 10 shows", r.Log);
            Assert.AreEqual(1, w.Moments.Stars(w).Count);
            Assert.IsTrue(w.Moments.Highlights.Exists(h => h.Kind == HighlightKind.NewStar && h.FrogId == id));
        }

        [Test]
        public void OnlyStarsCanBeTheFavourite_AndTheyBringVisitors()
        {
            var w = Tank();
            int i = AFrog(w);
            int id = w.Agents.Id[i];
            Assert.IsFalse(w.Moments.SetFavourite(w, id, out _));
            for (int k = 0; k < 10; k++) w.Moments.NoteShowPlayed(w, i);
            Assert.IsTrue(w.Moments.SetFavourite(w, id, out string why), why);
            Assert.IsTrue(w.Moments.FavouriteHere(w));
        }

        [Test]
        public void GoneStars_GoToTheHallOfFame()
        {
            var w = Tank();
            int i = AFrog(w);
            int id = w.Agents.Id[i];
            for (int k = 0; k < 10; k++) w.Moments.NoteShowPlayed(w, i);
            w.Moments.SetFavourite(w, id, out _);
            int other = -1;
            for (int k = 0; k < w.Agents.Count; k++) if (k != i && w.Agents.IsLandFrog(k)) { other = k; break; }
            if (other >= 0) w.Moments.NoteShowPlayed(w, other);
            w.Agents.RemoveAt(i);
            w.Moments.Tidy(w);
            Assert.IsNull(w.Moments.Find(id));
            Assert.AreEqual(1, w.Moments.HallOfFame.Count);
            StringAssert.Contains("the Rock Star", w.Moments.HallOfFame[0]);
            Assert.AreEqual(0, w.Moments.Favourite);
        }

        [Test]
        public void Choices_ComeOnlyInMoneyMode_AndGoAwayUnanswered()
        {
            var sandbox = Tank(false);
            sandbox.Moments.ChoiceTimer = 0.5f;
            sandbox.Moments.UpdateChoices(sandbox, 1f);
            Assert.IsNull(sandbox.Moments.Pending);

            var w = Tank();
            w.Moments.ChoiceTimer = 0.5f;
            w.Moments.UpdateChoices(w, 1f);
            Assert.IsNotNull(w.Moments.Pending);
            Assert.That(w.Moments.ChoiceTimer, Is.InRange(MomentBoard.ChoiceEveryMin, MomentBoard.ChoiceEveryMax));
            Assert.IsNotEmpty(w.Moments.Pending.Title);
            Assert.IsNotEmpty(w.Moments.Pending.Text);
            Wait(w, MomentBoard.ChoiceWaits + 2, new MomentSystem());
            Assert.IsNull(w.Moments.Pending);
        }

        [Test]
        public void EveryChoice_HasTwoWorkingAnswers()
        {
            foreach (ChoiceKind kind in System.Enum.GetValues(typeof(ChoiceKind)))
            {
                for (int option = 0; option < 2; option++)
                {
                    var w = Tank();
                    w.Economy.Money = 500f;
                    if (kind == ChoiceKind.Journalist)
                        for (int k = 0; k < 10; k++) w.Moments.NoteShowPlayed(w, AFrog(w));
                    var c = new Choice { Kind = kind, Expires = 1000.0 };
                    Assert.IsNotEmpty(c.Option(option), kind.ToString());
                    Assert.IsNotEmpty(c.Hint(option), kind.ToString());
                    w.Moments.Pending = c;
                    string said = w.Moments.Answer(w, option);
                    Assert.IsNotEmpty(said, kind + " " + option);
                    Assert.IsNull(w.Moments.Pending, kind + " " + option);
                    Assert.AreEqual(1, w.Moments.MarkOf(kind, option), kind + " " + option);
                }
            }
        }

        [Test]
        public void LettingTheStrayIn_AddsAFrog()
        {
            var w = Tank();
            int before = w.FrogCount();
            w.Moments.Pending = new Choice { Kind = ChoiceKind.StrayFrog, A = 0, Expires = 1000.0 };
            w.Moments.Answer(w, 0);
            Assert.AreEqual(before + 1, w.FrogCount());
        }

        [Test]
        public void Battery_WithNoMoney_LeavesTheChoiceOpen()
        {
            var w = Tank();
            w.Economy.Money = 1f;
            w.Moments.Pending = new Choice { Kind = ChoiceKind.PowerFlicker, Expires = 1000.0 };
            w.Moments.Answer(w, 0);
            Assert.IsNotNull(w.Moments.Pending);
            Assert.AreEqual(0, w.Moments.MarkOf(ChoiceKind.PowerFlicker, 0));
        }

        [Test]
        public void Shows_NeedPlayPieces_CostMoney_AndRest()
        {
            var w = Tank();
            Assert.IsFalse(w.Moments.StartShow(w, out string why));
            StringAssert.Contains("playground", why);
            Place(w, PartKind.Slide, 0f, 0f);
            w.Economy.Money = 100f;
            Assert.IsTrue(w.Moments.StartShow(w, out why), why);
            Assert.AreEqual(100f - MomentBoard.ShowCost, w.Economy.Money, 0.001f);
            Assert.IsTrue(w.Moments.ShowOn(w));
            Assert.Greater(w.Moments.ShowCrowd(w), 0f);
            Assert.IsFalse(w.Moments.StartShow(w, out _));
            Wait(w, MomentBoard.ShowSeconds + 1);
            Assert.IsFalse(w.Moments.ShowOn(w));
            Assert.AreEqual(0f, w.Moments.ShowCrowd(w));
            Assert.IsFalse(w.Moments.StartShow(w, out why));
            StringAssert.Contains("rest", why);
            Wait(w, MomentBoard.ShowCooldown - MomentBoard.ShowSeconds);
            Assert.IsTrue(w.Moments.StartShow(w, out why), why);
        }

        [Test]
        public void Collection_RemembersSpeciesSeen()
        {
            var w = Tank();
            w.Moments.NoteSpecies(w);
            Assert.AreNotEqual(0u, w.Moments.SpeciesSeen);
            Assert.AreNotEqual(0u, w.Moments.SpeciesSeen & (1u << w.Agents.Species[AFrog(w)]));
        }

        [Test]
        public void Saves_KeepMoments()
        {
            var w = Tank();
            int i = AFrog(w);
            int id = w.Agents.Id[i];
            for (int k = 0; k < 10; k++) w.Moments.NoteShowPlayed(w, i);
            w.Moments.NoteRide(w, i, Place(w, PartKind.Slide, 0f, 0f));
            w.Moments.SetFavourite(w, id, out _);
            w.Moments.HallOfFame.Add("Old Bob the Turf Boss: won 9 territory fights");
            w.Moments.Pending = new Choice { Kind = ChoiceKind.StrayFrog, A = 2, Expires = 150.0 };
            w.Moments.Marks[3] = 4;
            w.Moments.ChoiceTimer = 77f;
            w.Economy.Money = 100f;
            Assert.IsTrue(w.Moments.StartShow(w, out string why), why);
            w.Moments.NoteSpecies(w);

            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w)).Moments;
            var r = back.Find(id);
            Assert.IsNotNull(r);
            Assert.AreEqual(10, r.Shows);
            Assert.AreEqual(1, r.Rides);
            Assert.IsTrue(r.IsStar);
            Assert.AreEqual(id, back.Favourite);
            Assert.AreEqual(w.Moments.HallOfFame, back.HallOfFame);
            Assert.AreEqual(ChoiceKind.StrayFrog, back.Pending.Kind);
            Assert.AreEqual(2, back.Pending.A);
            Assert.AreEqual(150.0, back.Pending.Expires);
            Assert.AreEqual(4, back.Marks[3]);
            Assert.AreEqual(77f, back.ChoiceTimer);
            Assert.AreEqual(w.Moments.ShowUntil, back.ShowUntil);
            Assert.AreEqual(w.Moments.NextShowAt, back.NextShowAt);
            Assert.AreEqual(w.Moments.SpeciesSeen, back.SpeciesSeen);
            Assert.AreEqual(0, back.Highlights.Count); // highlights are not saved
        }
    }
}
