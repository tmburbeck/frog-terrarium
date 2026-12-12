using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Themed landmarks part 1: the pyramid, obelisk, frog sphinx, stepped temple and ball court.</summary>
    public class LandmarkTests
    {
        private static readonly PartKind[] Ancient = { PartKind.Pyramid, PartKind.Obelisk, PartKind.FrogSphinx, PartKind.SteppedTemple, PartKind.BallCourt };

        private static World Flat(ulong seed = 5)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = 26f;
            w.Environment.AmbientHumidity = 60f;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static PlacedPart Place(World w, PartKind kind, float x, float z)
        {
            var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = 200, G = 180, B = 140 }, w.Terrain, out string why);
            Assert.IsNotNull(p, why);
            return p;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            int frames = (int)(seconds * 10f);
            for (int k = 0; k < frames; k++) loop.Advance(0.1);
        }

        [Test]
        public void Shapes_FitTheirSizeBoxes_AndStandOnTheGround()
        {
            foreach (var kind in Ancient)
            {
                var info = Parts.Info(kind);
                string name = kind.ToString();
                Assert.IsTrue(MadeShapes.IsMade(kind), name);
                Assert.IsTrue(MadeShapes.IsLandmark(kind), name);
                var m = MadeShapes.Part(kind);
                Assert.Greater(m.TriangleCount, 50, name);
                Assert.Less(m.Positions.Length, 20000, name + " stays light enough for a laptop");
                Assert.AreEqual(m.Positions.Length, m.Tints.Length, name);
                Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name);
                foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, name + " normals are unit length");
                m.Bounds(out var min, out var max);
                Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - 0.03f), name);
                Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + 0.03f), name);
                Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - 0.03f), name);
                Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + 0.03f), name);
                Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.005f), name + " stands on the ground");
                Assert.That(max.Y, Is.InRange(info.SizeY * 0.9f, info.SizeY + 0.04f), name + " is as tall as its size");
            }
        }

        [Test]
        public void MoneyMode_NeedsTheAncientWondersResearch()
        {
            var w = Flat();
            w.Economy.StartMoneyMode();
            foreach (var kind in Ancient)
            {
                Assert.IsFalse(w.Economy.PartUnlocked(kind), kind.ToString());
                Assert.AreEqual("Ancient wonders", Economy.UnlockedBy(kind));
            }
            w.Economy.Researched |= 1u << (int)Research.AncientWonders;
            foreach (var kind in Ancient) Assert.IsTrue(w.Economy.PartUnlocked(kind));
        }

        [Test]
        public void PyramidRoute_FollowsItsFaces()
        {
            var info = Parts.Info(PartKind.Pyramid);
            foreach (var r in Playground.InfoOf(PartKind.Pyramid).Route)
            {
                float face = MadeShapes.PyramidSurface(info.SizeX, info.SizeY, r.X, r.Z);
                if (face <= 0f) continue;
                Assert.AreEqual(face, r.Y, 0.02f, "the frog sits on the stones, not in the air or inside");
            }
        }

        [Test]
        public void BoredFrog_ClimbsTheTempleStair()
        {
            var w = Flat();
            var temple = Place(w, PartKind.SteppedTemple, 0f, 1f);
            int i0 = w.AddFrog(-1f, -4f, 0, Sex.Female);
            var g = w.Agents.Genes[i0];
            g.Boldness = 0.9f;
            w.Agents.Genes[i0] = g;
            w.Agents.Play[i0] = 1f;
            int id = w.Agents.Id[i0];
            var loop = SimulationFactory.CreateDefault(w);
            float ground = w.Terrain.HeightAt(0f, 1f), highest = ground;
            bool rode = false;
            for (int s = 0; s < 900 && w.PlayRides[(int)PartKind.SteppedTemple] == 0; s++)
            {
                var a = w.Agents;
                int i = a.IndexOf(id);
                a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f;
                Run(loop, 0.1f);
                i = a.IndexOf(id);
                if (a.RidePart[i] == temple.Id) rode = true;
                if (a.PosY[i] > highest) highest = a.PosY[i];
            }
            Assert.IsTrue(rode, "the bored frog went to the temple");
            Assert.AreEqual(1, w.PlayRides[(int)PartKind.SteppedTemple], "and finished the climb");
            Assert.Greater(highest, ground + 1f, "right up to the shrine");
        }

        [Test]
        public void BallGame_StaysOnTheCourt_AndSomeoneScores()
        {
            var info = Parts.Info(PartKind.BallCourt);
            int ringShots = 0, points = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var match = new MatchScript();
                match.Build(PartKind.BallCourt, seed, 30f);
                Assert.Greater(match.Legs.Count, 10);
                foreach (var leg in match.Legs)
                {
                    foreach (var p in new[] { leg.From, leg.To })
                    {
                        Assert.LessOrEqual(System.Math.Abs(p.X), info.SizeX * 0.5f);
                        Assert.LessOrEqual(System.Math.Abs(p.Z), info.SizeZ * 0.5f);
                        Assert.GreaterOrEqual(p.Y, MadeShapes.CourtFloor);
                    }
                    if (leg.Sound == GameSound.Swish) ringShots++;
                }
                var end = match.At(30f);
                points += end.Score0 + end.Score1;
            }
            Assert.Greater(points, 20, "points are won");
            Assert.Greater(ringShots, 0, "now and then the ball goes through a ring");
        }
    }
}
