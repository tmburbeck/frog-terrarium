namespace FrogTerrarium.Simulation
{
    /// <summary>What a species does when it is startled (see <see cref="Alarm"/>). Every kind freezes first.</summary>
    public enum Defence : byte
    {
        /// <summary>Keeps still, then slips away under cover (most frogs).</summary>
        Hide = 0,
        /// <summary>Shows its bright belly, then dives into water (Bombina toads).</summary>
        ShowBelly = 1,
        /// <summary>Curls up and plays dead for a good while, then slips away (mossy frogs).</summary>
        PlayDead = 2,
        /// <summary>Blows itself up to look too big to swallow, and stays where it is (horned frogs).</summary>
        PuffUp = 3,
    }

    /// <summary>
    /// The numbers that make a frog species behave the way it does. Each frog also carries a
    /// <see cref="Genome"/> that nudges some of these numbers, so no two frogs are quite alike.
    ///
    /// Times are in game seconds at normal speed. Real frogs take months to grow up; the game
    /// squeezes that into minutes so you can watch a family grow in one sitting.
    /// </summary>
    public sealed class FrogSpecies
    {
        /// <summary>Index in <see cref="SpeciesCatalog.Frogs"/>. Saved as one byte per frog.</summary>
        public byte Id;
        public string Name = "White's tree frog";
        public string LatinName = "Litoria caerulea";
        /// <summary>A short label for buttons.</summary>
        public string ShortName = "White's";
        /// <summary>The genus. Only species in the same genus can interbreed and make hybrids.</summary>
        public string Genus = "Litoria";
        /// <summary>What a healthy adult sells for, and what buying one costs (money mode).</summary>
        public float Value = 40f;

        // Needs rise per second, from 0 (fine) to 1 (desperate).
        public float HungerPerSecond = 1f / 360f;
        public float ThirstPerSecond = 1f / 200f;
        public float FatiguePerSecond = 1f / 420f;
        /// <summary>How fast sleep recovers fatigue, per second.</summary>
        public float SleepRecoveryPerSecond = 1f / 45f;
        /// <summary>How fast sitting in water removes thirst, per second (frogs drink through their skin).</summary>
        public float DrinkPerSecond = 1f / 12f;
        /// <summary>How much one insect fills the frog up.</summary>
        public float MealSize = 0.3f;

        // Comfortable conditions. Outside these, comfort drops.
        public float MinTemperature = 22f, MaxTemperature = 30f;
        public float MinHumidity = 45f, MaxHumidity = 75f;

        // Movement and senses, in metres and metres per second.
        public float WanderSpeed = 0.35f;
        public float HuntSpeed = 0.9f;
        public float TravelSpeed = 0.7f;
        public float SenseRadius = 3.5f;
        public float TongueReach = 0.35f;
        /// <summary>Seconds between tongue strikes.</summary>
        public float StrikeCooldown = 1.2f;
        /// <summary>How far away a female hears a calling male, in metres.</summary>
        public float CallRange = 8f;
        /// <summary>Extra strength in territorial disputes (teeth and claws add to it).</summary>
        public float FightBonus = 0f;
        /// <summary>How good at climbing the glass when trying to escape (1 = normal).</summary>
        public float ClimbSkill = 1f;

        /// <summary>What it does when startled.</summary>
        public Defence Defence;
        /// <summary>How easily it is startled: 1 = like most frogs, less = bolder.</summary>
        public float Skittish = 1f;
        /// <summary>
        /// Sits and waits for food: until it is really hungry it keeps still when an insect is near and
        /// lets it wander into reach, instead of stalking it (horned frogs).
        /// </summary>
        public bool Ambush;
        /// <summary>Eats fruit flies first when there are any about (dart frogs live on tiny insects).</summary>
        public bool LikesFlies;

        // Looks.
        /// <summary>How wide the body is: 1 = like most frogs, more = rounder.</summary>
        public float Girth = 1f;
        /// <summary>Fleshy horns above the eyes, 0 (none) to 1.</summary>
        public float Horns;
        /// <summary>Drawn size of a grown adult, in metres.</summary>
        public float AdultSize = 0.25f;
        public float ColourR = 0.35f, ColourG = 0.66f, ColourB = 0.38f;
        /// <summary>Belly colour: the underside, blended into the back colour along the sides.</summary>
        public float BellyR = 0.92f, BellyG = 0.92f, BellyB = 0.85f;
        /// <summary>Eye colour.</summary>
        public float EyeR = 0.75f, EyeG = 0.55f, EyeB = 0.15f;

        // Skin (graphics part 2): what the frog skin shader paints on top of the body colour. Each
        // amount runs from 0 (none) to 1 (strong), so hybrids get a mix of both parents' patterns.
        /// <summary>Colour of the markings (spots, blotches, flank colour, lip stripe).</summary>
        public float MarkR = 0.93f, MarkG = 0.95f, MarkB = 0.9f;
        /// <summary>Small round spots or speckles.</summary>
        public float Spots = 0.25f;
        /// <summary>Large irregular blotches (fire-bellied toads), also on the belly.</summary>
        public float Blotches;
        /// <summary>Coloured flanks with pale upright bars (red-eyed tree frogs).</summary>
        public float Bars;
        /// <summary>A pale stripe along the lower lip (white-lipped tree frogs).</summary>
        public float Lip = 0.2f;
        /// <summary>How strongly the markings stand out: 1 = like most frogs, more = the stark warning colours of dart frogs.</summary>
        public float Contrast = 1f;
        /// <summary>Warty, bumpy skin: 0 smooth like a tree frog, 1 knobbly like a toad.</summary>
        public float Warts = 0.05f;
        /// <summary>How wet and shiny the skin looks, 0 dry to 1 glistening.</summary>
        public float Gloss = 0.6f;
        /// <summary>Colour of the toes and the hidden parts of the legs, and how much of it shows (orange feet of red-eyed tree frogs).</summary>
        public float ToeR = 0.9f, ToeG = 0.75f, ToeB = 0.5f, ToeTint;
        /// <summary>Pupil shape: 0 a wide horizontal slot (most frogs), 1 an upright slit (Agalychnis tree frogs).</summary>
        public float PupilShape;

        // Voice: the game makes each species' call from these numbers (see SoundSynth).
        /// <summary>The main pitch of the call, in hertz. Big frogs call lower.</summary>
        public float CallPitch = 420f;
        /// <summary>How many notes in one call ("crawk-crawk-crawk" is three).</summary>
        public int CallPulses = 3;
        /// <summary>Notes per second.</summary>
        public float CallRate = 3f;
        /// <summary>0 = a rough, buzzy croak, 1 = a pure, soft "oop".</summary>
        public float CallPurity = 0.15f;

        // Life cycle. Growth time only ticks at full speed when the young are fed and comfortable.
        public float EggSeconds = 60f;
        public float TadpoleSeconds = 240f;
        public float FrogletSeconds = 180f;
        public float JuvenileSeconds = 360f;
        /// <summary>Real age, in seconds, at which an adult becomes an elder and stops breeding.</summary>
        public float ElderAge = 3600f;
        /// <summary>Natural lifespan range, in seconds (before the longevity gene).</summary>
        public float MinLifespan = 4500f, MaxLifespan = 5400f;

        // Social life.
        /// <summary>
        /// 0 solitary to 1 very sociable. Sociable frogs get lonely away from their own kind and
        /// go to find them, so they gather in groups.
        /// </summary>
        public float Sociability = 0.4f;
        /// <summary>Tree frogs like to sit up on perches (branches, logs, plants); ground frogs do not care.</summary>
        public bool LikesPerches = true;
        /// <summary>
        /// True for night frogs, which rest by day and are about at night (most tree frogs); false for
        /// day frogs such as fire-bellied toads. See <see cref="Physiology.RestTime(World, FrogSpecies)"/>.
        /// </summary>
        public bool Nocturnal = true;
        /// <summary>Radius in metres of the patch an adult male defends against rival males of his species (0 = not territorial).</summary>
        public float TerritoryRadius = 1.2f;

        // Breeding.
        public int ClutchMin = 3, ClutchMax = 6;
        /// <summary>Seconds a female rests after laying before she can breed again.</summary>
        public float BreedCooldown = 600f;

        /// <summary>Growth seconds needed to hatch from the egg.</summary>
        public float HatchAt => EggSeconds;
        /// <summary>Growth seconds needed to leave the water as a froglet.</summary>
        public float FrogletAt => EggSeconds + TadpoleSeconds;
        /// <summary>Growth seconds needed to become a juvenile.</summary>
        public float JuvenileAt => FrogletAt + FrogletSeconds;
        /// <summary>Growth seconds needed to be a grown adult.</summary>
        public float AdultAt => JuvenileAt + JuvenileSeconds;

        /// <summary>
        /// 0..1 comfort for given conditions: 1 inside the comfortable range, falling by
        /// 0.12 per °C and 0.03 per humidity point outside it.
        /// </summary>
        public float ComfortFor(float temperature, float humidity) => ComfortFor(temperature, humidity, Genome.Default);

        /// <summary>Comfort for one frog, whose genes can shift its comfortable range a little.</summary>
        public float ComfortFor(float temperature, float humidity, in Genome genes)
        {
            float minT = MinTemperature + genes.HeatShift, maxT = MaxTemperature + genes.HeatShift;
            float minH = MinHumidity + genes.DampShift, maxH = MaxHumidity + genes.DampShift;
            float t = 1f;
            if (temperature < minT) t -= (minT - temperature) * 0.12f;
            else if (temperature > maxT) t -= (temperature - maxT) * 0.12f;
            float h = 1f;
            if (humidity < minH) h -= (minH - humidity) * 0.03f;
            else if (humidity > maxH) h -= (humidity - maxH) * 0.03f;
            float c = t < h ? t : h;
            return c < 0f ? 0f : c;
        }

        /// <summary>The life stage that goes with an amount of growth and a real age.</summary>
        public LifeStage StageFor(float growth, float age)
        {
            if (growth < HatchAt) return LifeStage.Egg;
            if (growth < FrogletAt) return LifeStage.Tadpole;
            if (growth < JuvenileAt) return LifeStage.Froglet;
            if (growth < AdultAt) return LifeStage.Juvenile;
            return age >= ElderAge ? LifeStage.Elder : LifeStage.Adult;
        }

        /// <summary>How big a frog is compared to a grown adult (0..1), from its growth.</summary>
        public float SizeFraction(float growth)
        {
            if (growth < HatchAt) return 0.18f;
            if (growth < FrogletAt) return 0.25f + 0.15f * (growth - HatchAt) / TadpoleSeconds;
            if (growth >= AdultAt) return 1f;
            return 0.4f + 0.6f * (growth - FrogletAt) / (AdultAt - FrogletAt);
        }
        /// <summary>A copy of this species that can be changed without touching the original.</summary>
        public FrogSpecies Clone() => (FrogSpecies)MemberwiseClone();

        /// <summary>
        /// A species part way between two others: 0 is all <paramref name="a"/>, 1 all <paramref name="b"/>.
        /// Hybrids get the in-between numbers of their parents' species (size, colour, climate,
        /// growth, temperament). Identity (id, genus) stays with <paramref name="a"/>.
        /// </summary>
        public static FrogSpecies Blend(FrogSpecies a, FrogSpecies b, float t)
        {
            var s = a.Clone();
            float L(float x, float y) => x + (y - x) * t;
            s.HungerPerSecond = L(a.HungerPerSecond, b.HungerPerSecond);
            s.ThirstPerSecond = L(a.ThirstPerSecond, b.ThirstPerSecond);
            s.FatiguePerSecond = L(a.FatiguePerSecond, b.FatiguePerSecond);
            s.SleepRecoveryPerSecond = L(a.SleepRecoveryPerSecond, b.SleepRecoveryPerSecond);
            s.DrinkPerSecond = L(a.DrinkPerSecond, b.DrinkPerSecond);
            s.MealSize = L(a.MealSize, b.MealSize);
            s.MinTemperature = L(a.MinTemperature, b.MinTemperature);
            s.MaxTemperature = L(a.MaxTemperature, b.MaxTemperature);
            s.MinHumidity = L(a.MinHumidity, b.MinHumidity);
            s.MaxHumidity = L(a.MaxHumidity, b.MaxHumidity);
            s.WanderSpeed = L(a.WanderSpeed, b.WanderSpeed);
            s.HuntSpeed = L(a.HuntSpeed, b.HuntSpeed);
            s.TravelSpeed = L(a.TravelSpeed, b.TravelSpeed);
            s.SenseRadius = L(a.SenseRadius, b.SenseRadius);
            s.TongueReach = L(a.TongueReach, b.TongueReach);
            s.StrikeCooldown = L(a.StrikeCooldown, b.StrikeCooldown);
            s.CallRange = L(a.CallRange, b.CallRange);
            s.AdultSize = L(a.AdultSize, b.AdultSize);
            s.Skittish = L(a.Skittish, b.Skittish);
            s.Girth = L(a.Girth, b.Girth);
            s.Horns = L(a.Horns, b.Horns);
            s.ColourR = L(a.ColourR, b.ColourR);
            s.ColourG = L(a.ColourG, b.ColourG);
            s.ColourB = L(a.ColourB, b.ColourB);
            s.BellyR = L(a.BellyR, b.BellyR);
            s.BellyG = L(a.BellyG, b.BellyG);
            s.BellyB = L(a.BellyB, b.BellyB);
            s.EyeR = L(a.EyeR, b.EyeR);
            s.EyeG = L(a.EyeG, b.EyeG);
            s.EyeB = L(a.EyeB, b.EyeB);
            s.MarkR = L(a.MarkR, b.MarkR);
            s.MarkG = L(a.MarkG, b.MarkG);
            s.MarkB = L(a.MarkB, b.MarkB);
            s.Spots = L(a.Spots, b.Spots);
            s.Blotches = L(a.Blotches, b.Blotches);
            s.Bars = L(a.Bars, b.Bars);
            s.Lip = L(a.Lip, b.Lip);
            s.Contrast = L(a.Contrast, b.Contrast);
            s.Warts = L(a.Warts, b.Warts);
            s.Gloss = L(a.Gloss, b.Gloss);
            s.ToeR = L(a.ToeR, b.ToeR);
            s.ToeG = L(a.ToeG, b.ToeG);
            s.ToeB = L(a.ToeB, b.ToeB);
            s.ToeTint = L(a.ToeTint, b.ToeTint);
            s.PupilShape = L(a.PupilShape, b.PupilShape);
            s.CallPitch = L(a.CallPitch, b.CallPitch);
            s.CallPulses = (int)System.Math.Round(L(a.CallPulses, b.CallPulses));
            s.CallRate = L(a.CallRate, b.CallRate);
            s.CallPurity = L(a.CallPurity, b.CallPurity);
            s.EggSeconds = L(a.EggSeconds, b.EggSeconds);
            s.TadpoleSeconds = L(a.TadpoleSeconds, b.TadpoleSeconds);
            s.FrogletSeconds = L(a.FrogletSeconds, b.FrogletSeconds);
            s.JuvenileSeconds = L(a.JuvenileSeconds, b.JuvenileSeconds);
            s.ElderAge = L(a.ElderAge, b.ElderAge);
            s.MinLifespan = L(a.MinLifespan, b.MinLifespan);
            s.MaxLifespan = L(a.MaxLifespan, b.MaxLifespan);
            s.Sociability = L(a.Sociability, b.Sociability);
            s.Nocturnal = t < 0.5f ? a.Nocturnal : b.Nocturnal;
            s.TerritoryRadius = L(a.TerritoryRadius, b.TerritoryRadius);
            s.ClutchMin = (int)(L(a.ClutchMin, b.ClutchMin) + 0.5f);
            s.ClutchMax = (int)(L(a.ClutchMax, b.ClutchMax) + 0.5f);
            s.BreedCooldown = L(a.BreedCooldown, b.BreedCooldown);
            return s;
        }
    }

    /// <summary>
    /// The feeder insect: the house cricket (Acheta domesticus). Crickets wander, run from frogs,
    /// and breed on soil or moss when the tank is not too crowded.
    /// </summary>
    public sealed class InsectSpecies
    {
        public string Name = "House cricket";
        public string LatinName = "Acheta domesticus";

        public float WanderSpeed = 0.6f;
        public float FleeSpeed = 1.6f;
        /// <summary>A cricket notices a frog this close and runs.</summary>
        public float FleeRadius = 1.1f;

        /// <summary>Crickets can breed from this age, in seconds.</summary>
        public float AdultAge = 90f;
        public float MinLifespan = 480f, MaxLifespan = 720f;
        /// <summary>Chance per second that an adult lays young when conditions are good.</summary>
        public float BreedChancePerSecond = 1f / 120f;
        /// <summary>No breeding when this many other crickets are within one metre.</summary>
        public int CrowdedNeighbours = 5;
        /// <summary>The tank supports this many crickets per square metre of dry ground.</summary>
        public float CapacityPerSquareMetre = 0.35f;

        // Warmth (see Physiology.CricketPerformance and ChirpRate).
        /// <summary>Crickets are at their liveliest from here (°C) up to <see cref="TooHotAbove"/>.</summary>
        public float BestTemperature = 27f;
        public float TooHotAbove = 34f;
        /// <summary>Below this (°C) crickets barely move and stop chirping.</summary>
        public float StillBelow = 12f;
        /// <summary>House crickets hide in cracks by day and come out at night.</summary>
        public bool Nocturnal = true;
        /// <summary>By day, a cricket picking somewhere to go heads for cover this often (if there is cover nearby).</summary>
        public float DayCoverChance = 0.6f;
    }

    /// <summary>All species in the game.</summary>
    public static class SpeciesCatalog
    {
        /// <summary>
        /// The frog species, indexed by the species byte each frog carries. Never reorder this
        /// list: saves store the index. Add new species to the end (16 at most, see <see cref="FrogFor"/>).
        /// </summary>
        public static readonly FrogSpecies[] Frogs =
        {
            // White's tree frog: a hardy, popular pet frog from Australia. Copes with a fairly wide
            // range of conditions, so it suits the starter tank.
            new FrogSpecies { Id = 0 },

            // Red-eyed tree frog: a small, bright green rainforest frog from Central America.
            // Needs warm, very humid air; keep it near the mister and the pool.
            new FrogSpecies
            {
                Id = 1,
                Name = "Red-eyed tree frog",
                CallPitch = 1700f, CallPulses = 2, CallRate = 6f, CallPurity = 0.3f,
                LatinName = "Agalychnis callidryas",
                ShortName = "Red-eyed", Value = 60f,
                Genus = "Agalychnis",
                MinTemperature = 24f, MaxTemperature = 28f,
                MinHumidity = 70f, MaxHumidity = 90f,
                HungerPerSecond = 1f / 330f,
                ThirstPerSecond = 1f / 160f,
                WanderSpeed = 0.4f, HuntSpeed = 1.0f, TravelSpeed = 0.75f,
                AdultSize = 0.19f,
                ColourR = 0.30f, ColourG = 0.82f, ColourB = 0.22f,
                EyeR = 0.9f, EyeG = 0.1f, EyeB = 0.08f,
                // Blue flanks with cream bars, orange toes, smooth wet skin and upright pupils.
                MarkR = 0.14f, MarkG = 0.3f, MarkB = 0.78f, Spots = 0.08f, Bars = 1f, Lip = 0f, Warts = 0f, Gloss = 0.85f,
                ToeR = 0.98f, ToeG = 0.5f, ToeB = 0.1f, ToeTint = 0.85f, PupilShape = 1f,
                ClutchMin = 4, ClutchMax = 7,
                MinLifespan = 4000f, MaxLifespan = 4800f,
                Sociability = 0.2f,
                TerritoryRadius = 1.0f,
            },

            // Oriental fire-bellied toad: a small, tough frog from Korea and north-east China with a
            // bright red belly. Likes it cooler than the others and spends a lot of time in water.
            new FrogSpecies
            {
                Id = 2,
                Name = "Oriental fire-bellied toad",
                CallPitch = 520f, CallPulses = 3, CallRate = 1.4f, CallPurity = 0.9f,
                LatinName = "Bombina orientalis",
                ShortName = "Fire-bellied", Value = 30f,
                Genus = "Bombina",
                LikesPerches = false,
                // Bombina toads are about by day, basking at the water's edge, and rest at night.
                Nocturnal = false,
                MinTemperature = 18f, MaxTemperature = 24f,
                MinHumidity = 55f, MaxHumidity = 85f,
                HungerPerSecond = 1f / 390f,
                ThirstPerSecond = 1f / 150f,
                DrinkPerSecond = 1f / 8f,
                WanderSpeed = 0.3f, HuntSpeed = 0.8f, TravelSpeed = 0.6f,
                AdultSize = 0.17f,
                ColourR = 0.30f, ColourG = 0.48f, ColourB = 0.16f,
                // Black blotches over the green back and the red belly, on warty skin.
                MarkR = 0.05f, MarkG = 0.05f, MarkB = 0.04f, Spots = 0.15f, Blotches = 0.85f, Lip = 0f, Warts = 0.75f, Gloss = 0.6f,
                ClutchMin = 3, ClutchMax = 5,
                MinLifespan = 4800f, MaxLifespan = 5800f,
                // Fire-bellied toads are famously sociable: in the wild and in tanks they sit in groups.
                Sociability = 0.9f,
                TerritoryRadius = 0f,
                BellyR = 0.85f, BellyG = 0.2f, BellyB = 0.1f,
                Defence = Defence.ShowBelly,
            },

            // Phase 3: one close relative for each starting species, so every species has a partner
            // it can make hybrids with.

            // White-lipped tree frog: the world's biggest tree frog, from northern Australia and New
            // Guinea. A close cousin of White's tree frog; likes it a little warmer and damper.
            new FrogSpecies
            {
                Id = 3,
                Name = "White-lipped tree frog",
                CallPitch = 600f, CallPulses = 3, CallRate = 2.2f, CallPurity = 0.2f,
                LatinName = "Litoria infrafrenata",
                ShortName = "White-lipped", Value = 55f,
                Genus = "Litoria",
                MinTemperature = 24f, MaxTemperature = 31f,
                MinHumidity = 60f, MaxHumidity = 85f,
                HungerPerSecond = 1f / 320f,
                WanderSpeed = 0.38f, HuntSpeed = 1.0f, TravelSpeed = 0.75f,
                AdultSize = 0.32f,
                ColourR = 0.24f, ColourG = 0.72f, ColourB = 0.30f,
                EyeR = 0.6f, EyeG = 0.4f, EyeB = 0.2f,
                // The bright white stripe along the lower lip that gives it its name; very glossy.
                MarkR = 0.97f, MarkG = 0.97f, MarkB = 0.93f, Spots = 0.05f, Lip = 1f, Warts = 0.03f, Gloss = 0.85f,
                ClutchMin = 4, ClutchMax = 7,
                Sociability = 0.3f,
                TerritoryRadius = 1.4f,
            },

            // Morelet's tree frog: a cousin of the red-eyed tree frog from the cloud forests of Mexico
            // and Central America, with dark eyes. Likes it cooler than its lowland cousin.
            new FrogSpecies
            {
                Id = 4,
                Name = "Morelet's tree frog",
                CallPitch = 900f, CallPulses = 1, CallRate = 1.2f, CallPurity = 0.65f,
                LatinName = "Agalychnis moreletii",
                ShortName = "Morelet's", Value = 80f,
                Genus = "Agalychnis",
                MinTemperature = 20f, MaxTemperature = 26f,
                MinHumidity = 70f, MaxHumidity = 92f,
                HungerPerSecond = 1f / 350f,
                ThirstPerSecond = 1f / 170f,
                WanderSpeed = 0.38f, HuntSpeed = 0.95f, TravelSpeed = 0.7f,
                AdultSize = 0.2f,
                ColourR = 0.24f, ColourG = 0.58f, ColourB = 0.22f,
                EyeR = 0.08f, EyeG = 0.07f, EyeB = 0.07f,
                // Plain dark green with faint mottling and slightly grainy skin; upright pupils.
                MarkR = 0.14f, MarkG = 0.36f, MarkB = 0.13f, Spots = 0.05f, Blotches = 0.2f, Lip = 0f, Warts = 0.25f, Gloss = 0.6f,
                ToeR = 0.55f, ToeG = 0.6f, ToeB = 0.3f, ToeTint = 0.3f, PupilShape = 1f,
                ClutchMin = 4, ClutchMax = 6,
                MinLifespan = 4200f, MaxLifespan = 5000f,
                Sociability = 0.3f,
                TerritoryRadius = 0.9f,
            },

            // Yellow-bellied toad: a small European toad with a bright yellow and black belly. In
            // the wild it really does make hybrids with its fire-bellied cousins where they meet.
            new FrogSpecies
            {
                Id = 5,
                Name = "Yellow-bellied toad",
                CallPitch = 620f, CallPulses = 4, CallRate = 2f, CallPurity = 0.85f,
                LatinName = "Bombina variegata",
                ShortName = "Yellow-bellied", Value = 35f,
                Genus = "Bombina",
                LikesPerches = false,
                // Bombina toads are about by day, basking at the water's edge, and rest at night.
                Nocturnal = false,
                MinTemperature = 16f, MaxTemperature = 23f,
                MinHumidity = 60f, MaxHumidity = 90f,
                HungerPerSecond = 1f / 400f,
                ThirstPerSecond = 1f / 150f,
                DrinkPerSecond = 1f / 8f,
                WanderSpeed = 0.3f, HuntSpeed = 0.8f, TravelSpeed = 0.6f,
                AdultSize = 0.16f,
                ColourR = 0.42f, ColourG = 0.40f, ColourB = 0.30f,
                BellyR = 0.95f, BellyG = 0.80f, BellyB = 0.15f,
                Defence = Defence.ShowBelly,
                // Grey-brown and very warty on top, yellow with dark blotches underneath.
                MarkR = 0.2f, MarkG = 0.19f, MarkB = 0.16f, Spots = 0.1f, Blotches = 0.6f, Lip = 0f, Warts = 1f, Gloss = 0.4f,
                ClutchMin = 3, ClutchMax = 5,
                MinLifespan = 5000f, MaxLifespan = 6000f,
                Sociability = 0.8f,
                TerritoryRadius = 0f,
            },

            // Three more pairs of relatives. Species that share a genus must also share a block of
            // eight ids (0-7, 8-15), or their hybrid can't be remembered (see Lineage.HybridBit).

            // Yellow-banded dart frog: a tiny day frog from Venezuela and its neighbours, warning-striped
            // like a bumblebee. Its poison comes from the ants it eats in the wild, so tank frogs are harmless.
            // Its call is a long, clear trill.
            new FrogSpecies
            {
                Id = 6,
                Name = "Yellow-banded dart frog",
                CallPitch = 2300f, CallPulses = 9, CallRate = 11f, CallPurity = 0.9f,
                LatinName = "Dendrobates leucomelas",
                ShortName = "Yellow-banded", Value = 90f,
                Genus = "Dendrobates",
                Nocturnal = false,
                LikesFlies = true,
                Skittish = 0.6f,
                MinTemperature = 24f, MaxTemperature = 29f,
                MinHumidity = 65f, MaxHumidity = 95f,
                HungerPerSecond = 1f / 300f,
                ThirstPerSecond = 1f / 165f,
                WanderSpeed = 0.42f, HuntSpeed = 0.95f, TravelSpeed = 0.75f,
                TongueReach = 0.28f, StrikeCooldown = 0.9f,
                AdultSize = 0.13f,
                ColourR = 0.98f, ColourG = 0.80f, ColourB = 0.06f,
                BellyR = 0.10f, BellyG = 0.09f, BellyB = 0.08f,
                EyeR = 0.06f, EyeG = 0.05f, EyeB = 0.05f,
                // Bright yellow broken up by broad black patches, black underneath, smooth and shiny.
                MarkR = 0.04f, MarkG = 0.04f, MarkB = 0.05f, Spots = 0.2f, Blotches = 1f, Contrast = 2f, Lip = 0f, Warts = 0f, Gloss = 0.9f,
                ToeR = 0.07f, ToeG = 0.07f, ToeB = 0.08f, ToeTint = 1f,
                ClutchMin = 2, ClutchMax = 5,
                MinLifespan = 5000f, MaxLifespan = 6000f,
                Sociability = 0.6f,
                TerritoryRadius = 0.8f,
            },

            // Blue dart frog: the bright blue form of the dyeing dart frog, from forest islands in the
            // savanna of southern Suriname. Bold, likes it cooler than its yellow cousin, and calls very quietly.
            new FrogSpecies
            {
                Id = 7,
                Name = "Blue dart frog",
                CallPitch = 1300f, CallPulses = 2, CallRate = 2.5f, CallPurity = 0.1f, CallRange = 5f,
                LatinName = "Dendrobates tinctorius",
                ShortName = "Blue dart", Value = 110f,
                Genus = "Dendrobates",
                Nocturnal = false,
                LikesFlies = true,
                Skittish = 0.5f,
                MinTemperature = 21f, MaxTemperature = 26f,
                MinHumidity = 70f, MaxHumidity = 95f,
                HungerPerSecond = 1f / 310f,
                ThirstPerSecond = 1f / 155f,
                WanderSpeed = 0.38f, HuntSpeed = 0.9f, TravelSpeed = 0.7f,
                TongueReach = 0.3f, StrikeCooldown = 0.9f,
                AdultSize = 0.16f,
                ColourR = 0.10f, ColourG = 0.42f, ColourB = 0.92f,
                BellyR = 0.08f, BellyG = 0.28f, BellyB = 0.78f,
                EyeR = 0.06f, EyeG = 0.05f, EyeB = 0.05f,
                // Sky blue with a scatter of black spots and darker blue legs.
                MarkR = 0.03f, MarkG = 0.04f, MarkB = 0.12f, Spots = 1f, Blotches = 0.25f, Contrast = 2f, Lip = 0f, Warts = 0.05f, Gloss = 0.85f,
                ToeR = 0.05f, ToeG = 0.16f, ToeB = 0.62f, ToeTint = 0.8f,
                ClutchMin = 2, ClutchMax = 5,
                MinLifespan = 5200f, MaxLifespan = 6200f,
                Sociability = 0.3f,
                TerritoryRadius = 1.1f,
            },

            // Vietnamese mossy frog: looks just like a clump of moss on a wet rock, from cool mountain
            // forest streams. Frightened, it curls up and plays dead. Males hoot softly at night.
            new FrogSpecies
            {
                Id = 8,
                Name = "Vietnamese mossy frog",
                CallPitch = 950f, CallPulses = 1, CallRate = 1.1f, CallPurity = 0.95f,
                LatinName = "Theloderma corticale",
                ShortName = "Mossy", Value = 85f,
                Genus = "Theloderma",
                Defence = Defence.PlayDead,
                MinTemperature = 15f, MaxTemperature = 24f,
                MinHumidity = 65f, MaxHumidity = 95f,
                HungerPerSecond = 1f / 400f,
                ThirstPerSecond = 1f / 150f,
                DrinkPerSecond = 1f / 9f,
                WanderSpeed = 0.28f, HuntSpeed = 0.8f, TravelSpeed = 0.6f,
                AdultSize = 0.22f,
                ColourR = 0.34f, ColourG = 0.44f, ColourB = 0.20f,
                BellyR = 0.55f, BellyG = 0.56f, BellyB = 0.48f,
                EyeR = 0.55f, EyeG = 0.47f, EyeB = 0.28f,
                // Mossy green and bark brown all over, on the knobbliest skin of any tree frog.
                MarkR = 0.24f, MarkG = 0.13f, MarkB = 0.08f, Spots = 0.35f, Blotches = 0.7f, Lip = 0f, Warts = 1f, Gloss = 0.3f,
                ToeR = 0.4f, ToeG = 0.42f, ToeB = 0.22f, ToeTint = 0.4f,
                ClutchMin = 4, ClutchMax = 7,
                MinLifespan = 5200f, MaxLifespan = 6400f,
                Sociability = 0.5f,
                TerritoryRadius = 0.8f,
            },

            // Pied warty frog: a little cousin of the mossy frog from south-east Asia that hides in plain
            // sight by looking like a bird dropping. Likes it a little warmer.
            new FrogSpecies
            {
                Id = 9,
                Name = "Pied warty frog",
                CallPitch = 1500f, CallPulses = 1, CallRate = 1.4f, CallPurity = 0.85f,
                LatinName = "Theloderma asperum",
                ShortName = "Pied warty", Value = 70f,
                Genus = "Theloderma",
                Defence = Defence.PlayDead,
                MinTemperature = 21f, MaxTemperature = 26f,
                MinHumidity = 60f, MaxHumidity = 90f,
                HungerPerSecond = 1f / 380f,
                ThirstPerSecond = 1f / 160f,
                WanderSpeed = 0.28f, HuntSpeed = 0.8f, TravelSpeed = 0.62f,
                AdultSize = 0.14f,
                ColourR = 0.22f, ColourG = 0.15f, ColourB = 0.12f,
                BellyR = 0.36f, BellyG = 0.35f, BellyB = 0.36f,
                EyeR = 0.5f, EyeG = 0.08f, EyeB = 0.06f,
                // Dark brown splashed with creamy white, warty, with dark red eyes.
                MarkR = 0.92f, MarkG = 0.89f, MarkB = 0.82f, Spots = 0.15f, Blotches = 0.9f, Contrast = 1.4f, Lip = 0f, Warts = 0.85f, Gloss = 0.45f,
                ToeR = 0.3f, ToeG = 0.22f, ToeB = 0.18f, ToeTint = 0.4f,
                ClutchMin = 3, ClutchMax = 6,
                MinLifespan = 4600f, MaxLifespan = 5600f,
                Sociability = 0.5f,
                TerritoryRadius = 0.7f,
            },

            // Ornate horned frog: the "Pacman frog" of the Argentine grasslands, as wide as it is long and
            // mostly mouth. It half buries itself and waits for dinner to walk past. Lives alone by choice.
            new FrogSpecies
            {
                Id = 10,
                Name = "Ornate horned frog",
                CallPitch = 340f, CallPulses = 1, CallRate = 1.1f, CallPurity = 0.05f,
                LatinName = "Ceratophrys ornata",
                ShortName = "Ornate horned", Value = 75f,
                Genus = "Ceratophrys",
                Defence = Defence.PuffUp,
                LikesPerches = false,
                Ambush = true,
                MinTemperature = 23f, MaxTemperature = 28f,
                MinHumidity = 60f, MaxHumidity = 85f,
                HungerPerSecond = 1f / 480f,
                ThirstPerSecond = 1f / 210f,
                MealSize = 0.25f,
                WanderSpeed = 0.18f, HuntSpeed = 0.75f, TravelSpeed = 0.45f,
                TongueReach = 0.5f, StrikeCooldown = 1.5f,
                FightBonus = 0.5f, ClimbSkill = 0.4f,
                AdultSize = 0.30f,
                Girth = 1.3f, Horns = 0.6f,
                ColourR = 0.36f, ColourG = 0.62f, ColourB = 0.16f,
                BellyR = 0.93f, BellyG = 0.89f, BellyB = 0.68f,
                EyeR = 0.72f, EyeG = 0.6f, EyeB = 0.3f,
                // Grass green with big dark red-brown patches and grainy skin.
                MarkR = 0.32f, MarkG = 0.10f, MarkB = 0.06f, Spots = 0.35f, Blotches = 0.9f, Contrast = 1.4f, Lip = 0f, Warts = 0.5f, Gloss = 0.4f,
                ToeR = 0.6f, ToeG = 0.55f, ToeB = 0.3f, ToeTint = 0.4f,
                ClutchMin = 5, ClutchMax = 8,
                MinLifespan = 5000f, MaxLifespan = 6200f,
                Sociability = 0f,
                TerritoryRadius = 1.6f,
            },

            // Cranwell's horned frog: the ornate horned frog's brown cousin from the dry Gran Chaco, with
            // taller horns. Copes with drier air.
            new FrogSpecies
            {
                Id = 11,
                Name = "Cranwell's horned frog",
                CallPitch = 390f, CallPulses = 1, CallRate = 1.3f, CallPurity = 0.05f,
                LatinName = "Ceratophrys cranwelli",
                ShortName = "Cranwell's", Value = 65f,
                Genus = "Ceratophrys",
                Defence = Defence.PuffUp,
                LikesPerches = false,
                Ambush = true,
                MinTemperature = 23f, MaxTemperature = 30f,
                MinHumidity = 45f, MaxHumidity = 80f,
                HungerPerSecond = 1f / 480f,
                ThirstPerSecond = 1f / 230f,
                MealSize = 0.25f,
                WanderSpeed = 0.18f, HuntSpeed = 0.75f, TravelSpeed = 0.45f,
                TongueReach = 0.5f, StrikeCooldown = 1.5f,
                FightBonus = 0.4f, ClimbSkill = 0.4f,
                AdultSize = 0.27f,
                Girth = 1.28f, Horns = 1f,
                ColourR = 0.60f, ColourG = 0.42f, ColourB = 0.24f,
                BellyR = 0.92f, BellyG = 0.86f, BellyB = 0.70f,
                EyeR = 0.70f, EyeG = 0.5f, EyeB = 0.25f,
                // Dead-leaf brown with darker patches.
                MarkR = 0.24f, MarkG = 0.13f, MarkB = 0.07f, Spots = 0.2f, Blotches = 0.8f, Contrast = 1.3f, Lip = 0f, Warts = 0.45f, Gloss = 0.4f,
                ToeR = 0.6f, ToeG = 0.45f, ToeB = 0.3f, ToeTint = 0.4f,
                ClutchMin = 5, ClutchMax = 8,
                MinLifespan = 5000f, MaxLifespan = 6200f,
                Sociability = 0f,
                TerritoryRadius = 1.5f,
            },
        };

        /// <summary>True if two species can interbreed (they are in the same genus).</summary>
        public static bool CanInterbreed(byte a, byte b) => a == b || FrogOf(a).Genus == FrogOf(b).Genus;

        private static readonly System.Collections.Generic.Dictionary<int, FrogSpecies> Variants =
            new System.Collections.Generic.Dictionary<int, FrogSpecies>();

        /// <summary>The numbers for one particular frog: its species, blended with its hybrid ancestry and changed by its mutations.</summary>
        public static FrogSpecies FrogOf(AgentStore a, int i) => FrogFor(a.Species[i], a.Genes[i]);

        /// <summary>
        /// The numbers for a frog of this main species and these genes. Pure-bred frogs without
        /// mutations get the plain species. Others get a blended and mutated copy, worked out once
        /// and then reused (the copies depend only on fixed data, so sharing them is safe).
        /// </summary>
        public static FrogSpecies FrogFor(byte species, in Genome g)
        {
            ushort visible = g.Visible;
            bool hybrid = g.IsHybrid && g.HybridSpecies != species && g.HybridSpecies < Frogs.Length;
            if (!hybrid && visible == 0) return FrogOf(species);
            int step = hybrid ? (int)(g.HybridShare * 8f + 0.5f) : 0; // in eighths, 0..4
            if (step == 0) hybrid = false;
            int key = (species & 0xF) | ((hybrid ? g.HybridSpecies & 0xF : 0) << 4) | (step << 8) | (visible << 12);
            lock (Variants)
            {
                if (Variants.TryGetValue(key, out var cached)) return cached;
                var main = FrogOf(species);
                var sp = hybrid ? FrogSpecies.Blend(main, FrogOf(g.HybridSpecies), step / 8f) : main.Clone();
                if (hybrid)
                {
                    var other = FrogOf(g.HybridSpecies);
                    sp.Name = main.ShortName + " × " + other.ShortName + " hybrid";
                    sp.ShortName = main.ShortName + " hybrid";
                }
                Mutations.Apply(sp, visible);
                Variants[key] = sp;
                return sp;
            }
        }

        /// <summary>White's tree frog, the starter species.</summary>
        public static FrogSpecies Frog => Frogs[0];

        public static readonly InsectSpecies Insect = new InsectSpecies();

        /// <summary>The species for a stored species byte (unknown values fall back to the first species).</summary>
        public static FrogSpecies FrogOf(byte id) => id < Frogs.Length ? Frogs[id] : Frogs[0];

        private static readonly string[] FrogNames =
        {
            "Basil", "Pip", "Mossy", "Jade", "Puddle", "Kiwi", "Olive", "Sprout", "Fern", "Pickle",
            "Lily", "Bean", "Clover", "Gumdrop", "Dewey", "Juniper", "Taro", "Minnow", "Pebble", "Sage",
            "Bramble", "Twig", "Lime", "Nori", "Wasabi", "Marsh", "Reed", "Peapod", "Bud", "Algae",
        };

        /// <summary>A friendly name that never changes for a given frog id.</summary>
        public static string FrogName(int id)
        {
            string name = FrogNames[(id * 7 + 3) % FrogNames.Length];
            int round = id / FrogNames.Length;
            return round == 0 ? name : name + " " + (round + 1);
        }

        /// <summary>A plain word for a life stage, for the inspector.</summary>
        public static string StageName(LifeStage stage)
        {
            switch (stage)
            {
                case LifeStage.Egg: return "egg";
                case LifeStage.Tadpole: return "tadpole";
                case LifeStage.Froglet: return "froglet";
                case LifeStage.Juvenile: return "juvenile";
                case LifeStage.Elder: return "elder";
                default: return "adult";
            }
        }
    }
}
