using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>The menus' own little sounds.</summary>
    public enum UiSound
    {
        /// <summary>A soft brush, like a fingertip on paper, when a button is pressed.</summary>
        Click = 0,
        /// <summary>A bright two-note chime when money comes in.</summary>
        Coin = 1,
        /// <summary>A low, gentle "bonk" when something can't be done.</summary>
        Oops = 2,
        /// <summary>A small rising pair of notes when something worked.</summary>
        Done = 3,
        /// <summary>A camera shutter: two quick clicks.</summary>
        Shutter = 4,
    }

    /// <summary>
    /// Makes the menu sounds from maths (like <see cref="SoundSynth"/>), short and quiet so they sit
    /// under the frogs rather than on top of them. Presentation only: no randomness at all.
    /// </summary>
    public static class UiSounds
    {
        public static readonly int Count = Enum.GetValues(typeof(UiSound)).Length;

        public static float[] Make(UiSound sound)
        {
            switch (sound)
            {
                case UiSound.Coin:
                    return Mix(Tone(1318.5f, 0.09f, 0f, 0.35f, 0.012f), Tone(1975.5f, 0.22f, 0.07f, 0.3f, 0.06f));
                case UiSound.Oops:
                    return Mix(Tone(220f, 0.12f, 0f, 0.4f, 0.04f, bend: -0.25f), Tone(165f, 0.16f, 0.11f, 0.4f, 0.06f, bend: -0.2f));
                case UiSound.Done:
                    return Mix(Tone(784f, 0.1f, 0f, 0.25f, 0.03f), Tone(1046.5f, 0.16f, 0.08f, 0.25f, 0.05f));
                case UiSound.Shutter:
                    return Mix(Click(0f, 0.55f), Click(0.07f, 0.4f));
                default:
                    return Tap();
            }
        }

        // A fingertip on paper: a quiet puff of low hash (from a fixed formula, not random) that swells
        // in and out. It has no note, because it plays at every press and a short falling note is a pop.
        private static float[] Tap()
        {
            int n = (int)(0.06f * SoundSynth.SampleRate);
            var s = new float[n];
            uint h = 2463534242u;
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                h ^= h << 13; h ^= h >> 17; h ^= h << 5;
                float noise = (h & 0xFFFF) / 32768f - 1f;
                lp1 += 0.3f * (noise - lp1);
                lp2 += 0.3f * (lp1 - lp2);
                float swell = (float)Math.Sin(Math.PI * Math.Sqrt((float)i / n));
                s[i] = lp2 * swell * swell;
            }
            return SoundSynth.Normalise(s, 0.16f);
        }

        // A dry mechanical click: a burst of hash (made from a fixed formula, not random) with a very fast decay.
        private static float[] Click(float start, float volume)
        {
            int n = (int)((start + 0.03f) * SoundSynth.SampleRate);
            var s = new float[n];
            uint h = 2463534242u;
            for (int i = (int)(start * SoundSynth.SampleRate); i < n; i++)
            {
                float t = (float)i / SoundSynth.SampleRate - start;
                h ^= h << 13; h ^= h >> 17; h ^= h << 5;
                float noise = (h & 0xFFFF) / 32768f - 1f;
                float env = (float)Math.Exp(-t * 220f);
                s[i] = volume * env * (0.6f * noise + 0.4f * (float)Math.Sin(2 * Math.PI * 2400f * t));
            }
            return s;
        }

        /// <summary>A soft bell-like note starting at <paramref name="start"/> seconds.</summary>
        private static float[] Tone(float freq, float length, float start, float volume, float tail, float bend = 0f)
        {
            int n = (int)((start + length + tail) * SoundSynth.SampleRate);
            var s = new float[n];
            double phase = 0;
            for (int i = (int)(start * SoundSynth.SampleRate); i < n; i++)
            {
                float t = (float)i / SoundSynth.SampleRate - start;
                float f = freq * (1f + bend * Math.Min(1f, t / length));
                phase += 2 * Math.PI * f / SoundSynth.SampleRate;
                float attack = Math.Min(1f, t / 0.004f);
                float env = attack * (float)Math.Exp(-t * 4.5f / (length + tail));
                if (t > length) env *= Math.Max(0f, 1f - (t - length) / tail);
                s[i] = volume * env * (float)(Math.Sin(phase) + 0.25 * Math.Sin(2 * phase));
            }
            return s;
        }

        private static float[] Mix(float[] a, float[] b)
        {
            var s = new float[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < s.Length; i++)
            {
                float v = (i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f);
                s[i] = v > 1f ? 1f : v < -1f ? -1f : v;
            }
            return s;
        }
    }
}
