using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Moves every agent along the velocity its brain chose, 30 times per second, so motion stays
    /// smooth even though decisions are made only 10 times per second. Agents walk on the terrain,
    /// bounce off the tank walls, and frogs swim at half speed. Insects turn back at the water's edge,
    /// and tadpoles turn back before leaving the water.
    /// Frogs riding a playground piece follow the piece's route instead (see Playground), and frogs
    /// up on a wall follow the wall tops (see WallWalks).
    /// Before each step it remembers where everyone was, so the game can draw them part way
    /// between steps (see <see cref="SmoothMotion"/>).
    /// </summary>
    public sealed class MovementSystem : ISimSystem
    {
        public const int Rate = 30;

        public string Name => "Movement";
        public int TicksPerSecond => Rate;

        private readonly RidePath _ride = new RidePath();
        /// <summary>The route of each frog up on a wall, by frog id.</summary>
        private readonly Dictionary<int, WallPath> _walks = new Dictionary<int, WallPath>();

        private WallPath WalkOf(int frogId)
        {
            if (_walks.TryGetValue(frogId, out var path)) return path;
            if (_walks.Count >= 64) _walks.Clear(); // routes of frogs long since down; the rest are soon worked out again
            return _walks[frogId] = new WallPath();
        }

        public void Tick(World world, float dt)
        {
            var a = world.Agents;
            var terrain = world.Terrain;
            a.RememberPositions(); // so the game can draw each agent smoothly between this step and the last
            int racing = world.Derby.RacingId;
            for (int i = 0; i < a.Count; i++)
            {
                if (racing != 0 && a.Id[i] == racing) continue; // the derby moves it (see DerbyBoard)
                if (a.RidePart[i] != 0)
                {
                    if (WallWalks.IsWalking(world, i))
                    {
                        WallWalks.Advance(world, i, dt, WalkOf(a.Id[i]));
                        continue;
                    }
                    // Riding a playground piece: follow its route instead of walking.
                    Playground.Advance(world, i, dt, _ride);
                    continue;
                }
                bool young = a.IsAquaticYoung(i); // (these swim under bridges, everyone else goes over them)
                bool wet = young ? terrain.IsWater(a.PosX[i], a.PosZ[i]) : InWater(world, a.PosX[i], a.PosZ[i]);
                float slow = a.Kind[i] == AgentKind.Frog && wet ? 0.5f : 1f;
                float x = a.PosX[i] + a.VelX[i] * slow * dt;
                float z = a.PosZ[i] + a.VelZ[i] * slow * dt;
                if (terrain.Round)
                {
                    if (!terrain.Contains(x, z))
                    {
                        // Bounce off the curved glass: turn back the part of the movement that goes outwards.
                        float len = (float)System.Math.Sqrt(x * x + z * z), nx = x / len, nz = z / len;
                        float outward = a.VelX[i] * nx + a.VelZ[i] * nz;
                        if (outward > 0f) { a.VelX[i] -= 2f * outward * nx; a.VelZ[i] -= 2f * outward * nz; }
                        terrain.KeepInside(ref x, ref z);
                    }
                }
                else
                {
                    if (x < -world.HalfSizeX || x > world.HalfSizeX) { a.VelX[i] = -a.VelX[i]; x = Clamp(x, -world.HalfSizeX, world.HalfSizeX); }
                    if (z < -world.HalfSizeZ || z > world.HalfSizeZ) { a.VelZ[i] = -a.VelZ[i]; z = Clamp(z, -world.HalfSizeZ, world.HalfSizeZ); }
                }
                bool turnBack = a.Kind[i] == AgentKind.Insect ? !wet && InWater(world, x, z) // crickets stay out of the water, and on a bridge
                              : young && wet && !terrain.IsWater(x, z);                      // tadpoles stay in it
                if (turnBack)
                {
                    // Turn back at the shore.
                    a.VelX[i] = -a.VelX[i];
                    a.VelZ[i] = -a.VelZ[i];
                    x = a.PosX[i];
                    z = a.PosZ[i];
                }
                a.PosX[i] = x;
                a.PosZ[i] = z;
                a.PosY[i] = young ? SurfaceHeight(terrain, x, z) : SurfaceHeight(world, x, z);
            }
        }

        /// <summary>Where an agent stands: on the ground, or floating on the water surface.</summary>
        public static float SurfaceHeight(TerrainGrid terrain, float x, float z)
        {
            float ground = terrain.HeightAt(x, z);
            return ground < terrain.WaterLevel ? terrain.WaterLevel : ground;
        }

        /// <summary>Where an agent stands, counting bridges: on a bridge's deck if it is over one.</summary>
        public static float SurfaceHeight(World world, float x, float z)
        {
            float h = SurfaceHeight(world.Terrain, x, z);
            float deck = world.Parts.BridgeTop(world.Terrain, x, z);
            return deck > h ? deck : h;
        }

        /// <summary>True if an animal here is in the water: over a pool, and not up on a bridge or boardwalk.</summary>
        public static bool InWater(World world, float x, float z)
            => world.Terrain.IsWater(x, z) && world.Parts.BridgeTop(world.Terrain, x, z) <= world.Terrain.WaterLevel;

        /// <summary>How deep the water is that an animal here is in: 0 on dry ground, and up on a bridge or boardwalk.</summary>
        public static float WaterDepth(World world, float x, float z) => InWater(world, x, z) ? world.Terrain.WaterDepthAt(x, z) : 0f;

        /// <summary>
        /// True if a frog can drink from a pool or lay eggs in it: it is in the water, or it stopped on a
        /// deck to reach down (it does that only when bridges cover all the water, see BrainSystem).
        /// </summary>
        public static bool ReachesWater(World world, int i)
        {
            var a = world.Agents;
            float x = a.PosX[i], z = a.PosZ[i];
            return InWater(world, x, z) || (a.Goal[i] == Goal.Drink || a.Goal[i] == Goal.LayEggs) && a.VelX[i] == 0f && a.VelZ[i] == 0f && world.Terrain.IsWater(x, z);
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }
}
