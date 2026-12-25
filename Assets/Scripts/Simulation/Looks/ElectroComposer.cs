using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>The kinds of electronic music an awakened tank plays (see <see cref="ElectroComposer"/>).</summary>
    public enum ElectroStyle : byte
    {
        /// <summary>Slow, dark and heavy: a driving synth bass under a big snare.</summary>
        DarkElectro = 0,
        /// <summary>Four kicks to the bar, bass between them, chords that open up.</summary>
        Techno = 1,
        /// <summary>Fast broken beats over a long growling bass.</summary>
        DrumAndBass = 2,
        /// <summary>No drums at all: slow glowing chords and bells, for frogs who have let go.</summary>
        Drift = 3,
    }

    /// <summary>
    /// Writes the electronic music of Alternative reality from a seed: the same seed and style always
    /// give the same piece. The sounds are synthesizers and a drum machine made in code
    /// (<see cref="ElectroRenderer"/>), and no existing tunes are used.
    ///
    /// The shape is a club track's: layers join one by one, a break takes the drums away while a noise
    /// rises, and everything comes back together. A two-bar hook, made up for the piece, repeats and
    /// follows the chords, so there is something to remember.
    ///
    /// Presentation only: its random numbers are its own, never World.Random.
    /// </summary>
    public static class ElectroComposer
    {
        [Flags]
        private enum Layer { None = 0, Kick = 1, Snare = 2, Hats = 4, Open = 8, Bass = 16, Arp = 32, Lead = 64, Pad = 128, Riser = 256, Beat = Kick | Snare | Hats }

        /// <summary>A stretch of the piece: which layers play, and how bright it is at its start and end (0 to 1).</summary>
        private readonly struct Section
        {
            public readonly int Bars;
            public readonly Layer Layers;
            public readonly float From, To;
            public Section(int bars, Layer layers, float from, float to) { Bars = bars; Layers = layers; From = from; To = to; }
            public bool Has(Layer l) => (Layers & l) != 0;
        }

        private static readonly Section[] ElectroShape =
        {
            new Section(4, Layer.Bass | Layer.Pad, 0.2f, 0.45f),
            new Section(8, Layer.Bass | Layer.Kick | Layer.Snare | Layer.Arp, 0.45f, 0.55f),
            new Section(8, Layer.Bass | Layer.Beat | Layer.Arp | Layer.Lead, 0.55f, 0.65f),
            new Section(4, Layer.Pad | Layer.Arp | Layer.Riser, 0.25f, 0.7f),
            new Section(16, Layer.Bass | Layer.Beat | Layer.Open | Layer.Arp | Layer.Lead | Layer.Pad, 0.6f, 0.8f),
            new Section(4, Layer.Bass | Layer.Kick | Layer.Pad, 0.5f, 0.15f),
        };
        private static readonly Section[] TechnoShape =
        {
            new Section(8, Layer.Kick | Layer.Hats | Layer.Bass, 0.2f, 0.45f),
            new Section(8, Layer.Beat | Layer.Bass | Layer.Arp, 0.35f, 0.6f),
            new Section(16, Layer.Beat | Layer.Open | Layer.Bass | Layer.Arp | Layer.Lead, 0.5f, 0.75f),
            new Section(8, Layer.Pad | Layer.Arp | Layer.Riser, 0.2f, 0.8f),
            new Section(16, Layer.Beat | Layer.Open | Layer.Bass | Layer.Arp | Layer.Lead | Layer.Pad, 0.65f, 0.85f),
            new Section(8, Layer.Kick | Layer.Hats | Layer.Bass, 0.5f, 0.15f),
        };
        private static readonly Section[] DrumAndBassShape =
        {
            new Section(8, Layer.Pad | Layer.Arp | Layer.Hats, 0.2f, 0.5f),
            new Section(4, Layer.Pad | Layer.Arp | Layer.Hats | Layer.Riser, 0.5f, 0.7f),
            new Section(16, Layer.Beat | Layer.Open | Layer.Bass | Layer.Arp, 0.5f, 0.7f),
            new Section(16, Layer.Beat | Layer.Open | Layer.Bass | Layer.Lead | Layer.Pad, 0.55f, 0.75f),
            new Section(8, Layer.Pad | Layer.Lead | Layer.Riser, 0.25f, 0.7f),
            new Section(16, Layer.Beat | Layer.Open | Layer.Bass | Layer.Arp | Layer.Lead | Layer.Pad, 0.65f, 0.85f),
            new Section(8, Layer.Pad | Layer.Arp | Layer.Bass, 0.5f, 0.15f),
        };
        private static readonly Section[] DriftShape =
        {
            new Section(8, Layer.Pad, 0.2f, 0.45f),
            new Section(8, Layer.Pad | Layer.Arp, 0.35f, 0.55f),
            new Section(8, Layer.Pad | Layer.Arp | Layer.Lead, 0.5f, 0.7f),
            new Section(8, Layer.Pad | Layer.Lead, 0.6f, 0.2f),
        };

        private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] MinorScale = { 0, 2, 3, 5, 7, 8, 10 };
        // Four chords, as steps of the scale (0 = home).
        private static readonly int[][] MinorChords = { new[] { 0, 0, 5, 6 }, new[] { 0, 5, 2, 6 }, new[] { 0, 3, 5, 6 }, new[] { 0, 6, 5, 4 }, new[] { 0, 2, 6, 3 }, new[] { 5, 6, 0, 0 } };
        private static readonly int[][] MajorChords = { new[] { 0, 3, 5, 4 }, new[] { 3, 0, 4, 5 }, new[] { 0, 2, 3, 3 }, new[] { 5, 3, 0, 4 } };

        // The hook's rhythm: sixteenth steps of a two-bar phrase where a note starts.
        private static readonly int[][] HookRhythms =
        {
            new[] { 0, 3, 6, 10, 12, 16, 19, 22, 26 }, new[] { 0, 6, 8, 11, 14, 16, 22, 24 }, new[] { 2, 4, 7, 10, 16, 18, 20, 23, 28 },
            new[] { 0, 3, 8, 11, 16, 19, 24, 27, 30 }, new[] { 0, 4, 7, 12, 15, 20, 23 },
        };
        private static readonly int[][] SlowHookRhythms = { new[] { 0, 6, 12, 16, 24 }, new[] { 0, 8, 14, 16, 22, 28 }, new[] { 4, 8, 12, 20, 24 } };

        // Sixteenth patterns, as steps of the chord (0 root, 2 third, 4 fifth, 7 octave), -1 = nothing.
        private static readonly int[][] Arps =
        {
            new[] { 0, 4, 7, 9, 7, 4, 0, 4, 0, 4, 7, 11, 9, 7, 4, 2 }, new[] { 0, -1, 7, 4, -1, 7, 0, -1, 9, -1, 7, 4, -1, 7, 4, 2 },
            new[] { 7, 4, 2, 0, 7, 4, 2, 0, 9, 7, 4, 2, 9, 7, 4, 2 }, new[] { 0, 7, -1, 4, 9, -1, 7, 4, 0, 7, -1, 4, 11, -1, 9, 7 },
        };
        // Bass patterns over one bar: 1 root, 2 octave up, 3 fifth, 0 nothing.
        private static readonly int[][] ElectroBass =
        {
            new[] { 1, 0, 1, 1, 2, 0, 1, 1, 1, 0, 1, 1, 2, 1, 1, 3 }, new[] { 1, 1, 0, 1, 1, 0, 2, 1, 1, 1, 0, 1, 3, 0, 2, 1 }, new[] { 1, 0, 0, 1, 0, 1, 1, 0, 1, 0, 0, 2, 0, 1, 3, 1 },
        };
        private static readonly int[][] TechnoBass = { new[] { 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 2 }, new[] { 0, 0, 1, 0, 0, 0, 1, 1, 0, 0, 1, 0, 0, 2, 1, 0 }, new[] { 0, 0, 1, 1, 0, 0, 2, 1, 0, 0, 1, 1, 0, 1, 2, 1 } };
        // Kick and snare steps of the broken beat, two bars each.
        private static readonly int[][] BreakKicks = { new[] { 0, 10, 16, 26 }, new[] { 0, 10, 16, 19, 26 }, new[] { 0, 7, 10, 16, 26, 30 } };

        private static readonly string[] TitleStart = { "Neon", "Voltage", "Midnight", "Chrome", "Signal", "Ultraviolet", "Pulse", "Quantum", "Circuit", "Laser" };
        private static readonly string[] TitleEnd = { "Tadpole", "Pond", "Lily Pad", "Croak", "Leap", "Swamp", "Protocol", "Spawn", "Hop", "Terrarium" };

        // The styles that take turns in each part of the mode.
        private static readonly ElectroStyle[] Waking = { ElectroStyle.DarkElectro };
        private static readonly ElectroStyle[] Growing = { ElectroStyle.Techno, ElectroStyle.DrumAndBass, ElectroStyle.DarkElectro };
        private static readonly ElectroStyle[] Electric = { ElectroStyle.DrumAndBass, ElectroStyle.Techno };
        private static readonly ElectroStyle[] LettingGo = { ElectroStyle.Drift };

        /// <summary>Which part of the mode a stage belongs to, as far as the music goes: a new part brings a new piece at once.</summary>
        public static int PartOf(int stage) => stage <= 1 ? 0 : stage <= 4 ? 1 : stage < AwakeningState.LastStage ? 2 : 3;

        /// <summary>The style of the <paramref name="turn"/>th piece of a stage (they take turns).</summary>
        public static ElectroStyle StyleFor(int stage, int turn)
        {
            int part = PartOf(stage);
            var from = part == 0 ? Waking : part == 1 ? Growing : part == 2 ? Electric : LettingGo;
            return from[(turn % from.Length + from.Length) % from.Length];
        }

        /// <summary>A style's name for people.</summary>
        public static string NameOf(ElectroStyle s) => s == ElectroStyle.DarkElectro ? "dark electro" : s == ElectroStyle.Techno ? "techno" : s == ElectroStyle.DrumAndBass ? "drum and bass" : "drifting synths";

        /// <summary>Makes up a piece. At <paramref name="night"/> it is darker, with softer hi-hats.</summary>
        public static Score Compose(ElectroStyle style, uint seed, bool night = false)
        {
            var r = new ScoreComposer.Rng(seed ^ 0xE1EC7205u);
            var s = new Score { Seed = seed, Mood = MusicMood.Awakened, Style = style, Minor = style != ElectroStyle.Drift };
            s.Key = r.Int(12);
            Section[] shape;
            int barsPerChord;
            switch (style)
            {
                case ElectroStyle.Techno: s.Bpm = 124f + r.Int(3) * 2f; shape = TechnoShape; barsPerChord = 2; break;
                case ElectroStyle.DrumAndBass: s.Bpm = 170f + r.Int(3) * 2f; shape = DrumAndBassShape; barsPerChord = 4; break;
                case ElectroStyle.Drift: s.Bpm = 72f; shape = DriftShape; barsPerChord = 2; break;
                default: s.Bpm = 96f + r.Int(4) * 2f; shape = ElectroShape; barsPerChord = 1; break;
            }
            s.Title = TitleStart[r.Int(TitleStart.Length)] + " " + TitleEnd[r.Int(TitleEnd.Length)];
            s.Lineup = style == ElectroStyle.Drift ? new[] { "synth pad", "bells" } : new[] { "synth bass", "drum machine", "synth lead", "synth pad" };

            var p = new Piece
            {
                Score = s,
                Scale = s.Minor ? MinorScale : MajorScale,
                Low = 28 + (s.Key + 8) % 12, // E1 to D sharp 2
                Step = s.BeatSeconds / 4f,
                Arp = Arps[r.Int(Arps.Length)],
                Night = night,
            };
            p.Chords = s.Minor ? MinorChords[r.Int(MinorChords.Length)] : MajorChords[r.Int(MajorChords.Length)];
            p.Bass = style == ElectroStyle.Techno ? TechnoBass[r.Int(TechnoBass.Length)] : ElectroBass[r.Int(ElectroBass.Length)];
            p.Kicks = BreakKicks[r.Int(BreakKicks.Length)];
            bool slow = style == ElectroStyle.Drift || style == ElectroStyle.DrumAndBass;
            p.HookAt = slow ? SlowHookRhythms[r.Int(SlowHookRhythms.Length)] : HookRhythms[r.Int(HookRhythms.Length)];
            p.HookNotes = MakeHook(ref r, p.HookAt);

            int bar = 0;
            for (int k = 0; k < shape.Length; k++)
            {
                var sec = shape[k];
                for (int b = 0; b < sec.Bars; b++, bar++)
                {
                    float bright = sec.From + (sec.To - sec.From) * b / Math.Max(1, sec.Bars - 1) - (night ? 0.15f : 0f);
                    int chord = p.Chords[bar / barsPerChord % p.Chords.Length];
                    bool lastBar = b == sec.Bars - 1;
                    bool newChord = b == 0 || bar % barsPerChord == 0;
                    int chordBars = Math.Min(barsPerChord - bar % barsPerChord, sec.Bars - b);
                    WriteBar(p, ref r, sec, style, bar, b, chord, Math.Max(0.05f, bright), newChord ? chordBars : 0, lastBar && k + 1 < shape.Length);
                }
                if (sec.Has(Layer.Riser))
                {
                    int rise = Math.Min(4, sec.Bars);
                    p.Drum((bar - rise) * 16, RiserKey, 0.5f, 0f, rise * 16);
                }
            }
            // The last chord rings out.
            for (int k = 0; k < 3; k++) p.Note(MusicInstrument.SynthPad, bar * 16, 20, p.Pitch(p.Low + 24, k * 2), 0.45f, 0.4f * (k - 1), 0.25f);
            if (style != ElectroStyle.Drift) p.Note(MusicInstrument.SynthBass, bar * 16, 12, p.Low, 0.6f, 0f, 0.2f);
            s.Bars = bar;
            s.Length = (bar * 16 + 24) * p.Step + 2.5f;
            return s;
        }

        // The drum machine's keys (General MIDI's, so the numbers are familiar).
        public const int KickKey = 36, SnareKey = 38, ClapKey = 39, HatKey = 42, OpenHatKey = 46, CrashKey = 49, TomKey = 45, RiserKey = 119;

        /// <summary>What a piece is made of while it is being written.</summary>
        private sealed class Piece
        {
            public Score Score;
            public int[] Scale, Chords, Arp, Bass, Kicks, HookAt, HookNotes;
            public int Low;
            public float Step;
            public bool Night;

            /// <summary>The note a number of scale steps above a home note.</summary>
            public int Pitch(int home, int steps) => home + Scale[(steps % 7 + 7) % 7] + 12 * (int)Math.Floor(steps / 7f);

            public void Note(MusicInstrument i, float step, float steps, int pitch, float velocity, float pan, float bright) =>
                ScoreComposer.Add(Score, step * Step, steps * Step, pitch, velocity, pan, i, bright);

            public void Drum(float step, int key, float velocity, float pan = 0f, float steps = 1f) =>
                Score.Notes.Add(new ScoreNote { Start = step * Step, Length = steps * Step, Pitch = (byte)key, Velocity = Math.Min(1f, velocity), Pan = pan, Instrument = MusicInstrument.DrumMachine });
        }

        /// <summary>A tune for the hook's rhythm, as steps above the chord: chord notes on the strong beats, neighbours between, home at the end.</summary>
        private static int[] MakeHook(ref ScoreComposer.Rng r, int[] at)
        {
            var notes = new int[at.Length];
            int[] chordNotes = { 0, 2, 4, 7 };
            int now = chordNotes[r.Int(3)];
            for (int k = 0; k < at.Length; k++)
            {
                if (at[k] % 4 == 0) now = chordNotes[r.Int(chordNotes.Length)];
                else now += r.Next() < 0.5f ? 1 : -1;
                now = Math.Max(-1, Math.Min(8, now));
                if (k > 0 && now == notes[k - 1]) now += now > 4 ? -2 : 2;
                notes[k] = now;
            }
            notes[at.Length - 1] = r.Next() < 0.5f ? 0 : 4;
            return notes;
        }

        private static void WriteBar(Piece p, ref ScoreComposer.Rng r, Section sec, ElectroStyle style, int bar, int barInSection, int chord, float bright, int chordBars, bool fill)
        {
            int at = bar * 16;
            float hats = p.Night ? 0.6f : 1f;
            int root = p.Pitch(p.Low, chord);
            if (root > p.Low + 8 && root - 12 >= 28) root -= 12;

            if (sec.Has(Layer.Pad) && chordBars > 0)
            {
                int[] voices = style == ElectroStyle.Drift ? new[] { 0, 2, 4, 6, 8 } : new[] { 0, 2, 4 };
                for (int k = 0; k < voices.Length; k++)
                    p.Note(MusicInstrument.SynthPad, at, chordBars * 16, p.Pitch(p.Low + 24, chord + voices[k]), 0.5f, 0.8f * (k / (voices.Length - 1f) - 0.5f), bright);
                if (style == ElectroStyle.Drift) p.Note(MusicInstrument.SynthSub, at, chordBars * 16, root, 0.4f, 0f, 0f);
            }

            if (sec.Has(Layer.Bass))
            {
                if (style == ElectroStyle.DrumAndBass)
                {
                    // A long growl, moving every bar.
                    bool odd = barInSection % 2 == 1;
                    p.Note(MusicInstrument.SynthReese, at, odd ? 6 : 10, root, 0.8f, 0f, bright);
                    p.Note(MusicInstrument.SynthReese, at + (odd ? 8 : 12), odd ? 7 : 3, odd ? p.Pitch(p.Low, chord + 4) : root, 0.7f, 0f, bright * 0.8f);
                }
                else
                {
                    for (int k = 0; k < 16; k++)
                    {
                        int what = p.Bass[k];
                        if (what == 0) continue;
                        int pitch = what == 2 ? root + 12 : what == 3 ? p.Pitch(p.Low, chord + 4) : root;
                        p.Note(MusicInstrument.SynthBass, at + k, 0.85f, pitch, k % 4 == 0 ? 0.85f : 0.68f + 0.08f * r.Next(), 0f, bright);
                    }
                }
            }

            if (sec.Has(Layer.Arp))
            {
                if (style == ElectroStyle.Drift)
                {
                    for (int k = 0; k < 8; k++)
                        if (p.Arp[k] >= 0) p.Note(MusicInstrument.SynthBell, at + k * 2, 3f, p.Pitch(p.Low + 36, chord + p.Arp[k]), 0.3f + 0.1f * r.Next(), k % 2 == 0 ? -0.5f : 0.5f, bright);
                }
                else
                {
                    for (int k = 0; k < 16; k++)
                        if (p.Arp[k] >= 0) p.Note(MusicInstrument.SynthPluck, at + k, 0.7f, p.Pitch(p.Low + 24, chord + p.Arp[k]), (k % 4 == 0 ? 0.5f : 0.38f) + 0.05f * r.Next(), k % 2 == 0 ? -0.35f : 0.35f, bright);
                }
            }

            if (sec.Has(Layer.Lead))
            {
                int half = barInSection % 2 * 16;
                // Every fourth time round, the hook is played an octave up.
                int lift = barInSection % 8 >= 6 && style != ElectroStyle.Drift ? 12 : 0;
                for (int k = 0; k < p.HookAt.Length; k++)
                {
                    int step = p.HookAt[k];
                    if (step < half || step >= half + 16) continue;
                    int next = k + 1 < p.HookAt.Length ? p.HookAt[k + 1] : 32;
                    float len = Math.Min(style == ElectroStyle.Drift ? 12f : 6f, (next - step) * 0.92f);
                    p.Note(style == ElectroStyle.Drift ? MusicInstrument.SynthBell : MusicInstrument.SynthLead, at + step - half, len,
                        p.Pitch(p.Low + 36 + lift, chord + p.HookNotes[k]), step % 8 == 0 ? 0.62f : 0.52f, 0.1f, bright);
                }
            }

            if (barInSection == 0 && sec.Has(Layer.Kick) && bar > 0) p.Drum(at, CrashKey, 0.45f, 0.2f);
            // Before a change the kick stops for the last beats and the snare or toms run up to it.
            int kickUntil = fill && sec.Has(Layer.Snare) ? 12 : 16;
            switch (style)
            {
                case ElectroStyle.Techno:
                    for (int k = 0; k < 16; k++)
                    {
                        if (sec.Has(Layer.Kick) && k % 4 == 0 && k < kickUntil) p.Drum(at + k, KickKey, 0.95f);
                        if (sec.Has(Layer.Snare) && k % 8 == 4) p.Drum(at + k, ClapKey, 0.6f);
                        if (sec.Has(Layer.Hats) && k % 4 != 2) p.Drum(at + k, HatKey, (k % 4 == 0 ? 0.25f : 0.36f) * hats, 0.25f);
                        if (k % 4 == 2 && sec.Has(Layer.Hats)) p.Drum(at + k, sec.Has(Layer.Open) ? OpenHatKey : HatKey, 0.45f * hats, 0.2f);
                    }
                    break;
                case ElectroStyle.DrumAndBass:
                    foreach (int k in p.Kicks)
                        if (sec.Has(Layer.Kick) && k / 16 == barInSection % 2 && k % 16 < kickUntil) p.Drum(at + k % 16, KickKey, 0.95f);
                    for (int k = 0; k < 16; k++)
                    {
                        if (sec.Has(Layer.Snare) && k % 8 == 4) p.Drum(at + k, SnareKey, 0.9f);
                        if (sec.Has(Layer.Snare) && (k == 7 || k == 9 || (k == 15 && barInSection % 2 == 1))) p.Drum(at + k, SnareKey, 0.25f, -0.1f); // ghost notes
                        if (sec.Has(Layer.Hats) && (k % 2 == 0 || r.Next() < 0.3f)) p.Drum(at + k, HatKey, (k % 4 == 2 ? 0.42f : 0.3f) * hats, 0.25f);
                        if (sec.Has(Layer.Open) && k == 14 && barInSection % 2 == 1) p.Drum(at + k, OpenHatKey, 0.4f * hats, 0.2f);
                    }
                    break;
                case ElectroStyle.DarkElectro:
                    for (int k = 0; k < 16; k++)
                    {
                        if (sec.Has(Layer.Kick) && (k == 0 || k == 8 || (k == 10 && barInSection % 2 == 1)) && k < kickUntil) p.Drum(at + k, KickKey, k == 10 ? 0.75f : 1f);
                        if (sec.Has(Layer.Snare) && k % 8 == 4) { p.Drum(at + k, SnareKey, 0.95f); p.Drum(at + k, ClapKey, 0.45f); }
                        if (sec.Has(Layer.Hats) && k % 2 == 0) p.Drum(at + k, sec.Has(Layer.Open) && k == 14 ? OpenHatKey : HatKey, (k % 4 == 2 ? 0.42f : 0.28f) * hats, 0.25f);
                    }
                    break;
            }
            if (fill && sec.Has(Layer.Snare))
                for (int k = 13; k < 16; k++) p.Drum(at + k, style == ElectroStyle.DarkElectro ? TomKey : SnareKey, 0.4f + 0.15f * (k - 12), 0.3f * (14 - k));
        }
    }
}
