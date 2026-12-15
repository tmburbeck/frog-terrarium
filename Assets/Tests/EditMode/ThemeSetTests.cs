using System;
using System.Linq;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Themed landmarks part 14: theme sets (matching ground and back wall, themed music, landmark requests and postcards).</summary>
    public class ThemeSetTests
    {
        private static World Flat(bool money = false)
        {
            var w = new World(5);
            w.Environment.AmbientTemperature = 26f;
            w.Environment.AmbientHumidity = 60f;
            w.Environment.ResetToAmbient();
            if (money) w.Economy.StartMoneyMode();
            return w;
        }

        private static PlacedPart Place(World w, PartKind kind, float x, float z)
        {
            var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = 200, G = 180, B = 140 }, w.Terrain, out string why);
            Assert.IsNotNull(p, why);
            return p;
        }

        [Test]
        public void EveryLandmark_IsInExactlyOneSet_AndItsResearchUnlocksIt()
        {
            foreach (PartKind kind in Enum.GetValues(typeof(PartKind)))
            {
                int sets = ThemeSets.All.Count(t => t.Parts.Contains(kind));
                Assert.AreEqual(MadeShapes.IsLandmark(kind) ? 1 : 0, sets, kind + " belongs to one set if it is a landmark");
            }
            foreach (var t in ThemeSets.All)
            {
                Assert.IsNotEmpty(t.Parts, t.Name);
                Assert.That(t.Style, Is.InRange(0, TankLooks.Styles.Length - 1), t.Name);
                Assert.That(t.BackWall, Is.InRange(1, TankLooks.BackWalls.Length - 1), t.Name + " has a real back wall, not 'match the style'");
                Assert.IsFalse(string.IsNullOrEmpty(t.Place) || string.IsNullOrEmpty(t.Music), t.Name);
                foreach (var kind in t.Parts) Assert.AreEqual(Economy.InfoOf(t.Research).Name, Economy.UnlockedBy(kind), kind + " is unlocked by its set's research");
            }
            Assert.AreEqual(ThemeSets.Count, ScoreComposer.ThemeCount, "every set has its music");
        }

        [Test]
        public void NewGrounds_HaveTheirColours_AndBackWalls()
        {
            for (int s = TankLooks.FirstThemeStyle; s < TankLooks.Styles.Length; s++)
            {
                var st = TankLooks.Styles[s];
                Assert.AreEqual(12, st.Ground.Length, st.Name);
                Assert.AreEqual(18, st.Palette.Length, st.Name);
                Assert.That(BackWallShapes.ForStyle(s), Is.InRange(0, BackWallShapes.KindCount - 1), st.Name);
            }
        }

        [Test]
        public void Apply_PutsOnTheGroundAndEveryWallSection()
        {
            var w = Flat();
            w.BackWallSections = 3;
            int set = ThemeSets.Of(PartKind.Saloon);
            Assert.IsTrue(ThemeSets.Apply(w, set, out string why), why);
            Assert.AreEqual(TankLooks.RedRockStyle, w.Style);
            for (int k = 0; k < 3; k++) Assert.AreEqual(ThemeSets.All[set].BackWall, w.SectionWalls[k], "section " + k);
            Assert.IsTrue(ThemeSets.IsOn(w, set));
            Assert.IsFalse(ThemeSets.IsOn(w, ThemeSets.Of(PartKind.Pagoda)));
        }

        [Test]
        public void Apply_InMoneyMode_BuysWhatIsMissing_OrChangesNothing()
        {
            var w = Flat(money: true);
            int set = ThemeSets.Of(PartKind.Pagoda); // Zen garden ground ($150) and river stones (free)
            Assert.AreEqual(150f, ThemeSets.Cost(w, set), 0.01f);
            w.Economy.Money = 100;
            Assert.IsFalse(ThemeSets.Apply(w, set, out string why));
            StringAssert.Contains("$150", why);
            Assert.AreEqual(0, w.Style, "nothing changed");
            w.Economy.Money = 400;
            Assert.IsTrue(ThemeSets.Apply(w, set, out why), why);
            Assert.AreEqual(250, w.Economy.Money, 0.01, "paid once for the ground");
            Assert.AreEqual(0f, ThemeSets.Cost(w, set), "now owned");
            Assert.AreEqual(0f, ThemeSets.Cost(w, ThemeSets.Of(PartKind.Pavilion)), "the Chinese garden shares the ground and has a free wall");
        }

        [Test]
        public void TheMusic_FollowsTheSetWithTheMostPieces()
        {
            var w = Flat();
            Assert.AreEqual(-1, ThemeSets.Dominant(w));
            Place(w, PartKind.Saguaro, -3f, 0f);
            Place(w, PartKind.Campfire, -2f, 0f);
            Assert.AreEqual(-1, ThemeSets.Dominant(w), "two pieces are not enough");
            Place(w, PartKind.Tumbleweeds, 2f, 2f);
            Assert.AreEqual(ThemeSets.Of(PartKind.Campfire), ThemeSets.Dominant(w));
            Assert.AreEqual(3, ThemeSets.CountIn(w, ThemeSets.Of(PartKind.Saguaro)));
        }

        [Test]
        public void ThemedMusic_UsesTheThemesVoicesMostOfTheTime_AndStaysTheSame()
        {
            int set = ThemeSets.Of(PartKind.Saloon);
            int themed = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                var colour = new MusicColour(null, Biome.Classic, set);
                var a = ScoreComposer.Compose(MusicMood.Day, seed, colour);
                var b = ScoreComposer.Compose(MusicMood.Day, seed, colour);
                Assert.AreEqual(a.Title, b.Title);
                Assert.AreEqual(a.Notes.Count, b.Notes.Count, "the same piece every time");
                Assert.Greater(a.Notes.Count, 20);
                foreach (var n in a.Notes) Assert.That(n.Pitch, Is.InRange(20, 110));
                if (new[] { "Saloon", "Main Street", "Boardwalk", "Sheriff's" }.Any(w => a.Title.StartsWith(w))) themed++;
            }
            Assert.That(themed, Is.InRange(20, 38), "most pieces, not all, take the theme");

            // Every theme writes a sensible piece, day and night.
            for (int t = 0; t < ThemeSets.Count; t++)
                foreach (var mood in new[] { MusicMood.Day, MusicMood.Night, MusicMood.Building })
                    for (uint seed = 1; seed <= 6; seed++)
                    {
                        var s = ScoreComposer.Compose(mood, seed, new MusicColour(null, Biome.Classic, t));
                        Assert.Greater(s.Notes.Count, 20, ThemeSets.All[t].Name);
                        Assert.Greater(s.Length, 10f, ThemeSets.All[t].Name);
                    }
            Assert.AreEqual(0, new MusicColour(null, Biome.Classic).Theme, "no theme by default");
        }

        [Test]
        public void LandmarkRequest_IsAsked_WhenASetIsResearched_AndDoneByBuilding()
        {
            var w = Flat(money: true);
            Assert.IsFalse(RequestBoard.Possible(w, false).Contains(RequestKind.Landmarks), "nothing researched yet");
            w.Economy.Researched |= 1u << (int)Research.OpenRange;
            Assert.IsTrue(RequestBoard.Possible(w, false).Contains(RequestKind.Landmarks));
            Assert.IsFalse(RequestBoard.Possible(w, true).Contains(RequestKind.Landmarks), "not a weekly request");
            CollectionAssert.AreEqual(new[] { ThemeSets.Of(PartKind.Campfire) }, RequestBoard.LandmarkSets(w));

            var r = new Request { Id = 1, Kind = RequestKind.Landmarks, A = (byte)ThemeSets.Of(PartKind.Campfire), Target = 2, Reward = 30f, Xp = 40, Giver = "Grandpa Joe" };
            w.Requests.Open.Add(r);
            StringAssert.Contains("The open range", r.Describe());
            double money = w.Economy.Money;
            Place(w, PartKind.Campfire, -2f, 0f);
            w.Requests.CheckConditions(w);
            Assert.AreEqual(1f, r.Progress);
            Place(w, PartKind.Saguaro, 2f, 0f);
            w.Requests.CheckConditions(w);
            Assert.IsFalse(w.Requests.Open.Contains(r), "done");
            Assert.AreEqual(money + 30.0, w.Economy.Money, 0.01);
        }

        [Test]
        public void APhotoAtALandmark_FillsItsPostcardPage()
        {
            var w = Flat();
            var pagoda = Place(w, PartKind.Pagoda, 0f, 0f);
            int set = ThemeSets.Of(PartKind.Pagoda);
            Assert.AreEqual(set, ThemeSets.SetAt(w, 0f, -pagoda.SizeZ * 0.5f - 0.1f, 0), "beside it");
            Assert.AreEqual(-1, ThemeSets.SetAt(w, 4f, 4f, 0), "far away");
            Assert.AreEqual(set, ThemeSets.SetAt(w, 4f, 4f, pagoda.Id), "riding it");

            var plain = new PhotoSubject { Species = 0, Stage = LifeStage.Adult, X = 0.5f, Y = 0.5f, Size = 0.3f };
            var there = plain;
            there.Landmark = (byte)(set + 1);
            var a = PhotoJudge.Judge(new[] { plain });
            var b = PhotoJudge.Judge(new[] { there });
            Assert.IsFalse(a.Pages.Any(p => p.StartsWith("landmark:")));
            CollectionAssert.Contains(b.Pages, PhotoJudge.LandmarkPage(set));
            Assert.Greater(b.Points, a.Points, "a postcard shot scores a little more");
            StringAssert.Contains("in the Japanese garden", b.Caption);
            Assert.AreEqual("Postcard: Japanese garden", PhotoJudge.PageName(PhotoJudge.LandmarkPage(set)));
            CollectionAssert.Contains(PhotoJournal.AllPages(), PhotoJudge.LandmarkPage(set));
            CollectionAssert.DoesNotContain(PhotoJournal.WantablePages(), PhotoJudge.LandmarkPage(set), "not asked for: you may not have built it");
        }
    }
}
