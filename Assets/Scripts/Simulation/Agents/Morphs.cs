using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Phase 8 part 5: colour-morph genes, like the colour forms dart frog keepers breed for. Never
    /// reorder: saves store two bits per morph gene in this order. Add new ones to the end (up to 8).
    /// </summary>
    public enum Morph : byte
    {
        Golden = 0,
        Powder = 1,
        Banded = 2,
        Red = 3,
        Patternless = 4,
    }

    /// <summary>How a gene shows: with one copy, only with two, or half way with one and fully with two.</summary>
    public enum Dominance : byte
    {
        Dominant = 0,
        Recessive = 1,
        Blended = 2,
    }

    /// <summary>What a morph gene is called, how it is passed on and what it does to the frog's look.</summary>
    public sealed class MorphInfo
    {
        public Morph Kind;
        public string Name;
        public Dominance Dominance;
        public string Effect;
    }

    /// <summary>
    /// Colour-morph genes (Phase 8 part 5). Unlike mutations they change only how a frog looks,
    /// and frogs from outside the tank sometimes carry them, often hidden: a recessive gene carried
    /// by two plain-looking parents shows in about a quarter of their young. Each frog carries 0, 1
    /// or 2 copies of each, one from each parent. Saved from version 60.
    /// </summary>
    public static class Morphs
    {
        public const int Count = 5;

        public static readonly MorphInfo[] All =
        {
            new MorphInfo { Kind = Morph.Golden, Name = "Golden", Dominance = Dominance.Dominant,
                Effect = "golden yellow markings (one copy is enough)" },
            new MorphInfo { Kind = Morph.Powder, Name = "Powder", Dominance = Dominance.Recessive,
                Effect = "a pale powder-blue body (shows only with a copy from each parent)" },
            new MorphInfo { Kind = Morph.Banded, Name = "Banded", Dominance = Dominance.Blended,
                Effect = "bands along the sides: faint with one copy, bold with two" },
            new MorphInfo { Kind = Morph.Red, Name = "Red", Dominance = Dominance.Recessive,
                Effect = "a strawberry-red body (shows only with a copy from each parent)" },
            new MorphInfo { Kind = Morph.Patternless, Name = "Patternless", Dominance = Dominance.Recessive,
                Effect = "no spots or blotches at all (shows only with a copy from each parent)" },
        };

        /// <summary>Chance a frog from outside the tank carries one copy of each morph gene.</summary>
        public const float WildCarrier = 0.08f;

        public static MorphInfo Info(Morph m) => All[(int)m];

        public static int Copies(ushort morphs, Morph m) => (morphs >> (2 * (int)m)) & 3;

        public static ushort WithCopies(ushort morphs, Morph m, int copies)
        {
            int shift = 2 * (int)m;
            copies = copies < 0 ? 0 : (copies > 2 ? 2 : copies);
            return (ushort)((morphs & ~(3 << shift)) | (copies << shift));
        }

        /// <summary>How strongly a morph shows, 0 (not at all) to 1 (fully).</summary>
        public static float Strength(ushort morphs, Morph m) => StrengthOf(Info(m).Dominance, Copies(morphs, m));

        private static float StrengthOf(Dominance d, int copies) =>
            d == Dominance.Dominant ? (copies >= 1 ? 1f : 0f)
            : d == Dominance.Recessive ? (copies >= 2 ? 1f : 0f)
            : copies * 0.5f;

        /// <summary>The morph genes of a frog from outside the tank: each one carried now and then, as a single copy.</summary>
        public static ushort Wild(SeededRandom rng)
        {
            ushort morphs = 0;
            for (int m = 0; m < Count; m++)
                if (rng.Chance(WildCarrier)) morphs = WithCopies(morphs, (Morph)m, 1);
            return morphs;
        }

        /// <summary>A child's morph genes: one copy (or none) of each from each parent, like real genes.</summary>
        public static ushort Inherit(ushort mother, ushort father, SeededRandom rng)
        {
            if ((mother | father) == 0) return 0;
            ushort child = 0;
            for (int m = 0; m < Count; m++)
            {
                int c = Pass(Copies(mother, (Morph)m), rng) + Pass(Copies(father, (Morph)m), rng);
                child = WithCopies(child, (Morph)m, c);
            }
            return child;
        }

        private static int Pass(int copies, SeededRandom rng) => copies <= 0 ? 0 : copies >= 2 ? 1 : (rng.Chance(0.5f) ? 1 : 0);

        /// <summary>
        /// Fills in a child's morph and pattern genes from its parents: morphs by the copy rules, and
        /// spots, spot size and bands somewhere between the parents plus a small wobble. Uses its own
        /// random stream (see <see cref="World.MorphStream"/>) so the older genetics stay as they were.
        /// </summary>
        public static void InheritInto(ref Genome child, in Genome mother, in Genome father, SeededRandom rng)
        {
            child.Morphs = Inherit(mother.Morphs, father.Morphs, rng);
            child.SpotGene = Mix(mother.SpotGene, father.SpotGene, rng);
            child.SpotSizeGene = Mix(mother.SpotSizeGene, father.SpotSizeGene, rng);
            child.BandGene = Mix(mother.BandGene, father.BandGene, rng);
        }

        /// <summary>Gives a frog from outside the tank its morph and pattern genes.</summary>
        public static void WildInto(ref Genome genes, SeededRandom rng)
        {
            genes.Morphs = Wild(rng);
            genes.SpotGene = rng.Range(-0.35f, 0.35f);
            genes.SpotSizeGene = rng.Range(-0.35f, 0.35f);
            genes.BandGene = rng.Range(-0.35f, 0.35f);
        }

        private static float Mix(float a, float b, SeededRandom rng)
        {
            float v = a + (b - a) * rng.NextFloat() + rng.Range(-0.1f, 0.1f);
            return v < -1f ? -1f : (v > 1f ? 1f : v);
        }

        /// <summary>"Golden, Banded (faint); carries Powder" or "" for a plain frog carrying nothing.</summary>
        public static string Describe(ushort morphs)
        {
            if (morphs == 0) return "";
            var shows = new List<string>();
            var hidden = new List<string>();
            for (int m = 0; m < Count; m++)
            {
                int c = Copies(morphs, (Morph)m);
                if (c == 0) continue;
                var info = All[m];
                float s = StrengthOf(info.Dominance, c);
                if (s >= 1f) shows.Add(info.Name);
                else if (s > 0f) shows.Add(info.Name + " (faint)");
                else hidden.Add(info.Name);
            }
            string text = string.Join(", ", shows);
            if (hidden.Count > 0) text += (text.Length > 0 ? "; " : "") + "carries " + string.Join(", ", hidden) + " hidden";
            return text;
        }

        /// <summary>The number of morphs that show at all (collectors pay more for them).</summary>
        public static int ShowingCount(ushort morphs)
        {
            int n = 0;
            for (int m = 0; m < Count; m++) if (Strength(morphs, (Morph)m) > 0f) n++;
            return n;
        }
    }

    /// <summary>
    /// What the young of two frogs could look like (Phase 8 part 5), worked out exactly from the
    /// copy rules: each parent passes on each gene copy with a chance of copies / 2.
    /// </summary>
    public static class BreedingOdds
    {
        /// <summary>The chances a child gets 0, 1 or 2 copies, from parents with these copies.</summary>
        public static void CopyOdds(int mother, int father, out float none, out float one, out float two)
        {
            float pm = mother / 2f, pf = father / 2f;
            none = (1f - pm) * (1f - pf);
            two = pm * pf;
            one = 1f - none - two;
        }

        /// <summary>The chance a child shows a mutation (one copy for dominant ones, two for recessive).</summary>
        public static float ShowsMutation(in Genome mother, in Genome father, Mutation m, out float carriesHidden)
        {
            CopyOdds(Mutations.Copies(mother.Alleles, m), Mutations.Copies(father.Alleles, m), out float none, out float one, out float two);
            bool dominant = Mutations.Info(m).Dominant;
            carriesHidden = dominant ? 0f : one;
            return dominant ? one + two : two;
        }

        /// <summary>The chance a child shows a morph fully, and the chance it shows faintly or carries it hidden.</summary>
        public static float ShowsMorph(in Genome mother, in Genome father, Morph m, out float faint, out float carriesHidden)
        {
            CopyOdds(Morphs.Copies(mother.Morphs, m), Morphs.Copies(father.Morphs, m), out float none, out float one, out float two);
            faint = 0f;
            carriesHidden = 0f;
            switch (Morphs.Info(m).Dominance)
            {
                case Dominance.Dominant: return one + two;
                case Dominance.Recessive: carriesHidden = one; return two;
                default: faint = one; return two;
            }
        }

        /// <summary>
        /// Plain lines for the frog card, such as "Powder: 25% show it, 50% carry it hidden".
        /// Empty if neither parent carries anything special.
        /// </summary>
        public static List<string> Lines(in Genome mother, in Genome father)
        {
            var lines = new List<string>();
            for (int m = 0; m < Morphs.Count; m++)
            {
                var morph = (Morph)m;
                if (Morphs.Copies(mother.Morphs, morph) + Morphs.Copies(father.Morphs, morph) == 0) continue;
                float full = ShowsMorph(mother, father, morph, out float faint, out float hidden);
                lines.Add(Line(Morphs.Info(morph).Name, full, faint, hidden));
            }
            for (int m = 0; m < Mutations.Count; m++)
            {
                var mut = (Mutation)m;
                if (Mutations.Copies(mother.Alleles, mut) + Mutations.Copies(father.Alleles, mut) == 0) continue;
                float shows = ShowsMutation(mother, father, mut, out float hidden);
                lines.Add(Line(Mutations.Info(mut).Name, shows, 0f, hidden));
            }
            return lines;
        }

        private static string Line(string name, float full, float faint, float hidden)
        {
            string text = name + ": " + Pct(full) + (faint > 0f ? " bold, " + Pct(faint) + " faint" : " show it");
            if (hidden > 0f) text += ", " + Pct(hidden) + " carry it hidden";
            return text;
        }

        private static string Pct(float p) => Math.Round(p * 100f).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }
}
