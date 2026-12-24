using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Buildable backdrop part 3: wall panels behind the side glasses too.</summary>
    public class SideWallTests
    {
        [Test]
        public void ANewTank_HasClearSideGlass()
        {
            Assert.AreEqual(0, (int)new World(60).SideWalls);
        }

        [Test]
        public void ASideWall_MatchesTheBackWallSectionNextToIt()
        {
            var w = new World(61);
            Assert.IsTrue(TankLooks.SetWallSections(w, 3, out string why), why);
            Assert.IsTrue(TankLooks.UseBackWall(w, 0, 7, out why), why); // temple ruins on the left
            Assert.IsTrue(TankLooks.UseBackWall(w, 2, 9, out why), why); // waterfall rock on the right
            Assert.AreEqual(BackWallShapes.TempleRuins, TankLooks.BackWallKind(w, TankLooks.SideWallSection(w, false)));
            Assert.AreEqual(BackWallShapes.WaterfallRock, TankLooks.BackWallKind(w, TankLooks.SideWallSection(w, true)));
            Assert.IsTrue(TankLooks.SetWallSections(w, 1, out why), why);
            Assert.AreEqual(0, TankLooks.SideWallSection(w, true), "one piece: both sides match it");
        }

        [Test]
        public void SideWalls_AreBoughtOnce_InMoneyMode()
        {
            var w = new World(62);
            w.Economy.StartMoneyMode();
            Assert.IsFalse(TankLooks.SideWallsOwned(w));
            Assert.IsTrue(TankLooks.SetSideWalls(w, TankLooks.SideWallLeft, out string why), why);
            Assert.IsTrue(TankLooks.SetSideWalls(w, TankLooks.SideWallBoth, out why), why);
            Assert.AreEqual(Economy.StartingMoney - TankLooks.SideWallsCost, w.Economy.Money, 1e-6, "paid for once");
            Assert.IsFalse(TankLooks.SetSideWalls(w, 4, out _));

            var poor = new World(63);
            poor.Economy.StartMoneyMode();
            poor.Economy.Money = 10;
            Assert.IsFalse(TankLooks.SetSideWalls(poor, TankLooks.SideWallRight, out _));
            Assert.AreEqual(0, (int)poor.SideWalls);
            Assert.IsTrue(TankLooks.SetSideWalls(poor, 0, out _), "clear glass is always free");
            Assert.IsTrue(TankLooks.SetSideWalls(new World(64), TankLooks.SideWallBoth, out _), "free in the sandbox");
        }

        [Test]
        public void SideWalls_AreSaved_AndSharedInMaps()
        {
            var w = new World(65);
            Assert.IsTrue(TankLooks.SetSideWalls(w, TankLooks.SideWallRight, out _));
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(TankLooks.SideWallRight, loaded.SideWalls);

            var map = MapFile.FromText(MapFile.FromWorld(w, "Right side").ToText());
            Assert.AreEqual(TankLooks.SideWallRight, map.SideWalls);
            Assert.IsNull(map.WallSculpt, "a flat wall stays flat");
            var fresh = map.CreateWorld(2, 2);
            fresh.Economy.StartMoneyMode();
            Assert.AreEqual(TankLooks.SideWallRight, fresh.SideWalls);
            Assert.IsTrue(TankLooks.SideWallsOwned(fresh), "a map's side walls come with it");

            // Shaped and with side walls: both survive.
            w.WallSculpt.Apply(WallBrush.Carve, 0f, 2f, 1f, 1f, 0.5f);
            var both = MapFile.FromText(MapFile.FromWorld(w, "Both").ToText()).CreateWorld(2, 2);
            Assert.AreEqual(w.WallSculpt.Values, both.WallSculpt.Values);
            Assert.AreEqual(TankLooks.SideWallRight, both.SideWalls);
        }

        [Test]
        public void ASaveWithUnknownSideWalls_IsRefused()
        {
            var w = new World(66);
            byte[] data = SaveSystem.ToBytes(w);
            data[data.Length - 38] = 4; // version 72's no-last-stage flag, version 71's three flags (no language, inventions or far future), version 70's no-factions flag, version 69's no-derby flag, version 68's no-trouble flag, version 67's no-expeditions flag, version 65's no-culture flag, version 64's no-commissions flag, version 63's no-goals flag, version 40's two front glass bytes, version 54's Alternative reality flag and version 57's water (17 bytes, dry), version 59's empty-soil flag, version 60's no-morph-genes flag, version 61's no-flies flag and version 62's two no-dents flags come after it
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }
    }
}
