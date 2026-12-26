using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>Things the player can research to unlock. Never reorder: saves store them as bits.</summary>
    public enum Research : byte
    {
        TreeFrogs = 0,
        Toads = 1,
        Carpentry = 2,
        Masonry = 3,
        Botany = 4,
        Feeder = 5,
        GeneticsLab = 6,
        Marketing = 7,
        Automation = 8,
        SmartController = 9,
        Playground = 10,
        Teleporters = 11,
        FrogBand = 12,
        RecRoom = 13,
        ClimbingWall = 14,
        WallFeatures = 15,
        AncientWonders = 16,
        JapaneseGarden = 17,
        ChineseGarden = 18,
        OldChurches = 19,
        FamousLandmarks = 20,
        NordicLands = 21,
        MiddleEast = 22,
        LatinAmerica = 23,
        Africa = 24,
        SouthAsia = 25,
        EuropePacific = 26,
        FrontierTown = 27,
        OpenRange = 28,
        DartFrogs = 29,
    }

    public sealed class ResearchInfo
    {
        public Research Id;
        public string Name;
        public string Description;
        /// <summary>Research points needed. Points come from discoveries, new species, contracts and visitors.</summary>
        public int Points;
        /// <summary>Money it costs as well.</summary>
        public float Money;
    }

    /// <summary>
    /// Money mode: the tank's money, reputation, research and contracts, and the price of everything.
    ///
    /// * Money comes from visitors (more come to an appealing tank with a good reputation), selling
    ///   frogs (rare ones are worth much more) and contracts (a buyer asks for certain frogs).
    /// * Money goes on parts, devices, frogs and crickets, on power for heaters and misters, and on
    ///   upkeep (cleaning and care: a little per minute, plus a little per frog).
    /// * Research points come from discoveries (new mutations and hybrids), registering new species,
    ///   finishing contracts and visitors. Research unlocks more species, parts, the feeder, the
    ///   mutation boost and marketing.
    ///
    /// With money mode off (sandbox), everything is free and unlocked. Saved (version 8).
    /// </summary>
    public sealed class Economy
    {
        /// <summary>Money mode on. Off is the sandbox: everything free and unlocked.</summary>
        public bool Enabled;
        public double Money;
        /// <summary>0 to 100. A good reputation brings more visitors; escapes and missed contracts hurt it.</summary>
        public float Reputation = 10f;
        public int ResearchPoints;
        /// <summary>Researched items, one bit each (see <see cref="Research"/>).</summary>
        public uint Researched;
        /// <summary>Style sets bought, one bit each (see <see cref="TankLooks.Styles"/>). Saved from version 9.</summary>
        public uint StylesOwned;
        /// <summary>Tables bought, one bit each (see <see cref="TankLooks.Tables"/>). Saved from version 28.</summary>
        public uint TablesOwned;
        /// <summary>Back walls bought, one bit each (see <see cref="TankLooks.BackWalls"/>). Saved from version 29.</summary>
        public uint BackWallsOwned;
        /// <summary>True once deep relief for the back wall has been bought (see <see cref="TankLooks.UseDeepRelief"/>). Saved from version 30.</summary>
        public bool DeepReliefOwned;
        /// <summary>True once the living wall has been bought (see <see cref="TankLooks.UseLivingWall"/>). Saved from version 34.</summary>
        public bool LivingWallOwned;
        /// <summary>True once splitting the back wall into sections has been bought (see <see cref="TankLooks.SetWallSections"/>). Saved from version 35.</summary>
        public bool WallSectionsOwned;
        /// <summary>True once the wall brush has been bought (see <see cref="TankLooks.BuyWallSculpt"/>). Saved from version 36.</summary>
        public bool WallSculptOwned;
        /// <summary>True once side walls have been bought (see <see cref="TankLooks.SetSideWalls"/>). Saved from version 37.</summary>
        public bool SideWallsOwned;
        /// <summary>True once the bowfront glass has been bought (see <see cref="TankLooks.SetBowfront"/>). Saved from version 40.</summary>
        public bool BowfrontOwned;
        /// <summary>True once the round tank and the tall glass have been bought (see <see cref="TankLooks.SetRound"/> and <see cref="TankLooks.SetGlass"/>). Saved from version 79.</summary>
        public bool RoundOwned, TallGlassOwned;
        /// <summary>
        /// The plants and curios expeditions have found, one bit per kind from <see cref="ExpeditionBoard.FirstFind"/>.
        /// They are never for sale: the sandbox has to find them too. Saved from version 67.
        /// </summary>
        public ushort FoundParts { get; internal set; }
        /// <summary>Visitors so far.</summary>
        public long Visitors;
        /// <summary>Frogs sold so far.</summary>
        public int Sold;

        // Totals for the money panel.
        public double EarnedVisitors, EarnedSales, EarnedContracts;
        /// <summary>Money from the tank build: tips, gifts and finds (Phase 6). Saved from version 16.</summary>
        public double EarnedBonus;
        public double SpentPower, SpentUpkeep, SpentShop;

        public readonly List<Contract> Contracts = new List<Contract>();
        public int NextContractId = 1;
        /// <summary>Seconds until the next contract offer.</summary>
        public float ContractTimer = 30f;
        /// <summary>Part of a visitor still to arrive (visitors come one at a time).</summary>
        public float VisitorCarry;

        /// <summary>How appealing the tank is to visitors, worked out every few seconds. Not saved.</summary>
        public float Appeal;
        /// <summary>Visitors per minute right now. Not saved.</summary>
        public float VisitorsPerMinute;
        /// <summary>Money per minute going on power and upkeep right now. Not saved.</summary>
        public float CostPerMinute;

        public const float StartingMoney = 300f;
        public const int MaxContracts = 3;
        public const float ContractSeconds = 900f;
        public const float ContractEvery = 180f;

        /// <summary>Turns money mode on with starting money, as for a new game.</summary>
        public void StartMoneyMode()
        {
            Enabled = true;
            Money = StartingMoney;
            Reputation = 10f;
        }

        public static string Format(double money) => (money < 0 ? "-$" : "$") + Math.Abs(Math.Round(money)).ToString("0");

        public bool CanAfford(double cost) => !Enabled || Money + 1e-6 >= cost;

        /// <summary>Pays for something if money mode is on. Returns false and why if there is not enough money.</summary>
        public bool Spend(double cost, string what, out string why)
        {
            why = "";
            if (!Enabled || cost <= 0) return true;
            if (Money + 1e-6 < cost)
            {
                why = "Not enough money: " + what + " costs " + Format(cost) + " and you have " + Format(Money) + ".";
                return false;
            }
            Money -= cost;
            SpentShop += cost;
            return true;
        }

        /// <summary>Adds bonus money (tips, gifts, finds from the tank build) in money mode.</summary>
        public void Earn(double amount)
        {
            if (!Enabled || amount <= 0) return;
            Money += amount;
            EarnedBonus += amount;
        }

        /// <summary>Gives back all of what something cost, when it is called off before it was used.</summary>
        public void Refund(double cost)
        {
            if (!Enabled || cost <= 0) return;
            Money += cost;
            SpentShop -= cost;
        }

        /// <summary>Gives back half of what something cost, when it is taken out of the tank.</summary>
        public void RefundHalf(double cost)
        {
            if (!Enabled || cost <= 0) return;
            Money += 0.5 * cost;
            SpentShop -= 0.5 * cost;
        }

        // ------------------------------------------------------------------ prices

        public static float PartCost(PlacedPart p) => PartCost(p.Kind, p.Scale, p.Material);
        public static float PartCost(PartKind kind, float scale, PartMaterial material = PartMaterial.Classic) =>
            (float)Math.Round(Parts.Info(kind).Cost * scale * scale * (PartMaterials.Takes(kind) ? PartMaterials.Info(material).CostFactor : 1f));

        public static float DeviceCost(DeviceKind kind) =>
            kind == DeviceKind.Heater ? 60f : kind == DeviceKind.Mister ? 50f : kind == DeviceKind.Controller ? 80f : 40f;
        /// <summary>What one clean of the tank costs, by hand or by the cleaning service.</summary>
        public const float CleaningCost = 10f;
        public const float CricketsCost = 3f;
        public const float FeederRefillCost = 15f;

        public static float FrogCost(byte species) => SpeciesCatalog.FrogOf(species).Value;

        /// <summary>
        /// What a frog would sell for. Grown, calm frogs are worth most. Rarity counts for a lot: hybrids
        /// are worth up to 1.75 times more, each mutation it shows 1.6 times, a registered species twice,
        /// and a new type that has bred true for longer a little more again.
        /// </summary>
        public static float SaleValue(World w, int i)
        {
            var a = w.Agents;
            if (i < 0 || i >= a.Count || a.Kind[i] != AgentKind.Frog) return 0f;
            var g = a.Genes[i];
            float value = SpeciesCatalog.FrogOf(a.Species[i]).Value;
            if (g.IsHybrid)
            {
                float other = SpeciesCatalog.FrogOf(g.HybridSpecies).Value;
                value = value + (other - value) * g.HybridShare;
                value *= 1f + 1.5f * g.HybridShare;
            }
            ushort muts = g.Visible;
            for (int m = 0; m < Mutations.Count; m++) if ((muts & (1 << m)) != 0) value *= 1.6f;
            // Collectors pay a little more for each colour morph that shows (Phase 8 part 5).
            value *= 1f + 0.2f * Morphs.ShowingCount(g.Morphs);
            int type = Lineage.TypeOf(a, i);
            if (Lineage.IsNewType(type))
            {
                if (w.IsRegistered(type)) value *= 2f;
                value *= 1f + 0.1f * Math.Min((int)g.Generation, 5);
            }
            // Breeder's Lab nodes: rare frogs are worth more.
            if (g.IsHybrid || muts != 0 || (Lineage.IsNewType(type) && w.IsRegistered(type))) value *= w.Build.Times(BuildStat.RareValue);
            switch (a.Stage[i])
            {
                case LifeStage.Egg: value *= 0.05f; break;
                case LifeStage.Tadpole: value *= 0.1f; break;
                case LifeStage.Froglet: value *= 0.3f; break;
                case LifeStage.Juvenile: value *= 0.6f; break;
                case LifeStage.Elder: value *= 0.5f; break;
            }
            value *= 1f - 0.5f * Math.Min(1f, Math.Max(0f, a.Stress[i]));
            return (float)Math.Max(1.0, Math.Round(value));
        }

        // ------------------------------------------------------------------ research

        public static readonly ResearchInfo[] AllResearch =
        {
            new ResearchInfo { Id = Research.TreeFrogs, Name = "Tree frog care", Points = 3, Money = 100f,
                Description = "Lets you buy red-eyed, White-lipped and Morelet's tree frogs, and mossy and pied warty frogs." },
            new ResearchInfo { Id = Research.Toads, Name = "Toads and horned frogs", Points = 2, Money = 60f,
                Description = "Lets you buy yellow-bellied toads, and ornate and Cranwell's horned frogs." },
            new ResearchInfo { Id = Research.Carpentry, Name = "Carpentry", Points = 2, Money = 80f,
                Description = "Branches, pillars, platforms and ramps for the Build menu." },
            new ResearchInfo { Id = Research.Masonry, Name = "Masonry", Points = 2, Money = 60f,
                Description = "Walls for the Build menu." },
            new ResearchInfo { Id = Research.Botany, Name = "Botany", Points = 1, Money = 40f,
                Description = "Ferns for the Build menu." },
            new ResearchInfo { Id = Research.Feeder, Name = "Automatic feeder", Points = 3, Money = 120f,
                Description = "A feeder that releases crickets on its own." },
            new ResearchInfo { Id = Research.GeneticsLab, Name = "Genetics lab", Points = 6, Money = 250f,
                Description = "Unlocks the mutation boost switch: 25 times more mutations." },
            new ResearchInfo { Id = Research.Marketing, Name = "Marketing", Points = 4, Money = 150f,
                Description = "Posters and a website: 25% more visitors." },
            new ResearchInfo { Id = Research.Automation, Name = "Automation", Points = 3, Money = 120f,
                Description = "Sensor misters that spray when the air gets dry, feeders that release crickets when food runs short and refill themselves, and a cleaning service." },
            new ResearchInfo { Id = Research.SmartController, Name = "Smart controller", Points = 6, Money = 250f,
                Description = "A controller that sets heaters, misters, feeders and cleaning to suit the frogs near each one." },
            new ResearchInfo { Id = Research.Playground, Name = "Frog playground", Points = 2, Money = 100f,
                Description = "Slides, spiral staircases, air tunnels and elevators. Frogs play on them by themselves, and visitors love to watch." },
            new ResearchInfo { Id = Research.Teleporters, Name = "Teleporters", Points = 5, Money = 300f,
                Description = "Teleporter pads: frogs step on one and pop out of its partner anywhere in the tank." },
            new ResearchInfo { Id = Research.FrogBand, Name = "Frog band", Points = 3, Money = 150f,
                Description = "A stage, a microphone, guitars and drums. When every instrument has a frog, the band plays a song, and frogs nearby gather to listen." },
            new ResearchInfo { Id = Research.RecRoom, Name = "Rec room", Points = 3, Money = 150f,
                Description = "Air hockey, foosball, ping pong, cup pong and skee-ball. Frogs pair up and play; others stop to watch." },
            new ResearchInfo { Id = Research.ClimbingWall, Name = "Climbing wall", Points = 3, Money = 200f,
                Description = "Ledges, vine nets and planters that hang on the back wall. Frogs climb up to them by themselves." },
            new ResearchInfo { Id = Research.WallFeatures, Name = "Wall features", Points = 4, Money = 250f,
                Description = "A wall waterfall frogs drink from, a cave to hide in, a heated basking rock and a cricket colony that feeds the tank by itself." },
            new ResearchInfo { Id = Research.AncientWonders, Name = "Ancient wonders", Points = 4, Money = 300f,
                Description = "Landmarks from the ancient world: a pyramid, an obelisk, a frog sphinx, a stepped temple and a ball court. Frogs climb them and play ball." },
            new ResearchInfo { Id = Research.JapaneseGarden, Name = "Japanese garden", Points = 4, Money = 300f,
                Description = "A pagoda frogs hop up roof by roof, a torii gate, a moon bridge, a stone lantern that glows at night and a tea house with a veranda." },
            new ResearchInfo { Id = Research.ChineseGarden, Name = "Chinese garden", Points = 4, Money = 300f,
                Description = "A pavilion with benches, a round moon gate, a zigzag bridge, Great Wall sections to draw in runs and a watchtower frogs climb." },
            new ResearchInfo { Id = Research.OldChurches, Name = "Old churches", Points = 4, Money = 300f,
                Description = "A Gothic stone chapel with a rose window, an onion-dome Orthodox church, a bell tower frogs climb and cloister arches to draw round a garden." },
            new ResearchInfo { Id = Research.FamousLandmarks, Name = "Famous landmarks", Points = 5, Money = 400f,
                Description = "Famous landmarks in miniature: a leaning tower, an iron lattice tower, a clock tower that tells the real time, standing stones and an arena ruin." },
            new ResearchInfo { Id = Research.NordicLands, Name = "World tour: Nordic lands", Points = 4, Money = 300f,
                Description = "A stave church, a Viking longhouse with a turf roof, a longship that floats on a pond, a rune stone and a red fishing cabin on stilts." },
            new ResearchInfo { Id = Research.MiddleEast, Name = "World tour: Middle East & North Africa", Points = 4, Money = 300f,
                Description = "A domed palace, a minaret, a courtyard fountain frogs drink from, a souk stall, a desert tent and a windcatcher that cools the air." },
            new ResearchInfo { Id = Research.LatinAmerica, Name = "World tour: Mexico & Latin America", Points = 4, Money = 300f,
                Description = "A mission church with a bell gable, a hacienda with a tiled fountain, strings of papel picado lights and stone terraces from the Andes." },
            new ResearchInfo { Id = Research.Africa, Name = "World tour: Africa", Points = 4, Money = 300f,
                Description = "A great stone enclosure with a conical tower, a round thatched hut, a boldly painted wall and a tree house in a baobab." },
            new ResearchInfo { Id = Research.SouthAsia, Name = "World tour: South & Southeast Asia", Points = 4, Money = 300f,
                Description = "A sandstone palace with chhatris, a stepwell frogs drink from, a Thai house on stilts and a temple tower inspired by Angkor." },
            new ResearchInfo { Id = Research.EuropePacific, Name = "World tour: Europe & the Pacific", Points = 5, Money = 400f,
                Description = "A Dutch windmill with turning sails, a Swiss chalet, a Greek island chapel, a Venetian bridge, moai heads and an overwater hut." },
            new ResearchInfo { Id = Research.FrontierTown, Name = "Wild West: frontier town", Points = 4, Money = 300f,
                Description = "A saloon with swinging doors, a general store and sheriff's office, a water tower, hitching rails along a boardwalk and a little frontier chapel." },
            new ResearchInfo { Id = Research.OpenRange, Name = "Wild West: the open range", Points = 4, Money = 300f,
                Description = "Saguaro cacti, rolling tumbleweeds, a covered wagon, a mine entrance with an ore cart, a wind pump and trough, a log cabin and a campfire." },
            new ResearchInfo { Id = Research.DartFrogs, Name = "Dart frogs", Points = 5, Money = 200f,
                Description = "Lets you buy yellow-banded and blue dart frogs: tiny, bold and about by day." },
        };

        public static ResearchInfo InfoOf(Research r) => AllResearch[(int)r];

        public bool Has(Research r) => !Enabled || (Researched & (1u << (int)r)) != 0;

        /// <summary>Researches something if there are enough points and money. Returns false and why if not.</summary>
        public bool DoResearch(Research r, out string why)
        {
            why = "";
            var info = InfoOf(r);
            if (Has(r)) { why = info.Name + " is already done."; return false; }
            if (ResearchPoints < info.Points) { why = info.Name + " needs " + info.Points + " research points; you have " + ResearchPoints + "."; return false; }
            if (!Spend(info.Money, info.Name, out why)) return false;
            ResearchPoints -= info.Points;
            Researched |= 1u << (int)r;
            return true;
        }

        public void AddResearchPoints(int n)
        {
            if (Enabled) ResearchPoints += n;
        }

        private static int FindBit(PartKind kind) => 1 << (kind - ExpeditionBoard.FirstFind);

        /// <summary>An expedition's plant or curio can be built from now on.</summary>
        public void LearnPart(PartKind kind)
        {
            if (ExpeditionBoard.IsFind(kind)) FoundParts |= (ushort)FindBit(kind);
        }

        /// <summary>What a locked part needs first, for messages: "Masonry research (Money menu)".</summary>
        public static string NeededFor(PartKind kind) => ExpeditionBoard.IsFind(kind)
            ? "an expedition to the " + ExpeditionBoard.PlaceOf(kind).Name.ToLowerInvariant() + " (Goals)" : UnlockedBy(kind) + " research (Money menu)";

        /// <summary>Whether the Build menu offers a part (starter parts always; others need research).</summary>
        public bool PartUnlocked(PartKind kind)
        {
            if (ExpeditionBoard.IsFind(kind)) return (FoundParts & FindBit(kind)) != 0;
            switch (kind)
            {
                case PartKind.Branch:
                case PartKind.Pillar:
                case PartKind.Platform:
                case PartKind.Ramp:
                    return Has(Research.Carpentry);
                case PartKind.Wall:
                case PartKind.PavedPath:
                case PartKind.IronFence:
                case PartKind.TallWall:
                case PartKind.RetainingWall:
                case PartKind.ArchedWall:
                case PartKind.RuinedWall:
                case PartKind.Steps:
                case PartKind.Brick:
                case PartKind.Column:
                case PartKind.Roof:
                case PartKind.Bridge:
                case PartKind.Well:
                case PartKind.Archway:
                case PartKind.Tower:
                    return Has(Research.Masonry);
                case PartKind.Boardwalk:
                case PartKind.RailFence:
                case PartKind.WattleFence:
                case PartKind.BambooFence:
                case PartKind.RopeBridge:
                case PartKind.Gazebo:
                    return Has(Research.Carpentry);
                case PartKind.Fern:
                case PartKind.Hedge:
                    return Has(Research.Botany);
                case PartKind.Slide:
                case PartKind.SpiralStairs:
                case PartKind.AirTunnel:
                case PartKind.Elevator:
                    return Has(Research.Playground);
                case PartKind.Teleporter: return Has(Research.Teleporters);
                case PartKind.Stage:
                case PartKind.Microphone:
                case PartKind.Guitar:
                case PartKind.BassGuitar:
                case PartKind.DrumKit:
                    return Has(Research.FrogBand);
                case PartKind.AirHockey:
                case PartKind.Foosball:
                case PartKind.PingPong:
                case PartKind.CupPong:
                case PartKind.SkeeBall:
                    return Has(Research.RecRoom);
                case PartKind.WallLedge:
                case PartKind.VineNet:
                case PartKind.WallPlanter:
                    return Has(Research.ClimbingWall);
                case PartKind.WallWaterfall:
                case PartKind.WallCave:
                case PartKind.BaskingRock:
                case PartKind.CricketColony:
                    return Has(Research.WallFeatures);
                case PartKind.Pyramid:
                case PartKind.Obelisk:
                case PartKind.FrogSphinx:
                case PartKind.SteppedTemple:
                case PartKind.BallCourt:
                    return Has(Research.AncientWonders);
                case PartKind.Pagoda:
                case PartKind.ToriiGate:
                case PartKind.MoonBridge:
                case PartKind.StoneLantern:
                case PartKind.TeaHouse:
                    return Has(Research.JapaneseGarden);
                case PartKind.Pavilion:
                case PartKind.MoonGate:
                case PartKind.ZigzagBridge:
                case PartKind.GreatWall:
                case PartKind.Watchtower:
                    return Has(Research.ChineseGarden);
                case PartKind.GothicChapel:
                case PartKind.OnionChurch:
                case PartKind.BellTower:
                case PartKind.Cloister:
                    return Has(Research.OldChurches);
                case PartKind.LeaningTower:
                case PartKind.LatticeTower:
                case PartKind.ClockTower:
                case PartKind.StandingStones:
                case PartKind.ArenaRuin:
                    return Has(Research.FamousLandmarks);
                case PartKind.StaveChurch:
                case PartKind.Longhouse:
                case PartKind.Longship:
                case PartKind.RuneStone:
                case PartKind.FishingCabin:
                    return Has(Research.NordicLands);
                case PartKind.DomedPalace:
                case PartKind.Minaret:
                case PartKind.CourtyardFountain:
                case PartKind.SoukStall:
                case PartKind.DesertTent:
                case PartKind.Windcatcher:
                    return Has(Research.MiddleEast);
                case PartKind.MissionChurch:
                case PartKind.Hacienda:
                case PartKind.PapelPicado:
                case PartKind.AndeanTerraces:
                    return Has(Research.LatinAmerica);
                case PartKind.StoneEnclosure:
                case PartKind.ThatchedHut:
                case PartKind.PaintedWall:
                case PartKind.BaobabTreeHouse:
                    return Has(Research.Africa);
                case PartKind.ChhatriPalace:
                case PartKind.Stepwell:
                case PartKind.StiltHouse:
                case PartKind.TempleTower:
                    return Has(Research.SouthAsia);
                case PartKind.DutchWindmill:
                case PartKind.SwissChalet:
                case PartKind.GreekChapel:
                case PartKind.VenetianBridge:
                case PartKind.MoaiHeads:
                case PartKind.OverwaterHut:
                    return Has(Research.EuropePacific);
                case PartKind.Saloon:
                case PartKind.GeneralStore:
                case PartKind.WaterTower:
                case PartKind.HitchingRail:
                case PartKind.FrontierChapel:
                    return Has(Research.FrontierTown);
                case PartKind.Saguaro:
                case PartKind.Tumbleweeds:
                case PartKind.CoveredWagon:
                case PartKind.MineEntrance:
                case PartKind.WindPump:
                case PartKind.LogCabin:
                case PartKind.Campfire:
                    return Has(Research.OpenRange);
                default: return true;
            }
        }

        /// <summary>Whether a species can be bought (White's and fire-bellied always; others need research).</summary>
        public bool SpeciesUnlocked(byte species)
        {
            switch (species)
            {
                case 1:
                case 3:
                case 4:
                case 8:
                case 9:
                    return Has(Research.TreeFrogs);
                case 5:
                case 10:
                case 11:
                    return Has(Research.Toads);
                case 6:
                case 7:
                    return Has(Research.DartFrogs);
                default: return true;
            }
        }

        public bool DeviceUnlocked(DeviceKind kind) =>
            kind == DeviceKind.Feeder ? Has(Research.Feeder) : kind == DeviceKind.Controller ? Has(Research.SmartController) : true;

        /// <summary>Whether an automation tier can be used (Basic always; Sensor needs Automation; Smart needs the Smart controller research).</summary>
        public bool ModeUnlocked(DeviceMode mode) =>
            mode == DeviceMode.Basic || (mode == DeviceMode.Sensor ? Has(Research.Automation) : Has(Research.SmartController));

        /// <summary>The research that unlocks an automation tier, for messages.</summary>
        public static string UnlockedBy(DeviceMode mode) =>
            InfoOf(mode == DeviceMode.Smart ? Research.SmartController : Research.Automation).Name;

        /// <summary>The research that unlocks a part, for messages.</summary>
        public static string UnlockedBy(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Wall:
                case PartKind.PavedPath:
                case PartKind.IronFence:
                case PartKind.TallWall:
                case PartKind.RetainingWall:
                case PartKind.ArchedWall:
                case PartKind.RuinedWall:
                case PartKind.Steps:
                case PartKind.Brick:
                case PartKind.Column:
                case PartKind.Roof:
                case PartKind.Bridge:
                case PartKind.Well:
                case PartKind.Archway:
                case PartKind.Tower:
                    return InfoOf(Research.Masonry).Name;
                case PartKind.Fern:
                case PartKind.Hedge:
                    return InfoOf(Research.Botany).Name;
                case PartKind.Slide:
                case PartKind.SpiralStairs:
                case PartKind.AirTunnel:
                case PartKind.Elevator:
                    return InfoOf(Research.Playground).Name;
                case PartKind.Teleporter: return InfoOf(Research.Teleporters).Name;
                case PartKind.Stage:
                case PartKind.Microphone:
                case PartKind.Guitar:
                case PartKind.BassGuitar:
                case PartKind.DrumKit:
                    return InfoOf(Research.FrogBand).Name;
                case PartKind.AirHockey:
                case PartKind.Foosball:
                case PartKind.PingPong:
                case PartKind.CupPong:
                case PartKind.SkeeBall:
                    return InfoOf(Research.RecRoom).Name;
                case PartKind.WallLedge:
                case PartKind.VineNet:
                case PartKind.WallPlanter:
                    return InfoOf(Research.ClimbingWall).Name;
                case PartKind.WallWaterfall:
                case PartKind.WallCave:
                case PartKind.BaskingRock:
                case PartKind.CricketColony:
                    return InfoOf(Research.WallFeatures).Name;
                case PartKind.Pyramid:
                case PartKind.Obelisk:
                case PartKind.FrogSphinx:
                case PartKind.SteppedTemple:
                case PartKind.BallCourt:
                    return InfoOf(Research.AncientWonders).Name;
                case PartKind.Pagoda:
                case PartKind.ToriiGate:
                case PartKind.MoonBridge:
                case PartKind.StoneLantern:
                case PartKind.TeaHouse:
                    return InfoOf(Research.JapaneseGarden).Name;
                case PartKind.Pavilion:
                case PartKind.MoonGate:
                case PartKind.ZigzagBridge:
                case PartKind.GreatWall:
                case PartKind.Watchtower:
                    return InfoOf(Research.ChineseGarden).Name;
                case PartKind.GothicChapel:
                case PartKind.OnionChurch:
                case PartKind.BellTower:
                case PartKind.Cloister:
                    return InfoOf(Research.OldChurches).Name;
                case PartKind.LeaningTower:
                case PartKind.LatticeTower:
                case PartKind.ClockTower:
                case PartKind.StandingStones:
                case PartKind.ArenaRuin:
                    return InfoOf(Research.FamousLandmarks).Name;
                case PartKind.StaveChurch:
                case PartKind.Longhouse:
                case PartKind.Longship:
                case PartKind.RuneStone:
                case PartKind.FishingCabin:
                    return InfoOf(Research.NordicLands).Name;
                case PartKind.DomedPalace:
                case PartKind.Minaret:
                case PartKind.CourtyardFountain:
                case PartKind.SoukStall:
                case PartKind.DesertTent:
                case PartKind.Windcatcher:
                    return InfoOf(Research.MiddleEast).Name;
                case PartKind.MissionChurch:
                case PartKind.Hacienda:
                case PartKind.PapelPicado:
                case PartKind.AndeanTerraces:
                    return InfoOf(Research.LatinAmerica).Name;
                case PartKind.StoneEnclosure:
                case PartKind.ThatchedHut:
                case PartKind.PaintedWall:
                case PartKind.BaobabTreeHouse:
                    return InfoOf(Research.Africa).Name;
                case PartKind.ChhatriPalace:
                case PartKind.Stepwell:
                case PartKind.StiltHouse:
                case PartKind.TempleTower:
                    return InfoOf(Research.SouthAsia).Name;
                case PartKind.DutchWindmill:
                case PartKind.SwissChalet:
                case PartKind.GreekChapel:
                case PartKind.VenetianBridge:
                case PartKind.MoaiHeads:
                case PartKind.OverwaterHut:
                    return InfoOf(Research.EuropePacific).Name;
                case PartKind.Saloon:
                case PartKind.GeneralStore:
                case PartKind.WaterTower:
                case PartKind.HitchingRail:
                case PartKind.FrontierChapel:
                    return InfoOf(Research.FrontierTown).Name;
                case PartKind.Saguaro:
                case PartKind.Tumbleweeds:
                case PartKind.CoveredWagon:
                case PartKind.MineEntrance:
                case PartKind.WindPump:
                case PartKind.LogCabin:
                case PartKind.Campfire:
                    return InfoOf(Research.OpenRange).Name;
                default: return InfoOf(Research.Carpentry).Name;
            }
        }
    }
}
