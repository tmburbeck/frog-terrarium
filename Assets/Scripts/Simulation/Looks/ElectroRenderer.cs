using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Plays an electronic piece (<see cref="ElectroComposer"/>) into sound. Everything is made from
    /// maths, as an analogue synthesizer would: buzzing waves through filters that open and close,
    /// and a drum machine of falling tones and noise. Nothing is recorded, so nothing needs a licence.
    ///
    /// The parts go through their own little mixing desk: the lead and plucks echo from side to side,
    /// the synths sit in a room, and the kick drum pushes everything but the drums down for a moment
    /// (the "pumping" of club music). Then the whole is evened out to sit beside the calm pieces.
    /// </summary>
    public static class ElectroRenderer
    {
        /// <summary>How loud a piece is on average at most (1 = full scale). Drums and bass sound louder than a piano at the same peak.</summary>
        public const float Loudness = 0.11f;
        /// <summary>How far the kick pushes the synths down, and how long they take to come back (seconds).</summary>
        private const float PumpDepth = 0.55f, PumpSeconds = 0.11f;

        /// <summary>Whether this renderer makes the instrument's sound.</summary>
        public static bool Plays(MusicInstrument i) => i >= MusicInstrument.SynthBass && i <= MusicInstrument.DrumMachine;

        /// <summary>Renders the whole piece as interleaved stereo 16-bit samples.</summary>
        public static short[] Render(Score score, int sr = ScoreRenderer.SampleRate)
        {
            int frames = Math.Max(1, (int)(score.Length * sr));
            var low = new Bus(frames);    // bass: dry and in the middle
            var wide = new Bus(frames);   // chords: room
            var echo = new Bus(frames);   // lead, plucks and bells: echoes, then room
            var drums = new Bus(frames);
            var kicks = new List<int>();
            uint noise = score.Seed | 1u;
            foreach (var n in score.Notes)
            {
                if (n.Instrument == MusicInstrument.DrumMachine)
                {
                    if (n.Pitch == ElectroComposer.KickKey) kicks.Add((int)(n.Start * sr));
                    Drum(drums, n, sr, ref noise);
                }
                else Voice(n.Instrument == MusicInstrument.SynthPad ? wide : n.Instrument == MusicInstrument.SynthLead || n.Instrument == MusicInstrument.SynthPluck || n.Instrument == MusicInstrument.SynthBell ? echo : low, n, sr);
            }

            // Echoes three sixteenths apart, bouncing from side to side and fading.
            int delay = Math.Max(1, (int)(score.BeatSeconds * 0.75f * sr));
            for (int i = delay; i < frames; i++)
            {
                float l = echo.Left[i - delay], r = echo.Right[i - delay];
                echo.Left[i] += r * 0.36f;
                echo.Right[i] += l * 0.36f;
            }
            for (int i = 0; i < frames; i++) { wide.Left[i] += echo.Left[i]; wide.Right[i] += echo.Right[i]; }
            new ScoreRenderer.Reverb(sr, score.Style == ElectroStyle.Drift ? 0.9f : 0.8f, 0.3f).Process(wide.Left, wide.Right, score.Style == ElectroStyle.Drift ? 0.4f : 0.2f);

            // The desk: push the synths down after each kick, add it all up, and round off the peaks.
            kicks.Sort();
            int next = 0, attack = Math.Max(1, sr / 250);
            double back = Math.Exp(-1.0 / (PumpSeconds * sr)), push = 0.0, pushTo = 0.0;
            double energy = 0.0;
            float peak = 1e-6f;
            for (int i = 0; i < frames; i++)
            {
                if (next < kicks.Count && i >= kicks[next]) { pushTo = 1.0; next++; }
                if (pushTo > push) { push += 1.0 / attack; if (push >= 1.0) { push = 1.0; pushTo = 0.0; } }
                else push *= back;
                float duck = 1f - PumpDepth * (float)push;
                float l = Round((low.Left[i] + wide.Left[i]) * duck + drums.Left[i]);
                float r = Round((low.Right[i] + wide.Right[i]) * duck + drums.Right[i]);
                low.Left[i] = l; low.Right[i] = r;
                energy += l * l + r * r;
                peak = Math.Max(peak, Math.Max(Math.Abs(l), Math.Abs(r)));
            }
            double average = Math.Sqrt(energy / (2.0 * frames)) + 1e-9;
            float gain = (float)Math.Min(ScoreRenderer.Peak / peak, Loudness / average);
            var pcm = new short[frames * 2];
            int tail = Math.Min(frames, sr * 2);
            for (int i = 0; i < frames; i++)
            {
                float g = gain * 32767f * (i >= frames - tail ? (frames - 1 - i) / (float)tail : 1f);
                pcm[2 * i] = (short)(low.Left[i] * g);
                pcm[2 * i + 1] = (short)(low.Right[i] * g);
            }
            return pcm;
        }

        /// <summary>Bends loud peaks over gently instead of cutting them off, which also adds a little warmth.</summary>
        private static float Round(float x) => (float)Math.Tanh(x * 1.2);

        /// <summary>Two channels being added up.</summary>
        private sealed class Bus
        {
            public readonly float[] Left, Right;
            public Bus(int frames) { Left = new float[frames]; Right = new float[frames]; }
        }

        // ------------------------------------------------------------------ the synthesizer

        /// <summary>How a synthesizer sound is set up.</summary>
        private struct Patch
        {
            /// <summary>How many buzzing (saw) waves, and how far apart they are tuned (cents, outermost).</summary>
            public int Saws;
            public float Spread;
            /// <summary>How much plain low tone an octave below (or at the note, for the sub).</summary>
            public float Sub;
            public bool SubAtPitch;
            /// <summary>Where the filter rests at no brightness (hertz), how many octaves brightness opens it, and how far each note's start opens it.</summary>
            public float Filter, BrightOctaves, FilterKick, FilterFall;
            /// <summary>How much the filter rings at its edge (0.5 = not at all).</summary>
            public float Ring;
            public float Attack, Decay, Sustain, Release;
            public float Drive, Level;
            /// <summary>The left and right ears hear differently tuned waves.</summary>
            public bool Wide;
            /// <summary>The filter sways slowly this many octaves.</summary>
            public float Sway;
        }

        private static Patch PatchOf(MusicInstrument i)
        {
            switch (i)
            {
                case MusicInstrument.SynthBass:
                    return new Patch { Saws = 2, Spread = 9f, Sub = 0.3f, SubAtPitch = true, Filter = 190f, BrightOctaves = 3.9f, FilterKick = 2f, FilterFall = 0.09f, Ring = 2.2f, Attack = 0.003f, Decay = 0.25f, Sustain = 0.6f, Release = 0.03f, Drive = 2f, Level = 0.42f };
                case MusicInstrument.SynthReese:
                    return new Patch { Saws = 3, Spread = 28f, Sub = 0.5f, SubAtPitch = true, Filter = 230f, BrightOctaves = 3.7f, FilterKick = 0.6f, FilterFall = 0.3f, Ring = 1.4f, Attack = 0.008f, Decay = 1f, Sustain = 0.85f, Release = 0.06f, Drive = 1.8f, Level = 0.46f, Sway = 0.7f };
                case MusicInstrument.SynthLead:
                    return new Patch { Saws = 3, Spread = 14f, Sub = 0.35f, Filter = 500f, BrightOctaves = 3.2f, FilterKick = 1f, FilterFall = 0.2f, Ring = 1.2f, Attack = 0.008f, Decay = 0.3f, Sustain = 0.7f, Release = 0.12f, Drive = 1.4f, Level = 0.36f };
                case MusicInstrument.SynthPluck:
                    return new Patch { Saws = 2, Spread = 10f, Filter = 300f, BrightOctaves = 3.6f, FilterKick = 1.6f, FilterFall = 0.06f, Ring = 1.8f, Attack = 0.003f, Decay = 0.16f, Sustain = 0.05f, Release = 0.08f, Drive = 1f, Level = 0.6f };
                case MusicInstrument.SynthPad:
                    return new Patch { Saws = 3, Spread = 22f, Filter = 350f, BrightOctaves = 3f, FilterKick = 0f, FilterFall = 1f, Ring = 0.7f, Attack = 0.35f, Decay = 1f, Sustain = 1f, Release = 0.7f, Drive = 1f, Level = 0.24f, Wide = true, Sway = 0.35f };
                default: // the sub: a plain low tone
                    return new Patch { Saws = 0, Sub = 1f, SubAtPitch = true, Filter = 400f, Ring = 0.7f, FilterFall = 1f, Attack = 0.5f, Decay = 1f, Sustain = 1f, Release = 0.8f, Drive = 1.5f, Level = 0.35f };
            }
        }

        private static void Voice(Bus bus, ScoreNote n, int sr)
        {
            int start = (int)(n.Start * sr);
            if (start < 0 || start >= bus.Left.Length) return;
            double pan = Math.Max(-1f, Math.Min(1f, n.Pan)) + 1.0;
            float panL = (float)Math.Cos(pan * Math.PI / 4.0), panR = (float)Math.Sin(pan * Math.PI / 4.0);
            if (n.Instrument == MusicInstrument.SynthBell) { Bell(bus, n, start, panL, panR, sr); return; }

            var p = PatchOf(n.Instrument);
            double hz = ScoreRenderer.Hz(n.Pitch);
            int held = Math.Max(1, (int)(n.Length * sr)), release = Math.Max(1, (int)(p.Release * sr));
            int total = Math.Min(held + release, bus.Left.Length - start);
            int attack = Math.Max(1, (int)(p.Attack * sr));
            double fall = Math.Exp(-1.0 / (p.Decay * sr));
            float level = p.Level * n.Velocity;

            for (int side = 0; side < (p.Wide ? 2 : 1); side++)
            {
                double sub = 0.0, subStep = hz * (p.SubAtPitch ? 1.0 : 0.5) / sr;
                double p0 = Phase(n.Pitch, side, 0), p1 = Phase(n.Pitch, side, 1), p2 = Phase(n.Pitch, side, 2);
                float turn = side == 0 ? 1f : -0.8f; // the right ear is tuned the other way
                double d0 = SawStep(hz, -p.Spread * turn, sr), d1 = SawStep(hz, p.Spread * turn, sr), d2 = SawStep(hz, 0f, sr);
                float sawLevel = p.Saws == 0 ? 0f : 1f / (float)Math.Sqrt(p.Saws);
                var f1 = new LowPass();
                var f2 = new LowPass();
                double env = 1.0, atRelease = 1.0;
                for (int i = 0; i < total; i++)
                {
                    if ((i & 15) == 0)
                    {
                        // The filter moves in small steps, too fine to hear.
                        double t = i / (double)sr;
                        double octaves = p.BrightOctaves * n.Bright + p.FilterKick * n.Velocity * Math.Exp(-t / p.FilterFall);
                        if (p.Sway > 0f) octaves += p.Sway * Math.Sin(2.0 * Math.PI * (0.9 * (n.Start + t)) + side);
                        double cut = Math.Min(sr * 0.42, Math.Max(p.Filter, hz * 0.8) * Math.Pow(2.0, octaves));
                        f1.Set(cut, 0.6, sr);
                        f2.Set(cut, p.Ring, sr);
                    }
                    float x = 0f;
                    if (p.Saws > 0) x += Saw(ref p0, d0);
                    if (p.Saws > 1) x += Saw(ref p1, d1);
                    if (p.Saws > 2) x += Saw(ref p2, d2);
                    x = f2.Next(f1.Next(x * sawLevel * 0.6f));
                    if (p.Sub > 0f) { x += p.Sub * 0.7f * (float)Math.Sin(2.0 * Math.PI * sub); sub += subStep; if (sub >= 1.0) sub -= 1.0; }
                    if (p.Drive > 1f) x = (float)Math.Tanh(x * p.Drive);

                    if (i < held) { if (i >= attack) env = p.Sustain + (env - p.Sustain) * fall; }
                    float a = (float)env * (i < attack ? i / (float)attack : 1f);
                    if (i < held) atRelease = a;
                    else a = (float)atRelease * Ease(1f - (i - held) / (float)release);
                    float v = x * a * level;
                    if (p.Wide)
                    {
                        if (side == 0) bus.Left[start + i] += v * panL * 1.4f; else bus.Right[start + i] += v * panR * 1.4f;
                    }
                    else { bus.Left[start + i] += v * panL; bus.Right[start + i] += v * panR; }
                }
            }
        }

        private static float Ease(float x) => x <= 0f ? 0f : x * x;
        private static double Phase(int pitch, int side, int k) => (pitch * 0.377 + side * 0.23 + k * 0.41) % 1.0;
        private static double SawStep(double hz, float cents, int sr) => hz * Math.Pow(2.0, cents / 1200.0) / sr;

        /// <summary>A buzzing wave with its corner rounded off (PolyBLEP), so high notes don't whistle.</summary>
        private static float Saw(ref double phase, double step)
        {
            double v = 2.0 * phase - 1.0;
            if (phase < step) { double t = phase / step; v -= t + t - t * t - 1.0; }
            else if (phase > 1.0 - step) { double t = (phase - 1.0) / step; v -= t * t + t + t + 1.0; }
            phase += step;
            if (phase >= 1.0) phase -= 1.0;
            return (float)v;
        }

        /// <summary>A glassy bell: one tone wobbling another (FM), the wobble fading faster than the bell.</summary>
        private static void Bell(Bus bus, ScoreNote n, int start, float panL, float panR, int sr)
        {
            double w = 2.0 * Math.PI * ScoreRenderer.Hz(n.Pitch) / sr;
            const double ring = 1.6;
            int total = Math.Min(bus.Left.Length - start, (int)(ring * 4.0 * sr)), attack = sr / 100;
            for (int i = 0; i < total; i++)
            {
                double t = i / (double)sr;
                double v = Math.Sin(w * i + (0.6 + 1.2 * n.Bright) * Math.Exp(-t / 0.5) * Math.Sin(w * 2.0 * i)) * Math.Exp(-t / ring);
                float a = 0.17f * n.Velocity * (i < attack ? i / (float)attack : 1f) * Math.Min(1f, (total - i) / (float)attack);
                bus.Left[start + i] += (float)v * a * panL;
                bus.Right[start + i] += (float)v * a * panR;
            }
        }

        /// <summary>A two-pole filter that stays well behaved while it moves (a state variable filter).</summary>
        private struct LowPass
        {
            private float _a1, _a2, _a3, _s1, _s2;

            public void Set(double hz, double ring, int sr)
            {
                double g = Math.Tan(Math.PI * hz / sr), k = 1.0 / ring;
                double a1 = 1.0 / (1.0 + g * (g + k));
                _a1 = (float)a1; _a2 = (float)(g * a1); _a3 = (float)(g * g * a1);
            }

            public float Next(float x)
            {
                float v3 = x - _s2;
                float v1 = _a1 * _s1 + _a2 * v3;
                float v2 = _s2 + _a2 * _s1 + _a3 * v3;
                _s1 = 2f * v1 - _s1;
                _s2 = 2f * v2 - _s2;
                return v2;
            }
        }

        // ------------------------------------------------------------------ the drum machine

        private static float Noise(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / (float)0x800000 - 1f;
        }

        private static void Drum(Bus bus, ScoreNote n, int sr, ref uint noise)
        {
            int start = (int)(n.Start * sr);
            if (start < 0 || start >= bus.Left.Length) return;
            float seconds, level;
            switch (n.Pitch)
            {
                case ElectroComposer.KickKey: seconds = 0.36f; level = 0.72f; break;
                case ElectroComposer.SnareKey: seconds = 0.26f; level = 0.6f; break;
                case ElectroComposer.ClapKey: seconds = 0.28f; level = 0.6f; break;
                case ElectroComposer.HatKey: seconds = 0.07f; level = 0.45f; break;
                case ElectroComposer.OpenHatKey: seconds = 0.26f; level = 0.4f; break;
                case ElectroComposer.TomKey: seconds = 0.35f; level = 0.6f; break;
                case ElectroComposer.RiserKey: seconds = n.Length; level = 0.3f; break;
                default: seconds = 2f; level = 0.32f; break; // crash
            }
            int total = Math.Min(bus.Left.Length - start, (int)(seconds * sr));
            double pan = n.Pan + 1.0;
            float panL = (float)Math.Cos(pan * Math.PI / 4.0) * level * n.Velocity, panR = (float)Math.Sin(pan * Math.PI / 4.0) * level * n.Velocity;
            double phase = 0.0;
            var dull = new LowPass();
            var thin = new LowPass();
            // What is left after taking the low part away is the high part: that is how the hats are thinned.
            thin.Set(n.Pitch == ElectroComposer.SnareKey ? 900 : n.Pitch == ElectroComposer.ClapKey ? 900 : 6000, 0.7, sr);
            dull.Set(n.Pitch == ElectroComposer.ClapKey ? 5000 : 9000, 0.7, sr);
            int fade = Math.Max(1, Math.Min(total, sr / 100)), attack = Math.Max(1, sr / 2000);
            for (int i = 0; i < total; i++)
            {
                double t = i / (double)sr;
                float x;
                switch (n.Pitch)
                {
                    case ElectroComposer.KickKey:
                    {
                        // A tone that falls fast from a knock to a thump.
                        phase += (52.0 + 120.0 * Math.Exp(-t / 0.028) + 500.0 * Math.Exp(-t / 0.004)) / sr;
                        x = (float)(Math.Tanh(1.8 * Math.Sin(2.0 * Math.PI * phase)) * Math.Exp(-t / 0.16));
                        break;
                    }
                    case ElectroComposer.TomKey:
                        phase += (95.0 + 90.0 * Math.Exp(-t / 0.05)) / sr;
                        x = (float)(Math.Sin(2.0 * Math.PI * phase) * Math.Exp(-t / 0.12));
                        break;
                    case ElectroComposer.SnareKey:
                    {
                        float w = Noise(ref noise);
                        phase += (185.0 + 120.0 * Math.Exp(-t / 0.02)) / sr;
                        x = (float)((w - thin.Next(w)) * 0.75 * Math.Exp(-t / 0.09) + Math.Sin(2.0 * Math.PI * phase) * 0.8 * Math.Exp(-t / 0.06));
                        break;
                    }
                    case ElectroComposer.ClapKey:
                    {
                        // Several hands, not quite together.
                        float w = dull.Next(Noise(ref noise));
                        double hands = t < 0.03 ? Math.Exp(-(t % 0.01) / 0.004) : Math.Exp(-(t - 0.03) / 0.07);
                        x = (float)((w - thin.Next(w)) * hands);
                        break;
                    }
                    case ElectroComposer.RiserKey:
                    {
                        // Noise that opens and swells, then stops.
                        float up = (float)(t / seconds);
                        if ((i & 63) == 0) dull.Set(300.0 * Math.Pow(2.0, 5.0 * up), 2.0, sr);
                        x = dull.Next(Noise(ref noise)) * up * up;
                        break;
                    }
                    default:
                    {
                        float w = Noise(ref noise);
                        double life = n.Pitch == ElectroComposer.HatKey ? 0.018 : n.Pitch == ElectroComposer.OpenHatKey ? 0.09 : 0.6;
                        x = (float)((w - thin.Next(w)) * Math.Exp(-t / life));
                        break;
                    }
                }
                if (i < attack) x *= i / (float)attack;
                if (i > total - fade) x *= (total - i) / (float)fade;
                bus.Left[start + i] += x * panL;
                bus.Right[start + i] += x * panR;
            }
        }
    }
}
