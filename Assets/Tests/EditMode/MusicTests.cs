using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Background music: when it plays (the director), what it writes (the composer) and how it sounds (the renderer).</summary>
    public class MusicTests
    {
        private static void Run(MusicDirector d, float seconds, MusicCues c, float step = 0.5f)
        {
            for (float t = 0f; t < seconds; t += step) d.Update(step, c);
        }

        [Test]
        public void Director_WaitsAWhile_PlaysAPiece_ThenRestsForLessThanAMinute()
        {
            var d = new MusicDirector(42);
            var day = new MusicCues();
            Run(d, MusicDirector.FirstWait - 1f, day);
            Assert.IsFalse(d.Playing, "a short quiet start");
            Run(d, 2f, day);
            Assert.IsTrue(d.Playing);
            Assert.AreEqual(1, d.PieceNumber);
            Assert.AreEqual(MusicMood.Day, d.Mood);
            Assert.IsFalse(d.Loop);
            Assert.AreEqual(1f, d.Level);

            d.PieceEnded();
            Assert.IsFalse(d.Playing);
            Assert.GreaterOrEqual(d.RestLeft, MusicDirector.MinGap);
            Assert.LessOrEqual(d.RestLeft, MusicDirector.MaxGap);
            Run(d, MusicDirector.MinGap - 1f, day);
            Assert.IsFalse(d.Playing, "some quiet between pieces");
            Assert.Less(MusicDirector.MaxGap, 60f, "but never so long that the music seems to have stopped");
            Run(d, MusicDirector.MaxGap, day);
            Assert.IsTrue(d.Playing);
            Assert.AreEqual(2, d.PieceNumber);
        }

        [Test]
        public void Director_EveryPieceIsNew_AndEachTankHasItsOwn()
        {
            var a = new MusicDirector(1);
            var b = new MusicDirector(2);
            var seeds = new System.Collections.Generic.HashSet<uint>();
            for (int k = 0; k < 6; k++)
            {
                Run(a, MusicDirector.MaxGap + 1f, new MusicCues(), 2f);
                Run(b, MusicDirector.MaxGap + 1f, new MusicCues(), 2f);
                Assert.IsTrue(a.Playing && b.Playing);
                Assert.IsTrue(seeds.Add(a.PieceSeed), "a new piece each time");
                Assert.AreNotEqual(a.PieceSeed, b.PieceSeed, "another tank plays other music");
                a.PieceEnded();
                b.PieceEnded();
            }
        }

        [Test]
        public void Director_MoodFollowsNightAndBuilding()
        {
            Assert.AreEqual(MusicMood.Day, MusicDirector.MoodFor(new MusicCues { Night = 0.2f }));
            Assert.AreEqual(MusicMood.Night, MusicDirector.MoodFor(new MusicCues { Night = 0.9f }));
            Assert.AreEqual(MusicMood.Building, MusicDirector.MoodFor(new MusicCues { Night = 0.9f, Building = true }));
            Assert.AreEqual(MusicMood.Title, MusicDirector.MoodFor(new MusicCues { Title = true, Building = true }));

            var d = new MusicDirector(7);
            Run(d, MusicDirector.FirstWait + 1f, new MusicCues { Night = 1f });
            Assert.AreEqual(MusicMood.Night, d.Mood);
        }

        [Test]
        public void Director_BuildingShortensTheQuiet()
        {
            var d = new MusicDirector(3);
            Run(d, MusicDirector.FirstWait + 1f, new MusicCues());
            d.PieceEnded();
            Assert.Greater(d.RestLeft, MusicDirector.BuildingGap);
            Run(d, MusicDirector.BuildingGap + 1f, new MusicCues { Building = true });
            Assert.IsTrue(d.Playing);
            Assert.AreEqual(MusicMood.Building, d.Mood);
        }

        [Test]
        public void Director_TitlePlaysAtOnceOnRepeat_ThenFadesWhenThePlayerStarts()
        {
            var d = new MusicDirector(5);
            d.Update(0.1f, new MusicCues { Title = true });
            Assert.IsTrue(d.Playing);
            Assert.AreEqual(MusicMood.Title, d.Mood);
            Assert.IsTrue(d.Loop);
            Assert.AreEqual(MusicDirector.TitleSeed, d.PieceSeed, "the theme is the same in every game");
            d.PieceEnded();
            Assert.IsTrue(d.Playing, "the theme repeats");

            d.Update(0.1f, new MusicCues());
            Assert.AreEqual(0f, d.Level, "fades out when play starts");
            Run(d, MusicDirector.FadeSeconds + 0.5f, new MusicCues(), 0.25f);
            Assert.IsFalse(d.Playing);
            Assert.AreEqual(MusicDirector.FirstWait, d.RestLeft, 1f, "a short wait, then the tank's music");
        }

        [Test]
        public void Director_StepsAsideForTheBand_AndQuietensWhenPaused()
        {
            var d = new MusicDirector(9);
            Run(d, MusicDirector.FirstWait + 1f, new MusicCues());
            Assert.IsTrue(d.Playing);
            d.Update(0.1f, new MusicCues { Paused = true });
            Assert.AreEqual(MusicDirector.PausedLevel, d.Level);

            d.Update(0.1f, new MusicCues { BandPlaying = true });
            Assert.AreEqual(0f, d.Level, "fades out for the band");
            Run(d, MusicDirector.MaxGap * 2f, new MusicCues { BandPlaying = true }, 2f);
            Assert.IsFalse(d.Playing, "and waits while the band plays");
            Run(d, MusicDirector.FirstWait + 1f, new MusicCues());
            Assert.IsTrue(d.Playing, "and is back soon after the gig");
        }

        [Test]
        public void Director_AnAwakenedTankGoesElectronicAtOnce_AndChangesWithTheStages()
        {
            var d = new MusicDirector(11);
            Run(d, MusicDirector.FirstWait + 1f, new MusicCues());
            Assert.AreEqual(MusicMood.Day, d.Mood);

            void Changes(MusicCues c, string why)
            {
                int before = d.PieceNumber;
                Run(d, MusicDirector.FadeSeconds + MusicDirector.AwakeWait + 1f, c, 0.25f);
                Assert.AreEqual(before + 1, d.PieceNumber, why);
                Assert.IsTrue(d.Playing);
                Assert.AreEqual(MusicMood.Awakened, d.Mood);
            }
            Changes(new MusicCues { Awake = true, Stage = 0, Night = 1f }, "the calm piece makes way");
            Assert.AreEqual(ElectroStyle.DarkElectro, d.Style);
            int piece = d.PieceNumber;
            Run(d, 10f, new MusicCues { Awake = true, Stage = 1, Building = true });
            Assert.AreEqual(piece, d.PieceNumber, "the first leap and the build menu don't cut a piece short");

            Changes(new MusicCues { Awake = true, Stage = 2 }, "culture brings new music");
            var styles = new System.Collections.Generic.HashSet<ElectroStyle> { d.Style };
            for (int k = 0; k < 2; k++)
            {
                d.PieceEnded();
                Run(d, MusicDirector.MaxGap + 1f, new MusicCues { Awake = true, Stage = 3 });
                styles.Add(d.Style);
            }
            Assert.AreEqual(3, styles.Count, "techno, drum and bass and dark electro take turns");

            Changes(new MusicCues { Awake = true, Stage = 5 }, "so do the technology ages");
            Changes(new MusicCues { Awake = true, Stage = 7 }, "and letting go");
            Assert.AreEqual(ElectroStyle.Drift, d.Style);

            Run(d, MusicDirector.FadeSeconds + MusicDirector.FirstWait + 1f, new MusicCues(), 0.25f);
            Assert.AreEqual(MusicMood.Day, d.Mood, "beginning again brings the calm music back");
        }

        [Test]
        public void ElectronicPieces_AreRepeatable_InKey_AndSoundRight()
        {
            foreach (ElectroStyle style in Enum.GetValues(typeof(ElectroStyle)))
            {
                for (uint seed = 1; seed < 25; seed++)
                {
                    var s = ScoreCheck(style, seed);
                    bool drums = s.Notes.Exists(n => n.Instrument == MusicInstrument.DrumMachine);
                    Assert.AreEqual(style != ElectroStyle.Drift, drums, style + " drums");
                }
                var piece = ElectroComposer.Compose(style, 3);
                var pcm = ScoreRenderer.Render(piece);
                Assert.AreEqual((int)(piece.Length * ScoreRenderer.SampleRate) * 2, pcm.Length);
                int peak = 0;
                double sum = 0;
                foreach (short v in pcm) { peak = Math.Max(peak, Math.Abs((int)v)); sum += (double)v * v; }
                Assert.LessOrEqual(peak, (int)(32767 * ScoreRenderer.Peak) + 2, style + " never clips");
                double rms = Math.Sqrt(sum / pcm.Length) / 32768.0;
                Assert.That(rms, Is.InRange(0.05, ElectroRenderer.Loudness + 0.001), style + " is about as loud as the calm pieces");
                Assert.AreEqual(0, pcm[pcm.Length - 1], "fades to nothing so it never clicks");
                CollectionAssert.AreEqual(pcm, ScoreRenderer.Render(piece), "the same piece every time");
            }
        }

        private static Score ScoreCheck(ElectroStyle style, uint seed)
        {
            var s = ElectroComposer.Compose(style, seed);
            Assert.AreEqual(s.Notes.Count, ElectroComposer.Compose(style, seed).Notes.Count);
            Assert.That(s.Length, Is.InRange(80f, 180f));
            int[] scale = s.Minor ? new[] { 0, 2, 3, 5, 7, 8, 10 } : new[] { 0, 2, 4, 5, 7, 9, 11 };
            foreach (var n in s.Notes)
            {
                Assert.LessOrEqual(n.Start, s.Length);
                Assert.IsTrue(ElectroRenderer.Plays(n.Instrument));
                if (n.Instrument == MusicInstrument.DrumMachine) continue;
                Assert.Contains(((n.Pitch - s.Key) % 12 + 12) % 12, scale, style + " stays in its key");
                Assert.That(n.Bright, Is.InRange(0f, 1f));
            }
            return s;
        }

        [Test]
        public void Composer_IsRepeatable_StaysInKey_AndHasAShape()
        {
            foreach (MusicMood mood in Enum.GetValues(typeof(MusicMood)))
                for (uint seed = 1; seed < 25; seed++)
                {
                    var s = ScoreComposer.Compose(mood, seed);
                    var again = ScoreComposer.Compose(mood, seed);
                    Assert.AreEqual(s.Notes.Count, again.Notes.Count);
                    Assert.AreEqual(s.Title, again.Title);
                    Assert.Greater(s.Notes.Count, 60, mood + " has a proper tune");
                    Assert.Greater(s.Length, 40f, mood + " is a real piece, not a jingle");
                    Assert.Less(s.Length, 200f, mood + " is not endless");
                    Assert.IsFalse(string.IsNullOrEmpty(s.Title));
                    int[] scale = s.Minor ? new[] { 0, 2, 3, 5, 7, 8, 10 } : new[] { 0, 2, 4, 5, 7, 9, 11 };
                    foreach (var n in s.Notes)
                    {
                        if (n.Instrument == MusicInstrument.Drums || n.Instrument == MusicInstrument.DrumMachine) continue; // drum keys pick a drum, not a note
                        Assert.That(n.Pitch, Is.InRange(28, 100), "a comfortable piano range");
                        Assert.That(n.Velocity, Is.InRange(0.05f, 1f));
                        Assert.GreaterOrEqual(n.Start, 0f);
                        Assert.LessOrEqual(n.Start + 0.01f, s.Length);
                        Assert.Greater(n.Length, 0f);
                        int pc = ((n.Pitch - s.Key) % 12 + 12) % 12;
                        Assert.Contains(pc, scale, "every note belongs to the key");
                    }
                }
        }

        [Test]
        public void Composer_MoodsFeelDifferent()
        {
            float night = 0f, building = 0f, day = 0f;
            for (uint seed = 1; seed < 20; seed++)
            {
                night += ScoreComposer.Compose(MusicMood.Night, seed).Bpm;
                building += ScoreComposer.Compose(MusicMood.Building, seed).Bpm;
                day += ScoreComposer.Compose(MusicMood.Day, seed).Bpm;
            }
            Assert.Less(night, day, "night is slower");
            Assert.Greater(building, day, "building moves along");
            Assert.AreNotEqual(ScoreComposer.Compose(MusicMood.Day, 1).Title + ScoreComposer.Compose(MusicMood.Day, 1).Key,
                ScoreComposer.Compose(MusicMood.Day, 2).Title + ScoreComposer.Compose(MusicMood.Day, 2).Key);
            Assert.AreEqual("Time for Frog", ScoreComposer.Compose(MusicMood.Title, MusicDirector.TitleSeed).Title);
        }

        [Test]
        public void Lineups_FollowTheSeasonAndBiome_AndStayInTheirRange()
        {
            int bells = 0, steel = 0, handDrums = 0, winterKeyFails = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                var winter = ScoreComposer.Compose(MusicMood.Day, seed, new MusicColour(Season.Winter, Biome.Classic));
                foreach (var n in winter.Notes)
                    if (n.Instrument == MusicInstrument.Glockenspiel || n.Instrument == MusicInstrument.Celesta) { bells++; break; }
                var islands = ScoreComposer.Compose(MusicMood.Day, seed, new MusicColour(null, Biome.Islands));
                foreach (var n in islands.Notes)
                    if (n.Instrument == MusicInstrument.SteelDrums) { steel++; break; }
                var jungle = ScoreComposer.Compose(MusicMood.Day, seed, new MusicColour(null, Biome.Rainforest));
                foreach (var n in jungle.Notes)
                    if (n.Instrument == MusicInstrument.Drums) { handDrums++; break; }
                Assert.Greater(winter.Lineup.Length, 1, "says who plays");
                foreach (var sc in new[] { winter, islands, jungle })
                    foreach (var n in sc.Notes)
                    {
                        ScoreComposer.RangeOf(n.Instrument, out int lo, out int hi);
                        if (n.Pitch < lo || n.Pitch > hi) winterKeyFails++;
                    }
            }
            Assert.Greater(bells, 30, "winter brings bells");
            Assert.Greater(steel, 20, "islands bring steel drums");
            Assert.Greater(handDrums, 15, "the rainforest brings hand drums");
            Assert.AreEqual(0, winterKeyFails, "every instrument plays in its comfortable range");

            var theme = ScoreComposer.Compose(MusicMood.Title, MusicDirector.TitleSeed, new MusicColour(Season.Winter, Biome.Volcanic));
            var plain = ScoreComposer.Compose(MusicMood.Title, MusicDirector.TitleSeed);
            Assert.AreEqual(plain.Notes.Count, theme.Notes.Count, "the theme is the same whatever the tank");
        }

        [Test]
        public void Moments_NoticeQuestsChaptersAndDiscoveries_ButNotOnLoad()
        {
            var w = new World(4);
            w.Requests.Completed = 5;
            w.DiscoveredMutations = 1;
            var m = new MusicMoments();
            Assert.IsNull(m.Check(w), "the first look only remembers (loading a game is not a fanfare)");
            Assert.IsNull(m.Check(w));
            Assert.IsFalse(MusicMoments.Trouble(w), "a fresh tank has no critical alert");

            w.DiscoveredMutations = 3;
            Assert.AreEqual(Sting.Discovery, m.Check(w));
            w.DiscoveredHybrids = 1;
            Assert.AreEqual(Sting.Discovery, m.Check(w));
            w.Requests.Completed = 6;
            Assert.AreEqual(Sting.Quest, m.Check(w));
            Assert.IsNull(m.Check(w));

            w.Story = new StoryState { Chapter = 1, Beat = 0 };
            m.Check(w);
            w.Story.Beat = 1;
            Assert.AreEqual(Sting.Quest, m.Check(w), "a story step");
            w.Story.Chapter = 2;
            w.Story.Beat = 0;
            w.Requests.Completed = 7;
            Assert.AreEqual(Sting.Chapter, m.Check(w), "a new chapter wins over anything else at the same time");
            w.Story.Ended = true;
            Assert.AreEqual(Sting.Chapter, m.Check(w), "the story's end");

            m.Reset();
            w.Requests.Completed = 20;
            Assert.IsNull(m.Check(w), "after a reset (a new game or a load), only remembers again");
        }

        [Test]
        public void Stings_AreShortBrightAndInTheGivenKey_TensionLoopsExactly()
        {
            int[] major = { 0, 2, 4, 5, 7, 9, 11 };
            foreach (Sting kind in Enum.GetValues(typeof(Sting)))
                for (int key = 0; key < 12; key += 5)
                {
                    var s = ScoreComposer.ComposeSting(kind, key, 9u);
                    Assert.That(s.Length, Is.InRange(2f, 6f), kind + " is short");
                    Assert.Greater(s.Notes.Count, 1);
                    foreach (var n in s.Notes)
                    {
                        if (n.Instrument == MusicInstrument.Drums) continue;
                        Assert.Contains(((n.Pitch - key) % 12 + 12) % 12, major, kind + " fits the music in its key");
                        Assert.Less(n.Start, s.Length);
                    }
                }
            var t = ScoreComposer.ComposeTension(2, 5u);
            Assert.AreEqual(ScoreComposer.TensionBars * 4f * t.BeatSeconds, t.Length, 0.001f, "loops on the bar");
            foreach (var n in t.Notes) Assert.LessOrEqual(n.Start + n.Length, t.Length + 0.001f, "nothing hangs over the loop point");
            var pcm = ScoreRenderer.Render(t, ScoreRenderer.SampleRate, null, true);
            Assert.AreNotEqual(0, pcm[pcm.Length - 2] | pcm[pcm.Length - 1] | pcm[pcm.Length - 200], "a loop is not faded at its end");
        }

        [Test]
        public void TitleTheme_IsTheSameHandWrittenTune_AndLoopsExactly()
        {
            var a = ScoreComposer.ComposeTheme();
            var b = ScoreComposer.Compose(MusicMood.Title, 12345u, new MusicColour(Season.Summer, Biome.Islands));
            Assert.AreEqual("Time for Frog", a.Title);
            Assert.AreEqual(a.Notes.Count, b.Notes.Count, "whatever the tank or season, the title has its theme");
            Assert.AreEqual(ScoreComposer.ThemeBars * 4f * a.BeatSeconds, a.Length, 0.001f, "whole bars, so it loops on the beat");
            Assert.AreEqual(5, a.Key, "F major");
            var loop = ScoreRenderer.RenderLoop(a, ScoreRenderer.SampleRate, MusicBankTests.Bank());
            Assert.AreEqual((int)(a.Length * ScoreRenderer.SampleRate) * 2, loop.Length);
            Assert.AreEqual(ScoreComposer.ThemeBars * 4f * a.BeatSeconds, a.Length, 0.001f, "rendering leaves the score as it was");
        }

        [Test]
        public void Renderer_MakesStereoSound_EvenedOut_WithoutClipping()
        {
            var s = ScoreComposer.Compose(MusicMood.Day, 11);
            var pcm = ScoreRenderer.Render(s);
            Assert.AreEqual((int)(s.Length * ScoreRenderer.SampleRate) * 2, pcm.Length);
            int peak = 0;
            double sum = 0;
            for (int i = 0; i < pcm.Length; i++) { peak = Math.Max(peak, Math.Abs((int)pcm[i])); sum += (double)pcm[i] * pcm[i]; }
            Assert.LessOrEqual(peak, (int)(32767 * ScoreRenderer.Peak) + 2, "evened out, never clipping");
            Assert.Greater(peak, (int)(32767 * ScoreRenderer.Peak) - 50);
            double rms = Math.Sqrt(sum / pcm.Length) / 32768.0;
            Assert.Greater(rms, 0.03, "actually audible");
            Assert.AreEqual(0, pcm[pcm.Length - 1], "fades to nothing so it never clicks");
            CollectionAssert.AreEqual(pcm, ScoreRenderer.Render(s), "the same piece every time");

            bool differs = false;
            for (int i = 0; i < pcm.Length / 2 && !differs; i += 2) differs = pcm[i] != pcm[i + 1];
            Assert.IsTrue(differs, "left and right are not the same (it sounds wide)");
        }
    }
}
