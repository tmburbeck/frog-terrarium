using System.Collections.Generic;
using System.Threading.Tasks;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The game's background music. A <see cref="MusicDirector"/> decides when a piece plays and its
    /// mood (title, day, night, building, or electronic in Alternative reality); <see cref="ScoreComposer"/> writes the piece from the
    /// tank's seed, coloured by the season and the tank's biome, and <see cref="ScoreRenderer"/>
    /// turns it into sound on a background thread, so the game never stutters. Pieces fade in and
    /// out rather than cutting.
    ///
    /// It also reacts to the game (<see cref="MusicMoments"/>): a short flourish (a "sting") for a
    /// discovery, a quest step, a finished chapter or a milestone, and a quiet tension layer while
    /// the tank has a critical alert.
    ///
    /// The music is played flat (not from a place in the tank) through its own little mixer, so it
    /// can fade, cross over and dip under frog calls smoothly. It has its own Music slider in
    /// Settings, under the overall Volume. It keeps playing (a bit quieter) when the game is paused.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameMusic : MonoBehaviour
    {
        public SimulationRunner runner;
        public GameHud hud;
        public FrogAudio frogAudio;

        /// <summary>How far the music dips while a nearby frog calls (1 = not at all).</summary>
        public const float CallDip = 0.7f;
        /// <summary>Seconds the dip lasts after a call starts.</summary>
        public const float CallDipSeconds = 2.5f;
        /// <summary>How loud the tension layer is, compared with a piece.</summary>
        public const float TensionLevel = 0.45f;
        /// <summary>How far the piece dips while a sting plays.</summary>
        public const float StingDip = 0.45f;
        /// <summary>How loud a sting is, compared with a piece (it is short, so it needn't shout).</summary>
        public const float StingLevel = 0.7f;
        /// <summary>At most one sting this often (seconds), so a burst of good news is one flourish.</summary>
        public const float StingGap = 6f;

        private enum Kind { Piece, Sting, Tension }

        /// <summary>One sound being played (or fading out).</summary>
        private sealed class Track
        {
            public Kind Kind;
            public short[] Pcm;       // stereo, interleaved, at ScoreRenderer.SampleRate
            public double Position;   // in frames of the source
            public float Gain;        // now
            public float Target;      // where Gain is heading
            public float Fade = 1f / MusicDirector.FadeSeconds; // gain change per second
            public bool Loop;
            public bool Finished;
        }

        private static GameMusic _instance;
        private readonly List<Track> _tracks = new List<Track>();
        private readonly object _lock = new object();
        private MusicDirector _director;
        private readonly MusicMoments _moments = new MusicMoments();
        private World _world;
        private Track _current, _tension;
        private int _startedPiece;
        private Task<short[]> _rendering, _stingRender, _tensionRender;
        private int _renderingPiece;
        private Sting? _wantSting;
        private float _lastSting = -100f;
        private float _stingUntil = -1f;
        private readonly Dictionary<uint, short[]> _cache = new Dictionary<uint, short[]>();
        private AudioSource _source;
        private float _mixerStarted;
        private double _step;
        private int _outputRate = 48000; // read on the main thread: Unity's audio thread may not ask
        private volatile float _master, _pieceDip = 1f;
        // Where the two volumes above have got to (audio thread only): they glide, since a jump is heard as a pop.
        private float _masterNow, _pieceDipNow = 1f;
        /// <summary>How fast the music's volume glides when it dips or a slider moves (full volume per second).</summary>
        private const float Glide = 3f;
        private float _dipUntil = -1f;
        private int _seenCalls;

        /// <summary>Where the recorded instruments live (Resources/FrogTerrarium/Music/MusicBank.bytes).</summary>
        public const string BankResource = "FrogTerrarium/Music/MusicBank";
        private static MusicBank _bank;
        private static bool _bankTried;

        /// <summary>
        /// The recorded instruments (cut from the free GeneralUser GS bank), loaded the first time
        /// music is needed. If it is missing or broken the music falls back to the code-made piano.
        /// </summary>
        public static MusicBank Bank
        {
            get
            {
                if (_bankTried) return _bank;
                _bankTried = true;
                try
                {
                    var asset = Resources.Load<TextAsset>(BankResource);
                    if (asset != null) _bank = MusicBank.Read(asset.bytes);
                    if (asset != null) Resources.UnloadAsset(asset);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("Music bank could not be read, using the code-made piano: " + e.Message);
                    _bank = null;
                }
                return _bank;
            }
        }

        /// <summary>The director (for tests).</summary>
        public MusicDirector Director => _director;
        /// <summary>The piece that is playing now, if any (for tests and the debug overlay).</summary>
        public Score NowPlaying { get; private set; }
        /// <summary>How many pieces have been turned into sound since the game began (for tests).</summary>
        public int PiecesRendered { get; private set; }
        /// <summary>How many stings have played (for tests).</summary>
        public int StingsPlayed { get; private set; }
        /// <summary>The last sting that started.</summary>
        public Sting? LastSting { get; private set; }
        /// <summary>True while the tension layer is wanted (the tank has a critical alert).</summary>
        public bool Tense { get; private set; }
        /// <summary>True while a piece is being written and turned into sound.</summary>
        public bool Busy => _rendering != null;

        /// <summary>A little flourish for good news the menus noticed (research, a contract, an upgrade).</summary>
        public static void Cheer(Sting kind = Sting.Milestone)
        {
            if (_instance != null && (_instance._wantSting == null || kind < _instance._wantSting.Value)) _instance._wantSting = kind;
        }

        private void Awake()
        {
            _instance = this;
            var src = GetComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true; // the music carries on (quieter) while the game is paused
            src.loop = true;
            src.volume = 1f;
            src.priority = 0; // in a busy tank Unity drops the least important sounds: never this one
            _source = src;
            StartMixer();
            AudioSettings.OnAudioConfigurationChanged += OnAudioDeviceChanged;
        }

        /// <summary>A silent looping clip keeps the source running, so the mixer below is always called.</summary>
        private void StartMixer()
        {
            _mixerStarted = Time.unscaledTime;
            int rate = AudioSettings.outputSampleRate;
            lock (_lock)
            {
                _outputRate = rate > 0 ? rate : 48000;
                _step = ScoreRenderer.SampleRate / (double)_outputRate;
            }
            if (_source.clip != null) Destroy(_source.clip);
            _source.clip = AudioClip.Create("Music bed", 4096, 2, ScoreRenderer.SampleRate, false);
            _source.Play();
        }

        /// <summary>Headphones plugged in or out, or another speaker picked: Unity stops every sound, so start the music's mixer again.</summary>
        private void OnAudioDeviceChanged(bool deviceWasChanged) => StartMixer();

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            AudioSettings.OnAudioConfigurationChanged -= OnAudioDeviceChanged;
        }

        /// <summary>The cues the director listens to, read from the game.</summary>
        public MusicCues ReadCues()
        {
            var c = new MusicCues();
            if (runner == null || runner.Sim == null) return c;
            c.Title = hud != null && hud.ShowTitle;
            c.Night = runner.Sim.World.Night;
            c.Building = (hud != null && hud.ShowBuild) || FirstPersonCamera.Active;
            c.BandPlaying = frogAudio != null && frogAudio.GigsPlaying > 0;
            c.Paused = runner.Sim.TimeScale == 0f;
            c.Awake = runner.Sim.World.Awakening.On;
            c.Stage = runner.Sim.World.Awakening.Stage;
            return c;
        }

        /// <summary>The key of the music now (or the tank's own), so stings and tension fit with it.</summary>
        private int KeyNow => NowPlaying != null && NowPlaying.Mood != MusicMood.Title ? NowPlaying.Key : (int)(MusicDirector.Mix((uint)_world.Map.Seed, 77u) % 12u);

        private void Update()
        {
            // Whatever stopped it, the music must not stay silent (but a computer with no sound at all is only asked now and then).
            if (!_source.isPlaying && Time.unscaledTime - _mixerStarted > 1f) StartMixer();
            if (runner == null || runner.Sim == null) return;
            var world = runner.Sim.World;
            if (world != _world || _director == null)
            {
                // A new game or a load: the tank's own music, starting afresh.
                _world = world;
                _director = new MusicDirector(MusicDirector.Mix((uint)world.Map.Seed, (uint)(world.Map.Seed >> 32)));
                lock (_lock) foreach (var t in _tracks) { t.Target = 0f; t.Fade = 1f / MusicDirector.FadeSeconds; t.Loop = false; t.Kind = Kind.Piece; }
                _current = null;
                _tension = null;
                _tensionRender = null;
                NowPlaying = null;
                _startedPiece = 0;
                _moments.Reset();
                _wantSting = null;
            }

            var cues = ReadCues();
            _director.Update(Time.unscaledDeltaTime, cues);
            UpdatePieces(world, cues);
            UpdateMoments(world, cues);

            // Dip under a frog call that can be heard, and under a sting.
            if (frogAudio != null && frogAudio.AudibleCalls != _seenCalls)
            {
                _seenCalls = frogAudio.AudibleCalls;
                _dipUntil = Time.unscaledTime + CallDipSeconds;
            }
            float dip = Time.unscaledTime < _dipUntil ? CallDip : 1f;
            _master = GameSettings.Music * dip;
            _pieceDip = Time.unscaledTime < _stingUntil ? StingDip : 1f;

            lock (_lock) _tracks.RemoveAll(t => t.Finished && t != _current && t != _tension);
        }

        private void UpdatePieces(World world, MusicCues cues)
        {
            // A new piece: write and render it away from the main thread.
            if (_director.PieceNumber != _startedPiece && _director.Playing && _rendering == null)
            {
                _startedPiece = _director.PieceNumber;
                _renderingPiece = _startedPiece;
                var mood = _director.Mood;
                uint seed = _director.PieceSeed;
                // Coloured by the time of year, the tank's biome and the landmark set it is full of
                // (the title theme is always the same).
                var colour = mood == MusicMood.Title ? default : new MusicColour(RoomLooks.SeasonOf(System.DateTime.Now.Month), world.Map.Biome, ThemeSets.Dominant(world));
                var score = mood == MusicMood.Awakened ? ElectroComposer.Compose(_director.Style, seed, cues.Night > 0.5f) : ScoreComposer.Compose(mood, seed, colour);
                if (_cache.TryGetValue(seed, out var pcm)) StartPiece(score, pcm);
                else
                {
                    NowPlaying = score;
                    var bank = Bank; // loaded here, on the main thread
                    bool loop = _director.Loop; // the title theme goes round seamlessly
                    _rendering = Task.Run(() => loop ? ScoreRenderer.RenderLoop(score, ScoreRenderer.SampleRate, bank) : ScoreRenderer.Render(score, ScoreRenderer.SampleRate, bank));
                }
            }
            if (_rendering != null && _rendering.IsCompleted)
            {
                var task = _rendering;
                _rendering = null;
                if (task.Status == TaskStatus.RanToCompletion && _renderingPiece == _director.PieceNumber && _director.Playing)
                {
                    if (_director.Mood == MusicMood.Title) _cache[_director.PieceSeed] = task.Result;
                    StartPiece(NowPlaying, task.Result);
                }
                else if (task.IsFaulted)
                {
                    // Without this the director would wait for ever for a piece that never comes.
                    Debug.LogWarning("A piece of music could not be made, trying another soon: " + task.Exception?.GetBaseException().Message);
                    if (_renderingPiece == _director.PieceNumber) _director.PieceEnded();
                }
            }

            // Fade the current piece towards what the director wants; notice when it has ended.
            if (_current != null)
            {
                bool ended;
                lock (_lock) { _current.Target = _director.Level; ended = _current.Finished; }
                if (ended) { _current = null; _director.PieceEnded(); }
            }
            if (!_director.Playing && _current != null)
            {
                lock (_lock) _current.Target = 0f;
                _current = null;
            }
        }

        /// <summary>Stings for good moments, and the tension layer while the tank is in trouble.</summary>
        private void UpdateMoments(World world, MusicCues cues)
        {
            var found = _moments.Check(world);
            if (found.HasValue && (_wantSting == null || found.Value < _wantSting.Value)) _wantSting = found;
            if (cues.Title) _wantSting = null;

            if (_wantSting.HasValue && _stingRender == null && Time.unscaledTime - _lastSting >= StingGap)
            {
                var kind = _wantSting.Value;
                _wantSting = null;
                _lastSting = Time.unscaledTime;
                var score = ScoreComposer.ComposeSting(kind, KeyNow, (uint)(StingsPlayed + 1) * 2654435761u);
                var bank = Bank;
                LastSting = kind;
                _stingRender = Task.Run(() => ScoreRenderer.Render(score, ScoreRenderer.SampleRate, bank));
            }
            if (_stingRender != null && _stingRender.IsCompleted)
            {
                var task = _stingRender;
                _stingRender = null;
                if (task.Status == TaskStatus.RanToCompletion)
                {
                    StingsPlayed++;
                    var pcm = task.Result;
                    _stingUntil = Time.unscaledTime + pcm.Length / 2f / ScoreRenderer.SampleRate;
                    lock (_lock) _tracks.Add(new Track { Kind = Kind.Sting, Pcm = pcm, Gain = StingLevel, Target = StingLevel, Fade = 4f });
                }
            }

            Tense = !cues.Title && MusicMoments.Trouble(world);
            if (Tense && _tension == null && _tensionRender == null)
            {
                var score = ScoreComposer.ComposeTension(KeyNow, (uint)world.Map.Seed);
                var bank = Bank;
                _tensionRender = Task.Run(() => ScoreRenderer.Render(score, ScoreRenderer.SampleRate, bank, true));
            }
            if (_tensionRender != null && _tensionRender.IsCompleted)
            {
                var task = _tensionRender;
                _tensionRender = null;
                if (task.Status == TaskStatus.RanToCompletion)
                {
                    _tension = new Track { Kind = Kind.Tension, Pcm = task.Result, Loop = true, Fade = 1f / 4f };
                    lock (_lock) _tracks.Add(_tension);
                }
            }
            if (_tension != null)
            {
                // A band on stage, or a paused game, keep it quieter still. Its slow heartbeat would trip over
                // an electronic beat, so it only comes in between those pieces.
                bool beat = _director.Playing && _director.Mood == MusicMood.Awakened;
                float want = Tense && !beat ? TensionLevel * (cues.BandPlaying || cues.Paused ? 0.5f : 1f) : 0f;
                lock (_lock) _tension.Target = want;
            }
        }

        private void StartPiece(Score score, short[] pcm)
        {
            NowPlaying = score;
            PiecesRendered++;
            var t = new Track { Kind = Kind.Piece, Pcm = pcm, Gain = 0f, Target = _director.Level, Loop = _director.Loop };
            lock (_lock)
            {
                foreach (var old in _tracks) if (old.Kind == Kind.Piece) old.Target = 0f;
                _tracks.Add(t);
            }
            _current = t;
        }

        /// <summary>
        /// The little mixer: runs on Unity's audio thread, adding every track (stretched to the
        /// output's sample rate) with its own fading volume, then the Music slider.
        /// </summary>
        private void OnAudioFilterRead(float[] data, int channels)
        {
            float perSample = 1f / _outputRate;
            int samples = data.Length / channels;
            float reach = Glide * perSample * samples;
            float master = _masterNow, pieceDip = _pieceDipNow;
            _masterNow = Mathf.MoveTowards(master, _master, reach);
            _pieceDipNow = Mathf.MoveTowards(pieceDip, _pieceDip, reach);
            lock (_lock)
            {
                for (int k = 0; k < _tracks.Count; k++)
                {
                    var t = _tracks[k];
                    if (t.Finished) continue;
                    if (t.Kind == Kind.Tension && t.Gain <= 0f && t.Target <= 0f) continue; // resting, kept for later
                    var pcm = t.Pcm;
                    int frames = pcm.Length / 2;
                    double pos = t.Position;
                    float gain = t.Gain, target = t.Target, fadeStep = t.Fade * perSample;
                    bool piece = t.Kind == Kind.Piece;
                    float bus = master * (piece ? pieceDip : 1f);
                    float busStep = (_masterNow * (piece ? _pieceDipNow : 1f) - bus) / samples;
                    for (int i = 0; i < data.Length; i += channels)
                    {
                        if (gain < target) gain = Mathf.Min(target, gain + fadeStep);
                        else if (gain > target) gain = Mathf.Max(target, gain - fadeStep);
                        int a = (int)pos;
                        if (a + 1 >= frames)
                        {
                            if (t.Loop) { pos -= a; a = 0; }
                            else { t.Finished = true; break; }
                        }
                        float f = (float)(pos - a);
                        float l = (pcm[2 * a] + (pcm[2 * a + 2] - pcm[2 * a]) * f) * (1f / 32768f);
                        float r = (pcm[2 * a + 1] + (pcm[2 * a + 3] - pcm[2 * a + 1]) * f) * (1f / 32768f);
                        float g = gain * bus;
                        if (channels == 1) data[i] += (l + r) * 0.5f * g;
                        else { data[i] += l * g; data[i + 1] += r * g; }
                        pos += _step;
                        bus += busStep;
                    }
                    t.Position = pos;
                    t.Gain = gain;
                    // A piece or sting faded right out is done.
                    if (t.Kind != Kind.Tension && gain <= 0f && target <= 0f && pos > 0) t.Finished = true;
                }
            }
        }
    }
}
