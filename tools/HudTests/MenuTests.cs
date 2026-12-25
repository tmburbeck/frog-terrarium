using System.Linq;
using FrogTerrarium.Game;
using FrogTerrarium.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FrogTerrarium.HudTests
{
    /// <summary>Things that once went wrong in the menus, each checked on its own.</summary>
    public class MenuTests
    {
        private GameTable _g;

        private void Open(World world = null) { _g = new GameTable(world ?? Tanks.Make("money")); _g.Frame(); _g.Frame(); }

        [TearDown]
        public void Close()
        {
            _g?.Close();
            _g = null;
        }

        private void NoErrors() => Assert.IsEmpty(_g.Errors.Keys, string.Join("\n", _g.Errors.Keys));
        private static bool Shows(string words) => GuiLog.Items.Any(i => i.Seen && i.Text.Contains(words));

        [Test]
        public void ResettingTheLook_PutsTheMenuSizeBack_WithoutAnError()
        {
            Open();
            GameSettings.UiScale = 1.3f;
            _g.Hud.OpenSettings(true);
            _g.Frame(); _g.Frame();
            _g.Press("Reset look, camera and sound");
            _g.Frame(); _g.Frame();
            Assert.AreEqual(1f, GameSettings.UiScale, 1e-4f);
            NoErrors();
        }

        [Test]
        public void SpeciesBook_PicksTheFrogToAdd()
        {
            Open();
            _g.Hud.ShowSpeciesBook = true;
            _g.Frame(); _g.Frame();
            _g.Press("Add to tank");
            _g.Frame(); _g.Frame();
            Assert.IsFalse(_g.Hud.ShowSpeciesBook, "the book gets out of the way");
            Assert.AreEqual(Tool.AddFrog, _g.Hud.tools.CurrentTool);
            NoErrors();
        }

        [Test]
        public void LoadingBeforeTheFirstSave_SaysSoPlainly()
        {
            Open();
            _g.Press("Load");
            _g.Frame(); _g.Frame();
            Assert.IsTrue(Shows("There's no quick save to load yet"));
            Assert.IsFalse(Shows("Could not find"));
            NoErrors();
        }

        [Test]
        public void SavingAndLoading_SayWhatHappened()
        {
            Open();
            _g.Press("Save");
            _g.Frame(); _g.Frame();
            Assert.IsTrue(Shows("Saved the tank"));
            _g.Wait(10f);
            _g.Press("Load");
            _g.Frame(); _g.Frame();
            Assert.IsTrue(Shows("Loaded the tank"));
            NoErrors();
        }

        [Test]
        public void Tips_WaitWhileAWindowIsOpen()
        {
            Open();
            _g.Hud.OpenAlbum(true);
            _g.Hud.StartGuide("orders");
            _g.Frame();
            Assert.IsFalse(Shows("Buyers' orders"), "the tip would lie over the album");
            _g.Hud.OpenAlbum(false);
            _g.Frame();
            Assert.IsTrue(Shows("Buyers' orders"), "and comes back once it is closed");
            NoErrors();
        }

        [Test]
        public void MoneyPops_NeverShowNothing()
        {
            Open();
            for (int k = 0; k < 40; k++)
            {
                _g.Wait(1f);
                Assert.IsFalse(GuiLog.Items.Any(i => i.Text == "−$0" || i.Text == "-$0" || i.Text == "+$0"));
            }
        }
    }
}
