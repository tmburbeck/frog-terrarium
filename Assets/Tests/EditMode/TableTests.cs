using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Room upgrades, tables 1: the table the tank stands on.</summary>
    public class TableTests
    {
        [Test]
        public void ANewTank_StandsOnTheBasicTable()
        {
            var w = new World(3);
            Assert.AreEqual(0, w.Table);
            Assert.AreEqual(0f, TankLooks.Tables[0].Cost, "the basic table is free");
            foreach (var t in TankLooks.Tables)
            {
                Assert.IsNotEmpty(t.Name);
                Assert.IsNotEmpty(t.Description);
            }
        }

        [Test]
        public void MoneyMode_PaysForATableOnce()
        {
            var w = new World(4);
            w.Economy.StartMoneyMode();
            Assert.IsTrue(TankLooks.TableOwned(w, 0));
            Assert.IsFalse(TankLooks.TableOwned(w, 1));
            Assert.IsTrue(TankLooks.UseTable(w, 1, out string why), why);
            Assert.AreEqual(1, w.Table);
            Assert.AreEqual(Economy.StartingMoney - TankLooks.Tables[1].Cost, w.Economy.Money, 1e-6);
            Assert.IsTrue(TankLooks.UseTable(w, 0, out _));
            Assert.IsTrue(TankLooks.UseTable(w, 1, out _), "bought once, free to switch back");
            Assert.AreEqual(Economy.StartingMoney - TankLooks.Tables[1].Cost, w.Economy.Money, 1e-6);

            w.Economy.Money = 10;
            Assert.IsFalse(TankLooks.UseTable(w, 2, out why));
            StringAssert.Contains("Not enough money", why);
            Assert.AreEqual(1, w.Table, "a table you can't afford isn't used");
            Assert.IsFalse(TankLooks.UseTable(w, 99, out _));
        }

        [Test]
        public void Sandbox_TablesAreFree()
        {
            var w = new World(5);
            Assert.IsTrue(TankLooks.UseTable(w, 2, out string why), why);
            Assert.AreEqual(2, w.Table);
            Assert.IsTrue(TankLooks.TableOwned(w, 1));
        }

        [Test]
        public void TheTable_IsSavedWithTheTank()
        {
            var w = new World(6);
            w.Economy.StartMoneyMode();
            Assert.IsTrue(TankLooks.UseTable(w, 2, out _));
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(2, loaded.Table);
            Assert.IsTrue(TankLooks.TableOwned(loaded, 2));
            Assert.IsFalse(TankLooks.TableOwned(loaded, 1));
        }

        [Test]
        public void ASaveWithAnUnknownTable_IsRefused()
        {
            var w = new World(7);
            byte[] data = SaveSystem.ToBytes(w);
            // The table byte comes before the tables bought (4 bytes) and version 29's back wall,
            // height, hidden flag, room (4 bytes), back walls bought (4 bytes) and version 30's deep
            // relief flags (2 bytes).
            data[data.Length - 15] = 200;
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }

        [Test]
        public void EveryTable_StandsFromTheTankDownToTheFloor()
        {
            const float glassX = 10.03f, glassZ = 6.03f, height = 17f;
            TableShapes.TopHalf(glassX, glassZ, out float hx, out float hz);
            float x = hx / TableShapes.UnitsPerMetre, z = hz / TableShapes.UnitsPerMetre, h = height / TableShapes.UnitsPerMetre;
            for (int t = 0; t < TankLooks.Tables.Length; t++)
            {
                var m = TableShapes.Build(t, glassX, glassZ, height);
                Assert.Greater(m.Triangles.Length, 0, TankLooks.Tables[t].Name);
                Assert.AreEqual(0, m.Triangles.Length % 3);
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                foreach (var p in m.Positions)
                {
                    minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
                    minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
                    minZ = Math.Min(minZ, p.Z); maxZ = Math.Max(maxZ, p.Z);
                }
                string name = TankLooks.Tables[t].Name;
                Assert.AreEqual(0f, maxY, 1e-4f, name + ": the top is where the tank stands");
                Assert.AreEqual(-h, minY, 0.01f, name + ": it reaches the floor");
                Assert.AreEqual(-x, minX, 1e-3f, name);
                Assert.AreEqual(x, maxX, 1e-3f, name);
                Assert.AreEqual(z, maxZ, 1e-3f, name + ": nothing sticks out at the back");
                Assert.LessOrEqual(-minZ, z + 0.05f, name + ": only handles stick out at the front, a little");
                foreach (var n in m.Normals)
                    Assert.IsFalse(float.IsNaN(n.X) || float.IsNaN(n.Y) || float.IsNaN(n.Z), name + ": no broken normals");
                Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name + ": every corner has its surface");
            }
        }

        [Test]
        public void BiggerTanks_GetLongerTablesWithMoreLegsAndDoors()
        {
            Assert.AreEqual(2, TableShapes.LegsAlong(1.3f));
            Assert.AreEqual(3, TableShapes.LegsAlong(1.9f));
            Assert.AreEqual(4, TableShapes.LegsAlong(4.4f));
            for (float len = 0.5f; len < 6f; len += 0.25f)
                Assert.AreEqual(0, TableShapes.Doors(len) % 2, "doors come in pairs");
            Assert.Greater(TableShapes.Doors(3f), TableShapes.Doors(1.3f));

            foreach (int t in new[] { 0, 1, 2 })
            {
                var small = TableShapes.Build(t, 10f, 6f, 17f);
                var huge = TableShapes.Build(t, 16f, 10f, 17f);
                Assert.Greater(huge.Triangles.Length, small.Triangles.Length, TankLooks.Tables[t].Name + " gets more legs or doors");
            }
        }
    }
}
