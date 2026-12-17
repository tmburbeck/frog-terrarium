using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 5: colour-morph and pattern genes, and breeding odds (see Morphs).</summary>
    public class MorphsTests
    {
        private const byte Whites = 0;

        private static Genome With(params (Morph morph, int copies)[] genes)
        {
            var g = Genome.Default;
            foreach (var (morph, copies) in genes) g.Morphs = Morphs.WithCopies(g.Morphs, morph, copies);
            return g;
        }

        [Test]
        public void Dominance_DecidesWhatShows()
        {
            Assert.AreEqual(1f, Morphs.Strength(With((Morph.Golden, 1)).Morphs, Morph.Golden));
            Assert.AreEqual(0f, Morphs.Strength(With((Morph.Powder, 1)).Morphs, Morph.Powder));
            Assert.AreEqual(1f, Morphs.Strength(With((Morph.Powder, 2)).Morphs, Morph.Powder));
            Assert.AreEqual(0.5f, Morphs.Strength(With((Morph.Banded, 1)).Morphs, Morph.Banded));
            Assert.AreEqual(1f, Morphs.Strength(With((Morph.Banded, 2)).Morphs, Morph.Banded));
            Assert.AreEqual("Banded (faint); carries Powder hidden", Morphs.Describe(With((Morph.Powder, 1), (Morph.Banded, 1)).Morphs));
        }

        [Test]
        public void TwoHiddenCarriers_GiveAboutAQuarterShowing()
        {
            var parent = With((Morph.Red, 1));
            var rng = new SeededRandom(11);
            int shows = 0, carry = 0;
            const int n = 4000;
            for (int k = 0; k < n; k++)
            {
                ushort child = Morphs.Inherit(parent.Morphs, parent.Morphs, rng);
                int c = Morphs.Copies(child, Morph.Red);
                if (c == 2) shows++;
                else if (c == 1) carry++;
            }
            Assert.AreEqual(0.25f, shows / (float)n, 0.03f);
            Assert.AreEqual(0.5f, carry / (float)n, 0.03f);
        }

        [Test]
        public void BreedingOdds_AreExact()
        {
            var mum = With((Morph.Red, 1), (Morph.Golden, 1));
            var dad = With((Morph.Red, 1), (Morph.Banded, 2));
            Assert.AreEqual(0.25f, BreedingOdds.ShowsMorph(mum, dad, Morph.Red, out _, out float hidden), 1e-6f);
            Assert.AreEqual(0.5f, hidden, 1e-6f);
            Assert.AreEqual(0.5f, BreedingOdds.ShowsMorph(mum, dad, Morph.Golden, out _, out _), 1e-6f);
            // Banded x plain: every child gets exactly one copy, so all show it faintly.
            Assert.AreEqual(0f, BreedingOdds.ShowsMorph(mum, dad, Morph.Banded, out float faint, out _), 1e-6f);
            Assert.AreEqual(1f, faint, 1e-6f);

            var lines = BreedingOdds.Lines(mum, dad);
            CollectionAssert.Contains(lines, "Red: 25% show it, 50% carry it hidden");
            CollectionAssert.Contains(lines, "Golden: 50% show it");
            CollectionAssert.Contains(lines, "Banded: 0% bold, 100% faint");
        }

        [Test]
        public void BreedingOdds_CoverMutationsToo()
        {
            var mum = Genome.Default;
            mum.Alleles = Mutations.WithCopies(0u, Mutation.Albino, 1);
            var dad = mum;
            Assert.AreEqual(0.25f, BreedingOdds.ShowsMutation(mum, dad, Mutation.Albino, out float hidden), 1e-6f);
            Assert.AreEqual(0.5f, hidden, 1e-6f);
            CollectionAssert.Contains(BreedingOdds.Lines(mum, dad), "Albino: 25% show it, 50% carry it hidden");
            Assert.IsEmpty(BreedingOdds.Lines(Genome.Default, Genome.Default));
        }

        [Test]
        public void Eggs_GetTheirParentsMorphsAndPatternGenes()
        {
            var w = new World(5);
            var mum = With((Morph.Powder, 2));
            mum.SpotGene = 0.8f;
            var dad = With((Morph.Powder, 2));
            dad.SpotGene = 0.6f;
            for (int k = 0; k < 20; k++)
            {
                int e = w.AddEgg(6f, 0f, Whites, Sex.Female, mum, dad);
                var g = w.Agents.Genes[e];
                Assert.AreEqual(2, Morphs.Copies(g.Morphs, Morph.Powder));
                Assert.That(g.SpotGene, Is.InRange(0.5f, 0.9f));
            }
        }

        [Test]
        public void MorphGenes_DoNotChangeTheOlderGenetics()
        {
            // The same seed gives the same sizes, colours and mutations as before morph genes existed,
            // because morphs draw from their own random stream.
            var w1 = new World(9);
            var w2 = new World(9);
            int f1 = w1.AddFrog(0f, 0f, Whites, Sex.Female);
            w2.Random.Get(World.MorphStream).NextFloat(); // disturb only the morph stream
            int f2 = w2.AddFrog(0f, 0f, Whites, Sex.Female);
            Assert.AreEqual(w1.Agents.Genes[f1].Size, w2.Agents.Genes[f2].Size);
            Assert.AreEqual(w1.Agents.Genes[f1].Hue, w2.Agents.Genes[f2].Hue);
            Assert.AreEqual(w1.Agents.Lifespan[f1], w2.Agents.Lifespan[f2]);
        }

        [Test]
        public void WildFrogs_SometimesCarryMorphs()
        {
            var w = new World(3);
            int carriers = 0;
            for (int k = 0; k < 200; k++)
            {
                int f = w.AddFrog(0f, 0f, Whites, k % 2 == 0 ? Sex.Female : Sex.Male);
                if (w.Agents.Genes[f].Morphs != 0) carriers++;
                Assert.That(w.Agents.Genes[f].SpotGene, Is.InRange(-0.35f, 0.35f));
            }
            Assert.That(carriers, Is.InRange(40, 120)); // about 1 - 0.92^5 = 34% carry at least one
        }

        [Test]
        public void Skin_ShowsMorphsAndPatternGenes()
        {
            var sp = SpeciesCatalog.FrogOf(Whites);
            var plain = FrogSkin.For(sp, Genome.Default, 1, false);
            var red = FrogSkin.For(sp, With((Morph.Red, 2)), 1, false);
            Assert.Greater(red.Back.R - red.Back.G, plain.Back.R - plain.Back.G + 0.3f);
            var golden = FrogSkin.For(sp, With((Morph.Golden, 1)), 1, false);
            Assert.Greater(golden.Mark.R, 0.85f);
            var bare = FrogSkin.For(sp, With((Morph.Patternless, 2)), 1, false);
            Assert.AreEqual(0f, bare.Spots);
            Assert.AreEqual(0f, bare.Blotches);
            var bigSpots = Genome.Default;
            bigSpots.SpotSizeGene = 0.9f;
            Assert.AreEqual(0.9f, FrogSkin.For(sp, bigSpots, 1, false).SpotSize, 1e-6f);
            // An albino stays pale whatever morph it carries.
            var albinoRed = With((Morph.Red, 2));
            albinoRed.Alleles = Mutations.WithCopies(0u, Mutation.Albino, 2);
            Assert.Greater(FrogSkin.For(sp, albinoRed, 1, false).Back.G, 0.8f);
        }

        [Test]
        public void MorphGenes_SurviveSaveAndLoad()
        {
            var w = new World(4);
            int f = w.AddFrog(0f, 0f, Whites, Sex.Female);
            var g = w.Agents.Genes[f];
            g.Morphs = With((Morph.Banded, 2), (Morph.Powder, 1)).Morphs;
            g.BandGene = 0.7f;
            w.Agents.Genes[f] = g;
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            int b = back.Agents.IndexOf(w.Agents.Id[f]);
            Assert.AreEqual(g.Morphs, back.Agents.Genes[b].Morphs);
            Assert.AreEqual(0.7f, back.Agents.Genes[b].BandGene);
            Assert.AreEqual(g.SpotGene, back.Agents.Genes[b].SpotGene);
        }
    }
}
