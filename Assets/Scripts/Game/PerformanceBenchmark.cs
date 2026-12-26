using System.IO;
using System.Text;
using FrogTerrarium.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The performance check: press B (or F8, or the Speed test button) to top the tank up to 500 animals (100 frogs of all
    /// species and 400 crickets) and 150 building pieces of every kind (landmarks, playground pieces and
    /// lamps among them), switch to night so the lamps light up, then measure frame rate and simulation time for 20 seconds. The target is
    /// 60 frames per second with the simulation under 4 ms per tick. V-sync is switched off while
    /// measuring, so the result shows what the PC can really do rather than the monitor's refresh rate.
    /// The result shows in the debug overlay and is saved to benchmark.txt next to the saves.
    ///
    /// Then comes the breakdown: for a few seconds each, one costly thing is switched off (shadows,
    /// screen effects, ambient occlusion, edge smoothing, lamp lights, the animals, the pieces, the
    /// ground's detail, the painted room) or
    /// the picture is drawn smaller, and the frame time is measured again. The difference is what
    /// that thing costs on this computer, so a slow laptop shows exactly where its time goes.
    ///
    /// The tank is put back exactly as it was when the test ends: the extra animals, the money they
    /// cost and the dirt they made all go. (The first playtest showed why: pressing it in money mode
    /// left 100 free frogs that dirtied the tank and emptied the bank for the rest of the game.)
    /// </summary>
    public sealed class PerformanceBenchmark : MonoBehaviour
    {
        public SimulationRunner runner;
        public PartView parts;

        /// <summary>The breakdown steps, in order: what each one switches off.</summary>
        public static readonly string[] PhaseNames =
        {
            "shadows off", "screen effects off (glow, focus blur, colour)", "ambient occlusion off", "edge smoothing off",
            "lamp lights off", "frogs and crickets hidden", "pieces hidden", "drawn at 3/4 size", "drawn at 1/2 size",
            "shadows, effects, occlusion and smoothing all off",
            "ground without its detail", "room behind the tank plain",
        };
        /// <summary>Which steps switch one thing off (the others draw a smaller picture, or switch several things off at once).</summary>
        private static bool OneThing(int k) => k < 7 || k > 9;
        private static readonly int PlainGroundId = Shader.PropertyToID("_FrogPlainGround");
        public const float PhaseSettle = 1f, PhaseSeconds = 3f, BaselineSeconds = 2f;
        /// <summary>Average milliseconds per frame in each breakdown step (0 = not measured).</summary>
        public double[] PhaseMs { get; } = new double[PhaseNames.Length];
        /// <summary>
        /// Milliseconds per frame with everything on, measured just before each step. A laptop's speed
        /// drifts (it warms up, the power plan changes its mind), so each step is compared with a
        /// measurement taken seconds before it, not with the main run a minute earlier.
        /// </summary>
        public double[] PhaseBaseMs { get; } = new double[PhaseNames.Length];
        private bool _phaseBaseline;
        /// <summary>The breakdown step running now, or -1.</summary>
        public int Phase { get; private set; } = -1;

        public const int TargetFrogs = 100, TargetInsects = 400;
        /// <summary>Building pieces the test tops the tank up to, and how many of them at least are lamps.</summary>
        public const int TargetParts = 150, TargetLamps = 12;

        /// <summary>
        /// The test only picks pieces from the first this-many kinds in the catalogue (everything up
        /// to the climbing vine, as it was at Phase 8 part 6). Adding new kinds of piece used to change
        /// which 150 pieces the test built (more or fewer lamps, different landmarks), so two results
        /// could differ only because the test tank did. With the list frozen, every test builds the
        /// same tank and results can be compared from one version to the next.
        /// </summary>
        public const int PieceKindsTested = 125;
        public const float Duration = 20f;

        /// <summary>
        /// Seconds after the start that are not measured: the first frames build every new frog,
        /// piece and lamp at once (one 393 ms frame on a laptop), which is the test's own doing, not
        /// what playing feels like.
        /// </summary>
        public const float WarmUp = 1f;
        private float _warming;
        public const float TargetFps = 60f;
        public const double TickBudgetMs = 4.0;

        public bool Running { get; private set; }
        /// <summary>True while any speed test is running (playtest stats skip those minutes).</summary>
        public static bool AnyRunning { get; private set; }
        public string Status { get; private set; } = "";
        public string ResultPath => Path.Combine(Application.persistentDataPath, "benchmark.txt");

        private float _elapsed, _worstMs;
        private double _worstSimMs, _lastSimMs;
        private bool _worstGc;
        private int _worstVoices, _lastGc, _stutters;
        private float _worstAt;
        private double _worstCodeMs, _worstRebuildMs;
        /// <summary>The slowest few frames of the test: how long, how far into it, and how much of each was the game's own code (-1 if not timed).</summary>
        private const int SlowestKept = 5;
        private readonly float[] _slowMs = new float[SlowestKept], _slowAt = new float[SlowestKept];
        private readonly double[] _slowCode = new double[SlowestKept];
        /// <summary>For the last result: seconds into the test of the worst frame, and frames over 50 ms (a stutter you can see).</summary>
        public float WorstAt => _worstAt;
        public int Stutters => _stutters;

        private void NoteSlowest(float ms, float at, double code)
        {
            int k = SlowestKept - 1;
            if (ms <= _slowMs[k]) return;
            for (; k > 0 && _slowMs[k - 1] < ms; k--)
            {
                _slowMs[k] = _slowMs[k - 1]; _slowAt[k] = _slowAt[k - 1]; _slowCode[k] = _slowCode[k - 1];
            }
            _slowMs[k] = ms; _slowAt[k] = at; _slowCode[k] = code;
        }
        /// <summary>For the last result: the game simulation's ms around the worst frame, whether a garbage cleanup ran, and how many sets of frog calls were made into sound.</summary>
        public double WorstSimMs => _worstSimMs;
        public bool WorstHadCleanup => _worstGc;
        public int WorstVoicesMade => _worstVoices;
        private int _frames, _slowFrames;
        private double _simMs;
        private long _brainTicksAtStart;
        private int _agentSum;
        private int _savedVSync, _savedTargetFps;
        private byte[] _tankBefore;
        private World _testWorld;
        private float _scaleBefore;
        private int _nightBefore = -1;
        private double _partsMs;
        private int _partsCount, _lightsCount, _shapes;
        private bool _mainDone;
        private float _fps, _phaseTime, _phaseMeasured, _scaleOfPicture = -1f;
        private int _phaseFrames;
        private readonly System.Collections.Generic.List<float> _phaseFrameMs = new System.Collections.Generic.List<float>(1024);
        private double _mainMs, _msPerTick, _partsMsPerFrame;
        private int _agentsAverage, _shapesPerFrame;

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (GameSettings.Pressed(GameAction.SpeedTest) && !Running) Begin();
#endif
            if (!Running) return;
            if (GetComponent<FrameClock>() == null) { gameObject.AddComponent<FrameClock>(); gameObject.AddComponent<FrameClockEnd>(); }
            float dt = Time.unscaledDeltaTime;
            if (_mainDone) { StepBreakdown(dt); return; }
            if (_warming < WarmUp)
            {
                _warming += dt;
                Status = "Benchmark running... getting ready";
                if (_warming >= WarmUp) _brainTicksAtStart = BrainTicks();
                return;
            }
            _elapsed += dt;
            _frames++;
            float ms = dt * 1000f;
            // What else happened around the worst frame, so its cause can be told apart: the game's
            // own simulation, the .NET garbage cleanup, or new frog calls being made into sound.
            int gc = System.GC.CollectionCount(0);
            double sim = System.Math.Max(runner.Sim.LastAdvanceMs, _lastSimMs);
            // The frame that just ended is the previous one: how much of it was the game's own code?
            double code = FrameClock.ScriptMsOf(Time.frameCount - 1);
            NoteSlowest(ms, _elapsed, code);
            if (ms > 50f) _stutters++;
            if (ms > _worstMs)
            {
                _worstMs = ms;
                _worstAt = _elapsed;
                _worstCodeMs = code;
                _worstRebuildMs = parts != null && parts.RebuiltFrame >= Time.frameCount - 1 ? parts.RebuildMs : 0;
                _worstSimMs = sim;
                _worstGc = gc != _lastGc;
                _worstVoices = FrogAudio.VoicesMadeIn(Time.frameCount) + FrogAudio.VoicesMadeIn(Time.frameCount - 1);
            }
            _lastGc = gc;
            _lastSimMs = runner.Sim.LastAdvanceMs;
            if (ms > 1000f / 30f) _slowFrames++;
            _simMs += runner.Sim.LastAdvanceMs;
            if (parts != null) { _partsMs += parts.LastBuildMs; _shapes += parts.ShapesDrawn; }
            _agentSum += runner.Sim.World.Agents.Count;
            Status = string.Format("Benchmark running... {0:0} s left", Duration - _elapsed);
            if (_elapsed >= Duration) EndMain();
        }

        public void Begin()
        {
            if (runner == null || runner.Sim == null) return;
            runner.KeepTank(10f); // autosave pauses during the test
            var world = runner.Sim.World;
            try { _tankBefore = SaveSystem.ToBytes(world); }
            catch (System.Exception e) { _tankBefore = null; Debug.LogWarning("Speed test could not remember the tank: " + e.Message); }
            _scaleBefore = runner.Sim.TimeScale;
            // Always the same test tank, seen from the same spot, whatever tank you are playing and
            // wherever the camera is: otherwise results from different days can't be compared. (Your
            // own tank is only swapped out once it is safely remembered, and comes back afterwards.)
            if (_tankBefore != null)
            {
                runner.Restore(World.CreateTank(MapSettings.Classic(TestSeed), runner.startingFrogs, runner.startingInsects), 1f);
                world = runner.Sim.World;
            }
            _testWorld = world;
            HoldCamera(world);
            var rng = world.Random.Get("benchmark");
            int frogs = world.Agents.CountOf(AgentKind.Frog), insects = world.Agents.CountOf(AgentKind.Insect);
            for (; frogs < TargetFrogs; frogs++)
            {
                world.FindDryGround(rng, -world.HalfSizeX, world.HalfSizeX, -world.HalfSizeZ, world.HalfSizeZ, out float x, out float z);
                world.AddFrog(x, z, (byte)(frogs % SpeciesCatalog.Frogs.Length), frogs % 2 == 0 ? Sex.Female : Sex.Male);
            }
            for (; insects < TargetInsects; insects++)
            {
                world.FindDryGround(rng, -world.HalfSizeX, world.HalfSizeX, -world.HalfSizeZ, world.HalfSizeZ, out float x, out float z);
                world.AddInsect(x, z, rng);
            }
            AddParts(world, rng);
            _partsCount = world.Parts.Count;
            _lightsCount = world.Parts.Lights.Count;
            // Night, so the lamps are lit (the real lights are the costly part on a laptop).
            _nightBefore = GameSettings.TankNight;
            GameSettings.TankNight = 2;
            runner.Sim.TimeScale = 1f;
            _savedVSync = QualitySettings.vSyncCount;
            _savedTargetFps = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            _elapsed = 0f; _worstMs = 0f; _worstAt = 0f; _worstCodeMs = -1; _worstRebuildMs = 0; _stutters = 0;
            for (int k = 0; k < SlowestKept; k++) { _slowMs[k] = 0f; _slowAt[k] = 0f; _slowCode[k] = -1; }
            _worstSimMs = 0; _worstGc = false; _worstVoices = 0; _lastSimMs = 0; _lastGc = System.GC.CollectionCount(0); _frames = 0; _slowFrames = 0; _simMs = 0; _agentSum = 0; _partsMs = 0; _shapes = 0;
            _mainDone = false; Phase = -1; _warming = 0f;
            for (int k = 0; k < PhaseMs.Length; k++) { PhaseMs[k] = 0; PhaseBaseMs[k] = 0; }
            _brainTicksAtStart = BrainTicks();
            Running = true;
            AnyRunning = true;
        }

        /// <summary>
        /// Tops the tank up with building pieces of every kind, lamps first, in free spots. Pieces
        /// that will not fit anywhere are skipped (the tank is put back afterwards anyway).
        /// </summary>
        private static void AddParts(World world, SeededRandom rng)
        {
            var lamps = new System.Collections.Generic.List<PartKind>();
            foreach (var info in Parts.All) if (info.LightRange > 0f && !Parts.FrogsOnly(info.Kind)) lamps.Add(info.Kind);
            int target = Mathf.Min(TargetParts, PartStore.MaxParts);
            int testedKinds = Mathf.Min(PieceKindsTested, Parts.All.Length);
            for (int tries = 0; world.Parts.Count < target && tries < target * 20; tries++)
            {
                bool lamp = lamps.Count > 0 && world.Parts.Lights.Count < TargetLamps;
                var kind = lamp ? lamps[(int)(rng.NextFloat() * lamps.Count) % lamps.Count]
                                : Parts.All[(int)(rng.NextFloat() * testedKinds) % testedKinds].Kind;
                var info = Parts.Info(kind);
                if (info.OnBackWall) continue;
                float x = (rng.NextFloat() * 2f - 1f) * world.HalfSizeX * 0.9f, z = (rng.NextFloat() * 2f - 1f) * world.HalfSizeZ * 0.9f;
                world.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = info.R, G = info.G, B = info.B }, world.Terrain, out _);
            }
        }

        /// <summary>
        /// Puts the tank back as it was before the test. If the player started a new game or loaded
        /// one meanwhile, that game is left alone.
        /// </summary>
        /// <summary>The seed of the test tank: a classic tank, the same one every time.</summary>
        public const ulong TestSeed = 12345;

        private OrbitCamera _heldCamera;
        private Vector3 _camTarget;
        private float _camDistance, _camYaw, _camPitch;
        private bool _camFollowing, _camLocked;

        /// <summary>Puts the camera at the test's fixed spot (looking down over the whole tank) and keeps it there.</summary>
        private void HoldCamera(World world)
        {
            var cam = Camera.main;
            _heldCamera = cam != null ? cam.GetComponent<OrbitCamera>() : null;
            if (_heldCamera == null) return;
            _camTarget = _heldCamera.target; _camDistance = _heldCamera.distance; _camYaw = _heldCamera.yaw; _camPitch = _heldCamera.pitch;
            _camFollowing = _heldCamera.following; _camLocked = _heldCamera.inputLocked;
            _heldCamera.following = false;
            _heldCamera.inputLocked = true;
            _heldCamera.target = Vector3.zero;
            _heldCamera.distance = Mathf.Max(18f, world.HalfSizeX * 1.8f);
            _heldCamera.yaw = 0f;
            _heldCamera.pitch = 45f;
        }

        private void ReleaseCamera()
        {
            if (_heldCamera == null) return;
            _heldCamera.target = _camTarget; _heldCamera.distance = _camDistance; _heldCamera.yaw = _camYaw; _heldCamera.pitch = _camPitch;
            _heldCamera.following = _camFollowing; _heldCamera.inputLocked = _camLocked;
            _heldCamera = null;
        }

        private void PutTankBack()
        {
            if (_tankBefore == null || runner.Sim.World != _testWorld) { _tankBefore = null; _testWorld = null; return; }
            try
            {
                runner.Restore(SaveSystem.FromBytes(_tankBefore), _scaleBefore);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Speed test could not put the tank back: " + e.Message);
            }
            _tankBefore = null;
            _testWorld = null;
        }

        private void OnDisable() => AnyRunning = false;

        private long BrainTicks()
        {
            foreach (var e in runner.Sim.Systems) if (e.System is BrainSystem) return e.TotalTicks;
            return 0;
        }

        /// <summary>Ends the test now, with the result so far (also used by tests).</summary>
        public void EndNow()
        {
            if (Running) Finish();
        }

        /// <summary>For tests: ends the main measurement now and starts the breakdown.</summary>
        public void SkipToBreakdown()
        {
            if (Running && !_mainDone) EndMain();
        }

        /// <summary>The 20 seconds are up: works out the main result, then starts the breakdown.</summary>
        private void EndMain()
        {
            if (_elapsed <= 0f) _elapsed = 0.001f;
            _fps = _frames / _elapsed;
            _mainMs = 1000.0 * _elapsed / Mathf.Max(1, _frames);
            // Read before the tank is put back: putting it back starts a fresh simulation with fresh counts.
            long ticks = BrainTicks() - _brainTicksAtStart;
            _msPerTick = ticks > 0 ? _simMs / ticks : 0;
            _agentsAverage = _agentSum / Mathf.Max(1, _frames);
            _partsMsPerFrame = _partsMs / Mathf.Max(1, _frames);
            _shapesPerFrame = _shapes / Mathf.Max(1, _frames);
            _mainDone = true;
            StartPhase(0);
        }

        private void StartPhase(int k, bool baseline = true)
        {
            Phase = k;
            _phaseBaseline = baseline;
            _phaseTime = 0f; _phaseMeasured = 0f; _phaseFrames = 0;
            _phaseFrameMs.Clear();
            if (!baseline) ApplyPhase(k);
            Status = string.Format("Benchmark: measuring what costs most, step {0} of {1} ({2}{3})...", k + 1, PhaseNames.Length, PhaseNames[k],
                baseline ? ": everything on first" : "");
        }

        private void StepBreakdown(float dt)
        {
            _phaseTime += dt;
            if (_phaseTime > PhaseSettle) { _phaseMeasured += dt; _phaseFrames++; _phaseFrameMs.Add(dt * 1000f); }
            if (_phaseTime < PhaseSettle + (_phaseBaseline ? BaselineSeconds : PhaseSeconds)) return;
            double ms = SteadyMs(_phaseFrameMs);
            if (_phaseBaseline) { PhaseBaseMs[Phase] = ms; StartPhase(Phase, false); return; }
            PhaseMs[Phase] = ms;
            RestoreGraphics();
            if (Phase + 1 < PhaseNames.Length) StartPhase(Phase + 1);
            else Finish();
        }

        /// <summary>
        /// The usual frame time of a breakdown step: the average of its frames, leaving out one-off
        /// hitches (frames more than twice as long as the middle frame). A hitch, such as the graphics
        /// driver getting a new kind of drawing ready, would otherwise make a step look costlier or
        /// cheaper than it is. The worst-frame and slowest-frames lines still count every frame.
        /// </summary>
        public static double SteadyMs(System.Collections.Generic.IList<float> frameMs)
        {
            int n = frameMs.Count;
            if (n == 0) return 0;
            var sorted = new float[n];
            frameMs.CopyTo(sorted, 0);
            System.Array.Sort(sorted);
            double middle = n % 2 == 1 ? sorted[n / 2] : 0.5 * (sorted[n / 2 - 1] + sorted[n / 2]);
            double sum = 0;
            int kept = 0;
            foreach (float ms in sorted)
                if (ms <= 2.0 * middle) { sum += ms; kept++; }
            return kept > 0 ? sum / kept : middle;
        }

        /// <summary>What breakdown step k saves: the everything-on measurement just before it, less the step itself.</summary>
        public double Saves(int k) => (PhaseBaseMs[k] > 0 ? PhaseBaseMs[k] : _mainMs) - PhaseMs[k];

        private static UniversalRenderPipelineAsset Pipeline => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        /// <summary>Switches off what breakdown step k measures (RestoreGraphics puts it all back).</summary>
        private void ApplyPhase(int k)
        {
            var cam = Camera.main;
            var data = cam != null ? cam.GetUniversalAdditionalCameraData() : null;
            var urp = Pipeline;
            if (urp != null && _scaleOfPicture < 0f) _scaleOfPicture = urp.renderScale;
            bool all = k == 9;
            if ((k == 0 || all) && data != null) data.renderShadows = false;
            if ((k == 1 || all) && data != null) data.renderPostProcessing = false;
            if ((k == 2 || all) && urp != null) GraphicsSafety.SetAmbientOcclusion(urp, false);
            if (k == 3 || all)
            {
                if (urp != null) urp.msaaSampleCount = 1;
                if (cam != null) cam.allowMSAA = false;
            }
            if (k == 4) NightLights.Off = true;
            if (k == 5) runner.DrawAnimals = false;
            if (k == 6 && parts != null) parts.enabled = false;
            if (k == 7 && urp != null) urp.renderScale = 0.75f;
            if (k == 8 && urp != null) urp.renderScale = 0.5f;
            if (k == 10) Shader.SetGlobalFloat(PlainGroundId, 1f);
            if (k == 11) RoomView.Plain = true;
        }

        /// <summary>Puts every graphics setting the breakdown touches back as the game had it.</summary>
        private void RestoreGraphics()
        {
            var cam = Camera.main;
            var data = cam != null ? cam.GetUniversalAdditionalCameraData() : null;
            if (data != null) data.renderShadows = true;
            var urp = Pipeline;
            if (urp != null && _scaleOfPicture > 0f) urp.renderScale = _scaleOfPicture;
            _scaleOfPicture = -1f;
            GraphicsSafety.Apply(cam); // edge smoothing, screen effects and ambient occlusion, as the graphics level wants them
            NightLights.Off = false;
            Shader.SetGlobalFloat(PlainGroundId, 0f);
            RoomView.Plain = false;
            if (runner != null) runner.DrawAnimals = true;
            if (parts != null) parts.enabled = true;
        }

        private void Finish()
        {
            if (!_mainDone)
            {
                // Ended early (by a test): no breakdown.
                _mainDone = true;
                if (_elapsed <= 0f) _elapsed = 0.001f;
                _fps = _frames / _elapsed;
                _mainMs = 1000.0 * _elapsed / Mathf.Max(1, _frames);
                long ticks = BrainTicks() - _brainTicksAtStart;
                _msPerTick = ticks > 0 ? _simMs / ticks : 0;
                _agentsAverage = _agentSum / Mathf.Max(1, _frames);
                _partsMsPerFrame = _partsMs / Mathf.Max(1, _frames);
                _shapesPerFrame = _shapes / Mathf.Max(1, _frames);
            }
            if (Phase >= 0) RestoreGraphics();
            Phase = -1;
            Running = false;
            AnyRunning = false;
            PutTankBack();
            ReleaseCamera();
            if (_nightBefore >= 0) { GameSettings.TankNight = _nightBefore; _nightBefore = -1; }
            QualitySettings.vSyncCount = _savedVSync;
            Application.targetFrameRate = _savedTargetFps;

            bool pass = _fps >= TargetFps && _msPerTick < TickBudgetMs;
            var sb = new StringBuilder();
            sb.AppendFormat("Benchmark {0}: {1:0} FPS average ({2:0.0} ms a frame), worst frame {3:0.0} ms, {4} slow frames, sim {5:0.00} ms per tick, {6} animals, {7} pieces ({8} lamps). Your tank is back as it was.",
                pass ? "PASSED" : "FAILED", _fps, _mainMs, _worstMs, _slowFrames, _msPerTick, _agentsAverage, _partsCount, _lightsCount);
            // Which of the costlier looks were on, so two results can be compared fairly.
            sb.AppendFormat("\nHigh detail {0}, lens {1}, focus blur {2}. Pieces: {3:0.00} ms a frame of game work placing {4} shapes (the rest of their cost is the graphics chip).",
                TankVisuals.UseRichLooks ? "on" : "off", MacroLens.Name(GameSettings.Lens), GameSettings.DepthOfField && MacroLens.Blurs(GameSettings.Lens) ? "on" : "off",
                _partsMsPerFrame, _shapesPerFrame);
            sb.AppendFormat("\nWorst frame: {0:0.0} s into the test, game code {1} of it (the rest is drawing and the engine), game simulation {2:0.0} ms, pieces laid out afresh {5}, garbage cleanup {3}, {4} new frog calls made.",
                _worstAt, _worstCodeMs >= 0 ? _worstCodeMs.ToString("0.0") + " ms" : "not timed", _worstSimMs, _worstGc ? "yes" : "no", _worstVoices,
                _worstRebuildMs > 0 ? _worstRebuildMs.ToString("0.0") + " ms" : "no");
            sb.AppendFormat("\nSlowest frames: ");
            for (int k = 0; k < SlowestKept && _slowMs[k] > 0f; k++)
                sb.AppendFormat(k == 0 ? "{0:0} ms at {1:0.0} s (code {2})" : ", {0:0} ms at {1:0.0} s (code {2})",
                    _slowMs[k], _slowAt[k], _slowCode[k] >= 0 ? _slowCode[k].ToString("0") : "?");
            sb.AppendFormat(". {0} frames over 50 ms.", _stutters);
            int biggest = -1;
            for (int k = 0; k < PhaseNames.Length; k++)
                if (OneThing(k) && PhaseMs[k] > 0 && (biggest < 0 || Saves(k) > Saves(biggest))) biggest = k;
            if (biggest >= 0) sb.AppendFormat("\nBiggest single cost: {0} saves {1:0.0} ms a frame.", PhaseNames[biggest], Saves(biggest));
            for (int k = 0; k < PhaseNames.Length; k++)
                if (PhaseMs[k] > 0) sb.AppendFormat("\n  {0}: {1:0.0} ms a frame ({2:0} FPS, saves {3:0.0} ms)", PhaseNames[k], PhaseMs[k], 1000.0 / PhaseMs[k], Saves(k));
            Status = sb.ToString();
            string details = Status + "\n"
                + string.Format("Pieces: {0:0.00} ms per frame placing {1} shapes.\n", _partsMsPerFrame, _shapesPerFrame)
                + "Target: " + TargetFps + " FPS and under " + TickBudgetMs + " ms per tick with " + (TargetFrogs + TargetInsects) + " animals.\n"
                + "Graphics level: " + GraphicsSafety.LevelName(GraphicsSafety.Level) + "\n"
                + "GPU: " + SystemInfo.graphicsDeviceName + "\nCPU: " + SystemInfo.processorType + " (" + SystemInfo.processorCount + " threads)\n"
                + "RAM: " + SystemInfo.systemMemorySize + " MB\nScreen: " + Screen.width + "x" + Screen.height + "\n"
                + "Date: " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n";
            Debug.Log(details);
            try { File.WriteAllText(ResultPath, details); }
            catch (System.Exception e) { Debug.LogWarning("Could not save benchmark result: " + e.Message); }
        }
    }
}
