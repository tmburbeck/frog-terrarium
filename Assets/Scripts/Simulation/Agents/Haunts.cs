using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// How frogs live with the habitat you build (realistic behaviour part 4).
    /// <list type="bullet">
    /// <item><b>Favourite resting spots.</b> Many frogs are faithful to a daytime retreat: radio-tracked
    /// tree frogs go back to the same hollow, leaf or crevice day after day, and White's tree frogs in
    /// captivity famously pick "their" spot. A frog that has a good nap under cover (or, for a tree frog,
    /// up on a perch) makes that spot its favourite and walks back to it when it next wants to rest.</item>
    /// <item><b>When you rebuild.</b> If its favourite spot loses its cover or perch, or turns into water,
    /// the frog finds that out when it gets there, gives up on it and settles somewhere new.</item>
    /// <item><b>Something new.</b> When a new piece goes in, bold frogs nearby come over to check it out
    /// for a couple of minutes; shy ones mostly leave it alone (individual frogs differ in how they
    /// treat novel objects).</item>
    /// </list>
    /// Favourite spots are saved (version 56); what is new is worked out from the parts and not saved.
    /// </summary>
    public static class Haunts
    {
        /// <summary>A frog that has slept this many seconds on a good spot makes it its favourite.</summary>
        public const float AdoptAfter = 20f;
        /// <summary>A frog walks back to its favourite spot to rest if it is within this distance (metres).</summary>
        public const float ReturnRange = 6f;
        /// <summary>Within this distance (metres) a frog counts as at its favourite spot.</summary>
        public const float AtSpot = 0.3f;
        /// <summary>A frog gives up walking to its spot after this many seconds and sleeps where it is.</summary>
        public const float WalkSeconds = 30f;
        /// <summary>A new piece stays interesting for this many seconds...</summary>
        public const float NewFor = 150f;
        /// <summary>...to frogs within this distance (metres).</summary>
        public const float NoticeRange = 5f;

        /// <summary>True if a spot is a good retreat for this species: under cover, or for a tree frog on a perch, and not under water.</summary>
        public static bool GoodRetreat(World world, FrogSpecies sp, float x, float z)
        {
            if (world.Parts.Count == 0 || world.Terrain.IsWater(x, z)) return false;
            if (world.Parts.CoverAt(x, z, world.HalfSizeX, world.HalfSizeZ)) return true;
            return sp.LikesPerches && world.Parts.PerchAt(x, z, world.HalfSizeX, world.HalfSizeZ);
        }

        /// <summary>Squared distance from a frog to its favourite spot (or infinity if it has none).</summary>
        public static float DistanceSq(AgentStore a, int i)
        {
            if (!a.HasHaunt[i]) return float.MaxValue;
            float dx = a.HauntX[i] - a.PosX[i], dz = a.HauntZ[i] - a.PosZ[i];
            return dx * dx + dz * dz;
        }
    }

    /// <summary>The pieces put into the tank lately, which curious frogs come to look at (not saved).</summary>
    public sealed class NewPieces
    {
        public struct Piece { public int Id; public float X, Z; public double Since; }

        private readonly HashSet<int> _known = new HashSet<int>();
        private readonly List<Piece> _new = new List<Piece>();
        private World _world;
        private int _version = -1;

        public IReadOnlyList<Piece> Recent => _new;

        /// <summary>Notices pieces added since last time (none the first time it looks at a tank) and forgets old news.</summary>
        public void Update(World world)
        {
            var parts = world.Parts;
            if (world != _world)
            {
                _world = world;
                _version = -1;
                _new.Clear();
                _known.Clear();
                foreach (var p in parts.All) _known.Add(p.Id);
                _version = parts.Version;
            }
            if (parts.Version != _version)
            {
                _version = parts.Version;
                foreach (var p in parts.All)
                    if (_known.Add(p.Id) && _new.Count < 32)
                        _new.Add(new Piece { Id = p.Id, X = p.X, Z = p.Z, Since = world.SimTime });
                if (_known.Count > parts.Count * 2 + 64)
                {
                    _known.Clear();
                    foreach (var p in parts.All) _known.Add(p.Id);
                }
            }
            for (int k = _new.Count - 1; k >= 0; k--)
                if (world.SimTime - _new[k].Since > Haunts.NewFor || parts.Find(_new[k].Id) == null) _new.RemoveAt(k);
        }

        /// <summary>The newest piece within reach of a spot, or -1.</summary>
        public int Nearest(float x, float z, float reach)
        {
            int best = -1;
            float bestD = reach * reach;
            for (int k = 0; k < _new.Count; k++)
            {
                float dx = _new[k].X - x, dz = _new[k].Z - z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }
    }
}
