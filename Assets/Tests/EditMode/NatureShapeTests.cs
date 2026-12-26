using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Graphics part 3: rocks, logs, plants and the rest of the natural parts, made in code.</summary>
    public class NatureShapeTests
    {
        private static readonly PartKind[] Natural =
            { PartKind.Rock, PartKind.Slab, PartKind.Log, PartKind.Branch, PartKind.Hide, PartKind.Plant, PartKind.Fern, PartKind.MossPad };

        [Test]
        public void EveryNaturalPart_HasWellFormedShapes()
        {
            foreach (var kind in Natural)
                for (int v = 0; v < NatureShapes.Variants; v++)
                {
                    string name = kind + " variant " + v;
                    var m = NatureShapes.Build(kind, v);
                    Assert.IsNotNull(m, name);
                    Assert.Greater(m.TriangleCount, 20, name);
                    Assert.Less(m.Positions.Length, 65000, name + " fits Unity's 16-bit index meshes");
                    Assert.AreEqual(m.Positions.Length, m.Normals.Length, name);
                    Assert.AreEqual(m.Positions.Length, m.Tints.Length, name);
                    Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name);
                    foreach (int t in m.Triangles) Assert.That(t, Is.InRange(0, m.Positions.Length - 1), name);
                    foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, name + " normals are unit length");
                    foreach (var p in m.Positions) Assert.IsFalse(float.IsNaN(p.X) || float.IsNaN(p.Y) || float.IsNaN(p.Z), name);
                    for (int k = 0; k < m.Extras.Length; k += 4)
                        Assert.That((int)m.Extras[k], Is.InRange(0, (int)Surface.Picture), name + " surface number");
                }
        }

        [Test]
        public void Shapes_StayInsideThePartsSizeBox()
        {
            // The game places and stacks parts by their size boxes, so what you see must match.
            foreach (var kind in Natural)
            {
                var info = Parts.Info(kind);
                for (int v = 0; v < NatureShapes.Variants; v++)
                {
                    NatureShapes.Build(kind, v).Bounds(out var min, out var max);
                    string name = kind + " variant " + v;
                    float slackX = 0.04f + info.SizeX * 0.08f, slackZ = 0.04f + info.SizeZ * 0.08f;
                    Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - slackX), name);
                    Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + slackX), name);
                    Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - slackZ), name);
                    Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + slackZ), name);
                    Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.06f), name + " does not sink far into the ground");
                    Assert.That(max.Y, Is.LessThanOrEqualTo(info.SizeY * 1.25f + 0.02f), name + " is not much taller than its size");
                    Assert.That(max.Y, Is.GreaterThanOrEqualTo(info.SizeY * 0.6f), name + " is about as tall as its size");
                    // It fills most of its footprint, so it does not look lost in its own space.
                    Assert.That(max.X - min.X, Is.GreaterThan(info.SizeX * 0.5f), name);
                    Assert.That(max.Z - min.Z, Is.GreaterThan(info.SizeZ * 0.5f), name);
                }
            }
        }

        [Test]
        public void StackableParts_HaveAFlatTopAtTheirHeight()
        {
            NatureShapes.Build(PartKind.Slab, 2).Bounds(out _, out var max);
            Assert.AreEqual(Parts.Info(PartKind.Slab).SizeY, max.Y, 1e-3f, "parts stacked on a slab sit on its top");
        }

        [Test]
        public void SolidShapes_FaceOutwards()
        {
            // Rocks and logs are drawn from the outside only: a face turned inwards would show a hole.
            foreach (var kind in new[] { PartKind.Rock, PartKind.Slab })
                for (int v = 0; v < NatureShapes.Variants; v++)
                {
                    var m = NatureShapes.Build(kind, v);
                    m.Bounds(out var min, out var max);
                    var centre = (min + max) * 0.5f;
                    int outward = 0;
                    for (int k = 0; k < m.Positions.Length; k++)
                        if (V3.Dot(m.Normals[k], m.Positions[k] - centre) > 0f) outward++;
                    Assert.Greater(outward, m.Positions.Length * 0.95f, kind + " variant " + v);
                }

            var log = NatureShapes.Build(PartKind.Log, 0);
            int bark = 0, barkOut = 0;
            for (int k = 0; k < log.Positions.Length; k++)
            {
                if ((Surface)(int)log.Extras[k * 4] != Surface.Bark) continue;
                bark++;
                var p = log.Positions[k];
                var fromAxis = new V3(p.X, p.Y - Parts.Info(PartKind.Log).SizeY * 0.46f, 0f);
                if (V3.Dot(log.Normals[k], fromAxis) > 0f) barkOut++;
            }
            Assert.Greater(barkOut, bark * 0.9f, "log bark faces outwards");

            // Every triangle agrees with its corners' normals (the winding is consistent).
            foreach (var kind in Natural)
            {
                var m = NatureShapes.Build(kind, 1);
                int agree = 0;
                for (int k = 0; k < m.Triangles.Length; k += 3)
                {
                    int a = m.Triangles[k], b = m.Triangles[k + 1], c = m.Triangles[k + 2];
                    var face = V3.Cross(m.Positions[b] - m.Positions[a], m.Positions[c] - m.Positions[a]);
                    if (V3.Dot(face, m.Normals[a] + m.Normals[b] + m.Normals[c]) > 0f) agree++;
                }
                Assert.Greater(agree, m.TriangleCount * 0.97f, kind + " triangles face the same way as their normals");
            }
        }

        [Test]
        public void Variants_AreDifferent_AndAlwaysTheSame()
        {
            foreach (var kind in Natural)
            {
                var a = NatureShapes.Build(kind, 0);
                var again = NatureShapes.Build(kind, 0);
                Assert.AreEqual(a.Positions.Length, again.Positions.Length, kind.ToString());
                for (int k = 0; k < a.Positions.Length; k++)
                    Assert.AreEqual(0f, (a.Positions[k] - again.Positions[k]).Length, 1e-6f, kind + " is the same every time");

                var b = NatureShapes.Build(kind, 1);
                bool differ = a.Positions.Length != b.Positions.Length;
                for (int k = 0; !differ && k < a.Positions.Length; k++)
                    if ((a.Positions[k] - b.Positions[k]).Length > 1e-3f) differ = true;
                Assert.IsTrue(differ, kind + " variants should not all look alike");
            }
        }

        [Test]
        public void PlantsHaveLeavesThatSway_RocksDoNot()
        {
            var plant = NatureShapes.Build(PartKind.Plant, 0);
            int leaves = 0;
            for (int k = 0; k < plant.Extras.Length; k += 4)
                if ((Surface)(int)plant.Extras[k] == Surface.Leaf) { leaves++; Assert.Greater(plant.Extras[k + 3], 0f, "leaves sway"); }
            Assert.Greater(leaves, 50);
            var fern = NatureShapes.Build(PartKind.Fern, 0);
            bool fernLeaflets = false;
            for (int k = 0; k < fern.Extras.Length; k += 4) if ((Surface)(int)fern.Extras[k] == Surface.Fern) fernLeaflets = true;
            Assert.IsTrue(fernLeaflets);
            Assert.IsTrue(NatureShapes.HasLeaves(PartKind.Plant) && NatureShapes.HasLeaves(PartKind.Fern));
            Assert.IsFalse(NatureShapes.HasLeaves(PartKind.Rock));
        }

        [Test]
        public void BuiltPieces_AreNotNatural_AndIdsSpreadOverVariants()
        {
            Assert.IsNull(NatureShapes.Build(PartKind.Wall, 0));
            Assert.IsFalse(NatureShapes.IsNatural(PartKind.Slide));
            Assert.IsTrue(NatureShapes.IsNatural(PartKind.Log));
            var seen = new bool[NatureShapes.Variants];
            for (int id = 1; id <= 40; id++)
            {
                int v = NatureShapes.VariantFor(id);
                Assert.That(v, Is.InRange(0, NatureShapes.Variants - 1));
                seen[v] = true;
                Assert.AreEqual(v, NatureShapes.VariantFor(id), "the same part always gets the same shape");
            }
            Assert.IsTrue(Array.TrueForAll(seen, s => s), "all shapes get used");
        }
    }
}
