using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Buildable backdrop part 1: the back wall split into sections, each with its own theme and height.</summary>
    public class WallSectionTests
    {
        [Test]
        public void ANewTank_HasOneSection()
        {
            var w = new World(40);
            Assert.AreEqual(1, TankLooks.SectionCount(w));
            Assert.AreEqual(TankLooks.BackWallKind(w), TankLooks.BackWallKind(w, 0));
        }

        [Test]
        public void Sections_SitSideBySide_AcrossTheWholeWall()
        {
            for (int count = 1; count <= TankLooks.MaxWallSections; count++)
            {
                float left = -10f;
                for (int i = 0; i < count; i++)
                {
                    TankLooks.SectionSpan(count, i, 20f, out float middle, out float width);
                    Assert.AreEqual(20f / count, width, 1e-5f);
                    Assert.AreEqual(left, middle - width * 0.5f, 1e-4f, count + " sections: no gap or overlap");
                    left = middle + width * 0.5f;
                }
                Assert.AreEqual(10f, left, 1e-4f, "the last section ends at the right glass");
            }
        }

        [Test]
        public void ANewSection_StartsAsACopyOfTheOneToItsLeft_ThenChangesOnItsOwn()
        {
            var w = new World(41);
            Assert.IsTrue(TankLooks.UseBackWall(w, 7, out string why), why); // temple ruins
            TankLooks.SetBackWallHeight(w, 80);
            Assert.IsTrue(TankLooks.SetWallSections(w, 3, out why), why);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(BackWallShapes.TempleRuins, TankLooks.BackWallKind(w, i));
                Assert.AreEqual(80, (int)w.SectionHeights[i]);
            }
            Assert.IsTrue(TankLooks.UseBackWall(w, 2, 9, out why), why); // waterfall rock on the right
            TankLooks.SetBackWallHeight(w, 1, 47);
            Assert.AreEqual(BackWallShapes.WaterfallRock, TankLooks.BackWallKind(w, 2));
            Assert.AreEqual(BackWallShapes.TempleRuins, TankLooks.BackWallKind(w, 0), "the others stay as they were");
            Assert.AreEqual(50, (int)w.SectionHeights[1], "heights round to tens");
            Assert.AreEqual(80, (int)w.BackWallHeight);

            Assert.IsFalse(TankLooks.SetWallSections(w, 0, out _));
            Assert.IsFalse(TankLooks.SetWallSections(w, 5, out _));
            Assert.IsTrue(TankLooks.SetWallSections(w, 1, out _), "joined back into one piece");
            Assert.AreEqual(1, TankLooks.SectionCount(w));
        }

        [Test]
        public void Sections_AreBoughtOnce_InMoneyMode()
        {
            var w = new World(42);
            w.Economy.StartMoneyMode();
            Assert.IsFalse(TankLooks.WallSectionsOwned(w));
            Assert.IsTrue(TankLooks.SetWallSections(w, 2, out string why), why);
            Assert.AreEqual(Economy.StartingMoney - TankLooks.WallSectionsCost, w.Economy.Money, 1e-6);
            Assert.IsTrue(TankLooks.SetWallSections(w, 1, out _));
            Assert.IsTrue(TankLooks.SetWallSections(w, 4, out _));
            Assert.AreEqual(Economy.StartingMoney - TankLooks.WallSectionsCost, w.Economy.Money, 1e-6, "paid for once");

            var poor = new World(43);
            poor.Economy.StartMoneyMode();
            poor.Economy.Money = 10;
            Assert.IsFalse(TankLooks.SetWallSections(poor, 2, out _));
            Assert.AreEqual(1, TankLooks.SectionCount(poor));
            Assert.IsTrue(TankLooks.SetWallSections(poor, 1, out _), "one piece is always free");

            Assert.IsTrue(TankLooks.SetWallSections(new World(44), 4, out _), "free in the sandbox");
        }

        [Test]
        public void SectionsOfTheSameTheme_DoNotLookCopied()
        {
            var a = BackWallShapes.Build(BackWallShapes.RockFace, 0, 8f, 5f, false, false, 1);
            var b = BackWallShapes.Build(BackWallShapes.RockFace, 0, 8f, 5f, false, false, 2);
            Assert.AreEqual(a.Positions.Length, b.Positions.Length);
            int differ = 0;
            for (int i = 0; i < a.Positions.Length; i++)
                if (System.Math.Abs(a.Positions[i].Z - b.Positions[i].Z) > 0.01f) differ++;
            Assert.Greater(differ, a.Positions.Length / 4, "another variant shapes the rock differently");
            var usual = BackWallShapes.Build(BackWallShapes.RockFace, 0, 8f, 5f);
            var zero = BackWallShapes.Build(BackWallShapes.RockFace, 0, 8f, 5f, false, false, 0);
            Assert.AreEqual(usual.Positions, zero.Positions, "variant 0 is the wall as it always was");
        }

        [Test]
        public void Sections_AreSaved_AndSharedInMaps()
        {
            var w = new World(45);
            w.Economy.StartMoneyMode();
            w.Economy.Money = 5000;
            Assert.IsTrue(TankLooks.SetWallSections(w, 3, out _));
            Assert.IsTrue(TankLooks.UseBackWall(w, 1, 8, out _)); // mushroom cave in the middle
            TankLooks.SetBackWallHeight(w, 2, 60);
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(3, (int)loaded.BackWallSections);
            Assert.AreEqual(BackWallShapes.MushroomCave, TankLooks.BackWallKind(loaded, 1));
            Assert.AreEqual(60, (int)loaded.SectionHeights[2]);
            Assert.IsTrue(loaded.Economy.WallSectionsOwned);
            Assert.IsTrue(TankLooks.BackWallOwned(loaded, 8));

            var map = MapFile.FromText(MapFile.FromWorld(w, "Three walls").ToText());
            Assert.AreEqual(3, (int)map.BackWallSections);
            var fresh = map.CreateWorld(2, 2);
            fresh.Economy.StartMoneyMode();
            Assert.AreEqual(3, (int)fresh.BackWallSections);
            Assert.AreEqual(BackWallShapes.MushroomCave, TankLooks.BackWallKind(fresh, 1));
            Assert.AreEqual(60, (int)fresh.SectionHeights[2]);
            Assert.IsTrue(TankLooks.WallSectionsOwned(fresh), "a map's sections come with it");
            Assert.IsTrue(TankLooks.BackWallOwned(fresh, 8), "and so do their themes");

            // A one-piece wall keeps the older map format, so older games still open it.
            var plain = MapFile.FromText(MapFile.FromWorld(new World(46), "Plain").ToText());
            Assert.AreEqual(1, (int)plain.BackWallSections);
        }

        [Test]
        public void ASaveWithTooManySections_IsRefused()
        {
            var w = new World(47);
            byte[] data = SaveSystem.ToBytes(w);
            data[data.Length - 8 - BackdropTests.SculptBytes(w)] = 5; // the number of sections: three themes, three heights and the bought flag come after it
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
            data[data.Length - 8 - BackdropTests.SculptBytes(w)] = 2;
            data[data.Length - 4 - BackdropTests.SculptBytes(w)] = 7; // section 2's height
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }
    }
}
