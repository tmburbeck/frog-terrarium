using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>
    /// Room upgrades, backdrops 2: deep relief for the back wall, and the climbing wall pieces (wall
    /// ledge, vine net, wall planter) that hang on it and that frogs climb by themselves.
    /// </summary>
    public class ClimbingWallTests
    {
        private static readonly PartKind[] Pieces = { PartKind.WallLedge, PartKind.VineNet, PartKind.WallPlanter };

        private static World Flat(ulong seed = 5)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = 26f;
            w.Environment.AmbientHumidity = 60f;
            w.Environment.ResetToAmbient();
            return w;
        }

        /// <summary>Places a piece the way the Build menu does: snapped first, then checked.</summary>
        private static PlacedPart Hang(World w, PartKind kind, float x, float z = 0f, float rotation = 90f, float scale = 1f)
        {
            var ghost = new PlacedPart { Kind = kind, X = x, Z = z, Rotation = rotation, Scale = scale, R = 120, G = 100, B = 80 };
            w.Parts.Snap(ghost, w.Terrain, true);
            var p = w.Parts.Place(ghost, w.Terrain, out string why);
            Assert.IsNotNull(p, why);
            return p;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            int frames = (int)(seconds * 10f);
            for (int k = 0; k < frames; k++) loop.Advance(0.1);
        }

        [Test]
        public void Pieces_SnapToTheBackWall_FacingOut()
        {
            var w = Flat();
            foreach (var kind in Pieces)
            {
                Assert.IsTrue(Parts.Info(kind).OnBackWall);
                Assert.IsTrue(Playground.IsPiece(kind), kind + " is ridden like a playground piece");
                Assert.IsTrue(MadeShapes.IsMade(kind));
            }
            // Dropped anywhere and turned any way, it ends up on the back wall, facing out.
            var ledge = Hang(w, PartKind.WallLedge, -3f, -2f, 135f);
            Assert.AreEqual(0f, ledge.Rotation);
            Assert.AreEqual(w.HalfSizeZ - 0.5f * ledge.SizeZ, ledge.Z, 1e-4f);
            Assert.IsTrue(PartStore.OnTheBackWall(ledge, w.Terrain));
            var big = Hang(w, PartKind.WallPlanter, 3f, 0f, 0f, 1.5f);
            Assert.AreEqual(w.HalfSizeZ - 0.5f * big.SizeZ, big.Z, 1e-4f, "a bigger piece still touches the wall");

            // Placed without snapping somewhere else, it is refused.
            var loose = new PlacedPart { Kind = PartKind.VineNet, X = 0f, Z = 0f, Scale = 1f };
            Assert.IsNull(w.Parts.Place(loose, w.Terrain, out string why));
            StringAssert.Contains("back wall", why);
            loose.Z = w.HalfSizeZ - 0.15f;
            loose.Rotation = 90f;
            Assert.IsNull(w.Parts.Place(loose, w.Terrain, out _), "turned sideways");
            loose.Rotation = 0f;
            Assert.IsNotNull(w.Parts.Place(loose, w.Terrain, out why), why);
        }

        [Test]
        public void Pieces_LineUpSideBySide_ButNotWithOtherParts()
        {
            var w = Flat();
            var a = Hang(w, PartKind.WallLedge, 0f);
            var ghost = new PlacedPart { Kind = PartKind.WallLedge, X = 1.1f, Z = 0f, Scale = 1f };
            Assert.IsTrue(w.Parts.Snap(ghost, w.Terrain, false), "snaps to the ledge beside it");
            Assert.AreEqual(a.X + a.SizeX, ghost.X, 1e-3f);
            Assert.AreEqual(a.Z, ghost.Z, 1e-4f);

            // A stone wall's end near a wall piece does not pull it off the back wall.
            var stone = w.Parts.Place(new PlacedPart { Kind = PartKind.Wall, X = -3f, Z = w.HalfSizeZ - 1f, Rotation = 90f }, w.Terrain, out string why);
            Assert.IsNotNull(stone, why);
            ghost = new PlacedPart { Kind = PartKind.VineNet, X = -3.2f, Z = 0f };
            w.Parts.Snap(ghost, w.Terrain, false);
            Assert.IsTrue(PartStore.OnTheBackWall(ghost, w.Terrain));
        }

        [Test]
        public void MoneyMode_NeedsTheClimbingWallResearch()
        {
            var w = Flat();
            Assert.IsTrue(w.Economy.PartUnlocked(PartKind.WallLedge), "free in the sandbox");
            w.Economy.StartMoneyMode();
            foreach (var kind in Pieces)
            {
                Assert.IsFalse(w.Economy.PartUnlocked(kind));
                Assert.AreEqual("Climbing wall", Economy.UnlockedBy(kind));
            }
            w.Economy.ResearchPoints = 10;
            w.Economy.Money = 1000;
            Assert.IsTrue(w.Economy.DoResearch(Research.ClimbingWall, out string why), why);
            foreach (var kind in Pieces) Assert.IsTrue(w.Economy.PartUnlocked(kind));
        }

        [Test]
        public void ABoredFrog_ClimbsUpToTheLedge_AndLeapsDown()
        {
            var w = Flat();
            var ledge = Hang(w, PartKind.WallLedge, 0f);
            int i0 = w.AddFrog(-1.5f, w.HalfSizeZ - 2.5f, 0, Sex.Female);
            var g = w.Agents.Genes[i0];
            g.Boldness = 0.9f;
            w.Agents.Genes[i0] = g;
            w.Agents.Play[i0] = 1f;
            int id = w.Agents.Id[i0];
            var loop = SimulationFactory.CreateDefault(w);
            float ground = w.Terrain.HeightAt(0f, ledge.Z), highest = ground;
            bool rode = false;
            for (int s = 0; s < 600 && w.PlayRides[(int)PartKind.WallLedge] == 0; s++)
            {
                var a = w.Agents;
                for (int k = 0; k < a.Count; k++) { a.Hunger[k] = 0.05f; a.Thirst[k] = 0.05f; a.Fatigue[k] = 0.05f; a.Stress[k] = 0f; }
                Run(loop, 0.1f);
                int i = a.IndexOf(id);
                if (a.RidePart[i] == ledge.Id) rode = true;
                if (a.PosY[i] > highest) highest = a.PosY[i];
                Assert.LessOrEqual(a.PosZ[i], w.HalfSizeZ, "never through the glass");
            }
            Assert.IsTrue(rode, "the bored frog went to the wall ledge");
            Assert.AreEqual(1, w.PlayRides[(int)PartKind.WallLedge], "and finished");
            Assert.Greater(highest, ground + MadeShapes.LedgeTop - 0.05f, "it got up onto the shelf");
            int f = w.Agents.IndexOf(id);
            Assert.AreEqual(0, w.Agents.RidePart[f]);
            Assert.Less(w.Agents.PosZ[f], ledge.Z - 0.5f, "and leapt down in front of it");
        }

        [Test]
        public void EveryRoute_StaysInFrontOfTheWall()
        {
            var w = Flat();
            float x = -6f;
            foreach (var kind in Pieces)
            {
                var p = Hang(w, kind, x);
                x += 4f;
                var info = Playground.InfoOf(kind);
                foreach (var route in new[] { info.Route, info.JumpRoute, info.StickyRoute })
                {
                    if (route == null) continue;
                    foreach (var pt in route)
                    {
                        Assert.LessOrEqual(pt.Z, 0.5f * Parts.Info(kind).SizeZ, kind + ": the frog stays in front of the wall");
                        Assert.That(pt.Y, Is.InRange(0f, Parts.Info(kind).SizeY + 0.15f), kind + ": and within the piece's height");
                    }
                    Assert.AreEqual(0f, route[route.Length - 1].Y, kind + " ends on the ground");
                }
                var path = new RidePath();
                path.Build(w, p);
                Assert.That(path.Duration, Is.InRange(5f, 30f), kind + " is a proper climb");
            }
        }

        [Test]
        public void Shapes_FitTheirFootprints_AndStayOutOfTheWall()
        {
            foreach (var kind in Pieces)
            {
                var info = Parts.Info(kind);
                var m = MadeShapes.Part(kind);
                Assert.Greater(m.TriangleCount, 100, kind.ToString());
                Assert.Less(m.Positions.Length, 65000, kind.ToString());
                Assert.AreEqual(m.Positions.Length, m.Normals.Length);
                Assert.AreEqual(m.Positions.Length, m.Tints.Length);
                Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length);
                foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, kind + " normals are unit length");
                m.Bounds(out var min, out var max);
                string name = kind.ToString();
                Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - 0.02f), name);
                Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + 0.02f), name);
                Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - 0.02f), name);
                Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + 0.005f), name + " never pokes through the back glass");
                Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.015f), name + " stands on the ground");
                Assert.That(max.Y, Is.InRange(info.SizeY * 0.8f, info.SizeY + 0.05f), name + " is about as tall as its size");
            }
        }

        [Test]
        public void ABiggerTank_KeepsThePiecesOnItsBackWall()
        {
            var w = World.CreateStarterTank(3, 0, 0);
            var net = Hang(w, PartKind.VineNet, 1f);
            Assert.IsTrue(TankLooks.Upgrade(w, out string why), why);
            Assert.IsTrue(PartStore.OnTheBackWall(net, w.Terrain), "it moved back with the wall");
            Assert.IsTrue(w.Parts.Check(net, w.Terrain, out why), why);
        }

        [Test]
        public void DeepRelief_ReachesFurtherBack_AndStillFits()
        {
            float wide = 2f * (32f + 0.03f), tall = 5.04f;
            for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
            {
                var flat = BackWallShapes.Build(kind, 0, 20f, 4f);
                var deep = BackWallShapes.Build(kind, 0, 20f, 4f, true);
                flat.Bounds(out _, out var flatMax);
                deep.Bounds(out var deepMin, out var deepMax);
                Assert.Greater(deepMax.Z, flatMax.Z + 0.5f, BackWallShapes.Name(kind) + " goes deeper");
                Assert.That(deepMin.Z, Is.GreaterThanOrEqualTo(-0.001f), "and never comes through the glass");
                Assert.LessOrEqual(deepMax.Z, BackWallShapes.DeepDepth + 0.1f);
                Assert.Less(BackWallShapes.Build(kind, 0, wide, tall, true).Positions.Length, 65535, "a wall-length tank's deep wall fits one mesh");
            }
        }

        [Test]
        public void DeepRelief_IsBoughtOnce_SavedAndShared()
        {
            var w = World.CreateStarterTank(4, 2, 2);
            w.Economy.StartMoneyMode();
            double money = w.Economy.Money;
            Assert.IsFalse(TankLooks.DeepReliefOwned(w));
            Assert.IsTrue(TankLooks.UseDeepRelief(w, true, out string why), why);
            Assert.AreEqual(money - TankLooks.DeepReliefCost, w.Economy.Money, 1e-6);
            Assert.IsTrue(TankLooks.UseDeepRelief(w, false, out _));
            Assert.IsTrue(TankLooks.UseDeepRelief(w, true, out _), "bought once");
            Assert.AreEqual(money - TankLooks.DeepReliefCost, w.Economy.Money, 1e-6);

            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.IsTrue(loaded.BackWallDeep);
            Assert.IsTrue(loaded.Economy.DeepReliefOwned);

            var map = MapFile.FromText(MapFile.FromWorld(w, "Deep").ToText());
            Assert.IsTrue(map.BackWallDeep);
            var fresh = map.CreateWorld(2, 2);
            Assert.IsTrue(fresh.BackWallDeep);
            w.BackWallDeep = false;
            Assert.IsFalse(MapFile.FromText(MapFile.FromWorld(w, "Flat").ToText()).BackWallDeep);

            var poor = World.CreateStarterTank(5, 2, 2);
            poor.Economy.StartMoneyMode();
            poor.Economy.Money = 10;
            Assert.IsFalse(TankLooks.UseDeepRelief(poor, true, out _));
            Assert.IsFalse(poor.BackWallDeep);
        }
    }
}
