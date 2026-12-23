using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Trouble to prepare for (Phase 9, part 4).</summary>
    public class TroubleTests
    {
        private static World Tank(bool money = false)
        {
            var w = World.CreateStarterTank(77, 10, 30);
            if (money) { w.Economy.StartMoneyMode(); w.Economy.Money = 5000; }
            return w;
        }

        private static void Run(SimulationLoop sim, float seconds)
        {
            for (int k = 0; k < seconds * 4; k++) sim.Advance(0.25);
        }

        [Test]
        public void Table_IsComplete()
        {
            Assert.AreEqual(TroubleBoard.Kinds, TroubleBoard.All.Length);
            foreach (var t in TroubleBoard.All)
            {
                Assert.GreaterOrEqual(t.Checks.Length, TroubleBoard.NeedsEach, t.Name);
                Assert.AreEqual(TroubleBoard.PlansEach, t.Plans.Length, t.Name);
                Assert.AreEqual(0f, t.Plans[0].Price, t.Name + ": the plan it starts with is free");
                foreach (var p in t.Plans) if (p.Price <= 0f) CollectionAssert.Contains(t.Checks, p.LeansOn, p.Name);
                Assert.IsNotEmpty(TroubleBoard.CheckText(new TroubleNeed { Check = t.Checks[0], Target = 2 }));
            }
        }

        [Test]
        public void ItComesAfterAWarning_OneAtATime_AndEveryKindGetsATurn()
        {
            var w = Tank(true);
            var b = w.Troubles;
            var seen = new System.Collections.Generic.HashSet<TroubleKind>();
            for (int n = 0; n < TroubleBoard.Kinds; n++)
            {
                b.Update(w, b.Timer + 1f);
                Assert.IsTrue(b.Warned, "a warning first");
                Assert.IsTrue(seen.Add(b.Kind), "a new kind each time");
                Assert.AreEqual(0f, b.RoomHeat);
                b.Update(w, TroubleBoard.WarningSeconds);
                Assert.IsTrue(b.Running);
                b.Update(w, TroubleBoard.LastsSeconds);
                Assert.IsFalse(b.Here);
                Assert.GreaterOrEqual(b.Timer, 2100f, "a long quiet time on Calm");
            }
        }

        [Test]
        public void Off_StopsItAll_AndSandboxHasNoRival()
        {
            var w = Tank();
            var b = w.Troubles;
            for (int n = 0; n < 12; n++)
            {
                b.Update(w, b.Timer + 1f);
                Assert.AreNotEqual(TroubleKind.RivalStunt, b.Kind);
                b.SitOut(w);
                Assert.IsFalse(b.Here);
            }
            b.Warn(w, TroubleKind.Storm);
            b.Begin(w);
            Assert.IsTrue(b.PowerOut);
            b.SetLevel(w, TroubleLevel.Off);
            Assert.IsFalse(b.PowerOut);
            b.Update(w, 1e6f);
            Assert.IsFalse(b.Here);
            b.SetLevel(w, TroubleLevel.Wild);
            Assert.Greater(b.Timer, 60f, "switching it on doesn't bring it at once");
        }

        [Test]
        public void AStorm_CutsThePower_ThenEverythingIsAsItWas()
        {
            var w = Tank();
            var sim = SimulationFactory.CreateDefault(w);
            Run(sim, 60f);
            foreach (var d in w.Devices.All) if (d.Kind == DeviceKind.Heater) d.Setting = 34f;
            Run(sim, 5f);
            bool Heating() { foreach (var d in w.Devices.All) if (d.Kind == DeviceKind.Heater && d.Active) return true; return false; }
            Assert.IsTrue(Heating());
            float room = w.Environment.AmbientTemperature;
            w.Troubles.Warn(w, TroubleKind.Storm);
            w.Troubles.Begin(w);
            Run(sim, 3f);
            Assert.IsFalse(Heating());
            Run(sim, TroubleBoard.LastsSeconds);
            Assert.IsFalse(w.Troubles.Here);
            Run(sim, 3f);
            Assert.IsTrue(Heating(), "back on by itself");
            Assert.AreEqual(room, w.Environment.AmbientTemperature);

            w.Troubles.Warn(w, TroubleKind.Storm);
            Assert.IsTrue(w.Troubles.PickPlan(w, 2, out _));
            w.Troubles.Begin(w);
            Assert.IsFalse(w.Troubles.PowerOut, "the generator keeps it on");
        }

        [Test]
        public void TheWorstOfIt_LosesNoFrogs()
        {
            foreach (TroubleKind kind in Enum.GetValues(typeof(TroubleKind)))
            {
                var w = Tank(true);
                var sim = SimulationFactory.CreateDefault(w);
                w.Troubles.SetLevel(w, TroubleLevel.Wild);
                for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) w.Agents.Stress[i] = 0.7f;
                w.Troubles.Warn(w, kind);
                w.Troubles.Begin(w);
                Run(sim, TroubleBoard.LastsSeconds + 60f);
                Assert.AreEqual(0, w.Escaped.Count, kind.ToString());
            }
        }

        [Test]
        public void StressStaysBelowEscaping_OnlyWhileThereIsTrouble()
        {
            var w = Tank();
            var b = w.Troubles;
            float at = w.Build.EscapeAt;
            Assert.AreEqual(at, b.CapStress(w, 0.5f, at));
            b.Warn(w, TroubleKind.Heatwave);
            b.Begin(w);
            Assert.Less(b.CapStress(w, 0.5f, at), at);
            Assert.AreEqual(0.2f, b.CapStress(w, 0.5f, 0.2f), "calming down is never held back");
            Assert.AreEqual(0.99f, b.CapStress(w, 0.99f, 1f), 1e-6f);
            b.Update(w, TroubleBoard.LastsSeconds);
            Assert.Less(b.CapStress(w, 0.5f, at), at, "until the room is back to normal");
            b.Update(w, TroubleBoard.SettleSeconds);
            Assert.AreEqual(at, b.CapStress(w, 0.5f, at));
        }

        [Test]
        public void BeingReady_IsWorthBuildingFor()
        {
            var w = Tank();
            var b = w.Troubles;
            b.Warn(w, TroubleKind.Prowler);
            var fence = b.Needs[0];
            Assert.AreEqual(TroubleCheck.Fences, fence.Check);
            Assert.Greater(fence.Target, TroubleBoard.Have(w, TroubleCheck.Fences), "there is always something to build");
            float before = b.ReadyPoints(w);
            int plan = b.PlanWorth(w, 0);
            for (float x = -8f; x < 8f && TroubleBoard.Have(w, TroubleCheck.Fences) < fence.Target; x += 0.5f)
                for (float z = -5f; z < 5f && TroubleBoard.Have(w, TroubleCheck.Fences) < fence.Target; z += 1f)
                    w.Parts.Place(new PlacedPart { Kind = PartKind.Hedge, X = x, Z = z, Scale = 0.5f }, w.Terrain, out _);
            Assert.AreEqual(fence.Target, TroubleBoard.Have(w, TroubleCheck.Fences));
            Assert.Greater(b.PlanWorth(w, 0), plan, "the plan that leans on it is worth more too");
            Assert.Greater(b.ReadyPoints(w), before + 14f);
            Assert.AreEqual(TroubleBoard.PlanPoints, b.PlanWorth(w, 2), "a paid plan always works");
        }

        [Test]
        public void PaidPlans_CostOnce_AndComeBackWhenCalledOff()
        {
            var w = Tank(true);
            var b = w.Troubles;
            b.Warn(w, TroubleKind.Heatwave);
            Assert.IsTrue(b.PickPlan(w, 2, out _));
            Assert.Less(w.Economy.Money, 5000.0);
            double paid = w.Economy.Money;
            Assert.IsTrue(b.PickPlan(w, 2, out _));
            Assert.AreEqual(paid, w.Economy.Money);
            Assert.IsTrue(b.PickPlan(w, 1, out _));
            Assert.AreEqual(5000.0, w.Economy.Money, 1e-3);
            b.PickPlan(w, 2, out _);
            b.SitOut(w);
            Assert.AreEqual(5000.0, w.Economy.Money, 1e-3);
            w.Economy.Money = 0;
            b.Warn(w, TroubleKind.Heatwave);
            Assert.IsFalse(b.PickPlan(w, 2, out string why));
            Assert.IsNotEmpty(why);
            Assert.AreEqual(0, b.Plan);
        }

        [Test]
        public void AGoodScore_Pays_AndFinishesTheGoal()
        {
            var w = Tank(true);
            var b = w.Troubles;
            w.Goals.Active[1] = new TankGoal { Kind = TankGoalKind.Trouble, Target = 2 };
            b.Warn(w, TroubleKind.Storm);
            b.Begin(w);
            b.Ready = 64f;
            for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) { w.Agents.Comfort[i] = 1f; w.Agents.Stress[i] = 0f; }
            double money = w.Economy.Money;
            b.Update(w, TroubleBoard.LastsSeconds);
            Assert.AreEqual(100, b.LastScore);
            Assert.AreEqual(3, b.Stars);
            Assert.Greater(w.Economy.Money, money);
            Assert.AreEqual(1, w.Goals.Finished[1]);
            Assert.GreaterOrEqual(w.Goals.Points, b.Points);

            // Doing badly costs nothing.
            for (int i = 0; i < w.Agents.Count; i++) w.Agents.Comfort[i] = 0f;
            b.Warn(w, TroubleKind.Storm);
            b.Begin(w);
            b.Ready = 5f;
            money = w.Economy.Money;
            float reputation = w.Economy.Reputation;
            b.Update(w, TroubleBoard.LastsSeconds);
            Assert.AreEqual(5, b.LastScore);
            Assert.AreEqual(money, w.Economy.Money);
            Assert.AreEqual(reputation, w.Economy.Reputation);
        }

        [Test]
        public void Saves_KeepTroubleHalfWay_AndRefuseDamage()
        {
            var w = Tank(true);
            var b = w.Troubles;
            b.SetLevel(w, TroubleLevel.Normal);
            b.Warn(w, TroubleKind.BurstPipe);
            b.PickPlan(w, 2, out _);
            b.Begin(w);
            b.Update(w, 10f);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            CollectionAssert.AreEqual(SaveSystem.ToBytes(w), SaveSystem.ToBytes(back));
            Assert.AreEqual(b.RoomDamp, back.Troubles.RoomDamp);
            Assert.Greater(back.Troubles.RoomDamp, 0f);
            b.Plan = 7;
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(SaveSystem.ToBytes(w)));
        }
    }
}
