using System.IO;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The menus' sentences: names, a and an, and file problems in plain words.</summary>
    public class WordsTests
    {
        [TestCase("White's tree frog", "White's tree frog")]
        [TestCase("Red-eyed tree frog", "red-eyed tree frog")]
        [TestCase("Rock", "rock")]
        [TestCase("", "")]
        public void NamesInASentence_KeepACapitalOnlyForPeople(string name, string expected)
        {
            Assert.AreEqual(expected, Words.InText(name));
        }

        [TestCase("oriental fire-bellied toad", "an oriental fire-bellied toad")]
        [TestCase("elevator", "an elevator")]
        [TestCase("heater", "a heater")]
        public void AOrAn(string words, string expected)
        {
            Assert.AreEqual(expected, Words.A(words));
        }

        [Test]
        public void FileProblems_NeverShowAPath()
        {
            string path = Path.Combine(Path.GetTempPath(), "no-such-folder", "tank.ftsave");
            string why = "";
            try { File.ReadAllBytes(path); }
            catch (IOException e) { why = Words.Why(e); }
            Assert.AreEqual("the file isn't there any more.", why);
            Assert.AreEqual("The map is damaged.", Words.Why(new SaveFormatException("The map is damaged.")));
        }
    }
}
