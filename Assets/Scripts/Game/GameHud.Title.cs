using System.IO;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The title screen: the "Time for Frog" sign over the live tank, which the camera slowly circles,
    /// with Continue (the last quick save), New game, Play this tank, Settings and Quit. It shows once
    /// when the game starts (not when tests run in batch mode) and is only drawn: nothing is saved.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the title screen is up.</summary>
        public bool ShowTitle;
        private static bool _titleShownThisRun;
        private GUIStyle _logoStyle, _logoShadow, _taglineStyle, _titleButton;
        private int _titleStylesVersion = -1;
        private float _titleOpenedAt;

        /// <summary>How fast the camera circles the tank behind the title (degrees a second).</summary>
        private const float TitleSpin = 4f;

        private void Start()
        {
            // Once per run, and never in automated test runs (they have no one to press Play).
            if (!_titleShownThisRun && !Application.isBatchMode) OpenTitle(true);
        }

        public void OpenTitle(bool open)
        {
            ShowTitle = open;
            if (open)
            {
                _titleShownThisRun = true;
                _titleOpenedAt = Time.unscaledTime;
                ShowGameMenu = false;
            }
        }

        private void EnsureTitleStyles()
        {
            if (_titleStylesVersion == HudSkin.Version && _logoStyle != null) return;
            _titleStylesVersion = HudSkin.Version;
            _logoStyle = new GUIStyle(HudSkin.Title ?? _headerStyle) { font = HudSkin.TitleFont, fontSize = 76, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            _logoStyle.normal.textColor = HudSkin.Colour(UiIcons.Ink);
            _logoShadow = new GUIStyle(_logoStyle);
            _logoShadow.normal.textColor = new Color(0.43f, 0.75f, 0.29f); // leaf green, peeking out behind the ink
            _taglineStyle = new GUIStyle(_labelStyle) { fontSize = 18, alignment = TextAnchor.MiddleCenter, font = HudSkin.BoldFont };
            _taglineStyle.normal.textColor = HudSkin.Colour(UiIcons.Ink.WithAlpha(0.75f));
            _titleButton = new GUIStyle(GUI.skin.button) { fontSize = 18, font = HudSkin.BoldFont, fixedHeight = 44f, imagePosition = ImagePosition.ImageLeft };
        }

        private void DrawTitle(World world, float w, float h)
        {
            EnsureTitleStyles();
            EnsureBookStyles();
            EnsureToolStyles(); // for the tips
            var orbit = Orbit;
            if (orbit != null && Event.current.type == EventType.Repaint) orbit.yaw += TitleSpin * Time.unscaledDeltaTime;

            // Fade in.
            float t = Mathf.Clamp01((Time.unscaledTime - _titleOpenedAt) / 0.6f);
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * t);

            // The sign: a pale paper board with the name, a frog peeking over the top and a tagline.
            const float sw = 640f, sh = 230f;
            var sign = new Rect((w - sw) * 0.5f, Mathf.Max(30f, h * 0.16f), sw, sh);
            var oldBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.98f, 0.95f, 0.86f);
            GUI.Box(sign, GUIContent.none, _bookCard);
            GUI.backgroundColor = oldBg;
            var face = SpeciesFace(0, 0, 0f, 0);
            GUI.DrawTexture(new Rect(sign.x + 26f, sign.y - 58f, 116f, 116f), face, ScaleMode.ScaleToFit);
            var red = SpeciesFace(1, 0, 0f, 0);
            GUI.DrawTexture(new Rect(sign.xMax - 112f, sign.yMax - 100f, 92f, 92f), red, ScaleMode.ScaleToFit);
            var logo = new Rect(sign.x, sign.y + 38f, sign.width, 100f);
            GUI.Label(new Rect(logo.x + 3f, logo.y + 4f, logo.width, logo.height), "Time for Frog", _logoShadow);
            GUI.Label(logo, "Time for Frog", _logoStyle);
            GUI.Label(new Rect(sign.x, sign.y + 140f, sign.width, 30f), "Build a tank. Raise frogs. Watch what happens.", _taglineStyle);

            // The buttons.
            const float bw = 300f;
            float bx = (w - bw) * 0.5f, by = sign.yMax + 44f;
            var r = Panel(new Rect(bx - 16f, by - 14f, bw + 32f, 5 * 52f + 20f));
            GUILayout.BeginArea(new Rect(r.x + 16f, r.y + 14f, bw, r.height - 20f));
            bool canContinue = runner != null && File.Exists(runner.QuickSavePath);
            GUI.enabled = canContinue;
            if (GUILayout.Button(new GUIContent("  Continue", Icon(UiIcon.Load), canContinue ? "Continue\nPick up your last saved tank." : "Continue\nNo saved tank yet."), _titleButton))
            {
                runner.QuickLoad();
                tools.LastAction = runner.LastMessage;
                OpenTitle(false);
            }
            GUI.enabled = true;
            GUILayout.Space(8f);
            if (GUILayout.Button(new GUIContent("  New game", Icon(UiIcon.NewGame), "New game\nChoose a tank, a biome, a story or a challenge."), _titleButton))
            {
                OpenTitle(false);
                OpenNewGame(true);
            }
            GUILayout.Space(8f);
            if (GUILayout.Button(new GUIContent("  Play this tank", Icon(UiIcon.Frog), "Play this tank\nStart with the tank you see here."), _titleButton))
                OpenTitle(false);
            GUILayout.Space(8f);
            if (GUILayout.Button(new GUIContent("  Settings", Icon(UiIcon.Settings), "Settings\nMenu style, sound, camera and keys."), _titleButton))
            {
                OpenTitle(false);
                OpenSettings(true);
            }
            GUILayout.Space(8f);
            if (GUILayout.Button(new GUIContent("  Quit", Icon(UiIcon.Remove), "Quit\nClose the game. Your last quick save stays."), _titleButton))
                Application.Quit();
            if (GUI.tooltip.Length > 0) _tip = GUI.tooltip;
            GUILayout.EndArea();

            DrawShadowed(new Rect(0f, h - 30f, w, 22f), "Version " + Application.version, _smallStyle, true);
            GUI.color = old;
        }
    }
}
