using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The geometry of a round tank: how the back wall bends round the back of the curved glass, and
    /// where the pieces that hang on it go. An angle of 0 is the middle of the back, positive to the right.
    /// </summary>
    public static class RoundShapes
    {
        /// <summary>How far round each side of the back the wall reaches (75 degrees), in radians.</summary>
        public const float WallArc = 75f * (float)Math.PI / 180f;
        /// <summary>How many straight pieces the round glass and frame are drawn with, all the way round.</summary>
        public const int Segments = 96;

        /// <summary>Half the back wall's length, measured along the glass.</summary>
        public static float WallHalf(float radius) => WallArc * radius;

        /// <summary>How close to its two ends the wall starts to thin out, so it slims down to the glass instead of ending in a thick cut edge.</summary>
        public const float EndTaper = 2.5f;

        /// <summary>
        /// Bends a flat panel (see <see cref="BackWallShapes"/>) round the back of the glass.
        /// <paramref name="middle"/> is where the panel's own middle sits along the wall.
        /// </summary>
        public static void Bend(MeshData panel, float middle, float radius)
        {
            float half = WallHalf(radius);
            for (int k = 0; k < panel.Positions.Length; k++)
            {
                var p = panel.Positions[k];
                var n = panel.Normals[k];
                float end = Math.Max(0f, Math.Min(1f, (half - Math.Abs(p.X + middle)) / EndTaper));
                float thin = 0.04f + 0.96f * end * end * (3f - 2f * end);
                double angle = (p.X + middle) / radius;
                float s = (float)Math.Sin(angle), c = (float)Math.Cos(angle), r = radius + p.Z * thin;
                panel.Positions[k] = new V3(r * s, p.Y, r * c);
                panel.Normals[k] = new V3(n.X * c + n.Z * s, n.Y, n.Z * c - n.X * s);
            }
        }

        /// <summary>Hangs a wall piece at an angle round the back: its back corners touch the glass and it faces the middle of the tank.</summary>
        public static void ToWall(PlacedPart p, float radius, float angle)
        {
            float half = Math.Min(0.5f * p.SizeX, 0.9f * radius);
            float most = WallArc - (float)Math.Asin(half / radius);
            angle = Math.Max(-most, Math.Min(most, angle));
            float from = (float)Math.Sqrt(radius * radius - half * half) - 0.5f * p.SizeZ;
            p.X = from * (float)Math.Sin(angle);
            p.Z = from * (float)Math.Cos(angle);
            p.Rotation = Parts.NormaliseAngle(angle * 180f / (float)Math.PI);
        }

        /// <summary>
        /// How far along a line of sight (in lengths of its direction) it leaves a circle round the middle.
        /// False if it misses the circle, or has already left it.
        /// </summary>
        public static bool LeavesAt(float ox, float oz, float dx, float dz, float radius, out float t)
        {
            t = 0f;
            float a = dx * dx + dz * dz, b = ox * dx + oz * dz, c = ox * ox + oz * oz - radius * radius;
            float under = b * b - a * c;
            if (a < 1e-8f || under <= 0f) return false;
            t = (-b + (float)Math.Sqrt(under)) / a;
            return t > 0f;
        }

        /// <summary>Moves a wall piece to the same share of the way along the back wall of a tank with another shape.</summary>
        public static void MoveWithWall(PlacedPart p, TerrainGrid from, TerrainGrid to)
        {
            if (!from.Round && !to.Round) { PartStore.ToBackWall(p, to); return; }
            float share = from.Round ? (float)Math.Atan2(p.X, p.Z) / WallArc : p.X / from.HalfSizeX;
            if (to.Round) { p.OnPartId = 0; ToWall(p, to.HalfSizeX, share * WallArc); return; }
            float room = Math.Max(0f, to.HalfSizeX - 0.5f * p.SizeX);
            p.X = Math.Max(-room, Math.Min(room, share * to.HalfSizeX));
            PartStore.ToBackWall(p, to);
        }
    }
}
