using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Graphics part 4: walls, decks, playground pieces, devices and crickets, made in code.</summary>
    public class MadeShapeTests
    {
        private static readonly PartKind[] Made =
        {
            PartKind.Wall, PartKind.Pillar, PartKind.Platform, PartKind.Ramp, PartKind.Slide,
            PartKind.SpiralStairs, PartKind.AirTunnel, PartKind.Elevator, PartKind.Teleporter,
        };

        /// <summary>The frog band and rec room pieces.</summary>
        private static readonly PartKind[] Fun =
        {
            PartKind.Stage, PartKind.Microphone, PartKind.Guitar, PartKind.BassGuitar, PartKind.DrumKit,
            PartKind.AirHockey, PartKind.Foosball, PartKind.PingPong, PartKind.CupPong, PartKind.SkeeBall,
        };

        private static void AssertSound(MeshData m, string name)
        {
            Assert.IsNotNull(m, name);
            Assert.Greater(m.TriangleCount, 4, name);
            Assert.Less(m.Positions.Length, 65000, name + " fits Unity's 16-bit index meshes");
            Assert.AreEqual(m.Positions.Length, m.Normals.Length, name);
            Assert.AreEqual(m.Positions.Length, m.Tints.Length, name);
            Assert.AreEqual(m.Positions.Length, m.Paint.Length, name);
            Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name);
            foreach (int t in m.Triangles) Assert.That(t, Is.InRange(0, m.Positions.Length - 1), name);
            foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, name + " normals are unit length");
            foreach (var p in m.Positions) Assert.IsFalse(float.IsNaN(p.X) || float.IsNaN(p.Y) || float.IsNaN(p.Z), name);
            for (int k = 0; k < m.Extras.Length; k += 4) Assert.That((int)m.Extras[k], Is.InRange(0, (int)Surface.Picture), name);
        }

        private static IEnumerable<(string, MeshData)> Everything()
        {
            foreach (var kind in Made) yield return (kind.ToString(), MadeShapes.Part(kind));
            yield return ("fan", MadeShapes.FanBlades(0.2f));
            yield return ("pulley", MadeShapes.Pulley());
            yield return ("car", MadeShapes.ElevatorCar(0.7f, 0.7f));
            yield return ("cable", MadeShapes.Cable());
            yield return ("teleporter light", MadeShapes.TeleporterGlow(0.7f));
            yield return ("hover ring", MadeShapes.HoverRing(0.7f));
            foreach (var kind in Fun) yield return (kind.ToString(), MadeShapes.Part(kind));
            yield return ("speaker cone", MadeShapes.SpeakerCone());
            yield return ("lamp lens", MadeShapes.LampLens());
            yield return ("guitar", MadeShapes.Guitar(false));
            yield return ("bass", MadeShapes.Guitar(true));
            yield return ("cymbal", MadeShapes.Cymbal());
            yield return ("puck", MadeShapes.Puck());
            yield return ("mallet", MadeShapes.Mallet());
            yield return ("foosball rod 1", MadeShapes.FoosballRod(1));
            yield return ("foosball rod 3", MadeShapes.FoosballRod(3));
            yield return ("ball", MadeShapes.Ball(new V3(1f, 1f, 1f)));
            yield return ("paddle", MadeShapes.Paddle());
            yield return ("cup", MadeShapes.Cup());
            yield return ("skee button", MadeShapes.SkeeButton());
            yield return ("skee light", MadeShapes.SkeeLight());
            yield return ("heater", MadeShapes.Heater());
            yield return ("heater element", MadeShapes.HeaterGlow());
            yield return ("mister", MadeShapes.Mister());
            yield return ("feeder", MadeShapes.Feeder());
            yield return ("feeder lid", MadeShapes.FeederLid());
            yield return ("controller", MadeShapes.Controller());
            yield return ("controller lights", MadeShapes.ControllerLights());
            yield return ("cricket", InsectShapes.CricketBody());
            for (int pair = 0; pair < 3; pair++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float hip = InsectShapes.Hips[pair].Y;
                    yield return ("cricket leg " + pair + side, pair == 2 ? InsectShapes.HindLeg(side, hip) : InsectShapes.Leg(side, hip));
                }
        }

        [Test]
        public void EveryShape_IsWellFormed_AndFacesOneWay()
        {
            foreach (var (name, m) in Everything())
            {
                AssertSound(m, name);
                int agree = 0;
                for (int k = 0; k < m.Triangles.Length; k += 3)
                {
                    int a = m.Triangles[k], b = m.Triangles[k + 1], c = m.Triangles[k + 2];
                    var face = V3.Cross(m.Positions[b] - m.Positions[a], m.Positions[c] - m.Positions[a]);
                    if (V3.Dot(face, m.Normals[a] + m.Normals[b] + m.Normals[c]) > 0f) agree++;
                }
                Assert.Greater(agree, m.TriangleCount * 0.95f, name + " triangles face the same way as their normals");
            }
        }

        [Test]
        public void Pieces_StayInsideTheirSizeBoxes()
        {
            foreach (var kind in Made)
            {
                var info = Parts.Info(kind);
                MadeShapes.Part(kind).Bounds(out var min, out var max);
                string name = kind.ToString();
                float slackX = 0.04f + info.SizeX * 0.08f, slackZ = 0.04f + info.SizeZ * 0.08f;
                Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - slackX), name);
                Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + slackX), name);
                Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - slackZ), name);
                Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + slackZ), name);
                Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.035f), name + " stands on the ground (a ramp's low end may dip into it)");
                Assert.That(max.Y, Is.LessThanOrEqualTo(info.SizeY * 1.25f + 0.25f), name);
                Assert.That(max.Y, Is.GreaterThanOrEqualTo(info.SizeY * 0.8f), name + " is about as tall as its size");
            }
        }

        [Test]
        public void BandAndRecRoomPieces_FitTheirFootprints()
        {
            foreach (var kind in Fun)
            {
                var info = Parts.Info(kind);
                MadeShapes.Part(kind).Bounds(out var min, out var max);
                string name = kind.ToString();
                Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - 0.02f), name);
                Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + 0.02f), name);
                Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - 0.02f), name);
                Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + 0.02f), name);
                Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.015f), name + " stands on the ground (rod feet may dip in a little)");
                if (kind != PartKind.Stage) Assert.That(max.Y, Is.InRange(info.SizeY * 0.8f, info.SizeY * 1.25f + 0.02f), name + " is about as tall as its size");
            }
            // Where frogs stand: on the piece, clear of the moving bits' paths.
            foreach (var info in Playground.All)
                if (info.Gathering) Assert.IsTrue(MadeShapes.IsMade(info.Kind), info.Kind + " has a made shape");
            for (int k = 0; k < 6; k++)
            {
                var far = MadeShapes.CupAt(1, k);
                Assert.That(far.Z, Is.InRange(0.4f, 0.6f), "cups stand at the far end of the table");
                Assert.AreEqual(-far.Z, MadeShapes.CupAt(-1, k).Z, 1e-5f, "and the same at the near end");
            }
        }

        [Test]
        public void StackablePieces_HaveFlatTopsAtTheirHeight()
        {
            foreach (var kind in new[] { PartKind.Platform, PartKind.Pillar })
            {
                MadeShapes.Part(kind).Bounds(out _, out var max);
                Assert.AreEqual(Parts.Info(kind).SizeY, max.Y, 1e-3f, kind + ": parts stacked on it sit on its top");
            }
        }

        [Test]
        public void MetalRails_KeepTheirOwnColour_WhilePaintedPartsTakeThePlayers()
        {
            var slide = MadeShapes.Part(PartKind.Slide);
            bool painted = false, own = false;
            for (int k = 0; k < slide.Paint.Length; k++)
            {
                var surface = (Surface)(int)slide.Extras[k * 4];
                if (surface == Surface.Plastic && slide.Paint[k] == 1f) painted = true;
                if (surface == Surface.Metal && slide.Paint[k] == 0f) own = true;
            }
            Assert.IsTrue(painted, "the chute takes the slide's colour");
            Assert.IsTrue(own, "the ladder stays steel grey");
        }

        [Test]
        public void Lights_AreGlowSurfaces()
        {
            foreach (var m in new[] { MadeShapes.TeleporterGlow(0.7f), MadeShapes.HeaterGlow(), MadeShapes.ControllerLights() })
                for (int k = 0; k < m.Extras.Length; k += 4)
                    Assert.AreEqual((float)(int)Surface.Glow, m.Extras[k]);
        }

        [Test]
        public void Cricket_StandsOnItsLegs_WithItsHeadForward()
        {
            InsectShapes.CricketBody().Bounds(out var min, out var max);
            Assert.Greater(min.Y, 0.02f, "the body is held off the ground");
            Assert.Greater(max.Z, 0.4f, "head (and antennae) towards +Z");
            Assert.Less(min.Z, -0.4f, "tail feelers behind");
            for (int pair = 0; pair < 3; pair++)
            {
                var hip = InsectShapes.Hips[pair];
                var leg = pair == 2 ? InsectShapes.HindLeg(1, hip.Y) : InsectShapes.Leg(1, hip.Y);
                leg.Bounds(out var lmin, out var lmax);
                Assert.AreEqual(0f, hip.Y + lmin.Y, 0.015f, "leg " + pair + " reaches the ground");
                Assert.Greater(lmax.X, 0f, "a right leg reaches out to the right");
                var left = pair == 2 ? InsectShapes.HindLeg(-1, hip.Y) : InsectShapes.Leg(-1, hip.Y);
                left.Bounds(out var mmin, out _);
                Assert.Less(mmin.X, 0f, "a left leg reaches out to the left");
            }
        }

        [Test]
        public void OnlyBuildAndPlaygroundPieces_AreMade()
        {
            foreach (var info in Parts.All)
            {
                bool made = MadeShapes.IsMade(info.Kind), natural = NatureShapes.IsNatural(info.Kind);
                Assert.IsTrue(made ^ natural, info.Name + " is drawn exactly one way");
                Assert.AreEqual(made, MadeShapes.Part(info.Kind) != null, info.Name);
            }
        }
    }
}
