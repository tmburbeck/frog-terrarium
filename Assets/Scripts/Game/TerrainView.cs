using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>What the ground colours show.</summary>
    public enum TerrainViewMode
    {
        /// <summary>Painted ground layers (soil, moss, sand, rock), darker when wet.</summary>
        Normal,
        /// <summary>Blue (cold) to red (hot).</summary>
        Temperature,
        /// <summary>Tan (dry) to blue (humid).</summary>
        Humidity,
    }

    /// <summary>
    /// Draws the simulation's terrain as one mesh per chunk, plus the soil sides of the tank and
    /// the water surface. Only chunks whose version changed are rebuilt, so sculpting stays fast.
    /// Reads the simulation; never changes it.
    /// </summary>
    public sealed class TerrainView : MonoBehaviour
    {
        public SimulationRunner runner;
        public TerrainViewMode mode = TerrainViewMode.Normal;

        /// <summary>How often the temperature and humidity colours refresh, in seconds.</summary>
        public float fieldRefreshInterval = 0.5f;
        /// <summary>At most this many chunks are redrawn per check because they got wetter, dirtier or moldier.</summary>
        public const int MaxLookRedraws = 2;

        public static readonly Color SoilColour = new Color(0.33f, 0.24f, 0.16f);
        public static readonly Color MossColour = new Color(0.25f, 0.40f, 0.14f);
        public static readonly Color SandColour = new Color(0.74f, 0.66f, 0.48f);
        public static readonly Color RockColour = new Color(0.46f, 0.45f, 0.43f);

        private World _world;
        private TerrainGrid _builtTerrain;
        private int _drawnStyle = -1;
        // How dirty the ground looked when last drawn, in steps of 10 (see World.Dirt).
        private int _drawnDirt = -1;
        private static readonly Color Grime = new Color(0.27f, 0.24f, 0.13f);
        private static readonly Color WasteBrown = new Color(0.22f, 0.17f, 0.09f), MoldWhite = new Color(0.86f, 0.87f, 0.82f);
        // The ground colours of the tank's style set (see TankLooks.Styles).
        private Color _soil = SoilColour, _moss = MossColour, _sand = SandColour, _rock = RockColour;
        private Material _terrainMaterial, _waterMaterial;
        private MeshFilter[] _chunkFilters;
        private int[] _drawnVersion;
        // Phase 8 part 2: how wet each chunk's ground was when drawn (a rough sum), so chunks are
        // redrawn only when misting wets them or they dry out.
        private int[] _drawnWet, _wetNow;
        private float _wetTimer;
        private TerrainViewMode _drawnMode;
        private float _fieldTimer;
        private MeshFilter _sides;
        private int _sidesVersion = -1;
        private MeshFilter _bowSand;
        private int _bowVersion = -1, _drawnBow = -1;
        private TerrainViewMode _bowMode;
        private Transform _water;

        private int[] _drawnLook;
        private Vector3[] _verts;
        private Vector3[] _normals;
        private Color[] _colours;
        // For the ground shader: how much moss, sand and gravel each corner has (x, y, z; the rest is
        // soil) and what is drawn (w: 0 ground, 1 a temperature or humidity map, 2 the tank's side).
        private Vector4[] _layers;

        public int ChunkCount => _chunkFilters != null ? _chunkFilters.Length : 0;

        private void Start()
        {
            _terrainMaterial = GameMaterials.Load("Terrain");
            _waterMaterial = GameMaterials.Load("Water");
            BuildForWorld();
        }

        private void LateUpdate()
        {
            if (runner == null || runner.Sim == null) return;
            // A new tank, a loaded save or a bigger tank: start again.
            if (runner.Sim.World != _world || runner.Sim.World.Terrain != _builtTerrain) BuildForWorld();

            var t = _world.Terrain;
            bool modeChanged = mode != _drawnMode;
            if (_world.Style != _drawnStyle || DirtStep(_world) != _drawnDirt)
            {
                ApplyStyle();
                modeChanged = true; // redraw every chunk in the new colours
                _sidesVersion = -1;
            }
            bool refreshFields = false;
            if (mode != TerrainViewMode.Normal)
            {
                _fieldTimer -= Time.unscaledDeltaTime;
                if (_fieldTimer <= 0f) { _fieldTimer = fieldRefreshInterval; refreshFields = true; }
            }
            bool checkWet = false;
            if (mode == TerrainViewMode.Normal)
            {
                _wetTimer -= Time.unscaledDeltaTime;
                if (_wetTimer <= 0f) { _wetTimer = fieldRefreshInterval; checkWet = true; WetSignatures(_wetNow); }
            }
            // Wetness, waste and mold change slowly, so only a couple of chunks are redrawn for them at
            // each check (the rest wait for the next one): rebuilding many ground meshes in one frame
            // shows as a stutter on slower laptops.
            int lookRedraws = 0;
            for (int c = 0; c < _chunkFilters.Length; c++)
            {
                // Phase 8 part 8: frog dents and packed paths (see Substrate) are a look change too.
                bool wetChanged = checkWet && (_wetNow[c] != _drawnWet[c] || _drawnLook[c] != t.LookVersion[c]) && lookRedraws < MaxLookRedraws;
                if (wetChanged && !(modeChanged || refreshFields || _drawnVersion[c] != t.ChunkVersion[c])) lookRedraws++;
                if (modeChanged || refreshFields || wetChanged || _drawnVersion[c] != t.ChunkVersion[c])
                {
                    BuildChunk(c);
                    _drawnVersion[c] = t.ChunkVersion[c];
                    if (checkWet) _drawnWet[c] = _wetNow[c];
                    _drawnLook[c] = t.LookVersion[c];
                }
            }
            _drawnMode = mode;
            if (_sidesVersion != t.Version) { BuildSides(); _sidesVersion = t.Version; _bowVersion = -1; }
            if (_bowVersion != t.Version || _drawnBow != _world.Bowfront || (_drawnMode != _bowMode && _world.Bowfront != 0)) BuildBowSand();
            _water.position = new Vector3(0f, t.WaterLevel, 0f);
        }

        /// <summary>A rough measure of the surface water on each chunk (in eighths of a puddle per cell).</summary>
        private void WetSignatures(int[] into)
        {
            System.Array.Clear(into, 0, into.Length);
            var t = _world.Terrain;
            var env = _world.Environment;
            float chunk = TerrainGrid.ChunkCells * t.CellSize;
            for (int cz = 0; cz < env.CellsZ; cz++)
            {
                int kz = Mathf.Clamp((int)((env.CellCentreZ(cz) + t.HalfSizeZ) / chunk), 0, t.ChunksZ - 1);
                for (int cx = 0; cx < env.CellsX; cx++)
                {
                    int i = cz * env.CellsX + cx;
                    float w = env.Wet[i];
                    // Phase 8 part 4: waste and mold change how the ground looks too (see SoilLife).
                    int soil = Mathf.RoundToInt(Mathf.Clamp01(env.Waste[i] * 2f) * 2f) + 3 * Mathf.RoundToInt(env.Mold[i] * 2f);
                    if (w <= 0f && soil == 0) continue;
                    int kx = Mathf.Clamp((int)((env.CellCentreX(cx) + t.HalfSizeX) / chunk), 0, t.ChunksX - 1);
                    into[kz * t.ChunksX + kx] += Mathf.RoundToInt(w * 8f) + 1000 * soil;
                }
            }
        }

        /// <summary>Throws away all meshes and makes new ones (new tank or a loaded save).</summary>
        private void BuildForWorld()
        {
            if (runner == null || runner.Sim == null) return;
            _world = runner.Sim.World;
            _builtTerrain = _world.Terrain;
            ApplyStyle();
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);

            var t = _world.Terrain;
            _chunkFilters = new MeshFilter[t.ChunksX * t.ChunksZ];
            _drawnVersion = new int[_chunkFilters.Length];
            _drawnWet = new int[_chunkFilters.Length];
            _drawnLook = new int[_chunkFilters.Length];
            _wetNow = new int[_chunkFilters.Length];
            int maxVerts = (TerrainGrid.ChunkCells + 1) * (TerrainGrid.ChunkCells + 1);
            _verts = new Vector3[maxVerts];
            _normals = new Vector3[maxVerts];
            _colours = new Color[maxVerts];
            _layers = new Vector4[maxVerts];
            for (int c = 0; c < _chunkFilters.Length; c++)
            {
                _chunkFilters[c] = MakeChild("Chunk " + c, _terrainMaterial, true);
                BuildChunk(c);
                _drawnVersion[c] = t.ChunkVersion[c];
            }
            _drawnMode = mode;

            _sides = MakeChild("Tank Sides", _terrainMaterial, false);
            BuildSides();
            _sidesVersion = t.Version;
            _bowSand = MakeChild("Bowfront Sand", _terrainMaterial, true);
            _drawnBow = -1;
            BuildBowSand();

            var waterFilter = MakeChild("Water", _waterMaterial, false);
            waterFilter.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            waterFilter.sharedMesh = t.Round ? MakeDisc(t.HalfSizeX) : MakeQuad(t.HalfSizeX, t.HalfSizeZ);
            _water = waterFilter.transform;
            _water.position = new Vector3(0f, t.WaterLevel, 0f);
        }

        private static int DirtStep(World w) => Mathf.Clamp((int)(w.Dirt / 10f), 0, 10);

        /// <summary>Takes the ground and backdrop colours from the tank's style set.</summary>
        private void ApplyStyle()
        {
            int style = _world.Style < TankLooks.Styles.Length ? _world.Style : 0;
            var s = TankLooks.Styles[style];
            Color C(int k) => new Color(s.Ground[k] / 255f, s.Ground[k + 1] / 255f, s.Ground[k + 2] / 255f);
            _soil = C(0); _moss = C(3); _sand = C(6); _rock = C(9);
            // A dirty tank looks grubby: the ground fades toward a muddy brown, up to 40% when filthy.
            _drawnDirt = DirtStep(_world);
            // Most of the mess is drawn where it lies now (waste and mold per cell); a light overall grime stays.
            float grime = 0.02f * _drawnDirt;
            _soil = Color.Lerp(_soil, Grime, grime); _moss = Color.Lerp(_moss, Grime, grime);
            _sand = Color.Lerp(_sand, Grime, grime); _rock = Color.Lerp(_rock, Grime, grime);
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = new Color(s.BackR / 255f, s.BackG / 255f, s.BackB / 255f);
            _drawnStyle = _world.Style;
        }

        private MeshFilter MakeChild(string name, Material material, bool receiveShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.receiveShadows = receiveShadows;
            filter.sharedMesh = new Mesh { name = name };
            filter.sharedMesh.MarkDynamic();
            return filter;
        }

        private void BuildChunk(int c)
        {
            var t = _world.Terrain;
            int cx = c % t.ChunksX, cz = c / t.ChunksX;
            int px0 = cx * TerrainGrid.ChunkCells, pz0 = cz * TerrainGrid.ChunkCells;
            int w = Mathf.Min(TerrainGrid.ChunkCells, t.CellsX - px0) + 1;
            int h = Mathf.Min(TerrainGrid.ChunkCells, t.CellsZ - pz0) + 1;
            int n = w * h;

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int px = px0 + x, pz = pz0 + z;
                    int v = z * w + x;
                    float height = t.Height[t.Index(px, pz)];
                    float vx = t.PointX(px), vz = t.PointZ(pz);
                    if (t.Round && !t.Contains(vx, vz))
                    {
                        // Just outside a round tank: pulled in to the glass, so the ground ends in a smooth circle.
                        t.KeepInside(ref vx, ref vz);
                        height = t.HeightAt(vx, vz);
                    }
                    _verts[v] = new Vector3(vx, height, vz);
                    _normals[v] = NormalAt(t, px, pz);
                    _colours[v] = ColourAt(t, px, pz, height);
                    _layers[v] = LayersAt(t, px, pz);
                }
            }

            var mesh = _chunkFilters[c].sharedMesh;
            if (mesh.vertexCount != n)
            {
                mesh.Clear();
                mesh.SetVertices(_verts, 0, n);
                mesh.SetNormals(_normals, 0, n);
                mesh.SetColors(_colours, 0, n);
                mesh.SetUVs(0, _layers, 0, n);
                mesh.SetTriangles(t.Round ? RoundTriangles(t, px0, pz0, w, h) : GridTriangles(w, h), 0);
            }
            else
            {
                mesh.SetVertices(_verts, 0, n);
                mesh.SetNormals(_normals, 0, n);
                mesh.SetColors(_colours, 0, n);
                mesh.SetUVs(0, _layers, 0, n);
            }
            mesh.RecalculateBounds();
        }

        private static Vector3 NormalAt(TerrainGrid t, int px, int pz)
        {
            float l = t.Height[t.Index(Mathf.Max(px - 1, 0), pz)];
            float r = t.Height[t.Index(Mathf.Min(px + 1, t.CellsX), pz)];
            float d = t.Height[t.Index(px, Mathf.Max(pz - 1, 0))];
            float u = t.Height[t.Index(px, Mathf.Min(pz + 1, t.CellsZ))];
            return new Vector3(l - r, 2f * t.CellSize, d - u).normalized;
        }

        private Color ColourAt(TerrainGrid t, int px, int pz, float height)
        {
            float x = t.PointX(px), z = t.PointZ(pz);
            switch (mode)
            {
                case TerrainViewMode.Temperature:
                case TerrainViewMode.Humidity:
                {
                    // The climate down on the ground, with the cool damp pockets under plants and the
                    // warmth round a heater (see MicroClimate).
                    MicroClimate.At(_world, MicroClimate.ZoneAt(_world, false, x, z), x, z, out float temp, out float damp);
                    return mode == TerrainViewMode.Temperature ? TemperatureColour(temp) : HumidityColour(damp);
                }
            }

            Color c;
            switch (t.Layer[t.Index(px, pz)])
            {
                case GroundLayer.Moss: c = _moss; break;
                case GroundLayer.Sand: c = _sand; break;
                case GroundLayer.Rock: c = _rock; break;
                default: c = _soil; break;
            }
            // Ground near or under the water line looks wet: darker and shinier.
            float wet = Mathf.Clamp01(1f - (height - t.WaterLevel) / 0.25f);
            // Ground left wet by misting, and puddles, look wet too (Phase 8 part 2, see SurfaceWater).
            float surface = SurfaceWater.WetAt(_world, x, z);
            if (surface > 0.01f) wet = Mathf.Max(wet, Mathf.Clamp01(surface * 1.6f) * 0.9f);
            // Droppings darken the ground and mold lays a pale fuzz over it (Phase 8 part 4, see SoilLife).
            var env = _world.Environment;
            int cell = env.CellIndex(x, z);
            float waste = Mathf.Clamp01(env.Waste[cell] * 2f);
            if (waste > 0.01f) c = Color.Lerp(c, WasteBrown, 0.45f * waste);
            float mold = env.Mold[cell];
            if (mold > 0.01f) c = Color.Lerp(c, MoldWhite, 0.6f * mold);
            // Fresh prints and burrows show darker, turned earth; hard-packed paths a little darker and flatter.
            int p = t.Index(px, pz);
            if (t.Dent[p] > 0) c = Color.Lerp(c, c * 0.72f, Mathf.Clamp01(t.Dent[p] / 14f));
            if (t.Firm[p] > 32) c = Color.Lerp(c, c * 0.88f, t.Firm[p] / 255f);
            c = Color.Lerp(c, c * 0.55f, wet);
            c.a = wet;
            return c;
        }

        /// <summary>Which ground layer a corner is, for the ground shader (see <see cref="_layers"/>).</summary>
        private Vector4 LayersAt(TerrainGrid t, int px, int pz)
        {
            if (mode != TerrainViewMode.Normal) return new Vector4(0f, 0f, 0f, 1f);
            switch (t.Layer[t.Index(px, pz)])
            {
                case GroundLayer.Moss: return new Vector4(1f, 0f, 0f, 0f);
                case GroundLayer.Sand: return new Vector4(0f, 1f, 0f, 0f);
                case GroundLayer.Rock: return new Vector4(0f, 0f, 1f, 0f);
                default: return Vector4.zero;
            }
        }

        /// <summary>15 °C or colder is blue, 25 °C green, 35 °C or hotter red (with colour-blind colours: blue, pale yellow, orange).</summary>
        public static Color TemperatureColour(float celsius)
        {
            float k = Mathf.InverseLerp(15f, 35f, celsius);
            if (GameSettings.ColourBlind)
            {
                Color cb = k < 0.5f
                    ? Color.Lerp(new Color(0.1f, 0.35f, 0.85f), new Color(0.95f, 0.92f, 0.65f), k * 2f)
                    : Color.Lerp(new Color(0.95f, 0.92f, 0.65f), new Color(0.85f, 0.4f, 0.0f), k * 2f - 1f);
                cb.a = 0f;
                return cb;
            }
            Color c = k < 0.5f
                ? Color.Lerp(new Color(0.15f, 0.3f, 0.85f), new Color(0.2f, 0.75f, 0.3f), k * 2f)
                : Color.Lerp(new Color(0.2f, 0.75f, 0.3f), new Color(0.9f, 0.2f, 0.1f), k * 2f - 1f);
            c.a = 0f;
            return c;
        }

        /// <summary>20% or drier is tan, 100% deep blue.</summary>
        public static Color HumidityColour(float percent)
        {
            float k = Mathf.InverseLerp(20f, 100f, percent);
            Color c = k < 0.5f
                ? Color.Lerp(new Color(0.8f, 0.68f, 0.42f), new Color(0.3f, 0.7f, 0.65f), k * 2f)
                : Color.Lerp(new Color(0.3f, 0.7f, 0.65f), new Color(0.1f, 0.25f, 0.8f), k * 2f - 1f);
            c.a = 0f;
            return c;
        }

        /// <summary>Four walls of soil from the ground surface down to the tank bottom.</summary>
        private void BuildSides()
        {
            var t = _world.Terrain;
            int round = t.Round ? 4 * t.CellsX : 0; // straight pieces round a round tank
            int perimeter = t.Round ? round : 2 * (t.CellsX + t.CellsZ);
            var verts = new Vector3[perimeter * 4];
            var normals = new Vector3[verts.Length];
            var colours = new Color[verts.Length];
            var layers = new Vector4[verts.Length];
            var sideLayer = new Vector4(0f, 0f, 0f, 2f);
            var tris = new int[perimeter * 6];
            int q = 0;
            Color side = _soil * 0.7f;
            side.a = 0f;

            void Quad(int pxA, int pzA, int pxB, int pzB, Vector3 normal) => Face(
                new Vector3(t.PointX(pxA), t.Height[t.Index(pxA, pzA)], t.PointZ(pzA)),
                new Vector3(t.PointX(pxB), t.Height[t.Index(pxB, pzB)], t.PointZ(pzB)), normal);

            Vector3 Rim(int k)
            {
                float angle = 2f * Mathf.PI * k / round;
                float x = Mathf.Sin(angle) * t.HalfSizeX, z = Mathf.Cos(angle) * t.HalfSizeX;
                return new Vector3(x, t.HeightAt(x, z), z);
            }

            void Face(Vector3 a, Vector3 b, Vector3 normal)
            {
                int v = q * 4;
                verts[v] = new Vector3(a.x, 0f, a.z);
                verts[v + 1] = a;
                verts[v + 2] = b;
                verts[v + 3] = new Vector3(b.x, 0f, b.z);
                for (int k = 0; k < 4; k++) { normals[v + k] = normal; colours[v + k] = side; layers[v + k] = sideLayer; }
                int i = q * 6;
                // Wind the triangles so each wall faces outwards.
                bool flip = Vector3.Dot(Vector3.Cross(a - verts[v], b - verts[v]), normal) < 0f;
                tris[i] = v; tris[i + 1] = flip ? v + 2 : v + 1; tris[i + 2] = flip ? v + 1 : v + 2;
                tris[i + 3] = v; tris[i + 4] = flip ? v + 3 : v + 2; tris[i + 5] = flip ? v + 2 : v + 3;
                q++;
            }

            for (int k = 0; k < round; k++)
            {
                Vector3 a = Rim(k), b = Rim(k + 1);
                Face(a, b, new Vector3(a.x + b.x, 0f, a.z + b.z).normalized);
            }
            for (int px = 0; px < t.CellsX && !t.Round; px++)
            {
                Quad(px, 0, px + 1, 0, Vector3.back);
                Quad(px, t.CellsZ, px + 1, t.CellsZ, Vector3.forward);
            }
            for (int pz = 0; pz < t.CellsZ && !t.Round; pz++)
            {
                Quad(0, pz, 0, pz + 1, Vector3.left);
                Quad(t.CellsX, pz, t.CellsX, pz + 1, Vector3.right);
            }

            var mesh = _sides.sharedMesh;
            mesh.Clear();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.colors = colours;
            mesh.SetUVs(0, layers);
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        /// <summary>How deep the sand strip in front of a bowfront tank's ground is (for tests); 0 with a flat front.</summary>
        public float BowSandDepth { get; private set; }

        /// <summary>
        /// A bowfront tank (buildable backdrop part 5): the curved glass leaves a strip in front of the
        /// frogs' ground. It is drawn as a sand and pebble bank that starts at the ground's front edge
        /// and slopes gently down to the glass, with a soil face behind the glass below it.
        /// </summary>
        private void BuildBowSand()
        {
            var t = _world.Terrain;
            _bowVersion = t.Version;
            _drawnBow = _world.Bowfront;
            _bowMode = mode;
            var mesh = _bowSand.sharedMesh;
            mesh.Clear();
            float gx = t.HalfSizeX + TankVisuals.GlassGap;
            float depth = t.Round ? 0f : BowShapes.Depth(gx, _world.Bowfront); // (a round tank is curved all round already)
            BowSandDepth = depth;
            if (depth <= 0f) return;

            int n = t.CellsX + 1;
            const int rows = 4; // across the strip: the ground's edge, two steps of the slope, the glass
            var verts = new Vector3[n * rows + n * 2];
            var colours = new Color[verts.Length];
            var layers = new Vector4[verts.Length];
            var tris = new int[(n - 1) * (rows - 1) * 6 + (n - 1) * 6];
            float edgeZ = t.PointZ(0);
            Color sand = Color.Lerp(_sand, _rock, 0.3f);
            var sandLayer = new Vector4(0f, 0.65f, 0.35f, 0f);
            for (int px = 0; px < n; px++)
            {
                float x = t.PointX(px);
                float h = t.Height[t.Index(px, 0)];
                float off = BowShapes.Offset(x, gx, depth);
                // Slope down a little towards the glass, but stay above the frame's bottom rail.
                float low = Mathf.Max(Mathf.Min(h, 0.42f), h - 0.3f * off);
                Color edgeColour = ColourAt(t, px, 0, h);
                Vector4 edgeLayer = LayersAt(t, px, 0);
                for (int row = 0; row < rows; row++)
                {
                    float k = row / (float)(rows - 1);
                    int v = row * n + px;
                    verts[v] = new Vector3(x, Mathf.Lerp(h, low, k * k), edgeZ - off * k);
                    bool blend = mode == TerrainViewMode.Normal;
                    colours[v] = blend ? Color.Lerp(edgeColour, sand, Mathf.Min(1f, k * 2f)) : edgeColour;
                    layers[v] = blend ? Vector4.Lerp(edgeLayer, sandLayer, Mathf.Min(1f, k * 2f)) : edgeLayer;
                }
                // The soil face under the glass, from the top of the bank down to the tank bottom.
                Color side = _soil * 0.7f;
                side.a = 0f;
                int f = n * rows + px * 2;
                verts[f] = verts[(rows - 1) * n + px];
                verts[f + 1] = new Vector3(verts[f].x, 0f, verts[f].z);
                colours[f] = colours[f + 1] = side;
                layers[f] = layers[f + 1] = new Vector4(0f, 0f, 0f, 2f);
            }
            int i = 0;
            for (int row = 0; row < rows - 1; row++)
            {
                for (int px = 0; px < n - 1; px++)
                {
                    int v = row * n + px;
                    // Facing up. Rows run towards the front (-z), the other way to the ground's
                    // chunks, so the triangles turn the other way round too.
                    tris[i++] = v; tris[i++] = v + 1; tris[i++] = v + n;
                    tris[i++] = v + 1; tris[i++] = v + n + 1; tris[i++] = v + n;
                }
            }
            for (int px = 0; px < n - 1; px++)
            {
                int f = n * rows + px * 2;
                // Facing out through the front glass.
                tris[i++] = f; tris[i++] = f + 2; tris[i++] = f + 1;
                tris[i++] = f + 2; tris[i++] = f + 3; tris[i++] = f + 1;
            }
            mesh.vertices = verts;
            mesh.colors = colours;
            mesh.SetUVs(0, layers);
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static int[] GridTriangles(int w, int h)
        {
            var tris = new int[(w - 1) * (h - 1) * 6];
            int i = 0;
            for (int z = 0; z < h - 1; z++)
            {
                for (int x = 0; x < w - 1; x++)
                {
                    int v = z * w + x;
                    tris[i++] = v; tris[i++] = v + w; tris[i++] = v + 1;
                    tris[i++] = v + 1; tris[i++] = v + w; tris[i++] = v + w + 1;
                }
            }
            return tris;
        }

        /// <summary>A round tank's ground: only the triangles that reach into the circle (their outer corners are pulled in to it).</summary>
        private static int[] RoundTriangles(TerrainGrid t, int px0, int pz0, int w, int h)
        {
            var tris = new List<int>();
            bool In(int x, int z) => t.Inside(t.PointX(px0 + x), t.PointZ(pz0 + z), 1e-3f);
            for (int z = 0; z < h - 1; z++)
            {
                for (int x = 0; x < w - 1; x++)
                {
                    int v = z * w + x;
                    bool a = In(x, z), b = In(x + 1, z), c = In(x, z + 1), d = In(x + 1, z + 1);
                    if (a || b || c) { tris.Add(v); tris.Add(v + w); tris.Add(v + 1); }
                    if (b || c || d) { tris.Add(v + 1); tris.Add(v + w); tris.Add(v + w + 1); }
                }
            }
            return tris.ToArray();
        }

        /// <summary>The water surface of a round tank.</summary>
        private static Mesh MakeDisc(float radius)
        {
            const int n = RoundShapes.Segments;
            var verts = new Vector3[n + 1];
            var normals = new Vector3[n + 1];
            var tris = new int[n * 3];
            normals[n] = Vector3.up; // the last corner is the middle
            for (int k = 0; k < n; k++)
            {
                float angle = 2f * Mathf.PI * k / n;
                verts[k] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                normals[k] = Vector3.up;
                tris[k * 3] = n; tris[k * 3 + 1] = k; tris[k * 3 + 2] = (k + 1) % n;
            }
            var mesh = new Mesh { name = "Water Surface", vertices = verts, normals = normals, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh MakeQuad(float halfX, float halfZ)
        {
            var mesh = new Mesh { name = "Water Surface" };
            mesh.vertices = new[]
            {
                new Vector3(-halfX, 0f, -halfZ), new Vector3(-halfX, 0f, halfZ),
                new Vector3(halfX, 0f, halfZ), new Vector3(halfX, 0f, -halfZ),
            };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
