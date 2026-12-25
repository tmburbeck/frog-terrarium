using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The dart frogs, mossy frogs and horned frogs: what is special about each, and hybrids of ids above 7.</summary>
    public class NewSpeciesTests
    {
        private const byte YellowBanded = 6, BlueDart = 7, Mossy = 8, PiedWarty = 9, Ornate = 10, Cranwells = 11;

        private static World Tank(float temperature, float humidity)
        {
            var w = new World(11);
            w.Environment.AmbientTemperature = temperature;
            w.Environment.AmbientHumidity = humidity;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            for (int k = (int)Math.Round(seconds * 30f); k > 0; k--) loop.Advance(1.0 / 30.0);
        }

        [Test]
        public void EverySpecies_IsFilledIn_AndHasOneRelative()
        {
            var names = new HashSet<string>();
            Assert.LessOrEqual(SpeciesCatalog.Frogs.Length, 16, "FrogFor keeps four bits for a species");
            for (int k = 0; k < SpeciesCatalog.Frogs.Length; k++)
            {
                var sp = SpeciesCatalog.Frogs[k];
                Assert.AreEqual(k, sp.Id, sp.Name);
                Assert.IsTrue(names.Add(sp.Name) && names.Add(sp.LatinName) && names.Add(sp.ShortName), sp.Name + " has names of its own");
                Assert.Less(sp.MinTemperature, sp.MaxTemperature, sp.Name);
                Assert.Less(sp.MinHumidity, sp.MaxHumidity, sp.Name);
                Assert.LessOrEqual(sp.ClutchMin, sp.ClutchMax, sp.Name);
                Assert.Less(sp.MinLifespan, sp.MaxLifespan, sp.Name);
                int relatives = 0;
                foreach (var other in SpeciesCatalog.Frogs) if (other != sp && other.Genus == sp.Genus) relatives++;
                Assert.AreEqual(1, relatives, sp.Name + " has one relative to make hybrids with");
            }
        }

        [Test]
        public void EveryHybridPair_HasItsOwnBit_AndOldBitsStayPut()
        {
            Assert.AreEqual(0 * 8 + 3, Lineage.HybridBit(3, 0));
            Assert.AreEqual(1 * 8 + 4, Lineage.HybridBit(1, 4));
            Assert.AreEqual(2 * 8 + 5, Lineage.HybridBit(5, 2));
            var seen = new HashSet<int>();
            for (byte x = 0; x < SpeciesCatalog.Frogs.Length; x++)
                for (byte y = (byte)(x + 1); y < SpeciesCatalog.Frogs.Length; y++)
                {
                    if (!SpeciesCatalog.CanInterbreed(x, y)) continue;
                    int bit = Lineage.HybridBit(x, y);
                    Assert.That(bit, Is.InRange(0, 63));
                    Assert.IsTrue(seen.Add(bit), "no two pairs share a bit");
                    Lineage.HybridOfBit(bit, out byte lo, out byte hi);
                    Assert.AreEqual(x, lo);
                    Assert.AreEqual(y, hi);
                }
        }

        [Test]
        public void AHornedHybrid_IsBetweenItsParents()
        {
            var g = Genome.Default;
            g.HybridSpecies = Cranwells;
            g.HybridShare = 0.5f;
            var mix = SpeciesCatalog.FrogFor(Ornate, g);
            var a = SpeciesCatalog.FrogOf(Ornate);
            var b = SpeciesCatalog.FrogOf(Cranwells);
            Assert.AreEqual(0.5f * (a.Horns + b.Horns), mix.Horns, 1e-4f);
            Assert.AreEqual(0.5f * (a.Girth + b.Girth), mix.Girth, 1e-4f);
            Assert.IsTrue(mix.Ambush);
            Assert.AreEqual(Defence.PuffUp, mix.Defence);
        }

        [Test]
        public void MoneyMode_NeedsResearch_ForEachNewSpecies()
        {
            var eco = new World(1).Economy;
            for (byte s = YellowBanded; s <= Cranwells; s++) Assert.IsTrue(eco.SpeciesUnlocked(s), "the sandbox has them all");
            eco.Enabled = true;
            for (byte s = YellowBanded; s <= Cranwells; s++) Assert.IsFalse(eco.SpeciesUnlocked(s), SpeciesCatalog.FrogOf(s).Name);
            foreach (var r in Economy.AllResearch) Assert.AreSame(r, Economy.InfoOf(r.Id), r.Name + " is in its place in the list");
            eco.Researched = 1u << (int)Research.DartFrogs;
            Assert.IsTrue(eco.SpeciesUnlocked(YellowBanded) && eco.SpeciesUnlocked(BlueDart));
            Assert.IsFalse(eco.SpeciesUnlocked(Mossy) || eco.SpeciesUnlocked(Ornate));
            eco.Researched = (1u << (int)Research.TreeFrogs) | (1u << (int)Research.Toads);
            Assert.IsTrue(eco.SpeciesUnlocked(Mossy) && eco.SpeciesUnlocked(PiedWarty) && eco.SpeciesUnlocked(Ornate) && eco.SpeciesUnlocked(Cranwells));
        }

        [Test]
        public void MossyFrog_PlaysDead_ForLongerThanOthersFreeze()
        {
            var w = Tank(20f, 80f);
            int mossy = w.Agents.Id[w.AddFrog(0f, 0f, Mossy, Sex.Female)];
            int plain = w.Agents.Id[w.AddFrog(5f, 0f, 1, Sex.Female)];
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 0.5f);
            w.Touch(mossy, 1f);
            w.Touch(plain, 1f);
            Run(loop, 0.3f);
            var a = w.Agents;
            Assert.IsTrue(Alarm.Showing(a, a.IndexOf(mossy), Defence.PlayDead));
            Assert.Greater(a.Alarm[a.IndexOf(plain)], 0f, "the other one froze too");
            Run(loop, 3.8f);
            Assert.LessOrEqual(a.Alarm[a.IndexOf(plain)], 0f, "it has got over it");
            Assert.IsTrue(Alarm.Showing(a, a.IndexOf(mossy), Defence.PlayDead), "still playing dead");
            Run(loop, 8f);
            Assert.IsFalse(Alarm.Showing(a, a.IndexOf(mossy), Defence.PlayDead), "but not for ever");
        }

        [Test]
        public void HornedFrog_StandsItsGround()
        {
            var w = Tank(26f, 70f);
            var hide = w.Parts.Place(new PlacedPart { Kind = PartKind.Hide, X = 1.5f, Scale = 1f }, w.Terrain, out string why);
            Assert.IsNotNull(hide, "somewhere it could have hidden: " + why);
            int id = w.Agents.Id[w.AddFrog(0f, 0f, Ornate, Sex.Female)];
            var loop = SimulationFactory.CreateDefault(w);
            Run(loop, 0.5f);
            w.Touch(id, 1f);
            Run(loop, 0.3f);
            var a = w.Agents;
            Assert.IsTrue(Alarm.Showing(a, a.IndexOf(id), Defence.PuffUp));
            float x = a.PosX[a.IndexOf(id)], z = a.PosZ[a.IndexOf(id)];
            Run(loop, 7f);
            Assert.AreEqual(x, a.PosX[a.IndexOf(id)], 0.01f, "it stays put");
            Assert.AreEqual(z, a.PosZ[a.IndexOf(id)], 0.01f, "it stays put");
        }

        [Test]
        public void DartFrogs_AreHardToScare()
        {
            var w = Tank(25f, 80f);
            int dart = w.AddFrog(0f, 0f, BlueDart, Sex.Female), tree = w.AddFrog(1f, 0f, 1, Sex.Female);
            w.Agents.Genes[dart].Boldness = w.Agents.Genes[tree].Boldness = 0.5f;
            Assert.AreEqual(0.5f * Alarm.Effect(w.Agents, tree, 1f, 0f, 1.5f), Alarm.Effect(w.Agents, dart, 1f, 0f, 1.5f), 1e-4f);
        }

        [Test]
        public void HornedFrog_WaitsForItsDinner_UntilItIsVeryHungry()
        {
            var horned = SpeciesCatalog.FrogOf(Ornate);
            Assert.IsTrue(BrainSystem.Waiting(horned, 0.4f, 1f));
            Assert.IsFalse(BrainSystem.Waiting(horned, 0.7f, 1f), "too hungry to wait");
            Assert.IsFalse(BrainSystem.Waiting(horned, 0.4f, 3f), "too far off to walk past");
            Assert.IsFalse(BrainSystem.Waiting(SpeciesCatalog.FrogOf(1), 0.4f, 1f), "tree frogs stalk");
        }

        /// <summary>Each new species, on its own with crickets about, feeds itself and stays well for ten minutes.</summary>
        [Test]
        public void EachNewSpecies_LooksAfterItself([Values(6, 7, 8, 9, 10, 11)] int species)
        {
            var sp = SpeciesCatalog.FrogOf((byte)species);
            var w = Tank(0.5f * (sp.MinTemperature + sp.MaxTemperature), 0.5f * (sp.MinHumidity + sp.MaxHumidity));
            TerrainBrush.Apply(w.Terrain, BrushMode.Lower, 5f, 0f, 2.5f, 1f, 1f);
            var ids = new[]
            {
                w.Agents.Id[w.AddFrog(-2f, 1f, (byte)species, Sex.Female)],
                w.Agents.Id[w.AddFrog(0f, -2f, (byte)species, Sex.Female)],
            };
            foreach (int id in ids) w.Agents.Hunger[w.Agents.IndexOf(id)] = 0.4f;
            var rng = w.Random.Get("test");
            var loop = SimulationFactory.CreateDefault(w);
            for (int minute = 0; minute < 10; minute++)
            {
                for (int k = w.Agents.CountOf(AgentKind.Insect); k < 25; k++)
                {
                    w.FindDryGround(rng, -9f, 9f, -5f, 5f, out float x, out float z);
                    w.AddInsect(x, z, rng);
                }
                Run(loop, 60f);
            }
            foreach (int id in ids)
            {
                int i = w.Agents.IndexOf(id);
                Assert.GreaterOrEqual(i, 0, sp.Name + " is still in the tank");
                Assert.Less(w.Agents.Hunger[i], 0.85f, sp.Name + " finds food");
                Assert.Less(w.Agents.Thirst[i], 0.85f, sp.Name + " finds water");
                Assert.Less(w.Agents.Stress[i], 0.5f, sp.Name + " is calm");
            }
        }
    }
}
