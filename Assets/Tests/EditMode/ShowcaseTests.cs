using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The finished tanks behind the title screen.</summary>
    public class ShowcaseTests
    {
        private static int CountOf(World w, PartKind kind)
        {
            int n = 0;
            foreach (var p in w.Parts.All) if (p.Kind == kind) n++;
            return n;
        }

        [Test]
        public void TanksTakeTurns()
        {
            var seen = new HashSet<string>();
            for (int k = 0; k < Showcase.All.Length; k++) seen.Add(Showcase.ForRun(k).Name);
            Assert.AreEqual(Showcase.All.Length, seen.Count);
            Assert.AreSame(Showcase.ForRun(0), Showcase.ForRun(Showcase.All.Length));
        }

        [Test]
        public void ShowTheNewerPieces()
        {
            var expected = new[]
            {
                new[] { PartKind.Gazebo, PartKind.RopeBridge, PartKind.WallWaterfall, PartKind.WallPlanter, PartKind.WattleFence, PartKind.LampPost, PartKind.SteppingStones },
                new[] { PartKind.BaobabTreeHouse, PartKind.RopeBridge, PartKind.WallWaterfall, PartKind.VineNet, PartKind.WallPlanter, PartKind.Vine, PartKind.Bromeliad },
                new[] { PartKind.Pagoda, PartKind.TeaHouse, PartKind.MoonBridge, PartKind.ZigzagBridge, PartKind.ToriiGate, PartKind.BambooFence, PartKind.StoneLantern, PartKind.WallWaterfall },
            };
            for (int k = 0; k < Showcase.All.Length; k++)
            {
                var w = Showcase.Create(Showcase.All[k]);
                foreach (var kind in expected[k]) Assert.Greater(CountOf(w, kind), 0, Showcase.All[k].Name + " is missing its " + kind);
                Assert.Greater(CountOf(w, PartKind.Fern), 8, Showcase.All[k].Name);
            }
        }

        [Test]
        public void AreFurnished_ReadyToPlay_AndNotTooHeavyForASlowLaptop()
        {
            foreach (var info in Showcase.All)
            {
                var w = Showcase.Create(info);
                Assert.AreEqual(Showcase.Frogs, w.FrogCount(), info.Name);
                Assert.IsFalse(w.Economy.Enabled, info.Name);
                TableShapes.TopHalf(w.HalfSizeX + 0.03f, w.HalfSizeZ + 0.03f, out float tx, out float tz);
                var room = RoomLooks.KindFor(w.Room, w.Economy.Enabled);
                Assert.Greater(RoomProps.Build(room.Value, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre).Count, 3, info.Name + " has no furniture");
                int corners = 0;
                foreach (var p in w.Parts.All)
                    corners += (MadeShapes.IsMade(p.Kind) ? MadeShapes.Part(p.Kind) : NatureShapes.Build(p.Kind, 0)).Positions.Length;
                Assert.Less(corners, 165000, info.Name); // the speed test's tank
                Assert.Less(w.Parts.Count, 150, info.Name);
            }
        }

        [Test]
        public void AreTheSameEveryTime_AndSaveLikeAnyTank()
        {
            foreach (var info in Showcase.All)
            {
                byte[] save = SaveSystem.ToBytes(Showcase.Create(info));
                CollectionAssert.AreEqual(save, SaveSystem.ToBytes(Showcase.Create(info)), info.Name);
                CollectionAssert.AreEqual(save, SaveSystem.ToBytes(SaveSystem.FromBytes(save)), info.Name);
            }
        }

        [Test]
        public void TheirFrogsDoWell()
        {
            foreach (var info in Showcase.All)
            {
                var w = Showcase.Create(info);
                var sim = SimulationFactory.CreateDefault(w);
                for (int k = 0; k < 120 * 30; k++) sim.Advance(1f / 30f); // two minutes
                Assert.GreaterOrEqual(w.FrogCount(), Showcase.Frogs, info.Name);
            }
        }
    }
}
