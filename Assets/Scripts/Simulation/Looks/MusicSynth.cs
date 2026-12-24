using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>The four parts of the frog band.</summary>
    public enum BandPart : byte
    {
        Vocals = 0,
        Guitar = 1,
        Bass = 2,
        Drums = 3,
    }

    /// <summary>The kind of music a frog band plays. (Techno and drum and bass need electricity: only awakened frogs who have invented the dynamo play them.)</summary>
    public enum BandGenre : byte
    {
        /// <summary>Crunchy power chords, a steady rock beat, a verse and a chorus.</summary>
        Rock = 0,
        /// <summary>A slow twelve-bar shuffle, swinging, with a walking bass.</summary>
        SwampBlues = 1,
        /// <summary>Fast, bright, twangy tremolo picking and a ride cymbal.</summary>
        SurfRock = 2,
        /// <summary>Laid back: chords on the off-beat and the "one drop" on beat three.</summary>
        Reggae = 3,
        /// <summary>Soft picked guitar and brushes, for a sleepy tank.</summary>
        Lullaby = 4,
        /// <summary>A kick drum on every beat, off-beat hats, a pumping bass and glassy stabs.</summary>
        Techno = 5,
        /// <summary>Very fast broken drums over a slow, deep bass and wide soft chords.</summary>
        DrumAndBass = 6,
    }

    /// <summary>A short song: tempo, key, chords and the patterns each instrument plays. Made by <see cref="MusicSynth.Compose"/>.</summary>
    public sealed class Song
    {
        public uint Seed;
        public string Title;
        public BandGenre Genre;
        public float Bpm;
        /// <summary>The key's root note (MIDI number, around E2 to B2 for the bass).</summary>
        public int Root;
        /// <summary>One chord per bar, as a step of the major scale (0 = I, 4 = V, 5 = vi...).</summary>
        public int[] Chords;
        public int KickPattern, HatPattern, BassPattern, StrumPattern, Melody;
        /// <summary>Bars in one time round: 8, 12 for the blues, 16 with a verse and a chorus.</summary>
        public int Bars = 8;
        /// <summary>From this bar on, it is the chorus (louder, busier); equal to <see cref="Bars"/> if there is none.</summary>
        public int ChorusFrom = 8;
        /// <summary>Off-beats come late (a shuffle): 0 straight, up to 1/3 of a beat.</summary>
        public float Swing;
        public float BeatSeconds => 60f / Bpm;
        public float BarSeconds => 4f * BeatSeconds;
        /// <summary>Seconds in one time round the song (it loops while the band plays).</summary>
        public float Length => Bars * BarSeconds;
        public int Samples => (int)(Length * SoundSynth.SampleRate);
    }

    /// <summary>
    /// The frog band's music, made from maths like every other sound in the game: no recordings and
    /// no existing tunes, so nothing to license. Each band composes its own little song from its
    /// seed (the stage and the frogs on it, see <see cref="Playground.SessionOf"/>): a tempo, a key,
    /// a chord progression, a drum beat, a bass line, guitar strums and a sung melody. Each part is
    /// made separately so the game only plays the instruments that are on the stage. The singer
    /// sings in its species' voice (higher-calling species sing an octave up; buzzy voices croak).
    ///
    /// Presentation only: its random numbers are its own, never World.Random.
    /// </summary>
    public static class MusicSynth
    {
        private const int SR = SoundSynth.SampleRate;
        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };

        private static readonly int[][] Progressions =
        {
            new[] { 0, 4, 5, 3 }, new[] { 5, 3, 0, 4 }, new[] { 0, 3, 4, 3 }, new[] { 0, 5, 3, 4 },
            new[] { 0, 0, 3, 4 }, new[] { 3, 0, 4, 5 }, new[] { 0, 3, 0, 4 }, new[] { 1, 4, 0, 0 },
        };

        private static readonly string[] TitleStart = { "Lily Pad", "Midnight", "Swamp", "Tadpole", "Cricket", "Puddle", "Mossy", "Rainy Day", "Moonlit", "Little Green", "Bog", "Sticky Toe" };
        private static readonly string[] TitleEnd = { "Boogie", "Blues", "Stomp", "Shuffle", "Serenade", "Anthem", "Rock", "Hop", "Groove", "Lullaby", "Jam", "Romp" };

        private static readonly int[] BluesChords = { 0, 0, 0, 0, 3, 3, 0, 0, 4, 3, 0, 4 };

        /// <summary>
        /// Makes up a song from a seed. The same seed always gives the same song. With
        /// <paramref name="electric"/> (the frogs have invented the dynamo), techno and drum and
        /// bass can turn up too; without it, every seed's song is what it always was.
        /// </summary>
        public static Song Compose(uint seed, bool electric = false)
        {
            var r = new Rng(seed ^ 0x9E3779B9u);
            var genre = (BandGenre)r.Int(electric ? 7 : 5);
            var verse = Progressions[r.Int(Progressions.Length)];
            var chorus = Progressions[r.Int(Progressions.Length)];
            var song = new Song
            {
                Seed = seed,
                Genre = genre,
                Title = TitleStart[r.Int(TitleStart.Length)] + " " + TitleEnd[r.Int(TitleEnd.Length)],
                Root = 40 + r.Int(8),
                KickPattern = r.Int(4),
                HatPattern = r.Int(3),
                BassPattern = r.Int(4),
                StrumPattern = r.Int(4),
                Melody = r.Int(1 << 20),
            };
            switch (genre)
            {
                case BandGenre.Rock: song.Bpm = 110f + r.Int(7) * 5f; song.Bars = 16; break;
                case BandGenre.SwampBlues: song.Bpm = 88f + r.Int(4) * 4f; song.Bars = 12; song.Swing = 1f / 3f; break;
                case BandGenre.SurfRock: song.Bpm = 135f + r.Int(4) * 5f; song.Bars = 16; break;
                case BandGenre.Reggae: song.Bpm = 72f + r.Int(4) * 3f; song.Bars = 8; break;
                case BandGenre.Techno: song.Bpm = 124f + r.Int(3) * 4f; song.Bars = 16; break;
                case BandGenre.DrumAndBass: song.Bpm = 168f + r.Int(3) * 3f; song.Bars = 16; break;
                default: song.Bpm = 90f + r.Int(3) * 4f; song.Bars = 8; break;
            }
            song.Chords = new int[song.Bars];
            if (genre == BandGenre.SwampBlues)
            {
                Array.Copy(BluesChords, song.Chords, 12);
                song.ChorusFrom = song.Bars;
            }
            else
            {
                song.ChorusFrom = song.Bars / 2;
                for (int k = 0; k < song.Bars; k++) song.Chords[k] = (k < song.ChorusFrom ? verse : chorus)[k % 4];
            }
            return song;
        }

        /// <summary>The genre's name for people.</summary>
        public static string GenreName(BandGenre g)
        {
            switch (g)
            {
                case BandGenre.SwampBlues: return "swamp blues";
                case BandGenre.SurfRock: return "surf rock";
                case BandGenre.Reggae: return "reggae";
                case BandGenre.Lullaby: return "lullaby";
                case BandGenre.Techno: return "techno";
                case BandGenre.DrumAndBass: return "drum and bass";
                default: return "rock";
            }
        }

        /// <summary>How far through the current beat the song is (0 just on the beat, to 1), and which beat (from 0).</summary>
        public static float BeatPhase(Song song, float t, out int beat)
        {
            float b = (float)(t / song.BeatSeconds);
            beat = (int)Math.Floor(b);
            return b - beat;
        }

        /// <summary>Which bar the song is in (0 to <see cref="Song.Bars"/> - 1) at a time, looping.</summary>
        public static int BarAt(Song song, float t)
        {
            int bar = (int)Math.Floor(t / song.BarSeconds);
            return ((bar % song.Bars) + song.Bars) % song.Bars;
        }

        /// <summary>True if the drums hit a cymbal crash in this beat (the first beat of every four bars).</summary>
        public static bool CrashOn(int beat) => beat % 16 == 0;

        /// <summary>The note (MIDI number) at the bottom of a bar's chord, in the bass octave.</summary>
        public static int ChordRoot(Song song, int bar) => song.Root + Major[song.Chords[bar % song.Bars] % 7];

        private static bool IsMinor(int degree) => degree == 1 || degree == 2 || degree == 5;

        public static float Frequency(float midi) => 440f * (float)Math.Pow(2.0, (midi - 69f) / 12f);

        /// <summary>
        /// Makes one part of the song, exactly one loop long. For vocals, <paramref name="voicePitch"/>
        /// is the singer's call pitch in Hz (higher-calling species sing an octave up) and
        /// <paramref name="purity"/> its call purity (low = buzzy croak). With a <paramref name="bank"/>,
        /// the guitar, bass and drums are played on recorded instruments in the song's genre.
        /// </summary>
        public static float[] Render(Song song, BandPart part, float voicePitch = 1000f, float purity = 0.5f, MusicBank bank = null)
        {
            if (bank != null && part != BandPart.Vocals) return RenderRecorded(song, part, bank);
            var s = new float[song.Samples];
            switch (part)
            {
                case BandPart.Drums: Drums(song, s); break;
                case BandPart.Bass: Bass(song, s); break;
                case BandPart.Guitar: Guitar(song, s); break;
                case BandPart.Vocals: Vocals(song, s, voicePitch, purity); break;
            }
            return SoundSynth.Normalise(s, 0.9f);
        }

        // ---------------------------------------------------------------- recorded instruments (music plan part 5)

        /// <summary>
        /// One band part on recorded instruments: written out as notes for the genre, played by
        /// <see cref="ScoreRenderer"/>, folded into a seamless loop (the ring-out at the end is laid
        /// over the start) and made mono at the band's sample rate, exactly one loop long.
        /// </summary>
        public static float[] RenderRecorded(Song song, BandPart part, MusicBank bank)
        {
            var score = BandScore(song, part);
            float tail = 2f;
            score.Length = song.Length + tail;
            var pcm = ScoreRenderer.Render(score, bank.Rate, bank, true);
            int frames = pcm.Length / 2, loop = (int)(song.Length * bank.Rate);
            var mono = new short[loop];
            for (int i = 0; i < loop; i++)
            {
                int v = (pcm[2 * i] + pcm[2 * i + 1]) / 2;
                int j = i + loop;
                if (j < frames) v += (pcm[2 * j] + pcm[2 * j + 1]) / 2; // the ring-out wraps round
                mono[i] = (short)Math.Max(-32768, Math.Min(32767, v));
            }
            var res = MusicBank.Resample(mono, bank.Rate, SR);
            var outp = new float[song.Samples];
            for (int i = 0; i < outp.Length && i < res.Length; i++) outp[i] = res[i] / 32768f;
            return SoundSynth.Normalise(outp, 0.9f);
        }

        /// <summary>The notes one part plays in the song's genre (for the recorded instruments).</summary>
        public static Score BandScore(Song song, BandPart part)
        {
            var sc = new Score { Seed = song.Seed, Bpm = song.Bpm, Key = song.Root % 12, Bars = song.Bars, Title = song.Title };
            var r = new Rng(song.Seed * 31u + (uint)part);
            float beat = song.BeatSeconds, sixteenth = beat / 4f;
            // Where a sixteenth lands: with swing, the off-beat eighths come late.
            float At(int bar, int step)
            {
                float t = bar * song.BarSeconds + step * sixteenth;
                if (song.Swing > 0f && step % 4 == 2) t += song.Swing * beat * 0.5f;
                return t;
            }
            void N(float t, float len, int pitch, float vel, MusicInstrument ins, float pan = 0f) =>
                sc.Notes.Add(new ScoreNote { Start = Math.Max(0f, t), Length = len, Pitch = (byte)Math.Max(24, Math.Min(100, pitch)), Velocity = Math.Max(0.05f, Math.Min(1f, vel)), Instrument = ins, Pan = pan });

            for (int bar = 0; bar < song.Bars; bar++)
            {
                bool chorus = bar >= song.ChorusFrom;
                bool fill = bar % 4 == 3;
                int degree = song.Chords[bar];
                int root = ChordRoot(song, bar);
                int third = song.Genre == BandGenre.SwampBlues ? 4 : IsMinor(degree) ? 3 : 4;
                switch (part)
                {
                    case BandPart.Drums: DrumBar(song, bar, chorus, fill, ref r, N, At); break;
                    case BandPart.Bass: BassBar(song, bar, root, third, chorus, N, At); break;
                    case BandPart.Guitar: GuitarBar(song, bar, root, third, chorus, ref r, N, At); break;
                }
            }
            return sc;
        }

        private delegate void NoteFn(float t, float len, int pitch, float vel, MusicInstrument ins, float pan = 0f);
        private delegate float AtFn(int bar, int step);

        private const int GmKick = 36, GmSideStick = 37, GmSnare = 38, GmClosedHat = 42, GmOpenHat = 46, GmCrashCymbal = 49, GmRide = 51, GmTomLow = 43, GmTomMid = 47;

        private static void DrumBar(Song song, int bar, bool chorus, bool fill, ref Rng r, NoteFn N, AtFn At)
        {
            const MusicInstrument D = MusicInstrument.Drums;
            float hit = song.BeatSeconds * 0.25f;
            if (bar == 0 || bar == song.ChorusFrom) N(At(bar, 0), 1f, GmCrashCymbal, 0.7f, D, 0.3f);
            switch (song.Genre)
            {
                case BandGenre.Reggae:
                    // The one drop: kick and rim click together on beat three; hats on the eighths.
                    N(At(bar, 8), hit, GmKick, 0.8f, D);
                    N(At(bar, 8), hit, GmSideStick, 0.7f, D, -0.1f);
                    for (int k = 0; k < 16; k += 2) N(At(bar, k), hit, GmClosedHat, k % 4 == 0 ? 0.45f : 0.35f, D, 0.25f);
                    if (fill) N(At(bar, 14), hit, GmOpenHat, 0.45f, D, 0.25f);
                    break;
                case BandGenre.Lullaby:
                    // Brushes: a soft rim click on two and four, a gentle ride.
                    N(At(bar, 0), hit, GmKick, 0.4f, D);
                    N(At(bar, 4), hit, GmSideStick, 0.35f, D);
                    N(At(bar, 12), hit, GmSideStick, 0.35f, D);
                    for (int k = 0; k < 16; k += 4) N(At(bar, k), hit, GmRide, 0.3f, D, 0.3f);
                    break;
                case BandGenre.SwampBlues:
                    N(At(bar, 0), hit, GmKick, 0.75f, D);
                    N(At(bar, 8), hit, GmKick, 0.7f, D);
                    N(At(bar, 4), hit, GmSnare, 0.6f, D);
                    N(At(bar, 12), hit, GmSnare, 0.65f, D);
                    for (int k = 0; k < 16; k += 2) N(At(bar, k), hit, GmRide, k % 4 == 0 ? 0.5f : 0.35f, D, 0.3f); // the shuffle
                    break;
                case BandGenre.SurfRock:
                    foreach (int k in new[] { 0, 6, 8 }) N(At(bar, k), hit, GmKick, 0.8f, D);
                    N(At(bar, 4), hit, GmSnare, 0.75f, D);
                    N(At(bar, 12), hit, GmSnare, 0.8f, D);
                    for (int k = 0; k < 16; k += 2) N(At(bar, k), hit, chorus ? GmRide : GmClosedHat, 0.45f, D, 0.3f);
                    if (fill) for (int k = 12; k < 16; k++) N(At(bar, k), hit, k < 14 ? GmTomMid : GmTomLow, 0.6f, D, -0.2f);
                    break;
                case BandGenre.Techno:
                    // Four on the floor; the kick drops out for the last beat before a change.
                    for (int k = 0; k < 16; k += 4)
                    {
                        if (!(fill && k == 12)) N(At(bar, k), hit, GmKick, 0.9f, D);
                        N(At(bar, k + 2), hit, GmOpenHat, 0.42f, D, 0.25f);
                    }
                    N(At(bar, 4), hit, GmSnare, 0.6f, D);
                    N(At(bar, 12), hit, GmSnare, 0.62f, D);
                    if (chorus) for (int k = 0; k < 16; k++) if (k % 4 != 2) N(At(bar, k), hit * 0.6f, GmClosedHat, k % 2 == 0 ? 0.32f : 0.22f, D, -0.25f);
                    if (fill) for (int k = 12; k < 16; k++) N(At(bar, k), hit * 0.8f, GmSnare, 0.35f + 0.1f * (k - 12), D);
                    break;
                case BandGenre.DrumAndBass:
                {
                    // The broken beat: snares on two and four, kicks tripping round them, soft ghost notes between.
                    foreach (int k in song.KickPattern % 2 == 0 ? new[] { 0, 10 } : new[] { 0, 7, 10 }) N(At(bar, k), hit, GmKick, 0.88f, D);
                    N(At(bar, 4), hit, GmSnare, 0.85f, D);
                    N(At(bar, 12), hit, GmSnare, 0.88f, D);
                    foreach (int k in fill ? new[] { 7, 9, 14, 15 } : new[] { 7, 15 }) N(At(bar, k), hit * 0.7f, GmSnare, 0.24f + 0.08f * r.Next(), D);
                    for (int k = 0; k < 16; k += 2) N(At(bar, k), hit, chorus ? GmRide : GmClosedHat, k % 4 == 0 ? 0.42f : 0.3f, D, 0.3f);
                    break;
                }
                default: // rock
                {
                    int[][] kicks = { new[] { 0, 8 }, new[] { 0, 8, 10 }, new[] { 0, 6, 8 }, new[] { 0, 3, 8, 11 } };
                    foreach (int k in kicks[song.KickPattern]) N(At(bar, k), hit, GmKick, 0.85f, D);
                    N(At(bar, 4), hit, GmSnare, 0.8f, D);
                    if (!fill) N(At(bar, 12), hit, GmSnare, 0.85f, D);
                    int every = chorus ? 2 : song.HatPattern == 1 ? 1 : 2;
                    for (int k = 0; k < 16; k += every)
                        if (!(fill && k >= 12)) N(At(bar, k), hit, chorus && k % 4 == 0 ? GmOpenHat : GmClosedHat, k % 4 == 0 ? 0.5f : 0.35f, D, 0.25f);
                    if (fill) for (int k = 12; k < 16; k++) N(At(bar, k), hit, k == 12 ? GmSnare : k < 14 ? GmTomMid : GmTomLow, 0.7f + 0.05f * r.Next(), D, -0.2f);
                    break;
                }
            }
        }

        private static void BassBar(Song song, int bar, int root, int third, bool chorus, NoteFn N, AtFn At)
        {
            float b = song.BeatSeconds;
            switch (song.Genre)
            {
                case BandGenre.SwampBlues:
                {
                    // A walking bass: root, third, fifth, sixth, one step a beat.
                    int[] walk = { 0, third, 7, 9 };
                    for (int k = 0; k < 4; k++) N(At(bar, k * 4), b * 0.9f, root + walk[k], 0.7f, MusicInstrument.AcousticBass);
                    break;
                }
                case BandGenre.Reggae:
                    // Round and roomy, leaving the first beat's space and landing on three.
                    N(At(bar, 0), b * 1.4f, root, 0.75f, MusicInstrument.FingerBass);
                    N(At(bar, 6), b * 0.4f, root + 7, 0.6f, MusicInstrument.FingerBass);
                    N(At(bar, 8), b * 0.9f, root + 12, 0.7f, MusicInstrument.FingerBass);
                    N(At(bar, 12), b * 0.4f, root + 7, 0.6f, MusicInstrument.FingerBass);
                    N(At(bar, 14), b * 0.4f, root + third, 0.55f, MusicInstrument.FingerBass);
                    break;
                case BandGenre.Lullaby:
                    N(At(bar, 0), b * 1.9f, root, 0.55f, MusicInstrument.AcousticBass);
                    N(At(bar, 8), b * 1.9f, root + 7, 0.5f, MusicInstrument.AcousticBass);
                    break;
                case BandGenre.SurfRock:
                    for (int k = 0; k < 16; k += 2) N(At(bar, k), b * 0.45f, root + (k == 6 || k == 14 ? 7 : k == 10 ? 12 : 0), 0.7f, MusicInstrument.FingerBass);
                    break;
                case BandGenre.Techno:
                    // Always between the kicks, so the two seem to push each other along.
                    for (int k = 0; k < 16; k += 4)
                    {
                        N(At(bar, k + 2), b * 0.4f, root, 0.8f, MusicInstrument.FingerBass);
                        if (chorus || song.BassPattern % 2 == 1) N(At(bar, k + 3), b * 0.2f, root + (k == 12 ? 7 : 12), 0.55f, MusicInstrument.FingerBass);
                    }
                    break;
                case BandGenre.DrumAndBass:
                    // Half as fast as the drums: long, deep notes with a little slide up at the end.
                    N(At(bar, 0), b * 1.7f, root, 0.85f, MusicInstrument.FingerBass);
                    N(At(bar, 10), b * 0.9f, root + (song.BassPattern % 2 == 0 ? 7 : 12), 0.7f, MusicInstrument.FingerBass);
                    if (chorus) N(At(bar, 14), b * 0.4f, root + third, 0.6f, MusicInstrument.FingerBass);
                    break;
                default:
                {
                    int[][] lines = { new[] { 1, 0, 1, 0, 1, 0, 1, 0 }, new[] { 1, 1, 1, 1, 1, 1, 1, 1 }, new[] { 1, 0, 0, 1, 0, 0, 1, 0 }, new[] { 1, 0, 5, 0, 8, 0, 5, 0 } };
                    var line = lines[chorus ? 1 : song.BassPattern];
                    for (int k = 0; k < 8; k++)
                    {
                        if (line[k] == 0) continue;
                        int len = 1;
                        while (k + len < 8 && line[k + len] == 0) len++;
                        N(At(bar, k * 2), len * b * 0.5f * 0.9f, root + (line[k] == 5 ? 7 : line[k] == 8 ? 12 : 0), 0.75f, MusicInstrument.FingerBass);
                    }
                    break;
                }
            }
        }

        private static void GuitarBar(Song song, int bar, int root, int third, bool chorus, ref Rng r, NoteFn N, AtFn At)
        {
            float b = song.BeatSeconds, sx = b / 4f;
            int g = root + 12;
            switch (song.Genre)
            {
                case BandGenre.SwampBlues:
                    // The boogie: root with fifth, then root with sixth, on each beat's shuffle.
                    for (int k = 0; k < 16; k += 2)
                    {
                        int top = (k / 4) % 2 == 0 ? 7 : 9;
                        N(At(bar, k), b * 0.45f, g, 0.55f, MusicInstrument.CleanGuitar, 0.3f);
                        N(At(bar, k), b * 0.45f, g + top, 0.5f, MusicInstrument.CleanGuitar, 0.3f);
                    }
                    if (bar % 4 == 3) N(At(bar, 12), b * 1.5f, g + 10 + 12, 0.6f, MusicInstrument.CleanGuitar, 0.35f); // a bluesy seventh
                    break;
                case BandGenre.Reggae:
                    // The skank: a short, bright chord on every off-beat.
                    foreach (int k in new[] { 4, 12 })
                        foreach (int n in new[] { 12, 12 + third, 19 })
                            N(At(bar, k) + 0.004f * n, b * 0.18f, g + n - 12, 0.6f, MusicInstrument.CleanGuitar, 0.35f);
                    foreach (int k in new[] { 2, 6, 10, 14 })
                        foreach (int n in new[] { 12, 12 + third, 19 })
                            N(At(bar, k) + 0.004f * n, b * 0.12f, g + n - 12, 0.42f, MusicInstrument.CleanGuitar, 0.35f);
                    break;
                case BandGenre.Lullaby:
                {
                    int[] arp = { 0, 7, 12, third + 12, 19, third + 12, 12, 7 };
                    for (int k = 0; k < 8; k++) N(At(bar, k * 2), b * 1.6f, g + arp[k], 0.45f + (k == 0 ? 0.08f : 0f), MusicInstrument.NylonGuitar, 0.3f);
                    break;
                }
                case BandGenre.SurfRock:
                    if (!chorus)
                    {
                        // Tremolo picking: fast repeated notes walking up the chord.
                        int[] line = { 12, 12 + third, 19, 24 };
                        for (int k = 0; k < 16; k++) N(At(bar, k), sx * 0.9f, g + line[k / 4], k % 4 == 0 ? 0.65f : 0.5f, MusicInstrument.CleanGuitar, 0.3f);
                    }
                    else
                        foreach (int k in new[] { 0, 6, 8, 12 })
                            foreach (int n in new[] { 0, 7, 12, 12 + third })
                                N(At(bar, k) + 0.006f * n, b * 1.2f, g + n, 0.6f, MusicInstrument.CleanGuitar, 0.3f);
                    break;
                case BandGenre.Techno:
                {
                    // Glassy stabs in a rhythm of threes over the straight beat, on a bed of pad.
                    foreach (int k in chorus ? new[] { 0, 3, 6, 9, 12, 14 } : new[] { 3, 6, 11 })
                        foreach (int n in new[] { 0, third, 7 })
                            N(At(bar, k), b * 0.22f, g + 12 + n, 0.5f, MusicInstrument.Marimba, 0.3f);
                    foreach (int n in new[] { 0, 7, 12 }) N(At(bar, 0), song.BarSeconds * 0.98f, g + n, chorus ? 0.42f : 0.32f, MusicInstrument.Pad, -0.2f);
                    break;
                }
                case BandGenre.DrumAndBass:
                {
                    // Wide soft chords, and a sparkle of notes that skips about on top.
                    foreach (int n in new[] { 0, third, 7, 12 }) N(At(bar, 0), song.BarSeconds * 0.98f, g + n, 0.42f, MusicInstrument.Pad, 0.2f);
                    int[] sparkle = { 24, 19, 12 + third, 19 };
                    if (chorus || bar % 2 == 1)
                        for (int k = 0; k < 4; k++) N(At(bar, k * 3 + (song.StrumPattern % 2)), b * 0.8f, g + sparkle[k], 0.42f, MusicInstrument.Celesta, 0.35f);
                    break;
                }
                default:
                {
                    // Power chords (root, fifth, octave) through a turned-up amp.
                    int[][] strums =
                    {
                        new[] { 1, 0, 0, 0, 1, 0, 2, 0, 0, 0, 1, 0, 1, 0, 2, 0 }, new[] { 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0 },
                        new[] { 1, 0, 0, 2, 0, 0, 1, 0, 0, 2, 0, 0, 1, 0, 2, 0 }, new[] { 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 2, 0, 2, 1, 0 },
                    };
                    var strum = chorus ? new[] { 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0 } : strums[song.StrumPattern];
                    for (int k = 0; k < 16; k++)
                    {
                        if (strum[k] == 0) continue;
                        int len = 1;
                        while (k + len < 16 && strum[k + len] == 0) len++;
                        foreach (int n in new[] { 0, 7, 12 })
                            N(At(bar, k) + 0.006f * n, len * sx * (chorus ? 0.98f : 0.8f), g + n - 12, strum[k] == 1 ? 0.7f : 0.5f, MusicInstrument.OverdriveGuitar, 0.3f);
                    }
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- drums

        private static readonly int[][] Kicks = { new[] { 0, 8 }, new[] { 0, 8, 10 }, new[] { 0, 6, 8 }, new[] { 0, 3, 8, 11 } };

        private static void Drums(Song song, float[] s)
        {
            var r = new Rng(song.Seed + 11u);
            float step = song.BeatSeconds / 4f;
            for (int bar = 0; bar < song.Bars; bar++)
            {
                bool fill = bar == song.Bars - 1;
                for (int k = 0; k < 16; k++)
                {
                    float t = (bar * 16 + k) * step;
                    if (Array.IndexOf(Kicks[song.KickPattern], k) >= 0) Kick(s, t);
                    if (k == 4 || k == 12 || (fill && k >= 12)) Snare(s, t, fill && k > 12 ? 0.7f : 1f, ref r);
                    bool hat = song.HatPattern == 0 ? k % 2 == 0 : song.HatPattern == 1 ? true : k % 4 == 2;
                    if (hat && !(fill && k >= 12)) Hat(s, t, k % 4 == 0 ? 0.5f : 0.32f, ref r);
                    if (k == 0 && bar % 4 == 0) Crash(s, t, ref r);
                }
            }
        }

        private static void Kick(float[] s, float at)
        {
            int start = (int)(at * SR), len = (int)(0.28f * SR);
            double ph = 0;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                float t = n / (float)SR;
                ph += 2 * Math.PI * (48 + 110 * Math.Exp(-t * 30)) / SR;
                s[start + n] += 0.9f * (float)Math.Sin(ph) * (float)Math.Exp(-t * 11f);
            }
        }

        private static void Snare(float[] s, float at, float level, ref Rng r)
        {
            int start = (int)(at * SR), len = (int)(0.2f * SR);
            float hp = 0f, prev = 0f;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                float t = n / (float)SR;
                float noise = r.Signed();
                hp = 0.7f * (hp + noise - prev);
                prev = noise;
                float tone = (float)Math.Sin(2 * Math.PI * 185 * t) * (float)Math.Exp(-t * 30f);
                s[start + n] += level * (0.55f * hp * (float)Math.Exp(-t * 18f) + 0.35f * tone);
            }
        }

        private static void Hat(float[] s, float at, float level, ref Rng r)
        {
            int start = (int)(at * SR), len = (int)(0.05f * SR);
            float prev = 0f;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                float t = n / (float)SR;
                float noise = r.Signed();
                float high = noise - prev;
                prev = noise;
                s[start + n] += level * 0.45f * high * (float)Math.Exp(-t * 70f);
            }
        }

        private static void Crash(float[] s, float at, ref Rng r)
        {
            int start = (int)(at * SR), len = (int)(1.2f * SR);
            float prev = 0f;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                float t = n / (float)SR;
                float noise = r.Signed();
                float high = noise - prev;
                prev = noise;
                s[start + n] += 0.35f * high * (float)Math.Exp(-t * 3.5f);
            }
        }

        // ---------------------------------------------------------------- bass

        // Eighth-note patterns: which eighths sound, and whether they play the fifth (5) or the octave (8) instead of the root.
        private static readonly int[][] BassLines =
        {
            new[] { 1, 0, 1, 0, 1, 0, 1, 0 }, new[] { 1, 1, 1, 1, 1, 1, 1, 1 }, new[] { 1, 0, 0, 1, 0, 0, 1, 0 }, new[] { 1, 0, 5, 0, 8, 0, 5, 0 },
        };

        private static void Bass(Song song, float[] s)
        {
            float eighth = song.BeatSeconds / 2f;
            var line = BassLines[song.BassPattern];
            for (int bar = 0; bar < song.Bars; bar++)
            {
                int root = ChordRoot(song, bar);
                for (int k = 0; k < 8; k++)
                {
                    if (line[k] == 0) continue;
                    int note = root + (line[k] == 5 ? 7 : line[k] == 8 ? 12 : 0);
                    int len = 1;
                    while (k + len < 8 && line[k + len] == 0) len++;
                    BassNote(s, (bar * 8 + k) * eighth, len * eighth * 0.92f, Frequency(note));
                }
            }
        }

        private static void BassNote(float[] s, float at, float dur, float freq)
        {
            int start = (int)(at * SR), len = (int)(dur * SR);
            double ph = 0;
            float lp = 0f;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                float t = n / (float)SR;
                ph += freq / SR;
                float saw = (float)(2.0 * (ph - Math.Floor(ph + 0.5)));
                float cut = 0.04f + 0.12f * (float)Math.Exp(-t * 12f);
                lp += cut * (saw - lp);
                float env = Math.Min(1f, t * 300f) * Math.Min(1f, (dur - t) * 60f) * (0.7f + 0.3f * (float)Math.Exp(-t * 5f));
                s[start + n] += 0.8f * (lp + 0.35f * (float)Math.Sin(2 * Math.PI * ph)) * env;
            }
        }

        // ---------------------------------------------------------------- guitar

        // Strums on sixteenths: 1 = down, 2 = up (lighter), 0 = rest.
        private static readonly int[][] Strums =
        {
            new[] { 1, 0, 0, 0, 1, 0, 2, 0, 0, 0, 1, 0, 1, 0, 2, 0 },
            new[] { 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0 },
            new[] { 1, 0, 0, 2, 0, 0, 1, 0, 0, 2, 0, 0, 1, 0, 2, 0 },
            new[] { 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 2, 0, 2, 1, 0 },
        };

        private static void Guitar(Song song, float[] s)
        {
            float step = song.BeatSeconds / 4f;
            var strum = Strums[song.StrumPattern];
            var r = new Rng(song.Seed + 23u);
            for (int bar = 0; bar < song.Bars; bar++)
            {
                int root = ChordRoot(song, bar) + 12;
                // A power chord (root, fifth, octave): it suits a rock band of frogs.
                int[] notes = { root, root + 7, root + 12 };
                for (int k = 0; k < 16; k++)
                {
                    if (strum[k] == 0) continue;
                    int len = 1;
                    while (k + len < 16 && strum[k + len] == 0) len++;
                    float at = (bar * 16 + k) * step;
                    for (int n = 0; n < notes.Length; n++)
                        Pluck(s, at + n * 0.008f, len * step, Frequency(notes[n]), strum[k] == 1 ? 0.5f : 0.3f, ref r);
                }
            }
            // A little crunch, as from a small amp turned up.
            for (int n = 0; n < s.Length; n++) s[n] = (float)Math.Tanh(s[n] * 2.2f);
        }

        /// <summary>A plucked string (Karplus-Strong): a burst of noise going round a short delay that rings at the note.</summary>
        private static void Pluck(float[] s, float at, float dur, float freq, float level, ref Rng r)
        {
            int start = (int)(at * SR), len = (int)(dur * SR);
            int period = Math.Max(2, (int)(SR / freq));
            var ring = new float[period];
            for (int k = 0; k < period; k++) ring[k] = r.Signed();
            int idx = 0;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                int next = (idx + 1) % period;
                float v = ring[idx];
                ring[idx] = 0.496f * (ring[idx] + ring[next]);
                idx = next;
                float t = n / (float)SR;
                float damp = Math.Min(1f, (dur - t) * 80f);
                s[start + n] += level * v * damp;
            }
        }

        // ---------------------------------------------------------------- vocals

        // Vowel formants (Hz): "ah", "oh", "oo", "ee".
        private static readonly float[,] Vowels = { { 750, 1200 }, { 500, 900 }, { 330, 850 }, { 300, 2200 } };

        private static void Vocals(Song song, float[] s, float voicePitch, float purity)
        {
            var r = new Rng((uint)song.Melody * 2654435761u + 7u);
            float eighth = song.BeatSeconds / 2f;
            // A frog that calls high sings an octave up.
            int octave = voicePitch > 1800f ? 12 : 0;
            float buzz = 1f - Math.Max(0f, Math.Min(1f, purity));
            int prev = 0;
            for (int bar = 0; bar < song.Bars; bar++)
            {
                // The singer rests now and then, and always at the end of each half.
                if (bar % 4 == 3) continue;
                int degree = song.Chords[bar];
                int chordRoot = song.Root + 24 + Major[degree % 7] + octave;
                int third = IsMinor(degree) ? 3 : 4;
                int[] tones = { 0, third, 7, 12 };
                int k = 0;
                while (k < 8)
                {
                    int len = 1 + r.Int(3);
                    if (k + len > 8) len = 8 - k;
                    if (r.Next() < 0.2f) { k += len; continue; } // a breath
                    // Step to a chord tone near the last note, so the tune moves smoothly.
                    int tone = tones[r.Int(tones.Length)];
                    int note = chordRoot + tone;
                    if (prev != 0 && Math.Abs(note - prev) > 7) note += note > prev ? -12 : 12;
                    if (note < song.Root + 22 + octave) note += 12;
                    prev = note;
                    Sing(s, (bar * 8 + k) * eighth, len * eighth * 0.9f, Frequency(note), r.Int(4), r.Int(4), r.Int(4), buzz, ref r);
                    k += len;
                }
            }
        }

        /// <summary>
        /// One sung syllable: a buzzy voice through two vowel resonances that glide from one vowel to
        /// another ("ree-bit", "crrr-oak"), starting with a consonant (a rolled "r", a soft "b" pop,
        /// a "g" click or nothing), with a little vibrato and a croak for rough voices.
        /// </summary>
        private static void Sing(float[] s, float at, float dur, float freq, int vowel, int vowel2, int onset, float buzz, ref Rng r)
        {
            int start = (int)(at * SR), len = (int)(dur * SR);
            var f1 = new Resonator(Vowels[vowel, 0], 90f);
            var f2 = new Resonator(Vowels[vowel, 1], 120f);
            double ph = 0, rasp = 0;
            float consonant = onset == 0 ? 0f : 0.035f;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                float t = n / (float)SR;
                // Glide the vowel through the second half of the note, retuning every 64 samples.
                if ((n & 63) == 0)
                {
                    float g = Math.Max(0f, Math.Min(1f, (t / dur - 0.45f) * 2.5f));
                    f1.Tune(Vowels[vowel, 0] + (Vowels[vowel2, 0] - Vowels[vowel, 0]) * g, 90f);
                    f2.Tune(Vowels[vowel, 1] + (Vowels[vowel2, 1] - Vowels[vowel, 1]) * g, 120f);
                }
                float vib = 1f + 0.012f * (float)Math.Sin(2 * Math.PI * 5.5 * t) * Math.Min(1f, t * 4f);
                // A little scoop up into the note, like a singer.
                float scoop = 1f - 0.04f * (float)Math.Exp(-t * 25f);
                ph += freq * vib * scoop / SR;
                rasp += (28.0 + 10.0 * buzz) / SR;
                float saw = (float)(2.0 * (ph - Math.Floor(ph + 0.5)));
                float tone = (1f - 0.5f * buzz) * (float)Math.Sin(2 * Math.PI * ph) * 0.6f + saw;
                float croak = 1f - buzz * 0.6f * (float)(0.5 + 0.5 * Math.Sin(2 * Math.PI * rasp));
                float voiced = f1.Step(tone) + 0.6f * f2.Step(tone) + 0.15f * tone;
                float env = Math.Min(1f, (t - consonant * 0.6f) * 40f);
                if (env < 0f) env = 0f;
                env *= Math.Min(1f, (dur - t) * 25f);
                float extra = 0f;
                if (t < consonant)
                {
                    float u = t / consonant;
                    switch (onset)
                    {
                        case 1: voiced *= 0.5f + 0.5f * (float)Math.Sin(2 * Math.PI * 28.0 * t); env = Math.Max(env, 0.6f * u); break; // rolled r
                        case 2: extra = 0.35f * r.Signed() * (float)Math.Exp(-u * 8f) * (u < 0.3f ? 0.2f : 1f) * 0.5f; break; // soft b
                        default: extra = 0.3f * r.Signed() * (float)Math.Exp(-u * 12f); break; // g click
                    }
                }
                s[start + n] += voiced * croak * env + extra;
            }
        }

        /// <summary>A two-pole resonance (one formant of a vowel).</summary>
        private struct Resonator
        {
            private readonly float _a1, _a2, _gain;
            private float _y1, _y2;

            public Resonator(float freq, float bandwidth)
            {
                double r = Math.Exp(-Math.PI * bandwidth / SR);
                _a1 = (float)(2 * r * Math.Cos(2 * Math.PI * freq / SR));
                _a2 = (float)(-r * r);
                _gain = (float)(1 - r);
                _y1 = 0f; _y2 = 0f;
            }

            /// <summary>Moves the resonance to a new frequency, keeping what is ringing.</summary>
            public void Tune(float freq, float bandwidth)
            {
                double r = Math.Exp(-Math.PI * bandwidth / SR);
                this = new Resonator((float)(2 * r * Math.Cos(2 * Math.PI * freq / SR)), (float)(-r * r), (float)(1 - r), _y1, _y2);
            }

            private Resonator(float a1, float a2, float gain, float y1, float y2) { _a1 = a1; _a2 = a2; _gain = gain; _y1 = y1; _y2 = y2; }

            public float Step(float x)
            {
                float y = _gain * x + _a1 * _y1 + _a2 * _y2;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

        /// <summary>Small repeatable random numbers (xorshift), the music's own.</summary>
        private struct Rng
        {
            private uint _s;
            public Rng(uint seed) { _s = seed == 0 ? 2463534242u : seed; Next(); Next(); }
            public float Next()
            {
                _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
                return (_s & 0xFFFFFF) / (float)0x1000000;
            }
            public float Signed() => Next() * 2f - 1f;
            public int Int(int n) => Math.Min(n - 1, (int)(Next() * n));
        }
    }
}
