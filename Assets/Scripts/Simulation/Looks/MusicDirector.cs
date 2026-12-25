using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>The feel of a piece of background music. Picked by <see cref="MusicDirector.MoodFor"/>.</summary>
    public enum MusicMood : byte
    {
        /// <summary>The title screen: the game's theme, played on repeat.</summary>
        Title = 0,
        /// <summary>Daytime in the tank: calm and warm.</summary>
        Day = 1,
        /// <summary>Night in the tank: slower and softer.</summary>
        Night = 2,
        /// <summary>The build menu or first-person building is open: a light, moving pulse.</summary>
        Building = 3,
        /// <summary>Alternative reality: electronic music (see <see cref="ElectroComposer"/>), day, night or building.</summary>
        Awakened = 4,
    }

    /// <summary>What is happening in the game right now, as far as the music cares.</summary>
    public struct MusicCues
    {
        /// <summary>The title screen is showing.</summary>
        public bool Title;
        /// <summary>How dark the tank is, 0 day to 1 night.</summary>
        public float Night;
        /// <summary>The player is building (build menu or first-person build mode).</summary>
        public bool Building;
        /// <summary>A frog band is playing: the background music steps aside so the band is heard.</summary>
        public bool BandPlaying;
        /// <summary>The game is paused: the music carries on, a little quieter.</summary>
        public bool Paused;
        /// <summary>The tank is awakened (Alternative reality), and the stage it is at.</summary>
        public bool Awake;
        public int Stage;
    }

    /// <summary>
    /// Decides when background music plays and what feel it has. It never makes sound itself: the
    /// game asks it each frame and plays what it says.
    ///
    /// The rules: a piece plays, then the music rests for less than a minute so the frog calls get a
    /// turn, then the next piece comes. (It used to rest for minutes, which sounded like it had
    /// stopped.) Every piece is new (made up from the tank's seed and its number), so no short track loops for ever. The
    /// title screen plays the theme on repeat. Building shortens the rest. When a frog band plays,
    /// the music fades out and waits for the gig to end.
    ///
    /// An awakened tank (Alternative reality) has electronic music instead: it starts within seconds,
    /// and a new part of the mode changes the piece at once.
    ///
    /// Presentation only: its random numbers are its own, never World.Random.
    /// </summary>
    public sealed class MusicDirector
    {
        /// <summary>Seconds of quiet before the first piece after leaving the title screen.</summary>
        public const float FirstWait = 10f;
        /// <summary>The quiet between pieces is somewhere in this range (seconds).</summary>
        public const float MinGap = 15f, MaxGap = 40f;
        /// <summary>While building, the quiet between pieces is at most this long.</summary>
        public const float BuildingGap = 8f;
        /// <summary>How long a piece takes to fade in or out when it is asked to (seconds).</summary>
        public const float FadeSeconds = 2.5f;
        /// <summary>How loud the music is while the game is paused, compared with normal.</summary>
        public const float PausedLevel = 0.5f;
        /// <summary>Seconds of quiet before the music changes when a tank awakens or reaches a new part of the mode.</summary>
        public const float AwakeWait = 2f;
        /// <summary>The title theme is the same every time: it is the game's tune, not the tank's.</summary>
        public const uint TitleSeed = 0x46524F47u; // "FROG"

        private enum Phase { Resting, Playing, FadingOut }

        private Phase _phase = Phase.Resting;
        private uint _rng;
        private readonly uint _tankSeed;
        private float _restLeft;
        private float _fadeLeft;
        private bool _startSoon;
        /// <summary>The part of Alternative reality the music is for (see <see cref="ElectroComposer.PartOf"/>), or -1 for an ordinary tank.</summary>
        private int _part = -1;
        /// <summary>How many pieces this part has had: its styles take turns.</summary>
        private int _turn;

        public MusicDirector(uint tankSeed)
        {
            _tankSeed = tankSeed;
            _rng = tankSeed == 0 ? 0x9E3779B9u : tankSeed;
            _restLeft = FirstWait;
        }

        /// <summary>Goes up by one each time a new piece should start.</summary>
        public int PieceNumber { get; private set; }
        /// <summary>The feel of the piece that is playing (or played last).</summary>
        public MusicMood Mood { get; private set; } = MusicMood.Day;
        /// <summary>The kind of electronic music (while <see cref="Mood"/> is <see cref="MusicMood.Awakened"/>).</summary>
        public ElectroStyle Style { get; private set; }
        /// <summary>The seed to compose the current piece from.</summary>
        public uint PieceSeed { get; private set; }
        /// <summary>The current piece repeats until told to stop (only the title theme does).</summary>
        public bool Loop { get; private set; }
        /// <summary>True while a piece is playing or fading out.</summary>
        public bool Playing => _phase != Phase.Resting;
        /// <summary>How loud the current piece should be now, 0 to 1 (the player eases towards it over <see cref="FadeSeconds"/>).</summary>
        public float Level { get; private set; }
        /// <summary>Seconds of quiet left before the next piece (while resting).</summary>
        public float RestLeft => _restLeft;

        /// <summary>The feel the music should have for what is happening.</summary>
        public static MusicMood MoodFor(in MusicCues c) =>
            c.Title ? MusicMood.Title : c.Awake ? MusicMood.Awakened : c.Building ? MusicMood.Building : c.Night > 0.5f ? MusicMood.Night : MusicMood.Day;

        /// <summary>Moves time on by <paramref name="dt"/> real seconds.</summary>
        public void Update(float dt, in MusicCues c)
        {
            var want = MoodFor(c);
            int part = c.Awake ? ElectroComposer.PartOf(c.Stage) : -1;
            bool newPart = part != _part;
            if (newPart)
            {
                // The world has changed, so the music does too: the old piece makes way.
                _part = part;
                _turn = 0;
                _restLeft = Math.Min(_restLeft, c.Awake ? AwakeWait : FirstWait);
            }
            switch (_phase)
            {
                case Phase.Resting:
                    Level = 0f;
                    if (want == MusicMood.Title) { Start(MusicMood.Title, true); break; }
                    if (c.BandPlaying) break; // the band has the stage; the rest waits
                    if (c.Building && _restLeft > BuildingGap) _restLeft = BuildingGap;
                    _restLeft -= dt;
                    if (_restLeft <= 0f)
                    {
                        if (c.Awake) Style = ElectroComposer.StyleFor(c.Stage, _turn++);
                        Start(want, false);
                    }
                    break;

                case Phase.Playing:
                    bool leaveTitle = Mood == MusicMood.Title && want != MusicMood.Title;
                    bool toTitle = Mood != MusicMood.Title && want == MusicMood.Title;
                    bool changed = newPart && Mood != MusicMood.Title;
                    if (leaveTitle || toTitle || changed || (c.BandPlaying && !c.Title))
                    {
                        _startSoon = true; // whatever comes next, it isn't long after
                        FadeOut();
                        break;
                    }
                    Level = c.Paused && !c.Title ? PausedLevel : 1f;
                    break;

                case Phase.FadingOut:
                    Level = 0f;
                    _fadeLeft -= dt;
                    if (_fadeLeft <= 0f) Rest();
                    break;
            }
        }

        /// <summary>The game says the current piece has played to its end.</summary>
        public void PieceEnded()
        {
            if (_phase == Phase.Playing && !Loop) Rest();
        }

        private void Start(MusicMood mood, bool loop)
        {
            PieceNumber++;
            Mood = mood;
            Loop = loop;
            PieceSeed = mood == MusicMood.Title ? TitleSeed : Mix(_tankSeed, (uint)PieceNumber);
            Level = 1f;
            _phase = Phase.Playing;
        }

        private void FadeOut()
        {
            _phase = Phase.FadingOut;
            _fadeLeft = FadeSeconds;
            Level = 0f;
        }

        private void Rest()
        {
            _phase = Phase.Resting;
            Level = 0f;
            if (_startSoon) { _startSoon = false; _restLeft = _part >= 0 ? AwakeWait : FirstWait; }
            else _restLeft = MinGap + (MaxGap - MinGap) * NextFloat();
        }

        private float NextFloat()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / (float)0x1000000;
        }

        /// <summary>Mixes two numbers into a well-spread seed.</summary>
        public static uint Mix(uint a, uint b)
        {
            uint h = a * 0x9E3779B1u ^ (b + 0x7F4A7C15u) * 0x85EBCA77u;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return h == 0 ? 1u : h;
        }
    }
}
