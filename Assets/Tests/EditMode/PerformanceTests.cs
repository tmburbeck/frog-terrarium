using System;
using System.Diagnostics;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>
    /// Stability and performance pass, part 1: the shortcuts that keep a heavy tank fast (part
    /// lookups, teleporter pairs, the playground search) must give the same answers as the slow way,
    /// and a heavy tank must stay well inside the simulation's time budget.
    /// </summary>
    public class PerformanceTests
    {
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

        private static PlacedPart SlowFind(PartStore parts, int id)
        {
            foreach (var p in parts.All) if (p.Id == id) return p;
            return null;
        }

        [Test]
        public void FindingAPart_KeepsUpWithPlacingRemovingAndClearing()
        {
            var w = Flat();
            var a = Place(w, PartKind.Rock, -4f, 0f);
            var b = Place(w, PartKind.Log, 0f, 0f);
            var c = Place(w, PartKind.Slide, 4f, 0f);
            Assert.AreSame(b, w.Parts.Find(b.Id));
            Assert.IsTrue(w.Parts.Remove(b.Id));
            Assert.IsNull(w.Parts.Find(b.Id), "a removed part is gone");
            Assert.AreSame(a, w.Parts.Find(a.Id));
            Assert.AreSame(c, w.Parts.Find(c.Id));
            var d = Place(w, PartKind.Hide, 0f, 3f);
            Assert.AreSame(d, w.Parts.Find(d.Id), "a new part is found straight away");
            Assert.IsNull(w.Parts.Find(0));
            Assert.IsNull(w.Parts.Find(9999));

            var loaded = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            foreach (var p in loaded.Parts.All) Assert.AreSame(p, loaded.Parts.Find(p.Id), "parts from a save are found");

            w.Parts.Clear();
            Assert.IsNull(w.Parts.Find(a.Id), "nothing is found after clearing");
        }

        [Test]
        public void FindingAPart_StillWorks_IfItsIdIsChangedBehindTheStoresBack()
        {
            var w = Flat();
            var p = Place(w, PartKind.Rock, 0f, 0f);
            Assert.AreSame(p, w.Parts.Find(p.Id));
            int old = p.Id;
            p.Id = 77;
            Assert.AreSame(p, w.Parts.Find(77));
            Assert.IsNull(w.Parts.Find(old));
        }

        [Test]
        public void TeleporterPartners_KeepUpWithPadsComingAndGoing()
        {
            var w = Flat();
            var a = Place(w, PartKind.Teleporter, -6f, 0f);
            Assert.IsNull(Playground.PartnerOf(w.Parts, a), "a lone pad has no partner");
            var b = Place(w, PartKind.Teleporter, 6f, 0f);
            Assert.AreSame(b, Playground.PartnerOf(w.Parts, a));
            Assert.AreSame(a, Playground.PartnerOf(w.Parts, b));
            var c = Place(w, PartKind.Teleporter, 0f, 4f);
            Assert.IsNull(Playground.PartnerOf(w.Parts, c));
            Assert.IsTrue(w.Parts.Remove(a.Id));
            Assert.AreSame(c, Playground.PartnerOf(w.Parts, b), "the pads pair up again when one goes");
            Assert.AreSame(b, Playground.PartnerOf(w.Parts, c));
            var slide = Place(w, PartKind.Slide, 0f, -4f);
            Assert.IsNull(Playground.PartnerOf(w.Parts, slide), "only pads have partners");
            Assert.IsNull(Playground.PartnerOf(w.Parts, null));
        }

        [Test]
        public void EveryPiecesEntryAndSpots_AreWithinItsReach()
        {
            var w = Flat();
            foreach (var info in Playground.All)
            {
                float reach = Playground.EntryReach(info.Kind);
                Assert.AreSame(info, Playground.InfoOf(info.Kind));
                foreach (float scale in new[] { 0.5f, 1f, 2f })
                    foreach (float turn in new[] { 0f, 37f, 90f, 200f })
                    {
                        var p = new PlacedPart { Kind = info.Kind, X = 1f, Z = -2f, Rotation = turn, Scale = scale };
                        Playground.EntryFor(w, p, 30f, 30f, out float ex, out float ez);
                        float d = (float)Math.Sqrt((ex - p.X) * (ex - p.X) + (ez - p.Z) * (ez - p.Z));
                        Assert.LessOrEqual(d, reach * scale + 1e-3f, info.Kind + " entry is within its reach");
                    }
            }
            Assert.IsNull(Playground.InfoOf(PartKind.Rock), "a rock is not a playground piece");
        }

        [Test]
        public void WalkingThePartLists_MakesNoGarbage()
        {
            var w = Flat();
            for (int k = 0; k < 6; k++) Place(w, k % 2 == 0 ? PartKind.Slide : PartKind.Rock, -8f + 3f * k, 0f);
            int n = 0;
            // Warm up (the first call builds the lists).
            foreach (var p in w.Parts.All) n++;
            foreach (var p in w.Parts.PlayPieces) n++;
            foreach (var p in w.Parts.Lights) n++;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int r = 0; r < 100; r++)
            {
                foreach (var p in w.Parts.All) n += p.Id;
                foreach (var p in w.Parts.PlayPieces) n += p.Id;
                foreach (var p in w.Parts.Lights) n += p.Id;
            }
            // Boxed enumerators used to cost about 40 bytes for every list walked: 12 KB here.
            // Allow a little for the runtime's own bookkeeping.
            Assert.Less(GC.GetAllocatedBytesForCurrentThread() - before, 1000, "next to no garbage from " + n + " steps");
        }

        [Test]
        public void AHeavyTank_StaysInsideTheTimeBudget()
        {
            // The room tank with 300 frogs, 600 crickets and 400 parts of every kind, for 40 seconds.
            // Before part 1 the frog brains took 12 to 30 ms a tick here once frogs got bored and went
            // looking for playground pieces; the budget for the whole simulation is 4 ms a frame.
            Assert.IsTrue(MapSettings.TryParse("FTMAP1:classic:7:room tank", out var map, out string why), why);
            var w = World.CreateTank(map, 300, 600);
            var rng = w.Random.Get("heavy test");
            int placed = 0;
            for (int tries = 0; placed < 400 && tries < 8000; tries++)
            {
                var kind = (PartKind)(int)(rng.NextFloat() * Parts.All.Length);
                float x = (rng.NextFloat() * 2f - 1f) * w.HalfSizeX * 0.9f, z = (rng.NextFloat() * 2f - 1f) * w.HalfSizeZ * 0.9f;
                if (w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = 200, G = 180, B = 140 }, w.Terrain, out _) != null) placed++;
            }
            Assert.Greater(w.Parts.PlayPieces.Count, 20, "plenty of playground pieces");
            var loop = SimulationFactory.CreateDefault(w);
            for (int f = 0; f < 60; f++) loop.Advance(1.0 / 30.0);
            var clock = Stopwatch.StartNew();
            const int Frames = 40 * 30;
            for (int f = 0; f < Frames; f++) loop.Advance(1.0 / 30.0);
            clock.Stop();
            double perFrame = clock.Elapsed.TotalMilliseconds / Frames;
            TestContext.WriteLine($"Heavy tank: {w.Agents.Count} animals, {placed} parts, {perFrame:0.00} ms of simulation per frame");
            // Generous, so a slow CI machine or a debug build never fails it by chance; the slow
            // playground search was several times over this.
            Assert.Less(perFrame, Budget());
        }

        /// <summary>The whole simulation's share of a 60 FPS frame.</summary>
        private const double PerformanceBudgetMs = 4.0;

        /// <summary>
        /// The budget for this test run. Unity's editor runs tests on Mono with debugging on, about
        /// five times slower than plain .NET (this measured 1.1 ms with .NET and 5.4 ms in the Unity
        /// editor on CI), so it gets a budget scaled to match. The slow playground search measured
        /// 7 ms with .NET, which would be about 35 ms in the editor: both budgets still catch it.
        /// </summary>
        private static double Budget() => Type.GetType("Mono.Runtime") != null ? PerformanceBudgetMs * 3 : PerformanceBudgetMs;
    }
}
