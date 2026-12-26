using System;
using System.IO;
using FrogTerrarium.Game;
using FrogTerrarium.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FrogTerrarium.HudTests
{
    [Explicit("Writes web pages of the menus to the folder in HUD_PICTURES")]
    public class Pictures
    {
        [Test]
        public void Write()
        {
            string dir = Environment.GetEnvironmentVariable("HUD_PICTURES");
            void Shot(string name, World w, Action<GameTable> open, float wait = 3f)
            {
                var g = new GameTable(w);
                g.Frame(); g.Wait(wait); open(g); g.Frame(); g.Frame(1f); g.Frame();
                Picture.Save(Path.Combine(dir, name + ".html"));
                g.Close();
            }
            Shot("alerts", Scenarios.Start(Scenarios.All[1]), g => { }, 20f);
            Shot("frog", Tanks.Awake(4), g => g.Tools.SelectedAgentId = g.World.Agents.Id[g.World.Agents.Count - 1]);
            Shot("mister", Tanks.Full(), g => g.Tools.SelectedDeviceId = g.World.Devices.All[1].Id);
            Shot("feeder", Tanks.Full(), g => { g.Tools.SelectedDeviceId = g.World.Devices.All[2].Id; g.Hud.ShowPopulation = true; });
            Shot("part", Tanks.Full(), g => { g.Tools.SelectedPartId = g.World.Parts.All[0].Id; g.Hud.OpenBuildMenu(true); });
            Shot("tank", Tanks.Full(), g => { g.Hud.OpenBuildMenu(true); g.Hud.BuildTab = 1; });
            Shot("build-money", Tanks.Money(), g => { g.Hud.OpenBuildMenu(true); });
            Shot("build-theme", Tanks.Money(), g => { g.Hud.OpenBuildMenu(true); g.Hud.BuildThemeOpen = 4; });
            Shot("build-garden", World.CreateStarterTank(5, 4, 10), g => { g.Hud.OpenBuildMenu(true); g.Tools.ChooseBuildPart(PartKind.Pagoda); });
            for (int k = 0; k < 4; k++) { int t = k; Shot("tank-money" + k, Tanks.Money(), g => { g.Hud.OpenBuildMenu(true); g.Hud.BuildTab = 1; g.Hud.TankPage = t; }); }
            Shot("tank-round", Tanks.RoundAndTall(), g => { g.Hud.OpenBuildMenu(true); g.Hud.BuildTab = 1; });
            Shot("money", Tanks.Full(), g => g.Hud.OpenMoneyMenu(true));
            Shot("money2", Tanks.Money(), g => g.Hud.OpenMoneyMenu(true));
            Shot("health", Tanks.Money(), g => g.Hud.OpenHealth(true));
            Shot("species", Tanks.Money(), g => g.Hud.ShowSpeciesBook = true);
            Shot("album", Tanks.Money(), g => { g.Hud.OpenAlbum(true); g.Hud.AlbumTab = 1; });
            Shot("collection", Tanks.Money(), g => { g.Hud.OpenAlbum(true); g.Hud.AlbumTab = 2; });
            Shot("files", Tanks.Money(), g => g.Hud.OpenFiles(true));
            Shot("mastery", Tanks.Money(), g => g.Hud.OpenMastery(true));
            Shot("title", Showcase.Create(Showcase.All[0]), g => g.Hud.OpenTitle(true));
            Shot("menu", Tanks.Money(), g => g.Hud.ShowGameMenu = true);
            Shot("story", Story.Start(7), g => { });
            Shot("quit", Tanks.Money(), g => g.Hud.OpenQuit(true));
            Shot("help", Tanks.Money(), g => g.Hud.OpenHelp(true));
            for (int k = 0; k < 4; k++) { int t = k; Shot("new" + k, Tanks.Money(), g => { g.Hud.OpenNewGame(true); foreach (var c in GuiLogTabs(g)) if (t-- == 0) { g.Press(c); break; } }); }
            for (int k = 0; k < 5; k++) { int t = k; Shot("settings" + k, Tanks.Money(), g => { g.Hud.OpenSettings(true); g.Hud.SettingsTab = t; }); }
            for (int k = 0; k <= 7; k++) { byte s = (byte)k; Shot("awake" + k, Tanks.Awake(s), g => { }); }
            foreach (GameHud.GoalTab t in Enum.GetValues(typeof(GameHud.GoalTab)))
            {
                byte s = t == GameHud.GoalTab.Beyond ? (byte)7 : t == GameHud.GoalTab.Future ? (byte)6 : (byte)5;
                Shot("goals-" + t, t <= GameHud.GoalTab.Requests || t >= GameHud.GoalTab.Expeditions && t <= GameHud.GoalTab.Derby ? Tanks.Money() : Tanks.Awake(s), g => { while (g.World.Awakening.Pending != 0) g.World.Awakening.Dismiss(); g.Hud.OpenGoals(t); });
            }
        }

        private static System.Collections.Generic.IEnumerable<GuiLog.Item> GuiLogTabs(GameTable g) { g.Frame(); return GuiLog.Controls.FindAll(c => c.Kind == "tab"); }
    }
}
