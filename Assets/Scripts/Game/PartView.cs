using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Draws the building parts, each in the colour the player picked. Natural parts (rocks, logs,
    /// plants, ferns, moss and so on) use the shapes from <see cref="NatureShapes"/>; walls, posts,
    /// decks, ramps and the playground pieces use <see cref="MadeShapes"/>, with their moving bits
    /// (the air tunnel's fan, the elevator car, cable and pulley, the teleporter's lights) moved
    /// every frame. All are painted by the nature shader. If its materials are missing or the
    /// graphics chip cannot draw them, everything falls back to Unity's built-in cube, sphere and
    /// cylinder. Also draws the "ghost" of a part or blueprint
    /// being placed: tinted green where it fits and red where it does not. Reads the simulation;
    /// never changes it.
    /// </summary>
    public sealed class PartView : MonoBehaviour
    {
        public SimulationRunner runner;
        public ToolController tools;

        private Mesh _cube, _cylinder, _sphere;
        private World _world;
        private Material _material, _nature, _leaves;
        // Natural part shapes, made once each: kind * Variants + variant.
        private readonly Dictionary<int, Mesh> _natureMeshes = new Dictionary<int, Mesh>();
        private readonly Matrix4x4[] _batch = new Matrix4x4[1023];
        private readonly Dictionary<long, Batch> _batches = new Dictionary<long, Batch>();

        private sealed class Batch
        {
            public Mesh Mesh;
            public Material Material;
            public MaterialPropertyBlock Colour;
            public readonly List<Matrix4x4> Items = new List<Matrix4x4>();
        }

        /// <summary>One shape worked out: which batch it goes in, and where.</summary>
        private struct Entry
        {
            public Batch Batch;
            public Matrix4x4 Matrix;
        }

        /// <summary>A still part's shapes (a run of entries) and the box round them, for skipping it when off screen.</summary>
        private struct StillPart
        {
            public Bounds Box;
            public int Start, Count;
        }

        private readonly List<Entry> _stillEntries = new List<Entry>(), _frameEntries = new List<Entry>();
        private readonly List<StillPart> _stillParts = new List<StillPart>();
        private List<Entry> _target;

        /// <summary>Parts not drawn last frame because they were outside the camera's view.</summary>
        public int PartsSkipped { get; private set; }

        // Parts that never move (everything but the pieces in AddMade's moving-bits switch) are worked
        // out only when something changes, not every frame: a big build has hundreds of them.
        private int _stillPartsVersion = -1, _stillTerrainVersion = -1, _stillMoving = -1, _stillWear = -1;
        private bool _stillNature;
        private World _stillWorld;
        private int _stillShapes, _stillNatural, _stillMade;

        /// <summary>How many shapes were drawn last frame (for tests).</summary>
        public int ShapesDrawn { get; private set; }

        /// <summary>How many natural parts were drawn with the nature shader last frame (for tests).</summary>
        public int NaturalDrawn { get; private set; }

        /// <summary>How many build and playground pieces were drawn with their made shapes last frame (for tests).</summary>
        public int MadeDrawn { get; private set; }

        /// <summary>How many moving bits (fans, cars, pulleys, lights) were drawn last frame (for tests).</summary>
        public int MovingBitsDrawn { get; private set; }

        /// <summary>Milliseconds the last frame spent working out where every part's shapes go (for the speed test).</summary>
        public double LastBuildMs { get; private set; }
        /// <summary>The last frame in which every still piece was laid out afresh (after a piece was added, a plant grew, wear moved on...), and how long that took.</summary>
        public int RebuiltFrame { get; private set; } = -1;
        public double RebuildMs { get; private set; }
        private readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();

        // Made shapes, keyed by a number (see MadeMesh): a part's body by its kind, a moving bit by FirstBitId and up.
        private readonly Dictionary<int, Mesh> _madeMeshes = new Dictionary<int, Mesh>();
        /// <summary>
        /// The first moving bit's id. Part bodies are keyed by their kind, so every part kind must stay below
        /// this (the bits once started at 100, and the landmark kinds from 100 up were drawn as fans and balls).
        /// </summary>
        public const int FirstBitId = 900;
        private const int FanMesh = FirstBitId, CarMesh = FirstBitId + 1, PulleyMesh = FirstBitId + 2, CableMesh = FirstBitId + 3, GlowMesh = FirstBitId + 4, HoverMesh = FirstBitId + 5;
        // Frog band and rec room moving bits.
        private const int ConeMesh = FirstBitId + 6, LensMesh = FirstBitId + 7, GuitarMesh = FirstBitId + 8, BassMesh = FirstBitId + 9, CymbalMesh = FirstBitId + 10,
            PuckMesh = FirstBitId + 11, MalletMesh = FirstBitId + 12, RodOneMesh = FirstBitId + 13, RodThreeMesh = FirstBitId + 14, WhiteBallMesh = FirstBitId + 15,
            OrangeBallMesh = FirstBitId + 16, PaddleMesh = FirstBitId + 17, CupMesh = FirstBitId + 18, ButtonMesh = FirstBitId + 19, SkeeLightMesh = FirstBitId + 20,
            FoosBallMesh = FirstBitId + 21, RubberBallMesh = FirstBitId + 22, ClockHandMesh = FirstBitId + 23, WindmillSailsMesh = FirstBitId + 24,
            TumbleweedMesh = FirstBitId + 25, PumpWheelMesh = FirstBitId + 26;
        // Batch keys for the moving bits, clear of the bodies' (200 + kind) and the material pieces' (MaterialMeshBase and up).
        private const int BitBatchBase = 400000;
        // Walls, posts, slabs, decks and ramps in other materials: MaterialMeshBase + kind * 64 + material * 8 + pattern.
        private const int MaterialMeshBase = 1000;
        // Weathering (see Ageing): the level of the part being added, in steps of 1 / WearLevels.
        private const int WearLevels = 8;
        private static readonly int WearProperty = Shader.PropertyToID("_Wear");
        private int _wearLevel;
        private static int MaterialMesh(PartKind kind, PartMaterial material, PartPattern pattern) =>
            MaterialMeshBase + (int)kind * 64 + (int)material * 8 + (int)pattern;
        private static readonly Color32 TeamBlue = new Color32(40, 95, 225, 255), TeamRed = new Color32(225, 50, 40, 255);

        /// <summary>True when rocks, logs and plants get their real shapes (the nature materials loaded and work here).</summary>
        public bool NatureReady => _nature != null && _leaves != null && _nature.shader != null && _nature.shader.isSupported;

        private void Start()
        {
            _cube = DeviceView.PrimitiveMesh(PrimitiveType.Cube);
            _cylinder = DeviceView.PrimitiveMesh(PrimitiveType.Cylinder);
            _sphere = DeviceView.PrimitiveMesh(PrimitiveType.Sphere);
            _material = GameMaterials.Load("Frog");
            _nature = GameMaterials.Load("Nature");
            _leaves = GameMaterials.Load("Leaves");
        }

        private void OnDestroy()
        {
            foreach (var m in _natureMeshes.Values) if (m != null) Destroy(m);
            _natureMeshes.Clear();
            foreach (var m in _madeMeshes.Values) if (m != null) Destroy(m);
            _madeMeshes.Clear();
        }

        private void LateUpdate()
        {
            if (runner == null || runner.Sim == null || _material == null || _cube == null) return;
            var world = runner.Sim.World;
            _clock.Restart();
            int moving = tools != null && tools.CurrentTool == Tool.MovePart ? tools.SelectedPartId : 0;
            _world = world;

            foreach (var b in _batches.Values) b.Items.Clear();
            PartsSkipped = 0;

            // Weathering changes slowly; a sum of every part's wear step tells when any of them moved on.
            int wear = 0;
            foreach (var p in world.Parts.All) wear = wear * 31 + WearLevelOf(p) + 16 * PlantLookOf(p);
            bool nature = NatureReady;
            if (world != _stillWorld || world.Parts.Version != _stillPartsVersion || world.Terrain.Version != _stillTerrainVersion
                || moving != _stillMoving || wear != _stillWear || nature != _stillNature)
            {
                double rebuildFrom = _clock.Elapsed.TotalMilliseconds;
                // Lots of colours tried with the sliders: start the batches afresh.
                if (_batches.Count > 2000) _batches.Clear();
                _stillEntries.Clear();
                _stillParts.Clear();
                _target = _stillEntries;
                ShapesDrawn = 0; NaturalDrawn = 0; MadeDrawn = 0; MovingBitsDrawn = 0;
                foreach (var p in world.Parts.All)
                {
                    if (Animated(p.Kind)) continue;
                    int from = _stillEntries.Count;
                    AddPlaced(world, p, moving);
                    if (_stillEntries.Count > from)
                        _stillParts.Add(new StillPart { Start = from, Count = _stillEntries.Count - from, Box = BoxOf(_stillEntries, from, _stillEntries.Count) });
                }
                _stillShapes = ShapesDrawn; _stillNatural = NaturalDrawn; _stillMade = MadeDrawn;
                _stillWorld = world; _stillPartsVersion = world.Parts.Version; _stillTerrainVersion = world.Terrain.Version;
                _stillMoving = moving; _stillWear = wear; _stillNature = nature;
                RebuiltFrame = Time.frameCount;
                RebuildMs = _clock.Elapsed.TotalMilliseconds - rebuildFrom;
            }
            ShapesDrawn = _stillShapes; NaturalDrawn = _stillNatural; MadeDrawn = _stillMade; MovingBitsDrawn = 0;
            foreach (var sp in _stillParts)
            {
                if (!ViewCulling.Visible(sp.Box)) { PartsSkipped++; continue; }
                Push(_stillEntries, sp.Start, sp.Start + sp.Count);
            }

            // Moving pieces are worked out every frame (their fans, lifts and lights move), then skipped if off screen.
            _frameEntries.Clear();
            _target = _frameEntries;
            foreach (var p in world.Parts.All)
            {
                if (!Animated(p.Kind)) continue;
                int from = _frameEntries.Count;
                AddPlaced(world, p, moving);
                if (_frameEntries.Count == from) continue;
                if (ViewCulling.Visible(BoxOf(_frameEntries, from, _frameEntries.Count))) Push(_frameEntries, from, _frameEntries.Count);
                else PartsSkipped++;
            }

            _wearLevel = 0; // ghosts are always new
            if (tools != null)
            {
                int from = _frameEntries.Count;
                var tint = tools.GhostValid ? new Color32(90, 230, 110, 255) : new Color32(240, 70, 60, 255);
                if (tools.Ghost != null)
                {
                    var g = tools.Ghost;
                    AddPart(g, world.Parts.BaseHeight(g, world.Terrain) + 0.01f, Color32.Lerp(new Color32(g.R, g.G, g.B, 255), tint, 0.55f));
                }
                for (int k = 0; k < tools.BlueprintGhost.Count; k++)
                {
                    var g = tools.BlueprintGhost[k];
                    AddPart(g, tools.BlueprintGhostHeights[k] + 0.01f, Color32.Lerp(new Color32(g.R, g.G, g.B, 255), tint, 0.55f));
                }
                Push(_frameEntries, from, _frameEntries.Count);
            }
            // Ghost colours change with the sliders without the parts changing: keep the batches from piling up.
            if (_batches.Count > 4000) _stillPartsVersion = -1;

            LastBuildMs = _clock.Elapsed.TotalMilliseconds;
            // Headless runs (automated tests) have no GPU to draw with, but still count the shapes.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            foreach (var b in _batches.Values)
            {
                if (b.Items.Count == 0) continue;
                var rp = new RenderParams(b.Material) { matProps = b.Colour };
                int n = 0;
                foreach (var m in b.Items)
                {
                    _batch[n++] = m;
                    if (n == _batch.Length) { Graphics.RenderMeshInstanced(rp, b.Mesh, 0, _batch, n); n = 0; }
                }
                if (n > 0) Graphics.RenderMeshInstanced(rp, b.Mesh, 0, _batch, n);
            }
        }

        /// <summary>Adds a placed part, lifted-looking if it is the one being moved.</summary>
        private void AddPlaced(World world, PlacedPart p, int moving)
        {
            // Weathering is drawn in a few steps, so pieces that look alike still share a batch.
            _wearLevel = WearLevelOf(p);
            var colour = PlantColour(p, new Color32(p.R, p.G, p.B, 255));
            if (p.Id == moving) colour = Color32.Lerp(colour, new Color32(255, 255, 255, 255), 0.5f); // lifted
            AddPart(p, world.Parts.BaseHeight(p, world.Terrain), colour);
        }

        private static int WearLevelOf(PlacedPart p) => Ageing.Ages(p.Kind) ? Mathf.RoundToInt(Mathf.Clamp01(p.Wear) * WearLevels) : 0;

        // Phase 8 part 3 (see PlantLife): plants are drawn in a few steps of growth and health, so
        // plants that look alike still share a batch and the still parts are rebuilt only now and then.
        private const int PlantHealthSteps = 4;
        private static int GrowthStepOf(PlacedPart p) => Mathf.RoundToInt(Mathf.Clamp01(p.Growth) * NatureShapes.VineSteps);
        private static int HealthStepOf(PlacedPart p) => Mathf.RoundToInt(Mathf.Clamp01(p.Vigor) * PlantHealthSteps);
        private static int PlantLookOf(PlacedPart p) =>
            PlantLife.IsPlant(p.Kind) ? 1 + GrowthStepOf(p) + 16 * (HealthStepOf(p) + 8 * (int)p.Trouble)
            : FruitFlies.IsFruit(p.Kind) ? 1 + FruitFlies.LookStep(p) : 0;

        private static readonly Color32 WiltBrown = new Color32(150, 118, 64, 255), SoggyYellow = new Color32(206, 194, 86, 255),
            ScorchBrown = new Color32(104, 66, 36, 255);

        /// <summary>A plant's leaves, browned, yellowed or scorched by how unwell it is.</summary>
        private static Color32 PlantColour(PlacedPart p, Color32 c)
        {
            if (!PlantLife.IsPlant(p.Kind)) return c;
            float sick = 1f - HealthStepOf(p) / (float)PlantHealthSteps;
            if (sick <= 0f) return c;
            var to = p.Trouble == PlantTrouble.Soggy ? SoggyYellow : p.Trouble == PlantTrouble.Scorched ? ScorchBrown : WiltBrown;
            return Color32.Lerp(c, to, 0.8f * sick);
        }

        /// <summary>
        /// True for parts that change from frame to frame (spinning fans, lifts, glowing pads, band and
        /// game pieces, clock hands, windmill sails...): every kind in AddMade's moving-bits switch, and
        /// every playground piece to be safe. A new moving piece must be added here too, or it will freeze.
        /// </summary>
        public static bool Animated(PartKind kind)
        {
            if (Playground.IsPiece(kind)) return true;
            switch (kind)
            {
                case PartKind.AirTunnel: case PartKind.Elevator: case PartKind.Teleporter: case PartKind.Stage:
                case PartKind.Guitar: case PartKind.BassGuitar: case PartKind.DrumKit: case PartKind.AirHockey:
                case PartKind.Foosball: case PartKind.PingPong: case PartKind.CupPong: case PartKind.SkeeBall:
                case PartKind.BallCourt: case PartKind.ClockTower: case PartKind.DutchWindmill: case PartKind.Tumbleweeds:
                case PartKind.WindPump:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Adds the shapes that make up one part, standing with its bottom at height y.</summary>
        private void AddPart(PlacedPart p, float y, Color32 c)
        {
            float sx = p.SizeX, sy = p.SizeY, sz = p.SizeZ;
            var root = Matrix4x4.TRS(new Vector3(p.X, y, p.Z), Quaternion.Euler(0f, p.Rotation, 0f), Vector3.one);
            if (NatureReady && PartMaterials.IsCustom(p) && PartMaterials.Takes(p.Kind))
            {
                // A wall, post, slab, deck or ramp made of another material or laid in another pattern.
                var piece = MadeMesh(MaterialMesh(p.Kind, p.Material, p.Pattern));
                if (piece != null)
                {
                    AddWith(piece, _leaves, MaterialMesh(p.Kind, p.Material, p.Pattern), c, root * Matrix4x4.Scale(Vector3.one * p.Scale));
                    MadeDrawn++;
                    return;
                }
            }
            if (NatureReady && p.Kind == PartKind.Vine)
            {
                // A climbing vine, drawn at its growth step (see PlantLife).
                int step = GrowthStepOf(p);
                var vine = VineMesh(step);
                if (vine != null)
                {
                    AddWith(vine, _leaves, VineBatchBase + step, c, root * Matrix4x4.Scale(Vector3.one * p.Scale));
                    NaturalDrawn++;
                    return;
                }
            }
            if (NatureReady && p.Kind == PartKind.FruitDish)
            {
                // A fruit dish, its fruit drawn at its rot step (see FruitFlies).
                int step = FruitFlies.LookStep(p);
                var dish = FruitMesh(step);
                if (dish != null)
                {
                    AddWith(dish, _nature, FruitBatchBase + step, c, root * Matrix4x4.Scale(Vector3.one * p.Scale));
                    NaturalDrawn++;
                    return;
                }
            }
            if (NatureReady && NatureShapes.IsNatural(p.Kind))
            {
                int variant = p.Id == 0 ? 0 : NatureShapes.VariantFor(p.Id);
                var mesh = NatureMesh(p.Kind, variant);
                if (mesh != null)
                {
                    // Healthy plants fill out over time (see PlantLife).
                    AddWith(mesh, NatureShapes.HasLeaves(p.Kind) ? _leaves : _nature, 3 + (int)p.Kind * NatureShapes.Variants + variant, c,
                        root * Matrix4x4.Scale(Vector3.one * (p.Scale * PlantLife.DrawScale(p))));
                    NaturalDrawn++;
                    return;
                }
            }
            if (NatureReady && MadeShapes.IsMade(p.Kind) && AddMade(p, root, c)) return;
            var dark = Color32.Lerp(c, new Color32(0, 0, 0, 255), 0.55f);
            switch (p.Kind)
            {
                case PartKind.Rock:
                    Add(_sphere, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx, sy, sz));
                    Add(_sphere, dark, root, new Vector3(sx * 0.18f, sy * 0.62f, -sz * 0.1f), Quaternion.Euler(0f, 30f, 0f), new Vector3(sx * 0.55f, sy * 0.6f, sz * 0.5f));
                    break;
                case PartKind.Log:
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(sx, sz * 0.5f, sy));
                    break;
                case PartKind.Branch:
                {
                    // A thin limb leaning from the ground at the back up to the top at the front.
                    float rise = sy - sx, length = Mathf.Sqrt(sz * sz + rise * rise);
                    float tilt = Mathf.Atan2(sz, rise) * Mathf.Rad2Deg;
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.Euler(tilt, 0f, 0f), new Vector3(sx, length * 0.5f, sx));
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.62f, sz * 0.12f), Quaternion.Euler(tilt - 50f, 35f, 0f), new Vector3(sx * 0.6f, length * 0.18f, sx * 0.6f));
                    break;
                }
                case PartKind.Hide:
                    Add(_sphere, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx, sy, sz));
                    Add(_cube, c, root, new Vector3(0f, sy * 0.25f, 0f), Quaternion.identity, new Vector3(sx * 0.95f, sy * 0.5f, sz * 0.95f));
                    Add(_cube, new Color32(15, 12, 10, 255), root, new Vector3(0f, sy * 0.22f, sz * 0.45f), Quaternion.identity, new Vector3(sx * 0.4f, sy * 0.44f, sz * 0.12f));
                    break;
                case PartKind.Plant:
                    Add(_cylinder, dark, root, new Vector3(0f, sy * 0.2f, 0f), Quaternion.identity, new Vector3(sx * 0.1f, sy * 0.2f, sz * 0.1f));
                    Add(_sphere, c, root, new Vector3(0f, sy * 0.62f, 0f), Quaternion.identity, new Vector3(sx, sy * 0.72f, sz));
                    Add(_sphere, Color32.Lerp(c, new Color32(255, 255, 255, 255), 0.15f), root, new Vector3(sx * 0.15f, sy * 0.85f, sz * 0.1f), Quaternion.identity, new Vector3(sx * 0.6f, sy * 0.35f, sz * 0.6f));
                    break;
                case PartKind.Vine:
                {
                    // Simple look (no nature shaders): a leaning green stalk as long as it has grown.
                    float len = sy * (0.15f + 0.85f * Mathf.Clamp01(p.Growth));
                    Add(_cylinder, c, root, new Vector3(0f, len * 0.45f, len * 0.2f), Quaternion.Euler(25f, 0f, 0f), new Vector3(sx * 0.15f, len * 0.5f, sx * 0.15f));
                    break;
                }
                case PartKind.Fern:
                    for (int k = 0; k < 5; k++)
                    {
                        // Five fronds fanning out from the middle.
                        var turn = Quaternion.Euler(0f, k * 72f, 0f);
                        var at = turn * new Vector3(0f, sy * 0.45f, sz * 0.22f);
                        Add(_sphere, k % 2 == 0 ? c : Color32.Lerp(c, dark, 0.3f), root, at, turn * Quaternion.Euler(-35f, 0f, 0f), new Vector3(sx * 0.3f, sy * 0.25f, sz * 0.6f));
                    }
                    break;
                case PartKind.MossPad:
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx, sy * 0.5f, sz));
                    break;
                case PartKind.LeafLitter:
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.25f, 0f), Quaternion.identity, new Vector3(sx, sy * 0.25f, sz));
                    break;
                case PartKind.CorkBark:
                    Add(_sphere, c, root, new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(sx, sy * 2f, sz));
                    break;
                case PartKind.PebbleStack:
                    for (int k = 0; k < 3; k++)
                        Add(_sphere, c, root, new Vector3(0f, sy * (0.18f + 0.32f * k), 0f), Quaternion.identity, new Vector3(sx, sy * 0.36f, sz) * (1f - 0.25f * k));
                    break;
                case PartKind.PebbleSpiral:
                case PartKind.ShellRing:
                case PartKind.LeafFan:
                    for (int k = 0; k < 8; k++)
                        Add(_sphere, c, root, Quaternion.Euler(0f, k * 45f, 0f) * new Vector3(0f, sy * 0.4f, sz * 0.4f), Quaternion.identity, new Vector3(sx * 0.18f, sy * 0.8f, sz * 0.18f));
                    break;
                case PartKind.InsectDish:
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.2f, 0f), Quaternion.identity, new Vector3(sx, sy * 0.2f, sz));
                    Add(_sphere, dark, root, new Vector3(0f, sy * 0.6f, 0f), Quaternion.identity, new Vector3(sx * 0.3f, sy * 0.6f, sz * 0.4f));
                    break;
                case PartKind.Bromeliad:
                case PartKind.PitcherPlant:
                case PartKind.BeachOrchid:
                case PartKind.GlowFungus:
                    Add(_cylinder, dark, root, new Vector3(0f, sy * 0.3f, 0f), Quaternion.identity, new Vector3(sx * 0.3f, sy * 0.3f, sz * 0.3f));
                    Add(_sphere, c, root, new Vector3(0f, sy * 0.7f, 0f), Quaternion.identity, new Vector3(sx * 0.9f, sy * 0.6f, sz * 0.9f));
                    break;
                case PartKind.LivingStones:
                    for (int k = 0; k < 6; k++)
                        Add(_sphere, c, root, Quaternion.Euler(0f, k * 60f, 0f) * new Vector3(0f, sy * 0.4f, sz * 0.33f), Quaternion.identity, new Vector3(sx * 0.3f, sy * 0.8f, sz * 0.3f));
                    break;
                case PartKind.Amber:
                case PartKind.DesertRose:
                case PartKind.Ammonite:
                case PartKind.ClamShell:
                case PartKind.Geode:
                    Add(_sphere, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx, sy, sz));
                    break;
                case PartKind.FruitDish:
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.2f, 0f), Quaternion.identity, new Vector3(sx, sy * 0.2f, sz));
                    Add(_sphere, Color32.Lerp(new Color32(240, 170, 50, 255), new Color32(90, 60, 30, 255), 0.6f * Mathf.Clamp01(p.Growth)), root,
                        new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx * 0.6f, sy * 0.5f, sz * 0.6f));
                    break;
                case PartKind.Pillar:
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx, sy * 0.5f, sz));
                    break;
                case PartKind.Ramp:
                {
                    float length = Mathf.Sqrt(sz * sz + sy * sy);
                    float tilt = Mathf.Atan2(sy, sz) * Mathf.Rad2Deg;
                    Add(_cube, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.Euler(-tilt, 0f, 0f), new Vector3(sx, 0.04f, length));
                    break;
                }
                case PartKind.Slide:
                {
                    // A ladder at the back up to a little deck, and a chute down to the front.
                    var rail = Color32.Lerp(c, new Color32(200, 200, 200, 255), 0.6f);
                    for (int side = -1; side <= 1; side += 2)
                        Add(_cube, rail, root, new Vector3(side * sx * 0.4f, sy * 0.5f, -sz * 0.45f), Quaternion.identity, new Vector3(0.04f, sy, 0.04f));
                    for (int k = 1; k <= 4; k++)
                        Add(_cube, rail, root, new Vector3(0f, sy * k / 5f, -sz * 0.45f), Quaternion.identity, new Vector3(sx * 0.8f, 0.025f, 0.03f));
                    Add(_cube, dark, root, new Vector3(0f, sy - 0.02f, -sz * 0.4f), Quaternion.identity, new Vector3(sx * 0.85f, 0.04f, sz * 0.15f));
                    float y0 = sy - 0.02f, z0 = -sz * 0.33f, y1 = 0.06f, z1 = sz * 0.5f;
                    float length = Mathf.Sqrt((z1 - z0) * (z1 - z0) + (y0 - y1) * (y0 - y1));
                    float tilt = Mathf.Atan2(y0 - y1, z1 - z0) * Mathf.Rad2Deg;
                    var mid = new Vector3(0f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
                    Add(_cube, c, root, mid, Quaternion.Euler(tilt, 0f, 0f), new Vector3(sx * 0.8f, 0.03f, length));
                    for (int side = -1; side <= 1; side += 2)
                        Add(_cube, dark, root, mid + new Vector3(side * sx * 0.4f, 0.04f, 0f), Quaternion.Euler(tilt, 0f, 0f), new Vector3(0.03f, 0.08f, length));
                    break;
                }
                case PartKind.SpiralStairs:
                {
                    // A post with steps winding one and a half times round it, and a lookout on top.
                    Add(_cylinder, dark, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx * 0.16f, sy * 0.5f, sz * 0.16f));
                    const int steps = 12;
                    for (int k = 0; k <= steps; k++)
                    {
                        float angle = 180f + 540f * k / steps;
                        var turn = Quaternion.Euler(0f, angle, 0f);
                        float stepY = 0.05f * (sy / 1.4f) + (sy - 0.05f * (sy / 1.4f)) * k / steps;
                        Add(_cube, k % 2 == 0 ? c : Color32.Lerp(c, dark, 0.25f), root, turn * new Vector3(0f, 0f, sz * 0.25f) + new Vector3(0f, stepY - 0.02f, 0f), turn, new Vector3(sx * 0.22f, 0.04f, sz * 0.36f));
                    }
                    Add(_cylinder, c, root, new Vector3(0f, sy, 0f), Quaternion.identity, new Vector3(sx * 0.5f, 0.02f, sz * 0.5f));
                    break;
                }
                case PartKind.AirTunnel:
                {
                    // A see-through-looking tube (light rim rings), with a fan box at the back end.
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(sx, sz * 0.5f, sy));
                    var rim = Color32.Lerp(c, new Color32(255, 255, 255, 255), 0.5f);
                    for (int end = -1; end <= 1; end += 2)
                    {
                        Add(_cylinder, rim, root, new Vector3(0f, sy * 0.5f, end * sz * 0.49f), Quaternion.Euler(90f, 0f, 0f), new Vector3(sx * 1.1f, 0.02f, sy * 1.1f));
                        Add(_cylinder, new Color32(15, 15, 20, 255), root, new Vector3(0f, sy * 0.5f, end * sz * 0.5f), Quaternion.Euler(90f, 0f, 0f), new Vector3(sx * 0.8f, 0.01f, sy * 0.8f));
                    }
                    Add(_cube, dark, root, new Vector3(0f, sy * 1.05f, -sz * 0.38f), Quaternion.identity, new Vector3(sx * 0.7f, sy * 0.3f, sz * 0.12f));
                    break;
                }
                case PartKind.Elevator:
                {
                    // Four corner posts, a lookout ledge at the top front, and the car on its timetable.
                    for (int cx = -1; cx <= 1; cx += 2)
                        for (int cz = -1; cz <= 1; cz += 2)
                            Add(_cube, dark, root, new Vector3(cx * sx * 0.45f, sy * 0.5f, cz * sz * 0.45f), Quaternion.identity, new Vector3(0.05f, sy, 0.05f));
                    Add(_cube, dark, root, new Vector3(0f, sy - 0.03f, 0f), Quaternion.identity, new Vector3(sx, 0.05f, sz));
                    float scale = sy / Parts.Info(PartKind.Elevator).SizeY;
                    float car = _world != null && p.Id != 0 ? Playground.CarHeight(Playground.ElevatorPhase(_world, p), scale) : 0f;
                    Add(_cube, c, root, new Vector3(0f, car + 0.02f, 0f), Quaternion.identity, new Vector3(sx * 0.8f, 0.04f, sz * 0.8f));
                    var rail = Color32.Lerp(c, new Color32(255, 255, 255, 255), 0.4f);
                    Add(_cube, rail, root, new Vector3(0f, car + 0.12f, -sz * 0.38f), Quaternion.identity, new Vector3(sx * 0.8f, 0.2f, 0.03f));
                    for (int side = -1; side <= 1; side += 2)
                        Add(_cube, rail, root, new Vector3(side * sx * 0.38f, car + 0.12f, 0f), Quaternion.identity, new Vector3(0.03f, 0.2f, sz * 0.8f));
                    break;
                }
                case PartKind.Teleporter:
                {
                    // A glowing disc with a ring; it shines brighter while a frog is on it.
                    bool busy = _world != null && p.Id != 0 && Playground.RidersOn(_world.Agents, p.Id) > 0;
                    bool paired = _world == null || p.Id == 0 || Playground.PartnerOf(_world.Parts, p) != null;
                    var glow = busy ? new Color32(255, 255, 255, 255) : paired ? Color32.Lerp(c, new Color32(255, 255, 255, 255), 0.45f) : dark;
                    Add(_cylinder, dark, root, new Vector3(0f, sy * 0.4f, 0f), Quaternion.identity, new Vector3(sx, sy * 0.4f, sz));
                    Add(_cylinder, c, root, new Vector3(0f, sy * 0.85f, 0f), Quaternion.identity, new Vector3(sx * 0.85f, sy * 0.1f, sz * 0.85f));
                    Add(_cylinder, glow, root, new Vector3(0f, sy * 0.95f, 0f), Quaternion.identity, new Vector3(sx * 0.5f, sy * 0.06f, sz * 0.5f));
                    break;
                }
                default: // slab, wall, platform: plain boxes
                    Add(_cube, c, root, new Vector3(0f, sy * 0.5f, 0f), Quaternion.identity, new Vector3(sx, sy, sz));
                    break;
            }
        }

        /// <summary>Puts entries [from, to) into their batches to be drawn this frame.</summary>
        private static void Push(List<Entry> entries, int from, int to)
        {
            for (int k = from; k < to; k++) entries[k].Batch.Items.Add(entries[k].Matrix);
        }

        /// <summary>The box round entries [from, to): their meshes as placed.</summary>
        private static Bounds BoxOf(List<Entry> entries, int from, int to)
        {
            var box = ViewCulling.Transform(entries[from].Batch.Mesh.bounds, entries[from].Matrix);
            for (int k = from + 1; k < to; k++) box.Encapsulate(ViewCulling.Transform(entries[k].Batch.Mesh.bounds, entries[k].Matrix));
            return box;
        }

        private void Add(Mesh mesh, Color32 c, Matrix4x4 root, Vector3 at, Quaternion turn, Vector3 size)
        {
            AddWith(mesh, _material, mesh == _cube ? 0 : mesh == _sphere ? 1 : 2, c, root * Matrix4x4.TRS(at, turn, size));
        }

        /// <summary>Adds one shape to the batch for its mesh, material and colour.</summary>
        private void AddWith(Mesh mesh, Material material, int meshId, Color32 c, Matrix4x4 matrix)
        {
            long key = ((long)_wearLevel << 48) | ((long)c.r << 40) | ((long)c.g << 32) | ((long)c.b << 24) | (uint)meshId;
            if (!_batches.TryGetValue(key, out var batch))
            {
                batch = new Batch { Mesh = mesh, Material = material, Colour = new MaterialPropertyBlock() };
                batch.Colour.SetColor(GameMaterials.ColourProperty, (Color)c);
                batch.Colour.SetFloat(WearProperty, _wearLevel / (float)WearLevels);
                _batches[key] = batch;
            }
            (_target ?? _frameEntries).Add(new Entry { Batch = batch, Matrix = matrix });
            ShapesDrawn++;
        }

        /// <summary>
        /// Adds a build or playground piece with its made shape, and its moving bits where it has
        /// them. Drawn from both sides (the slide's chute and the tunnel are thin shells).
        /// </summary>
        private bool AddMade(PlacedPart p, Matrix4x4 root, Color32 c)
        {
            var body = MadeMesh((int)p.Kind);
            if (body == null) return false;
            var info = p.Info;
            var scaled = root * Matrix4x4.Scale(Vector3.one * p.Scale);
            AddWith(body, _leaves, 200 + (int)p.Kind, c, scaled);
            MadeDrawn++;
            bool real = _world != null && p.Id != 0; // not a ghost being placed
            float t = Time.time;
            switch (p.Kind)
            {
                case PartKind.AirTunnel:
                {
                    // The fan always turns; it races while a frog is being blown through.
                    bool busy = real && Playground.RidersOn(_world.Agents, p.Id) > 0;
                    float angle = t * (busy ? 1440f : 300f) + p.Id * 37f;
                    var at = MadeShapes.FanCentre(info.SizeX, info.SizeY, info.SizeZ);
                    AddBit(FanMesh, c, scaled * Matrix4x4.TRS(new Vector3(at.X, at.Y, at.Z), Quaternion.Euler(0f, 0f, angle), Vector3.one));
                    break;
                }
                case PartKind.Elevator:
                {
                    // Car heights come in real metres; the shape is at scale 1, so divide by the scale.
                    float car = real ? Playground.CarHeight(Playground.ElevatorPhase(_world, p), p.Scale) / p.Scale : 0f;
                    AddBit(CarMesh, c, scaled * Matrix4x4.Translate(new Vector3(0f, car, 0f)));
                    var pulley = MadeShapes.PulleyCentre(info.SizeY);
                    // The wheel turns as the cable runs over it.
                    float turn = car / 0.06f * Mathf.Rad2Deg;
                    AddBit(PulleyMesh, c, scaled * Matrix4x4.TRS(new Vector3(pulley.X, pulley.Y, pulley.Z), Quaternion.Euler(turn, 0f, 0f), Vector3.one));
                    float from = car + 0.3f, to = pulley.Y - 0.06f;
                    if (to > from) AddBit(CableMesh, c, scaled * Matrix4x4.TRS(new Vector3(0f, from, 0f), Quaternion.identity, new Vector3(1f, to - from, 1f)));
                    break;
                }
                case PartKind.Teleporter:
                {
                    // The pad's light: bright while a frog is on it, its own colour when paired, dim when it has no partner.
                    bool busy = real && Playground.RidersOn(_world.Agents, p.Id) > 0;
                    bool paired = !real || Playground.PartnerOf(_world.Parts, p) != null;
                    float pulse = 0.85f + 0.15f * Mathf.Sin(t * 3f + p.Id);
                    Color32 glow = busy ? Color32.Lerp(c, new Color32(255, 255, 255, 255), 0.6f)
                        : paired ? Color32.Lerp(new Color32(0, 0, 0, 255), c, pulse)
                        : Color32.Lerp(c, new Color32(0, 0, 0, 255), 0.8f);
                    AddBit(GlowMesh, glow, scaled);
                    if (paired)
                    {
                        float bob = 0.25f + 0.04f * Mathf.Sin(t * 2f + p.Id);
                        AddBit(HoverMesh, glow, scaled * Matrix4x4.TRS(new Vector3(0f, bob, 0f), Quaternion.Euler(8f * Mathf.Sin(t + p.Id), t * (busy ? 360f : 60f), 0f), Vector3.one));
                    }
                    break;
                }
                default:
                    if (p.Kind >= PartKind.Stage) AddFunBits(p, scaled, c, real, t);
                    break;
            }
            return true;
        }

        private static Matrix4x4 At(V3 v) => Matrix4x4.Translate(new Vector3(v.X, v.Y, v.Z));
        private static Vector3 Vec(V3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>
        /// The moving bits of the frog band and the rec room games: speaker cones and lights that
        /// pulse with the beat, guitars that frogs pick up, wobbling cymbals, and balls, pucks,
        /// paddles, rods and cups that follow each match (see <see cref="MatchScript"/>).
        /// </summary>
        private void AddFunBits(PlacedPart p, Matrix4x4 scaled, Color32 c, bool real, float t)
        {
            switch (p.Kind)
            {
                case PartKind.Stage:
                {
                    var s = real ? Gatherings.StageState(_world, p) : default;
                    float pulse = Gatherings.Pulse(s, out var song, out int beat);
                    foreach (var cone in MadeShapes.StageCones)
                        AddBit(ConeMesh, c, scaled * Matrix4x4.TRS(Vec(cone.At) + new Vector3(0f, 0f, 0.008f * pulse), Quaternion.identity, Vector3.one * cone.Radius));
                    for (int k = 0; k < MadeShapes.StageLamps.Length; k++)
                    {
                        Color32 lamp;
                        if (s.Playing)
                        {
                            int bar = MusicSynth.BarAt(song, s.Time);
                            float hue = Mathf.Repeat(bar * 0.13f + k * 0.21f + (s.Seed % 97u) * 0.01f, 1f);
                            // A few brightness steps only, so the lights share a handful of draw batches.
                            lamp = Color.HSVToRGB(hue, 0.75f, 0.55f + 0.45f * Mathf.Round(pulse * 4f) / 4f);
                        }
                        else lamp = new Color32(45, 42, 38, 255);
                        AddBit(LensMesh, lamp, scaled * At(MadeShapes.StageLamps[k]));
                    }
                    break;
                }
                case PartKind.Guitar:
                case PartKind.BassGuitar:
                {
                    bool bass = p.Kind == PartKind.BassGuitar;
                    var s = real ? Gatherings.State(_world, p) : default;
                    Matrix4x4 m;
                    if (s.Riders > 0)
                    {
                        // Held across the frog's front, neck up to its left; it rocks with the beat.
                        float pulse = Gatherings.Pulse(s, out _, out int beat);
                        float rock = s.Playing ? 4f * Mathf.Sin(beat * 1.7f) * (0.4f + pulse) : 0f;
                        m = Matrix4x4.TRS(Vec(MadeShapes.GuitarHeldAt) + new Vector3(0f, 0.004f * pulse, 0f), Quaternion.Euler(0f, rock, 155f), Vector3.one);
                    }
                    else m = Matrix4x4.TRS(Vec(MadeShapes.GuitarRestAt), Quaternion.Euler(-12f, 0f, 90f), Vector3.one);
                    AddBit(bass ? BassMesh : GuitarMesh, c, scaled * m);
                    break;
                }
                case PartKind.DrumKit:
                {
                    var s = real ? Gatherings.State(_world, p) : default;
                    float pulse = Gatherings.Pulse(s, out _, out int beat);
                    bool crash = s.Playing && MusicSynth.CrashOn(beat);
                    float wobble = s.Playing ? 10f * pulse * Mathf.Sin(t * 30f) : 0f;
                    float open = s.Playing ? 0.006f * (1f - pulse) : 0.002f;
                    var hat = Vec(MadeShapes.HiHatAt);
                    AddBit(CymbalMesh, c, scaled * Matrix4x4.TRS(hat, Quaternion.Euler(180f, 0f, 0f), new Vector3(0.045f, 0.045f, 0.045f)));
                    AddBit(CymbalMesh, c, scaled * Matrix4x4.TRS(hat + new Vector3(0f, 0.004f + open, 0f), Quaternion.Euler(wobble * 0.3f, 0f, 0f), new Vector3(0.045f, 0.045f, 0.045f)));
                    float crashTilt = 15f + (crash ? 25f * pulse * Mathf.Sin(t * 18f) : wobble * 0.3f);
                    AddBit(CymbalMesh, c, scaled * Matrix4x4.TRS(Vec(MadeShapes.CrashAt), Quaternion.Euler(-crashTilt, 0f, 8f), new Vector3(0.065f, 0.065f, 0.065f)));
                    break;
                }
                case PartKind.AirHockey:
                {
                    var s = real ? Gatherings.State(_world, p) : default;
                    var ball = new Vector3(0f, MadeShapes.AirHockeySurface, 0f);
                    bool shown = true;
                    if (s.Playing)
                    {
                        var m = Gatherings.MatchFor(p, s).At(s.Time);
                        ball = Vec(m.Ball);
                        shown = m.BallShown;
                    }
                    if (shown) AddBit(PuckMesh, c, scaled * Matrix4x4.Translate(ball));
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float x = 0f, z = end * 0.47f;
                        if (s.Playing)
                        {
                            // Each frog's mallet follows the puck across its own half, and lunges at it.
                            bool mine = ball.z * end > 0f;
                            x = Mathf.Clamp(ball.x * (mine ? 0.9f : 0.35f), -0.2f, 0.2f);
                            float near = Mathf.Clamp01(1f - Mathf.Abs(ball.z - end * 0.45f) / 0.15f);
                            z = end * (0.47f - 0.05f * near);
                        }
                        AddBit(MalletMesh, end < 0 ? TeamBlue : TeamRed, scaled * Matrix4x4.Translate(new Vector3(x, MadeShapes.AirHockeySurface, z)));
                    }
                    break;
                }
                case PartKind.Foosball:
                {
                    var s = real ? Gatherings.State(_world, p) : default;
                    var ball = new Vector3(0f, MadeShapes.FoosballField + 0.011f, 0f);
                    bool shown = true;
                    if (s.Playing)
                    {
                        var m = Gatherings.MatchFor(p, s).At(s.Time);
                        ball = Vec(m.Ball);
                        shown = m.BallShown;
                    }
                    if (shown) AddBit(FoosBallMesh, c, scaled * Matrix4x4.TRS(ball, Quaternion.identity, Vector3.one * 0.011f));
                    foreach (var rod in MadeShapes.FoosballRods)
                    {
                        float slide = 0f, spin = 0f;
                        if (s.Playing)
                        {
                            float reach = rod.Players == 1 ? 0.1f : 0.06f;
                            slide = Mathf.Clamp(rod.Players == 1 ? ball.x : ball.x - Mathf.Round(ball.x / 0.14f) * 0.14f, -reach, reach);
                            float kick = Mathf.Clamp01(1f - Mathf.Abs(ball.z - rod.Z) / 0.09f);
                            spin = (rod.Team == 0 ? -1f : 1f) * 70f * kick;
                        }
                        AddBit(rod.Players == 1 ? RodOneMesh : RodThreeMesh, rod.Team == 0 ? TeamBlue : TeamRed,
                            scaled * Matrix4x4.TRS(new Vector3(slide, MadeShapes.FoosballRodY, rod.Z), Quaternion.Euler(spin, 0f, 0f), Vector3.one));
                    }
                    break;
                }
                case PartKind.PingPong:
                case PartKind.CupPong:
                {
                    bool pong = p.Kind == PartKind.PingPong;
                    var s = real ? Gatherings.State(_world, p) : default;
                    float top = pong ? MadeShapes.PingPongTop : MadeShapes.CupPongTop;
                    var ball = new Vector3(0.12f, top + 0.01f, -0.45f);
                    bool shown = true;
                    int cupsGone = 0;
                    if (s.Playing)
                    {
                        var m = Gatherings.MatchFor(p, s).At(s.Time);
                        ball = Vec(m.Ball);
                        shown = m.BallShown;
                        cupsGone = m.CupsGone;
                    }
                    if (shown) AddBit(pong ? OrangeBallMesh : WhiteBallMesh, c, scaled * Matrix4x4.TRS(ball, Quaternion.identity, Vector3.one * 0.01f));
                    if (pong)
                    {
                        for (int end = -1; end <= 1; end += 2)
                        {
                            Matrix4x4 paddle;
                            if (s.Playing)
                            {
                                // Held up at each end, following the ball, with a swing as it arrives.
                                bool coming = ball.z * end > 0f;
                                float swing = Mathf.Clamp01(1f - Mathf.Abs(ball.z - end * 0.62f) / 0.12f);
                                float x = Mathf.Clamp(coming ? ball.x : ball.x * 0.3f, -0.28f, 0.28f);
                                paddle = Matrix4x4.TRS(new Vector3(x, top + 0.07f, end * 0.66f), Quaternion.Euler(end * (15f + 30f * swing), 0f, end * 20f), Vector3.one);
                            }
                            else paddle = Matrix4x4.TRS(new Vector3(-0.15f * end, top + 0.004f, end * 0.5f), Quaternion.Euler(90f, 30f * end, 0f), Vector3.one);
                            AddBit(PaddleMesh, c, scaled * paddle);
                        }
                    }
                    else
                    {
                        for (int end = -1; end <= 1; end += 2)
                            for (int k = 0; k < 6; k++)
                            {
                                int bit = (end > 0 ? 6 : 0) + k;
                                if ((cupsGone & (1 << bit)) != 0) continue;
                                AddBit(CupMesh, c, scaled * At(MadeShapes.CupAt(end, k)));
                            }
                    }
                    break;
                }
                case PartKind.SkeeBall:
                {
                    var s = real ? Gatherings.State(_world, p) : default;
                    var ball = new Vector3(0.05f, 0.24f, 0.5f);
                    bool shown = true;
                    float press = 0f, light = 0.15f + 0.1f * Mathf.Sin(t * 2f + p.Id);
                    if (s.Playing)
                    {
                        var m = Gatherings.MatchFor(p, s).At(s.Time);
                        ball = Vec(m.Ball);
                        shown = m.BallShown;
                        press = m.Button;
                        light = Mathf.Max(0.3f, m.Light);
                    }
                    if (shown) AddBit(OrangeBallMesh, c, scaled * Matrix4x4.TRS(ball, Quaternion.identity, Vector3.one * 0.022f));
                    AddBit(ButtonMesh, c, scaled * Matrix4x4.TRS(Vec(MadeShapes.SkeeButtonAt), Quaternion.identity, new Vector3(1f, 1f - 0.6f * press, 1f)));
                    AddBit(SkeeLightMesh, Color32.Lerp(new Color32(30, 25, 10, 255), new Color32(255, 220, 60, 255), Mathf.Round(light * 8f) / 8f), scaled);
                    break;
                }
                case PartKind.BallCourt:
                {
                    // The rubber ball, bumped from end to end and off the banks (see MatchScript).
                    var s = real ? Gatherings.State(_world, p) : default;
                    var ball = new Vector3(0.08f, MadeShapes.CourtFloor + MadeShapes.CourtBall, -0.45f);
                    bool shown = true;
                    if (s.Playing)
                    {
                        var m = Gatherings.MatchFor(p, s).At(s.Time);
                        ball = Vec(m.Ball);
                        shown = m.BallShown;
                    }
                    if (shown) AddBit(RubberBallMesh, c, scaled * Matrix4x4.TRS(ball, Quaternion.identity, Vector3.one * MadeShapes.CourtBall));
                    break;
                }
                case PartKind.ClockTower:
                {
                    // The hands show the real time on all four faces.
                    MadeShapes.ClockHands(System.DateTime.Now.TimeOfDay.TotalHours, out float hour, out float minute);
                    float sx = p.Info.SizeX, out_ = MadeShapes.ClockHandsOut(sx);
                    for (int f = 0; f < 4; f++)
                    {
                        float a = Mathf.PI * 0.5f * f;
                        var centre = new Vector3(Mathf.Sin(a) * out_, MadeShapes.ClockY, -Mathf.Cos(a) * out_);
                        AddBit(ClockHandMesh, c, scaled * Matrix4x4.TRS(centre, Quaternion.Euler(0f, -90f * f, -hour), Vector3.one * (MadeShapes.ClockRadius * 0.55f)));
                        AddBit(ClockHandMesh, c, scaled * Matrix4x4.TRS(centre, Quaternion.Euler(0f, -90f * f, -minute), Vector3.one * (MadeShapes.ClockRadius * 0.82f)));
                    }
                    break;
                }
                case PartKind.DutchWindmill:
                    // The sails turn slowly on their hub, each mill a little out of step with the others.
                    AddBit(WindmillSailsMesh, c, scaled * Matrix4x4.TRS(new Vector3(0f, MadeShapes.MillHubY, MadeShapes.MillHubZ),
                        Quaternion.Euler(0f, 0f, MadeShapes.SailTurn(t + p.Id * 1.7)), Vector3.one));
                    break;
                case PartKind.Tumbleweeds:
                {
                    // The tumbleweed rolls to and fro along the strip in the wind.
                    MadeShapes.TumbleweedRoll(t + p.Id * 2.3, p.Info.SizeX, out float x, out float y, out float turn);
                    AddBit(TumbleweedMesh, c, scaled * Matrix4x4.TRS(new Vector3(x, y, MadeShapes.TumbleZ), Quaternion.Euler(0f, 0f, turn), Vector3.one));
                    break;
                }
                case PartKind.WindPump:
                    // The wheel spins on its hub in front of the tower.
                    AddBit(PumpWheelMesh, c, scaled * Matrix4x4.TRS(new Vector3(0f, MadeShapes.PumpHubY, MadeShapes.PumpHubZ),
                        Quaternion.Euler(0f, 0f, MadeShapes.PumpTurn(t + p.Id * 0.9)), Vector3.one));
                    break;
            }
        }

        private void AddBit(int id, Color32 c, Matrix4x4 matrix)
        {
            var mesh = MadeMesh(id);
            if (mesh == null) return;
            AddWith(mesh, _leaves, BitBatchBase + id, c, matrix);
            MovingBitsDrawn++;
        }

        /// <summary>A made shape (a part's body, or a moving bit), made the first time it is needed.</summary>
        private Mesh MadeMesh(int id)
        {
            if (_madeMeshes.TryGetValue(id, out var mesh)) return mesh;
            MeshData data;
            switch (id)
            {
                case FanMesh: { var i = Parts.Info(PartKind.AirTunnel); data = MadeShapes.FanBlades(i.SizeX * 0.45f); break; }
                case ConeMesh: data = MadeShapes.SpeakerCone(); break;
                case LensMesh: data = MadeShapes.LampLens(); break;
                case GuitarMesh: data = MadeShapes.Guitar(false); break;
                case BassMesh: data = MadeShapes.Guitar(true); break;
                case CymbalMesh: data = MadeShapes.Cymbal(); break;
                case PuckMesh: data = MadeShapes.Puck(); break;
                case MalletMesh: data = MadeShapes.Mallet(); break;
                case RodOneMesh: data = MadeShapes.FoosballRod(1); break;
                case RodThreeMesh: data = MadeShapes.FoosballRod(3); break;
                case WhiteBallMesh: data = MadeShapes.Ball(new V3(0.97f, 0.97f, 0.95f)); break;
                case OrangeBallMesh: data = MadeShapes.Ball(new V3(0.9f, 0.42f, 0.12f)); break;
                case FoosBallMesh: data = MadeShapes.Ball(new V3(0.95f, 0.95f, 0.92f)); break;
                case RubberBallMesh: data = MadeShapes.Ball(new V3(0.16f, 0.12f, 0.1f)); break;
                case ClockHandMesh: data = MadeShapes.ClockHand(); break;
                case WindmillSailsMesh: data = MadeShapes.WindmillSails(); break;
                case TumbleweedMesh: data = MadeShapes.TumbleweedBall(); break;
                case PumpWheelMesh: data = MadeShapes.PumpWheelBlades(); break;
                case PaddleMesh: data = MadeShapes.Paddle(); break;
                case CupMesh: data = MadeShapes.Cup(); break;
                case ButtonMesh: data = MadeShapes.SkeeButton(); break;
                case SkeeLightMesh: data = MadeShapes.SkeeLight(); break;
                case CarMesh: { var i = Parts.Info(PartKind.Elevator); data = MadeShapes.ElevatorCar(i.SizeX, i.SizeZ); break; }
                case PulleyMesh: data = MadeShapes.Pulley(); break;
                case CableMesh: data = MadeShapes.Cable(); break;
                case GlowMesh: data = MadeShapes.TeleporterGlow(Parts.Info(PartKind.Teleporter).SizeX); break;
                case HoverMesh: data = MadeShapes.HoverRing(Parts.Info(PartKind.Teleporter).SizeX); break;
                default:
                    if (id >= MaterialMeshBase)
                    {
                        int k = id - MaterialMeshBase;
                        data = MadeShapes.Piece((PartKind)(k / 64), (PartMaterial)(k / 8 % 8), (PartPattern)(k % 8));
                    }
                    else data = MadeShapes.Part((PartKind)id);
                    break;
            }
            mesh = data != null ? ToNatureMesh(data, "Made " + id) : null;
            _madeMeshes[id] = mesh;
            return mesh;
        }

        // Batch keys for the vine's growth steps, clear of the other keys.
        private const int VineBatchBase = 300000;
        private const int FruitBatchBase = 310000;

        private Mesh FruitMesh(int step)
        {
            int key = -2000 - step;
            if (_natureMeshes.TryGetValue(key, out var mesh)) return mesh;
            var data = NatureShapes.FruitDish(step, 11);
            mesh = data != null ? ToNatureMesh(data, "Fruit dish " + step) : null;
            _natureMeshes[key] = mesh;
            return mesh;
        }

        private Mesh VineMesh(int step)
        {
            int key = -1000 - step;
            if (_natureMeshes.TryGetValue(key, out var mesh)) return mesh;
            var data = NatureShapes.Vine(step, 7);
            mesh = data != null ? ToNatureMesh(data, "Vine " + step) : null;
            _natureMeshes[key] = mesh;
            return mesh;
        }

        /// <summary>The shape of a natural part, made the first time it is needed.</summary>
        private Mesh NatureMesh(PartKind kind, int variant)
        {
            int key = (int)kind * NatureShapes.Variants + variant;
            if (_natureMeshes.TryGetValue(key, out var mesh)) return mesh;
            var data = NatureShapes.Build(kind, variant);
            mesh = data != null ? ToNatureMesh(data, kind + " " + variant) : null;
            _natureMeshes[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Turns a natural or made shape into a Unity mesh: the colour multipliers go in the vertex
        /// colours (halved, so values above 1 survive any colour format; the shader doubles them),
        /// with alpha saying whether the part's colour applies, and the surface numbers in the first
        /// texture coordinate.
        /// </summary>
        public static Mesh ToNatureMesh(MeshData data, string name)
        {
            int n = data.Positions.Length;
            var v = new Vector3[n];
            var nr = new Vector3[n];
            var col = new Color[n];
            var extra = new Vector4[n];
            for (int k = 0; k < n; k++)
            {
                v[k] = new Vector3(data.Positions[k].X, data.Positions[k].Y, data.Positions[k].Z);
                nr[k] = new Vector3(data.Normals[k].X, data.Normals[k].Y, data.Normals[k].Z);
                var t = data.Tints != null ? data.Tints[k] : new V3(1f, 1f, 1f);
                col[k] = new Color(t.X * 0.5f, t.Y * 0.5f, t.Z * 0.5f, data.Paint != null ? data.Paint[k] : 1f);
                extra[k] = data.Extras != null
                    ? new Vector4(data.Extras[k * 4], data.Extras[k * 4 + 1], data.Extras[k * 4 + 2], data.Extras[k * 4 + 3])
                    : Vector4.zero;
            }
            var mesh = new Mesh { name = name };
            // A long, shaped and planted back wall can pass the 65535 corners a small-index mesh holds.
            if (n > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(nr);
            mesh.SetColors(col);
            mesh.SetUVs(0, extra);
            mesh.SetTriangles(data.Triangles, 0);
            mesh.RecalculateBounds();
            // Leaves sway a little way out of their resting shape.
            var b = mesh.bounds;
            b.Expand(0.05f);
            mesh.bounds = b;
            return mesh;
        }
    }
}
