using System;
using System.Linq;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Themed landmarks: part 1 ancient wonders, part 2 the Japanese garden, part 3 the Chinese garden, part 4 old churches, part 5 famous landmarks, part 6 the Nordic lands, part 7 the Middle East and North Africa.</summary>
    public class LandmarkTests
    {
        private static readonly PartKind[] Ancient = { PartKind.Pyramid, PartKind.Obelisk, PartKind.FrogSphinx, PartKind.SteppedTemple, PartKind.BallCourt };
        private static readonly PartKind[] Japanese = { PartKind.Pagoda, PartKind.ToriiGate, PartKind.MoonBridge, PartKind.StoneLantern, PartKind.TeaHouse };
        private static readonly PartKind[] Chinese = { PartKind.Pavilion, PartKind.MoonGate, PartKind.ZigzagBridge, PartKind.GreatWall, PartKind.Watchtower };
        private static readonly PartKind[] Churches = { PartKind.GothicChapel, PartKind.OnionChurch, PartKind.BellTower, PartKind.Cloister };
        private static readonly PartKind[] Famous = { PartKind.LeaningTower, PartKind.LatticeTower, PartKind.ClockTower, PartKind.StandingStones, PartKind.ArenaRuin };
        private static readonly PartKind[] Nordic = { PartKind.StaveChurch, PartKind.Longhouse, PartKind.Longship, PartKind.RuneStone, PartKind.FishingCabin };
        private static readonly PartKind[] MiddleEast = { PartKind.DomedPalace, PartKind.Minaret, PartKind.CourtyardFountain, PartKind.SoukStall, PartKind.DesertTent, PartKind.Windcatcher };
        private static readonly PartKind[] LatinAmerica = { PartKind.MissionChurch, PartKind.Hacienda, PartKind.PapelPicado, PartKind.AndeanTerraces };
        private static readonly PartKind[] Africa = { PartKind.StoneEnclosure, PartKind.ThatchedHut, PartKind.PaintedWall, PartKind.BaobabTreeHouse };
        private static readonly PartKind[] SouthAsia = { PartKind.ChhatriPalace, PartKind.Stepwell, PartKind.StiltHouse, PartKind.TempleTower };
        private static readonly PartKind[] EuropePacific = { PartKind.DutchWindmill, PartKind.SwissChalet, PartKind.GreekChapel, PartKind.VenetianBridge, PartKind.MoaiHeads, PartKind.OverwaterHut };
        private static readonly PartKind[] FrontierTown = { PartKind.Saloon, PartKind.GeneralStore, PartKind.WaterTower, PartKind.HitchingRail, PartKind.FrontierChapel };
        private static readonly PartKind[] OpenRange = { PartKind.Saguaro, PartKind.Tumbleweeds, PartKind.CoveredWagon, PartKind.MineEntrance, PartKind.WindPump, PartKind.LogCabin, PartKind.Campfire };

        private static World Flat(ulong seed = 5)
        {
            var w = new World(seed);
            w.Environment.AmbientTemperature = 26f;
            w.Environment.AmbientHumidity = 60f;
            w.Environment.ResetToAmbient();
            return w;
        }

        private static PlacedPart Place(World w, PartKind kind, float x, float z)
        {
            var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = 200, G = 180, B = 140 }, w.Terrain, out string why);
            Assert.IsNotNull(p, why);
            return p;
        }

        private static void Run(SimulationLoop loop, float seconds)
        {
            int frames = (int)(seconds * 10f);
            for (int k = 0; k < frames; k++) loop.Advance(0.1);
        }

        [Test]
        public void Shapes_FitTheirSizeBoxes_AndStandOnTheGround()
        {
            foreach (var kind in new[] { Ancient, Japanese, Chinese, Churches, Famous, Nordic, MiddleEast, LatinAmerica, Africa, SouthAsia, EuropePacific, FrontierTown, OpenRange }.SelectMany(k => k))
            {
                var info = Parts.Info(kind);
                string name = kind.ToString();
                Assert.IsTrue(MadeShapes.IsMade(kind), name);
                Assert.IsTrue(MadeShapes.IsLandmark(kind), name);
                var m = MadeShapes.Part(kind);
                Assert.Greater(m.TriangleCount, 50, name);
                Assert.Less(m.Positions.Length, 20000, name + " stays light enough for a laptop");
                Assert.AreEqual(m.Positions.Length, m.Tints.Length, name);
                Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name);
                foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, name + " normals are unit length");
                m.Bounds(out var min, out var max);
                Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - 0.03f), name);
                Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + 0.03f), name);
                Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - 0.03f), name);
                Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + 0.03f), name);
                Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.005f), name + " stands on the ground");
                Assert.That(max.Y, Is.InRange(info.SizeY * 0.9f, info.SizeY + 0.04f), name + " is as tall as its size");
            }
        }

        [Test]
        public void MoneyMode_NeedsTheAncientWondersResearch()
        {
            var w = Flat();
            w.Economy.StartMoneyMode();
            foreach (var kind in Ancient)
            {
                Assert.IsFalse(w.Economy.PartUnlocked(kind), kind.ToString());
                Assert.AreEqual("Ancient wonders", Economy.UnlockedBy(kind));
            }
            w.Economy.Researched |= 1u << (int)Research.AncientWonders;
            foreach (var kind in Ancient) Assert.IsTrue(w.Economy.PartUnlocked(kind));
            foreach (var kind in Japanese)
            {
                Assert.IsFalse(w.Economy.PartUnlocked(kind), kind.ToString());
                Assert.AreEqual("Japanese garden", Economy.UnlockedBy(kind));
            }
            w.Economy.Researched |= 1u << (int)Research.JapaneseGarden;
            foreach (var kind in Japanese) Assert.IsTrue(w.Economy.PartUnlocked(kind));
        }

        [Test]
        public void FrogsWalkOverTheMoonBridge_AndThroughTheTorii()
        {
            var w = Flat();
            var bridge = Place(w, PartKind.MoonBridge, 0f, 0f);
            float ground = w.Parts.BaseHeight(bridge, w.Terrain);
            Assert.AreEqual(ground + MadeShapes.MoonEnd + MadeShapes.MoonRise, w.Parts.BridgeTop(w.Terrain, 0f, 0f), 0.01f, "on the top of the hump");
            Assert.Less(w.Parts.BridgeTop(w.Terrain, 0f, -0.78f), ground + 0.25f, "low at the ends");
            Assert.AreEqual(ground + MadeShapes.MoonEnd + MadeShapes.MoonRise, MovementSystem.SurfaceHeight(w, 0f, 0f), 0.01f, "frogs stand on the deck");
            Assert.IsTrue(Parts.Info(PartKind.MoonBridge).Path, "frogs like it as a path");

            var torii = Place(w, PartKind.ToriiGate, 4f, 2f);
            float feet = w.Terrain.HeightAt(torii.X, torii.Z);
            foreach (var body in WalkerBody.All)
            {
                var walker = new Walker { Body = body };
                Assert.IsFalse(walker.Blocked(w.Parts, w.Terrain, torii.X, torii.Z, feet), body.Name + " walks through the middle");
            }
            Assert.IsTrue(Parts.Contains(torii, torii.X + 0.37f, torii.Z), "the posts are inside its footprint");
        }

        [Test]
        public void ChineseGarden_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in Chinese)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("Chinese garden", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.ChineseGarden;
            foreach (var kind in Chinese) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void FrogsWalkTheZigzagBridge_AndHopThroughTheMoonGate()
        {
            var w = Flat();
            var bridge = Place(w, PartKind.ZigzagBridge, 0f, 0f);
            float ground = w.Parts.BaseHeight(bridge, w.Terrain);
            Assert.AreEqual(ground + MadeShapes.ZigzagDeck, MovementSystem.SurfaceHeight(w, 0f, 0f), 0.01f, "frogs stand on the deck");
            Assert.IsTrue(Parts.Info(PartKind.ZigzagBridge).Path, "frogs like it as a path");

            var gate = Place(w, PartKind.MoonGate, 4f, 2f);
            float feet = w.Terrain.HeightAt(gate.X, gate.Z);
            Assert.IsFalse(new Walker { Body = WalkerBody.Frog }.Blocked(w.Parts, w.Terrain, gate.X, gate.Z, feet), "a frog fits through the circle");
            Assert.IsTrue(new Walker { Body = WalkerBody.Builder }.Blocked(w.Parts, w.Terrain, gate.X, gate.Z, feet), "you, the builder, are too tall");
            Assert.IsTrue(new Walker { Body = WalkerBody.Frog }.Blocked(w.Parts, w.Terrain, gate.X + 0.5f, gate.Z, feet), "the wall beside it is solid");
        }

        [Test]
        public void GreatWall_RunsAndMarksTerritory()
        {
            Assert.IsTrue(Runs.Takes(PartKind.GreatWall), "drawn in runs");
            Assert.IsTrue(Runs.Takes(PartKind.MoonGate), "moon gate walls too");
            Assert.IsTrue(PartStore.IsBoundary(PartKind.GreatWall), "a rival behind it is a neighbour");
            Assert.IsFalse(PartStore.IsBoundary(PartKind.MoonGate), "the round doorway lets frogs through");
        }

        [Test]
        public void BoredFrog_ClimbsTheWatchtower()
        {
            var w = Flat();
            Place(w, PartKind.Watchtower, 0f, 1f);
            int i0 = w.AddFrog(-1f, -3f, 0, Sex.Female);
            var g = w.Agents.Genes[i0];
            g.Boldness = 0.9f;
            w.Agents.Genes[i0] = g;
            w.Agents.Play[i0] = 1f;
            int id = w.Agents.Id[i0];
            var loop = SimulationFactory.CreateDefault(w);
            float ground = w.Terrain.HeightAt(0f, 1f), highest = ground;
            for (int s = 0; s < 900 && w.PlayRides[(int)PartKind.Watchtower] == 0; s++)
            {
                var a = w.Agents;
                int i = a.IndexOf(id);
                a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f;
                Run(loop, 0.1f);
                i = a.IndexOf(id);
                if (a.PosY[i] > highest) highest = a.PosY[i];
            }
            Assert.AreEqual(1, w.PlayRides[(int)PartKind.Watchtower], "it went up and came down");
            Assert.Greater(highest, ground + MadeShapes.WatchtowerDeck - 0.05f, "right up to the lookout");
        }

        [Test]
        public void OldChurches_NeedTheirResearch_AndCarryCrosses()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in Churches)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("Old churches", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.OldChurches;
            foreach (var kind in Churches) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
            // The chapel's spire ends in a gold cross: its top is a thin bar standing up over the middle.
            var m = MadeShapes.Part(PartKind.GothicChapel);
            int high = 0;
            float sy = Parts.Info(PartKind.GothicChapel).SizeY;
            for (int k = 0; k < m.Positions.Length; k++)
                if (m.Positions[k].Y > sy - 0.15f) { high++; Assert.Less(System.Math.Abs(m.Positions[k].X), 0.07f, "only the cross stands above the spire"); }
            Assert.Greater(high, 8);
        }

        [Test]
        public void FrogsWalkUnderTheCloister_AndItRuns()
        {
            var w = Flat();
            var c = Place(w, PartKind.Cloister, 3f, 1f);
            float feet = w.Terrain.HeightAt(c.X, c.Z);
            Assert.IsFalse(new Walker { Body = WalkerBody.Frog }.Blocked(w.Parts, w.Terrain, c.X + 0.2f, c.Z, feet), "a frog walks under the arches");
            Assert.IsTrue(new Walker { Body = WalkerBody.Builder }.Blocked(w.Parts, w.Terrain, c.X, c.Z, feet), "you, the builder, are too tall");
            Assert.IsTrue(Runs.Takes(PartKind.Cloister), "drawn in runs");
            Assert.IsTrue(Parts.Info(PartKind.Cloister).Cover, "frogs shelter under it");
        }

        [Test]
        public void BoredFrog_ClimbsUpToTheBell()
        {
            var w = Flat();
            Place(w, PartKind.BellTower, 0f, 1f);
            int i0 = w.AddFrog(-1f, -3f, 0, Sex.Female);
            var g = w.Agents.Genes[i0];
            g.Boldness = 0.9f;
            w.Agents.Genes[i0] = g;
            w.Agents.Play[i0] = 1f;
            int id = w.Agents.Id[i0];
            var loop = SimulationFactory.CreateDefault(w);
            float ground = w.Terrain.HeightAt(0f, 1f), highest = ground;
            for (int s = 0; s < 900 && w.PlayRides[(int)PartKind.BellTower] == 0; s++)
            {
                var a = w.Agents;
                int i = a.IndexOf(id);
                a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f;
                Run(loop, 0.1f);
                i = a.IndexOf(id);
                if (a.PosY[i] > highest) highest = a.PosY[i];
            }
            Assert.AreEqual(1, w.PlayRides[(int)PartKind.BellTower], "it went up and came down");
            Assert.Greater(highest, ground + MadeShapes.BelfryFloor, "right up to the belfry");
        }

        [Test]
        public void FamousLandmarks_NeedTheirResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in Famous)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("Famous landmarks", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.FamousLandmarks;
            foreach (var kind in Famous) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void ClockHands_ShowTheTime()
        {
            MadeShapes.ClockHands(15.5, out float hour, out float minute);
            Assert.AreEqual(105f, hour, 0.01f, "half past three: the hour hand half way from 3 to 4");
            Assert.AreEqual(180f, minute, 0.01f, "the minute hand at six");
            MadeShapes.ClockHands(0.0, out hour, out minute);
            Assert.AreEqual(0f, hour, 0.01f);
            Assert.AreEqual(0f, minute, 0.01f);
            MadeShapes.ClockHands(9.25, out hour, out minute);
            Assert.AreEqual(277.5f, hour, 0.01f);
            Assert.AreEqual(90f, minute, 0.01f, "quarter past: at three");
            float sx = Parts.Info(PartKind.ClockTower).SizeX;
            var m = MadeShapes.Part(PartKind.ClockTower);
            float front = 0f;
            for (int k = 0; k < m.Positions.Length; k++)
                if (System.Math.Abs(m.Positions[k].Y - MadeShapes.ClockY) < MadeShapes.ClockRadius) front = System.Math.Min(front, m.Positions[k].Z);
            Assert.AreEqual(-front, MadeShapes.ClockHandsOut(sx), 0.006f, "the hands turn just in front of the face");
        }

        [Test]
        public void LeaningTower_Leans_AndItsRouteFollowsIt()
        {
            var info = Parts.Info(PartKind.LeaningTower);
            var m = MadeShapes.Part(PartKind.LeaningTower);
            float topX = 0f; int count = 0;
            for (int k = 0; k < m.Positions.Length; k++)
                if (m.Positions[k].Y > info.SizeY - 0.3f) { topX += m.Positions[k].X; count++; }
            Assert.Less(topX / count, -0.1f, "the top hangs out over one side");
            var low = MadeShapes.TowerGalleryPoint(info.SizeZ, info.SizeY, 0, 0);
            var high = MadeShapes.TowerGalleryPoint(info.SizeZ, info.SizeY, 5, 0);
            Assert.Less(high.X, low.X - 0.05f, "higher galleries lean further over");
        }

        [Test]
        public void BoredFrog_RunsLapsOfTheArena()
        {
            var w = Flat();
            Place(w, PartKind.ArenaRuin, 0f, 1.5f);
            int i0 = w.AddFrog(-1f, -3f, 0, Sex.Female);
            var g = w.Agents.Genes[i0];
            g.Boldness = 0.9f;
            w.Agents.Genes[i0] = g;
            w.Agents.Play[i0] = 1f;
            int id = w.Agents.Id[i0];
            var loop = SimulationFactory.CreateDefault(w);
            for (int s = 0; s < 900 && w.PlayRides[(int)PartKind.ArenaRuin] == 0; s++)
            {
                var a = w.Agents;
                int i = a.IndexOf(id);
                a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f;
                Run(loop, 0.1f);
            }
            Assert.AreEqual(1, w.PlayRides[(int)PartKind.ArenaRuin], "it ran its laps and came out");
        }

        [Test]
        public void NordicLands_NeedTheirResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in Nordic)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("World tour: Nordic lands", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.NordicLands;
            foreach (var kind in Nordic) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void Longship_FloatsOnAPond_AndSitsOnDryLand()
        {
            var w = Flat();
            var ship = Place(w, PartKind.Longship, 0f, 0f);
            float ground = w.Terrain.HeightAt(0f, 0f);
            Assert.AreEqual(ground, w.Parts.BaseHeight(ship, w.Terrain), 1e-4f, "beached on dry land");
            // Raise the water over the ground: the ship stays at the water line instead of sinking to the bottom.
            w.Terrain.WaterLevel = ground + 0.3f;
            Assert.AreEqual(w.Terrain.WaterLevel - MadeShapes.LongshipDraught, w.Parts.BaseHeight(ship, w.Terrain), 1e-4f, "afloat, keel just under the water");
        }

        [Test]
        public void MiddleEast_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in MiddleEast)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("World tour: Middle East & North Africa", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.MiddleEast;
            foreach (var kind in MiddleEast) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void ThirstyFrogs_DrinkAtTheCourtyardFountain()
        {
            var w = Flat();
            var f = Place(w, PartKind.CourtyardFountain, 0f, 0f);
            Assert.IsTrue(Parts.Info(PartKind.CourtyardFountain).Drink);
            var xs = new System.Collections.Generic.List<float>(); var zs = new System.Collections.Generic.List<float>();
            w.Parts.DrinkSpots(xs, zs);
            Assert.AreEqual(1, xs.Count, "one drinking spot");
            Assert.IsTrue(w.Parts.DrinkAt(xs[0], zs[0], w.HalfSizeX, w.HalfSizeZ), "frogs can drink there");
            Assert.Greater(Parts.Info(PartKind.Windcatcher).Shade, 0.5f, "the windcatcher cools the air round it");
            _ = f;
        }

        [Test]
        public void LatinAmerica_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in LatinAmerica)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("World tour: Mexico & Latin America", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.LatinAmerica;
            foreach (var kind in LatinAmerica) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void ThirstyFrogs_DrinkAtTheHacienda()
        {
            var w = Flat();
            Place(w, PartKind.Hacienda, 0f, 0f);
            var xs = new System.Collections.Generic.List<float>(); var zs = new System.Collections.Generic.List<float>();
            w.Parts.DrinkSpots(xs, zs);
            Assert.AreEqual(1, xs.Count, "one drinking spot");
            Assert.IsTrue(w.Parts.DrinkAt(xs[0], zs[0], w.HalfSizeX, w.HalfSizeZ), "frogs can drink there");
        }

        [Test]
        public void PapelPicado_IsAStringOfLights()
        {
            var info = Parts.Info(PartKind.PapelPicado);
            Assert.Greater(info.LightRange, 0f, "its bulbs glow at night");
            Assert.IsTrue(Runs.Takes(PartKind.PapelPicado), "drawn in runs");
            Assert.AreEqual(info.SizeX, Runs.Step(PartKind.PapelPicado, 1f), 1e-4f, "hangs pole to pole");
        }

        [Test]
        public void AndeanTerraces_StepUpTheHill()
        {
            var i = Parts.Info(PartKind.AndeanTerraces);
            float lastTop = 0f, lastFront = -i.SizeZ;
            for (int k = 0; k < MadeShapes.TerraceSteps; k++)
            {
                MadeShapes.TerraceAt(i.SizeZ, k, out float top, out float front);
                Assert.Greater(top, lastTop, "each terrace is higher");
                Assert.Greater(front, lastFront, "and further back");
                Assert.Less(top, i.SizeY);
                lastTop = top; lastFront = front;
            }
        }

        [Test]
        public void Africa_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in Africa)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("World tour: Africa", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.Africa;
            foreach (var kind in Africa) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void PaintedWall_IsDrawnInRuns_AndMarksTerritory()
        {
            Assert.IsTrue(Runs.Takes(PartKind.PaintedWall), "drawn in runs");
            Assert.IsTrue(PartStore.IsBoundary(PartKind.PaintedWall), "frogs see it as the edge of a territory");
            Assert.IsTrue(Parts.Info(PartKind.ThatchedHut).Cover, "shy frogs shelter in the hut");
        }

        [Test]
        public void Frogs_ClimbUpToTheBaobabDeck()
        {
            var info = Playground.InfoOf(PartKind.BaobabTreeHouse);
            Assert.IsNotNull(info);
            float top = 0f;
            foreach (var p in info.Route) top = System.Math.Max(top, p.Y);
            Assert.Greater(top, MadeShapes.BaobabDeck, "right up to the deck");
            Assert.Less(MadeShapes.BaobabDeck, Parts.Info(PartKind.BaobabTreeHouse).SizeY);
        }

        [Test]
        public void SouthAsia_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in SouthAsia)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("World tour: South & Southeast Asia", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.SouthAsia;
            foreach (var kind in SouthAsia) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void Frogs_HopDownTheStepwellToTheWater()
        {
            var info = Playground.InfoOf(PartKind.Stepwell);
            float lowest = 1f; int lowestAt = 0;
            for (int k = 1; k < info.Route.Length - 1; k++)
                if (info.Route[k].Y < lowest) { lowest = info.Route[k].Y; lowestAt = k; }
            Assert.AreEqual(MadeShapes.StepwellWater + 0.01f, lowest, 1e-4f, "down to the water");
            Assert.Greater(info.Route[lowestAt].Wait, 0f, "and a drink there");
            for (int k = 0; k < MadeShapes.StepwellFlights; k++)
            {
                MadeShapes.StepwellStep(Parts.Info(PartKind.Stepwell).SizeZ, k, out float top, out _);
                Assert.Less(top, MadeShapes.StepwellRim, "each step is below the rim");
            }
            Assert.IsTrue(Parts.Info(PartKind.Stepwell).Drink);
            Assert.IsTrue(Parts.Info(PartKind.StiltHouse).Cover);
        }

        [Test]
        public void EuropePacific_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in EuropePacific)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("World tour: Europe & the Pacific", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.EuropePacific;
            foreach (var kind in EuropePacific) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void FrogsHopUpAndOverTheVenetianBridge()
        {
            var w = Flat();
            var bridge = Place(w, PartKind.VenetianBridge, 0f, 0f);
            float ground = w.Parts.BaseHeight(bridge, w.Terrain);
            Assert.AreEqual(ground + MadeShapes.VeniceEnd + MadeShapes.VeniceRise, w.Parts.BridgeTop(w.Terrain, 0f, 0f), 0.01f, "on the top step");
            Assert.Less(w.Parts.BridgeTop(w.Terrain, 0f, -0.68f), ground + 0.1f, "low at the ends");
            Assert.AreEqual(ground + MadeShapes.VeniceEnd + MadeShapes.VeniceRise, MovementSystem.SurfaceHeight(w, 0f, 0f), 0.01f, "frogs stand on the steps");
            // The deck goes up in steps, never down, from the end to the middle.
            for (int k = 1; k <= 10; k++)
                Assert.GreaterOrEqual(MadeShapes.VeniceDeck(k / 20f), MadeShapes.VeniceDeck((k - 1) / 20f));
        }

        [Test]
        public void WindmillSails_TurnAndFitTheMill()
        {
            Assert.AreNotEqual(MadeShapes.SailTurn(0), MadeShapes.SailTurn(1.0), "the sails turn");
            Assert.AreEqual(MadeShapes.SailTurn(0), MadeShapes.SailTurn(12.0), 0.01f, "once round every 12 seconds");
            MadeShapes.WindmillSails().Bounds(out var min, out var max);
            var i = Parts.Info(PartKind.DutchWindmill);
            Assert.LessOrEqual(max.X, i.SizeX * 0.5f + 0.03f, "the sails fit inside the mill's footprint");
            Assert.Greater(MadeShapes.MillHubY - MadeShapes.MillSail, 0.1f, "the sails clear the ground");
        }

        [Test]
        public void FrontierTown_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in FrontierTown)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("Wild West: frontier town", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.FrontierTown;
            foreach (var kind in FrontierTown) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
            Assert.IsTrue(Runs.Takes(PartKind.HitchingRail), "hitching rails are drawn in runs along a street");
        }

        [Test]
        public void OpenRange_NeedsItsResearch()
        {
            var e = new Economy { Enabled = true };
            foreach (var kind in OpenRange)
            {
                Assert.IsTrue(MadeShapes.IsLandmark(kind), kind + " is a landmark");
                Assert.IsFalse(e.PartUnlocked(kind), kind + " is locked at first");
                Assert.AreEqual("Wild West: the open range", Economy.UnlockedBy(kind));
            }
            e.Researched |= 1u << (int)Research.OpenRange;
            foreach (var kind in OpenRange) Assert.IsTrue(e.PartUnlocked(kind), kind + " unlocks");
        }

        [Test]
        public void Campfire_LightsAndWarms_ButIsNotDrawnInRuns()
        {
            var info = Parts.Info(PartKind.Campfire);
            Assert.Greater(info.LightRange, 0f, "it lights the ground at night");
            Assert.Greater(info.Warmth, 0f, "it warms the ground round it");
            Assert.IsFalse(Runs.Takes(PartKind.Campfire), "one campfire at a time, not a row of them");
            Assert.IsTrue(Runs.Takes(PartKind.StoneLantern), "other lights still run");
        }

        [Test]
        public void ThirstyFrogs_DrinkAtTheWindPumpTrough()
        {
            var w = Flat();
            Place(w, PartKind.WindPump, 0f, 0f);
            var xs = new System.Collections.Generic.List<float>(); var zs = new System.Collections.Generic.List<float>();
            w.Parts.DrinkSpots(xs, zs);
            Assert.AreEqual(1, xs.Count, "one drinking spot");
            Assert.IsTrue(w.Parts.DrinkAt(xs[0], zs[0], w.HalfSizeX, w.HalfSizeZ), "frogs can drink there");
        }

        [Test]
        public void Tumbleweed_RollsToAndFro_OnItsStrip()
        {
            var i = Parts.Info(PartKind.Tumbleweeds);
            float lo = 0f, hi = 0f;
            for (double t = 0; t < 30; t += 0.1)
            {
                MadeShapes.TumbleweedRoll(t, i.SizeX, out float x, out float y, out float turn);
                Assert.LessOrEqual(Math.Abs(x) + MadeShapes.TumbleR, i.SizeX * 0.5f, "it stays on its strip");
                Assert.GreaterOrEqual(y, MadeShapes.TumbleR - 1e-4f, "it rolls on the ground, not through it");
                Assert.AreEqual(-x / MadeShapes.TumbleR * 180f / (float)Math.PI, turn, 0.01f, "it turns as far as it rolls");
                lo = Math.Min(lo, x); hi = Math.Max(hi, x);
            }
            Assert.Greater(hi - lo, i.SizeX * 0.6f, "it rolls most of the way along");
            MadeShapes.TumbleweedBall().Bounds(out var min, out var max);
            Assert.LessOrEqual(max.X, MadeShapes.TumbleR + 0.01f);
            Assert.GreaterOrEqual(MadeShapes.TumbleZ - MadeShapes.TumbleR, -i.SizeZ * 0.5f, "its line is inside the strip");
        }

        [Test]
        public void PumpWheel_TurnsAndFitsThePump()
        {
            Assert.AreNotEqual(MadeShapes.PumpTurn(0), MadeShapes.PumpTurn(1.0), "the wheel turns");
            MadeShapes.PumpWheelBlades().Bounds(out var min, out var max);
            var i = Parts.Info(PartKind.WindPump);
            Assert.LessOrEqual(max.X, i.SizeX * 0.5f, "the wheel fits inside the pump's footprint");
            Assert.LessOrEqual(MadeShapes.PumpHubY + max.Y, i.SizeY, "and under its height");
        }

        [Test]
        public void EveryLandmarkLamp_GlowsAtNight()
        {
            // A lamp's glow is w = NightGlow + strength: exactly NightGlow would never light up.
            foreach (PartKind kind in Enum.GetValues(typeof(PartKind)))
            {
                if (!MadeShapes.IsLandmark(kind)) continue;
                var m = MadeShapes.Part(kind);
                for (int k = 0; k < m.Positions.Length; k++)
                    if ((int)m.Extras[k * 4] == (int)Surface.Glow && m.Extras[k * 4 + 3] >= MadeShapes.NightGlow)
                        Assert.Greater(m.Extras[k * 4 + 3], MadeShapes.NightGlow + 0.1f, kind + " has a lamp that never lights");
            }
        }

        [Test]
        public void StoneLantern_IsALight()
        {
            var info = Parts.Info(PartKind.StoneLantern);
            Assert.Greater(info.LightRange, 0f);
            Assert.Less(info.LightY, info.SizeY);
            var m = MadeShapes.Part(PartKind.StoneLantern);
            bool glows = false;
            for (int k = 0; k < m.Positions.Length; k++)
                if ((int)m.Extras[k * 4] == (int)Surface.Glow && m.Extras[k * 4 + 3] >= MadeShapes.NightGlow) glows = true;
            Assert.IsTrue(glows, "its windows glow at night");
        }

        [Test]
        public void BoredFrog_HopsUpThePagoda()
        {
            var w = Flat();
            var pagoda = Place(w, PartKind.Pagoda, 0f, 1f);
            int i0 = w.AddFrog(-1f, -4f, 0, Sex.Female);
            var g = w.Agents.Genes[i0];
            g.Boldness = 0.9f;
            w.Agents.Genes[i0] = g;
            w.Agents.Play[i0] = 1f;
            int id = w.Agents.Id[i0];
            var loop = SimulationFactory.CreateDefault(w);
            float ground = w.Terrain.HeightAt(0f, 1f), highest = ground;
            for (int s = 0; s < 900 && w.PlayRides[(int)PartKind.Pagoda] == 0; s++)
            {
                var a = w.Agents;
                int i = a.IndexOf(id);
                a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f;
                Run(loop, 0.1f);
                i = a.IndexOf(id);
                if (a.PosY[i] > highest) highest = a.PosY[i];
            }
            Assert.AreEqual(1, w.PlayRides[(int)PartKind.Pagoda], "it went up and came down");
            Assert.Greater(highest, ground + 1.5f, "right up to the top roof");
        }

        [Test]
        public void PyramidRoute_FollowsItsFaces()
        {
            var info = Parts.Info(PartKind.Pyramid);
            foreach (var r in Playground.InfoOf(PartKind.Pyramid).Route)
            {
                float face = MadeShapes.PyramidSurface(info.SizeX, info.SizeY, r.X, r.Z);
                if (face <= 0f) continue;
                Assert.AreEqual(face, r.Y, 0.02f, "the frog sits on the stones, not in the air or inside");
            }
        }

        [Test]
        public void BoredFrog_ClimbsTheTempleStair()
        {
            var w = Flat();
            var temple = Place(w, PartKind.SteppedTemple, 0f, 1f);
            int i0 = w.AddFrog(-1f, -4f, 0, Sex.Female);
            var g = w.Agents.Genes[i0];
            g.Boldness = 0.9f;
            w.Agents.Genes[i0] = g;
            w.Agents.Play[i0] = 1f;
            int id = w.Agents.Id[i0];
            var loop = SimulationFactory.CreateDefault(w);
            float ground = w.Terrain.HeightAt(0f, 1f), highest = ground;
            bool rode = false;
            for (int s = 0; s < 900 && w.PlayRides[(int)PartKind.SteppedTemple] == 0; s++)
            {
                var a = w.Agents;
                int i = a.IndexOf(id);
                a.Hunger[i] = 0.05f; a.Thirst[i] = 0.05f; a.Fatigue[i] = 0.05f; a.Stress[i] = 0f;
                Run(loop, 0.1f);
                i = a.IndexOf(id);
                if (a.RidePart[i] == temple.Id) rode = true;
                if (a.PosY[i] > highest) highest = a.PosY[i];
            }
            Assert.IsTrue(rode, "the bored frog went to the temple");
            Assert.AreEqual(1, w.PlayRides[(int)PartKind.SteppedTemple], "and finished the climb");
            Assert.Greater(highest, ground + 1f, "right up to the shrine");
        }

        [Test]
        public void BallGame_StaysOnTheCourt_AndSomeoneScores()
        {
            var info = Parts.Info(PartKind.BallCourt);
            int ringShots = 0, points = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var match = new MatchScript();
                match.Build(PartKind.BallCourt, seed, 30f);
                Assert.Greater(match.Legs.Count, 10);
                foreach (var leg in match.Legs)
                {
                    foreach (var p in new[] { leg.From, leg.To })
                    {
                        Assert.LessOrEqual(System.Math.Abs(p.X), info.SizeX * 0.5f);
                        Assert.LessOrEqual(System.Math.Abs(p.Z), info.SizeZ * 0.5f);
                        Assert.GreaterOrEqual(p.Y, MadeShapes.CourtFloor);
                    }
                    if (leg.Sound == GameSound.Swish) ringShots++;
                }
                var end = match.At(30f);
                points += end.Score0 + end.Score1;
            }
            Assert.Greater(points, 20, "points are won");
            Assert.Greater(ringShots, 0, "now and then the ball goes through a ring");
        }
    }
}
