using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The tool bar along the bottom: big picture buttons in labelled groups (Pick, Shape ground,
    /// Paint, Devices, Life, Tools), then sliders, views and the game's menus, then a line of help.
    /// Hovering a button shows a tip with what it does and its key. Rarely used things (New game,
    /// Files, Settings, Stats, Speed test) sit in the Menu button's pop-up list, with Quit beside it.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>The tool bar's width on a wide screen; narrower screens get the compact, folded bar.</summary>
        private const float BuildBarWidth = 1370f; // Phase 8 part 8 added Dig and Pack
        private const float BigButtonW = 54f, BigButtonH = 52f, CompactButtonW = 40f, CompactButtonH = 38f;
        // Where the tool bar is this frame. On a narrow screen (or with a big menu size) its picture buttons
        // drop their words and the rows fold, so none of them fall off the edges.
        private bool _buildBarFolded;
        private float _buildBarWidth = BuildBarWidth, _buildBarHeight = 140f, _buildBarTop, _screenW;

        /// <summary>Whether the Menu button's list (New game, Files, Settings...) is open.</summary>
        public bool ShowGameMenu;
        private Rect _gameMenuButton;

        private Texture2D[] _icons;
        private GUIStyle _bigTool, _bigToolWords, _smallTool, _groupCaption, _tipTitle, _tipBody;
        private int _toolStylesVersion = -1;
        private string _tip = "";

        private void LayoutBuildBar(float w, float h)
        {
            _buildBarFolded = w - 24f < BuildBarWidth;
            _buildBarWidth = _buildBarFolded ? w - 24f : BuildBarWidth;
            _buildBarHeight = _buildBarFolded ? 190f : 140f;
            BuildBarSpace = _buildBarHeight + 8f;
            _buildBarTop = h - _buildBarHeight - 8f;
            _screenW = w;
            _readoutY = h - BuildBarSpace - 8f - 28f;
            _legendY = _readoutY - 6f - 34f;
            bool legend = terrainView != null && terrainView.mode != TerrainViewMode.Normal;
            _highlightsBottom = (legend ? _legendY : _readoutY) - 8f;
        }

        /// <summary>The top of the tool bar, for panels that sit just above it.</summary>
        private float AboveBuildBar(float h) => h - BuildBarSpace;

        /// <summary>A button picture (made once, then kept).</summary>
        public Texture2D Icon(UiIcon icon)
        {
            if (_icons == null) _icons = new Texture2D[UiIcons.Count];
            int i = (int)icon;
            if (_icons[i] == null) _icons[i] = HudSkin.Tex(UiIcons.Draw(icon, 56));
            return _icons[i];
        }

        private void EnsureToolStyles()
        {
            if (_bigTool != null && _toolStylesVersion == HudSkin.Version) return;
            _toolStylesVersion = HudSkin.Version;
            _bigTool = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11, alignment = TextAnchor.LowerCenter, padding = new RectOffset(1, 1, 2, 4), clipping = TextClipping.Clip,
            };
            _bigToolWords = new GUIStyle(_bigTool) { alignment = TextAnchor.MiddleCenter, wordWrap = true, padding = new RectOffset(3, 3, 2, 2) };
            _smallTool = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(24, 6, 3, 3) };
            _groupCaption = new GUIStyle(_smallStyle) { fontSize = 10, font = HudSkin.BoldFont, padding = new RectOffset(3, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            _groupCaption.normal.textColor = HudSkin.Colour(HudSkin.Palette.Muted);
            _tipTitle = new GUIStyle(_labelStyle) { font = HudSkin.BoldFont, wordWrap = true };
            _tipBody = new GUIStyle(_smallStyle) { wordWrap = true };
        }

        /// <summary>A big picture button with its name underneath (or just the picture, folded). Returns its new on/off state.</summary>
        private bool BigToggle(bool on, UiIcon icon, string label, string tip, float width = 0f)
        {
            bool compact = _buildBarFolded;
            float w = width > 0f ? (compact ? Mathf.Min(width, 92f) : width) : (compact ? CompactButtonW : BigButtonW);
            float hgt = compact ? CompactButtonH : BigButtonH;
            var content = new GUIContent(compact && width <= 0f ? "" : label, tip);
            // Folded, a wide button with words (the species picker) shows just its words, in the middle.
            bool wordsOnly = compact && width > 0f;
            var style = wordsOnly ? _bigToolWords : _bigTool;
            var r = GUILayoutUtility.GetRect(content, style, GUILayout.Width(w), GUILayout.Height(hgt));
            bool result = GUI.Toggle(r, on, content, style);
            if (Event.current.type == EventType.Repaint && !wordsOnly)
            {
                float size = compact ? 26f : 28f;
                float top = compact && width <= 0f ? r.y + (r.height - size) * 0.5f : r.y + 4f;
                if (width > 0f) { size = 22f; top = r.y + 4f; }
                GUI.DrawTexture(new Rect(r.x + (r.width - size) * 0.5f, top, size, size), Icon(icon), ScaleMode.ScaleToFit);
            }
            return result;
        }

        /// <summary>A normal-height button with a small picture at the left (or only the picture when the words are empty).</summary>
        private bool SmallToggle(bool on, UiIcon icon, string label, string tip, float width)
        {
            var content = new GUIContent(label, tip);
            var style = _smallTool;
            var r = GUILayoutUtility.GetRect(content, style, GUILayout.Width(width));
            bool result = GUI.Toggle(r, on, content, style);
            if (Event.current.type == EventType.Repaint)
            {
                float size = 16f;
                float x = label.Length == 0 ? r.x + (r.width - size) * 0.5f : r.x + 5f;
                GUI.DrawTexture(new Rect(x, r.y + (r.height - size) * 0.5f, size, size), Icon(icon), ScaleMode.ScaleToFit);
            }
            return result;
        }

        private bool SmallButton(UiIcon icon, string label, string tip, float width) => SmallToggle(false, icon, label, tip, width);

        /// <summary>A small picture followed by words, for the top bar's numbers.</summary>
        private void IconLabel(UiIcon icon, string text, string tip, GUIStyle style, float width)
        {
            var content = new GUIContent(text, tip);
            var r = GUILayoutUtility.GetRect(content, style, GUILayout.Width(width));
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(r.x, r.y + (r.height - 16f) * 0.5f, 16f, 16f), Icon(icon), ScaleMode.ScaleToFit);
            GUI.Label(new Rect(r.x + 20f, r.y, r.width - 20f, r.height), content, style);
        }

        private void BeginGroup(string caption)
        {
            GUILayout.BeginVertical();
            if (!_buildBarFolded) GUILayout.Label(caption.ToUpperInvariant(), _groupCaption, GUILayout.Height(13f));
            GUILayout.BeginHorizontal();
        }

        private void EndGroup()
        {
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.Space(_buildBarFolded ? 6f : 10f);
        }

        private static string Tip(string title, string body) => title + "\n" + body;
        private static string Tip(string title, GameAction key, string body) => title + "  (" + GameSettings.KeyFor(key) + ")\n" + body;

        private void DrawBuildBar(float w, float h)
        {
            EnsureToolStyles();
            var r = Panel(new Rect((w - _buildBarWidth) * 0.5f, h - _buildBarHeight - 8f, _buildBarWidth, _buildBarHeight));
            GUILayout.BeginArea(new Rect(r.x + 8f, r.y + 6f, r.width - 16f, r.height - 12f));
            _anchorOrigin = new Vector2(r.x + 8f, r.y + 6f);
            var eco = runner.Sim.World.Economy;

            GUILayout.BeginHorizontal();
            BeginGroup("Pick");
            ToolButton(UiIcon.Select, "Select", Tip("Select", "Click a frog, device or building part to see it and change it."), Tool.Select);
            EndGroup();
            BeginGroup("Shape ground");
            ToolButton(UiIcon.Raise, "Raise", Tip("Raise", "Hold the left mouse button to pile up the ground."), Tool.Raise);
            ToolButton(UiIcon.Lower, "Lower", Tip("Lower", "Dig the ground down. Below the water line it makes a pool."), Tool.Lower);
            ToolButton(UiIcon.Smooth, "Smooth", Tip("Smooth", "Smooth out bumps and sharp edges."), Tool.Smooth);
            ToolButton(UiIcon.Lower, "Dig", Tip("Dig", "Dig a hole and heap the earth round its rim, like a real hole."), Tool.Dig);
            ToolButton(UiIcon.Smooth, "Pack", Tip("Pack", "Tamp the ground hard and flat. Frogs leave no prints on it."), Tool.Pack);
            EndGroup();
            BeginGroup("Paint");
            PaintButton(UiIcon.Soil, "Soil", Tip("Soil", "Plain earth. Holds a little damp."), GroundLayer.Soil);
            PaintButton(UiIcon.Moss, "Moss", Tip("Moss", "Keeps the air moist. Frogs love it."), GroundLayer.Moss);
            PaintButton(UiIcon.Sand, "Sand", Tip("Sand", "Dries the air out. Good for desert frogs."), GroundLayer.Sand);
            PaintButton(UiIcon.Rock, "Rock", Tip("Rock", "Dry and warm in the lamp's light."), GroundLayer.Rock);
            EndGroup();
            if (_buildBarFolded) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            BeginGroup("Devices");
            ToolButton(UiIcon.Heater, "Heater", Tip("Heater", "Warms the air around it, but dries it a little."), Tool.PlaceHeater);
            ToolButton(UiIcon.Mister, "Mister", Tip("Mister", "Sprays water on a timer and raises the humidity."), Tool.PlaceMister);
            ToolButton(UiIcon.Feeder, "Feeder", Tip("Feeder", "Lets out live crickets on a timer until it runs out."), Tool.PlaceFeeder);
            ToolButton(UiIcon.Controller, "Smart", Tip("Smart controller", "Sets every device on Smart to suit the frogs near it."), Tool.PlaceController);
            EndGroup();
            BeginGroup("Life");
            ToolButton(UiIcon.Frog, "Frog", Tip("Add a frog", "Click to add the species shown next to this. Two clicks make a pair."), Tool.AddFrog);
            // Which species "Frog" adds; click to switch to the next one.
            string speciesLabel = SpeciesCatalog.FrogOf(tools.FrogSpecies).ShortName
                + (!eco.SpeciesUnlocked(tools.FrogSpecies) ? " (locked)" : eco.Enabled ? " " + Economy.Format(Economy.FrogCost(tools.FrogSpecies)) : "");
            if (BigToggle(false, UiIcon.Species, speciesLabel, Tip("Species to add", "Click to switch to the next species, or pick one in the species book."), 128f)) tools.NextFrogSpecies();
            ToolButton(UiIcon.Crickets, "Crickets", Tip("10 crickets", "Click to let out ten house crickets for the frogs to hunt."), Tool.AddCrickets);
            EndGroup();
            BeginGroup("Tools");
            ToolButton(UiIcon.Remove, "Remove", Tip("Remove", "Click a device or building part to take it away."), Tool.Remove);
            bool build = BigToggle(ShowBuild, UiIcon.Build, "Build", Tip("Build", "Rocks, plants, walls, paths, playground rides and more."));
            if (build != ShowBuild) OpenBuildMenu(build);
            Anchor("build");
            var firstPerson = FirstPersonCamera.Instance;
            if (firstPerson != null)
            {
                bool walk = BigToggle(FirstPersonCamera.Active, UiIcon.Walk, "Walk in",
                    Tip("Walk in", GameAction.FirstPerson, "Walk around inside the tank as a frog or a builder."));
                if (walk != FirstPersonCamera.Active) firstPerson.SetActive(walk);
            }
            EndGroup();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Second row: brush, undo, views, saving and the tank's menus.
            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent("Brush", "Brush size: how wide raising, digging and painting reach."), _smallStyle, GUILayout.Width(38f));
            tools.BrushRadius = GUILayout.HorizontalSlider(tools.BrushRadius, ToolController.MinBrushRadius, ToolController.MaxBrushRadius, GUILayout.Width(90f));
            GUILayout.Label(new GUIContent("Strength", "How fast the ground rises or sinks."), _smallStyle, GUILayout.Width(52f));
            tools.BrushStrength = GUILayout.HorizontalSlider(tools.BrushStrength, 0.05f, 1f, GUILayout.Width(90f));
            GUILayout.Space(8f);
            GUI.enabled = tools.History != null && tools.History.UndoCount > 0;
            if (SmallButton(UiIcon.Undo, "", Tip("Undo", "Ctrl+Z takes back the last change."), 34f)) tools.Undo();
            GUI.enabled = tools.History != null && tools.History.RedoCount > 0;
            if (SmallButton(UiIcon.Redo, "", Tip("Redo", "Ctrl+Y puts it back again."), 34f)) tools.Redo();
            GUI.enabled = true;
            GUILayout.Space(8f);
            ViewButton(UiIcon.Ground, "Ground", Tip("Ground view", "Shows the tank as it looks."), TerrainViewMode.Normal);
            ViewButton(UiIcon.Heat, "Heat", Tip("Heat view", "Colours the ground by how warm the air is, including cool pockets under plants and warmth round heaters."), TerrainViewMode.Temperature);
            ViewButton(UiIcon.Humidity, "Humidity", Tip("Humidity view", "Colours the ground by how damp the air is, including damp pockets under plants."), TerrainViewMode.Humidity);
            if (_buildBarFolded) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            else GUILayout.Space(8f);
            // Buttons for the F-key shortcuts, because many laptops use F keys for volume,
            // brightness and so on unless you also hold Fn.
            if (SmallButton(UiIcon.Save, "Save", Tip("Quick save", GameAction.QuickSave, "Saves the tank."), 66f)) runner.QuickSave();
            Anchor("save");
            if (SmallButton(UiIcon.Load, "Load", Tip("Quick load", GameAction.QuickLoad, "Goes back to your last quick save. Autosaves are in Menu, Files."), 66f)) runner.QuickLoad();
            GUILayout.Space(8f);
            bool population = SmallToggle(ShowPopulation, UiIcon.Frogs, "Frogs", Tip("Frogs", "Every frog in the tank, by species, with their families."), 74f);
            if (population != ShowPopulation)
            {
                ShowPopulation = population;
                if (population && ShowBuild) OpenBuildMenu(false);
                if (population) { ShowMoney = false; ShowHealth = false; ShowRequests = false; }
            }
            Anchor("frogs");
            bool health = SmallToggle(ShowHealth, UiIcon.Health, "Health", Tip("Tank health", GameAction.HealthScreen, "How happy the frogs are, and what to fix."), 78f);
            if (health != ShowHealth) OpenHealth(health);
            Anchor("health");
            ShowSpeciesBook = SmallToggle(ShowSpeciesBook, UiIcon.Species, "Species", Tip("Species book", "Every species, hybrid and mutation you have found."), 86f);
            Anchor("species");
            GUILayout.Space(8f);
            bool menu = SmallToggle(ShowGameMenu, UiIcon.Menu, "Menu", Tip("Menu", "New game, files, settings, stats, the speed test and quit."), 74f);
            if (Event.current.type == EventType.Repaint)
            {
                var last = GUILayoutUtility.GetLastRect();
                _gameMenuButton = new Rect(last.x + _anchorOrigin.x, last.y + _anchorOrigin.y, last.width, last.height);
            }
            if (menu != ShowGameMenu) ShowGameMenu = menu;
            if (SmallButton(UiIcon.Quit, "Quit", Tip("Quit", "Close the game. It asks first."), 66f)) OpenQuit(true);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // How to use the current tool. What the last command did now pops up as a note above the bar.
            GUILayout.Label(Hint(), _smallStyle);
            if (GUI.tooltip.Length > 0) _tip = GUI.tooltip;
            GUILayout.EndArea();
        }

        private void ToolButton(UiIcon icon, string label, string tip, Tool tool)
        {
            bool on = tools.CurrentTool == tool;
            if (BigToggle(on, icon, label, tip) && !on) tools.SetTool(tool);
        }

        private void PaintButton(UiIcon icon, string label, string tip, GroundLayer layer)
        {
            bool on = tools.CurrentTool == Tool.Paint && tools.PaintLayer == layer;
            if (BigToggle(on, icon, label, tip) && !on)
            {
                tools.SetTool(Tool.Paint);
                tools.PaintLayer = layer;
            }
        }

        private void ViewButton(UiIcon icon, string label, string tip, TerrainViewMode mode)
        {
            if (terrainView == null) return;
            bool on = terrainView.mode == mode;
            if (SmallToggle(on, icon, label, tip, label.Length > 6 ? 90f : 78f) && !on) terrainView.mode = mode;
        }

        /// <summary>The Menu button's pop-up list, just above the button.</summary>
        private void DrawGameMenu()
        {
            if (!ShowGameMenu) return;
            const float pw = 190f, row = 28f;
            int rows = 5 + (overlay != null ? 1 : 0) + (benchmark != null ? 1 : 0);
            float ph = 16f + rows * row;
            // Above the tool bar (not over its buttons), lined up with the Menu button.
            float top = _buildBarTop - ph - 8f;
            var r = Panel(new Rect(Mathf.Min(_gameMenuButton.x, _screenW - pw - 12f), top, pw, ph));
            // A click anywhere else closes the list (and still does what it was meant to do).
            var e = Event.current;
            if (e.type == EventType.MouseDown && !r.Contains(e.mousePosition) && !_gameMenuButton.Contains(e.mousePosition)) ShowGameMenu = false;
            GUILayout.BeginArea(new Rect(r.x + 8f, r.y + 8f, r.width - 16f, r.height - 16f));
            if (MenuItem(UiIcon.NewGame, "New game", Tip("New game", "Start a new tank, story or scenario."))) { ShowGameMenu = false; OpenNewGame(true); }
            if (MenuItem(UiIcon.Files, "Files", Tip("Files", "Open autosaves, and share maps, species and blueprints with friends."))) { ShowGameMenu = false; OpenFiles(true); }
            if (MenuItem(UiIcon.Settings, "Settings (" + GameSettings.KeyFor(GameAction.SettingsWindow) + ")", Tip("Settings", "Menu style and size, camera, sound and keys."))) { ShowGameMenu = false; OpenSettings(true); }
            if (MenuItem(UiIcon.Album, "Camera (" + GameSettings.KeyFor(GameAction.Photo) + ")", Tip("Camera", "Frame a shot of your frogs. Each photo gets stars and fills the photo journal."))) { ShowGameMenu = false; OpenSnapMode(true); }
            if (overlay != null && MenuItem(UiIcon.Stats, "Stats (" + GameSettings.KeyFor(GameAction.StatsOverlay) + ")", Tip("Stats", "Numbers for the curious: frame rate, frogs, insects.")))
            { ShowGameMenu = false; overlay.visible = !overlay.visible; }
            if (benchmark != null)
            {
                GUI.enabled = !benchmark.Running;
                if (MenuItem(UiIcon.SpeedTest, "Speed test (" + GameSettings.KeyFor(GameAction.SpeedTest) + ")", Tip("Speed test", "Checks how many frogs this computer can run smoothly."))) { ShowGameMenu = false; benchmark.Begin(); }
                GUI.enabled = true;
            }
            if (MenuItem(UiIcon.Quit, "Quit", Tip("Quit", "Close the game. It asks first."))) OpenQuit(true);
            if (GUI.tooltip.Length > 0) _tip = GUI.tooltip;
            GUILayout.EndArea();
        }

        private bool MenuItem(UiIcon icon, string label, string tip) => SmallButton(icon, label, tip, 174f);

        /// <summary>The tip for the button under the mouse, in a small panel beside it.</summary>
        private void DrawTooltip(float w, float h)
        {
            if (Event.current.type != EventType.Repaint) { if (Event.current.type == EventType.Layout) _tip = ""; return; }
            if (string.IsNullOrEmpty(_tip)) return;
            int split = _tip.IndexOf('\n');
            string title = split >= 0 ? _tip.Substring(0, split) : _tip;
            string body = split >= 0 ? _tip.Substring(split + 1) : "";
            const float tw = 250f;
            float th = 14f + _tipTitle.CalcHeight(new GUIContent(title), tw - 20f) + (body.Length > 0 ? _tipBody.CalcHeight(new GUIContent(body), tw - 20f) : 0f);
            var m = Event.current.mousePosition;
            float x = Mathf.Clamp(m.x + 14f, 8f, w - tw - 8f);
            float y = m.y - th - 12f;
            if (y < 8f) y = m.y + 24f;
            var r = new Rect(x, y, tw, th);
            GUI.Box(r, GUIContent.none, _panelStyle);
            float ty = r.y + 7f, hh = _tipTitle.CalcHeight(new GUIContent(title), tw - 20f);
            GUI.Label(new Rect(r.x + 10f, ty, tw - 20f, hh), title, _tipTitle);
            if (body.Length > 0) GUI.Label(new Rect(r.x + 10f, ty + hh, tw - 20f, th - hh - 14f), body, _tipBody);
        }
    }
}
