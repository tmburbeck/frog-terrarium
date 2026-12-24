using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>The sounds the game makes, apart from frog calls (which come from each species' voice).</summary>
    public enum SoundKind : byte
    {
        Splash = 0,
        Cricket = 1,
        Gulp = 2,
        Slide = 3,
        Tunnel = 4,
        Lift = 5,
        Teleport = 6,
        Stairs = 7,
        Plop = 8,
        // Rec room games (see MatchScript).
        Tick = 9,
        Clack = 10,
        Swish = 11,
        Clank = 12,
        Button = 13,
        // Phase 8 part 9: living sound.
        Drip = 14,
        Rustle = 15,
        Room = 16,
        /// <summary>A soft, glassy chord: a frog of light (the last stage of Alternative reality).</summary>
        Glow = 17,
    }

    /// <summary>The kinds of call a frog makes (real frogs have several, each for its own moment).</summary>
    public enum CallKind : byte
    {
        /// <summary>The species' song, to say "I'm here" (only grown males).</summary>
        Song = 0,
        /// <summary>A fast rattling trill when another male of his kind answers close by.</summary>
        Trill = 1,
        /// <summary>A soft, low "chuck-chuck" now and then (any grown or half-grown frog).</summary>
        Chuckle = 2,
        /// <summary>A high, rising squeak when scared.</summary>
        Squeak = 3,
        /// <summary>A single short croak (any grown or half-grown frog).</summary>
        Croak = 4,
    }

    /// <summary>One take of a call: its samples and the notes per second it was made with.</summary>
    public struct CallTake
    {
        public float[] Samples;
        public float Rate;
        public float Length => Samples == null ? 0f : Samples.Length / (float)SoundSynth.SampleRate;
    }

    /// <summary>
    /// Makes every sound in the game from maths instead of recordings, so there are no licences to
    /// track and each species (and each hybrid) gets its own call. A sound is a list of samples from
    /// -1 to 1; the game turns it into an audio clip once at start-up.
    ///
    /// This is presentation, not simulation: its little random number generator is its own and
    /// never touches World.Random, so sounds cannot change what happens in the tank.
    /// </summary>
    public static class SoundSynth
    {
        public const int SampleRate = 22050;
        public static readonly int KindCount = Enum.GetValues(typeof(SoundKind)).Length;

        /// <summary>How many kinds of call there are.</summary>
        public static readonly int CallKindCount = Enum.GetValues(typeof(CallKind)).Length;

        /// <summary>
        /// A frog's own voice, from its id: about 7% higher or lower than others of its kind, as
        /// real frogs differ. Multiply a call's playback pitch by it.
        /// </summary>
        public static float VoiceOf(int id)
        {
            uint h = (uint)id * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return 1f + 0.07f * ((h & 0xFFFF) / 32767.5f - 1f);
        }

        /// <summary>How many slightly different takes of each call (and each grunt) the game makes, so calls don't repeat exactly.</summary>
        public const int CallTakes = 4;

        /// <summary>How long one call of this species lasts, in seconds.</summary>
        public static float CallLength(FrogSpecies sp) => CallLength(sp, Math.Max(1, sp.CallPulses));

        /// <summary>How long <paramref name="notes"/> notes of this species' call last, in seconds.</summary>
        public static float CallLength(FrogSpecies sp, int notes) => Math.Max(1, notes) / Math.Max(0.5f, sp.CallRate) + 0.05f;

        /// <summary>
        /// A species' call: <see cref="FrogSpecies.CallPulses"/> notes at <see cref="FrogSpecies.CallRate"/>
        /// a second ("wark-wark-wark"). See <see cref="Call(FrogSpecies, uint, int)"/>.
        /// </summary>
        public static float[] Call(FrogSpecies sp, uint seed = 1) => Call(sp, seed, Math.Max(1, sp.CallPulses));

        /// <summary>
        /// A frog voice, made the way a real frog makes one: the vocal cords give out a train of little
        /// clicks, and the throat and air sac ring with them at the species' pitch
        /// (<see cref="FrogSpecies.CallPitch"/>). Rough voices (low <see cref="FrogSpecies.CallPurity"/>)
        /// click slowly, so you hear each click as the rattle of a croak, and each note breaks in two
        /// ("rib-bit", "crr-awk"); pure voices click as fast as their pitch and ring longer, so they
        /// come out as a soft hooting "oop". Every click is a touch uneven in timing and strength,
        /// which is what makes it sound alive rather than like a beep.
        ///
        /// Different <paramref name="seed"/>s give slightly different takes of the same call (pitch,
        /// timing, the shape of each note). <paramref name="notes"/> = 1 gives a single short croak.
        /// </summary>
        public static float[] Call(FrogSpecies sp, uint seed, int notes) =>
            Voice(sp.CallPitch, sp.CallRate, sp.CallPurity, notes, seed, 1f, false);

        /// <summary>
        /// One take of one kind of call (see <see cref="CallKind"/>): the song, a rival trill, a soft
        /// chuckle or a scared squeak. Takes differ more than the plain <see cref="Call(FrogSpecies, uint)"/>:
        /// a song can have a note more or less and be a little quicker or slower, like a real frog's.
        /// <see cref="CallTake.Rate"/> is the notes per second it was made with (the throat keeps time with it).
        /// </summary>
        public static CallTake Call(FrogSpecies sp, CallKind kind, uint take)
        {
            var rng = new Noise(take * 40503u + (uint)kind * 977u + (uint)(sp.CallPitch * 3f));
            int pulses = Math.Max(1, sp.CallPulses);
            float rate = Math.Max(0.5f, sp.CallRate);
            int notes;
            float pitch = sp.CallPitch, purity = sp.CallPurity, noteScale = 1f;
            bool rising = false;
            switch (kind)
            {
                case CallKind.Trill:
                    // Two males close together speed up into a rattling trill, a little rougher and higher.
                    notes = 6 + (int)((rng.Next() + 1f) * 2.5f);
                    rate = Math.Max(7f, rate * 2.6f) * (1f + 0.08f * rng.Next());
                    pitch *= 1.05f;
                    purity *= 0.6f;
                    noteScale = 0.75f;
                    break;
                case CallKind.Chuckle:
                    // A soft, low "chuck-chuck" to himself.
                    notes = 2 + (rng.Next() > 0.3f ? 1 : 0);
                    rate = Math.Max(4f, rate * 1.8f);
                    pitch *= 0.85f * (1f + 0.03f * rng.Next());
                    purity *= 0.8f;
                    noteScale = 0.8f;
                    break;
                case CallKind.Squeak:
                    // Grabbed or chased: one high, rising scream.
                    notes = 1;
                    rate = 2.2f;
                    pitch *= 2f * (1f + 0.05f * rng.Next());
                    purity = 0.7f + 0.2f * purity;
                    rising = true;
                    break;
                case CallKind.Croak:
                    notes = 1;
                    pitch *= 1f + 0.04f * rng.Next();
                    break;
                default:
                    // The song: sometimes a note more or less, a touch quicker or slower each time.
                    float roll = rng.Next();
                    notes = pulses + (pulses >= 2 && roll < -0.5f ? -1 : roll > 0.55f ? 1 : 0);
                    rate *= 1f + 0.08f * rng.Next();
                    break;
            }
            return new CallTake { Samples = Voice(pitch, rate, purity, notes, take + (uint)kind * 31u, noteScale, rising), Rate = rate };
        }

        private static float[] Voice(float callPitch, float callRate, float callPurity, int notes, uint seed, float noteScale, bool rising)
        {
            notes = Math.Max(1, notes);
            float gap = 1f / Math.Max(0.5f, callRate);
            float length = notes / Math.Max(0.5f, callRate) + 0.05f;
            var s = new float[(int)(length * SampleRate)];
            var rng = new Noise(seed * 2654435761u + (uint)(callPitch * 7f));
            float purity = Clamp01(callPurity);
            float buzz = 1f - purity;
            float baseNote = Math.Min(gap * 0.72f, 0.3f) * noteScale;
            // This take's own small differences: a little higher or lower, a little quicker or slower.
            float takePitch = 1f + 0.04f * rng.Next();
            float takeTilt = 0.06f * rng.Next();
            // Rough voices rattle at 50-200 clicks a second (higher voices rattle faster).
            float rasp = Math.Max(50f, Math.Min(200f, 45f + callPitch * 0.09f)) * (1f + 0.08f * rng.Next());
            bool twoPart = buzz > 0.45f && baseNote >= 0.1f;

            var r1 = new Resonator();
            var r2 = new Resonator();
            var r0 = new Resonator();
            float breathLp = 0f;
            // Soft voices lose their top end (a hoot is round); rough voices keep more of it.
            float cut = Math.Min(6000f, callPitch * (2f + 5f * buzz));
            float smooth = 1f - (float)Math.Exp(-2 * Math.PI * cut / SampleRate);
            float lp1 = 0f, lp2 = 0f, hpIn = 0f, hpOut = 0f;
            for (int k = 0; k < notes; k++)
            {
                float noteStart = k * gap + 0.012f * rng.Next();
                float note = baseNote * (1f + 0.08f * rng.Next());
                // The last note of a series often sags a little, like a real chorus caller running out of air.
                float notePitch = callPitch * takePitch * (1f + 0.025f * rng.Next()) * (k == notes - 1 && notes > 2 ? 0.96f : 1f);
                float noteLoud = 0.85f + 0.15f * rng.Next();
                int first = Math.Max(0, (int)(noteStart * SampleRate));
                int last = Math.Min(s.Length, (int)((noteStart + note) * SampleRate) + (int)(0.06f * SampleRate));
                float nextClick = 0f;
                for (int n = first; n < last; n++)
                {
                    float local = n / (float)SampleRate - noteStart;
                    float u = local / note;
                    // Where in the note: a "rib" and a "bit" with a tiny gap between, or one smooth hoot.
                    float env, contour;
                    if (u > 1f) { env = 0f; contour = 0.9f; }
                    else if (rising)
                    {
                        env = Swell(u, 0.1f, 0.3f);
                        contour = 0.8f + 0.35f * u;
                    }
                    else if (twoPart)
                    {
                        const float split = 0.55f, hole = 0.08f;
                        if (u < split) { float v = u / split; env = Swell(v, 0.06f, 0.35f); contour = 0.94f + 0.06f * v; }
                        else if (u < split + hole) { env = 0f; contour = 1f; }
                        else { float v = (u - split - hole) / (1f - split - hole); env = 0.9f * Swell(v, 0.05f, 0.6f); contour = 1.08f - 0.14f * v + takeTilt; }
                    }
                    else
                    {
                        env = Swell(u, buzz > 0.5f ? 0.05f : 0.18f, 0.45f);
                        contour = 0.97f + 0.08f * (float)Math.Sin(Math.PI * Math.Min(1f, u * 1.3f)) - 0.06f * u + takeTilt * u;
                    }
                    float f = notePitch * contour;

                    // The clicks of the vocal cords: slow and rattly for a croak, at the pitch for a hoot.
                    float rate = rasp + (f - rasp) * purity * purity;
                    float click = 0f;
                    if (env > 0f && local >= nextClick)
                    {
                        click = env * noteLoud * (1f + 0.25f * buzz * rng.Next());
                        nextClick = local + (1f + 0.06f * rng.Next()) / rate;
                    }
                    if (env <= 0f) nextClick = local;
                    // A little breathy air through it, mostly in rough voices.
                    breathLp += 0.3f * (rng.Next() - breathLp);
                    float air = breathLp * env * noteLoud * (0.02f + 0.08f * buzz);

                    float x = click + air;
                    // Throat and sac ring at the call's pitch (narrow for a hoot, wide for a croak),
                    // with a weaker ring higher up and a low "body" thump under rough voices.
                    float bw1 = f * (0.05f + 0.35f * buzz);
                    float y = r1.Run(x, f, bw1)
                            + (0.25f + 0.35f * buzz) * r2.Run(x, f * 2.3f, f * (0.2f + 0.4f * buzz))
                            + 0.2f * buzz * r0.Run(x, Math.Max(90f, f * 0.42f), f * 0.25f);
                    lp1 += smooth * (y - lp1);
                    lp2 += smooth * (lp1 - lp2);
                    // Take away the slow drift a train of clicks leaves behind (below about 60 Hz).
                    hpOut = 0.983f * hpOut + lp2 - hpIn;
                    hpIn = lp2;
                    s[n] += hpOut;
                }
            }
            // Gently round off any hard click at the very start and end.
            int fade = Math.Min(s.Length / 2, SampleRate / 200);
            for (int n = 0; n < fade; n++) { float g = n / (float)fade; s[n] *= g; s[s.Length - 1 - n] *= g; }
            Normalise(s, 0.9f);
            return s;
        }

        /// <summary>Rises quickly at the start (over <paramref name="attack"/>), then dies away over the last <paramref name="release"/> of the note.</summary>
        private static float Swell(float u, float attack, float release)
        {
            if (u < 0f || u > 1f) return 0f;
            float up = u < attack ? (float)Math.Sin(0.5 * Math.PI * u / attack) : 1f;
            float down = u > 1f - release ? (float)Math.Pow((1f - u) / release, 1.5) : 1f;
            return up * down;
        }

        /// <summary>
        /// A ringing filter (a two-pole resonator): fed clicks, it rings at <c>freq</c> for longer the
        /// narrower its <c>width</c> (both in hertz). This is how a throat or an air sac colours a voice.
        /// </summary>
        private struct Resonator
        {
            private float _x1, _x2, _y1, _y2;
            public float Run(float x, float freq, float width)
            {
                freq = Math.Min(freq, SampleRate * 0.45f);
                double r = Math.Exp(-Math.PI * Math.Max(10f, width) / SampleRate);
                double a1 = -2 * r * Math.Cos(2 * Math.PI * freq / SampleRate);
                double a2 = r * r;
                // Same loudness at its ring whatever the width, and nothing at all at the very bottom or top.
                float y = (float)((1 - a2) * 0.5 * (x - _x2) - a1 * _y1 - a2 * _y2);
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

        /// <summary>One of the other sounds: splashes, crickets, gulps and the playground pieces.</summary>
        public static float[] Make(SoundKind kind, uint seed = 1)
        {
            var rng = new Noise(seed + (uint)kind * 7919u);
            switch (kind)
            {
                case SoundKind.Splash:
                {
                    // A burst of bubbly noise that dies away, low-passed so it sounds wet, not hissy.
                    var s = Buffer(0.45f);
                    float lp = 0f;
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float env = (float)Math.Exp(-t * 9f) * Math.Min(1f, t * 300f);
                        lp += 0.25f * (rng.Next() - lp);
                        float bubble = (float)Math.Sin(2 * Math.PI * (500 + 900 * Math.Exp(-t * 20)) * t) * (float)Math.Exp(-t * 25f);
                        s[n] = lp * env * 2f + 0.3f * bubble;
                    }
                    return Normalise(s, 0.8f);
                }
                case SoundKind.Plop:
                {
                    // Something small slipping into water: a soft wet patter with a low, rounded
                    // bubble under it (no bright "bloop", which wore thin when it played a lot).
                    var s = Buffer(0.16f);
                    var bubble = new Resonator();
                    var wet = new Resonator();
                    float start = 380f + 120f * rng.Next();
                    float soft = 0f;
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        soft += 0.2f * (rng.Next() - soft);
                        float hiss = wet.Run(soft, 1100f + 300f * rng.Next(), 900f) * (float)Math.Exp(-t * 80f);
                        float knock = n < 3 ? 1f : 0f;
                        float low = bubble.Run(knock, start * (1f + 0.6f * t / 0.16f), 60f) * (float)Math.Exp(-t * 28f);
                        s[n] = 0.5f * hiss + 10f * low;
                    }
                    return Normalise(s, 0.45f);
                }
                case SoundKind.Cricket:
                {
                    // Three quick chirps of a high, pure note (crickets rub their wings, not sing).
                    var s = Buffer(0.5f);
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float chirp = t % 0.13f;
                        if (t > 0.39f || chirp > 0.06f) continue;
                        float env = (float)Math.Sin(Math.PI * chirp / 0.06f);
                        float am = 0.5f + 0.5f * (float)Math.Sin(2 * Math.PI * 30 * t);
                        s[n] = (float)Math.Sin(2 * Math.PI * 4600 * t) * env * am;
                    }
                    return Normalise(s, 0.5f);
                }
                case SoundKind.Gulp:
                {
                    // The tongue: a quick soft wet smack as it lands, then a little gulp low in the
                    // throat. Each seed is a slightly different take, so a feeding frenzy isn't one
                    // sound over and over.
                    var s = Buffer(0.18f);
                    var smack = new Resonator();
                    var throat = new Resonator();
                    float smackAt = 1300f + 500f * rng.Next();
                    float gulpAt = 0.07f + 0.02f * rng.Next();
                    float gulpPitch = 150f + 30f * rng.Next();
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float wet = smack.Run(rng.Next(), smackAt, 1200f) * (float)Math.Exp(-t * 160f);
                        float g = t - gulpAt;
                        float kick = g >= 0f && g < 0.003f ? rng.Next() + 0.5f : 0f;
                        float low = throat.Run(kick, gulpPitch * (1f - 0.8f * Math.Max(0f, g)), 70f);
                        s[n] = wet + 12f * low * (g > 0f ? (float)Math.Exp(-g * 30f) : 1f);
                    }
                    return Normalise(s, 0.4f);
                }
                case SoundKind.Slide:
                case SoundKind.Tunnel:
                {
                    // A whoosh: noise through a filter that sweeps up then down. The tunnel is longer and breathier.
                    bool tunnel = kind == SoundKind.Tunnel;
                    var s = Buffer(tunnel ? 1.6f : 0.9f);
                    float lp = 0f, bp = 0f;
                    for (int n = 0; n < s.Length; n++)
                    {
                        float u = n / (float)s.Length;
                        float cut = 0.03f + 0.25f * (float)Math.Sin(Math.PI * u);
                        lp += cut * (rng.Next() - lp);
                        bp += cut * (lp - bp);
                        s[n] = (lp - bp) * (float)Math.Sin(Math.PI * u) * (tunnel ? 1f : 1.3f);
                    }
                    return Normalise(s, tunnel ? 0.5f : 0.6f);
                }
                case SoundKind.Lift:
                {
                    // A soft motor hum with a little "ding" at the start.
                    var s = Buffer(1.2f);
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float hum = (float)(Math.Sin(2 * Math.PI * 110 * t) + 0.5 * Math.Sin(2 * Math.PI * 220 * t) + 0.2 * Math.Sin(2 * Math.PI * 330 * t));
                        float env = Envelope(t / 1.2f, 0.1f, 0.2f);
                        float ding = (float)Math.Sin(2 * Math.PI * 1320 * t) * (float)Math.Exp(-t * 8f);
                        s[n] = 0.3f * hum * env + 0.5f * ding;
                    }
                    return Normalise(s, 0.45f);
                }
                case SoundKind.Teleport:
                {
                    // A sparkly sweep up, then a pop.
                    var s = Buffer(0.6f);
                    double ph = 0;
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        ph += 2 * Math.PI * (300 + 3000 * t * t / 0.36) / SampleRate;
                        float env = t < 0.5f ? t / 0.5f : (float)Math.Exp(-(t - 0.5f) * 60f);
                        float sparkle = 0.6f + 0.4f * (float)Math.Sin(2 * Math.PI * 25 * t);
                        s[n] = (float)Math.Sin(ph) * env * sparkle + (t > 0.5f ? 0.5f * rng.Next() * env : 0f);
                    }
                    return Normalise(s, 0.55f);
                }
                case SoundKind.Stairs:
                {
                    // Little wet footsteps: soft taps, six of them.
                    var s = Buffer(1.1f);
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float step = t % 0.18f;
                        s[n] = (float)Math.Sin(2 * Math.PI * 260 * step) * (float)Math.Exp(-step * 60f) + 0.15f * rng.Next() * (float)Math.Exp(-step * 120f);
                    }
                    return Normalise(s, 0.4f);
                }
                case SoundKind.Tick:
                {
                    // A ping pong ball: a short hollow knock.
                    var s = Buffer(0.06f);
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        s[n] = ((float)Math.Sin(2 * Math.PI * 2900 * t) * 0.7f + (float)Math.Sin(2 * Math.PI * 1150 * t)) * (float)Math.Exp(-t * 90f)
                            + 0.3f * rng.Next() * (float)Math.Exp(-t * 400f);
                    }
                    return Normalise(s, 0.6f);
                }
                case SoundKind.Clack:
                {
                    // Hard plastic on plastic: a click with a low knock under it.
                    var s = Buffer(0.08f);
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        s[n] = rng.Next() * (float)Math.Exp(-t * 250f) + 0.8f * (float)Math.Sin(2 * Math.PI * 620 * t) * (float)Math.Exp(-t * 60f);
                    }
                    return Normalise(s, 0.6f);
                }
                case SoundKind.Swish:
                {
                    // Nothing but net: a soft rush of air, then a little bell for the score.
                    var s = Buffer(0.7f);
                    float lp = 0f;
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        lp += 0.35f * (rng.Next() - lp);
                        float air = (rng.Next() - lp) * (float)Math.Exp(-t * 14f) * Math.Min(1f, t * 80f);
                        float bell = t > 0.15f ? (float)(Math.Sin(2 * Math.PI * 1568 * t) + 0.5 * Math.Sin(2 * Math.PI * 2093 * t)) * (float)Math.Exp(-(t - 0.15f) * 6f) : 0f;
                        s[n] = 0.8f * air + 0.35f * bell;
                    }
                    return Normalise(s, 0.55f);
                }
                case SoundKind.Clank:
                {
                    // A metal rim (or a goal slot): a ringing clang that dies away.
                    var s = Buffer(0.5f);
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float ring = (float)(Math.Sin(2 * Math.PI * 520 * t) + 0.6 * Math.Sin(2 * Math.PI * 1370 * t) + 0.4 * Math.Sin(2 * Math.PI * 2210 * t));
                        s[n] = ring * (float)Math.Exp(-t * 9f) + 0.5f * rng.Next() * (float)Math.Exp(-t * 200f);
                    }
                    return Normalise(s, 0.5f);
                }
                case SoundKind.Button:
                {
                    // A chunky arcade button, then the ball rumbling up the lane.
                    var s = Buffer(1.1f);
                    float lp = 0f;
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float click = t < 0.03f ? rng.Next() * (1f - t / 0.03f) : 0f;
                        lp += 0.02f * (rng.Next() - lp);
                        float roll = t > 0.05f ? lp * 6f * (float)Math.Sin(Math.PI * (t - 0.05f) / 1.05f) * (0.8f + 0.2f * (float)Math.Sin(2 * Math.PI * 22 * t)) : 0f;
                        s[n] = click + roll;
                    }
                    return Normalise(s, 0.5f);
                }
                case SoundKind.Drip:
                {
                    // One drop landing: a tiny tick, then a small bubble whose note rises quickly
                    // (a real drop's "plink" is a bubble snapping shut under the surface).
                    var s = Buffer(0.12f);
                    float start = 900f + 700f * Unit(ref rng);
                    double phase = 0;
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        float tick = n < 40 ? rng.Next() * (1f - n / 40f) * 0.4f : 0f;
                        phase += 2 * Math.PI * start * (1f + 2.5f * t / 0.12f) / SampleRate;
                        float ring = (float)Math.Sin(phase) * (float)Math.Exp(-t * 45f) * Math.Min(1f, t * 2000f);
                        s[n] = tick + ring;
                    }
                    return Normalise(s, 0.4f);
                }
                case SoundKind.Glow:
                {
                    // Three pure notes a fifth and an octave apart that swell in, shimmer against each other and fade.
                    float[] scale = { 1f, 1.125f, 1.25f, 1.5f, 1.6875f };
                    var s = Buffer(1.6f);
                    float low = 392f * scale[(int)(Unit(ref rng) * 4.99f)];
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        double w = 2 * Math.PI * low * t;
                        float shimmer = 1f + 0.25f * (float)Math.Sin(2 * Math.PI * 5.5 * t);
                        float swell = Math.Min(1f, t / 0.18f) * (float)Math.Exp(-t * 2.4f) * Math.Min(1f, (1.6f - t) / 0.2f);
                        s[n] = ((float)Math.Sin(w) + 0.5f * (float)Math.Sin(w * 1.5) + 0.35f * shimmer * (float)Math.Sin(w * 2.003)) * swell;
                    }
                    return Normalise(s, 0.4f);
                }
                case SoundKind.Rustle:
                {
                    // Leaves pushed aside: a few soft, crackly bursts of bright noise.
                    var s = Buffer(0.35f);
                    var leaf = new Resonator();
                    float hp = 0f, last = 0f;
                    int bursts = 3 + (int)(Unit(ref rng) * 2.99f);
                    for (int b = 0; b < bursts; b++)
                    {
                        int at = (int)((0.02f + 0.25f * Unit(ref rng)) * SampleRate);
                        int len = (int)((0.03f + 0.05f * Unit(ref rng)) * SampleRate);
                        float loud = 0.5f + 0.5f * Unit(ref rng);
                        for (int n = at; n < Math.Min(s.Length, at + len); n++)
                        {
                            float u = (n - at) / (float)len;
                            float x = rng.Next();
                            hp = x - last; // keep the hiss, lose the rumble
                            last = x;
                            float crackle = rng.Next() > 0.86f ? 2f : 1f;
                            s[n] += (0.6f * hp + 0.4f * leaf.Run(x, 3200f, 2500f)) * loud * crackle * (float)Math.Sin(Math.PI * u);
                        }
                    }
                    return Normalise(s, 0.4f);
                }
                case SoundKind.Room:
                {
                    // The room outside, heard through the glass: a slow, muffled murmur rising and
                    // falling, like someone talking in the next room, with a soft knock (a door, a
                    // cup put down). All low notes: glass lets through little of the top.
                    var s = Buffer(2.4f);
                    float lp1 = 0f, lp2 = 0f;
                    var chest = new Resonator();
                    float rate = 3f + 2f * Unit(ref rng), knockAt = 0.4f + 1.5f * Unit(ref rng);
                    for (int n = 0; n < s.Length; n++)
                    {
                        float t = n / (float)SampleRate;
                        lp1 += 0.03f * (rng.Next() - lp1);
                        lp2 += 0.03f * (lp1 - lp2);
                        float words = 0.5f + 0.5f * (float)Math.Sin(2 * Math.PI * rate * t + 2f * Math.Sin(2 * Math.PI * 0.7 * t));
                        float voice = chest.Run(lp2, 220f + 60f * (float)Math.Sin(2 * Math.PI * 0.5 * t), 180f) * words * words;
                        float knock = t > knockAt && t < knockAt + 0.15f ? (float)Math.Sin(2 * Math.PI * 95 * t) * (float)Math.Exp(-(t - knockAt) * 30f) : 0f;
                        s[n] = (voice * 6f + lp2 * 2f) * Swell(t / 2.4f, 0.2f, 0.3f) + 0.6f * knock;
                    }
                    return Normalise(s, 0.35f);
                }
            }
            return Buffer(0.1f);
        }

        /// <summary>The sound for a rec room game event.</summary>
        public static SoundKind? For(GameSound sound)
        {
            switch (sound)
            {
                case GameSound.Tick: return SoundKind.Tick;
                case GameSound.Clack: return SoundKind.Clack;
                case GameSound.Plop: return SoundKind.Plop;
                case GameSound.Swish: return SoundKind.Swish;
                case GameSound.Clank: return SoundKind.Clank;
                case GameSound.Click: return SoundKind.Button;
                default: return null;
            }
        }

        /// <summary>
        /// The pitch of the loudest steady tone in a sound, found by counting how often the wave crosses
        /// zero. Rough, but enough for tests to tell a deep croak from a high chirp.
        /// </summary>
        public static float RoughPitch(float[] s)
        {
            int crossings = 0, active = 0;
            for (int n = 1; n < s.Length; n++)
            {
                if (Math.Abs(s[n]) < 0.02f && Math.Abs(s[n - 1]) < 0.02f) continue;
                active++;
                if ((s[n - 1] < 0f) != (s[n] < 0f)) crossings++;
            }
            return active == 0 ? 0f : crossings * 0.5f * SampleRate / active;
        }

        /// <summary>A dice roll from 0 to 1 (the noise itself runs from -1 to 1).</summary>
        private static float Unit(ref Noise rng) => 0.5f + 0.5f * rng.Next();

        internal static float[] Buffer(float seconds) => new float[(int)(seconds * SampleRate)];

        /// <summary>Rises over the first part, holds, and falls away over the last part (u from 0 to 1).</summary>
        private static float Envelope(float u, float attack, float release)
        {
            if (u < attack) return u / attack;
            if (u > 1f - release) return Math.Max(0f, (1f - u) / release);
            return 1f;
        }

        internal static float[] Normalise(float[] s, float peak)
        {
            float max = 0f;
            foreach (float v in s) max = Math.Max(max, Math.Abs(v));
            if (max > 1e-6f)
                for (int n = 0; n < s.Length; n++) s[n] *= peak / max;
            return s;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>A tiny repeatable noise maker (xorshift), so a sound is the same every time the game starts.</summary>
        private struct Noise
        {
            private uint _state;
            public Noise(uint seed) { _state = seed == 0 ? 2463534242u : seed; }
            public float Next()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return (_state & 0xFFFFFF) / (float)0x800000 - 1f;
            }
        }
    }
}
