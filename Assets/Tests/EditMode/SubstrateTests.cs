using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 8: the ground gives under frogs, the Dig and Pack brushes (see Substrate).</summary>
    public class SubstrateTests
    {
        private static World Tank(ulong seed = 1)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = 25f;
            w.Environment.AmbientHumidity = 65f;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static void Live(World w, float seconds, ref float fade, ref byte[] pressed)
        {
            for (int s = 0; s < (int)seconds; s++) Substrate.Step(w, 1f, ref fade, ref pressed);
        }

        private static int DentUnder(World w, int frog) => w.Terrain.Dent[Substrate.NearestPoint(w.Terrain, w.Agents.PosX[frog], w.Agents.PosZ[frog])];

        private static void Paint(World w, GroundLayer layer)
        {
            for (int i = 0; i < w.Terrain.Layer.Length; i++) w.Terrain.Layer[i] = layer;
        }

        [Test]
        public void SittingFrog_PressesAHollow_ThatSpringsBackOnceItLeaves()
        {
            // QA case LT-09: frogs leave small dents.
            var w = Tank();
            int frog = w.AddFrog(0f, 0f);
            int p = Substrate.NearestPoint(w.Terrain, 0f, 0f);
            float before = w.Terrain.Height[p];
            float fade = 0f; byte[] pressed = null;
            Live(w, 30f, ref fade, ref pressed);
            int dent = DentUnder(w, frog);
            Assert.GreaterOrEqual(dent, 8, "a grown frog sitting still presses about a centimetre");
            Assert.LessOrEqual(dent, Substrate.SitDent + 2);
            Assert.AreEqual(before - dent * Substrate.Mm, w.Terrain.Height[p], 1e-5f, "the dent is taken off the height");
            w.Agents.PosX[frog] = 2f; // it hops away
            Live(w, Substrate.FadeSeconds * (dent + 3), ref fade, ref pressed);
            Assert.AreEqual(0, w.Terrain.Dent[p]);
            Assert.AreEqual(before, w.Terrain.Height[p], 1e-5f, "the ground springs back");
        }

        [Test]
        public void Rock_TakesNoPrint_SandTakesTheDeepest()
        {
            int Sat(GroundLayer layer)
            {
                var w = Tank();
                Paint(w, layer);
                int frog = w.AddFrog(0f, 0f);
                float fade = 0f; byte[] pressed = null;
                Live(w, 30f, ref fade, ref pressed);
                return DentUnder(w, frog);
            }
            Assert.AreEqual(0, Sat(GroundLayer.Rock));
            Assert.Greater(Sat(GroundLayer.Sand), Sat(GroundLayer.Soil));
            Assert.Greater(Sat(GroundLayer.Soil), Sat(GroundLayer.Moss));
        }

        [Test]
        public void FrogRidingAPiece_LeavesNoPrint()
        {
            var w = Tank();
            int frog = w.AddFrog(0f, 0f);
            w.Agents.RidePart[frog] = 99; // on a slide
            float fade = 0f; byte[] pressed = null;
            Live(w, 20f, ref fade, ref pressed);
            Assert.AreEqual(0, DentUnder(w, frog));
            Substrate.Deepest(w.Terrain, out int dented);
            Assert.AreEqual(0, dented);
        }

        [Test]
        public void ClawedFrog_DigsABurrow_WhenItStaysPut()
        {
            // QA case LT-10: burrowing frogs dig burrows.
            var w = Tank();
            int frog = w.AddFrog(0f, 0f);
            var g = w.Agents.Genes[frog];
            g.Alleles = 1u << (2 * (int)Mutation.Claws);
            w.Agents.Genes[frog] = g;
            w.Agents.Goal[frog] = Goal.Sleep;
            w.Agents.GoalTime[frog] = Substrate.BurrowAfter + 1f;
            int plain = w.AddFrog(1.5f, 0f);
            w.Agents.Goal[plain] = Goal.Sleep;
            w.Agents.GoalTime[plain] = Substrate.BurrowAfter + 1f;
            float fade = 0f; byte[] pressed = null;
            Live(w, 40f, ref fade, ref pressed);
            Assert.Greater(DentUnder(w, frog), 30, "a clawed frog digs itself well in");
            Assert.LessOrEqual(DentUnder(w, plain), Substrate.SitDent + 2, "a frog without claws only presses a hollow");
        }

        [Test]
        public void WalkingFrogs_PackAPath_ThatTakesNoMorePrints()
        {
            var w = Tank();
            int frog = w.AddFrog(0f, 0f);
            w.Agents.VelX[frog] = 0.3f; // walking
            float fade = 0f; byte[] pressed = null;
            int p = Substrate.NearestPoint(w.Terrain, 0f, 0f);
            Live(w, 100f, ref fade, ref pressed);
            Assert.Greater(w.Terrain.Firm[p], 200, "a much-walked spot packs hard");
            // A frog that now sits there hardly dents it.
            w.Agents.VelX[frog] = 0f;
            int before = w.Terrain.Dent[p];
            Live(w, 20f, ref fade, ref pressed);
            Assert.LessOrEqual(w.Terrain.Dent[p] - before, 2);
        }

        [Test]
        public void DigBrush_LeavesAHoleWithAHeapedRim_AndTurnsMossToSoil()
        {
            var t = new TerrainGrid(3f, 3f);
            for (int i = 0; i < t.Layer.Length; i++) t.Layer[i] = GroundLayer.Moss;
            float flat = t.Height[0];
            int v0 = t.Version;
            for (int k = 0; k < 10; k++) Assert.IsTrue(TerrainBrush.Apply(t, BrushMode.Dig, 0f, 0f, 0.6f, 1f, 0.05f));
            Assert.Less(t.HeightAt(0f, 0f), flat - 0.3f, "a hole in the middle");
            Assert.Greater(t.HeightAt(0.75f, 0f), flat + 0.01f, "earth heaped just past the edge");
            Assert.AreEqual(flat, t.HeightAt(2f, 2f), 1e-6f, "nothing changes further out");
            Assert.AreEqual(GroundLayer.Soil, t.LayerAt(0f, 0f), "dug moss is soil");
            Assert.AreEqual(GroundLayer.Moss, t.LayerAt(2f, 2f));
            Assert.Greater(t.Version, v0);
        }

        [Test]
        public void PackBrush_FirmsTheGround_AndClearsPrints()
        {
            var w = Tank();
            var t = w.Terrain;
            int p = Substrate.NearestPoint(t, 0f, 0f);
            Substrate.SetDent(t, p, 10);
            for (int k = 0; k < 10; k++) TerrainBrush.Apply(t, BrushMode.Pack, 0f, 0f, 0.5f, 6f, 0.05f);
            Assert.AreEqual(255, t.Firm[p]);
            Assert.AreEqual(0, t.Dent[p]);
            int frog = w.AddFrog(0f, 0f);
            float fade = 0f; byte[] pressed = null;
            Live(w, 30f, ref fade, ref pressed);
            Assert.AreEqual(0, DentUnder(w, frog), "packed ground takes no print");
        }

        [Test]
        public void FrogsInTheFullSimulation_LeavePrints()
        {
            var w = Tank();
            for (int k = 0; k < 4; k++) w.AddFrog(-1f + 0.7f * k, 0.3f * k);
            var loop = SimulationFactory.CreateDefault(w);
            for (int f = 0; f < 30 * 60; f++) loop.Advance(1.0 / 30.0);
            Substrate.Deepest(w.Terrain, out int dented);
            Assert.Greater(dented, 3, "frogs pottering about for a minute leave a few prints");
        }

        [Test]
        public void FrozenSamples_V61HasNoDents_V62HasItsBurrow()
        {
            var old = SaveSystem.FromBytes(System.Convert.FromBase64String(SaveCompatibilityTests.Version61Sample));
            Substrate.Deepest(old.Terrain, out int none);
            Assert.AreEqual(0, none);
            var w = SaveSystem.FromBytes(System.Convert.FromBase64String(SaveCompatibilityTests.Version62Sample));
            Assert.AreEqual(40, Substrate.Deepest(w.Terrain, out int dented));
            Assert.AreEqual(2, dented);
            Assert.AreEqual(230, w.Terrain.Firm[Substrate.NearestPoint(w.Terrain, -1f, 0.5f)]);
        }

        [Test]
        public void Dents_AndPacking_SurviveSaveAndLoad()
        {
            var w = Tank();
            var t = w.Terrain;
            int p = Substrate.NearestPoint(t, 0.5f, 0.5f), q = Substrate.NearestPoint(t, -1f, 1f);
            Substrate.SetDent(t, p, 33);
            t.Firm[q] = 140;
            float h = t.Height[p];
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(33, back.Terrain.Dent[p]);
            Assert.AreEqual(140, back.Terrain.Firm[q]);
            Assert.AreEqual(h, back.Terrain.Height[p], 1e-6f);
            var plain = SaveSystem.FromBytes(SaveSystem.ToBytes(Tank()));
            Substrate.Deepest(plain.Terrain, out int dented);
            Assert.AreEqual(0, dented);
        }
    }
}
