using System;
using System.IO;
using FrogTerrarium.Simulation;

// Usage: dotnet run --project tools/MusicBank -- path/to/GeneralUser-GS.sf2
// Writes Assets/Resources/FrogTerrarium/Music/MusicBank.bytes (run from the repository root).
public static class Program
{
    // General MIDI drum keys the music uses: kick, side stick, snare, clap, hi-hats, toms,
    // crash, ride, tambourine, bongos, congas, cabasa, shaker, claves, wood blocks, triangle.
    private static readonly int[] DrumKeys = { 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 54, 60, 61, 62, 63, 64, 69, 70, 75, 76, 77, 80, 81 };

    private static readonly MusicBank.Pick[] Picks =
    {
        new MusicBank.Pick(MusicInstrument.Piano, 0, 0),
        new MusicBank.Pick(MusicInstrument.Kalimba, 0, 108),
        new MusicBank.Pick(MusicInstrument.Marimba, 0, 12),
        new MusicBank.Pick(MusicInstrument.NylonGuitar, 0, 24),
        new MusicBank.Pick(MusicInstrument.Strings, 0, 49),
        new MusicBank.Pick(MusicInstrument.Pizzicato, 0, 45),
        new MusicBank.Pick(MusicInstrument.Harp, 0, 46),
        new MusicBank.Pick(MusicInstrument.Flute, 0, 73),
        new MusicBank.Pick(MusicInstrument.Clarinet, 0, 71),
        new MusicBank.Pick(MusicInstrument.Bassoon, 0, 70),
        new MusicBank.Pick(MusicInstrument.Cello, 0, 42),
        new MusicBank.Pick(MusicInstrument.Glockenspiel, 0, 9),
        new MusicBank.Pick(MusicInstrument.Celesta, 0, 8),
        new MusicBank.Pick(MusicInstrument.SteelDrums, 0, 114),
        new MusicBank.Pick(MusicInstrument.Pad, 0, 89),
        new MusicBank.Pick(MusicInstrument.AcousticBass, 0, 32),
        new MusicBank.Pick(MusicInstrument.CleanGuitar, 0, 27),
        new MusicBank.Pick(MusicInstrument.OverdriveGuitar, 0, 29),
        new MusicBank.Pick(MusicInstrument.FingerBass, 0, 33),
        new MusicBank.Pick(MusicInstrument.Drums, 128, 0, DrumKeys),
    };

    public static int Main(string[] args)
    {
        if (args.Length < 1 || !File.Exists(args[0]))
        {
            Console.Error.WriteLine("Give the path to GeneralUser-GS.sf2 (https://github.com/mrbumpy409/GeneralUser-GS, v2.0.3).");
            return 1;
        }
        string outPath = args.Length > 1 ? args[1] : "Assets/Resources/FrogTerrarium/Music/MusicBank.bytes";
        var bank = MusicBank.FromSoundFont(File.ReadAllBytes(args[0]), Picks, ScoreRenderer.SampleRate);
        var bytes = bank.Write();
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllBytes(outPath, bytes);
        Console.WriteLine($"{bank.Presets.Count} instruments, {bank.SampleStart.Count} recordings, {bytes.Length / 1024} KB -> {outPath}");
        foreach (var kv in bank.Presets) Console.WriteLine($"  {kv.Key}: {kv.Value.Name} ({kv.Value.Zones.Count} zones)");
        return 0;
    }
}
