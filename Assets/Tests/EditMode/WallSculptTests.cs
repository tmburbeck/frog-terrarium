using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Buildable backdrop part 2: shaping the back wall with the wall brush.</summary>
    public class WallSculptTests
    {
        [Test]
        public void ANewTank_HasAFlatWall_CoveringTheWholeBackGlass()
        {
            foreach (var size in TankLooks.Sizes)
            {
                var w = new World(50, size.HalfX, size.HalfZ);
                Assert.IsTrue(w.WallSculpt.IsFlat, size.Name);
                Assert.LessOrEqual(w.WallSculpt.ColumnX(0), -size.HalfX - 0.03f, size.Name + ": reaches the left glass");
                Assert.GreaterOrEqual(w.WallSculpt.ColumnX(w.WallSculpt.Cols - 1), size.HalfX + 0.03f, size.Name + ": reaches the right glass");
                Assert.GreaterOrEqual((WallSculpt.Rows - 1) * WallSculpt.Cell, WallSculpt.Height, "reaches the top");
            }
        }

        [Test]
        public void PushOut_Carve_Smooth_AndErase_DoWhatTheySay()
        {
            var s = WallSculpt.ForTank(10f);
            Assert.IsTrue(s.Apply(WallBrush.PushOut, 0f, 2f, 1f, 1f, 0.5f));
            float pushed = s.At(0f, 2f);
            Assert.Greater(pushed, 0.3f);
            Assert.AreEqual(0f, s.At(5f, 2f), 1e-6f, "far away is untouched");
            Assert.Greater(pushed, s.At(0.7f, 2f), "soft edges: less at the side of the brush");

            s.Apply(WallBrush.Carve, 5f, 2f, 1f, 1f, 0.5f);
            Assert.Less(s.At(5f, 2f), -0.3f);

            for (int k = 0; k < 20; k++) s.Apply(WallBrush.PushOut, 0f, 2f, 1f, 1f, 0.5f);
            Assert.AreEqual(1f, s.At(0f, 2f), 1e-6f, "never past the glass");

            var spike = WallSculpt.ForTank(10f);
            spike.Apply(WallBrush.PushOut, 0f, 2f, 0.4f, 1f, 0.5f); // one sharp point
            float peak = spike.At(0f, 2f);
            spike.Apply(WallBrush.Smooth, 0f, 2f, 1.5f, 1f, 0.5f);
            Assert.Less(spike.At(0f, 2f), peak, "smoothing softens the peak");
            Assert.Greater(spike.At(0.4f, 2f), 0f, "and spreads it to its neighbours");

            for (int k = 0; k < 20; k++) s.Apply(WallBrush.Erase, 0f, 2f, 3f, 1f, 0.5f);
            Assert.AreEqual(0f, s.At(0f, 2f), 1e-6f, "erased back to the theme's shape");
            Assert.Less(s.At(5f, 2f), -0.3f, "the carving elsewhere stays");
        }

        [Test]
        public void Strokes_UndoAndRedo_AndClearIsOneStep()
        {
            var s = WallSculpt.ForTank(10f);
            s.BeginStroke();
            s.Apply(WallBrush.PushOut, 0f, 2f, 1f, 1f, 0.5f);
            s.EndStroke();
            s.BeginStroke();
            s.EndStroke(); // changed nothing: not recorded
            Assert.AreEqual(1, s.UndoCount);
            int v = s.Version;
            Assert.IsTrue(s.Undo());
            Assert.IsTrue(s.IsFlat);
            Assert.Greater(s.Version, v, "the picture is told to rebuild");
            Assert.IsTrue(s.Redo());
            Assert.Greater(s.At(0f, 2f), 0.3f);
            s.Clear();
            Assert.IsTrue(s.IsFlat);
            Assert.IsTrue(s.Undo(), "clearing can be undone");
            Assert.IsFalse(s.IsFlat);
        }

        [Test]
        public void TheShaping_StaysInPlace_WhenTheTankGrows()
        {
            var w = new World(51);
            w.WallSculpt.Apply(WallBrush.PushOut, 3f, 2f, 1f, 1f, 0.5f);
            float before = w.WallSculpt.At(3f, 2f);
            int cols = w.WallSculpt.Cols;
            Assert.IsTrue(TankLooks.Upgrade(w, out string why), why);
            Assert.Greater(w.WallSculpt.Cols, cols);
            Assert.AreEqual(before, w.WallSculpt.At(3f, 2f), 0.02f, "the same spot of the wall");
            Assert.AreEqual(0f, w.WallSculpt.At(w.HalfSizeX - 0.5f, 2f), 1e-6f, "the new wall at the end is flat");
        }

        [Test]
        public void ShapingTheWall_ChangesThePanel_AndCarvesBehindItsUsualBack()
        {
            var flat = BackWallShapes.Build(BackWallShapes.RockFace, 0, 8f, 5f);
            var s = WallSculpt.ForTank(4f);
            for (int k = 0; k < 10; k++)
            {
                s.Apply(WallBrush.Carve, -2f, 2.5f, 1f, 1f, 0.5f);
                s.Apply(WallBrush.PushOut, 2f, 2.5f, 1f, 1f, 0.5f);
            }
            var shaped = BackWallShapes.Build(BackWallShapes.RockFace, 0, 8f, 5f, false, false, 0, s.At);
            shaped.Bounds(out var min, out var max);
            Assert.Greater(max.Z, BackWallShapes.Depth + 0.3f, "carved deeper than the theme goes");
            Assert.GreaterOrEqual(min.Z, 0f, "pushed out, but never into the tank");
            float nearCarve = 0f, nearPush = 9f;
            for (int i = 0; i < shaped.Positions.Length; i++)
            {
                var p = shaped.Positions[i];
                if (System.Math.Abs(p.Y - 2.5f) > 0.1f) continue;
                if (System.Math.Abs(p.X + 2f) < 0.1f) nearCarve = System.Math.Max(nearCarve, p.Z);
                if (System.Math.Abs(p.X - 2f) < 0.1f) nearPush = System.Math.Min(nearPush, p.Z);
            }
            Assert.Greater(nearCarve, BackWallShapes.Depth, "a hollow on the left");
            Assert.Less(nearPush, 0.1f, "a bulge almost touching the glass on the right");
            for (int k = 0; k < WallSculptTests_Kinds; k++)
            {
                var any = BackWallShapes.Build(k, 0, 8f, 5f, true, true, 1, s.At);
                any.Bounds(out min, out _);
                Assert.GreaterOrEqual(min.Z, 0f, BackWallShapes.Name(k) + ": nothing pokes into the tank");
            }
            Assert.AreEqual(flat.Positions.Length, BackWallShapes.Build(BackWallShapes.RockFace, 0, 8f, 5f).Positions.Length);
        }

        private const int WallSculptTests_Kinds = BackWallShapes.KindCount;

        [Test]
        public void TheBrush_IsBoughtOnce_InMoneyMode()
        {
            var w = new World(52);
            w.Economy.StartMoneyMode();
            Assert.IsFalse(TankLooks.WallSculptOwned(w));
            Assert.IsTrue(TankLooks.BuyWallSculpt(w, out string why), why);
            Assert.IsTrue(TankLooks.BuyWallSculpt(w, out _));
            Assert.AreEqual(Economy.StartingMoney - TankLooks.WallSculptCost, w.Economy.Money, 1e-6, "paid for once");

            var poor = new World(53);
            poor.Economy.StartMoneyMode();
            poor.Economy.Money = 10;
            Assert.IsFalse(TankLooks.BuyWallSculpt(poor, out _));
            Assert.IsTrue(TankLooks.WallSculptOwned(new World(54)), "free in the sandbox");
        }

        [Test]
        public void TheShaping_IsSaved_AndSharedInMaps()
        {
            var w = new World(55, 16f, 10f);
            w.Economy.WallSculptOwned = true;
            w.WallSculpt.Apply(WallBrush.PushOut, -6f, 3f, 2f, 1f, 0.5f);
            w.WallSculpt.Apply(WallBrush.Carve, 8f, 1f, 1.5f, 1f, 0.5f);
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(w.WallSculpt.Values, loaded.WallSculpt.Values);
            Assert.IsTrue(loaded.Economy.WallSculptOwned);

            var map = MapFile.FromText(MapFile.FromWorld(w, "Shaped wall").ToText());
            var fresh = map.CreateWorld(2, 2);
            Assert.AreEqual(w.WallSculpt.Values, fresh.WallSculpt.Values);
            fresh.Economy.StartMoneyMode();
            Assert.IsTrue(TankLooks.WallSculptOwned(fresh), "a shaped map comes with the brush");

            var plain = MapFile.FromText(MapFile.FromWorld(new World(56), "Plain").ToText());
            Assert.IsNull(plain.WallSculpt, "a flat wall keeps the older map format");
        }

        [Test]
        public void ASaveWithDamagedShaping_IsRefused()
        {
            var w = new World(57);
            byte[] data = SaveSystem.ToBytes(w);
            int cols = data.Length - BackdropTests.SculptBytes(w);
            data[cols] = 0xFF; data[cols + 1] = 0x7F; // far too many columns
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
            data = SaveSystem.ToBytes(w);
            data[cols + 5] = 0x80; // -128 is never written
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }
    }
}
