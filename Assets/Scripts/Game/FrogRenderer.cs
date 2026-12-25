using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Draws every frog, egg and tadpole with the shapes from <see cref="FrogShapes"/> and the moves
    /// from <see cref="FrogMoves"/>: a frog-shaped body with a pale belly, eyes that blink, back legs
    /// in three bones that fold and kick, front legs that prop and reach, webbed feet (sticky toe
    /// pads on tree frogs), a throat that swells when a male calls, a tongue that flicks out, and
    /// tadpole tails that swish. Genes and mutations still show: size, colour, giant eyes, long or
    /// stubby legs, teeth, claws and the loud-call throat.
    ///
    /// Skin and eyes use the FrogSkin and FrogEye shaders, which paint each frog's own pattern
    /// (spots, blotches, bars, warts, a wet shine, a detailed iris) from the numbers in
    /// <see cref="SkinLook"/>; those numbers travel per instance, so every frog of a shape is still
    /// one batch. Small extras (lids, teeth, claws, the throat sac, the tongue, eggs) are plain
    /// coloured batches.
    /// It only reads the simulation; it never changes it.
    /// </summary>
    public sealed class FrogRenderer
    {
        private enum Part { Body, Ball, Limb, FootTree, FootToad, Tail, FarBody, FarBall, Beam, Horn, Count }

        // What the skin shader paints on each piece (its _SkinMark.a).
        private const float SkinBody = 0f, SkinLeg = 1f, SkinFoot = 2f, SkinTadpole = 3f;

        private readonly Mesh[] _meshes = new Mesh[(int)Part.Count];
        private readonly Material _material, _skinMaterial, _eyeMaterial, _lightMaterial, _haloMaterial;
        private readonly Matrix4x4[] _batch = new Matrix4x4[1023];
        private readonly Dictionary<int, ColourBatch> _batches = new Dictionary<int, ColourBatch>();
        private readonly SkinBatch[] _skin = new SkinBatch[(int)Part.Count];
        private readonly EyeBatch _eyes;
        private readonly bool _linear;

        // The skin numbers for the piece being added (set once per frog, read by Skin()).
        private SkinVectors _current;

        /// <summary>
        /// Per-frog animation that the simulation does not keep: where it is in its hop, which way
        /// it faces (turned smoothly, kept when it stops), and how far ahead of its simulated spot it
        /// is drawn while flying through a hop (see <see cref="SmoothMotion.HopLead"/>).
        /// </summary>
        private sealed class Anim
        {
            public float Phase;
            public bool Swimming;
            public int SeenFrame;
            public float Heading;
            public bool HasHeading;
            /// <summary>How far ahead of its simulated spot the frog is drawn (eased, so a sudden turn never makes it jump).</summary>
            public float LeadX, LeadZ;
            /// <summary>Hopping on land (not swimming, riding or asleep) when last drawn.</summary>
            public bool Hopping;

            // Phase 8 part 6 (see FrogBody).
            /// <summary>How wet the skin looks, 0 dry to 1 dripping (-1 until first worked out).</summary>
            public float Wet = -1f, WetTarget, WetTimer;
            /// <summary>The squish spring (0 round), its speed, and the direction it squashes along (world, unit).</summary>
            public float Squish, SquishSpeed, SquishCooldown;
            public Vector3 SquishAlong = Vector3.up;
            /// <summary>Where the tongue is aimed during a strike (world), caught when the strike starts.</summary>
            public Vector3 TongueTarget;
            public bool HasTongueTarget;
            /// <summary>Sitting tilt to lie along the slope, eased (degrees).</summary>
            public float TiltPitch, TiltRoll;
            /// <summary>Alternative reality: how far up on its back legs it is, and how much it is walking (0 to 1, eased).</summary>
            public float Upright, Walk;
            /// <summary>Rolled over to play dead (degrees), and blown up with air (0 to 1), eased.</summary>
            public float Roll, Puff;
        }

        /// <summary>
        /// True if the frog is in the air partway through a hop, as drawn this frame (for photos: the
        /// simulation moves frogs at a steady speed, the hop arc is only in the drawing).
        /// </summary>
        public bool IsAirborne(int id)
        {
            if (!_anims.TryGetValue(id, out var anim) || !anim.Hopping || anim.SeenFrame < _frame - 2) return false;
            return anim.Phase > 0.12f && anim.Phase < FrogMoves.AirShare * 0.88f;
        }

        // How briskly frogs turn to face where they are going (see SmoothMotion.TurnToward).
        private const float TurnRate = 10f, SwimTurnRate = 6f, RideTurnRate = 25f, TadpoleTurnRate = 8f;
        private readonly Dictionary<int, Anim> _anims = new Dictionary<int, Anim>();
        private int _frame;

        /// <summary>Where calls come from (the throat swells with each note). Optional.</summary>
        public FrogAudio Audio;

        private sealed class ColourBatch
        {
            public MaterialPropertyBlock Colour;
            public Mesh Mesh;
            public readonly List<Matrix4x4> Items = new List<Matrix4x4>();
        }

        /// <summary>The per-instance numbers of the skin shader (all colours already linear).</summary>
        private struct SkinVectors
        {
            public Vector4 Back, Mark, Belly, Pattern, Toe, Extra;
        }

        private static readonly int BackId = Shader.PropertyToID("_SkinBack"), MarkId = Shader.PropertyToID("_SkinMark"),
            BellyId = Shader.PropertyToID("_SkinBelly"), PatternId = Shader.PropertyToID("_SkinPattern"),
            ToeId = Shader.PropertyToID("_SkinToe"), ExtraId = Shader.PropertyToID("_SkinExtra"),
            IrisId = Shader.PropertyToID("_EyeIris"), EyeSkinId = Shader.PropertyToID("_EyeSkin");

        /// <summary>One shape drawn with the skin shader: a matrix and six numbers per piece.</summary>
        private sealed class SkinBatch
        {
            public Mesh Mesh;
            public readonly List<Matrix4x4> Items = new List<Matrix4x4>();
            public readonly List<SkinVectors> Looks = new List<SkinVectors>();
            public readonly List<MaterialPropertyBlock> Blocks = new List<MaterialPropertyBlock>();
        }

        /// <summary>Eyeballs drawn with the eye shader: iris colour + pupil shape, skin colour + seed.</summary>
        private sealed class EyeBatch
        {
            public Mesh Mesh;
            public readonly List<Matrix4x4> Items = new List<Matrix4x4>();
            public readonly List<Vector4> Iris = new List<Vector4>();
            public readonly List<Vector4> Skin = new List<Vector4>();
            public readonly List<MaterialPropertyBlock> Blocks = new List<MaterialPropertyBlock>();
        }

        // Fixed-length arrays: a property block keeps the length of the first array it was given.
        private readonly Vector4[] _v0 = new Vector4[1023], _v1 = new Vector4[1023], _v2 = new Vector4[1023],
            _v3 = new Vector4[1023], _v4 = new Vector4[1023], _v5 = new Vector4[1023];

        /// <param name="material">Plain coloured pieces (URP Lit).</param>
        /// <param name="skin">The FrogSkin material; without it the frogs fall back to plain colours.</param>
        /// <param name="eye">The FrogEye material.</param>
        /// <param name="light">The Light material, for the orbs frogs turn into; without it they use plain balls.</param>
        /// <param name="halo">The Halo material, the glow round an orb; without it there is none.</param>
        public FrogRenderer(Material material, Material skin = null, Material eye = null, Material light = null, Material halo = null)
        {
            _material = material;
            _skinMaterial = skin;
            _eyeMaterial = eye;
            _lightMaterial = light != null ? light : material;
            _haloMaterial = halo;
            _linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            // More rings and segments than before, so the outline stays smooth up close.
            var body = FrogShapes.Body(26, 40);
            _meshes[(int)Part.Body] = ToMesh(body, "Frog body");
            _meshes[(int)Part.Ball] = ToMesh(FrogShapes.Ball(), "Ball");
            _meshes[(int)Part.Limb] = ToMesh(FrogShapes.Limb(0.65f), "Frog leg bone");
            _meshes[(int)Part.FootTree] = ToMesh(FrogShapes.Foot(4, 1.25f), "Tree frog foot");
            _meshes[(int)Part.FootToad] = ToMesh(FrogShapes.Foot(4, 0.45f), "Toad foot");
            _meshes[(int)Part.Tail] = ToMesh(FrogShapes.TailPiece(), "Tadpole tail");
            // Fewer corners for frogs far away, where the extra smoothness is smaller than a pixel.
            _meshes[(int)Part.FarBody] = ToMesh(FrogShapes.Body(10, 14), "Frog body (far)");
            _meshes[(int)Part.FarBall] = ToMesh(FrogShapes.Ball(5, 8), "Ball (far)");
            _meshes[(int)Part.Beam] = ToMesh(FrogShapes.Limb(1f, 6, 4), "Beam");
            _meshes[(int)Part.Horn] = ToMesh(FrogShapes.Limb(0.12f), "Horn");
            for (int k = 0; k < (int)Part.Count; k++) _skin[k] = new SkinBatch { Mesh = _meshes[k] };
            _eyes = new EyeBatch { Mesh = _meshes[(int)Part.Ball] };
        }

        public bool Ready => _material != null && _meshes[0] != null;

        /// <summary>True when frogs are painted with the skin and eye shaders (not plain colours).</summary>
        public bool Detailed => _skinMaterial != null && _eyeMaterial != null;

        /// <summary>Turns a shape made by the simulation code into a Unity mesh.</summary>
        public static Mesh ToMesh(MeshData data, string name)
        {
            var v = new Vector3[data.Positions.Length];
            var n = new Vector3[data.Normals.Length];
            for (int k = 0; k < v.Length; k++)
            {
                v[k] = new Vector3(data.Positions[k].X, data.Positions[k].Y, data.Positions[k].Z);
                n[k] = new Vector3(data.Normals[k].X, data.Normals[k].Y, data.Normals[k].Z);
            }
            var mesh = new Mesh { name = name, vertices = v, normals = n, triangles = data.Triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        // Leg bone directions (in the frog's own space, +Z forward, X to its left for side = -1).
        // Folded = sitting, Out = stretched behind in a hop, Kick = drawn up and out to the sides when swimming.
        private static readonly Vector3 ThighFolded = new Vector3(0.6f, -0.15f, 0.78f), ShinFolded = new Vector3(-0.3f, -0.25f, -0.92f), FootFolded = new Vector3(0.45f, -0.08f, 0.9f);
        private static readonly Vector3 ThighOut = new Vector3(0.25f, -0.25f, -0.93f), ShinOut = new Vector3(0.15f, -0.2f, -0.97f), FootOut = new Vector3(0.1f, -0.15f, -0.98f);
        private static readonly Vector3 ThighKick = new Vector3(0.88f, 0f, 0.45f), ShinKick = new Vector3(-0.1f, 0f, -0.99f), FootKick = new Vector3(0.9f, 0f, 0.4f);
        private static readonly Vector3 ArmProp = new Vector3(0.45f, -0.6f, 0.35f), ForearmProp = new Vector3(0.05f, -0.97f, 0.2f), HandProp = new Vector3(0.4f, -0.05f, 0.9f);
        private static readonly Vector3 ArmReach = new Vector3(0.3f, -0.25f, 0.92f), ForearmReach = new Vector3(0.1f, -0.35f, 0.93f), HandReach = new Vector3(0.15f, -0.3f, 0.94f);

        public void Draw(World world, float simSeconds, float simDelta)
        {
            if (!Ready) return;
            _frame++;
            var a = world.Agents;
            foreach (var b in _batches.Values) b.Items.Clear();
            foreach (var b in _skin) { b.Items.Clear(); b.Looks.Clear(); }
            _eyes.Items.Clear(); _eyes.Iris.Clear(); _eyes.Skin.Clear();
            foreach (var b in _glows) if (b != null) b.Items.Clear();
            Skipped = 0;
            Simpler = 0;
            AddFrogs(world, a, simSeconds, simDelta);
            if (GameSettings.FactionBorders && FactionState.Active(world)) AddBorders(world);
            if (world.Tech.Project != null) AddSite(world, world.Tech.Project);
            if (GameSettings.ShowHush && world.Future.Hush.Count > 1 && FutureState.Active(world)) AddHush(world, simSeconds);
            if (BeyondState.Active(world)) AddBeyond(world, simSeconds);
            if (world.Derby.On) AddFrogs(world, world.Derby.Rivals, simSeconds, simDelta); // Sheen Pets' racers are only visiting
            foreach (var b in _batches.Values) DrawBatch(b, _material);
            for (int kind = 0; kind < (int)Glow.Count; kind++)
            {
                var material = kind >= (int)Glow.Halo ? _haloMaterial : _lightMaterial;
                if (material == null) continue;
                for (int c = 0; c < LightColours.Length; c++) if (_glows[kind, c] != null) DrawBatch(_glows[kind, c], material);
            }
            if (Detailed)
            {
                foreach (var b in _skin) DrawSkin(b);
                DrawEyes();
            }
            // Forget frogs that have gone (eaten, sold, escaped, grown up into a new record).
            if (_frame % 300 == 0)
            {
                var gone = new List<int>();
                foreach (var kv in _anims) if (_frame - kv.Value.SeenFrame > 60) gone.Add(kv.Key);
                foreach (int id in gone) _anims.Remove(id);
            }
        }

        private void DrawBatch(ColourBatch b, Material material)
        {
            if (b.Items.Count == 0) return;
            var rp = new RenderParams(material) { matProps = b.Colour };
            int n = 0;
            foreach (var m in b.Items)
            {
                _batch[n++] = m;
                if (n == _batch.Length) { Graphics.RenderMeshInstanced(rp, b.Mesh, 0, _batch, n); n = 0; }
            }
            if (n > 0) Graphics.RenderMeshInstanced(rp, b.Mesh, 0, _batch, n);
        }

        /// <summary>Adds every frog, egg and tadpole of a store to this frame's batches.</summary>
        private void AddFrogs(World world, AgentStore a, float simSeconds, float simDelta)
        {
            var eggColour = new Color(0.86f, 0.86f, 0.74f);
            var yolk = new Color(0.12f, 0.1f, 0.08f);
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                var sp = SpeciesCatalog.FrogOf(a, i);
                float size = sp.AdultSize * sp.SizeFraction(a.Growth[i]) * a.Genes[i].Size;
                var stage = a.Stage[i];
                // Part way between the last two movement steps, so nothing jumps 30 times a second.
                var pos = RenderClock.PositionOf(a, i);
                // Off screen: not drawn at all (a laptop spent 11 ms a frame drawing 500 animals).
                if (!ViewCulling.Visible(pos + Vector3.up * size * 0.5f, size * 1.5f + 0.1f)) { Skipped++; continue; }
                if (stage == LifeStage.Egg)
                {
                    var egg = Matrix4x4.TRS(pos + Vector3.up * size * 0.5f, Quaternion.identity, Vector3.one * size);
                    Add(Part.Ball, eggColour, egg);
                    Add(Part.Ball, yolk, egg * Matrix4x4.TRS(new Vector3(0f, 0.2f, 0f), Quaternion.identity, Vector3.one * 0.45f));
                    continue;
                }
                if (stage == LifeStage.Tadpole)
                {
                    DrawTadpole(a, i, pos, size, simSeconds, simDelta);
                    continue;
                }
                if (a == world.Agents && world.Beyond.IsLight(a.Id[i]))
                {
                    float since = world.Beyond.SinceLight(world, a.Id[i]);
                    if (since < TurnSeconds) DrawFrog(world, a, i, sp, pos, size * Mathf.Max(0.05f, 1f - since / TurnSeconds), simSeconds, simDelta);
                    AddOrb(world, a.Id[i], pos, size, simSeconds);
                    continue;
                }
                DrawFrog(world, a, i, sp, pos, size, simSeconds, simDelta);
            }
        }

        // ---------------------------------------------------------------- orbs: what the frogs turn into (Alternative reality, stage 7)

        /// <summary>How long a frog takes to turn from a body into light.</summary>
        private const float TurnSeconds = 2f;
        /// <summary>Strong, clean colours, in rainbow order: cyan, blue, violet, magenta, red-orange, gold, lime and sea green.</summary>
        private static readonly Color[] LightColours =
        {
            new Color(0f, 0.9f, 1f), new Color(0.1f, 0.4f, 1f), new Color(0.55f, 0.15f, 1f), new Color(1f, 0.1f, 0.75f),
            new Color(1f, 0.25f, 0.1f), new Color(1f, 0.75f, 0f), new Color(0.6f, 1f, 0.05f), new Color(0f, 1f, 0.5f),
        };
        /// <summary>The glowing pieces. The ones from Halo on are see-through light round something solid.</summary>
        private enum Glow { Spark, Orb, Beam, Halo, BeamHalo, Count }
        private readonly ColourBatch[,] _glows = new ColourBatch[(int)Glow.Count, LightColours.Length];
        /// <summary>The frog the player is looking at. An orb is in two places at once, until it is looked at.</summary>
        public int WatchedId;
        /// <summary>Lights drawn last frame.</summary>
        public int Lights
        {
            get
            {
                int n = 0;
                foreach (var b in _glows) if (b != null) n += b.Items.Count;
                return n;
            }
        }

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private void AddLightBall(int colour, Vector3 at, float size) => AddGlow(Glow.Spark, colour, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * size));

        private void AddGlow(Glow kind, int colour, Matrix4x4 shape)
        {
            colour %= LightColours.Length;
            var b = _glows[(int)kind, colour];
            if (b == null)
            {
                var c = LightColours[colour];
                var part = kind == Glow.Beam || kind == Glow.BeamHalo ? Part.Beam : kind == Glow.Spark ? Part.FarBall : Part.Ball;
                b = _glows[(int)kind, colour] = new ColourBatch { Colour = new MaterialPropertyBlock(), Mesh = _meshes[(int)part] };
                // An orb is lit from inside: hardly any room light on it, so the colour stays strong by day too.
                b.Colour.SetColor(GameMaterials.ColourProperty, kind >= Glow.Halo ? c : c * 0.3f);
                b.Colour.SetColor(EmissionId, c * 1.25f);
            }
            b.Items.Add(shape);
        }

        private static int OrbColour(int id) => (int)((uint)id * 3u % (uint)LightColours.Length); // neighbours look different

        private static float SizeOf(AgentStore a, int i)
        {
            var sp = SpeciesCatalog.FrogOf(a, i);
            return sp.AdultSize * sp.SizeFraction(a.Growth[i]) * a.Genes[i].Size;
        }

        /// <summary>
        /// One of the two places an orb is in (<paramref name="side"/> 0 or 1; only 0 while it is looked at),
        /// and how big it looks there right now.
        /// </summary>
        private Vector3 OrbPlace(World world, int id, Vector3 pos, float size, float grown, float t, int side, out float s)
        {
            float own = id * 1.37f;
            bool watched = id == WatchedId;
            float share = watched ? 1f : 0.5f + 0.5f * Mathf.Sin(t * 1.9f + own);
            s = size * grown * (0.35f + 0.65f * (side == 0 ? share : 1f - share));
            pos.y = MovementSystem.SurfaceHeight(world, pos.x, pos.z) + size * (0.5f + 0.7f * grown) + 0.06f * Mathf.Sin(t * 1.1f + own) * grown;
            if (watched) return pos;
            var apart = new Vector3(Mathf.Cos(t * 0.35f + own), 0f, Mathf.Sin(t * 0.35f + own)) * (0.18f + size);
            var at = pos + (side == 0 ? apart : -apart);
            at.x = Mathf.Clamp(at.x, -world.HalfSizeX + 0.1f, world.HalfSizeX - 0.1f);
            at.z = Mathf.Clamp(at.z, -world.HalfSizeZ + 0.1f, world.HalfSizeZ - 0.1f);
            return at;
        }

        /// <summary>How far a frog has turned into an orb, 0 to 1.</summary>
        private static float Grown(World world, int id) => Mathf.SmoothStep(0f, 1f, world.Beyond.SinceLight(world, id) / TurnSeconds);

        /// <summary>
        /// What a frog turns into: a round, glowing orb with a halo and two crossed rings of sparks in other
        /// colours. It hovers in two places at once and flickers between them; picking it makes it settle in one.
        /// </summary>
        private void AddOrb(World world, int id, Vector3 pos, float size, float t)
        {
            float grown = Grown(world, id);
            if (grown <= 0f) return;
            float own = id * 1.37f;
            int colour = OrbColour(id);
            for (int side = 0; side < (id == WatchedId ? 1 : 2); side++)
            {
                var at = OrbPlace(world, id, pos, size, grown, t, side, out float s);
                float pulse = 1f + 0.08f * Mathf.Sin(t * 3.1f + own + 2f * side);
                AddGlow(Glow.Orb, colour, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * (0.5f * s * pulse)));
                AddGlow(Glow.Halo, colour, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * (1.5f * s * pulse)));
                for (int m = 0; m < 8; m++)
                {
                    // Two rings of four, each tipped its own way and turning against the other.
                    int ring = m / 4;
                    float ang = (ring == 0 ? 1.4f : -1.1f) * t + own + m * 1.571f;
                    var off = Quaternion.Euler(ring == 0 ? 25f : -55f, own * 57f, ring == 0 ? 20f : -30f) * new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    AddLightBall(colour + (ring == 0 ? 2 : 5), at + off * ((ring == 0 ? 0.48f : 0.62f) * s), 0.07f * s);
                }
            }
        }

        // The beams between the orbs, so that all of them are joined (see Constellation).
        private sealed class Link
        {
            public int A, B;
            public float Strength;
            public bool Wanted;
        }

        private const float LinkEvery = 0.5f, LinkFade = 1.2f;
        private readonly Dictionary<long, Link> _links = new Dictionary<long, Link>();
        private readonly List<int> _orbIds = new List<int>();
        private readonly List<float> _orbX = new List<float>(), _orbZ = new List<float>();
        private readonly List<KeyValuePair<int, int>> _pairs = new List<KeyValuePair<int, int>>();
        private readonly List<long> _oldLinks = new List<long>();
        private World _linkWorld;
        private float _linkedAt, _linkClock;
        private int _linkedCount;

        /// <summary>Beams between orbs right now.</summary>
        public int Beams => _links.Count;

        /// <summary>Works out twice a second who is joined to whom, and lets beams fade in and out as the orbs drift.</summary>
        private void UpdateLinks(World world, float t)
        {
            if (_linkWorld != world) { _links.Clear(); _linkWorld = world; _linkedAt = float.NegativeInfinity; _linkClock = t; }
            float dt = Mathf.Clamp(t - _linkClock, 0f, 0.1f);
            _linkClock = t;
            if (t - _linkedAt >= LinkEvery || world.Beyond.Light.Count != _linkedCount)
            {
                _linkedAt = t;
                _linkedCount = world.Beyond.Light.Count;
                var a = world.Agents;
                _orbIds.Clear(); _orbX.Clear(); _orbZ.Clear();
                foreach (int id in world.Beyond.Light)
                {
                    int i = a.IndexOf(id);
                    if (i < 0) continue;
                    _orbIds.Add(id); _orbX.Add(a.PosX[i]); _orbZ.Add(a.PosZ[i]);
                }
                Constellation.Links(_orbX, _orbZ, _pairs);
                foreach (var l in _links.Values) l.Wanted = false;
                foreach (var p in _pairs)
                {
                    int from = _orbIds[p.Key], to = _orbIds[p.Value]; // the ids come in rising order
                    long key = ((long)from << 32) | (uint)to;
                    if (!_links.TryGetValue(key, out var l)) _links[key] = l = new Link { A = from, B = to };
                    l.Wanted = true;
                }
            }
            _oldLinks.Clear();
            foreach (var kv in _links)
            {
                kv.Value.Strength = Mathf.MoveTowards(kv.Value.Strength, kv.Value.Wanted ? 1f : 0f, dt / LinkFade);
                if (!kv.Value.Wanted && kv.Value.Strength <= 0f) _oldLinks.Add(kv.Key);
            }
            foreach (long key in _oldLinks) _links.Remove(key);
        }

        /// <summary>
        /// The constellation: a beam for every link, half in each orb's colour, with a spark running along it.
        /// Every few seconds they all light up together. An orb's own two places are joined by a finer one.
        /// </summary>
        private void AddConstellation(World world, float t)
        {
            UpdateLinks(world, t);
            var a = world.Agents;
            float together = 1f + 0.8f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.8f)), 8f);
            foreach (var l in _links.Values)
            {
                int i = a.IndexOf(l.A), j = a.IndexOf(l.B);
                if (i < 0 || j < 0) continue;
                float ga = Grown(world, l.A), gb = Grown(world, l.B), wide = l.Strength * Mathf.Min(ga, gb) * together;
                if (wide <= 0.01f) continue;
                Vector3 from = OrbPlace(world, l.A, RenderClock.PositionOf(a, i), SizeOf(a, i), ga, t, 0, out _);
                Vector3 to = OrbPlace(world, l.B, RenderClock.PositionOf(a, j), SizeOf(a, j), gb, t, 0, out _);
                var middle = 0.5f * (from + to);
                AddBeam(OrbColour(l.A), from, middle, wide);
                AddBeam(OrbColour(l.B), to, middle, wide);
                float along = Mathf.Repeat(t * 0.3f + (l.A * 7 + l.B) * 0.137f, 1f);
                var at = Vector3.Lerp(from, to, along);
                if (ViewCulling.Visible(at, 0.05f)) AddLightBall(OrbColour(along < 0.5f ? l.B : l.A), at, 0.045f * l.Strength);
            }
            foreach (int id in world.Beyond.Light)
            {
                int i = a.IndexOf(id);
                if (i < 0 || id == WatchedId) continue;
                float grown = Grown(world, id), size = SizeOf(a, i);
                var pos = RenderClock.PositionOf(a, i);
                AddBeam(OrbColour(id), OrbPlace(world, id, pos, size, grown, t, 0, out _), OrbPlace(world, id, pos, size, grown, t, 1, out _), 0.5f * grown);
            }
        }

        private void AddBeam(int colour, Vector3 from, Vector3 to, float wide)
        {
            var way = to - from;
            float length = way.magnitude;
            if (length < 0.01f || !ViewCulling.Visible(0.5f * (from + to), 0.5f * length + 0.05f)) return;
            var turn = Quaternion.LookRotation(way);
            AddGlow(Glow.Beam, colour, Matrix4x4.TRS(from, turn, new Vector3(0.012f * wide, 0.012f * wide, length)));
            AddGlow(Glow.BeamHalo, colour, Matrix4x4.TRS(from, turn, new Vector3(0.05f * wide, 0.05f * wide, length)));
        }

        /// <summary>What is left hanging in the air where something was let go of, and the beams that join the orbs.</summary>
        private void AddBeyond(World world, float t)
        {
            var s = world.Beyond;
            for (int k = 0; k < s.Fades.Count; k++)
            {
                var f = s.Fades[k];
                float age = (float)(world.SimTime - f.Time) / (float)BeyondState.FadeSeconds;
                if (age < 0f || age >= 1f) continue;
                float ground = world.Terrain.HeightAt(f.X, f.Z);
                for (int m = 0; m < 16; m++)
                {
                    float ang = m * 2.4f + age * 3f, wide = 0.08f + 0.02f * m + 0.25f * age;
                    var at = new Vector3(f.X + Mathf.Cos(ang) * wide, ground + 0.05f + age * (0.5f + 0.06f * m), f.Z + Mathf.Sin(ang) * wide);
                    if (ViewCulling.Visible(at, 0.1f)) AddLightBall(m, at, 0.05f * (1f - age));
                }
            }
            if (GameSettings.ShowHush) AddConstellation(world, t);
        }

        /// <summary>Alternative reality: painted stones round each faction's ground, and a little cairn in the middle.</summary>
        private void AddBorders(World world)
        {
            const int stones = 18;
            foreach (var f in world.Factions.All)
            {
                if (!f.Known) continue;
                var colour = GameHud.FactionColour(f);
                float r = FactionState.Radius(world, f);
                for (int k = 0; k < stones; k++)
                {
                    float ang = k * 2f * Mathf.PI / stones;
                    Stone(world, f.X + Mathf.Cos(ang) * r, f.Z + Mathf.Sin(ang) * r, 0f, k % 3 == 0 ? 0.13f : 0.09f, k * 47f, colour);
                }
                for (int k = 0; k < 3; k++) Stone(world, f.X, f.Z, 0.12f * k, 0.24f - 0.06f * k, k * 47f, colour);
            }
        }

        /// <summary>A heap of stones that grows where frogs are building something.</summary>
        private void AddSite(World world, TechProject p)
        {
            const int most = 12;
            float share = world.Tech.ShareDone(p.What);
            var info = Parts.Info(TechState.KindOf(p.What));
            float wide = 0.4f * Mathf.Max(info.SizeX, info.SizeZ);
            for (int k = 0; k < most && k <= share * most; k++)
            {
                // A ring first, then a smaller ring on top, then the last few in the middle.
                int layer = k < 7 ? 0 : k < 11 ? 1 : 2;
                float ang = k * 2f * Mathf.PI / (layer == 0 ? 7 : 4), r = wide * (layer == 0 ? 1f : layer == 1 ? 0.5f : 0f);
                float grey = 0.42f + 0.05f * (k % 4);
                Stone(world, p.X + Mathf.Cos(ang) * r, p.Z + Mathf.Sin(ang) * r, 0.07f * layer, 0.15f, k * 53f, new Color(grey, grey * 0.96f, grey * 0.9f));
            }
        }

        /// <summary>
        /// Small lights that drift from one frog of the Hush to the next. At most eight frogs and five
        /// lights each, all in one draw call, so it costs next to nothing.
        /// </summary>
        private void AddHush(World world, float t)
        {
            var hush = world.Future.Hush;
            var a = world.Agents;
            var glow = new Color(0.62f, 0.95f, 1f);
            int n = Mathf.Min(8, hush.Count);
            for (int k = 0; k < (n == 2 ? 1 : n); k++)
            {
                int i = a.IndexOf(hush[k]), j = a.IndexOf(hush[(k + 1) % n]);
                if (i < 0 || j < 0) continue;
                Vector3 from = RenderClock.PositionOf(a, i), to = RenderClock.PositionOf(a, j);
                from.y += 0.25f;
                to.y += 0.25f;
                float high = 0.25f + 0.12f * Vector3.Distance(from, to);
                for (int m = 0; m < 5; m++)
                {
                    float along = Mathf.Repeat(t * 0.08f + m / 5f, 1f), arc = Mathf.Sin(along * Mathf.PI);
                    var at = Vector3.Lerp(from, to, along) + Vector3.up * (high * arc + 0.03f * Mathf.Sin(t * 1.7f + m * 2f + k));
                    if (!ViewCulling.Visible(at, 0.05f)) continue;
                    Add(Part.FarBall, glow, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * (0.012f + 0.022f * arc)));
                }
            }
        }

        private void Stone(World world, float x, float z, float up, float size, float turn, Color colour)
        {
            if (Mathf.Abs(x) > world.HalfSizeX - 0.05f || Mathf.Abs(z) > world.HalfSizeZ - 0.05f || world.Terrain.IsWater(x, z)) return;
            var at = new Vector3(x, world.Terrain.HeightAt(x, z) + up + 0.25f * size, z);
            if (!ViewCulling.Visible(at, size)) return;
            Add(Part.FarBall, colour, Matrix4x4.TRS(at, Quaternion.Euler(0f, turn, 0f), new Vector3(size, size * 0.65f, size * 0.8f)));
        }

        private void DrawTadpole(AgentStore a, int i, Vector3 pos, float size, float t, float dt)
        {
            var anim = AnimOf(a.Id[i]);
            var look = FrogSkin.Tadpole(a.Id[i]);
            var colour = ToColor(look.Back);
            _current = Vectors(look);
            float speed = Mathf.Sqrt(a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i]);
            var root = Matrix4x4.TRS(pos + Vector3.up * size * 0.3f, Facing(anim, a, i, dt, TadpoleTurnRate), Vector3.one * size);
            Skin(Part.Ball, SkinTadpole, colour, root * Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.7f, 0.55f, 0.9f)));
            // Three pieces of tail, each bending a little more than the one before, so a wave runs down it.
            var joint = new Vector3(0f, 0f, -0.35f);
            float yaw = 0f;
            for (int k = 0; k < 3; k++)
            {
                yaw += FrogMoves.TailSwish(t, a.Id[i], k / 2f, speed);
                var turn = Quaternion.Euler(0f, yaw, 0f);
                float len = 0.45f - 0.08f * k, tall = 0.55f - 0.12f * k;
                Skin(Part.Tail, SkinTadpole, colour * 1.15f, root * Matrix4x4.TRS(joint, turn, new Vector3(1f, tall, len)));
                joint += turn * new Vector3(0f, 0f, -len);
            }
        }

        private void DrawFrog(World world, AgentStore a, int i, FrogSpecies sp, Vector3 pos, float size, float t, float dt)
        {
            int id = a.Id[i];
            var genes = a.Genes[i];
            ushort muts = genes.Visible;
            bool longLegs = Mutations.Shows(muts, Mutation.LongLegs), stubby = Mutations.Shows(muts, Mutation.StubbyLegs);
            float legScale = longLegs ? 1.4f : stubby ? 0.65f : 1f;
            float legThick = stubby ? 1.35f : longLegs ? 0.85f : 1f;
            float speed = Mathf.Sqrt(a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i]);
            var goal = a.Goal[i];
            bool riding = a.RidePart[i] != 0;
            // Up on a wall it hops along as on the ground, but the simulation says how high it is.
            bool onWall = riding && a == world.Agents && WallWalks.IsWalking(world, i);
            bool climbing = onWall && speed < 1f && a.PosY[i] - a.PrevY[i] > 0.7f * speed / MovementSystem.Rate && speed > 0.03f;

            var anim = AnimOf(id);
            float depth = world.Terrain.WaterDepthAt(pos.x, pos.z);
            anim.Swimming = !riding && depth > size * 0.3f;

            // Alternative reality: some frogs walk on their back legs (see TechState). Getting up and down is eased.
            bool upright = a == world.Agents && !anim.Swimming && FrogMoves.StandsUp(world, i);
            anim.Upright = Mathf.MoveTowards(anim.Upright, upright ? 1f : 0f, dt * 3f);
            float up = Mathf.SmoothStep(0f, 1f, anim.Upright);

            // Move through the hop (or kick) by the distance covered; a frog that stops finishes its hop first.
            float hopLength = size * FrogMoves.HopLength * (anim.Swimming ? 0.5f : legScale) * (upright ? FrogMoves.StrideLength / FrogMoves.HopLength : 1f);
            if (speed > 0.03f) anim.Phase += speed * dt / Mathf.Max(0.01f, hopLength);
            else if (anim.Phase > 0f) anim.Phase += dt * 2.5f;
            if (anim.Phase >= 1f) anim.Phase = speed > 0.03f ? anim.Phase - Mathf.Floor(anim.Phase) : 0f;

            // A frog on its way to its favourite resting spot is still awake: it hops there, then dozes.
            bool dozing = goal == Goal.Sleep && speed < 0.03f;
            FrogPose pose;
            if (climbing) pose = new FrogPose { Pitch = -70f, Reach = 0.5f + 0.5f * Mathf.Sin(t * 9f + id), Stretch = 0.3f, Lift = 0.2f }; // hand over hand up the side
            else if (onWall) pose = speed > 1.5f ? FrogMoves.Hop(0.3f) : FrogMoves.Hop(anim.Phase);
            else if (riding) pose = speed > 2.2f ? FrogMoves.Hop(0.3f) : FrogMoves.Sitting;
            else if (anim.Swimming) pose = FrogMoves.Swim(speed > 0.03f ? anim.Phase : 0f);
            else if (dozing) pose = FrogMoves.Sleeping;
            else if (goal == Goal.Hide && a.Alarm[i] > 0f) pose = Alarm.Unken(a, i) ? FrogMoves.Unken
                : Alarm.Showing(a, i, Defence.PlayDead) ? FrogMoves.PlayingDead
                : Alarm.Showing(a, i, Defence.PuffUp) ? FrogMoves.PuffedUp : FrogMoves.Frozen;
            else if (goal == Goal.Escape && speed < 0.01f) pose = new FrogPose { Pitch = -70f, Reach = 1f, Stretch = 0.3f, Lift = 0.25f + 0.1f * Mathf.Abs(Mathf.Sin(t * 5f + id)) };
            else pose = upright ? FrogMoves.Sitting : FrogMoves.Hop(anim.Phase);
            bool hopping = !riding && !anim.Swimming && !dozing && !upright && !(goal == Goal.Escape && speed < 0.01f);
            anim.Hopping = hopping && speed > 0.03f;
            if (hopping) pose.Lift *= legScale; // long legs fly further, so they fly higher too

            anim.Roll = Mathf.MoveTowards(anim.Roll, pose.Roll, dt * 400f);
            anim.Puff = SmoothMotion.Ease(anim.Puff, pose.Puff, dt, 6f);

            anim.Walk = SmoothMotion.Ease(anim.Walk, speed > 0.03f ? 1f : 0f, dt, 8f);
            if (up > 0f)
            {
                // Tipped back over its hips, which are as high as its legs are long.
                pose.Pitch = Mathf.Lerp(pose.Pitch, FrogMoves.UprightPitch, up);
                pose.Lift = Mathf.Lerp(pose.Lift, (FrogMoves.UprightHips(anim.Phase, anim.Walk, legScale) - HipRise) / 1.3f, up);
            }

            // Hops travel through the air: the frog surges ahead while airborne and waits in the
            // crouch, while the simulation moves it at a steady speed. The two meet between hops.
            float lead = hopping && speed > 0.03f ? SmoothMotion.HopLead(anim.Phase) * hopLength / speed : 0f;
            float rate = speed > 0.03f ? 30f : 6f;
            anim.LeadX = riding ? 0f : SmoothMotion.Ease(anim.LeadX, a.VelX[i] * lead, dt, rate);
            anim.LeadZ = riding ? 0f : SmoothMotion.Ease(anim.LeadZ, a.VelZ[i] * lead, dt, rate);
            if (anim.LeadX != 0f || anim.LeadZ != 0f)
            {
                pos.x += anim.LeadX;
                pos.z += anim.LeadZ;
                pos.x = Mathf.Clamp(pos.x, -world.HalfSizeX, world.HalfSizeX);
                pos.z = Mathf.Clamp(pos.z, -world.HalfSizeZ, world.HalfSizeZ);
            }
            // A racer hops over what is on the course, and the derby knows how high.
            bool racer = a != world.Agents || id == world.Derby.RacingId;
            if (!riding && !racer) pos.y = MovementSystem.SurfaceHeight(world, pos.x, pos.z);
            else if (riding && RiderInLift(world, a.RidePart[i], out float floor)) pos.y = floor;

            // In a band that is playing: bob along to the beat (the singer's throat swells with it too).
            float singing = 0f;
            if (riding && Gatherings.PlayingAt(world, i, out var gig, out var gigState) && gigState.Playing)
            {
                if (Playground.InfoOf(gig.Kind).Band)
                {
                    float pulse = Gatherings.Pulse(gigState, out _, out _);
                    pose.Lift += 0.05f * pulse;
                    pose.Pitch -= 10f * pulse;
                    if (gig.Kind == PartKind.Microphone) singing = 0.35f + 0.65f * pulse;
                }
                else pose.Pitch -= 4f * Mathf.Abs(Mathf.Sin(t * 6f + id)); // keen, watching the ball
            }

            // The frog's own space: uniform size, turned to face where it is going and tipped about the hips.
            float y = pos.y + pose.Lift * size * 1.3f;
            if (anim.Swimming) y = world.Terrain.WaterLevel - size * 0.12f;
            // Alternative reality: a sparked frog sitting still now and then turns to look straight back at you.
            var cam = !riding && !anim.Swimming && speed < 0.01f && !dozing && anim.HasHeading
                && Mutations.Shows(muts, Mutation.Spark) && FrogMoves.LooksAtYou(t, id) ? Camera.main : null;
            Quaternion facing;
            if (cam != null)
            {
                var cp = cam.transform.position;
                float want = SmoothMotion.Heading(cp.x - pos.x, cp.z - pos.z);
                anim.Heading = SmoothMotion.TurnToward(anim.Heading, want, dt, TurnRate);
                facing = Quaternion.Euler(0f, anim.Heading, 0f);
            }
            else facing = Facing(anim, a, i, dt, riding ? RideTurnRate : anim.Swimming ? SwimTurnRate : TurnRate);
            if (riding && speed > 2.2f) facing *= Quaternion.Euler(t * 720f + id * 37f, 0f, 0f);

            // Phase 8 part 6: a frog sitting on a slope (or a sloping part) leans to lie along it.
            float planted = hopping ? Mathf.Clamp01(1f - pose.Lift * 8f) : (riding || anim.Swimming || up > 0f ? 0f : 1f);
            bool near = ViewCulling.PixelsAcross(new Vector3(pos.x, pos.y, pos.z), size * 1.3f) >= SimplerBelowPixels;
            float wantPitch = 0f, wantRoll = 0f;
            if (near && planted > 0f)
            {
                var fwd = facing * Vector3.forward;
                var right = facing * Vector3.right;
                float span = size * 0.45f;
                FrogBody.GroundTilt(MovementSystem.SurfaceHeight(world, pos.x + fwd.x * span, pos.z + fwd.z * span),
                    MovementSystem.SurfaceHeight(world, pos.x - fwd.x * span, pos.z - fwd.z * span),
                    MovementSystem.SurfaceHeight(world, pos.x - right.x * span, pos.z - right.z * span),
                    MovementSystem.SurfaceHeight(world, pos.x + right.x * span, pos.z + right.z * span),
                    2f * span, out wantPitch, out wantRoll);
                wantPitch *= planted;
                wantRoll *= planted;
            }
            anim.TiltPitch = SmoothMotion.Ease(anim.TiltPitch, wantPitch, dt, 8f);
            anim.TiltRoll = SmoothMotion.Ease(anim.TiltRoll, wantRoll, dt, 8f);
            if (anim.TiltPitch != 0f || anim.TiltRoll != 0f) facing *= Quaternion.Euler(anim.TiltPitch, 0f, anim.TiltRoll);

            // Squish: bumping into the glass, or landing from a hop, squashes the body and it springs back.
            anim.SquishCooldown -= dt;
            if (!riding && !anim.Swimming && anim.SquishCooldown <= 0f
                && FrogBody.AgainstGlass(world.HalfSizeX, world.HalfSizeZ, a.PosX[i], a.PosZ[i], a.VelX[i], a.VelZ[i], size, out float gnx, out float gnz, out float push))
            {
                anim.SquishAlong = new Vector3(gnx, 0f, gnz);
                anim.SquishSpeed = Mathf.Min(9f, 3f + 25f * push);
                anim.SquishCooldown = 1.2f;
            }
            else if (hopping && anim.Squish == 0f && anim.Phase > FrogMoves.AirShare && anim.Phase < FrogMoves.AirShare + 0.08f && anim.SquishCooldown <= 0f)
            {
                anim.SquishAlong = Vector3.up;
                anim.SquishSpeed = 2.5f;
                anim.SquishCooldown = 0.3f;
            }
            FrogBody.SquishStep(ref anim.Squish, ref anim.SquishSpeed, dt);

            var root = Matrix4x4.TRS(new Vector3(pos.x, y, pos.z), facing, Vector3.one * size)
                * Matrix4x4.Translate(new Vector3(0f, 0f, -0.35f)) * Matrix4x4.Rotate(Quaternion.Euler(pose.Pitch, 0f, 0f)) * Matrix4x4.Translate(new Vector3(0f, 0f, 0.35f));
            if (anim.Roll > 0f) // over onto its back, turning about the middle of the body
                root *= Matrix4x4.Translate(new Vector3(0f, 0.2f, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, anim.Roll)) * Matrix4x4.Translate(new Vector3(0f, -0.2f, 0f));

            // Body: breathing, plumper when carrying eggs, flatter and wider for toads.
            bool toad = !sp.LikesPerches;
            float breath = FrogMoves.Breath(t, id);
            float width = breath * (a.MateId[i] != 0 ? 1.15f : 1f) * (toad ? 1.08f : 1f) * sp.Girth * (1f + anim.Puff);
            float height = 0.6f * breath * (1f - pose.Squash) * (a.MateId[i] != 0 ? 1.1f : 1f) * (toad ? 0.88f : 1f) * (1f + anim.Puff);
            var bodyCentre = new Vector3(0f, 0.2f * (1f - pose.Squash * 0.5f), 0f);
            // Far away, a frog is a few pixels across: it is drawn with fewer, simpler pieces
            // (500 frogs in full detail cost a laptop 11 ms a frame). Close up, nothing changes.
            float pixels = ViewCulling.PixelsAcross(new Vector3(pos.x, y, pos.z), size * 1.3f);
            var detail = pixels >= SimplerBelowPixels ? Detail.Full : pixels >= TinyBelowPixels ? Detail.Simple : Detail.Tiny;
            if (detail != Detail.Full) Simpler++;
            var body = root * Matrix4x4.TRS(bodyCentre, Quaternion.identity, new Vector3(width, height, 1.3f));
            if (anim.Squish != 0f)
            {
                // Squashed along the bump, bulging the other ways (the volume stays about the same).
                var along = Quaternion.Inverse(facing) * anim.SquishAlong;
                body = root * Matrix4x4.Translate(bodyCentre) * Squash(along, anim.Squish) * Matrix4x4.Scale(new Vector3(width, height, 1.3f));
            }
            bool elder = a.Stage[i] == LifeStage.Elder;
            var look = FrogSkin.For(sp, genes, id, elder);
            // Wet skin is glossy, dry skin dull (worked out twice a second, eased every frame).
            anim.WetTimer -= dt;
            if (anim.WetTimer <= 0f || anim.Wet < 0f)
            {
                anim.WetTimer = 0.5f;
                MicroClimate.OfAgent(world, a, i, out _, out float damp);
                anim.WetTarget = FrogBody.WetTarget(damp, Rain.At(world, a.PosX[i], a.PosZ[i]), SurfaceWater.WetAt(world, a.PosX[i], a.PosZ[i]), a.Thirst[i], anim.Swimming);
                if (anim.Wet < 0f) anim.Wet = anim.WetTarget;
            }
            anim.Wet = FrogBody.EaseWet(anim.Wet, anim.WetTarget, dt);
            FrogBody.ApplyWet(ref look, anim.Wet);
            _current = Vectors(look);
            var skin = ToColor(look.Back);
            var legSkin = skin * 0.9f;
            var belly = ToColor(look.Belly);
            Skin(detail == Detail.Full ? Part.Body : Part.FarBody, SkinBody, skin, body);
            Vector3 OnBody(float bx, float by, float bz) => bodyCentre + new Vector3(bx * width, by * height, bz * 1.3f);

            // Eyes: big round eyes on top of the head, looking out to each side.
            var iris = ToColor(look.Iris);
            float eye = Mutations.Shows(muts, Mutation.GiantEyes) ? 0.36f : 0.24f;
            // A startled frog stares wide-eyed (red-eyed tree frogs flash their eyes open in a fright).
            float open = pose.Roll > 0f ? 0.12f : goal == Goal.Hide && a.Alarm[i] > 0f ? 1f : dozing ? 0.12f : Mathf.Max(0.12f, FrogMoves.EyesOpen(t, id));
            for (int side = -1; side <= 1; side += 2)
            {
                var c = OnBody(0.25f * side, 0.27f, 0.3f);
                var gaze = new Vector3(0.8f * side, 0.25f, 0.55f).normalized;
                if (detail != Detail.Full)
                {
                    // A dot of eye colour (or skin, shut) is all that shows from far away.
                    Add(Part.FarBall, open <= 0.5f ? skin : iris, root * Matrix4x4.TRS(c, Quaternion.identity, new Vector3(eye, eye * Mathf.Max(0.3f, open), eye)));
                    continue;
                }
                if (Detailed)
                {
                    // One ball whose +Z looks out; the shader paints the iris, the pupil and the wet glint.
                    _eyes.Items.Add(root * Matrix4x4.TRS(c, Quaternion.LookRotation(gaze, Vector3.up), new Vector3(eye, eye * open, eye)));
                    _eyes.Iris.Add(Linear(iris, look.PupilShape));
                    _eyes.Skin.Add(Linear(skin, look.Seed));
                }
                else
                {
                    Add(Part.Ball, iris, root * Matrix4x4.TRS(c, Quaternion.identity, new Vector3(eye, eye * open, eye)));
                    if (open > 0.5f)
                        Add(Part.Ball, Color.black, root * Matrix4x4.TRS(c + gaze * eye * 0.42f, Quaternion.LookRotation(gaze), new Vector3(eye * 0.55f, eye * 0.28f * open, eye * 0.18f)));
                }
                if (open <= 0.5f)
                {
                    // Shut: a lid of skin over the eye.
                    Add(Part.Ball, skin, root * Matrix4x4.TRS(c + Vector3.up * eye * 0.05f, Quaternion.identity, new Vector3(eye * 1.04f, eye * 0.3f, eye * 1.04f)));
                }
            }

            if (detail == Detail.Tiny) return; // a dot of a frog: body and eyes only

            // Horned frogs: a fleshy point of skin over each eye.
            if (look.Horns > 0.05f && detail == Detail.Full)
                for (int side = -1; side <= 1; side += 2)
                    Skin(Part.Horn, SkinFoot, legSkin, root * Matrix4x4.TRS(OnBody(0.26f * side, 0.27f, 0.29f) + new Vector3(0.02f * side, eye * 0.3f, -0.03f),
                        Quaternion.Euler(-12f, 0f, -22f * side) * Quaternion.Euler(-90f, 0f, 0f), new Vector3(0.24f, 0.19f, 0.14f + 0.1f * look.Horns)));

            // Alternative reality: stripes in its faction's colour (see FactionState). Far away, just the middles.
            // Sheen Pets' racers have ids of their own store, so only the tank's frogs are looked up.
            var faction = a == world.Agents ? world.Factions.Of(id) : null;
            if (faction != null)
            {
                var paint = GameHud.FactionColour(faction);
                var marks = FactionMarks.Of(world.Factions.RoleOf(id));
                for (int k = 0; k < marks.Length; k += detail == Detail.Full ? 1 : FactionMarks.PerStripe)
                {
                    var o = marks[k];
                    var turn = Quaternion.LookRotation(new Vector3(o.Along.X, o.Along.Y, o.Along.Z), new Vector3(o.Up.X, o.Up.Y, o.Up.Z));
                    Add(detail == Detail.Full ? Part.Ball : Part.FarBall, paint, root * Matrix4x4.TRS(OnBody(o.At.X, o.At.Y, o.At.Z), turn, new Vector3(o.Size.X, o.Size.Y, o.Size.Z)));
                }
            }

            // Alternative reality: what the frog made itself to wear (see CultureState).
            if (world.Culture.Dressed.TryGetValue(id, out var outfit))
            {
                var dye = new Color(outfit.R / 255f, outfit.G / 255f, outfit.B / 255f);
                foreach (var o in FrogOutfits.Of(outfit.Wear))
                {
                    var turn = Quaternion.LookRotation(new Vector3(o.Along.X, o.Along.Y, o.Along.Z), new Vector3(o.Up.X, o.Up.Y, o.Up.Z));
                    Add(detail == Detail.Full ? Part.Ball : Part.FarBall, dye * o.Shade,
                        root * Matrix4x4.TRS(OnBody(o.At.X, o.At.Y, o.At.Z), turn, new Vector3(o.Size.X, o.Size.Y, o.Size.Z)));
                }
            }

            // Back legs: thigh, shin and a webbed foot, folding under the body or stretching out.
            bool full = detail == Detail.Full;
            var footMesh = sp.LikesPerches ? Part.FootTree : Part.FootToad;
            bool claws = Mutations.Shows(muts, Mutation.Claws);
            var clawColour = new Color(0.12f, 0.1f, 0.08f);
            for (int side = -1; side <= 1; side += 2)
            {
                var hip = OnBody(0.33f * side, -0.1f, -0.32f);
                var d1 = LegDirection(ThighFolded, ThighOut, ThighKick, pose, side);
                var d2 = LegDirection(ShinFolded, ShinOut, ShinKick, pose, side);
                var d3 = LegDirection(FootFolded, FootOut, FootKick, pose, side);
                if (up > 0f)
                {
                    FrogMoves.UprightLeg(anim.Phase, side, anim.Walk, out var thigh, out var shin, out var foot);
                    d1 = Vector3.Slerp(d1, Standing(thigh, side, pose.Pitch), up);
                    d2 = Vector3.Slerp(d2, Standing(shin, side, pose.Pitch), up);
                    d3 = Vector3.Slerp(d3, Standing(foot, side, pose.Pitch), up);
                }
                var knee = Leg(root, hip, d1, 0.42f * legScale, 0.2f * legThick, legSkin);
                var ankle = Leg(root, knee, d2, 0.42f * legScale, 0.14f * legThick, legSkin);
                if (!full) continue;
                Skin(footMesh, SkinFoot, legSkin, root * Matrix4x4.TRS(ankle, Turn(d3), new Vector3(0.32f * legThick, 0.6f, 0.38f * legScale)));
                if (claws) Bone(root, ankle + d3 * 0.38f * legScale, d3, 0.12f, 0.05f, clawColour);
            }
            // Front legs: prop the body up when sitting, reach forward to land.
            float reach = pose.Reach;
            bool behind = anim.Walk < 0.5f && id % 3 == 0; // some stand with their hands behind their backs
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = OnBody(0.3f * side, -0.18f, 0.3f);
                if (!full)
                {
                    // One straight prop from shoulder to the ground (or reaching forward to land).
                    var prop = Mirror(Vector3.Slerp(Vector3.Slerp(ArmProp, ForearmProp, 0.5f), ArmReach, reach), side);
                    if (up > 0f)
                    {
                        FrogMoves.UprightArm(anim.Phase, side, anim.Walk, behind, out var arm, out _);
                        prop = Vector3.Slerp(prop, Standing(arm, side, pose.Pitch), up);
                    }
                    Leg(root, shoulder, prop, (0.22f + 0.12f * up) * legScale, 0.1f * legThick, legSkin);
                    continue;
                }
                var d1 = Mirror(Vector3.Slerp(ArmProp, ArmReach, reach), side);
                var d2 = Mirror(Vector3.Slerp(ForearmProp, ForearmReach, reach), side);
                var d3 = Mirror(Vector3.Slerp(HandProp, HandReach, reach), side);
                float upperArm = (0.12f + 0.07f * up) * legScale, forearm = (0.1f + 0.07f * up) * legScale;
                if (planted > 0.5f && anim.Roll < 1f && reach < 0.3f && PlantHand(world, root, shoulder, shoulder + d1 * upperArm + d2 * forearm, upperArm, forearm, side, out var ikElbow, out var ikWrist))
                {
                    // Phase 8 part 6: the hand reaches down (or folds up) to rest on what is under it.
                    d1 = (ikElbow - shoulder).normalized;
                    d2 = (ikWrist - ikElbow).normalized;
                }
                if (up > 0f)
                {
                    FrogMoves.UprightArm(anim.Phase, side, anim.Walk, behind, out var arm, out var lower);
                    d1 = Vector3.Slerp(d1, Standing(arm, side, pose.Pitch), up);
                    d2 = Vector3.Slerp(d2, Standing(lower, side, pose.Pitch), up);
                    d3 = Vector3.Slerp(d3, d2, up);
                }
                var elbow = Leg(root, shoulder, d1, upperArm, 0.11f * legThick, legSkin);
                var wrist = Leg(root, elbow, d2, forearm, 0.09f * legThick, legSkin);
                Skin(footMesh, SkinFoot, legSkin, root * Matrix4x4.TRS(wrist, Turn(d3), new Vector3(0.18f * legThick, 0.5f, 0.17f)));
                if (claws) Bone(root, wrist + d3 * 0.17f, d3, 0.08f, 0.04f, clawColour);
            }

            // Teeth: two goofy front teeth over the bottom lip (too small to see from far away).
            if (full && Mutations.Shows(muts, Mutation.Teeth))
            {
                var white = new Color(0.97f, 0.96f, 0.9f);
                for (int side = -1; side <= 1; side += 2)
                    Add(Part.Ball, white, root * Matrix4x4.TRS(OnBody(0.07f * side, -0.18f, 0.47f), Quaternion.identity, new Vector3(0.07f, 0.13f, 0.05f)));
            }

            // The throat sac: swells with each note while a male calls (much bigger with the Loud call mutation).
            bool loud = Mutations.Shows(muts, Mutation.LoudCall);
            float throat = Mathf.Max(Audio != null ? Audio.ThroatOf(id) : 0f, singing);
            if ((a.Sex[i] == Sex.Male || singing > 0f) && (throat > 0.02f || loud))
            {
                float s = loud ? 0.3f + 0.45f * throat : 0.12f + 0.3f * throat;
                var sac = Color.Lerp(belly, Color.white, 0.35f);
                Add(Part.Ball, sac, root * Matrix4x4.TRS(OnBody(0f, -0.28f, 0.33f), Quaternion.identity, new Vector3(s * 1.1f, s, s)));
            }

            // The tongue shoots out at an insect, overshoots, sticks and reels back in (Phase 8 part 6).
            float sinceStrike = sp.StrikeCooldown - a.Cooldown[i];
            if (goal == Goal.Eat && a.Cooldown[i] > 0f && sinceStrike < FrogBody.TongueSeconds)
            {
                if (!anim.HasTongueTarget)
                {
                    int prey = a.TargetId[i] != 0 ? a.IndexOf(a.TargetId[i]) : -1;
                    var ahead = root.MultiplyPoint3x4(OnBody(0f, -0.08f, 0.48f) + new Vector3(0f, -0.05f, 1f) * (sp.TongueReach / Mathf.Max(0.01f, size)));
                    anim.TongueTarget = prey >= 0 && a.Kind[prey] == AgentKind.Insect ? new Vector3(a.PosX[prey], a.PosY[prey] + 0.02f, a.PosZ[prey])
                        : a.TargetId[i] == BrainSystem.FlyPatch ? ahead + Vector3.up * 0.06f : ahead; // fruit flies hang in the air
                    anim.HasTongueTarget = true;
                }
                float share = FrogBody.TongueOut(sinceStrike);
                if (share > 0.02f && full) DrawTongue(root, OnBody(0f, -0.08f, 0.48f), root.inverse.MultiplyPoint3x4(anim.TongueTarget), share, Mathf.Sin(t * 40f + id));
            }
            else anim.HasTongueTarget = false;
        }

        private readonly V3[] _tongue = new V3[FrogBody.TonguePoints];
        private static readonly Color TonguePink = new Color(0.9f, 0.45f, 0.5f);

        /// <summary>The tongue as a short chain of bones from the mouth, with a sticky pad on the tip.</summary>
        private void DrawTongue(Matrix4x4 root, Vector3 mouth, Vector3 target, float share, float wobble)
        {
            FrogBody.Tongue(new V3(mouth.x, mouth.y, mouth.z), new V3(target.x, target.y, target.z), share, wobble, _tongue);
            for (int k = 0; k + 1 < _tongue.Length; k++)
            {
                var from = new Vector3(_tongue[k].X, _tongue[k].Y, _tongue[k].Z);
                var to = new Vector3(_tongue[k + 1].X, _tongue[k + 1].Y, _tongue[k + 1].Z);
                float len = (to - from).magnitude;
                if (len < 1e-4f) continue;
                Bone(root, from, (to - from) / len, len, 0.08f - 0.02f * k / _tongue.Length, TonguePink);
            }
            var tip = _tongue[_tongue.Length - 1];
            Add(Part.Ball, TonguePink, root * Matrix4x4.TRS(new Vector3(tip.X, tip.Y, tip.Z), Quaternion.identity, Vector3.one * 0.13f));
        }

        /// <summary>
        /// Two-bone reach for a front leg (Phase 8 part 6): finds the ground (or part) under where the
        /// hand would be and bends the arm so the hand rests on it. False if it is too far to reach.
        /// </summary>
        private static bool PlantHand(World world, Matrix4x4 root, Vector3 shoulder, Vector3 hand, float upper, float lower, int side,
                                      out Vector3 elbow, out Vector3 wrist)
        {
            elbow = wrist = Vector3.zero;
            var handWorld = root.MultiplyPoint3x4(hand);
            float ground = MovementSystem.SurfaceHeight(world, handWorld.x, handWorld.z);
            var target = root.inverse.MultiplyPoint3x4(new Vector3(handWorld.x, ground, handWorld.z));
            if ((target - hand).sqrMagnitude > (upper + lower) * (upper + lower)) return false;
            // Elbows bend backwards and out, as a frog's do.
            var hint = new V3(0.6f * side, 0f, -1f);
            FrogBody.TwoBone(new V3(shoulder.x, shoulder.y, shoulder.z), new V3(target.x, target.y, target.z), upper, lower, hint, out var j, out var e);
            elbow = new Vector3(j.X, j.Y, j.Z);
            wrist = new Vector3(e.X, e.Y, e.Z);
            return true;
        }

        /// <summary>A squash along one direction (unit, in the frog's space) with a bulge across it.</summary>
        private static Matrix4x4 Squash(Vector3 along, float amount)
        {
            float k = -0.45f * amount, bulge = 0.22f * amount;
            var m = Matrix4x4.identity;
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    float nn = along[r] * along[c];
                    m[r, c] = (r == c ? 1f + bulge : 0f) + (k - bulge) * nn;
                }
            return m;
        }

        /// <summary>How far above the root the hips of an upright frog are, in body lengths (see <see cref="FrogMoves.UprightPitch"/>).</summary>
        private const float HipRise = 0.03f;

        /// <summary>A direction given for an upright frog (+Y straight up), in the space of its tipped-back body.</summary>
        private static Vector3 Standing(V3 v, int side, float pitch) =>
            Quaternion.Euler(-pitch, 0f, 0f) * new Vector3(v.X * side, v.Y, v.Z);

        private static Vector3 Mirror(Vector3 v, int side) => new Vector3(v.x * side, v.y, v.z).normalized;

        private static Vector3 LegDirection(Vector3 folded, Vector3 stretched, Vector3 kick, FrogPose pose, int side)
        {
            var d = Vector3.Slerp(folded.normalized, stretched.normalized, pose.Stretch);
            d = Vector3.Slerp(d, kick.normalized, pose.Splay);
            return Mirror(d, side);
        }

        private static Quaternion Turn(Vector3 dir) =>
            Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.95f ? Vector3.forward : Vector3.up);

        /// <summary>Draws one bone from <paramref name="from"/> along <paramref name="dir"/> and returns where it ends.</summary>
        private Vector3 Bone(Matrix4x4 root, Vector3 from, Vector3 dir, float length, float thickness, Color colour)
        {
            Add(Part.Limb, colour, root * Matrix4x4.TRS(from, Turn(dir), new Vector3(thickness, thickness, length)));
            return from + dir * length;
        }

        /// <summary>A leg bone painted with the skin shader (crossbands, paler underneath).</summary>
        private Vector3 Leg(Matrix4x4 root, Vector3 from, Vector3 dir, float length, float thickness, Color colour)
        {
            Skin(Part.Limb, SkinLeg, colour, root * Matrix4x4.TRS(from, Turn(dir), new Vector3(thickness, thickness, length)));
            return from + dir * length;
        }

        /// <summary>Adds a piece of skin: to the skin shader's batch, or as a plain colour without it.</summary>
        private void Skin(Part part, float what, Color fallback, Matrix4x4 m)
        {
            if (!Detailed) { Add(part, fallback, m); return; }
            var b = _skin[(int)part];
            var v = _current;
            v.Mark.w = what;
            b.Items.Add(m);
            b.Looks.Add(v);
        }

        private void DrawSkin(SkinBatch b)
        {
            int count = b.Items.Count;
            for (int start = 0, chunk = 0; start < count; start += _batch.Length, chunk++)
            {
                int n = Mathf.Min(_batch.Length, count - start);
                for (int k = 0; k < n; k++)
                {
                    var v = b.Looks[start + k];
                    _batch[k] = b.Items[start + k];
                    _v0[k] = v.Back; _v1[k] = v.Mark; _v2[k] = v.Belly; _v3[k] = v.Pattern; _v4[k] = v.Toe; _v5[k] = v.Extra;
                }
                var mpb = Block(b.Blocks, chunk);
                mpb.SetVectorArray(BackId, _v0); mpb.SetVectorArray(MarkId, _v1); mpb.SetVectorArray(BellyId, _v2);
                mpb.SetVectorArray(PatternId, _v3); mpb.SetVectorArray(ToeId, _v4); mpb.SetVectorArray(ExtraId, _v5);
                Graphics.RenderMeshInstanced(new RenderParams(_skinMaterial) { matProps = mpb }, b.Mesh, 0, _batch, n);
            }
        }

        private void DrawEyes()
        {
            int count = _eyes.Items.Count;
            for (int start = 0, chunk = 0; start < count; start += _batch.Length, chunk++)
            {
                int n = Mathf.Min(_batch.Length, count - start);
                for (int k = 0; k < n; k++)
                {
                    _batch[k] = _eyes.Items[start + k];
                    _v0[k] = _eyes.Iris[start + k];
                    _v1[k] = _eyes.Skin[start + k];
                }
                var mpb = Block(_eyes.Blocks, chunk);
                mpb.SetVectorArray(IrisId, _v0);
                mpb.SetVectorArray(EyeSkinId, _v1);
                Graphics.RenderMeshInstanced(new RenderParams(_eyeMaterial) { matProps = mpb }, _eyes.Mesh, 0, _batch, n);
            }
        }

        private static MaterialPropertyBlock Block(List<MaterialPropertyBlock> pool, int k)
        {
            while (pool.Count <= k) pool.Add(new MaterialPropertyBlock());
            return pool[k];
        }

        private SkinVectors Vectors(in SkinLook look) => new SkinVectors
        {
            Back = Linear(ToColor(look.Back), look.Seed),
            Mark = Linear(ToColor(look.Mark), SkinBody),
            Belly = Linear(ToColor(look.Belly), look.Warts),
            Pattern = new Vector4(look.Spots, look.Blotches, look.Bars, look.Lip),
            Toe = Linear(ToColor(look.Toe), look.ToeTint),
            Extra = new Vector4(look.Gloss, look.Contrast, look.SpotSize, look.BandWidth),
        };

        private static Color ToColor(Rgb c) => new Color(c.R, c.G, c.B);

        /// <summary>Per-instance arrays reach the shader as they are, so colours must be made linear here.</summary>
        private Vector4 Linear(Color c, float w)
        {
            if (_linear) c = c.linear;
            return new Vector4(c.r, c.g, c.b, w);
        }

        private Anim AnimOf(int id)
        {
            if (!_anims.TryGetValue(id, out var anim)) { anim = new Anim(); _anims[id] = anim; }
            anim.SeenFrame = _frame;
            return anim;
        }

        /// <summary>
        /// Turns the frog smoothly towards the way it is going; one that stops keeps facing the way
        /// it was (a frog that has never moved gets its own direction instead of all facing one way).
        /// </summary>
        private static Quaternion Facing(Anim anim, AgentStore a, int i, float dt, float rate)
        {
            float vx = a.VelX[i], vz = a.VelZ[i];
            if (vx * vx + vz * vz > 1e-12f)
            {
                float target = SmoothMotion.Heading(vx, vz);
                anim.Heading = anim.HasHeading ? SmoothMotion.TurnToward(anim.Heading, target, dt, rate) : target;
                anim.HasHeading = true;
            }
            else if (!anim.HasHeading)
            {
                anim.Heading = (a.Id[i] * 137.5f) % 360f;
                anim.HasHeading = true;
            }
            return Quaternion.Euler(0f, anim.Heading, 0f);
        }

        /// <summary>
        /// A frog in an elevator stands on the car's floor, worked out for this very frame so it rides
        /// exactly with the car that PartView draws (the simulation only places it 30 times a second).
        /// </summary>
        private static bool RiderInLift(World world, int partId, out float floor)
        {
            floor = 0f;
            var p = world.Parts.Find(partId);
            if (p == null || !Playground.IsPiece(p.Kind) || !Playground.InfoOf(p.Kind).Elevator) return false;
            floor = world.Parts.BaseHeight(p, world.Terrain) + Playground.CarHeight(Playground.ElevatorPhase(world, p), p.Scale) + 0.05f;
            return true;
        }

        private void Add(Part part, Color c, Matrix4x4 m)
        {
            // Round the colour to 32 steps a channel so look-alike frogs share a batch.
            int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 31f), 0, 31);
            int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 31f), 0, 31);
            int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 31f), 0, 31);
            int key = (r | (g << 5) | (b << 10)) * (int)Part.Count + (int)part;
            if (!_batches.TryGetValue(key, out var batch))
            {
                batch = new ColourBatch { Colour = new MaterialPropertyBlock(), Mesh = _meshes[(int)part] };
                batch.Colour.SetColor(GameMaterials.ColourProperty, new Color(r / 31f, g / 31f, b / 31f));
                _batches[key] = batch;
            }
            batch.Items.Add(m);
        }

        private enum Detail { Full, Simple, Tiny }

        /// <summary>A frog looking smaller than this many pixels long is drawn simpler (no feet, claws or teeth, one bone per front leg).</summary>
        public const float SimplerBelowPixels = 28f;

        /// <summary>A frog looking smaller than this is drawn as just a body and two eyes.</summary>
        public const float TinyBelowPixels = 10f;

        /// <summary>Frogs drawn simpler last frame because they looked small (far away).</summary>
        public int Simpler { get; private set; }

        /// <summary>Frogs, tadpoles and eggs not drawn last frame because they were outside the camera's view.</summary>
        public int Skipped { get; private set; }

        /// <summary>How many separate things the last frame drew (for tests and the stats overlay).</summary>
        public int LastInstanceCount
        {
            get
            {
                int n = 0;
                foreach (var b in _batches.Values) n += b.Items.Count;
                foreach (var b in _skin) n += b.Items.Count;
                return n + _eyes.Items.Count;
            }
        }
    }
}
