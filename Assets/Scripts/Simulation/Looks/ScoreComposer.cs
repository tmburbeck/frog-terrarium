using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Writes gentle background music from a seed, like a pianist making up a quiet piece: a key, a
    /// tempo, chords, a flowing left hand and a singing tune on top. The same seed and mood always
    /// give the same piece, and every tank's seed gives its own music. No existing tunes are used.
    ///
    /// The shape: sections of 8 bars (A, A again with a twist, a contrasting B, then A to finish),
    /// each made of two 4-bar phrases where the second answers the first. The tune uses chord notes
    /// on strong beats and steps between them, rises then falls, and ends at home.
    ///
    /// Presentation only: its random numbers are its own, never World.Random.
    /// </summary>
    public static class ScoreComposer
    {
        private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] MinorScale = { 0, 2, 3, 5, 7, 8, 10 };

        // Four chords to a phrase, as steps of the scale (0 = home chord).
        private static readonly int[][] MajorProgressions =
        {
            new[] { 0, 4, 5, 3 }, new[] { 0, 5, 3, 4 }, new[] { 3, 0, 4, 5 }, new[] { 0, 3, 0, 4 },
            new[] { 5, 3, 0, 4 }, new[] { 0, 2, 3, 4 }, new[] { 0, 3, 5, 4 }, new[] { 3, 4, 2, 5 },
        };
        private static readonly int[][] MinorProgressions =
        {
            new[] { 0, 5, 2, 6 }, new[] { 0, 3, 6, 2 }, new[] { 0, 6, 5, 6 }, new[] { 5, 6, 0, 0 },
            new[] { 0, 3, 4, 0 }, new[] { 0, 5, 3, 4 },
        };

        // Left-hand patterns over one bar of eight half-beats: which chord note (0 low root, 1 fifth,
        // 2 octave, 3 the third above, 4 the fifth above), or -1 to let the last one ring.
        private static readonly int[][] FlowingHands =
        {
            new[] { 0, 1, 2, 3, 4, 3, 2, 1 }, new[] { 0, 1, 2, 1, 3, 1, 2, 1 }, new[] { 0, 2, 1, 3, 2, 4, 3, 2 },
        };
        private static readonly int[][] SparseHands =
        {
            new[] { 0, -1, 1, 2, -1, -1, 3, -1 }, new[] { 0, -1, -1, 2, 3, -1, -1, -1 }, new[] { 0, 1, 2, -1, 3, -1, -1, -1 },
            new[] { 0, -1, 2, -1, 1, -1, 3, -1 },
        };

        private static readonly string[] TitleStart = { "Morning", "Moss", "Quiet", "Lily Pad", "Dewdrop", "Reed", "Pebble", "Fern", "Little", "Slow", "Glass", "Puddle" };
        private static readonly string[] TitleEnd = { "Waltz", "Song", "Light", "Afternoon", "Garden", "Lullaby", "Walk", "Window", "Ripples", "Dream", "Hours", "Study" };

        /// <summary>Makes up a piece in the given mood from a seed, coloured by the season and the tank's biome.</summary>
        public static Score Compose(MusicMood mood, uint seed, MusicColour colour = default)
        {
            if (mood == MusicMood.Title) return ComposeTheme();
            if (mood == MusicMood.Awakened) return ElectroComposer.Compose(ElectroStyle.DarkElectro, seed);
            var r = new Rng(seed ^ 0xA511E9B3u);
            var s = new Score { Seed = seed, Mood = mood };
            var band = Lineup.Choose(mood, colour, seed);
            s.Lineup = band.Describe();

            // Key, tempo and colour by mood.
            float minorChance = mood == MusicMood.Night ? 0.45f : mood == MusicMood.Building ? 0f : 0.15f;
            if (colour.Biome == Biome.Desert || colour.Biome == Biome.Volcanic || colour.Biome == Biome.Canyon || colour.Biome == Biome.Cavern) minorChance += 0.3f;
            if (colour.Season == Simulation.Season.Autumn) minorChance += 0.1f;
            s.Minor = r.Next() < minorChance;
            if (mood == MusicMood.Title) s.Minor = false;
            // A landmark theme brings its own mode most of the time (drawn from its own numbers, so
            // the rest of the piece is the same as it would have been).
            var theme = ThemeOf(colour);
            var themeRng = new Rng(seed ^ 0x7E3A11E5u);
            bool themed = theme != null && themeRng.Next() < ThemeChance;
            if (themed && theme.Minor.HasValue) s.Minor = theme.Minor.Value;
            s.Key = r.Int(12);
            switch (mood)
            {
                case MusicMood.Night: s.Bpm = 56f + r.Int(10); break;
                case MusicMood.Building: s.Bpm = 88f + r.Int(12); break;
                case MusicMood.Title: s.Bpm = 76f; break;
                default: s.Bpm = 68f + r.Int(16); break;
            }
            s.Title = mood == MusicMood.Title ? "Time for Frog" : TitleStart[r.Int(TitleStart.Length)] + " " + TitleEnd[r.Int(TitleEnd.Length)];
            if (themed) { s.Title = theme.Titles[themeRng.Int(theme.Titles.Length)] + " " + TitleEnd[themeRng.Int(TitleEnd.Length)]; s.Bpm += theme.BpmShift; }

            var scale = s.Minor ? MinorScale : MajorScale;
            var progs = s.Minor ? MinorProgressions : MajorProgressions;
            if (themed && theme.Scale != null) { scale = theme.Scale; progs = theme.Progressions; }
            var tuneScale = themed && theme.TuneScale != null ? theme.TuneScale : scale;
            int[] progA = progs[r.Int(progs.Length)];
            int[] progB = progs[r.Int(progs.Length)];
            for (int tries = 0; tries < 4 && SameAs(progA, progB); tries++) progB = progs[r.Int(progs.Length)];

            bool flowing = mood == MusicMood.Building || (mood != MusicMood.Night && r.Next() < 0.5f);
            var hands = flowing ? FlowingHands : SparseHands;
            int[] handA = hands[r.Int(hands.Length)];
            int[] handB = hands[r.Int(hands.Length)];
            bool sevenths = r.Next() < 0.6f; // warm "jazzy" colour on some chords

            // The bass sits between E2 and D#3; the tune two octaves up.
            int bass = 36 + s.Key;
            if (bass < 40) bass += 12;
            int tuneBase = bass + 24;
            if (tuneBase > 67) tuneBase -= 12; // keep the tune between G3 and D6

            // Form: which progression, which hand and which tune each section uses.
            var form = mood == MusicMood.Building ? "ABA" : mood == MusicMood.Title ? "AABA" : r.Next() < 0.5f ? "AABA" : "ABA";
            float restChance = mood == MusicMood.Night ? 0.3f : mood == MusicMood.Building ? 0.08f : 0.16f;
            var motifA = MakeMotif(ref r, restChance, mood == MusicMood.Building);
            var motifB = MakeMotif(ref r, restChance, mood == MusicMood.Building);

            float beat = s.BeatSeconds, bar = 4f * beat;
            float t = 0f;
            int sectionNo = 0;
            // Title theme: two bars of left hand alone to set the scene.
            if (mood == MusicMood.Title)
            {
                for (int b = 0; b < 2; b++) { LeftHand(s, ref r, band, scale, bass, progA[0], sevenths, handA, t, beat, 0.32f); t += bar; }
            }
            int melodyAt = 2; // scale steps above the bass octave + 2 (start near the third)
            for (int f = 0; f < form.Length; f++, sectionNo++)
            {
                bool isB = form[f] == 'B';
                int[] prog = isB ? progB : progA;
                int[] hand = isB ? handB : handA;
                var motif = isB ? motifB : motifA;
                bool last = f == form.Length - 1;
                bool repeat = f > 0 && !isB && form[f - 1] == 'A';
                for (int half = 0; half < 2; half++)
                {
                    bool cadence = half == 1;
                    for (int b = 0; b < 4; b++)
                    {
                        int chord = prog[b];
                        if (cadence && b == 3 && last) chord = 0;
                        float handVel = 0.34f + (b == 0 ? 0.04f : 0f) + (isB ? 0.03f : 0f);
                        LeftHand(s, ref r, band, scale, bass, chord, sevenths, hand, t + b * bar, beat, handVel);
                        Layers(s, ref r, band, scale, bass, chord, t + b * bar, beat, b, isB, f == 0 && half == 0);
                    }
                    // The tune: the motif over bars 1-2, its answer over bars 3-4.
                    int lift = repeat ? 1 : 0;
                    melodyAt = Tune(s, ref r, band.Lead(isB), tuneScale, tuneBase, prog, motif, t, beat, melodyAt + lift, cadence, last && cadence, isB);
                    t += 4f * bar;
                }
            }
            // A last held home chord, rolled gently, to finish.
            if (mood != MusicMood.Title)
            {
                var notes = ChordNotes(scale, bass, 0, false);
                for (int k = 0; k < notes.Length; k++)
                    Add(s, t + k * 0.06f, bar * 1.5f, notes[k] + (k == 0 ? 0 : 12), 0.36f, -0.25f + 0.15f * k, band.Hand);
                Add(s, t + 0.3f, bar * 1.5f, tuneBase + 12, 0.42f, 0.25f, band.Lead(false));
                if (band.Pad.HasValue) Add(s, t, bar * 1.5f, notes[2], 0.3f, 0f, band.Pad.Value);
                t += bar * 1.5f;
            }
            s.Bars = (int)Math.Round(t / bar);
            s.Length = t + 3.5f; // room for the last notes to ring out
            return s;
        }

        /// <summary>
        /// A flourish of a few seconds for a good moment, in <paramref name="key"/> (the key of the
        /// music that is playing, so it fits; any key if nothing is). Never in a minor key.
        /// </summary>
        public static Score ComposeSting(Sting kind, int key, uint seed)
        {
            var r = new Rng(seed ^ 0x57196u ^ ((uint)kind << 20));
            var s = new Score { Seed = seed, Mood = MusicMood.Day, Key = ((key % 12) + 12) % 12, Bpm = 100f, Title = kind.ToString() };
            int c = 60 + s.Key;
            if (c > 66) c -= 12;
            int[] I = { 0, 4, 7 }, IV = { 5, 9, 12 }, V = { 7, 11, 14 };
            switch (kind)
            {
                case Sting.Discovery:
                {
                    // A rising arpeggio of wonder on bells, over a soft held chord with an added ninth.
                    var bell = r.Next() < 0.5f ? MusicInstrument.Celesta : MusicInstrument.Glockenspiel;
                    int[] up = { 0, 4, 7, 11, 14, 16, 19, 24 };
                    for (int k = 0; k < up.Length; k++) Add(s, 0.09f * k, 1.6f - 0.1f * k, c + 12 + up[k], 0.45f + 0.03f * k, -0.4f + 0.1f * k, bell);
                    foreach (int n in new[] { 0, 7, 14, 16 }) Add(s, 0f, 2.6f, c - 12 + n, 0.3f, 0f, MusicInstrument.Strings);
                    Add(s, 0.75f, 1.8f, c + 24, 0.4f, 0.3f, MusicInstrument.Harp);
                    s.Length = 4f;
                    break;
                }
                case Sting.Quest:
                {
                    // Ta-da: a quick pick-up, then IV to I, bright and plucky.
                    var lead = r.Next() < 0.5f ? MusicInstrument.Marimba : MusicInstrument.Pizzicato;
                    Add(s, 0f, 0.15f, c + 7, 0.55f, 0.2f, lead);
                    Add(s, 0.15f, 0.15f, c + 9, 0.55f, 0.2f, lead);
                    foreach (int n in IV) Add(s, 0.3f, 0.35f, c + n, 0.55f, -0.2f, MusicInstrument.Piano);
                    Add(s, 0.3f, 0.3f, c + 12 + 5, 0.6f, 0.2f, lead);
                    foreach (int n in I) Add(s, 0.7f, 1.6f, c + n, 0.6f, -0.2f, MusicInstrument.Piano);
                    Add(s, 0.7f, 1.4f, c + 12 + 12, 0.65f, 0.2f, lead);
                    Add(s, 0.7f, 1.6f, c - 12, 0.5f, -0.1f, MusicInstrument.AcousticBass);
                    s.Length = 3f;
                    break;
                }
                case Sting.Chapter:
                {
                    // A small fanfare: I - IV - V - I on strings and piano, a harp sweep, a soft cymbal.
                    float[] at = { 0f, 0.45f, 0.9f, 1.4f };
                    int[][] chords = { I, IV, V, I };
                    for (int k = 0; k < 4; k++)
                    {
                        float len = k == 3 ? 2.6f : 0.42f;
                        foreach (int n in chords[k]) Add(s, at[k], len, c + n, k == 3 ? 0.62f : 0.5f, 0f, MusicInstrument.Strings);
                        foreach (int n in chords[k]) Add(s, at[k], len, c + 12 + n, k == 3 ? 0.6f : 0.5f, -0.2f, MusicInstrument.Piano);
                        Add(s, at[k], len, c - 12 + chords[k][0], 0.5f, -0.1f, MusicInstrument.Cello);
                    }
                    for (int k = 0; k < 8; k++) Add(s, 1.4f + 0.05f * k, 1.5f, c + 12 + new[] { 0, 4, 7, 12, 16, 19, 24, 28 }[k], 0.45f, 0.4f, MusicInstrument.Harp);
                    Add(s, 1.4f, 2f, 49, 0.35f, 0.3f, MusicInstrument.Drums); // crash cymbal, gently
                    Add(s, 1.4f, 0.5f, 36, 0.5f, 0f, MusicInstrument.Drums);
                    s.Length = 5f;
                    break;
                }
                default:
                {
                    // A two-note chime.
                    var bell = MusicInstrument.Glockenspiel;
                    Add(s, 0f, 1.2f, c + 12 + 7, 0.5f, 0.2f, bell);
                    Add(s, 0.22f, 1.6f, c + 24, 0.55f, 0.3f, bell);
                    s.Length = 2.5f;
                    break;
                }
            }
            s.Lineup = new[] { "sting" };
            return s;
        }

        /// <summary>
        /// The tension layer for a tank in trouble: a low held note, a soft heartbeat of plucked
        /// strings and an uneasy held chord. Exactly <see cref="TensionBars"/> bars long, so it loops.
        /// </summary>
        public static Score ComposeTension(int key, uint seed)
        {
            var r = new Rng(seed ^ 0x7E25u);
            var s = new Score { Seed = seed, Mood = MusicMood.Night, Key = ((key % 12) + 12) % 12, Minor = true, Bpm = 64f, Title = "Trouble" };
            float beat = s.BeatSeconds, bar = 4f * beat;
            int low = 36 + s.Key;
            if (low < 38) low += 12;
            for (int b = 0; b < TensionBars; b++)
            {
                float t = b * bar;
                // The heartbeat: two soft plucks, every bar.
                Add(s, t, beat * 0.6f, low, 0.5f, -0.1f, MusicInstrument.Pizzicato);
                Add(s, t + beat * 0.55f, beat * 0.6f, low, 0.38f, -0.1f, MusicInstrument.Pizzicato);
                Add(s, t + 2f * beat, beat * 0.6f, low, 0.45f, -0.1f, MusicInstrument.Pizzicato);
                Add(s, t + 2.55f * beat, beat * 0.6f, low, 0.34f, -0.1f, MusicInstrument.Pizzicato);
            }
            // A low cello and an uneasy chord (minor, with the note a half step above leaning on it).
            Add(s, 0f, TensionBars * bar - 0.3f, low, 0.4f, -0.2f, MusicInstrument.Cello);
            int[] chord = { 12, 15, 19 };
            foreach (int n in chord) Add(s, 0.05f, TensionBars * bar * 0.5f - 0.2f, low + n, 0.22f, 0.3f, MusicInstrument.Strings);
            foreach (int n in new[] { 13, 15, 19 }) Add(s, TensionBars * bar * 0.5f, TensionBars * bar * 0.5f - 0.3f, low + n, 0.22f, 0.3f, MusicInstrument.Strings);
            if (r.Next() < 0.5f) Add(s, bar * 2f, bar, low + 25, 0.18f, 0.5f, MusicInstrument.Celesta);
            s.Bars = TensionBars;
            s.Length = TensionBars * bar;
            s.Lineup = new[] { "cello", "strings", "pizzicato" };
            return s;
        }

        /// <summary>How many bars the tension layer loops over.</summary>
        public const int TensionBars = 4;

        // ---------------------------------------------------------------- the title theme

        /// <summary>Bars in one time round the title theme (it loops on the title screen).</summary>
        public const int ThemeBars = 34;
        /// <summary>The theme's tempo.</summary>
        public const float ThemeBpm = 96f;

        // The tune, written out by hand: (bar, beat, length in beats, MIDI note). An original melody in
        // F major whose leaps hop like a frog; "tick-tock" wood blocks nod to the title's lily pad clock.
        private static readonly float[,] ThemeA =
        {
            { 0, 0, 0.5f, 72 }, { 0, 0.5f, 0.5f, 77 }, { 0, 1, 0.5f, 76 }, { 0, 1.5f, 0.5f, 77 }, { 0, 2, 1, 72 }, { 0, 3, 1, 69 },
            { 1, 0, 0.5f, 67 }, { 1, 0.5f, 0.5f, 72 }, { 1, 1, 1, 76 }, { 1, 2, 0.5f, 74 }, { 1, 2.5f, 0.5f, 72 }, { 1, 3, 1, 67 },
            { 2, 0, 0.5f, 69 }, { 2, 0.5f, 0.5f, 74 }, { 2, 1, 1, 77 }, { 2, 2, 0.5f, 76 }, { 2, 2.5f, 0.5f, 74 }, { 2, 3, 1, 69 },
            { 3, 0, 1, 70 }, { 3, 1, 0.5f, 74 }, { 3, 1.5f, 0.5f, 77 }, { 3, 2, 1.5f, 76 },
            { 4, 0, 0.5f, 72 }, { 4, 0.5f, 0.5f, 77 }, { 4, 1, 0.5f, 76 }, { 4, 1.5f, 0.5f, 77 }, { 4, 2, 1, 72 }, { 4, 3, 1, 69 },
            { 5, 0, 0.5f, 67 }, { 5, 0.5f, 0.5f, 72 }, { 5, 1, 0.5f, 76 }, { 5, 1.5f, 0.5f, 79 }, { 5, 2, 0.5f, 77 }, { 5, 2.5f, 0.5f, 76 }, { 5, 3, 1, 74 },
            { 6, 0, 0.5f, 74 }, { 6, 0.5f, 0.5f, 77 }, { 6, 1, 1, 82 }, { 6, 2, 0.5f, 81 }, { 6, 2.5f, 0.5f, 79 }, { 6, 3, 0.5f, 77 }, { 6, 3.5f, 0.5f, 76 },
            { 7, 0, 2, 77 }, { 7, 2.5f, 0.25f, 72 }, { 7, 2.75f, 1, 77 },
        };
        private static readonly int[] ThemeAChords = { 0, 4, 5, 3, 0, 4, 3, 0 }; // F C Dm Bb F C Bb F (steps of F major)

        private static readonly float[,] ThemeB =
        {
            { 0, 0, 2, 81 }, { 0, 2, 1, 79 }, { 0, 3, 1, 77 },
            { 1, 0, 2, 77 }, { 1, 2, 1, 74 }, { 1, 3, 1, 77 },
            { 2, 0, 2, 72 }, { 2, 2, 1, 69 }, { 2, 3, 1, 72 },
            { 3, 0, 3, 76 },
            { 4, 0, 1.5f, 81 }, { 4, 1.5f, 0.5f, 82 }, { 4, 2, 1, 81 }, { 4, 3, 1, 79 },
            { 5, 0, 1.5f, 77 }, { 5, 1.5f, 0.5f, 79 }, { 5, 2, 1, 77 }, { 5, 3, 1, 74 },
            { 6, 0, 1, 79 }, { 6, 1, 1, 70 }, { 6, 2, 1, 74 }, { 6, 3, 1, 79 },
            { 7, 0, 2, 76 }, { 7, 2, 2, 79 },
        };
        private static readonly int[] ThemeBChords = { 5, 3, 0, 4, 5, 3, 1, 4 }; // Dm Bb F C Dm Bb Gm C

        /// <summary>
        /// The "Time for Frog" theme for the title screen: always the same, so it becomes the game's
        /// tune. A wood-block tick-tock intro, the hopping tune on clarinet over a bouncy piano, again
        /// with flute and strings, a smoother middle on flute, then everyone. Exactly
        /// <see cref="ThemeBars"/> bars, written to loop.
        /// </summary>
        public static Score ComposeTheme()
        {
            var s = new Score { Seed = MusicDirector.TitleSeed, Mood = MusicMood.Title, Title = "Time for Frog", Bpm = ThemeBpm, Key = 5, Minor = false, Bars = ThemeBars };
            s.Lineup = new[] { "clarinet", "piano", "flute", "strings", "pizzicato", "celesta", "wood blocks" };
            float beat = s.BeatSeconds, bar = 4f * beat;
            int bass = 41; // F2
            var scale = MajorScale;

            void Clock(float t, float level)
            {
                for (int k = 0; k < 4; k++) Add(s, t + k * beat, beat * 0.4f, k % 2 == 0 ? 76 : 77, level * (k == 0 ? 1.1f : 1f), 0.3f, MusicInstrument.Drums);
            }
            void Bounce(float t, int degree, float level)
            {
                // Oom-pah: a low note on one and three, a chord on two and four (the hop of the theme).
                var notes = ChordNotes(scale, bass, degree, false);
                Add(s, t, beat * 0.9f, notes[0], 0.5f * level, -0.3f, MusicInstrument.Piano);
                Add(s, t + 2f * beat, beat * 0.9f, notes[1], 0.45f * level, -0.3f, MusicInstrument.Piano);
                foreach (int k in new[] { 2, 3, 4 })
                {
                    Add(s, t + beat, beat * 0.5f, notes[k], 0.36f * level, -0.1f, MusicInstrument.Piano);
                    Add(s, t + 3f * beat, beat * 0.5f, notes[k], 0.34f * level, -0.1f, MusicInstrument.Piano);
                }
                Add(s, t, beat * 0.6f, notes[0] - 12, 0.55f * level, -0.2f, MusicInstrument.Pizzicato);
                Add(s, t + 2f * beat, beat * 0.6f, notes[1] - 12, 0.5f * level, -0.2f, MusicInstrument.Pizzicato);
            }
            void Tune(float t, float[,] tune, MusicInstrument lead, float level, int shift = 0, MusicInstrument? doubled = null)
            {
                for (int k = 0; k < tune.GetLength(0); k++)
                {
                    float at = t + tune[k, 0] * bar + tune[k, 1] * beat;
                    float len = tune[k, 2] * beat * 1.02f;
                    int pitch = (int)tune[k, 3] + shift;
                    Add(s, at, len, pitch, level, 0.2f, lead);
                    if (doubled.HasValue) Add(s, at, len, pitch + 12, level * 0.8f, 0.35f, doubled.Value);
                }
            }
            void Pad(float t, int[] chords, float level)
            {
                for (int b = 0; b < chords.Length; b++)
                {
                    var n = ChordNotes(scale, bass, chords[b], false);
                    for (int k = 1; k <= 3; k++) Add(s, t + b * bar + 0.02f * k, bar * 0.98f, n[k] + 12, level, -0.4f + 0.4f * (k - 1), MusicInstrument.Strings);
                }
            }

            float time = 0f;
            // Intro: the clock ticks, the bass sets off.
            for (int b = 0; b < 2; b++)
            {
                Clock(time, 0.45f);
                if (b == 1) { Add(s, time, beat * 0.6f, bass, 0.55f, -0.2f, MusicInstrument.Pizzicato); Add(s, time + 2f * beat, beat * 0.6f, bass + 7, 0.5f, -0.2f, MusicInstrument.Pizzicato); }
                time += bar;
            }
            // A: the hopping tune on clarinet.
            for (int b = 0; b < 8; b++) { Bounce(time + b * bar, ThemeAChords[b], 1f); Clock(time + b * bar, 0.22f); }
            Tune(time, ThemeA, MusicInstrument.Clarinet, 0.62f);
            time += 8f * bar;
            // A again: flute joins an octave up, strings underneath.
            for (int b = 0; b < 8; b++) Bounce(time + b * bar, ThemeAChords[b], 1f);
            Tune(time, ThemeA, MusicInstrument.Clarinet, 0.6f, 0, MusicInstrument.Flute);
            Pad(time, ThemeAChords, 0.26f);
            time += 8f * bar;
            // B: smoother, on flute, the piano rolling chords.
            for (int b = 0; b < 8; b++)
            {
                var n = ChordNotes(scale, bass, ThemeBChords[b], false);
                for (int k = 0; k < 5; k++) Add(s, time + b * bar + k * beat * 0.5f, bar - k * beat * 0.5f, n[k], 0.38f, -0.3f, MusicInstrument.Piano);
                Add(s, time + b * bar, bar * 0.95f, n[0] - 12, 0.4f, -0.2f, MusicInstrument.Cello);
            }
            Tune(time, ThemeB, MusicInstrument.Flute, 0.6f);
            Pad(time, ThemeBChords, 0.3f);
            time += 8f * bar;
            // A, everyone: celesta sparkles on top, back to the clock.
            for (int b = 0; b < 8; b++)
            {
                Bounce(time + b * bar, ThemeAChords[b], 1.1f);
                Clock(time + b * bar, 0.25f);
                if (b % 2 == 0) Add(s, time + b * bar, beat * 2f, ChordNotes(scale, bass, ThemeAChords[b], false)[3] + 24, 0.35f, 0.45f, MusicInstrument.Celesta);
            }
            Tune(time, ThemeA, MusicInstrument.Clarinet, 0.65f, 0, MusicInstrument.Flute);
            Pad(time, ThemeAChords, 0.28f);
            time += 8f * bar;
            s.Length = time;
            return s;
        }

        private static bool SameAs(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>The notes of a chord built on a scale step, low root first (MIDI numbers).</summary>
        public static int[] ChordNotes(int[] scale, int bass, int degree, bool seventh)
        {
            int Note(int step) => bass + scale[step % 7] + 12 * (step / 7);
            int root = Note(degree);
            // Keep the left hand low but not muddy: fold roots above A3-ish down an octave.
            int shift = root - bass >= 8 ? -12 : 0;
            var n = new List<int> { root + shift, Note(degree + 4) + shift, root + 12 + shift, Note(degree + 2) + 12 + shift, Note(degree + 4) + 12 + shift };
            if (seventh) n[4] = Note(degree + 6) + 12 + shift;
            return n.ToArray();
        }

        private static void LeftHand(Score s, ref Rng r, Lineup band, int[] scale, int bass, int degree, bool sevenths, int[] pattern, float barStart, float beat, float vel)
        {
            bool seventh = sevenths && degree != 4 && r.Next() < 0.5f;
            var notes = ChordNotes(scale, bass, degree, seventh);
            float half = beat * 0.5f;
            for (int k = 0; k < pattern.Length; k++)
            {
                if (pattern[k] < 0) continue;
                // Held as if the sustain pedal were down, until the bar ends.
                float start = barStart + k * half + r.Signed() * 0.008f;
                float len = (pattern.Length - k) * half + half;
                float v = vel * (k == 0 ? 1.1f : 0.85f + 0.1f * r.Next());
                Add(s, start, len, notes[pattern[k]], v * band.HandLevel, -0.35f + 0.08f * pattern[k], band.Hand);
            }
        }

        /// <summary>A rhythm for two bars: lengths in half-beats (negative = a rest), adding up to 16.</summary>
        private static int[] MakeMotif(ref Rng r, float restChance, bool busy)
        {
            var list = new List<int>();
            int used = 0;
            if (r.Next() < 0.4f) { list.Add(-1); used = 1; } // a little pick-up rest
            while (used < 16)
            {
                int[] choices = busy ? new[] { 1, 1, 2, 2, 3, 4 } : new[] { 2, 2, 3, 4, 4, 6 };
                int len = choices[r.Int(choices.Length)];
                if (used + len > 16) len = 16 - used;
                if (list.Count > 0 && r.Next() < restChance) { list.Add(-Math.Min(len, 2)); used += Math.Min(len, 2); continue; }
                list.Add(len);
                used += len;
            }
            // End on a held note, not a rest.
            if (list[list.Count - 1] < 0) list[list.Count - 1] = -list[list.Count - 1];
            return list.ToArray();
        }

        /// <summary>Writes four bars of tune: the motif, then its answer. Returns where the tune ended (in scale steps).</summary>
        private static int Tune(Score s, ref Rng r, MusicInstrument lead, int[] scale, int baseNote, int[] prog, int[] motif, float start, float beat, int at, bool cadence, bool final, bool isB)
        {
            float half = beat * 0.5f;
            for (int phrase = 0; phrase < 2; phrase++)
            {
                int pos = 0;
                float phraseStart = start + phrase * 8f * beat;
                bool answer = phrase == 1;
                // Shape: climb through the first phrase, settle in the answer.
                int drift = answer ? -1 : 1;
                for (int n = 0; n < motif.Length; n++)
                {
                    int len = motif[n];
                    if (len < 0) { pos -= len; continue; }
                    int barInPhrase = Math.Min(1, pos / 8);
                    int chord = prog[phrase * 2 + barInPhrase];
                    bool lastNote = n == motif.Length - 1;
                    bool strong = pos % 4 == 0 || len >= 4;
                    // Turn round at the edges of the tune's range.
                    int lo = isB ? 2 : 0, hi = isB ? 12 : 11;
                    if (at >= hi - 1) drift = -1; else if (at <= lo + 1) drift = 1;
                    int before = at;
                    if (lastNote && answer && (cadence || final)) at = Nearest(at, 0, 7); // home note
                    else if (strong)
                    {
                        // A chord note one or two steps on (sometimes a leap), never the same note twice running.
                        float roll = r.Next();
                        int stride = roll < 0.6f ? 1 : roll < 0.9f ? 2 : 3;
                        at = NearestChordTone(at + drift * stride, chord);
                        if (at == before) at = NearestChordTone(at + drift * 2, chord);
                    }
                    else at += r.Next() < 0.75f ? drift : -drift;
                    if (at == before && !lastNote) at += drift;
                    at = Math.Max(lo, Math.Min(hi, at));
                    int pitch = baseNote + scale[((at % 7) + 7) % 7] + 12 * (int)Math.Floor(at / 7f);
                    float noteStart = phraseStart + pos * half + r.Signed() * 0.01f;
                    float noteLen = len * half * (lastNote ? 1.6f : 1.05f);
                    float vel = 0.5f + (strong ? 0.1f : 0f) + 0.06f * r.Next();
                    Add(s, noteStart, noteLen, pitch, vel, 0.2f, lead);
                    pos += len;
                }
            }
            return at;
        }

        private static int NearestChordTone(int at, int degree)
        {
            int best = at, bestD = 99;
            for (int d = -3; d <= 3; d++)
            {
                int step = (((at + d) % 7) + 7) % 7;
                int rel = ((step - degree) % 7 + 7) % 7;
                if (rel == 0 || rel == 2 || rel == 4)
                {
                    if (Math.Abs(d) < bestD) { bestD = Math.Abs(d); best = at + d; }
                }
            }
            return best;
        }

        private static int Nearest(int at, int step, int period)
        {
            int below = at - (((at - step) % period) + period) % period;
            return at - below <= below + period - at ? below : below + period;
        }

        /// <summary>Comfortable range (MIDI) of each instrument: notes outside it move by octaves.</summary>
        public static void RangeOf(MusicInstrument i, out int lo, out int hi)
        {
            switch (i)
            {
                case MusicInstrument.Kalimba: lo = 55; hi = 88; break;
                case MusicInstrument.Marimba: lo = 45; hi = 96; break;
                case MusicInstrument.NylonGuitar: case MusicInstrument.CleanGuitar: case MusicInstrument.OverdriveGuitar: lo = 40; hi = 84; break;
                case MusicInstrument.Strings: case MusicInstrument.Pad: lo = 36; hi = 93; break;
                case MusicInstrument.Pizzicato: lo = 36; hi = 84; break;
                case MusicInstrument.Harp: lo = 28; hi = 100; break;
                case MusicInstrument.Flute: lo = 60; hi = 93; break;
                case MusicInstrument.Clarinet: lo = 50; hi = 89; break;
                case MusicInstrument.Bassoon: lo = 34; hi = 72; break;
                case MusicInstrument.Cello: lo = 36; hi = 76; break;
                case MusicInstrument.Glockenspiel: lo = 72; hi = 100; break;
                case MusicInstrument.Celesta: lo = 60; hi = 100; break;
                case MusicInstrument.SteelDrums: lo = 55; hi = 88; break;
                case MusicInstrument.AcousticBass: case MusicInstrument.FingerBass: lo = 28; hi = 55; break;
                case MusicInstrument.Drums: lo = 35; hi = 81; break;
                case MusicInstrument.SynthBass: case MusicInstrument.SynthReese: case MusicInstrument.SynthSub: lo = 28; hi = 55; break;
                case MusicInstrument.SynthPluck: case MusicInstrument.SynthPad: lo = 48; hi = 88; break;
                case MusicInstrument.SynthLead: lo = 57; hi = 88; break;
                case MusicInstrument.SynthBell: lo = 60; hi = 96; break;
                default: lo = 21; hi = 100; break;
            }
        }

        internal static void Add(Score s, float start, float length, int pitch, float velocity, float pan, MusicInstrument instrument = MusicInstrument.Piano, float bright = 0f)
        {
            if (instrument != MusicInstrument.Drums)
            {
                RangeOf(instrument, out int lo, out int hi);
                while (pitch < lo) pitch += 12;
                while (pitch > hi) pitch -= 12;
            }
            if (pitch < 21 || pitch > 108) return;
            s.Notes.Add(new ScoreNote
            {
                Start = Math.Max(0f, start),
                Length = length,
                Pitch = (byte)pitch,
                Velocity = Math.Max(0.05f, Math.Min(1f, velocity)),
                Instrument = instrument,
                Pan = Math.Max(-1f, Math.Min(1f, pan)),
                Bright = bright,
            });
        }

        /// <summary>
        /// The other parts of a bar besides the hands and the tune: a soft held chord (pad), a low
        /// bass note, a bell "sparkle" now and then, and light hand percussion.
        /// </summary>
        private static void Layers(Score s, ref Rng r, Lineup band, int[] scale, int bass, int degree, float barStart, float beat, int barInPhrase, bool isB, bool opening)
        {
            float bar = 4f * beat;
            var notes = ChordNotes(scale, bass, degree, false);
            if (band.Pad.HasValue && (barInPhrase % 2 == 0))
            {
                // Held across two bars, middle of the keyboard, quietly.
                for (int k = 1; k <= 3; k++) Add(s, barStart + 0.02f * k, bar * 2f, notes[k] + 12, 0.26f + (isB ? 0.04f : 0f), -0.5f + 0.5f * (k - 1), band.Pad.Value);
            }
            if (band.Bass.HasValue)
            {
                bool plucked = band.Bass.Value == MusicInstrument.AcousticBass || band.Bass.Value == MusicInstrument.Pizzicato || band.Bass.Value == MusicInstrument.FingerBass;
                if (plucked)
                {
                    Add(s, barStart, beat * 1.5f, notes[0] - 12, 0.55f, -0.1f, band.Bass.Value);
                    Add(s, barStart + 2f * beat, beat * 1.5f, notes[1] - 12, 0.45f, -0.1f, band.Bass.Value);
                }
                else Add(s, barStart, bar, notes[0] - 12, 0.42f, -0.15f, band.Bass.Value);
            }
            if (band.Sparkle.HasValue && barInPhrase == 0 && (opening || r.Next() < 0.6f))
            {
                // A bell note on top: a chord note two octaves up.
                Add(s, barStart + beat * (r.Next() < 0.5f ? 0f : 2f), beat * 2f, notes[3] + 24, 0.32f + 0.08f * r.Next(), 0.45f, band.Sparkle.Value);
            }
            if (band.Percussion != null && !(opening && barInPhrase < 2))
            {
                var p = band.Percussion;
                for (int k = 0; k < p.Length; k++)
                {
                    if (p[k] == 0) continue;
                    float v = (k % 4 == 0 ? 0.42f : 0.3f) + 0.06f * r.Next();
                    Add(s, barStart + k * beat * 0.5f + r.Signed() * 0.006f, beat * 0.5f, p[k], v * band.PercussionLevel, 0.15f * (k % 3 - 1), MusicInstrument.Drums);
                }
            }
        }

        /// <summary>
        /// Who plays in a piece: the tune (lead, and another for the middle section), the hands
        /// (chords and arpeggios), and optional pad, bass, bells and percussion. Picked from the mood,
        /// then coloured by the season (winter bells, spring woodwinds, summer guitar, autumn cello)
        /// and the tank's biome (rainforest marimba and hand drums, desert guitar, riverbank harp,
        /// island steel drums, volcanic low strings and toms).
        /// </summary>
        private sealed class Lineup
        {
            public MusicInstrument LeadA, LeadB, Hand;
            public MusicInstrument? Pad, Bass, Sparkle;
            /// <summary>Eight half-beats of drum keys (0 = nothing), or null for no percussion.</summary>
            public int[] Percussion;
            public float HandLevel = 1f, PercussionLevel = 1f;

            public MusicInstrument Lead(bool isB) => isB ? LeadB : LeadA;

            private static MusicInstrument Pick(ref Rng r, params MusicInstrument[] from) => from[r.Int(from.Length)];

            public static Lineup Choose(MusicMood mood, MusicColour colour, uint seed)
            {
                var r = new Rng(seed ^ 0x5EED0B1Du);
                var b = new Lineup();
                switch (mood)
                {
                    case MusicMood.Title:
                        b.LeadA = MusicInstrument.Piano; b.LeadB = MusicInstrument.Flute; b.Hand = MusicInstrument.Piano;
                        b.Pad = MusicInstrument.Strings; b.Sparkle = MusicInstrument.Celesta; b.Bass = MusicInstrument.Cello;
                        return b; // the theme is always the same
                    case MusicMood.Night:
                        b.LeadA = Pick(ref r, MusicInstrument.Piano, MusicInstrument.Piano, MusicInstrument.Flute, MusicInstrument.Celesta);
                        b.Hand = Pick(ref r, MusicInstrument.Piano, MusicInstrument.Harp);
                        if (r.Next() < 0.7f) b.Pad = Pick(ref r, MusicInstrument.Pad, MusicInstrument.Strings);
                        b.HandLevel = 0.9f;
                        break;
                    case MusicMood.Building:
                        b.LeadA = Pick(ref r, MusicInstrument.Marimba, MusicInstrument.Pizzicato, MusicInstrument.Kalimba, MusicInstrument.Clarinet);
                        b.Hand = Pick(ref r, MusicInstrument.Marimba, MusicInstrument.NylonGuitar, MusicInstrument.Piano);
                        b.Bass = Pick(ref r, MusicInstrument.AcousticBass, MusicInstrument.Pizzicato);
                        if (r.Next() < 0.6f) b.Percussion = new[] { 70, 70, 70, 70, 70, 70, 70, 70 }; // a soft shaker
                        b.PercussionLevel = 0.6f;
                        break;
                    default:
                        b.LeadA = Pick(ref r, MusicInstrument.Piano, MusicInstrument.Flute, MusicInstrument.Clarinet, MusicInstrument.Kalimba, MusicInstrument.NylonGuitar);
                        b.Hand = Pick(ref r, MusicInstrument.Piano, MusicInstrument.Piano, MusicInstrument.NylonGuitar, MusicInstrument.Harp);
                        if (r.Next() < 0.5f) b.Pad = MusicInstrument.Strings;
                        if (r.Next() < 0.35f) b.Bass = Pick(ref r, MusicInstrument.Cello, MusicInstrument.AcousticBass);
                        break;
                }

                // The season's colour.
                switch (colour.Season)
                {
                    case Season.Winter:
                        b.Sparkle = Pick(ref r, MusicInstrument.Glockenspiel, MusicInstrument.Celesta);
                        if (r.Next() < 0.5f) b.Pad = MusicInstrument.Strings;
                        break;
                    case Season.Spring:
                        if (r.Next() < 0.6f) b.LeadA = Pick(ref r, MusicInstrument.Flute, MusicInstrument.Clarinet);
                        break;
                    case Season.Summer:
                        if (r.Next() < 0.6f) b.Hand = MusicInstrument.NylonGuitar;
                        if (r.Next() < 0.4f) b.LeadA = Pick(ref r, MusicInstrument.Kalimba, MusicInstrument.Marimba);
                        break;
                    case Season.Autumn:
                        if (r.Next() < 0.6f) b.Bass = MusicInstrument.Cello;
                        if (r.Next() < 0.3f) b.LeadA = MusicInstrument.Bassoon;
                        break;
                }

                // The biome's colour.
                switch (colour.Biome)
                {
                    case Biome.Rainforest:
                        if (r.Next() < 0.7f) b.Hand = MusicInstrument.Marimba;
                        if (mood != MusicMood.Night && r.Next() < 0.7f) { b.Percussion = new[] { 63, 0, 62, 64, 0, 62, 63, 0 }; b.PercussionLevel = 0.75f; }
                        break;
                    case Biome.Desert:
                        if (r.Next() < 0.7f) b.Hand = MusicInstrument.NylonGuitar;
                        if (r.Next() < 0.4f) b.LeadA = MusicInstrument.Clarinet;
                        break;
                    case Biome.Riverbank:
                        if (r.Next() < 0.7f) b.Hand = MusicInstrument.Harp;
                        break;
                    case Biome.Islands:
                        if (r.Next() < 0.7f) b.LeadA = MusicInstrument.SteelDrums;
                        if (mood != MusicMood.Night && r.Next() < 0.5f) { b.Percussion = new[] { 70, 70, 70, 70, 70, 70, 70, 70 }; b.PercussionLevel = 0.5f; }
                        break;
                    case Biome.Volcanic:
                        if (r.Next() < 0.7f) b.Bass = Pick(ref r, MusicInstrument.Cello, MusicInstrument.Bassoon);
                        if (mood != MusicMood.Night && r.Next() < 0.5f) { b.Percussion = new[] { 41, 0, 0, 0, 43, 0, 0, 0 }; b.PercussionLevel = 0.7f; }
                        break;
                    case Biome.CloudForest:
                        if (r.Next() < 0.6f) b.LeadA = MusicInstrument.Flute;
                        if (r.Next() < 0.6f) b.Pad = MusicInstrument.Pad;
                        break;
                    case Biome.Mangrove:
                        if (r.Next() < 0.6f) b.LeadA = Pick(ref r, MusicInstrument.Clarinet, MusicInstrument.Bassoon);
                        if (r.Next() < 0.6f) b.Bass = MusicInstrument.AcousticBass;
                        break;
                    case Biome.Canyon:
                        if (r.Next() < 0.7f) b.Hand = MusicInstrument.NylonGuitar;
                        if (r.Next() < 0.5f) b.LeadA = MusicInstrument.Flute;
                        break;
                    case Biome.Savanna:
                        if (r.Next() < 0.7f) b.LeadA = MusicInstrument.Kalimba;
                        if (mood != MusicMood.Night && r.Next() < 0.6f) { b.Percussion = new[] { 63, 0, 62, 64, 0, 62, 63, 0 }; b.PercussionLevel = 0.65f; }
                        break;
                    case Biome.SnowyPeaks:
                        if (r.Next() < 0.7f) b.Sparkle = Pick(ref r, MusicInstrument.Celesta, MusicInstrument.Glockenspiel);
                        if (r.Next() < 0.5f) b.Hand = MusicInstrument.Harp;
                        break;
                    case Biome.Cavern:
                        if (r.Next() < 0.7f) b.Pad = MusicInstrument.Pad;
                        if (r.Next() < 0.5f) b.Sparkle = MusicInstrument.Celesta;
                        if (r.Next() < 0.5f) b.Bass = MusicInstrument.Cello;
                        break;
                }

                // The landmark theme's colour: its own voices, most of the time.
                var theme = ThemeOf(colour);
                var tr = new Rng(seed ^ 0x7E3A11E5u);
                if (theme != null && tr.Next() < ThemeChance)
                {
                    b.LeadA = theme.Leads[tr.Int(theme.Leads.Length)];
                    b.Hand = theme.Hands[tr.Int(theme.Hands.Length)];
                    if (theme.Pad.HasValue) b.Pad = theme.Pad;
                    if (theme.Bass.HasValue) b.Bass = theme.Bass;
                    if (theme.Sparkle.HasValue) b.Sparkle = theme.Sparkle;
                    if (theme.Percussion != null && mood != MusicMood.Night) { b.Percussion = theme.Percussion; b.PercussionLevel = theme.PercussionLevel; }
                }

                // The middle section: a different voice sings the tune.
                b.LeadB = Pick(ref r, MusicInstrument.Flute, MusicInstrument.Clarinet, MusicInstrument.Piano, MusicInstrument.Strings, MusicInstrument.Cello);
                if (b.LeadB == b.LeadA) b.LeadB = b.LeadA == MusicInstrument.Piano ? MusicInstrument.Flute : MusicInstrument.Piano;
                if (b.Hand == MusicInstrument.Harp || b.Hand == MusicInstrument.NylonGuitar) b.HandLevel *= 1.1f;
                return b;
            }

            /// <summary>"Piano, flute and harp" and so on.</summary>
            public string[] Describe()
            {
                var list = new List<string>();
                void Add(MusicInstrument? i) { if (i.HasValue) { string n = NameOf(i.Value); if (!list.Contains(n)) list.Add(n); } }
                Add(LeadA); Add(Hand); Add(LeadB); Add(Pad); Add(Bass); Add(Sparkle);
                if (Percussion != null) list.Add(Percussion[0] == 70 ? "shaker" : Percussion[0] == 63 ? "hand drums" : Percussion[0] == 76 ? "wood blocks" : "drums");
                return list.ToArray();
            }
        }

        // ------------------------------------------------------------------ landmark themes

        /// <summary>How often a piece in a themed tank takes the theme's colour (the rest stay plain, for variety).</summary>
        public const float ThemeChance = 0.75f;

        /// <summary>How a landmark theme set colours the music (see <see cref="ThemeSets"/>; same order).</summary>
        private sealed class ThemeMusic
        {
            /// <summary>The mode for the chords (seven notes), or null to keep major or minor.</summary>
            public int[] Scale;
            /// <summary>Four-chord phrases that suit <see cref="Scale"/>.</summary>
            public int[][] Progressions;
            /// <summary>The notes the tune may use (seven slots, some doubled for a five-note scale), or null for the chord scale.</summary>
            public int[] TuneScale;
            public bool? Minor;
            public MusicInstrument[] Leads, Hands;
            public MusicInstrument? Pad, Bass, Sparkle;
            public int[] Percussion;
            public float PercussionLevel = 0.7f;
            public float BpmShift;
            public string[] Titles;
        }

        // Modes: an old desert mode (a flattened second over a major third), the Dorian folk and
        // church mode, and Mixolydian (major with a flat seventh).
        private static readonly int[] DesertMode = { 0, 1, 4, 5, 7, 8, 10 };
        private static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
        private static readonly int[] Mixolydian = { 0, 2, 4, 5, 7, 9, 10 };
        private static readonly int[][] DesertChords = { new[] { 0, 1, 0, 6 }, new[] { 0, 1, 6, 0 }, new[] { 0, 3, 1, 0 }, new[] { 6, 1, 0, 0 } };
        private static readonly int[][] DorianChords = { new[] { 0, 3, 0, 6 }, new[] { 0, 6, 3, 0 }, new[] { 0, 2, 3, 0 }, new[] { 6, 3, 0, 0 }, new[] { 0, 3, 6, 4 } };
        private static readonly int[][] MixolydianChords = { new[] { 0, 6, 3, 0 }, new[] { 0, 3, 6, 0 }, new[] { 0, 4, 3, 0 }, new[] { 3, 6, 0, 0 }, new[] { 0, 6, 4, 3 } };
        // Five-note tunes, written as seven slots so the tune's steps still work.
        private static readonly int[] MajorFive = { 0, 2, 4, 4, 7, 9, 9 };
        private static readonly int[] MinorFive = { 0, 3, 3, 5, 7, 10, 10 };

        private static readonly ThemeMusic[] Themes =
        {
            new ThemeMusic { Scale = DesertMode, Progressions = DesertChords, Leads = new[] { MusicInstrument.Flute, MusicInstrument.Clarinet }, Hands = new[] { MusicInstrument.Harp, MusicInstrument.NylonGuitar },
                Pad = MusicInstrument.Pad, Percussion = new[] { 63, 0, 62, 64, 0, 62, 63, 0 }, Titles = new[] { "Sphinx", "Pyramid", "Sun Temple", "Obelisk" } },
            new ThemeMusic { TuneScale = MinorFive, Minor = true, Leads = new[] { MusicInstrument.Flute }, Hands = new[] { MusicInstrument.Harp, MusicInstrument.Pizzicato },
                BpmShift = -6f, Titles = new[] { "Pagoda", "Lantern", "Koi Pond", "Tea House", "Torii" } },
            new ThemeMusic { TuneScale = MajorFive, Minor = false, Leads = new[] { MusicInstrument.Flute, MusicInstrument.Clarinet }, Hands = new[] { MusicInstrument.Harp, MusicInstrument.Pizzicato },
                Sparkle = MusicInstrument.Glockenspiel, Titles = new[] { "Pavilion", "Moon Gate", "Jade", "Lotus" } },
            new ThemeMusic { Scale = Dorian, Progressions = DorianChords, Minor = true, Leads = new[] { MusicInstrument.Strings, MusicInstrument.Clarinet, MusicInstrument.Cello }, Hands = new[] { MusicInstrument.Harp, MusicInstrument.Piano },
                Pad = MusicInstrument.Strings, Bass = MusicInstrument.Cello, Sparkle = MusicInstrument.Glockenspiel, BpmShift = -6f, Titles = new[] { "Cloister", "Bell Tower", "Vespers", "Chapel" } },
            new ThemeMusic { Minor = false, Leads = new[] { MusicInstrument.Clarinet, MusicInstrument.Flute }, Hands = new[] { MusicInstrument.Pizzicato, MusicInstrument.Piano },
                Bass = MusicInstrument.AcousticBass, Titles = new[] { "Grand Tour", "Postcard", "Clock Tower", "Leaning" } },
            new ThemeMusic { Scale = Dorian, Progressions = DorianChords, Minor = true, Leads = new[] { MusicInstrument.Flute, MusicInstrument.Cello }, Hands = new[] { MusicInstrument.Harp },
                Pad = MusicInstrument.Strings, Bass = MusicInstrument.Cello, Titles = new[] { "Fjord", "Longship", "Rune Stone", "Northern" } },
            new ThemeMusic { Scale = DesertMode, Progressions = DesertChords, Leads = new[] { MusicInstrument.Clarinet, MusicInstrument.Flute }, Hands = new[] { MusicInstrument.NylonGuitar },
                Percussion = new[] { 63, 0, 0, 62, 64, 0, 62, 0 }, Titles = new[] { "Oasis", "Courtyard", "Souk", "Minaret" } },
            new ThemeMusic { Minor = false, Leads = new[] { MusicInstrument.Marimba, MusicInstrument.NylonGuitar, MusicInstrument.Clarinet }, Hands = new[] { MusicInstrument.NylonGuitar },
                Bass = MusicInstrument.AcousticBass, Percussion = new[] { 70, 70, 70, 70, 70, 70, 70, 70 }, PercussionLevel = 0.5f, BpmShift = 6f, Titles = new[] { "Fiesta", "Hacienda", "Plaza", "Mission" } },
            new ThemeMusic { TuneScale = MajorFive, Minor = false, Leads = new[] { MusicInstrument.Kalimba, MusicInstrument.Marimba }, Hands = new[] { MusicInstrument.Marimba },
                Bass = MusicInstrument.AcousticBass, Percussion = new[] { 63, 0, 62, 64, 0, 62, 63, 0 }, BpmShift = 4f, Titles = new[] { "Baobab", "Savanna", "Kalimba", "Sundown" } },
            new ThemeMusic { Scale = Mixolydian, Progressions = MixolydianChords, Minor = false, Leads = new[] { MusicInstrument.Flute, MusicInstrument.Clarinet }, Hands = new[] { MusicInstrument.Harp },
                Pad = MusicInstrument.Pad, Percussion = new[] { 63, 0, 64, 0, 63, 63, 64, 0 }, PercussionLevel = 0.55f, Titles = new[] { "Monsoon", "Stepwell", "Lotus", "Temple" } },
            new ThemeMusic { Minor = false, Leads = new[] { MusicInstrument.Clarinet, MusicInstrument.Flute }, Hands = new[] { MusicInstrument.Pizzicato, MusicInstrument.Harp },
                Titles = new[] { "Windmill", "Canal", "Island", "Chalet" } },
            new ThemeMusic { Scale = Mixolydian, Progressions = MixolydianChords, Minor = false, Leads = new[] { MusicInstrument.Piano, MusicInstrument.Clarinet }, Hands = new[] { MusicInstrument.Piano },
                Bass = MusicInstrument.AcousticBass, BpmShift = 10f, Titles = new[] { "Saloon", "Main Street", "Boardwalk", "Sheriff's" } },
            new ThemeMusic { TuneScale = MajorFive, Minor = false, Leads = new[] { MusicInstrument.Clarinet, MusicInstrument.Flute, MusicInstrument.NylonGuitar }, Hands = new[] { MusicInstrument.NylonGuitar },
                Bass = MusicInstrument.AcousticBass, Percussion = new[] { 76, 0, 77, 0, 76, 0, 77, 0 }, PercussionLevel = 0.45f, Titles = new[] { "Open Range", "Campfire", "Tumbleweed", "Prairie" } },
        };

        private static ThemeMusic ThemeOf(MusicColour colour) => colour.Theme > 0 && colour.Theme <= Themes.Length ? Themes[colour.Theme - 1] : null;

        /// <summary>The number of landmark themes the music knows (one per theme set).</summary>
        public static int ThemeCount => Themes.Length;

        /// <summary>An instrument's name for people.</summary>
        public static string NameOf(MusicInstrument i)
        {
            switch (i)
            {
                case MusicInstrument.NylonGuitar: return "guitar";
                case MusicInstrument.SteelDrums: return "steel drums";
                case MusicInstrument.Pad: return "warm pad";
                case MusicInstrument.AcousticBass: return "double bass";
                case MusicInstrument.CleanGuitar: return "electric guitar";
                case MusicInstrument.OverdriveGuitar: return "rock guitar";
                case MusicInstrument.FingerBass: return "bass guitar";
                default: return i.ToString().ToLowerInvariant();
            }
        }

        /// <summary>Small repeatable random numbers (xorshift), the music's own.</summary>
        internal struct Rng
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
