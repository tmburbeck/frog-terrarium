using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Room upgrades, backdrops level 4: the living wall (moss, ferns and vines on the back wall).</summary>
    public class LivingWallTests
    {
        [Test]
        public void ALivingWall_AddsPlants_ThatStayBehindTheGlass()
        {
            for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
            {
                var bare = BackWallShapes.Build(kind, 0, 20f, 5f);
                var living = BackWallShapes.Build(kind, 0, 20f, 5f, false, true);
                string name = BackWallShapes.Name(kind);
                Assert.Greater(living.Positions.Length, bare.Positions.Length + 1500, name + " grows moss, ferns and vines");
                living.Bounds(out var min, out var max);
                Assert.GreaterOrEqual(min.Z, 0f, name + ": no leaf pokes into the tank");
                Assert.LessOrEqual(max.Y, 5f + 1e-4f, name);
                int moss = 0, fern = 0, leaf = 0;
                for (int i = 0; i < living.Positions.Length; i++)
                {
                    var surface = (Surface)(int)living.Extras[i * 4];
                    if (surface == Surface.Moss) moss++;
                    else if (surface == Surface.Fern) fern++;
                    else if (surface == Surface.Leaf) leaf++;
                }
                Assert.Greater(moss, 0, name + " has moss");
                Assert.Greater(fern, 0, name + " has ferns");
                Assert.Greater(leaf, 0, name + " has vine leaves");
            }
        }

        [Test]
        public void TheLivingWall_IsBoughtOnce_ThenSwitchesOnAndOff()
        {
            var w = new World(31);
            w.Economy.StartMoneyMode();
            Assert.IsFalse(TankLooks.LivingWallOwned(w));
            Assert.IsTrue(TankLooks.UseLivingWall(w, true, out string why), why);
            Assert.IsTrue(w.BackWallLiving);
            Assert.AreEqual(Economy.StartingMoney - TankLooks.LivingWallCost, w.Economy.Money, 1e-6);
            Assert.IsTrue(TankLooks.UseLivingWall(w, false, out _));
            Assert.IsTrue(TankLooks.UseLivingWall(w, true, out _));
            Assert.AreEqual(Economy.StartingMoney - TankLooks.LivingWallCost, w.Economy.Money, 1e-6, "paid for once");

            var poor = new World(32);
            poor.Economy.StartMoneyMode();
            poor.Economy.Money = 10;
            Assert.IsFalse(TankLooks.UseLivingWall(poor, true, out why));
            Assert.IsFalse(poor.BackWallLiving);

            var sandbox = new World(33);
            Assert.IsTrue(TankLooks.UseLivingWall(sandbox, true, out _), "free in the sandbox");
        }

        [Test]
        public void TheLivingWall_IsSaved_AndSharedInMaps()
        {
            var w = new World(34);
            w.Economy.StartMoneyMode();
            Assert.IsTrue(TankLooks.UseLivingWall(w, true, out _));
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.IsTrue(loaded.BackWallLiving);
            Assert.IsTrue(loaded.Economy.LivingWallOwned);

            var map = MapFile.FromText(MapFile.FromWorld(w, "Jungle wall").ToText());
            Assert.IsTrue(map.BackWallLiving);
            var fresh = map.CreateWorld(2, 2);
            Assert.IsTrue(fresh.BackWallLiving);
            Assert.IsTrue(fresh.Economy.LivingWallOwned, "a map's living wall comes with it, like deep relief");

            var plain = MapFile.FromText(MapFile.FromWorld(new World(35), "Plain").ToText());
            Assert.IsFalse(plain.BackWallLiving);
        }
    }
}
