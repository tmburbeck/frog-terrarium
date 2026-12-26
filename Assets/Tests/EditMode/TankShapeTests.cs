using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Round tanks and tall glass.</summary>
    public class TankShapeTests
    {
        private static World RoundTank(ulong seed = 81, int frogs = 6, int insects = 20)
        {
            var w = World.CreateStarterTank(seed, frogs, insects);
            foreach (var p in new System.Collections.Generic.List<PlacedPart>(w.Parts.All)) w.Parts.Remove(p.Id);
            Assert.IsTrue(TankLooks.SetRound(w, true, out string why), why);
            return w;
        }

        private static float FromMiddle(float x, float z) => (float)Math.Sqrt(x * x + z * z);

        [Test]
        public void ANewTank_IsARectangle_WithNormalGlass()
        {
            var w = new World(80);
            Assert.IsFalse(w.Round);
            Assert.AreEqual(5.2f, TankLooks.GlassHeight(w));
            Assert.AreEqual(1f, TankLooks.ClimbOutFactor(w));
            Assert.AreEqual(1f, TankLooks.PerchFactor(w));
        }

        [Test]
        public void RoundTank_KeepsTheGroundInTheMiddle_AndGoesBack()
        {
            var w = new World(82);
            w.Terrain.Height[w.Terrain.Index(40, 24)] = 2.5f; // the very middle of 20 x 12
            w.Terrain.Layer[w.Terrain.Index(40, 24)] = GroundLayer.Rock;
            Assert.IsTrue(TankLooks.SetRound(w, true, out string why), why);
            Assert.IsTrue(w.Round);
            Assert.AreEqual(10f, w.HalfSizeX);
            Assert.AreEqual(10f, w.HalfSizeZ);
            Assert.AreEqual(2.5f, w.Terrain.HeightAt(0f, 0f), 1e-4f);
            Assert.AreEqual(GroundLayer.Rock, w.Terrain.LayerAt(0f, 0f));
            Assert.IsTrue(w.Terrain.Contains(0f, 9.9f));
            Assert.IsFalse(w.Terrain.Contains(8f, 8f), "the corner is outside the glass");
            Assert.AreEqual((int)(Math.PI * 100 / 15), w.FrogCapacity);

            Assert.IsTrue(TankLooks.SetRound(w, false, out why), why);
            Assert.IsFalse(w.Round);
            Assert.AreEqual(10f, w.HalfSizeX);
            Assert.AreEqual(6f, w.HalfSizeZ);
            Assert.AreEqual(2.5f, w.Terrain.HeightAt(0f, 0f), 1e-4f);
        }

        [Test]
        public void EverySize_HasARoundTank_ThatFitsTheRoom_AndGrows()
        {
            var w = new World(83);
            Assert.IsTrue(TankLooks.SetRound(w, true, out string why), why);
            for (int k = 0; k < TankLooks.Sizes.Length; k++)
            {
                var size = TankLooks.Sizes[k];
                Assert.AreEqual(k, TankLooks.SizeIndex(w), size.Name);
                Assert.AreEqual(size.Radius, w.HalfSizeX, size.Name);
                Assert.IsTrue(w.Round, size.Name);
                TableShapes.TopHalf(size.Radius + 0.03f, size.Radius + 0.03f, out float x, out float z);
                Assert.LessOrEqual(x + 15f, RoomLooks.RoomHalfX, size.Name);
                Assert.LessOrEqual(z + 15f, RoomLooks.RoomHalfZ, size.Name);
                bool last = k == TankLooks.Sizes.Length - 1;
                Assert.AreEqual(!last, TankLooks.Upgrade(w, out _), size.Name);
            }
        }

        [Test]
        public void Animals_StayInsideTheCircle_AsTheyLive()
        {
            var w = RoundTank(84, 12, 60);
            var loop = SimulationFactory.CreateDefault(w);
            float furthest = 0f;
            int steps = 0;
            for (int s = 0; s < 3 * 60 * 30; s++)
            {
                loop.Advance(1.0 / 30.0);
                if (s % 10 != 0) continue;
                steps++;
                for (int i = 0; i < w.Agents.Count; i++) furthest = Math.Max(furthest, FromMiddle(w.Agents.PosX[i], w.Agents.PosZ[i]));
            }
            Assert.Greater(steps, 100);
            Assert.LessOrEqual(furthest, w.HalfSizeX + 1e-3f);
            Assert.Greater(furthest, w.HalfSizeX * 0.8f, "and they do use the whole floor");
        }

        [Test]
        public void AnimalsAndDevices_LeftOutside_MoveIn()
        {
            var w = new World(85);
            int frog = w.AddFrog(9.8f, 5.8f);
            var d = w.Devices.Add(DeviceKind.Feeder, -9.8f, -5.8f);
            Assert.IsTrue(TankLooks.SetRound(w, true, out string why), why);
            Assert.LessOrEqual(FromMiddle(w.Agents.PosX[frog], w.Agents.PosZ[frog]), 10f);
            Assert.LessOrEqual(FromMiddle(d.X, d.Z), 10f);
        }

        [Test]
        public void Tadpoles_LeftOutside_GoToWater()
        {
            var w = new World(86);
            var t = w.Terrain;
            // Two ponds: one in the corner that is cut off, one in the middle.
            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                    if ((t.PointX(px) > 9f && t.PointZ(pz) > 5f) || FromMiddle(t.PointX(px), t.PointZ(pz)) < 2f) t.Height[t.Index(px, pz)] = 0.2f;
            t.MarkAllChanged();
            int egg = w.AddEgg(9.7f, 5.7f, 0, Sex.Female, w.Agents.Count > 0 ? w.Agents.Genes[0] : default, default);
            Assert.IsTrue(w.Agents.IsAquaticYoung(egg));
            Assert.IsTrue(TankLooks.SetRound(w, true, out string why), why);
            Assert.IsTrue(w.Terrain.IsWater(w.Agents.PosX[egg], w.Agents.PosZ[egg]));
        }

        [Test]
        public void PiecesNearTheCorners_StopTheChange_AndNothingHappens()
        {
            var w = new World(87);
            w.Economy.Enabled = true;
            w.Economy.Money = 5000;
            var rock = w.Parts.Place(new PlacedPart { Kind = PartKind.Rock, X = 9f, Z = 5f }, w.Terrain, out string why);
            Assert.IsNotNull(rock, why);
            Assert.IsFalse(TankLooks.SetRound(w, true, out why));
            StringAssert.Contains(rock.Info.Name.ToLowerInvariant(), why);
            Assert.IsFalse(w.Round);
            Assert.AreEqual(6f, w.HalfSizeZ);
            Assert.AreEqual(5000, w.Economy.Money, 1e-6, "not paid for");
            w.Parts.Remove(rock.Id);
            Assert.IsTrue(TankLooks.SetRound(w, true, out why), why);
            Assert.AreEqual(5000 - TankLooks.RoundCost, w.Economy.Money, 1e-6);
            Assert.IsNull(w.Parts.Place(new PlacedPart { Kind = PartKind.Rock, X = 8f, Z = 8f }, w.Terrain, out _), "nothing can be built outside the glass");
            Assert.IsTrue(TankLooks.SetRound(w, false, out why), why);
            Assert.IsTrue(TankLooks.SetRound(w, true, out why), why);
            Assert.AreEqual(5000 - TankLooks.RoundCost, w.Economy.Money, 1e-6, "paid for once");
        }

        [Test]
        public void WallPieces_FollowTheCurvedWall()
        {
            var w = new World(88);
            var ledge = new PlacedPart { Kind = PartKind.WallLedge, X = 5f, Z = 5f };
            w.Parts.Snap(ledge, w.Terrain, false);
            ledge = w.Parts.Place(ledge, w.Terrain, out string why);
            Assert.IsNotNull(ledge, why);
            Assert.IsTrue(TankLooks.SetRound(w, true, out why), why);
            Assert.Greater(ledge.Rotation, 10f, "it turned to face the middle");
            Assert.Less(ledge.Rotation, 75f);
            Assert.Greater(FromMiddle(ledge.X, ledge.Z), 9f);
            Assert.IsTrue(w.Parts.Check(ledge, w.Terrain, out why), why);

            foreach (float x in new[] { -9f, -4f, 0f, 7f })
            {
                var p = new PlacedPart { Kind = PartKind.VineNet, X = x, Z = 6f };
                w.Parts.Snap(p, w.Terrain, true);
                Assert.IsTrue(PartStore.OnTheBackWall(p, w.Terrain), "at " + x);
                var xs = new float[4]; var zs = new float[4];
                Parts.Corners(p, xs, zs);
                for (int k = 0; k < 4; k++) Assert.LessOrEqual(FromMiddle(xs[k], zs[k]), 10.001f);
            }
            Assert.IsTrue(TankLooks.SetRound(w, false, out why), why);
            Assert.AreEqual(0f, ledge.Rotation);
            Assert.IsTrue(w.Parts.Check(ledge, w.Terrain, out why), why);
            Assert.AreEqual(5f, ledge.X, 0.6f, "about where it was");
        }

        [Test]
        public void TheBackWall_BendsRoundBehindTheGlass()
        {
            foreach (var size in TankLooks.Sizes)
                for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
                {
                    float radius = size.Radius + 0.05f, half = RoundShapes.WallHalf(radius);
                    if (kind % 3 != 0 && size.Radius != 10f) continue; // every kind once, some at every size
                    var m = BackWallShapes.Build(kind, 0, half * 2f, 5f, true, true, 0, null, true);
                    RoundShapes.Bend(m, 0f, radius);
                    float nearest = float.MaxValue, lowZ = float.MaxValue, worstNormal = 0f;
                    for (int k = 0; k < m.Positions.Length; k++)
                    {
                        nearest = Math.Min(nearest, FromMiddle(m.Positions[k].X, m.Positions[k].Z));
                        lowZ = Math.Min(lowZ, m.Positions[k].Z);
                        var n = m.Normals[k];
                        worstNormal = Math.Max(worstNormal, Math.Abs(n.X * n.X + n.Y * n.Y + n.Z * n.Z - 1f));
                    }
                    // No triangle may cut across the tank either.
                    for (int k = 0; k < m.Triangles.Length; k += 3)
                    {
                        V3 a = m.Positions[m.Triangles[k]], b = m.Positions[m.Triangles[k + 1]], c = m.Positions[m.Triangles[k + 2]];
                        nearest = Math.Min(nearest, FromMiddle((a.X + b.X) / 2f, (a.Z + b.Z) / 2f));
                        nearest = Math.Min(nearest, FromMiddle((b.X + c.X) / 2f, (b.Z + c.Z) / 2f));
                    }
                    string name = size.Name + " " + BackWallShapes.Name(kind);
                    Assert.Greater(nearest, radius - 0.05f, name + " stays behind the glass");
                    Assert.Greater(lowZ, 0f, name + " leaves the front clear");
                    Assert.Less(worstNormal, 0.05f, name);
                    Assert.Less(m.Positions.Length, 65000, name);
                }
        }

        [Test]
        public void ALineOfSight_LeavesTheRoundGlass_AtTheBack()
        {
            Assert.IsTrue(RoundShapes.LeavesAt(0f, -30f, 0f, 1f, 10f, out float t));
            Assert.AreEqual(40f, t, 1e-3f);
            Assert.IsFalse(RoundShapes.LeavesAt(0f, 30f, 0f, 1f, 10f, out _), "looking away");
            Assert.IsFalse(RoundShapes.LeavesAt(20f, -30f, 0f, 1f, 10f, out _), "looking past it");
        }

        [Test]
        public void TallGlass_KeepsMoreFrogsIn_AndIsBoughtOnce()
        {
            var w = new World(89);
            w.Economy.Enabled = true;
            w.Economy.Money = 1000;
            Assert.IsTrue(TankLooks.SetGlass(w, 1, out string why), why);
            Assert.IsTrue(TankLooks.SetGlass(w, 2, out why), why);
            Assert.AreEqual(1000 - TankLooks.TallGlassCost, w.Economy.Money, 1e-6);
            Assert.AreEqual(10.4f, TankLooks.GlassHeight(w));
            Assert.Less(TankLooks.ClimbOutFactor(w), 0.5f);
            Assert.Greater(TankLooks.PerchFactor(w), 1f);
            Assert.IsFalse(TankLooks.SetGlass(w, 3, out _));
            var poor = new World(90);
            poor.Economy.Enabled = true;
            poor.Economy.Money = 10;
            Assert.IsFalse(TankLooks.SetGlass(poor, 1, out _));
            Assert.IsFalse(TankLooks.SetRound(poor, true, out _));
            Assert.AreEqual(0, (int)poor.Glass);
            Assert.IsFalse(poor.Round);
        }

        [Test]
        public void ShapeAndGlass_AreSaved_AndSharedInMaps()
        {
            var w = RoundTank(91);
            Assert.IsTrue(TankLooks.SetGlass(w, 1, out string why), why);
            var net = new PlacedPart { Kind = PartKind.VineNet, X = 6f, Z = 6f };
            w.Parts.Snap(net, w.Terrain, false);
            Assert.IsNotNull(w.Parts.Place(net, w.Terrain, out why), why);

            byte[] data = SaveSystem.ToBytes(w);
            var loaded = SaveSystem.FromBytes(data);
            Assert.IsTrue(loaded.Round);
            Assert.AreEqual(1, (int)loaded.Glass);
            CollectionAssert.AreEqual(data, SaveSystem.ToBytes(loaded));

            var map = MapFile.FromText(MapFile.FromWorld(w, "Bowl").ToText());
            Assert.IsTrue(map.Round);
            var fresh = map.CreateWorld(4, 10);
            Assert.IsTrue(fresh.Round);
            Assert.AreEqual(1, (int)fresh.Glass);
            Assert.IsTrue(fresh.Economy.RoundOwned && fresh.Economy.TallGlassOwned, "a map's glass comes with it");
            for (int i = 0; i < fresh.Agents.Count; i++) Assert.IsTrue(fresh.Terrain.Contains(fresh.Agents.PosX[i], fresh.Agents.PosZ[i]));

            data[data.Length - 3] = 9; // the glass height; two bought flags come after it
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
        }

        [Test]
        public void TheWholeTank_FitsInView_WhateverItsShape()
        {
            foreach (var size in TankLooks.Sizes)
                Assert.AreEqual(CameraMoves.WholeTankDistance(size.HalfX), CameraMoves.WholeTankDistance(size.HalfX, size.HalfZ, 5.2f), size.Name + ": as before");
            Assert.Greater(CameraMoves.WholeTankDistance(10f, 10f, 5.2f), 20f);
            Assert.Greater(CameraMoves.WholeTankDistance(10f, 6f, 10.4f), 24f);
        }

        [Test]
        public void AFrogAgainstRoundGlass_PressesOutwards()
        {
            Assert.IsTrue(FrogBody.AgainstGlass(10f, 10f, 7f, 7f, 0.3f, 0.3f, 0.3f, out float nx, out float nz, out float push, true));
            Assert.AreEqual(0.7071f, nx, 1e-3f);
            Assert.AreEqual(0.7071f, nz, 1e-3f);
            Assert.Greater(push, 0.3f);
            Assert.IsFalse(FrogBody.AgainstGlass(10f, 10f, 5f, 5f, 0.3f, 0.3f, 0.3f, out _, out _, out _, true));
        }
    }
}
