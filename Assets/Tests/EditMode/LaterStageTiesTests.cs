using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Goals and choice cards about factions, language, inventions and the far future (Alternative reality, stages 3 to 6).</summary>
    public class LaterStageTiesTests
    {
        private static readonly GoalSize[] AllSizes = { GoalSize.Quick, GoalSize.Session, GoalSize.Long };

        /// <summary>A tank at a stage, in money mode, with what that stage and the ones before it bring.</summary>
        private static World Tank(byte stage, ulong seed = 41)
        {
            var w = LateTank.At(stage, seed);
            w.Economy.StartMoneyMode();
            w.Economy.Money = 1000f;
            w.Language.Step(w, 1f);
            if (stage >= 4) Teach(w, Meaning.Good, Meaning.Home);
            if (stage >= 5) { w.Tech.Invented = 1; w.Tech.StandUp(w, w.Random.Get("tech")); }
            if (stage >= 6)
            {
                w.Tech.Invented = (1 << TechState.Inventions) - 1;
                for (int i = 0; i < 4; i++) Twin(w, i);
                w.Future.Step(w, 1f);
            }
            return w;
        }

        private static void Teach(World w, params Meaning[] words)
        {
            foreach (var m in words) w.Language.Tongues[0].Known |= 1u << (int)m;
        }

        private static void Twin(World w, int i)
        {
            var g = w.Agents.Genes[i];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 2);
            w.Agents.Genes[i] = g;
        }

        private static HashSet<TankGoalKind> Kinds(World w)
        {
            var kinds = new HashSet<TankGoalKind>();
            foreach (var size in AllSizes)
                foreach (var g in GoalBoard.Possible(w, size, w.Random.Get("test")))
                {
                    if (g.Kind < TankGoalKind.HoldTalks) continue;
                    kinds.Add(g.Kind);
                    Assert.AreEqual(size, g.Size);
                    Assert.IsTrue(g.NeedsAwakening && g.DetailsFit);
                    Assert.IsNotEmpty(g.Describe(w));
                    Assert.IsNotEmpty(g.Hint(), g.Kind.ToString());
                    Assert.AreEqual(-1, g.Describe(w).IndexOf("landmark", StringComparison.Ordinal), g.Kind + " has words of its own");
                }
            return kinds;
        }

        /// <summary>Picks a goal the way the player does.</summary>
        private static TankGoal Pick(World w, TankGoalKind kind, int target, byte a = 0)
        {
            var g = new TankGoal { Kind = kind, Target = target, A = a };
            int s = (int)g.Size;
            w.Goals.Active[s] = null;
            w.Goals.Offers[s].Clear();
            w.Goals.Offers[s].Add(g);
            Assert.IsTrue(w.Goals.Pick(w, g.Size, 0));
            return g;
        }

        private static void AssertDone(World w, TankGoal g)
        {
            w.Goals.Update(w, 1f);
            Assert.IsNull(w.Goals.Active[(int)g.Size], g.Kind + " is done");
        }

        private static void AssertOpen(World w, TankGoal g)
        {
            w.Goals.Update(w, 1f);
            Assert.AreSame(g, w.Goals.Active[(int)g.Size], g.Kind + " is not done yet");
        }

        // ------------------------------------------------------------------ goals

        [Test]
        public void EachStage_BringsItsOwnGoals_AndTheyGoWithTheLastStage()
        {
            Assert.AreEqual(0, Kinds(Tank(2)).Count);
            CollectionAssert.AreEquivalent(new[] { TankGoalKind.HoldTalks, TankGoalKind.Allies, TankGoalKind.LongPeace }, Kinds(Tank(3)));
            var four = Kinds(Tank(4));
            foreach (var k in new[] { TankGoalKind.LearnWords, TankGoalKind.SpeakUp, TankGoalKind.WorkOutWords, TankGoalKind.Fluent }) CollectionAssert.Contains(four, k);
            Assert.AreEqual(7, four.Count);
            var five = Kinds(Tank(5));
            foreach (var k in new[] { TankGoalKind.LendHand, TankGoalKind.Invent, TankGoalKind.WalkUpright, TankGoalKind.Village }) CollectionAssert.Contains(five, k);
            Assert.AreEqual(11, five.Count);

            var w = Tank(6);
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++) a.PosX[i] = i < 4 ? -6f + 4f * i : 0f; // the Hush is spread out
            var g = a.Genes[0];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, 1);
            a.Genes[0] = g;
            var six = Kinds(w);
            foreach (var k in new[] { TankGoalKind.HushCircle, TankGoalKind.JoinHush, TankGoalKind.Visions, TankGoalKind.FinishLine }) CollectionAssert.Contains(six, k);

            w.Goals.Refresh(w);
            Pick(w, TankGoalKind.Visions, 1);
            w.Awakening.Stage = 7;
            Assert.AreEqual(0, Kinds(w).Count);
            w.DropAwakeAsks();
            Assert.IsNull(w.Goals.Active[1]);
        }

        [Test]
        public void SpeakingGoal_WaitsUntilThereIsSomethingToSay()
        {
            var w = LateTank.At(4);
            w.Language.Step(w, 1f);
            Assert.IsFalse(Kinds(w).Contains(TankGoalKind.SpeakUp));
            Teach(w, Meaning.Good);
            Assert.IsFalse(Kinds(w).Contains(TankGoalKind.SpeakUp));
            Teach(w, Meaning.Home);
            Assert.IsTrue(Kinds(w).Contains(TankGoalKind.SpeakUp));
        }

        [Test]
        public void TalksGoal_CountsTalksThatWereHeld()
        {
            var w = Tank(3);
            var known = w.Factions.Known;
            known[0].X = -3f; known[1].X = 3f;
            var g = Pick(w, TankGoalKind.HoldTalks, 1);
            Assert.IsTrue(w.Factions.StartTalks(w, known[0], known[1], TalkKind.NightWalk, out string why), why);
            AssertOpen(w, g);
            for (int s = 0; s < 60 && w.Factions.Meeting != null; s++)
            {
                for (int i = 0; i < w.Agents.Count; i++)
                    if (w.Factions.PlaceFor(w.Agents.Id[i], out float x, out float z, out _, out _)) { w.Agents.PosX[i] = x; w.Agents.PosZ[i] = z; }
                w.Factions.Step(w, 1f);
            }
            AssertDone(w, g);
        }

        [Test]
        public void PeaceGoals_NeedAnAlliance_AndAFeudStartsTheClockAgain()
        {
            var w = Tank(3);
            var bond = w.Factions.WorstPair();
            var allies = Pick(w, TankGoalKind.Allies, 1);
            var peace = Pick(w, TankGoalKind.LongPeace, 2, 2);
            AssertOpen(w, allies);
            Assert.AreEqual(0f, peace.Progress);
            bond.Allied = true;
            AssertDone(w, allies);
            w.Goals.Update(w, 60f);
            Assert.Greater(peace.Progress, 0.9f);
            bond.Feud = true;
            AssertOpen(w, peace);
            Assert.AreEqual(0f, peace.Progress);
            bond.Feud = false;
            w.Goals.Update(w, 119.5f);
            AssertDone(w, peace);
        }

        [Test]
        public void WordGoals_CountFromWhenTheyWerePicked()
        {
            var w = Tank(4);
            w.Language.Learned = 9;
            w.Language.WorkedOut = 5;
            var learn = Pick(w, TankGoalKind.LearnWords, 2);
            var work = Pick(w, TankGoalKind.WorkOutWords, 1);
            var fluent = Pick(w, TankGoalKind.Fluent, 5);
            Assert.AreEqual(2f, fluent.Progress);
            Assert.IsNotNull(w.Language.TeachOne(w, w.Language.Tongues[0].Faction));
            AssertOpen(w, learn);
            AssertOpen(w, work);
            Assert.AreEqual(1f, learn.Progress);
            w.Language.WorkedOut++;
            AssertDone(w, work);
            w.Language.TeachOne(w, w.Language.Tongues[0].Faction);
            AssertDone(w, learn);
            AssertOpen(w, fluent);
            w.Language.TeachOne(w, w.Language.Tongues[0].Faction);
            AssertDone(w, fluent);

            var say = Pick(w, TankGoalKind.SpeakUp, 1);
            Assert.IsTrue(w.Language.Say(w, w.Factions.Find(w.Language.Tongues[0].Faction), Saying.AllIsWell, 0f, 0f, out string text), text);
            AssertDone(w, say);
        }

        [Test]
        public void InventionGoals_CountHelpNewThingsAndBuildings()
        {
            var w = Tank(5);
            var hand = Pick(w, TankGoalKind.LendHand, 1);
            Assert.IsFalse(w.Tech.LendHand(w, out _), "nothing is being built");
            AssertOpen(w, hand);
            w.Tech.Project = new TechProject { What = Invention.Hut, Faction = w.Factions.Known[0].Id, Left = 100f };
            Assert.IsTrue(w.Tech.LendHand(w, out string why), why);
            AssertDone(w, hand);

            var invent = Pick(w, TankGoalKind.Invent, 1);
            AssertOpen(w, invent);
            w.Tech.Invented |= 1 << (int)Invention.Hut;
            AssertDone(w, invent);

            TechState.CountUpright(w, out _, out int upright);
            var walk = Pick(w, TankGoalKind.WalkUpright, upright + 1);
            AssertOpen(w, walk);
            Assert.IsTrue(w.Tech.StandUp(w, w.Random.Get("tech")));
            AssertDone(w, walk);

            var village = Pick(w, TankGoalKind.Village, 2);
            w.Tech.Built.Add(new FrogBuilding { PartId = 1 });
            AssertOpen(w, village);
            w.Tech.Built.Add(new FrogBuilding { PartId = 2 });
            AssertDone(w, village);
        }

        [Test]
        public void FarFutureGoals_CountTheHushVisionsAndLines()
        {
            var w = Tank(6);
            var a = w.Agents;
            for (int i = 0; i < 4; i++) { a.PosX[i] = -6f + 4f * i; a.PosZ[i] = 0f; }
            var circle = Pick(w, TankGoalKind.HushCircle, 3);
            Assert.AreEqual(1f, circle.Progress);
            a.PosX[0] = a.PosX[1] - 1.5f; a.PosX[2] = a.PosX[1] + 1.5f;
            AssertDone(w, circle);

            var join = Pick(w, TankGoalKind.JoinHush, 5);
            AssertOpen(w, join);
            Twin(w, 9);
            AssertDone(w, join);

            w.Future.Fulfilled = 2;
            var visions = Pick(w, TankGoalKind.Visions, 1);
            AssertOpen(w, visions);
            w.Future.Fulfilled++;
            AssertDone(w, visions);

            var line = Pick(w, TankGoalKind.FinishLine, 1);
            var f = w.Factions.Known[0];
            int given = 0;
            foreach (var kv in w.Factions.FamilyOf)
            {
                if (kv.Value != f.Id || given >= FutureState.LineTarget) continue;
                int i = a.IndexOf(kv.Key);
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, given == 0 ? 1 : 2);
                a.Genes[i] = g;
                if (given++ == 0) Assert.IsTrue(w.Future.StartLine(w, f, Mutation.Teeth));
            }
            AssertOpen(w, line);
            w.Future.Step(w, 1f);
            AssertDone(w, line);
        }

        // ------------------------------------------------------------------ choice cards

        private static HashSet<ChoiceKind> Deal(World w, int cards)
        {
            var seen = new HashSet<ChoiceKind>();
            for (int k = 0; k < cards; k++)
            {
                w.Moments.ChoiceTimer = 0f;
                w.Moments.UpdateChoices(w, 1f);
                var c = w.Moments.Pending;
                Assert.IsNotNull(c);
                if (c.OfLaterStage) Assert.IsTrue(seen.Add(c.Kind), c.Kind + " came twice");
                w.Moments.Marks[(int)c.Kind * 2]++;
                w.Moments.Pending = null;
            }
            return seen;
        }

        [Test]
        public void EachStage_BringsItsOwnCards()
        {
            // Never more cards than the pack holds, so none may come twice.
            Assert.AreEqual(0, Deal(Tank(2), 18).Count);
            Assert.AreEqual(2, Deal(Tank(3), 18).Count);
            Assert.AreEqual(4, Deal(Tank(4), 20).Count);
            Assert.AreEqual(6, Deal(Tank(5), 22).Count);
            Assert.AreEqual(8, Deal(Tank(6), 24).Count);
        }

        private static Choice Card(World w, ChoiceKind kind)
        {
            var known = w.Factions.Known;
            var c = new Choice { Kind = kind, Expires = 1e9, First = known[0].Id, Second = known[1].Id };
            if (kind == ChoiceKind.PatentClerk) c.First = (int)w.Tech.Newest.Value;
            Assert.IsTrue(c.Look(w), kind.ToString());
            w.Moments.Pending = c;
            return c;
        }

        [Test]
        public void EveryCard_ReadsWell_AndBothAnswersWork()
        {
            for (var kind = ChoiceKind.BorderDispute; kind <= ChoiceKind.StoneHums; kind++)
                for (int option = 0; option < 2; option++)
                {
                    var w = Tank(6);
                    var c = Card(w, kind);
                    Assert.AreNotEqual("The local paper", c.Title);
                    StringAssert.DoesNotContain("reporter", c.Text);
                    StringAssert.DoesNotContain("one faction", c.Text);
                    Assert.LessOrEqual(c.Text.Length, 175, "fits on the card");
                    Assert.AreNotEqual(c.Option(0), c.Option(1));
                    Assert.IsNotEmpty(c.Hint(option));
                    string said = w.Moments.Answer(w, option);
                    StringAssert.DoesNotContain("sorted itself out", said);
                    Assert.IsNull(w.Moments.Pending);
                    Assert.AreEqual(1, w.Moments.MarkOf(kind, option));
                }
        }

        [Test]
        public void FactionCards_MoveHowTheTwoGetOn()
        {
            foreach (var kind in new[] { ChoiceKind.BorderDispute, ChoiceKind.BannerPainter })
            {
                var w = Tank(3);
                var known = w.Factions.Known;
                var bond = w.Factions.Bond(known[0].Id, known[1].Id);
                Card(w, kind);
                w.Moments.Answer(w, 0);
                Assert.AreEqual(-MomentBoard.CardStanding, bond.Standing);
                if (kind == ChoiceKind.BorderDispute) { Assert.Greater(known[0].Reach, 1f); Assert.Less(known[1].Reach, 1f); }
                double money = w.Economy.Money;
                Card(w, kind);
                w.Moments.Answer(w, 1);
                Assert.AreEqual(0f, bond.Standing);
                Assert.Less(w.Economy.Money, money);

                w.Economy.Money = 0f;
                Card(w, kind);
                w.Moments.Answer(w, 1);
                Assert.IsNotNull(w.Moments.Pending, "can't pay, so it stays on the table");
                Assert.AreEqual(0f, bond.Standing);
            }
        }

        [Test]
        public void TheOtherCards_DoWhatTheySay()
        {
            var w = Tank(6);
            int learned = w.Language.Learned;
            Card(w, ChoiceKind.Professor);
            w.Moments.Answer(w, 1);
            Assert.AreEqual(learned + 1, w.Language.Learned);

            w.Tech.Project = new TechProject { What = Invention.Lamp, Faction = w.Factions.Known[0].Id, Left = 100f };
            Card(w, ChoiceKind.SpareParts);
            w.Moments.Answer(w, 0);
            Assert.AreEqual(TechState.HandShare, w.Tech.ShareDone(Invention.Lamp), 0.001f);
            Card(w, ChoiceKind.PatentClerk);
            w.Moments.Answer(w, 0);
            Assert.Greater(w.Tech.ShareDone(Invention.Lamp), TechState.HandShare);

            Assert.AreEqual(0, w.Future.Offers.Count);
            Card(w, ChoiceKind.StoneHums);
            w.Moments.Answer(w, 0);
            Assert.Greater(w.Future.Offers.Count, 0);
            Assert.IsTrue(w.Future.Choose(w, w.Future.Offers[0]));
            float left = w.Future.Left;
            Card(w, ChoiceKind.StoneHums);
            w.Moments.Answer(w, 0);
            Assert.AreEqual(left + FutureState.ExtraSeconds, w.Future.Left);
        }

        [Test]
        public void ACardAboutAFactionThatIsGone_GoesAway()
        {
            var w = Tank(3);
            var known = w.Factions.Known;
            var c = Card(w, ChoiceKind.BorderDispute);
            StringAssert.Contains(known[0].Name, c.Text);
            Assert.IsTrue(FactionState.Rename(known[0], "The New Name"));
            w.Moments.UpdateChoices(w, 1f);
            StringAssert.Contains("The New Name", w.Moments.Pending.Text);

            int id = known[1].Id;
            foreach (int frog in new List<int>(w.Factions.FamilyOf.Keys)) if (w.Factions.FamilyOf[frog] == id) w.Agents.RemoveAt(w.Agents.IndexOf(frog));
            w.Factions.Step(w, 1f);
            Assert.IsNull(SaveSystem.FromBytes(SaveSystem.ToBytes(w)).Moments.Pending, "a save from just then still opens");
            w.Moments.UpdateChoices(w, 1f);
            Assert.IsNull(w.Moments.Pending);
        }

        // ------------------------------------------------------------------ saves

        [Test]
        public void GoalsAndCards_SaveAndLoad()
        {
            var w = Tank(6);
            var learn = Pick(w, TankGoalKind.LearnWords, 3);
            w.Language.TeachOne(w, w.Language.Tongues[0].Faction);
            w.Goals.Update(w, 1f);
            Assert.AreEqual(1f, learn.Progress);
            var c = Card(w, ChoiceKind.BorderDispute);
            byte[] bytes = SaveSystem.ToBytes(w);
            var back = SaveSystem.FromBytes(bytes);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(back));
            Assert.AreEqual(c.Text, back.Moments.Pending.Text);
            Assert.AreEqual(1f, back.Goals.Active[0].Progress);
            back.Language.TeachOne(back, back.Language.Tongues[0].Faction);
            back.Goals.Update(back, 1f);
            Assert.AreEqual(2f, back.Goals.Active[0].Progress);
        }

        [Test]
        public void PlayedForAWhile_TheBoardAlwaysHasGoals_AndNothingBreaks()
        {
            var w = Tank(6);
            w.Moments.ChoiceTimer = 5f;
            int cards = 0;
            LateTank.Play(w, 240, () =>
            {
                for (int s = 0; s < GoalBoard.Sizes; s++) if (w.Goals.Active[s] == null && w.Goals.Offers[s].Count > 0) w.Goals.Pick(w, (GoalSize)s, 0);
                if (w.Moments.Pending == null) return;
                w.Moments.Answer(w, cards++ % 2);
                w.Moments.Pending = null;
                w.Moments.ChoiceTimer = 5f;
            });
            Assert.Greater(cards, 20);
            for (int s = 0; s < GoalBoard.Sizes; s++) Assert.IsTrue(w.Goals.Active[s] != null || w.Goals.Offers[s].Count > 0);
        }
    }
}
