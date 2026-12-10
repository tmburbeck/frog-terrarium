using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Terraces (infrastructure part 5): a retaining wall holds up a raised bed of soil. Filling a
    /// terrace raises the ground behind a retaining wall, and every retaining wall joined to it in a
    /// straight row, up to just under the walls' tops, then lets it slope gently back down. It only
    /// ever raises ground, and the walls stand on the ground in front of them, so they never move.
    /// No Unity code; the game wraps it in an undo step.
    /// </summary>
    public static class Terraces
    {
        /// <summary>How far back the flat top of a terrace reaches behind the wall, in metres.</summary>
        public const float Depth = 1.2f;
        /// <summary>How far the edges slope back down to the old ground, in metres.</summary>
        public const float Blend = 0.6f;
        /// <summary>How far under the wall's top the soil stops, in metres.</summary>
        public const float BelowTop = 0.03f;

        /// <summary>The retaining walls joined end to end in a straight row with this one (itself first).</summary>
        public static List<PlacedPart> Row(PartStore store, PlacedPart wall)
        {
            var row = new List<PlacedPart> { wall };
            if (wall == null || wall.Kind != PartKind.RetainingWall) return row;
            for (int k = 0; k < row.Count; k++)
            {
                var p = row[k];
                foreach (var q in store.All)
                {
                    if (q.Kind != PartKind.RetainingWall || row.Contains(q)) continue;
                    float turn = Math.Abs(Parts.NormaliseAngle(q.Rotation - wall.Rotation));
                    if (turn > 1f && turn < 359f) continue;
                    Walker.Local(p, q.X, q.Z, out float lx, out float lz);
                    float joined = 0.5f * (p.SizeX + q.SizeX);
                    if (Math.Abs(lz) < 0.05f && Math.Abs(Math.Abs(lx) - joined) < 0.06f) row.Add(q);
                }
            }
            return row;
        }

        /// <summary>
        /// Raises the ground behind a retaining wall's row. Returns how many ground points went up
        /// (0 if the ground there is already as high, or the part is not a retaining wall).
        /// </summary>
        public static int Fill(PartStore store, TerrainGrid terrain, PlacedPart wall, float depth = Depth)
        {
            if (wall == null || wall.Kind != PartKind.RetainingWall) return 0;
            var row = Row(store, wall);
            var target = new float[terrain.Height.Length];
            for (int n = 0; n < target.Length; n++) target[n] = float.MinValue;
            int minPx = int.MaxValue, minPz = int.MaxValue, maxPx = -1, maxPz = -1;
            foreach (var w in row)
            {
                // The slope is measured from the ground the wall stands on, not from the ground under
                // each point, so filling twice gives the same shape (it never piles up).
                float foot = store.BaseHeight(w, terrain);
                float top = foot + w.SizeY - BelowTop;
                float halfX = 0.5f * w.SizeX, back = 0.5f * w.SizeZ, d = depth * w.Scale;
                float reach = Math.Max(halfX, back + d) + Blend + 0.3f;
                int px0 = Math.Max(0, (int)Math.Floor((w.X - reach - terrain.MinX) / terrain.CellSize));
                int px1 = Math.Min(terrain.CellsX, (int)Math.Ceiling((w.X + reach - terrain.MinX) / terrain.CellSize));
                int pz0 = Math.Max(0, (int)Math.Floor((w.Z - reach - terrain.MinZ) / terrain.CellSize));
                int pz1 = Math.Min(terrain.CellsZ, (int)Math.Ceiling((w.Z + reach - terrain.MinZ) / terrain.CellSize));
                for (int pz = pz0; pz <= pz1; pz++)
                    for (int px = px0; px <= px1; px++)
                    {
                        Walker.Local(w, terrain.PointX(px), terrain.PointZ(pz), out float lx, out float lz);
                        if (lz < back || lz > back + d + Blend) continue;
                        float side = Math.Abs(lx) - halfX;
                        if (side > Blend) continue;
                        // Full height on the flat top, easing down towards the far edge and the open ends.
                        float t = 1f;
                        if (lz > back + d) t = Math.Min(t, Ease(1f - (lz - back - d) / Blend));
                        if (side > 0f) t = Math.Min(t, Ease(1f - side / Blend));
                        int idx = terrain.Index(px, pz);
                        float want = foot + (top - foot) * t;
                        if (want > target[idx]) target[idx] = want;
                    }
            }
            int raised = 0;
            for (int pz = 0; pz <= terrain.CellsZ; pz++)
                for (int px = 0; px <= terrain.CellsX; px++)
                {
                    int idx = terrain.Index(px, pz);
                    float want = Math.Min(TerrainGrid.MaxHeight, target[idx]);
                    if (want <= terrain.Height[idx] + 1e-4f) continue;
                    terrain.Height[idx] = want;
                    raised++;
                    if (px < minPx) minPx = px;
                    if (pz < minPz) minPz = pz;
                    if (px > maxPx) maxPx = px;
                    if (pz > maxPz) maxPz = pz;
                }
            if (raised > 0) terrain.MarkChanged(minPx, minPz, maxPx, maxPz);
            return raised;
        }

        private static float Ease(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }
    }
}
