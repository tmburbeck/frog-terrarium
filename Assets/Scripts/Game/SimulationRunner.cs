using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Bridges Unity and the simulation. Each frame it advances the fixed-tick
    /// simulation, then draws every agent with GPU instancing. It only reads
    /// simulation data for drawing; it never changes it.
    ///
    /// It also saves the tank by itself every few minutes, when another tank replaces it and on
    /// quitting (see KeepTank and Autosaves).
    ///
    /// Keys (changeable in the Settings window): F5 quick-save, F9 quick-load, P pause, 1/2/3 speed.
    /// </summary>
    public sealed class SimulationRunner : MonoBehaviour
    {
        [Tooltip("World seed. The same seed always gives the same starting tank.")]
        public ulong seed = 12345;
        public int startingFrogs = 8;
        public int startingInsects = 80;

        public SimulationLoop Sim { get; private set; }
        /// <summary>How many times the tank has been saved since the game started (the tutorial watches it).</summary>
        public int Saves { get; private set; }
        public string QuickSavePath => Path.Combine(Application.persistentDataPath, "saves", "quicksave.ftsv");
        public string LastMessage { get; private set; } = "";
        /// <summary>
        /// This tank as it was just before it was awakened (Alternative reality), kept so the player can go
        /// back to it. Each awakened tank has a file of its own, named by <see cref="AwakeningState.KeptAs"/>.
        /// </summary>
        public string ShopSavePath => KeptPath(Sim.World.Awakening.KeptAs);
        /// <summary>Whether there is a copy of this very tank to go back to.</summary>
        public bool HasShopSave => File.Exists(ShopSavePath) && (Sim.World.Awakening.KeptAs != 0 || OldCopyIsThisTank());

        private static string KeptPath(ulong name) => Path.Combine(Application.persistentDataPath, "saves",
            name == 0 ? "before-awakening.ftsv" : "before-awakening-" + name.ToString("x16") + ".ftsv");

        private World _oldCopyOf;
        private bool _oldCopyFits;

        /// <summary>
        /// Tanks awakened before copies had names all shared one file, and the last one awakened won. The
        /// copy is this tank's if it was made from the same seed at the moment this one was awakened.
        /// </summary>
        private bool OldCopyIsThisTank()
        {
            var world = Sim.World;
            if (_oldCopyOf == world) return _oldCopyFits; // looked at once for each tank that is opened
            _oldCopyOf = world;
            _oldCopyFits = false;
            try
            {
                var copy = SaveSystem.ReadFile(KeptPath(0));
                _oldCopyFits = !copy.Awakening.On && copy.Seed == world.Seed && Math.Abs(copy.SimTime - world.Awakening.StartTime) < 0.001;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not read the copy from before awakening: " + e.Message);
            }
            return _oldCopyFits;
        }

        private Mesh _insectMesh;
        private Material _frogMaterial, _insectMaterial;
        private readonly Matrix4x4[] _batch = new Matrix4x4[1023];

        private void Awake()
        {
            AutosaveOn = !Application.isBatchMode;
            CreateVisuals();
            NewWorld(seed);
        }

        public void NewWorld(ulong worldSeed)
        {
            LeaveTank();
            var world = World.CreateStarterTank(worldSeed, startingFrogs, startingInsects);
            world.Economy.StartMoneyMode(); // new games keep track of money; the Money menu can switch to the sandbox
            Sim = SimulationFactory.CreateDefault(world);
        }

        /// <summary>Puts one of the finished tanks behind the title screen ("Play this tank" carries on with it).</summary>
        public void ShowTitleTank(ShowcaseInfo info)
        {
            var world = Showcase.Create(info);
            LeaveTank();
            Sim = SimulationFactory.CreateDefault(world);
            LastMessage = info.Name;
        }

        /// <summary>
        /// Starts a new game on a generated map (see the New game window). Money mode starts with the
        /// usual money; the sandbox has everything free and the chosen sandbox switches.
        /// </summary>
        public void NewWorld(MapSettings map, bool moneyMode, int frogs, SandboxRules rules)
        {
            var world = World.CreateTank(map, frogs, startingInsects);
            LeaveTank();
            if (moneyMode) world.Economy.StartMoneyMode();
            world.Rules = rules;
            float scale = Sim != null ? Sim.TimeScale : 1f;
            Sim = SimulationFactory.CreateDefault(world);
            Sim.TimeScale = scale == 0f ? 1f : scale;
            LastMessage = "New " + map.Info.Name.ToLowerInvariant() + " tank";
        }

        /// <summary>Starts a new game on a shared map file: exactly its ground, devices and parts.</summary>
        public void NewWorld(MapFile map, bool moneyMode)
        {
            var world = map.CreateWorld(startingFrogs, startingInsects);
            if (moneyMode) world.Economy.StartMoneyMode();
            LeaveTank();
            map.ApplyBuild(world); // sandbox games get the map's build; in money mode it is earned
            float scale = Sim != null ? Sim.TimeScale : 1f;
            Sim = SimulationFactory.CreateDefault(world);
            Sim.TimeScale = scale == 0f ? 1f : scale;
            LastMessage = "New game on the map " + map.Name;
        }

        /// <summary>Starts a scenario as a new game (see the Scenarios tab of the New game window).</summary>
        public void StartScenario(ScenarioInfo info)
        {
            var world = Scenarios.Start(info);
            LeaveTank();
            Sim = SimulationFactory.CreateDefault(world);
            Sim.TimeScale = 1f;
            LastMessage = "Scenario: " + info.Name;
        }

        /// <summary>Starts story mode as a new game: Uncle Ferris's shop, and Pip in its jar.</summary>
        public void StartStory(ulong storySeed)
        {
            var world = Story.Start(storySeed);
            LeaveTank();
            Sim = SimulationFactory.CreateDefault(world);
            Sim.TimeScale = 1f;
            LastMessage = "Story: chapter 1, " + Story.Chapters[0].Title;
        }

        /// <summary>
        /// "Awaken this tank" (Alternative reality): keeps a copy of the tank exactly as it is in its own
        /// save file, then this tank carries on as the copy where the frogs start to wake up.
        /// </summary>
        public bool AwakenThisTank()
        {
            if (Sim.World.Awakening.On) return false;
            ulong name;
            do name = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0); while (name == 0 || File.Exists(KeptPath(name)));
            try
            {
                SaveSystem.WriteFile(KeptPath(name), Sim.World);
            }
            catch (Exception e)
            {
                LastMessage = "Could not keep a copy of the tank, so it was not awakened: " + Words.Why(e);
                Debug.LogException(e);
                return false;
            }
            AwakeningState.Start(Sim.World);
            Sim.World.Awakening.KeptAs = name;
            LastMessage = "The tank as it was is kept in its own save. This one is waking up.";
            Debug.Log("Kept the tank as it was in " + ShopSavePath); // (the file's full name is too long for the menus)
            return true;
        }

        /// <summary>
        /// "Begin again": back to an ordinary tank. Opens this tank as it was before it was awakened, or,
        /// if there is no copy of it, turns this one back (see <see cref="World.EndAwakening"/>). The tank
        /// on screen is autosaved first either way, if autosave is on.
        /// </summary>
        public void BeginAgain()
        {
            if (!Sim.World.Awakening.On) return;
            if (HasShopSave)
            {
                LoadShopSave();
                return;
            }
            LeaveTank();
            Sim.World.EndAwakening();
            if (Sim.TimeScale == 0f) Sim.TimeScale = 1f;
            LastMessage = "The tank is an ordinary tank again";
        }

        /// <summary>Opens the tank as it was before it was awakened (replacing the one on screen).</summary>
        public void LoadShopSave()
        {
            try
            {
                Open(ShopSavePath);
                if (Sim.TimeScale == 0f) Sim.TimeScale = 1f;
                LastMessage = "Opened the tank as it was before awakening";
            }
            catch (Exception e)
            {
                LastMessage = "Could not open it: " + Words.Why(e);
                Debug.LogWarning(LastMessage + " " + e.Message);
            }
        }

        public void QuickSave()
        {
            try
            {
                SaveSystem.WriteFile(QuickSavePath, Sim.World);
                LastMessage = "Saved the tank";
                Saves++;
            }
            catch (Exception e)
            {
                LastMessage = "Could not save: " + Words.Why(e);
                Debug.LogException(e);
            }
            _note = LastMessage; // the menus pop it up
            Debug.Log(LastMessage + " (" + QuickSavePath + ")");
        }

        /// <summary>Swaps in a tank kept in memory (the speed test uses this to undo itself).</summary>
        public void Restore(World world, float timeScale)
        {
            Sim = SimulationFactory.CreateDefault(world);
            Sim.TimeScale = timeScale;
        }

        public void QuickLoad()
        {
            if (File.Exists(QuickSavePath)) OpenSave(QuickSavePath);
            else LastMessage = "There's no quick save to load yet. Press Save first, or open an autosave from Menu, Files.";
            _note = LastMessage;
        }

        /// <summary>Opens a save file (the quick save or an autosave), replacing the tank on screen.</summary>
        public void OpenSave(string path)
        {
            try
            {
                Open(path);
                LastMessage = "Loaded the tank";
            }
            catch (Exception e)
            {
                LastMessage = "Could not load it: " + Words.Why(e);
                Debug.LogWarning(LastMessage + " " + e.Message);
            }
        }

        private void Open(string path)
        {
            FinishWriting(); // it may be the very file being written
            var world = SaveSystem.ReadFile(path); // read first: if this fails, the tank on screen stays
            bool kept = LeaveTank();
            float scale = Sim != null ? Sim.TimeScale : 1f;
            Sim = SimulationFactory.CreateDefault(world);
            Sim.TimeScale = scale;
            _loaded = true;
            // Carrying on from the newest autosave writes over it, rather than using up a second file for the same tank.
            _autosaveIsThisTank = !kept && path == Autosaves.PathOf(0);
        }

        // ---------------------------------------------------------------- saving by itself

        private Autosaves _autosaves;
        /// <summary>The automatic save files, next to the quick save.</summary>
        public Autosaves Autosaves
        {
            get => _autosaves ?? (_autosaves = new Autosaves(Path.GetDirectoryName(QuickSavePath)));
            set => _autosaves = value;
        }
        /// <summary>The newest save of any kind (what Continue opens), or null.</summary>
        public string NewestSavePath => Autosaves.Newest(QuickSavePath);
        /// <summary>Whether the game saves by itself at all. Off in automated test runs, which must not touch real saves.</summary>
        public bool AutosaveOn { get; set; }
        /// <summary>True while the title screen is up: the tank behind it isn't being played.</summary>
        public bool AtTitle { get; set; }

        /// <summary>A tank played for less than this since its last autosave isn't worth saving again when it is replaced.</summary>
        private const float WorthKeeping = 10f;
        /// <summary>Seconds of play (real time, also while paused) since the last autosave.</summary>
        private float _sinceAutosave;
        /// <summary>The newest autosave file holds this same tank, so it can be written over.</summary>
        private bool _autosaveIsThisTank;
        private bool _loaded;
        private Task _writing;
        private string _note;

        /// <summary>Hands over the note about the last autosave, once (the menus pop it up).</summary>
        public bool TakeNote(out string note)
        {
            note = _note;
            _note = null;
            return note != null;
        }

        private void UpdateAutosave(float dt)
        {
            if (_writing != null && _writing.IsCompleted) FinishWriting();
            if (AtTitle || PerformanceBenchmark.AnyRunning) return; // the speed test's tank isn't the player's
            _sinceAutosave += Mathf.Min(dt, 1f);
            if (_sinceAutosave >= GameSettings.AutosaveMinutes * 60f && KeepTank(WorthKeeping)) _note = "Autosaved";
        }

        /// <summary>
        /// Saves the tank to the autosave file, if autosave is on and the tank has been played for
        /// <paramref name="atLeast"/> seconds since last time. The tank is copied to memory at once and
        /// written to disk in the background, so play doesn't stall on a slow disk.
        /// </summary>
        public bool KeepTank(float atLeast = 0f)
        {
            if (!CanKeepTank(atLeast)) return false;
            FinishWriting();
            _sinceAutosave = 0f; // also after a failure, so it tries again later and not every frame
            try
            {
                byte[] save = SaveSystem.ToBytes(Sim.World);
                bool newTank = !_autosaveIsThisTank;
                var files = Autosaves;
                _writing = Task.Run(() => files.Write(save, newTank));
                _autosaveIsThisTank = true;
                return true;
            }
            catch (Exception e)
            {
                AutosaveFailed(e);
                return false;
            }
        }

        private bool CanKeepTank(float atLeast) =>
            AutosaveOn && GameSettings.AutosaveMinutes != 0 && Sim != null && !AtTitle && !PerformanceBenchmark.AnyRunning
            && _sinceAutosave >= atLeast;

        /// <summary>Waits for an autosave still being written, and reports it if it failed.</summary>
        public void FinishWriting()
        {
            if (_writing == null) return;
            var writing = _writing;
            _writing = null;
            try { writing.Wait(); }
            catch (AggregateException e)
            {
                _autosaveIsThisTank = false;
                AutosaveFailed(e.InnerException ?? e);
            }
        }

        private void AutosaveFailed(Exception e)
        {
            _note = "Autosave failed: " + Words.Why(e);
            Debug.LogWarning(_note + " " + e.Message);
        }

        /// <summary>Another tank is about to take this one's place: autosaves this one first. True if it did.</summary>
        private bool LeaveTank()
        {
            bool kept = KeepTank(WorthKeeping);
            _autosaveIsThisTank = false;
            _loaded = false;
            _sinceAutosave = 0f;
            return kept;
        }

        private void OnApplicationQuit()
        {
            // A tank that was opened or autosaved is always kept, so Continue carries on right here. A
            // brand new one is only kept once it has been played a little.
            KeepTank(KeptOnQuitAfter);
            FinishWriting();
        }

        private float KeptOnQuitAfter => _loaded || _autosaveIsThisTank ? 0f : WorthKeeping;
        /// <summary>Whether quitting right now would autosave the tank (the Quit question tells the player).</summary>
        public bool SavesOnQuit => CanKeepTank(KeptOnQuitAfter);

        private void Update()
        {
            HandleKeys();
            UpdateFocus();
            UpdateAutosave(Time.unscaledDeltaTime);
            // Daily requests follow real days on this computer; the simulation never reads the clock itself.
            Sim.World.Requests.Today = RequestBoard.DayNumber(System.DateTime.Now);
            Sim.Advance(Time.deltaTime);
            RenderClock.Set(MovementAlpha());
        }

        /// <summary>How far the movement system is towards its next step (0 to 1), so drawing can blend between steps.</summary>
        private float MovementAlpha()
        {
            foreach (var e in Sim.Systems) if (e.System is MovementSystem) return e.Alpha;
            return 1f;
        }

        /// <summary>False while the speed test measures the game without the animals drawn.</summary>
        public bool DrawAnimals { get; set; } = true;

        private void LateUpdate()
        {
            // Headless runs (automated tests, servers) have no GPU to draw with.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || !DrawAnimals) return;
            Frogs?.Draw(Sim.World, Time.time, Time.deltaTime * Sim.TimeScale);
            if (Insects != null && Insects.Ready) Insects.Draw(Sim.World.Agents, Time.time, true, Time.deltaTime * Sim.TimeScale);
            else DrawInsects();
            // The cleanup crew in the soil, near the camera (Phase 8 part 4).
            var cam = Camera.main;
            if (Insects != null && cam != null) Insects.DrawCrew(Sim.World, cam.transform.position, Time.time);
            if (Insects != null && cam != null) Insects.DrawFlies(Sim.World, cam.transform.position, Time.time);
        }

        /// <summary>The crickets, with moving legs (see InsectRenderer); null or not Ready means plain specks.</summary>
        public InsectRenderer Insects { get; private set; }

        /// <summary>
        /// Tells the simulation where the camera is looking, so animals far out of view can think
        /// less often. Zoomed out over the whole tank, everything counts as in view.
        /// </summary>
        private void UpdateFocus()
        {
            var cam = Camera.main;
            var orbit = cam != null ? cam.GetComponent<OrbitCamera>() : null;
            var world = Sim.World;
            world.HasFocus = orbit != null;
            if (orbit == null) return;
            world.FocusX = orbit.target.x;
            world.FocusZ = orbit.target.z;
            world.FocusRadius = Mathf.Max(4f, orbit.distance * 0.7f);
        }

        private void HandleKeys()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            // The keys are the player's own (Settings window); none act while typing in a text box.
            if (GameSettings.Pressed(GameAction.QuickSave)) QuickSave();
            if (GameSettings.Pressed(GameAction.QuickLoad)) QuickLoad();
            if (GameSettings.Pressed(GameAction.Pause)) Sim.TimeScale = Sim.TimeScale == 0f ? 1f : 0f;
            if (FirstPersonCamera.Active) return; // the number keys pick from the hotbar there
            if (GameSettings.Pressed(GameAction.Speed1)) Sim.TimeScale = 1f;
            if (GameSettings.Pressed(GameAction.Speed2)) Sim.TimeScale = 2f;
            if (GameSettings.Pressed(GameAction.Speed3)) Sim.TimeScale = 4f;
#endif
        }

        private void DrawInsects()
        {
            if (_insectMaterial == null || _insectMesh == null) return;
            var a = Sim.World.Agents;
            var rp = new RenderParams(_insectMaterial);
            const float size = 0.06f;
            var scale = new Vector3(size, size * 0.6f, size * 1.3f);
            int n = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Insect) continue;
                var pos = RenderClock.PositionOf(a, i) + Vector3.up * (scale.y * 0.5f);
                _batch[n++] = Matrix4x4.TRS(pos, Facing(a, i), scale);
                if (n == _batch.Length) { Graphics.RenderMeshInstanced(rp, _insectMesh, 0, _batch, n); n = 0; }
            }
            if (n > 0) Graphics.RenderMeshInstanced(rp, _insectMesh, 0, _batch, n);
        }

        /// <summary>The frogs, eggs and tadpoles on screen (shapes, poses and colours: see FrogRenderer).</summary>
        public FrogRenderer Frogs { get; private set; }

        private static Quaternion Facing(AgentStore a, int i)
        {
            var facing = new Vector3(a.VelX[i], 0f, a.VelZ[i]);
            return facing.sqrMagnitude > 1e-12f ? Quaternion.LookRotation(facing) : Quaternion.identity;
        }

        /// <summary>The brain system, used by the inspector to show what a frog is thinking.</summary>
        public BrainSystem Brain
        {
            get
            {
                foreach (var e in Sim.Systems) if (e.System is BrainSystem b) return b;
                return null;
            }
        }

        /// <summary>Frogs built from code-made shapes and painted by the skin and eye shaders (FrogRenderer); crickets made the same way (InsectRenderer), with dark specks as the fallback.</summary>
        private void CreateVisuals()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _insectMesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Destroy(cube);
            _frogMaterial = GameMaterials.Load("Frog");
            _insectMaterial = GameMaterials.Load("Insect");
            Frogs = new FrogRenderer(_frogMaterial, GameMaterials.Load("FrogSkin"), GameMaterials.Load("FrogEye"), GameMaterials.Load("Light"), GameMaterials.Load("Halo"));
            Insects = new InsectRenderer(GameMaterials.Load("Leaves"));
        }

        public bool VisualsReady => Frogs != null && Frogs.Ready && _insectMaterial != null && _insectMesh != null;
    }
}
