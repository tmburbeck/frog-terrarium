using System.Linq;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>How the Build menu sorts and finds its pieces.</summary>
    public class BuildThemeTests
    {
        [Test]
        public void EveryPieceThePlayerCanBuild_IsInExactlyOneTheme()
        {
            foreach (var info in Parts.All)
            {
                int times = BuildThemes.All.Sum(t => t.Parts.Count(k => k == info.Kind));
                Assert.AreEqual(Parts.FrogsOnly(info.Kind) ? 0 : 1, times, info.Name + ": add it to one theme in BuildThemes");
            }
            Assert.AreEqual(BuildThemes.All.Length, BuildThemes.All.Select(t => t.Name).Distinct().Count(), "no two themes share a name");
        }

        [Test]
        public void EveryLandmarkSet_HasItsOwnTheme()
        {
            foreach (var set in ThemeSets.All)
            {
                var theme = BuildThemes.All[BuildThemes.Of(set.Parts[0])];
                Assert.AreEqual(set.Name, theme.Name);
                Assert.IsTrue(theme.Landmark);
            }
            Assert.AreEqual(-1, BuildThemes.Of(PartKind.DreamStone), "frogs make this one");
        }

        [Test]
        public void Find_PutsNamesFirst_AndLooksInThemesToo()
        {
            var bridges = BuildThemes.Find("Bridges");
            CollectionAssert.IsSubsetOf(new[] { PartKind.Bridge, PartKind.RopeBridge, PartKind.MoonBridge, PartKind.ZigzagBridge, PartKind.VenetianBridge }, bridges.Take(5));
            CollectionAssert.Contains(BuildThemes.Find("japanese"), PartKind.TeaHouse);
            Assert.AreEqual(PartKind.SkeeBall, BuildThemes.Find("skee ball")[0]);
            Assert.AreEqual(PartKind.ToriiGate, BuildThemes.Find("  gate torii ")[0]);
            Assert.IsEmpty(BuildThemes.Find("zzz"));
            Assert.IsEmpty(BuildThemes.Find("  "));
            Assert.IsEmpty(BuildThemes.Find(null));
            CollectionAssert.AllItemsAreUnique(BuildThemes.Find("stone"));
        }

        [Test]
        public void UnlockedIn_CountsWhatTheTankHas()
        {
            var w = new World(5);
            int garden = BuildThemes.Of(PartKind.Pagoda), rocks = BuildThemes.Of(PartKind.Rock);
            Assert.AreEqual(5, BuildThemes.UnlockedIn(w, garden), "everything is open in the sandbox");
            w.Economy.StartMoneyMode();
            Assert.AreEqual(0, BuildThemes.UnlockedIn(w, garden));
            Assert.AreEqual(4, BuildThemes.UnlockedIn(w, rocks), "the branch needs carpentry");
        }
    }
}
