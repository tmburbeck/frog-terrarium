using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The on-screen menus, drawn with Unity's simple immediate-mode GUI (placeholder look, easy
    /// to change): the build bar along the bottom, the alert list at the top, the inspector for
    /// the selected frog or device on the right, and a readout of the conditions under the mouse.
    /// </summary>
    public sealed partial class GameHud : MonoBehaviour
    {
        public SimulationRunner runner;
        public ToolController tools;
        public TerrainView terrainView;
        public PerformanceBenchmark benchmark;
        public DebugOverlay overlay;
        public Diagnostics diagnostics;

        /// <summary>Whether the population panel (opened with the Frogs button) is showing.</summary>
        public bool ShowPopulation;
        /// <summary>Whether the species book (catalogue of species, hybrids and mutations) is showing.</summary>
        public bool ShowSpeciesBook;
        private Vector2 _bookScroll;
        /// <summary>The names typed into the species book for types waiting to be registered.</summary>
        private readonly Dictionary<int, string> _pendingNames = new Dictionary<int, string>();

        private readonly List<Rect> _panels = new List<Rect>();
        private readonly List<Rect> _panelsLastFrame = new List<Rect>();
        private float _scale = 1f;
        private GUIStyle _panelStyle, _labelStyle, _headerStyle, _smallStyle;

        /// <summary>True if the mouse is over a menu, so clicks there do not sculpt the terrain.</summary>
        public bool IsPointerOverUi(Vector3 mousePosition)
        {
            if (SnapMode || ShowTitle || ShowQuit) return true; // clicks take photos (or press title buttons, or answer Quit), not build

            var p = new Vector2(mousePosition.x / _scale, (Screen.height - mousePosition.y) / _scale);
            foreach (var r in _panelsLastFrame) if (r.Contains(p)) return true;
            return false;
        }

        /// <summary>True if the mouse is over a panel, where the wheel scrolls the panel instead of zooming the camera.</summary>
        public bool IsPointerOverMenu(Vector3 mousePosition) => !SnapMode && IsPointerOverUi(mousePosition);

        private void OnGUI()
        {
            if (runner == null || runner.Sim == null || tools == null || _hideForPhoto) return;
            if (Event.current.type == EventType.Layout)
            {
                _panelsLastFrame.Clear();
                _panelsLastFrame.AddRange(_panels);
                _panels.Clear();
            }
            UpdateAwakening(runner.Sim.World); // before the skin: an awake tank uses the Lab console look
            HudSkin.Apply();
            EnsureStyles();
            UiAudio.Ensure(gameObject);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && tools.OwnsClick(Input.mousePosition)) ev.Use(); // the second half of a double-click in the tank
            HandleEscape();
            _scale = Mathf.Max(1f, Screen.height / 1080f) * GameSettings.UiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));
            float w = Screen.width / _scale, h = Screen.height / _scale;

            var world = runner.Sim.World;
            if (ev.type == EventType.Layout)
            {
                CollectToasts();
                CollectMoneyPops(world);
                CollectAlertSound(world);
            }
            LayoutTopBar(w);
            LayoutBuildBar(w, h);
            if (SnapMode)
            {
                // The camera is up: only the viewfinder and the notes it makes.
                DrawSnapMode(world, w, h);
                DrawToasts(w);
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            if (ShowTitle)
            {
                DrawTitle(world, w, h);
                // Settings and New game open over the title.
                if (ShowTitle && !TitleLeaving && ShowSettings) DrawSettings(w, h);
                if (ShowTitle && !TitleLeaving && ShowNewGame) DrawNewGame(w, h);
                DrawTooltip(w, h);
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            if (ShowQuit)
            {
                DrawQuit(w, h);
                DrawToasts(w);
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            // Which panels are open at the top right, so the alerts can keep out of their way.
            var device = world.Devices.Find(tools.SelectedDeviceId);
            int frog = tools.SelectedAgentId != 0 ? world.Agents.IndexOf(tools.SelectedAgentId) : -1;
            var part = world.Parts.Find(tools.SelectedPartId);
            bool showPart = part != null && device == null && frog < 0 && tools.CurrentTool != Tool.MovePart;
            float rightPanelW = Mathf.Max(device != null ? DeviceInspectorWidth : 0f, frog >= 0 ? FrogInspectorWidth : 0f, showPart ? PartInspectorWidth : 0f);
            float rightPanelLeft = rightPanelW > 0f ? w - rightPanelW - 12f : w;
            bool leftMenuOpen = ShowHealth || ShowMoney || ShowRequests || ShowBuild || ShowPopulation;

            _goalListShown = WantsGoalList(world);

            HandleHealthKey();
            DrawCourseDots(world);
            DrawSubtitles(world);
            DrawBuildBar(w, h);
            DrawCursorReadout(world, h);
            DrawLegend(w, h);
            DrawAlerts(world, w, rightPanelLeft, leftMenuOpen);
            DrawMoneyBar(world);
            DrawMoneyPops();
            DrawToasts(w);
            if (ShowHealth) DrawHealthPanel(world, h);
            else if (ShowMoney) DrawMoneyPanel(world, h);
            else if (ShowRequests) DrawRequests(world, h);
            else if (ShowBuild) DrawBuildMenu(world, h);
            else if (ShowPopulation) DrawPopulation(world, h);
            if (ShowSpeciesBook) DrawSpeciesBook(world, w, h);
            if (device != null) DrawDeviceInspector(device, w);
            if (frog >= 0) DrawFrogInspector(world, frog, w);
            else if (Orbit != null) Orbit.following = false;
            if (showPart) DrawPartInspector(world, part, w);
            DrawGoalList(world);
            DrawScenario(world, w, h);
            DrawTutorial(world, w, h);
            DrawStory(world, w, h);
            DrawCrashNotice(w);
            DrawAwakening(world, w, h);
            DrawMoments(world, w, h);
            DrawRace(world, w, h);
            if (ShowMastery) DrawMastery(world, w, h);
            if (ShowAlbum) DrawAlbum(world, w, h);
            if (ShowFiles) DrawFiles(world, w, h);
            if (ShowNewGame) DrawNewGame(w, h);
            if (ShowSettings) DrawSettings(w, h);
            if (ShowHelp) DrawHelp(world, w, h);
            DrawGameMenu();
            DrawGuide(world, w, h); // the spotlight sits on top of everything but tips
            DrawTooltip(w, h);
            GUI.matrix = Matrix4x4.identity;
        }

        private Rect Panel(Rect r)
        {
            r = SlideIn(r);
            if (Event.current.type == EventType.Layout || Event.current.type == EventType.Repaint) _panels.Add(r);
            GUI.Box(r, GUIContent.none, _panelStyle);
            return r;
        }

        /// <summary>
        /// How much of the bottom of the screen the tool bar takes (its height plus the gap under it), so
        /// other panels and the first-person hotbar can sit above it.
        /// </summary>
        public static float BuildBarSpace { get; private set; } = 104f;

        // Bottom left, just above the tool bar: the cursor readout, then the heat/humidity legend, then highlights.
        // The menus on the left end above these too.
        private float _readoutY, _legendY, _highlightsBottom;

        private string Hint()
        {
            string R = GameSettings.KeyFor(GameAction.TurnPart), G = GameSettings.KeyFor(GameAction.ToggleGrid);
            switch (tools.CurrentTool)
            {
                case Tool.Raise: return "Hold left mouse to raise ground.  " + GameSettings.KeyFor(GameAction.BrushSmaller) + " " + GameSettings.KeyFor(GameAction.BrushBigger) + " brush size,  Ctrl+Z undo.";
                case Tool.Lower: return "Hold left mouse to dig. Dig below the water line to make a pool.";
                case Tool.Smooth: return "Hold left mouse to smooth bumps.";
                case Tool.Dig: return "Hold left mouse to dig a hole with a heaped rim. Dig below the water line for a pond.";
                case Tool.Pack: return "Hold left mouse to pack the ground hard and flat. Frogs leave no prints on packed ground.";
                case Tool.Paint: return "Hold left mouse to paint " + tools.PaintLayer + ". Moss keeps air moist; sand and rock dry it out.";
                case Tool.PlaceHeater: return "Click to place a heater. It warms the air around it, but dries it a little.";
                case Tool.PlaceMister: return "Click to place a mister. It sprays on a timer and raises humidity.";
                case Tool.PlaceFeeder: return "Click to place a feeder. It releases live crickets on a timer until its supply runs out.";
                case Tool.PlaceController: return "Click to place a smart controller. It sets every device on Smart to suit the frogs near it.";
                case Tool.AddFrog:
                {
                    var sp = SpeciesCatalog.FrogOf(tools.FrogSpecies);
                    return string.Format("Click to add {0}. Females and males alternate, so two clicks make a pair. Likes {1:0}–{2:0} °C, {3:0}–{4:0}% humidity.",
                        Words.A(Words.InText(sp.Name)), sp.MinTemperature, sp.MaxTemperature, sp.MinHumidity, sp.MaxHumidity);
                }
                case Tool.SculptWall:
                {
                    string what = tools.WallBrushMode == WallBrush.PushOut ? "push the rock out towards the glass"
                        : tools.WallBrushMode == WallBrush.Carve ? "carve hollows into the wall"
                        : tools.WallBrushMode == WallBrush.Smooth ? "soften bumps and edges" : "put the wall back as its theme made it";
                    return "Point at the back wall and hold left mouse to " + what + ".  " + GameSettings.KeyFor(GameAction.BrushSmaller) + " "
                        + GameSettings.KeyFor(GameAction.BrushBigger) + " brush size,  Ctrl+Z undo.";
                }
                case Tool.AddCrickets: return "Click to release 10 house crickets.";
                case Tool.Remove: return "Click a device or building part to remove it.";
                case Tool.Build:
                    return (tools.Ghost != null && !tools.GhostValid ? "Can't build here: " + tools.GhostWhy + "  " : "Click to place. ")
                        + R + " turns it (Shift+" + R + " back), " + G + " switches grid and free placement. Parts snap together and stack on slabs and platforms.";
                case Tool.MovePart:
                    return (tools.Ghost != null && !tools.GhostValid ? "Can't move it here: " + tools.GhostWhy + "  " : "Click where it should go. ")
                        + R + " turns it. Anything standing on it comes along. Esc cancels.";
                case Tool.PlaceBlueprint:
                    return (tools.BlueprintGhost.Count > 0 && !tools.GhostValid ? "Doesn't fit here: " + tools.GhostWhy + "  " : "Click to place the blueprint. ")
                        + R + " turns it, " + G + " switches grid. Esc stops.";
                default: return "Click a frog, device or building part to inspect it. Right drag orbits, middle drag or "
                    + GameSettings.KeyFor(GameAction.PanForward) + GameSettings.KeyFor(GameAction.PanLeft) + GameSettings.KeyFor(GameAction.PanBack) + GameSettings.KeyFor(GameAction.PanRight)
                    + " pans, scroll zooms to the pointer, double-click centres. " + GameSettings.KeyFor(GameAction.FirstPerson) + " walks in first person. "
                    + GameSettings.KeyFor(GameAction.SettingsWindow) + " for settings and keys.";
            }
        }

        private void DrawCursorReadout(World world, float h)
        {
            if (!tools.HasCursor) return;
            var p = tools.CursorPoint;
            var zone = MicroClimate.ZoneAt(world, false, p.x, p.z);
            MicroClimate.At(world, zone, p.x, p.z, out float temp, out float damp);
            string where = zone == MicroZone.Shaded ? "  (shade)" : "";
            if (world.Parts.PerchAt(p.x, p.z, world.HalfSizeX, world.HalfSizeZ))
            {
                MicroClimate.At(world, MicroZone.PerchTop, p.x, p.z, out float top, out float topDamp);
                where += string.Format("  perch top {0:0.0} °C {1:0}%", top, topDamp);
            }
            string text = string.Format("{0:0.0} °C   {1:0}% humidity{2}   {3}", temp, damp, where,
                world.Terrain.IsWater(p.x, p.z) ? string.Format("water {0:0.00} m deep", world.Terrain.WaterDepthAt(p.x, p.z))
                                                : world.Terrain.LayerAt(p.x, p.z).ToString());
            var r = new Rect(12f, _readoutY, 560f, 28f);
            GUI.Box(r, GUIContent.none, _panelStyle);
            GUI.Label(new Rect(r.x + 8f, r.y + 2f, r.width - 16f, r.height - 4f), text, _labelStyle);
        }

        private void DrawLegend(float w, float h)
        {
            if (terrainView == null || terrainView.mode == TerrainViewMode.Normal) return;
            bool heat = terrainView.mode == TerrainViewMode.Temperature;
            var r = new Rect(12f, _legendY, 380f, 34f);
            GUI.Box(r, GUIContent.none, _panelStyle);
            const int steps = 20;
            float barX = r.x + 8f, barW = 220f;
            for (int i = 0; i < steps; i++)
            {
                float k = i / (steps - 1f);
                var c = heat ? TerrainView.TemperatureColour(Mathf.Lerp(15f, 35f, k)) : TerrainView.HumidityColour(Mathf.Lerp(20f, 100f, k));
                c.a = 1f;
                var old = GUI.color;
                GUI.color = c;
                GUI.DrawTexture(new Rect(barX + i * barW / steps, r.y + 8f, barW / steps + 1f, 18f), Texture2D.whiteTexture);
                GUI.color = old;
            }
            GUI.Label(new Rect(barX + barW + 8f, r.y + 7f, 150f, 22f), heat ? "15 °C  to  35 °C" : "20%  to  100%", _labelStyle);
        }

        private void DrawDeviceInspector(Device d, float w)
        {
            const float pw = DeviceInspectorWidth;
            float ph = 22f + (d.Kind == DeviceKind.Heater ? 220f : d.Kind == DeviceKind.Mister ? 250f : d.Kind == DeviceKind.Controller ? 230f : 310f);
            var world = runner.Sim.World;
            float top = TopRightY(w - pw - 12f);
            ph = FitHeight("device" + d.Kind + d.Mode, ph, CardRoom(top), out var fit);
            var r = Panel(new Rect(w - pw - 12f, top, pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            if (TitleRow(d.DisplayName)) tools.SelectedDeviceId = 0;
            DeviceHeader(world, d);
            BeginBody(fit);

            switch (d.Kind)
            {
                case DeviceKind.Heater:
                    DrawModeRow(world, d);
                    if (d.Mode == DeviceMode.Smart) GUILayout.Label(SmartNote(world, string.Format("Thermostat {0:0.0} °C", d.Setting)), _smallStyle);
                    else d.Setting = Stepper("Thermostat", d.Setting, 0.5f, "{0:0.0} °C");
                    GUILayout.Label(string.Format("Never heats above {0:0} °C.", DeviceStore.HeaterMaxTemperature), _smallStyle);
                    break;
                case DeviceKind.Mister:
                    DrawModeRow(world, d);
                    if (d.Mode == DeviceMode.Basic)
                    {
                        d.Setting = Stepper("Spray every", d.Setting, 5f, "{0:0} s");
                        d.Setting2 = Stepper("Spray for", d.Setting2, 1f, "{0:0} s");
                    }
                    else if (d.Mode == DeviceMode.Sensor) d.Target = Stepper("Keep air at", d.Target, 1f, "{0:0}%");
                    else GUILayout.Label(SmartNote(world, string.Format("Keeps the air at {0:0}%", d.Target)), _smallStyle);
                    break;
                case DeviceKind.Feeder:
                    Bar("Supply", d.Supply / DeviceStore.FeederCapacity, false, string.Format("{0:0} / {1}", d.Supply, DeviceStore.FeederCapacity));
                    DrawModeRow(world, d);
                    d.Setting = Stepper(d.Mode == DeviceMode.Basic ? "Release every" : "Check every", d.Setting, 10f, "{0:0} s");
                    d.Setting2 = Stepper("Crickets each", d.Setting2, 1f, "{0:0}");
                    if (d.Mode == DeviceMode.Sensor) d.Target = Stepper("Keep per frog", d.Target, 0.5f, "{0:0.0}");
                    else if (d.Mode == DeviceMode.Smart) GUILayout.Label(SmartNote(world, string.Format("Keeps {0:0.0} crickets per frog", d.Target)), _smallStyle);
                    if (d.Mode != DeviceMode.Basic)
                        GUILayout.Label("Refills itself when low" + (world.Economy.Enabled ? " (" + Economy.Format(world.FeederRefillCost) + " each time)." : "."), _smallStyle);
                    if (GUILayout.Button(world.Economy.Enabled ? "Refill to full (" + Economy.Format(world.FeederRefillCost) + ")" : "Refill to full")) tools.RefillFeeder(d);
                    break;
                case DeviceKind.Controller:
                    DrawControllerInspector(world);
                    break;
            }
            DeviceStore.ClampSettings(d);
            EndBody(fit);

            GUILayout.BeginHorizontal();
            d.Enabled = GUILayout.Toggle(d.Enabled, d.Enabled ? " On" : " Off", GUILayout.Width(70f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Remove", GUILayout.Width(80f))) tools.RemoveDevice(d.Id);
            GUILayout.EndHorizontal();
            EndFit(fit, 16f);
            GUILayout.EndArea();
        }

        private OrbitCamera Orbit
        {
            get
            {
                var cam = Camera.main;
                return cam != null ? cam.GetComponent<OrbitCamera>() : null;
            }
        }

        private void DrawAlerts(World world, float w, float rightPanelLeft, bool leftMenuOpen)
        {
            var alerts = world.Alerts.All;
            if (alerts.Count == 0) return;
            int shown = Mathf.Min(alerts.Count, 5);
            // Centred, but never over the top bar or a panel at the top right. If there isn't room beside
            // the top bar, they go under it instead (to the right of a menu on the left, if one is open).
            const float maxW = 520f, minW = 360f;
            float left = 12f + _topBarWidth + 8f, right = rightPanelLeft - 8f, y = 10f;
            if (right - left < minW)
            {
                left = leftMenuOpen ? 12f + LeftMenuWidth + 8f : _goalListShown ? 12f + GoalListWidth + 8f : 12f;
                y = BelowTopBar;
                if (right - left < minW) { left = 12f; right = w - 12f; } // too cramped: overlap rather than squash
            }
            float aw = Mathf.Min(maxW, right - left);
            float x = Mathf.Clamp((w - aw) * 0.5f, left, right - aw);
            // Each alert is as high as its words, which wrap on a narrow screen.
            const float alertButton = 90f;
            float textW = aw - 16f - 8f - 32f - alertButton - 12f;
            float ah = 16f;
            for (int k = 0; k < shown; k++) ah += AlertHeight(alerts[k], textW);
            var r = Panel(new Rect(x, y, aw, ah));
            GUILayout.BeginArea(new Rect(r.x + 8f, r.y + 6f, r.width - 16f, r.height - 10f));
            for (int k = 0; k < shown; k++)
            {
                var al = alerts[k];
                GUILayout.BeginHorizontal();
                GUILayout.Space(8f);
                GUILayout.Label(Icon(AlertIcon(al.Level)), GUILayout.Width(28f), GUILayout.Height(28f));
                var old = GUI.color;
                TintText(AlertColour(al.Level));
                GUILayout.BeginVertical(GUILayout.Width(textW));
                GUILayout.Label(al.Text, _labelStyle);
                EndTint(old);
                if (!string.IsNullOrEmpty(al.Fix)) GUILayout.Label(al.Fix, _smallStyle);
                GUILayout.EndVertical();
                GUILayout.FlexibleSpace();
                if (al.Cause == AlertSystem.EscapedCause)
                {
                    if (GUILayout.Button("Bring back", GUILayout.Width(86f))) tools.BringBackEscapedFrogs();
                }
                else if (al.Cause == AlertSystem.TankFullCause)
                {
                    if (GUILayout.Button("Frogs", GUILayout.Width(60f))) { ShowPopulation = true; if (ShowBuild) OpenBuildMenu(false); }
                }
                else if (al.Cause == AlertSystem.ReadyToRegisterCause)
                {
                    if (GUILayout.Button("Name it", GUILayout.Width(70f))) { ShowSpeciesBook = true; _bookTab = 3; }
                }
                else if (GUILayout.Button("Show", GUILayout.Width(52f)) && Orbit != null)
                {
                    Orbit.following = false;
                    Orbit.Focus(new Vector3(al.X, world.Terrain.HeightAt(al.X, al.Z), al.Z));
                }
                GUILayout.EndHorizontal();
                // A coloured edge down the left of each alert: red for critical, amber for warnings.
                var row = GUILayoutUtility.GetLastRect();
                DrawStripe(new Rect(row.x, row.y + 3f, 4f, row.height - 6f), AlertColour(al.Level));
            }
            GUILayout.EndArea();
        }

        /// <summary>How much of the alert panel one alert takes, with its words wrapped to this width.</summary>
        private float AlertHeight(Alert al, float textW)
        {
            float words = _labelStyle.CalcHeight(new GUIContent(al.Text), textW);
            if (!string.IsNullOrEmpty(al.Fix)) words += _smallStyle.CalcHeight(new GUIContent(al.Fix), textW) + 4f;
            return Mathf.Max(32f, words) + 8f;
        }

        /// <summary>
        /// The population panel: how many frogs of each species and age there are, and the
        /// controls for keeping numbers down (breeding switch, frog limit, collect eggs, rehome).
        /// </summary>
        private void DrawPopulation(World world, float h)
        {
            var a = world.Agents;
            int n = SpeciesCatalog.Frogs.Length;
            var counts = new int[n, 4]; // young in water, growing, adult, elder
            int eggs = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                var st = a.Stage[i];
                if (st == LifeStage.Egg) eggs++;
                int col = st <= LifeStage.Tadpole ? 0 : st < LifeStage.Adult ? 1 : st == LifeStage.Adult ? 2 : 3;
                counts[a.Species[i], col]++;
            }

            // As tall as its words need: a tank with every species in it has a long list, which scrolls.
            const float pw = 400f;
            float ph = FitHeight("population", 470f, AboveBuildBar(h) - BelowTopBar - 10f, out var fit);
            var r = Panel(new Rect(12f, Mathf.Max(BelowTopBar, Mathf.Min((h - ph) * 0.5f - 60f, AboveBuildBar(h) - ph - 10f)), pw, ph));
            AnchorRect("panel:frogs", r);
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            if (TitleRow("Frogs in the tank")) ShowPopulation = false;
            BeginBody(fit);
            for (int s = 0; s < n; s++)
            {
                int total = counts[s, 0] + counts[s, 1] + counts[s, 2] + counts[s, 3];
                if (total == 0) continue;
                GUILayout.Label(string.Format("{0}: {1}", SpeciesCatalog.Frogs[s].Name, total), _labelStyle);
                GUILayout.Label(string.Format("   {0} eggs or tadpoles, {1} growing up, {2} adults, {3} elders",
                    counts[s, 0], counts[s, 1], counts[s, 2], counts[s, 3]), _smallStyle);
            }
            int hybrids = 0, mutants = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                if (a.Genes[i].IsHybrid) hybrids++;
                if (a.Genes[i].Visible != 0) mutants++;
            }
            if (hybrids + mutants > 0)
                GUILayout.Label(string.Format("   Of these, {0} hybrids and {1} with mutations (counted with their main species).", hybrids, mutants), _smallStyle);
            int frogs = world.FrogCount();
            GUILayout.Label(string.Format("Total {0} frogs. Breeding stops at {1} (the tank can support {2}).",
                frogs, world.FrogLimit, world.FrogCapacity), _smallStyle);
            GUILayout.Space(6f);

            world.BreedingEnabled = GUILayout.Toggle(world.BreedingEnabled, " Let frogs breed");
            bool lab = world.Economy.Has(Research.GeneticsLab);
            GUI.enabled = lab || world.MutationBoost;
            world.MutationBoost = GUILayout.Toggle(world.MutationBoost, lab ? " Mutation boost (25 times more mutations)" : " Mutation boost (needs Genetics lab research)");
            GUI.enabled = true;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Frog limit", _labelStyle, GUILayout.Width(100f));
            int cap = world.FrogCapacity;
            int limit = world.BreedingLimit > 0 && world.BreedingLimit < cap ? world.BreedingLimit : 0;
            if (GUILayout.Button("-", GUILayout.Width(28f))) limit = limit == 0 ? cap - 1 : limit - 1;
            GUILayout.Label(limit == 0 ? "Tank max (" + cap + ")" : limit.ToString(), _labelStyle, GUILayout.Width(110f));
            if (GUILayout.Button("+", GUILayout.Width(28f)) && limit != 0) limit = limit + 1 >= cap ? 0 : limit + 1;
            world.BreedingLimit = Mathf.Max(0, limit == 0 ? 0 : Mathf.Max(2, limit));
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();
            GUI.enabled = eggs > 0;
            if (GUILayout.Button("Collect eggs (" + eggs + ")", GUILayout.Width(150f))) tools.CollectEggs();
            GUI.enabled = frogs > world.FrogLimit;
            if (GUILayout.Button("Rehome extras (" + Mathf.Max(0, frogs - world.FrogLimit) + ")", GUILayout.Width(170f))) tools.RehomeExtras();
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Rehoming gives away the oldest frogs first, but always keeps a breeding pair of each species. "
                + "You can also rehome one frog from its inspector.", _smallStyle);
            GUILayout.Label(string.Format("So far: {0} frogs rehomed, {1} eggs collected.", world.Rehomed, world.EggsCollected), _smallStyle);
            if (!string.IsNullOrEmpty(tools.LastAction)) GUILayout.Label(tools.LastAction, _smallStyle);
            EndBody(fit);
            EndFit(fit, 16f);
            GUILayout.EndArea();
        }

        /// <summary>A starting suggestion for a new species' name, such as "Toothy blue White's".</summary>
        private static string SuggestName(int type)
        {
            var main = SpeciesCatalog.FrogOf(Lineage.SpeciesOfType(type));
            ushort muts = Lineage.MutationsOfType(type);
            var words = new List<string>();
            if (Mutations.Shows(muts, Mutation.Teeth)) words.Add("Toothy");
            if (Mutations.Shows(muts, Mutation.Claws)) words.Add("Clawed");
            if (Mutations.Shows(muts, Mutation.GiantEyes)) words.Add("Goggle-eyed");
            if (Mutations.Shows(muts, Mutation.LongLegs)) words.Add("Leggy");
            if (Mutations.Shows(muts, Mutation.StubbyLegs)) words.Add("Stubby");
            if (Mutations.Shows(muts, Mutation.LoudCall)) words.Add("Loud");
            if (Mutations.Shows(muts, Mutation.Albino)) words.Add("ghost");
            else if (Mutations.Shows(muts, Mutation.Blue)) words.Add("blue");
            else if (Mutations.Shows(muts, Mutation.Melanistic)) words.Add("black");
            string baseName = Lineage.QuartersOfType(type) > 0
                ? main.ShortName + "-" + Words.InText(SpeciesCatalog.FrogOf(Lineage.OtherOfType(type)).ShortName) + " frog"
                : main.ShortName + " frog";
            if (words.Count > 0) words[0] = char.ToUpperInvariant(words[0][0]) + words[0].Substring(1);
            words.Add(baseName);
            string name = string.Join(" ", words);
            return name.Length > World.MaxSpeciesNameLength ? name.Substring(0, World.MaxSpeciesNameLength) : name;
        }

        /// <summary>"Mother Basil, father Pip. 4 young: 2 eggs, 2 juveniles", in plain words.</summary>
        private static string FamilyLine(World world, int i)
        {
            var a = world.Agents;
            string parents = a.MotherId[i] == 0 && a.FatherId[i] == 0
                ? "Parents unknown (came from outside the tank)."
                : "Mother " + SpeciesCatalog.FrogName(a.MotherId[i]) + (a.IndexOf(a.MotherId[i]) < 0 ? " (gone)" : "")
                  + ", father " + SpeciesCatalog.FrogName(a.FatherId[i]) + (a.IndexOf(a.FatherId[i]) < 0 ? " (gone)" : "") + ".";
            int id = a.Id[i], eggs = 0, tadpoles = 0, older = 0;
            for (int k = 0; k < a.Count; k++)
            {
                if (a.Kind[k] != AgentKind.Frog || (a.MotherId[k] != id && a.FatherId[k] != id)) continue;
                if (a.Stage[k] == LifeStage.Egg) eggs++;
                else if (a.Stage[k] == LifeStage.Tadpole) tadpoles++;
                else older++;
            }
            int total = eggs + tadpoles + older;
            if (total == 0) return parents;
            var parts = new List<string>();
            if (eggs > 0) parts.Add(eggs + (eggs == 1 ? " egg" : " eggs"));
            if (tadpoles > 0) parts.Add(tadpoles + (tadpoles == 1 ? " tadpole" : " tadpoles"));
            if (older > 0) parts.Add(older + (older == 1 ? " froglet or older" : " froglets or older"));
            return parents + " Young in the tank: " + string.Join(", ", parts) + ".";
        }

        private static string GoalWord(Goal g)
        {
            switch (g)
            {
                case Goal.Eat: return "eat";
                case Goal.Drink: return "drink";
                case Goal.Sleep: return "sleep";
                case Goal.SeekComfort: return "comfort";
                case Goal.Wander: return "explore";
                case Goal.LayEggs: return "lay eggs";
                case Goal.Disperse: return "find space";
                case Goal.Escape: return "escape";
                case Goal.Socialise: return "find company";
                case Goal.Defend: return "defend";
                case Goal.Retreat: return "back off";
                case Goal.Flee: return "keep away";
                case Goal.Play: return "play";
                case Goal.Hide: return "hide";
                default: return g.ToString().ToLowerInvariant();
            }
        }

        /// <summary>
        /// How the warmth and dampness where a land frog sits are working on its body, in plain words, such as
        /// "Body 19 °C: sluggish (60% speed). Dry air: losing water 1.8 times as fast." Null for eggs and tadpoles.
        /// </summary>
        public static string BodyLine(World world, int i)
        {
            var a = world.Agents;
            if (a.Kind[i] != AgentKind.Frog || a.Stage[i] <= LifeStage.Tadpole || world.Has(SandboxRules.PerfectClimate)) return null;
            var sp = SpeciesCatalog.FrogOf(a, i);
            MicroClimate.OfAgent(world, a, i, out float temp, out float damp);
            float pace = Physiology.Performance(sp, a.Genes[i], temp);
            string feel = Physiology.Torpid(sp, a.Genes[i], temp) ? "torpid"
                : Physiology.Overheated(sp, a.Genes[i], temp) ? "overheating"
                : pace >= 0.99f ? "lively"
                : string.Format("sluggish ({0}% speed)", Mathf.RoundToInt(pace * 100f));
            string line = string.Format("Body {0:0} °C ({1}): {2}.", temp, MicroClimate.Describe(MicroClimate.ZoneOf(world, a, i)), feel);
            float loss = Physiology.WaterLoss(temp, damp);
            if (world.Parts.CoverAt(a.PosX[i], a.PosZ[i], world.HalfSizeX, world.HalfSizeZ)) loss *= Physiology.CoverWaterLoss;
            if (Rain.At(world, a.PosX[i], a.PosZ[i]) > 0.5f) line += " Rain: lively, and soaking up the wet.";
            else if (loss >= 1.3f) line += string.Format(" Dry air: losing water {0:0.0} times as fast.", loss);
            else if (loss <= 0.6f) line += " Damp air: its skin stays moist.";
            return line;
        }

        /// <summary>A plain-words description of what the frog is doing.</summary>
        public static string Activity(World world, int i)
        {
            var a = world.Agents;
            if (a.Kind[i] == AgentKind.Frog && a.Stage[i] == LifeStage.Egg) return "Developing in the water";
            if (a.Kind[i] == AgentKind.Frog && a.Stage[i] == LifeStage.Tadpole) return "Swimming about and grazing";
            if (a.Goal[i] == Goal.Wander && !world.Culture.PlaceFor(a.Id[i], out _, out _, out _, out _) && world.Factions.PlaceFor(a.Id[i], out _, out _, out _, out _))
                return world.Factions.Meeting.Kind == MeetingKind.StandOff ? "Standing up to another faction" : "Meeting another faction";
            if (a.Goal[i] == Goal.Wander && world.Culture.PlaceFor(a.Id[i], out _, out _, out _, out _))
                return world.Culture.ShowOn ? "In a fashion show" : world.Culture.Job.Wear != Wearable.None ? "Making something to wear" : "Making art";
            if (a.Goal[i] == Goal.Wander && world.Tech.PlaceFor(a.Id[i], out _, out _, out _, out _))
                return "Building: " + TechState.Names[(int)world.Tech.Project.What].ToLowerInvariant();
            if (a.Goal[i] == Goal.Wander && world.Language.PlaceFor(a.Id[i], out _, out _, out _, out _)) return "Coming because you called";
            switch (a.Goal[i])
            {
                case Goal.Eat:
                    if (a.Hunger[i] < 0.35f && Rain.At(world, a.PosX[i], a.PosZ[i]) > 0.5f) return "Out hunting in the rain";
                    if (a.TargetId[i] > 0 && SpeciesCatalog.FrogOf(a, i).Ambush && a.Hunger[i] < BrainSystem.AmbushPatience) return "Sitting very still, waiting for dinner to walk past";
                    return a.TargetId[i] > 0 ? "Stalking a cricket" : "Looking for insects to eat";
                case Goal.Drink:
                    if (BrainSystem.IsOverheated(world, a, i) && a.Thirst[i] < 0.3f)
                        return MovementSystem.ReachesWater(world, i) ? "Too hot: cooling off in the water" : "Too hot: heading for water to cool off";
                    return MovementSystem.ReachesWater(world, i) ? "Soaking in the water (frogs drink through their skin)" : "Heading for water";
                case Goal.Sleep:
                    if (a.HasHaunt[i] && a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i] > 0.001f) return "Heading back to its favourite resting spot";
                    if (BrainSystem.IsTorpid(world, a, i)) return "Torpid: too cold to move until it warms up";
                    if (a.Kind[i] == AgentKind.Frog && Physiology.RestTime(world, SpeciesCatalog.FrogOf(a, i)) > 0.5f)
                        return SpeciesCatalog.FrogOf(a, i).Nocturnal ? "Dozing through the day, legs tucked in (a night frog)" : "Asleep for the night (a day frog)";
                    return "Sleeping";
                case Goal.SeekComfort: return "Looking for a more comfortable spot";
                case Goal.Wander:
                    if (WallWalks.IsWalking(world, i)) return "Walking along the top of a wall";
                    if (a.TargetId[i] > 0) return "Off to climb a wall";
                    return a.TargetId[i] == BrainSystem.Exploring ? "Checking out something new in the tank" : "Exploring";
                case Goal.LayEggs: return MovementSystem.ReachesWater(world, i) ? "Laying eggs" : "Heading for water to lay eggs";
                case Goal.Disperse: return "Moving away from the crowd to find space of its own";
                case Goal.Escape: return "Trying to climb out of the tank!";
                case Goal.Socialise: return "Lonely: going to find others of its kind";
                case Goal.Defend: return "Chasing a rival out of its territory";
                case Goal.Retreat: return "Backing off after losing a squabble";
                case Goal.Flee: return "Keeping clear of a big frog";
                case Goal.Play: return PlayActivity(world, i);
                case Goal.Hide:
                    if (a.Alarm[i] > 0f) return Alarm.Unken(a, i) ? "Startled: flashing its bright belly as a warning"
                        : Alarm.Showing(a, i, Defence.PlayDead) ? "Startled: rolled over and playing dead"
                        : Alarm.Showing(a, i, Defence.PuffUp) ? "Startled: puffed up to look too big to swallow" : "Startled: frozen still";
                    return "Hiding after a scare";
                default: return "Resting";
            }
        }

        private static string PlayActivity(World world, int i)
        {
            var a = world.Agents;
            var p = world.Parts.Find(a.RidePart[i] != 0 ? a.RidePart[i] : a.TargetId[i]);
            var info = p != null ? Playground.InfoOf(p.Kind) : null;
            if (info == null) return "Bored: looking for something to play on";
            if (a.RidePart[i] != 0 && info.Gathering)
            {
                var session = Gatherings.State(world, p);
                if (!session.Playing)
                {
                    string waiting = info.Waiting;
                    if (session.Spots > 1) waiting += " (" + session.Riders + " of " + session.Spots + " here)";
                    return waiting;
                }
                if (info.Band) return info.Doing + ": \"" + Gatherings.SongFor(session.Seed).Title + "\"!";
                return info.Doing + ": " + Gatherings.MatchFor(p, session).ScoreText(session.Time) + "!";
            }
            if (a.RidePart[i] != 0)
            {
                var style = Playground.StyleFor(a, i, p);
                if (style == RideStyle.BigJump && info.JumpRoute != null) return info.Doing + " in big leaps (long legs)!";
                if (style == RideStyle.Sticky && info.StickyRoute != null) return info.Doing + ", then climbing back up the wrong way on sticky toes!";
                return info.Doing + "!";
            }
            if (info.Gathering) return (info.Band ? "Off to join the band: " : "Off to play ") + p.Info.Name.ToLowerInvariant();
            return "Bored: off to play on the " + p.Info.Name.ToLowerInvariant();
        }

        /// <summary>A labelled bar. For needs, full means bad (red); for comfort and supply, full means good (green).</summary>
        private void Bar(string label, float value, bool fullIsBad, string text)
        {
            value = Mathf.Clamp01(value);
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle, GUILayout.Width(84f));
            var rect = GUILayoutUtility.GetRect(90f, 16f, GUILayout.ExpandWidth(true));
            rect.y += 5f;
            rect.height = 12f;
            float good = fullIsBad ? 1f - value : value;
            HudSkin.DrawBar(rect, value, GameSettings.BarColour(good));
            GUILayout.Label(text ?? Mathf.RoundToInt(value * 100f) + "%", _smallStyle, GUILayout.Width(70f));
            GUILayout.EndHorizontal();
        }

        private float Stepper(string label, float value, float step, string format)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle, GUILayout.Width(100f));
            if (GUILayout.Button("-", GUILayout.Width(28f))) value -= step;
            GUILayout.Label(string.Format(format, value), _labelStyle, GUILayout.Width(70f));
            if (GUILayout.Button("+", GUILayout.Width(28f))) value += step;
            GUILayout.EndHorizontal();
            return value;
        }

        private int _stylesVersion = -1;

        /// <summary>Makes the text styles, again whenever the menu style or the high-contrast setting changes (see <see cref="HudSkin"/>).</summary>
        private void EnsureStyles()
        {
            if (_panelStyle != null && _stylesVersion == HudSkin.Version) return;
            _stylesVersion = HudSkin.Version;
            var p = HudSkin.Palette;
            _panelStyle = new GUIStyle(GUI.skin.box);
            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            _labelStyle.normal.textColor = HudSkin.Colour(p.Text);
            _headerStyle = new GUIStyle(HudSkin.Title) { fontSize = p.RoundTitles ? 18 : 15, alignment = TextAnchor.UpperLeft };
            _smallStyle = new GUIStyle(GUI.skin.label) { fontSize = GameSettings.HighContrast ? 13 : 12 };
            _smallStyle.normal.textColor = HudSkin.Colour(p.Muted);
        }

        /// <summary>
        /// Colours the writing that follows (warnings, good news, who is speaking) until <see cref="EndTint"/>.
        /// On dark menus that is a tint, as before; on the paper-coloured Field journal menus a tint would
        /// only darken the dark ink, so the ink itself changes to a deeper shade of the colour instead.
        /// </summary>
        private void TintText(Color c)
        {
            if (!HudSkin.LightPanels) { GUI.color = c; return; }
            var ink = HudSkin.Ink(c);
            _labelStyle.normal.textColor = _smallStyle.normal.textColor = _headerStyle.normal.textColor = ink;
        }

        private void EndTint(Color old)
        {
            GUI.color = old;
            if (!HudSkin.LightPanels) return;
            var p = HudSkin.Palette;
            _labelStyle.normal.textColor = HudSkin.Colour(p.Text);
            _smallStyle.normal.textColor = HudSkin.Colour(p.Muted);
            _headerStyle.normal.textColor = HudSkin.Colour(p.Title);
        }

        /// <summary>A window's title with a close cross at the right. True when the cross was clicked.</summary>
        private bool TitleRow(string title)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(title, _headerStyle);
            GUILayout.FlexibleSpace();
            bool close = HudSkin.CloseButton();
            GUILayout.EndHorizontal();
            return close;
        }

        /// <summary>
        /// Esc closes the window on top (Settings, Files, the album and so on, then the menus on the left).
        /// It also still drops the current tool and selection, as before.
        /// </summary>
        private void HandleEscape()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || e.keyCode != KeyCode.Escape) return;
            if (GameSettings.Capturing || FirstPersonCamera.Active) return;
            if (GUIUtility.keyboardControl != 0) { GUIUtility.keyboardControl = 0; e.Use(); return; } // first Esc leaves a text box
            bool used = true;
            if (SnapMode) OpenSnapMode(false);
            else if (ShowTitle && ShowSettings) OpenSettings(false);
            else if (ShowTitle && ShowNewGame) OpenNewGame(false);
            else if (ShowTitle) LeaveTitle();
            else if (ShowQuit) OpenQuit(false);
            else if (ShowGameMenu) ShowGameMenu = false;
            else if (ShowSettings) OpenSettings(false);
            else if (ShowFiles) OpenFiles(false);
            else if (ShowNewGame) OpenNewGame(false);
            else if (ShowAlbum) OpenAlbum(false);
            else if (ShowMastery) ShowMastery = false;
            else if (ShowHelp) OpenHelp(false);
            else if (ShowSpeciesBook) ShowSpeciesBook = false;
            else if (ShowBuild) OpenBuildMenu(false);
            else if (ShowHealth) ShowHealth = false;
            else if (ShowMoney) ShowMoney = false;
            else if (ShowRequests) ShowRequests = false;
            else if (ShowPopulation) ShowPopulation = false;
            else used = false;
            if (used) e.Use();
        }

        private static Color AlertColour(AlertLevel level) =>
            level == AlertLevel.Critical ? GameSettings.Bad : level == AlertLevel.Warning ? GameSettings.Warn : GameSettings.Info;
    }
}
