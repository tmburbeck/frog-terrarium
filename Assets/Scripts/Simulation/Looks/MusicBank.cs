using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// One recorded sound of an instrument, ready to play: which keys and how-hard range it covers,
    /// its recording (a slice of <see cref="MusicBank.Samples"/>), the key it was recorded at, how it
    /// loops while a key is held, and how it swells and fades (its envelope).
    /// </summary>
    public sealed class BankZone
    {
        public byte KeyLo, KeyHi = 127, VelLo, VelHi = 127;
        public int Sample;
        /// <summary>The key (MIDI number) the recording plays at its own speed.</summary>
        public int RootKey = 60;
        /// <summary>Fine tuning, in cents (a hundredth of a semitone).</summary>
        public float TuneCents;
        /// <summary>How much the pitch follows the key (1 = normally; 0 = every key the same, for drums).</summary>
        public float KeyTracking = 1f;
        public bool Loops;
        public int LoopStart, LoopEnd;
        /// <summary>Quieter by this many decibels.</summary>
        public float AttenuationDb;
        /// <summary>Left (-1) to right (+1).</summary>
        public float Pan;
        /// <summary>Envelope times in seconds; sustain is how many decibels below full it settles.</summary>
        public float Attack, Hold, Decay, SustainDb, Release;
        /// <summary>Hold and decay get shorter for higher keys by this much (timecents per key, from the sound bank).</summary>
        public float KeyToHold, KeyToDecay;
        /// <summary>Brightness: frequencies above this are softened (hertz).</summary>
        public float FilterHz = 20000f;
        /// <summary>Sounds with the same group cut each other off (an open and a closed hi-hat).</summary>
        public int CutGroup;
    }

    /// <summary>One instrument: all its zones.</summary>
    public sealed class BankPreset
    {
        public string Name;
        public readonly List<BankZone> Zones = new List<BankZone>();
    }

    /// <summary>
    /// The music's recorded instruments: a small bank cut from the free GeneralUser GS SoundFont
    /// (by S. Christian Collins; free for any use, including commercial, see docs/ASSET_LOG.md) by
    /// tools/MusicBank. Only the instruments the game uses are kept, resampled to the music's rate,
    /// so it is a few megabytes rather than thirty. Plain C#: the game loads the bytes from
    /// Resources, tests read the file.
    /// </summary>
    public sealed class MusicBank
    {
        private const string Magic = "FRGB";
        public const int Version = 1;

        /// <summary>Every recording, back to back, at <see cref="Rate"/>.</summary>
        public short[] Data = Array.Empty<short>();
        /// <summary>Where each recording starts in <see cref="Data"/>, and how long it is.</summary>
        public readonly List<int> SampleStart = new List<int>(), SampleLength = new List<int>();
        public int Rate = ScoreRenderer.SampleRate;
        public readonly Dictionary<MusicInstrument, BankPreset> Presets = new Dictionary<MusicInstrument, BankPreset>();

        /// <summary>Has a recorded version of this instrument.</summary>
        public bool Has(MusicInstrument i) => Presets.ContainsKey(i);

        /// <summary>The zones that play a key at a loudness (0-127); usually one, two for stereo recordings.</summary>
        public void ZonesFor(MusicInstrument i, int key, int vel, List<BankZone> into)
        {
            into.Clear();
            if (!Presets.TryGetValue(i, out var p)) return;
            foreach (var z in p.Zones)
                if (key >= z.KeyLo && key <= z.KeyHi && vel >= z.VelLo && vel <= z.VelHi) into.Add(z);
        }

        public byte[] Write()
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write(Encoding.ASCII.GetBytes(Magic));
            w.Write(Version);
            w.Write(Rate);
            w.Write(SampleStart.Count);
            for (int i = 0; i < SampleStart.Count; i++) { w.Write(SampleStart[i]); w.Write(SampleLength[i]); }
            w.Write(Data.Length);
            foreach (var s in Data) w.Write(s);
            w.Write(Presets.Count);
            foreach (var kv in Presets)
            {
                w.Write((int)kv.Key);
                w.Write(kv.Value.Name ?? "");
                w.Write(kv.Value.Zones.Count);
                foreach (var z in kv.Value.Zones)
                {
                    w.Write(z.KeyLo); w.Write(z.KeyHi); w.Write(z.VelLo); w.Write(z.VelHi);
                    w.Write(z.Sample); w.Write(z.RootKey); w.Write(z.TuneCents); w.Write(z.KeyTracking);
                    w.Write(z.Loops); w.Write(z.LoopStart); w.Write(z.LoopEnd);
                    w.Write(z.AttenuationDb); w.Write(z.Pan);
                    w.Write(z.Attack); w.Write(z.Hold); w.Write(z.Decay); w.Write(z.SustainDb); w.Write(z.Release);
                    w.Write(z.KeyToHold); w.Write(z.KeyToDecay); w.Write(z.FilterHz); w.Write(z.CutGroup);
                }
            }
            w.Flush();
            return ms.ToArray();
        }

        public static MusicBank Read(byte[] bytes)
        {
            using var ms = new MemoryStream(bytes);
            using var r = new BinaryReader(ms);
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != Magic) throw new InvalidDataException("not a music bank");
            int version = r.ReadInt32();
            if (version != Version) throw new InvalidDataException("music bank version " + version + " is not supported");
            var b = new MusicBank { Rate = r.ReadInt32() };
            int samples = r.ReadInt32();
            for (int i = 0; i < samples; i++) { b.SampleStart.Add(r.ReadInt32()); b.SampleLength.Add(r.ReadInt32()); }
            int n = r.ReadInt32();
            b.Data = new short[n];
            var raw = r.ReadBytes(n * 2);
            Buffer.BlockCopy(raw, 0, b.Data, 0, raw.Length);
            int presets = r.ReadInt32();
            for (int p = 0; p < presets; p++)
            {
                var key = (MusicInstrument)r.ReadInt32();
                var preset = new BankPreset { Name = r.ReadString() };
                int zones = r.ReadInt32();
                for (int k = 0; k < zones; k++)
                {
                    var z = new BankZone
                    {
                        KeyLo = r.ReadByte(), KeyHi = r.ReadByte(), VelLo = r.ReadByte(), VelHi = r.ReadByte(),
                        Sample = r.ReadInt32(), RootKey = r.ReadInt32(), TuneCents = r.ReadSingle(), KeyTracking = r.ReadSingle(),
                        Loops = r.ReadBoolean(), LoopStart = r.ReadInt32(), LoopEnd = r.ReadInt32(),
                        AttenuationDb = r.ReadSingle(), Pan = r.ReadSingle(),
                        Attack = r.ReadSingle(), Hold = r.ReadSingle(), Decay = r.ReadSingle(), SustainDb = r.ReadSingle(), Release = r.ReadSingle(),
                        KeyToHold = r.ReadSingle(), KeyToDecay = r.ReadSingle(), FilterHz = r.ReadSingle(), CutGroup = r.ReadInt32(),
                    };
                    preset.Zones.Add(z);
                }
                b.Presets[key] = preset;
            }
            return b;
        }

        // ------------------------------------------------------------------ cutting a bank from a SoundFont

        /// <summary>Which SoundFont preset (bank, program) each instrument comes from.</summary>
        public struct Pick
        {
            public MusicInstrument Instrument;
            public int Bank, Program;
            /// <summary>For drum kits: only keep these keys (null = all).</summary>
            public int[] Keys;
            public Pick(MusicInstrument i, int bank, int program, int[] keys = null) { Instrument = i; Bank = bank; Program = program; Keys = keys; }
        }

        /// <summary>
        /// Reads a SoundFont 2 file and keeps only the picked instruments, with their recordings
        /// resampled to <paramref name="rate"/>. Used by tools/MusicBank (and tests), not by the game.
        /// </summary>
        public static MusicBank FromSoundFont(byte[] sf2, IList<Pick> picks, int rate)
        {
            var sf = SoundFont.Parse(sf2);
            var bank = new MusicBank { Rate = rate };
            var sampleMap = new Dictionary<int, int>();
            var data = new List<short>();
            foreach (var pick in picks)
            {
                int pi = sf.FindPreset(pick.Bank, pick.Program);
                if (pi < 0) throw new InvalidDataException("preset " + pick.Bank + ":" + pick.Program + " not found");
                var preset = new BankPreset { Name = sf.PresetNames[pi] };
                foreach (var z in sf.ResolvePreset(pi))
                {
                    if (pick.Keys != null && Array.IndexOf(pick.Keys, -1) < 0)
                    {
                        bool any = false;
                        foreach (int k in pick.Keys) if (k >= z.KeyLo && k <= z.KeyHi) any = true;
                        if (!any) continue;
                    }
                    var sh = sf.Samples[z.Sample];
                    double ratio = (double)rate / sh.Rate;
                    if (!sampleMap.TryGetValue(z.Sample, out int idx))
                    {
                        var src = sf.SampleData(z.Sample);
                        var res = Resample(src, sh.Rate, rate);
                        idx = bank.SampleStart.Count;
                        bank.SampleStart.Add(data.Count);
                        bank.SampleLength.Add(res.Length);
                        data.AddRange(res);
                        sampleMap[z.Sample] = idx;
                    }
                    z.Sample = idx;
                    z.LoopStart = (int)Math.Round(z.LoopStart * ratio);
                    z.LoopEnd = (int)Math.Round(z.LoopEnd * ratio);
                    preset.Zones.Add(z);
                }
                bank.Presets[pick.Instrument] = preset;
            }
            bank.Data = data.ToArray();
            return bank;
        }

        /// <summary>Changes a recording's sample rate with a windowed-sinc filter (no harsh aliasing).</summary>
        public static short[] Resample(short[] src, int from, int to)
        {
            if (from == to) return (short[])src.Clone();
            double ratio = (double)from / to;
            int n = (int)Math.Floor(src.Length / ratio);
            var dst = new short[n];
            double cutoff = Math.Min(1.0, (double)to / from) * 0.95;
            const int Half = 12;
            for (int i = 0; i < n; i++)
            {
                double centre = i * ratio;
                int c = (int)Math.Floor(centre);
                double sum = 0, wsum = 0;
                for (int k = c - Half + 1; k <= c + Half; k++)
                {
                    if (k < 0 || k >= src.Length) continue;
                    double x = k - centre;
                    double sinc = Math.Abs(x) < 1e-9 ? 1.0 : Math.Sin(Math.PI * x * cutoff) / (Math.PI * x * cutoff);
                    double win = 0.5 + 0.5 * Math.Cos(Math.PI * x / Half);
                    double wgt = sinc * win;
                    sum += src[k] * wgt;
                    wsum += wgt;
                }
                double v = wsum > 1e-9 ? sum / wsum : 0;
                dst[i] = (short)Math.Max(-32768, Math.Min(32767, Math.Round(v)));
            }
            return dst;
        }
    }

    /// <summary>A minimal SoundFont 2 reader: presets, instruments, zones and sample headers.</summary>
    public sealed class SoundFont
    {
        public sealed class SampleHeader
        {
            public string Name;
            public int Start, End, LoopStart, LoopEnd, Rate, OriginalPitch, PitchCorrection, Type;
        }

        private struct Gen { public int Oper; public short Amount; }

        private short[] _smpl = Array.Empty<short>();
        private readonly List<(string name, int preset, int bank, int bag)> _phdr = new List<(string, int, int, int)>();
        private readonly List<int> _pbag = new List<int>(), _ibag = new List<int>();
        private readonly List<Gen> _pgen = new List<Gen>(), _igen = new List<Gen>();
        private readonly List<(string name, int bag)> _inst = new List<(string, int)>();
        public readonly List<SampleHeader> Samples = new List<SampleHeader>();
        public readonly List<string> PresetNames = new List<string>();

        public static SoundFont Parse(byte[] bytes)
        {
            var sf = new SoundFont();
            sf.ReadList(bytes, 12, bytes.Length);
            for (int i = 0; i < sf._phdr.Count; i++) sf.PresetNames.Add(sf._phdr[i].name);
            return sf;
        }

        private void ReadList(byte[] b, int pos, int end)
        {
            while (pos + 8 <= end)
            {
                string id = Encoding.ASCII.GetString(b, pos, 4);
                int size = BitConverter.ToInt32(b, pos + 4);
                int body = pos + 8;
                if (id == "LIST") ReadList(b, body + 4, body + size);
                else Chunk(id, b, body, size);
                pos = body + size + (size & 1);
            }
        }

        private static string Name(byte[] b, int at)
        {
            int n = 0;
            while (n < 20 && b[at + n] != 0) n++;
            return Encoding.ASCII.GetString(b, at, n).Trim();
        }

        private void Chunk(string id, byte[] b, int at, int size)
        {
            switch (id)
            {
                case "smpl":
                    _smpl = new short[size / 2];
                    Buffer.BlockCopy(b, at, _smpl, 0, _smpl.Length * 2);
                    break;
                case "phdr":
                    for (int p = at; p + 38 <= at + size; p += 38)
                        _phdr.Add((Name(b, p), BitConverter.ToUInt16(b, p + 20), BitConverter.ToUInt16(b, p + 22), BitConverter.ToUInt16(b, p + 24)));
                    break;
                case "pbag": for (int p = at; p + 4 <= at + size; p += 4) _pbag.Add(BitConverter.ToUInt16(b, p)); break;
                case "ibag": for (int p = at; p + 4 <= at + size; p += 4) _ibag.Add(BitConverter.ToUInt16(b, p)); break;
                case "pgen": for (int p = at; p + 4 <= at + size; p += 4) _pgen.Add(new Gen { Oper = BitConverter.ToUInt16(b, p), Amount = BitConverter.ToInt16(b, p + 2) }); break;
                case "igen": for (int p = at; p + 4 <= at + size; p += 4) _igen.Add(new Gen { Oper = BitConverter.ToUInt16(b, p), Amount = BitConverter.ToInt16(b, p + 2) }); break;
                case "inst": for (int p = at; p + 22 <= at + size; p += 22) _inst.Add((Name(b, p), BitConverter.ToUInt16(b, p + 20))); break;
                case "shdr":
                    for (int p = at; p + 46 <= at + size; p += 46)
                        Samples.Add(new SampleHeader
                        {
                            Name = Name(b, p),
                            Start = BitConverter.ToInt32(b, p + 20), End = BitConverter.ToInt32(b, p + 24),
                            LoopStart = BitConverter.ToInt32(b, p + 28), LoopEnd = BitConverter.ToInt32(b, p + 32),
                            Rate = BitConverter.ToInt32(b, p + 36), OriginalPitch = b[p + 40], PitchCorrection = (sbyte)b[p + 41],
                            Type = BitConverter.ToUInt16(b, p + 44),
                        });
                    break;
            }
        }

        public int FindPreset(int bank, int program)
        {
            for (int i = 0; i < _phdr.Count - 1; i++) if (_phdr[i].bank == bank && _phdr[i].preset == program) return i;
            return -1;
        }

        /// <summary>The raw recording of a sample header (its whole length).</summary>
        public short[] SampleData(int index)
        {
            var h = Samples[index];
            int len = Math.Max(0, Math.Min(_smpl.Length, h.End) - h.Start);
            var d = new short[len];
            Array.Copy(_smpl, h.Start, d, 0, len);
            return d;
        }

        private const int GInstrument = 41, GKeyRange = 43, GVelRange = 44, GSampleId = 53;

        /// <summary>Every playable zone of a preset, with preset and instrument settings combined (SoundFont 2.01 rules, simplified).</summary>
        public List<BankZone> ResolvePreset(int presetIndex)
        {
            var result = new List<BankZone>();
            int bagStart = _phdr[presetIndex].bag, bagEnd = _phdr[presetIndex + 1].bag;
            Dictionary<int, short> pGlobal = null;
            for (int bag = bagStart; bag < bagEnd; bag++)
            {
                var gens = Gens(_pgen, _pbag[bag], _pbag[bag + 1]);
                if (!gens.ContainsKey(GInstrument)) { if (bag == bagStart) pGlobal = gens; continue; }
                var pz = Merge(pGlobal, gens);
                int inst = pz[GInstrument];
                int iStart = _inst[inst].bag, iEnd = _inst[inst + 1].bag;
                Dictionary<int, short> iGlobal = null;
                for (int ib = iStart; ib < iEnd; ib++)
                {
                    var ig = Gens(_igen, _ibag[ib], _ibag[ib + 1]);
                    if (!ig.ContainsKey(GSampleId)) { if (ib == iStart) iGlobal = ig; continue; }
                    var iz = Merge(iGlobal, ig);
                    var z = Build(pz, iz);
                    if (z != null) result.Add(z);
                }
            }
            return result;
        }

        private static Dictionary<int, short> Gens(List<Gen> list, int from, int to)
        {
            var d = new Dictionary<int, short>();
            for (int g = from; g < to && g < list.Count; g++) d[list[g].Oper] = list[g].Amount;
            return d;
        }

        private static Dictionary<int, short> Merge(Dictionary<int, short> global, Dictionary<int, short> local)
        {
            var d = global != null ? new Dictionary<int, short>(global) : new Dictionary<int, short>();
            foreach (var kv in local) d[kv.Key] = kv.Value;
            return d;
        }

        private static short Get(Dictionary<int, short> d, int g, short dflt) => d.TryGetValue(g, out var v) ? v : dflt;

        private static void Range(Dictionary<int, short> d, int g, ref int lo, ref int hi)
        {
            if (!d.TryGetValue(g, out var v)) return;
            int a = v & 0xFF, b = (v >> 8) & 0xFF;
            lo = Math.Max(lo, a); hi = Math.Min(hi, b);
        }

        private static float Seconds(int timecents) => timecents <= -12000 ? 0f : (float)Math.Pow(2.0, timecents / 1200.0);

        private BankZone Build(Dictionary<int, short> p, Dictionary<int, short> i)
        {
            int keyLo = 0, keyHi = 127, velLo = 0, velHi = 127;
            Range(i, GKeyRange, ref keyLo, ref keyHi); Range(p, GKeyRange, ref keyLo, ref keyHi);
            Range(i, GVelRange, ref velLo, ref velHi); Range(p, GVelRange, ref velLo, ref velHi);
            if (keyLo > keyHi || velLo > velHi) return null;
            int sid = i[GSampleId];
            if (sid < 0 || sid >= Samples.Count) return null;
            var h = Samples[sid];
            if ((h.Type & 0x8000) != 0) return null; // ROM samples: not in the file

            // Instrument values plus preset values (the preset level adds to them).
            int Sum(int g, short dflt) => Get(i, g, dflt) + Get(p, g, 0);
            int loopStartOff = Get(i, 2, 0) + 32768 * Get(i, 45, 0);
            int loopEndOff = Get(i, 3, 0) + 32768 * Get(i, 50, 0);
            int root = Get(i, 58, -1);
            if (root < 0) root = h.OriginalPitch;
            int modes = Get(i, 54, 0);
            var z = new BankZone
            {
                KeyLo = (byte)keyLo, KeyHi = (byte)keyHi, VelLo = (byte)velLo, VelHi = (byte)velHi,
                Sample = sid,
                RootKey = root,
                TuneCents = Sum(51, 0) * 100 + Sum(52, 0) + h.PitchCorrection,
                KeyTracking = Sum(56, 100) / 100f,
                Loops = (modes & 1) != 0,
                // Loop points relative to the sample's own start.
                LoopStart = h.LoopStart + loopStartOff - h.Start,
                LoopEnd = h.LoopEnd + loopEndOff - h.Start,
                AttenuationDb = Math.Max(0, Sum(48, 0)) / 10f,
                Pan = Math.Max(-1f, Math.Min(1f, Sum(17, 0) / 500f)),
                Attack = Seconds(Sum(34, -12000)),
                Hold = Seconds(Sum(35, -12000)),
                Decay = Seconds(Sum(36, -12000)),
                SustainDb = Math.Max(0, Math.Min(1440, Sum(37, 0))) / 10f,
                Release = Seconds(Sum(38, -12000)),
                KeyToHold = Sum(39, 0),
                KeyToDecay = Sum(40, 0),
                FilterHz = (float)(8.176 * Math.Pow(2.0, Math.Max(1500, Math.Min(13500, Sum(8, 13500))) / 1200.0)),
                CutGroup = Get(i, 57, 0),
            };
            return z;
        }
    }
}
