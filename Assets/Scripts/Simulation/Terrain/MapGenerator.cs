using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Makes the ground of a new tank from its map settings (see <see cref="MapSettings"/>): the
    /// biome decides the shape (hills, dunes, a stream, islands, a volcano, terraces, a canyon...) and the sliders make it
    /// hillier, wetter or greener. The same settings always give the same tank.
    /// Uses the "mapgen" random stream only.
    /// </summary>
    public static class MapGenerator
    {
        /// <summary>The classic starter tank, as every game had before biomes.</summary>
        public static void Generate(World world) => Generate(world, MapSettings.Classic(world.Seed));

        public static void Generate(World world, MapSettings settings)
        {
            settings = settings.Clamped();
            var t = world.Terrain;
            var rng = world.Random.Get("mapgen");
            switch (settings.Biome)
            {
                case Biome.Rainforest: Rainforest(t, rng, settings); break;
                case Biome.Desert: Desert(t, rng, settings); break;
                case Biome.Riverbank: Riverbank(t, rng, settings); break;
                case Biome.Islands: Islands(t, rng, settings); break;
                case Biome.Volcanic: Volcanic(t, rng, settings); break;
                case Biome.CloudForest: CloudForest(t, rng, settings); break;
                case Biome.Mangrove: Mangrove(t, rng, settings); break;
                case Biome.Canyon: Canyon(t, rng, settings); break;
                case Biome.Savanna: Savanna(t, rng, settings); break;
                case Biome.SnowyPeaks: SnowyPeaks(t, rng, settings); break;
                case Biome.Cavern: Cavern(t, rng, settings); break;
                default: Classic(t, rng, settings); break;
            }
            t.MarkAllChanged();
        }

        /// <summary>
        /// Gentle hills rising to the back wall, one pool, and patches of moss, sand and rock. With all
        /// sliders at 1 this is exactly the starter tank of earlier versions.
        /// </summary>
        private static void Classic(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            // Three layers of smooth random bumps (value noise), large to small.
            var hills = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);

            // The pool sits somewhere away from the walls.
            float poolX = rng.Range(-t.HalfSizeX * 0.5f, t.HalfSizeX * 0.5f);
            float poolZ = rng.Range(-t.HalfSizeZ * 0.4f, t.HalfSizeZ * 0.4f);
            float poolR = Math.Min(t.HalfSizeX, t.HalfSizeZ) * rng.Range(0.3f, 0.42f) * PoolScale(s.Water);
            float mossAbove = 0.35f - (s.Plants - 1f) * 0.5f;
            float rockBelow = -0.55f + (s.Plants - 1f) * 0.25f;

            for (int pz = 0; pz < t.PointsZ; pz++)
            {
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float h = TerrainGrid.DefaultBaseHeight
                              + s.Hills * 0.45f * hills.Sample(x * 0.15f + phase, z * 0.15f)
                              + s.Hills * 0.12f * bumps.Sample(x * 0.6f, z * 0.6f + phase);

                    // Ground rises toward the back wall, like a sloped vivarium.
                    h += 0.35f * (z + t.HalfSizeZ) / (2f * t.HalfSizeZ);

                    float d = Distance(x, z, poolX, poolZ, poolR);
                    h = DigPool(t, h, d, 0.35f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);

                    float p = patches.Sample(x * 0.35f + 31f, z * 0.35f - 17f);
                    GroundLayer layer;
                    if (d < 1.45f && h < t.WaterLevel + 0.15f) layer = GroundLayer.Sand; // shoreline
                    else if (p > mossAbove) layer = GroundLayer.Moss;
                    else if (p < rockBelow) layer = GroundLayer.Rock;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
            }
        }

        /// <summary>Steep hills, two to four pools (more with more water) and moss nearly everywhere.</summary>
        private static void Rainforest(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var hills = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            int pools = 2 + (int)Math.Round(s.Water);
            var pool = Pools(t, rng, pools, 0.18f, 0.26f, PoolScale(s.Water));
            float mossAbove = -0.35f - (s.Plants - 1f) * 0.6f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float h = TerrainGrid.DefaultBaseHeight + 0.15f
                              + s.Hills * (0.75f * hills.Sample(x * 0.18f + phase, z * 0.18f)
                              + 0.2f * bumps.Sample(x * 0.7f, z * 0.7f + phase));
                    h += 0.5f * (z + t.HalfSizeZ) / (2f * t.HalfSizeZ);
                    float d = NearestPool(x, z, pool, out _);
                    h = DigPool(t, h, d, 0.3f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.4f + 11f, z * 0.4f - 5f);
                    GroundLayer layer;
                    if (d < 1.35f && h < t.WaterLevel + 0.1f) layer = GroundLayer.Sand;
                    else if (p > mossAbove) layer = GroundLayer.Moss;
                    else if (h > 1.9f) layer = GroundLayer.Rock;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>Long dunes, red rock outcrops and one small oasis (none at the lowest water setting).</summary>
        private static void Desert(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var dunes = new ValueNoise(rng, 8);
            var ripples = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            float angle = rng.Range(0f, (float)Math.PI);
            float ca = (float)Math.Cos(angle), sa = (float)Math.Sin(angle);
            var pool = Pools(t, rng, s.Water < 0.25f ? 0 : 1, 0.16f, 0.22f, PoolScale(s.Water));
            float mossBand = 0.35f * s.Plants;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    // Dunes are long ridges: noise stretched along one direction and folded into crests.
                    float u = x * ca + z * sa, v = -x * sa + z * ca;
                    float ridge = 1f - Math.Abs(dunes.Sample(u * 0.09f + phase, v * 0.35f));
                    float h = TerrainGrid.DefaultBaseHeight
                              + s.Hills * (0.6f * ridge * ridge - 0.15f + 0.04f * ripples.Sample(u * 1.6f, v * 1.6f + phase));
                    float d = NearestPool(x, z, pool, out _);
                    h = DigPool(t, h, d, 0.3f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.3f - 7f, z * 0.3f + 3f);
                    GroundLayer layer;
                    if (d < 1.2f && h < t.WaterLevel + 0.12f) layer = GroundLayer.Soil; // wet mud at the water's edge
                    else if (d < 1.2f + mossBand * 2f) layer = GroundLayer.Moss;     // the green ring of the oasis
                    else if (p < -0.45f || ridge < 0.12f) layer = GroundLayer.Rock;
                    else layer = GroundLayer.Sand;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>A winding stream from the left wall to the right, sandy banks, soil and moss meadows.</summary>
        private static void Riverbank(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var hills = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            float wave = rng.Range(0.18f, 0.32f);
            float bend = t.HalfSizeZ * rng.Range(0.25f, 0.45f);
            float offset = rng.Range(-t.HalfSizeZ * 0.2f, t.HalfSizeZ * 0.2f);
            float width = 0.6f + 0.5f * s.Water;
            float mossAbove = 0.1f - (s.Plants - 1f) * 0.5f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float centre = offset + bend * (float)Math.Sin(x * wave + phase);
                    float d = Math.Abs(z - centre) / width;
                    float h = TerrainGrid.DefaultBaseHeight + 0.1f + s.Hills * 0.35f * hills.Sample(x * 0.16f + phase, z * 0.16f);
                    // Banks rise gently away from the stream.
                    h += 0.08f * Math.Min(d, 4f);
                    h = DigPool(t, h, d, 0.3f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.35f + 5f, z * 0.35f + 9f);
                    GroundLayer layer;
                    if (d < 1.6f && h < t.WaterLevel + 0.2f) layer = GroundLayer.Sand;
                    else if (d < 2f && p < -0.3f) layer = GroundLayer.Rock; // pebbles along the banks
                    else if (p > mossAbove) layer = GroundLayer.Moss;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>Mostly water with islands. More water means smaller islands, but there is always some land.</summary>
        private static void Islands(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var land = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            // Where the sea level cuts the noise: more water lifts it, leaving less land.
            float cut = -0.3f + 0.2f * s.Water;
            // One island is always in the middle, so frogs and devices have somewhere to stand.
            float mainX = rng.Range(-t.HalfSizeX * 0.3f, t.HalfSizeX * 0.3f);
            float mainZ = rng.Range(-t.HalfSizeZ * 0.3f, t.HalfSizeZ * 0.3f);
            float mainR = Math.Min(t.HalfSizeX, t.HalfSizeZ) * 0.45f;
            float mossAbove = 0.0f - (s.Plants - 1f) * 0.5f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float n = land.Sample(x * 0.2f + phase, z * 0.2f);
                    float dm = Distance(x, z, mainX, mainZ, mainR);
                    if (dm < 1f) n = Math.Max(n, cut + 0.35f * (1f - dm * dm));
                    float h = t.WaterLevel + (n - cut) * (0.7f + 0.5f * s.Hills)
                              + 0.06f * s.Hills * bumps.Sample(x * 0.8f, z * 0.8f + phase);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.4f - 13f, z * 0.4f + 2f);
                    GroundLayer layer;
                    if (h < t.WaterLevel + 0.15f) layer = GroundLayer.Sand; // beaches and the sea floor
                    else if (p > mossAbove) layer = GroundLayer.Moss;
                    else if (h > t.WaterLevel + 0.6f) layer = GroundLayer.Rock;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>A rocky cone with a dip at the top, ash slopes, and one warm spring pool at its foot.</summary>
        private static void Volcanic(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            float coneX = rng.Range(-t.HalfSizeX * 0.25f, t.HalfSizeX * 0.25f);
            float coneZ = rng.Range(0f, t.HalfSizeZ * 0.3f);
            float coneR = Math.Min(t.HalfSizeX, t.HalfSizeZ) * rng.Range(0.7f, 0.85f);
            // The spring sits at the foot of the cone, toward the front.
            float side = rng.Range(-1f, 1f);
            var pool = new[]
            {
                coneX + side * coneR * 0.9f, coneZ - coneR * 0.95f,
                Math.Min(t.HalfSizeX, t.HalfSizeZ) * 0.3f * PoolScale(s.Water),
            };
            float mossAbove = 0.45f - (s.Plants - 1f) * 0.4f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float dc = Distance(x, z, coneX, coneZ, coneR);
                    float cone = dc < 1f ? (1f - dc) : 0f;
                    // A crater: the very top dips down again.
                    float crater = dc < 0.22f ? (0.22f - dc) * 3f : 0f;
                    float h = TerrainGrid.DefaultBaseHeight
                              + s.Hills * (1.8f * cone * cone * (3f - 2f * cone) - 0.6f * crater
                              + 0.1f * bumps.Sample(x * 0.7f + phase, z * 0.7f));
                    float d = NearestPool(x, z, pool, out _);
                    h = DigPool(t, h, d, 0.3f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.45f + 3f, z * 0.45f - 21f);
                    GroundLayer layer;
                    if (d < 1.4f && h < t.WaterLevel + 0.15f) layer = GroundLayer.Sand; // grey ash beach
                    else if (dc < 0.75f) layer = p > mossAbove + 0.3f ? GroundLayer.Moss : GroundLayer.Rock;
                    else if (p > mossAbove) layer = GroundLayer.Moss;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>A mountainside in mossy steps rising to the back, with bare rock on the risers and a few small pools.</summary>
        private static void CloudForest(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var hills = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            var pool = Pools(t, rng, 1 + (int)Math.Round(s.Water), 0.2f, 0.28f, PoolScale(s.Water));
            // Pools lie in the lower, front half: dug into the high steps they would be deep pits.
            for (int k = 1; k < pool.Length; k += 3) pool[k] = -Math.Abs(pool[k]);
            float mossAbove = -0.45f - (s.Plants - 1f) * 0.6f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float back = (z + t.HalfSizeZ) / (2f * t.HalfSizeZ);
                    float slope = s.Hills * (1.3f * back + 0.45f * hills.Sample(x * 0.16f + phase, z * 0.16f));
                    float h = TerrainGrid.DefaultBaseHeight + Terrace(slope, 0.38f, 0.55f, out float riser)
                              + 0.04f * bumps.Sample(x * 0.8f, z * 0.8f + phase);
                    h = Math.Max(h, t.WaterLevel + 0.12f); // only the pools hold water
                    float d = NearestPool(x, z, pool, out _);
                    h = DigPool(t, h, d, 0.3f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.4f + 23f, z * 0.4f - 9f);
                    GroundLayer layer;
                    if (d < 1.3f && h < t.WaterLevel + 0.1f) layer = GroundLayer.Sand;
                    else if (riser > 0.25f && p < 0.25f) layer = GroundLayer.Rock;
                    else if (p > mossAbove) layer = GroundLayer.Moss;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>Low mud flats and mossy hummocks cut up by a maze of winding channels.</summary>
        private static void Mangrove(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var channels = new ValueNoise(rng, 8);
            var hummocks = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            // The channels run where this noise crosses zero, so they wind and join up like tidal creeks.
            float width = 0.09f + 0.07f * s.Water;
            float mossAbove = 0.05f - (s.Plants - 1f) * 0.5f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float d = Math.Abs(channels.Sample(x * 0.3f + phase, z * 0.3f)) / width;
                    float hummock = hummocks.Sample(x * 0.55f, z * 0.55f + phase);
                    float h = t.WaterLevel + 0.16f + 0.05f * Math.Min(d, 4f) + s.Hills * 0.22f * Math.Max(0f, hummock);
                    h = DigPool(t, h, d, 0.28f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.45f - 3f, z * 0.45f + 14f);
                    GroundLayer layer;
                    if (h < t.WaterLevel + 0.08f) layer = GroundLayer.Sand; // grey silt in and beside the channels
                    else if (p + 0.4f * hummock > mossAbove) layer = GroundLayer.Moss;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>
        /// Stepped cliffs on the left and right with a stream winding between them from the front glass to
        /// the back, so the usual camera looks straight up the canyon.
        /// </summary>
        private static void Canyon(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var cliffs = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            float wave = rng.Range(0.25f, 0.4f);
            float bend = t.HalfSizeX * rng.Range(0.08f, 0.14f);
            float offset = rng.Range(-t.HalfSizeX * 0.15f, t.HalfSizeX * 0.15f);
            float stream = 0.45f + 0.4f * s.Water;
            float floor = t.HalfSizeX * 0.24f, wall = t.HalfSizeX * 0.42f;
            float green = 1.6f + 1.4f * s.Plants;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float away = Math.Abs(x - offset - bend * (float)Math.Sin(z * wave + phase));
                    float edge = away + 0.7f * cliffs.Sample(x * 0.3f + phase, z * 0.3f); // ragged cliff line
                    float cliff = s.Hills * 1.5f * Smooth(floor, floor + wall, edge);
                    float h = TerrainGrid.DefaultBaseHeight - 0.1f + Terrace(cliff, 0.5f, 0.3f, out float riser)
                              + s.Hills * 0.04f * bumps.Sample(x * 0.9f, z * 0.9f + phase);
                    float d = away / stream;
                    h = DigPool(t, h, d, 0.28f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.4f + 8f, z * 0.4f - 12f);
                    GroundLayer layer;
                    if (d < 1.15f) layer = GroundLayer.Sand;
                    else if (d < green + p) layer = GroundLayer.Moss; // the green ribbon beside the stream
                    else if (riser > 0.1f) layer = GroundLayer.Rock;
                    else if (p > 0.85f - 0.35f * s.Plants) layer = GroundLayer.Moss;
                    else layer = p < -0.1f ? GroundLayer.Soil : GroundLayer.Sand;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>Nearly flat grassland, one big waterhole with a trampled mud ring, and a few rocky outcrops.</summary>
        private static void Savanna(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var rolls = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            float size = Math.Min(t.HalfSizeX, t.HalfSizeZ);
            var hole = new[]
            {
                rng.Range(-t.HalfSizeX * 0.35f, t.HalfSizeX * 0.35f), rng.Range(-t.HalfSizeZ * 0.3f, t.HalfSizeZ * 0.15f),
                size * rng.Range(0.34f, 0.42f) * PoolScale(s.Water),
            };
            // Outcrops stand clear of the waterhole: up to 12 tries for each to find such a spot.
            var outcrops = new float[4 * 3];
            for (int k = 0; k < outcrops.Length; k += 3)
                for (int tries = 0; tries < 12; tries++)
                {
                    outcrops[k] = rng.Range(-t.HalfSizeX * 0.85f, t.HalfSizeX * 0.85f);
                    outcrops[k + 1] = rng.Range(-t.HalfSizeZ * 0.6f, t.HalfSizeZ * 0.85f);
                    outcrops[k + 2] = size * rng.Range(0.24f, 0.36f);
                    if (Distance(outcrops[k], outcrops[k + 1], hole[0], hole[1], hole[2] * 1.8f + outcrops[k + 2]) > 1f) break;
                }
            float grassAbove = -0.35f - (s.Plants - 1f) * 0.6f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float bump = bumps.Sample(x * 0.9f + phase, z * 0.9f);
                    float h = TerrainGrid.DefaultBaseHeight + s.Hills * 0.16f * rolls.Sample(x * 0.12f + phase, z * 0.12f);
                    // The waterhole has a wavy edge, and wide, gently sloping banks.
                    float d = NearestPool(x, z, hole, out _) + 0.1f * bump;
                    float r = NearestPool(x, z, outcrops, out _) + 0.18f * bump;
                    bool rock = r < 1f && d > 1.6f;
                    if (rock) h += s.Hills * (1.1f + 0.3f * bump) * Smooth(0f, 0.7f, 1f - r) * Smooth(1.6f, 2.1f, d);
                    h = DigPool(t, h, d, 0.32f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.35f + 19f, z * 0.35f + 6f);
                    GroundLayer layer;
                    if (d < 1.45f) layer = GroundLayer.Soil; // trampled mud
                    else if (rock) layer = GroundLayer.Rock;
                    else if (p > grassAbove) layer = GroundLayer.Moss; // the golden grass
                    else layer = GroundLayer.Sand;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>
        /// Sharp peaks along the back wall with snow on top, bare rock below them, then a green meadow with
        /// an icy lake. The style set paints the sand layer white: it is the snow.
        /// </summary>
        private static void SnowyPeaks(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var ridges = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            float size = Math.Min(t.HalfSizeX, t.HalfSizeZ);
            var lake = new[]
            {
                rng.Range(-t.HalfSizeX * 0.45f, t.HalfSizeX * 0.45f), rng.Range(-t.HalfSizeZ * 0.5f, -t.HalfSizeZ * 0.25f),
                size * rng.Range(0.3f, 0.38f) * PoolScale(s.Water),
            };
            float mossAbove = -0.3f - (s.Plants - 1f) * 0.6f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float back = Smooth(-0.15f, 0.95f, z / t.HalfSizeZ);
                    float ridge = 1f - Math.Abs(ridges.Sample(x * 0.33f + phase, z * 0.2f)); // sharp crests
                    float bump = bumps.Sample(x * 0.8f, z * 0.8f + phase);
                    float peak = back * (0.35f + 1.35f * ridge * ridge);
                    float h = TerrainGrid.DefaultBaseHeight + s.Hills * (peak + 0.08f * bump);
                    float d = NearestPool(x, z, lake, out _);
                    h = DigPool(t, h, d, 0.32f);
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.4f - 15f, z * 0.4f + 4f);
                    // Where the ground is cold: up the peaks (even when Hills is flat), with ragged edges.
                    float cold = peak + 0.3f * p;
                    GroundLayer layer;
                    if (d < 1.3f) layer = GroundLayer.Rock; // a pebble shore
                    else if (cold > 0.85f) layer = GroundLayer.Sand; // snow
                    else if (cold > 0.5f) layer = GroundLayer.Rock;
                    else if (p > 0.72f) layer = GroundLayer.Sand; // old snow left in the meadow
                    else if (p > mossAbove) layer = GroundLayer.Moss;
                    else layer = GroundLayer.Soil;
                    t.Layer[i] = layer;
                }
        }

        /// <summary>An uneven cave floor rising at the back and sides, an underground lake, and stalagmites (some stand in the lake).</summary>
        private static void Cavern(TerrainGrid t, SeededRandom rng, MapSettings s)
        {
            var floor = new ValueNoise(rng, 8);
            var bumps = new ValueNoise(rng, 8);
            var patches = new ValueNoise(rng, 8);
            float phase = rng.Range(0f, 100f);
            float size = Math.Min(t.HalfSizeX, t.HalfSizeZ);
            var lake = new[]
            {
                rng.Range(-t.HalfSizeX * 0.35f, t.HalfSizeX * 0.35f), rng.Range(-t.HalfSizeZ * 0.25f, t.HalfSizeZ * 0.2f),
                size * rng.Range(0.42f, 0.5f) * PoolScale(s.Water),
            };
            // About one stalagmite for every 17 square metres: x, z, radius, height for each.
            var spikes = new float[Math.Max(8, (int)(t.HalfSizeX * t.HalfSizeZ * 4f / 17f)) * 4];
            for (int k = 0; k < spikes.Length; k += 4)
            {
                spikes[k] = rng.Range(-t.HalfSizeX * 0.92f, t.HalfSizeX * 0.92f);
                spikes[k + 1] = rng.Range(-t.HalfSizeZ * 0.8f, t.HalfSizeZ * 0.92f);
                spikes[k + 2] = rng.Range(0.55f, 1f);
                spikes[k + 3] = rng.Range(0.6f, 1.5f);
            }
            float mossAbove = 0.4f - (s.Plants - 1f) * 0.4f;

            for (int pz = 0; pz < t.PointsZ; pz++)
                for (int px = 0; px < t.PointsX; px++)
                {
                    float x = t.PointX(px), z = t.PointZ(pz);
                    float wall = Math.Max(Smooth(0.6f, 1f, Math.Abs(x) / t.HalfSizeX), Smooth(0.3f, 1f, z / t.HalfSizeZ));
                    float bump = bumps.Sample(x * 0.9f, z * 0.9f + phase);
                    float h = TerrainGrid.DefaultBaseHeight + s.Hills * (0.5f * wall + 0.16f * floor.Sample(x * 0.25f + phase, z * 0.25f) + 0.06f * bump);
                    float d = NearestPool(x, z, lake, out _) + 0.14f * bump;
                    h = DigPool(t, h, d, 0.35f);
                    float spike = 0f;
                    for (int k = 0; k < spikes.Length; k += 4)
                    {
                        float ds = Distance(x, z, spikes[k], spikes[k + 1], spikes[k + 2]);
                        if (ds < 1f) spike = Math.Max(spike, spikes[k + 3] * (1f - ds) * (1f - ds * 0.4f));
                    }
                    h += s.Hills * spike;
                    int i = t.Index(px, pz);
                    t.Height[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
                    float p = patches.Sample(x * 0.45f + 27f, z * 0.45f + 1f);
                    GroundLayer layer;
                    if (spike > 0.15f) layer = GroundLayer.Rock;
                    else if (d < 1.2f) layer = GroundLayer.Sand; // pale limestone mud
                    else if (p > mossAbove || (d < 1.7f && p > mossAbove - 0.5f)) layer = GroundLayer.Moss; // it likes the damp shore
                    else if (p > -0.25f) layer = GroundLayer.Soil;
                    else layer = GroundLayer.Rock;
                    t.Layer[i] = layer;
                }
        }

        // ---------------------------------------------------------------- shared helpers

        /// <summary>
        /// Turns a smooth slope into steps <paramref name="step"/> high, each level for the
        /// share <paramref name="flat"/> of its depth. <paramref name="riser"/> says how much
        /// this point is on the steep part between two steps: 0 on the flat of a step, 1 half way up a riser.
        /// </summary>
        private static float Terrace(float slope, float step, float flat, out float riser)
        {
            float k = slope / step;
            float whole = (float)Math.Floor(k);
            float up = Smooth(flat, 1f, k - whole);
            riser = 4f * up * (1f - up);
            return step * (whole + up);
        }

        /// <summary>Pool size from the water slider: a bit over half as big at 0, half as big again at 2.</summary>
        private static float PoolScale(float water) => water >= 1f ? 1f + 0.5f * (water - 1f) : 0.55f + 0.45f * water;

        /// <summary>Distance from a pool centre, in pool radii.</summary>
        private static float Distance(float x, float z, float cx, float cz, float r)
        {
            float dx = (x - cx) / r, dz = (z - cz) / r;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Lowers the ground into a bowl below the water line near a pool (d is the distance in pool radii).</summary>
        private static float DigPool(TerrainGrid t, float h, float d, float depth)
        {
            if (d >= 1.3f) return h;
            float bowl = d < 1f ? 1f - d * d : 0f;
            float rim = 1f - Smooth(1f, 1.3f, d);
            float poolFloor = t.WaterLevel - depth * bowl - 0.05f;
            return h + (poolFloor - h) * rim;
        }

        /// <summary>Picks pool centres and radii (x, z, r for each) away from the walls.</summary>
        private static float[] Pools(TerrainGrid t, SeededRandom rng, int count, float minR, float maxR, float scale)
        {
            var p = new float[count * 3];
            float size = Math.Min(t.HalfSizeX, t.HalfSizeZ);
            for (int k = 0; k < count; k++)
            {
                p[k * 3] = rng.Range(-t.HalfSizeX * 0.65f, t.HalfSizeX * 0.65f);
                p[k * 3 + 1] = rng.Range(-t.HalfSizeZ * 0.55f, t.HalfSizeZ * 0.55f);
                p[k * 3 + 2] = size * rng.Range(minR, maxR) * scale;
            }
            return p;
        }

        /// <summary>Distance to the nearest pool in its own radii (a large number when there are none).</summary>
        private static float NearestPool(float x, float z, float[] pools, out int which)
        {
            float best = 99f;
            which = -1;
            for (int k = 0; k * 3 < pools.Length; k++)
            {
                float d = Distance(x, z, pools[k * 3], pools[k * 3 + 1], pools[k * 3 + 2]);
                if (d < best) { best = d; which = k; }
            }
            return best;
        }

        private static float Smooth(float edge0, float edge1, float v)
        {
            float k = TerrainGrid.Clamp((v - edge0) / (edge1 - edge0), 0f, 1f);
            return k * k * (3f - 2f * k);
        }

        /// <summary>Smooth noise in -1..1 from a small grid of random values, repeating every Size units.</summary>
        private sealed class ValueNoise
        {
            private readonly int _size;
            private readonly float[] _values;

            public ValueNoise(SeededRandom rng, int size)
            {
                _size = size;
                _values = new float[size * size];
                for (int i = 0; i < _values.Length; i++) _values[i] = rng.Range(-1f, 1f);
            }

            public float Sample(float x, float z)
            {
                int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
                float tx = x - x0, tz = z - z0;
                tx = tx * tx * (3f - 2f * tx);
                tz = tz * tz * (3f - 2f * tz);
                float a = V(x0, z0) + (V(x0 + 1, z0) - V(x0, z0)) * tx;
                float b = V(x0, z0 + 1) + (V(x0 + 1, z0 + 1) - V(x0, z0 + 1)) * tx;
                return a + (b - a) * tz;
            }

            private float V(int x, int z)
            {
                int ix = ((x % _size) + _size) % _size, iz = ((z % _size) + _size) % _size;
                return _values[iz * _size + ix];
            }
        }
    }
}
