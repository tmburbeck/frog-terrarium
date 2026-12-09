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

        /// <summary>How many shapes were drawn last frame (for tests).</summary>
        public int ShapesDrawn { get; private set; }

        /// <summary>How many natural parts were drawn with the nature shader last frame (for tests).</summary>
        public int NaturalDrawn { get; private set; }

        /// <summary>How many build and playground pieces were drawn with their made shapes last frame (for tests).</summary>
        public int MadeDrawn { get; private set; }

        /// <summary>How many moving bits (fans, cars, pulleys, lights) were drawn last frame (for tests).</summary>
        public int MovingBitsDrawn { get; private set; }

        // Made shapes, keyed by a small number (see MadeMesh).
        private readonly Dictionary<int, Mesh> _madeMeshes = new Dictionary<int, Mesh>();
        private const int FanMesh = 100, CarMesh = 101, PulleyMesh = 102, CableMesh = 103, GlowMesh = 104, HoverMesh = 105;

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
            foreach (var b in _batches.Values) b.Items.Clear();
            ShapesDrawn = 0;
            NaturalDrawn = 0;
            MadeDrawn = 0;
            MovingBitsDrawn = 0;

            int moving = tools != null && tools.CurrentTool == Tool.MovePart ? tools.SelectedPartId : 0;
            _world = world;
            foreach (var p in world.Parts.All)
            {
                var colour = new Color32(p.R, p.G, p.B, 255);
                if (p.Id == moving) colour = Color32.Lerp(colour, new Color32(255, 255, 255, 255), 0.5f); // lifted
                AddPart(p, world.Parts.BaseHeight(p, world.Terrain), colour);
            }

            if (tools != null)
            {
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
            }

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

        /// <summary>Adds the shapes that make up one part, standing with its bottom at height y.</summary>
        private void AddPart(PlacedPart p, float y, Color32 c)
        {
            float sx = p.SizeX, sy = p.SizeY, sz = p.SizeZ;
            var root = Matrix4x4.TRS(new Vector3(p.X, y, p.Z), Quaternion.Euler(0f, p.Rotation, 0f), Vector3.one);
            if (NatureReady && NatureShapes.IsNatural(p.Kind))
            {
                int variant = p.Id == 0 ? 0 : NatureShapes.VariantFor(p.Id);
                var mesh = NatureMesh(p.Kind, variant);
                if (mesh != null)
                {
                    AddWith(mesh, NatureShapes.HasLeaves(p.Kind) ? _leaves : _nature, 3 + (int)p.Kind * NatureShapes.Variants + variant, c,
                        root * Matrix4x4.Scale(Vector3.one * p.Scale));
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

        private void ClearUnused()
        {
            var empty = new List<long>();
            foreach (var kv in _batches) if (kv.Value.Items.Count == 0) empty.Add(kv.Key);
            foreach (long k in empty) _batches.Remove(k);
        }

        private void Add(Mesh mesh, Color32 c, Matrix4x4 root, Vector3 at, Quaternion turn, Vector3 size)
        {
            AddWith(mesh, _material, mesh == _cube ? 0 : mesh == _sphere ? 1 : 2, c, root * Matrix4x4.TRS(at, turn, size));
        }

        /// <summary>Adds one shape to the batch for its mesh, material and colour.</summary>
        private void AddWith(Mesh mesh, Material material, int meshId, Color32 c, Matrix4x4 matrix)
        {
            long key = ((long)c.r << 40) | ((long)c.g << 32) | ((long)c.b << 24) | (uint)meshId;
            if (!_batches.TryGetValue(key, out var batch))
            {
                if (_batches.Count > 2000) ClearUnused(); // lots of colours tried with the sliders
                batch = new Batch { Mesh = mesh, Material = material, Colour = new MaterialPropertyBlock() };
                batch.Colour.SetColor(GameMaterials.ColourProperty, (Color)c);
                _batches[key] = batch;
            }
            batch.Items.Add(matrix);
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
            }
            return true;
        }

        private void AddBit(int id, Color32 c, Matrix4x4 matrix)
        {
            var mesh = MadeMesh(id);
            if (mesh == null) return;
            AddWith(mesh, _leaves, 200 + id, c, matrix);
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
                case CarMesh: { var i = Parts.Info(PartKind.Elevator); data = MadeShapes.ElevatorCar(i.SizeX, i.SizeZ); break; }
                case PulleyMesh: data = MadeShapes.Pulley(); break;
                case CableMesh: data = MadeShapes.Cable(); break;
                case GlowMesh: data = MadeShapes.TeleporterGlow(Parts.Info(PartKind.Teleporter).SizeX); break;
                case HoverMesh: data = MadeShapes.HoverRing(Parts.Info(PartKind.Teleporter).SizeX); break;
                default: data = MadeShapes.Part((PartKind)id); break;
            }
            mesh = data != null ? ToNatureMesh(data, "Made " + id) : null;
            _madeMeshes[id] = mesh;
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
