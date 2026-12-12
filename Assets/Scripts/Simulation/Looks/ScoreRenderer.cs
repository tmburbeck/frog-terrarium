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

        /// <summary>Renders the whole piece as interleaved stereo 16-bit samples.</summary>
        public static short[] Render(Score score, int sampleRate = SampleRate)
        {
            int frames = Math.Max(1, (int)(score.Length * sampleRate));
            var left = new float[frames];
            var right = new float[frames];
            foreach (var n in score.Notes)
            {
                switch (n.Instrument)
                {
                    default:
                        Piano(left, right, n, sampleRate);
                        break;
                }
            }
            var verb = new Reverb(sampleRate, 0.82f, 0.25f);
            verb.Process(left, right, 0.22f);

            float peak = 1e-6f;
            for (int i = 0; i < frames; i++) peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
            float gain = Math.Min(8f, Peak / peak);
            var pcm = new short[frames * 2];
            // A short fade at the very end so it never clicks.
            int tail = Math.Min(frames, sampleRate / 4);
            for (int i = 0; i < frames; i++)
            {
                float g = gain * (i >= frames - tail ? (frames - i) / (float)tail : 1f);
                pcm[2 * i] = ToShort(left[i] * g);
                pcm[2 * i + 1] = ToShort(right[i] * g);
            }
            return pcm;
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
