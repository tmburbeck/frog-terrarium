using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 6 parts 4 and 5: the story chapters, Chaos mode and the beginner mini tutorials.</summary>
    public class StoryTests
    {
        private static string BeatId(World w) => w.Story.Current?.Id ?? "(none)";

        /// <summary>Plays on until the given beat, finishing every beat on the way the quick way.</summary>
        private static void SkipTo(World w, string id)
        {
            for (int guard = 0; guard < 100 && BeatId(w) != id; guard++)
            {
                var beat = w.Story.Current;
                Assert.IsNotNull(beat, "the story ended before " + id);
                if (beat.Choice != null) Story.Choose(w, 1);
                else Story.Finish(w);
            }
            Assert.AreEqual(id, BeatId(w));
        }

        private static int AddToothed(World w)
        {
            w.FindDryGround(w.Random.Get("Test"), -2f, 2f, -2f, 2f, out float x, out float z);
            int i = w.AddFrog(x, z, 0, Sex.Male);
            var g = w.Agents.Genes[i];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, 1);
            w.Agents.Genes[i] = g;
            return i;
        }

        [Test]
        public void Story_StartsWithPipAndItsMate_InTheSandbox()
        {
            var w = Story.Start(1234);
            Assert.IsNotNull(w.Story);
            Assert.AreEqual(2, w.FrogCount());
            Assert.IsFalse(w.Economy.Enabled);
            Assert.AreEqual(1, w.Story.Chapter);
            Assert.IsTrue(w.Story.Current.Card);
            Assert.IsFalse(w.Story.MasteryOpen);
            StringAssert.Contains(SpeciesCatalog.FrogName(w.Story.PipId), Story.Fill(w, w.Story.Current.Text));
            Assert.IsFalse(Story.Fill(w, w.Story.Current.Text).Contains("{"));
        }

        [Test]
        public void Cards_WaitForTheReader()
        {
            var w = Story.Start(1);
            Story.Update(w, 1f);
            Assert.AreEqual("intro", BeatId(w));
            Assert.IsTrue(Story.Continue(w));
            Assert.AreEqual("look", BeatId(w));
            Assert.IsFalse(Story.Continue(w), "only cards are closed with Continue");
        }

        [Test]
        public void TutorialSteps_AreDoneByDoingThem()
        {
            var w = Story.Start(1);
            Story.Continue(w);
            Story.Update(w, 1f);
            Assert.AreEqual("look", BeatId(w));
            w.Story.Note(TutorialEvent.CameraMoved);
            Story.Update(w, 1f);
            Assert.AreEqual("frog", BeatId(w));
            Story.Update(w, 1f);
            Assert.AreEqual("frog", BeatId(w), "events from the last beat do not count for the next one");
            w.Story.Note(TutorialEvent.FrogSelected);
            Story.Update(w, 1f);
            Assert.AreEqual("health", BeatId(w));
        }

        [Test]
        public void Chapter2_OpensTheShop_AndTheRivalRace()
        {
            var w = Story.Start(2);
            SkipTo(w, "open");
            Assert.IsTrue(w.Economy.Enabled, "the shop opens with money mode");
            Story.Continue(w);
            Assert.AreEqual("visitors", BeatId(w));
            w.Economy.Visitors += 10;
            Story.Update(w, 1f);
            Assert.AreEqual("order", BeatId(w));
            w.Economy.EarnedContracts += 50;
            Story.Update(w, 1f);
            Assert.AreEqual("research", BeatId(w));
            w.Economy.Researched |= 1u << (int)Research.Feeder;
            Story.Update(w, 1f);
            Assert.AreEqual("partner", BeatId(w));
            double money = w.Economy.Money;
            StringAssert.Contains("Brett", Story.Choose(w, 0));
            Assert.AreEqual(money + Story.PartnerMoney, w.Economy.Money, 0.01);
            Assert.AreEqual(1, w.Story.Marks[Story.MarkRival]);
            Assert.AreEqual("rival", BeatId(w));
            Assert.AreEqual(Story.RivalStartFriend, w.Story.Rival);
            Story.Update(w, 60f);
            Assert.Greater(w.Story.Rival, Story.RivalStartFriend, "Sheen Pets keeps getting visitors");
            w.Economy.Visitors += 100;
            w.Economy.Reputation = 10f;
            Story.Update(w, 1f);
            Assert.AreEqual("rival", BeatId(w), "reputation is needed too");
            w.Economy.Reputation = 16f;
            Story.Update(w, 1f);
            Assert.AreEqual("end2", BeatId(w));
            Assert.IsFalse(w.Story.MasteryOpen);
            Story.Continue(w);
            Assert.IsTrue(w.Story.MasteryOpen);
            Assert.GreaterOrEqual(w.Build.Level, Story.MasteryPoints);
            Assert.AreEqual(3, w.Story.Chapter);
        }

        [Test]
        public void Foe_GetsReputation_AndATougherRival()
        {
            var w = Story.Start(3);
            SkipTo(w, "partner");
            w.Economy.Reputation = 10f;
            Story.Choose(w, 1);
            Assert.AreEqual(15f, w.Economy.Reputation, 0.01f);
            Assert.AreEqual(2, w.Story.Marks[Story.MarkRival]);
            Assert.AreEqual(Story.RivalStart, w.Story.Rival);
        }

        [Test]
        public void Chapter3_LaysAToothedClutch_AndSellingToVellPays()
        {
            var w = Story.Start(4);
            SkipTo(w, "eggs");
            int before = w.Agents.Count;
            Story.Continue(w); // the clutch is laid when the beat starts, so check after the card too
            Assert.IsTrue(w.MutationBoost);
            int toothedYoung = 0;
            for (int i = 0; i < w.Agents.Count; i++)
                if (w.Agents.Kind[i] == AgentKind.Frog && Mutations.Shows(w.Agents.Genes[i].Visible, Mutation.Teeth)) toothedYoung++;
            Assert.AreEqual(Story.ToothedClutch, toothedYoung);
            Assert.AreEqual("raise", BeatId(w));
            Story.Update(w, 1f);
            Assert.AreEqual("raise", BeatId(w), "eggs are not grown frogs yet");
            for (int k = 0; k < 3; k++) AddToothed(w);
            Story.Update(w, 1f);
            Assert.AreEqual("vell", BeatId(w));
            int frogs = w.FrogCount();
            double money = w.Economy.Money;
            Story.Choose(w, 1);
            Assert.AreEqual(2, w.Story.Marks[Story.MarkLineage]);
            Assert.AreEqual(frogs - 3, w.FrogCount());
            Assert.AreEqual(money + Story.VellMoney, w.Economy.Money, 0.01);
            Assert.GreaterOrEqual(w.Agents.IndexOf(w.Story.PipId), 0, "Pip is never sold");
        }

        [Test]
        public void Chapter3_LeadsToTheFair()
        {
            var w = Story.Start(5);
            SkipTo(w, "lab");
            w.DiscoveredMutations = 0b11;
            w.DiscoveredHybrids = 1;
            Story.Update(w, 1f);
            Assert.AreEqual("register", BeatId(w));
            w.Registered.Add(new RegisteredSpecies { Name = "Ferris frog" });
            Story.Update(w, 1f);
            Assert.AreEqual("end3", BeatId(w));
            Story.Continue(w);
            Assert.AreEqual(4, w.Story.Chapter);
            Assert.AreEqual("fair", BeatId(w));
            Assert.IsFalse(w.MutationBoost);
        }

        [Test]
        public void EarlierChoices_PickTheFairBeats()
        {
            var friend = Story.Start(13);
            SkipTo(friend, "partner");
            Story.Choose(friend, 0);
            SkipTo(friend, "fair");
            Story.Continue(friend);
            Assert.AreEqual("tip", BeatId(friend), "a partner gets Brett's tip");
            Story.Continue(friend);
            Assert.AreEqual("looks", BeatId(friend), "and no dirty trick");

            var foe = Story.Start(14);
            SkipTo(foe, "fair");
            Story.Continue(foe);
            Assert.AreEqual("sabotage", BeatId(foe), "turning Brett down brings the dirty trick");
            Story.Choose(foe, 0);
            Assert.AreEqual(1, foe.Story.Marks[Story.MarkSabotage]);
            Assert.AreEqual(Story.BrettScore - Story.BrettReported, Story.BrettFinal(foe));
            SkipTo(foe, "vell4");
            Assert.AreEqual(2, foe.Story.Marks[Story.MarkLineage], "selling to Vell brings her to the fair");
        }

        [Test]
        public void KeystonesWait_ThenTheFairGivesPoints()
        {
            var w = Story.Start(15);
            SkipTo(w, "lab");
            w.Build.AddXp(w, TankBuild.XpToReach(8));
            for (int k = 0; k < 5; k++) Assert.IsTrue(w.Build.Take(w, k, out string why), why);
            Assert.IsFalse(w.Build.Take(w, TankBuild.StarFrog, out string locked));
            StringAssert.Contains("chapter 4", locked);
            SkipTo(w, "keystone");
            Assert.GreaterOrEqual(w.Build.Level, Story.FairMastery);
            Assert.IsTrue(w.Build.Take(w, TankBuild.StarFrog, out string why2), why2);
            Story.Update(w, 1f);
            Assert.AreNotEqual("keystone", BeatId(w));
        }

        [Test]
        public void Judging_ScoresTheTank_AgainstSheenPets()
        {
            var w = Story.Start(16);
            SkipTo(w, "judging");
            Assert.Greater(w.Story.Marks[Story.MarkFair], 0);
            string said = Story.Fill(w, w.Story.Current.Text);
            StringAssert.Contains("Sheen Pets: " + Story.BrettFinal(w), said);
            StringAssert.Contains(w.Story.Score + " points", said);
            Story.Continue(w);
            Assert.AreEqual("end4", BeatId(w));
            StringAssert.Contains(w.Story.Marks[Story.MarkFair] == 1 ? "gold" : "silver", Story.Fill(w, w.Story.Current.Text));
        }

        [Test]
        public void Storm_TurnsEverythingOff_AndFrogsEscape_ButNeverPip()
        {
            var w = Story.Start(17);
            SkipTo(w, "storm");
            for (int k = 0; k < 4; k++) AddToothed(w); // Ms. Vell took some on the way
            int frogs = w.FrogCount();
            Story.Continue(w);
            Assert.AreEqual("roundup", BeatId(w));
            Assert.AreEqual(Story.StormEscapes, w.Escaped.Count);
            Assert.AreEqual(frogs - Story.StormEscapes, w.FrogCount());
            Assert.GreaterOrEqual(w.Agents.IndexOf(w.Story.PipId), 0);
            foreach (var d in w.Devices.All) Assert.IsFalse(d.Enabled);
            Story.Update(w, 1f);
            Assert.AreEqual("roundup", BeatId(w));
            w.BringBackEscapedFrogs();
            foreach (var d in w.Devices.All) d.Enabled = true;
            Story.Update(w, 1f);
            Assert.AreEqual("recover", BeatId(w));
        }

        [Test]
        public void LettingItRide_TurnsOnChaos_AndTheEpilogueEndsTheStory()
        {
            var w = Story.Start(18);
            SkipTo(w, "automate");
            w.Devices.Add(DeviceKind.Controller, 0f, 0f);
            Story.Update(w, 1f);
            Assert.AreEqual("lid", BeatId(w));
            Story.Choose(w, 1);
            Assert.IsTrue(w.Chaos);
            Assert.AreEqual(2, w.Story.Marks[Story.MarkEnding]);
            Assert.AreEqual("epilogue", BeatId(w));
            StringAssert.Contains("wink", Story.Fill(w, w.Story.Current.Text));
            Story.Continue(w);
            Assert.IsTrue(w.Story.Ended);
            Assert.IsNull(w.Story.Current);
            Story.Update(w, 1f);
        }

        [Test]
        public void Chaos_MakesChoicesComeTwiceAsOften_AndPayDouble()
        {
            var w = World.CreateStarterTank(19, 6, 30);
            w.Economy.StartMoneyMode();
            w.Chaos = true;
            w.Moments.ChoiceTimer = 0.5f;
            w.Moments.UpdateChoices(w, 1f);
            Assert.LessOrEqual(w.Moments.ChoiceTimer, MomentBoard.ChoiceEveryMax * 0.5f);
            double money = w.Economy.Money;
            w.Moments.Pending = new Choice { Kind = ChoiceKind.TappingKid, Expires = 1000.0 };
            w.Moments.Answer(w, 0);
            Assert.AreEqual(money + MomentBoard.KidTip * 2, w.Economy.Money, 0.01);
        }

        [Test]
        public void HealthGoal_MustHoldInARow()
        {
            var w = Story.Start(6);
            SkipTo(w, "settle");
            var loop = SimulationFactory.CreateDefault(w);
            for (int k = 0; k < 4 * 60 * 4 && BeatId(w) == "settle"; k++) loop.Advance(0.25);
            Assert.AreEqual("end1", BeatId(w), "a fresh classic tank stays healthy for two minutes");
        }

        [Test]
        public void Skip_OnlyWorksForChapterOneSteps()
        {
            var w = Story.Start(7);
            Assert.IsFalse(Story.Skip(w), "cards are read, not skipped");
            Story.Continue(w);
            Assert.IsTrue(Story.Skip(w));
            SkipTo(w, "visitors");
            Assert.IsFalse(Story.Skip(w));
        }

        [Test]
        public void Saves_KeepTheStory()
        {
            var w = Story.Start(8);
            SkipTo(w, "rival");
            w.Story.Rival = 33.5f;
            w.Story.Held = 12f;
            w.Story.Score = 17;
            w.Chaos = true;
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.IsTrue(back.Chaos);
            Assert.AreEqual(17, back.Story.Score);
            Assert.AreEqual(w.Story.BaseTime, back.Story.BaseTime);
            Assert.IsNotNull(back.Story);
            Assert.AreEqual("rival", back.Story.Current.Id);
            Assert.AreEqual(w.Story.PipId, back.Story.PipId);
            Assert.AreEqual(w.Story.MateId, back.Story.MateId);
            Assert.AreEqual(33.5f, back.Story.Rival);
            Assert.AreEqual(12f, back.Story.Held);
            Assert.AreEqual(w.Story.BaseVisitors, back.Story.BaseVisitors);
            Assert.AreEqual(w.Story.Marks, back.Story.Marks);
            Assert.IsNull(SaveSystem.FromBytes(SaveSystem.ToBytes(World.CreateStarterTank(1, 2, 2))).Story);
        }

        [Test]
        public void EveryBeat_HasWordsAndWorkingGoals()
        {
            var w = Story.Start(9);
            foreach (var chapter in Story.Chapters)
                foreach (var beat in chapter.Beats)
                {
                    Assert.IsNotEmpty(beat.Text, beat.Id);
                    Assert.IsFalse(Story.Fill(w, beat.Text + beat.Praise).Contains("{pip}"), beat.Id);
                    Assert.IsTrue(beat.Card || beat.Choice != null || beat.Goals.Length > 0, beat.Id + " has nothing to do");
                    foreach (var g in beat.Goals)
                    {
                        Assert.IsNotEmpty(g.Describe(), beat.Id);
                        if (g.Kind == StoryGoalKind.Step) Assert.GreaterOrEqual(Tutorial.IndexOf(g.Step), 0, beat.Id);
                    }
                }
        }

        [Test]
        public void Guides_ComeWhenTheirFeatureMatters_Once()
        {
            var sandbox = World.CreateStarterTank(10, 6, 30);
            Assert.IsNull(Guides.Due(sandbox, id => false), "a fresh sandbox tank needs no guide yet");

            var w = World.CreateStarterTank(11, 6, 30);
            w.Economy.StartMoneyMode();
            w.Economy.ResearchPoints = 1;
            var g = Guides.Due(w, id => false);
            Assert.AreEqual("research", g.Id);
            Assert.GreaterOrEqual(g.Steps.Length, 2);
            var seen = Guides.Split("research");
            Assert.IsNull(Guides.Due(w, seen.Contains));
            Assert.AreEqual("a,b", Guides.Join(Guides.Split(" a,,b ")));
        }

        [Test]
        public void MasteryGuide_WaitsForTheStory()
        {
            var w = Story.Start(12);
            SkipTo(w, "visitors");
            w.Build.AddXp(w, TankBuild.XpToReach(1));
            Assert.IsNull(Guides.Find("mastery").When(w) ? "due" : null, "Mastery is closed until the end of chapter 2");
        }
    }
}
