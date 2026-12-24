using System;
using System.Collections.Generic;
using System.Text;

namespace FrogTerrarium.Simulation
{
    /// <summary>The six schools of the tank build tree. Never reorder: node numbers depend on them.</summary>
    public enum BuildSchool : byte
    {
        Showroom = 0,
        BreedersLab = 1,
        WildHabitat = 2,
        Funhouse = 3,
        Clockwork = 4,
        Chaos = 5,
    }

    /// <summary>What a build node changes. Values add up over every node taken.</summary>
    public enum BuildStat
    {
        /// <summary>Appeal from decorations, as a fraction (+0.1 = 10% more).</summary>
        DecorAppeal,
        /// <summary>What each visitor pays (ticket and tip), as a fraction.</summary>
        Ticket,
        /// <summary>Visitors a minute, as a fraction.</summary>
        Visitors,
        /// <summary>How fast the reputation follows the tank's appeal, as a fraction.</summary>
        Reputation,
        /// <summary>Rewards for buyers' orders, as a fraction.</summary>
        ContractReward,
        /// <summary>Chance of a new mutation in each egg, as a fraction.</summary>
        MutationChance,
        /// <summary>Sale value of hybrids, mutants and registered species, as a fraction.</summary>
        RareValue,
        /// <summary>Eggs in each clutch, as a fraction.</summary>
        Clutch,
        /// <summary>How fertile hybrids are, as a fraction.</summary>
        HybridFertility,
        /// <summary>Extra research points for each new mutation, hybrid and registered species.</summary>
        DiscoveryResearch,
        /// <summary>How fast hunger and thirst grow, as a fraction (negative is slower).</summary>
        Appetite,
        /// <summary>How fast crickets breed, as a fraction.</summary>
        InsectBreeding,
        /// <summary>How many crickets the tank holds, as a fraction.</summary>
        InsectCapacity,
        /// <summary>How fast stress fades, as a fraction.</summary>
        Calm,
        /// <summary>The comfort bonus of cover, as a fraction.</summary>
        Shelter,
        /// <summary>How long the fun from a ride or a show lasts, as a fraction.</summary>
        RideFun,
        /// <summary>Appeal from playground pieces and frogs riding them, as a fraction.</summary>
        PlayAppeal,
        /// <summary>Power used by powered rides, as a fraction (negative is cheaper).</summary>
        RidePower,
        /// <summary>How fast frogs want to play, as a fraction.</summary>
        Boredom,
        /// <summary>Money paid by the audience at the end of each song or match.</summary>
        GigTips,
        /// <summary>Shy frogs are not bothered by noisy rides (1 = on).</summary>
        QuietRides,
        /// <summary>Power for heaters, misters and controllers, as a fraction (negative is cheaper).</summary>
        Power,
        /// <summary>Upkeep, as a fraction (negative is cheaper).</summary>
        Upkeep,
        /// <summary>What a clean costs, as a fraction (negative is cheaper).</summary>
        Cleaning,
        /// <summary>How fast the tank gets dirty, as a fraction (negative is slower).</summary>
        DirtRate,
        /// <summary>What a feeder refill costs, as a fraction (negative is cheaper).</summary>
        Refill,
        /// <summary>Reputation lost to escapes, as a fraction (negative is less).</summary>
        EscapeReputation,
        /// <summary>Money each escaped frog brings back with it.</summary>
        EscapeGift,
        /// <summary>Money for each new mutation and hybrid.</summary>
        DiscoveryCash,
        /// <summary>How fast stress builds, as a fraction.</summary>
        StressRate,
        Count,
    }

    /// <summary>One node of the build tree.</summary>
    public sealed class BuildNode
    {
        /// <summary>Its number (school × 10 + place). Saved as a bit, so never renumber.</summary>
        public int Index;
        public BuildSchool School;
        public string Name;
        public string Description;
        /// <summary>The node that must be taken first, or -1 for a school's starting node and its keystone.</summary>
        public int Parent = -1;
        /// <summary>A keystone changes a rule of the game and needs <see cref="TankBuild.KeystoneNeeds"/> other nodes of its school first.</summary>
        public bool Keystone;
        public BuildStat Stat = BuildStat.Count, Stat2 = BuildStat.Count;
        public float Value, Value2;
    }

    /// <summary>A school's name and the words used for build badges.</summary>
    public sealed class BuildSchoolInfo
    {
        public BuildSchool Id;
        public string Name;
        public string PlaysLike;
        /// <summary>The badge word when this is the tank's main school ("Wild").</summary>
        public string Adjective;
        /// <summary>The badge word when this is the second school ("Funhouse").</summary>
        public string Noun;
        /// <summary>What this school does in an awakened tank (see <see cref="TankBuild.Awakened"/>), and its name.</summary>
        public string AwakeName, AwakeText;
    }

    /// <summary>
    /// The tank build tree (Phase 6, part 1), like an action RPG's talent tree. The tank earns
    /// Mastery from things the game already tracks (visitors, discoveries, registered species,
    /// finished orders, playground fun and healthy-tank streaks); every Mastery level gives one
    /// point. Points go into six schools of ten nodes: mostly small bonuses, plus one keystone per
    /// school that changes a rule of the game. The build belongs to the tank (it is saved with it
    /// from version 16) and travels in shared map files and as a short build code.
    ///
    /// In the sandbox (money mode off) every point is available, so builders can try any build.
    /// Taking nodes back costs a little money in money mode (<see cref="RespecCostPerNode"/>).
    /// </summary>
    public sealed class TankBuild
    {
        public const int NodesPerSchool = 10;
        public const int SchoolCount = 6;
        public const int NodeCount = NodesPerSchool * SchoolCount;
        /// <summary>A keystone needs this many other nodes of its school first.</summary>
        public const int KeystoneNeeds = 5;
        /// <summary>A school with this many nodes has its extra effect in an awakened tank (Alternative reality).</summary>
        public const int AwakenedNeeds = 3;
        /// <summary>The highest Mastery level.</summary>
        public const int MaxLevel = NodeCount;
        /// <summary>Money to take back one node in money mode.</summary>
        public const float RespecCostPerNode = 20f;

        // Mastery for each thing the tank does (money mode only).
        public const int XpPerVisitor = 1;
        public const int XpPerDiscovery = 25;
        public const int XpPerRegistered = 60;
        public const int XpPerOrder = 30;
        public const int XpPerRide = 2;
        public const int XpPerShow = 5;
        /// <summary>Mastery for each minute the tank health stays at <see cref="HealthyScore"/> or more, plus one more for every 10 minutes in a row (up to 4 more).</summary>
        public const int XpPerHealthyMinute = 4;
        public const int HealthyScore = 70;

        /// <summary>Mastery earned so far. Saved from version 16.</summary>
        public long Xp;
        /// <summary>Nodes taken, one bit each (bit = node index). Saved from version 16.</summary>
        public ulong Nodes;
        /// <summary>Minutes in a row the tank has been healthy. Saved from version 16.</summary>
        public int HealthyMinutes;

        /// <summary>The frog that is the star of the show (Star frog keystone), or 0. Worked out every few seconds; not saved.</summary>
        public int StarId;

        private readonly float[] _stats = new float[(int)BuildStat.Count];
        private ulong _statsFor = ulong.MaxValue;

        // ------------------------------------------------------------------ the tree

        public static readonly BuildSchoolInfo[] Schools =
        {
            new BuildSchoolInfo { Id = BuildSchool.Showroom, Name = "Showroom", PlaysLike = "Visitors and looks", Adjective = "Showy", Noun = "Showroom",
                AwakeName = "Pilgrims", AwakeText = "People travel to see frog-made pieces you keep, and fashion shows pay half as much again." },
            new BuildSchoolInfo { Id = BuildSchool.BreedersLab, Name = "Breeder's Lab", PlaysLike = "Genetics", Adjective = "Mutant", Noun = "Lab",
                AwakeName = "Bright families", AwakeText = "Leaps come half as often again, and a Line you breed in the far future takes hold more often." },
            new BuildSchoolInfo { Id = BuildSchool.WildHabitat, Name = "Wild Habitat", PlaysLike = "A living ecosystem", Adjective = "Wild", Noun = "Jungle",
                AwakeName = "Land art", AwakeText = "The frogs love working with pebbles and leaves, and leave up to 14 pieces standing instead of 8." },
            new BuildSchoolInfo { Id = BuildSchool.Funhouse, Name = "Funhouse", PlaysLike = "Playground, band and rec room", Adjective = "Funky", Noun = "Funhouse",
                AwakeName = "Festival", AwakeText = "The frogs make things much more often, need half the rest between fashion shows, and party after each one." },
            new BuildSchoolInfo { Id = BuildSchool.Clockwork, Name = "Clockwork", PlaysLike = "Automation", Adjective = "Clockwork", Noun = "Machine",
                AwakeName = "Workshop", AwakeText = "Whatever you order from the frogs costs half as much and is made twice as fast, and they invent things sooner." },
            new BuildSchoolInfo { Id = BuildSchool.Chaos, Name = "Chaos", PlaysLike = "Escapes and surprises", Adjective = "Chaotic", Noun = "Madhouse",
                AwakeName = "Wild ideas", AwakeText = "Leaps strike two frogs at once, what each colony likes changes three times as fast, and factions split, meet and fall out more." },
        };

        // Keystones, by node number.
        public const int StarFrog = 9, WildGenes = 19, SelfFeeding = 29, PartyTank = 39, LightsOut = 49, OpenLid = 59;

        public static readonly BuildNode[] All = MakeTree();

        private static BuildNode[] MakeTree()
        {
            var n = new BuildNode[NodeCount];
            void Add(int index, string name, int parent, BuildStat stat, float value, string description, BuildStat stat2 = BuildStat.Count, float value2 = 0f)
            {
                n[index] = new BuildNode
                {
                    Index = index, School = (BuildSchool)(index / NodesPerSchool), Name = name, Parent = parent,
                    Stat = stat, Value = value, Stat2 = stat2, Value2 = value2, Description = description,
                };
            }
            void Key(int index, string name, string description)
            {
                n[index] = new BuildNode
                {
                    Index = index, School = (BuildSchool)(index / NodesPerSchool), Name = name, Keystone = true, Description = description,
                };
            }

            // Showroom: visitors and looks.
            Add(0, "Spotlights", -1, BuildStat.DecorAppeal, 0.10f, "Decorations draw 10% more appeal.");
            Add(1, "Velvet rope", 0, BuildStat.Ticket, 0.10f, "Visitors pay 10% more.");
            Add(2, "Colour theory", 0, BuildStat.DecorAppeal, 0.15f, "Decorations draw 15% more appeal.");
            Add(3, "Gift shop", 1, BuildStat.Ticket, 0.15f, "Visitors pay 15% more.");
            Add(4, "Word of mouth", 0, BuildStat.Reputation, 0.25f, "Your reputation grows 25% faster.");
            Add(5, "Press release", 4, BuildStat.Visitors, 0.10f, "10% more visitors.");
            Add(6, "Gallery lighting", 2, BuildStat.DecorAppeal, 0.20f, "Decorations draw 20% more appeal.");
            Add(7, "VIP buyers", 3, BuildStat.ContractReward, 0.20f, "Buyers' orders pay 20% more.");
            Add(8, "Billboard", 5, BuildStat.Visitors, 0.15f, "15% more visitors.");
            Key(StarFrog, "Star frog", "Your most valuable grown frog becomes the star: 40% more visitors while it is in the tank. "
                + "But all that attention stresses it, so keep it comfortable.");

            // Breeder's Lab: genetics.
            Add(10, "Lab notebook", -1, BuildStat.MutationChance, 0.25f, "New mutations are 25% more likely.");
            Add(11, "Pedigree papers", 10, BuildStat.RareValue, 0.10f, "Hybrids, mutants and new species sell for 10% more.");
            Add(12, "Big clutches", 10, BuildStat.Clutch, 0.15f, "15% more eggs in each clutch.");
            Add(13, "Cross-breeding", 12, BuildStat.HybridFertility, 0.20f, "Hybrids are 20% more fertile.");
            Add(14, "Collector's eye", 11, BuildStat.RareValue, 0.15f, "Hybrids, mutants and new species sell for 15% more.");
            Add(15, "Grant money", 11, BuildStat.DiscoveryResearch, 1f, "One more research point for each new mutation, hybrid and species.");
            Add(16, "Gene splicer", 10, BuildStat.MutationChance, 0.40f, "New mutations are 40% more likely.");
            Add(17, "Bigger clutches", 13, BuildStat.Clutch, 0.20f, "20% more eggs in each clutch.");
            Add(18, "Hybrid vigour", 13, BuildStat.HybridFertility, 0.30f, "Hybrids are 30% more fertile.");
            Key(WildGenes, "Wild genes", "New mutations are three times as common. But one in three of those mutants "
                + "comes out frail and lives 30% shorter.");

            // Wild Habitat: a living ecosystem.
            Add(20, "Leaf litter", -1, BuildStat.InsectBreeding, 0.25f, "Crickets breed 25% faster.");
            Add(21, "Slow living", 20, BuildStat.Appetite, -0.10f, "Frogs get hungry and thirsty 10% slower.");
            Add(22, "Dense cover", 20, BuildStat.Shelter, 0.50f, "Cover (hides, plants, logs) comforts frogs 50% more.");
            Add(23, "Cricket colony", 20, BuildStat.InsectCapacity, 0.25f, "The tank holds 25% more crickets.");
            Add(24, "Deep calm", 22, BuildStat.Calm, 0.20f, "Stress fades 20% faster.");
            Add(25, "Rich soil", 23, BuildStat.InsectBreeding, 0.35f, "Crickets breed 35% faster.");
            Add(26, "Natural rhythm", 21, BuildStat.Appetite, -0.15f, "Frogs get hungry and thirsty 15% slower.");
            Add(27, "Hiding places", 24, BuildStat.Shelter, 0.50f, "Cover comforts frogs 50% more.");
            Add(28, "Thriving colony", 25, BuildStat.InsectCapacity, 0.35f, "The tank holds 35% more crickets.");
            Key(SelfFeeding, "Self-feeding", "Crickets hatch around leafy plants, ferns and moss pads by themselves, so a "
                + "well-planted tank needs no feeders. But refilling a feeder costs twice as much.");

            // Funhouse: playground, band and rec room.
            Add(30, "Wheee!", -1, BuildStat.RideFun, 0.20f, "The fun from rides and shows lasts 20% longer.");
            Add(31, "Fan club", 30, BuildStat.PlayAppeal, 0.20f, "Playground pieces and riders draw 20% more appeal.");
            Add(32, "Restless legs", 30, BuildStat.Boredom, 0.20f, "Frogs want to play 20% sooner.");
            Add(33, "Efficient motors", 30, BuildStat.RidePower, -0.30f, "Powered rides use 30% less power.");
            Add(34, "Encore", 31, BuildStat.GigTips, 3f, "The audience tips $3 after every song and match.");
            Add(35, "Crowd pleaser", 34, BuildStat.PlayAppeal, 0.30f, "Playground pieces and riders draw 30% more appeal.");
            Add(36, "Thrill rides", 32, BuildStat.RideFun, 0.30f, "The fun from rides and shows lasts 30% longer.");
            Add(37, "Tip jar", 34, BuildStat.GigTips, 5f, "The audience tips $5 more after every song and match.");
            Add(38, "Quiet motors", 33, BuildStat.QuietRides, 1f, "Shy frogs are no longer bothered by noisy rides.");
            Key(PartyTank, "Party tank", "While a band plays or a match is on, visitors pay double. But frogs get bored "
                + "50% faster: they want to party.");

            // Clockwork: automation.
            Add(40, "LED lamps", -1, BuildStat.Power, -0.15f, "Heaters, misters and controllers use 15% less power.");
            Add(41, "Self-cleaning glass", 40, BuildStat.DirtRate, -0.15f, "The tank gets dirty 15% slower.");
            Add(42, "Bulk crickets", 40, BuildStat.Refill, -0.20f, "Feeder refills cost 20% less.");
            Add(43, "Service contract", 41, BuildStat.Cleaning, -0.30f, "Cleaning costs 30% less.");
            Add(44, "Solar panel", 40, BuildStat.Power, -0.20f, "Heaters, misters and controllers use 20% less power.");
            Add(45, "Lean running", 44, BuildStat.Upkeep, -0.15f, "Upkeep costs 15% less.");
            Add(46, "Filter pump", 41, BuildStat.DirtRate, -0.20f, "The tank gets dirty 20% slower.");
            Add(47, "Wholesale", 42, BuildStat.Refill, -0.30f, "Feeder refills cost 30% less.");
            Add(48, "Leaner running", 45, BuildStat.Upkeep, -0.20f, "Upkeep costs 20% less.");
            Key(LightsOut, "Lights out", "Every heater, mister and feeder runs on Smart, as if a smart controller were "
                + "watching, and cleaning is automatic and free. But a tank run by machines feels less alive: appeal is capped at 60.");

            // Chaos: escapes and surprises.
            Add(50, "Thick skin", -1, BuildStat.EscapeReputation, -0.30f, "Escapes cost 30% less reputation.");
            Add(51, "Homing instinct", 50, BuildStat.EscapeGift, 15f, "Escaped frogs bring back $15 of junk they found when they come home.");
            Add(52, "Lucky finds", 50, BuildStat.DiscoveryCash, 40f, "Every new mutation and hybrid pays $40.");
            Add(53, "Rowdy crowd", 50, BuildStat.Visitors, 0.15f, "15% more visitors, but frogs get stressed 10% faster.", BuildStat.StressRate, 0.10f);
            Add(54, "Souvenirs", 51, BuildStat.EscapeGift, 25f, "Escaped frogs bring back $25 more.");
            Add(55, "Mutation storm", 52, BuildStat.MutationChance, 0.30f, "New mutations are 30% more likely.");
            Add(56, "Gossip", 51, BuildStat.EscapeReputation, -0.40f, "Escapes cost 40% less reputation.");
            Add(57, "Jackpot", 55, BuildStat.DiscoveryCash, 60f, "Every new mutation and hybrid pays $60 more.");
            Add(58, "Mosh pit", 53, BuildStat.Visitors, 0.20f, "20% more visitors, but frogs get stressed 15% faster.", BuildStat.StressRate, 0.15f);
            Key(OpenLid, "Open lid", "Escapes cost no reputation, and escaped frogs come home by themselves after two "
                + "minutes with a gift (at least $20). But frogs try to climb out sooner, at 80% stress.");
            return n;
        }

        public static BuildNode Node(int index) => All[index];
        public static BuildSchoolInfo SchoolOf(BuildSchool s) => Schools[(int)s];

        // ------------------------------------------------------------------ points

        /// <summary>Mastery needed to go from level <paramref name="level"/> - 1 to <paramref name="level"/>: 100, then 50 more each level.</summary>
        public static long XpForLevel(int level) => level <= 0 ? 0 : 100 + 50L * (level - 1);

        /// <summary>Total Mastery needed to reach a level.</summary>
        public static long XpToReach(int level)
        {
            if (level <= 0) return 0;
            return 100L * level + 25L * level * (level - 1);
        }

        /// <summary>The Mastery level this much Mastery gives.</summary>
        public static int LevelFor(long xp)
        {
            int level = 0;
            while (level < MaxLevel && xp >= XpToReach(level + 1)) level++;
            return level;
        }

        public int Level => LevelFor(Xp);

        /// <summary>Points this tank has: its Mastery level, or every point in the sandbox.</summary>
        public int PointsFor(World world) => world.Economy.Enabled ? Level : NodeCount;

        /// <summary>Points spent (nodes taken).</summary>
        public int Spent => Bits(Nodes);

        /// <summary>Points still to spend (never negative).</summary>
        public int FreePoints(World world) => Math.Max(0, PointsFor(world) - Spent);

        public bool Has(int index) => index >= 0 && index < NodeCount && (Nodes & (1UL << index)) != 0;

        /// <summary>Nodes taken in a school.</summary>
        public int InSchool(BuildSchool s) => CountInSchool(Nodes, s);

        /// <summary>
        /// Whether a school's Alternative reality effect is on: the tank is awake and has enough of its
        /// nodes. The build decides what kind of civilisation grows (see <see cref="BuildSchoolInfo.AwakeText"/>).
        /// </summary>
        public bool Awakened(World world, BuildSchool s) => world.Awakening.On && InSchool(s) >= AwakenedNeeds;

        private static int CountInSchool(ulong nodes, BuildSchool s)
        {
            ulong mask = ((1UL << NodesPerSchool) - 1) << ((int)s * NodesPerSchool);
            return Bits(nodes & mask);
        }

        /// <summary>Adds Mastery (money mode only). Returns how many levels it gained.</summary>
        public int AddXp(World world, long amount)
        {
            if (!world.Economy.Enabled || amount <= 0) return 0;
            int before = Level;
            Xp += amount;
            int gained = Level - before;
            if (gained > 0)
                world.Announce(gained == 1 ? "Mastery level " + Level + "! A build point to spend (Mastery menu)."
                                           : "Mastery level " + Level + "! " + gained + " build points to spend (Mastery menu).");
            return gained;
        }

        // ------------------------------------------------------------------ taking and giving back nodes

        /// <summary>Whether a node's requirements are met by a set of nodes (ignoring points).</summary>
        public static bool RequirementsMet(ulong nodes, int index)
        {
            var node = All[index];
            if (node.Keystone)
            {
                int others = CountInSchool(nodes & ~(1UL << index), node.School);
                return others >= KeystoneNeeds;
            }
            return node.Parent < 0 || (nodes & (1UL << node.Parent)) != 0;
        }

        /// <summary>Whether every node in a set has its requirements met (a build that could really be made).</summary>
        public static bool IsValid(ulong nodes)
        {
            if (NodeCount < 64 && (nodes >> NodeCount) != 0) return false;
            for (int i = 0; i < NodeCount; i++)
                if ((nodes & (1UL << i)) != 0 && !RequirementsMet(nodes, i)) return false;
            return true;
        }

        /// <summary>Whether a node can be taken now, and if not, why.</summary>
        public bool CanTake(World world, int index, out string why)
        {
            why = "";
            if (index < 0 || index >= NodeCount) { why = "There is no such node."; return false; }
            var node = All[index];
            if (Has(index)) { why = node.Name + " is already taken."; return false; }
            if (FreePoints(world) <= 0)
            {
                why = "No build points left. Earn Mastery (visitors, discoveries, orders, rides, a healthy tank) for more.";
                return false;
            }
            if (node.Keystone && world.Story != null && !world.Story.KeystonesOpen)
            {
                why = "Keystones open in chapter 4 of the story.";
                return false;
            }
            if (!RequirementsMet(Nodes, index))
            {
                why = node.Keystone
                    ? node.Name + " needs " + KeystoneNeeds + " other " + SchoolOf(node.School).Name + " nodes first."
                    : node.Name + " needs " + All[node.Parent].Name + " first.";
                return false;
            }
            return true;
        }

        /// <summary>Takes a node, spending a point. Returns false and why if it cannot.</summary>
        public bool Take(World world, int index, out string why)
        {
            if (!CanTake(world, index, out why)) return false;
            Nodes |= 1UL << index;
            return true;
        }

        /// <summary>What taking back these nodes costs (nothing in the sandbox).</summary>
        public static float RespecCost(World world, int nodes) => world.Economy.Enabled ? RespecCostPerNode * nodes : 0f;

        /// <summary>
        /// Whether a node can be given back: nothing taken may depend on it (a child node, or a keystone
        /// that would be left short).
        /// </summary>
        public bool CanRefund(int index, out string why)
        {
            why = "";
            if (!Has(index)) { why = "That node is not taken."; return false; }
            ulong without = Nodes & ~(1UL << index);
            for (int i = 0; i < NodeCount; i++)
            {
                if ((without & (1UL << i)) == 0 || RequirementsMet(without, i)) continue;
                why = All[i].Name + " depends on " + All[index].Name + ". Give that back first.";
                return false;
            }
            return true;
        }

        /// <summary>Gives back one node for its point, paying <see cref="RespecCostPerNode"/> in money mode.</summary>
        public bool Refund(World world, int index, out string why)
        {
            if (!CanRefund(index, out why)) return false;
            if (!world.Economy.Spend(RespecCost(world, 1), "taking back " + All[index].Name, out why)) return false;
            Nodes &= ~(1UL << index);
            AfterChange(world);
            return true;
        }

        /// <summary>Gives back every node, paying for each in money mode.</summary>
        public bool Reset(World world, out string why)
        {
            why = "";
            if (Nodes == 0) { why = "Nothing is taken yet."; return false; }
            if (!world.Economy.Spend(RespecCost(world, Spent), "a new build", out why)) return false;
            Nodes = 0;
            AfterChange(world);
            return true;
        }

        /// <summary>
        /// Swaps the build for another (from a build code). Nodes given back are paid for as in
        /// <see cref="Refund"/>; there must be points for every node. Returns false and why if not.
        /// </summary>
        public bool Apply(World world, ulong nodes, out string why)
        {
            why = "";
            if (!IsValid(nodes)) { why = "That build is not possible (a node is missing what it needs)."; return false; }
            if (nodes == Nodes) { why = "This tank already has that build."; return false; }
            int need = Bits(nodes);
            if (need > PointsFor(world)) { why = "That build needs " + need + " points; this tank has " + PointsFor(world) + "."; return false; }
            int givenBack = Bits(Nodes & ~nodes);
            if (!world.Economy.Spend(RespecCost(world, givenBack), "a new build", out why)) return false;
            Nodes = nodes;
            AfterChange(world);
            return true;
        }

        /// <summary>Tidies up after nodes are given back: devices left on a tier the tank has not unlocked go back to one it has.</summary>
        private void AfterChange(World world)
        {
            if (Has(LightsOut)) return;
            var eco = world.Economy;
            foreach (var d in world.Devices.All)
            {
                if (eco.ModeUnlocked(d.Mode)) continue;
                d.Mode = eco.ModeUnlocked(DeviceMode.Sensor) && DeviceStore.HasMode(d.Kind, DeviceMode.Sensor) ? DeviceMode.Sensor : DeviceMode.Basic;
            }
            if (!eco.ModeUnlocked(world.Cleaning)) world.Cleaning = eco.ModeUnlocked(DeviceMode.Sensor) ? DeviceMode.Sensor : DeviceMode.Basic;
        }

        // ------------------------------------------------------------------ effects

        /// <summary>The total of a stat over every node taken (0 if none).</summary>
        public float Stat(BuildStat stat)
        {
            if (_statsFor != Nodes)
            {
                Array.Clear(_stats, 0, _stats.Length);
                for (int i = 0; i < NodeCount; i++)
                {
                    if ((Nodes & (1UL << i)) == 0) continue;
                    var n = All[i];
                    if (n.Stat != BuildStat.Count) _stats[(int)n.Stat] += n.Value;
                    if (n.Stat2 != BuildStat.Count) _stats[(int)n.Stat2] += n.Value2;
                }
                _statsFor = Nodes;
            }
            return _stats[(int)stat];
        }

        /// <summary>1 plus a stat: the multiplier for a fraction stat (never below 0).</summary>
        public float Times(BuildStat stat) => Math.Max(0f, 1f + Stat(stat));

        /// <summary>The stress at which a frog tries to climb out (1, or 0.8 with the Open lid keystone).</summary>
        public float EscapeAt => Has(OpenLid) ? 0.8f : 1f;

        /// <summary>Seconds an escaped frog stays out before coming home by itself (Open lid keystone).</summary>
        public const float OpenLidReturnSeconds = 120f;
        public const float OpenLidMinGift = 20f;

        /// <summary>Appeal is capped at this with the Lights out keystone.</summary>
        public const float LightsOutAppealCap = 60f;
        /// <summary>Extra visitors while the star frog is in the tank (Star frog keystone).</summary>
        public const float StarVisitors = 0.4f;
        /// <summary>Stress the star frog gets from attention, per second.</summary>
        public const float StarStressPerSecond = 1f / 200f;
        /// <summary>How much more common new mutations are with the Wild genes keystone, and the share that come out frail.</summary>
        public const float WildGenesTimes = 3f, WildGenesFrail = 1f / 3f, FrailLifespan = 0.7f;
        /// <summary>Visitors pay this many times more during a show (Party tank keystone); boredom grows this many times faster.</summary>
        public const float PartyTicket = 2f, PartyBoredom = 1.5f;

        // ------------------------------------------------------------------ badge and build code

        /// <summary>
        /// The build's badge, named from its top two schools (most nodes; ties go to the earlier
        /// school): "Wild Funhouse". One school only: "Pure Funhouse". Nothing yet: "Fresh tank".
        /// </summary>
        public static string BadgeFor(ulong nodes)
        {
            int first = -1, second = -1;
            int firstN = 0, secondN = 0;
            for (int s = 0; s < SchoolCount; s++)
            {
                int c = CountInSchool(nodes, (BuildSchool)s);
                if (c > firstN) { second = first; secondN = firstN; first = s; firstN = c; }
                else if (c > secondN) { second = s; secondN = c; }
            }
            if (first < 0) return "Fresh tank";
            if (second < 0) return "Pure " + Schools[first].Noun;
            return Schools[first].Adjective + " " + Schools[second].Noun;
        }

        public string Badge => BadgeFor(Nodes);

        public const string CodePrefix = "FTB1";
        private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; // Crockford base 32: no I, L, O or U

        /// <summary>A short build code to share, like FTB1-0000-0000-01VZ-7: twelve letters for the 60 nodes and a check letter.</summary>
        public static string CodeFor(ulong nodes)
        {
            var sb = new StringBuilder(CodePrefix);
            for (int k = 0; k < 12; k++)
            {
                if (k % 4 == 0) sb.Append('-');
                int shift = 55 - 5 * k;
                sb.Append(Alphabet[(int)((nodes >> shift) & 31UL)]);
            }
            sb.Append('-').Append(Alphabet[Check(nodes)]);
            return sb.ToString();
        }

        public string Code => CodeFor(Nodes);

        private static int Check(ulong nodes)
        {
            uint h = 2166136261u;
            for (int k = 0; k < 8; k++) { h ^= (byte)(nodes >> (8 * k)); h *= 16777619u; }
            return (int)(h % 32u);
        }

        /// <summary>True if the text starts like a build code.</summary>
        public static bool LooksLikeCode(string text)
        {
            text = (text ?? "").TrimStart();
            return text.Length > CodePrefix.Length && text.StartsWith(CodePrefix, StringComparison.OrdinalIgnoreCase)
                   && (text[CodePrefix.Length] == '-' || char.IsWhiteSpace(text[CodePrefix.Length]));
        }

        /// <summary>Reads a build code (dashes, spaces and letter case do not matter). False and why if it is damaged or impossible.</summary>
        public static bool TryParseCode(string text, out ulong nodes, out string why)
        {
            nodes = 0;
            why = "";
            text = (text ?? "").Trim();
            if (!LooksLikeCode(text)) { why = "A build code starts with " + CodePrefix + "-."; return false; }
            var chars = new List<int>();
            foreach (char raw in text.Substring(CodePrefix.Length))
            {
                char ch = char.ToUpperInvariant(raw);
                if (ch == '-' || char.IsWhiteSpace(ch)) continue;
                if (ch == 'O') ch = '0';
                if (ch == 'I' || ch == 'L') ch = '1';
                int v = Alphabet.IndexOf(ch);
                if (v < 0) { why = "The build code has a letter that does not belong (" + raw + ")."; return false; }
                chars.Add(v);
            }
            if (chars.Count != 13) { why = "The build code should have 13 letters after " + CodePrefix + "-."; return false; }
            for (int k = 0; k < 12; k++) nodes |= (ulong)chars[k] << (55 - 5 * k);
            if (Check(nodes) != chars[12]) { nodes = 0; why = "The build code is mistyped (its check letter does not match)."; return false; }
            if (!IsValid(nodes)) { nodes = 0; why = "That build is not possible in this game."; return false; }
            return true;
        }

        /// <summary>A one-line summary: "Wild Funhouse, 12 nodes: Wild Habitat 7, Funhouse 5".</summary>
        public static string Summary(ulong nodes)
        {
            var sb = new StringBuilder(BadgeFor(nodes));
            int total = Bits(nodes);
            sb.Append(", ").Append(total).Append(total == 1 ? " node" : " nodes");
            string sep = ": ";
            for (int s = 0; s < SchoolCount; s++)
            {
                int c = CountInSchool(nodes, (BuildSchool)s);
                if (c == 0) continue;
                sb.Append(sep).Append(Schools[s].Name).Append(' ').Append(c);
                sep = ", ";
            }
            return sb.ToString();
        }

        public static int Bits(ulong v)
        {
            int n = 0;
            for (; v != 0; v &= v - 1) n++;
            return n;
        }
    }
}
