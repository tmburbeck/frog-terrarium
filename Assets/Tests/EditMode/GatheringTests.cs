using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The frog band (stage and instruments) and the rec room games: frogs gather, wait for each other, then play together.</summary>
    public class GatheringTests
    {
        private static World Flat(ulong seed = 5)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = 26f;
            w.Environment.AmbientHumidity = 60f;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static PlacedPart Place(World w, PartKind kind, float x, float z, float rotation = 0f, int on = 0)
        {
            var placed = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Rotation = rotation, Scale = 1f, R = 200, G = 80, B = 60, OnPartId = on }, w.Terrain, out string why);
            Assert.IsNotNull(placed, why);
            return placed;
        }

        /// <summary>A stage with all four instruments on it.</summary>
        private static PlacedPart[] Band(World w, float x, float z)
        {
            var stage = Place(w, PartKind.Stage, x, z);
            return new[]
            {
                stage,
                Place(w, PartKind.Microphone, x, z + 0.4f, 0f, stage.Id),
                Place(w, PartKind.Guitar, x - 0.7f, z + 0.2f, 0f, stage.Id),
                Place(w, PartKind.BassGuitar, x + 0.7f, z + 0.2f, 0f, stage.Id),
                Place(w, PartKind.DrumKit, x, z - 0.35f, 0f, stage.Id),
            };
        }

        private static int Frog(World w, float x, float z, float bored = 1f, float boldness = 0.9f, Sex sex = Sex.Female)
        {
            int i = w.AddFrog(x, z, 0, sex);
            var g = w.Agents.Genes[i];
            g.Boldness = boldness;
            w.Agents.Genes[i] = g;
            w.Agents.Play[i] = bored;
            return w.Agents.Id[i];
        }

        private static void Feed(World w)
        {
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
                if (a.IsLandFrog(i)) { a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f; }
        }

        private static void Step(SimulationLoop loop, World w)
        {
            Feed(w);
            loop.Advance(0.1);
        }

        [Test]
        public void EveryGatheringPiece_HasSpotsInsideIt()
        {
            int gathering = 0;
            foreach (var info in Playground.All)
            {
                if (!info.Gathering) continue;
                gathering++;
                var part = Parts.Info(info.Kind);
                Assert.AreEqual(info.Spots.Length, info.Capacity, part.Name);
                Assert.Greater(info.Session, 5f, part.Name + " plays for a while");
                Assert.IsFalse(string.IsNullOrEmpty(info.Waiting), part.Name);
                foreach (var s in info.Spots)
                {
                    Assert.LessOrEqual(System.Math.Abs(s.X), part.SizeX * 0.5f, part.Name + " spot inside its footprint");
                    Assert.LessOrEqual(System.Math.Abs(s.Z), part.SizeZ * 0.5f, part.Name + " spot inside its footprint");
                    Assert.AreEqual(1f, s.DirX * s.DirX + s.DirZ * s.DirZ, 1e-4f, part.Name + " spot faces somewhere");
                }
            }
            Assert.AreEqual(10, gathering, "four instruments, five games and the ball court");
            Assert.IsFalse(Playground.IsPiece(PartKind.Stage), "the stage is a normal part: instruments stand on it");
            Assert.IsTrue(Parts.Info(PartKind.Stage).Stackable);
        }

        [Test]
        public void Instruments_OnTheSameStage_AreOneBand()
        {
            var w = Flat();
            var band = Band(w, 0f, 0f);
            var loneMic = Place(w, PartKind.Microphone, 5f, 3f);
            for (int k = 1; k < band.Length; k++)
            {
                Assert.AreEqual(band[0].Id, band[k].OnPartId, "instrument " + k + " stands on the stage");
                Assert.AreEqual(band[0].Id, Playground.StageOf(w.Parts, band[k]));
                var s = Playground.SessionOf(w, band[k]);
                Assert.AreEqual(4, s.Spots, "four instruments, one frog each");
                Assert.AreEqual(band[0].Id, s.GroupId);
                Assert.IsFalse(s.Playing);
            }
            Assert.AreEqual(1, Playground.SessionOf(w, loneMic).Spots, "a microphone on the ground is a band of one");
        }

        [Test]
        public void Band_PlaysASong_WhenEveryInstrumentHasAFrog()
        {
            var w = Flat();
            var band = Band(w, 0f, 0f);
            for (int k = 0; k < 4; k++) Frog(w, -3f + 2f * k, -3.5f);
            var loop = SimulationFactory.CreateDefault(w);
            bool played = false;
            int mostAtOnce = 0;
            for (int s = 0; s < 1800 && w.PlaySessions == 0; s++)
            {
                Step(loop, w);
                var session = Playground.SessionOf(w, band[1]);
                if (session.Riders > mostAtOnce) mostAtOnce = session.Riders;
                if (session.Playing) played = true;
            }
            Assert.AreEqual(4, mostAtOnce, "all four frogs took an instrument");
            Assert.IsTrue(played, "the band played");
            Assert.AreEqual(1, w.PlaySessions, "a whole song");
            for (int k = 1; k < band.Length; k++)
                Assert.AreEqual(1, w.PlayRides[(int)band[k].Kind], band[k].Info.Name + " played once");
            for (int i = 0; i < w.Agents.Count; i++)
            {
                Assert.AreEqual(0, w.Agents.RidePart[i], "everyone finished together");
                Assert.Greater(w.Agents.Fun[i], 0.5f);
            }
        }

        [Test]
        public void Band_WaitsForEveryone_ThenALoneFrogGivesUp()
        {
            var w = Flat();
            var band = Band(w, 0f, 0f);
            int id = Frog(w, 0f, -2.5f);
            var loop = SimulationFactory.CreateDefault(w);
            int onStage = 0;
            for (int s = 0; s < 1000; s++)
            {
                Step(loop, w);
                int i = w.Agents.IndexOf(id);
                if (w.Agents.RidePart[i] != 0)
                {
                    onStage++;
                    Assert.IsFalse(Playground.SessionOf(w, band[1]).Playing, "no song with one frog out of four");
                    Assert.Greater(w.Agents.PosY[i], w.Terrain.HeightAt(0f, 0f) + 0.1f, "it stands up on the stage");
                }
                else if (onStage > 0) break;
            }
            Assert.That(onStage * 0.1f, Is.InRange(Playground.Patience - 1f, Playground.Patience + 1f), "it waited, then gave up");
            Assert.AreEqual(0, w.PlaySessions);
        }

        [Test]
        public void PingPong_TwoFrogsTakeOppositeEnds_AndPlayAMatch()
        {
            var w = Flat();
            var table = Place(w, PartKind.PingPong, 0f, 0f, 90f);
            int a1 = Frog(w, -4f, 0f), a2 = Frog(w, 4f, 0.5f);
            var loop = SimulationFactory.CreateDefault(w);
            bool checkedSpots = false;
            for (int s = 0; s < 1200 && w.PlaySessions == 0; s++)
            {
                Step(loop, w);
                var a = w.Agents;
                int i = a.IndexOf(a1), j = a.IndexOf(a2);
                if (!checkedSpots && a.RidePart[i] == table.Id && a.RidePart[j] == table.Id)
                {
                    checkedSpots = true;
                    float d = System.Math.Abs(a.PosX[i] - a.PosX[j]);
                    Assert.Greater(d, 1.2f, "one at each end of the table");
                    Assert.Less(a.VelX[i] * a.VelX[j], 0f, "facing each other");
                    Assert.Less(a.PosX[i], 0f, "each went to the end nearest it");
                }
            }
            Assert.IsTrue(checkedSpots, "both frogs got to the table");
            Assert.AreEqual(1, w.PlaySessions, "they played a match");
            Assert.AreEqual(2, w.PlayRides[(int)PartKind.PingPong]);
        }

        [Test]
        public void SkeeBall_IsForOneFrog()
        {
            var w = Flat();
            var lane = Place(w, PartKind.SkeeBall, 0f, 0f);
            Frog(w, 0f, -3f);
            var loop = SimulationFactory.CreateDefault(w);
            bool playing = false;
            for (int s = 0; s < 800 && w.PlaySessions == 0; s++)
            {
                Step(loop, w);
                if (Playground.SessionOf(w, lane).Playing) playing = true;
            }
            Assert.IsTrue(playing);
            Assert.AreEqual(1, w.PlaySessions);
        }

        [Test]
        public void ATerritorialMale_LeavesAFrogPlayingInTheBandAlone()
        {
            var w = Flat(1);
            int owner = w.Agents.Id[w.AddFrog(-4f, 0f, 0, Sex.Male)];
            var loop = SimulationFactory.CreateDefault(w);
            BrainSystem brain = null;
            foreach (var e in loop.Systems) if (e.System is BrainSystem b) brain = b;
            for (int k = 0; k < 30; k++) Step(loop, w);
            var a = w.Agents;
            int o = a.IndexOf(owner);
            Assert.IsTrue(a.HasHome[o]);
            var drums = Place(w, PartKind.DrumKit, a.HomeX[o] + 0.6f, a.HomeZ[o]);
            int drummer = a.Id[w.AddFrog(drums.X, drums.Z, 0, Sex.Male)];
            int d = a.IndexOf(drummer);
            a.RidePart[d] = drums.Id; // already sat at the drums (a lone drum kit is a band of one)
            a.RideTime[d] = 0f;
            for (int k = 0; k < 60; k++) Step(loop, w);
            Assert.AreEqual(0, brain.Disputes, "nobody picks a fight with the drummer mid-song");
            Assert.AreEqual(drums.Id, a.RidePart[a.IndexOf(drummer)]);
        }

        [Test]
        public void SkeeBall_IsAFullGameOfAboutNineBalls()
        {
            var m = new MatchScript();
            m.Build(PartKind.SkeeBall, 3, Playground.SkeeBallGame);
            int presses = 0;
            foreach (var leg in m.Legs) if (leg.Sound == GameSound.Click) presses++;
            Assert.That(presses, Is.InRange(8, 11));
        }

        [Test]
        public void ASlightlyBoredFrog_JoinsAFrogWaitingForAGame()
        {
            var w = Flat();
            var table = Place(w, PartKind.AirHockey, 0f, 0f);
            int waiting = Frog(w, 0f, -2f);
            int lazy = Frog(w, 2f, 2f, 0.2f); // below the usual "go and play" level
            var loop = SimulationFactory.CreateDefault(w);
            bool joined = false;
            for (int s = 0; s < 400 && !joined; s++)
            {
                Step(loop, w);
                int j = w.Agents.IndexOf(lazy);
                joined = w.Agents.RidePart[j] == table.Id && w.Agents.RidePart[w.Agents.IndexOf(waiting)] == table.Id;
            }
            Assert.IsTrue(joined, "a frog waiting for an opponent draws in a frog that was only a little bored");
        }

        [Test]
        public void FrogsNearby_EnjoyTheShow()
        {
            var w = Flat();
            var mic = Place(w, PartKind.Microphone, 0f, 0f);
            int singer = Frog(w, 0f, -0.1f);
            int fan = Frog(w, 1f, 1f, 0.3f, 0.6f);
            int far = Frog(w, 8f, 4f, 0.3f, 0.6f);
            var loop = SimulationFactory.CreateDefault(w);
            Playground.StartRide(w, w.Agents.IndexOf(singer), mic);
            for (int s = 0; s < 3; s++) Step(loop, w);
            Assert.IsTrue(Playground.SessionOf(w, mic).Playing, "a lone microphone is a solo act");
            var a = w.Agents;
            a.PosX[a.IndexOf(fan)] = 1f; a.PosZ[a.IndexOf(fan)] = 1f;
            Step(loop, w);
            Assert.GreaterOrEqual(a.Fun[a.IndexOf(fan)], Playground.AudienceFun - 0.01f, "the frog in the audience has fun");
            Assert.Less(a.Fun[a.IndexOf(far)], 0.1f, "a frog across the tank does not");
        }

        [Test]
        public void SavedMidSong_TheSongCarriesOn()
        {
            var w = Flat();
            var table = Place(w, PartKind.Foosball, 0f, 0f);
            int f1 = Frog(w, 0f, -1f), f2 = Frog(w, 0f, 1f);
            Playground.StartRide(w, w.Agents.IndexOf(f1), table);
            Playground.StartRide(w, w.Agents.IndexOf(f2), table);
            var loop = SimulationFactory.CreateDefault(w);
            for (int s = 0; s < 50; s++) Step(loop, w);
            var before = Playground.SessionOf(w, table);
            Assert.IsTrue(before.Playing);

            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            var after = Playground.SessionOf(back, back.Parts.Find(table.Id));
            Assert.IsTrue(after.Playing, "still playing after loading");
            Assert.AreEqual(before.Time, after.Time, 0.01f);
            Assert.AreEqual(before.Seed, after.Seed, "the same match");
            var a = back.Agents;
            int i = a.IndexOf(f1), j = a.IndexOf(f2);
            Assert.AreNotEqual(Playground.SpotOf(back, i, back.Parts.Find(table.Id)), Playground.SpotOf(back, j, back.Parts.Find(table.Id)), "each keeps its own end");
            var loop2 = SimulationFactory.CreateDefault(back);
            for (int s = 0; s < 400 && back.PlaySessions == 0; s++) Step(loop2, back);
            Assert.AreEqual(1, back.PlaySessions, "and the match finishes");
        }

        [Test]
        public void MoneyMode_NeedsResearch()
        {
            var w = Flat();
            w.Economy.StartMoneyMode();
            foreach (var kind in new[] { PartKind.Stage, PartKind.Microphone, PartKind.Guitar, PartKind.BassGuitar, PartKind.DrumKit })
                Assert.IsFalse(w.Economy.PartUnlocked(kind));
            foreach (var kind in new[] { PartKind.AirHockey, PartKind.Foosball, PartKind.PingPong, PartKind.CupPong, PartKind.SkeeBall })
                Assert.IsFalse(w.Economy.PartUnlocked(kind));
            w.Economy.ResearchPoints = 10;
            Assert.IsTrue(w.Economy.DoResearch(Research.FrogBand, out string why), why);
            Assert.IsTrue(w.Economy.PartUnlocked(PartKind.DrumKit));
            Assert.IsFalse(w.Economy.PartUnlocked(PartKind.SkeeBall));
            Assert.AreEqual("Rec room", Economy.UnlockedBy(PartKind.SkeeBall));
        }
    }
}
