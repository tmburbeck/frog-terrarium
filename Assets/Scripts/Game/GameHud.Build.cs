using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Build menu (parts, grid or free placement, turning, size and colour, blueprints) and the
    /// inspector for a selected part.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the Build menu is showing.</summary>
        public bool ShowBuild;

        private Vector2 _buildScroll;
        private string _blueprintName = "My build";
        private List<string> _savedBlueprints;
        private float _hue, _saturation, _brightness = 0.5f;
        private string _partMessage = "";
        private readonly System.Random _colourDice = new System.Random();

        /// <summary>A palette of natural and bright colours; the sliders reach any other colour.</summary>
        private static readonly Color32[] Palette =
        {
            new Color32(130, 125, 118, 255), new Color32(80, 78, 74, 255), new Color32(196, 170, 120, 255), new Color32(110, 75, 45, 255),
            new Color32(60, 130, 55, 255), new Color32(150, 190, 70, 255), new Color32(235, 235, 225, 255), new Color32(30, 30, 32, 255),
            new Color32(200, 60, 50, 255), new Color32(235, 160, 40, 255), new Color32(70, 120, 210, 255), new Color32(160, 80, 190, 255),
        };

        public void OpenBuildMenu(bool open)
        {
            ShowBuild = open;
            if (open)
            {
                ShowPopulation = false;
                ShowMoney = false;
                ShowHealth = false;
                ShowRequests = false;
                if (!tools.IsPlacing) tools.ChooseBuildPart(tools.BuildKind);
                _savedBlueprints = null; // read the folder again
            }
            else if (tools.IsPlacing || tools.CurrentTool == Tool.SculptWall) tools.SetTool(Tool.Select);
        }

        private void DrawBuildMenu(World world, float h)
        {
            const float pw = 380f;
            float ph = Mathf.Min(720f, _highlightsBottom - BelowTopBar);
            var r = Panel(new Rect(12f, BelowTopBar, pw, ph));
            AnchorRect("panel:build", r);
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Build", _headerStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(world.Parts.Count + " / " + PartStore.MaxParts + " parts", _smallStyle);
            if (HudSkin.CloseButton()) OpenBuildMenu(false);
            GUILayout.EndHorizontal();
            int tab = GUILayout.Toolbar(_buildTab, BuildTabs);
            if (tab != _buildTab) { _buildTab = tab; _buildScroll = Vector2.zero; }
            GUILayout.Space(4f);
            _buildScroll = GUILayout.BeginScrollView(_buildScroll);
            if (_buildTab == 1) DrawTankSection(world);
            else if (_buildTab == 2) DrawBlueprintSection(world);
            else DrawPartsTab(world);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static readonly string[] BuildTabs = { "Parts", "Tank", "Blueprints" };
        private int _buildTab;
        /// <summary>Which page of the Build menu is open (0 parts, 1 tank, 2 blueprints).</summary>
        public int BuildTab { get => _buildTab; set => _buildTab = value; }

        private readonly string[] _rowLabels = new string[3];

        private static string PartLabel(World world, PartInfo part)
        {
            if (!world.Economy.PartUnlocked(part.Kind)) return part.Name + (ExpeditionBoard.IsFind(part.Kind) ? " (not found)" : " (locked)");
            return world.Economy.Enabled ? part.Name + " " + Economy.Format(part.Cost) : part.Name;
        }

        /// <summary>The theme whose pieces the Parts tab shows, or -1 for the list of themes.</summary>
        private int _buildTheme = -1;
        private string _findText = "";
        private List<PartKind> _found = new List<PartKind>();
        /// <summary>The piece in hand the last time the Parts tab was drawn, to notice when it was picked elsewhere.</summary>
        private PartKind _pieceShown = PartKind.Rock;

        /// <summary>Which theme the Parts tab shows (see <see cref="BuildThemes"/>), or -1 for the list of themes.</summary>
        public int BuildThemeOpen { get => _buildTheme; set => OpenTheme(value); }

        private void OpenTheme(int theme)
        {
            _buildTheme = theme;
            _findText = "";
            _buildScroll = Vector2.zero;
            GUIUtility.keyboardControl = 0; // leave the Find box, so the keys work on the tank again
        }

        /// <summary>Turns the Parts tab to the theme a piece is in.</summary>
        private void ShowPiece(PartKind kind)
        {
            _buildTab = 0;
            _pieceShown = kind;
            OpenTheme(BuildThemes.Of(kind));
        }

        /// <summary>The Find box and the themes, or one theme's pieces with how the next one is placed.</summary>
        private void DrawPartsTab(World world)
        {
            // Picked with the hotbar or the copy key: turn to its page.
            if (Event.current.type == EventType.Layout && tools.BuildKind != _pieceShown) ShowPiece(tools.BuildKind);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Find", _labelStyle, GUILayout.Width(40f));
            string typed = GUILayout.TextField(_findText, 30, GUILayout.Width(220f));
            if (typed != _findText) { _findText = typed; _found = BuildThemes.Find(typed); }
            GUI.enabled = _findText.Length > 0;
            if (GUILayout.Button("Clear", GUILayout.Width(60f))) OpenTheme(_buildTheme);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);

            if (_findText.Trim().Length > 0)
            {
                if (_found.Count == 0) { GUILayout.Label("Nothing fits \"" + _findText.Trim() + "\". Try another word, such as bridge, light or church.", _smallStyle); return; }
                DrawPieces(world, _found);
            }
            else if (_buildTheme < 0) { DrawThemeList(world); return; }
            else
            {
                var theme = BuildThemes.All[_buildTheme];
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("< All themes", GUILayout.Width(110f))) OpenTheme(-1);
                GUILayout.Label(theme.Name, _labelStyle);
                GUILayout.EndHorizontal();
                DrawPieces(world, theme.Parts);
                string unlock = HowToUnlock(world, theme);
                if (unlock.Length > 0) GUILayout.Label(unlock, _smallStyle);
            }
            GUILayout.Space(4f);
            DrawPlacement(world);
        }

        /// <summary>Every theme as a button, two to a row: everyday pieces, then the landmark sets.</summary>
        private void DrawThemeList(World world)
        {
            var all = BuildThemes.All;
            int landmarks = System.Array.FindIndex(all, t => t.Landmark);
            GUILayout.Label("Everyday pieces", _labelStyle);
            DrawThemeButtons(world, 0, landmarks);
            GUILayout.Space(4f);
            GUILayout.Label("Landmarks", _labelStyle);
            DrawThemeButtons(world, landmarks, all.Length);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("In hand: " + Parts.Info(tools.BuildKind).Name, _smallStyle, GUILayout.Width(210f));
            if (GUILayout.Button("Size and colour", GUILayout.Width(130f))) ShowPiece(tools.BuildKind);
            GUILayout.EndHorizontal();
        }

        private void DrawThemeButtons(World world, int from, int to)
        {
            const float width = 172f;
            int inHand = BuildThemes.Of(tools.BuildKind);
            for (int k = from; k < to; k += 2)
            {
                for (int n = 0; n < 3; n++) _rowLabels[n] = n < 2 && k + n < to ? ThemeLabel(world, k + n) : null;
                float rowH = RowHeight(width, _rowLabels);
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 2 && j < to; j++)
                {
                    bool on = tools.CurrentTool == Tool.Build && inHand == j;
                    if (WrapToggle(on, _rowLabels[j - k], width, rowH) != on) OpenTheme(j);
                }
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>"Lights (4)", "Paths &amp; fences (4 of 9)" while some are locked, or "Old churches (locked)".</summary>
        private static string ThemeLabel(World world, int theme)
        {
            var t = BuildThemes.All[theme];
            int open = BuildThemes.UnlockedIn(world, theme);
            return t.Name + (open == t.Parts.Length ? " (" + open + ")" : open > 0 ? " (" + open + " of " + t.Parts.Length + ")"
                : ExpeditionBoard.IsFind(t.Parts[0]) ? " (none yet)" : " (locked)");
        }

        /// <summary>What to research (or where to look) for a theme's locked pieces.</summary>
        private static string HowToUnlock(World world, BuildTheme theme)
        {
            var needs = new List<string>();
            foreach (var kind in theme.Parts)
            {
                if (world.Economy.PartUnlocked(kind)) continue;
                if (ExpeditionBoard.IsFind(kind)) return "Frogs bring the missing ones home from expeditions (Goals menu).";
                string by = Economy.UnlockedBy(kind);
                if (!needs.Contains(by)) needs.Add(by);
            }
            if (needs.Count == 0) return "";
            string list = needs.Count == 1 ? needs[0] : string.Join(", ", needs.GetRange(0, needs.Count - 1)) + " and " + needs[needs.Count - 1];
            return "To unlock " + (BuildThemes.UnlockedIn(world, BuildThemes.Of(theme.Parts[0])) > 0 ? "the rest" : "these") + ", research " + list + " (Money menu).";
        }

        /// <summary>Buttons for these pieces, three to a row.</summary>
        private void DrawPieces(World world, IList<PartKind> kinds)
        {
            for (int k = 0; k < kinds.Count; k += 3)
            {
                for (int n = 0; n < 3; n++) _rowLabels[n] = k + n < kinds.Count ? PartLabel(world, Parts.Info(kinds[k + n])) : null;
                float rowH = RowHeight(110f, _rowLabels);
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 3 && j < kinds.Count; j++)
                {
                    bool on = tools.CurrentTool == Tool.Build && tools.BuildKind == kinds[j];
                    GUI.enabled = world.Economy.PartUnlocked(kinds[j]);
                    if (WrapToggle(on, _rowLabels[j - k], 110f, rowH) && !on)
                    {
                        tools.ChooseBuildPart(kinds[j]);
                        _pieceShown = kinds[j];
                        GUIUtility.keyboardControl = 0; // leave the Find box, so the keys turn the piece
                    }
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>What the piece in hand does, and how the next one is placed, sized, made and coloured.</summary>
        private void DrawPlacement(World world)
        {
            var info = Parts.Info(tools.BuildKind);
            GUILayout.Label(info.Name + ": " + info.Description + Effects(info)
                + (world.Economy.Enabled ? " Costs " + Economy.Format(Economy.PartCost(tools.BuildKind, tools.BuildScale, tools.BuildMaterial)) + " at this size." : ""), _smallStyle);
            GUILayout.Space(6f);

            // Placement.
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(tools.GridOn, "Grid", GUI.skin.button, GUILayout.Width(60f)) != tools.GridOn) tools.GridOn = !tools.GridOn;
            if (GUILayout.Toggle(!tools.GridOn, "Free", GUI.skin.button, GUILayout.Width(60f)) == tools.GridOn) tools.GridOn = !tools.GridOn;
            GUILayout.Label("(" + GameSettings.KeyFor(GameAction.ToggleGrid) + ")", _smallStyle, GUILayout.Width(28f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("<", GUILayout.Width(32f))) tools.Turn(-1);
            GUILayout.Label(Mathf.RoundToInt(tools.BuildRotation) + "°", _labelStyle, GUILayout.Width(44f));
            if (GUILayout.Button(">", GUILayout.Width(32f))) tools.Turn(1);
            GUILayout.Label("(" + GameSettings.KeyFor(GameAction.TurnPart) + ")", _smallStyle, GUILayout.Width(28f));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Size", _labelStyle, GUILayout.Width(44f));
            tools.BuildScale = Mathf.Round(GUILayout.HorizontalSlider(tools.BuildScale, Parts.MinScale, Parts.MaxScale, GUILayout.Width(200f)) * 20f) / 20f;
            GUILayout.Label(Mathf.RoundToInt(tools.BuildScale * 100f) + "%", _smallStyle, GUILayout.Width(44f));
            if (GUILayout.Button("1:1", GUILayout.Width(36f))) tools.BuildScale = 1f;
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);

            // Material and pattern (walls, posts, slabs, decks and ramps).
            if (PartMaterials.Takes(tools.BuildKind))
            {
                if (LookPicker(tools.BuildKind, tools.BuildMaterial, tools.BuildPattern, world.Economy.Enabled, out var material, out var pattern))
                    tools.ChooseBuildLook(material, pattern);
                GUILayout.Space(4f);
            }

            // Colour.
            GUILayout.Label("Colour", _labelStyle);
            var picked = ColourPicker(tools.BuildColour, info, tools.BuildMaterial);
            tools.BuildColour = picked;
        }

        /// <summary>Palette swatches, the natural colour, a dice for a surprise, and hue / richness / brightness sliders.</summary>
        private Color32 ColourPicker(Color32 current, PartInfo natural, PartMaterial material = PartMaterial.Classic)
        {
            var result = current;
            GUILayout.BeginHorizontal();
            for (int k = 0; k < Palette.Length; k++)
            {
                if (k == 6) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                if (Swatch(Palette[k], Same(Palette[k], current))) result = Palette[k];
            }
            GUILayout.EndHorizontal();
            // Six more that go with the tank's style set.
            var style = TankLooks.Styles[runner.Sim.World.Style < TankLooks.Styles.Length ? runner.Sim.World.Style : 0];
            GUILayout.BeginHorizontal();
            for (int k = 0; k < 6; k++)
            {
                var c = new Color32(style.Palette[3 * k], style.Palette[3 * k + 1], style.Palette[3 * k + 2], 255);
                if (Swatch(c, Same(c, current))) result = c;
            }
            GUILayout.Label(style.Name, _smallStyle);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Natural", GUILayout.Width(70f)))
            {
                PartMaterials.NaturalColour(natural.Kind, material, out byte nr, out byte ng, out byte nb);
                result = new Color32(nr, ng, nb, 255);
            }
            if (GUILayout.Button("Surprise me", GUILayout.Width(100f)))
                result = Color.HSVToRGB((float)_colourDice.NextDouble(), 0.3f + 0.6f * (float)_colourDice.NextDouble(), 0.35f + 0.6f * (float)_colourDice.NextDouble());
            GUILayout.FlexibleSpace();
            Swatch(result, false);
            GUILayout.EndHorizontal();

            // Keep the sliders in step with the colour unless they are being dragged.
            Color.RGBToHSV(result, out float hue, out float sat, out float val);
            if (!Same(result, (Color32)Color.HSVToRGB(_hue, _saturation, _brightness))) { _hue = hue; _saturation = sat; _brightness = val; }
            float nh = Slider("Hue", _hue, 0f, 1f), ns = Slider("Richness", _saturation, 0f, 1f), nv = Slider("Brightness", _brightness, 0.05f, 1f);
            if (nh != _hue || ns != _saturation || nv != _brightness)
            {
                _hue = nh; _saturation = ns; _brightness = nv;
                result = Color.HSVToRGB(nh, ns, nv);
            }
            return result;
        }

        private float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _smallStyle, GUILayout.Width(70f));
            value = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(220f));
            GUILayout.EndHorizontal();
            return value;
        }

        private static bool Same(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) <= 2 && Mathf.Abs(a.g - b.g) <= 2 && Mathf.Abs(a.b - b.b) <= 2;

        /// <summary>A small coloured button. Returns true when clicked.</summary>
        private bool Swatch(Color32 c, bool chosen)
        {
            var rect = GUILayoutUtility.GetRect(36f, 24f, GUILayout.Width(36f), GUILayout.Height(24f));
            bool clicked = GUI.Button(rect, GUIContent.none);
            var old = GUI.color;
            GUI.color = (Color)c;
            float inset = chosen ? 6f : 3f;
            GUI.DrawTexture(new Rect(rect.x + inset, rect.y + inset, rect.width - 2f * inset, rect.height - 2f * inset), Texture2D.whiteTexture);
            GUI.color = old;
            return clicked;
        }

        /// <summary>
        /// Buttons for the material (Classic, Brick, Cobble, Slate, Timber) and, for block materials,
        /// the pattern. Returns true when the player picked something different.
        /// </summary>
        private bool LookPicker(PartKind kind, PartMaterial current, PartPattern currentPattern, bool money, out PartMaterial material, out PartPattern pattern)
        {
            material = current;
            pattern = currentPattern;
            GUILayout.Label("Material", _labelStyle);
            GUILayout.BeginHorizontal();
            foreach (var m in PartMaterials.All)
            {
                bool on = m.Material == current;
                if (GUILayout.Toggle(on, m.Name, GUI.skin.button, GUILayout.Width(62f)) && !on) material = m.Material;
            }
            GUILayout.EndHorizontal();
            if (PartMaterials.ShowsPattern(kind, material))
            {
                GUILayout.Label("Pattern", _smallStyle);
                GUILayout.BeginHorizontal();
                for (int k = 0; k < PartMaterials.PatternCount; k++)
                {
                    bool on = (int)currentPattern == k;
                    if (GUILayout.Toggle(on, PartMaterials.PatternNames[k], GUI.skin.button) && !on) pattern = (PartPattern)k;
                }
                GUILayout.EndHorizontal();
            }
            else pattern = PartPattern.Running;
            var chosen = PartMaterials.Info(material);
            int percent = Mathf.RoundToInt((chosen.CostFactor - 1f) * 100f);
            GUILayout.Label(chosen.Description + (money && percent > 0 ? " Costs " + percent + "% more than classic." : ""), _smallStyle);
            return material != current || pattern != currentPattern;
        }

        /// <summary>" Gives cover. Tree frogs perch on it." and so on.</summary>
        private static string Effects(PartInfo info)
        {
            var words = new List<string>();
            if (info.Cover) words.Add("Frogs feel safe under it");
            if (info.Perch) words.Add("tree frogs like to perch on it");
            if (info.Shade > 0f) words.Add("its shade keeps the ground cooler");
            if (info.Damp > 0f) words.Add("it keeps the air damp");
            if (info.Warmth > 0f) words.Add("it warms the ground in front of it by " + info.Warmth.ToString("0") + " °C");
            if (info.Drink) words.Add("thirsty frogs drink from it");
            if (info.Colony) words.Add("it feeds the tank by itself");
            if (info.Stackable) words.Add("other parts can stand on it");
            if (info.Sockets.Length > 0) words.Add("it snaps to other parts with snap points");
            if (info.Path) words.Add("it follows the slope, and exploring frogs like to walk along it");
            if (info.LightRange > 0f) words.Add("it glows after dark (Settings can make it always night), and at night insects gather round it, so frogs hunt there");
            if (info.Fence) words.Add("a territorial frog treats it as the edge of his patch, and a run gets a gate by itself where it crosses a path");
            if (Runs.Takes(info.Kind)) words.Add("press and drag on the ground to lay a whole run of them");
            var play = Playground.InfoOf(info.Kind);
            if (play != null)
                words.Add("bored frogs ride it by themselves (" + play.Capacity + (play.Capacity == 1 ? " at a time" : " at once")
                    + "); snap pieces end to end and frogs go straight from one to the next");
            if (words.Count == 0) return "";
            string s = string.Join(", ", words);
            return " " + char.ToUpperInvariant(s[0]) + s.Substring(1) + ".";
        }

        private static string Priced(string name, float cost) => cost > 0f ? name + " " + Economy.Format(cost) : name;

        private static readonly string[] TankPages = { "Ground", "Table", "Walls", "Room" };
        private int _tankPage;
        /// <summary>Which page of the Tank tab is open (0 size and ground, 1 table, 2 back wall and glass, 3 room).</summary>
        public int TankPage { get => _tankPage; set => _tankPage = value; }

        /// <summary>The tank itself: its size and ground, its table, its walls and glass, and the room round it.</summary>
        private void DrawTankSection(World world)
        {
            int page = GUILayout.Toolbar(_tankPage, TankPages);
            if (page != _tankPage) { _tankPage = page; _buildScroll = Vector2.zero; }
            GUILayout.Space(4f);
            if (_tankPage == 1) DrawTablePage(world);
            else if (_tankPage == 2) DrawBackdropSection(world);
            else if (_tankPage == 3) DrawRoomPage(world);
            else DrawGroundPage(world);
        }

        /// <summary>The tank's size (with the upgrade button), its style set and the landmark theme sets.</summary>
        private void DrawGroundPage(World world)
        {
            var eco = world.Economy;
            var next = TankLooks.NextSize(world);
            GUILayout.BeginHorizontal();
            GUILayout.Label((world.Round ? string.Format("{0} m across, room for {1} frogs.", 2f * world.HalfSizeX, world.FrogCapacity)
                : string.Format("{0} × {1} m, room for {2} frogs.", 2f * world.HalfSizeX, 2f * world.HalfSizeZ, world.FrogCapacity)), _smallStyle, GUILayout.Width(190f));
            if (next != null)
            {
                string label = "Make it " + next.Name.ToLowerInvariant() + (eco.Enabled ? " (" + Economy.Format(next.Cost) + ")" : "");
                GUI.enabled = eco.CanAfford(next.Cost);
                if (WrapButton(label, 140f))
                    tools.LastAction = TankLooks.Upgrade(world, out string why) ? "The tank is now " + (world.Round ? next.RoundSize : next.Size) + "." : why;
                GUI.enabled = true;
            }
            else GUILayout.Label("The biggest size.", _smallStyle);
            GUILayout.EndHorizontal();
            if (next != null) GUILayout.Label("A bigger tank keeps everything where it is and adds flat ground around it.", _smallStyle);
            DrawTankShape(world);

            GUILayout.Label("Style: " + TankLooks.Styles[world.Style].Name + ". " + TankLooks.Styles[world.Style].Description, _smallStyle);
            for (int k = 0; k < TankLooks.Styles.Length; k += 3)
            {
                for (int n = 0; n < 3; n++) _rowLabels[n] = k + n < TankLooks.Styles.Length ? Priced(TankLooks.Styles[k + n].Name, TankLooks.StyleOwned(world, k + n) ? 0f : TankLooks.Styles[k + n].Cost) : null;
                float rowH = RowHeight(110f, _rowLabels);
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 3 && j < TankLooks.Styles.Length; j++)
                {
                    var st = TankLooks.Styles[j];
                    bool owned = TankLooks.StyleOwned(world, j);
                    bool on = world.Style == j;
                    GUI.enabled = on || owned || eco.CanAfford(st.Cost);
                    if (WrapToggle(on, _rowLabels[j - k], 110f, rowH) && !on)
                        tools.LastAction = TankLooks.UseStyle(world, j, out string why) ? "Switched to the " + st.Name + " style." : why;
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }

            // Theme sets: a landmark set's matching ground and back wall in one click.
            DrawThemeSets(world, eco);
        }

        /// <summary>The tank's shape (rectangle or round) and how tall its glass is.</summary>
        private void DrawTankShape(World world)
        {
            var eco = world.Economy;
            bool owned = TankLooks.RoundOwned(world);
            GUILayout.BeginHorizontal();
            GUILayout.Label(owned ? "Shape" : "Shape " + Economy.Format(TankLooks.RoundCost), _smallStyle, GUILayout.Width(92f));
            for (int n = 0; n < TankLooks.ShapeNames.Length; n++)
            {
                bool on = world.Round == (n == 1);
                GUI.enabled = on || n == 0 || owned || eco.CanAfford(TankLooks.RoundCost);
                if (GUILayout.Toggle(on, TankLooks.ShapeNames[n], GUI.skin.button, GUILayout.Width(82f)) && !on)
                    tools.LastAction = TankLooks.SetRound(world, n == 1, out string why)
                        ? (n == 1 ? "The tank is round now, with the back wall curving round behind." : "The tank is a rectangle again.")
                        : why;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            owned = TankLooks.TallGlassOwned(world);
            GUILayout.BeginHorizontal();
            GUILayout.Label(owned ? "Glass" : "Glass " + Economy.Format(TankLooks.TallGlassCost), _smallStyle, GUILayout.Width(92f));
            for (int n = 0; n < TankLooks.GlassNames.Length; n++)
            {
                bool on = world.Glass == n;
                GUI.enabled = on || n == 0 || owned || eco.CanAfford(TankLooks.TallGlassCost);
                if (GUILayout.Toggle(on, TankLooks.GlassNames[n], GUI.skin.button, GUILayout.Width(82f)) && !on)
                    tools.LastAction = TankLooks.SetGlass(world, n, out string why)
                        ? (n == 0 ? "The glass is its normal height again."
                            : "The glass is " + TankLooks.GlassNames[n].ToLowerInvariant() + " now. Climbing frogs enjoy their perches more, and fewer frogs climb out.")
                        : why;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        /// <summary>The table the tank stands on, its finish and what stands beside the tank: looks only.</summary>
        private void DrawTablePage(World world)
        {
            var eco = world.Economy;
            int table = world.Table < TankLooks.Tables.Length ? world.Table : 0;
            GUILayout.Label("Table: " + TankLooks.Tables[table].Name + ". " + TankLooks.Tables[table].Description, _smallStyle);
            for (int k = 0; k < TankLooks.Tables.Length; k += 2)
            {
                float rowH = RowHeight(165f, TableLabel(world, k), k + 1 < TankLooks.Tables.Length ? TableLabel(world, k + 1) : null);
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 2 && j < TankLooks.Tables.Length; j++)
                {
                    var t = TankLooks.Tables[j];
                    bool owned = TankLooks.TableOwned(world, j);
                    bool reward = TankLooks.IsRewardTable(j);
                    string label = TableLabel(world, j);
                    bool on = table == j;
                    GUI.enabled = on || owned || (!reward && eco.CanAfford(t.Cost));
                    if (WrapToggle(on, label, 165f, rowH) && !on)
                        tools.LastAction = TankLooks.UseTable(world, j, out string why) ? "The tank now stands on the " + t.Name.ToLowerInvariant() + "." : why;
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }
            if (eco.Enabled)
                GUILayout.Label("Tables marked (keystone) are Mastery rewards: taking a school's keystone unlocks its table for good.", _smallStyle);
            // Its finish and the things standing beside the tank (free: looks only).
            GUILayout.BeginHorizontal();
            GUILayout.Label("Finish", _smallStyle, GUILayout.Width(44f));
            int finish = world.TableFinish < TableShapes.Finishes.Length ? world.TableFinish : 0;
            int picked = GUILayout.SelectionGrid(finish, TableShapes.Finishes, 3, GUILayout.Width(290f));
            if (picked != finish) TankLooks.SetTableFinish(world, picked);
            GUILayout.EndHorizontal();
            GUILayout.Label("On the table beside the tank:", _smallStyle);
            for (int k = 0; k < TableShapes.AddOnCount; k += 3)
            {
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 3 && j < TableShapes.AddOnCount; j++)
                {
                    bool has = (world.TableAddOns & (1 << j)) != 0;
                    bool want = GUILayout.Toggle(has, " " + TableShapes.AddOnNames[j], GUILayout.Width(110f));
                    if (want != has) TankLooks.SetTableAddOn(world, j, want);
                }
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>The back wall section the theme buttons and height slider change (0 is the left-most).</summary>
        private int _wallSection;

        /// <summary>The panel behind the back glass (which one, how tall, split into sections, or none), the wall brush and the glass.</summary>
        private void DrawBackdropSection(World world)
        {
            var eco = world.Economy;
            int sections = TankLooks.SectionCount(world);
            DrawWallSections(world, sections);
            sections = TankLooks.SectionCount(world);
            if (_wallSection >= sections) _wallSection = 0;
            int at = _wallSection;
            string which = sections > 1 ? TankLooks.SectionName(sections, at) + " section" : "Back wall";
            int wall = world.SectionWalls[at] < TankLooks.BackWalls.Length ? world.SectionWalls[at] : 0;
            string now = world.BackWallHidden ? "none" : wall == 0
                ? BackWallShapes.Name(TankLooks.BackWallKind(world, at)) + " (matches the style)"
                : TankLooks.BackWalls[wall].Name;
            GUILayout.Label((world.BackWallHidden ? "Back wall" : which) + ": " + now + ". " + (world.BackWallHidden ? "" : TankLooks.BackWalls[wall].Description), _smallStyle);
            for (int k = 0; k < TankLooks.BackWalls.Length; k += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 2 && j < TankLooks.BackWalls.Length; j++)
                {
                    var t = TankLooks.BackWalls[j];
                    bool owned = TankLooks.BackWallOwned(world, j);
                    string label = owned ? t.Name : t.Name + " " + Economy.Format(t.Cost);
                    bool on = wall == j && !world.BackWallHidden;
                    GUI.enabled = on || owned || eco.CanAfford(t.Cost);
                    if (GUILayout.Toggle(on, label, GUI.skin.button, GUILayout.Width(165f)) && !on)
                    {
                        if (TankLooks.UseBackWall(world, at, j, out string why))
                        {
                            world.BackWallHidden = false;
                            tools.LastAction = (sections > 1 ? "The " + TankLooks.SectionName(sections, at).ToLowerInvariant() + " section" : "The back wall")
                                + " is now " + (j == 0 ? "the style's own" : t.Name.ToLowerInvariant()) + ".";
                        }
                        else tools.LastAction = why;
                    }
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            world.BackWallHidden = GUILayout.Toggle(world.BackWallHidden, " No back wall", GUILayout.Width(110f));
            GUI.enabled = !world.BackWallHidden;
            byte tall = world.SectionHeights[at];
            GUILayout.Label("Height " + tall + "%", _smallStyle, GUILayout.Width(80f));
            float height = GUILayout.HorizontalSlider(tall, TankLooks.MinBackWallHeight, TankLooks.MaxBackWallHeight, GUILayout.Width(130f));
            if (Mathf.RoundToInt(height) != tall) TankLooks.SetBackWallHeight(world, at, Mathf.RoundToInt(height));
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool ownsDeep = TankLooks.DeepReliefOwned(world);
            GUI.enabled = !world.BackWallHidden && (ownsDeep || world.BackWallDeep || eco.CanAfford(TankLooks.DeepReliefCost));
            bool deep = GUILayout.Toggle(world.BackWallDeep, ownsDeep ? " Deep relief" : " Deep relief " + Economy.Format(TankLooks.DeepReliefCost), GUILayout.Width(150f));
            if (deep != world.BackWallDeep)
                tools.LastAction = TankLooks.UseDeepRelief(world, deep, out string why)
                    ? (deep ? "The back wall now has deep relief: bolder rock with big outcrops and hollows." : "The back wall is flat relief again.")
                    : why;
            bool ownsLiving = TankLooks.LivingWallOwned(world);
            GUI.enabled = !world.BackWallHidden && (ownsLiving || world.BackWallLiving || eco.CanAfford(TankLooks.LivingWallCost));
            bool living = GUILayout.Toggle(world.BackWallLiving, ownsLiving ? " Living wall" : " Living wall " + Economy.Format(TankLooks.LivingWallCost), GUILayout.Width(150f));
            if (living != world.BackWallLiving)
                tools.LastAction = TankLooks.UseLivingWall(world, living, out string whyNot)
                    ? (living ? "Moss, ferns and vines now grow on the back wall." : "The plants on the back wall are cleared away.")
                    : whyNot;
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label(eco.Has(Research.ClimbingWall) ? "Climbing wall pieces are on the Parts page, under On the back wall."
                : "Research Climbing wall (Money menu) for ledges frogs climb.", _smallStyle);

            DrawWallBrush(world);
            if (!world.Round) DrawFrontGlass(world);
        }

        /// <summary>The room behind the glass.</summary>
        private void DrawRoomPage(World world)
        {
            GUILayout.Label("Room behind the glass (Automatic is the frog shop in money mode, a living room otherwise)", _smallStyle);
            int room = world.Room < RoomLooks.RoomNames.Length ? world.Room : 0;
            world.Room = (byte)GUILayout.SelectionGrid(room, RoomLooks.RoomNames, 3);
        }

        /// <summary>Wall panels behind the side glasses too (none, left, right or both). The front glass always stays clear.</summary>
        private void DrawSideWalls(World world)
        {
            var eco = world.Economy;
            bool owned = TankLooks.SideWallsOwned(world);
            GUILayout.BeginHorizontal();
            GUILayout.Label(owned ? "Side walls" : "Side walls " + Economy.Format(TankLooks.SideWallsCost), _smallStyle, GUILayout.Width(92f));
            for (int n = 0; n <= TankLooks.SideWallBoth; n++)
            {
                bool on = world.SideWalls == n;
                GUI.enabled = on || n == 0 || owned || eco.CanAfford(TankLooks.SideWallsCost);
                if (GUILayout.Toggle(on, TankLooks.SideWallNames[n], GUI.skin.button, GUILayout.Width(58f)) && !on)
                {
                    tools.LastAction = TankLooks.SetSideWalls(world, n, out string why)
                        ? (n == 0 ? "The side glasses are clear again." : "The back wall now wraps round " + (n == 3 ? "both sides" : "the " + TankLooks.SideWallNames[n].ToLowerInvariant() + " side")
                            + ". It fades away when you look in from that side.")
                        : why;
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        /// <summary>The front glass: flat, a gentle bowfront or a deep bow curving out into the room.</summary>
        private void DrawFrontGlass(World world)
        {
            var eco = world.Economy;
            bool owned = TankLooks.BowfrontOwned(world);
            GUILayout.BeginHorizontal();
            GUILayout.Label(owned ? "Front glass" : "Front glass " + Economy.Format(TankLooks.BowfrontCost), _smallStyle, GUILayout.Width(92f));
            for (int n = 0; n < TankLooks.BowNames.Length; n++)
            {
                bool on = world.Bowfront == n;
                GUI.enabled = on || n == 0 || owned || eco.CanAfford(TankLooks.BowfrontCost);
                if (GUILayout.Toggle(on, TankLooks.BowNames[n], GUI.skin.button, GUILayout.Width(82f)) && !on)
                {
                    tools.LastAction = TankLooks.SetBowfront(world, n, out string why)
                        ? (n == 0 ? "The front glass is flat again."
                            : "The front glass now curves out" + (n == 2 ? " a long way" : "") + ", with a sandy bank in front of the ground. The frogs' ground stays the same size.")
                        : why;
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private static readonly string[] WallBrushNames = { "Push out", "Carve", "Smooth", "Erase" };

        /// <summary>The wall brush: shape the back wall by hand (push out, carve, smooth, erase), and clear it all.</summary>
        private void DrawWallBrush(World world)
        {
            if (world.BackWallHidden) return;
            var eco = world.Economy;
            bool owned = TankLooks.WallSculptOwned(world);
            bool on = tools.CurrentTool == Tool.SculptWall;
            GUILayout.BeginHorizontal();
            GUI.enabled = on || owned || eco.CanAfford(TankLooks.WallSculptCost);
            string label = owned ? " Wall brush" : " Wall brush " + Economy.Format(TankLooks.WallSculptCost);
            bool want = GUILayout.Toggle(on, label, GUI.skin.button, GUILayout.Width(150f));
            GUI.enabled = true;
            if (want != on)
            {
                if (!want) tools.SetTool(Tool.Select);
                else if (TankLooks.BuyWallSculpt(world, out string why))
                {
                    tools.SetTool(Tool.SculptWall);
                    tools.LastAction = "Point at the back wall and hold the left mouse button to shape it.";
                }
                else tools.LastAction = why;
            }
            if (on)
            {
                int mode = GUILayout.SelectionGrid((int)tools.WallBrushMode, WallBrushNames, 4, GUILayout.Width(330f));
                tools.WallBrushMode = (WallBrush)mode;
            }
            GUILayout.EndHorizontal();
            if (!on && world.WallSculpt.IsFlat) return;
            GUILayout.BeginHorizontal();
            if (on)
            {
                GUILayout.Label("Size " + tools.BrushRadius.ToString("0.0"), _smallStyle, GUILayout.Width(60f));
                tools.BrushRadius = GUILayout.HorizontalSlider(tools.BrushRadius, ToolController.MinBrushRadius, ToolController.MaxBrushRadius, GUILayout.Width(90f));
                GUILayout.Label("Strength", _smallStyle, GUILayout.Width(60f));
                tools.BrushStrength = GUILayout.HorizontalSlider(tools.BrushStrength, 0.1f, 1f, GUILayout.Width(90f));
            }
            GUI.enabled = !world.WallSculpt.IsFlat;
            if (GUILayout.Button("Clear shaping", GUILayout.Width(110f)))
            {
                world.WallSculpt.Clear();
                tools.LastAction = "The back wall is back to its theme's own shape (Ctrl+Z with the wall brush brings it back).";
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Splits the back wall into 1 to 4 sections side by side, and picks the section that the theme
        /// buttons and height slider below change.
        /// </summary>
        private void DrawWallSections(World world, int sections)
        {
            if (world.BackWallHidden) return;
            var eco = world.Economy;
            bool owned = TankLooks.WallSectionsOwned(world);
            GUILayout.BeginHorizontal();
            GUILayout.Label(owned ? "Sections" : "Sections " + Economy.Format(TankLooks.WallSectionsCost), _smallStyle, GUILayout.Width(110f));
            for (int n = 1; n <= TankLooks.MaxWallSections; n++)
            {
                bool on = sections == n;
                GUI.enabled = on || n == 1 || owned || eco.CanAfford(TankLooks.WallSectionsCost);
                if (GUILayout.Toggle(on, n.ToString(), GUI.skin.button, GUILayout.Width(34f)) && !on)
                {
                    if (TankLooks.SetWallSections(world, n, out string why))
                    {
                        _wallSection = Mathf.Min(_wallSection, n - 1);
                        tools.LastAction = n == 1 ? "The back wall is one piece again."
                            : "The back wall is now " + n + " sections. Pick one below to give it its own theme and height.";
                    }
                    else tools.LastAction = why;
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (!world.Round) DrawSideWalls(world); // (a round tank's wall already curves round the sides)
            if (sections < 2) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Changing", _smallStyle, GUILayout.Width(110f));
            for (int i = 0; i < sections; i++)
                if (GUILayout.Toggle(_wallSection == i, TankLooks.SectionName(sections, i), GUI.skin.button, GUILayout.Width(sections > 3 ? 82f : 100f)))
                    _wallSection = i;
            GUILayout.EndHorizontal();
        }

        private void DrawBlueprintSection(World world)
        {
            GUILayout.Label("Save your build to place it again, turned or somewhere else, or to share it: "
                + "a blueprint is a line of text you can copy and paste, or a .ftbp file.", _smallStyle);
            GUILayout.BeginHorizontal();
            _blueprintName = GUILayout.TextField(_blueprintName, Blueprint.MaxNameLength, GUILayout.Width(180f));
            GUI.enabled = world.Parts.Count > 0;
            if (GUILayout.Button("Save the tank's build", GUILayout.Width(150f))) SaveBlueprint(world, null);
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Paste from clipboard", GUILayout.Width(150f)))
            {
                try { tools.StartPlacingBlueprint(Blueprint.FromText(GUIUtility.systemCopyBuffer)); }
                catch (SaveFormatException e) { tools.LastAction = Words.Why(e); }
            }
            if (GUILayout.Button("Open folder", GUILayout.Width(100f)))
            {
                try
                {
                    System.IO.Directory.CreateDirectory(BlueprintFiles.Folder);
                    Application.OpenURL("file:///" + BlueprintFiles.Folder.Replace('\\', '/'));
                }
                catch (Exception e) { tools.LastAction = "Could not open the folder: " + Words.Why(e); }
            }
            if (GUILayout.Button("Refresh", GUILayout.Width(70f))) _savedBlueprints = null;
            GUILayout.EndHorizontal();

            if (_savedBlueprints == null) _savedBlueprints = BlueprintFiles.List();
            if (_savedBlueprints.Count == 0) GUILayout.Label("No saved blueprints yet.", _smallStyle);
            string toDelete = null;
            foreach (var name in _savedBlueprints)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(name, _smallStyle, GUILayout.Width(150f));
                if (GUILayout.Button("Place", GUILayout.Width(52f)))
                {
                    try { tools.StartPlacingBlueprint(BlueprintFiles.Load(name)); }
                    catch (Exception e) { tools.LastAction = "Could not read " + name + ": " + Words.Why(e); }
                }
                if (GUILayout.Button("Copy", GUILayout.Width(48f)))
                {
                    try
                    {
                        GUIUtility.systemCopyBuffer = BlueprintFiles.Load(name).ToText();
                        tools.LastAction = "Copied \"" + name + "\". Paste it anywhere to share it.";
                    }
                    catch (Exception e) { tools.LastAction = "Could not read " + name + ": " + Words.Why(e); }
                }
                if (GUILayout.Button("Delete", GUILayout.Width(56f))) toDelete = name;
                GUILayout.EndHorizontal();
            }
            if (toDelete != null)
            {
                try
                {
                    BlueprintFiles.Delete(toDelete);
                    tools.LastAction = "Deleted the blueprint \"" + toDelete + "\"";
                }
                catch (Exception e) { tools.LastAction = "Could not delete it: " + Words.Why(e); }
                _savedBlueprints = null;
            }
        }

        /// <summary>Saves the whole tank's build, or just the given parts, as a blueprint file and copies its text.</summary>
        private void SaveBlueprint(World world, ICollection<int> ids)
        {
            var bp = Blueprint.FromParts(world.Parts, _blueprintName, ids);
            if (bp.Parts.Count == 0) { tools.LastAction = "There is nothing to save."; return; }
            try
            {
                BlueprintFiles.Save(bp);
                GUIUtility.systemCopyBuffer = bp.ToText();
                tools.LastAction = "Saved \"" + bp.Name + "\" (" + bp.Parts.Count + " parts) and copied it to the clipboard.";
            }
            catch (Exception e) { tools.LastAction = "Could not save the blueprint: " + Words.Why(e); }
            _savedBlueprints = null;
        }

        private static string TableLabel(World world, int j)
        {
            var t = TankLooks.Tables[j];
            return TankLooks.TableOwned(world, j) ? t.Name : TankLooks.IsRewardTable(j) ? t.Name + " (keystone)" : t.Name + " " + Economy.Format(t.Cost);
        }

        /// <summary>
        /// The theme set buttons: each puts on a landmark set's matching ground and back wall at once
        /// (buying them in money mode if needed). The music follows the set with the most pieces.
        /// </summary>
        private void DrawThemeSets(World world, Economy eco)
        {
            int playing = ThemeSets.Dominant(world);
            GUILayout.Label("Theme sets: one click for a landmark set's ground and back wall. The music leans toward the set with the most pieces in the tank"
                + (playing >= 0 ? " (now: " + ThemeSets.All[playing].Name + ", " + ThemeSets.All[playing].Music + ")." : "."), _smallStyle);
            for (int k = 0; k < ThemeSets.Count; k += 3)
            {
                for (int n = 0; n < 3; n++) _rowLabels[n] = k + n < ThemeSets.Count ? Priced(ThemeSets.All[k + n].Name, ThemeSets.Cost(world, k + n)) : null;
                float rowH = RowHeight(110f, _rowLabels);
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 3 && j < ThemeSets.Count; j++)
                {
                    var t = ThemeSets.All[j];
                    float cost = ThemeSets.Cost(world, j);
                    bool on = ThemeSets.IsOn(world, j);
                    GUI.enabled = on || eco.CanAfford(cost);
                    if (WrapToggle(on, _rowLabels[j - k], 110f, rowH) && !on)
                        tools.LastAction = ThemeSets.Apply(world, j, out string why)
                            ? t.Name + " theme: " + TankLooks.Styles[t.Style].Name.ToLowerInvariant() + " ground and " + TankLooks.BackWalls[t.BackWall].Name.ToLowerInvariant() + " back wall."
                            : why;
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>The weathering row: how mossy or rusty it is, clean it, age it, or keep its look.</summary>
        private void DrawWeathering(World world, PlacedPart p)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Weathering: " + Ageing.Describe(p), _labelStyle, GUILayout.Width(200f));
            if (GUILayout.Button("Clean", GUILayout.Width(56f))) { p.Wear = 0f; _partMessage = "Scrubbed clean."; }
            if (GUILayout.Button("Age", GUILayout.Width(44f))) { p.Wear = Mathf.Min(1f, p.Wear + Ageing.AgeStep); _partMessage = ""; }
            GUILayout.EndHorizontal();
            bool keep = GUILayout.Toggle(p.KeepLook, " Keep this look (stop weathering)");
            if (keep != p.KeepLook) p.KeepLook = keep;
            if (!p.KeepLook && p.Wear < 1f && Ageing.Rate(world, p) <= 0f)
                GUILayout.Label("The air here is too dry for it to weather.", _smallStyle);
        }

        /// <summary>A plant's health and growth, with a Trim button (see PlantLife).</summary>
        private void DrawPlantHealth(World world, PlacedPart p)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(PlantLife.Describe(p), _labelStyle, GUILayout.Width(250f));
            GUI.enabled = p.Growth > (p.Kind == PartKind.Vine ? PlantLife.TrimTo : 0.01f);
            if (GUILayout.Button("Trim", GUILayout.Width(50f))) { PlantLife.Trim(p); _partMessage = "Trimmed back."; }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            var now = PlantLife.TroubleAt(world, p);
            string tip = now == PlantTrouble.Dry ? "Mist more, or move it somewhere damper."
                : now == PlantTrouble.Soggy ? "It is standing in a puddle: move it to higher ground, or mist less."
                : now == PlantTrouble.Scorched ? "Move it away from the heater, or cool the tank."
                : p.Vigor < PlantLife.HealthyFrom ? "Conditions are good now: it is recovering." : "";
            if (tip.Length > 0) GUILayout.Label(tip, _smallStyle);
        }

        /// <summary>A fruit dish's state, with a Fresh fruit button (see FruitFlies).</summary>
        private void DrawFruitDish(World world, PlacedPart p)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(FruitFlies.Describe(p), _labelStyle, GUILayout.Width(220f));
            GUI.enabled = p.Growth > 0.05f;
            string label = world.Economy.Enabled ? "Fresh fruit " + Economy.Format(FruitFlies.FreshFruitCost) : "Fresh fruit";
            if (GUILayout.Button(label, GUILayout.Width(100f)))
                _partMessage = FruitFlies.FreshFruit(world, p, out string why) ? "New fruit in the dish." : why;
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawPartInspector(World world, PlacedPart p, float w)
        {
            const float pw = PartInspectorWidth;
            float ph = (PartMaterials.Takes(p.Kind) ? 560f : 420f) + (Ageing.Ages(p.Kind) ? 56f : 0f) + (PlantLife.IsPlant(p.Kind) || FruitFlies.IsFruit(p.Kind) ? 52f : 0f) + (CultureState.IsFrogMade(p.Kind) ? 72f : 0f) + (TechState.IsFrogBuilt(p.Kind) ? 22f : 0f);
            float top = TopRightY(w - pw - 12f);
            ph = FitHeight("part" + (int)p.Kind, ph, CardRoom(top), out var fit);
            var r = Panel(new Rect(w - pw - 12f, top, pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            var info = p.Info;
            if (TitleRow(info.Name)) { _partMessage = ""; tools.SelectedPartId = 0; }
            BeginBody(fit);
            GUILayout.Label(info.Description + Effects(info), _smallStyle);
            var below = world.Parts.Find(p.OnPartId);
            int onTop = world.Parts.StackFrom(p.Id).Count - 1;
            GUILayout.Label((below != null ? "Standing on " + Words.A(below.Info.Name.ToLowerInvariant()) + "." : "Standing on the ground.")
                + (onTop > 0 ? " " + onTop + (onTop == 1 ? " part stands" : " parts stand") + " on it." : ""), _smallStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Size", _labelStyle, GUILayout.Width(44f));
            float scale = Mathf.Round(GUILayout.HorizontalSlider(p.Scale, Parts.MinScale, Parts.MaxScale, GUILayout.Width(170f)) * 20f) / 20f;
            GUILayout.Label(Mathf.RoundToInt(p.Scale * 100f) + "%", _smallStyle, GUILayout.Width(44f));
            GUILayout.EndHorizontal();
            if (Mathf.Abs(scale - p.Scale) > 1e-4f)
            {
                string why = tools.ResizeSelectedPart(scale);
                _partMessage = why.Length > 0 ? "Can't make it that size: " + why : "";
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Turn", _labelStyle, GUILayout.Width(44f));
            if (GUILayout.Button("<", GUILayout.Width(32f))) _partMessage = Reason("Can't turn it: ", tools.TurnSelectedPart(-1));
            GUILayout.Label(Mathf.RoundToInt(p.Rotation) + "°", _labelStyle, GUILayout.Width(44f));
            if (GUILayout.Button(">", GUILayout.Width(32f))) _partMessage = Reason("Can't turn it: ", tools.TurnSelectedPart(1));
            GUILayout.EndHorizontal();

            if (PartMaterials.Takes(p.Kind)
                && LookPicker(p.Kind, p.Material, p.Pattern, world.Economy.Enabled, out var material, out var pattern))
                _partMessage = Reason("Can't change it: ", tools.ChangeSelectedLook(material, pattern));

            GUILayout.Label("Colour", _labelStyle);
            tools.RecolourSelectedPart(ColourPicker(new Color32(p.R, p.G, p.B, 255), info, p.Material));
            if (Ageing.Ages(p.Kind)) DrawWeathering(world, p);
            if (PlantLife.IsPlant(p.Kind)) DrawPlantHealth(world, p);
            if (FruitFlies.IsFruit(p.Kind)) DrawFruitDish(world, p);
            if (CultureState.IsFrogMade(p.Kind)) DrawFrogArt(world, p);
            if (TechState.IsFrogBuilt(p.Kind)) GUILayout.Label(BuiltBy(world, p.Id), _smallStyle);
            if (!string.IsNullOrEmpty(_partMessage)) GUILayout.Label(_partMessage, _smallStyle);
            EndBody(fit);

            if (p.Kind == PartKind.RetainingWall
                && GUILayout.Button("Fill terrace behind this row of walls"))
            {
                tools.FillTerrace();
                _partMessage = tools.LastAction;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Move", GUILayout.Width(56f))) { _partMessage = ""; tools.StartMovingPart(); }
            if (GUILayout.Button("Copy", GUILayout.Width(52f))) { CopyPart(p); }
            if (GUILayout.Button("Save stack", GUILayout.Width(80f)))
            {
                var ids = new List<int>();
                foreach (var q in world.Parts.StackFrom(p.Id)) ids.Add(q.Id);
                _blueprintName = info.Name + " stack";
                SaveBlueprint(world, ids);
                _partMessage = tools.LastAction;
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Delete", GUILayout.Width(60f))) { _partMessage = ""; tools.RemovePart(p.Id); }
            GUILayout.EndHorizontal();
            EndFit(fit, 16f);
            GUILayout.EndArea();
        }

        private void CopyPart(PlacedPart p)
        {
            _partMessage = "";
            tools.CopySelectedPart();
            if (Parts.FrogsOnly(p.Kind)) _partMessage = tools.LastAction;
            else { OpenBuildMenu(true); ShowPiece(p.Kind); }
        }

        private static string Reason(string prefix, string why) => string.IsNullOrEmpty(why) ? "" : prefix + why;
    }
}
