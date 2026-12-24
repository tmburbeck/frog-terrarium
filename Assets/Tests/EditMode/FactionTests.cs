using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Alternative reality, stage 3: families, factions, meetings, feuds and talks.</summary>
    public class FactionTests
    {
        /// <summary>An awakened tank in the culture stage with sparked frogs of two species (or one, with none of the second).</summary>
        private static World Tank(int first = 8, int second = 8, byte stage = 2, ulong seed = 41)
        {
            var w = World.CreateStarterTank(seed, 0, 0);
            AwakeningState.Start(w);
            w.Awakening.Dismiss();
            w.Awakening.Leaps = 1;
            w.Awakening.Stage = stage;
            for (int k = 0; k < first + second; k++) AddFrog(w, (byte)(k < first ? 0 : 1), k * 0.3f - 2f);
            return w;
        }

        private static int AddFrog(World w, byte species, float x, bool spark = true)
        {
            int i = w.AddFrog(x, 1f, species, w.Agents.Count % 2 == 0 ? Sex.Female : Sex.Male);
            var g = w.Agents.Genes[i];
            g.Boldness = 0.5f;
            if (spark) g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 1);
            w.Agents.Genes[i] = g;
            return w.Agents.Id[i];
        }

        /// <summary>A tank with two founded factions, ten metres apart unless told otherwise.</summary>
        private static World TwoFactions(out Faction a, out Faction b)
        {
            var w = Tank(stage: 3);
            w.Factions.Step(w, 1f);
            var known = w.Factions.Known;
            Assert.AreEqual(2, known.Count);
            a = known[0]; b = known[1];
            a.Value = FactionValue.Making; b.Value = FactionValue.Feasting;
            a.X = -5f; b.X = 5f; a.Z = b.Z = 0f;
            return w;
        }

        /// <summary>Puts every delegate in its place and lets the meeting run to its end.</summary>
        private static void PlayMeeting(World w)
        {
            var f = w.Factions;
            Assert.IsNotNull(f.Meeting);
            for (int s = 0; s < 200 && f.Meeting != null; s++)
            {
                for (int i = 0; i < w.Agents.Count; i++)
                    if (f.PlaceFor(w.Agents.Id[i], out float x, out float z, out _, out _)) { w.Agents.PosX[i] = x; w.Agents.PosZ[i] = z; }
                f.Step(w, 1f);
            }
            Assert.IsNull(f.Meeting);
        }

        private static void Play(World w, int seconds)
        {
            var sim = SimulationFactory.CreateDefault(w);
            var a = w.Agents;
            for (int s = 0; s < seconds; s++)
            {
                if (s % 30 == 0)
                {
                    w.Dirt = 0f;
                    for (int i = 0; i < a.Count; i++) { a.Hunger[i] = 0f; a.Thirst[i] = 0f; a.Fatigue[i] = 0f; a.Stress[i] = 0f; }
                }
                for (int k = 0; k < 4; k++) sim.Advance(0.25);
            }
        }

        [Test]
        public void AnOrdinaryTank_HasNoFactions()
        {
            var w = Tank();
            w.Awakening.On = false;
            w.Factions.Step(w, 1f);
            Assert.IsTrue(w.Factions.Blank);
        }

        [Test]
        public void TwoFamiliesOfSix_OpenTheStage()
        {
            var w = Tank(6, 5);
            w.Factions.Step(w, 1f);
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(2, w.Awakening.Stage);
            Assert.AreEqual(5f / 6f, w.Factions.Progress(), 1e-4f);
            AddFrog(w, 1, 0f);
            w.Factions.Step(w, 1f);
            w.Awakening.Step(w, 1f);
            Assert.AreEqual(3, w.Awakening.Stage);
            Assert.IsTrue(w.Awakening.Seen(AwakeningCard.FactionsReady));
            w.Factions.Step(w, 1f);
            var known = w.Factions.Known;
            Assert.AreEqual(2, known.Count);
            Assert.AreNotEqual(known[0].Name, known[1].Name);
            Assert.AreNotEqual(known[0].Hue, known[1].Hue);
            foreach (var f in known)
            {
                Assert.AreEqual(FactionRole.Leader, w.Factions.RoleOf(f.Leader));
                Assert.AreEqual(2, f.Elders.Count);
                Assert.IsFalse(w.Terrain.IsWater(f.X, f.Z));
            }
        }

        [Test]
        public void AFamilyOnItsOwn_SplitsInTwoAtTwelve()
        {
            var w = Tank(11, 0);
            w.Factions.Step(w, 1f);
            Assert.AreEqual(1, w.Factions.All.Count);
            AddFrog(w, 0, 0f);
            w.Factions.Step(w, 1f);
            Assert.AreEqual(2, w.Factions.All.Count);
            Assert.AreEqual(6, w.Factions.All[0].Size);
            Assert.AreEqual(6, w.Factions.All[1].Size);
            Assert.AreEqual(1f, w.Factions.Progress());
        }

        [Test]
        public void TheYoung_JoinTheirMothersFamily_OrTheirFathers()
        {
            var w = TwoFactions(out var a, out var b);
            var s = w.Agents;
            int plain = AddFrog(w, 2, 0f, spark: false);
            int child = AddFrog(w, 0, 0f), other = AddFrog(w, 0, 0f);
            s.MotherId[s.IndexOf(child)] = b.Leader; s.FatherId[s.IndexOf(child)] = a.Leader;
            s.MotherId[s.IndexOf(other)] = plain; s.FatherId[s.IndexOf(other)] = b.Leader;
            w.Factions.Step(w, 1f);
            Assert.AreSame(b, w.Factions.Of(child));
            Assert.AreSame(b, w.Factions.Of(other));
            Assert.IsNull(w.Factions.Of(plain), "no Spark, no faction");
            Assert.IsTrue(w.Factions.Reasons(w, a, b).Exists(r => r.Text.Contains("a parent on each side")));
        }

        [Test]
        public void WhenALeaderGoes_AnotherTakesOver_AndAnEmptyFactionEnds()
        {
            var w = TwoFactions(out var a, out var b);
            int old = a.Leader;
            w.Agents.RemoveAt(w.Agents.IndexOf(old));
            w.Factions.Step(w, 1f);
            Assert.AreNotEqual(old, a.Leader);
            Assert.AreSame(a, w.Factions.Of(a.Leader));
            w.Factions.Bond(a.Id, b.Id);
            foreach (int id in new List<int>(w.Factions.FamilyOf.Keys)) if (w.Factions.FamilyOf[id] == a.Id) w.Agents.RemoveAt(w.Agents.IndexOf(id));
            w.Factions.Step(w, 1f);
            Assert.IsNull(w.Factions.Find(a.Id));
            Assert.AreEqual(0, w.Factions.Bonds.Count);
        }

        [Test]
        public void Ground_AndFences_ChangeHowTheyGetOn()
        {
            var w = TwoFactions(out var a, out var b);
            float Sum() { float s = 0f; foreach (var r in w.Factions.Reasons(w, a, b)) s += r.Value; return s; }
            float apart = Sum();
            a.X = -0.5f; b.X = 0.5f;
            float close = Sum();
            var fence = w.Parts.Place(new PlacedPart { Kind = PartKind.PicketFence, X = 0f, Z = 0f, Rotation = 90f }, w.Terrain, out string why);
            Assert.IsNotNull(fence, why);
            float fenced = Sum();
            Assert.Greater(apart, 0f);
            Assert.Less(close, 0f);
            Assert.Greater(fenced, close + 3f);
            Assert.Less(fenced, apart);
        }

        [Test]
        public void BadNeighbours_Feud_AndTalksSettleIt()
        {
            var w = TwoFactions(out var a, out var b);
            w.Economy.Enabled = true;
            w.Economy.Money = 100;
            var s = w.Factions;
            a.X = -0.3f; b.X = 0.3f;
            a.Value = FactionValue.Feasting; b.Value = FactionValue.Strength;
            var bond = s.Bond(a.Id, b.Id);
            for (int k = 0; k < 20 && !bond.Feud; k++) { s.NextMeeting = 0f; s.Step(w, 1f); PlayMeeting(w); }
            Assert.IsTrue(bond.Feud);
            s.NextMeeting = 0f; s.Step(w, 1f);
            Assert.AreEqual(MeetingKind.StandOff, s.Meeting.Kind);
            PlayMeeting(w);
            Assert.AreNotEqual(a.Reach, b.Reach);
            for (int i = 0; i < w.Agents.Count; i++) Assert.LessOrEqual(w.Agents.Stress[i], FactionState.StressCap);

            b.Value = FactionValue.Feasting;
            bond.Standing = FactionState.FeudAt;
            Assert.IsTrue(s.StartTalks(w, a, b, TalkKind.SharedFeast, out string why), why);
            Assert.AreEqual(70, w.Economy.Money, 0.01);
            Assert.IsFalse(s.StartTalks(w, a, b, TalkKind.Games, out _), "one meeting at a time");
            PlayMeeting(w);
            Assert.IsFalse(bond.Feud, "two feasting factions make up over one good meal");
            Assert.AreEqual(1, s.Settled);
            Assert.AreEqual(FactionState.SettlePoints, w.Goals.BonusPoints);
            Assert.Greater(w.Economy.Money, 70);
            Assert.IsFalse(s.StartTalks(w, a, b, TalkKind.Games, out _), "a rest in between");
        }

        [Test]
        public void GoodNeighbours_BecomeAllies_AndThePointsComeOnce()
        {
            var w = TwoFactions(out var a, out var b);
            b.Value = a.Value;
            var s = w.Factions;
            var bond = s.Bond(a.Id, b.Id);
            for (int k = 0; k < 40 && !bond.Allied; k++) { s.NextMeeting = 0f; s.Step(w, 1f); PlayMeeting(w); }
            Assert.IsTrue(bond.Allied);
            Assert.AreEqual(FactionState.AllyPoints, s.Points);
            Assert.AreEqual(s.Meetings, bond.Met);
        }

        [Test]
        public void TalksNobodyComesTo_GiveTheMoneyBack()
        {
            var w = TwoFactions(out var a, out var b);
            w.Economy.Enabled = true;
            w.Economy.Money = 100;
            var s = w.Factions;
            Assert.IsTrue(s.StartTalks(w, a, b, TalkKind.SharedFeast, out string why), why);
            for (int i = 0; i < w.Agents.Count; i++) w.Agents.PosX[i] = -9f;
            for (int k = 0; k < FactionState.MeetGiveUp + 2 && s.Meeting != null; k++) s.Step(w, 1f);
            Assert.IsNull(s.Meeting);
            Assert.AreEqual(100, w.Economy.Money, 0.01);
            Assert.AreEqual(0, s.Meetings);
            Assert.AreEqual("", s.TalkProblem(w, TalkKind.Games));
        }

        [Test]
        public void ThePlayer_RenamesRecoloursAndMovesAFaction()
        {
            var w = TwoFactions(out var a, out var b);
            Assert.IsTrue(FactionState.Rename(a, "  The Pond Lords  "));
            Assert.AreEqual("The Pond Lords", a.Name);
            Assert.IsFalse(FactionState.Rename(a, "   "));
            FactionState.Rename(a, new string('x', 60));
            Assert.AreEqual(FactionState.MaxNameLength, a.Name.Length);
            for (int k = 0; k < 10; k++)
            {
                float was = a.Hue;
                w.Factions.NextColour(a);
                Assert.AreNotEqual(was, a.Hue);
                Assert.AreNotEqual(b.Hue, a.Hue);
            }
            Assert.IsTrue(w.Factions.MoveGround(w, a, 500f, a.Z, out string why), why);
            Assert.Less(a.X, w.HalfSizeX);
        }

        [Test]
        public void InTheRealSimulation_TheyStayOnTheirGroundAndMeet()
        {
            var w = TwoFactions(out var a, out var b);
            Play(w, 20 * 60);
            Assert.GreaterOrEqual(w.Factions.Meetings, 2);
            float own = 0f, others = 0f;
            foreach (var kv in w.Factions.FamilyOf)
            {
                int i = w.Agents.IndexOf(kv.Key);
                var home = w.Factions.Of(kv.Key);
                if (i < 0 || home == null) continue;
                var away = home == a ? b : a;
                own += System.Math.Abs(w.Agents.PosX[i] - home.X);
                others += System.Math.Abs(w.Agents.PosX[i] - away.X);
            }
            Assert.Less(own, others, "nearer to their own ground");
        }

        [Test]
        public void FactionsSaveAndLoad_AndPlayOnTheSame()
        {
            var w = TwoFactions(out var a, out var b);
            Assert.IsTrue(w.Factions.StartTalks(w, a, b, TalkKind.NightWalk, out string why), why);
            byte[] bytes = SaveSystem.ToBytes(w);
            var copy = SaveSystem.FromBytes(bytes);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(copy));
            Assert.AreEqual(a.Size, copy.Factions.All[0].Size, "counted again after loading");
            for (int k = 0; k < 600; k++) { w.Factions.Step(w, 1f); copy.Factions.Step(copy, 1f); }
            CollectionAssert.AreEqual(SaveSystem.ToBytes(w), SaveSystem.ToBytes(copy));
        }

        [Test]
        public void TheStripes_ShowTheRole_AndSitOnTheBack()
        {
            Assert.AreEqual(0, FactionMarks.Of(FactionRole.None).Length);
            Assert.AreEqual(FactionMarks.PerStripe, FactionMarks.Of(FactionRole.Member).Length);
            Assert.AreEqual(2 * FactionMarks.PerStripe, FactionMarks.Of(FactionRole.Elder).Length);
            Assert.AreEqual(3 * FactionMarks.PerStripe, FactionMarks.Of(FactionRole.Leader).Length);
            // The middle of each piece lies on the body's skin: not buried, not floating.
            var body = FrogShapes.Body(60, 90).Positions;
            foreach (var p in FactionMarks.Of(FactionRole.Leader))
            {
                float best = 1f;
                foreach (var q in body)
                {
                    float dx = p.At.X - q.X, dy = p.At.Y - q.Y, dz = p.At.Z - q.Z;
                    best = System.Math.Min(best, dx * dx + dy * dy + dz * dz);
                }
                Assert.Less(System.Math.Sqrt(best), 0.035);
            }
        }
    }
}
