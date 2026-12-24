using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Frog language on screen (Alternative reality, stage 4): subtitles over talking frogs, and the
    /// Language tab of the Goals panel with the word question, talking back, and a dictionary.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _languageMessage = "";
        /// <summary>The faction whose dictionary is open (0 = none).</summary>
        private int _dictionaryOpen;

        /// <summary>Opens one faction's dictionary in the Language tab.</summary>
        public void OpenDictionary(Faction f) => _dictionaryOpen = f.Id;

        /// <summary>What frogs are saying, over their heads. Drawn under every menu.</summary>
        private void DrawSubtitles(World world)
        {
            if (!GameSettings.FrogSubtitles || Event.current.type != EventType.Repaint || !LanguageState.Active(world)) return;
            var cam = Camera.main;
            if (cam == null) return;
            var a = world.Agents;
            foreach (var u in world.Language.Speaking)
            {
                var tongue = world.Language.Of(u.Faction);
                var faction = world.Factions.Find(u.Faction);
                int i = a.IndexOf(u.Frog);
                if (tongue == null || faction == null || i < 0) continue;
                var sp = SpeciesCatalog.FrogOf(a, i);
                float size = sp.AdultSize * sp.SizeFraction(a.Growth[i]) * a.Genes[i].Size;
                if (!OnScreen(cam, RenderClock.PositionOf(a, i) + Vector3.up * (size * 1.2f + 0.05f), out var at)) continue;
                var text = new GUIContent(LanguageState.Subtitle(tongue, u));
                var wide = _smallStyle.CalcSize(text);
                var box = new Rect(at.x - wide.x * 0.5f - 8f, at.y - wide.y - 4f, wide.x + 16f, wide.y + 2f);
                GUI.Box(box, GUIContent.none, _panelStyle);
                var old = GUI.color;
                GUI.color = FactionColour(faction);
                GUI.DrawTexture(new Rect(box.x, box.y, 3f, box.height), Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(new Rect(box.x + 9f, box.y + 1f, wide.x + 4f, wide.y), text, _smallStyle);
            }
        }

        private void DrawLanguage(World world)
        {
            var s = world.Language;
            GUILayout.Label("Each faction has words of its own. Hear one often enough and you learn it, or work it out sooner from what the frog was doing.", _smallStyle);
            GameSettings.FrogSubtitles = GUILayout.Toggle(GameSettings.FrogSubtitles, " Show what frogs are saying above them");
            GUILayout.Space(4f);
            DrawWordQuestion(world, s);
            if (_languageMessage.Length > 0) GUILayout.Label(_languageMessage, _smallStyle);
            GUILayout.Space(6f);
            foreach (var f in world.Factions.Known)
            {
                var t = s.Of(f.Id);
                if (t != null) DrawTongue(world, s, f, t);
            }
            GUILayout.Label("Words learned: " + s.Learned + ", worked out by you: " + s.WorkedOut + ". Rank points: " + s.Points + ".", _smallStyle);
        }

        private void DrawWordQuestion(World world, LanguageState s)
        {
            var p = s.Puzzle;
            var t = p != null ? s.Of(p.Faction) : null;
            var f = p != null ? world.Factions.Find(p.Faction) : null;
            if (t == null || f == null)
            {
                GUILayout.Label("No question right now. Keep listening: the next one comes from a word you have heard at least twice.", _smallStyle);
                return;
            }
            GUILayout.Label("What does \"" + t.Words[(int)p.Word] + "\" mean?", _labelStyle);
            GUILayout.Label("A frog of " + f.Name + " said it " + LanguageState.Clue(p.Topic) + ".", _smallStyle);
            GUILayout.BeginHorizontal();
            for (int k = 0; k < p.Options.Length; k++)
                if (GUILayout.Button(LanguageState.MeaningNames[(int)p.Options[k]], GUILayout.Width(120f))) s.Answer(world, k, out _languageMessage);
            GUILayout.EndHorizontal();
        }

        private void DrawTongue(World world, LanguageState s, Faction f, Tongue t)
        {
            bool open = _dictionaryOpen == f.Id;
            GUILayout.BeginHorizontal();
            FactionDot(f);
            GUILayout.Label(f.Name + ": " + t.KnownCount + " of " + LanguageState.Meanings + " words", _labelStyle, GUILayout.Width(310f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(open ? "Close" : "Open", GUILayout.Width(70f))) _dictionaryOpen = open ? 0 : f.Id;
            GUILayout.EndHorizontal();
            if (!open) return;

            GUILayout.Label("Say something to them:", _smallStyle);
            for (int k = 0; k < LanguageState.SayingNames.Length; k++)
            {
                if (k % 2 == 0) GUILayout.BeginHorizontal();
                GUI.enabled = s.SayProblem(world, f, (Saying)k).Length == 0;
                if (GUILayout.Button(new GUIContent(LanguageState.SayingNames[k], LanguageState.SayingTexts[k]), GUILayout.Width(200f)))
                {
                    var at = LookingAt();
                    s.Say(world, f, (Saying)k, at.x, at.z, out _languageMessage);
                }
                GUI.enabled = true;
                if (k % 2 == 1) GUILayout.EndHorizontal();
            }
            if (s.SayTimer > 0f) GUILayout.Label("They are still talking about the last thing you said. Ready in " + Minutes(s.SayTimer) + ".", _smallStyle);
            else
                for (int k = 0; k < LanguageState.SayingNames.Length; k++)
                {
                    string why = s.SayProblem(world, f, (Saying)k);
                    if (why.Length > 0) GUILayout.Label(LanguageState.SayingNames[k] + ": " + why, _smallStyle);
                }

            GUILayout.Space(4f);
            for (int m = 0; m < LanguageState.Meanings; m++)
            {
                if (m % 2 == 0) GUILayout.BeginHorizontal();
                bool known = t.Knows((Meaning)m);
                var old = GUI.color;
                if (known) TintText(GameSettings.Good);
                string text = known ? t.Words[m] + " = " + LanguageState.MeaningNames[m]
                    : t.Heard[m] > 0 ? t.Words[m] + " = ?  (heard " + t.Heard[m] + " of " + LanguageState.HearsToLearn + ")" : "not heard yet";
                GUILayout.Label(text, _smallStyle, GUILayout.Width(205f));
                EndTint(old);
                if (m % 2 == 1) GUILayout.EndHorizontal();
            }
            GUILayout.Space(6f);
        }

        /// <summary>A small square in a faction's colour, at the start of a row.</summary>
        private static void FactionDot(Faction f)
        {
            var dot = GUILayoutUtility.GetRect(14f, 14f, GUILayout.Width(14f), GUILayout.Height(18f));
            var old = GUI.color;
            GUI.color = FactionColour(f);
            GUI.DrawTexture(new Rect(dot.x, dot.y + 5f, 12f, 12f), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
