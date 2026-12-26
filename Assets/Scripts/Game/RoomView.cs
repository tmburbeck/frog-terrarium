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
    ///   so you can always look in. The wall can be split into up to four sections side by side, each
    ///   with its own theme and height (buildable backdrop part 1); each section is its own panel.
    /// Reads the simulation; never changes it.
    /// </summary>
    public sealed class RoomView : MonoBehaviour
    {
        public SimulationRunner runner;
        public Material backdrop;

        /// <summary>The room being drawn now, or null for the plain gradient (for tests).</summary>
        public RoomKind? Kind { get; private set; }
        public RoomLook Look { get; private set; }
        /// <summary>The wall panel behind the tank (its first section; null when switched off).</summary>
        public MeshRenderer BackWall => SectionCount > 0 ? _sections[0].renderer : null;
        /// <summary>How many back wall panels are showing (0 when switched off, else 1 to 4 sections).</summary>
        public int SectionCount { get; private set; }
        /// <summary>A back wall section's panel (0 is the left-most), for tests.</summary>
        public MeshRenderer Section(int i) => i >= 0 && i < SectionCount ? _sections[i].renderer : null;
        public float BackWallFade { get; private set; } = 1f;

        private struct WallSection
        {
            public MeshRenderer renderer;
            public MeshFilter filter;
            public Material material;
        }
        private readonly WallSection[] _sections = new WallSection[TankLooks.MaxWallSections];
        /// <summary>The side wall panels: 0 left, 1 right.</summary>
        private readonly WallSection[] _sides = new WallSection[2];
        /// <summary>A side wall's panel (false the left, true the right), or null when it has none, for tests.</summary>
        public MeshRenderer SideWall(bool right) => _sides[right ? 1 : 0].renderer != null && _sides[right ? 1 : 0].renderer.gameObject.activeSelf ? _sides[right ? 1 : 0].renderer : null;
        /// <summary>How see-through each side wall is now (1 solid, 0 gone): 0 left, 1 right.</summary>
        public float SideWallFade(bool right) => _sideFade[right ? 1 : 0];
        private readonly float[] _sideFade = { 1f, 1f };
        private Material _natureMaterial;
        private int _builtKey = int.MinValue;
        private int _builtSculpt = -1;
        private WallSculpt _builtSculptGrid;
        private float _lastWallBuild = float.NegativeInfinity;
        /// <summary>While the wall brush is working, the wall is rebuilt at most this often (seconds), to keep the frame rate up.</summary>
        private const float SculptRebuildEvery = 0.12f;
        /// <summary>How many times the back wall has been rebuilt (for tests).</summary>
        public int WallBuilds { get; private set; }
        private float _nextLook;
        /// <summary>The back wall pictures in use, by kind.</summary>
        private readonly Texture2D[] _pictures = new Texture2D[BackWallShapes.KindCount];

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
        /// <summary>
        /// The nature shader only contains its fade-out for materials with this keyword: having it in
        /// there stops the graphics chip from skipping hidden surfaces early, so only the walls and the
        /// furniture ask for it. It stays on for them (a switch mid-game could cause a hitch).
        /// </summary>
        public const string FadesKeyword = "_FROG_FADES";
        private static Material CanFade(Material m) { m.EnableKeyword(FadesKeyword); return m; }

        /// <summary>True while the speed test measures the game with a plain backdrop instead of the painted room.</summary>
        public static bool Plain;
        private bool _drawnPlain;

        private static readonly int PictureId = Shader.PropertyToID("_Picture");

        private void Awake()
        {
            var nature = GameMaterials.Load("Nature");
            if (nature != null && nature.shader != null && nature.shader.isSupported) _natureMaterial = nature;
            for (int i = 0; i < _sections.Length; i++)
            {
                // One panel per section, each with its own material for its colour.
                var go = new GameObject(i == 0 ? "Back Wall" : "Back Wall " + (i + 1));
                go.transform.SetParent(transform, false);
                var section = new WallSection
                {
                    filter = go.AddComponent<MeshFilter>(),
                    renderer = go.AddComponent<MeshRenderer>(),
                    material = _natureMaterial != null ? CanFade(new Material(_natureMaterial) { name = "Back wall " + (i + 1) }) : null,
                };
                section.renderer.sharedMaterial = section.material;
                section.renderer.shadowCastingMode = ShadowCastingMode.On;
                go.SetActive(false);
                _sections[i] = section;
            }
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(i == 0 ? "Side Wall Left" : "Side Wall Right");
                go.transform.SetParent(transform, false);
                var side = new WallSection
                {
                    filter = go.AddComponent<MeshFilter>(),
                    renderer = go.AddComponent<MeshRenderer>(),
                    material = _natureMaterial != null ? CanFade(new Material(_natureMaterial) { name = go.name }) : null,
                };
                side.renderer.sharedMaterial = side.material;
                side.renderer.shadowCastingMode = ShadowCastingMode.On;
                go.SetActive(false);
                _sides[i] = side;
            }

            var leaves = GameMaterials.Load("Leaves");
            if (leaves != null && leaves.shader != null && leaves.shader.isSupported)
            {
                _propMaterial = CanFade(new Material(leaves) { name = "Room furniture" });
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
            if (Time.unscaledTime >= _nextLook || Plain != _drawnPlain || Kind != RoomLooks.KindFor(world.Room, world.Economy.Enabled))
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
            _drawnPlain = Plain;
            if (backdrop == null) return;
            backdrop.SetFloat("_RoomOn", Kind.HasValue && !Plain ? 1f : 0f);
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
            int want = world.BackWallHidden || _natureMaterial == null ? 0 : TankLooks.SectionCount(world);
            int key = want == 0 ? 0 : WallKey(world, want);
            bool reshaped = want > 0 && world.WallSculpt.Version != _builtSculpt && Time.unscaledTime - _lastWallBuild >= SculptRebuildEvery;
            if (key != _builtKey || reshaped || (want > 0 && world.WallSculpt != _builtSculptGrid)) BuildBackWall(world, want, key);
            if (SectionCount == 0) return;

            var cam = Camera.main;
            // A side wall fades as you swing round past its side glass, like the back wall from behind.
            float sideGlass = world.HalfSizeX + TankVisuals.GlassGap;
            for (int i = 0; i < 2; i++)
            {
                var side = _sides[i];
                if (!side.renderer.gameObject.activeSelf) continue;
                float camX = cam != null ? cam.transform.position.x : 0f;
                float fade = RoomLooks.BackWallFade(i == 0 ? -camX : camX, sideGlass);
                _sideFade[i] = fade;
                side.renderer.enabled = fade > 0.001f;
                side.material.SetFloat(FadeId, fade);
                side.renderer.shadowCastingMode = fade > 0.999f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            float backGlass = world.HalfSizeZ + TankVisuals.GlassGap;
            BackWallFade = cam != null ? RoomLooks.BackWallFade(cam.transform.position.z, world.Round ? backGlass * 0.6f : backGlass) : 1f; // (a round wall reaches further forward)
            for (int i = 0; i < SectionCount; i++)
            {
                var section = _sections[i];
                section.renderer.enabled = BackWallFade > 0.001f;
                section.material.SetFloat(FadeId, BackWallFade);
                // A half-faded wall casts no shadow (a dotted shadow would look odd).
                section.renderer.shadowCastingMode = BackWallFade > 0.999f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        /// <summary>A fingerprint of everything the wall's shape depends on, so it is only rebuilt when one of them changes (no garbage each frame).</summary>
        private static int WallKey(World world, int count)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + world.HalfSizeX.GetHashCode();
                h = h * 31 + world.HalfSizeZ.GetHashCode();
                h = h * 31 + world.Style;
                h = h * 31 + world.Glass * 2 + (world.Round ? 1 : 0);
                h = h * 31 + (world.BackWallDeep ? 1 : 0) + (world.BackWallLiving ? 2 : 0);
                h = h * 31 + count;
                h = h * 31 + world.SideWalls;
                for (int i = 0; i < count; i++) h = (h * 31 + TankLooks.BackWallKind(world, i)) * 131 + world.SectionHeights[i];
                return h;
            }
        }

        private void BuildBackWall(World world, int count, int key)
        {
            _builtKey = key;
            _builtSculpt = world.WallSculpt.Version;
            _builtSculptGrid = world.WallSculpt;
            _lastWallBuild = Time.unscaledTime;
            WallBuilds++;
            SectionCount = count;
            var sculpt = world.WallSculpt.IsFlat ? null : world.WallSculpt;
            int style = world.Style < TankLooks.Styles.Length ? world.Style : 0;
            float gx = world.HalfSizeX + TankVisuals.GlassGap, gz = world.HalfSizeZ + TankVisuals.GlassGap;
            float fullHeight = TankLooks.GlassHeight(world) - TankVisuals.TopRail;
            // The wall brush's shaping is stretched over a round tank's longer wall and over taller glass.
            float wallHalf = world.Round ? RoundShapes.WallHalf(gx) : gx;
            float brushX = world.Round ? world.HalfSizeX / wallHalf : 1f, brushY = WallSculpt.Height / TankLooks.GlassHeight(world);
            for (int i = 0; i < _sections.Length; i++)
            {
                var section = _sections[i];
                if (section.filter.sharedMesh != null) { Destroy(section.filter.sharedMesh); section.filter.sharedMesh = null; }
                bool on = i < count;
                if (section.renderer.gameObject.activeSelf != on) section.renderer.gameObject.SetActive(on);
                if (!on) continue;
                int kind = TankLooks.BackWallKind(world, i);
                float height = fullHeight * world.SectionHeights[i] / 100f;
                TankLooks.SectionSpan(count, i, wallHalf * 2f, out float middle, out float width);
                // A one-piece wall keeps its usual layout; sections each get their own, so the same theme never repeats.
                float offset = middle; // the shaping is kept in whole-wall space; the panel's x is from its own middle
                var data = BackWallShapes.Build(kind, style, width, height, world.BackWallDeep, world.BackWallLiving, count > 1 ? i + 1 : 0,
                    sculpt == null ? (System.Func<float, float, float>)null : (x, y) => sculpt.At((x + offset) * brushX, y * brushY), world.Round);
                if (world.Round) RoundShapes.Bend(data, middle, gx + 0.02f);
                section.filter.sharedMesh = PartView.ToNatureMesh(data, "Back wall " + BackWallShapes.Name(kind));
                section.renderer.transform.localPosition = world.Round ? Vector3.zero : new Vector3(middle, 0f, gz + 0.02f);
                var c = BackWallShapes.BaseColour(kind, style);
                section.material.SetColor(GameMaterials.ColourProperty, new Color(c.X, c.Y, c.Z));
                section.material.SetTexture(PictureId, Picture(kind));
            }

            // The side walls: a panel behind each chosen side glass, as deep as the tank, matching the
            // back wall section next to it. Their front faces into the tank, like the back wall's.
            for (int i = 0; i < 2; i++)
            {
                var side = _sides[i];
                if (side.filter.sharedMesh != null) { Destroy(side.filter.sharedMesh); side.filter.sharedMesh = null; }
                bool right = i == 1;
                bool on = count > 0 && !world.Round && (world.SideWalls & (right ? TankLooks.SideWallRight : TankLooks.SideWallLeft)) != 0;
                if (side.renderer.gameObject.activeSelf != on) side.renderer.gameObject.SetActive(on);
                _sideFade[i] = on ? _sideFade[i] : 1f;
                if (!on) continue;
                int section = TankLooks.SideWallSection(world, right);
                int kind = TankLooks.BackWallKind(world, section);
                float height = fullHeight * world.SectionHeights[section] / 100f;
                var data = BackWallShapes.Build(kind, style, gz * 2f, height, world.BackWallDeep, world.BackWallLiving, right ? 7 : 8);
                side.filter.sharedMesh = PartView.ToNatureMesh(data, "Side wall " + BackWallShapes.Name(kind));
                side.renderer.transform.localPosition = new Vector3(right ? gx + 0.02f : -gx - 0.02f, 0f, 0f);
                side.renderer.transform.localRotation = Quaternion.Euler(0f, right ? 90f : -90f, 0f);
                var c = BackWallShapes.BaseColour(kind, style);
                side.material.SetColor(GameMaterials.ColourProperty, new Color(c.X, c.Y, c.Z));
                side.material.SetTexture(PictureId, Picture(kind));
            }
            DropUnusedPictures(world, count);
        }

        /// <summary>The picture for a kind of back wall (null for the others). Loaded the first time a wall needs it: they are big.</summary>
        private Texture2D Picture(int kind)
        {
            string file = BackWallPictures.Resource(kind);
            if (file == null) return null;
            if (_pictures[kind] == null)
            {
                _pictures[kind] = Resources.Load<Texture2D>(file);
                if (_pictures[kind] == null) Debug.LogError($"Frog Terrarium: back wall picture Resources/{file} is missing.");
            }
            return _pictures[kind];
        }

        /// <summary>Lets go of the pictures no wall shows any more (all of them when <paramref name="count"/> is 0).</summary>
        private void DropUnusedPictures(World world, int count)
        {
            for (int kind = 0; kind < _pictures.Length; kind++)
            {
                if (_pictures[kind] == null) continue;
                bool used = false; // (a side wall always matches one of the sections)
                for (int i = 0; i < count; i++) used |= TankLooks.BackWallKind(world, i) == kind;
                if (used) continue;
                foreach (var part in _sections) if (part.material != null && part.material.GetTexture(PictureId) == _pictures[kind]) part.material.SetTexture(PictureId, null);
                foreach (var part in _sides) if (part.material != null && part.material.GetTexture(PictureId) == _pictures[kind]) part.material.SetTexture(PictureId, null);
                Resources.UnloadAsset(_pictures[kind]);
                _pictures[kind] = null;
            }
        }

        private void OnDestroy()
        {
            foreach (var section in _sides)
            {
                if (section.filter != null && section.filter.sharedMesh != null) Destroy(section.filter.sharedMesh);
                if (section.material != null) Destroy(section.material);
            }
            foreach (var section in _sections)
            {
                if (section.filter != null && section.filter.sharedMesh != null) Destroy(section.filter.sharedMesh);
                if (section.material != null) Destroy(section.material);
            }
            ClearFurniture();
            if (_propMaterial != null) Destroy(_propMaterial);
        }
    }
}
