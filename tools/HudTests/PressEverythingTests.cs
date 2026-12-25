using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FrogTerrarium.Game;
using FrogTerrarium.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FrogTerrarium.HudTests
{
    /// <summary>
    /// Opens windows and presses buttons in a random (but repeatable) order in many kinds of tank, and
    /// fails when the game logs an error, or when words or buttons don't fit where they are drawn.
    /// </summary>
    public class PressEverythingTests
    {
        /// <summary>Set HUD_STEPS and HUD_SEED for a longer or different run.</summary>
        private static int Env(string name, int otherwise) => int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : otherwise;

        private static readonly (int w, int h, float scale)[] Screens = { (1920, 1200, 1f), (1280, 720, 1f), (1920, 1080, 1.4f), (2560, 1440, 1f) };

        /// <summary>Things on screen now whose words need more room than they have.</summary>
        private static IEnumerable<string> CutOff()
        {
            foreach (var t in GuiLog.TooBig) yield return "too big for its panel: " + t;
            foreach (var i in GuiLog.Items)
            {
                if (i.Text.Length == 0 || !i.Seen || i.Style.name == "textField") continue; // text boxes scroll by themselves
                var words = new GUIContent(i.Text);
                float high = i.Style.CalcHeight(words, i.Rect.width), wide = i.Style.wordWrap ? 0f : i.Style.CalcSize(words).x;
                if (high > i.Rect.height + 1.5f || wide > i.Rect.width + 1.5f)
                    yield return string.Format("cut off, needs {0:0}x{1:0} but has {2:0}x{3:0}: {4}", wide, high, i.Rect.width, i.Rect.height, i.Text);
            }
        }

        [TestCaseSource(typeof(Tanks), nameof(Tanks.Names))]
        public void PressingAnything_GivesNoErrors_AndCutsNothingOff(string tank)
        {
            int steps = Env("HUD_STEPS", 60), seed = Env("HUD_SEED", 1);
            var tanks = Tanks.Names().ToList();
            var screen = Screens[(tanks.IndexOf(tank) + seed) % Screens.Length];
            (Screen.width, Screen.height) = (screen.w, screen.h);
            var g = new GameTable(Tanks.Make(tank));
            GameSettings.UiScale = screen.scale;
            var rng = new System.Random(seed * 1000 + tank.Sum(c => c));
            var problems = new SortedSet<string>(StringComparer.Ordinal);
            var opens = Opens(g, rng);
            try
            {
                g.Frame();
                for (int s = 0; s < steps; s++)
                {
                    Step(g, rng, opens, tank + " step " + s);
                    // Panels take the size they need in the frame after something in them changes.
                    var before = new HashSet<string>(CutOff());
                    g.Frame();
                    if (Mathf.Approximately(GameSettings.UiScale, screen.scale))
                        foreach (string p in CutOff()) if (before.Contains(p)) problems.Add(p + "   (" + g.Doing + ")");
                }
            }
            finally
            {
                g.Close();
                (Screen.width, Screen.height) = (1920, 1200);
            }
            foreach (var e in g.Errors) problems.Add("ERROR " + e.Key + "\n   after " + g.Path_[e.Key]);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        private static Action[] Opens(GameTable g, System.Random rng) => new Action[]
        {
            () => g.Hud.OpenAlbum(true), () => g.Hud.OpenBuildMenu(true), () => g.Hud.OpenFiles(true), () => g.Hud.OpenHelp(true), () => g.Hud.OpenHealth(true),
            () => g.Hud.OpenMastery(true), () => g.Hud.OpenMoneyMenu(true), () => g.Hud.OpenNewGame(true), () => g.Hud.OpenRequests(true), () => g.Hud.OpenSettings(true),
            () => g.Hud.ShowGameMenu = true, () => g.Hud.ShowPopulation = true, () => g.Hud.ShowSpeciesBook = true, () => g.Hud.OpenSnapMode(true), () => g.Hud.OpenTitle(true),
            () =>
            {
                var a = g.World.Agents;
                for (int k = 0; k < 50 && a.Count > 0; k++)
                {
                    int i = rng.Next(a.Count);
                    if (a.Kind[i] == AgentKind.Frog) { g.Tools.SelectedAgentId = a.Id[i]; break; }
                }
            },
            () => { if (g.World.Parts.Count > 0) g.Tools.SelectedPartId = g.World.Parts.All[rng.Next(g.World.Parts.Count)].Id; },
            () => { if (g.World.Devices.Count > 0) g.Tools.SelectedDeviceId = g.World.Devices.All[rng.Next(g.World.Devices.Count)].Id; },
            () => g.Hud.OpenGoals((GameHud.GoalTab)rng.Next(Enum.GetValues(typeof(GameHud.GoalTab)).Length)),
        };

        private static void Step(GameTable g, System.Random rng, Action[] opens, string name)
        {
            int roll = rng.Next(100);
            if (roll < 14 || GuiLog.Controls.Count == 0)
            {
                g.CloseAll();
                int o = rng.Next(opens.Length);
                g.Doing = name + ", opened window " + o;
                opens[o]();
                g.Frame();
            }
            else if (roll < 20) g.Wait(rng.Next(1, 40));
            else if (roll < 24) { g.PointAt(new Vector2(rng.Next(1700), rng.Next(1000))); g.Wheel(rng.Next(-6, 12)); }
            else if (roll < 26) g.Key(KeyCode.Escape);
            else if (roll < 30) g.Key(KeyCode.A + rng.Next(26), (char)('a' + rng.Next(26)));
            else
            {
                var c = GuiLog.Controls.Where(i => i.Seen && i.Enabled).ToList();
                // Mostly things in windows, not the tool bar, which is always there.
                var windows = c.Where(i => i.Rect.y > 50f && i.Rect.y < Screen.height / GameTable.Scale - 160f).ToList();
                if (windows.Count > 0 && rng.Next(5) > 0) c = windows;
                if (c.Count > 0) g.Press(c[rng.Next(c.Count)]);
            }
        }
    }
}
