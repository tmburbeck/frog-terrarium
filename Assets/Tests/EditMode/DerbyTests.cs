using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The frog derby (Phase 9, part 5).</summary>
    public class DerbyTests
    {
        /// <summary>A flat, dry, empty tank with ten frogs.</summary>
        private static World Tank(bool money = false, ulong seed = 77)
        {
            var w = World.CreateStarterTank(seed, 10, 10);
            var ids = new List<int>();
            foreach (var p in w.Parts.All) ids.Add(p.Id);
            foreach (int id in ids) w.Parts.Remove(id);
            for (int k = 0; k < w.Terrain.Height.Length; k++) w.Terrain.Height[k] = w.Terrain.WaterLevel + 0.3f;
            w.Terrain.MarkAllChanged();
            if (money) { w.Economy.StartMoneyMode(); w.Economy.Money = 1000; }
            return w;
        }

        private static PlacedPart Put(World w, PartKind kind, float x, float z)
        {
            var i = Parts.Info(kind);
            var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, R = i.R, G = i.G, B = i.B }, w.Terrain, out string why);
            Assert.IsNotNull(p, kind + ": " + why);
            return p;
        }

        private static void Straight(World w)
        {
            Put(w, PartKind.RaceFlag, -6f, 0f);
            Put(w, PartKind.RaceFlag, 0f, 0f);
            Put(w, PartKind.RaceFlag, 6f, 0f);
        }

        private static int Racer(World w)
        {
            var a = w.Agents;
            foreach (var kv in w.Derby.Fastest(w, 100))
            {
                int i = a.IndexOf(kv.Key);
                a.MateId[i] = 0; a.RidePart[i] = 0; a.Hunger[i] = a.Thirst[i] = a.Stress[i] = 0.1f;
                return kv.Key;
            }
            Assert.Fail("no frog to race");
            return 0;
        }

        /// <summary>Teaches a frog the hard way: straight into its head.</summary>
        private static void Learnt(World w, int id, float sprint, float stamina)
        {
            Assert.IsTrue(w.Derby.Train(w, id, (int)RaceSkill.Sprint, out string why), why);
            var f = w.Derby.Find(id);
            f.Learnt[(int)RaceSkill.Sprint] = sprint;
            f.Learnt[(int)RaceSkill.Stamina] = stamina;
            f.Focus = -1;
        }

        private static float RunRace(World w)
        {
            var sim = SimulationFactory.CreateDefault(w);
            float t = 0f;
            for (; w.Derby.On && t < 400f; t += 0.25f) sim.Advance(0.25);
            Assert.IsFalse(w.Derby.On, "the race ends");
            return t;
        }

        [Test]
        public void Cups_GetHarder_AndAreWithinReach()
        {
            for (int k = 1; k < DerbyBoard.Cups.Length; k++) Assert.Greater(DerbyBoard.Cups[k].Level, DerbyBoard.Cups[k - 1].Level);
            foreach (var cup in DerbyBoard.Cups)
            {
                Assert.IsNotEmpty(cup.Text);
                Assert.GreaterOrEqual(cup.Length, DerbyCourse.MinLength);
                Assert.Less(cup.Length, DerbyCourse.MaxLength);
                Assert.Less(cup.Water + cup.Climb, 0.6f);
            }
            Assert.AreEqual(DerbyBoard.Skills, DerbyBoard.SkillNames.Length);
        }

        [Test]
        public void Course_SaysWhatIsMissing_AndFollowsTheFlagsInOrder()
        {
            var w = Tank();
            StringAssert.Contains("3 more", w.Derby.Course(w).Problem);
            Put(w, PartKind.RaceFlag, -6f, 0f);
            Put(w, PartKind.RaceFlag, 0f, 0f);
            StringAssert.Contains("1 more race flag ", w.Derby.Course(w).Problem);
            Put(w, PartKind.RaceFlag, 0f, 4f);
            var c = w.Derby.Course(w);
            Assert.IsTrue(c.Ready, c.Problem);
            Assert.AreEqual(10f, c.Length, 0.01f);
            Assert.AreEqual(1f, c.Share[(int)CourseGround.Flat], 0.001f);
            c.PointAt(8f, out float x, out float z, out _, out _);
            Assert.AreEqual(0f, x, 0.01f);
            Assert.AreEqual(2f, z, 0.01f);
            Assert.AreSame(c, w.Derby.Course(w), "not worked out again while nothing changes");
        }

        [Test]
        public void Course_SeesWaterRocksAndPlayPieces()
        {
            var w = Tank();
            var t = w.Terrain;
            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                    if (t.PointX(px) > -4f && t.PointX(px) < -1f) t.Height[t.Index(px, pz)] = t.WaterLevel - 0.3f;
            t.MarkAllChanged();
            Straight(w);
            Put(w, PartKind.Rock, 1.5f, 0f);
            Put(w, PartKind.Foosball, 4f, 1.4f);
            var c = w.Derby.Course(w);
            Assert.IsTrue(c.Ready, c.Problem);
            Assert.AreEqual(CourseGround.Water, c.GroundAt(3.5f));
            Assert.AreEqual(CourseGround.Climb, c.GroundAt(7.5f));
            Assert.AreEqual(CourseGround.Fun, c.GroundAt(10f));
            Assert.AreEqual(CourseGround.Flat, c.GroundAt(6f));
            Assert.Greater(c.HeightAt(7.5f), t.HeightAt(1.5f, 0f) + 0.3f, "over the rock, not through it");
            Assert.AreEqual(1, c.PlayKinds);
            float sum = 0f;
            foreach (float s in c.Share) sum += s;
            Assert.AreEqual(1f, sum, 0.001f);
        }

        [Test]
        public void Course_IsBlockedByWallsAndTallPieces_UntilTheyMove()
        {
            var w = Tank();
            Straight(w);
            var fence = Put(w, PartKind.Wall, 3f, 0f);
            fence.Rotation = 90f;
            w.Parts.Changed();
            StringAssert.Contains("between flags 2 and 3", w.Derby.Course(w).Problem);
            w.Parts.Remove(fence.Id);
            Assert.IsTrue(w.Derby.Course(w).Ready);
            var post = Put(w, PartKind.LampPost, -3f, 0f);
            StringAssert.Contains("lamp post between flags 1 and 2", w.Derby.Course(w).Problem);
            w.Parts.Remove(post.Id);
            Assert.IsTrue(w.Derby.Course(w).Ready);
        }

        [Test]
        public void LayCourse_PutsDownARaceableCourse_AndPaysForIt()
        {
            var w = Tank(true);
            double before = w.Economy.Money;
            Assert.IsTrue(w.Derby.LayCourse(w, 8f, -5f, out string why), why);
            var c = w.Derby.Course(w);
            Assert.IsTrue(c.Ready, c.Problem);
            Assert.AreEqual(5, c.Flags.Count);
            Assert.GreaterOrEqual(c.Length, DerbyBoard.Cups[0].Length, "good for the first cup");
            Assert.AreEqual(5 * Economy.PartCost(PartKind.RaceFlag, 1f), before - w.Economy.Money, 0.01);
            Assert.IsFalse(w.Derby.LayCourse(w, 0f, 0f, out _), "only when there is none");

            var poor = Tank(true);
            poor.Economy.Money = 1;
            Assert.IsFalse(poor.Derby.LayCourse(poor, 0f, 0f, out why));
            StringAssert.Contains("money", why);
            Assert.AreEqual(0, poor.Derby.Course(poor).Flags.Count);
        }

        [Test]
        public void Genes_MakeRacers()
        {
            var w = Tank();
            var a = w.Agents;
            int i = a.IndexOf(Racer(w));
            var g = a.Genes[i];
            g.Size = 1f; g.Boldness = 0.3f; g.Alleles = 0;
            a.Genes[i] = g;
            float sprint = DerbyBoard.Talent(w, i, RaceSkill.Sprint), climb = DerbyBoard.Talent(w, i, RaceSkill.Climb),
                swim = DerbyBoard.Talent(w, i, RaceSkill.Swim), nerve = DerbyBoard.Talent(w, i, RaceSkill.Nerve), stamina = DerbyBoard.Talent(w, i, RaceSkill.Stamina);
            g.Alleles = Mutations.WithCopies(0, Mutation.LongLegs, 2); a.Genes[i] = g;
            Assert.Greater(DerbyBoard.Talent(w, i, RaceSkill.Sprint), sprint + 5f);
            g.Alleles = Mutations.WithCopies(0, Mutation.Claws, 2); a.Genes[i] = g;
            Assert.Greater(DerbyBoard.Talent(w, i, RaceSkill.Climb), climb + 5f);
            g.Alleles = Mutations.WithCopies(0, Mutation.StubbyLegs, 2); a.Genes[i] = g;
            Assert.Less(DerbyBoard.Talent(w, i, RaceSkill.Sprint), sprint);
            Assert.Greater(DerbyBoard.Talent(w, i, RaceSkill.Stamina), stamina, "every kind of frog has something");
            g.Alleles = 0; g.Size = 1.2f; g.Boldness = 0.8f; a.Genes[i] = g;
            Assert.Greater(DerbyBoard.Talent(w, i, RaceSkill.Swim), swim + 5f);
            Assert.Less(DerbyBoard.Talent(w, i, RaceSkill.Climb), climb - 5f);
            Assert.Greater(DerbyBoard.Talent(w, i, RaceSkill.Nerve), nerve + 10f);
        }

        [Test]
        public void Training_HasALimit_AndACourseThatSuitsIsFaster()
        {
            var w = Tank();
            var b = w.Derby;
            int id = Racer(w);
            Assert.AreEqual(3f, b.TrainingRate(w, RaceSkill.Sprint), 0.01f, "slow without a course");
            Straight(w);
            Assert.AreEqual(12f, b.TrainingRate(w, RaceSkill.Sprint), 0.01f);
            Assert.AreEqual(3f, b.TrainingRate(w, RaceSkill.Swim), 0.01f);

            float before = b.SkillOf(w, id, RaceSkill.Sprint);
            Assert.IsTrue(b.Train(w, id, (int)RaceSkill.Sprint, out string why), why);
            var sim = new SimulationLoop(w);
            sim.AddSystem(new DerbySystem());
            for (int k = 0; k < 240; k++) sim.Advance(0.25);
            Assert.AreEqual(12f, b.Find(id).Learnt[(int)RaceSkill.Sprint], 0.5f, "a minute");
            Assert.AreEqual(before + 12f, b.SkillOf(w, id, RaceSkill.Sprint), 0.5f);
            for (int k = 0; k < 600; k++) sim.Advance(0.25);
            Assert.AreEqual(DerbyBoard.MaxLearnt, b.Find(id).Total, 0.01f);
            Assert.AreEqual(-1, b.Find(id).Focus, "done");
            Assert.IsFalse(b.Train(w, id, (int)RaceSkill.Swim, out _), "it has learnt all it can");
        }

        [Test]
        public void Training_TakesThreeAtATime_AndForgetsFrogsThatLeft()
        {
            var w = Tank();
            var b = w.Derby;
            var ids = new List<int>();
            foreach (var kv in b.Fastest(w, 4)) ids.Add(kv.Key);
            Assert.AreEqual(4, ids.Count);
            for (int k = 0; k < 3; k++) Assert.IsTrue(b.Train(w, ids[k], k, out _));
            Assert.IsFalse(b.Train(w, ids[3], 0, out _));
            Assert.IsTrue(b.Train(w, ids[0], 4, out _), "changing its mind is free");
            w.Agents.RemoveAt(w.Agents.IndexOf(ids[0]));
            var sim = new SimulationLoop(w);
            sim.AddSystem(new DerbySystem());
            for (int k = 0; k < 8; k++) sim.Advance(0.25);
            Assert.IsNull(b.Find(ids[0]));
            Assert.IsTrue(b.Train(w, ids[3], 0, out _), "there is room again");
        }

        [Test]
        public void Race_IsRunInTheTank_WonOnce_AndTheNextCupIsHarder()
        {
            var w = Tank(true);
            Straight(w);
            var b = w.Derby;
            int id = Racer(w), before = w.FrogCount();
            Learnt(w, id, 25f, 5f);
            w.Goals.Active[(int)GoalSize.Session] = new TankGoal { Kind = TankGoalKind.DerbyWin, Target = 1 };
            double money = w.Economy.Money;
            Assert.IsTrue(b.Enter(w, id, RaceTactic.Steady, false, out string why), why);
            Assert.AreEqual(1 + DerbyBoard.RivalCount, b.Runners.Count);
            Assert.AreEqual(DerbyBoard.RivalCount, b.Rivals.Count);
            Assert.AreEqual(before, w.FrogCount(), "their frogs are only visiting");
            Assert.IsFalse(b.Enter(w, id, RaceTactic.Steady, false, out _), "one at a time");
            RunRace(w);
            Assert.AreEqual(1, b.Last.Place);
            Assert.AreEqual(1, b.CupsWon);
            Assert.AreEqual(1, b.Races);
            Assert.AreEqual(1, b.Find(id).Wins);
            Assert.Greater(b.Points, 0);
            Assert.Greater(w.Economy.Money, money + 30);
            Assert.AreEqual(1, w.Goals.Finished[(int)GoalSize.Session], "the goal is done");
            StringAssert.Contains("Splash", b.NextTitle);
            Assert.IsFalse(b.Enter(w, id, RaceTactic.Steady, false, out why), "no pool yet");
            StringAssert.Contains("water", why);
            int i = w.Agents.IndexOf(id);
            Assert.AreEqual(6f, w.Agents.PosX[i], 1.5f, "it is still by the finish");
        }

        [Test]
        public void Race_LosingCostsNothing_AndSaysWhy()
        {
            var w = Tank(true);
            Straight(w);
            var b = w.Derby;
            for (int k = 0; k < DerbyBoard.Cups.Length; k++) b.CupsWon++;
            b.GrudgesWon = 15;
            int id = Racer(w);
            Assert.IsTrue(b.Enter(w, id, RaceTactic.FastStart, false, out string why), why);
            double spent = w.Economy.SpentShop;
            RunRace(w);
            Assert.Greater(b.Last.Place, 1);
            Assert.AreEqual((int)CourseGround.Flat, b.Last.Weakest);
            Assert.AreEqual("", b.Last.Reward);
            Assert.AreEqual(15, b.GrudgesWon);
            Assert.AreEqual(0, b.Points);
            Assert.AreEqual(spent, w.Economy.SpentShop);
            Assert.GreaterOrEqual(w.Agents.IndexOf(id), 0);
        }

        [Test]
        public void Practice_IsAlone_AndPaysNothing()
        {
            var w = Tank(true);
            Straight(w);
            int id = Racer(w);
            Assert.IsTrue(w.Derby.Enter(w, id, RaceTactic.Steady, true, out string why), why);
            Assert.AreEqual(1, w.Derby.Runners.Count);
            RunRace(w);
            Assert.IsTrue(w.Derby.Last.Practice);
            Assert.Greater(w.Derby.Last.Order[0].Finished, 3f);
            Assert.AreEqual(0, w.Derby.Races);
            Assert.AreEqual(0, w.Derby.CupsWon);
        }

        [Test]
        public void Pushing_HelpsWhenThereIsStrengthLeft_AndRunsOut()
        {
            float Time(bool push)
            {
                var w = Tank();
                Straight(w);
                var b = w.Derby;
                Assert.IsTrue(b.Enter(w, Racer(w), RaceTactic.Steady, true, out string why), why);
                Assert.IsFalse(b.Push(), "not before the start");
                var sim = new SimulationLoop(w);
                sim.AddSystem(new DerbySystem());
                int pushes = 0;
                for (int k = 0; k < 2000 && b.On; k++) { if (push && b.Push()) pushes++; sim.Advance(0.1); }
                if (push) Assert.AreEqual(DerbyBoard.Pushes, pushes);
                return b.Last.Order[0].Finished;
            }
            Assert.Less(Time(true), Time(false) - 0.5f);
        }

        [Test]
        public void ARacerThatLeaves_OrACallOff_EndsTheRaceCleanly()
        {
            var w = Tank();
            Straight(w);
            var b = w.Derby;
            var sim = SimulationFactory.CreateDefault(w);
            int id = Racer(w);
            Assert.IsTrue(b.Enter(w, id, RaceTactic.Steady, false, out _));
            sim.Advance(0.25);
            b.CallOff(w);
            Assert.IsFalse(b.On);
            Assert.AreEqual(0, b.RacingId);
            Assert.AreEqual(0, b.Rivals.Count);
            Assert.IsNull(b.Last);
            Assert.IsTrue(b.Enter(w, id, RaceTactic.Steady, false, out string why), why);
            w.Agents.RemoveAt(w.Agents.IndexOf(id));
            sim.Advance(0.25);
            Assert.IsFalse(b.On);
            Assert.AreEqual(0, b.Races);
        }

        [Test]
        public void ChangingTheTankDuringARace_DoesNotBreakIt()
        {
            var w = Tank();
            Straight(w);
            Assert.IsTrue(w.Derby.Enter(w, Racer(w), RaceTactic.Steady, false, out _));
            var ids = new List<int>();
            foreach (var p in w.Parts.All) ids.Add(p.Id);
            foreach (int id in ids) w.Parts.Remove(id);
            RunRace(w);
            Assert.IsNotNull(w.Derby.Last);
        }

        [Test]
        public void Racers_MoveSmoothly()
        {
            var w = Tank();
            Put(w, PartKind.RaceFlag, -6f, 0f);
            Put(w, PartKind.RaceFlag, 2f, 0f);
            Put(w, PartKind.RaceFlag, 0f, 4f);
            var b = w.Derby;
            Assert.IsTrue(b.Enter(w, Racer(w), RaceTactic.Steady, false, out _));
            var sim = new SimulationLoop(w);
            sim.AddSystem(new MovementSystem());
            sim.AddSystem(new DerbySystem());
            for (int k = 0; k < 6000 && b.On; k++)
            {
                sim.Advance(1.0 / MovementSystem.Rate);
                if (!b.Started) continue;
                foreach (var a in new[] { b.Rivals, w.Agents })
                    for (int i = 0; i < a.Count; i++)
                    {
                        if (a == w.Agents && a.Id[i] != b.RacingId) continue;
                        float dx = a.PosX[i] - a.PrevX[i], dz = a.PosZ[i] - a.PrevZ[i];
                        Assert.Less(Math.Sqrt(dx * dx + dz * dz), 0.15, "no jumps");
                    }
            }
            Assert.IsFalse(b.On);
        }

        [Test]
        public void Save_KeepsCupsAndTraining_ButNotARaceThatIsOn()
        {
            var w = Tank();
            Straight(w);
            var b = w.Derby;
            int id = Racer(w);
            Learnt(w, id, 10f, 4f);
            b.Train(w, id, (int)RaceSkill.Climb, out _);
            b.CupsWon = 3;
            b.Races = 7;
            b.Points = 9;
            Assert.IsTrue(b.Enter(w, id, RaceTactic.Steady, true, out string why), why);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(3, back.Derby.CupsWon);
            Assert.AreEqual(7, back.Derby.Races);
            Assert.AreEqual(9, back.Derby.Points);
            w.Goals.CountBonus(w);
            Assert.AreEqual(w.Goals.BonusPoints, back.Goals.BonusPoints);
            var f = back.Derby.Find(id);
            Assert.AreEqual((int)RaceSkill.Climb, f.Focus);
            Assert.AreEqual(10f, f.Learnt[(int)RaceSkill.Sprint]);
            Assert.AreEqual(4f, f.Learnt[(int)RaceSkill.Stamina]);
            Assert.IsFalse(back.Derby.On);
            Assert.AreEqual(3, back.Derby.Course(back).Flags.Count);
        }
    }
}
