using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Alternative reality on screen (Phase 7, part 1): unlocking it when the story is finished, the
    /// "Awaken this tank" button in the Money menu, the story cards (Mo and Ms. Vell), and the Era
    /// meter at the top in the middle that shows the stage and how close the next step is.
    /// </summary>
    public sealed partial class GameHud
    {
        private const float EraMeterWidth = 420f;

        /// <summary>Runs every frame before the menus are drawn: unlocks the mode and picks the menu look.</summary>
        private void UpdateAwakening(World world)
        {
            HudSkin.AwakeTank = world.Awakening.On;
            if (!GameSettings.AltRealityUnlocked && world.Story != null && world.Story.Ended)
            {
                GameSettings.AltRealityUnlocked = true;
                GameSettings.Save();
            }
        }

        /// <summary>In the Money menu, under Chaos mode: awaken this tank, or go back to it as it was.</summary>
        private void DrawAwakenButton(World world, bool storyRunning)
        {
            if (world.Awakening.On)
            {
                GUILayout.Label("Alternative reality: this tank is awake (" + world.Awakening.StageName.ToLowerInvariant() + ").", _smallStyle);
                if (runner.HasShopSave || BeyondState.Active(world)) DrawBeginAgain("Go back to before awakening");
                return;
            }
            if (!GameSettings.AltRealityUnlocked || storyRunning || world.InScenario) return;
            if (GUILayout.Button("Awaken this tank (Alternative reality)"))
            {
                runner.AwakenThisTank();
                tools.LastAction = runner.LastMessage;
            }
            GUILayout.Label("Keeps a copy of the tank exactly as it is now in its own save, then the frogs here start to wake up.", _smallStyle);
        }

        private void DrawAwakening(World world, float w, float h)
        {
            var s = world.Awakening;
            if (!s.On) return;
            if (ShowNewGame || ShowFiles || ShowSettings || ShowAlbum || ShowMastery) return;
            if (world.Story != null && world.Story.Active) return;

            var card = s.PendingCard;
            if (card != null) { DrawAwakeningCard(world, s, card, w, h); return; }
            DrawEraMeter(world, s, w);
        }

        private void DrawAwakeningCard(World world, AwakeningState s, AwakeningCardInfo card, float w, float h)
        {
            const float pw = 620f, inner = pw - 40f;
            string text = WithKeys(s.Fill(card.Text));
            float ph = 30f + _headerStyle.CalcHeight(new GUIContent(card.Title), inner) + 22f
                + _labelStyle.CalcHeight(new GUIContent(text), inner) + 60f;
            var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(60f, (h - ph) * 0.4f), pw, ph));
            AnchorRect("panel:awakening", r);
            GUILayout.BeginArea(new Rect(r.x + 20f, r.y + 14f, r.width - 40f, r.height - 24f));
            GUILayout.Label(card.Title, _headerStyle);
            if (card.Speaker.Length > 0)
            {
                var old = GUI.color;
                TintText(GameSettings.Info);
                GUILayout.Label(card.Speaker, _labelStyle);
                EndTint(old);
            }
            GUILayout.Label(text, _labelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (card.Id == AwakeningCard.Free && GUILayout.Button("Begin again...", GUILayout.Width(150f)))
            {
                s.Dismiss();
                _askBeginAgain = true;
                _askedIn = world;
                OpenGoals(GoalTab.Beyond);
            }
            if (GUILayout.Button(card.Id == AwakeningCard.Free ? "Stay with them" : "Continue", GUILayout.Width(card.Id == AwakeningCard.Free ? 150f : 120f))) s.Dismiss();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // One button for each stage from culture (stage 2) on.
        private static readonly GoalTab[] EraButtons = { GoalTab.Culture, GoalTab.Factions, GoalTab.Language, GoalTab.Inventions, GoalTab.Future };
        private static readonly string[] EraAnchors = { "culture", "factions", "language", "tech", "future" };

        /// <summary>What the Era meter says from language (stage 4) on, and how far the next step is (less than 0: nothing to wait for).</summary>
        private static string LaterStagesLine(World world, AwakeningState s, out float progress)
        {
            var lang = world.Language;
            var tech = world.Tech;
            if (s.Stage == 4)
            {
                progress = TechState.ProgressTo(world);
                return "Factions: " + world.Factions.Known.Count + " · words you know: " + lang.Learned
                    + "\nNext: they start to invent, with " + TechState.WordsNeeded + " words learned (now " + lang.Learned + ") and " + TechState.WorksNeeded
                    + " things made (now " + TechState.MadeSoFar(world) + ")";
            }
            int invented = TankBuild.Bits(tech.Invented);
            string line = TechState.AgeNames[(int)tech.Age] + " · inventions: " + invented + " · words you know: " + lang.Learned;
            if (s.Stage == 5)
            {
                progress = invented / (float)((int)Invention.ThinkingMachine + 1);
                if (tech.Project != null) line += "\nBuilding: " + TechState.Names[(int)tech.Project.What].ToLowerInvariant() + ", " + Mathf.RoundToInt(100f * tech.ShareDone(tech.Project.What)) + "%";
                else line += "\nNext: the far future, once they build a thinking machine";
                return line;
            }
            var f = world.Future;
            progress = -1f;
            line = "Visions brought about: " + f.Fulfilled + " · Lines finished: " + f.Lines.Count + " · in the Hush: " + f.Hush.Count;
            if (f.Current.HasValue)
            {
                var v = f.Current.Value;
                int done = f.VisionDone(world);
                progress = done / (float)FutureState.Target(v);
                line += "\n" + FutureState.Names[(int)v] + ": " + done + " of " + FutureState.Target(v) + ", fades in " + Minutes(f.Left);
            }
            else if (f.Offers.Count > 0) line += "\nThe dream stone shows " + f.Offers.Count + " futures. Pick one in Future.";
            else if (!tech.Has(Invention.DreamStone)) line += "\nNext: a dream stone (now " + Mathf.RoundToInt(100f * tech.ShareDone(Invention.DreamStone)) + "%)";
            return line;
        }

        /// <summary>The Era meter: the stage, the leaps so far, and what the next step needs.</summary>
        private void DrawEraMeter(World world, AwakeningState s, float w)
        {
            bool factions = FactionState.Active(world);
            string head = (factions ? "" : "Alternative reality · ") + "Stage " + s.Stage + ": " + s.StageName;
            string line;
            float progress;
            if (s.Stage == 0)
            {
                line = "Waiting for the first leap, in about " + Minutes(s.SecondsToLeap(world)) + ". A healthy, busy tank speeds it up.";
                progress = s.NextLeap > 0f ? Mathf.Clamp01(s.Charge / s.NextLeap) : 0f;
            }
            else if (CultureState.Active(world))
            {
                AwakeningState.CountSparked(world, out _, out int sparked);
                var c = world.Culture;
                line = "Leaps: " + s.Leaps + " · sparked grown frogs: " + sparked + " · frog-made pieces: " + c.Works.Count + " · dressed up: " + c.Dressed.Count;
                if (s.Stage >= 4)
                {
                    line = LaterStagesLine(world, s, out progress);
                }
                else if (factions)
                {
                    line += "\nNext: the frogs start to talk, once factions have met " + LanguageState.MeetingsNeeded + " times (now " + world.Factions.Meetings + ")";
                    progress = LanguageState.ProgressTo(world);
                }
                else
                {
                    line += "\n" + FamiliesLine(world);
                    progress = world.Factions.Progress();
                }
            }
            else
            {
                AwakeningState.CountSparked(world, out int grown, out int sparked);
                progress = AwakeningState.CultureProgress(world);
                line = "Leaps: " + s.Leaps + " · sparked grown frogs: " + sparked + " of " + grown
                    + " · culture " + Mathf.RoundToInt(progress * 100f) + "%";
            }

            if (BeyondState.Active(world))
            {
                head = "Stage " + s.Stage + ": " + s.StageName;
                line = BeyondLine(world);
                progress = world.Beyond.Free ? -1f : world.Beyond.Progress(world);
            }

            float inner = EraMeterWidth - 24f;
            float ph = 14f + 20f + _smallStyle.CalcHeight(new GUIContent(line), inner) + 16f;
            var r = Panel(new Rect((w - EraMeterWidth) * 0.5f, BelowTopBar, EraMeterWidth, ph));
            AnchorRect("panel:era", r);
            GUI.Label(new Rect(r.x + 12f, r.y + 4f, inner, 23f), head, _labelStyle);
            float lh = _smallStyle.CalcHeight(new GUIContent(line), inner);
            GUI.Label(new Rect(r.x + 12f, r.y + 26f, inner, lh), line, _smallStyle);

            if (CultureState.Active(world))
            {
                // The newest stage's button and the one before it; the rest are tabs in Goals.
                var button = new Rect(r.xMax - 92f, r.y + 5f, 80f, 22f);
                for (int k = Mathf.Min(s.Stage - 2, EraButtons.Length - 1), n = 0; k >= 0 && n < 2; k--, n++)
                {
                    AnchorRect(EraAnchors[k], button);
                    if (GUI.Button(button, EraButtons[k].ToString())) OpenGoals(EraButtons[k]);
                    button.x -= 86f;
                }
            }
            if (BeyondState.Active(world))
            {
                var button = new Rect(r.xMax - 92f, r.y + 5f, 80f, 22f);
                AnchorRect("beyond", button);
                if (GUI.Button(button, "Beyond")) OpenGoals(GoalTab.Beyond);
            }
            if (progress < 0f) return;

            // The bar: how far to the next step.
            var bar = new Rect(r.x + 12f, r.y + ph - 12f, inner, 5f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.15f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = GameSettings.Info;
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(progress), bar.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static string Minutes(float seconds)
        {
            if (float.IsInfinity(seconds) || float.IsNaN(seconds)) return "a while";
            int m = Mathf.CeilToInt(seconds / 60f);
            return m <= 1 ? "a minute" : m + " minutes";
        }
    }
}
