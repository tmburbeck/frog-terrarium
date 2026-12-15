using System;
using System.Collections.Generic;
using System.Diagnostics;
using FrogTerrarium.Simulation;

namespace FrogTerrarium.Tools
{
    /// <summary>Heavy-tank profiler. See SimProfile.csproj for what it does.</summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            int frogs = args.Length > 0 ? int.Parse(args[0]) : 300;
            int insects = args.Length > 1 ? int.Parse(args[1]) : 600;
            int parts = args.Length > 2 ? int.Parse(args[2]) : 400;
            float seconds = args.Length > 3 ? float.Parse(args[3]) : 60f;

            if (!MapSettings.TryParse("FTMAP1:classic:7:room tank", out var map, out string why)) { Console.WriteLine(why); return 1; }
            var w = World.CreateTank(map, frogs, insects);
            int placed = PlaceParts(w, parts);
            var loop = SimulationFactory.CreateDefault(w);
            Console.WriteLine($"Tank {w.HalfSizeX * 2}x{w.HalfSizeZ * 2}, {w.Agents.Count} animals, {placed} parts ({w.Parts.Lights.Count} lights)");

            // Warm up so the JIT has compiled everything.
            for (int i = 0; i < 120; i++) loop.Advance(1.0 / 60.0);

            int frames = (int)(seconds * 60f);
            var totals = new double[loop.Systems.Count];
            var worst = new double[loop.Systems.Count];
            var allocs = new long[loop.Systems.Count];
            double worstFrame = 0, sumFrame = 0;
            var frameMs = new List<double>(frames);
            int gen0 = GC.CollectionCount(0);
            long allocStart = GC.GetAllocatedBytesForCurrentThread();
            var sw = new Stopwatch();
            for (int f = 0; f < frames; f++)
            {
                // Same as SimulationLoop.Advance, but timed and allocation-counted per system.
                double dt = 1.0 / 60.0;
                double frame = 0;
                for (int s = 0; s < loop.Systems.Count; s++)
                {
                    var e = loop.Systems[s];
                    long a0 = GC.GetAllocatedBytesForCurrentThread();
                    sw.Restart();
                    Step(loop, s, dt);
                    sw.Stop();
                    allocs[s] += GC.GetAllocatedBytesForCurrentThread() - a0;
                    double ms = sw.Elapsed.TotalMilliseconds;
                    totals[s] += ms; frame += ms;
                    if (ms > worst[s]) worst[s] = ms;
                }
                w.SimTime += dt;
                sumFrame += frame;
                frameMs.Add(frame);
                if (frame > 4.0 && Environment.GetEnvironmentVariable("PROFILE_SPIKES") != null) Console.WriteLine($"  spike at frame {f}: {frame:0.00} ms");
                if (frame > worstFrame) worstFrame = frame;
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - allocStart;
            string fingerprint;
            using (var sha = System.Security.Cryptography.SHA256.Create())
                fingerprint = BitConverter.ToString(sha.ComputeHash(SaveSystem.ToBytes(w)), 0, 8).Replace("-", "");
            Console.WriteLine($"After {seconds:0} s: {w.Agents.Count} animals, tank fingerprint {fingerprint} (the same settings always give the same fingerprint)");
            Console.WriteLine($"Average sim per frame {sumFrame / frames:0.000} ms, worst {worstFrame:0.00} ms, allocated {allocated / frames / 1024.0:0.0} KB per frame, gen0 GCs {GC.CollectionCount(0) - gen0}");
            var sorted = new List<double>(frameMs); sorted.Sort();
            int over = 0; foreach (var m in frameMs) if (m > 4.0) over++;
            Console.WriteLine($"99th percentile {sorted[(int)(frames * 0.99)]:0.00} ms, frames over the 4 ms budget: {over} of {frames}");
            Console.WriteLine($"{"System",-22}{"avg ms/frame",14}{"worst ms",10}{"KB/frame",10}");
            for (int s = 0; s < loop.Systems.Count; s++)
                Console.WriteLine($"{loop.Systems[s].System.GetType().Name,-22}{totals[s] / frames,14:0.000}{worst[s],10:0.00}{allocs[s] / (double)frames / 1024.0,10:0.00}");
            return 0;
        }

        private static readonly Dictionary<int, double> Acc = new Dictionary<int, double>();

        private static void Step(SimulationLoop loop, int s, double dt)
        {
            var sys = loop.Systems[s].System;
            Acc.TryGetValue(s, out double a);
            a += dt;
            double step = 1.0 / sys.TicksPerSecond;
            while (a >= step) { sys.Tick(loop.World, (float)step); a -= step; }
            Acc[s] = a;
        }

        private static int PlaceParts(World w, int count)
        {
            var rng = w.Random.Get("profile");
            int placed = 0;
            int kinds = Parts.All.Length;
            for (int tries = 0; placed < count && tries < count * 20; tries++)
            {
                var kind = (PartKind)(int)(rng.NextFloat() * kinds);
                float x = (rng.NextFloat() * 2f - 1f) * w.HalfSizeX * 0.9f;
                float z = (rng.NextFloat() * 2f - 1f) * w.HalfSizeZ * 0.9f;
                var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = 200, G = 180, B = 140 }, w.Terrain, out _);
                if (p != null) placed++;
            }
            return placed;
        }
    }
}
