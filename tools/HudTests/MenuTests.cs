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
        public void TitleTank_IsPlayedAsItIs_ButANewGameStartsOrdinary()
        {
            Open();
            _g.Runner.ShowTitleTank(Showcase.ForRun(1));
            _g.Hud.OpenTitle(true);
            _g.Frame(); _g.Frame();
            Assert.IsFalse(_g.World.Economy.Enabled);
            Assert.IsTrue(_g.World.Round);
            _g.Hud.OpenNewGame(true);
            _g.Frame(); _g.Frame();
            _g.Press("Start");
            for (int k = 0; k < 200; k++) _g.Frame();
            Assert.IsFalse(_g.Hud.ShowTitle);
            Assert.IsTrue(_g.World.Economy.Enabled, "a new game is a money game");
            Assert.IsFalse(_g.World.Round);
            Assert.AreEqual(MapSettings.Classic(12345).ToCode(), _g.World.Map.ToCode());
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
        public void BuildMenu_GoesFromThemeToPiece_AndBack()
        {
            Open(World.CreateStarterTank(5, 4, 10));
            _g.Hud.OpenBuildMenu(true);
            _g.Frame(); _g.Frame();
            _g.Press("Japanese garden (5)");
            _g.Frame(); _g.Frame();
            _g.Press("Pagoda");
            _g.Frame(); _g.Frame();
            Assert.AreEqual(PartKind.Pagoda, _g.Tools.BuildKind);
            _g.Press("< All themes");
            _g.Frame(); _g.Frame();
            Assert.IsNotNull(_g.Find("Lights (4)"));
            // A piece picked elsewhere (the hotbar, the copy key) turns to its own page.
            _g.Tools.ChooseBuildPart(PartKind.LampPost);
            _g.Frame(); _g.Frame();
            Assert.AreEqual(BuildThemes.Of(PartKind.LampPost), _g.Hud.BuildThemeOpen);
            Assert.IsNotNull(_g.Find("String lights"));
            NoErrors();
        }

        [Test]
        public void BuildMenu_FindsAPieceByTyping()
        {
            Open(World.CreateStarterTank(5, 4, 10));
            _g.Hud.OpenBuildMenu(true);
            _g.Frame(); _g.Frame();
            _g.Press(GuiLog.Controls.First(c => c.Seen && c.Kind == "text"));
            foreach (char c in "moon") _g.Key(KeyCode.A + (c - 'a'), c);
            _g.Frame(); _g.Frame();
            _g.Press("Moon bridge");
            _g.Frame(); _g.Frame();
            Assert.AreEqual(PartKind.MoonBridge, _g.Tools.BuildKind);
            Assert.AreEqual(0, GUIUtility.keyboardControl, "the keys work on the tank again");
            _g.Press("Clear");
            _g.Frame(); _g.Frame();
            Assert.IsNotNull(_g.Find("Lights (4)"), "back to the themes");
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

        [Test]
        public void FrogsInTheTank_HasRoomForEverySpecies()
        {
            var w = World.CreateStarterTank(5, 0, 10);
            for (int k = 0; k < SpeciesCatalog.Frogs.Length; k++) w.AddFrog(0.4f * k - 2f, 1f, (byte)k, Sex.Female);
            Open(w);
            _g.Hud.ShowPopulation = true;
            for (int k = 0; k < 4; k++) _g.Frame();
            Assert.IsEmpty(GuiLog.TooBig);
            Assert.IsTrue(Shows("Frogs in the tank"));
            NoErrors();
        }

        [Test]
        public void TheWallBrush_FitsInTheTankPage()
        {
            var w = World.CreateStarterTank(5, 2, 10);
            Open(w);
            _g.Hud.OpenBuildMenu(true);
            _g.Frame(); _g.Frame();
            foreach (string b in new[] { "Tank", "Walls", " Wall brush" })
            {
                _g.Press(b);
                _g.Frame(); _g.Frame();
            }
            Assert.AreEqual(Tool.SculptWall, _g.Tools.CurrentTool);
            Assert.IsNotNull(_g.Find("Carve"));
            Assert.IsEmpty(GuiLog.TooBig);
            foreach (string sections in new[] { "3", "4" })
            {
                _g.Press(sections);
                _g.Frame(); _g.Frame();
                Assert.IsEmpty(GuiLog.TooBig, "the names of " + sections + " sections fit");
            }
            NoErrors();
        }

        [Test]
        public void AwakeningATank_SaysSoShortly()
        {
            Open();
            Assert.IsTrue(_g.Runner.AwakenThisTank());
            Assert.IsFalse(_g.Runner.LastMessage.Contains(".ftsv"), "a file's full name does not fit in the menus");
            NoErrors();
        }
    }
}
