using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Builds the sandbox at runtime: the terrain, the lights, glass tank and camera effects, orbit camera, the simulation
    /// runner, the building tools and menus, and the debug overlay. The Sandbox scene
    /// contains only this one object, which keeps the scene file tiny and merge-friendly.
    /// </summary>
    public sealed class SandboxBootstrap : MonoBehaviour
    {
        public ulong seed = 12345;
        public int startingFrogs = 8;
        public int startingInsects = 80;

        public SimulationRunner Runner { get; private set; }
        public DebugOverlay Overlay { get; private set; }
        public TerrainView Terrain { get; private set; }
        public ToolController Tools { get; private set; }
        public GameHud Hud { get; private set; }
        public PerformanceBenchmark Benchmark { get; private set; }
        public PartView PartView { get; private set; }
        public FrogAudio Audio { get; private set; }
        public Diagnostics Diagnostics { get; private set; }
        public TankVisuals Visuals { get; private set; }
        public FirstPersonCamera FirstPerson { get; private set; }
        public NightLights Night { get; private set; }
        public GameMusic Music { get; private set; }

        private void Awake()
        {
            var runnerGo = new GameObject("Simulation");
            runnerGo.SetActive(false);
            Runner = runnerGo.AddComponent<SimulationRunner>();
            Runner.seed = seed;
            Runner.startingFrogs = startingFrogs;
            Runner.startingInsects = startingInsects;
            runnerGo.SetActive(true); // Awake runs now, with the settings above

            Audio = runnerGo.AddComponent<FrogAudio>();
            Audio.runner = Runner;
            Runner.Frogs.Audio = Audio;

            var terrainGo = new GameObject("Tank Terrain");
            Terrain = terrainGo.AddComponent<TerrainView>();
            Terrain.runner = Runner;

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            // The lamp, the room, the glass tank and the camera effects (see TankVisuals).
            var visualsGo = new GameObject("Tank Visuals");
            Visuals = visualsGo.AddComponent<TankVisuals>();
            Visuals.runner = Runner;
            // Night: lamps glow, the tank lamp dims, insects gather round lights (infrastructure part 4).
            Night = visualsGo.AddComponent<NightLights>();
            Night.runner = Runner;
            Night.visuals = Visuals;
            var orbit = cam.GetComponent<OrbitCamera>();
            if (orbit == null) orbit = cam.gameObject.AddComponent<OrbitCamera>();
            orbit.target = new Vector3(0f, 1f, 0f);

            Overlay = gameObject.AddComponent<DebugOverlay>();
            Overlay.runner = Runner;
            Benchmark = gameObject.AddComponent<PerformanceBenchmark>();
            Benchmark.runner = Runner;
            Overlay.benchmark = Benchmark;

            var devices = gameObject.AddComponent<DeviceView>();
            PartView = gameObject.AddComponent<PartView>();
            Tools = gameObject.AddComponent<ToolController>();
            Hud = gameObject.AddComponent<GameHud>();
            devices.runner = Runner;
            devices.tools = Tools;
            PartView.runner = Runner;
            PartView.tools = Tools;
            Benchmark.parts = PartView;
            Overlay.parts = PartView;
            gameObject.AddComponent<AutoSharpness>();
            Tools.runner = Runner;
            Tools.hud = Hud;
            Tools.deviceView = devices;
            // First-person build mode (F) rides on the main camera next to the orbit camera.
            FirstPerson = cam.gameObject.GetComponent<FirstPersonCamera>();
            if (FirstPerson == null) FirstPerson = cam.gameObject.AddComponent<FirstPersonCamera>();
            FirstPerson.runner = Runner;
            FirstPerson.tools = Tools;
            orbit.runner = Runner;
            orbit.hud = Hud;
            Hud.runner = Runner;
            Hud.tools = Tools;
            Hud.terrainView = Terrain;
            Hud.benchmark = Benchmark;
            Hud.overlay = Overlay;
            Diagnostics = gameObject.AddComponent<Diagnostics>();
            Diagnostics.runner = Runner;
            Hud.diagnostics = Diagnostics;

            // Background music: calm pieces made up for this tank (see GameMusic).
            var musicGo = new GameObject("Music");
            musicGo.transform.SetParent(runnerGo.transform, false);
            musicGo.AddComponent<AudioSource>();
            Music = musicGo.AddComponent<GameMusic>();
            Music.runner = Runner;
            Music.hud = Hud;
            Music.frogAudio = Audio;
        }
    }
}
