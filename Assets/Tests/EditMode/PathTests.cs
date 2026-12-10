using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Infrastructure part 2: path pieces, drawing runs, and frogs walking along paths.</summary>
    public class PathTests
    {
        private static readonly PartKind[] PathKinds = { PartKind.SteppingStones, PartKind.GravelPath, PartKind.PavedPath, PartKind.Boardwalk };

        private static PlacedPart Template(PartKind kind, float scale = 1f)
        {
            var i = Parts.Info(kind);
            return new PlacedPart { Kind = kind, Scale = scale, R = i.R, G = i.G, B = i.B };
        }

        [Test]
        public void PathPieces_AreRunnablePaths_AndWallsRunToo()
        {
            foreach (var kind in PathKinds)
            {
                Assert.IsTrue(Parts.Info(kind).Path, kind.ToString());
                Assert.IsTrue(Runs.Takes(kind), kind.ToString());
                Assert.IsTrue(MadeShapes.IsMade(kind), kind.ToString());
            }
            Assert.IsTrue(Runs.Takes(PartKind.Wall));
            Assert.IsFalse(Runs.Takes(PartKind.Rock));
            Assert.IsFalse(Runs.Takes(PartKind.Slide));
        }

        [Test]
        public void ARun_LaysPiecesEndToEnd_TurnedAlongTheLine()
        {
            var pieces = Runs.Lay(Template(PartKind.GravelPath), 0f, 0f, 3f, 0f, grid: false);
            Assert.AreEqual(6, pieces.Count, "3 m of 0.6 m pieces, counting the first at the start");
            for (int k = 0; k < pieces.Count; k++)
            {
                Assert.AreEqual(0.6f * k, pieces[k].X, 1e-4f);
                Assert.AreEqual(0f, pieces[k].Z, 1e-4f);
                Assert.AreEqual(90f, pieces[k].Rotation, 1e-3f, "a path runs along its own Z, so pointing +X is a quarter turn");
            }
            // Pieces touch but do not overlap.
            var w = new World(1, 6f, 4f);
            Assert.AreEqual(6, Runs.Place(w.Parts, w.Terrain, pieces, null, out int skipped));
            Assert.AreEqual(0, skipped);

            var walls = Runs.Lay(Template(PartKind.Wall), 0f, 0f, 0f, 2f, grid: false);
            Assert.AreEqual(3, walls.Count);
            // A wall is long along its own X; heading +Z it is turned so its X points +Z.
            Parts.DirToWorld(walls[0].Rotation, 1f, 0f, out float wx, out float wz);
            Assert.AreEqual(0f, wx, 1e-4f);
            Assert.AreEqual(1f, Mathf(wz), 1e-4f);
        }

        private static float Mathf(float v) => System.Math.Abs(v);

        [Test]
        public void GridRuns_SnapToTheGridAnd45Degrees()
        {
            var pieces = Runs.Lay(Template(PartKind.SteppingStones), 0.1f, 0.12f, 2.1f, 1.9f, grid: true);
            Assert.AreEqual(0f, pieces[0].X, 1e-4f);
            Assert.AreEqual(0f, pieces[0].Z, 1e-4f);
            foreach (var p in pieces) Assert.AreEqual(0f, p.Rotation % 45f, 1e-3f);
        }

        [Test]
        public void APressWithoutADrag_IsOnePiece_AndRunsAreCapped()
        {
            Assert.AreEqual(1, Runs.Lay(Template(PartKind.PavedPath), 1f, 1f, 1f, 1f, grid: false).Count);
            Assert.AreEqual(Runs.MaxPieces, Runs.Lay(Template(PartKind.PavedPath, 0.5f), 0f, 0f, 500f, 0f, grid: false).Count);
        }

        [Test]
        public void BlockedPieces_AreLeftOut_AndTheRestStillGoIn()
        {
            var w = new World(2, 6f, 4f);
            var rock = Parts.Info(PartKind.Rock);
            Assert.IsNotNull(w.Parts.Place(new PlacedPart { Kind = PartKind.Rock, X = 1.2f, Z = 0f, R = rock.R, G = rock.G, B = rock.B }, w.Terrain, out string why), why);
            var pieces = Runs.Lay(Template(PartKind.GravelPath), -1.8f, 0f, 3f, 0f, grid: false);
            int placed = Runs.Place(w.Parts, w.Terrain, pieces, null, out int skipped);
            Assert.Greater(skipped, 0, "the rock is in the way");
            Assert.AreEqual(pieces.Count, placed + skipped);
            Assert.Greater(placed, 4);
        }

        [Test]
        public void SpendingStops_WhenTheMoneyRunsOut()
        {
            var w = new World(3, 6f, 4f);
            int allowed = 3;
            var pieces = Runs.Lay(Template(PartKind.GravelPath), -3f, 0f, 3f, 0f, grid: false);
            int placed = Runs.Place(w.Parts, w.Terrain, pieces, p => allowed-- > 0, out int skipped);
            Assert.AreEqual(3, placed);
            Assert.AreEqual(pieces.Count - 3, skipped);
        }

        [Test]
        public void Paths_LieAlongASlope_AndBoardwalksStayAboveWater()
        {
            var w = new World(4, 6f, 4f);
            var t = w.Terrain;
            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                    t.Height[t.Index(px, pz)] = 1f + 0.2f * t.PointX(px); // rises 20 cm per metre to +X
            t.MarkAllChanged();
            var path = new PlacedPart { Kind = PartKind.PavedPath, X = 0f, Z = 0f, Rotation = 90f };
            float centre = t.HeightAt(0f, 0f);
            Assert.AreEqual(centre, PartStore.GroundUnder(path, t), 0.01f, "on an even slope the average is the middle");
            // On a bump the path sits between the high and low ground, not on the peak.
            t.Height[t.Index(t.PointsX / 2, t.PointsZ / 2)] += 0.3f;
            t.MarkAllChanged();
            float peak = t.HeightAt(0f, 0f);
            Assert.Less(PartStore.GroundUnder(path, t), peak - 0.05f);
            var rock = new PlacedPart { Kind = PartKind.Rock, X = 0f, Z = 0f };
            Assert.AreEqual(peak, PartStore.GroundUnder(rock, t), 1e-5f, "other parts still stand on the ground under their middle");

            for (int k = 0; k < t.Height.Length; k++) t.Height[k] = 0.2f;
            t.WaterLevel = 0.6f;
            t.MarkAllChanged();
            Assert.AreEqual(0.6f, PartStore.GroundUnder(new PlacedPart { Kind = PartKind.Boardwalk }, t), 1e-5f, "a boardwalk floats at the water's surface");
            Assert.AreEqual(0.2f, PartStore.GroundUnder(new PlacedPart { Kind = PartKind.GravelPath }, t), 1e-5f, "gravel sinks to the pond bed");
        }

        [Test]
        public void PathShapes_AreSound_AndFitTheirFootprints()
        {
            foreach (var kind in PathKinds)
            {
                var info = Parts.Info(kind);
                var m = MadeShapes.Part(kind);
                Assert.IsNotNull(m, kind.ToString());
                Assert.Greater(m.TriangleCount, 10, kind.ToString());
                Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length);
                foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, kind + " normals");
                m.Bounds(out var min, out var max);
                Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - 0.01f), kind.ToString());
                Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + 0.01f), kind.ToString());
                Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - 0.01f), kind.ToString());
                Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + 0.01f), kind.ToString());
                Assert.That(max.Y, Is.InRange(info.SizeY * 0.8f, info.SizeY + 0.02f), kind + " walking surface at its height");
                Assert.Less(min.Y, -0.05f, kind + " tucks into the ground");
            }
        }

        [Test]
        public void PavedPaths_TakeMaterialsAndPatterns()
        {
            Assert.IsTrue(PartMaterials.Takes(PartKind.PavedPath));
            Assert.IsTrue(PartMaterials.ShowsPattern(PartKind.PavedPath, PartMaterial.Classic));
            Assert.IsFalse(PartMaterials.Takes(PartKind.GravelPath));
            Assert.Greater(Economy.PartCost(PartKind.PavedPath, 1f, PartMaterial.Slate), Economy.PartCost(PartKind.PavedPath, 1f));
        }

        [Test]
        public void ExploringFrogs_SpendMoreTimeOnPaths()
        {
            float Share(bool withPath)
            {
                var w = new World(77, 6f, 4f);
                var t = w.Terrain;
                // Flat dry ground, with a pond along the +X end to drink from.
                for (int pz = 0; pz < t.PointsZ; pz++)
                    for (int px = 0; px < t.PointsX; px++)
                        t.Height[t.Index(px, pz)] = t.PointX(px) > 5f ? 0.2f : 1f;
                t.MarkAllChanged();
                if (withPath)
                    Runs.Place(w.Parts, w.Terrain, Runs.Lay(Template(PartKind.GravelPath), -5.4f, 0f, 4.2f, 0f, grid: false), null, out _);
                for (int f = 0; f < 6; f++) w.AddFrog(-4f + 1.6f * f, f % 2 == 0 ? 1.6f : -1.6f, 0, f % 2 == 0 ? Sex.Female : Sex.Male);
                var loop = SimulationFactory.CreateDefault(w);
                int on = 0, total = 0;
                for (int step = 0; step < 2400; step++)
                {
                    loop.Advance(0.5);
                    var a = w.Agents;
                    for (int i = 0; i < a.Count; i++)
                    {
                        if (a.Kind[i] != AgentKind.Frog) continue;
                        total++;
                        if (System.Math.Abs(a.PosZ[i]) < 0.3f && a.PosX[i] < 4.5f) on++;
                    }
                }
                return total == 0 ? 0f : on / (float)total;
            }
            float without = Share(false), with = Share(true);
            Assert.Greater(with, without * 1.5f + 0.02f, "frogs on the path strip: " + with + " with a path, " + without + " without");
        }
    }
}
