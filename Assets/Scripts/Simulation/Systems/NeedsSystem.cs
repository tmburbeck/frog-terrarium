namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Frogs' needs, 10 times per second. Hunger, thirst and tiredness rise over time (more slowly
    /// for small young frogs). Sleeping recovers tiredness (and slows hunger and thirst); sitting in
    /// water quenches thirst, because frogs drink through their skin. Comfort follows the
    /// temperature and humidity where the frog sits, judged by its own species and genes, and drops
    /// when it is crowded. Comfort changes with a short lag, so a brief cold draught does not
    /// instantly make a frog miserable.
    ///
    /// Stress builds while a frog is uncomfortable, starving or parched, and fades again once it is
    /// comfortable. Bold frogs stress more slowly than shy ones. A frog whose stress reaches 1 tries
    /// to escape (see BrainSystem), so there is always a warning period first.
    ///
    /// Frogs of sociable species get lonely with none of their own kind nearby. A little loneliness
    /// is fine; a lot makes them less comfortable, so they go and find company (see BrainSystem).
    ///
    /// Frogs are cold-blooded, so warmth sets how fast they get hungry, and warm dry air dries
    /// their skin out faster (see <see cref="Physiology"/>). In its resting hours (daytime for a night
    /// frog) a frog tires sooner, so it naps much of that time away.
    ///
    /// Eggs and tadpoles have no needs: they live in the water and graze.
    /// </summary>
    public sealed class NeedsSystem : ISimSystem
    {
        public const int Rate = 10;
        /// <summary>How quickly comfort follows the surroundings (fraction per second).</summary>
        public const float ComfortResponse = 0.35f;
        /// <summary>Comfort drops by this much for each other frog within <see cref="CrowdRadius"/> beyond the first two.</summary>
        public const float CrowdPenalty = 0.12f;
        public const float CrowdRadius = 0.7f;
        /// <summary>Below this comfort, stress builds.</summary>
        public const float StressBelowComfort = 0.45f;
        /// <summary>Above this comfort (and not starving or parched), stress fades.</summary>
        public const float CalmAboveComfort = 0.6f;
        /// <summary>Stress gained per second at the worst distress, for an average frog. Three minutes from calm to breaking point.</summary>
        public const float StressPerSecond = 1f / 180f;
        public const float CalmPerSecond = 1f / 90f;
        /// <summary>Stress at which the player is warned that a frog may escape.</summary>
        public const float WarnStress = 0.5f;

        /// <summary>A frog has company when another land frog of its species is within this distance (metres).</summary>
        public const float CompanyRadius = 2f;
        /// <summary>Loneliness falls this fast (per second) with company nearby.</summary>
        public const float CompanyRelief = 1f / 30f;
        /// <summary>Loneliness rises at Sociability times this, per second, when alone. A very sociable frog is lonely after about four minutes.</summary>
        public const float LonelinessPerSecond = 1f / 240f;
        /// <summary>Above this loneliness, comfort starts to drop (by up to <see cref="LonelyPenalty"/>).</summary>
        public const float LonelyAbove = 0.7f;
        public const float LonelyPenalty = 0.2f;
        /// <summary>Comfort added under or beside cover (a hide, log, plant, fern or platform).</summary>
        public const float CoverBonus = 0.08f;
        /// <summary>Comfort added for tree frogs on or beside a perch (a log, branch, plant or ramp).</summary>
        public const float PerchBonus = 0.08f;
        /// <summary>Under cover, stress fades this many times faster.</summary>
        public const float CoverCalming = 1.5f;
        /// <summary>In its resting hours a frog tires this much faster (plus one), so it spends much of them asleep.</summary>
        public const float RestTiredness = 1.5f;

        public string Name => "Needs";
        public int TicksPerSecond => Rate;

        private readonly SpatialHash _hash = new SpatialHash();
        private readonly System.Func<AgentStore, int, bool> _sameSpecies;
        private byte _wantSpecies;

        public NeedsSystem()
        {
            _sameSpecies = (s, j) => s.Stage[j] >= LifeStage.Froglet && s.Species[j] == _wantSpecies;
        }

        public void Tick(World world, float dt)
        {
            var a = world.Agents;
            var env = world.Environment;
            var terrain = world.Terrain;
            _hash.Build(a, world.HalfSizeX, world.HalfSizeZ);
            float dirt = DirtCost(world.Dirt);
            bool noNeeds = world.Has(SandboxRules.NoNeeds), perfectClimate = world.Has(SandboxRules.PerfectClimate);
            bool noLoneliness = world.Has(SandboxRules.NoLoneliness), noStress = world.Has(SandboxRules.NoStress);
            bool playground = world.Parts.PlayPieces.Count > 0;
            var build = world.Build;
            float appetite = build.Times(BuildStat.Appetite);
            float shelter = CoverBonus * build.Times(BuildStat.Shelter);
            float calm = build.Times(BuildStat.Calm), stressRate = build.Times(BuildStat.StressRate);
            float boredom = build.Times(BuildStat.Boredom) * (build.Has(TankBuild.PartyTank) ? TankBuild.PartyBoredom : 1f);
            float funFade = Playground.FunFade / build.Times(BuildStat.RideFun);
            bool quiet = build.Stat(BuildStat.QuietRides) > 0f;
            int star = build.StarId;
            if (playground && !quiet) FindNoisyPieces(world);
            else _noisy.Clear();
            if (playground) Playground.FindShows(world, _shows);
            else _shows.Clear();
            world.Moments.NoteShowsOn(world, _shows);
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i)) continue;
                if (world.Beyond.IsLight(a.Id[i])) { BeyondState.Ease(a, i); continue; }
                var sp = SpeciesCatalog.FrogOf(a, i);
                // A frog still hopping over to its favourite spot is not asleep yet.
                bool asleep = a.Goal[i] == Goal.Sleep && a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i] < 1e-4f;
                // The small-scale climate of its exact spot: up on a perch, in the shade or in the open (see MicroClimate).
                MicroClimate.OfAgent(world, a, i, out float temp, out float damp);
                bool covered = world.Parts.CoverAt(a.PosX[i], a.PosZ[i], world.HalfSizeX, world.HalfSizeZ);
                float slow = (asleep ? 0.5f : 1f) * AppetiteFor(a.Stage[i]) * appetite;
                // Cold-blooded: a warm frog burns food faster, a cold one hardly needs to eat. Its thin
                // skin loses water faster in warm, dry air, and less under cover (see Physiology).
                float burn = perfectClimate ? 1f : Physiology.Metabolism(sp, a.Genes[i], temp);
                float dryOut = perfectClimate ? 1f : Physiology.WaterLoss(temp, damp) * (covered ? Physiology.CoverWaterLoss : 1f);
                a.Hunger[i] = Clamp01(a.Hunger[i] + sp.HungerPerSecond * slow * burn * dt);
                a.Thirst[i] = Clamp01(a.Thirst[i] + sp.ThirstPerSecond * slow * dryOut * dt);
                float rain = Rain.At(world, a.PosX[i], a.PosZ[i]);
                if (terrain.IsWater(a.PosX[i], a.PosZ[i]) || world.Parts.DrinkAt(a.PosX[i], a.PosZ[i], world.HalfSizeX, world.HalfSizeZ)) a.Thirst[i] = Clamp01(a.Thirst[i] - sp.DrinkPerSecond * dt);
                // A puddle left after misting is good for a drink (Phase 8 part 2, see SurfaceWater).
                else if (SurfaceWater.PuddleAt(world, a.PosX[i], a.PosZ[i])) a.Thirst[i] = Clamp01(a.Thirst[i] - sp.DrinkPerSecond * SurfaceWater.PuddleDrinking * dt);
                // In the rain or very damp air, frogs soak up water from wet leaves and droplets on their skin.
                else if (rain > 0f) a.Thirst[i] = Clamp01(a.Thirst[i] - sp.DrinkPerSecond * Rain.DewDrinking * rain * dt);
                // In its resting hours (daytime for a night frog) a frog tires sooner, so it naps a lot; rain brings it out.
                float tire = 1f + RestTiredness * Physiology.RestTime(world, sp) * (1f - Rain.Wakes * rain);
                a.Fatigue[i] = Clamp01(asleep ? a.Fatigue[i] - sp.SleepRecoveryPerSecond * dt : a.Fatigue[i] + sp.FatiguePerSecond * tire * dt);
                if (noNeeds) { a.Hunger[i] = 0f; a.Thirst[i] = 0f; a.Fatigue[i] = 0f; }
                // Left alone, a frog slowly goes wild again (see Alarm).
                if (a.Tame[i] > 0f) a.Tame[i] = System.Math.Max(0f, a.Tame[i] - dt / Alarm.ForgetSeconds);

                float target = perfectClimate ? 1f : sp.ComfortFor(temp, damp, a.Genes[i]);
                int crowd = _hash.CountWithin(a, a.PosX[i], a.PosZ[i], CrowdRadius, AgentKind.Frog, i, SpatialHash.LandFrogs);
                if (crowd > 2) target -= CrowdPenalty * (crowd - 2);
                if (sp.Sociability > 0f && !noLoneliness)
                {
                    _wantSpecies = a.Species[i];
                    bool company = _hash.FindNearest(a, a.PosX[i], a.PosZ[i], CompanyRadius, AgentKind.Frog, i, null, _sameSpecies) >= 0;
                    a.Social[i] = Clamp01(company ? a.Social[i] - CompanyRelief * dt : a.Social[i] + sp.Sociability * LonelinessPerSecond * dt);
                    target -= LonelinessCost(a.Social[i]);
                }
                else a.Social[i] = 0f;
                if (covered) target += shelter;
                if (sp.LikesPerches && world.Parts.PerchAt(a.PosX[i], a.PosZ[i], world.HalfSizeX, world.HalfSizeZ)) target += PerchBonus * TankLooks.PerchFactor(world);
                target -= dirt;

                // Play: boredom only builds while there is something to play on; a ride leaves a glow of fun.
                if (playground && a.RidePart[i] == 0) a.Play[i] = Clamp01(a.Play[i] + Playground.BoredomRate(a, i) * boredom * dt);
                if (_noisy.Count > 0 && a.Genes[i].Boldness < Playground.ShyBelow && NearNoise(a.PosX[i], a.PosZ[i])) target -= Playground.NoisePenalty;
                if (_shows.Count > 0 && a.RidePart[i] == 0 && NearShow(a.PosX[i], a.PosZ[i]))
                {
                    // In the audience of a band or watching a match: fun, and less bored.
                    if (a.Fun[i] < Playground.AudienceFun) a.Fun[i] = Playground.AudienceFun;
                    a.Play[i] = Clamp01(a.Play[i] - Playground.AudienceRelief * dt);
                }
                if (a.Fun[i] > 0f)
                {
                    target += Playground.FunComfort * a.Fun[i];
                    a.Fun[i] = Clamp01(a.Fun[i] - funFade * dt);
                }
                if (target < 0f) target = 0f;
                float k = ComfortResponse * dt;
                a.Comfort[i] = Clamp01(a.Comfort[i] + (target - a.Comfort[i]) * (k > 1f ? 1f : k));

                float change = StressChange(a, i);
                if (covered && change < 0f) change *= CoverCalming;
                change *= change < 0f ? calm : stressRate;
                if (star != 0 && a.Id[i] == star) change += TankBuild.StarStressPerSecond; // the star of the show feels watched
                a.Stress[i] = noStress ? 0f : world.Troubles.CapStress(world, a.Stress[i], Clamp01(a.Stress[i] + change * dt));
            }
        }

        private readonly System.Collections.Generic.List<PlacedPart> _noisy = new System.Collections.Generic.List<PlacedPart>();

        /// <summary>Powered playground pieces with a frog on them right now: they whirr and clatter.</summary>
        private void FindNoisyPieces(World world)
        {
            _noisy.Clear();
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.RidePart[i] == 0) continue;
                var p = world.Parts.Find(a.RidePart[i]);
                if (p != null && !_noisy.Contains(p) && Playground.InfoOf(p.Kind)?.Powered == true) _noisy.Add(p);
            }
        }

        private readonly System.Collections.Generic.List<float> _shows = new System.Collections.Generic.List<float>();

        /// <summary>True if a spot is close enough to a band playing or a match going on to enjoy it.</summary>
        private bool NearShow(float x, float z)
        {
            const float r2 = Playground.AudienceRadius * Playground.AudienceRadius;
            for (int k = 0; k < _shows.Count; k += 2)
            {
                float dx = _shows[k] - x, dz = _shows[k + 1] - z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        private bool NearNoise(float x, float z)
        {
            foreach (var p in _noisy)
            {
                float dx = p.X - x, dz = p.Z - z;
                if (dx * dx + dz * dz < Playground.NoiseRadius * Playground.NoiseRadius) return true;
            }
            return false;
        }

        /// <summary>How fast this frog's stress is changing, per second (positive = rising).</summary>
        public static float StressChange(AgentStore a, int i)
        {
            float distress = 0f;
            if (a.Comfort[i] < StressBelowComfort) distress += (StressBelowComfort - a.Comfort[i]) * 2f;
            if (a.Hunger[i] > 0.85f || a.Thirst[i] > 0.85f) distress += 0.5f;
            if (distress > 0f)
            {
                if (distress > 1f) distress = 1f;
                // Shy frogs (boldness 0) stress 1.5 times as fast as average; bold ones (1) half as fast.
                float temperament = 1.5f - a.Genes[i].Boldness;
                return distress * StressPerSecond * temperament;
            }
            return a.Comfort[i] > CalmAboveComfort ? -CalmPerSecond : 0f;
        }

        /// <summary>Comfort lost in a filthy tank (at 100 dirt).</summary>
        public const float DirtPenalty = 0.2f;

        /// <summary>How much a dirty tank takes off every frog's comfort: nothing up to <see cref="World.DirtyAbove"/>, then up to <see cref="DirtPenalty"/>.</summary>
        public static float DirtCost(float dirt) =>
            dirt <= World.DirtyAbove ? 0f : DirtPenalty * (dirt - World.DirtyAbove) / (100f - World.DirtyAbove);

        /// <summary>How much loneliness takes off a frog's comfort.</summary>
        public static float LonelinessCost(float loneliness) =>
            loneliness <= LonelyAbove ? 0f : LonelyPenalty * (loneliness - LonelyAbove) / (1f - LonelyAbove);

        /// <summary>Small frogs eat and drink less.</summary>
        public static float AppetiteFor(LifeStage stage)
        {
            switch (stage)
            {
                case LifeStage.Froglet: return 0.6f;
                case LifeStage.Juvenile: return 0.8f;
                default: return 1f;
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
