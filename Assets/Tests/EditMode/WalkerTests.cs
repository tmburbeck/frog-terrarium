using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>First-person build mode: the player's body walking, stepping, hopping and bumping into things.</summary>
    public class WalkerTests
    {
        private static World Flat() => new World(1, 6f, 4f); // ground at 1 m, water at 0.6 m

        private static PlacedPart Add(World w, PartKind kind, float x, float z, float rotation = 0f, int on = 0)
        {
            var i = Parts.Info(kind);
            var p = new PlacedPart { Kind = kind, X = x, Z = z, Rotation = rotation, Scale = 1f, OnPartId = on, R = i.R, G = i.G, B = i.B };
            var placed = w.Parts.Place(p, w.Terrain, out string why);
            Assert.IsNotNull(placed, why);
            return placed;
        }

        private static void Walk(Walker k, World w, float seconds, float vx, float vz, bool hop = false)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) k.Step(w.Parts, w.Terrain, 1f / 60f, vx, vz, hop, false, false);
        }

        [Test]
        public void StandsOnTheGround_AndWalks()
        {
            var w = Flat();
            var k = new Walker();
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            Assert.AreEqual(1f, k.Y, 1e-4f);
            Walk(k, w, 1f, 1f, 0f);
            Assert.AreEqual(1f, k.X, 0.05f);
            Assert.AreEqual(1f, k.Y, 1e-4f);
            Assert.IsTrue(k.OnGround);
        }

        [Test]
        public void TheGlassStopsYou()
        {
            var w = Flat();
            var k = new Walker();
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            Walk(k, w, 5f, 0f, 3f);
            Assert.AreEqual(4f - k.Body.Radius, k.Z, 1e-3f);
        }

        [Test]
        public void AWallBlocks_ButAHopGetsAFrogOverNothingThatTall()
        {
            var w = Flat();
            Add(w, PartKind.Wall, 1f, 0f, rotation: 90f); // runs along Z, 0.6 m tall, 0.15 m thick at x = 1
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            Walk(k, w, 2f, 1f, 0f);
            Assert.Less(k.X, 1f - 0.075f, "stopped by the wall");
            Walk(k, w, 2f, 1f, 0f, hop: true);
            Assert.Less(k.X, 1f, "a frog's hop is lower than the wall");
        }

        [Test]
        public void ABuilderHopsOntoAWall_AndWalksAlongTheTop()
        {
            var w = Flat();
            Add(w, PartKind.Wall, 1f, 0f, rotation: 90f);
            var k = new Walker { Body = WalkerBody.Builder };
            k.Place(w.Parts, w.Terrain, 0.6f, 0f);
            // Hop straight up, then move onto the wall while in the air.
            k.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 0f, true, false, false);
            Walk(k, w, 0.25f, 0f, 0f);
            Walk(k, w, 0.25f, 1.6f, 0f);
            Walk(k, w, 0.5f, 0f, 0f);
            Assert.AreEqual(1.6f, k.Y, 0.01f, "standing on top of the 0.6 m wall");
            Walk(k, w, 0.3f, 0f, 1f);
            Assert.AreEqual(1.6f, k.Y, 0.01f, "still on top after walking along it");
        }

        [Test]
        public void PathsAndSlabs_AreWalkedUpWithoutHopping()
        {
            var w = Flat();
            Add(w, PartKind.Slab, 1.5f, 0f);
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            Walk(k, w, 2f, 1f, 0f);
            Assert.Greater(k.X, 1.2f);
            Assert.AreEqual(1.15f, k.Y, 0.01f, "on top of the 15 cm slab");
            Walk(k, w, 2f, 1f, 0f);
            Assert.AreEqual(1f, k.Y, 0.01f, "stepped back down off the far side");
        }

        [Test]
        public void ARamp_IsASlopeUp()
        {
            var w = Flat();
            Add(w, PartKind.Ramp, 0f, 1f); // rises towards +Z from z = 0.5 to 1.5
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            Walk(k, w, 0.6f, 0f, 1.5f);
            Assert.Greater(k.Y, 1.05f);
            Assert.Less(k.Y, 1.35f);
            Walk(k, w, 0.3f, 0f, 1.5f);
            Assert.AreEqual(1f + 0.35f * (k.Z - 0.5f), k.Y, 0.02f, "following the slope near the top end");
        }

        [Test]
        public void PlantsAreWalkedThrough()
        {
            var w = Flat();
            Add(w, PartKind.Plant, 1f, 0f);
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            Walk(k, w, 2f, 1f, 0f);
            Assert.Greater(k.X, 1.8f);
        }

        [Test]
        public void Flying_GoesUpAndDown_AndStopsAtTheLid()
        {
            var w = Flat();
            var k = new Walker { Flying = true, Ceiling = 3f };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            k.Flying = true;
            for (int s = 0; s < 600; s++) k.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 0f, false, true, false);
            Assert.AreEqual(3f, k.Y + k.Body.Height, 1e-3f);
            for (int s = 0; s < 600; s++) k.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 0f, false, false, true);
            Assert.AreEqual(1f, k.Y, 1e-3f, "never goes into the ground");
        }

        [Test]
        public void WalkingUnderAPlatform_TheHeadIsStopped()
        {
            var w = Flat();
            var post = Add(w, PartKind.Pillar, 1f, 0f);
            Add(w, PartKind.Platform, 1f, 0f, on: post.Id); // deck from 1.9 to 1.98 m
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 1.3f, 0f); // beside the post, under the deck
            Assert.AreEqual(1f, k.Y, 1e-3f, "stands under the deck, not on top of it");
            k.Body = WalkerBody.Builder;
            for (int s = 0; s < 60; s++) k.Step(w.Parts, w.Terrain, 1f / 60f, 0f, 0f, s == 0, false, false);
            Assert.LessOrEqual(k.Y + k.Body.Height, 1.9f + 1e-3f, "head stays under the deck");
        }

        [Test]
        public void DeepWater_Floats()
        {
            var w = Flat();
            for (int i = 0; i < w.Terrain.Height.Length; i++) w.Terrain.Height[i] = 0.2f; // 40 cm of water everywhere
            var k = new Walker { Body = WalkerBody.Frog };
            k.Place(w.Parts, w.Terrain, 0f, 0f);
            Walk(k, w, 1f, 0f, 0f);
            Assert.Greater(k.EyeY, w.Terrain.WaterLevel, "head above the water");
        }

        [Test]
        public void TheCrosshairRay_FindsTheNearestPart()
        {
            var w = Flat();
            var near = Add(w, PartKind.Wall, 1f, 0f, rotation: 90f);
            Add(w, PartKind.Wall, 2f, 0f, rotation: 90f);
            var hit = Walker.RayPart(w.Parts, w.Terrain, 0f, 1.3f, 0f, 1f, 0f, 0f, 10f, out float d);
            Assert.AreSame(near, hit);
            Assert.AreEqual(1f - 0.075f, d, 1e-3f);
            Assert.IsNull(Walker.RayPart(w.Parts, w.Terrain, 0f, 1.3f, 0f, 0f, 0f, 1f, 10f, out _), "looking the other way");
            Assert.IsNull(Walker.RayPart(w.Parts, w.Terrain, 0f, 1.3f, 0f, 1f, 0f, 0f, 0.5f, out _), "out of reach");
        }
    }
}
