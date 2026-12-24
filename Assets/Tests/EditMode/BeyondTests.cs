using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Alternative reality, stage 7: letting go of machines, bodies and data, and beginning again.</summary>
    public class BeyondTests
    {
        /// <summary>A tank in the last stage with three frog-built machines, its card read.</summary>
        internal static World Last()
        {
            var w = LateTank.At(6);
            w.Language.Step(w, 1f);
            for (int k = 0; k < TechState.Inventions; k++) w.Tech.Invented |= (ushort)(1 << k);
            Build(w, PartKind.FrogToolStone, -3f);
            Build(w, PartKind.DreamStone, 0f);
            Build(w, PartKind.FrogToolStone, 3f);
            w.Awakening.Queue(AwakeningCard.Epilogue);
            w.Awakening.Dismiss();
            w.Beyond.Quiet = 1f;
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(7, w.Awakening.Stage);
            return w;
        }

        private static void Build(World w, PartKind kind, float x)
        {
            for (float z = -3f; z <= 3f; z += 0.5f)
            {
                var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z }, w.Terrain, out _);
                if (p == null) continue;
                w.Tech.Built.Add(new FrogBuilding { PartId = p.Id, Faction = w.Factions.Known[0].Id });
                return;
            }
            Assert.Fail("no room for a " + kind);
        }

        /// <summary>Steps the stage until it gets to <paramref name="to"/>, reading every card. Returns the seconds it took.</summary>
        internal static int Until(World w, LettingGo to)
        {
            for (int s = 0; s < 2000; s++)
            {
                if (w.Beyond.Now == to) return s;
                w.Beyond.Step(w, 1f);
            }
            Assert.Fail("never got to " + to);
            return -1;
        }

        [Test]
        public void TheLastStage_WaitsForTheEpilogue_AndAQuietMoment()
        {
            var w = LateTank.At(6);
            for (int k = 0; k < 300; k++) w.Awakening.Step(w, 1f);
            Assert.AreEqual(6, w.Awakening.Stage, "not before the far future's last card");
            w.Awakening.Dismiss();
            w.Awakening.Queue(AwakeningCard.Epilogue);
            for (int k = 0; k < 300; k++) w.Awakening.Step(w, 1f);
            Assert.AreEqual(6, w.Awakening.Stage, "not while the card is still up");
            w.Awakening.Dismiss();
            for (int k = 0; k < (int)BeyondState.QuietSeconds - 1; k++) w.Awakening.Step(w, 1f);
            Assert.AreEqual(6, w.Awakening.Stage);
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(7, w.Awakening.Stage);
            Assert.AreEqual(AwakeningCard.MachinesGo, w.Awakening.PendingCard.Id);
        }

        [Test]
        public void TheEarlierStages_AreOver()
        {
            var w = LateTank.At(6);
            w.Factions.Bond(1, 2).Feud = true;
            w.Future.Offers.Add(Vision.Calm);
            w.Awakening.Stage = 7;
            w.Beyond.Begin(w);
            Assert.IsFalse(CultureState.Active(w) || FactionState.Active(w) || LanguageState.Active(w) || TechState.Active(w) || FutureState.Active(w));
            Assert.IsFalse(w.Factions.Bonds.Exists(b => b.Feud));
            Assert.AreEqual(0, w.Future.Offers.Count);
            LateTank.Play(w, 5);
            Assert.IsNull(w.Culture.Job);
            Assert.IsNull(w.Tech.Project);
            Assert.AreEqual(0, w.Language.Speaking.Count);
        }

        [Test]
        public void MachinesGoFirst_ThenBodies_ThenData()
        {
            var w = Last();
            int first = w.Awakening.FirstFrog = w.Agents.Id[3];
            int parts = w.Parts.Count;
            Until(w, LettingGo.Bodies);
            Assert.AreEqual(parts - 3, w.Parts.Count);
            Assert.AreEqual(0, BeyondState.MachinesLeft(w));
            Assert.AreEqual(3, w.Beyond.Machines);
            Assert.AreEqual(0, w.Beyond.Light.Count);
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.BodiesGo));

            while (w.Beyond.Light.Count < 15) w.Beyond.Step(w, 1f);
            Assert.IsFalse(w.Beyond.IsLight(first), "the first frog to wake goes last");
            Until(w, LettingGo.Data);
            Assert.IsTrue(w.Beyond.IsLight(first));
            Assert.AreEqual(16, w.Beyond.Light.Count);
            Assert.AreEqual("Mossy", w.Beyond.Blur("Mossy"));

            Until(w, LettingGo.Nothing);
            Assert.IsTrue(w.Beyond.Free);
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.Free));
            string blurred = w.Beyond.Blur("Mossy, 12 min");
            foreach (char c in blurred) Assert.IsFalse(char.IsLetterOrDigit(c), blurred);
        }

        [Test]
        public void AllOfIt_TakesAboutTenMinutes_AndCanBeHeldOrHurried()
        {
            var w = Last();
            Assert.That(Until(w, LettingGo.Nothing), Is.InRange(240, 900));

            w = Last();
            w.Beyond.Hold = true;
            for (int k = 0; k < 500; k++) w.Beyond.Step(w, 1f);
            Assert.AreEqual(0, w.Beyond.Machines, "they wait when asked to");
            w.Beyond.GoOn();
            w.Beyond.Step(w, 1f);
            Assert.AreEqual(1, w.Beyond.Machines);
        }

        [Test]
        public void FrogsOfLight_NeedNothing_NeverAge_AndHaveNoYoung()
        {
            var w = Last();
            Until(w, LettingGo.Data);
            var a = w.Agents;
            var age = new float[a.Count];
            for (int i = 0; i < a.Count; i++) { a.Age[i] = a.Lifespan[i] - 1f; age[i] = a.Age[i]; }
            for (int k = 0; k < 60; k++) w.AddInsect(k * 0.1f - 3f, 2f, w.Random.Get("test"));
            var sim = SimulationFactory.CreateDefault(w);
            for (int k = 0; k < 480; k++) sim.Advance(0.25);
            Assert.AreEqual(16, BeyondState.LandFrogs(w));
            Assert.AreEqual(16, w.Beyond.Light.Count);
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                Assert.AreEqual(0f, a.Hunger[i] + a.Thirst[i] + a.Stress[i]);
                Assert.AreEqual(age[i], a.Age[i]);
                Assert.AreEqual(Goal.Wander, a.Goal[i]);
                Assert.AreEqual(0, a.MateId[i]);
            }
        }

        [Test]
        public void ANewFrog_JoinsThemInTheEnd()
        {
            var w = Last();
            Until(w, LettingGo.Nothing);
            int id = w.Agents.Id[w.AddFrog(0f, 1f, 2, Sex.Male)];
            for (int k = 0; k < 20; k++) w.Beyond.Step(w, 1f);
            Assert.IsTrue(w.Beyond.IsLight(id));
            w.Agents.RemoveAt(w.Agents.IndexOf(id));
            w.Beyond.Step(w, 1f);
            Assert.IsFalse(w.Beyond.IsLight(id));
        }

        [Test]
        public void TheirEnergy_PaysForThePower()
        {
            var w = Last();
            Assert.AreEqual(1f, w.Beyond.PowerShare(w));
            Until(w, LettingGo.Bodies);
            while (w.Beyond.Light.Count < 8) w.Beyond.Step(w, 1f);
            Assert.AreEqual(0.5f, w.Beyond.PowerShare(w));
            Until(w, LettingGo.Nothing);
            Assert.AreEqual(0f, w.Beyond.PowerShare(w));
        }

        [Test]
        public void TheyAnswer_NeverTheSameTwiceRunning()
        {
            var w = Last();
            Assert.AreEqual("", w.Beyond.Ask(w), "nobody is light yet");
            Until(w, LettingGo.Data);
            string last = "";
            for (int k = 0; k < 40; k++)
            {
                string now = w.Beyond.Ask(w);
                Assert.AreNotEqual(last, now);
                last = now;
            }
        }

        [Test]
        public void TheConstellation_JoinsEveryOrb()
        {
            var links = new List<KeyValuePair<int, int>>();
            var x = new List<float>();
            var z = new List<float>();
            Constellation.Links(x, z, links);
            Assert.AreEqual(0, links.Count);
            var rng = new SeededRandom(5);
            // Three clumps far apart, so nearest neighbours alone would leave them separate.
            for (int k = 0; k < 40; k++) { x.Add(rng.Range(0f, 1f) + 20f * (k % 3)); z.Add(rng.Range(0f, 1f)); }
            Constellation.Links(x, z, links);
            Assert.That(links.Count, Is.InRange(39, 40 * 3));
            var group = new int[40];
            for (int k = 0; k < 40; k++) group[k] = k;
            var seen = new HashSet<KeyValuePair<int, int>>();
            foreach (var l in links)
            {
                Assert.Less(l.Key, l.Value);
                Assert.IsTrue(seen.Add(l), "each beam once");
                int from = group[l.Key], to = group[l.Value];
                for (int k = 0; k < 40; k++) if (group[k] == from) group[k] = to;
            }
            foreach (int g in group) Assert.AreEqual(group[0], g, "one can be reached from any other");
            Constellation.Links(new[] { 1f, 1f }, new[] { 2f, 2f }, links);
            Assert.AreEqual(1, links.Count, "also in the same spot");
        }

        [Test]
        public void EndAwakening_LeavesAnOrdinaryTank()
        {
            var w = Last();
            Until(w, LettingGo.Nothing);
            Build(w, PartKind.FrogToolStone, 0f);
            w.Agents.MateGenes[0] = w.Agents.Genes[1];
            int frogs = w.FrogCount();
            w.EndAwakening();
            Assert.IsFalse(w.Awakening.On);
            Assert.AreEqual(frogs, w.FrogCount());
            Assert.AreEqual(0, BeyondState.MachinesLeft(w));
            for (int i = 0; i < w.Agents.Count; i++) Assert.AreEqual(0, Mutations.Copies(w.Agents.Genes[i].Alleles, Mutation.Spark) + Mutations.Copies(w.Agents.MateGenes[i].Alleles, Mutation.Spark));
            Assert.IsTrue(w.Beyond.Blank && w.Culture.Blank && w.Factions.Blank && w.Language.Blank && w.Tech.Blank && w.Future.Blank);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w)); // a Spark left over would be refused
            LateTank.Play(back, 30);
            AwakeningState.Start(back); // and it can all start again
            Assert.AreEqual(0, back.Awakening.Stage);
        }

        [Test]
        public void SaveAndLoad_KeepsTheLastStage()
        {
            var w = Last();
            w.Awakening.KeptAs = 0xF406UL;
            Until(w, LettingGo.Bodies);
            for (int k = 0; k < 60; k++) w.Beyond.Step(w, 1f);
            w.Beyond.Hold = true;
            byte[] data = SaveSystem.ToBytes(w);
            var back = SaveSystem.FromBytes(data);
            Assert.AreEqual(LettingGo.Bodies, back.Beyond.Now);
            CollectionAssert.AreEqual(w.Beyond.Light, back.Beyond.Light);
            Assert.AreEqual(3, back.Beyond.Machines);
            Assert.IsTrue(back.Beyond.Hold);
            Assert.AreEqual(0xF406UL, back.Awakening.KeptAs);
            CollectionAssert.AreEqual(data, SaveSystem.ToBytes(back));
        }
    }
}
