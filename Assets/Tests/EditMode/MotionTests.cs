using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Smooth movement on screen (graphics part 5): interpolation, turning and hops.</summary>
    public class MotionTests
    {
        [Test]
        public void MovementStep_RemembersWhereEveryoneWas()
        {
            var w = World.CreateStarterTank(7, 6, 30);
            var loop = SimulationFactory.CreateDefault(w);
            loop.Advance(1.0);
            var a = w.Agents;
            var x = new float[a.Count];
            var z = new float[a.Count];
            for (int i = 0; i < a.Count; i++) { x[i] = a.PosX[i]; z[i] = a.PosZ[i]; }
            // Exactly one movement step (1/30 s) and nothing more.
            new MovementSystem().Tick(w, 1f / MovementSystem.Rate);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(x[i], a.PrevX[i], 1e-6f);
                Assert.AreEqual(z[i], a.PrevZ[i], 1e-6f);
            }
        }

        [Test]
        public void Smoothed_IsPartWayBetweenTheLastTwoSteps()
        {
            var a = new AgentStore();
            int i = a.Add(AgentKind.Frog, 0f, 0f, 0f);
            a.RememberPositions();
            a.PosX[i] = 0.1f; a.PosY[i] = 0.02f;
            SmoothMotion.Smoothed(a, i, 0f, out float x0, out float y0, out _);
            SmoothMotion.Smoothed(a, i, 0.5f, out float x1, out float y1, out _);
            SmoothMotion.Smoothed(a, i, 1f, out float x2, out _, out _);
            Assert.AreEqual(0f, x0, 1e-6f);
            Assert.AreEqual(0f, y0, 1e-6f);
            Assert.AreEqual(0.05f, x1, 1e-6f);
            Assert.AreEqual(0.01f, y1, 1e-6f);
            Assert.AreEqual(0.1f, x2, 1e-6f);
        }

        [Test]
        public void Smoothed_DoesNotSlideAcrossATeleport()
        {
            var a = new AgentStore();
            int i = a.Add(AgentKind.Frog, 0f, 0f, 0f);
            a.PosX[i] = 2f; // far more than anything walks in one step
            SmoothMotion.Smoothed(a, i, 0.1f, out float x, out _, out _);
            Assert.AreEqual(2f, x);
        }

        [Test]
        public void RemovingAnAgent_KeepsEachOnesOwnHistory()
        {
            var a = new AgentStore();
            a.Add(AgentKind.Insect, 1f, 0f, 1f);
            int last = a.Add(AgentKind.Frog, 3f, 0f, 3f);
            int lastId = a.Id[last];
            a.RemoveAt(0);
            int j = a.IndexOf(lastId);
            Assert.AreEqual(3f, a.PrevX[j]);
            Assert.AreEqual(3f, a.PrevZ[j]);
        }

        [Test]
        public void LoadedTank_IsDrawnWhereItIs()
        {
            var w = World.CreateStarterTank(11, 5, 20);
            SimulationFactory.CreateDefault(w).Advance(2.0);
            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            var a = loaded.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a.PosX[i], a.PrevX[i]);
                Assert.AreEqual(a.PosY[i], a.PrevY[i]);
                Assert.AreEqual(a.PosZ[i], a.PrevZ[i]);
            }
        }

        [Test]
        public void Turning_TakesTheShortWayAndNeverOvershoots()
        {
            Assert.AreEqual(20f, SmoothMotion.TurnBetween(350f, 10f), 1e-4f);
            Assert.AreEqual(-20f, SmoothMotion.TurnBetween(10f, 350f), 1e-4f);
            float h = 350f;
            float last = SmoothMotion.TurnBetween(h, 10f);
            for (int k = 0; k < 120; k++)
            {
                h = SmoothMotion.TurnToward(h, 10f, 1f / 60f, 10f);
                float left = SmoothMotion.TurnBetween(h, 10f);
                Assert.GreaterOrEqual(left, -1e-3f, "overshot the target");
                Assert.LessOrEqual(left, last + 1e-4f, "turned the wrong way");
                last = left;
            }
            Assert.AreEqual(0f, last, 0.01f);
        }

        [Test]
        public void Turning_IsGradual_NotASnap()
        {
            // A frog that turns round does not flip in one frame.
            float h = SmoothMotion.TurnToward(0f, 180f - 1f, 1f / 60f, 10f);
            Assert.Less(h, 30f);
            Assert.Greater(h, 0f);
        }

        [Test]
        public void Heading_MatchesUnityYaw()
        {
            Assert.AreEqual(0f, SmoothMotion.Heading(0f, 1f), 1e-4f);
            Assert.AreEqual(90f, SmoothMotion.Heading(1f, 0f), 1e-4f);
            Assert.AreEqual(-90f, SmoothMotion.Heading(-1f, 0f), 1e-4f);
        }

        [Test]
        public void Hop_CoversMostGroundInTheAir_AndMeetsTheSimulationAtEachEnd()
        {
            Assert.AreEqual(0f, SmoothMotion.HopTravel(0f), 1e-6f);
            Assert.AreEqual(0f, SmoothMotion.HopLead(0f), 1e-6f);
            Assert.AreEqual(0f, SmoothMotion.HopLead(0.99999f), 1e-3f);
            Assert.AreEqual(SmoothMotion.AirTravel, SmoothMotion.HopTravel(FrogMoves.AirShare), 1e-4f);
            float prev = 0f, maxLead = 0f, maxStep = 0f;
            for (int k = 1; k <= 1000; k++)
            {
                float p = k / 1000f;
                float travel = k == 1000 ? 1f : SmoothMotion.HopTravel(p);
                Assert.GreaterOrEqual(travel, prev - 1e-6f, "a hop never goes backwards");
                maxStep = System.Math.Max(maxStep, travel - prev);
                prev = travel;
                maxLead = System.Math.Max(maxLead, System.Math.Abs(SmoothMotion.HopLead(p)));
            }
            // Drawn at most a fifth of a hop away from where the simulation has it, and never jumping.
            Assert.LessOrEqual(maxLead, 0.2f + 1e-4f);
            Assert.Less(maxStep, 0.01f);
            // Faster than the simulation in the air, slower while landing.
            Assert.Greater(SmoothMotion.HopTravel(0.3f), 0.3f);
        }

        [Test]
        public void Ease_ApproachesTheTarget()
        {
            float v = 1f;
            for (int k = 0; k < 60; k++) v = SmoothMotion.Ease(v, 0f, 1f / 60f, 8f);
            Assert.Less(v, 0.01f);
            Assert.GreaterOrEqual(v, 0f);
        }
    }
}
