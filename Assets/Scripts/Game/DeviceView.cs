using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Draws the placed devices with shapes from <see cref="MadeShapes"/> and the nature shader:
    /// a heater is a dark metal box whose element glows orange under the grille while heating; a
    /// mister is a steel pole with an arm and nozzle that puffs a mist cloud while spraying; a
    /// feeder is a wooden box with a window, whose lid lifts while it lets crickets out and which
    /// looks dull when empty; a smart controller is a plastic box whose screen and aerial light
    /// glow green while it is switched on. If the nature material is missing or unsupported, the
    /// old placeholder boxes and balls are drawn instead.
    /// Also draws the ring around the selected device. Reads the simulation; never changes it.
    /// </summary>
    public sealed class DeviceView : MonoBehaviour
    {
        public SimulationRunner runner;
        public ToolController tools;

        private Mesh _cube, _cylinder, _sphere;
        private Material _heater, _heaterOn, _mister, _mist, _ring, _feeder, _nature;
        private Mesh _heaterMesh, _heaterGlow, _misterMesh, _feederMesh, _lidMesh, _controllerMesh, _controllerLights;
        private readonly System.Collections.Generic.Dictionary<int, MaterialPropertyBlock> _colours =
            new System.Collections.Generic.Dictionary<int, MaterialPropertyBlock>();

        /// <summary>True when devices are drawn with their made shapes.</summary>
        public bool ShapesReady => _nature != null && _nature.shader != null && _nature.shader.isSupported && _heaterMesh != null;

        /// <summary>How many device shapes were drawn last frame (for tests; counted even with no graphics chip).</summary>
        public int ShapesDrawn { get; private set; }
        private readonly Matrix4x4[] _ringBatch = new Matrix4x4[48];

        private void Start()
        {
            _cube = PrimitiveMesh(PrimitiveType.Cube);
            _cylinder = PrimitiveMesh(PrimitiveType.Cylinder);
            _sphere = PrimitiveMesh(PrimitiveType.Sphere);
            _heater = GameMaterials.Load("Heater");
            _heaterOn = GameMaterials.Load("HeaterOn");
            _mister = GameMaterials.Load("Mister");
            _mist = GameMaterials.Load("Mist");
            _ring = GameMaterials.Load("Brush");
            _feeder = GameMaterials.Load("Feeder");
            _nature = GameMaterials.Load("Nature");
            _heaterMesh = PartView.ToNatureMesh(MadeShapes.Heater(), "Heater");
            _heaterGlow = PartView.ToNatureMesh(MadeShapes.HeaterGlow(), "Heater element");
            _misterMesh = PartView.ToNatureMesh(MadeShapes.Mister(), "Mister");
            _feederMesh = PartView.ToNatureMesh(MadeShapes.Feeder(), "Feeder");
            _lidMesh = PartView.ToNatureMesh(MadeShapes.FeederLid(), "Feeder lid");
            _controllerMesh = PartView.ToNatureMesh(MadeShapes.Controller(), "Smart controller");
            _controllerLights = PartView.ToNatureMesh(MadeShapes.ControllerLights(), "Smart controller lights");
        }

        private void OnDestroy()
        {
            foreach (var m in new[] { _heaterMesh, _heaterGlow, _misterMesh, _feederMesh, _lidMesh, _controllerMesh, _controllerLights })
                if (m != null) Destroy(m);
        }

        private static readonly Color32 Plain = new Color32(255, 255, 255, 255);

        /// <summary>Draws one device with its made shape and its lights or lid.</summary>
        private void DrawShaped(Device d, Vector3 basePos, bool gpu)
        {
            var at = Matrix4x4.Translate(basePos);
            switch (d.Kind)
            {
                case DeviceKind.Heater:
                    Shape(_heaterMesh, at, Plain, gpu);
                    Shape(_heaterGlow, at, d.Active ? new Color32(255, 110, 25, 255) : new Color32(60, 22, 14, 255), gpu);
                    break;
                case DeviceKind.Mister:
                    Shape(_misterMesh, at, Plain, gpu);
                    if (d.Active && gpu)
                    {
                        float puff = 0.9f + 0.15f * Mathf.Sin(Time.time * 6f);
                        var tip = MadeShapes.NozzleTip;
                        Draw(_sphere, Matrix4x4.TRS(basePos + new Vector3(tip.X, tip.Y - 0.25f, tip.Z), Quaternion.identity, new Vector3(1.4f, 0.6f, 1.4f) * puff), _mist);
                    }
                    break;
                case DeviceKind.Feeder:
                {
                    bool empty = d.Supply < 1f;
                    var wood = empty ? new Color32(150, 140, 135, 255) : Plain;
                    Shape(_feederMesh, at, wood, gpu);
                    // The lid lifts just before and after each release (the timer counts down to it).
                    float since = d.Setting - d.Timer;
                    float lift = d.Active ? Mathf.Max(Mathf.Clamp01(1f - since / 1.2f), Mathf.Clamp01(1f - d.Timer / 0.4f)) : 0f;
                    float open = -3f - 32f * lift;
                    var hinge = MadeShapes.LidHinge;
                    Shape(_lidMesh, at * Matrix4x4.TRS(new Vector3(hinge.X, hinge.Y, hinge.Z), Quaternion.Euler(open, 0f, 0f), Vector3.one), wood, gpu);
                    break;
                }
                case DeviceKind.Controller:
                    Shape(_controllerMesh, at, Plain, gpu);
                    Shape(_controllerLights, at, d.Enabled ? new Color32(80, 235, 130, 255) : new Color32(30, 40, 35, 255), gpu);
                    break;
            }
        }

        private void Shape(Mesh mesh, Matrix4x4 matrix, Color32 colour, bool gpu)
        {
            ShapesDrawn++;
            if (!gpu) return;
            int key = (colour.r << 16) | (colour.g << 8) | colour.b;
            if (!_colours.TryGetValue(key, out var block))
            {
                block = new MaterialPropertyBlock();
                block.SetColor(GameMaterials.ColourProperty, (Color)colour);
                _colours[key] = block;
            }
            Graphics.RenderMesh(new RenderParams(_nature) { matProps = block }, mesh, 0, matrix);
        }

        internal static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Destroy(go);
            return mesh;
        }

        private void LateUpdate()
        {
            if (runner == null || runner.Sim == null || _cube == null) return;
            bool gpu = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            var world = runner.Sim.World;
            ShapesDrawn = 0;
            bool shaped = ShapesReady;
            if (!gpu && !shaped) return;
            foreach (var d in world.Devices.All)
            {
                float y = world.Terrain.HeightAt(d.X, d.Z);
                var basePos = new Vector3(d.X, y, d.Z);
                if (shaped) { DrawShaped(d, basePos, gpu); continue; }
                if (!gpu) continue;
                switch (d.Kind)
                {
                    case DeviceKind.Heater:
                        Draw(_cube, Matrix4x4.TRS(basePos + Vector3.up * 0.1f, Quaternion.identity, new Vector3(0.7f, 0.2f, 0.45f)),
                             d.Active ? _heaterOn : _heater);
                        break;
                    case DeviceKind.Mister:
                        Draw(_cylinder, Matrix4x4.TRS(basePos + Vector3.up * 0.6f, Quaternion.identity, new Vector3(0.06f, 0.6f, 0.06f)), _mister);
                        Draw(_sphere, Matrix4x4.TRS(basePos + Vector3.up * 1.22f, Quaternion.identity, Vector3.one * 0.16f), _mister);
                        if (d.Active)
                        {
                            float puff = 0.9f + 0.15f * Mathf.Sin(Time.time * 6f);
                            Draw(_sphere, Matrix4x4.TRS(basePos + Vector3.up * 1.0f, Quaternion.identity, new Vector3(1.6f, 0.7f, 1.6f) * puff), _mist);
                        }
                        break;
                    case DeviceKind.Feeder:
                        Draw(_cube, Matrix4x4.TRS(basePos + Vector3.up * 0.2f, Quaternion.identity, new Vector3(0.5f, 0.4f, 0.5f)),
                             d.Supply >= 1f ? _feeder : _heater);
                        Draw(_cylinder, Matrix4x4.TRS(basePos + Vector3.up * 0.45f, Quaternion.identity, new Vector3(0.35f, 0.05f, 0.35f)), _mister);
                        break;
                    case DeviceKind.Controller:
                        Draw(_cube, Matrix4x4.TRS(basePos + Vector3.up * 0.15f, Quaternion.identity, new Vector3(0.4f, 0.3f, 0.3f)), _mister);
                        Draw(_cylinder, Matrix4x4.TRS(basePos + Vector3.up * 0.45f, Quaternion.identity, new Vector3(0.03f, 0.15f, 0.03f)), _mister);
                        Draw(_sphere, Matrix4x4.TRS(basePos + Vector3.up * 0.62f, Quaternion.identity, Vector3.one * 0.1f), d.Enabled ? _heaterOn : _heater);
                        break;
                }
            }

            if (gpu && tools != null)
            {
                var selected = world.Devices.Find(tools.SelectedDeviceId);
                if (selected != null) DrawRing(world.Terrain, selected.X, selected.Z, 0.6f);
            }
        }

        private void Draw(Mesh mesh, Matrix4x4 matrix, Material material)
        {
            if (material != null) Graphics.DrawMesh(mesh, matrix, material, 0);
        }

        /// <summary>A circle of small markers sitting on the ground, used for selection and brush outlines.</summary>
        /// <summary>Draws the wall brush's ring standing up on the back glass, around (x, y) in the brush's space (see <see cref="ToolController.WallSpot"/>).</summary>
        public void DrawWallRing(World world, float x, float y, float radius)
        {
            if (_ring == null || _cube == null) return;
            int n = _ringBatch.Length;
            float size = Mathf.Clamp(radius * 0.06f, 0.03f, 0.12f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                _ringBatch[i] = Matrix4x4.TRS(ToolController.WallSpotToTank(world, x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius), Quaternion.identity, Vector3.one * size);
            }
            Graphics.RenderMeshInstanced(new RenderParams(_ring), _cube, 0, _ringBatch, n);
        }

        public void DrawRing(TerrainGrid terrain, float x, float z, float radius)
        {
            if (_ring == null || _cube == null) return;
            int n = _ringBatch.Length;
            float size = Mathf.Clamp(radius * 0.06f, 0.03f, 0.12f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                float px = x + Mathf.Cos(a) * radius, pz = z + Mathf.Sin(a) * radius;
                float py = MovementSystem.SurfaceHeight(terrain, px, pz) + size * 0.5f;
                _ringBatch[i] = Matrix4x4.TRS(new Vector3(px, py, pz), Quaternion.identity, Vector3.one * size);
            }
            Graphics.RenderMeshInstanced(new RenderParams(_ring), _cube, 0, _ringBatch, n);
        }
    }
}
