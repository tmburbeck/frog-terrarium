using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FrogTerrarium.Game;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.HudTests
{
    /// <summary>
    /// The game set up on the stand-in Unity: the real menus, tools and simulation, a mouse and a
    /// keyboard. <see cref="Frame"/> plays one frame as Unity would and notes everything that would
    /// have shown up as an error message.
    /// </summary>
    public sealed class GameTable
    {
        public readonly SimulationRunner Runner;
        public readonly ToolController Tools;
        public readonly GameHud Hud;
        public readonly OrbitCamera Orbit;
        /// <summary>Each different error once, with where it came from.</summary>
        public readonly SortedDictionary<string, int> Errors = new SortedDictionary<string, int>();
        public readonly List<string> Warnings = new List<string>();
        /// <summary>What was just done, so an error can say how to get there.</summary>
        public string Doing = "";
        private static string Repo([System.Runtime.CompilerServices.CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "..", ".."));

        public GameTable(World world = null)
        {
            Font.Folder = Path.Combine(Repo(), "Assets", "Resources");
            Application.persistentDataPath = Path.Combine(Path.GetTempPath(), "frog-hud-tests", Guid.NewGuid().ToString("N"));
            Application.isBatchMode = true;
            Application.HasQuit = false;
            PlayerPrefs.DeleteAll();
            MonoBehaviour.Routines.Clear();
            GUI.skin = GUISkin.Default();
            GUIUtility.hotControl = GUIUtility.keyboardControl = 0;
            GUIUtility.systemCopyBuffer = "";
            Input.mousePosition = new Vector3(3f, 3f);
            Time.Next(1f);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera.main = camera.AddComponent<Camera>();
            Orbit = camera.AddComponent<OrbitCamera>();
            var first = camera.AddComponent<FirstPersonCamera>();
            var go = new GameObject("Sandbox");
            Runner = go.AddComponent<SimulationRunner>();
            Tools = go.AddComponent<ToolController>();
            Hud = go.AddComponent<GameHud>();
            Hud.terrainView = go.AddComponent<TerrainView>();
            Hud.overlay = go.AddComponent<DebugOverlay>();
            Hud.overlay.visible = false;
            Hud.benchmark = go.AddComponent<PerformanceBenchmark>();
            Hud.diagnostics = go.AddComponent<Diagnostics>();
            Tools.deviceView = go.AddComponent<DeviceView>();
            Hud.runner = Tools.runner = first.runner = Orbit.runner = Hud.overlay.runner = Hud.diagnostics.runner = Runner;
            Hud.tools = first.tools = Tools;
            Tools.hud = Orbit.hud = Hud;
            _parts = new Component[] { Runner, Tools, Hud, Hud.overlay, Hud.diagnostics, Orbit, first };
            Application.logMessageReceived += OnLog;
            if (world != null) Runner.Restore(world, 1f);
        }

        private readonly Component[] _parts;
        public World World => Runner.Sim.World;

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning) Warnings.Add(message);
            else if (type != LogType.Log) Note(message, stack);
        }

        private void Note(string what, string stack = "")
        {
            string at = (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Assets")) ?? "";
            int cut = at.LastIndexOf('/');
            string key = what.Split('\n')[0] + (cut >= 0 ? "  at " + at.Substring(cut + 1).Trim() : "");
            if (Errors.ContainsKey(key)) return;
            Errors[key] = Time.frameCount;
            Path_[key] = Doing;
        }
        public readonly Dictionary<string, string> Path_ = new Dictionary<string, string>();

        /// <summary>Forgets this table's hold on the shared log, so the next one starts clean.</summary>
        public void Close()
        {
            Application.logMessageReceived -= OnLog;
            GameObject.Call(Hud.diagnostics, "OnDisable");
            GameObject.Call(_parts[_parts.Length - 1], "OnDestroy");
            try { Directory.Delete(Application.persistentDataPath, true); } catch (IOException) { }
        }

        private void All(string message) { foreach (var p in _parts) Try(() => GameObject.Call(p, message)); }
        private void Try(Action a)
        {
            try { a(); }
            catch (Exception e) { Note(e.GetType().Name + ": " + e.Message, e.StackTrace); }
        }

        /// <summary>One frame: the game's Update, then each event the way Unity sends them (a Layout before every one), then drawing.</summary>
        public void Frame(float dt = 1f / 30f, params Event[] events)
        {
            Time.Next(dt);
            All("Update");
            All("LateUpdate");
            MonoBehaviour.StepRoutines();
            foreach (var e in events) { Gui(new Event { type = EventType.Layout }); Gui(e); }
            Gui(new Event { type = EventType.Layout });
            Gui(new Event { type = EventType.Repaint });
        }

        private void Gui(Event e)
        {
            e.ScreenMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            foreach (var p in new Component[] { Hud.overlay, _parts[_parts.Length - 1], Hud })
            {
                var was = e.type;
                if (p == Hud && was == EventType.Repaint) { GuiLog.Clear(); GUILayout.Scrolls.Clear(); }
                Event.current = e;
                GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
                GUI.enabled = true;
                GUI.matrix = Matrix4x4.identity;
                GUI.tooltip = "";
                GUI.Groups.Clear();
                GUIUtility.NextId = 0;
                if (p != Hud) continue; // their few lines of text are drawn without layout
                GUILayoutUtility.Begin(was);
                bool threw = false;
                Try(() => { threw = true; GameObject.Call(p, "OnGUI"); threw = false; });
                if (!threw)
                {
                    // Undo the menu's own reset of the scale, so what is measured matches what was drawn.
                    var keep = GUI.matrix;
                    GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
                    GUILayoutUtility.End(was);
                    GUI.matrix = keep;
                    if (GUI.color != Color.white || GUI.contentColor != Color.white || GUI.backgroundColor != Color.white) Note("A tint was left on after the menus were drawn");
                    if (!GUI.enabled) Note("Controls were left switched off after the menus were drawn");
                }
                foreach (var s in GuiLog.Problems) Note(s);
                GuiLog.Problems.Clear();
            }
        }

        public static float Scale => Mathf.Max(1f, Screen.height / 1080f) * GameSettings.UiScale;

        // ---------------------------------------------------------------- hands

        public void PointAt(Vector2 menuSpot) => Input.mousePosition = new Vector3(menuSpot.x * Scale, Screen.height - menuSpot.y * Scale);

        /// <summary>Presses a control where it is on screen.</summary>
        public void Press(GuiLog.Item c)
        {
            float x0 = Mathf.Max(c.Rect.x, c.Clip.x), x1 = Mathf.Min(c.Rect.xMax, c.Clip.xMax), y0 = Mathf.Max(c.Rect.y, c.Clip.y), y1 = Mathf.Min(c.Rect.yMax, c.Clip.yMax);
            PointAt(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f));
            Doing = Doing.Length > 400 ? Doing.Substring(Doing.Length - 300) : Doing;
            Doing += " > " + (c.Text.Length > 0 ? c.Text : c.Tip.Length > 0 ? c.Tip.Split('\n')[0] : c.Kind);
            Frame();
            Frame(1f / 30f, new Event { type = EventType.MouseDown });
            Frame(1f / 30f, new Event { type = EventType.MouseUp });
        }

        public GuiLog.Item Find(string text) => GuiLog.Controls.FirstOrDefault(c => c.Seen && c.Enabled && c.Text == text);
        public void Press(string text) => Press(Find(text) ?? throw new Exception("No \"" + text + "\" button on screen"));

        public void Key(KeyCode k, char c = '\0') => Frame(1f / 30f, new Event { type = EventType.KeyDown, keyCode = k, character = c });

        public void Wheel(float by) => Frame(1f / 30f, new Event { type = EventType.ScrollWheel, delta = new Vector2(0f, by) });

        /// <summary>Lets the game run for a while (without drawing every frame).</summary>
        public void Wait(float seconds) { for (float t = 0f; t < seconds; t += 0.25f) Try(() => Runner.Sim.Advance(0.25)); Frame(); }

        public void CloseAll()
        {
            Hud.ShowAlbum = Hud.ShowBuild = Hud.ShowFiles = Hud.ShowHelp = Hud.ShowHealth = Hud.ShowMastery = Hud.ShowMoney = false;
            Hud.ShowNewGame = Hud.ShowQuit = Hud.ShowRequests = Hud.ShowSettings = Hud.ShowGameMenu = Hud.ShowPopulation = Hud.ShowSpeciesBook = false;
            if (Hud.SnapMode) Hud.OpenSnapMode(false);
            if (Hud.ShowTitle) Hud.OpenTitle(false);
            Tools.SelectedAgentId = Tools.SelectedDeviceId = Tools.SelectedPartId = 0;
        }
    }
}
