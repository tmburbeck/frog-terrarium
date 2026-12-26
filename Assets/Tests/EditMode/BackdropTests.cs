using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Room upgrades, backdrops 1: back wall choices, its height, and the room, saved with the tank.</summary>
    public class BackdropTests
    {
        /// <summary>
        /// How many bytes come at the end of a save of this tank from version 36 on: the wall shaping
        /// (columns, every point, the bought flag), version 37's side walls (2 bytes) and version 40's front glass (2 bytes).
        /// </summary>
        internal static int SculptBytes(World w) => 2 + w.WallSculpt.Values.Length + 1 + 2 + 2 + 1 + 1 + 1 + 16 + 1 + 1 + 1 + 2 + 1 + 1 + 1 + 1 + 1 + 1 + 3 + 1 + 4; // version 79's round and glass bytes and their two bought flags, version 72's no-last-stage flag, version 71's three flags (no language, inventions or far future), version 70's no-factions flag, version 69's no-derby flag, version 68's no-trouble flag, version 67's no-expeditions flag, version 65's no-culture flag, version 64's no-commissions flag, version 63's no-goals flag, shaping, its bought flag, side walls, front glass, version 54's Alternative reality flag, then version 57's dry-ground flag and four glass fogs, then version 59's empty-soil flag, version 60's no-morph-genes flag, version 61's no-flies flag and version 62's two no-dents flags (tanks with no animals or fruit dishes)

        [Test]
        public void ANewTank_HasTheStylesOwnFullHeightBackWall_AndPicksItsRoom()
        {
            var w = new World(1);
            Assert.AreEqual(0, w.BackWall);
            Assert.AreEqual(100, w.BackWallHeight);
            Assert.IsFalse(w.BackWallHidden);
            Assert.AreEqual(0, w.Room);
            w.Style = 1;
            Assert.AreEqual(BackWallShapes.CorkBark, TankLooks.BackWallKind(w), "follows the style set");
            w.BackWall = 7;
            Assert.AreEqual(BackWallShapes.TempleRuins, TankLooks.BackWallKind(w));
            for (int k = 1; k < TankLooks.BackWalls.Length; k++)
                Assert.AreEqual(k - 1, TankLooks.BackWalls[k].Kind, "the list follows the panel kinds");
            Assert.AreEqual(BackWallShapes.KindCount + 1, TankLooks.BackWalls.Length);
        }

        [Test]
        public void MoneyMode_PaysForTheNewBackWallsOnce()
        {
            var w = new World(2);
            w.Economy.StartMoneyMode();
            Assert.IsTrue(TankLooks.BackWallOwned(w, 2), "the style sets' own panels are free");
            Assert.IsFalse(TankLooks.BackWallOwned(w, 6));
            Assert.IsTrue(TankLooks.UseBackWall(w, 6, out string why), why);
            Assert.AreEqual(Economy.StartingMoney - TankLooks.BackWalls[6].Cost, w.Economy.Money, 1e-6);
            Assert.IsTrue(TankLooks.UseBackWall(w, 0, out _));
            Assert.IsTrue(TankLooks.UseBackWall(w, 6, out _), "bought once");
            Assert.AreEqual(Economy.StartingMoney - TankLooks.BackWalls[6].Cost, w.Economy.Money, 1e-6);
            w.Economy.Money = 5;
            Assert.IsFalse(TankLooks.UseBackWall(w, 9, out why));
            Assert.AreEqual(6, w.BackWall);
            Assert.IsFalse(TankLooks.UseBackWall(w, 50, out _));
        }

        [Test]
        public void Height_IsKeptInTensFrom40To100()
        {
            var w = new World(3);
            TankLooks.SetBackWallHeight(w, 57);
            Assert.AreEqual(60, w.BackWallHeight);
            TankLooks.SetBackWallHeight(w, 5);
            Assert.AreEqual(40, w.BackWallHeight);
            TankLooks.SetBackWallHeight(w, 300);
            Assert.AreEqual(100, w.BackWallHeight);
        }

        [Test]
        public void TheBackdrop_IsSavedWithTheTank()
        {
            var w = new World(4);
            w.Economy.StartMoneyMode();
            Assert.IsTrue(TankLooks.UseBackWall(w, 8, out _));
            TankLooks.SetBackWallHeight(w, 70);
            w.BackWallHidden = true;
            w.Room = 2;
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(8, loaded.BackWall);
            Assert.AreEqual(70, loaded.BackWallHeight);
            Assert.IsTrue(loaded.BackWallHidden);
            Assert.AreEqual(2, loaded.Room);
            Assert.IsTrue(TankLooks.BackWallOwned(loaded, 8));
        }

        [Test]
        public void ASaveWithAnImpossibleBackWallHeight_IsRefused()
        {
            var w = new World(5);
            byte[] data = SaveSystem.ToBytes(w);
            data[data.Length - 21 - SculptBytes(w)] = 7; // the height: the hidden flag, the room, 4 bytes of back walls bought, version 30's two deep relief flags, version 31's table finish and add-ons, version 34's two living wall flags and version 35's eight bytes of sections come after it
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }

        [Test]
        public void SharedMaps_CarryTheTableAndBackdrop_OnlyWhenTheyAreNotTheDefaults()
        {
            var w = World.CreateStarterTank(6, 2, 2);
            string plain = MapFile.FromWorld(w, "Plain").ToText();
            Assert.AreEqual(1, FormatOf(plain), "a tank with the usual looks stays an old-format map that older games can open");

            w.Table = 1;
            w.BackWall = 9;
            w.BackWallHeight = 60;
            w.Room = 1;
            var text = MapFile.FromWorld(w, "Waterfall").ToText();
            Assert.AreEqual(4, FormatOf(text));
            var map = MapFile.FromText(text);
            Assert.AreEqual(1, map.Table);
            Assert.AreEqual(9, map.BackWall);
            Assert.AreEqual(60, map.BackWallHeight);
            Assert.AreEqual(1, map.Room);
            var fresh = map.CreateWorld(2, 2);
            fresh.Economy.StartMoneyMode();
            Assert.AreEqual(1, fresh.Table);
            Assert.AreEqual(9, fresh.BackWall);
            Assert.AreEqual(60, fresh.BackWallHeight);
            Assert.AreEqual(1, fresh.Room);
            Assert.IsTrue(TankLooks.TableOwned(fresh, 1) && TankLooks.BackWallOwned(fresh, 9), "the map's looks come with it");
            Assert.AreEqual(text.Substring(text.LastIndexOf('.')), MapFile.FromWorld(fresh, "Waterfall").ToText().Substring(text.LastIndexOf('.')),
                "the same map shared again has the same fingerprint");
        }

        /// <summary>The map format number: the first four bytes of the packed data (see ShareText.Pack).</summary>
        private static int FormatOf(string text)
        {
            string body = text.Substring(MapFile.TextPrefix.Length);
            body = body.Substring(0, body.LastIndexOf('.'));
            using (var input = new System.IO.MemoryStream(System.Convert.FromBase64String(body)))
            using (var z = new System.IO.Compression.DeflateStream(input, System.IO.Compression.CompressionMode.Decompress))
            {
                var head = new byte[4];
                int got = 0;
                while (got < 4) got += z.Read(head, got, 4 - got);
                return System.BitConverter.ToInt32(head, 0);
            }
        }
    }
}
