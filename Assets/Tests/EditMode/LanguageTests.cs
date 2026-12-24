using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Tanks far along in Alternative reality, for the tests of its last three stages.</summary>
    internal static class LateTank
    {
        /// <summary>Two founded factions of eight sparked grown frogs each, at the stage asked for.</summary>
        public static World At(byte stage, ulong seed = 41, byte second = 1)
        {
            var w = World.CreateStarterTank(seed, 0, 0);
            AwakeningState.Start(w);
            w.Awakening.Dismiss();
            w.Awakening.Leaps = 1;
            w.Awakening.Stage = stage;
            for (int k = 0; k < 16; k++)
            {
                int i = w.AddFrog(k * 0.3f - 2f, 1f, k < 8 ? (byte)0 : second, k % 2 == 0 ? Sex.Female : Sex.Male);
                var g = w.Agents.Genes[i];
                g.Boldness = 0.5f;
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 1);
                w.Agents.Genes[i] = g;
            }
            w.Factions.Step(w, 1f);
            return w;
        }

        /// <summary>Runs the whole simulation, with every need met.</summary>
        public static void Play(World w, int seconds, Action each = null)
        {
            var sim = SimulationFactory.CreateDefault(w);
            var a = w.Agents;
            for (int s = 0; s < seconds; s++)
            {
                if (s % 30 == 0)
                {
                    w.Dirt = 0f;
                    for (int i = 0; i < a.Count; i++) { a.Hunger[i] = 0f; a.Thirst[i] = 0f; a.Fatigue[i] = 0f; a.Stress[i] = 0f; }
                }
                for (int k = 0; k < 4; k++) sim.Advance(0.25);
                each?.Invoke();
            }
        }
    }

    /// <summary>Alternative reality, stage 4: words, learning them, dialects, borrowing and talking back.</summary>
    public class LanguageTests
    {
        private static World Talking(out Faction a, out Faction b, byte second = 1)
        {
            var w = LateTank.At(4, second: second);
            w.Language.Step(w, 1f);
            var known = w.Factions.Known;
            a = known[0]; b = known[1];
            return w;
        }

        private static void Teach(World w, Faction f, params Meaning[] words)
        {
            foreach (var m in words) w.Language.Of(f.Id).Known |= 1u << (int)m;
        }

        [Test]
        public void TenMeetings_OpenTheStage()
        {
            var w = LateTank.At(3);
            w.Factions.Meetings = LanguageState.MeetingsNeeded - 1;
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(3, w.Awakening.Stage);
            w.Language.Step(w, 1f);
            Assert.IsTrue(w.Language.Blank);
            w.Factions.Meetings++;
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(4, w.Awakening.Stage);
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.LanguageReady));
            w.Language.Step(w, 1f);
            Assert.AreEqual(2, w.Language.Tongues.Count);
        }

        [Test]
        public void EveryFaction_HasItsOwnWords_AllDifferent()
        {
            for (ulong seed = 1; seed < 40; seed++)
            {
                var w = LateTank.At(4, seed);
                w.Language.Step(w, 1f);
                foreach (var t in w.Language.Tongues)
                {
                    Assert.AreEqual(LanguageState.Meanings, new HashSet<string>(t.Words).Count);
                    foreach (string word in t.Words) Assert.That(word.Length, Is.InRange(2, 16), word);
                }
                Assert.Less(w.Language.Shared(w.Language.Tongues[0].Faction, w.Language.Tongues[1].Faction), 8, "different species, different words");
            }
        }

        [Test]
        public void FactionsOfOneSpecies_SpeakDialects_AndWordsCountAsAReason()
        {
            var w = Talking(out var a, out var b, second: 1);
            // Turn the second faction into relatives of the first and let it find its words again.
            b.Species = a.Species;
            w.Language.Tongues.RemoveAt(1);
            Teach(w, a, Meaning.Water, Meaning.Food, Meaning.Frog, Meaning.Friend, Meaning.Rival, Meaning.Rain, Meaning.Night, Meaning.Sun);
            w.Language.Step(w, 1f);
            int shared = w.Language.Shared(a.Id, b.Id);
            Assert.That(shared, Is.InRange(9, 23));
            Assert.Greater(w.Language.Of(b.Id).KnownCount, 0, "you can already read the words they share");
            Assert.IsTrue(w.Factions.Reasons(w, a, b).Exists(r => r.Text.Contains("words")));
        }

        [Test]
        public void Borrowing_AddsOneWordAtATime()
        {
            var w = Talking(out var a, out var b);
            int before = w.Language.Shared(a.Id, b.Id);
            for (int k = 1; k <= 3; k++)
            {
                w.Language.Borrow(w, a.Id, b.Id);
                Assert.AreEqual(before + k, w.Language.Shared(a.Id, b.Id));
            }
            Assert.AreEqual(LanguageState.Meanings, new HashSet<string>(w.Language.Of(b.Id).Words).Count);
        }

        [Test]
        public void HearingAWordOften_TeachesIt_AndFillsInTheSubtitle()
        {
            var w = Talking(out var a, out _);
            var t = w.Language.Of(a.Id);
            for (int s = 0; s < 6 * 3600 && w.Language.Learned == 0; s++) { w.Language.Puzzle = null; w.Language.PuzzleTimer = 99f; w.Language.Step(w, 1f); }
            Assert.Greater(w.Language.Learned, 0);
            Assert.AreEqual(0, w.Language.WorkedOut);
            t.Known = 1u << (int)Meaning.Food;
            var u = new Utterance { First = Meaning.Food, Second = Meaning.Small };
            Assert.AreEqual("FOOD " + t.Words[(int)Meaning.Small], LanguageState.Subtitle(t, u));
        }

        [Test]
        public void TheQuestion_HasOneRightAnswer_AndTheClueRulesOutTheOthers()
        {
            var w = Talking(out _, out _);
            int asked = 0;
            var goals = new[] { Goal.Eat, Goal.Drink, Goal.Sleep, Goal.Play, Goal.Defend, Goal.Hide, Goal.Socialise, Goal.Wander };
            for (int s = 0; s < 6000 && asked < 25; s++)
            {
                for (int i = 0; i < w.Agents.Count; i++) w.Agents.Goal[i] = goals[(i + s / 10) % goals.Length]; // plenty to talk about
                w.Language.Step(w, 1f);
                var p = w.Language.Puzzle;
                if (p == null) continue;
                asked++;
                Assert.AreEqual(3, new HashSet<Meaning>(p.Options).Count);
                int right = Array.IndexOf(p.Options, p.Word);
                Assert.GreaterOrEqual(right, 0);
                Assert.IsNotEmpty(LanguageState.Clue(p.Topic));
                int learned = w.Language.Learned;
                var t = w.Language.Of(p.Faction);
                if (asked % 3 == 0)
                {
                    Assert.IsFalse(w.Language.Answer(w, (right + 1) % 3, out string no));
                    StringAssert.Contains("does not mean", no);
                    Assert.AreEqual(learned, w.Language.Learned);
                    Assert.Greater(w.Language.PuzzleTimer, LanguageState.AskSoon);
                }
                else
                {
                    Assert.IsTrue(w.Language.Answer(w, right, out string yes), yes);
                    Assert.IsTrue(t.Knows(p.Word));
                    Assert.AreEqual(learned + 1, w.Language.Learned);
                }
            }
            Assert.AreEqual(25, asked);
            Assert.AreEqual(w.Language.Learned / LanguageState.WordsPerPoint, w.Language.Points);
            Assert.AreEqual(w.Goals.BonusPoints, w.Language.Points + w.Factions.Points + w.Culture.Points);
        }

        [Test]
        public void FrogsTalkAboutWhatTheyAreDoing()
        {
            var w = Talking(out _, out _);
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++) a.Goal[i] = Goal.Eat;
            for (int s = 0; s < 60; s++)
            {
                w.Language.Step(w, 1f);
                Assert.LessOrEqual(w.Language.Speaking.Count, LanguageState.MaxSpeaking);
                foreach (var u in w.Language.Speaking) { Assert.AreEqual(Topic.Hunting, u.Topic); Assert.AreEqual(Meaning.Food, u.First); }
            }
            Assert.IsTrue(w.Language.Of(w.Factions.Known[0].Id).Heard[(int)Meaning.Food] > 0);
        }

        [Test]
        public void TalkingBack_NeedsTheWords_ThenWorks()
        {
            var w = Talking(out var a, out var b);
            var s = w.Language;
            StringAssert.Contains("\"come\"", s.SayProblem(w, a, Saying.Gather));
            Assert.IsFalse(s.Say(w, a, Saying.Gather, 0f, 0f, out _));
            Teach(w, a, Meaning.Come, Meaning.Frog, Meaning.Good, Meaning.Home, Meaning.Rival, Meaning.Make);

            float before = w.Factions.Bond(a.Id, b.Id).Standing;
            Assert.IsTrue(s.Say(w, a, Saying.MakePeace, 0f, 0f, out string text), text);
            Assert.AreEqual(before + LanguageState.PeaceGain, w.Factions.Bond(a.Id, b.Id).Standing, 0.01f);
            Assert.IsFalse(s.Say(w, a, Saying.AllIsWell, 0f, 0f, out _), "a rest in between");

            s.SayTimer = 0f;
            for (int i = 0; i < w.Agents.Count; i++) w.Agents.Stress[i] = 0.5f;
            Assert.IsTrue(s.Say(w, a, Saying.AllIsWell, 0f, 0f, out text), text);
            for (int i = 0; i < w.Agents.Count; i++)
                Assert.AreEqual(w.Factions.Of(w.Agents.Id[i]) == a ? 0.5f - LanguageState.CalmGain : 0.5f, w.Agents.Stress[i], 1e-4f);

            s.SayTimer = 0f;
            w.Culture.NextMake = 50f;
            Assert.IsTrue(s.Say(w, a, Saying.MakeSomething, 0f, 0f, out text), text);
            Assert.AreEqual(0f, w.Culture.NextMake);
        }

        [Test]
        public void CalledFrogs_WalkOver_AndThenGoTheirOwnWay()
        {
            var w = Talking(out var a, out _);
            Teach(w, a, Meaning.Come, Meaning.Frog);
            float gx = 0f, gz = 0f;
            string text = "";
            bool said = false;
            for (int k = 0; k < 40 && !said; k++) // the first dry place there is
            {
                gx = a.X + (k % 8 - 4) * 0.5f;
                gz = a.Z + (k / 8 - 2) * 0.5f;
                said = w.Language.Say(w, a, Saying.Gather, gx, gz, out text);
            }
            Assert.IsTrue(said, text);
            var called = new List<int>();
            for (int i = 0; i < w.Agents.Count; i++) if (w.CalledTo(w.Agents.Id[i], out _, out _, out _, out _)) called.Add(w.Agents.Id[i]);
            Assert.AreEqual(LanguageState.GatherMost, called.Count);
            LateTank.Play(w, 30);
            int there = 0;
            foreach (int id in called)
            {
                int i = w.Agents.IndexOf(id);
                float dx = w.Agents.PosX[i] - gx, dz = w.Agents.PosZ[i] - gz;
                if (dx * dx + dz * dz < 1.2f) there++;
            }
            Assert.GreaterOrEqual(there, 3);
            for (int s = 0; s < 20; s++) w.Language.Step(w, 1f);
            foreach (int id in called) Assert.IsFalse(w.Language.PlaceFor(id, out _, out _, out _, out _));
        }

        [Test]
        public void LanguageSavesAndLoads_AndGoesOnTheSame()
        {
            var w = Talking(out var a, out _);
            for (int s = 0; s < 4000 && w.Language.Puzzle == null; s++) w.Language.Step(w, 1f);
            Assert.IsNotNull(w.Language.Puzzle);
            Teach(w, a, Meaning.Good);
            w.Language.Speaking.Clear(); // what is being said right now is not saved
            byte[] bytes = SaveSystem.ToBytes(w);
            var copy = SaveSystem.FromBytes(bytes);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(copy));
            for (int s = 0; s < 600; s++) { w.Language.Step(w, 1f); copy.Language.Step(copy, 1f); }
            CollectionAssert.AreEqual(SaveSystem.ToBytes(w), SaveSystem.ToBytes(copy));
        }
    }
}
