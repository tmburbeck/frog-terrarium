using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Infrastructure part 3: fences, hedges and gates.</summary>
    public class FenceTests
    {
        private static readonly PartKind[] FenceKinds = { PartKind.PicketFence, PartKind.RailFence, PartKind.IronFence, PartKind.Hedge, PartKind.WattleFence, PartKind.BambooFence };

        private static PlacedPart Template(PartKind kind, float scale = 1f)
        {
            var i = Parts.Info(kind);
            return new PlacedPart { Kind = kind, Scale = scale, R = i.R, G = i.G, B = i.B };
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z, float rotation = 0f)
        {
            var p = Template(kind);
            p.X = x; p.Z = z; p.Rotation = rotation;
            var placed = w.Parts.Place(p, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        [Test]
        public void FencePieces_AreFences_RunnableAndMade()
        {
            foreach (var kind in FenceKinds)
            {
                Assert.IsTrue(Parts.Info(kind).Fence, kind.ToString());
                Assert.IsTrue(Runs.Takes(kind), kind.ToString());
                Assert.IsTrue(MadeShapes.IsMade(kind), kind.ToString());
                Assert.IsTrue(PartStore.IsBoundary(kind), kind.ToString());
                Assert.Greater(Parts.Info(kind).SizeX, Parts.Info(kind).SizeZ, kind + " is long along X, like a wall");
            }
            Assert.IsFalse(Parts.Info(PartKind.Gate).Fence, "a gate lets frogs through");
            Assert.IsFalse(PartStore.IsBoundary(PartKind.Gate));
            Assert.IsTrue(PartStore.IsBoundary(PartKind.Wall), "walls mark territory edges too");
            Assert.IsTrue(Runs.Takes(PartKind.Gate));
            Assert.IsTrue(MadeShapes.IsMade(PartKind.Gate));
        }

        [Test]
        public void FenceShapes_StayInsideTheirSize()
        {
            foreach (var kind in new[] { PartKind.PicketFence, PartKind.RailFence, PartKind.IronFence, PartKind.Hedge, PartKind.Gate, PartKind.WattleFence, PartKind.BambooFence })
            {
                var i = Parts.Info(kind);
                var m = MadeShapes.Part(kind);
                Assert.IsNotNull(m, kind.ToString());
                Assert.Greater(m.Triangles.Length, 90, kind + " has some detail");
                for (int v = 0; v < m.Positions.Length; v++)
                {
                    var p = m.Positions[v];
                    Assert.LessOrEqual(System.Math.Abs(p.X), i.SizeX * 0.5f + 0.02f, kind + " x");
                    Assert.LessOrEqual(System.Math.Abs(p.Z), i.SizeZ * 0.5f + 0.03f, kind + " z");
                    Assert.LessOrEqual(p.Y, i.SizeY + 0.04f, kind + " top");
                    Assert.GreaterOrEqual(p.Y, -0.05f, kind + " bottom");
                }
            }
        }

        [Test]
        public void WovenFences_AreLightEnoughForLongRuns_AndFillTheirLength()
        {
            foreach (var kind in new[] { PartKind.WattleFence, PartKind.BambooFence })
            {
                var i = Parts.Info(kind);
                var m = MadeShapes.Part(kind);
                Assert.Less(m.Positions.Length, 5500, kind + ": a run can be dozens of pieces long");
                m.Bounds(out var min, out var max);
                Assert.AreEqual(-i.SizeX * 0.5f, min.X, 0.01f, kind + " meets the next piece");
                Assert.AreEqual(i.SizeX * 0.5f, max.X, 0.01f, kind + " meets the next piece");
                Assert.AreEqual(i.SizeY, max.Y, 0.01f, kind + " top");
            }
        }

        [Test]
        public void MoneyMode_UnlocksTheWovenFencesWithCarpentry()
        {
            var w = new World(5);
            w.Economy.StartMoneyMode();
            foreach (var kind in new[] { PartKind.WattleFence, PartKind.BambooFence })
            {
                Assert.IsFalse(w.Economy.PartUnlocked(kind));
                Assert.AreEqual(Economy.UnlockedBy(PartKind.RailFence), Economy.UnlockedBy(kind));
            }
        }

        [Test]
        public void AFenceRun_GetsAGateWhereItCrossesAPath()
        {
            var w = new World(1, 6f, 4f);
            // A gravel path running along X at z = 0, and a fence drawn along Z across it at x = 0.
            Runs.Place(w.Parts, w.Terrain, Runs.Lay(Template(PartKind.GravelPath), -2f, 0f, 2f, 0f, grid: false), null, out _);
            int paths = w.Parts.Count;
            var fence = Runs.Lay(Template(PartKind.PicketFence), 0f, -3f, 0f, 2f, grid: false);
            int placed = Runs.Place(w.Parts, w.Terrain, fence, null, out int skipped);
            Assert.AreEqual(fence.Count, placed, "nothing left out: the crossing piece became a gate");
            Assert.AreEqual(0, skipped);
            int gates = 0;
            foreach (var p in w.Parts.All) if (p.Kind == PartKind.Gate) gates++;
            Assert.AreEqual(1, gates);
            Assert.AreEqual(paths + fence.Count, w.Parts.Count, "the path is still all there");
        }

        [Test]
        public void AFenceAlone_CannotStandOnAPath_ButAGateCan()
        {
            var w = new World(1, 6f, 4f);
            Add(w, PartKind.GravelPath, 0f, 0f);
            var fence = Template(PartKind.PicketFence);
            Assert.IsFalse(w.Parts.Check(fence, w.Terrain, out _));
            var gate = Template(PartKind.Gate);
            Assert.IsTrue(w.Parts.Check(gate, w.Terrain, out string why), why);
        }

        [Test]
        public void FenceBetween_SeesAFenceAcrossTheLine_ButNotAGate()
        {
            var w = new World(1, 6f, 4f);
            Add(w, PartKind.PicketFence, 1f, 0f, rotation: 90f); // along Z at x = 1
            Assert.IsTrue(w.Parts.FenceBetween(0f, 0f, 2f, 0f));
            Assert.IsFalse(w.Parts.FenceBetween(0f, 0f, 0.8f, 0f), "stops short of it");
            Assert.IsFalse(w.Parts.FenceBetween(0f, 1f, 2f, 1f), "goes round the end");
            Add(w, PartKind.Gate, -1f, 0f, rotation: 90f);
            Assert.IsFalse(w.Parts.FenceBetween(0f, 0f, -2f, 0f), "a gate is a way through");
            Add(w, PartKind.Hedge, 0f, -1.5f);
            Assert.IsTrue(w.Parts.FenceBetween(0f, -2f, 0f, 0f), "the cache notices the new hedge");
        }

        [Test]
        public void InFirstPerson_AFenceStopsYou_ButAGateLetsYouThrough()
        {
            var w = new World(1, 6f, 4f);
            Add(w, PartKind.PicketFence, 1f, 0f, rotation: 90f);
            Add(w, PartKind.Gate, 1f, 2f, rotation: 90f);
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            for (int s = 0; s < 120; s++) k.Step(w.Parts, w.Terrain, 1f / 60f, 1f, 0f, false, false, false);
            Assert.Less(k.X, 1f);
            k.Place(w.Parts, w.Terrain, 0f, 2f);
            for (int s = 0; s < 120; s++) k.Step(w.Parts, w.Terrain, 1f / 60f, 1f, 0f, false, false, false);
            Assert.Greater(k.X, 1.5f);
        }

        [Test]
        public void ARivalBehindAFence_IsANeighbour_NotAnIntruder()
        {
            int Disputes(bool fenced)
            {
                var w = new World(1);
                w.Environment.AmbientTemperature = 26f;
                w.Environment.AmbientHumidity = 62f;
                w.Environment.ResetToAmbient();
                TerrainBrush.Apply(w.Terrain, BrushMode.Lower, 6f, 0f, 2.5f, 1f, 1f);
                int owner = w.Agents.Id[w.AddFrog(-4f, 0f, 0, Sex.Male)];
                var loop = SimulationFactory.CreateDefault(w);
                BrainSystem brain = null;
                foreach (var e in loop.Systems) if (e.System is BrainSystem b) brain = b;
                for (int k = 0; k < 30; k++) { Feed(w); loop.Advance(0.1); }
                var a = w.Agents;
                int o = a.IndexOf(owner);
                Assert.IsTrue(a.HasHome[o]);
                float hx = a.HomeX[o], hz = a.HomeZ[o];
                if (fenced)
                    Runs.Place(w.Parts, w.Terrain, Runs.Lay(Template(PartKind.PicketFence), hx + 0.35f, -5.5f, hx + 0.35f, 5.5f, grid: false), null, out _);
                w.AddFrog(hx + 0.6f, hz, 0, Sex.Male);
                for (int k = 0; k < 60 && brain.Disputes == 0; k++) { Feed(w); loop.Advance(0.1); }
                return brain.Disputes;
            }
            Assert.Greater(Disputes(false), 0, "without a fence the owner confronts the rival");
            Assert.AreEqual(0, Disputes(true), "with a fence between them he leaves the frog next door alone");
        }

        private static void Feed(World w)
        {
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
                if (a.IsLandFrog(i)) { a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; }
        }
    }
}
