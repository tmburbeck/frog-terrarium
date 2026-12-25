using System;
using System.IO;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Music plan part 2: the recorded instruments (cut from the free GeneralUser GS bank) load, are in tune, and play.</summary>
    public class MusicBankTests
    {
        private const string BankPath = "Assets/Resources/FrogTerrarium/Music/MusicBank.bytes";
        private static MusicBank _bank;

        /// <summary>The bank file in the project (found from Unity's project folder or the .NET test folder).</summary>
        public static MusicBank Bank()
        {
            if (_bank != null) return _bank;
            foreach (var startAt in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var dir = new DirectoryInfo(startAt);
                while (dir != null)
                {
                    var path = Path.Combine(dir.FullName, BankPath);
                    if (File.Exists(path)) return _bank = MusicBank.Read(File.ReadAllBytes(path));
                    dir = dir.Parent;
                }
            }
            Assert.Fail("music bank not found at " + BankPath);
            return null;
        }

        [Test]
        public void Bank_HasEveryInstrument_WithSoundZones()
        {
            var bank = Bank();
            Assert.AreEqual(ScoreRenderer.SampleRate, bank.Rate);
            foreach (MusicInstrument ins in Enum.GetValues(typeof(MusicInstrument)))
            {
                if (ElectroRenderer.Plays(ins)) continue; // made in code
                Assert.IsTrue(bank.Has(ins), ins + " is in the bank");
                var p = bank.Presets[ins];
                Assert.Greater(p.Zones.Count, 0);
                foreach (var z in p.Zones)
                {
                    Assert.That(z.Sample, Is.InRange(0, bank.SampleStart.Count - 1));
                    int len = bank.SampleLength[z.Sample];
                    Assert.Greater(len, 16, ins + " has a real recording (some are short looped waves)");
                    Assert.LessOrEqual(bank.SampleStart[z.Sample] + len, bank.Data.Length);
                    Assert.LessOrEqual(z.KeyLo, z.KeyHi);
                    if (z.Loops) Assert.That(z.LoopEnd, Is.InRange(z.LoopStart, len + 2), ins + " loops inside its recording");
                }
            }
            // Every key a tune or bass might use has a sound.
            var zones = new System.Collections.Generic.List<BankZone>();
            foreach (var ins in new[] { MusicInstrument.Piano, MusicInstrument.Strings, MusicInstrument.NylonGuitar, MusicInstrument.Harp })
                for (int key = 36; key <= 96; key++)
                {
                    bank.ZonesFor(ins, key, 80, zones);
                    Assert.Greater(zones.Count, 0, ins + " plays key " + key);
                }
        }

        [Test]
        public void Bank_WritesAndReadsBackTheSame()
        {
            var bank = Bank();
            var again = MusicBank.Read(bank.Write());
            Assert.AreEqual(bank.Data.Length, again.Data.Length);
            Assert.AreEqual(bank.SampleStart.Count, again.SampleStart.Count);
            Assert.AreEqual(bank.Presets.Count, again.Presets.Count);
            var a = bank.Presets[MusicInstrument.Piano].Zones[3];
            var b = again.Presets[MusicInstrument.Piano].Zones[3];
            Assert.AreEqual(a.RootKey, b.RootKey);
            Assert.AreEqual(a.Decay, b.Decay);
            Assert.AreEqual(bank.Data[12345], again.Data[12345]);
            Assert.Throws<InvalidDataException>(() => MusicBank.Read(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
        }

        [TestCase(MusicInstrument.Piano, 69)]
        [TestCase(MusicInstrument.Piano, 57)]
        [TestCase(MusicInstrument.Strings, 57)]
        [TestCase(MusicInstrument.AcousticBass, 45)]
        [TestCase(MusicInstrument.Kalimba, 69)]
        public void Instruments_PlayInTune(MusicInstrument ins, int key)
        {
            var s = new Score { Bpm = 60f, Length = 2f };
            s.Notes.Add(new ScoreNote { Start = 0f, Length = 1.5f, Pitch = (byte)key, Velocity = 0.8f, Instrument = ins });
            var pcm = ScoreRenderer.Render(s, ScoreRenderer.SampleRate, Bank());
            // The repeat length of the sound (autocorrelation), compared with the note's.
            int sr = ScoreRenderer.SampleRate, from = sr / 10;
            double period = sr / ScoreRenderer.Hz(key);
            int best = 0;
            double bestC = double.MinValue;
            for (int lag = (int)(period * 0.8); lag <= (int)(period * 1.25); lag++)
            {
                double c = 0;
                for (int i = 0; i < 6000; i++) c += (double)pcm[2 * (from + i)] * pcm[2 * (from + i + lag)];
                if (c > bestC) { bestC = c; best = lag; }
            }
            double semitones = 12.0 * Math.Log(period / best, 2.0);
            Assert.AreEqual(0.0, semitones, 0.3, ins + " key " + key + " is in tune");
        }

        [Test]
        public void RecordedPiano_SoundsDifferentFromTheCodeMadeOne_AndDrumsPlay()
        {
            var s = ScoreComposer.Compose(MusicMood.Day, 3);
            var made = ScoreRenderer.Render(s);
            var recorded = ScoreRenderer.Render(s, ScoreRenderer.SampleRate, Bank());
            Assert.AreEqual(made.Length, recorded.Length);
            int differ = 0;
            for (int i = 0; i < made.Length; i += 97) if (Math.Abs(made[i] - recorded[i]) > 200) differ++;
            Assert.Greater(differ, made.Length / 97 / 4);

            var d = new Score { Bpm = 120f, Length = 1.5f };
            foreach (int key in new[] { 36, 38, 42 })
                d.Notes.Add(new ScoreNote { Start = 0.1f, Length = 0.2f, Pitch = (byte)key, Velocity = 0.9f, Instrument = MusicInstrument.Drums });
            var drums = ScoreRenderer.Render(d, ScoreRenderer.SampleRate, Bank());
            int peak = 0;
            foreach (var x in drums) peak = Math.Max(peak, Math.Abs((int)x));
            Assert.Greater(peak, 10000, "kick, snare and hi-hat are heard");
        }
    }
}
