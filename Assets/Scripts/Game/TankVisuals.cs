using FrogTerrarium.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Everything that makes the tank look like a real terrarium on a table, rather than objects
    /// floating in a grey void:
    /// - the lights: a warm lamp above the tank that casts soft shadows, a cool fill light from the
    ///   other side, and soft light from the room (ambient light) in the style set's colours;
    /// - the room around the tank (a soft gradient "sky"), which shiny things such as wet frogs,
    ///   water and glass reflect, with a bright patch where the lamp is;
    /// - the glass walls, a dark metal frame and a wooden stand under the tank;
    /// - the camera effects (post-processing): film-like colour (tonemapping), a soft glow on
    ///   bright things (bloom), darker corners (vignette) and, with the macro or tilt-shift lens,
    ///   depth of field, which blurs what is not in focus like a real close-up photo.
    /// Reads the simulation; never changes it.
    /// </summary>
    public sealed class TankVisuals : MonoBehaviour
    {
        public SimulationRunner runner;

        /// <summary>Gap between the soil and the glass.</summary>
        public const float GlassGap = 0.03f;
        /// <summary>How tall the frame's top rail is (the back wall panel stops below it).</summary>
        public const float TopRail = 0.16f;
        /// <summary>Where the room's floor is: the table the tank stands on is this tall.</summary>
        public const float FloorHeight = -17f;

        public Light Lamp { get; private set; }
        public Light Fill { get; private set; }
        public Volume Effects { get; private set; }
        /// <summary>The room around the tank and the wall panel behind it (graphics part 6).</summary>
        public RoomView Room { get; private set; }
        /// <summary>How many glass walls, frame pieces and stand pieces are standing (for tests).</summary>
        public int TankPieces => _tank != null ? _tank.childCount : 0;
        /// <summary>The table drawn under the tank (see <see cref="TankLooks.Tables"/>), or -1 before the first frame.</summary>
        public int BuiltTable { get; private set; } = -1;
        /// <summary>The table's mesh, or null when the plain stand-in is drawn (for tests).</summary>
        public Mesh TableMesh => _tableMesh;

        private Transform _tank;
        private float _builtX = -1f, _builtZ = -1f;
        private int _builtStyle = -1;
        private int _builtBow = -1;
        private bool _builtRound;
        /// <summary>Height of the glass walls above the bottom of the tank (the ground can rise to 4). See <see cref="TankLooks.GlassHeights"/>.</summary>
        private float _height;
        private Material _glass, _frame, _stand, _backdrop;
        private Transform _tableRoot;
        private Material _tableMaterial;
        private Mesh _tableMesh;
        private float _tableX = -1f, _tableZ = -1f;
        private int _tableFinish = -1, _tableAddOns = -1;
        private DepthOfField _focus;
        private ColorAdjustments _colour;
        private const float BaseContrast = 8f, BaseSaturation = 6f;
        private static readonly int GlassBendId = Shader.PropertyToID("_FrogGlassBend");
        private static readonly int CausticsId = Shader.PropertyToID("_FrogCaustics");
        private static readonly int CheapPiecesId = Shader.PropertyToID("_FrogCheapPieces");
        private Cubemap _room;
        private Mesh _cube;

        private void Awake()
        {
            _glass = GameMaterials.Load("Glass");
            _frame = GameMaterials.Load("Frame");
            _stand = GameMaterials.Load("Stand");
            _backdrop = GameMaterials.Load("Backdrop");
            _cube = DeviceView.PrimitiveMesh(PrimitiveType.Cube);
            _tank = new GameObject("Glass Tank").transform;
            _tank.SetParent(transform, false);
            _tableRoot = new GameObject("Tank Table").transform;
            _tableRoot.SetParent(transform, false);
            var nature = GameMaterials.Load("Nature");
            if (nature != null && nature.shader != null && nature.shader.isSupported)
                _tableMaterial = new Material(nature) { name = "Table" };
            MakeLights();
            MakeEffects();
            Room = gameObject.AddComponent<RoomView>();
            Room.backdrop = _backdrop;
        }

        private void Start() => SetUpCamera(Camera.main);

        private void LateUpdate()
        {
            if (Room != null) Room.runner = runner;
            if (runner == null || runner.Sim == null) return;
            var world = runner.Sim.World;
            if (!Mathf.Approximately(world.HalfSizeX, _builtX) || !Mathf.Approximately(world.HalfSizeZ, _builtZ) || world.Bowfront != _builtBow
                || world.Round != _builtRound || !Mathf.Approximately(TankLooks.GlassHeight(world), _height))
                BuildTank(world.HalfSizeX, world.HalfSizeZ, world.Bowfront, world.Round, TankLooks.GlassHeight(world));
            int table = world.Table < TankLooks.Tables.Length ? world.Table : 0;
            if (!Mathf.Approximately(world.HalfSizeX, _tableX) || !Mathf.Approximately(world.HalfSizeZ, _tableZ) || table != BuiltTable
                || world.TableFinish != _tableFinish || world.TableAddOns != _tableAddOns)
            {
                _tableFinish = world.TableFinish;
                _tableAddOns = world.TableAddOns;
                BuildTable(world.HalfSizeX, world.HalfSizeZ, table);
            }
            if (world.Style != _builtStyle) ApplyStyle(world.Style);
            UpdateFocus();
            UpdateRichLooks();
            UpdateGlassFog(world);
            GraphicsSafety.Watch();
        }

        // ---------------------------------------------------------------- lights

        public const float LampIntensity = 1.6f, FillIntensity = 0.32f;
        private Color _ambientSky, _ambientEquator, _ambientGround;
        private float _dim = 1f;

        /// <summary>
        /// How bright the tank's own lamp and the room's light are, 1 normal. NightLights turns it down
        /// at night so the lamp posts and string lights stand out.
        /// </summary>
        public float Dim
        {
            get => _dim;
            set { if (Mathf.Abs(value - _dim) > 1e-3f) { _dim = value; ApplyDim(); } }
        }

        private void ApplyDim()
        {
            if (Lamp != null) Lamp.intensity = LampIntensity * _dim;
            if (Fill != null) Fill.intensity = FillIntensity * Mathf.Lerp(0.6f, 1f, _dim);
            float amb = Mathf.Lerp(0.45f, 1f, _dim);
            RenderSettings.ambientSkyColor = _ambientSky * amb;
            RenderSettings.ambientEquatorColor = _ambientEquator * amb;
            RenderSettings.ambientGroundColor = _ambientGround * amb;
        }

        private void MakeLights()
        {
            var lampGo = new GameObject("Sun");
            lampGo.transform.SetParent(transform, false);
            lampGo.transform.rotation = Quaternion.Euler(58f, -35f, 0f);
            Lamp = lampGo.AddComponent<Light>();
            Lamp.type = LightType.Directional;
            Lamp.color = new Color(1f, 0.94f, 0.84f);
            Lamp.intensity = LampIntensity;
            Lamp.shadows = LightShadows.Soft;
            Lamp.shadowStrength = 0.88f;
            RenderSettings.sun = Lamp;

            var fillGo = new GameObject("Fill Light");
            fillGo.transform.SetParent(transform, false);
            fillGo.transform.rotation = Quaternion.Euler(28f, 150f, 0f);
            Fill = fillGo.AddComponent<Light>();
            Fill.type = LightType.Directional;
            Fill.color = new Color(0.62f, 0.73f, 0.92f);
            Fill.intensity = FillIntensity;
            Fill.shadows = LightShadows.None;
        }

        /// <summary>The room's colours from the style set's backdrop colour: lit ceiling, walls and floor.</summary>
        public static void RoomColours(TankStyle style, out Color top, out Color middle, out Color bottom)
        {
            var back = new Color(style.BackR / 255f, style.BackG / 255f, style.BackB / 255f);
            top = Color.Lerp(back, new Color(0.78f, 0.75f, 0.68f), 0.45f);
            middle = Color.Lerp(back, new Color(0.42f, 0.42f, 0.4f), 0.25f);
            bottom = back * 0.35f;
            bottom.a = 1f;
        }

        private void ApplyStyle(int style)
        {
            _builtStyle = style;
            var s = TankLooks.Styles[style >= 0 && style < TankLooks.Styles.Length ? style : 0];
            RoomColours(s, out var top, out var middle, out var bottom);
            if (_backdrop != null)
            {
                _backdrop.SetColor("_Top", top);
                _backdrop.SetColor("_Horizon", middle);
                _backdrop.SetColor("_Bottom", bottom);
                RenderSettings.skybox = _backdrop;
            }
            // Light from the room: from the ceiling, the walls and the table.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            _ambientSky = Color.Lerp(top, Color.white, 0.2f) * 0.85f;
            _ambientEquator = middle * 0.8f;
            _ambientGround = new Color(0.16f, 0.12f, 0.09f);
            ApplyDim();
            RenderSettings.ambientIntensity = 1f;
            // What shiny things reflect: the same room, with the lamp as a bright soft patch.
            if (_room != null) Destroy(_room);
            _room = MakeRoomReflection(top, middle, bottom, -(Lamp.transform.rotation * Vector3.forward));
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = _room;
            RenderSettings.reflectionIntensity = 1f;
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>
        /// A small cube map of the room, made from code. Each smaller mip level is a blurrier
        /// version (the lamp's patch spreads out), which is what rough surfaces reflect.
        /// </summary>
        public static Cubemap MakeRoomReflection(Color top, Color middle, Color bottom, Vector3 lampDirection)
        {
            const int size = 64;
            var cube = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = "Room reflection" };
            Color t = top.linear, m = middle.linear, b = bottom.linear;
            var lampColour = new Color(1f, 0.94f, 0.84f).linear;
            lampDirection.Normalize();
            for (int mip = 0; mip < cube.mipmapCount; mip++)
            {
                int n = Mathf.Max(1, size >> mip);
                // The lamp's patch: about 15 degrees across when sharp, wider and dimmer when blurred.
                float spread = 15f + mip * 14f;
                float brightness = 5f * (15f / spread) * (15f / spread);
                var pixels = new Color[n * n];
                for (int face = 0; face < 6; face++)
                {
                    for (int y = 0; y < n; y++)
                    {
                        for (int x = 0; x < n; x++)
                        {
                            var d = FaceDirection((CubemapFace)face, (x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                            Color c = d.y > 0f ? Color.Lerp(m, t, Mathf.SmoothStep(0f, 1f, d.y / 0.8f))
                                               : Color.Lerp(m, b, Mathf.SmoothStep(0f, 1f, -d.y / 0.5f));
                            float angle = Vector3.Angle(d, lampDirection);
                            float patch = 1f - Mathf.SmoothStep(0f, 1f, angle / spread);
                            c += lampColour * (patch * brightness);
                            c.a = 1f;
                            pixels[y * n + x] = c;
                        }
                    }
                    cube.SetPixels(pixels, (CubemapFace)face, mip);
                }
            }
            cube.Apply(false, true);
            return cube;
        }

        /// <summary>The direction through a point on a cube map face (u, v from -1 to 1, v going down).</summary>
        public static Vector3 FaceDirection(CubemapFace face, float u, float v)
        {
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u).normalized;
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u).normalized;
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v).normalized;
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v).normalized;
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f).normalized;
                default: return new Vector3(-u, -v, -1f).normalized;
            }
        }

        // ---------------------------------------------------------------- camera and effects

        private void MakeEffects()
        {
            var go = new GameObject("Camera Effects");
            go.transform.SetParent(transform, false);
            Effects = go.AddComponent<Volume>();
            Effects.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Frog Terrarium effects";
            Effects.sharedProfile = profile;

            var tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            var colour = profile.Add<ColorAdjustments>();
            colour.postExposure.Override(0.45f);
            colour.contrast.Override(BaseContrast);
            colour.saturation.Override(BaseSaturation);
            _colour = colour;

            var white = profile.Add<WhiteBalance>();
            white.temperature.Override(5f);

            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.3f);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(true);

            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.5f);

            _focus = profile.Add<DepthOfField>();
            _focus.mode.Override(DepthOfFieldMode.Bokeh);
            _focus.focusDistance.Override(18f);
            _focus.focalLength.Override(50f);
            _focus.aperture.Override(2f);
        }

        public static void SetUpCamera(Camera cam)
        {
            if (cam == null) return;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.03f; // close enough to look a frog in the eye, even at frog size in first person
            cam.farClipPlane = 300f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) return;
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.None; // the pipeline already smooths edges (4x MSAA)
            // Chips that cannot do all of that get less (see GraphicsSafety).
            GraphicsSafety.Apply(cam);
        }

        private void UpdateFocus()
        {
            if (_focus == null) return;
            // Only the macro and tilt-shift lenses blur; normally the whole tank is sharp at any zoom.
            // Never in first person, where blur would hide what you are building up close.
            var lens = GameSettings.Lens;
            _focus.active = MacroLens.Blurs(lens) && GameSettings.DepthOfField && !FirstPersonCamera.Active;
            if (_colour != null)
            {
                _colour.saturation.value = BaseSaturation + (_focus.active ? MacroLens.ExtraSaturation(lens) : 0f);
                _colour.contrast.value = BaseContrast + (_focus.active ? MacroLens.ExtraContrast(lens) : 0f);
            }
            var cam = Camera.main;
            var orbit = cam != null ? cam.GetComponent<OrbitCamera>() : null;
            if (orbit == null) return;
            // Zoom out far enough to see the whole of a big tank (the room tank is 80 units long).
            if (runner != null && runner.Sim != null)
                orbit.maxDistance = Mathf.Max(60f, runner.Sim.World.HalfSizeX * 1.75f, runner.Sim.World.HalfSizeZ * 2.4f);
            if (!_focus.active) return;
            float d = Mathf.Max(0.1f, orbit.distance);
            _focus.focusDistance.value = d;
            if (UseRichLooks)
            {
                // The round "bokeh" blur, in front of and behind what you look at.
                _focus.mode.value = DepthOfFieldMode.Bokeh;
                _focus.focalLength.value = MacroLens.FocalLength(lens);
                _focus.aperture.value = MacroLens.Aperture(lens, d);
            }
            else
            {
                // High detail off (the default on Snapdragon laptops): the cheap blur of what is behind.
                MacroLens.Gaussian(lens, d, out float start, out float end, out float radius);
                _focus.mode.value = DepthOfFieldMode.Gaussian;
                _focus.gaussianStart.value = start;
                _focus.gaussianEnd.value = end;
                _focus.gaussianMaxRadius.value = radius;
                _focus.highQualitySampling.value = false;
            }
        }

        /// <summary>
        /// True when the costlier looks are on: High detail is set, the graphics are not Simple, and
        /// "Stay smooth" has not paused effects because frames got slow.
        /// </summary>
        public static bool UseRichLooks => GameSettings.HighDetail && GraphicsSafety.Level < GraphicsSafety.Simple && !AutoSharpness.EffectsOff;

        /// <summary>Tells the glass and water shaders whether to draw their High detail extras (glass bending, light under water).</summary>
        private static void UpdateRichLooks()
        {
            float on = UseRichLooks ? 1f : 0f;
            Shader.SetGlobalFloat(GlassBendId, on);
            Shader.SetGlobalFloat(CausticsId, on);
            Shader.SetGlobalFloat(CheapPiecesId, 1f - on);
        }

        // ---------------------------------------------------------------- glass, frame and stand

        /// <summary>How far the middle of the front glass bows out (0 for a flat front; for tests).</summary>
        public float BowDepth { get; private set; }

        private void BuildTank(float halfX, float halfZ, int bow, bool round, float height)
        {
            _builtRound = round;
            _height = height;
            _builtX = halfX;
            _builtZ = halfZ;
            _builtBow = bow;
            for (int i = _tank.childCount - 1; i >= 0; i--)
            {
                var child = _tank.GetChild(i).gameObject;
                var filter = child.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null && filter.sharedMesh != _cube) Destroy(filter.sharedMesh);
                Destroy(child);
            }

            float gx = halfX + GlassGap, gz = halfZ + GlassGap;
            const float rail = 0.14f, bottomRail = 0.38f, topRail = TopRail;
            float depth = round ? 0f : BowShapes.Depth(gx, bow);
            BowDepth = depth;
            if (round)
            {
                RoundGlass(gx);
                RoundRail(0f, bottomRail, gx, rail);
                RoundRail(_height - topRail, _height, gx, rail);
                return;
            }
            if (depth > 0f) CurvedGlass(gx, gz, depth);
            else Glass("Glass front", new Vector3(0f, 0f, -gz), Vector3.back, gx);
            Glass("Glass back", new Vector3(0f, 0f, gz), Vector3.forward, gx);
            Glass("Glass left", new Vector3(-gx, 0f, 0f), Vector3.left, gz);
            Glass("Glass right", new Vector3(gx, 0f, 0f), Vector3.right, gz);

            // The frame: a deep rail round the bottom (it hides the bottom of the soil), a thin rail
            // round the top and a post at each corner.
            for (int k = -1; k <= 1; k += 2)
            {
                if (k < 0 && depth > 0f)
                {
                    // A bowfront's front rails follow the curve of the glass.
                    CurvedRail("Frame", 0f, bottomRail, gx, gz, depth, rail);
                    CurvedRail("Frame", _height - topRail, _height, gx, gz, depth, rail);
                }
                else
                {
                    Box("Frame", _frame, new Vector3(0f, bottomRail * 0.5f, k * gz), new Vector3(gx * 2f + rail, bottomRail, rail));
                    Box("Frame", _frame, new Vector3(0f, _height - topRail * 0.5f, k * gz), new Vector3(gx * 2f + rail, topRail, rail));
                }
                Box("Frame", _frame, new Vector3(k * gx, bottomRail * 0.5f, 0f), new Vector3(rail, bottomRail, gz * 2f + rail));
                Box("Frame", _frame, new Vector3(k * gx, _height - topRail * 0.5f, 0f), new Vector3(rail, topRail, gz * 2f + rail));
                for (int j = -1; j <= 1; j += 2)
                    Box("Frame", _frame, new Vector3(k * gx, _height * 0.5f, j * gz), new Vector3(rail, _height, rail));
            }
        }

        // ---------------------------------------------------------------- the table

        /// <summary>
        /// The table the tank stands on, down to the room's floor (see <see cref="TableShapes"/>).
        /// If the nature shader can't run, a plain box table stands in.
        /// </summary>
        private void BuildTable(float halfX, float halfZ, int table)
        {
            _tableX = halfX;
            _tableZ = halfZ;
            BuiltTable = table;
            for (int i = _tableRoot.childCount - 1; i >= 0; i--) Destroy(_tableRoot.GetChild(i).gameObject);
            if (_tableMesh != null) { Destroy(_tableMesh); _tableMesh = null; }
            float gx = halfX + GlassGap, gz = halfZ + GlassGap;

            if (_tableMaterial != null)
            {
                var data = TableShapes.Build(table, gx, gz, -FloorHeight, Mathf.Max(0, _tableAddOns));
                _tableMesh = PartView.ToNatureMesh(data, TankLooks.Tables[table].Name);
                var go = new GameObject("Table");
                go.transform.SetParent(_tableRoot, false);
                go.transform.localScale = Vector3.one * TableShapes.UnitsPerMetre;
                go.AddComponent<MeshFilter>().sharedMesh = _tableMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _tableMaterial;
                r.shadowCastingMode = ShadowCastingMode.On;
                var c = TableShapes.BaseColour(table, Mathf.Max(0, _tableFinish));
                _tableMaterial.SetColor(GameMaterials.ColourProperty, new Color(c.X, c.Y, c.Z));
                return;
            }

            // The plain stand-in: a top and four legs.
            TableShapes.TopHalf(gx, gz, out float topX, out float topZ);
            Box("Stand", _stand, new Vector3(0f, -0.18f, 0f), new Vector3(topX * 2f, 0.36f, topZ * 2f), _tableRoot);
            float legHeight = -0.36f - FloorHeight;
            for (int k = -1; k <= 1; k += 2)
                for (int j = -1; j <= 1; j += 2)
                    Box("Stand", _stand, new Vector3(k * (topX - 1.2f), -0.36f - legHeight * 0.5f, j * (topZ - 1.2f)), new Vector3(1.1f, legHeight, 1.1f), _tableRoot);
        }

        // Phase 8 part 2: the glass panes of each wall (see SurfaceWater), for the condensation look.
        private readonly System.Collections.Generic.List<Renderer>[] _glassWalls =
        {
            new System.Collections.Generic.List<Renderer>(), new System.Collections.Generic.List<Renderer>(),
            new System.Collections.Generic.List<Renderer>(), new System.Collections.Generic.List<Renderer>(),
        };
        private MaterialPropertyBlock _fogBlock;
        private readonly float[] _shownFog = { -1f, -1f, -1f, -1f };
        private static readonly int FogId = Shader.PropertyToID("_Fog");

        private void RegisterGlass(string name, Renderer r)
        {
            int wall = name.EndsWith("front") ? SurfaceWater.Front : name.EndsWith("back") ? SurfaceWater.Back
                     : name.EndsWith("left") ? SurfaceWater.Left : SurfaceWater.Right;
            _glassWalls[wall].Add(r);
            _shownFog[wall] = -1f;
        }

        /// <summary>Passes each wall's condensation to its glass (only when it changes visibly).</summary>
        private void UpdateGlassFog(World world)
        {
            if (_fogBlock == null) _fogBlock = new MaterialPropertyBlock();
            for (int wall = 0; wall < 4; wall++)
            {
                float fog = Mathf.Round(world.Environment.GlassFog[wall] * 100f) / 100f;
                if (Mathf.Approximately(fog, _shownFog[wall])) continue;
                _shownFog[wall] = fog;
                _fogBlock.SetFloat(FogId, fog);
                var list = _glassWalls[wall];
                for (int k = list.Count - 1; k >= 0; k--)
                {
                    if (list[k] == null) { list.RemoveAt(k); continue; }
                    list[k].SetPropertyBlock(_fogBlock);
                }
            }
        }

        private void Glass(string name, Vector3 at, Vector3 outward, float halfWidth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_tank, false);
            var side = Vector3.Cross(Vector3.up, outward); // along the wall
            var mesh = new Mesh { name = name };
            mesh.vertices = new[]
            {
                at - side * halfWidth, at - side * halfWidth + Vector3.up * _height,
                at + side * halfWidth + Vector3.up * _height, at + side * halfWidth,
            };
            mesh.normals = new[] { outward, outward, outward, outward };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            // The pane's size, for the glass shader's thick green edges (see Glass.shader).
            var size = new Vector2(halfWidth * 2f, _height);
            mesh.uv2 = new[] { size, size, size, size };
            bool flip = Vector3.Dot(Vector3.Cross(Vector3.up, side), outward) < 0f;
            mesh.triangles = flip ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _glass;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            RegisterGlass(name, r);
        }

        /// <summary>Where the curved front glass is at point <paramref name="i"/> along the front (see <see cref="BowShapes"/>).</summary>
        private static Vector3 BowPoint(int i, float gx, float gz, float depth, out Vector3 outward)
        {
            float x = BowShapes.PointX(i, gx);
            BowShapes.Outward(x, gx, depth, out float nx, out float nz);
            outward = new Vector3(nx, 0f, nz);
            return new Vector3(x, 0f, -gz - BowShapes.Offset(x, gx, depth));
        }

        /// <summary>A bowfront's front glass: a strip of straight panes following the curve, facing out.</summary>
        private void CurvedGlass(float gx, float gz, float depth)
        {
            const string name = "Glass front";
            var along = new Vector3[BowShapes.Segments + 1];
            var facing = new Vector3[along.Length];
            for (int i = 0; i < along.Length; i++) along[i] = BowPoint(i, gx, gz, depth, out facing[i]);
            GlassStrip(name, along, facing, false);
        }

        /// <summary>Where the round glass is at an angle (0 at the back, a quarter turn to the right).</summary>
        private static Vector3 RoundPoint(float angle, float radius, out Vector3 outward)
        {
            outward = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            return outward * radius;
        }

        /// <summary>A round tank's glass: one curved pane all the way round, drawn as four quarters so each mists up on its own.</summary>
        private void RoundGlass(float radius)
        {
            const int each = RoundShapes.Segments / 4;
            string[] names = { "Glass back", "Glass right", "Glass front", "Glass left" };
            for (int quarter = 0; quarter < 4; quarter++)
            {
                var along = new Vector3[each + 1];
                var facing = new Vector3[each + 1];
                for (int i = 0; i <= each; i++)
                {
                    // From left to right as seen from outside, like the other panes.
                    float angle = (quarter * 90f + 45f - 90f * i / each) * Mathf.Deg2Rad;
                    along[i] = RoundPoint(angle, radius, out facing[i]);
                }
                GlassStrip(names[quarter], along, facing, true);
            }
        }

        /// <summary>
        /// A pane that follows a line of points, given from left to right as seen from outside.
        /// <paramref name="seamless"/> leaves out the green cut edges at its two ends.
        /// </summary>
        private void GlassStrip(string name, Vector3[] along, Vector3[] facing, bool seamless)
        {
            int n = along.Length;
            var verts = new Vector3[n * 2];
            var normals = new Vector3[verts.Length];
            var uv = new Vector2[verts.Length];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = along[i], outward = facing[i];
                verts[i * 2] = p;
                verts[i * 2 + 1] = p + Vector3.up * _height;
                normals[i * 2] = normals[i * 2 + 1] = outward;
                float u = seamless ? 0.5f : i / (float)(n - 1);
                uv[i * 2] = new Vector2(u, 0f);
                uv[i * 2 + 1] = new Vector2(u, 1f);
            }
            var tris = new int[(n - 1) * 6];
            for (int i = 0, t = 0; i < n - 1; i++)
            {
                int v = i * 2;
                // Seen from the front, x runs left to right: bottom left, top left, top right, bottom right.
                tris[t++] = v; tris[t++] = v + 1; tris[t++] = v + 3;
                tris[t++] = v; tris[t++] = v + 3; tris[t++] = v + 2;
            }
            float across = 0f;
            for (int i = 1; i < n; i++) across += Vector3.Distance(verts[i * 2], verts[(i - 1) * 2]);
            var size = new Vector2(across, _height);
            var uv2 = new Vector2[verts.Length];
            for (int i = 0; i < uv2.Length; i++) uv2[i] = size;
            var mesh = new Mesh { name = name, vertices = verts, normals = normals, uv = uv, uv2 = uv2, triangles = tris };
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(_tank, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _glass;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            RegisterGlass(name, r);
        }

        /// <summary>A frame rail from height y0 to y1 that follows the bowfront's curve, <paramref name="thick"/> across.</summary>
        private void CurvedRail(string name, float y0, float y1, float gx, float gz, float depth, float thick)
        {
            var along = new Vector3[BowShapes.Segments + 1];
            var facing = new Vector3[along.Length];
            for (int i = 0; i < along.Length; i++) along[i] = BowPoint(i, gx, gz, depth, out facing[i]);
            // Reach a little past the corner posts at the ends, like the straight rails do.
            along[0].x -= thick * 0.5f;
            along[along.Length - 1].x += thick * 0.5f;
            RailStrip(name, y0, y1, along, facing, thick);
        }

        /// <summary>A round tank's frame ring from height y0 to y1.</summary>
        private void RoundRail(float y0, float y1, float radius, float thick)
        {
            var along = new Vector3[RoundShapes.Segments + 1];
            var facing = new Vector3[along.Length];
            for (int i = 0; i < along.Length; i++) along[i] = RoundPoint(-2f * Mathf.PI * i / RoundShapes.Segments, radius, out facing[i]);
            RailStrip("Frame", y0, y1, along, facing, thick);
        }

        /// <summary>A rail that follows a line of points, given from left to right as seen from outside.</summary>
        private void RailStrip(string name, float y0, float y1, Vector3[] along, Vector3[] facing, float thick)
        {
            int n = along.Length;
            // Four faces (outside, inside, top, bottom), each its own strip so the edges stay sharp.
            var verts = new Vector3[n * 8];
            var tris = new int[(n - 1) * 24];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = along[i], outward = facing[i];
                var o = p + outward * (thick * 0.5f);
                var inn = p - outward * (thick * 0.5f);
                Vector3 oB = o + Vector3.up * y0, oT = o + Vector3.up * y1, iB = inn + Vector3.up * y0, iT = inn + Vector3.up * y1;
                int v = i * 8;
                verts[v] = oB; verts[v + 1] = oT;         // outside
                verts[v + 2] = iT; verts[v + 3] = iB;     // inside
                verts[v + 4] = oT; verts[v + 5] = iT;     // top
                verts[v + 6] = iB; verts[v + 7] = oB;     // bottom
            }
            int t = 0;
            for (int i = 0; i < n - 1; i++)
            {
                for (int f = 0; f < 4; f++)
                {
                    int a = i * 8 + f * 2, b = a + 8;
                    // a, a+1 run up (or across) one face at this point; b, b+1 are the same at the next point.
                    tris[t++] = a; tris[t++] = a + 1; tris[t++] = b + 1;
                    tris[t++] = a; tris[t++] = b + 1; tris[t++] = b;
                }
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(_tank, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _frame;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        private void Box(string name, Material material, Vector3 centre, Vector3 size, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _tank, false);
            go.transform.localPosition = centre;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = _cube;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        private void OnDestroy()
        {
            if (_room != null) Destroy(_room);
            if (_tableMesh != null) Destroy(_tableMesh);
            if (_tableMaterial != null) Destroy(_tableMaterial);
            if (Effects != null && Effects.sharedProfile != null) Destroy(Effects.sharedProfile);
        }
    }
}
