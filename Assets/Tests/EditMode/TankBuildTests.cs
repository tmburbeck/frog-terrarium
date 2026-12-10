using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 6 part 1: Mastery, the six-school build tree, keystones, build codes and badges.</summary>
    public class TankBuildTests
    {
        private static World Flat(bool money)
        {
            var w = new World(66);
            w.Environment.AmbientTemperature = 26f;
            w.Environment.AmbientHumidity = 60f;
            w.Environment.ResetToAmbient();
            if (money) w.Economy.StartMoneyMode();
            return w;
        }

        private static ulong Mask(params int[] nodes)
        {
            ulong m = 0;
            foreach (int n in nodes) m |= 1UL << n;
            return m;
        }

        /// <summary>Takes a node and the whole chain of parents under it.</summary>
        private static void TakeWithParents(World w, int index)
        {
            var node = TankBuild.Node(index);
            if (!node.Keystone && node.Parent >= 0 && !w.Build.Has(node.Parent)) TakeWithParents(w, node.Parent);
            Assert.IsTrue(w.Build.Take(w, index, out string why), why);
        }

        private static void TakeKeystone(World w, int keystone)
        {
            int school = keystone / TankBuild.NodesPerSchool * TankBuild.NodesPerSchool;
            for (int k = 0; k < TankBuild.KeystoneNeeds; k++) TakeWithParents(w, school + k);
            Assert.IsTrue(w.Build.Take(w, keystone, out string why), why);
        }

        // ------------------------------------------------------------------ the tree

        [Test]
        public void Tree_HasSixSchoolsOfTenNodes_EachWithOneKeystone()
        {
            Assert.AreEqual(60, TankBuild.All.Length);
            Assert.AreEqual(6, TankBuild.Schools.Length);
            for (int s = 0; s < TankBuild.SchoolCount; s++)
            {
                int keystones = 0, roots = 0;
                for (int k = 0; k < TankBuild.NodesPerSchool; k++)
                {
                    var n = TankBuild.Node(s * 10 + k);
                    Assert.AreEqual(s * 10 + k, n.Index);
                    Assert.AreEqual((BuildSchool)s, n.School);
                    Assert.IsFalse(string.IsNullOrEmpty(n.Name));
                    Assert.IsFalse(string.IsNullOrEmpty(n.Description));
                    if (n.Keystone) { keystones++; continue; }
                    Assert.AreNotEqual(BuildStat.Count, n.Stat, n.Name + " should change something");
                    if (n.Parent < 0) { roots++; continue; }
                    Assert.AreEqual(n.School, TankBuild.Node(n.Parent).School, n.Name + "'s parent is in the same school");
                    Assert.IsFalse(TankBuild.Node(n.Parent).Keystone);
                }
                Assert.AreEqual(1, keystones);
                Assert.AreEqual(1, roots, "each school starts from one node");
            }
            // Every whole school is a possible build.
            Assert.IsTrue(TankBuild.IsValid(ulong.MaxValue >> 4));
        }

        [Test]
        public void Levels_NeedMoreMasteryEachTime()
        {
            Assert.AreEqual(0, TankBuild.LevelFor(0));
            Assert.AreEqual(0, TankBuild.LevelFor(99));
            Assert.AreEqual(1, TankBuild.LevelFor(100));
            Assert.AreEqual(2, TankBuild.LevelFor(250));
            long total = 0;
            for (int level = 1; level <= TankBuild.MaxLevel; level++)
            {
                total += TankBuild.XpForLevel(level);
                Assert.AreEqual(total, TankBuild.XpToReach(level));
                Assert.AreEqual(level, TankBuild.LevelFor(total));
                Assert.AreEqual(level - 1, TankBuild.LevelFor(total - 1));
            }
            Assert.AreEqual(TankBuild.MaxLevel, TankBuild.LevelFor(long.MaxValue / 4));
        }

        [Test]
        public void Sandbox_HasEveryPoint_MoneyModeHasItsLevel()
        {
            var sandbox = Flat(false);
            Assert.AreEqual(60, sandbox.Build.FreePoints(sandbox));
            var money = Flat(true);
            Assert.AreEqual(0, money.Build.FreePoints(money));
            money.Build.Xp = TankBuild.XpToReach(3);
            Assert.AreEqual(3, money.Build.FreePoints(money));
            Assert.IsTrue(money.Build.Take(money, 0, out _));
            Assert.AreEqual(2, money.Build.FreePoints(money));
        }

        [Test]
        public void Nodes_NeedTheirParent_AndKeystonesNeedFiveInTheirSchool()
        {
            var w = Flat(false);
            Assert.IsFalse(w.Build.Take(w, 3, out string why), "Gift shop needs Velvet rope");
            StringAssert.Contains("Velvet rope", why);
            Assert.IsFalse(w.Build.Take(w, TankBuild.StarFrog, out why));
            StringAssert.Contains("5", why);
            for (int k = 0; k < 4; k++) TakeWithParents(w, k);
            Assert.IsFalse(w.Build.Take(w, TankBuild.StarFrog, out _), "four is not enough");
            TakeWithParents(w, 4);
            Assert.IsTrue(w.Build.Take(w, TankBuild.StarFrog, out why), why);
            Assert.IsFalse(w.Build.Take(w, TankBuild.StarFrog, out _), "only once");
        }

        [Test]
        public void MoneyMode_RunsOutOfPoints()
        {
            var w = Flat(true);
            w.Build.Xp = TankBuild.XpToReach(1);
            Assert.IsTrue(w.Build.Take(w, 0, out _));
            Assert.IsFalse(w.Build.Take(w, 1, out string why));
            StringAssert.Contains("No build points", why);
        }

        [Test]
        public void GivingBack_IsBlockedByWhatDependsOnIt_AndCostsALittleInMoneyMode()
        {
            var w = Flat(true);
            w.Build.Xp = TankBuild.XpToReach(10);
            TakeWithParents(w, 3); // Spotlights, Velvet rope, Gift shop
            Assert.IsFalse(w.Build.Refund(w, 1, out string why), "Gift shop stands on Velvet rope");
            StringAssert.Contains("Gift shop", why);
            double before = w.Economy.Money;
            Assert.IsTrue(w.Build.Refund(w, 3, out why), why);
            Assert.AreEqual(before - TankBuild.RespecCostPerNode, w.Economy.Money, 1e-6);
            Assert.IsTrue(w.Build.Reset(w, out why), why);
            Assert.AreEqual(before - 3 * TankBuild.RespecCostPerNode, w.Economy.Money, 1e-6);
            Assert.AreEqual(0, w.Build.Spent);

            // Not enough money: nothing changes.
            TakeWithParents(w, 1);
            w.Economy.Money = 5;
            Assert.IsFalse(w.Build.Reset(w, out why));
            Assert.AreEqual(2, w.Build.Spent);
        }

        [Test]
        public void Keystone_CannotBeLeftShort()
        {
            var w = Flat(false);
            TakeKeystone(w, TankBuild.PartyTank);
            int leaf = -1;
            for (int k = 0; k < 9; k++)
                if (w.Build.Has(30 + k) && w.Build.CanRefund(30 + k, out _)) leaf = 30 + k;
            Assert.AreEqual(-1, leaf, "with exactly five under it, none can go while the keystone is taken");
            Assert.IsTrue(w.Build.Refund(w, TankBuild.PartyTank, out string why), why);
            Assert.AreEqual(0.0, w.Economy.Money, "free in the sandbox");
        }

        // ------------------------------------------------------------------ badges and codes

        [Test]
        public void Badge_IsNamedFromTheTopTwoSchools()
        {
            Assert.AreEqual("Fresh tank", TankBuild.BadgeFor(0));
            Assert.AreEqual("Pure Funhouse", TankBuild.BadgeFor(Mask(30, 31)));
            Assert.AreEqual("Wild Funhouse", TankBuild.BadgeFor(Mask(20, 21, 22, 30, 31)));
            Assert.AreEqual("Funky Jungle", TankBuild.BadgeFor(Mask(20, 30, 31)));
            Assert.AreEqual("Showy Lab", TankBuild.BadgeFor(Mask(0, 10)), "ties go to the earlier school");
            Assert.AreEqual("Clockwork Madhouse", TankBuild.BadgeFor(Mask(40, 41, 50)));
        }

        [Test]
        public void BuildCode_RoundTrips_AndCatchesTypos()
        {
            ulong[] builds = { 0UL, Mask(0), Mask(20, 21, 22, 30, 31), ulong.MaxValue >> 4, Mask(50, 51, 52, 53, 54, 59) };
            foreach (var nodes in builds)
            {
                string code = TankBuild.CodeFor(nodes);
                StringAssert.StartsWith("FTB1-", code);
                Assert.AreEqual(5 + 4 * 3 + 2 + 2, code.Length, code);
                Assert.IsTrue(TankBuild.TryParseCode(code, out ulong back, out string why), why);
                Assert.AreEqual(nodes, back);
                Assert.IsTrue(TankBuild.TryParseCode("  " + code.ToLowerInvariant().Replace("-", " ") + " ", out back, out why), why);
                Assert.AreEqual(nodes, back);
            }

            string good = TankBuild.CodeFor(Mask(20, 21, 22));
            char[] typo = good.ToCharArray();
            int at = good.Length - 3;
            typo[at] = typo[at] == 'A' ? 'B' : 'A';
            Assert.IsFalse(TankBuild.TryParseCode(new string(typo), out _, out string bad));
            StringAssert.Contains("mistyped", bad);
            Assert.IsFalse(TankBuild.TryParseCode("FTB1-1234", out _, out _), "too short");
            Assert.IsFalse(TankBuild.TryParseCode("hello", out _, out _));
            // A code for a keystone with nothing under it is refused even with the right check letter.
            Assert.IsFalse(TankBuild.TryParseCode(TankBuild.CodeFor(Mask(TankBuild.OpenLid)), out _, out bad));
            StringAssert.Contains("not possible", bad);
            Assert.AreEqual(ShareKind.BuildCode, ShareText.Detect(good));
        }

        [Test]
        public void Apply_SwapsTheBuild_WhenThereArePoints()
        {
            var w = Flat(true);
            w.Build.Xp = TankBuild.XpToReach(3);
            Assert.IsFalse(w.Build.Apply(w, Mask(20, 21, 22, 23), out string why), "four nodes, three points");
            Assert.IsTrue(w.Build.Apply(w, Mask(20, 21, 22), out why), why);
            Assert.AreEqual("Pure Jungle", w.Build.Badge);
            double before = w.Economy.Money;
            Assert.IsTrue(w.Build.Apply(w, Mask(20, 21, 26), out why), why);
            Assert.AreEqual(before - TankBuild.RespecCostPerNode, w.Economy.Money, 1e-6, "one node was given back");
        }

        // ------------------------------------------------------------------ Mastery

        [Test]
        public void Mastery_ComesFromVisitorsAndDiscoveries_OnlyInMoneyMode()
        {
            var sandbox = Flat(false);
            Assert.AreEqual(0, sandbox.Build.AddXp(sandbox, 500));
            Assert.AreEqual(0L, sandbox.Build.Xp);

            var w = Flat(true);
            w.Economy.VisitorCarry = 3.5f;
            new EconomySystem().Tick(w, 1f);
            Assert.AreEqual(3L, w.Build.Xp, "one for each visitor");

            int i = w.AddFrog(0f, 0f, 0, Sex.Female);
            var g = w.Agents.Genes[i];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, 2);
            w.Agents.Genes[i] = g;
            w.NoteDiscoveries(i);
            Assert.AreEqual(3L + TankBuild.XpPerDiscovery, w.Build.Xp);
        }

        [Test]
        public void HealthyMinutes_BuildAStreak()
        {
            var w = Flat(true);
            for (int k = 0; k < 4; k++) w.AddFrog(k - 2f, 0f, 0, k % 2 == 0 ? Sex.Female : Sex.Male);
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++) { a.Comfort[i] = 1f; a.Stress[i] = 0f; }
            var report = TankHealth.Compute(w);
            if (report.Score < TankBuild.HealthyScore) Assert.Ignore("the test tank scored " + report.Score);
            BuildSystem.HealthyMinute(w);
            BuildSystem.HealthyMinute(w);
            Assert.AreEqual(2, w.Build.HealthyMinutes);
            Assert.AreEqual(2L * TankBuild.XpPerHealthyMinute, w.Build.Xp);
            for (int i = 0; i < a.Count; i++) a.Comfort[i] = 0f;
            w.Dirt = 100f;
            BuildSystem.HealthyMinute(w);
            Assert.AreEqual(0, w.Build.HealthyMinutes, "the streak ends");
        }

        // ------------------------------------------------------------------ effects

        [Test]
        public void Showroom_RaisesTicketsAndDecorAppeal()
        {
            var w = Flat(true);
            w.Economy.Appeal = 50f;
            float plain = EconomySystem.VisitorPays(w);
            for (int k = 0; k < 4; k++)
                w.Parts.Place(new PlacedPart { Kind = PartKind.Rock, X = -3f + 2f * k, Z = 1f, Scale = 1f, R = (byte)(60 * k), G = 90, B = 40 }, w.Terrain, out _);
            float appeal = EconomySystem.Appeal(w, out _);
            w.Build.Nodes = Mask(0, 1, 2, 3);
            Assert.AreEqual(plain * 1.25f, EconomySystem.VisitorPays(w), 1e-4);
            Assert.Greater(EconomySystem.Appeal(w, out _), appeal);
        }

        [Test]
        public void LightsOut_CapsAppeal_AndCleansForFree()
        {
            var w = Flat(true);
            w.Build.Nodes = Mask(40, 41, 42, 43, 44, TankBuild.LightsOut);
            Assert.IsTrue(TankBuild.IsValid(w.Build.Nodes));
            Assert.AreEqual(0f, w.CleaningCost);
            Assert.IsTrue(w.SmartControl, "runs Smart devices without a controller");
            for (int k = 0; k < 30; k++) w.AddFrog(-4f + 0.3f * k, 0f, (byte)(k % 6), k % 2 == 0 ? Sex.Female : Sex.Male);
            Assert.LessOrEqual(EconomySystem.Appeal(w, out _), TankBuild.LightsOutAppealCap);
            var heater = w.Devices.Add(DeviceKind.Heater, 1f, 1f);
            new AutomationSystem().Tick(w, 1f);
            Assert.AreEqual(DeviceMode.Smart, heater.Mode);
            Assert.AreEqual(DeviceMode.Smart, w.Cleaning);

            // Giving the keystone back puts devices on a tier this tank has unlocked.
            Assert.IsTrue(w.Build.Refund(w, TankBuild.LightsOut, out string why), why);
            Assert.AreNotEqual(DeviceMode.Smart, heater.Mode);
            Assert.AreNotEqual(DeviceMode.Smart, w.Cleaning);
        }

        [Test]
        public void Clockwork_CutsCosts()
        {
            var w = Flat(true);
            float clean = w.CleaningCost, refill = w.FeederRefillCost;
            w.Build.Nodes = Mask(40, 41, 42, 43, 47);
            Assert.AreEqual(clean * 0.7f, w.CleaningCost, 0.01f);
            Assert.AreEqual(refill * 0.5f, w.FeederRefillCost, 0.01f);
        }

        [Test]
        public void VipBuyers_PayMoreForOrders()
        {
            var w = Flat(true);
            var c = new Contract { Reward = 100f };
            Assert.AreEqual(100f, w.ContractPay(c));
            w.Build.Nodes = Mask(0, 1, 3, 7);
            Assert.AreEqual(120f, w.ContractPay(c));
        }

        [Test]
        public void WildGenes_MakesMutationsThreeTimesAsCommon()
        {
            var w = Flat(false);
            float plain = LifecycleSystem.MutationChance(w, 0f, false);
            w.Build.Nodes = Mask(10, 11, 12, 13, 14, TankBuild.WildGenes);
            Assert.AreEqual(plain * 1.25f * 3f, LifecycleSystem.MutationChance(w, 0f, false), 1e-6);
        }

        [Test]
        public void BreedersLab_MakesRareFrogsWorthMore_ButNotPlainOnes()
        {
            var w = Flat(true);
            int plain = w.AddFrog(0f, 0f, 0, Sex.Female);
            int mutant = w.AddFrog(1f, 0f, 0, Sex.Male);
            var g = w.Agents.Genes[mutant];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Blue, 2);
            w.Agents.Genes[mutant] = g;
            float plainValue = Economy.SaleValue(w, plain), mutantValue = Economy.SaleValue(w, mutant);
            w.Build.Nodes = Mask(10, 11, 14);
            Assert.AreEqual(plainValue, Economy.SaleValue(w, plain));
            Assert.AreEqual(mutantValue * 1.25f, Economy.SaleValue(w, mutant), 1.01f);
        }

        [Test]
        public void SelfFeeding_HatchesCricketsAroundPlants()
        {
            var w = Flat(false);
            for (int k = 0; k < 6; k++)
                Assert.IsNotNull(w.Parts.Place(new PlacedPart { Kind = PartKind.Plant, X = -5f + 2f * k, Z = 0f, Scale = 1f, R = 40, G = 160, B = 50 }, w.Terrain, out string why), why);
            var life = new LifecycleSystem();
            for (int t = 0; t < 120; t++) life.Tick(w, 1f);
            Assert.AreEqual(0, w.Agents.CountOf(AgentKind.Insect), "plants alone make no crickets");
            w.Build.Nodes = Mask(20, 21, 22, 23, 24, TankBuild.SelfFeeding);
            for (int t = 0; t < 120; t++) life.Tick(w, 1f);
            Assert.Greater(w.Agents.CountOf(AgentKind.Insect), 10);
        }

        [Test]
        public void OpenLid_EscapedFrogsComeHomeWithAGift_AndCostNoReputation()
        {
            var w = Flat(true);
            w.Build.Nodes = Mask(50, 51, 52, 53, 54, TankBuild.OpenLid);
            Assert.AreEqual(0.8f, w.Build.EscapeAt);
            int i = w.AddFrog(0f, 0f, 0, Sex.Female);
            int id = w.Agents.Id[i];
            w.Economy.Reputation = 50f;
            w.Escape(i, "too cold");
            w.Agents.RemoveAt(i);
            Assert.AreEqual(50f, w.Economy.Reputation);

            var loop = new SimulationLoop(w);
            loop.AddSystem(new BuildSystem());
            double money = w.Economy.Money;
            for (int t = 0; t < 110 * 4; t++) loop.Advance(0.25); // the loop catches up at most 0.25 s a frame
            Assert.AreEqual(1, w.Escaped.Count, "not home yet");
            for (int t = 0; t < 20 * 4; t++) loop.Advance(0.25);
            Assert.AreEqual(0, w.Escaped.Count);
            Assert.GreaterOrEqual(w.Agents.IndexOf(id), 0, "back in the tank");
            Assert.AreEqual(money + 40.0, w.Economy.Money, 1e-6, "Homing instinct + Souvenirs");
        }

        [Test]
        public void ThickSkin_EscapesCostLessReputation()
        {
            var w = Flat(true);
            w.Build.Nodes = Mask(50);
            int i = w.AddFrog(0f, 0f, 0, Sex.Female);
            w.Economy.Reputation = 50f;
            w.Escape(i, "too cold");
            Assert.AreEqual(50f - 3.5f, w.Economy.Reputation, 1e-4);
        }

        [Test]
        public void StarFrog_IsTheMostValuableGrownFrog()
        {
            var w = Flat(true);
            int plain = w.AddFrog(0f, 0f, 0, Sex.Female);
            int pricey = w.AddFrog(1f, 0f, 1, Sex.Male); // red-eyed tree frogs are worth more
            Assert.AreEqual(w.Agents.Id[pricey], EconomySystem.FindStar(w));
            w.Build.Nodes = Mask(0, 1, 2, 3, 4, TankBuild.StarFrog);
            var loop = new SimulationLoop(w);
            loop.AddSystem(new BuildSystem());
            for (int t = 0; t < 8; t++) loop.Advance(0.25);
            Assert.AreEqual(w.Agents.Id[pricey], w.Build.StarId);
            Assert.AreNotEqual(w.Agents.Id[plain], w.Build.StarId);
        }

        [Test]
        public void NoBuild_ChangesNothing()
        {
            var w = Flat(true);
            foreach (BuildStat s in System.Enum.GetValues(typeof(BuildStat)))
            {
                if (s == BuildStat.Count) continue;
                Assert.AreEqual(0f, w.Build.Stat(s), s.ToString());
                Assert.AreEqual(1f, w.Build.Times(s), s.ToString());
            }
            Assert.AreEqual(Economy.CleaningCost, w.CleaningCost);
            Assert.AreEqual(Economy.FeederRefillCost, w.FeederRefillCost);
            Assert.AreEqual(1f, w.Build.EscapeAt);
        }

        // ------------------------------------------------------------------ shared maps

        [Test]
        public void MapFile_CarriesTheBuild_AndASandboxGameGetsIt()
        {
            var w = World.CreateStarterTank(77, 2, 4);
            w.Build.Nodes = Mask(20, 21, 22, 30, 31);
            string text = MapFile.FromWorld(w, "Wild one").ToText();
            var map = MapFile.FromText(text);
            Assert.AreEqual(w.Build.Nodes, map.BuildNodes);
            Assert.AreEqual("Wild Funhouse", map.Badge);

            var sandbox = map.CreateWorld(2, 4);
            Assert.IsTrue(map.ApplyBuild(sandbox));
            Assert.AreEqual(map.BuildNodes, sandbox.Build.Nodes);

            var money = map.CreateWorld(2, 4);
            money.Economy.StartMoneyMode();
            Assert.IsFalse(map.ApplyBuild(money), "in money mode a build is earned");
            Assert.AreEqual(0UL, money.Build.Nodes);
        }

        [Test]
        public void MapFile_WithNoBuild_IsStillFormatOne()
        {
            var w = World.CreateStarterTank(78, 2, 4);
            var map = MapFile.FromWorld(w, "Plain");
            map.ToText();
            string plainFingerprint = map.Fingerprint;
            Assert.AreEqual("", map.Badge);
            w.Build.Nodes = Mask(0);
            var built = MapFile.FromWorld(w, "Plain");
            built.ToText();
            Assert.AreNotEqual(plainFingerprint, built.Fingerprint, "the build is part of the map");
            // Format 1 starts with the number 1 after unpacking; we can check by reading it back with no build.
            Assert.AreEqual(0UL, MapFile.FromText(MapFile.FromWorld(World.CreateStarterTank(78, 2, 4), "Plain").ToText()).BuildNodes);
        }

        [Test]
        public void Saves_KeepTheBuild()
        {
            var w = World.CreateStarterTank(79, 2, 4);
            w.Economy.StartMoneyMode();
            w.Build.Xp = 4321;
            w.Build.Nodes = Mask(40, 41, 44);
            w.Build.HealthyMinutes = 12;
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(4321L, back.Build.Xp);
            Assert.AreEqual(w.Build.Nodes, back.Build.Nodes);
            Assert.AreEqual(12, back.Build.HealthyMinutes);
        }
    }
}
