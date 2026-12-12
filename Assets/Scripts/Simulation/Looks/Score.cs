using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>The instruments the background music can use.</summary>
    public enum MusicInstrument : byte
    {
        Piano = 0,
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
    }

    /// <summary>A piece of background music written out as notes. Made by <see cref="ScoreComposer"/>, turned into sound by <see cref="ScoreRenderer"/>.</summary>
    public sealed class Score
    {
        public uint Seed;
        public MusicMood Mood;
        public string Title;
        public float Bpm;
        /// <summary>The key's note (0 = C, 1 = C sharp ... 11 = B).</summary>
        public int Key;
        public bool Minor;
        public int Bars;
        /// <summary>Seconds from the first note until the last one has rung out.</summary>
        public float Length;
        public readonly List<ScoreNote> Notes = new List<ScoreNote>();

        public float BeatSeconds => 60f / Bpm;
    }
}
