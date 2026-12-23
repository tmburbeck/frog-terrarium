using System;
using System.IO;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Zooming toward the mouse pointer, spotting double-clicks, and the automatic save files.</summary>
    public class CameraAndAutosaveTests
    {
        private const float Min = 0.5f, Max = 60f, HalfX = 10f, HalfZ = 6f, Top = 5f;

        // A camera looking down at 45 degrees along +z.
        private static readonly float F = (float)Math.Sqrt(0.5);

        private struct Cam
        {
            public float X, Y, Z, D;
            public void Zoom(float px, float py, float pz, float factor) =>
                CameraMoves.ZoomToward(ref X, ref Y, ref Z, ref D, 0f, -F, F, px, py, pz, factor, Min, Max, HalfX, HalfZ, Top);
            /// <summary>Where a point shows on screen: sideways and up, divided by depth.</summary>
            public void Screen(float px, float py, float pz, out float sx, out float sy)
            {
                float rx = px - X, ry = py - (Y + F * D), rz = pz - (Z - F * D);
                float depth = -F * ry + F * rz;
                sx = rx / depth;
                sy = (F * ry + F * rz) / depth;
            }
        }

        [Test]
        public void Zoom_KeepsThePointUnderThePointer_InAndOut()
        {
            foreach (float factor in new[] { 0.85f, 0.4f, 1.15f })
            {
                var c = new Cam { Y = 1f, D = 18f };
                c.Screen(4f, 0.5f, 2f, out float sx, out float sy);
                for (int k = 0; k < 3; k++) c.Zoom(4f, 0.5f, 2f, factor);
                c.Screen(4f, 0.5f, 2f, out float sx2, out float sy2);
                // Zooming out may drift a touch, because the target is kept from sinking under the tank.
                float slack = factor < 1f ? 1e-3f : 0.02f;
                Assert.AreEqual(sx, sx2, slack, "sideways, factor " + factor);
                Assert.AreEqual(sy, sy2, slack, "up, factor " + factor);
            }
        }

        [Test]
        public void ZoomingIn_AlwaysReachesThePoint_EvenFromCloseUpSomewhereElse()
        {
            // Close to one end of the tank and pointing at the other: the old target is much nearer.
            var c = new Cam { X = -8f, Y = 0f, Z = -4f, D = 1f };
            for (int k = 0; k < 60; k++) c.Zoom(-2f, 0f, 5f, 0.85f);
            Assert.AreEqual(Min, c.D, 1e-3f);
            Assert.AreEqual(-2f, c.X, 0.5f);
            Assert.AreEqual(5f, c.Z, 0.5f);
        }

        [Test]
        public void ZoomingOut_StopsAtTheLimit_AndKeepsLookingAtTheTank()
        {
            var c = new Cam { X = 9f, Y = 0.2f, Z = 5f, D = 3f };
            for (int k = 0; k < 60; k++) c.Zoom(9.5f - k * 0.3f, 0f, 5.5f, 1.15f);
            Assert.LessOrEqual(c.D, Max + 1e-3f);
            Assert.Greater(c.D, 30f);
            Assert.LessOrEqual(Math.Abs(c.X), HalfX + 1e-3f);
            Assert.LessOrEqual(Math.Abs(c.Z), HalfZ + 1f);
        }

        [Test]
        public void DoubleClick_NeedsTwoPressesCloseInTimeAndPlace()
        {
            var d = new DoubleClick();
            Assert.IsFalse(d.Press(1f, 100f, 100f, 8f));
            Assert.IsTrue(d.WouldComplete(1.2f, 104f, 100f, 8f));
            Assert.IsTrue(d.Press(1.2f, 104f, 100f, 8f));
            Assert.IsFalse(d.Press(1.3f, 104f, 100f, 8f), "a third press starts afresh");
            Assert.IsFalse(d.Press(2f, 104f, 100f, 8f), "too late");
            Assert.IsFalse(d.Press(2.1f, 200f, 100f, 8f), "too far away");
            d.Forget();
            Assert.IsFalse(d.Press(2.2f, 200f, 100f, 8f));
        }

        [Test]
        public void Autosaves_OverwriteTheSameTank_AndKeepTheTanksBefore()
        {
            string folder = Path.Combine(Path.GetTempPath(), "frog-autosave-" + Guid.NewGuid().ToString("N"));
            try
            {
                var auto = new Autosaves(folder);
                string quick = Path.Combine(folder, "quicksave.ftsv");
                Assert.IsNull(auto.Newest(quick));
                auto.Write(new byte[] { 1 }, true);
                auto.Write(new byte[] { 2 }, false);
                Assert.AreEqual(2, File.ReadAllBytes(auto.PathOf(0))[0]);
                Assert.IsFalse(File.Exists(auto.PathOf(1)), "the same tank only uses one file");

                for (byte tank = 3; tank <= 6; tank++) auto.Write(new[] { tank }, true);
                Assert.AreEqual(6, File.ReadAllBytes(auto.PathOf(0))[0]);
                Assert.AreEqual(5, File.ReadAllBytes(auto.PathOf(1))[0]);
                Assert.AreEqual(4, File.ReadAllBytes(auto.PathOf(2))[0]);
                Assert.AreEqual(Autosaves.Kept, Directory.GetFiles(folder).Length, "nothing else is left behind");

                var now = DateTime.UtcNow;
                File.WriteAllBytes(quick, new byte[] { 9 });
                for (int k = 0; k < Autosaves.Kept; k++) File.SetLastWriteTimeUtc(auto.PathOf(k), now.AddMinutes(-k));
                File.SetLastWriteTimeUtc(quick, now.AddMinutes(-5));
                Assert.AreEqual(auto.PathOf(0), auto.Newest(quick));
                File.SetLastWriteTimeUtc(quick, now.AddMinutes(5));
                Assert.AreEqual(quick, auto.Newest(quick));
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        [Test]
        public void AnAutosave_IsAnOrdinarySave()
        {
            string folder = Path.Combine(Path.GetTempPath(), "frog-autosave-" + Guid.NewGuid().ToString("N"));
            try
            {
                var w = World.CreateStarterTank(5, 6, 20);
                var auto = new Autosaves(folder);
                auto.Write(SaveSystem.ToBytes(w), true);
                CollectionAssert.AreEqual(SaveSystem.ToBytes(w), SaveSystem.ToBytes(SaveSystem.ReadFile(auto.PathOf(0))));
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }
    }
}
