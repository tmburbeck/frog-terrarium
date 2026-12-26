using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Buildable backdrop part 5: the bowfront tank, with curved front glass.</summary>
    public class BowfrontTests
    {
        [Test]
        public void ANewTank_HasAFlatFront()
        {
            var w = new World(70);
            Assert.AreEqual(0, (int)w.Bowfront);
            Assert.AreEqual(0f, BowShapes.Depth(w.HalfSizeX, w.Bowfront));
        }

        [Test]
        public void TheCurve_IsDeepestInTheMiddle_AndMeetsTheCorners()
        {
            float halfX = 10f, depth = BowShapes.Depth(halfX, 2);
            Assert.Greater(depth, BowShapes.Depth(halfX, 1), "the deep bow reaches further");
            Assert.AreEqual(depth, BowShapes.Offset(0f, halfX, depth), 1e-5f);
            Assert.AreEqual(0f, BowShapes.Offset(halfX, halfX, depth), 1e-5f, "it meets the corner posts");
            Assert.AreEqual(0f, BowShapes.Offset(-halfX, halfX, depth), 1e-5f);
            Assert.AreEqual(BowShapes.Offset(-4f, halfX, depth), BowShapes.Offset(4f, halfX, depth), 1e-5f, "the same on both sides");
            Assert.Less(BowShapes.Offset(6f, halfX, depth), BowShapes.Offset(3f, halfX, depth));
        }

        [Test]
        public void TheCurve_StaysOnTheTableTop_EvenForTheRoomTank()
        {
            foreach (var size in TankLooks.Sizes)
            {
                float depth = BowShapes.Depth(size.HalfX, 2);
                Assert.Less(depth + 0.1f, TableShapes.OverhangZ, size.Name + ": the glass and its rail stand on the table");
                Assert.Greater(depth, 0.5f, size.Name + ": you can see the curve");
            }
        }

        [Test]
        public void TheGlass_FacesOutwards_AndTurnsTowardTheSides()
        {
            BowShapes.Outward(0f, 10f, 2f, out float nx, out float nz);
            Assert.AreEqual(0f, nx, 1e-5f);
            Assert.AreEqual(-1f, nz, 1e-5f, "straight out at the middle");
            BowShapes.Outward(8f, 10f, 2f, out nx, out nz);
            Assert.Greater(nx, 0.1f, "turns toward the right side near the right corner");
            Assert.Less(nz, 0f);
            Assert.AreEqual(1f, nx * nx + nz * nz, 1e-4f);
            BowShapes.Outward(5f, 10f, 0f, out nx, out nz);
            Assert.AreEqual(0f, nx, 1e-5f, "a flat front faces straight out");
        }

        [Test]
        public void Bowfront_IsBoughtOnce_InMoneyMode()
        {
            var w = new World(71);
            w.Economy.StartMoneyMode();
            w.Economy.Money = 1000;
            Assert.IsFalse(TankLooks.BowfrontOwned(w));
            Assert.IsTrue(TankLooks.SetBowfront(w, 1, out string why), why);
            Assert.IsTrue(TankLooks.SetBowfront(w, 2, out why), why);
            Assert.AreEqual(1000 - TankLooks.BowfrontCost, w.Economy.Money, 1e-6, "paid for once");
            Assert.IsFalse(TankLooks.SetBowfront(w, 3, out _));
            Assert.AreEqual(2, (int)w.Bowfront);

            var poor = new World(72);
            poor.Economy.StartMoneyMode();
            poor.Economy.Money = 10;
            Assert.IsFalse(TankLooks.SetBowfront(poor, 1, out _));
            Assert.AreEqual(0, (int)poor.Bowfront);
            Assert.IsTrue(TankLooks.SetBowfront(poor, 0, out _), "a flat front is always free");
            Assert.IsTrue(TankLooks.SetBowfront(new World(73), 2, out _), "free in the sandbox");
        }

        [Test]
        public void Bowfront_IsSaved_AndSharedInMaps()
        {
            var w = new World(74);
            Assert.IsTrue(TankLooks.SetBowfront(w, 2, out _));
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(2, (int)loaded.Bowfront);

            var map = MapFile.FromText(MapFile.FromWorld(w, "Bowed").ToText());
            Assert.AreEqual(2, (int)map.Bowfront);
            var fresh = map.CreateWorld(2, 2);
            fresh.Economy.StartMoneyMode();
            Assert.AreEqual(2, (int)fresh.Bowfront);
            Assert.IsTrue(TankLooks.BowfrontOwned(fresh), "a map's curved glass comes with it");

            Assert.AreEqual(0, (int)MapFile.FromText(MapFile.FromWorld(new World(75), "Flat").ToText()).Bowfront);
        }

        [Test]
        public void ASaveWithAnUnknownFrontGlass_IsRefused()
        {
            var w = new World(76);
            byte[] data = SaveSystem.ToBytes(w);
            data[data.Length - 40] = 3; // version 79's four bytes, version 72's no-last-stage flag, version 71's three flags (no language, inventions or far future), version 70's no-factions flag, version 69's no-derby flag, version 68's no-trouble flag, version 67's no-expeditions flag, version 65's no-culture flag, version 64's no-commissions flag, version 63's no-goals flag, version 54's Alternative reality flag and version 57's water (17 bytes, dry), version 59's empty-soil flag, version 60's no-morph-genes flag, version 61's no-flies flag and version 62's two no-dents flags come after it
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }

        [Test]
        public void TheFrogsGround_StaysTheSame()
        {
            var w = new World(77);
            float halfZ = w.HalfSizeZ;
            Assert.IsTrue(TankLooks.SetBowfront(w, 2, out _));
            Assert.AreEqual(halfZ, w.HalfSizeZ, "looks only");
        }
    }
}
