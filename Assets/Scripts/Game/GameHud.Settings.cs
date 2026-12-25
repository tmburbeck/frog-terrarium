using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Settings window (Settings button or F1): menu size, colour-blind colours, high-contrast
    /// menus, camera speeds, and every key. Settings are kept on this computer, not in saves.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the Settings window is showing.</summary>
        public bool ShowSettings;
        private Vector2 _keysScroll, _settingsScroll;
        private string _settingsMessage = "";
        /// <summary>The key being set: which action and which of its two keys (-1 = none).</summary>
        private GameAction _captureAction;
        private int _captureSlot = -1;

        /// <summary>The menu size being dragged: it only takes effect when the slider is let go, so the window does not move under the mouse.</summary>
        private float _uiScaleDraft = -1f;

        private static readonly string[] MenuStyleNames =
            { UiPalette.NameOf(UiTheme.MossGlass), UiPalette.NameOf(UiTheme.FieldJournal), UiPalette.NameOf(UiTheme.LabConsole) };
        private static readonly string[] LensNames = { "Normal", "Macro", "Tilt-shift" };

        public void OpenSettings(bool open)
        {
            if (!open && ShowSettings) GameSettings.Save();
            ShowSettings = open;
            StopCapture();
            _settingsMessage = "";
            _uiScaleDraft = -1f;
            if (open) { ShowNewGame = false; ShowFiles = false; }
        }

        private void OnApplicationQuit()
        {
            if (ShowSettings) GameSettings.Save();
        }

        private void StopCapture()
        {
            _captureSlot = -1;
            GameSettings.Capturing = false;
        }

        /// <summary>While a key is being set, the next key pressed is taken (Esc cancels, Backspace clears).</summary>
        private void HandleCaptureKey()
        {
            if (_captureSlot < 0) return;
            var e = Event.current;
            if (e.type != EventType.KeyDown || e.keyCode == KeyCode.None) return;
            if (e.keyCode == KeyCode.Escape) _settingsMessage = "Nothing changed.";
            else if (e.keyCode == KeyCode.Backspace)
            {
                GameSettings.Keys.Clear(_captureAction, _captureSlot);
                _settingsMessage = KeyBindings.Name(_captureAction) + ": key cleared.";
            }
            else _settingsMessage = GameSettings.Keys.Set(_captureAction, _captureSlot, e.keyCode);
            e.Use();
            StopCapture();
            GameSettings.Save();
        }

        private static readonly string[] SettingsTabs = { "Look", "Camera", "Sound", "Keys", "Help and testing" };
        private int _settingsTab;
        /// <summary>Which page of Settings is open (0 look, 1 camera, 2 sound, 3 keys, 4 help and testing).</summary>
        public int SettingsTab { get => _settingsTab; set => _settingsTab = value; }

        private void DrawSettings(float w, float h)
        {
            HandleCaptureKey();
            const float pw = 640f;
            float ph = Mathf.Min(620f, h - 110f - BelowTopBar);
            var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(BelowTopBar, (h - ph) * 0.5f - 40f), pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 10f, r.width - 24f, r.height - 20f));
            if (TitleRow("Settings")) OpenSettings(false);
            int tab = GUILayout.Toolbar(_settingsTab, SettingsTabs);
            if (tab != _settingsTab) { _settingsTab = tab; StopCapture(); _settingsScroll = Vector2.zero; }
            GUILayout.Space(8f);
            if (_settingsTab == 3) SettingsKeys();
            else
            {
                // Each page scrolls, in case the menus are big or the screen small.
                _settingsScroll = GUILayout.BeginScrollView(_settingsScroll);
                if (_settingsTab == 0) SettingsLook();
                else if (_settingsTab == 1) SettingsCamera();
                else if (_settingsTab == 2) SettingsSound();
                else SettingsHelp();
                GUILayout.EndScrollView();
            }

            GUILayout.FlexibleSpace();
            if (_settingsMessage.Length > 0) GUILayout.Label(_settingsMessage, _smallStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Settings are kept on this computer, not in your saves.   Version " + Application.version, _smallStyle);
            GUILayout.FlexibleSpace();
            if (_settingsTab <= 2 && GUILayout.Button("Reset look, camera and sound", GUILayout.Width(220f)))
            {
                GameSettings.ResetDisplayAndCamera();
                _uiScaleDraft = -1f; // or the size slider would put the old size straight back
                GameSettings.Save();
                _settingsMessage = "Look, camera and sound are back to normal.";
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>Menu style and size, colours, graphics, the room and night in the tank.</summary>
        private void SettingsLook()
        {
            GUILayout.Label("Menu style", _smallStyle);
            GameSettings.MenuStyle = (UiTheme)GUILayout.Toolbar((int)GameSettings.MenuStyle, MenuStyleNames);
            GameSettings.LabMenusWhenAwake = GUILayout.Toggle(GameSettings.LabMenusWhenAwake, " Lab console menus in an awakened tank (Alternative reality)");
            GUILayout.Space(4f);
            if (_uiScaleDraft < 0f) _uiScaleDraft = GameSettings.UiScale;
            _uiScaleDraft = SettingSlider("Menu and text size", _uiScaleDraft, GameSettings.MinUiScale, GameSettings.MaxUiScale, 0.05f);
            // Not in the Layout pass: the screen must not change size between laying out the menus and drawing them.
            if (Event.current.type != EventType.Layout && GUIUtility.hotControl == 0
                && !Mathf.Approximately(_uiScaleDraft, GameSettings.UiScale)) GameSettings.UiScale = _uiScaleDraft;
            GameSettings.ColourBlind = GUILayout.Toggle(GameSettings.ColourBlind, " Colour-blind friendly colours");
            GUILayout.Label("Good and bad show as blue and orange instead of green and red, in menus, bars and the heat view.", _smallStyle);
            GameSettings.HighContrast = GUILayout.Toggle(GameSettings.HighContrast, " High-contrast menus");
            GUILayout.Label("Solid dark menus with brighter, bolder text.", _smallStyle);
            GameSettings.MenuMotion = GUILayout.Toggle(GameSettings.MenuMotion, " Menus slide in");
            GUILayout.Label("Menus glide into place as they open. Switch off for menus that simply appear.", _smallStyle);
            GameSettings.DepthOfField = GUILayout.Toggle(GameSettings.DepthOfField, " Camera focus blur");
            GUILayout.Label("Lets the Macro and Tilt-shift lenses blur what is not in focus. The Normal lens keeps the whole tank sharp.", _smallStyle);
            GUILayout.Label("Camera lens (" + GameSettings.KeyFor(GameAction.MacroLens) + ")", _smallStyle);
            GameSettings.Lens = (LensMode)GUILayout.Toolbar((int)GameSettings.Lens, LensNames);
            GUILayout.Label("Macro keeps only a thin slice sharp, like a close-up photo of a real frog. Tilt-shift makes the tank look like a tiny model. Both need Camera focus blur.", _smallStyle);
            bool rich = GUILayout.Toggle(GameSettings.HighDetail, " High detail");
            if (rich != GameSettings.HighDetail) { GameSettings.HighDetail = rich; GraphicsSafety.Apply(Camera.main); }
            GUILayout.Label("The glass gently bends what is behind it at its edges, light ripples on the ground under water, the focus blur is rounder, "
                + "edges are smoother (4x instead of 2x) and far shadows sharper. "
                + "Off by default on Snapdragon (ARM) laptops, where it costs smoothness.", _smallStyle);
            GameSettings.AutoSharpness = GUILayout.Toggle(GameSettings.AutoSharpness, " Stay smooth on slower computers");
            GUILayout.Label("When frames get slow, the picture is drawn a little smaller and the soft corner shading and High detail pause, "
                + "until there is room again. Now: " + (AutoSharpness.Step == 0 ? "full quality" : Mathf.RoundToInt(AutoSharpness.Scale * 100f) + "% size" + (AutoSharpness.EffectsOff ? ", effects paused" : "")) + ".", _smallStyle);
            bool simple = GraphicsSafety.Level >= GraphicsSafety.Simple;
            bool wantSimple = GUILayout.Toggle(simple, " Simple graphics");
            if (wantSimple != simple) GraphicsSafety.Level = wantSimple ? GraphicsSafety.Simple : GraphicsSafety.Full;
            GUILayout.Label("Turns off the camera effects for graphics chips that struggle. Now: " + GraphicsSafety.LevelName(GraphicsSafety.Level) + ".", _smallStyle);
            GUILayout.Space(4f);
            GameSettings.Decorations = GUILayout.Toggle(GameSettings.Decorations, " Seasonal decorations");
            GUILayout.Label("The room behind the glass follows your computer's clock and calendar: day and night, and the seasons. "
                + "Each tank's room and back wall are chosen in the Build menu's Tank tab.", _smallStyle);
            GUILayout.Label("Night in the tank", _smallStyle);
            GameSettings.TankNight = GUILayout.Toolbar(GameSettings.TankNight, GameSettings.TankNightNames);
            GameSettings.NightDims = GUILayout.Toggle(GameSettings.NightDims, " The tank lamp dims at night");
            GUILayout.Label("After dark, lamp posts, path lights and string lights glow and insects gather round them. "
                + "Always night is handy for trying out lights in the daytime.", _smallStyle);
            GameSettings.FrogHours = GUILayout.Toggle(GameSettings.FrogHours, " Animals keep day and night hours");
            GUILayout.Label("Like the real animals, most tree frogs and the crickets doze or hide by day and come out at night, "
                + "while fire-bellied toads and dart frogs are about by day. Pick Always night to watch the night frogs at their busiest.", _smallStyle);
        }

        /// <summary>How fast the camera turns, moves and zooms.</summary>
        private void SettingsCamera()
        {
            GameSettings.OrbitSpeed = SettingSlider("Turn speed", GameSettings.OrbitSpeed, GameSettings.MinSpeed, GameSettings.MaxSpeed, 0.05f);
            GameSettings.PanSpeed = SettingSlider("Move speed", GameSettings.PanSpeed, GameSettings.MinSpeed, GameSettings.MaxSpeed, 0.05f);
            GameSettings.ZoomSpeed = SettingSlider("Zoom speed", GameSettings.ZoomSpeed, GameSettings.MinSpeed, GameSettings.MaxSpeed, 0.05f);
            GameSettings.ZoomToPointer = GUILayout.Toggle(GameSettings.ZoomToPointer, " Zoom toward the mouse pointer");
            GUILayout.Label("Off zooms on the middle of the screen. Either way, double-click a frog or a spot with the Select tool to centre on it, "
                + "or double-click outside the tank to see all of it.", _smallStyle);
            GameSettings.InvertY = GUILayout.Toggle(GameSettings.InvertY, " Invert up and down when turning");
        }

        /// <summary>Volume, background sounds, music and menu sounds.</summary>
        private void SettingsSound()
        {
            GameSettings.Volume = SettingSlider("Volume", GameSettings.Volume, 0f, 1f, 0.05f);
            GameSettings.Ambience = SettingSlider("Background", GameSettings.Ambience, 0f, 1f, 0.05f);
            GameSettings.Music = SettingSlider("Music", GameSettings.Music, 0f, 1f, 0.05f);
            GUILayout.Label("Calm pieces made up for your tank, with short breaks between them. An awakened tank plays electro, techno and drum & bass. Set to 0 for no music.", _smallStyle);
            GameSettings.MenuSounds = GUILayout.Toggle(GameSettings.MenuSounds, " Menu sounds");
            GUILayout.Label("A soft tap when you press a button, a chime when money comes in, a bonk when something can't be done.", _smallStyle);
        }

        /// <summary>Playtest stats, crash reports and the tutorial.</summary>
        private void SettingsHelp()
        {
            GUILayout.Label("Helping test the game", _labelStyle);
            GameSettings.ShareStats = GUILayout.Toggle(GameSettings.ShareStats, " Record playtest stats");
            GUILayout.Label("A line of numbers about your tank every game minute, saved as a spreadsheet on this computer. "
                + "Nothing is sent anywhere; share the file if you want to help balance the game.", _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Playtest stats folder", GUILayout.Width(150f))) Diagnostics.OpenFolder(Diagnostics.PlaytestFolder);
            if (GUILayout.Button("Crash reports folder", GUILayout.Width(150f))) Diagnostics.OpenFolder(Diagnostics.CrashFolder);
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
            GUILayout.Label("Tutorial", _labelStyle);
            GameSettings.Tips = GUILayout.Toggle(GameSettings.Tips, " Show tips when something new unlocks");
            GUILayout.Label("Short spotlight tips point at the right button. The ? button at the top replays any of them.", _smallStyle);
            bool unlocked = GUILayout.Toggle(GameSettings.AltRealityUnlocked, " Alternative reality unlocked");
            if (unlocked != GameSettings.AltRealityUnlocked) GameSettings.AltRealityUnlocked = unlocked;
            GUILayout.Label("Finishing the story unlocks it. Tick it to try it early: \"Awaken this tank\" then shows in the Money menu.", _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Restart tutorial", GUILayout.Width(130f)))
            {
                RestartTutorial();
                _settingsMessage = "The tutorial starts again from the first step.";
            }
            if (TutorialState != null && TutorialState.Hidden && !TutorialState.Finished && GUILayout.Button("Show tutorial", GUILayout.Width(110f)))
            {
                TutorialState.Hidden = false;
                SaveTutorial();
            }
            if (GUILayout.Button("Show all tips again", GUILayout.Width(150f)))
            {
                ForgetGuides();
                _settingsMessage = "Every tip will show again when its moment comes.";
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>Every key, two per action.</summary>
        private void SettingsKeys()
        {
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Reset keys", GUILayout.Width(100f)))
            {
                GameSettings.Keys.ResetAll();
                StopCapture();
                GameSettings.Save();
                _settingsMessage = "All keys are back to how the game starts.";
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Click a key, then press the new one. Esc cancels, Backspace clears it.", _smallStyle);
            _keysScroll = GUILayout.BeginScrollView(_keysScroll);
            var keys = GameSettings.Keys;
            foreach (var a in KeyBindings.Actions)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(KeyBindings.Name(a), _smallStyle, GUILayout.Width(200f));
                for (int s = 0; s < KeyBindings.Slots; s++)
                {
                    bool waiting = _captureSlot == s && _captureAction == a;
                    if (GUILayout.Button(waiting ? "press a key" : KeyBindings.KeyName(keys.Get(a, s)), GUILayout.Width(92f)))
                    {
                        GUIUtility.keyboardControl = 0;
                        _captureAction = a;
                        _captureSlot = s;
                        GameSettings.Capturing = true;
                        _settingsMessage = "Press the new key for " + KeyBindings.Name(a) + ".";
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Always the same: Esc (back to Select), Shift (turn the other way), Ctrl+Z and Ctrl+Y (undo and redo), "
                + "right mouse (turn the camera), middle mouse (move it) and the scroll wheel (zoom), double-click (centre the camera).", _smallStyle);
            GUILayout.EndScrollView();
        }

        /// <summary>A labelled slider that shows its value as a percentage and moves in steps.</summary>
        private float SettingSlider(string label, float value, float min, float max, float step)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _smallStyle, GUILayout.Width(130f));
            float v = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(150f));
            v = Mathf.Round(v / step) * step;
            GUILayout.Label(Mathf.RoundToInt(v * 100f) + "%", _smallStyle, GUILayout.Width(50f));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
