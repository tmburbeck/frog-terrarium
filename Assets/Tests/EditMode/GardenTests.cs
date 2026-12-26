using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The rope bridge and the gazebo.</summary>
    public class GardenTests
    {
        private static PlacedPart Add(World w, PartKind kind, float x, float z, float rotation = 0f, float scale = 1f)
        {
            var i = Parts.Info(kind);
            var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Rotation = rotation, Scale = scale, R = i.R, G = i.G, B = i.B }, w.Terrain, out string why);
            Assert.IsNotNull(p, kind + ": " + why);
            return p;
        }

        [Test]
        public void Both_AreSoundShapes_InsideTheirSize_AndNotTooHeavy()
        {
            foreach (var kind in new[] { PartKind.RopeBridge, PartKind.Gazebo })
            {
                var i = Parts.Info(kind);
                Assert.IsTrue(MadeShapes.IsMade(kind));
                var m = MadeShapes.Part(kind);
                Assert.Less(m.Positions.Length, 32000, kind + ": the laptop has to draw a few of these");
                m.Bounds(out var min, out var max);
                Assert.GreaterOrEqual(min.X, -i.SizeX * 0.5f - 0.001f, kind + " x");
                Assert.LessOrEqual(max.X, i.SizeX * 0.5f + 0.001f, kind + " x");
                Assert.GreaterOrEqual(min.Z, -i.SizeZ * 0.5f - 0.001f, kind + " z");
                Assert.LessOrEqual(max.Z, i.SizeZ * 0.5f + 0.001f, kind + " z");
                Assert.GreaterOrEqual(min.Y, -0.035f, kind + " bottom");
                Assert.AreEqual(i.SizeY, max.Y, 0.03f, kind + " top");
                foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, kind + " normals");
                foreach (var p in m.Positions) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z), kind.ToString());
            }
        }

        [Test]
        public void TheRopeBridge_HangsBetweenItsPosts()
        {
            Assert.AreEqual(MadeShapes.RopeEnd, MadeShapes.RopeDeck(0f), 1e-5f);
            Assert.AreEqual(MadeShapes.RopeTop, MadeShapes.RopeDeck(MadeShapes.RopeLanding), 1e-4f);
            Assert.AreEqual(MadeShapes.RopeTop - MadeShapes.RopeSag, MadeShapes.RopeDeck(0.5f), 1e-5f, "lowest in the middle");
            for (int k = 0; k <= 100; k++)
            {
                float t = k / 100f;
                Assert.AreEqual(MadeShapes.RopeDeck(t), MadeShapes.RopeDeck(1f - t), 1e-4f, "the same from both ends");
                Assert.Greater(MadeShapes.RopeDeck(t), 0f, "never in the water");
                if (k > 0) Assert.Less(Math.Abs(MadeShapes.RopeDeck(t) - MadeShapes.RopeDeck(t - 0.01f)), 0.03f, "no jumps");
            }
        }

        [Test]
        public void Frogs_CrossAWideStream_OnTheRopeBridge()
        {
            var w = new World(4, 6f, 4f);
            var t = w.Terrain;
            for (int pz = 0; pz <= t.CellsZ; pz++)
                for (int px = 0; px <= t.CellsX; px++)
                    if (Math.Abs(t.PointX(px)) < 0.8f) t.Height[t.Index(px, pz)] = 0.3f;
            t.MarkChanged(0, 0, t.CellsX, t.CellsZ);
            Assert.IsTrue(t.IsWater(0f, 0f));
            var bridge = Add(w, PartKind.RopeBridge, 0f, 0f, rotation: 90f);
            float bank = t.HeightAt(2.5f, 0f);
            Assert.AreEqual(bank, w.Parts.BaseHeight(bridge, t), 0.01f, "it rests on the banks");
            Assert.AreEqual(bank + MadeShapes.RopeTop - MadeShapes.RopeSag, MovementSystem.SurfaceHeight(w, 0f, 0f), 0.01f);
            Assert.Greater(MovementSystem.SurfaceHeight(w, 0.9f, 0f), MovementSystem.SurfaceHeight(w, 0f, 0f), "higher near the posts");
            var walker = new Walker { Body = WalkerBody.Frog };
            walker.Place(w.Parts, t, -1.8f, 0f);
            for (int k = 0; k < 160; k++) walker.Step(w.Parts, t, 1f / 30f, 0.8f, 0f, false, false, false);
            Assert.Greater(walker.X, 1.4f, "made it across");
            Assert.IsFalse(walker.Swimming);
        }

        [Test]
        public void Frogs_SitInTheGazebo()
        {
            var play = Array.Find(Playground.All, p => p.Kind == PartKind.Gazebo);
            Assert.IsNotNull(play);
            var i = Parts.Info(PartKind.Gazebo);
            Assert.IsTrue(i.Cover);
            Assert.AreEqual(0f, play.Route[0].Y);
            Assert.AreEqual(-i.SizeZ * 0.5f, play.Route[0].Z, 1e-4f, "in front of the steps");
            Assert.IsTrue(Array.Exists(play.Route, r => r.Wait > 0f && r.Y > MadeShapes.GazeboFloor), "and sit on a bench");
        }

        [Test]
        public void MoneyMode_UnlocksThemWithCarpentry()
        {
            var w = new World(5);
            w.Economy.StartMoneyMode();
            foreach (var kind in new[] { PartKind.RopeBridge, PartKind.Gazebo })
            {
                Assert.IsFalse(w.Economy.PartUnlocked(kind));
                Assert.AreEqual(Economy.UnlockedBy(PartKind.Platform), Economy.UnlockedBy(kind));
            }
        }
    }
}
