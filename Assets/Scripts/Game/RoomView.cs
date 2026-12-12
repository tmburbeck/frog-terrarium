using System;
using FrogTerrarium.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Graphics part 6: what you see behind and around the tank.
    /// - The room: a living room, or a frog shop in money mode (the Settings window can choose),
    ///   drawn by the Backdrop sky shader softly out of focus. It follows the computer's clock and
    ///   calendar: daylight or night through the windows, lamps on in the evening, snow, blossom or
    ///   autumn leaves outside, winter lights in December and pumpkins at Halloween, and people
    ///   wandering past (the shop is busiest in opening hours). It shifts as you orbit, like a real
    ///   room.
    /// - The back wall panel: a shaped rock, cork, sandstone, river stone or lava rock wall behind
    ///   the back glass, matching the style set or chosen in the Build menu, flat or in deep relief. It fades away as you swing round behind the tank,
    ///   so you can always look in.
    /// Reads the simulation; never changes it.
    /// </summary>
    public sealed class RoomView : MonoBehaviour
    {
        public SimulationRunner runner;
        public Material backdrop;

        /// <summary>The room being drawn now, or null for the plain gradient (for tests).</summary>
        public RoomKind? Kind { get; private set; }
        public RoomLook Look { get; private set; }
        /// <summary>The wall panel behind the tank (null when switched off).</summary>
        public MeshRenderer BackWall => _wall != null && _wall.gameObject.activeSelf ? _wall : null;
        public float BackWallFade { get; private set; } = 1f;

        private MeshRenderer _wall;
        private MeshFilter _wallMesh;
        private Material _wallMaterial;
        private float _builtX = -1f, _builtZ = -1f;
        private int _builtKind = -1, _builtStyle = -1, _builtHeight = -1;
        private bool _builtDeep, _builtLiving;
        private float _nextLook;

        // The furniture on the floor round the table (RoomProps): one renderer each, so each can fade on its own when the camera comes close.
        private Material _propMaterial;
        private readonly System.Collections.Generic.List<(MeshRenderer renderer, Vector3 centre, float radius)> _props =
            new System.Collections.Generic.List<(MeshRenderer, Vector3, float)>();
        private Transform _propRoot;
        private RoomKind? _propsKind;
        private float _propsX = -1f, _propsZ = -1f;
        private MaterialPropertyBlock _propBlock;
        /// <summary>How many pieces of furniture stand in the room now (for tests).</summary>
        public int FurnitureCount => _props.Count;

        private static readonly int RoomTimeId = Shader.PropertyToID("_RoomTime");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        private void Awake()
        {
            var nature = GameMaterials.Load("Nature");
            if (nature != null && nature.shader != null && nature.shader.isSupported)
                _wallMaterial = new Material(nature) { name = "Back wall" };
            var go = new GameObject("Back Wall");
            go.transform.SetParent(transform, false);
            _wallMesh = go.AddComponent<MeshFilter>();
            _wall = go.AddComponent<MeshRenderer>();
            _wall.sharedMaterial = _wallMaterial;
            _wall.shadowCastingMode = ShadowCastingMode.On;
            go.SetActive(false);

            var leaves = GameMaterials.Load("Leaves");
            if (leaves != null && leaves.shader != null && leaves.shader.isSupported)
            {
                _propMaterial = new Material(leaves) { name = "Room furniture" };
                _propMaterial.SetColor(GameMaterials.ColourProperty, Color.white);
            }
            _propRoot = new GameObject("Furniture").transform;
            _propRoot.SetParent(transform, false);
            _propBlock = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (runner == null || runner.Sim == null) return;
            var world = runner.Sim.World;
            // The room's clock: wraps every hour, so the animation stays smooth in long sessions.
            Shader.SetGlobalFloat(RoomTimeId, Time.unscaledTime % 3600f);
            if (Time.unscaledTime >= _nextLook || Kind != RoomLooks.KindFor(world.Room, world.Economy.Enabled))
            {
                _nextLook = Time.unscaledTime + 5f;
                ApplyRoom(world);
            }
            UpdateBackWall(world);
            UpdateFurniture(world);
        }

        private void UpdateFurniture(World world)
        {
            if (_propMaterial == null) return;
            if (Kind != _propsKind || !Mathf.Approximately(world.HalfSizeX, _propsX) || !Mathf.Approximately(world.HalfSizeZ, _propsZ))
                BuildFurniture(world);
            // A piece the camera comes into fades away (dotted, like the back wall), so it never blocks the view.
            var cam = Camera.main;
            if (cam == null) return;
            var eye = cam.transform.position;
            foreach (var (r, centre, radius) in _props)
            {
                float d = Vector3.Distance(eye, centre);
                float fade = Mathf.Clamp01((d - radius * 0.7f) / (radius * 0.6f));
                r.enabled = fade > 0.001f;
                _propBlock.SetFloat(FadeId, fade);
                r.SetPropertyBlock(_propBlock);
                r.shadowCastingMode = fade > 0.999f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        private void BuildFurniture(World world)
        {
            _propsKind = Kind;
            _propsX = world.HalfSizeX;
            _propsZ = world.HalfSizeZ;
            ClearFurniture();
            if (!Kind.HasValue) return;
            TableShapes.TopHalf(world.HalfSizeX + TankVisuals.GlassGap, world.HalfSizeZ + TankVisuals.GlassGap, out float topX, out float topZ);
            const float unit = TableShapes.UnitsPerMetre;
            foreach (var prop in RoomProps.Build(Kind.Value, topX / unit, topZ / unit))
            {
                var go = new GameObject(prop.Name);
                go.transform.SetParent(_propRoot, false);
                go.transform.localPosition = new Vector3(0f, TankVisuals.FloorHeight, 0f);
                go.transform.localScale = Vector3.one * unit;
                go.AddComponent<MeshFilter>().sharedMesh = PartView.ToNatureMesh(prop.Mesh, prop.Name);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _propMaterial;
                var centre = new Vector3(prop.Centre.X * unit, TankVisuals.FloorHeight + prop.Centre.Y * unit, prop.Centre.Z * unit);
                _props.Add((r, centre, prop.Radius * unit));
            }
        }

        private void ClearFurniture()
        {
            foreach (var (r, _, _) in _props)
            {
                if (r == null) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
                Destroy(r.gameObject);
            }
            _props.Clear();
        }

        /// <summary>Picks the room and passes today's look to the sky shader.</summary>
        private void ApplyRoom(World world)
        {
            Kind = RoomLooks.KindFor(world.Room, world.Economy.Enabled);
            if (backdrop == null) return;
            backdrop.SetFloat("_RoomOn", Kind.HasValue ? 1f : 0f);
            if (!Kind.HasValue) return;
            var now = DateTime.Now;
            var look = RoomLooks.For(Kind.Value, now.Month, now.Day, NightLights.Hour(now), GameSettings.Decorations);
            Look = look;
            backdrop.SetFloat("_Kind", (float)look.Kind);
            backdrop.SetFloat("_Season", (float)look.Season);
            backdrop.SetFloat("_Holiday", (float)look.Holiday);
            backdrop.SetFloat("_Daylight", look.Daylight);
            backdrop.SetFloat("_Lamps", look.Lamps);
            backdrop.SetFloat("_Busy", look.Busy);
            backdrop.SetColor("_Sky", ToColour(look.Sky));
            backdrop.SetColor("_Ground", ToColour(look.Ground));
            backdrop.SetColor("_Trees", ToColour(look.Trees));
            var wall = RoomLooks.WallColour(look.Kind);
            backdrop.SetColor("_Wall", ToColour(wall));
            var style = TankLooks.Styles[world.Style < TankLooks.Styles.Length ? world.Style : 0];
            // The sofa, curtains and rug take the style's accent colour, softened.
            var accent = new Color(style.Palette[9] / 255f, style.Palette[10] / 255f, style.Palette[11] / 255f);
            backdrop.SetColor("_Accent", Color.Lerp(accent, new Color(0.55f, 0.5f, 0.45f), 0.3f));
        }

        private static Color ToColour(V3 v) => new Color(v.X, v.Y, v.Z, 1f);

        private void UpdateBackWall(World world)
        {
            bool want = !world.BackWallHidden && _wallMaterial != null;
            if (_wall.gameObject.activeSelf != want) _wall.gameObject.SetActive(want);
            if (!want) return;
            if (!Mathf.Approximately(world.HalfSizeX, _builtX) || !Mathf.Approximately(world.HalfSizeZ, _builtZ) || world.Style != _builtStyle
                || TankLooks.BackWallKind(world) != _builtKind || world.BackWallHeight != _builtHeight || world.BackWallDeep != _builtDeep
                || world.BackWallLiving != _builtLiving)
                BuildBackWall(world);

            var cam = Camera.main;
            float backGlass = world.HalfSizeZ + TankVisuals.GlassGap;
            BackWallFade = cam != null ? RoomLooks.BackWallFade(cam.transform.position.z, backGlass) : 1f;
            _wall.enabled = BackWallFade > 0.001f;
            _wallMaterial.SetFloat(FadeId, BackWallFade);
            // A half-faded wall casts no shadow (a dotted shadow would look odd).
            _wall.shadowCastingMode = BackWallFade > 0.999f ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private void BuildBackWall(World world)
        {
            _builtX = world.HalfSizeX;
            _builtZ = world.HalfSizeZ;
            _builtStyle = world.Style;
            _builtKind = TankLooks.BackWallKind(world);
            _builtHeight = world.BackWallHeight;
            _builtDeep = world.BackWallDeep;
            _builtLiving = world.BackWallLiving;
            int style = world.Style < TankLooks.Styles.Length ? world.Style : 0;
            float gx = world.HalfSizeX + TankVisuals.GlassGap, gz = world.HalfSizeZ + TankVisuals.GlassGap;
            float height = (TankVisuals.WallHeight - TankVisuals.TopRail) * world.BackWallHeight / 100f;
            var data = BackWallShapes.Build(_builtKind, style, gx * 2f, height, _builtDeep, _builtLiving);
            if (_wallMesh.sharedMesh != null) Destroy(_wallMesh.sharedMesh);
            var mesh = PartView.ToNatureMesh(data, "Back wall " + BackWallShapes.Name(_builtKind));
            _wallMesh.sharedMesh = mesh;
            _wall.transform.localPosition = new Vector3(0f, 0f, gz + 0.02f);
            var c = BackWallShapes.BaseColour(_builtKind, style);
            _wallMaterial.SetColor(GameMaterials.ColourProperty, new Color(c.X, c.Y, c.Z));
        }

        private void OnDestroy()
        {
            if (_wallMesh != null && _wallMesh.sharedMesh != null) Destroy(_wallMesh.sharedMesh);
            if (_wallMaterial != null) Destroy(_wallMaterial);
            ClearFurniture();
            if (_propMaterial != null) Destroy(_propMaterial);
        }
    }
}
