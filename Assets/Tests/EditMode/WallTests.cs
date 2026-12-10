using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Infrastructure part 5: tall, retaining, arched and ruined walls, steps, and terraces.</summary>
    public class WallTests
    {
        private static readonly PartKind[] NewKinds = { PartKind.TallWall, PartKind.RetainingWall, PartKind.ArchedWall, PartKind.RuinedWall, PartKind.Steps };

        private static PlacedPart Template(PartKind kind, float rotation = 0f)
        {
            var i = Parts.Info(kind);
            return new PlacedPart { Kind = kind, Scale = 1f, Rotation = rotation, R = i.R, G = i.G, B = i.B };
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z, float rotation = 0f)
        {
            var p = Template(kind, rotation);
            p.X = x; p.Z = z;
            var placed = w.Parts.Place(p, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        [Test]
        public void NewWalls_TakeEveryMaterial_AndStayInsideTheirSize()
        {
            foreach (var kind in NewKinds)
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
                            Assert.LessOrEqual(System.Math.Abs(v.X), i.SizeX * 0.5f + 0.03f, kind + " " + m + " x");
                            Assert.LessOrEqual(System.Math.Abs(v.Z), i.SizeZ * 0.5f + 0.03f, kind + " " + m + " z");
                            Assert.LessOrEqual(v.Y, i.SizeY + 0.03f, kind + " " + m + " top");
                            Assert.GreaterOrEqual(v.Y, -0.01f, kind + " " + m + " bottom");
                        }
                    }
            }
            Assert.IsTrue(Runs.Takes(PartKind.TallWall));
            Assert.IsFalse(Runs.Takes(PartKind.Steps), "steps are placed one flight at a time");
            Assert.IsTrue(PartStore.IsBoundary(PartKind.TallWall));
            Assert.IsFalse(PartStore.IsBoundary(PartKind.ArchedWall), "frogs go through an arch");
        }

        [Test]
        public void FillingATerrace_RaisesTheGroundBehindTheRow_ButNotTheWall()
        {
            var w = new World(1, 6f, 4f); // flat ground at 1 m
            // A row of three retaining walls along X at z = -1, backs facing +Z.
            var walls = Runs.Lay(Template(PartKind.RetainingWall), -1f, -1f, 1f, -1f, grid: false);
            Assert.AreEqual(3, Runs.Place(w.Parts, w.Terrain, walls, null, out _));
            var middle = w.Parts.PartAt(0f, -1f, w.Terrain);
            Assert.AreEqual(PartKind.RetainingWall, middle.Kind);
            Assert.AreEqual(3, Terraces.Row(w.Parts, middle).Count, "the three walls are one row");
            float wallBase = w.Parts.BaseHeight(middle, w.Terrain);

            int raised = Terraces.Fill(w.Parts, w.Terrain, middle);
            Assert.Greater(raised, 20);
            float top = 1f + 0.6f - Terraces.BelowTop;
            Assert.AreEqual(top, w.Terrain.HeightAt(0f, -0.3f), 0.02f, "flat terrace just behind the middle wall");
            Assert.AreEqual(top, w.Terrain.HeightAt(1f, 0f), 0.02f, "and behind the end wall of the row");
            Assert.AreEqual(1f, w.Terrain.HeightAt(0f, -1.5f), 1e-4f, "the ground in front is untouched");
            Assert.AreEqual(1f, w.Terrain.HeightAt(0f, 1.5f), 0.02f, "it slopes back down further away");
            Assert.AreEqual(wallBase, w.Parts.BaseHeight(middle, w.Terrain), 1e-4f, "the wall does not move");
            Assert.AreEqual(0, Terraces.Fill(w.Parts, w.Terrain, middle), "filling again changes nothing");
        }

        [Test]
        public void OnlyRetainingWalls_FillATerrace()
        {
            var w = new World(1, 6f, 4f);
            var tall = Add(w, PartKind.TallWall, 0f, 0f);
            Assert.AreEqual(0, Terraces.Fill(w.Parts, w.Terrain, tall));
        }

        [Test]
        public void Steps_AreClimbedOneTreadAtATime()
        {
            var w = new World(1, 6f, 4f);
            Add(w, PartKind.Steps, 0f, 0.6f); // rises towards +Z from z = 0.225 to 0.975
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            float last = k.Y;
            int rises = 0;
            for (int s = 0; s < 60; s++)
            {
                k.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 1f, false, false, false);
                if (k.Y > last + 0.1f) rises++;
                last = k.Y;
            }
            Assert.AreEqual(1.45f, k.Y, 0.01f, "at the top of the flight");
            Assert.AreEqual(3, rises, "three separate steps up");
        }

        [Test]
        public void AFrogSizedWalker_GoesThroughAnArch_ButABuilderDoesNot()
        {
            var w = new World(1, 6f, 4f);
            Add(w, PartKind.ArchedWall, 0f, 1f);
            var frog = new Walker { Body = WalkerBody.Frog };
            frog.Place(w.Parts, w.Terrain, 0f, 0f);
            for (int s = 0; s < 120; s++) frog.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 1f, false, false, false);
            Assert.Greater(frog.Z, 1.5f, "through the arch");
            var builder = new Walker { Body = WalkerBody.Builder };
            builder.Place(w.Parts, w.Terrain, 0f, 0f);
            for (int s = 0; s < 120; s++) builder.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 1f, false, false, false);
            Assert.Less(builder.Z, 1f, "too tall for it");
            var side = new Walker { Body = WalkerBody.Frog };
            side.Place(w.Parts, w.Terrain, 0.4f, 0f);
            for (int s = 0; s < 120; s++) side.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 1f, false, false, false);
            Assert.Less(side.Z, 1f, "the solid part of the wall still stops a frog");
        }
    }
}
