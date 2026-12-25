using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Plays a <see cref="Score"/> into sound: stereo samples, left and right taking turns. Each
    /// note is drawn by its instrument, then the whole piece goes through a soft room echo (reverb)
    /// and is evened out so every piece is about as loud as the others.
    ///
    /// The piano here is made from maths (a sum of slowly fading overtones, like a struck string),
    /// so there is nothing to license. Rendering a two-minute piece takes about a second, so the
    /// game does it away from the main thread.
    /// </summary>
    public static class ScoreRenderer
    {
        /// <summary>Samples per second of rendered music (enough for a piano, half the memory of CD quality).</summary>
        public const int SampleRate = 32000;
        /// <summary>How loud the loudest moment of a piece is after evening out (1 = full scale).</summary>
        public const float Peak = 0.7f;

        /// <summary>
        /// Renders the whole piece as interleaved stereo 16-bit samples. With a <paramref name="bank"/>,
        /// notes play on its recorded instruments; without one (or for an instrument it lacks), on
        /// the code-made piano. <paramref name="forLooping"/> leaves out the fade at the end, for
        /// pieces that repeat seamlessly.
        /// </summary>
        public static short[] Render(Score score, int sampleRate = SampleRate, MusicBank bank = null, bool forLooping = false)
        {
            if (score.Mood == MusicMood.Awakened) return ElectroRenderer.Render(score, sampleRate);
            int frames = Math.Max(1, (int)(score.Length * sampleRate));
            var left = new float[frames];
            var right = new float[frames];
            var zones = new System.Collections.Generic.List<BankZone>();
            foreach (var n in score.Notes)
            {
                if (bank != null && bank.Has(n.Instrument) && bank.Rate == sampleRate) Sampled(left, right, n, sampleRate, bank, zones);
                else Piano(left, right, n, sampleRate);
            }
            var verb = new Reverb(sampleRate, 0.82f, 0.25f);
            verb.Process(left, right, 0.22f);

            float peak = 1e-6f;
            for (int i = 0; i < frames; i++) peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
            float gain = Math.Min(40f, Peak / peak);
            var pcm = new short[frames * 2];
            // A short fade at the very end so it never clicks (a loop instead runs straight round).
            int tail = forLooping ? 1 : Math.Min(frames, sampleRate / 4);
            for (int i = 0; i < frames; i++)
            {
                float g = gain * (i >= frames - tail ? (frames - i) / (float)tail : 1f);
                pcm[2 * i] = ToShort(left[i] * g);
                pcm[2 * i + 1] = ToShort(right[i] * g);
            }
            return pcm;
        }

        /// <summary>
        /// Renders a piece that repeats: exactly <see cref="Score.Length"/> long, with the notes that
        /// ring past the end laid over the start, so going round sounds seamless.
        /// </summary>
        public static short[] RenderLoop(Score score, int sampleRate = SampleRate, MusicBank bank = null)
        {
            float loopLength = score.Length;
            int loop = (int)(loopLength * sampleRate);
            score.Length = loopLength + 3f;
            short[] pcm;
            try { pcm = Render(score, sampleRate, bank, true); }
            finally { score.Length = loopLength; }
            var outp = new short[loop * 2];
            int frames = pcm.Length / 2;
            for (int i = 0; i < loop * 2; i++)
            {
                int v = pcm[i];
                if (loop * 2 + i < pcm.Length) v += pcm[loop * 2 + i];
                outp[i] = (short)Math.Max(-32768, Math.Min(32767, v));
            }
            return outp;
        }

        private static short ToShort(float x)
        {
            if (x > 1f) x = 1f; else if (x < -1f) x = -1f;
            return (short)(x * 32767f);
        }

        /// <summary>Note frequency in hertz for a MIDI note number.</summary>
        public static double Hz(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);

        /// <summary>
        /// A soft piano note: up to eight overtones, each a little sharp (real strings are stiff),
        /// the higher ones fading faster; louder notes are brighter; low notes ring longer. Letting
        /// go of the key damps it quickly.
        /// </summary>
        private static void Piano(float[] left, float[] right, ScoreNote n, int sr)
        {
            double f = Hz(n.Pitch);
            float v = n.Velocity;
            int start = (int)(n.Start * sr);
            if (start >= left.Length) return;
            double ring = Math.Max(1.2, Math.Min(8.0, 5.5 * Math.Sqrt(261.6 / f)));
            int held = (int)(n.Length * sr);
            int release = (int)(0.18 * sr);
            int total = Math.Min(left.Length - start, Math.Min(held + 4 * release, (int)(ring * 3.0 * sr)));
            if (total <= 0) return;

            const int MaxPartials = 8;
            int partials = 0;
            var cos = new double[MaxPartials];
            var sin = new double[MaxPartials];
            var x = new double[MaxPartials];
            var y = new double[MaxPartials];
            var amp = new double[MaxPartials];
            var fall = new double[MaxPartials];
            double bright = 0.45 + 0.4 * v;
            const double B = 0.00025;
            for (int k = 1; k <= MaxPartials; k++)
            {
                double fk = k * f * Math.Sqrt(1.0 + B * k * k);
                if (fk > sr * 0.45) break;
                double w = 2.0 * Math.PI * fk / sr;
                cos[partials] = Math.Cos(w);
                sin[partials] = Math.Sin(w);
                x[partials] = 1.0; y[partials] = 0.0;
                amp[partials] = v * Math.Pow(bright, k - 1) / Math.Pow(k, 0.9) * (k == 2 ? 0.8 : 1.0);
                double life = ring / (1.0 + 0.7 * (k - 1));
                fall[partials] = Math.Exp(-1.0 / (life * sr));
                partials++;
            }
            if (partials == 0) return;

            double panL = Math.Cos((n.Pan + 1.0) * Math.PI / 4.0), panR = Math.Sin((n.Pan + 1.0) * Math.PI / 4.0);
            int attack = (int)(0.004 * sr);
            double damp = Math.Exp(-1.0 / (0.06 * sr));
            double env = 1.0;
            const double level = 0.16;
            for (int i = 0; i < total; i++)
            {
                double s = 0.0;
                for (int k = 0; k < partials; k++)
                {
                    double nx = x[k] * cos[k] - y[k] * sin[k];
                    y[k] = x[k] * sin[k] + y[k] * cos[k];
                    x[k] = nx;
                    s += y[k] * amp[k];
                    amp[k] *= fall[k];
                }
                if (i >= held) env *= damp;
                double a = i < attack ? i / (double)attack : 1.0;
                double outv = s * env * a * level;
                left[start + i] += (float)(outv * panL);
                right[start + i] += (float)(outv * panR);
                if ((i & 1023) == 0)
                {
                    // Keep the oscillators exactly on the unit circle, and stop when the note has died away.
                    double sum = 0.0;
                    for (int k = 0; k < partials; k++)
                    {
                        double m = 1.0 / Math.Sqrt(x[k] * x[k] + y[k] * y[k]);
                        x[k] *= m; y[k] *= m;
                        sum += amp[k];
                    }
                    if (sum * env < 0.0005) break;
                }
            }
        }

        /// <summary>
        /// Evens out the recorded instruments: some are recorded much louder than others (measured
        /// against the piano, one note each at the same loudness, then most of the gap taken off).
        /// </summary>
        public static float TrimDb(MusicInstrument i)
        {
            switch (i)
            {
                case MusicInstrument.Kalimba: return -5.5f;
                case MusicInstrument.Marimba: return -2f;
                case MusicInstrument.Strings: return -3f;
                case MusicInstrument.Pizzicato: return -1.5f;
                case MusicInstrument.Harp: return -8.5f;
                case MusicInstrument.Flute: return -8f;
                case MusicInstrument.Clarinet: return -4.5f;
                case MusicInstrument.Bassoon: return -10f;
                case MusicInstrument.Cello: return -10f;
                case MusicInstrument.Glockenspiel: return 1.5f;
                case MusicInstrument.Celesta: return -9f;
                case MusicInstrument.SteelDrums: return -1.5f;
                case MusicInstrument.Pad: return -3.5f;
                case MusicInstrument.AcousticBass: return -3.5f;
                case MusicInstrument.CleanGuitar: return -3.5f;
                case MusicInstrument.OverdriveGuitar: return -7.5f;
                case MusicInstrument.FingerBass: return -7.5f;
                case MusicInstrument.Drums: return -5f;
                default: return 0f;
            }
        }

        /// <summary>
        /// A note on a recorded instrument, the way a SoundFont player does it: pick the recording
        /// for the key and loudness, play it faster or slower for the pitch, loop it while held,
        /// shape it with its envelope (swell, hold, fade to a steady level, fade out after letting
        /// go), soften it when played gently, and place it left or right.
        /// </summary>
        private static void Sampled(float[] left, float[] right, ScoreNote n, int sr, MusicBank bank, System.Collections.Generic.List<BankZone> zones)
        {
            int key = n.Pitch;
            int vel = Math.Max(1, Math.Min(127, (int)Math.Round(n.Velocity * 127f)));
            bank.ZonesFor(n.Instrument, key, vel, zones);
            int start = (int)(n.Start * sr);
            if (start >= left.Length) return;
            // Louder when played harder (the SoundFont default: about the square of how hard).
            double velGain = n.Velocity * n.Velocity;
            foreach (var z in zones)
            {
                int sStart = bank.SampleStart[z.Sample], sLen = bank.SampleLength[z.Sample];
                if (sLen < 2) continue;
                var data = bank.Data;
                double cents = (key - z.RootKey) * 100.0 * z.KeyTracking + z.TuneCents;
                double step = Math.Pow(2.0, cents / 1200.0) * bank.Rate / sr;
                double gain = velGain * Math.Pow(10.0, (TrimDb(n.Instrument) - z.AttenuationDb) / 20.0) * 0.5;
                double pan = Math.Max(-1.0, Math.Min(1.0, z.Pan + n.Pan * 0.6));
                double panL = Math.Cos((pan + 1.0) * Math.PI / 4.0), panR = Math.Sin((pan + 1.0) * Math.PI / 4.0);
                bool loops = z.Loops && z.LoopEnd > z.LoopStart + 4 && z.LoopEnd <= sLen && z.LoopStart >= 0;

                // Envelope, in decibels below full (0 = full, 100 = silent).
                double attack = Math.Max(0.001, z.Attack);
                double hold = z.Hold * Math.Pow(2.0, z.KeyToHold * (60 - key) / 1200.0);
                double decay = Math.Max(0.001, z.Decay * Math.Pow(2.0, z.KeyToDecay * (60 - key) / 1200.0));
                double sustain = z.SustainDb;
                double release = Math.Max(0.02, Math.Min(4.0, z.Release));
                int held = (int)(n.Length * sr);
                int maxLen = Math.Min(left.Length - start, held + (int)((release + 0.05) * sr));

                // Gentle notes are darker: a two-pole low-pass below the instrument's own brightness.
                double fc = z.FilterHz * Math.Pow(2.0, -2.0 * (1.0 - n.Velocity));
                bool filter = fc < sr * 0.45;
                double b0 = 1, b1 = 0, b2 = 0, a1 = 0, a2 = 0;
                if (filter)
                {
                    double w0 = 2.0 * Math.PI * fc / sr, cw = Math.Cos(w0), alpha = Math.Sin(w0) / (2.0 * 0.707);
                    double a0 = 1.0 + alpha;
                    b0 = (1.0 - cw) / 2.0 / a0; b1 = (1.0 - cw) / a0; b2 = b0; a1 = -2.0 * cw / a0; a2 = (1.0 - alpha) / a0;
                }
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;

                // The level falls a set number of decibels per sample, so it is a steady multiplication.
                double pos = 0.0, level = 1.0;
                double sustainLevel = Math.Pow(10.0, -sustain / 20.0);
                double decayFactor = Math.Pow(10.0, -100.0 / (decay * sr) / 20.0);
                double releaseFactor = Math.Pow(10.0, -100.0 / (release * sr) / 20.0);
                int attackEnd = (int)(attack * sr), holdEnd = attackEnd + (int)(hold * sr);
                for (int i = 0; i < maxLen; i++)
                {
                    int ip = (int)pos;
                    if (ip + 1 >= sLen && !loops) break;
                    double frac = pos - ip;
                    int next = ip + 1;
                    if (loops && next >= z.LoopEnd) next = z.LoopStart + (next - z.LoopEnd);
                    double smp = (data[sStart + ip] + (data[sStart + Math.Min(sLen - 1, next)] - data[sStart + ip]) * frac) * (1.0 / 32768.0);
                    if (filter)
                    {
                        double y = b0 * smp + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                        x2 = x1; x1 = smp; y2 = y1; y1 = y;
                        smp = y;
                    }

                    if (i >= held) level *= releaseFactor;
                    else if (i >= holdEnd && level > sustainLevel) level = Math.Max(sustainLevel, level * decayFactor);
                    if (level < 0.00001) break;
                    double amp = i < attackEnd ? level * i / attackEnd : level;

                    double outv = smp * amp * gain;
                    left[start + i] += (float)(outv * panL);
                    right[start + i] += (float)(outv * panR);

                    pos += step;
                    if (loops && pos >= z.LoopEnd) pos -= z.LoopEnd - z.LoopStart;
                }
            }
        }

        /// <summary>
        /// A small room echo (the classic "Freeverb" design: eight blurred echoes and four smearing
        /// filters per side, slightly different on the left and right so it sounds wide).
        /// </summary>
        public sealed class Reverb
        {
            private static readonly int[] CombTuning = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
            private static readonly int[] AllPassTuning = { 556, 441, 341, 225 };
            private const int Spread = 23;
            private readonly float[][] _combL, _combR, _apL, _apR;
            private readonly float[] _storeL, _storeR;
            private readonly int[] _ciL, _ciR, _aiL, _aiR;
            private readonly float _feedback, _damp;

            public Reverb(int sampleRate, float room, float damping)
            {
                double scale = sampleRate / 44100.0;
                _feedback = room;
                _damp = damping;
                _combL = new float[8][]; _combR = new float[8][];
                _storeL = new float[8]; _storeR = new float[8];
                _ciL = new int[8]; _ciR = new int[8];
                for (int i = 0; i < 8; i++)
                {
                    _combL[i] = new float[Math.Max(1, (int)(CombTuning[i] * scale))];
                    _combR[i] = new float[Math.Max(1, (int)((CombTuning[i] + Spread) * scale))];
                }
                _apL = new float[4][]; _apR = new float[4][];
                _aiL = new int[4]; _aiR = new int[4];
                for (int i = 0; i < 4; i++)
                {
                    _apL[i] = new float[Math.Max(1, (int)(AllPassTuning[i] * scale))];
                    _apR[i] = new float[Math.Max(1, (int)((AllPassTuning[i] + Spread) * scale))];
                }
            }

            /// <summary>Adds the echo to the sound in place; <paramref name="wet"/> is how much echo.</summary>
            public void Process(float[] left, float[] right, float wet)
            {
                for (int n = 0; n < left.Length; n++)
                {
                    float input = (left[n] + right[n]) * 0.015f;
                    float outL = 0f, outR = 0f;
                    for (int i = 0; i < 8; i++)
                    {
                        outL += Comb(_combL[i], ref _ciL[i], ref _storeL[i], input);
                        outR += Comb(_combR[i], ref _ciR[i], ref _storeR[i], input);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        outL = AllPass(_apL[i], ref _aiL[i], outL);
                        outR = AllPass(_apR[i], ref _aiR[i], outR);
                    }
                    left[n] += outL * wet * 3f;
                    right[n] += outR * wet * 3f;
                }
            }

            private float Comb(float[] buf, ref int idx, ref float store, float input)
            {
                float output = buf[idx];
                store = output * (1f - _damp) + store * _damp;
                buf[idx] = input + store * _feedback;
                if (++idx >= buf.Length) idx = 0;
                return output;
            }

            private static float AllPass(float[] buf, ref int idx, float input)
            {
                float b = buf[idx];
                float output = -input + b;
                buf[idx] = input + b * 0.5f;
                if (++idx >= buf.Length) idx = 0;
                return output;
            }
        }
    }
}
