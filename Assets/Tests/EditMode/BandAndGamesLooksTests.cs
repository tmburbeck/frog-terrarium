using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The frog band's music and the rec room matches: made from seeds, repeatable, and sensible.</summary>
    public class BandAndGamesLooksTests
    {
        private static readonly PartKind[] Games = { PartKind.AirHockey, PartKind.Foosball, PartKind.PingPong, PartKind.CupPong, PartKind.SkeeBall };

        [Test]
        public void EveryMatch_FillsItsSession_AndKeepsTheBallOnOrNearTheTable()
        {
            foreach (var kind in Games)
            {
                float length = Playground.InfoOf(kind).Session;
                var part = Parts.Info(kind);
                for (uint seed = 1; seed < 40; seed++)
                {
                    var m = new MatchScript();
                    m.Build(kind, seed, length);
                    Assert.Greater(m.Legs.Count, 3, kind + " has some moves");
                    var last = m.Legs[m.Legs.Count - 1];
                    Assert.GreaterOrEqual(last.Start + last.Duration, length, kind + " lasts the whole session");
                    for (float t = 0f; t < length; t += 0.05f)
                    {
                        var at = m.At(t);
                        Assert.IsFalse(float.IsNaN(at.Ball.X) || float.IsNaN(at.Ball.Y), kind + " ball is somewhere");
                        if (!at.BallShown) continue;
                        Assert.That(Math.Abs(at.Ball.X), Is.LessThanOrEqualTo(part.SizeX * 0.5f + 0.25f), kind + " ball near the table");
                        Assert.That(Math.Abs(at.Ball.Z), Is.LessThanOrEqualTo(part.SizeZ * 0.5f + 0.1f), kind + " ball near the table");
                        Assert.That(at.Ball.Y, Is.InRange(0f, 0.9f), kind + " ball between the floor and the lights");
                    }
                }
            }
        }

        [Test]
        public void Matches_AreRepeatable_AndDifferBetweenPairs()
        {
            var a = new MatchScript();
            var b = new MatchScript();
            a.Build(PartKind.PingPong, 42, 30f);
            b.Build(PartKind.PingPong, 42, 30f);
            Assert.AreEqual(a.Legs.Count, b.Legs.Count);
            Assert.AreEqual(a.At(12.3f).Ball.X, b.At(12.3f).Ball.X, "same seed, same match");
            b.Build(PartKind.PingPong, 43, 30f);
            Assert.AreNotEqual(a.At(12.3f).Ball.X, b.At(12.3f).Ball.X, "another pair plays another match");
        }

        [Test]
        public void Matches_HaveScoresAndSounds()
        {
            foreach (var kind in Games)
            {
                int scored = 0, sounds = 0;
                for (uint seed = 1; seed <= 20; seed++)
                {
                    var m = new MatchScript();
                    float length = Playground.InfoOf(kind).Session;
                    m.Build(kind, seed, length);
                    var end = m.At(length);
                    if (end.Score0 + end.Score1 > 0) scored++;
                    if (end.Events > 3) sounds++;
                }
                Assert.Greater(scored, 14, kind + ": most matches have a score");
                Assert.AreEqual(20, sounds, kind + ": the ball makes sounds");
            }
        }

        [Test]
        public void CupPong_KnocksOutCups_OnlyWhenABallDropsIn()
        {
            var m = new MatchScript();
            m.Build(PartKind.CupPong, 7, 30f);
            int plops = 0;
            foreach (var leg in m.Legs)
            {
                if (leg.Sound == GameSound.Plop) { plops++; Assert.GreaterOrEqual(leg.Cup, 0); }
                else Assert.AreEqual(-1, leg.Cup);
            }
            var end = m.At(30f);
            int gone = 0;
            for (int k = 0; k < 12; k++) if ((end.CupsGone & (1 << k)) != 0) gone++;
            Assert.AreEqual(plops, gone, "one cup per ball in");
            Assert.AreEqual(end.Score0 + end.Score1, gone);
        }

        [Test]
        public void SkeeBall_PressesTheButton_ThenScores()
        {
            var m = new MatchScript();
            m.Build(PartKind.SkeeBall, 3, 15f);
            Assert.AreEqual(GameSound.Click, m.Legs[0].Sound);
            Assert.Greater(m.At(0.2f).Button, 0.5f, "the button goes down");
            Assert.AreEqual(0f, m.At(1f).Button, "and comes back up");
            Assert.IsFalse(m.At(0.2f).BallShown, "the ball is still inside");
            Assert.IsTrue(m.At(1f).BallShown, "then rolls up the lane");
            StringAssert.EndsWith("points", m.ScoreText(15f));
        }

        [Test]
        public void Songs_AreRepeatable_AndDifferent()
        {
            var a = MusicSynth.Compose(5);
            var b = MusicSynth.Compose(5);
            Assert.AreEqual(a.Title, b.Title);
            Assert.AreEqual(a.Bpm, b.Bpm);
            int different = 0;
            for (uint seed = 1; seed < 30; seed++)
            {
                var s = MusicSynth.Compose(seed);
                Assert.That(s.Bpm, Is.InRange(70f, 155f));
                Assert.That(s.Length, Is.InRange(18f, 40f), "a song with room for a verse and a chorus, still a loop");
                Assert.AreEqual(s.Bars, s.Chords.Length);
                Assert.IsFalse(string.IsNullOrEmpty(s.Title));
                if (s.Title != a.Title || s.Bpm != a.Bpm) different++;
            }
            Assert.Greater(different, 20);
        }

        [Test]
        public void EveryBandPart_IsOneLoopLong_AndNotSilent()
        {
            var song = MusicSynth.Compose(99);
            foreach (BandPart part in Enum.GetValues(typeof(BandPart)))
            {
                var s = MusicSynth.Render(song, part);
                Assert.AreEqual(song.Samples, s.Length, part + " loops cleanly with the others");
                float peak = 0f;
                double energy = 0;
                foreach (float v in s) { peak = Math.Max(peak, Math.Abs(v)); energy += v * v; }
                Assert.That(peak, Is.InRange(0.5f, 1f), part.ToString());
                Assert.Greater(energy / s.Length, 0.002, part + " is not silent");
            }
        }

        [Test]
        public void Bands_PlayEveryGenre_OnRecordedInstruments_OneLoopLong()
        {
            var seen = new System.Collections.Generic.HashSet<BandGenre>();
            for (uint seed = 1; seed < 60 && seen.Count < 5; seed++) seen.Add(MusicSynth.Compose(seed).Genre);
            Assert.AreEqual(5, seen.Count, "rock, swamp blues, surf rock, reggae and lullaby all turn up");

            // Techno and drum and bass wait for the dynamo, and then they turn up as well.
            var electric = new System.Collections.Generic.HashSet<BandGenre>();
            for (uint seed = 1; seed < 80; seed++) electric.Add(MusicSynth.Compose(seed, true).Genre);
            Assert.AreEqual(7, electric.Count);

            var bank = MusicBankTests.Bank();
            foreach (BandGenre genre in Enum.GetValues(typeof(BandGenre)))
            {
                Song song = null;
                for (uint seed = 1; song == null; seed++) { var s = MusicSynth.Compose(seed, genre >= BandGenre.Techno); if (s.Genre == genre) song = s; }
                if (genre == BandGenre.SwampBlues) Assert.AreEqual(12, song.Bars, "twelve-bar blues");
                foreach (var part in new[] { BandPart.Drums, BandPart.Bass, BandPart.Guitar })
                {
                    var score = MusicSynth.BandScore(song, part);
                    Assert.Greater(score.Notes.Count, song.Bars, genre + " " + part + " plays");
                    foreach (var n in score.Notes) Assert.Less(n.Start, song.Length, "every note starts inside the loop");
                }
                var stem = MusicSynth.Render(song, BandPart.Drums, 1000f, 0.5f, bank);
                Assert.AreEqual(song.Samples, stem.Length, genre + " drums loop with the others");
                double energy = 0;
                foreach (float v in stem) energy += v * v;
                Assert.Greater(energy / stem.Length, 0.002, genre + " drums are heard");
            }
        }

        [Test]
        public void TheBassIsLow_AndAHighCallingFrogSingsHigher()
        {
            var song = MusicSynth.Compose(12);
            float bass = SoundSynth.RoughPitch(MusicSynth.Render(song, BandPart.Bass));
            float low = SoundSynth.RoughPitch(MusicSynth.Render(song, BandPart.Vocals, 600f, 0.9f));
            float high = SoundSynth.RoughPitch(MusicSynth.Render(song, BandPart.Vocals, 3000f, 0.9f));
            Assert.Less(bass, low, "bass under the singer");
            Assert.Greater(high, low * 1.4f, "a high-calling species sings an octave up");
        }

        [Test]
        public void RecRoomSounds_AreMade()
        {
            foreach (GameSound g in Enum.GetValues(typeof(GameSound)))
            {
                var kind = SoundSynth.For(g);
                if (g == GameSound.None) { Assert.IsNull(kind); continue; }
                Assert.IsNotNull(kind, g.ToString());
                Assert.Greater(SoundSynth.Make(kind.Value).Length, 100, g.ToString());
            }
        }
    }
}
