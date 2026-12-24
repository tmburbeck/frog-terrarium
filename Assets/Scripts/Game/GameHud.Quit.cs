using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The "Quit the game?" question, opened by the Quit button on the tool bar (or in the Menu list).
    /// It says whether the tank will be saved on the way out, and offers a quick save when it won't be.
    /// While it is up the other menus are put away, so a click can only answer it.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the "Quit the game?" question is up.</summary>
        public bool ShowQuit;

        public void OpenQuit(bool open)
        {
            ShowQuit = open;
            if (open) ShowGameMenu = false;
        }

        private void DrawQuit(float w, float h)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = old;

            bool testing = PerformanceBenchmark.AnyRunning; // the tank on screen is the test's, so never quick save it
            bool saves = runner.SavesOnQuit;
            string text = saves ? "Your tank is saved as you leave. Next time, pick Continue to carry on from here."
                : testing ? "The speed test is still running, so your tank can't be saved right now. It comes back when the test ends."
                : GameSettings.AutosaveMinutes == 0 ? "Autosave is off, so anything since your last save will be lost unless you save now."
                : "You have only just started this tank, so it won't be saved unless you save now.";

            const float pw = 500f, ph = 160f;
            var r = Panel(new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 14f, r.y + 10f, r.width - 28f, r.height - 22f));
            if (TitleRow("Quit the game?")) OpenQuit(false);
            GUILayout.Space(4f);
            GUILayout.Label(text, _labelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Keep playing", GUILayout.Height(32f))) OpenQuit(false);
            if (!saves && !testing && GUILayout.Button("Quick save and quit", GUILayout.Height(32f))) QuickSaveAndQuit();
            if (GUILayout.Button(saves ? "Save and quit" : "Quit without saving", GUILayout.Height(32f))) Application.Quit(); // SimulationRunner saves on the way out
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void QuickSaveAndQuit()
        {
            int before = runner.Saves;
            runner.QuickSave();
            if (runner.Saves > before) Application.Quit();
            else tools.LastAction = runner.LastMessage; // the save failed: stay, and say why
        }
    }
}
