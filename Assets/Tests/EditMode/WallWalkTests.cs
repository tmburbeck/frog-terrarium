using System;
using System.Linq;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Frogs walking along the tops of walls: the route, who gets up what, and saving half way.</summary>
    public class WallWalkTests
    {
        /// <summary>A flat 20 x 12 m tank at White's tree frog conditions.</summary>
        private static World Flat(ulong seed = 5)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = 26f;
            w.Environment.AmbientHumidity = 60f;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z, float rotation = 0f, float scale = 1f)
        {
            var placed = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Rotation = rotation, Scale = scale, R = 200, G = 180, B = 160 }, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        private static byte SpeciesThat(bool climbs)
        {
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) if (SpeciesCatalog.Frogs[s].LikesPerches == climbs) return (byte)s;
            Assert.Fail("no such species");
            return 0;
        }

        /// <summary>A frog standing at the foot of a wall, and its route.</summary>
        private static WallPath PathFrom(World w, PlacedPart wall, float x, float z, out int i, out bool ok, bool climbs = true)
        {
            i = w.AddFrog(x, z, SpeciesThat(climbs), Sex.Female);
            Assert.IsTrue(WallWalks.Foot(w, wall, x, z, out float fx, out float fz));
            var a = w.Agents;
            a.PosX[i] = a.TargetX[i] = fx; a.PosZ[i] = a.TargetZ[i] = fz;
            var path = new WallPath();
            ok = path.Build(w, i, wall, fx, fz);
            return path;
        }

        private static void Walk(World w, int i, float seconds)
        {
            var move = new MovementSystem();
            for (int k = 0; k < seconds * MovementSystem.Rate; k++) move.Tick(w, 1f / MovementSystem.Rate);
        }

        [Test]
        public void AFrog_WalksTheWholeRun_OnTopOfTheWalls_AndGetsDownBesideIt()
        {
            var w = Flat();
            PlacedPart first = null;
            for (int k = 0; k < 4; k++) { var p = Add(w, PartKind.Wall, -1.5f + k, 0f); first = first ?? p; }
            var path = PathFrom(w, first, -2f, -0.6f, out int i, out bool ok);
            Assert.IsTrue(ok);
            Assert.AreEqual(4, path.Walls.Count, "all four sections");
            var a = w.Agents;
            float ground = w.Terrain.HeightAt(0f, 0f), top = ground + 0.6f;
            WallWalks.Start(w, i, first);
            var move = new MovementSystem();
            int onTop = 0, steps = 0;
            float lastX = a.PosX[i], lastY = a.PosY[i], lastZ = a.PosZ[i], farthest = -9f;
            while (a.RidePart[i] != 0 && steps++ < 3000)
            {
                move.Tick(w, 1f / MovementSystem.Rate);
                float dx = a.PosX[i] - lastX, dy = a.PosY[i] - lastY, dz = a.PosZ[i] - lastZ;
                Assert.Less(Math.Sqrt(dx * dx + dy * dy + dz * dz), 0.12, "never jumps in one step");
                lastX = a.PosX[i]; lastY = a.PosY[i]; lastZ = a.PosZ[i];
                if (a.RidePart[i] != 0 && Math.Abs(lastZ) < 0.01f)
                {
                    Assert.AreEqual(top, lastY, 5e-3f, "its feet are on the wall top");
                    farthest = Math.Max(farthest, lastX);
                    onTop++;
                }
            }
            Assert.AreEqual(0, a.RidePart[i], "it came down");
            Assert.Greater(farthest, 1.8f, "it reached the far end");
            Assert.Greater(onTop, 200);
            Assert.AreEqual(ground, a.PosY[i], 1e-3f);
            Assert.Greater(Math.Abs(a.PosZ[i]), 0.2f, "beside the wall, not inside it");
        }

        [Test]
        public void TheWalk_GoesOverAPillar_RoundTheCorner()
        {
            var w = Flat();
            var a = Add(w, PartKind.Wall, 0f, 0f);
            Add(w, PartKind.Pillar, 0.6f, 0f);
            var b = Add(w, PartKind.Wall, 0.6f, 0.6f, 90f);
            var path = PathFrom(w, a, -0.6f, -0.5f, out _, out bool ok);
            Assert.IsTrue(ok);
            CollectionAssert.AreEqual(new[] { a.Id, b.Id }, path.Walls.Select(p => p.Id).ToArray());
            float ground = w.Terrain.HeightAt(0f, 0f), highest = 0f;
            for (float t = 0f; t < path.Duration; t += 0.03f)
            {
                path.Sample(t, out _, out float y, out _, out _, out _);
                highest = Math.Max(highest, y);
            }
            Assert.AreEqual(ground + 0.9f, highest, 0.03f, "over the top of the pillar");
        }

        [Test]
        public void ACourtyard_IsWalkedRoundOnce()
        {
            var w = Flat();
            var start = Add(w, PartKind.TallWall, 0f, -0.6f);
            Add(w, PartKind.TallWall, 0.6f, 0f, 90f);
            Add(w, PartKind.TallWall, 0f, 0.6f);
            Add(w, PartKind.TallWall, -0.6f, 0f, 90f);
            var path = PathFrom(w, start, -0.5f, -1.5f, out _, out bool ok);
            Assert.IsTrue(ok);
            Assert.AreEqual(4, path.Walls.Count);
            Assert.AreEqual(4, path.Walls.Distinct().Count());
        }

        [Test]
        public void TreeFrogs_ClimbTallWalls_OthersOnlyJumpOntoLowOnes()
        {
            var w = Flat();
            var tall = Add(w, PartKind.TallWall, 0f, 0f);
            var low = Add(w, PartKind.Wall, 3f, 0f);
            PathFrom(w, tall, 0f, 1f, out _, out bool treeFrog);
            PathFrom(w, tall, 0f, 1f, out _, out bool toad, climbs: false);
            PathFrom(w, low, 3f, 1f, out _, out bool toadLow, climbs: false);
            Assert.IsTrue(treeFrog, "sticky toes");
            Assert.IsFalse(toad, "too high to jump");
            Assert.IsTrue(toadLow, "a low wall is fine");
        }

        [Test]
        public void EveryWalkableKind_HasARouteAtItsTop()
        {
            foreach (PartKind kind in Enum.GetValues(typeof(PartKind)))
            {
                if (!WallWalks.Takes(kind)) continue;
                var w = Flat();
                var wall = Add(w, kind, 0f, 0f, 30f, 1.2f);
                var path = PathFrom(w, wall, 0.2f, -1f, out _, out bool ok);
                Assert.IsTrue(ok, kind.ToString());
                float ground = w.Terrain.HeightAt(0f, 0f), highest = 0f;
                for (float t = 0f; t < path.Duration; t += 0.03f)
                {
                    path.Sample(t, out _, out float y, out _, out _, out _);
                    highest = Math.Max(highest, y);
                }
                Assert.LessOrEqual(highest, ground + wall.SizeY + 0.07f, kind.ToString());
                Assert.Greater(highest, ground + wall.SizeY * 0.6f, kind.ToString());
            }
        }

        [Test]
        public void ALowRoof_KeepsFrogsOffTheWall_AndRemovingTheWallPutsThemDown()
        {
            var w = Flat();
            var wall = Add(w, PartKind.Wall, 0f, 0f);
            PathFrom(w, wall, -0.5f, -0.5f, out int i, out bool ok);
            Assert.IsTrue(ok);
            WallWalks.Start(w, i, wall);
            Walk(w, i, 4f);
            Assert.IsTrue(WallWalks.IsWalking(w, i));
            Assert.Greater(w.Agents.PosY[i], w.Terrain.HeightAt(0f, 0f) + 0.5f);
            Assert.AreEqual(0, EconomySystem.Riders(w), "walking on a wall is not a playground ride");
            w.Parts.Remove(wall.Id);
            Walk(w, i, 0.1f);
            Assert.AreEqual(0, w.Agents.RidePart[i]);
            Assert.AreEqual(w.Terrain.HeightAt(w.Agents.PosX[i], w.Agents.PosZ[i]), w.Agents.PosY[i], 1e-3f);

            var w2 = Flat();
            var under = Add(w2, PartKind.Wall, 0f, 0f);
            // Two short pillars hold a platform just over the wall.
            var post = Add(w2, PartKind.Pillar, 0f, 0.3f, 0f, 0.75f);
            w2.Parts.Place(new PlacedPart { Kind = PartKind.Platform, X = 0f, Z = 0.3f, Scale = 1f, OnPartId = post.Id }, w2.Terrain, out string why);
            Assert.AreEqual("", why);
            PathFrom(w2, under, -0.5f, -0.5f, out _, out bool clear);
            Assert.IsFalse(clear, "no head room");
        }

        [Test]
        public void SaveAndLoad_HalfWayAlong_CarriesOnFromTheSamePlace()
        {
            var w = Flat();
            var wall = Add(w, PartKind.Wall, 0f, 0f);
            Add(w, PartKind.Wall, 1f, 0f);
            PathFrom(w, wall, -0.5f, -0.5f, out int i, out _);
            w.Agents.Goal[i] = Goal.Wander;
            WallWalks.Start(w, i, wall);
            Walk(w, i, 4f);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.IsTrue(WallWalks.IsWalking(back, i));
            Walk(w, i, 1f);
            Walk(back, i, 1f);
            Assert.AreEqual(w.Agents.PosX[i], back.Agents.PosX[i], 1e-4f);
            Assert.AreEqual(w.Agents.PosY[i], back.Agents.PosY[i], 1e-4f);
            Walk(back, i, 30f);
            Assert.AreEqual(0, back.Agents.RidePart[i], "it finishes its walk");
        }

        [Test]
        public void ExploringFrogs_GoUpByThemselves()
        {
            var w = Flat();
            for (int k = 0; k < 4; k++) Add(w, PartKind.Wall, -1.5f + k, 0f);
            byte s = SpeciesThat(true);
            for (int k = 0; k < 4; k++) w.AddFrog(-1.5f + k, 1f, s, k % 2 == 0 ? Sex.Female : Sex.Male);
            var loop = SimulationFactory.CreateDefault(w);
            var brain = loop.Systems.Select(e => e.System).OfType<BrainSystem>().First();
            float highest = 0f, ground = w.Terrain.HeightAt(0f, 0f);
            for (int t = 0; t < 600 * 10; t++)
            {
                var a = w.Agents;
                if (t % 100 == 0) for (int i = 0; i < a.Count; i++) { a.Hunger[i] = 0.1f; a.Thirst[i] = 0.1f; a.Fatigue[i] = 0.1f; }
                loop.Advance(0.1f);
                for (int i = 0; i < a.Count; i++) if (a.RidePart[i] != 0) highest = Math.Max(highest, a.PosY[i]);
            }
            TestContext.WriteLine("climbs in 10 minutes: " + brain.WallClimbs);
            Assert.GreaterOrEqual(brain.WallClimbs, 3);
            Assert.Less(brain.WallClimbs, 150, "they do other things too");
            Assert.Greater(highest, ground + 0.55f);
        }
    }
}
