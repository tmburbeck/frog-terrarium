using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Works out which orbs to join with beams at the end of Alternative reality, so that they look like a
    /// constellation. Every orb can be reached from every other one along the beams, with as little beam
    /// as possible, and each is also joined to its <see cref="Nearest"/> closest neighbours.
    /// </summary>
    public static class Constellation
    {
        public const int Nearest = 2;

        /// <summary>
        /// Fills <paramref name="into"/> with pairs of places in the lists (the smaller first, each pair once).
        /// The work grows with the square of the number of points, so call it now and then, not every frame.
        /// </summary>
        public static void Links(IReadOnlyList<float> x, IReadOnlyList<float> z, List<KeyValuePair<int, int>> into)
        {
            into.Clear();
            int n = x.Count;
            if (n < 2) return;
            var seen = new HashSet<long>();

            // The shortest web that joins everyone: start at the first point and keep adding the closest one that is not in yet.
            var from = new int[n];
            var gap = new float[n];
            var joined = new bool[n];
            joined[0] = true;
            for (int k = 1; k < n; k++) gap[k] = Gap(x, z, 0, k);
            for (int added = 1; added < n; added++)
            {
                int next = -1;
                for (int k = 0; k < n; k++) if (!joined[k] && (next < 0 || gap[k] < gap[next])) next = k;
                joined[next] = true;
                Add(from[next], next, n, seen, into);
                for (int k = 0; k < n; k++)
                {
                    if (joined[k]) continue;
                    float d = Gap(x, z, next, k);
                    if (d < gap[k]) { gap[k] = d; from[k] = next; }
                }
            }

            for (int i = 0; i < n; i++)
            {
                int first = -1, second = -1;
                float d1 = float.MaxValue, d2 = float.MaxValue;
                for (int k = 0; k < n; k++)
                {
                    if (k == i) continue;
                    float d = Gap(x, z, i, k);
                    if (d < d1) { second = first; d2 = d1; first = k; d1 = d; }
                    else if (d < d2) { second = k; d2 = d; }
                }
                Add(i, first, n, seen, into);
                if (second >= 0) Add(i, second, n, seen, into);
            }
        }

        private static float Gap(IReadOnlyList<float> x, IReadOnlyList<float> z, int a, int b)
        {
            float dx = x[a] - x[b], dz = z[a] - z[b];
            return dx * dx + dz * dz;
        }

        private static void Add(int a, int b, int n, HashSet<long> seen, List<KeyValuePair<int, int>> into)
        {
            if (a > b) { int t = a; a = b; b = t; }
            if (seen.Add((long)a * n + b)) into.Add(new KeyValuePair<int, int>(a, b));
        }
    }
}
