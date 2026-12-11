using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>UI polish part 4: the frog card's portrait.</summary>
    public class FrogPortraitTests
    {
        private static UiImage Adult(int species, int id, bool shut = false, ushort muts = 0) =>
            FrogPortrait.Draw(FrogSkin.For(SpeciesCatalog.Frogs[species], new Genome(), id, false),
                new PortraitPose { Stage = LifeStage.Adult, EyesShut = shut, Mutations = muts }, 64);

        [Test]
        public void EverySpeciesAndStage_DrawsAFaceWithClearCorners()
        {
            for (int k = 0; k < SpeciesCatalog.Frogs.Length; k++)
            foreach (LifeStage stage in System.Enum.GetValues(typeof(LifeStage)))
            {
                var look = stage <= LifeStage.Tadpole ? FrogSkin.Tadpole(k) : FrogSkin.For(SpeciesCatalog.Frogs[k], new Genome(), k, stage == LifeStage.Elder);
                var img = FrogPortrait.Draw(look, new PortraitPose { Stage = stage }, 64);
                Assert.AreEqual(0f, img.Get(0, 0).A, 1e-3f, SpeciesCatalog.Frogs[k].Name + " " + stage);
                Assert.Greater(img.Get(32, 32).A, 0.99f, "something solid in the middle");
            }
        }

        [Test]
        public void APortrait_IsTheSameEveryTime_AndEachFrogsMarkingsDiffer()
        {
            CollectionAssert.AreEqual(Adult(0, 5).Pixels, Adult(0, 5).Pixels);
            // A spotted species: two frogs' spots land in different places.
            int spotted = 0;
            for (int k = 0; k < SpeciesCatalog.Frogs.Length; k++) if (SpeciesCatalog.Frogs[k].Spots > 0.3f) { spotted = k; break; }
            CollectionAssert.AreNotEqual(Adult(spotted, 5).Pixels, Adult(spotted, 6).Pixels);
        }

        [Test]
        public void ShutEyesAndMutations_ChangeTheFace()
        {
            CollectionAssert.AreNotEqual(Adult(0, 5).Pixels, Adult(0, 5, shut: true).Pixels);
            ushort teeth = (ushort)(1 << (int)Mutation.Teeth);
            CollectionAssert.AreNotEqual(Adult(0, 5).Pixels, Adult(0, 5, muts: teeth).Pixels);
        }
    }
}
