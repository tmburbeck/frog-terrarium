using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Infrastructure part 6: the brick, column, roof, bridge, well, archway and tower.</summary>
    public class StructureTests
    {
        private static readonly PartKind[] Structures = { PartKind.Column, PartKind.Roof, PartKind.Bridge, PartKind.Well, PartKind.Archway, PartKind.Tower };

        private static PlacedPart Template(PartKind kind, float rotation = 0f)
        {
            var i = Parts.Info(kind);
            return new PlacedPart { Kind = kind, Scale = 1f, Rotation = rotation, R = i.R, G = i.G, B = i.B };
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z, float rotation = 0f, bool snap = false)
        {
            var p = Template(kind, rotation);
            p.X = x; p.Z = z;
            if (snap) w.Parts.Snap(p, w.Terrain, grid: false);
            var placed = w.Parts.Place(p, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        [Test]
        public void Structures_TakeEveryMaterial_AndStayInsideTheirSize()
        {
            foreach (var kind in Structures)
            {
                var i = Parts.Info(kind);
                Assert.IsTrue(PartMaterials.Takes(kind), kind.ToString());
                Assert.IsTrue(MadeShapes.IsMade(kind), kind.ToString());
                foreach (PartMaterial m in System.Enum.GetValues(typeof(PartMaterial)))
                    for (int pat = 0; pat < PartMaterials.PatternCount; pat++)
                    {
                        var mesh = MadeShapes.Piece(kind, m, (PartPattern)pat);
                        Assert.IsNotNull(mesh, kind + " " + m);
                        Assert.Greater(mesh.Triangles.Length, 30);
                        foreach (var v in mesh.Positions)
                        {
                            Assert.LessOrEqual(System.Math.Abs(v.X), i.SizeX * 0.5f + 0.04f, kind + " " + m + " x");
                            Assert.LessOrEqual(System.Math.Abs(v.Z), i.SizeZ * 0.5f + 0.04f, kind + " " + m + " z");
                            Assert.LessOrEqual(v.Y, i.SizeY + 0.03f, kind + " " + m + " top");
                            Assert.GreaterOrEqual(v.Y, -0.01f, kind + " " + m + " bottom");
                        }
                    }
            }
            Assert.IsFalse(PartMaterials.Takes(PartKind.Brick), "a brick just takes a colour");
            var brick = MadeShapes.Part(PartKind.Brick);
            brick.Bounds(out var min, out var max);
            Assert.LessOrEqual(max.X, 0.12f);
            Assert.LessOrEqual(max.Y, 0.12f);
            Assert.IsFalse(PartStore.IsBoundary(PartKind.Archway), "frogs go through an archway");
        }

        [Test]
        public void Bricks_StackOnEachOther_AndCanBeLaidInARunningBond()
        {
            var w = new World(2, 4f, 4f);
            float ground = w.Terrain.HeightAt(0f, 0f);
            var a = Add(w, PartKind.Brick, 0f, 0f);
            var b = Add(w, PartKind.Brick, 0.24f, 0f, snap: true);
            Assert.AreEqual(0, b.OnPartId, "the second brick goes beside the first");
            Assert.AreEqual(0.24f, b.X - a.X, 0.01f, "it snaps end to end");
            // A brick on top, half way across both: it stands on one of them, one brick higher.
            var c = Add(w, PartKind.Brick, 0.1f, 0f, snap: true);
            Assert.AreNotEqual(0, c.OnPartId);
            Assert.AreEqual(ground + 0.12f, w.Parts.BaseHeight(c, w.Terrain), 1e-4f);
            var d = Add(w, PartKind.Brick, 0.1f, 0f, snap: true);
            Assert.AreEqual(c.Id, d.OnPartId, "and another on that");
            Assert.AreEqual(ground + 0.24f, w.Parts.BaseHeight(d, w.Terrain), 1e-4f);
        }

        [Test]
        public void ARoof_StandsOnAPlatform_OnColumns()
        {
            var w = new World(3, 4f, 4f);
            foreach (var (x, z) in new[] { (-0.35f, -0.35f), (0.35f, -0.35f), (-0.35f, 0.35f), (0.35f, 0.35f) })
                Add(w, PartKind.Column, x, z);
            var deck = Add(w, PartKind.Platform, 0f, 0f, snap: true);
            Assert.AreNotEqual(0, deck.OnPartId, "the platform spans the columns, though its middle is between them");
            Assert.AreEqual(w.Terrain.HeightAt(0f, 0f) + 1f, w.Parts.BaseHeight(deck, w.Terrain), 0.01f);
            var roof = Add(w, PartKind.Roof, 0f, 0f, snap: true);
            Assert.AreEqual(deck.Id, roof.OnPartId);
            Assert.IsTrue(Parts.Info(PartKind.Roof).Cover, "frogs shelter under a roof");
            var tower = Add(w, PartKind.Tower, 1.2f, 1.2f);
            var lamp = Add(w, PartKind.Roof, 1.2f, 1.2f, snap: true);
            Assert.AreEqual(tower.Id, lamp.OnPartId, "a tower takes a roof on top");
        }

        private static World Stream()
        {
            var w = new World(4, 6f, 4f); // flat ground at 1 m, water at 0.6 m
            var t = w.Terrain;
            for (int pz = 0; pz <= t.CellsZ; pz++)
                for (int px = 0; px <= t.CellsX; px++)
                    if (System.Math.Abs(t.PointX(px)) < 0.45f) t.Height[t.Index(px, pz)] = 0.3f;
            t.MarkChanged(0, 0, t.CellsX, t.CellsZ);
            Assert.IsTrue(t.IsWater(0f, 0f));
            return w;
        }

        [Test]
        public void ABridge_RestsOnItsBanks_AndFrogsWalkOverIt()
        {
            var w = Stream();
            float bank = w.Terrain.HeightAt(2f, 0f);
            var bridge = Add(w, PartKind.Bridge, 0f, 0f, rotation: 90f); // spans X, across the stream
            Assert.AreEqual(bank, w.Parts.BaseHeight(bridge, w.Terrain), 0.01f, "it rests on the banks, not the stream bed");
            float middle = MovementSystem.SurfaceHeight(w, 0f, 0f);
            Assert.AreEqual(bank + MadeShapes.BridgeEnd + MadeShapes.BridgeRise, middle, 0.01f, "a frog in the middle is on top of the hump");
            Assert.Greater(middle, MovementSystem.SurfaceHeight(w, 0f, 0.6f), "beside the bridge it swims");
            Assert.Less(MovementSystem.SurfaceHeight(w, 0.8f, 0f), middle, "the deck is lower at the ends");
            Assert.IsTrue(Parts.Info(PartKind.Bridge).Path, "frogs like a bridge as much as a path");

            // In first person the frog-sized walker crosses it without swimming.
            var walker = new Walker { Body = WalkerBody.Frog };
            walker.Place(w.Parts, w.Terrain, -1.2f, 0f);
            for (int k = 0; k < 120; k++) walker.Step(w.Parts, w.Terrain, 1f / 30f, 0.8f, 0f, false, false, false);
            Assert.Greater(walker.X, 1f, "made it across");
            Assert.IsFalse(walker.Swimming);
        }

        private static readonly PartKind[] Decks = { PartKind.Bridge, PartKind.MoonBridge, PartKind.ZigzagBridge, PartKind.VenetianBridge, PartKind.RopeBridge, PartKind.Boardwalk };

        [Test]
        public void OverWater_FrogsAreUpOnTheDeck_NotSwimmingUnderIt()
        {
            foreach (var kind in Decks)
            {
                var w = Stream();
                Add(w, kind, 0f, 0f, rotation: 90f);
                Assert.IsTrue(w.Terrain.IsWater(0f, 0f));
                Assert.IsFalse(MovementSystem.InWater(w, 0f, 0f), kind.ToString());
                Assert.AreEqual(0f, MovementSystem.WaterDepth(w, 0f, 0f), kind.ToString());
                Assert.Greater(MovementSystem.SurfaceHeight(w, 0f, 0f), w.Terrain.WaterLevel + 0.01f, kind + ": on the planks");
                Assert.IsTrue(MovementSystem.InWater(w, 0f, 1.5f), kind + ": beside it, it swims");
                Assert.Greater(MovementSystem.WaterDepth(w, 0f, 1.5f), 0.1f, kind.ToString());
            }
        }

        [Test]
        public void Decks_AreFoundAtEveryAngle_RightToTheirEdges()
        {
            for (int angle = 0; angle < 180; angle += 15)
            {
                var w = Stream();
                var bridge = Add(w, PartKind.RopeBridge, 0.13f, 0.21f, rotation: angle);
                for (int k = 0; k <= 20; k++)
                    for (int side = -1; side <= 1; side++)
                    {
                        Parts.ToWorld(bridge, side * 0.499f * bridge.Info.SizeX, (k / 20f - 0.5f) * 0.998f * bridge.Info.SizeZ, out float x, out float z);
                        Assert.Greater(w.Parts.BridgeTop(w.Terrain, x, z), float.MinValue, "turned " + angle + ", " + k + " along");
                    }
            }
        }

        [Test]
        public void AFrogCrossesABridge_AtFullSpeed()
        {
            var w = Stream();
            Add(w, PartKind.Bridge, 0f, 0f, rotation: 90f);
            var movement = new MovementSystem();
            int on = w.AddFrog(-0.2f, 0f), beside = w.AddFrog(-0.2f, 1.5f);
            w.Agents.VelX[on] = w.Agents.VelX[beside] = 0.6f;
            for (int k = 0; k < 10; k++) movement.Tick(w, 1f / 30f);
            Assert.AreEqual(0f, w.Agents.PosX[on], 0.01f, "as fast as on land");
            Assert.AreEqual(-0.1f, w.Agents.PosX[beside], 0.01f, "swimming is half as fast");
        }

        [Test]
        public void TadpolesSwimUnderABridge_AndCricketsStayOnIt()
        {
            var w = Stream();
            Add(w, PartKind.Bridge, 0f, 0f, rotation: 90f);
            var a = w.Agents;
            var movement = new MovementSystem();
            int tadpole = w.AddFrog(0f, -1f);
            a.Stage[tadpole] = LifeStage.Tadpole;
            a.VelZ[tadpole] = 1f;
            int cricket = w.AddInsect(0f, 0f, w.Random.Get("test"));
            a.PosX[cricket] = 0f; a.PosZ[cricket] = 0f;
            a.VelX[cricket] = 0f; a.VelZ[cricket] = 0.7f;
            for (int k = 0; k < 120; k++)
            {
                movement.Tick(w, 1f / 30f);
                Assert.AreEqual(w.Terrain.WaterLevel, a.PosY[tadpole], 1e-4f, "it stays down in the water");
                Assert.IsFalse(MovementSystem.InWater(w, a.PosX[cricket], a.PosZ[cricket]), "it turns back at the edge of the deck");
            }
            Assert.Greater(a.PosZ[tadpole], 0.9f, "it came out on the other side");
        }

        [Test]
        public void AThirstyFrogOnABridge_GoesDownToTheWater()
        {
            foreach (bool allCovered in new[] { false, true })
            {
                var w = Stream();
                if (allCovered)
                {
                    // Boardwalk from glass to glass: no open water is left, so it reaches down from the deck.
                    for (float z = -3.5f; z < 4f; z += 1f) Add(w, PartKind.Boardwalk, 0f, z);
                    for (float z = -3.5f; z < 4f; z += 1f)
                        for (int side = -1; side <= 1; side += 2) Add(w, PartKind.Boardwalk, side * (Parts.Info(PartKind.Boardwalk).SizeX + 0.001f), z);
                }
                else Add(w, PartKind.Bridge, 0f, 0f, rotation: 90f);
                int i = w.AddFrog(0f, 0f);
                int id = w.Agents.Id[i];
                w.Agents.Thirst[i] = 0.95f;
                w.Agents.Hunger[i] = 0f;
                float least = 1f;
                var loop = SimulationFactory.CreateDefault(w);
                for (int k = 0; k < 400; k++)
                {
                    loop.Advance(0.1);
                    i = w.Agents.IndexOf(id);
                    Assert.GreaterOrEqual(i, 0);
                    least = System.Math.Min(least, w.Agents.Thirst[i]);
                }
                Assert.Less(least, 0.4f, allCovered ? "it drinks from the deck" : "it had its drink");
            }
        }

        [Test]
        public void TheBuilder_WalksThroughAnArchway_ButNotThroughATower()
        {
            var w = new World(5, 6f, 4f);
            Add(w, PartKind.Archway, 0f, 0f);
            var walker = new Walker { Body = WalkerBody.Builder };
            walker.Place(w.Parts, w.Terrain, 0f, -1f);
            for (int k = 0; k < 60; k++) walker.Step(w.Parts, w.Terrain, 1f / 30f, 0f, 1f, false, false, false);
            Assert.Greater(walker.Z, 0.5f, "through the archway");

            Add(w, PartKind.Tower, 2f, 0f);
            walker.Place(w.Parts, w.Terrain, 2f, -1.2f);
            for (int k = 0; k < 60; k++) walker.Step(w.Parts, w.Terrain, 1f / 30f, 0f, 1f, false, false, false);
            Assert.Less(walker.Z, -0.3f, "stopped by the tower");
        }
    }
}
