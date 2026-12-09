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

    /// <summary>A short song: tempo, key, chords and the patterns each instrument plays. Made by <see cref="MusicSynth.Compose"/>.</summary>
    public sealed class Song
    {
        public uint Seed;
        public string Title;
        public float Bpm;
        /// <summary>The key's root note (MIDI number, around E2 to B2 for the bass).</summary>
        public int Root;
        /// <summary>One chord per bar, as a step of the major scale (0 = I, 4 = V, 5 = vi...).</summary>
        public int[] Chords;
        public int KickPattern, HatPattern, BassPattern, StrumPattern, Melody;
        public const int Bars = 8;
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

        /// <summary>Makes up a song from a seed. The same seed always gives the same song.</summary>
        public static Song Compose(uint seed)
        {
            var r = new Rng(seed ^ 0x9E3779B9u);
            var prog = Progressions[r.Int(Progressions.Length)];
            var chords = new int[Song.Bars];
            for (int k = 0; k < Song.Bars; k++) chords[k] = prog[k % prog.Length];
            return new Song
            {
                Seed = seed,
                Title = TitleStart[r.Int(TitleStart.Length)] + " " + TitleEnd[r.Int(TitleEnd.Length)],
                Bpm = 96f + r.Int(8) * 5f,
                Root = 40 + r.Int(8),
                Chords = chords,
                KickPattern = r.Int(4),
                HatPattern = r.Int(3),
                BassPattern = r.Int(4),
                StrumPattern = r.Int(4),
                Melody = r.Int(1 << 20),
            };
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
            return ((bar % Song.Bars) + Song.Bars) % Song.Bars;
        }

        /// <summary>True if the drums hit a cymbal crash in this beat (the first beat of every four bars).</summary>
        public static bool CrashOn(int beat) => beat % 16 == 0;

        /// <summary>The note (MIDI number) at the bottom of a bar's chord, in the bass octave.</summary>
        public static int ChordRoot(Song song, int bar) => song.Root + Major[song.Chords[bar % Song.Bars] % 7];

        private static bool IsMinor(int degree) => degree == 1 || degree == 2 || degree == 5;

        public static float Frequency(float midi) => 440f * (float)Math.Pow(2.0, (midi - 69f) / 12f);

        /// <summary>
        /// Makes one part of the song, exactly one loop long. For vocals, <paramref name="voicePitch"/>
        /// is the singer's call pitch in Hz (higher-calling species sing an octave up) and
        /// <paramref name="purity"/> its call purity (low = buzzy croak).
        /// </summary>
        public static float[] Render(Song song, BandPart part, float voicePitch = 1000f, float purity = 0.5f)
        {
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

        // ---------------------------------------------------------------- drums

        private static readonly int[][] Kicks = { new[] { 0, 8 }, new[] { 0, 8, 10 }, new[] { 0, 6, 8 }, new[] { 0, 3, 8, 11 } };

        private static void Drums(Song song, float[] s)
        {
            var r = new Rng(song.Seed + 11u);
            float step = song.BeatSeconds / 4f;
            for (int bar = 0; bar < Song.Bars; bar++)
            {
                bool fill = bar == Song.Bars - 1;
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
            for (int bar = 0; bar < Song.Bars; bar++)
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
            for (int bar = 0; bar < Song.Bars; bar++)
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
            for (int bar = 0; bar < Song.Bars; bar++)
            {
                // The singer rests now and then, and always at the end of each half.
                if (bar == 3 || bar == 7) continue;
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
                    Sing(s, (bar * 8 + k) * eighth, len * eighth * 0.9f, Frequency(note), r.Int(4), buzz);
                    k += len;
                }
            }
        }

        /// <summary>One sung note: a buzzy voice through two vowel resonances, with a little vibrato and a croak for rough voices.</summary>
        private static void Sing(float[] s, float at, float dur, float freq, int vowel, float buzz)
        {
            int start = (int)(at * SR), len = (int)(dur * SR);
            var f1 = new Resonator(Vowels[vowel, 0], 90f);
            var f2 = new Resonator(Vowels[vowel, 1], 120f);
            double ph = 0, rasp = 0;
            for (int n = 0; n < len && start + n < s.Length; n++)
            {
                float t = n / (float)SR;
                float vib = 1f + 0.012f * (float)Math.Sin(2 * Math.PI * 5.5 * t) * Math.Min(1f, t * 4f);
                // A little scoop up into the note, like a singer.
                float scoop = 1f - 0.04f * (float)Math.Exp(-t * 25f);
                ph += freq * vib * scoop / SR;
                rasp += (28.0 + 10.0 * buzz) / SR;
                float saw = (float)(2.0 * (ph - Math.Floor(ph + 0.5)));
                float tone = (1f - 0.5f * buzz) * (float)Math.Sin(2 * Math.PI * ph) * 0.6f + saw;
                float croak = 1f - buzz * 0.6f * (float)(0.5 + 0.5 * Math.Sin(2 * Math.PI * rasp));
                float voiced = f1.Step(tone) + 0.6f * f2.Step(tone) + 0.15f * tone;
                float env = Math.Min(1f, t * 40f) * Math.Min(1f, (dur - t) * 25f);
                s[start + n] += voiced * croak * env;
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
