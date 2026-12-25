using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>UI polish part 3: the notes after an action, money pops and the menu sounds.</summary>
    public class UiFeedbackTests
    {
        [TestCase("Placed a heater.", NoteKind.Good)]
        [TestCase("Researched Misters!", NoteKind.Good)]
        [TestCase("The tank is now Large.", NoteKind.Good)]
        [TestCase("Not enough money for a heater.", NoteKind.Bad)]
        [TestCase("Can't build there: something is in the way.", NoteKind.Bad)]
        [TestCase("Glass frogs need research first (Money menu).", NoteKind.Bad)]
        [TestCase("You already own that.", NoteKind.Bad)]
        [TestCase("Added nothing: the tank is full, can't fit more.", NoteKind.Bad)]
        [TestCase("12 pieces, $36. Let go to build.", NoteKind.Note)]
        [TestCase("", NoteKind.Note)]
        public void ActionMessages_AreSortedByTheirWording(string text, NoteKind expected)
        {
            Assert.AreEqual(expected, UiFeedback.Classify(text));
        }

        [Test]
        public void OnlyBigGoodNews_RingsTheBell()
        {
            Assert.IsTrue(UiFeedback.IsMilestone("Researched Misters!"));
            Assert.IsFalse(UiFeedback.IsMilestone("Placed a heater."));
            Assert.IsFalse(UiFeedback.IsMilestone("Researched? Not enough points."));
        }

        [Test]
        public void Easing_StartsAtZero_EndsAtOne_AndNeverGoesBack()
        {
            Assert.AreEqual(0f, UiFeedback.Ease(0f), 1e-6f);
            Assert.AreEqual(1f, UiFeedback.Ease(1f), 1e-6f);
            Assert.AreEqual(1f, UiFeedback.Ease(3f), 1e-6f);
            float last = -1f;
            for (int i = 0; i <= 20; i++)
            {
                float v = UiFeedback.Ease(i / 20f);
                Assert.GreaterOrEqual(v, last);
                last = v;
            }
            Assert.Greater(UiFeedback.Ease(0.5f), 0.5f, "fast at first, gentle at the end");
        }

        [Test]
        public void MoneyTally_AddsUpSmallEarnings_ButShowsEverySpend()
        {
            var tally = new MoneyTally();
            Assert.AreEqual(0.0, tally.Update(100.0), "the first look just starts counting");
            Assert.AreEqual(0.0, tally.Update(102.0));
            Assert.AreEqual(0.0, tally.Update(104.0));
            Assert.AreEqual(6.0, tally.Update(106.0), 1e-9, "three $2 visitors make one +$6");
            Assert.AreEqual(-50.0, tally.Update(56.0), 1e-9);
            Assert.AreEqual(25.0, tally.Update(81.0), 1e-9);
            Assert.AreEqual(0.0, tally.Update(81.0));
            tally.Reset(5000.0);
            Assert.AreEqual(0.0, tally.Update(5000.0), "loading a game doesn't pop the jump");
        }

        [Test]
        public void MoneyTally_SavesUpTinyCosts_UntilTheyMakeADollar()
        {
            var tally = new MoneyTally();
            double money = 100.0, shown = 0.0;
            tally.Update(money);
            for (int i = 0; i < 100; i++)
            {
                money -= 0.03;
                double pop = tally.Update(money);
                if (pop == 0.0) continue;
                Assert.LessOrEqual(pop, -MoneyTally.SmallestSpend, "no \"-$0\" by the counter");
                shown += pop;
            }
            Assert.Less(shown, -1.9, "power bills still show in the end");
        }

        [Test]
        public void EveryMenuSound_IsShortQuietAndNotSilent()
        {
            for (int k = 0; k < UiSounds.Count; k++)
            {
                var s = UiSounds.Make((UiSound)k);
                Assert.Greater(s.Length, 0, ((UiSound)k).ToString());
                Assert.Less(s.Length, SoundSynth.SampleRate / 2, ((UiSound)k) + " should be under half a second");
                float peak = 0f;
                foreach (var v in s)
                {
                    Assert.IsFalse(float.IsNaN(v));
                    peak = Math.Max(peak, Math.Abs(v));
                }
                Assert.Greater(peak, 0.05f, ((UiSound)k) + " should be heard");
                Assert.LessOrEqual(peak, 1f, ((UiSound)k) + " must not clip");
            }
            CollectionAssert.AreEqual(UiSounds.Make(UiSound.Coin), UiSounds.Make(UiSound.Coin), "made the same every time");
        }
    }
}
