using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Draws the crickets: a body (see <see cref="InsectShapes"/>) and six legs each, painted by
    /// the nature shader. The legs swing in the alternating tripod walk real insects use, faster
    /// the faster the cricket goes, and the big back legs kick when it runs from a frog. Young
    /// crickets are smaller. Crickets turn smoothly and a cricket that stops keeps facing the way it
    /// was going; each is drawn part way between movement steps (see <see cref="SmoothMotion"/>). Everything is
    /// drawn in a handful of instanced batches, so hundreds of crickets stay cheap.
    /// </summary>
    public sealed class InsectRenderer
    {
        /// <summary>A grown cricket's body length, in metres.</summary>
        public const float AdultLength = 0.08f;

        // Three slightly different browns, so a swarm does not look cloned.
        private static readonly Color[] Browns =
        {
            new Color(0.62f, 0.47f, 0.27f), new Color(0.55f, 0.4f, 0.22f), new Color(0.68f, 0.53f, 0.33f),
        };

        private readonly Material _material;
        private readonly Mesh _body;
        // Legs: front, middle and back pairs; index = pair * 2 + (right ? 1 : 0).
        private readonly Mesh[] _legs = new Mesh[6];
        private readonly List<Matrix4x4>[,] _items = new List<Matrix4x4>[Browns.Length, 7];
        private readonly MaterialPropertyBlock[] _colour = new MaterialPropertyBlock[Browns.Length];
        private readonly Matrix4x4[] _batch = new Matrix4x4[1023];
        private readonly Dictionary<int, float> _yaw = new Dictionary<int, float>();
        private int _frame;

        /// <summary>Crickets drawn last frame (for tests).</summary>
        public int Drawn { get; private set; }

        /// <summary>Crickets not drawn last frame because they were off screen.</summary>
        public int Skipped { get; private set; }

        /// <summary>Crickets drawn last frame as just a body, because they looked too small for legs to show.</summary>
        public int Simpler { get; private set; }

        /// <summary>A cricket looking smaller than this many pixels long is drawn without legs.</summary>
        public const float LegsBelowPixels = 8f;

        public InsectRenderer(Material material)
        {
            _material = material;
            _body = PartView.ToNatureMesh(InsectShapes.CricketBody(), "Cricket");
            for (int pair = 0; pair < 3; pair++)
                for (int right = 0; right < 2; right++)
                {
                    int side = right == 1 ? 1 : -1;
                    float hip = InsectShapes.Hips[pair].Y;
                    var data = pair == 2 ? InsectShapes.HindLeg(side, hip) : InsectShapes.Leg(side, hip);
                    _legs[pair * 2 + right] = PartView.ToNatureMesh(data, "Cricket leg");
                }
            for (int c = 0; c < Browns.Length; c++)
            {
                _colour[c] = new MaterialPropertyBlock();
                _colour[c].SetColor(GameMaterials.ColourProperty, Browns[c]);
                for (int m = 0; m < 7; m++) _items[c, m] = new List<Matrix4x4>();
            }
        }

        public bool Ready => _material != null && _material.shader != null && _material.shader.isSupported;

        /// <summary>How briskly crickets turn (they are nimbler than frogs).</summary>
        private const float TurnRate = 14f;

        /// <param name="dt">Simulated seconds since the last frame, for turning; 0 or less turns at once.</param>
        public void Draw(AgentStore a, float time, bool gpu, float dt = 0f)
        {
            _frame++;
            foreach (var list in _items) list.Clear();
            Drawn = 0;
            Skipped = 0;
            Simpler = 0;
            var adultAge = SpeciesCatalog.Insect.AdultAge;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Insect) continue;
                int id = a.Id[i];
                float vx = a.VelX[i], vz = a.VelZ[i];
                float speed = Mathf.Sqrt(vx * vx + vz * vz);
                bool seen = _yaw.TryGetValue(id, out float yaw);
                if (!seen) yaw = (id * 137.5f) % 360f;
                if (speed > 0.02f)
                {
                    float target = SmoothMotion.Heading(vx, vz);
                    yaw = seen && dt > 0f ? SmoothMotion.TurnToward(yaw, target, dt, TurnRate) : target;
                }
                _yaw[id] = yaw;

                float size = AdultLength * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(a.Age[i] / adultAge));
                float stride = Mathf.Clamp01(speed / 0.3f);
                float phase = time * (5f + speed * 45f) + id * 1.7f;
                float bob = 0.02f * stride * Mathf.Abs(Mathf.Sin(phase));
                var at = RenderClock.PositionOf(a, i);
                // Only when drawing for real: off-screen crickets are skipped, far ones lose their legs.
                if (gpu && !ViewCulling.Visible(at, size)) { Skipped++; continue; }
                var root = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one * size);
                int c = (id & 0x7fffffff) % Browns.Length;
                _items[c, 0].Add(root * Matrix4x4.Translate(new Vector3(0f, bob, 0f)));
                if (gpu && ViewCulling.PixelsAcross(at, size) < LegsBelowPixels) { Simpler++; Drawn++; continue; }

                // Tripod walk: front-left, middle-right and back-left swing together, then the other three.
                bool fleeing = speed > SpeciesCatalog.Insect.WanderSpeed * 1.4f;
                for (int pair = 0; pair < 3; pair++)
                    for (int right = 0; right < 2; right++)
                    {
                        int side = right == 1 ? 1 : -1;
                        bool groupA = (pair + right) % 2 == 0;
                        float swing = Mathf.Sin(phase + (groupA ? 0f : Mathf.PI));
                        var h = InsectShapes.Hips[pair];
                        Quaternion turn;
                        if (pair == 2)
                            // The jumping legs: a kick backwards when running away, a small push when walking.
                            turn = Quaternion.Euler(fleeing ? -25f * Mathf.Max(0f, Mathf.Sin(phase * 0.5f)) : -6f * stride * swing, 0f, 0f);
                        else
                            turn = Quaternion.Euler(0f, 24f * stride * swing * side, 0f);
                        _items[c, 1 + pair * 2 + right].Add(root * Matrix4x4.TRS(new Vector3(h.X * side, h.Y + bob, h.Z), turn, Vector3.one));
                    }
                Drawn++;
            }

            // Forget crickets that have gone (eaten or died) now and then.
            if (_frame % 300 == 0 && _yaw.Count > Drawn + 50)
            {
                var alive = new HashSet<int>();
                for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Insect) alive.Add(a.Id[i]);
                var gone = new List<int>();
                foreach (var k in _yaw.Keys) if (!alive.Contains(k)) gone.Add(k);
                foreach (var k in gone) _yaw.Remove(k);
            }

            if (!gpu || !Ready) return;
            for (int c = 0; c < Browns.Length; c++)
                for (int m = 0; m < 7; m++)
                {
                    var list = _items[c, m];
                    if (list.Count == 0) continue;
                    var mesh = m == 0 ? _body : _legs[m - 1];
                    var rp = new RenderParams(_material) { matProps = _colour[c] };
                    int n = 0;
                    foreach (var mat in list)
                    {
                        _batch[n++] = mat;
                        if (n == _batch.Length) { Graphics.RenderMeshInstanced(rp, mesh, 0, _batch, n); n = 0; }
                    }
                    if (n > 0) Graphics.RenderMeshInstanced(rp, mesh, 0, _batch, n);
                }
        }
    
        // ------------------------------------------------------------------ Phase 8 part 4: the cleanup crew

        /// <summary>At most this many springtails and isopods are drawn, all near the camera.</summary>
        public const int MaxCrew = 200;
        /// <summary>Crew further than this from the camera are not drawn (they are tiny).</summary>
        public const float CrewRange = 3f;

        private static readonly Color SpringtailGrey = new Color(0.78f, 0.78f, 0.74f), IsopodGrey = new Color(0.32f, 0.31f, 0.3f);
        private MaterialPropertyBlock _springtailColour, _isopodColour;
        private readonly List<Matrix4x4> _springtails = new List<Matrix4x4>(), _isopods = new List<Matrix4x4>();

        /// <summary>Springtails and isopods drawn last frame (for tests).</summary>
        public int CrewDrawn { get; private set; }

        /// <summary>
        /// Draws a few of the soil's springtails and isopods (see SoilLife) on the ground near the
        /// camera, more where more live. They are only numbers per cell in the simulation, so these
        /// are stand-ins that potter about; far away they would be too small to see anyway.
        /// </summary>
        public void DrawCrew(World world, Vector3 camera, float time)
        {
            _springtails.Clear();
            _isopods.Clear();
            CrewDrawn = 0;
            var env = world.Environment;
            int lo = env.CellIndex(camera.x - CrewRange, camera.z - CrewRange), hi = env.CellIndex(camera.x + CrewRange, camera.z + CrewRange);
            int x0 = lo % env.CellsX, z0 = lo / env.CellsX, x1 = hi % env.CellsX, z1 = hi / env.CellsX;
            for (int cz = z0; cz <= z1 && CrewDrawn < MaxCrew; cz++)
                for (int cx = x0; cx <= x1 && CrewDrawn < MaxCrew; cx++)
                {
                    int cell = cz * env.CellsX + cx;
                    int springtails = Mathf.RoundToInt(env.Springtails[cell] * 8f), isopods = Mathf.RoundToInt(env.Isopods[cell] * 5f);
                    for (int k = 0; k < springtails + isopods && CrewDrawn < MaxCrew; k++)
                    {
                        bool isopod = k >= springtails;
                        uint h = (uint)(cell * 7919 + k * 104729) * 2654435761u;
                        float u = (h & 0xffff) / 65535f, v = (h >> 16) / 65535f;
                        // Each one potters round its own spot.
                        float wander = time * (isopod ? 0.15f : 0.4f) + k;
                        float x = env.CellCentreX(cx) + (u - 0.5f) * env.CellSize + 0.04f * Mathf.Sin(wander * 1.3f);
                        float z = env.CellCentreZ(cz) + (v - 0.5f) * env.CellSize + 0.04f * Mathf.Cos(wander);
                        if (world.Terrain.IsWater(x, z)) continue;
                        var at = new Vector3(x, world.Terrain.HeightAt(x, z) + 0.002f, z);
                        if ((at - camera).sqrMagnitude > CrewRange * CrewRange) continue;
                        float size = isopod ? 0.018f : 0.01f;
                        if (!ViewCulling.Visible(at, size)) continue;
                        var m = Matrix4x4.TRS(at, Quaternion.Euler(0f, u * 360f + 40f * Mathf.Sin(wander), 0f), new Vector3(size * (isopod ? 1.6f : 1f), size * 0.5f, size));
                        (isopod ? _isopods : _springtails).Add(m);
                        CrewDrawn++;
                    }
                }
            if (!Ready || CrewDrawn == 0) return;
            if (_springtailColour == null)
            {
                _springtailColour = new MaterialPropertyBlock();
                _springtailColour.SetColor(GameMaterials.ColourProperty, SpringtailGrey);
                _isopodColour = new MaterialPropertyBlock();
                _isopodColour.SetColor(GameMaterials.ColourProperty, IsopodGrey);
            }
            DrawList(_springtails, _springtailColour);
            DrawList(_isopods, _isopodColour);
        }

        // ------------------------------------------------------------------ Phase 8 part 7: fruit flies

        /// <summary>At most this many fruit flies are drawn, all near the camera.</summary>
        public const int MaxFlies = 150;
        /// <summary>How many flies a full cell is drawn with.</summary>
        public const float FliesPerCell = 14f;

        private static readonly Color FlyColour = new Color(0.22f, 0.16f, 0.1f);
        private MaterialPropertyBlock _flyColour;
        private readonly List<Matrix4x4> _flies = new List<Matrix4x4>();

        /// <summary>Fruit flies drawn last frame (for tests).</summary>
        public int FliesDrawn { get; private set; }

        /// <summary>
        /// Draws fruit flies (see FruitFlies) as specks dancing in the air near the camera, more where
        /// the swarm is thicker. Like the crew they are only numbers per cell in the simulation.
        /// </summary>
        public void DrawFlies(World world, Vector3 camera, float time)
        {
            _flies.Clear();
            FliesDrawn = 0;
            var env = world.Environment;
            if (!env.AnyFlies) return;
            int lo = env.CellIndex(camera.x - CrewRange, camera.z - CrewRange), hi = env.CellIndex(camera.x + CrewRange, camera.z + CrewRange);
            int x0 = lo % env.CellsX, z0 = lo / env.CellsX, x1 = hi % env.CellsX, z1 = hi / env.CellsX;
            for (int cz = z0; cz <= z1 && FliesDrawn < MaxFlies; cz++)
                for (int cx = x0; cx <= x1 && FliesDrawn < MaxFlies; cx++)
                {
                    int cell = cz * env.CellsX + cx;
                    int count = Mathf.RoundToInt(env.Flies[cell] * FliesPerCell);
                    for (int k = 0; k < count && FliesDrawn < MaxFlies; k++)
                    {
                        uint h = (uint)(cell * 7919 + k * 104729 + 17) * 2654435761u;
                        float u = (h & 0xffff) / 65535f, v = (h >> 16) / 65535f;
                        // Each one zips round its own little loop and bobs up and down.
                        float phase = time * (2.2f + 1.5f * u) + k * 1.7f;
                        float x = env.CellCentreX(cx) + (u - 0.5f) * env.CellSize * 0.8f + 0.05f * Mathf.Sin(phase * 1.3f);
                        float z = env.CellCentreZ(cz) + (v - 0.5f) * env.CellSize * 0.8f + 0.05f * Mathf.Cos(phase);
                        float y = world.Terrain.HeightAt(x, z) + 0.04f + 0.1f * v + 0.025f * Mathf.Sin(phase * 2.1f);
                        var at = new Vector3(x, y, z);
                        if ((at - camera).sqrMagnitude > CrewRange * CrewRange) continue;
                        const float size = 0.006f;
                        if (!ViewCulling.Visible(at, size)) continue;
                        _flies.Add(Matrix4x4.TRS(at, Quaternion.Euler(0f, phase * 57f, 0f), new Vector3(size, size * 0.7f, size * 1.4f)));
                        FliesDrawn++;
                    }
                }
            if (!Ready || FliesDrawn == 0) return;
            if (_flyColour == null)
            {
                _flyColour = new MaterialPropertyBlock();
                _flyColour.SetColor(GameMaterials.ColourProperty, FlyColour);
            }
            DrawList(_flies, _flyColour);
        }

        private void DrawList(List<Matrix4x4> list, MaterialPropertyBlock colour)
        {
            if (list.Count == 0) return;
            for (int n = 0; n < list.Count; n++) _batch[n] = list[n];
            Graphics.RenderMeshInstanced(new RenderParams(_material) { matProps = colour }, _body, 0, _batch, list.Count);
        }
    }
}
