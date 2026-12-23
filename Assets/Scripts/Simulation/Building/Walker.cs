using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>How big the player is in first-person mode: how high their eyes are, how wide, how high a step they climb without hopping.</summary>
    public sealed class WalkerBody
    {
        public string Name = "";
        /// <summary>Eye height above the feet, in metres.</summary>
        public float Eye;
        /// <summary>Half the body's width: how close it gets to walls and the glass.</summary>
        public float Radius;
        /// <summary>Anything up to this high is walked up without hopping (a path, a slab, a stair).</summary>
        public float Step;
        /// <summary>How high a hop goes.</summary>
        public float Hop;
        public float Walk, Run;

        /// <summary>Top of the head above the feet.</summary>
        public float Height => Eye * 1.12f;

        /// <summary>Frog's-eye view: walls tower over you and a path is a road.</summary>
        public static readonly WalkerBody Frog = new WalkerBody { Name = "Frog", Eye = 0.16f, Radius = 0.07f, Step = 0.16f, Hop = 0.45f, Walk = 1.1f, Run = 2.4f };
        /// <summary>A builder about three walls tall: easier to see what you are making.</summary>
        public static readonly WalkerBody Builder = new WalkerBody { Name = "Builder", Eye = 0.8f, Radius = 0.18f, Step = 0.32f, Hop = 0.7f, Walk = 1.8f, Run = 3.6f };

        public static readonly WalkerBody[] All = { Frog, Builder };
    }

    /// <summary>
    /// The player's body in first-person build mode: walks on the ground, paths and the tops of
    /// parts, steps up small heights, is stopped by walls and the glass, hops, floats in water and
    /// can fly. Only the camera uses it; it is never saved and never changes the world, so it does
    /// not use the simulation's random numbers.
    /// </summary>
    public sealed class Walker
    {
        public const float Gravity = 9f;
        public const float FlyFactor = 1.6f;

        /// <summary>Where the feet are, in tank space.</summary>
        public float X, Y, Z;
        public float VelocityY;
        public bool Flying;
        public bool OnGround { get; private set; }
        /// <summary>True while standing in water deep enough to float.</summary>
        public bool Swimming { get; private set; }
        public WalkerBody Body = WalkerBody.Builder;
        /// <summary>The head never goes above this (the tank's lid).</summary>
        public float Ceiling = 5f;

        public float EyeY => Y + Body.Eye;

        /// <summary>Parts that are walked through rather than into: leaves, moss, and gates (they swing open).</summary>
        public static bool Solid(PartKind kind)
            => kind != PartKind.Plant && kind != PartKind.Fern && kind != PartKind.MossPad && kind != PartKind.Gate
               && kind != PartKind.LeafLitter && kind != PartKind.PebbleSpiral && kind != PartKind.ShellRing && kind != PartKind.LeafFan;

        /// <summary>
        /// Puts the walker down at (x, z): on the ground (or a low part on it), or on top of whatever is
        /// there if the ground spot is inside something. Hovers under the lid if that is too high.
        /// </summary>
        public void Place(PartStore parts, TerrainGrid terrain, float x, float z)
        {
            ClampInside(terrain, ref x, ref z);
            X = x; Z = z;
            Y = FloorAt(parts, terrain, x, z, terrain.HeightAt(x, z));
            if (Blocked(parts, terrain, x, z, Y)) Y = FloorAt(parts, terrain, x, z, 1000f);
            Flying = false;
            if (Y + Body.Height > Ceiling) { Y = Ceiling - Body.Height; Flying = true; }
            VelocityY = 0f;
            OnGround = !Flying;
        }

        /// <summary>
        /// Moves one frame. moveX/moveZ is the wanted speed across the ground in metres per second;
        /// hop starts a hop when standing; up and down fly up and down.
        /// </summary>
        public void Step(PartStore parts, TerrainGrid terrain, float dt, float moveX, float moveZ, bool hop, bool up, bool down)
        {
            if (dt <= 0f) return;
            if (dt > 0.1f) dt = 0.1f; // a stalled frame never throws the walker through a wall

            // Across the ground, one axis at a time, so walking into a wall at an angle slides along it.
            int n = 1 + (int)(Math.Max(Math.Abs(moveX), Math.Abs(moveZ)) * dt / (Body.Radius * 0.5f));
            float sx = moveX * dt / n, sz = moveZ * dt / n;
            for (int k = 0; k < n; k++)
            {
                TryMove(parts, terrain, X + sx, Z);
                TryMove(parts, terrain, X, Z + sz);
            }

            float floor = FloorAt(parts, terrain, X, Z, Y);
            float roof = RoofAt(parts, terrain, X, Z, Y);
            if (Flying)
            {
                float speed = Body.Walk * FlyFactor;
                Y += ((up ? 1f : 0f) - (down ? 1f : 0f)) * speed * dt;
                VelocityY = 0f;
                if (Y < floor) Y = floor;
                OnGround = false;
            }
            else
            {
                if (OnGround && hop) VelocityY = (float)Math.Sqrt(2f * Gravity * Body.Hop);
                else if (Swimming && (hop || up)) VelocityY = Math.Max(VelocityY, 1.2f); // paddle up and out
                VelocityY -= Gravity * dt;
                float was = Y;
                Y += VelocityY * dt;
                // Walking down a step stays on the ground rather than falling off it.
                if (OnGround && VelocityY <= 0f && Y > floor && was - floor <= Body.Step) Y = floor;
                OnGround = Y <= floor + 1e-4f;
                if (OnGround) { Y = floor; VelocityY = 0f; }
            }
            if (Y + Body.Height > roof && roof > floor + Body.Height)
            {
                Y = roof - Body.Height;
                if (VelocityY > 0f) VelocityY = 0f;
            }
            if (Y + Body.Height > Ceiling) { Y = Math.Max(floor, Ceiling - Body.Height); if (VelocityY > 0f) VelocityY = 0f; }
            Swimming = !Flying && terrain.IsWater(X, Z) && Y < terrain.WaterLevel - Body.Eye * 0.3f;
        }

        /// <summary>Moves to (x, z) unless something solid is in the way. Steps up onto anything low enough.</summary>
        private bool TryMove(PartStore parts, TerrainGrid terrain, float x, float z)
        {
            ClampInside(terrain, ref x, ref z);
            if (x == X && z == Z) return false;
            if (Blocked(parts, terrain, x, z, Y)) return false;
            X = x; Z = z;
            float floor = FloorAt(parts, terrain, x, z, Y);
            if (floor > Y && (OnGround || Flying || Swimming)) Y = floor; // stepped up
            return true;
        }

        private void ClampInside(TerrainGrid terrain, ref float x, ref float z)
        {
            float mx = terrain.HalfSizeX - Body.Radius, mz = terrain.HalfSizeZ - Body.Radius;
            x = x < -mx ? -mx : (x > mx ? mx : x);
            z = z < -mz ? -mz : (z > mz ? mz : z);
        }

        /// <summary>
        /// The highest thing to stand on at (x, z) that is no higher than a step above <paramref name="feet"/>:
        /// the ground, the water (deep water holds the head above it), or the top of a part.
        /// </summary>
        public float FloorAt(PartStore parts, TerrainGrid terrain, float x, float z, float feet)
        {
            float floor = terrain.HeightAt(x, z);
            if (terrain.IsWater(x, z)) floor = Math.Max(floor, terrain.WaterLevel - Body.Eye * 0.6f);
            float reach = feet + Body.Step;
            var all = parts.All;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (!Solid(p.Kind) || !Parts.Contains(p, x, z, Body.Radius * 0.5f)) continue;
                float bottom = parts.BaseHeight(p, terrain);
                float top = TopAt(p, bottom, x, z);
                if (top <= reach && top > floor) floor = top;
            }
            return floor;
        }

        /// <summary>The lowest underside of a part above the head at (x, z), or +infinity.</summary>
        private float RoofAt(PartStore parts, TerrainGrid terrain, float x, float z, float feet)
        {
            float roof = float.PositiveInfinity;
            float from = feet + Body.Step;
            var all = parts.All;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (!Solid(p.Kind) || !Parts.Contains(p, x, z, 0f)) continue;
                float bottom = parts.BaseHeight(p, terrain);
                if (bottom >= from && bottom < roof) roof = bottom;
            }
            return roof;
        }

        /// <summary>True if the body standing at (x, z) with its feet at <paramref name="feet"/> would be inside something solid.</summary>
        public bool Blocked(PartStore parts, TerrainGrid terrain, float x, float z, float feet)
        {
            float reach = feet + Body.Step;
            if (terrain.HeightAt(x, z) > reach) return true; // a cliff of ground
            float head = feet + Body.Height;
            var all = parts.All;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (!Solid(p.Kind) || !Parts.Contains(p, x, z, Body.Radius)) continue;
                float bottom = parts.BaseHeight(p, terrain);
                if (bottom >= head) continue; // passes over the head
                if (TopAt(p, bottom, x, z) <= reach) continue; // low enough to step onto
                if (ThroughArch(p, bottom, x, z, feet, Body.Radius, Body.Height)) continue; // small enough to walk through the arch
                return true;
            }
            return false;
        }

        /// <summary>The height of a part's top at (x, z): flat for most, sloping for a ramp.</summary>
        public static float TopAt(PlacedPart p, float bottom, float x, float z)
        {
            if (p.Kind != PartKind.Ramp && p.Kind != PartKind.Steps && !MadeShapes.IsBridge(p.Kind)) return bottom + p.SizeY;
            Local(p, x, z, out _, out float lz);
            float t = lz / p.SizeZ + 0.5f;
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            // Bridge: the humped deck (its low side walls are stepped over).
            if (MadeShapes.IsBridge(p.Kind)) return bottom + MadeShapes.DeckAt(p.Kind, t) * p.Scale;
            // Steps: three flat treads, each a third of the height higher.
            if (p.Kind == PartKind.Steps) t = Math.Min(3, (int)(t * 3f) + 1) / 3f;
            return bottom + p.SizeY * t;
        }

        /// <summary>True if a body this wide and tall fits through the arch of an arched wall or archway at (x, z).</summary>
        internal static bool ThroughArch(PlacedPart p, float bottom, float x, float z, float feet, float radius, float height)
        {
            float half, top;
            if (p.Kind == PartKind.ArchedWall) { half = MadeShapes.ArchHalfWidth; top = MadeShapes.ArchTop; }
            else if (p.Kind == PartKind.Archway) { half = MadeShapes.ArchwayHalfWidth; top = MadeShapes.ArchwayTop; }
            else if (p.Kind == PartKind.ToriiGate) { half = MadeShapes.ToriiHalfWidth; top = MadeShapes.ToriiTop; }
            else if (p.Kind == PartKind.MoonGate) { half = MadeShapes.MoonGateHalfWidth; top = MadeShapes.MoonGateTop; }
            else if (p.Kind == PartKind.Cloister) { half = p.Info.SizeX * 0.5f; top = MadeShapes.CloisterSpring; }
            else return false;
            Local(p, x, z, out float lx, out _);
            half *= p.Scale;
            return Math.Abs(lx) + radius * 0.5f <= half && feet + height <= bottom + top * p.Scale && feet >= bottom - 0.05f;
        }

        /// <summary>A tank-space point in a part's own (unscaled-by-rotation) frame, in metres.</summary>
        public static void Local(PlacedPart p, float x, float z, out float lx, out float lz)
        {
            float dx = x - p.X, dz = z - p.Z;
            double a = -p.Rotation * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            lx = dx * c + dz * s;
            lz = -dx * s + dz * c;
        }

        /// <summary>
        /// The first solid part a ray hits within maxDistance (each part as its box), or null. Used to
        /// pick what the crosshair is on. distance is how far along the ray the hit is.
        /// </summary>
        public static PlacedPart RayPart(PartStore parts, TerrainGrid terrain, float ox, float oy, float oz,
                                         float dx, float dy, float dz, float maxDistance, out float distance)
        {
            PlacedPart best = null;
            distance = maxDistance;
            var all = parts.All;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                float bottom = parts.BaseHeight(p, terrain);
                // The ray in the part's frame (rotation only; sizes are already scaled).
                Local(p, ox, oz, out float lox, out float loz);
                double a = -p.Rotation * Math.PI / 180.0;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                float ldx = dx * c + dz * s, ldz = -dx * s + dz * c;
                float hx = 0.5f * p.SizeX, hz = 0.5f * p.SizeZ;
                float tMin = 0f, tMax = distance;
                if (!Slab(lox, ldx, -hx, hx, ref tMin, ref tMax)) continue;
                if (!Slab(oy, dy, bottom, bottom + p.SizeY, ref tMin, ref tMax)) continue;
                if (!Slab(loz, ldz, -hz, hz, ref tMin, ref tMax)) continue;
                if (tMin < distance) { distance = tMin; best = p; }
            }
            return best;
        }

        private static bool Slab(float o, float d, float lo, float hi, ref float tMin, ref float tMax)
        {
            if (Math.Abs(d) < 1e-8f) return o >= lo && o <= hi;
            float t0 = (lo - o) / d, t1 = (hi - o) / d;
            if (t0 > t1) { float t = t0; t0 = t1; t1 = t; }
            if (t0 > tMin) tMin = t0;
            if (t1 < tMax) tMax = t1;
            return tMin <= tMax;
        }
    }
}
