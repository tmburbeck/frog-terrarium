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
    }
}
