using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Story mode on screen (Phase 6, part 4): the Story tab of the New game window, big chapter
    /// cards in the middle, and the story panel at the bottom right where Mo (or Brett, or Ms. Vell)
    /// talks, with the beat's goals, a hint, and choice buttons.
    /// </summary>
    public sealed partial class GameHud
    {
        private bool _storyTab;
        private int _storyBeatKey = -1;
        private string _storySaid = "";
        private float _storySaidTime = -100f;
        private ulong _storySeed = 1;

        /// <summary>Notes what the player does for the story's tutorial-like beats. Returns true while a story is running.</summary>
        private bool UpdateStoryEvents(World world)
        {
            var s = world.Story;
            if (s == null || !s.Active) return false;
            int key = s.Chapter * 100 + s.Beat;
            if (key != _storyBeatKey)
            {
                // A new beat: the camera and saves count from here.
                _storyBeatKey = key;
                _cameraKnown = false;
                _savesAtStart = runner.Saves;
            }
            NoteTutorialEvents(world, s.Note);
            return true;
        }

        private void DrawStoryPicker()
        {
            GUILayout.Label("From one jar to a frog empire", _labelStyle);
            GUILayout.Label("Uncle Ferris left you his frog shop. It is dusty, it is broke, and a slick chain store is about to open across the street. "
                + "With Mo, the shop's old assistant, turn two frogs in a pickle jar into the best frog shop in town.", _smallStyle);
            GUILayout.Space(6f);
            foreach (var c in Story.Chapters)
                GUILayout.Label("Chapter " + c.Number + ": " + c.Title, _smallStyle);
            GUILayout.Label("After the last chapter your shop carries on as an open game, with Chaos mode if you dare.", _smallStyle);
            GUILayout.Space(6f);
            GUILayout.Label("The story teaches the game as it goes, so it is a good first game. Saves work as usual.", _smallStyle);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Starting the story replaces this tank. " + KeepHint, _smallStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Cancel", GUILayout.Width(80f))) ShowNewGame = false;
            if (GUILayout.Button("Start the story", GUILayout.Width(130f)))
            {
                _storySeed = (ulong)Random.Range(1, int.MaxValue);
                runner.StartStory(_storySeed);
                tools.LastAction = runner.LastMessage;
                _storyBeatKey = -1;
                ShowNewGame = false;
            }
            GUILayout.EndHorizontal();
        }

        private static string SpeakerLabel(string speaker) => string.IsNullOrEmpty(speaker) ? "" : speaker;

        private void DrawStory(World world, float w, float h)
        {
            var s = world.Story;
            if (s == null) return;
            if (ShowNewGame || ShowFiles || ShowSettings || ShowAlbum || ShowMastery) return;

            // What the last choice did, for a few seconds.
            if (_storySaid.Length > 0 && Time.unscaledTime - _storySaidTime < 8f)
            {
                const float pw = 560f;
                float th = _smallStyle.CalcHeight(new GUIContent(_storySaid), pw - 24f) + 20f;
                var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(96f, BelowTopBar), pw, th));
                GUI.Label(new Rect(r.x + 12f, r.y + 10f, r.width - 24f, th - 16f), _storySaid, _smallStyle);
            }

            var beat = s.Current;
            if (beat == null) return;
            string text = WithKeys(Story.Fill(world, beat.Text));
            if (beat.Card) { DrawStoryCard(world, s, beat, text, w, h); return; }

            const float pw2 = 400f, inner = pw2 - 24f;
            string speaker = SpeakerLabel(beat.Speaker);
            float ph = 16f + 30f + (speaker.Length > 0 ? 22f : 0f) + _smallStyle.CalcHeight(new GUIContent(text), inner) + 8f;
            foreach (var g in beat.Goals) ph += _smallStyle.CalcHeight(new GUIContent("○ " + Story.Describe(world, g)), inner) + 4f;
            if (beat.Hint.Length > 0) ph += _smallStyle.CalcHeight(new GUIContent("Tip: " + beat.Hint), inner) + 6f;
            if (beat.Choice != null)
                for (int k = 0; k < 2; k++) ph += 30f + _smallStyle.CalcHeight(new GUIContent(beat.Choice.Hints[k]), inner) + 4f;
            ph += 30f;
            var rect = new Rect(w - pw2 - 12f, AboveBuildBar(h) - ph - 14f, pw2, ph);
            foreach (var other in _panels)
                if (other.Overlaps(rect) && other.x > w * 0.5f) rect.x = other.x - pw2 - 10f;
            var box = Panel(rect);
            AnchorRect("panel:story", box);
            GUILayout.BeginArea(new Rect(box.x + 12f, box.y + 8f, box.width - 24f, box.height - 16f));
            GUILayout.Label("Chapter " + s.Chapter + ": " + s.ChapterInfo.Title, _smallStyle);
            if (speaker.Length > 0)
            {
                var old = GUI.color;
                TintText(GameSettings.Info);
                GUILayout.Label(speaker, _labelStyle);
                EndTint(old);
            }
            GUILayout.Label(text, _smallStyle);
            GUILayout.Space(4f);
            foreach (var g in beat.Goals)
            {
                bool done = Story.Done(world, g);
                var old = GUI.color;
                if (done) TintText(GameSettings.Good);
                GUILayout.Label((done ? "✓ " : "○ ") + Story.Describe(world, g), _smallStyle);
                EndTint(old);
            }
            if (beat.Hint.Length > 0) GUILayout.Label("Tip: " + beat.Hint, _smallStyle);
            if (beat.Choice != null)
            {
                for (int k = 0; k < 2; k++)
                {
                    if (GUILayout.Button(beat.Choice.Options[k]))
                    {
                        _storySaid = Story.Choose(world, k);
                        _storySaidTime = Time.unscaledTime;
                        GUILayout.EndArea();
                        return;
                    }
                    GUILayout.Label(beat.Choice.Hints[k], _smallStyle);
                }
            }
            GUILayout.FlexibleSpace();
            if (s.Chapter == 1)
            {
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Skip this step", GUILayout.Width(110f))) Story.Skip(world);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }

        private void DrawStoryCard(World world, StoryState s, StoryBeat beat, string text, float w, float h)
        {
            const float pw = 620f, inner = pw - 40f;
            bool first = s.Beat == 0;
            string title = first ? "Chapter " + s.Chapter + ": " + s.ChapterInfo.Title : SpeakerLabel(beat.Speaker);
            float ph = 30f + _headerStyle.CalcHeight(new GUIContent(title.Length > 0 ? title : " "), inner)
                + _labelStyle.CalcHeight(new GUIContent(text), inner) + 60f;
            var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(60f, (h - ph) * 0.4f), pw, ph));
            AnchorRect("panel:story", r);
            GUILayout.BeginArea(new Rect(r.x + 20f, r.y + 14f, r.width - 40f, r.height - 24f));
            if (title.Length > 0) GUILayout.Label(title, _headerStyle);
            if (first && beat.Speaker.Length > 0)
            {
                var old = GUI.color;
                TintText(GameSettings.Info);
                GUILayout.Label(beat.Speaker, _labelStyle);
                EndTint(old);
            }
            GUILayout.Label(text, _labelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            bool last = s.Chapter == Story.Chapters.Length && s.Beat == s.ChapterInfo.Beats.Length - 1;
            if (last && !world.Awakening.On && GUILayout.Button("Awaken this tank", GUILayout.Width(150f)))
            {
                // The story ends, the shop is kept as it is in its own save, and this tank starts to wake up.
                Story.Continue(world);
                GameSettings.AltRealityUnlocked = true;
                GameSettings.Save();
                runner.AwakenThisTank();
                tools.LastAction = runner.LastMessage;
            }
            if (GUILayout.Button(last ? "Keep playing" : "Continue", GUILayout.Width(120f))) Story.Continue(world);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
