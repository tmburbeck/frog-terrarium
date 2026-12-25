using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Frogs walking along the tops of walls. An exploring frog near a wall now and then climbs up at
    /// one end, ambles along the top from wall to wall (over pillars and round corners), stops half
    /// way to look out over the tank, and leaps down at the far end.
    ///
    /// A walk uses the same per-frog fields as a playground ride, so it needs nothing new in the save:
    /// <see cref="AgentStore.RidePart"/> is the wall it climbed, RideTime how long ago, and the
    /// target position is the foot of the climb, which says which end and which side. The goal stays
    /// Wander. Everything else (the route) is worked out from the walls (see <see cref="WallPath"/>).
    /// </summary>
    public static class WallWalks
    {
        /// <summary>An exploring frog looks for walls this close, in metres.</summary>
        public const float NoticeRange = 2.5f;
        /// <summary>How often a frog with a wall in reach climbs it, each time it picks somewhere to wander.</summary>
        public const float Liking = 0.12f, ClimberLiking = 0.25f;
        /// <summary>The highest wall top an ordinary frog can jump onto, and one with sticky toes or claws can climb, in metres.</summary>
        public const float JumpHeight = 0.8f, ClimbHeight = 2.5f;
        /// <summary>The most wall pieces in one walk.</summary>
        public const int MaxWalls = 10;
        /// <summary>A frog this close to the foot of the climb starts up, in metres.</summary>
        public const float StartDistance = 0.05f;
        /// <summary>A walker further than this from its route (the wall was moved or taken away) drops to the ground, in metres.</summary>
        public const float LostDistance = 0.4f;

        /// <summary>The pieces with a top a frog can walk along. (A moon gate's top is a steep tiled roof.)</summary>
        public static bool Takes(PartKind kind) =>
            kind == PartKind.Wall || kind == PartKind.TallWall || kind == PartKind.RetainingWall || kind == PartKind.ArchedWall
            || kind == PartKind.RuinedWall || kind == PartKind.GreatWall || kind == PartKind.PaintedWall;

        /// <summary>How high a wall's walkway is above its base at its size (the highest point, for a ruined wall).</summary>
        public static float WalkHeight(PlacedPart p) =>
            (p.Kind == PartKind.GreatWall ? MadeShapes.GreatWallWalk + 0.01f : p.Info.SizeY) * p.Scale;

        /// <summary>The highest wall this frog gets up.</summary>
        public static float Reach(AgentStore a, int i) => Playground.HasStickyFeet(a, i) ? ClimbHeight : JumpHeight;

        /// <summary>True if this frog is up on a wall (or climbing or leaping off it) right now.</summary>
        public static bool IsWalking(World world, int i)
        {
            int ride = world.Agents.RidePart[i];
            if (ride == 0) return false;
            var p = world.Parts.Find(ride);
            return p != null && Takes(p.Kind);
        }

        /// <summary>
        /// The ground beside a wall where a frog starts its climb: near the end and on the side closest
        /// to it, or another corner if that one is outside the tank or in the water. False if none will do.
        /// </summary>
        public static bool Foot(World world, PlacedPart wall, float fromX, float fromZ, out float x, out float z)
        {
            Walker.Local(wall, fromX, fromZ, out float lx, out float lz);
            float end = lx < 0f ? -1f : 1f, side = lz < 0f ? -1f : 1f;
            for (int k = 0; k < 4; k++)
            {
                float e = (k & 1) == 0 ? end : -end, s = (k & 2) == 0 ? side : -side;
                ToWorld(wall, e * (0.5f * wall.SizeX - Inset(wall)), s * (0.5f * wall.SizeZ + 0.1f), out x, out z);
                if (Inside(world, x, z) && !world.Terrain.IsWater(x, z)) return true;
            }
            x = z = 0f;
            return false;
        }

        /// <summary>Starts a frog up a wall from where it stands. Its target must be the foot of the climb.</summary>
        public static void Start(World world, int i, PlacedPart wall)
        {
            var a = world.Agents;
            a.RidePart[i] = wall.Id;
            a.RideTime[i] = 0f;
            a.TargetId[i] = wall.Id;
            a.VelX[i] = 0f; a.VelZ[i] = 0f;
        }

        /// <summary>Moves a frog on a wall one step along its route. Called by MovementSystem instead of normal walking.</summary>
        public static void Advance(World world, int i, float dt, WallPath path)
        {
            var a = world.Agents;
            if (!path.Refresh(world, i)) { Playground.StopRiding(world, i); return; }
            a.RideTime[i] += dt;
            path.Sample(a.RideTime[i], out float x, out float y, out float z, out float vx, out float vz);
            float dx = x - a.PosX[i], dz = z - a.PosZ[i];
            if (dx * dx + dz * dz > LostDistance * LostDistance) { Playground.StopRiding(world, i); return; }
            a.PosX[i] = x; a.PosY[i] = y; a.PosZ[i] = z;
            a.VelX[i] = vx; a.VelZ[i] = vz;
            if (a.RideTime[i] >= path.Duration)
            {
                a.Timer[i] = 0f; // down again: pick somewhere new to go
                Playground.StopRiding(world, i);
            }
        }

        /// <summary>How far from a wall's end a frog climbs up and leaps off.</summary>
        internal static float Inset(PlacedPart p) => Math.Min(0.15f, 0.25f * p.SizeX);

        internal static bool Inside(World world, float x, float z) =>
            Math.Abs(x) <= world.HalfSizeX - 0.05f && Math.Abs(z) <= world.HalfSizeZ - 0.05f;

        /// <summary>A point in a part's own frame, in metres (already at its size), to tank space.</summary>
        internal static void ToWorld(PlacedPart p, float lx, float lz, out float x, out float z)
        {
            Parts.DirToWorld(p.Rotation, lx, lz, out float ox, out float oz);
            x = p.X + ox; z = p.Z + oz;
        }
    }

    /// <summary>
    /// One frog's route over the walls: up, along the tops and down. Kept between steps and worked
    /// out again only when the parts or the ground change.
    /// </summary>
    public sealed class WallPath
    {
        /// <summary>Walls whose ends are this close are one walk: end to end, or a pillar apart, in metres.</summary>
        public const float JoinGap = 0.32f;
        /// <summary>The biggest step up or down from one wall top to the next, in metres.</summary>
        public const float StepHeight = 0.4f;
        /// <summary>Free space a frog needs above a wall top, in metres.</summary>
        public const float HeadRoom = 0.25f;
        private const float ClimbSpeed = 0.35f, JumpSpeed = 2f;

        private struct Point
        {
            public float X, Y, Z;
            /// <summary>Which way the frog faces on the way here, and while it waits here.</summary>
            public float DirX, DirZ, LookX, LookZ;
            public float Speed, Move, Wait;
        }

        private readonly List<Point> _points = new List<Point>();
        private readonly List<PlacedPart> _walls = new List<PlacedPart>();
        private int _wallId, _partsVersion = -1, _groundVersion = -1;
        private float _footX, _footZ;
        private bool _ok;

        /// <summary>How long the whole walk takes, in seconds.</summary>
        public float Duration { get; private set; }
        /// <summary>The walls it goes along, in order.</summary>
        public IReadOnlyList<PlacedPart> Walls => _walls;

        /// <summary>Makes sure this is the route of the walk frog i is on. False if there is no way along any more.</summary>
        public bool Refresh(World world, int i)
        {
            var a = world.Agents;
            if (_wallId == a.RidePart[i] && _footX == a.TargetX[i] && _footZ == a.TargetZ[i]
                && _partsVersion == world.Parts.Version && _groundVersion == world.Terrain.Version) return _ok;
            return Build(world, i, world.Parts.Find(a.RidePart[i]), a.TargetX[i], a.TargetZ[i]);
        }

        /// <summary>Works out frog i's route up a wall from the foot of the climb. False if it can't get up there.</summary>
        public bool Build(World world, int i, PlacedPart wall, float footX, float footZ)
        {
            _wallId = wall?.Id ?? 0; _footX = footX; _footZ = footZ;
            _partsVersion = world.Parts.Version; _groundVersion = world.Terrain.Version;
            _points.Clear(); _walls.Clear();
            Duration = 0f;
            _ok = wall != null && WallWalks.Takes(wall.Kind) && Lay(world, i, wall);
            return _ok;
        }

        private bool Lay(World world, int i, PlacedPart wall)
        {
            var a = world.Agents;
            var parts = world.Parts;
            float ground = MovementSystem.SurfaceHeight(world.Terrain, _footX, _footZ);
            if (!Clear(world, wall)) return false;
            Walker.Local(wall, _footX, _footZ, out float flx, out float flz);
            float end = flx < 0f ? -1f : 1f, inset = WallWalks.Inset(wall);
            float walk = SpeciesCatalog.FrogOf(a, i).WanderSpeed;
            bool climbs = Playground.HasStickyFeet(a, i);

            // Up the side, near the end: tree frogs climb it, the others jump.
            float startX = end * (0.5f * wall.SizeX - inset);
            float top = TopAt(world, wall, startX);
            if (top - ground > WallWalks.Reach(a, i)) return false;
            Parts.DirToWorld(wall.Rotation, 0f, flz < 0f ? 1f : -1f, out float inX, out float inZ);
            Add(_footX, ground, _footZ, 0f, inX, inZ);
            Add(_footX, Math.Max(ground, top + (climbs ? 0f : 0.08f)), _footZ, climbs ? ClimbSpeed : JumpSpeed, inX, inZ);
            WallWalks.ToWorld(wall, startX, 0f, out float x, out float z);
            Add(x, top, z, climbs ? ClimbSpeed : 1f, inX, inZ);

            // Along the tops, from wall to wall, until there is no next one.
            var cur = wall;
            float from = startX, towards = -end;
            while (true)
            {
                _walls.Add(cur);
                var next = _walls.Count < WallWalks.MaxWalls ? Next(world, cur, towards, out float entry, out float overX, out float overY, out float overZ) : None(out entry, out overX, out overY, out overZ);
                float half = 0.5f * cur.SizeX;
                float to = towards * (next != null ? half : half - WallWalks.Inset(cur));
                Along(world, cur, from, to, walk);
                if (next == null) { from = to; break; }
                if (overY > float.MinValue) Add(overX, overY, overZ, walk, 0f, 0f);
                cur = next;
                towards = -entry;
                from = entry * 0.5f * cur.SizeX;
                WallWalks.ToWorld(cur, from, 0f, out x, out z);
                Add(x, TopAt(world, cur, from), z, walk, 0f, 0f);
            }

            LookOut(a.Id[i], wall);

            // Down: a leap off the side with the best landing.
            float side = Landing(world, cur, from, a.Id[i]);
            WallWalks.ToWorld(cur, from, side * (0.5f * cur.SizeZ + 0.12f), out float ex, out float ez);
            WallWalks.ToWorld(cur, from, side * (0.5f * cur.SizeZ + 0.35f), out float lx, out float lz);
            Add(ex, TopAt(world, cur, from) + 0.06f, ez, JumpSpeed, 0f, 0f);
            Add(lx, MovementSystem.SurfaceHeight(world, lx, lz), lz, JumpSpeed, 0f, 0f);
            return true;
        }

        private static PlacedPart None(out float entry, out float x, out float y, out float z)
        {
            entry = x = z = 0f; y = float.MinValue;
            return null;
        }

        /// <summary>The points along one wall's top. A ruined wall goes up and down over its stumps.</summary>
        private void Along(World world, PlacedPart p, float from, float to, float speed)
        {
            int steps = p.Kind == PartKind.RuinedWall ? MadeShapes.RuinSlices : 2;
            for (int k = 1; k <= steps; k++)
            {
                float lx = from + (to - from) * k / steps;
                WallWalks.ToWorld(p, lx, 0f, out float x, out float z);
                Add(x, TopAt(world, p, lx), z, speed, 0f, 0f);
            }
        }

        /// <summary>Half way along it sits a moment and looks out sideways over the tank.</summary>
        private void LookOut(int frogId, PlacedPart wall)
        {
            int k = Math.Max(2, (_points.Count + 2) / 2);
            if (k >= _points.Count) k = _points.Count - 1;
            float taste = BrainSystem.Favourite(frogId, wall.Id) / 3f; // 0 to 1, always the same for this frog and wall
            var p = _points[k];
            float s = taste < 0.5f ? 1f : -1f;
            p.LookX = -p.DirZ * s; p.LookZ = p.DirX * s;
            p.Wait = 2f + 4f * taste;
            _points[k] = p;
            Duration += p.Wait;
        }

        /// <summary>The height of a wall's walkway at lx along it (never below the soil banked up against it).</summary>
        public static float TopAt(World world, PlacedPart p, float lx)
        {
            float h = p.Kind == PartKind.RuinedWall ? MadeShapes.RuinTopAt(lx / p.Scale) * p.Scale : WallWalks.WalkHeight(p);
            WallWalks.ToWorld(p, lx, 0f, out float x, out float z);
            return Math.Max(world.Parts.BaseHeight(p, world.Terrain) + h, world.Terrain.HeightAt(x, z));
        }

        /// <summary>True if nothing stands on the wall or hangs low over it.</summary>
        private static bool Clear(World world, PlacedPart p)
        {
            float top = world.Parts.BaseHeight(p, world.Terrain) + WallWalks.WalkHeight(p);
            foreach (var q in world.Parts.All)
            {
                if (q.Id == p.Id || !Walker.Solid(q.Kind) || !Parts.FootprintsOverlap(p, q)) continue;
                float bottom = world.Parts.BaseHeight(q, world.Terrain);
                if (bottom < top + HeadRoom && bottom + q.SizeY > top + 0.02f) return false;
            }
            return true;
        }

        /// <summary>
        /// The next wall beyond one end of a wall: the nearest one with an end close by, at about the
        /// same height. Anything between the two (a pillar) is stepped over if it is low enough.
        /// </summary>
        private PlacedPart Next(World world, PlacedPart cur, float end, out float entry, out float overX, out float overY, out float overZ)
        {
            None(out entry, out overX, out overY, out overZ);
            PlacedPart best = null;
            float bestD2 = JoinGap * JoinGap;
            float edge = end * 0.5f * cur.SizeX, top = TopAt(world, cur, edge);
            WallWalks.ToWorld(cur, edge, 0f, out float ex, out float ez);
            foreach (var q in world.Parts.All)
            {
                if (!WallWalks.Takes(q.Kind) || _walls.Contains(q)) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    WallWalks.ToWorld(q, s * 0.5f * q.SizeX, 0f, out float qx, out float qz);
                    float d2 = (qx - ex) * (qx - ex) + (qz - ez) * (qz - ez);
                    if (d2 >= bestD2) continue;
                    float qTop = TopAt(world, q, s * 0.5f * q.SizeX);
                    if (Math.Abs(qTop - top) > StepHeight || !Clear(world, q)) continue;
                    if (!Over(world, cur, q, 0.5f * (ex + qx), 0.5f * (ez + qz), Math.Max(top, qTop), out float y)) continue;
                    bestD2 = d2; best = q; entry = s;
                    overX = 0.5f * (ex + qx); overZ = 0.5f * (ez + qz); overY = y;
                }
            }
            return best;
        }

        /// <summary>What is in the gap between two walls. False if it is too tall; y is its top if it sticks up, else MinValue.</summary>
        private static bool Over(World world, PlacedPart from, PlacedPart to, float x, float z, float top, out float y)
        {
            y = float.MinValue;
            foreach (var q in world.Parts.All)
            {
                if (q.Id == from.Id || q.Id == to.Id || !Walker.Solid(q.Kind) || !Parts.Contains(q, x, z, 0f)) continue;
                float bottom = world.Parts.BaseHeight(q, world.Terrain), qTop = bottom + q.SizeY;
                if (qTop > top + 0.02f && bottom < top + HeadRoom) y = Math.Max(y, qTop);
            }
            if (y == float.MinValue) return true;
            if (y > top + StepHeight) return false;
            // Something resting on the pillar leaves no room to step over it.
            foreach (var q in world.Parts.All)
            {
                if (!Walker.Solid(q.Kind) || !Parts.Contains(q, x, z, 0f)) continue;
                float bottom = world.Parts.BaseHeight(q, world.Terrain);
                if (bottom >= y - 0.02f && bottom < y + HeadRoom) return false;
            }
            return true;
        }

        /// <summary>Which side to leap down on: inside the tank, then dry, then clear of other parts, else its favourite.</summary>
        private static float Landing(World world, PlacedPart p, float lx, int frogId)
        {
            float bestSide = 1f, bestScore = float.MinValue;
            for (int s = -1; s <= 1; s += 2)
            {
                WallWalks.ToWorld(p, lx, s * (0.5f * p.SizeZ + 0.35f), out float x, out float z);
                float score = (WallWalks.Inside(world, x, z) ? 4f : 0f) + (world.Terrain.IsWater(x, z) ? 0f : 2f)
                            + (world.Parts.PartAt(x, z, world.Terrain) == null ? 1f : 0f) + ((frogId & 1) == (s + 1) / 2 ? 0.5f : 0f);
                if (score > bestScore) { bestScore = score; bestSide = s; }
            }
            return bestSide;
        }

        /// <summary>Adds a point. Faces the way it is going, or (dirX, dirZ) where that is given.</summary>
        private void Add(float x, float y, float z, float speed, float dirX, float dirZ)
        {
            var p = new Point { X = x, Y = y, Z = z, Speed = speed, DirX = dirX, DirZ = dirZ };
            if (_points.Count > 0)
            {
                var q = _points[_points.Count - 1];
                float dx = x - q.X, dy = y - q.Y, dz = z - q.Z;
                float flat = (float)Math.Sqrt(dx * dx + dz * dz), length = (float)Math.Sqrt(flat * flat + dy * dy);
                if (length < 1e-4f) return;
                p.Move = length / Math.Max(0.05f, speed);
                if (dirX == 0f && dirZ == 0f)
                {
                    if (flat > 1e-4f) { p.DirX = dx / flat; p.DirZ = dz / flat; }
                    else { p.DirX = q.DirX; p.DirZ = q.DirZ; }
                }
            }
            p.LookX = p.DirX; p.LookZ = p.DirZ;
            _points.Add(p);
            Duration += p.Move;
        }

        /// <summary>
        /// Where the frog is at a time into the walk. (vx, vz) points the way it faces, as long as its
        /// speed, or tiny while it sits.
        /// </summary>
        public void Sample(float t, out float x, out float y, out float z, out float vx, out float vz)
        {
            Point p = _points[0];
            for (int k = 1; k < _points.Count; k++)
            {
                var q = p;
                p = _points[k];
                if (t < p.Move)
                {
                    float f = t / p.Move;
                    x = q.X + (p.X - q.X) * f; y = q.Y + (p.Y - q.Y) * f; z = q.Z + (p.Z - q.Z) * f;
                    vx = p.DirX * p.Speed; vz = p.DirZ * p.Speed;
                    return;
                }
                t -= p.Move;
                if (t < p.Wait) break;
                t -= p.Wait;
            }
            x = p.X; y = p.Y; z = p.Z;
            vx = p.LookX * 1e-4f; vz = p.LookZ * 1e-4f;
        }
    }
}
