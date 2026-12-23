using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What a stretch of a race course is like to race over.</summary>
    public enum CourseGround : byte
    {
        Flat = 0,
        Water = 1,
        /// <summary>Steep ground, or hopping over a rock, a log or another low piece.</summary>
        Climb = 2,
        /// <summary>Right beside a playground, band or games piece: brave frogs fly past, shy ones dither.</summary>
        Fun = 3,
    }

    /// <summary>
    /// The race course for the frog derby: a line from race flag to race flag, in the order the flags
    /// were put down, looked at every <see cref="Step"/> metres. Worked out from the real tank, so
    /// digging a pool, dropping a rock or moving a slide changes the course.
    /// </summary>
    public sealed class DerbyCourse
    {
        public const float Step = 0.25f, MinLength = 6f, MaxLength = 80f;
        public const int MinFlags = 3, MaxFlags = 12;
        /// <summary>The tallest piece a racing frog hops over, and the steepest ground that still counts as flat.</summary>
        public const float HopOver = 0.75f, FlatSlope = 0.3f;
        /// <summary>How close to a playground piece counts as beside it.</summary>
        public const float FunReach = 0.8f;

        public readonly List<PlacedPart> Flags = new List<PlacedPart>();
        /// <summary>Metres from flag to flag.</summary>
        public readonly List<float> Legs = new List<float>();
        public float Length;
        /// <summary>Every step along the way: what the ground is, and how high a racer stands.</summary>
        public CourseGround[] Ground = new CourseGround[0];
        public float[] Height = new float[0];
        /// <summary>How much of the course is each kind of ground, 0 to 1.</summary>
        public readonly float[] Share = new float[4];
        /// <summary>Different kinds of playground piece along the way.</summary>
        public int PlayKinds;
        /// <summary>Why it can't be raced yet, or an empty string.</summary>
        public string Problem = "";

        public bool Ready => Problem.Length == 0;

        /// <summary>Looks at the tank's flags and everything between them.</summary>
        public static DerbyCourse Of(World w)
        {
            var c = new DerbyCourse();
            foreach (var p in w.Parts.All) if (p.Kind == PartKind.RaceFlag) c.Flags.Add(p.Clone()); // copies: a flag moved during a race must not bend the course under the racers
            c.Flags.Sort((a, b) => a.Id.CompareTo(b.Id));
            if (c.Flags.Count > MaxFlags) c.Flags.RemoveRange(MaxFlags, c.Flags.Count - MaxFlags);
            for (int k = 1; k < c.Flags.Count; k++)
            {
                float dx = c.Flags[k].X - c.Flags[k - 1].X, dz = c.Flags[k].Z - c.Flags[k - 1].Z;
                float leg = (float)Math.Sqrt(dx * dx + dz * dz);
                c.Legs.Add(leg);
                c.Length += leg;
            }
            if (c.Flags.Count < MinFlags)
            {
                int more = MinFlags - c.Flags.Count;
                c.Problem = "Put down " + more + " more race " + (more == 1 ? "flag" : "flags") + " (in Build). Racers go from flag to flag in the order you place them.";
                return c;
            }
            if (c.Length > MaxLength) { c.Problem = "It is too long. Keep it under " + (int)MaxLength + " m."; return c; }
            for (int k = 1; k < c.Flags.Count; k++)
                if (w.Parts.FenceBetween(c.Flags[k - 1].X, c.Flags[k - 1].Z, c.Flags[k].X, c.Flags[k].Z))
                {
                    c.Problem = "A fence or wall stands between flags " + k + " and " + (k + 1) + ". Go round it, or put in a gate.";
                    return c;
                }
            c.Look(w);
            if (c.Ready && c.Length < MinLength) c.Problem = "It is too short. Make it at least " + (int)MinLength + " m.";
            return c;
        }

        /// <summary>Where the line is after this many metres, and which way it goes there.</summary>
        public void PointAt(float along, out float x, out float z, out float dirX, out float dirZ)
        {
            int k = 0;
            while (k < Legs.Count - 1 && along > Legs[k]) along -= Legs[k++];
            var a = Flags[k];
            var b = Flags[k + 1];
            float leg = Math.Max(1e-4f, Legs[k]);
            dirX = (b.X - a.X) / leg; dirZ = (b.Z - a.Z) / leg;
            x = a.X + dirX * along; z = a.Z + dirZ * along;
        }

        public CourseGround GroundAt(float along) => Ground[Index(along)];

        /// <summary>How high a racer stands after this many metres (between two looks, part way).</summary>
        public float HeightAt(float along)
        {
            int k = Index(along);
            if (k >= Height.Length - 1) return Height[Height.Length - 1];
            float t = TerrainGrid.Clamp(along / Step - k, 0f, 1f);
            return Height[k] + (Height[k + 1] - Height[k]) * t;
        }

        private int Index(float along) => Math.Max(0, Math.Min(Ground.Length - 1, (int)(along / Step)));

        private void Look(World w)
        {
            int n = (int)(Length / Step) + 1;
            Ground = new CourseGround[n];
            Height = new float[n];
            var kinds = new HashSet<PartKind>();
            var near = NearParts(w);
            for (int k = 0; k < n; k++)
            {
                PointAt(k * Step, out float x, out float z, out _, out _);
                float floor = MovementSystem.SurfaceHeight(w, x, z), top = floor;
                bool fun = false;
                PlacedPart wall = null;
                foreach (var p in near)
                {
                    bool play = Playground.IsPiece(p.Kind);
                    if (!Parts.Contains(p, x, z, play ? FunReach : 0f)) continue;
                    if (play) { fun = true; kinds.Add(p.Kind); continue; }
                    float bottom = w.Parts.BaseHeight(p, w.Terrain);
                    if (bottom > floor + 0.35f && p.OnPartId == 0) continue;
                    if (Walker.ThroughArch(p, bottom, x, z, floor, 0.1f, 0.25f)) continue;
                    float t = Walker.TopAt(p, bottom, x, z);
                    if (bottom > top + 0.35f) continue; // a roof or a branch overhead
                    if (t > floor + HopOver) wall = p;
                    else if (t > top) top = t;
                }
                if (wall != null)
                {
                    Problem = "The " + wall.Info.Name.ToLowerInvariant() + " between flags " + (LegAt(k * Step) + 1) + " and " + (LegAt(k * Step) + 2) + " is too tall to hop over. Go round it.";
                    return;
                }
                Height[k] = top;
                bool steep = k > 0 && Math.Abs(top - Height[k - 1]) > FlatSlope * Step;
                bool wet = w.Terrain.IsWater(x, z) && top <= w.Terrain.WaterLevel + 0.01f;
                Ground[k] = fun ? CourseGround.Fun : top > floor + 0.08f || steep ? CourseGround.Climb : wet ? CourseGround.Water : CourseGround.Flat;
            }
            foreach (var g in Ground) Share[(int)g] += 1f / n;
            PlayKinds = kinds.Count;
        }

        private int LegAt(float along)
        {
            int k = 0;
            while (k < Legs.Count - 1 && along > Legs[k]) along -= Legs[k++];
            return k;
        }

        /// <summary>The pieces close enough to any leg to matter, so a big tank is not searched at every step.</summary>
        private List<PlacedPart> NearParts(World w)
        {
            var near = new List<PlacedPart>();
            foreach (var p in w.Parts.All)
            {
                if (p.Kind == PartKind.RaceFlag || p.Info.Path || MadeShapes.IsBridge(p.Kind) || !Walker.Solid(p.Kind)) continue; // SurfaceHeight knows bridges
                float reach = 0.5f * (p.SizeX + p.SizeZ) + FunReach;
                for (int k = 1; k < Flags.Count; k++)
                    if (Distance(p.X, p.Z, Flags[k - 1], Flags[k]) <= reach) { near.Add(p); break; }
            }
            return near;
        }

        private static float Distance(float x, float z, PlacedPart a, PlacedPart b)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z, l2 = dx * dx + dz * dz;
            float t = l2 < 1e-6f ? 0f : TerrainGrid.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / l2, 0f, 1f);
            float ox = x - a.X - dx * t, oz = z - a.Z - dz * t;
            return (float)Math.Sqrt(ox * ox + oz * oz);
        }
    }
}
