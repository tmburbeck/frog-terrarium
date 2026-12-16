using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// How the weather in the tank works on a frog's (or cricket's) body. Frogs and crickets are
    /// cold-blooded: their body is about as warm as the spot they sit on, so warmth sets how fast
    /// they can move, digest and aim. Frogs also breathe and drink through thin, wet skin, so dry or
    /// warm air dries them out.
    ///
    /// The rules follow what field and lab studies of frogs have found:
    /// <list type="bullet">
    /// <item>A "thermal performance curve": jumping, hopping and catching prey are at their best across
    /// a frog's preferred temperatures, fall off steadily as it gets colder, and crash quickly once it
    /// is too hot. Below a point the frog goes torpid and just sits.</item>
    /// <item>Metabolism roughly doubles for every 10 °C warmer (a "Q10" of about 2), so warm frogs get
    /// hungry sooner and cold frogs hardly need to eat.</item>
    /// <item>Water lost through the skin follows how "thirsty" the air is (the vapour pressure deficit):
    /// warm, dry air pulls water out much faster than cool, damp air. Sitting under cover and the
    /// tucked-in resting posture (legs folded under, eyes shut) cut the loss.</item>
    /// <item>Each species keeps its own daily rhythm: most tree frogs rest by day and come out at night,
    /// while fire-bellied and yellow-bellied toads are about by day. House crickets are night animals.</item>
    /// </list>
    /// Everything here is worked out on the spot from the agent and its surroundings, so none of it is saved.
    /// </summary>
    public static class Physiology
    {
        /// <summary>How far below its comfortable range (°C) a frog's performance falls to its lowest.</summary>
        public const float ColdSpan = 8f;
        /// <summary>Performance of a very cold frog (it can still crawl slowly).</summary>
        public const float SlowestPerformance = 0.2f;
        /// <summary>Performance lost per °C above the comfortable range (performance falls fast when hot).</summary>
        public const float HeatDrop = 0.15f;
        /// <summary>A frog this far below its comfortable range (°C) goes torpid: it sits still until it warms up.</summary>
        public const float TorporBelow = 6f;
        /// <summary>A frog this far above its comfortable range (°C) is overheating and goes to soak in water to cool off.</summary>
        public const float OverheatAbove = 2f;
        /// <summary>Q10: how many times faster metabolism runs for every 10 °C warmer.</summary>
        public const float Q10 = 2f;
        /// <summary>Lowest and highest metabolism, as a share of normal.</summary>
        public const float MinMetabolism = 0.35f, MaxMetabolism = 1.8f;
        /// <summary>Vapour pressure deficit (kPa) of a "normal" tank, 25 °C at 60% humidity: water loss runs at the species' base rate here.</summary>
        public static readonly float ReferenceDryness = Dryness(25f, 60f);
        /// <summary>Lowest and highest skin water loss, as a share of normal.</summary>
        public const float MinWaterLoss = 0.25f, MaxWaterLoss = 3f;
        /// <summary>Share of skin water loss left under cover (shade, still air).</summary>
        public const float CoverWaterLoss = 0.6f;

        /// <summary>
        /// 0.2 to 1: how well a frog can move, hunt and aim at this temperature. 1 across its comfortable
        /// range (shifted by its genes), falling steadily to 0.2 at 8 °C below it, and quickly above it.
        /// </summary>
        public static float Performance(FrogSpecies sp, in Genome genes, float temperature)
        {
            float min = sp.MinTemperature + genes.HeatShift, max = sp.MaxTemperature + genes.HeatShift;
            float p = 1f;
            if (temperature < min) p = 1f - (1f - SlowestPerformance) * (min - temperature) / ColdSpan;
            else if (temperature > max) p = 1f - HeatDrop * (temperature - max);
            return p < SlowestPerformance ? SlowestPerformance : p;
        }

        /// <summary>True when it is so cold for this frog that it shuts down and sits still.</summary>
        public static bool Torpid(FrogSpecies sp, in Genome genes, float temperature) =>
            temperature < sp.MinTemperature + genes.HeatShift - TorporBelow;

        /// <summary>True when it is hot enough for this frog that it wants to soak and cool off.</summary>
        public static bool Overheated(FrogSpecies sp, in Genome genes, float temperature) =>
            temperature > sp.MaxTemperature + genes.HeatShift + OverheatAbove;

        /// <summary>
        /// How fast the frog burns food, as a share of normal: 1 in the middle of its comfortable range,
        /// doubling for every 10 °C warmer and halving for every 10 °C cooler (kept within 0.35 to 1.8).
        /// </summary>
        public static float Metabolism(FrogSpecies sp, in Genome genes, float temperature)
        {
            float mid = 0.5f * (sp.MinTemperature + sp.MaxTemperature) + genes.HeatShift;
            float m = (float)Math.Pow(Q10, (temperature - mid) / 10f);
            return m < MinMetabolism ? MinMetabolism : (m > MaxMetabolism ? MaxMetabolism : m);
        }

        /// <summary>Saturation vapour pressure in kPa at a temperature (the Tetens formula).</summary>
        public static float SaturationPressure(float temperature) =>
            0.6108f * (float)Math.Exp(17.27f * temperature / (temperature + 237.3f));

        /// <summary>Vapour pressure deficit in kPa: how strongly the air pulls water out of wet skin.</summary>
        public static float Dryness(float temperature, float humidity)
        {
            float h = humidity < 0f ? 0f : (humidity > 100f ? 100f : humidity);
            return SaturationPressure(temperature) * (1f - h / 100f);
        }

        /// <summary>
        /// How fast a frog loses water through its skin, as a share of its species' base rate: 1 at
        /// 25 °C and 60% humidity, more in warm dry air, less in cool damp air (kept within 0.25 to 3).
        /// </summary>
        public static float WaterLoss(float temperature, float humidity)
        {
            float w = Dryness(temperature, humidity) / ReferenceDryness;
            return w < MinWaterLoss ? MinWaterLoss : (w > MaxWaterLoss ? MaxWaterLoss : w);
        }

        /// <summary>
        /// 0 to 1: how much it is this frog's time to rest. Night frogs rest by day (1 at noon, 0 in the
        /// dark); day frogs the other way round. Always 0 when the tank has no daily rhythm (see
        /// <see cref="World.DailyRhythm"/>).
        /// </summary>
        public static float RestTime(World world, bool nocturnal)
        {
            if (!world.DailyRhythm) return 0f;
            float night = world.Night < 0f ? 0f : (world.Night > 1f ? 1f : world.Night);
            return nocturnal ? 1f - night : night;
        }

        /// <summary>Rest time for a frog, from its species.</summary>
        public static float RestTime(World world, FrogSpecies sp) => RestTime(world, sp.Nocturnal);

        // ---------------------------------------------------------------- crickets

        /// <summary>
        /// 0.15 to 1: how lively a house cricket is at a temperature. Crickets are at their best around
        /// 27 to 33 °C, slow down below that and hardly move below about 12 °C.
        /// </summary>
        public static float CricketPerformance(float temperature)
        {
            var sp = SpeciesCatalog.Insect;
            float p = 1f;
            if (temperature < sp.BestTemperature) p = 1f - (sp.BestTemperature - temperature) / (sp.BestTemperature - sp.StillBelow);
            else if (temperature > sp.TooHotAbove) p = 1f - 0.1f * (temperature - sp.TooHotAbove);
            return p < 0.15f ? 0.15f : (p > 1f ? 1f : p);
        }

        /// <summary>
        /// Chirps per second from one singing male cricket at a temperature. Crickets chirp faster when
        /// warm, almost in a straight line with temperature (Dolbear's law, 1897); below about 12 °C
        /// they fall silent. About 2 a second at 26 °C.
        /// </summary>
        public static float ChirpRate(float temperature)
        {
            float r = (temperature - SpeciesCatalog.Insect.StillBelow) / 7f;
            return r < 0f ? 0f : (r > 3.5f ? 3.5f : r);
        }
    }
}
