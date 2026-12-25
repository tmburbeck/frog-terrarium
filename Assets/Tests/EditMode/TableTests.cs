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
            // relief flags (2 bytes), version 31's finish and add-ons (2 bytes) version 34's living wall flags (2 bytes) and version 35's sections (8 bytes).
            data[data.Length - 27 - BackdropTests.SculptBytes(w)] = 200;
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
        public void EveryTable_FitsInOneMesh_UnderEveryTank()
        {
            foreach (var size in TankLooks.Sizes)
                for (int t = 0; t < TankLooks.Tables.Length; t++)
                {
                    var m = TableShapes.Build(t, size.HalfX + 0.03f, size.HalfZ + 0.03f, 17f, TableShapes.AllAddOns);
                    Assert.Less(m.Positions.Length, 65000, TankLooks.Tables[t].Name + " under " + size.Name);
                }
        }

        [Test]
        public void ANewTable_IsPaidForOnce_AndSharedWithAMap()
        {
            var w = new World(24);
            w.Economy.StartMoneyMode();
            const int piano = 14;
            w.Economy.Money = TankLooks.Tables[piano].Cost;
            Assert.IsTrue(TankLooks.UseTable(w, piano, out string why), why);
            Assert.AreEqual(0, w.Economy.Money, 1e-6);
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(piano, (int)loaded.Table);
            Assert.IsTrue(TankLooks.TableOwned(loaded, piano));
            Assert.IsFalse(TankLooks.TableOwned(loaded, piano + 1));
            var fresh = MapFile.FromText(MapFile.FromWorld(w, "Recital").ToText()).CreateWorld(2, 2);
            Assert.AreEqual(piano, (int)fresh.Table);
        }

        [Test]
        public void Finishes_AndAddOns_AreSavedAndShared()
        {
            var w = World.CreateStarterTank(8, 2, 2);
            Assert.IsTrue(TankLooks.UseTable(w, 4, out string why), why);
            Assert.IsTrue(TankLooks.SetTableFinish(w, 3));
            Assert.IsFalse(TankLooks.SetTableFinish(w, TableShapes.Finishes.Length), "no such finish");
            Assert.IsTrue(TankLooks.SetTableAddOn(w, 0, true));
            Assert.IsTrue(TankLooks.SetTableAddOn(w, 4, true));
            Assert.IsTrue(TankLooks.SetTableAddOn(w, 2, true));
            Assert.IsTrue(TankLooks.SetTableAddOn(w, 2, false));
            Assert.AreEqual((1 << 0) | (1 << 4), (int)w.TableAddOns);

            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(4, (int)loaded.Table);
            Assert.AreEqual(3, (int)loaded.TableFinish);
            Assert.AreEqual((1 << 0) | (1 << 4), (int)loaded.TableAddOns);

            var map = MapFile.FromText(MapFile.FromWorld(w, "Books").ToText());
            Assert.AreEqual(4, (int)map.Table);
            Assert.AreEqual(3, (int)map.TableFinish);
            var fresh = map.CreateWorld(2, 2);
            Assert.AreEqual(4, (int)fresh.Table);
            Assert.AreEqual((1 << 0) | (1 << 4), (int)fresh.TableAddOns);
            Assert.IsTrue(TankLooks.TableOwned(fresh, 4));
        }

        [Test]
        public void RewardTables_OnePerSchool_EachUnlockedByItsKeystone()
        {
            var schools = new System.Collections.Generic.HashSet<BuildSchool>();
            for (int t = TankLooks.FirstRewardTable; t < TankLooks.FirstThirdSetTable; t++)
            {
                Assert.IsTrue(TankLooks.IsRewardTable(t));
                var node = TankBuild.All[TankLooks.Tables[t].Keystone];
                Assert.IsTrue(node.Keystone, TankLooks.Tables[t].Name);
                Assert.IsTrue(schools.Add(node.School), "one reward table per school");
            }
            Assert.AreEqual(6, schools.Count);
            for (int t = 0; t < TankLooks.FirstRewardTable; t++) Assert.IsFalse(TankLooks.IsRewardTable(t));
            for (int t = TankLooks.FirstThirdSetTable; t < TankLooks.Tables.Length; t++)
            {
                Assert.IsFalse(TankLooks.IsRewardTable(t), TankLooks.Tables[t].Name + " is bought, not earned");
                Assert.Greater(TankLooks.Tables[t].Cost, 0f, TankLooks.Tables[t].Name);
            }
        }

        [Test]
        public void ARewardTable_IsLockedUntilItsKeystone_ThenFree()
        {
            var w = new World(21);
            w.Economy.StartMoneyMode();
            const int plinth = 5;
            Assert.IsFalse(TankLooks.TableOwned(w, plinth));
            Assert.IsFalse(TankLooks.UseTable(w, plinth, out string why));
            StringAssert.Contains("Star frog", why);
            Assert.AreEqual(0, w.Table);

            w.Build.Nodes |= 1UL << TankBuild.StarFrog;
            Assert.IsTrue(TankLooks.TableOwned(w, plinth));
            Assert.IsTrue(TankLooks.UseTable(w, plinth, out why), why);
            Assert.AreEqual(plinth, (int)w.Table);
            Assert.AreEqual(Economy.StartingMoney, w.Economy.Money, 1e-6, "rewards cost nothing");
        }

        [Test]
        public void AKeystone_UnlocksItsTableForGood_EvenAfterARespec()
        {
            var w = new World(22);
            w.Economy.StartMoneyMode();
            const int arcade = 8;
            w.Build.Nodes |= 1UL << TankBuild.PartyTank;
            new BuildSystem().Tick(w, 1f);
            StringAssert.Contains("arcade cabinet", w.News);
            w.Build.Nodes = 0; // given back
            Assert.IsTrue(TankLooks.TableOwned(w, arcade), "still unlocked");
            Assert.IsFalse(TankLooks.TableOwned(w, arcade + 1), "only its own school's table");

            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.IsTrue(TankLooks.TableOwned(loaded, arcade), "and saved");
        }

        [Test]
        public void ASharedMap_ShowsARewardTable_ButDoesNotGiveItAway()
        {
            var w = new World(23);
            w.Table = 10; // the frog statue
            var map = MapFile.FromText(MapFile.FromWorld(w, "Statues").ToText());
            Assert.AreEqual(10, (int)map.Table);
            var fresh = map.CreateWorld(2, 2);
            Assert.AreEqual(10, (int)fresh.Table, "the map's tank stands on it");
            Assert.AreEqual(0u, fresh.Economy.TablesOwned & (1u << 10), "but it is not unlocked");
        }

        [Test]
        public void ASaveWithAnUnknownAddOn_IsRefused()
        {
            var w = new World(9);
            byte[] data = SaveSystem.ToBytes(w);
            // The add-ons and finish come just before version 34's two living wall flags and version 35's eight bytes of sections.
            data[data.Length - 11 - BackdropTests.SculptBytes(w)] = 0xFF;
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
            data[data.Length - 11 - BackdropTests.SculptBytes(w)] = 0;
            data[data.Length - 12 - BackdropTests.SculptBytes(w)] = (byte)TableShapes.Finishes.Length;
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }

        [Test]
        public void Finishes_ChangeTheColour_AndAddOnsStandOnTheTopBesideTheGlass()
        {
            Assert.AreEqual(TableShapes.Finishes.Length, 5);
            for (int t = 0; t < TankLooks.Tables.Length; t++)
                for (int f = 1; f < TableShapes.Finishes.Length; f++)
                {
                    var own = TableShapes.BaseColour(t);
                    var c = TableShapes.BaseColour(t, f);
                    Assert.IsTrue(Math.Abs(c.X - own.X) + Math.Abs(c.Y - own.Y) + Math.Abs(c.Z - own.Z) > 0.02f || f == 2 && t == 3,
                        TankLooks.Tables[t].Name + " looks different with " + TableShapes.Finishes[f]);
                }

            const float glassX = 10.03f, glassZ = 6.03f, height = 17f;
            float gx = glassX / TableShapes.UnitsPerMetre, gz = glassZ / TableShapes.UnitsPerMetre;
            TableShapes.TopHalf(glassX, glassZ, out float hx, out float hz);
            float x = hx / TableShapes.UnitsPerMetre, z = hz / TableShapes.UnitsPerMetre;
            var plain = TableShapes.Build(0, glassX, glassZ, height);
            for (int k = 0; k < TableShapes.AddOnCount; k++)
            {
                var m = TableShapes.Build(0, glassX, glassZ, height, 1 << k);
                Assert.Greater(m.Positions.Length, plain.Positions.Length, TableShapes.AddOnNames[k] + " adds something");
                for (int i = plain.Positions.Length; i < m.Positions.Length; i++)
                {
                    var p = m.Positions[i];
                    string name = TableShapes.AddOnNames[k];
                    Assert.That(p.Y, Is.InRange(-0.001f, 0.45f), name + " stands on the table top");
                    // Below the top of the glass (5.2 units) it is beside the tank; only the lamp's head leans out over it.
                    if (p.Y < 5.3f / TableShapes.UnitsPerMetre) Assert.That(Math.Abs(p.X), Is.InRange(gx - 0.005f, x + 0.01f), name + " is beside the glass, on the table");
                    else Assert.AreEqual(0, k, name + ": only the desk lamp is taller than the tank");
                    Assert.LessOrEqual(Math.Abs(p.Z), z + 0.01f, name + " stays on the table");
                }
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

            foreach (int t in new[] { 0, 1, 2, 3, 4, 11, 12, 13, 14, 15, 16 })
            {
                var small = TableShapes.Build(t, 10f, 6f, 17f);
                var huge = TableShapes.Build(t, 16f, 10f, 17f);
                Assert.Greater(huge.Triangles.Length, small.Triangles.Length, TankLooks.Tables[t].Name + " gets more legs or doors");
            }
        }
    }
}
