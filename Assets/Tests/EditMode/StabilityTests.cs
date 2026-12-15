using System;
using System.Collections.Generic;
using System.Linq;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>
    /// Stability and performance pass, parts 3 and 4: safety nets across every system. A long
    /// session of random building, moving and removing while frogs play; damaged saves; every
    /// piece's shape; and everything that says it glows at night really lighting up.
    /// </summary>
    public class StabilityTests
    {
        private static World BusyTank(ulong seed, int parts)
        {
            Assert.IsTrue(MapSettings.TryParse("FTMAP1:classic:" + seed + ":room tank", out var map, out string why), why);
            var w = World.CreateTank(map, 30, 60);
            var rng = w.Random.Get("stability test");
            for (int k = 0; k < parts * 5 && w.Parts.Count < parts; k++)
            {
                var kind = (PartKind)(int)(rng.NextFloat() * Parts.All.Length);
                var info = Parts.Info(kind);
                w.Parts.Place(new PlacedPart { Kind = kind, X = (rng.NextFloat() * 2f - 1f) * w.HalfSizeX * 0.9f, Z = (rng.NextFloat() * 2f - 1f) * w.HalfSizeZ * 0.9f, Scale = 1f, R = info.R, G = info.G, B = info.B }, w.Terrain, out _);
            }
            return w;
        }

        /// <summary>Problems with the animals right now: impossible numbers, outside the tank, riding a piece that is gone.</summary>
        private static IEnumerable<string> AnimalProblems(World w)
        {
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                float sum = a.PosX[i] + a.PosY[i] + a.PosZ[i] + a.VelX[i] + a.VelZ[i];
                if (float.IsNaN(sum) || float.IsInfinity(sum)) yield return $"{a.Kind[i]} {a.Id[i]} has an impossible position or speed ({a.Goal[i]})";
                else if (Math.Abs(a.PosX[i]) > w.HalfSizeX + 0.01f || Math.Abs(a.PosZ[i]) > w.HalfSizeZ + 0.01f) yield return $"{a.Kind[i]} {a.Id[i]} is outside the tank";
                if (a.RidePart[i] != 0 && w.Parts.Find(a.RidePart[i]) == null) yield return $"{a.Kind[i]} {a.Id[i]} rides a piece that is gone";
            }
        }

        [Test]
        public void ALongSessionOfBuildingWhileFrogsPlay_StaysHealthy_AndSavesExactly()
        {
            // Five minutes of game time. Every second, a few random edits: pieces of every kind put
            // anywhere (some stacked, some on the back wall), moved and turned, or taken away, under
            // frogs that may be riding them. Every minute the tank is saved, loaded and saved again,
            // which must give exactly the same bytes.
            var w = BusyTank(11, 60);
            var loop = SimulationFactory.CreateDefault(w);
            var rng = new Random(11);
            var problems = new List<string>();
            for (int second = 0; second < 300 && problems.Count < 10; second++)
            {
                int edits = rng.Next(4);
                for (int e = 0; e < edits; e++)
                {
                    int op = rng.Next(10);
                    if (op < 5 || w.Parts.Count == 0)
                    {
                        var kind = (PartKind)rng.Next(Parts.All.Length);
                        var info = Parts.Info(kind);
                        var p = new PlacedPart
                        {
                            Kind = kind, X = (float)(rng.NextDouble() * 2 - 1) * w.HalfSizeX, Z = (float)(rng.NextDouble() * 2 - 1) * w.HalfSizeZ,
                            Rotation = rng.Next(8) * 45f, Scale = 0.5f + (float)rng.NextDouble() * 1.5f, R = info.R, G = info.G, B = info.B,
                        };
                        if (info.OnBackWall) PartStore.ToBackWall(p, w.Terrain);
                        if (rng.Next(3) == 0 && w.Parts.Count > 0)
                        {
                            var below = w.Parts.All[rng.Next(w.Parts.Count)];
                            p.X = below.X; p.Z = below.Z;
                            w.Parts.Snap(p, w.Terrain, rng.Next(2) == 0);
                        }
                        w.Parts.Place(p, w.Terrain, out _);
                    }
                    else if (op < 8)
                    {
                        var p = w.Parts.All[rng.Next(w.Parts.Count)];
                        var target = p.Clone();
                        target.X += (float)(rng.NextDouble() * 2 - 1);
                        target.Z += (float)(rng.NextDouble() * 2 - 1);
                        target.Rotation += 45f;
                        w.Parts.Move(p.Id, target, w.Terrain, out _);
                    }
                    else w.Parts.Remove(w.Parts.All[rng.Next(w.Parts.Count)].Id);
                }
                for (int f = 0; f < 10; f++) loop.Advance(0.1);
                problems.AddRange(AnimalProblems(w).Take(3).Select(s => $"at {second} s: {s}"));
                if (second % 60 == 59)
                {
                    var bytes = SaveSystem.ToBytes(w);
                    var again = SaveSystem.ToBytes(SaveSystem.FromBytes(bytes));
                    if (!bytes.SequenceEqual(again)) problems.Add($"at {second} s: saving, loading and saving again changed the save");
                }
            }
            Assert.IsEmpty(problems);
            Assert.Greater(w.Agents.CountOf(AgentKind.Frog), 0);
        }

        [Test]
        public void DamagedSaves_AreRefusedClearly_OrLoadAndPlay()
        {
            // A save cut short or with scrambled bytes (a full disk, a bad copy) must never crash the
            // game or hang it: either it is refused with a message, or whatever loads must play.
            var w = BusyTank(3, 80);
            var loop = SimulationFactory.CreateDefault(w);
            for (int f = 0; f < 200; f++) loop.Advance(0.1);
            var good = SaveSystem.ToBytes(w);
            var rng = new Random(3);
            var problems = new List<string>();
            int refused = 0, loaded = 0;
            for (int trial = 0; trial < 120; trial++)
            {
                var bad = (byte[])good.Clone();
                if (trial % 3 == 0) Array.Resize(ref bad, rng.Next(0, bad.Length));
                else for (int k = 1 + rng.Next(4); k > 0; k--) bad[8 + rng.Next(bad.Length - 8)] = (byte)rng.Next(256);
                World damaged;
                var clock = System.Diagnostics.Stopwatch.StartNew();
                try { damaged = SaveSystem.FromBytes(bad); }
                catch (SaveFormatException) { refused++; continue; }
                catch (Exception e) { problems.Add($"trial {trial}: {e.GetType().Name} instead of a clear message: {e.Message}"); continue; }
                finally { if (clock.ElapsedMilliseconds > 3000) problems.Add($"trial {trial}: took {clock.ElapsedMilliseconds} ms to read"); }
                loaded++;
                try
                {
                    var play = SimulationFactory.CreateDefault(damaged);
                    for (int f = 0; f < 50; f++) play.Advance(0.1);
                    SaveSystem.ToBytes(damaged);
                }
                catch (Exception e) { problems.Add($"trial {trial}: loaded, then {e.GetType().Name} while playing: {e.Message}"); }
            }
            TestContext.WriteLine($"{refused} refused, {loaded} loaded and played");
            Assert.IsEmpty(problems);
            Assert.Greater(refused, 20, "most damage is noticed");
        }

        [Test]
        public void EveryPieceShape_IsWellMade()
        {
            foreach (var info in Parts.All)
            {
                if (!MadeShapes.IsMade(info.Kind)) continue;
                var m = MadeShapes.Part(info.Kind);
                string name = info.Kind.ToString();
                Assert.AreEqual(0, m.Triangles.Length % 3, name);
                Assert.AreEqual(m.Positions.Length, m.Normals.Length, name);
                foreach (int t in m.Triangles) Assert.That(t >= 0 && t < m.Positions.Length, name + " points at a corner that does not exist");
                foreach (var p in m.Positions) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z) || float.IsInfinity(p.X + p.Y + p.Z), name + " has an impossible corner");
                foreach (var n in m.Normals)
                {
                    float l = n.X * n.X + n.Y * n.Y + n.Z * n.Z;
                    Assert.That(l > 0.5f && l < 1.5f, name + " has a surface with no facing (it would draw black)");
                }
            }
        }

        [Test]
        public void EverythingThatSaysItGlowsAtNight_LightsUp()
        {
            // The descriptions are what players read; a lamp or window promised there must glow.
            foreach (var info in Parts.All)
            {
                bool promised = info.LightRange > 0f || info.Description.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!promised || info.Kind == PartKind.Stage) continue; // the stage's lights are moving bits, lit by the band
                Assert.IsTrue(MadeShapes.IsMade(info.Kind), info.Name + " needs a made shape to glow");
                var m = MadeShapes.Part(info.Kind);
                bool lit = false;
                for (int v = 0; v < m.Positions.Length && !lit; v++)
                    lit = (int)m.Extras[v * 4] == (int)Surface.Glow && m.Extras[v * 4 + 3] > MadeShapes.NightGlow + 0.1f;
                Assert.IsTrue(lit, info.Name + " says it glows at night, but nothing on it lights up");
            }
        }

        [Test]
        public void ThePartCatalog_IsInOrder()
        {
            var names = new HashSet<string>();
            for (int k = 0; k < Parts.All.Length; k++)
            {
                var info = Parts.All[k];
                Assert.AreEqual(k, (int)info.Kind, "Parts.All must be in PartKind order, or pieces load as the wrong thing");
                Assert.IsTrue(names.Add(info.Name), "two pieces are called " + info.Name);
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.Description), info.Name);
                Assert.That(info.SizeX > 0f && info.SizeY > 0f && info.SizeZ > 0f, info.Name + " has a size");
                Assert.GreaterOrEqual(info.Cost, 0f, info.Name);
            }
            Assert.AreEqual(Enum.GetValues(typeof(PartKind)).Length, Parts.All.Length, "every kind of piece has its details");
        }
    }
}
