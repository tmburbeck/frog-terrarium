using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The realistic frog bodies and legs (see FrogBuild, FrogSculpt and FrogLimbs).</summary>
    public class FrogSculptTests
    {
        private static void AssertSound(MeshData m, string name)
        {
            Assert.AreEqual(m.Positions.Length, m.Normals.Length, name);
            Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name);
            Assert.Less(m.Positions.Length, 65000, name + " fits Unity's 16-bit index meshes");
            foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, name + " normals are unit length");
            foreach (var p in m.Positions) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z), name);
            foreach (int t in m.Triangles) Assert.That(t, Is.InRange(0, m.Positions.Length - 1), name);
            int inwards = 0;
            for (int k = 0; k < m.Triangles.Length; k += 3)
            {
                V3 a = m.Positions[m.Triangles[k]], b = m.Positions[m.Triangles[k + 1]], c = m.Positions[m.Triangles[k + 2]];
                if (V3.Dot(V3.Cross(b - a, c - a), m.Normals[m.Triangles[k]]) < 0f) inwards++;
            }
            Assert.Less(inwards, m.TriangleCount * 0.05f, name + " is not drawn inside out");
        }

        [Test]
        public void EveryGenus_HasItsOwnBuild()
        {
            foreach (var sp in SpeciesCatalog.Frogs) Assert.AreEqual(sp.Genus, FrogBuild.At(FrogBuild.IndexOf(sp.Genus)).Genus, sp.Name);
            Assert.AreEqual(0, FrogBuild.IndexOf("Unheard of"));
        }

        [Test]
        public void Shapes_AreWellFormed_AndSimplerFarAway()
        {
            for (int k = 0; k < FrogBuild.Count; k++)
            {
                var b = FrogBuild.At(k);
                int before = int.MaxValue;
                foreach (FrogSculpt.Level level in Enum.GetValues(typeof(FrogSculpt.Level)))
                {
                    var body = FrogSculpt.Body(b, level);
                    AssertSound(body, b.Genus + " body " + level);
                    int corners = body.Positions.Length;
                    foreach (bool front in new[] { false, true })
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var leg = FrogLimbs.Leg(b, front, side, level);
                            AssertSound(leg, b.Genus + " leg " + level);
                            corners += leg.Positions.Length;
                        }
                    Assert.Less(corners, before / 3, "each level has far fewer corners than the one before");
                    before = corners;
                }
                Assert.Less(before, 500, "a frog a few pixels long is cheap");
            }
        }

        [Test]
        public void Bodies_AreFrogShaped()
        {
            for (int k = 0; k < FrogBuild.Count; k++)
            {
                var b = FrogBuild.At(k);
                FrogSculpt.Body(b, FrogSculpt.Level.Middle).Bounds(out var min, out var max);
                Assert.That(max.Z - min.Z, Is.InRange(1.1f, 1.35f), b.Genus + " is about 1.3 long");
                Assert.Less(max.X - min.X, max.Z - min.Z, b.Genus + " is longer than it is wide");
                Assert.AreEqual(max.X, -min.X, 0.01f, b.Genus + " is the same on both sides");
                Assert.Greater(min.Y, -0.3f, b.Genus + " sits on the ground, not in it");
                // The eyeball shows through its opening, and its back is hidden in the head.
                var g = FrogSculpt.Gaze(b, 1);
                Assert.Greater(FrogSculpt.Clay(b, b.Eye + g * b.EyeR), 0.005f, b.Genus + " can see out");
                Assert.Less(FrogSculpt.Clay(b, b.Eye - g * b.EyeR), 0f, b.Genus + "'s eyes are set in its head");
                Assert.AreEqual(0f, FrogSculpt.Clay(b, b.Nose), 0.03f, b.Genus + "'s nostrils are on its snout");
            }
        }

        [Test]
        public void ABentLeg_StartsAtTheHip_PassesTheJoints_AndEndsAtTheToes()
        {
            V3 knee = new V3(0.3f, 0f, 0.3f), ankle = new V3(0.2f, -0.1f, -0.1f), toe = new V3(0.4f, -0.1f, 0.35f), up = new V3(0f, 1f, 0f);
            V3 At(float s) => FrogLimbs.Bend(new V3(0f, 0f, s), knee, ankle, toe, up, up, 1f);
            Assert.AreEqual(0f, At(0f).Length, 1e-4f);
            Assert.Less((At(1f) - knee).Length, 0.08f, "rounds the knee closely");
            Assert.Less((At(2f) - ankle).Length, 0.08f, "rounds the ankle closely");
            Assert.AreEqual(0f, (At(3f) - toe).Length, 1e-4f);
            var before = At(-0.2f);
            for (float s = -0.19f; s < 3f; s += 0.01f)
            {
                var now = At(s);
                Assert.Less((now - before).Length, 0.02f, "no gaps at " + s);
                before = now;
            }
            // The upper side of the foot faces up.
            Assert.Greater(FrogLimbs.Bend(new V3(0f, 0.05f, 2.6f), knee, ankle, toe, up, up, 1f).Y, At(2.6f).Y + 0.04f);
        }
    }
}
