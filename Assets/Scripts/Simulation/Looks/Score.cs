using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The instruments the music can use. Each is a recorded instrument from the music bank
    /// (<see cref="MusicBank"/>); without the bank, everything falls back to the code-made piano.
    /// </summary>
    public enum MusicInstrument : byte
    {
        Piano = 0,
        Kalimba = 1,
        Marimba = 2,
        NylonGuitar = 3,
        Strings = 4,
        Pizzicato = 5,
        Harp = 6,
        Flute = 7,
        Clarinet = 8,
        Bassoon = 9,
        Cello = 10,
        Glockenspiel = 11,
        Celesta = 12,
        SteelDrums = 13,
        Pad = 14,
        AcousticBass = 15,
        CleanGuitar = 16,
        OverdriveGuitar = 17,
        FingerBass = 18,
        /// <summary>A drum kit: the note picks the drum (General MIDI drum keys: 36 kick, 38 snare, 42 hi-hat...).</summary>
        Drums = 19,
        // From here on: made in code by ElectroRenderer, for Alternative reality. Not in the bank.
        SynthBass = 20,
        /// <summary>A long growling bass (drum and bass).</summary>
        SynthReese = 21,
        SynthSub = 22,
        SynthLead = 23,
        SynthPluck = 24,
        SynthPad = 25,
        SynthBell = 26,
        /// <summary>A drum machine: the note picks the drum (see <see cref="ElectroComposer"/>).</summary>
        DrumMachine = 27,
    }

    /// <summary>What colours a piece besides its mood: the time of year, the tank's biome and its landmark theme.</summary>
    public struct MusicColour
    {
        /// <summary>The time of year, or none (no seasonal colour).</summary>
        public Season? Season;
        public Biome Biome;
        /// <summary>The landmark theme set the tank is full of, plus one (see <see cref="ThemeSets.Dominant"/>); 0 = none.</summary>
        public byte Theme;
        public MusicColour(Season? season, Biome biome, int themeSet = -1)
        {
            Season = season; Biome = biome;
            Theme = (byte)(themeSet >= 0 && themeSet < ThemeSets.Count ? themeSet + 1 : 0);
        }
    }

    /// <summary>One note of a piece: when it starts and how long it is held (seconds), which key, how hard.</summary>
    public struct ScoreNote
    {
        public float Start;
        public float Length;
        /// <summary>MIDI note number (60 = middle C).</summary>
        public byte Pitch;
        /// <summary>How hard it is played, 0 to 1.</summary>
        public float Velocity;
        public MusicInstrument Instrument;
        /// <summary>Left (-1) to right (+1).</summary>
        public float Pan;
        /// <summary>How open a synthesizer's filter is, 0 dull to 1 bright (the recorded instruments ignore it).</summary>
        public float Bright;
    }

    /// <summary>A piece of background music written out as notes. Made by <see cref="ScoreComposer"/>, turned into sound by <see cref="ScoreRenderer"/>.</summary>
    public sealed class Score
    {
        public uint Seed;
        public MusicMood Mood;
        /// <summary>The kind of electronic music, for <see cref="MusicMood.Awakened"/>.</summary>
        public ElectroStyle Style;
        public string Title;
        public float Bpm;
        /// <summary>The key's note (0 = C, 1 = C sharp ... 11 = B).</summary>
        public int Key;
        public bool Minor;
        public int Bars;
        /// <summary>Seconds from the first note until the last one has rung out.</summary>
        public float Length;
        public readonly List<ScoreNote> Notes = new List<ScoreNote>();
        /// <summary>Who plays, for people ("piano", "flute", "harp"...).</summary>
        public string[] Lineup = System.Array.Empty<string>();

        public float BeatSeconds => 60f / Bpm;
    }
}
