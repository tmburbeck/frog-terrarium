using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Expeditions (Phase 9, part 3): planning, deciding at stops, and unpacking.</summary>
    public class ExpeditionTests
    {
        private static World Tank(bool money = false)
        {
            var w = World.CreateStarterTank(7, 6, 10);
            if (money) { w.Economy.StartMoneyMode(); w.Economy.Earn(5000); }
            return w;
        }

        private static void Walk(World w)
        {
            for (int k = 0; k < 60 && w.Expeditions.Out != null && !w.Expeditions.Out.Waiting; k++) w.Expeditions.Update(w, 1f);
        }

        /// <summary>A whole trip, always by one trail.</summary>
        private static void Travel(World w, int place, FindKind look, int range, int trail)
        {
            Assert.IsTrue(w.Expeditions.Leave(w, place, look, range, out string why), why);
            while (w.Expeditions.Out != null)
            {
                Walk(w);
                if (w.Expeditions.Out != null) w.Expeditions.Take(w, trail);
            }
        }

        [Test]
        public void Places_CoverEveryFindOnce_AndNameEveryTrail()
        {
            var parts = new System.Collections.Generic.HashSet<PartKind>();
            foreach (var p in ExpeditionBoard.Places)
            {
                Assert.IsTrue(parts.Add(p.Plant) && parts.Add(p.Curio), p.Name);
                Assert.IsTrue(ExpeditionBoard.IsFind(p.Plant) && ExpeditionBoard.IsFind(p.Curio), p.Name);
                Assert.AreEqual(3, p.Easy.Length);
                Assert.AreEqual(3, p.Hard.Length);
                Assert.Less((int)p.Mutation, Mutations.RandomCount);
                foreach (byte s in p.Species) Assert.Less(s, SpeciesCatalog.Frogs.Length);
            }
            Assert.AreEqual(ExpeditionBoard.LastFind - ExpeditionBoard.FirstFind + 1, parts.Count);
        }

        [Test]
        public void ATrip_WaitsAtAStop_ForAsLongAsThePlayerLikes()
        {
            var w = Tank();
            Assert.IsTrue(w.Expeditions.Leave(w, 0, FindKind.Frog, 0, out _));
            Assert.IsFalse(w.Expeditions.Leave(w, 1, FindKind.Frog, 0, out _), "one at a time");
            Walk(w);
            Assert.IsTrue(w.Expeditions.Out.Waiting);
            for (int k = 0; k < 5000; k++) w.Expeditions.Update(w, 1f);
            Assert.AreEqual(0, w.Expeditions.Out.Stop);
            Assert.IsTrue(w.Expeditions.Out.Waiting);
        }

        [Test]
        public void TurningBack_KeepsThePack_AndTheHardTrailIsRiskier()
        {
            var w = Tank();
            var b = w.Expeditions;
            Assert.IsTrue(b.Leave(w, 2, FindKind.Curio, 2, out _));
            Walk(w);
            Assert.Greater(b.Chance(b.Out.Trails[0]), b.Chance(b.Out.Trails[1]));
            Assert.Greater(b.Out.Trails[1].Rarity, b.Out.Trails[0].Rarity);
            Assert.AreEqual(FindKind.Curio, b.Out.Trails[1].Kind);
            b.Out.Pack.Add(new Find { Kind = FindKind.Curio, Rarity = 1, Place = 2 });
            b.TurnBack();
            Walk(w);
            Assert.IsNull(b.Out);
            Assert.AreEqual(1, b.Home.Count);
            Assert.AreEqual(1, b.TripsDone);
            Assert.IsFalse(b.Leave(w, 0, FindKind.Frog, 0, out _), "unpack first");
        }

        [Test]
        public void Mishaps_CostOnlyTheNewestFind()
        {
            var w = Tank();
            var b = w.Expeditions;
            int frogs = w.FrogCount(), lost = 0, found = 0;
            for (int trip = 0; trip < 40; trip++)
            {
                Assert.IsTrue(b.Leave(w, trip % 5, FindKind.Plant, 2, out _));
                while (b.Out != null)
                {
                    Walk(w);
                    if (b.Out == null) break;
                    int before = b.Out.Pack.Count;
                    var pack = b.Out.Pack;
                    b.Take(w, 1);
                    if (pack.Count > before) found++;
                    else { Assert.AreEqual(System.Math.Max(0, before - 1), pack.Count); lost++; }
                }
                b.Home.Clear();
            }
            Assert.Greater(found, 40);
            Assert.Greater(lost, 20);
            Assert.AreEqual(frogs, w.FrogCount(), "nothing in the tank is touched");
        }

        [Test]
        public void ANewPlant_IsOnlyInTheBuildMenu_OnceFound_InTheSandboxToo()
        {
            var w = Tank();
            var b = w.Expeditions;
            Assert.IsFalse(w.Economy.PartUnlocked(PartKind.Bromeliad));
            StringAssert.Contains("cloud forest", Economy.NeededFor(PartKind.Bromeliad));
            b.Home.Add(new Find { Kind = FindKind.Plant, Rarity = 0, Place = 0 });
            Assert.IsFalse(b.Keep(w, 0, out _), "seeds are for the museum");
            Assert.IsTrue(b.Donate(w, 0, out _));
            b.Home.Add(new Find { Kind = FindKind.Plant, Rarity = 1, Place = 0 });
            b.Home.Add(new Find { Kind = FindKind.Plant, Rarity = 1, Place = 0 });
            int points = w.Goals.Points;
            Assert.IsTrue(b.Keep(w, 0, out _));
            Assert.IsTrue(w.Economy.PartUnlocked(PartKind.Bromeliad));
            Assert.IsFalse(w.Economy.PartUnlocked(PartKind.Amber));
            Assert.AreEqual(points + ExpeditionBoard.PointsPerPart, w.Goals.Points);
            Assert.IsFalse(b.Keep(w, 0, out _), "already known");
        }

        [Test]
        public void WildFrogs_BringThePlacesGenes_IfThereIsRoom()
        {
            var w = Tank();
            var b = w.Expeditions;
            for (byte rarity = 0; rarity < 3; rarity++) b.Home.Add(new Find { Kind = FindKind.Frog, Rarity = rarity, Place = 3, Species = 1, Sex = Sex.Female });
            w.BreedingLimit = w.FrogCount();
            Assert.IsFalse(b.Keep(w, 0, out string full));
            Assert.IsNotEmpty(full);
            Assert.AreEqual(3, b.Home.Count, "it waits until there is room");
            w.BreedingLimit = 0;
            int[] copies = { 1, 2, 1 };
            for (int k = 0; k < 3; k++)
            {
                Assert.IsTrue(b.Keep(w, 0, out string why), why);
                var g = w.Agents.Genes[w.Agents.Count - 1];
                Assert.AreEqual(copies[k], Morphs.Copies(g.Morphs, Morph.Powder));
                Assert.AreEqual(k == 2, Mutations.Shows(g.Visible, Mutation.Blue));
                Assert.AreEqual(1, w.Agents.Species[w.Agents.Count - 1]);
            }
        }

        [Test]
        public void Money_ATripCostsMoreThanTheMuseumPays()
        {
            var w = Tank(true);
            for (int range = 0; range < 3; range++)
                for (int trail = 0; trail < 2; trail++)
                {
                    double start = w.Economy.Money;
                    for (int n = 0; n < 30; n++)
                    {
                        Travel(w, n % 5, FindKind.Curio, range, trail);
                        while (w.Expeditions.Home.Count > 0) w.Expeditions.Donate(w, 0, out _);
                        w.Economy.Earn(0);
                    }
                    Assert.Less(w.Economy.Money, start, "range " + range + " trail " + trail);
                    w.Economy.Earn(20000);
                }
            w.Economy.Money = 1;
            Assert.IsFalse(w.Expeditions.Leave(w, 0, FindKind.Frog, 0, out string why));
            Assert.IsNotEmpty(why);
            Assert.IsNull(w.Expeditions.Out);
        }

        [Test]
        public void Goals_CountFindsFromThePick_AndDiscoveries()
        {
            var w = Tank();
            w.Expeditions.FindsHome = 5;
            w.Goals.Offers[1].Clear();
            w.Goals.Offers[1].Add(new TankGoal { Kind = TankGoalKind.BringHome, Target = 3 });
            Assert.IsTrue(w.Goals.Pick(w, GoalSize.Session, 0));
            Assert.AreEqual(0f, w.Goals.Active[1].Progress);
            Assert.IsFalse(w.Goals.Active[1].NeedsAwakening);
            w.Expeditions.FindsHome = 7;
            w.Goals.Update(w, 1f);
            Assert.AreEqual(2f, w.Goals.Active[1].Progress);
            w.Expeditions.FindsHome = 8;
            w.Goals.Update(w, 1f);
            Assert.AreEqual(1, w.Goals.Finished[1]);
            w.Economy.LearnPart(PartKind.Geode);
            Assert.AreEqual(1f, GoalBoard.Measure(w, new TankGoal { Kind = TankGoalKind.Explorer, Target = 3 }));
        }

        [Test]
        public void TheWholeGame_RunsATrip_AndASaveKeepsIt()
        {
            var w = Tank();
            var sim = SimulationFactory.CreateDefault(w);
            Assert.IsTrue(w.Expeditions.Leave(w, 4, FindKind.Curio, 2, out _));
            for (int k = 0; k < 4 * 50; k++) sim.Advance(0.25);
            Assert.IsTrue(w.Expeditions.Out.Waiting);
            w.Expeditions.Out.Pack.Add(new Find { Kind = FindKind.Curio, Rarity = 2, Place = 4 });
            w.Economy.LearnPart(PartKind.Geode);
            w.Goals.CountBonus(w);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            var t = back.Expeditions.Out;
            Assert.AreEqual(4, t.Place);
            Assert.AreEqual(2, t.Trails.Count);
            Assert.AreEqual(PartKind.Geode, t.Pack[0].Part);
            Assert.AreEqual(w.Goals.Points, back.Goals.Points);
            CollectionAssert.AreEqual(SaveSystem.ToBytes(w), SaveSystem.ToBytes(back));
            // The trip carries on as if nothing had happened, luck included.
            Assert.AreEqual(w.Expeditions.Take(w, 1), back.Expeditions.Take(back, 1));
        }

        [Test]
        public void DamagedTrips_AreRefused()
        {
            var w = Tank();
            Assert.IsTrue(w.Expeditions.Leave(w, 1, FindKind.Frog, 0, out _));
            w.Expeditions.Out.Place = 9;
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(SaveSystem.ToBytes(w)));
            w.Expeditions.Out.Place = 1;
            w.Expeditions.Home.Add(new Find { Species = 200 });
            Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(SaveSystem.ToBytes(w)));
        }

        [Test]
        public void FindShapes_FillTheirBoxes_AndDiffer()
        {
            for (var kind = ExpeditionBoard.FirstFind; kind <= ExpeditionBoard.LastFind; kind++)
            {
                var info = Parts.Info(kind);
                Assert.AreEqual(kind, info.Kind);
                Assert.IsTrue(NatureShapes.IsNatural(kind));
                for (int v = 0; v < NatureShapes.Variants; v++)
                {
                    var m = NatureShapes.Build(kind, v);
                    m.Bounds(out var min, out var max);
                    string name = kind + " variant " + v;
                    Assert.Less(m.TriangleCount, 4500, name);
                    Assert.Greater(min.Y, -0.03f, name);
                    Assert.Less(max.Y, info.SizeY * 1.1f, name);
                    Assert.Greater(max.Y, info.SizeY * 0.6f, name);
                    Assert.Less(max.X - min.X, info.SizeX * 1.2f, name);
                    Assert.Less(max.Z - min.Z, info.SizeZ * 1.3f, name);
                    foreach (var p in m.Positions) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z), name);
                }
            }
        }
    }
}
