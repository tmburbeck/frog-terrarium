using System.Collections.Generic;
using System.Threading.Tasks;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The game's background music. A <see cref="MusicDirector"/> decides when a piece plays and its
    /// mood (title, day, night, building); <see cref="ScoreComposer"/> writes the piece from the
    /// tank's seed, coloured by the season and the tank's biome, and <see cref="ScoreRenderer"/> turns it into sound on a background thread, so
    /// the game never stutters. Pieces fade in and out rather than cutting.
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

        /// <summary>One piece being played (or fading out).</summary>
        private sealed class Track
        {
            public short[] Pcm;       // stereo, interleaved, at ScoreRenderer.SampleRate
            public double Position;   // in frames of the source
            public float Gain;        // now
            public float Target;      // where Gain is heading
            public bool Loop;
            public bool Finished;
        }

        private readonly List<Track> _tracks = new List<Track>();
        private readonly object _lock = new object();
        private MusicDirector _director;
        private World _world;
        private Track _current;
        private int _startedPiece;
        private Task<short[]> _rendering;
        private int _renderingPiece;
        private readonly Dictionary<uint, short[]> _cache = new Dictionary<uint, short[]>();
        private double _step;
        private int _outputRate = 48000; // read on the main thread: Unity's audio thread may not ask
        private volatile float _master;
        private float _fadePerSecond = 1f / MusicDirector.FadeSeconds;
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
        /// <summary>True while a piece is being written and turned into sound.</summary>
        public bool Busy => _rendering != null;

        private void Awake()
        {
            var src = GetComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true; // the music carries on (quieter) while the game is paused
            src.loop = true;
            src.volume = 1f;
            // A silent looping clip keeps the source running, so the mixer below is always called.
            src.clip = AudioClip.Create("Music bed", 4096, 2, ScoreRenderer.SampleRate, false);
            src.Play();
            int rate = AudioSettings.outputSampleRate;
            _outputRate = rate > 0 ? rate : 48000;
            _step = ScoreRenderer.SampleRate / (double)_outputRate;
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
            return c;
        }

        private void Update()
        {
            if (runner == null || runner.Sim == null) return;
            var world = runner.Sim.World;
            if (world != _world || _director == null)
            {
                // A new game or a load: the tank's own music, starting afresh.
                _world = world;
                _director = new MusicDirector(MusicDirector.Mix((uint)world.Map.Seed, (uint)(world.Map.Seed >> 32)));
                FadeAll(MusicDirector.FadeSeconds);
                _current = null;
                NowPlaying = null;
                _startedPiece = 0;
            }

            var cues = ReadCues();
            _director.Update(Time.unscaledDeltaTime, cues);

            // A new piece: write and render it away from the main thread.
            if (_director.PieceNumber != _startedPiece && _director.Playing && _rendering == null)
            {
                _startedPiece = _director.PieceNumber;
                _renderingPiece = _startedPiece;
                var mood = _director.Mood;
                uint seed = _director.PieceSeed;
                // Coloured by the time of year and the tank's biome (the title theme is always the same).
                var colour = mood == MusicMood.Title ? default : new MusicColour(RoomLooks.SeasonOf(System.DateTime.Now.Month), world.Map.Biome);
                var score = ScoreComposer.Compose(mood, seed, colour);
                if (_cache.TryGetValue(seed, out var pcm)) StartTrack(score, pcm);
                else
                {
                    NowPlaying = score;
                    var bank = Bank; // loaded here, on the main thread
                    _rendering = Task.Run(() => ScoreRenderer.Render(score, ScoreRenderer.SampleRate, bank));
                }
            }
            if (_rendering != null && _rendering.IsCompleted)
            {
                var task = _rendering;
                _rendering = null;
                if (task.Status == TaskStatus.RanToCompletion && _renderingPiece == _director.PieceNumber && _director.Playing)
                {
                    if (_director.Mood == MusicMood.Title) _cache[_director.PieceSeed] = task.Result;
                    StartTrack(NowPlaying, task.Result);
                }
            }

            // Fade the current piece towards what the director wants; notice when it has ended.
            if (_current != null)
            {
                bool ended;
                lock (_lock) { _current.Target = _director.Level; ended = _current.Finished; }
                if (ended) { _current = null; _director.PieceEnded(); }
            }
            if (!_director.Playing && _current != null) { FadeAll(MusicDirector.FadeSeconds); _current = null; }

            // Dip under a frog call that can be heard.
            if (frogAudio != null && frogAudio.AudibleCalls != _seenCalls)
            {
                _seenCalls = frogAudio.AudibleCalls;
                _dipUntil = Time.unscaledTime + CallDipSeconds;
            }
            float dip = Time.unscaledTime < _dipUntil ? CallDip : 1f;
            _master = GameSettings.Music * dip;

            lock (_lock) _tracks.RemoveAll(t => t.Finished && t != _current);
        }

        private void StartTrack(Score score, short[] pcm)
        {
            NowPlaying = score;
            PiecesRendered++;
            var t = new Track { Pcm = pcm, Gain = 0f, Target = _director.Level, Loop = _director.Loop };
            lock (_lock)
            {
                foreach (var old in _tracks) old.Target = 0f;
                _tracks.Add(t);
            }
            _current = t;
            _fadePerSecond = 1f / MusicDirector.FadeSeconds;
        }

        private void FadeAll(float seconds)
        {
            lock (_lock) foreach (var t in _tracks) t.Target = 0f;
            _fadePerSecond = 1f / Mathf.Max(0.1f, seconds);
        }

        /// <summary>
        /// The little mixer: runs on Unity's audio thread, adding every track (stretched to the
        /// output's sample rate) with its own fading volume, then the Music slider.
        /// </summary>
        private void OnAudioFilterRead(float[] data, int channels)
        {
            float master = _master;
            float fadeStep = _fadePerSecond / _outputRate;
            lock (_lock)
            {
                for (int k = 0; k < _tracks.Count; k++)
                {
                    var t = _tracks[k];
                    if (t.Finished) continue;
                    var pcm = t.Pcm;
                    int frames = pcm.Length / 2;
                    double pos = t.Position;
                    float gain = t.Gain, target = t.Target;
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
                        float g = gain * master;
                        if (channels == 1) data[i] += (l + r) * 0.5f * g;
                        else { data[i] += l * g; data[i + 1] += r * g; }
                        pos += _step;
                    }
                    t.Position = pos;
                    t.Gain = gain;
                    // A track faded right out (an old piece, or a cut) is done.
                    if (gain <= 0f && target <= 0f && pos > 0) t.Finished = true;
                }
            }
        }
    }
}
