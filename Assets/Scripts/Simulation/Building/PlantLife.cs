using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>What is wrong with a plant, if anything (see <see cref="PlantLife"/>).</summary>
    public enum PlantTrouble : byte
    {
        None = 0,
        /// <summary>The air is too dry: it wilts and its leaves go brown at the edges.</summary>
        Dry = 1,
        /// <summary>It stands in a puddle: over-watered, its leaves turn yellow.</summary>
        Soggy = 2,
        /// <summary>Too hot, or right next to a heater: scorched brown.</summary>
        Scorched = 3,
    }

    /// <summary>
    /// Phase 8 part 3: living plants. Leafy plants, ferns, moss pads and climbing vines respond to where
    /// they are planted, once a second:
    /// <list type="bullet">
    /// <item>In dry air they wilt; standing in a puddle they turn yellow; too close to the heat they scorch.
    /// Put right, they slowly recover.</item>
    /// <item>A healthy plant slowly grows fuller (up to 20% bigger). A climbing vine grows from a sprout
    /// to a long trailing stem, faster in light, and leans toward the nearest lamp.</item>
    /// <item>The inspector's Trim button cuts a plant back.</item>
    /// </list>
    /// Separately, moss creeps over damp ground: every half minute a few bare soil spots next to moss
    /// turn mossy where the air stays very damp (see <see cref="CreepMoss"/>).
    ///
    /// Health and growth are only a look: they do not change the climate or the frogs (so a tank with
    /// unhappy plants plays the same, just looks it). No randomness.
    /// </summary>
    public static class PlantLife
    {
        /// <summary>Air drier than this (%) makes a leafy plant wilt. Ferns and moss want this much more.</summary>
        public const float DryBelow = 45f, FernExtra = 10f;
        /// <summary>A plant standing in this much surface water (see <see cref="SurfaceWater"/>) is waterlogged.</summary>
        public const float SoggyFrom = 0.5f;
        /// <summary>Hotter than this (°C), or this close to a working heater (heater warmth 0 to 1), scorches.</summary>
        public const float ScorchAbove = 34f, ScorchNearHeater = 0.6f;
        /// <summary>Seconds of the worst conditions to go from healthy to sickly.</summary>
        public const float DrySeconds = 600f, SoggySeconds = 900f, ScorchSeconds = 300f;
        /// <summary>Seconds to recover fully once things are right.</summary>
        public const float RecoverSeconds = 400f;
        /// <summary>Seconds for a healthy plant to grow fully filled out.</summary>
        public const float FillSeconds = 3600f;
        /// <summary>Seconds for a vine to grow to full length in ordinary light (faster near a lamp, slower at night).</summary>
        public const float VineSeconds = 1500f;
        /// <summary>A vine notices lamps this far beyond their own light.</summary>
        public const float LampReach = 3f;
        /// <summary>How much bigger a fully filled-out plant is drawn.</summary>
        public const float FullerBy = 0.2f;
        /// <summary>Growth left after the Trim button (vines are cut back to a short stem).</summary>
        public const float TrimTo = 0.25f;
        /// <summary>Plants this healthy or better count as healthy (their trouble clears).</summary>
        public const float HealthyFrom = 0.95f;

        /// <summary>True for the parts that live and grow.</summary>
        public static bool IsPlant(PartKind kind) =>
            kind == PartKind.Plant || kind == PartKind.Fern || kind == PartKind.MossPad || kind == PartKind.Vine
            || kind == PartKind.Bromeliad || kind == PartKind.PitcherPlant || kind == PartKind.BeachOrchid;

        /// <summary>What is wrong with a plant here right now (None if all is well).</summary>
        public static PlantTrouble TroubleAt(World world, PlacedPart p)
        {
            var env = world.Environment;
            float t = env.TemperatureAt(p.X, p.Z), h = env.HumidityAt(p.X, p.Z);
            if (t > ScorchAbove || MicroClimate.HeaterWarmth(world, p.X, p.Z) > ScorchNearHeater) return PlantTrouble.Scorched;
            if (SurfaceWater.WetAt(world, p.X, p.Z) >= SoggyFrom) return PlantTrouble.Soggy;
            float dry = DryBelow + (p.Kind == PartKind.Fern || p.Kind == PartKind.MossPad ? FernExtra : 0f);
            if (h < dry) return PlantTrouble.Dry;
            return PlantTrouble.None;
        }

        /// <summary>One step of every plant: health, growth, and vines leaning to the light.</summary>
        public static void Step(World world, float dt)
        {
            bool changed = false;
            foreach (var p in world.Parts.All)
            {
                if (!IsPlant(p.Kind) || p.KeepLook) continue;
                var trouble = TroubleAt(world, p);
                if (trouble != PlantTrouble.None)
                {
                    float seconds = trouble == PlantTrouble.Scorched ? ScorchSeconds : trouble == PlantTrouble.Soggy ? SoggySeconds : DrySeconds;
                    float severity = 1f;
                    if (trouble == PlantTrouble.Dry)
                    {
                        float dry = DryBelow + (p.Kind == PartKind.Fern || p.Kind == PartKind.MossPad ? FernExtra : 0f);
                        severity = Math.Min(2f, 0.5f + (dry - world.Environment.HumidityAt(p.X, p.Z)) / 20f);
                    }
                    p.Vigor = Math.Max(0f, p.Vigor - severity * dt / seconds);
                    p.Trouble = trouble;
                    continue;
                }
                p.Vigor = Math.Min(1f, p.Vigor + dt / RecoverSeconds);
                if (p.Vigor >= HealthyFrom) p.Trouble = PlantTrouble.None;
                if (p.Vigor < 0.8f || p.Growth >= 1f) continue;
                if (p.Kind == PartKind.Vine)
                {
                    var lamp = world.Parts.LightNear(p.X, p.Z, LampReach);
                    // Just sprouted: turn to face the lamp it will grow toward.
                    if (p.Growth < 0.02f && lamp != null)
                    {
                        float aim = (float)(Math.Atan2(lamp.X - p.X, lamp.Z - p.Z) * 180.0 / Math.PI);
                        if (aim < 0f) aim += 360f;
                        if (Math.Abs(aim - p.Rotation) > 1f) { p.Rotation = aim; changed = true; }
                    }
                    float light = lamp != null ? 1.6f : 1f;
                    light *= 1f - 0.7f * Clamp01(world.Night);
                    p.Growth = Math.Min(1f, p.Growth + light * dt / VineSeconds);
                }
                else p.Growth = Math.Min(1f, p.Growth + dt / FillSeconds);
            }
            if (changed) world.Parts.Changed();
        }

        /// <summary>Cuts a plant back: a vine to a short stem, any other plant to its planted size.</summary>
        public static void Trim(PlacedPart p) => p.Growth = p.Kind == PartKind.Vine ? Math.Min(p.Growth, TrimTo) : 0f;

        /// <summary>How much bigger than planted to draw it (filled-out plants; vines grow by length instead).</summary>
        public static float DrawScale(PlacedPart p) => IsPlant(p.Kind) && p.Kind != PartKind.Vine ? 1f + FullerBy * Clamp01(p.Growth) : 1f;

        /// <summary>Plain words for the inspector, such as "Wilting: the air is too dry (70%)".</summary>
        public static string Describe(PlacedPart p)
        {
            int pct = (int)Math.Round(p.Vigor * 100f);
            string state;
            switch (p.Trouble)
            {
                case PlantTrouble.Dry: state = p.Vigor < 0.5f ? "Badly wilted: the air is too dry" : "Wilting: the air is too dry"; break;
                case PlantTrouble.Soggy: state = "Yellowing: standing in water"; break;
                case PlantTrouble.Scorched: state = "Scorched: too hot here"; break;
                default: state = p.Vigor < HealthyFrom ? "Recovering" : "Healthy"; break;
            }
            string grown = p.Kind == PartKind.Vine
                ? string.Format(", {0}% grown", (int)Math.Round(p.Growth * 100f))
                : p.Growth >= 0.05f ? string.Format(", {0}% fuller", (int)Math.Round(p.Growth * FullerBy * 100f)) : "";
            return state + " (" + pct + "%)" + grown;
        }

        // ---------------------------------------------------------------- moss on the ground

        /// <summary>Moss spreads every this many sim seconds.</summary>
        public const float CreepEvery = 30f;
        /// <summary>At most this many ground points turn mossy each time.</summary>
        public const int CreepPerStep = 3;
        /// <summary>Moss only spreads where the air is at least this damp (%), or the ground is wet.</summary>
        public const float CreepHumidity = 85f, CreepWet = 0.1f, CreepMinHumidity = 70f;

        /// <summary>
        /// True on the steps where moss spreads: whenever sim time passes a multiple of <see cref="CreepEvery"/>
        /// (worked out from the clock alone, so a loaded save carries on the same).
        /// </summary>
        public static bool CreepDue(double before, double after) => Math.Floor(before / CreepEvery) != Math.Floor(after / CreepEvery);

        /// <summary>
        /// Turns up to <see cref="CreepPerStep"/> bare soil points next to moss into moss, the dampest first,
        /// where the air is damp enough. Returns how many changed.
        /// </summary>
        public static int CreepMoss(World world)
        {
            var t = world.Terrain;
            var env = world.Environment;
            int changed = 0;
            for (int pick = 0; pick < CreepPerStep; pick++)
            {
                int best = -1;
                float bestScore = 0f;
                for (int pz = 0; pz < t.PointsZ; pz++)
                {
                    for (int px = 0; px < t.PointsX; px++)
                    {
                        int i = t.Index(px, pz);
                        if (t.Layer[i] != GroundLayer.Soil) continue;
                        bool nextToMoss = (px > 0 && t.Layer[i - 1] == GroundLayer.Moss) || (px < t.PointsX - 1 && t.Layer[i + 1] == GroundLayer.Moss)
                            || (pz > 0 && t.Layer[i - t.PointsX] == GroundLayer.Moss) || (pz < t.PointsZ - 1 && t.Layer[i + t.PointsX] == GroundLayer.Moss);
                        if (!nextToMoss) continue;
                        float x = t.PointX(px), z = t.PointZ(pz);
                        if (t.IsWater(x, z)) continue;
                        float h = env.HumidityAt(x, z), wet = SurfaceWater.WetAt(world, x, z);
                        if (h < CreepMinHumidity || (h < CreepHumidity && wet < CreepWet)) continue;
                        float score = h + 20f * wet;
                        if (score > bestScore) { bestScore = score; best = i; }
                    }
                }
                if (best < 0) break;
                t.Layer[best] = GroundLayer.Moss;
                int bx = best % t.PointsX, bz = best / t.PointsX;
                t.MarkChanged(bx, bz, bx, bz);
                changed++;
            }
            return changed;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    /// <summary>Plants live once a second, and moss creeps every half minute (see <see cref="PlantLife"/>).</summary>
    public sealed class PlantSystem : ISimSystem
    {
        public string Name => "Plants";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt)
        {
            PlantLife.Step(world, dt);
            if (PlantLife.CreepDue(world.SimTime - dt, world.SimTime)) PlantLife.CreepMoss(world);
        }
    }
}
