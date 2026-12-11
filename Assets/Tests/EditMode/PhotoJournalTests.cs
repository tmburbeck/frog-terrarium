using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The photo journal: grading shots, best shot per page, wanted shots.</summary>
    public class PhotoJournalTests
    {
        private static PhotoSubject Frog(float x, float y, float size, ShotMoment doing = ShotMoment.Portrait, byte species = 0, ushort muts = 0) =>
            new PhotoSubject { Id = 1, Species = species, Stage = LifeStage.Adult, X = x, Y = y, Size = size, Doing = doing, Mutations = muts };

        [Test]
        public void NoFrogOrATinyOne_GetsNoStars()
        {
            Assert.AreEqual(0, PhotoJudge.Judge(new List<PhotoSubject>()).Stars);
            Assert.AreEqual(0, PhotoJudge.Judge(new[] { Frog(0.5f, 0.5f, 0.01f) }).Stars, "a speck in the distance");
            Assert.AreEqual(0, PhotoJudge.Judge(new[] { Frog(1.4f, 0.5f, 0.3f) }).Stars, "out of the frame");
        }

        [Test]
        public void BigCentredAndBusy_BeatsSmallAndOffToTheSide()
        {
            var meh = PhotoJudge.Judge(new[] { Frog(0.9f, 0.85f, 0.06f) });
            var nice = PhotoJudge.Judge(new[] { Frog(0.5f, 0.5f, 0.3f) });
            var great = PhotoJudge.Judge(new[] { Frog(0.5f, 0.48f, 0.3f, ShotMoment.Leaping) });
            Assert.AreEqual(1, meh.Stars);
            Assert.AreEqual(2, nice.Stars);
            Assert.AreEqual(3, great.Stars);
            Assert.Contains(PhotoJudge.MomentPage(ShotMoment.Leaping), great.Pages);
            Assert.Contains(PhotoJudge.SpeciesPage(0), great.Pages);
            Assert.IsNotEmpty(great.Caption);
        }

        [Test]
        public void TwoFrogsTogether_AndMutations_FillTheirPages()
        {
            ushort teeth = (ushort)(1 << (int)Mutation.Teeth);
            var r = PhotoJudge.Judge(new[] { Frog(0.45f, 0.5f, 0.2f, muts: teeth), Frog(0.6f, 0.5f, 0.18f, species: 1) });
            Assert.Contains(PhotoJudge.MomentPage(ShotMoment.Together), r.Pages);
            Assert.Contains(PhotoJudge.MutationPage((int)Mutation.Teeth), r.Pages);
            Assert.AreEqual(0, r.Main, "the frog with the mutation is the star");
        }

        [Test]
        public void TheJournal_KeepsTheBestShot_AndTicksOffWantedShots()
        {
            var j = PhotoJournal.FromText("");
            Assert.AreEqual(PhotoJournal.WantedCount, j.Wanted.Count);
            var first = j.Record(PhotoJudge.Judge(new[] { Frog(0.8f, 0.8f, 0.08f) }), "a.png");
            Assert.Contains(PhotoJudge.SpeciesPage(0), first.NewPages);
            var better = j.Record(PhotoJudge.Judge(new[] { Frog(0.5f, 0.5f, 0.3f) }), "b.png");
            Assert.Contains(PhotoJudge.SpeciesPage(0), better.Better);
            Assert.AreEqual("b.png", j.Best[PhotoJudge.SpeciesPage(0)].Photo);
            var worse = j.Record(PhotoJudge.Judge(new[] { Frog(0.9f, 0.9f, 0.05f) }), "c.png");
            Assert.IsEmpty(worse.Better);
            Assert.AreEqual("b.png", j.Best[PhotoJudge.SpeciesPage(0)].Photo, "a worse photo doesn't replace it");

            // Take each wanted shot: it comes off the list and a new one takes its place.
            string wanted = j.Wanted[0];
            int finished = j.WantedFinished;
            var shot = new PhotoResult { Stars = 3, Points = 1.2f, Caption = "x" };
            shot.Pages.Add(wanted);
            var done = j.Record(shot, "d.png");
            CollectionAssert.Contains(done.WantedDone, wanted);
            Assert.AreEqual(finished + 1, j.WantedFinished);
            Assert.AreEqual(PhotoJournal.WantedCount, j.Wanted.Count);
            CollectionAssert.DoesNotContain(j.Wanted, wanted);
        }

        [Test]
        public void TheJournal_SurvivesBeingWrittenAndRead_AndForgetsDeletedPhotos()
        {
            var j = PhotoJournal.FromText("");
            j.Record(PhotoJudge.Judge(new[] { Frog(0.5f, 0.5f, 0.3f, ShotMoment.Eating) }), "a.png");
            var back = PhotoJournal.FromText(j.ToText());
            Assert.AreEqual(j.Best.Count, back.Best.Count);
            CollectionAssert.AreEqual(j.Wanted, back.Wanted);
            Assert.AreEqual(3, back.Photos["a.png"].Key, "big, centred and eating");
            back.Forget(name => name != "a.png");
            Assert.AreEqual(0, back.Best.Count);
            Assert.IsNotNull(PhotoJournal.FromText("nonsense\nbest|broken"), "a damaged file never breaks the game");
            foreach (var page in PhotoJournal.AllPages()) Assert.IsNotEmpty(PhotoJudge.PageName(page));
        }
    }
}
