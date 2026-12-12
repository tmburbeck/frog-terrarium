using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Writes gentle background music from a seed, like a pianist making up a quiet piece: a key, a
    /// tempo, chords, a flowing left hand and a singing tune on top. The same seed and mood always
    /// give the same piece, and every tank's seed gives its own music. No existing tunes are used.
    ///
    /// The shape: sections of 8 bars (A, A again with a twist, a contrasting B, then A to finish),
    /// each made of two 4-bar phrases where the second answers the first. The tune uses chord notes
    /// on strong beats and steps between them, rises then falls, and ends at home.
    ///
    /// Presentation only: its random numbers are its own, never World.Random.
    /// </summary>
    public static class ScoreComposer
    {
        private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] MinorScale = { 0, 2, 3, 5, 7, 8, 10 };

        // Four chords to a phrase, as steps of the scale (0 = home chord).
        private static readonly int[][] MajorProgressions =
        {
            new[] { 0, 4, 5, 3 }, new[] { 0, 5, 3, 4 }, new[] { 3, 0, 4, 5 }, new[] { 0, 3, 0, 4 },
            new[] { 5, 3, 0, 4 }, new[] { 0, 2, 3, 4 }, new[] { 0, 3, 5, 4 }, new[] { 3, 4, 2, 5 },
        };
        private static readonly int[][] MinorProgressions =
        {
            new[] { 0, 5, 2, 6 }, new[] { 0, 3, 6, 2 }, new[] { 0, 6, 5, 6 }, new[] { 5, 6, 0, 0 },
            new[] { 0, 3, 4, 0 }, new[] { 0, 5, 3, 4 },
        };

        // Left-hand patterns over one bar of eight half-beats: which chord note (0 low root, 1 fifth,
        // 2 octave, 3 the third above, 4 the fifth above), or -1 to let the last one ring.
        private static readonly int[][] FlowingHands =
        {
            new[] { 0, 1, 2, 3, 4, 3, 2, 1 }, new[] { 0, 1, 2, 1, 3, 1, 2, 1 }, new[] { 0, 2, 1, 3, 2, 4, 3, 2 },
        };
        private static readonly int[][] SparseHands =
        {
            new[] { 0, -1, 1, 2, -1, -1, 3, -1 }, new[] { 0, -1, -1, 2, 3, -1, -1, -1 }, new[] { 0, 1, 2, -1, 3, -1, -1, -1 },
            new[] { 0, -1, 2, -1, 1, -1, 3, -1 },
        };

        private static readonly string[] TitleStart = { "Morning", "Moss", "Quiet", "Lily Pad", "Dewdrop", "Reed", "Pebble", "Fern", "Little", "Slow", "Glass", "Puddle" };
        private static readonly string[] TitleEnd = { "Waltz", "Song", "Light", "Afternoon", "Garden", "Lullaby", "Walk", "Window", "Ripples", "Dream", "Hours", "Study" };

        /// <summary>Makes up a piece in the given mood from a seed.</summary>
        public static Score Compose(MusicMood mood, uint seed)
        {
            var r = new Rng(seed ^ 0xA511E9B3u);
            var s = new Score { Seed = seed, Mood = mood };

            // Key, tempo and colour by mood.
            s.Minor = mood == MusicMood.Night ? r.Next() < 0.45f : mood == MusicMood.Building ? false : r.Next() < 0.15f;
            if (mood == MusicMood.Title) s.Minor = false;
            s.Key = r.Int(12);
            switch (mood)
            {
                case MusicMood.Night: s.Bpm = 56f + r.Int(10); break;
                case MusicMood.Building: s.Bpm = 88f + r.Int(12); break;
                case MusicMood.Title: s.Bpm = 76f; break;
                default: s.Bpm = 68f + r.Int(16); break;
            }
            s.Title = mood == MusicMood.Title ? "Time for Frog" : TitleStart[r.Int(TitleStart.Length)] + " " + TitleEnd[r.Int(TitleEnd.Length)];

            var scale = s.Minor ? MinorScale : MajorScale;
            var progs = s.Minor ? MinorProgressions : MajorProgressions;
            int[] progA = progs[r.Int(progs.Length)];
            int[] progB = progs[r.Int(progs.Length)];
            for (int tries = 0; tries < 4 && SameAs(progA, progB); tries++) progB = progs[r.Int(progs.Length)];

            bool flowing = mood == MusicMood.Building || (mood != MusicMood.Night && r.Next() < 0.5f);
            var hands = flowing ? FlowingHands : SparseHands;
            int[] handA = hands[r.Int(hands.Length)];
            int[] handB = hands[r.Int(hands.Length)];
            bool sevenths = r.Next() < 0.6f; // warm "jazzy" colour on some chords

            // The bass sits between E2 and D#3; the tune two octaves up.
            int bass = 36 + s.Key;
            if (bass < 40) bass += 12;
            int tuneBase = bass + 24;
            if (tuneBase > 67) tuneBase -= 12; // keep the tune between G3 and D6

            // Form: which progression, which hand and which tune each section uses.
            var form = mood == MusicMood.Building ? "ABA" : mood == MusicMood.Title ? "AABA" : r.Next() < 0.5f ? "AABA" : "ABA";
            float restChance = mood == MusicMood.Night ? 0.3f : mood == MusicMood.Building ? 0.08f : 0.16f;
            var motifA = MakeMotif(ref r, restChance, mood == MusicMood.Building);
            var motifB = MakeMotif(ref r, restChance, mood == MusicMood.Building);

            float beat = s.BeatSeconds, bar = 4f * beat;
            float t = 0f;
            int sectionNo = 0;
            // Title theme: two bars of left hand alone to set the scene.
            if (mood == MusicMood.Title)
            {
                for (int b = 0; b < 2; b++) { LeftHand(s, ref r, scale, bass, progA[0], sevenths, handA, t, beat, 0.32f); t += bar; }
            }
            int melodyAt = 2; // scale steps above the bass octave + 2 (start near the third)
            for (int f = 0; f < form.Length; f++, sectionNo++)
            {
                bool isB = form[f] == 'B';
                int[] prog = isB ? progB : progA;
                int[] hand = isB ? handB : handA;
                var motif = isB ? motifB : motifA;
                bool last = f == form.Length - 1;
                bool repeat = f > 0 && !isB && form[f - 1] == 'A';
                for (int half = 0; half < 2; half++)
                {
                    bool cadence = half == 1;
                    for (int b = 0; b < 4; b++)
                    {
                        int chord = prog[b];
                        if (cadence && b == 3 && last) chord = 0;
                        float handVel = 0.34f + (b == 0 ? 0.04f : 0f) + (isB ? 0.03f : 0f);
                        LeftHand(s, ref r, scale, bass, chord, sevenths, hand, t + b * bar, beat, handVel);
                    }
                    // The tune: the motif over bars 1-2, its answer over bars 3-4.
                    int lift = repeat ? 1 : 0;
                    melodyAt = Tune(s, ref r, scale, tuneBase, prog, motif, t, beat, melodyAt + lift, cadence, last && cadence, isB);
                    t += 4f * bar;
                }
            }
            // A last held home chord, rolled gently, to finish.
            if (mood != MusicMood.Title)
            {
                var notes = ChordNotes(scale, bass, 0, false);
                for (int k = 0; k < notes.Length; k++)
                    Add(s, t + k * 0.06f, bar * 1.5f, notes[k] + (k == 0 ? 0 : 12), 0.36f, -0.25f + 0.15f * k);
                Add(s, t + 0.3f, bar * 1.5f, tuneBase + 12, 0.42f, 0.25f);
                t += bar * 1.5f;
            }
            s.Bars = (int)Math.Round(t / bar);
            s.Length = t + 3.5f; // room for the last notes to ring out
            return s;
        }

        private static bool SameAs(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>The notes of a chord built on a scale step, low root first (MIDI numbers).</summary>
        public static int[] ChordNotes(int[] scale, int bass, int degree, bool seventh)
        {
            int Note(int step) => bass + scale[step % 7] + 12 * (step / 7);
            int root = Note(degree);
            // Keep the left hand low but not muddy: fold roots above A3-ish down an octave.
            int shift = root - bass >= 8 ? -12 : 0;
            var n = new List<int> { root + shift, Note(degree + 4) + shift, root + 12 + shift, Note(degree + 2) + 12 + shift, Note(degree + 4) + 12 + shift };
            if (seventh) n[4] = Note(degree + 6) + 12 + shift;
            return n.ToArray();
        }

        private static void LeftHand(Score s, ref Rng r, int[] scale, int bass, int degree, bool sevenths, int[] pattern, float barStart, float beat, float vel)
        {
            bool seventh = sevenths && degree != 4 && r.Next() < 0.5f;
            var notes = ChordNotes(scale, bass, degree, seventh);
            float half = beat * 0.5f;
            for (int k = 0; k < pattern.Length; k++)
            {
                if (pattern[k] < 0) continue;
                // Held as if the sustain pedal were down, until the bar ends.
                float start = barStart + k * half + r.Signed() * 0.008f;
                float len = (pattern.Length - k) * half + half;
                float v = vel * (k == 0 ? 1.1f : 0.85f + 0.1f * r.Next());
                Add(s, start, len, notes[pattern[k]], v, -0.35f + 0.08f * pattern[k]);
            }
        }

        /// <summary>A rhythm for two bars: lengths in half-beats (negative = a rest), adding up to 16.</summary>
        private static int[] MakeMotif(ref Rng r, float restChance, bool busy)
        {
            var list = new List<int>();
            int used = 0;
            if (r.Next() < 0.4f) { list.Add(-1); used = 1; } // a little pick-up rest
            while (used < 16)
            {
                int[] choices = busy ? new[] { 1, 1, 2, 2, 3, 4 } : new[] { 2, 2, 3, 4, 4, 6 };
                int len = choices[r.Int(choices.Length)];
                if (used + len > 16) len = 16 - used;
                if (list.Count > 0 && r.Next() < restChance) { list.Add(-Math.Min(len, 2)); used += Math.Min(len, 2); continue; }
                list.Add(len);
                used += len;
            }
            // End on a held note, not a rest.
            if (list[list.Count - 1] < 0) list[list.Count - 1] = -list[list.Count - 1];
            return list.ToArray();
        }

        /// <summary>Writes four bars of tune: the motif, then its answer. Returns where the tune ended (in scale steps).</summary>
        private static int Tune(Score s, ref Rng r, int[] scale, int baseNote, int[] prog, int[] motif, float start, float beat, int at, bool cadence, bool final, bool isB)
        {
            float half = beat * 0.5f;
            for (int phrase = 0; phrase < 2; phrase++)
            {
                int pos = 0;
                float phraseStart = start + phrase * 8f * beat;
                bool answer = phrase == 1;
                // Shape: climb through the first phrase, settle in the answer.
                int drift = answer ? -1 : 1;
                for (int n = 0; n < motif.Length; n++)
                {
                    int len = motif[n];
                    if (len < 0) { pos -= len; continue; }
                    int barInPhrase = Math.Min(1, pos / 8);
                    int chord = prog[phrase * 2 + barInPhrase];
                    bool lastNote = n == motif.Length - 1;
                    bool strong = pos % 4 == 0 || len >= 4;
                    // Turn round at the edges of the tune's range.
                    int lo = isB ? 2 : 0, hi = isB ? 12 : 11;
                    if (at >= hi - 1) drift = -1; else if (at <= lo + 1) drift = 1;
                    int before = at;
                    if (lastNote && answer && (cadence || final)) at = Nearest(at, 0, 7); // home note
                    else if (strong)
                    {
                        // A chord note one or two steps on (sometimes a leap), never the same note twice running.
                        float roll = r.Next();
                        int stride = roll < 0.6f ? 1 : roll < 0.9f ? 2 : 3;
                        at = NearestChordTone(at + drift * stride, chord);
                        if (at == before) at = NearestChordTone(at + drift * 2, chord);
                    }
                    else at += r.Next() < 0.75f ? drift : -drift;
                    if (at == before && !lastNote) at += drift;
                    at = Math.Max(lo, Math.Min(hi, at));
                    int pitch = baseNote + scale[((at % 7) + 7) % 7] + 12 * (int)Math.Floor(at / 7f);
                    float noteStart = phraseStart + pos * half + r.Signed() * 0.01f;
                    float noteLen = len * half * (lastNote ? 1.6f : 1.05f);
                    float vel = 0.5f + (strong ? 0.1f : 0f) + 0.06f * r.Next();
                    Add(s, noteStart, noteLen, pitch, vel, 0.2f);
                    pos += len;
                }
            }
            return at;
        }

        private static int NearestChordTone(int at, int degree)
        {
            int best = at, bestD = 99;
            for (int d = -3; d <= 3; d++)
            {
                int step = (((at + d) % 7) + 7) % 7;
                int rel = ((step - degree) % 7 + 7) % 7;
                if (rel == 0 || rel == 2 || rel == 4)
                {
                    if (Math.Abs(d) < bestD) { bestD = Math.Abs(d); best = at + d; }
                }
            }
            return best;
        }

        private static int Nearest(int at, int step, int period)
        {
            int below = at - (((at - step) % period) + period) % period;
            return at - below <= below + period - at ? below : below + period;
        }

        private static void Add(Score s, float start, float length, int pitch, float velocity, float pan)
        {
            if (pitch < 21 || pitch > 108) return;
            s.Notes.Add(new ScoreNote
            {
                Start = Math.Max(0f, start),
                Length = length,
                Pitch = (byte)pitch,
                Velocity = Math.Max(0.05f, Math.Min(1f, velocity)),
                Instrument = MusicInstrument.Piano,
                Pan = Math.Max(-1f, Math.Min(1f, pan)),
            });
        }

        /// <summary>Small repeatable random numbers (xorshift), the music's own.</summary>
        private struct Rng
        {
            private uint _s;
            public Rng(uint seed) { _s = seed == 0 ? 2463534242u : seed; Next(); Next(); }
            public float Next()
            {
                _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
                return (_s & 0xFFFFFF) / (float)0x1000000;
            }
            public float Signed() => Next() * 2f - 1f;
            public int Int(int n) => Math.Min(n - 1, (int)(Next() * n));
        }
    }
}
