using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What a story goal asks for. Never renumber: kept stable for saves and tests.</summary>
    public enum StoryGoalKind : byte
    {
        /// <summary>Do one of the tutorial steps (<see cref="StoryGoal.Step"/> is its id).</summary>
        Step = 0,
        /// <summary>Keep tank health at Amount or more for Minutes in a row.</summary>
        HealthFor = 1,
        /// <summary>Welcome this many visitors since the beat started.</summary>
        Visitors = 2,
        /// <summary>Finish a buyer's order since the beat started.</summary>
        Contract = 3,
        /// <summary>Research this many things since the beat started.</summary>
        Research = 4,
        /// <summary>Welcome more visitors since the beat started than the rival shop.</summary>
        BeatRival = 5,
        /// <summary>Reach this reputation.</summary>
        Reputation = 6,
        /// <summary>Have this many froglets or grown frogs with teeth.</summary>
        Toothed = 7,
        /// <summary>Find this many different mutations in all.</summary>
        Mutations = 8,
        /// <summary>Find this many different hybrids in all.</summary>
        Hybrids = 9,
        /// <summary>Register this many new species in all.</summary>
        Registered = 10,
    }

    /// <summary>One thing a story beat asks for.</summary>
    public sealed class StoryGoal
    {
        public StoryGoalKind Kind;
        public float Amount = 1f;
        public float Minutes;
        public string Step = "";

        public string Describe()
        {
            int n = (int)Math.Round(Amount);
            switch (Kind)
            {
                case StoryGoalKind.Step:
                    int k = Tutorial.IndexOf(Step);
                    return k >= 0 ? Tutorial.Steps[k].Title : Step;
                case StoryGoalKind.HealthFor: return "Keep tank health at " + n + " or more for " + Minutes.ToString("0") + (Minutes == 1f ? " minute" : " minutes");
                case StoryGoalKind.Visitors: return "Welcome " + n + " visitors";
                case StoryGoalKind.Contract: return "Finish a buyer's order";
                case StoryGoalKind.Research: return n == 1 ? "Research something" : "Research " + n + " things";
                case StoryGoalKind.BeatRival: return "Get more visitors than Sheen Pets";
                case StoryGoalKind.Reputation: return "Reach reputation " + n;
                case StoryGoalKind.Toothed: return "Raise " + n + " frogs with teeth";
                case StoryGoalKind.Mutations: return "Find " + n + " different mutations";
                case StoryGoalKind.Hybrids: return n == 1 ? "Breed a hybrid" : "Breed " + n + " different hybrids";
                case StoryGoalKind.Registered: return n == 1 ? "Register a new species" : "Register " + n + " new species";
                default: return Kind.ToString();
            }
        }
    }

    /// <summary>A two-option story choice. The answer is kept for good in <see cref="StoryState.Marks"/>.</summary>
    public sealed class StoryChoice
    {
        public int Mark;
        public string[] Options = new string[2];
        public string[] Hints = new string[2];
    }

    /// <summary>
    /// One step of the story: someone says something, and then the player does the goals, makes a
    /// choice, or (for a card) just reads on. Words may hold {pip}, {mate} and {key:Action} tokens.
    /// </summary>
    public sealed class StoryBeat
    {
        public string Id = "";
        public string Speaker = Story.Mo;
        public string Text = "";
        /// <summary>A big card in the middle of the screen (chapter starts and ends) that the player reads and closes.</summary>
        public bool Card;
        public StoryGoal[] Goals = new StoryGoal[0];
        public StoryChoice Choice;
        public string Hint = "";
        /// <summary>Said when the beat is done (on the news line).</summary>
        public string Praise = "";
    }

    public sealed class StoryChapter
    {
        public int Number;
        public string Title = "";
        public StoryBeat[] Beats = new StoryBeat[0];
    }

    /// <summary>Where the player is in the story. Saved from version 19.</summary>
    public sealed class StoryState
    {
        public const int MarkCount = 8;

        public byte Chapter = 1, Beat;
        /// <summary>The written chapters are done; the tank goes on as a normal game.</summary>
        public bool Ended;
        /// <summary>The two frogs the story starts with.</summary>
        public int PipId, MateId;
        /// <summary>Counters when the beat started, so goals count from then.</summary>
        public long BaseVisitors;
        public double BaseContracts;
        public int BaseResearch;
        /// <summary>Seconds the health goal has held in a row.</summary>
        public float Held;
        /// <summary>Sheen Pets' visitors during the rival beat.</summary>
        public float Rival;
        /// <summary>Story choices, 0 = not made yet, else option + 1. See <see cref="Story.MarkRival"/> and <see cref="Story.MarkLineage"/>.</summary>
        public readonly byte[] Marks = new byte[MarkCount];

        // Not saved: what the player did on screen during this beat, and the tutorial counts when it started.
        public TutorialEvent Events;
        internal bool Counted;
        internal TutorialCounts Counts;

        public StoryChapter ChapterInfo => Story.ChapterOf(Chapter);
        public StoryBeat Current => Ended ? null : Story.BeatOf(Chapter, Beat);
        public bool Active => !Ended;
        /// <summary>The Mastery tree opens at the end of chapter 2.</summary>
        public bool MasteryOpen => Ended || Chapter > 2;

        public void Note(TutorialEvent e) => Events |= e;
    }

    /// <summary>
    /// Story mode (Phase 6, part 4): "You inherit a failing frog shop." Chapters are chains of
    /// beats built on the systems that already exist. Chapters 1 to 3 are written; 4 and 5 come later.
    /// </summary>
    public static class Story
    {
        public const string Mo = "Mo", Brett = "Brett Sheen", Vell = "Ms. Vell", Narrator = "";
        public const int MarkRival = 0, MarkLineage = 1;
        public const float RivalStart = 20f, RivalStartFriend = 12f, RivalPerMinute = 0.5f;
        public const int ToothedClutch = 6;
        public const float PartnerMoney = 150f, VellMoney = 400f;
        public const int MasteryPoints = 3;

        private static StoryGoal Step(string id) => new StoryGoal { Kind = StoryGoalKind.Step, Step = id };
        private static StoryGoal G(StoryGoalKind kind, float amount = 1f, float minutes = 0f) => new StoryGoal { Kind = kind, Amount = amount, Minutes = minutes };

        public static readonly StoryChapter[] Chapters =
        {
            new StoryChapter
            {
                Number = 1, Title = "The Jar",
                Beats = new[]
                {
                    new StoryBeat
                    {
                        Id = "intro", Card = true, Speaker = Narrator,
                        Text = "Uncle Ferris left you his frog shop. It is dusty, it is broke, and its only frogs are {pip} and {mate}, "
                            + "who have been living in a pickle jar on the counter.\n\nMo, who worked here for thirty years, hands you the keys. "
                            + "\"There's an old tank in the back. Let's get these two a proper home.\"",
                    },
                    new StoryBeat { Id = "look", Text = "First, have a good look at the place. Hold the right mouse button and drag to walk round the tank. Scroll to lean in.", Goals = new[] { Step("look") }, Praise = "Not bad for a tank older than you." },
                    new StoryBeat { Id = "frog", Text = "Now say hello. Click {pip}: the card shows how a frog is feeling and what it needs.", Goals = new[] { Step("frog") }, Praise = "{pip} likes you already. Probably." },
                    new StoryBeat { Id = "health", Text = "Ferris always started the day with the health screen. Press {key:HealthScreen} or click Health. It tells you what the frogs are missing.", Goals = new[] { Step("health") } },
                    new StoryBeat { Id = "pool", Text = "Frogs need water to drink and lay eggs. Pick Lower in the bar below and hold the left mouse button on the ground. Dig below the water line and it fills up.", Goals = new[] { Step("pool") }, Praise = "A pool! {mate} is already eyeing it." },
                    new StoryBeat { Id = "cover", Text = "They've been out in the open in that jar for weeks. Click Build and place a hide, a log or a plant so they have somewhere to feel safe.", Goals = new[] { Step("cover") } },
                    new StoryBeat { Id = "food", Text = "Dinner time. Pick + 10 Crickets and click the ground, or place a + Feeder that lets crickets out on its own.", Goals = new[] { Step("food") }, Praise = "Crunch." },
                    new StoryBeat { Id = "speed", Text = "Watching frogs is lovely, but we have a shop to open. Click 2x at the top or press {key:Speed2} to speed things up.", Goals = new[] { Step("speed") } },
                    new StoryBeat { Id = "save", Text = "Ferris lost a whole notebook once and never forgave himself. Save the tank: click Save or press {key:QuickSave}.", Goals = new[] { Step("save") } },
                    new StoryBeat
                    {
                        Id = "settle", Text = "Last thing: let them settle in. Keep the tank healthy for a couple of minutes and we can open the doors.",
                        Goals = new[] { G(StoryGoalKind.HealthFor, 60f, 2f) },
                        Hint = "The Health screen lists anything that pulls the score down.",
                    },
                    new StoryBeat
                    {
                        Id = "end1", Card = true,
                        Text = "Look at them. Out of the jar and into a real home. Ferris would be proud.\n\n"
                            + "Now, the bad news: the bank letters. If this shop doesn't make money soon, it closes. Time to open for business.",
                    },
                },
            },
            new StoryChapter
            {
                Number = 2, Title = "Open for Business",
                Beats = new[]
                {
                    new StoryBeat
                    {
                        Id = "open", Card = true, Speaker = Narrator,
                        Text = "The sign on the door flips to OPEN. From now on everything costs money, and visitors pay to see your frogs.\n\n"
                            + "Across the street, a shiny new shop is putting up its sign: SHEEN PETS. Frogs! Cheap! Now!",
                    },
                    new StoryBeat
                    {
                        Id = "visitors", Text = "People pay to look at a lively, pretty tank. Let's get some through the door. Your money and visitors are in the bar at the top.",
                        Goals = new[] { G(StoryGoalKind.Visitors, 10f) },
                        Hint = "More frogs, more species and more decorations bring more visitors.", Praise = "Customers! Real ones!",
                    },
                    new StoryBeat
                    {
                        Id = "order", Speaker = Brett,
                        Text = "Cute little shop. Shame about the location. And the frogs. And the everything. I'm Brett Sheen, by the way. Everyone's heard of me.\n\n"
                            + "(Mo, quietly: \"Ignore him. Buyers' orders pay well. Open Money to see who wants what.\")",
                        Goals = new[] { G(StoryGoalKind.Contract) },
                        Hint = "Click a frog that matches the order, then Deliver in the Money menu.", Praise = "Order filled. Brett looked annoyed.",
                    },
                    new StoryBeat
                    {
                        Id = "research", Text = "Every order earns a research point. Ferris kept a list of ideas he never got round to. Spend a point in the Money menu.",
                        Goals = new[] { G(StoryGoalKind.Research) },
                    },
                    new StoryBeat
                    {
                        Id = "partner", Speaker = Brett,
                        Text = "Look, I'll be honest. I like you. Partner up with Sheen Pets: you send your visitors over to me, I give you a little cut. Everybody wins. Mostly me.",
                        Choice = new StoryChoice
                        {
                            Mark = MarkRival,
                            Options = new[] { "Shake his hand", "The shop isn't going anywhere" },
                            Hints = new[] { "+$150 now, and Sheen Pets starts the race a bit behind.", "+5 reputation. Sheen Pets starts the race well ahead." },
                        },
                    },
                    new StoryBeat
                    {
                        Id = "rival", Text = "Right. Sheen Pets is counting its visitors, and so are we. Get more people through our door than through his, and get the town talking about us.",
                        Goals = new[] { G(StoryGoalKind.BeatRival), G(StoryGoalKind.Reputation, 15f) },
                        Hint = "Visitors love variety and decorations. Requests and shows bring extra.",
                    },
                    new StoryBeat
                    {
                        Id = "end2", Card = true,
                        Text = "We beat Sheen Pets! For a week, anyway. Brett's face was worth every cricket.\n\n"
                            + "You know, this tank is starting to have a character of its own. Ferris called it Mastery. "
                            + "You've earned " + MasteryPoints + " points: open Mastery at the top and choose what kind of tank this will be.",
                    },
                },
            },
            new StoryChapter
            {
                Number = 3, Title = "Strange Eggs",
                Beats = new[]
                {
                    new StoryBeat
                    {
                        Id = "eggs", Card = true, Speaker = Narrator,
                        Text = "One morning there's a fresh clutch of eggs in the pool. Mo leans in with a magnifying glass.\n\n"
                            + "\"Those tadpoles... have teeth. Frogs don't have teeth. Well. Most frogs don't.\"",
                    },
                    new StoryBeat
                    {
                        Id = "raise", Text = "Let's see what they grow into. Keep the pool clean and the tank healthy while they grow.",
                        Goals = new[] { G(StoryGoalKind.Toothed, 3f) },
                        Hint = "Tadpoles grow into froglets in the water. Speed up time to watch.", Praise = "Tiny frogs. Tiny teeth.",
                    },
                    new StoryBeat
                    {
                        Id = "vell", Speaker = Vell,
                        Text = "Good afternoon. I collect... unusual things. I heard you have frogs with teeth. I would pay very well for them. "
                            + "Very well indeed. Or you could keep them, and see what they become.",
                        Choice = new StoryChoice
                        {
                            Mark = MarkLineage,
                            Options = new[] { "Keep them: our founding lineage", "Sell them to Ms. Vell" },
                            Hints = new[] { "The toothed line stays, and becomes your shop's own lineage for good.", "+$400 for three toothed frogs. She'll remember you." },
                        },
                    },
                    new StoryBeat
                    {
                        Id = "lab", Text = "Ferris always said every frog carries surprises. The mutation boost is on for now, so they turn up much more often. Find a couple more, and breed two species together.",
                        Goals = new[] { G(StoryGoalKind.Mutations, 2f), G(StoryGoalKind.Hybrids, 1f) },
                        Hint = "A female only pairs with another species when no male of her own kind is nearby. Buy a second species in the Money menu.",
                    },
                    new StoryBeat
                    {
                        Id = "register", Text = "Here's a dream Ferris never reached: a new kind of frog that breeds true, with a name we give it. Open Species when one is ready.",
                        Goals = new[] { G(StoryGoalKind.Registered) },
                        Hint = "Breed frogs that share a trait with each other until their young all carry it. Species tells you when one can be registered.",
                    },
                    new StoryBeat
                    {
                        Id = "end3", Card = true,
                        Text = "A species of our own. People will come from three towns over for this.\n\n"
                            + "Oh, and look at this: a flyer for the regional Frog Fair. Judges, trophies, Brett Sheen in a shiny suit... "
                            + "That's a story for another day.\n\nTo be continued. Your tank keeps going as a normal game.",
                    },
                },
            },
        };

        public static StoryChapter ChapterOf(int number) => number >= 1 && number <= Chapters.Length ? Chapters[number - 1] : null;

        public static StoryBeat BeatOf(int chapter, int beat)
        {
            var c = ChapterOf(chapter);
            return c != null && beat >= 0 && beat < c.Beats.Length ? c.Beats[beat] : null;
        }

        /// <summary>A new story game: Uncle Ferris's old tank, and Pip and its mate.</summary>
        public static World Start(ulong seed)
        {
            var world = World.CreateTank(MapSettings.For(Biome.Classic, seed), 0, 30);
            var rng = world.Random.Get("Story");
            world.FindDryGround(rng, -world.HalfSizeX * 0.3f, world.HalfSizeX * 0.3f, -world.HalfSizeZ * 0.3f, world.HalfSizeZ * 0.3f, out float x, out float z);
            int pip = world.AddFrog(x, z, 0, Sex.Female);
            int pipId = world.Agents.Id[pip];
            world.FindDryGround(rng, -world.HalfSizeX * 0.3f, world.HalfSizeX * 0.3f, -world.HalfSizeZ * 0.3f, world.HalfSizeZ * 0.3f, out x, out z);
            int mate = world.AddFrog(x, z, 0, Sex.Male);
            world.Story = new StoryState { PipId = pipId, MateId = world.Agents.Id[mate] };
            StartBeat(world);
            return world;
        }

        /// <summary>Puts the frogs' names in: {pip} and {mate}.</summary>
        public static string Fill(World world, string text)
        {
            var s = world.Story;
            if (s == null || string.IsNullOrEmpty(text)) return text ?? "";
            return text.Replace("{pip}", SpeciesCatalog.FrogName(s.PipId)).Replace("{mate}", SpeciesCatalog.FrogName(s.MateId));
        }

        public static float Target(StoryGoal g) => g.Kind == StoryGoalKind.HealthFor ? g.Minutes : g.Kind == StoryGoalKind.BeatRival ? 1f : g.Amount;

        /// <summary>How far along a goal is, in the same units as <see cref="Target"/>.</summary>
        public static float Progress(World world, StoryGoal g)
        {
            var s = world.Story;
            if (s == null) return 0f;
            var eco = world.Economy;
            switch (g.Kind)
            {
                case StoryGoalKind.Step: return StepDone(world, g.Step) ? 1f : 0f;
                case StoryGoalKind.HealthFor: return s.Held / 60f;
                case StoryGoalKind.Visitors: return eco.Visitors - s.BaseVisitors;
                case StoryGoalKind.Contract: return eco.EarnedContracts > s.BaseContracts + 1e-6 ? 1f : 0f;
                case StoryGoalKind.Research: return TankBuild.Bits(eco.Researched) - s.BaseResearch;
                case StoryGoalKind.BeatRival: return eco.Visitors - s.BaseVisitors > s.Rival ? 1f : 0f;
                case StoryGoalKind.Reputation: return eco.Reputation;
                case StoryGoalKind.Toothed: return Toothed(world);
                case StoryGoalKind.Mutations: return TankBuild.Bits(world.DiscoveredMutations);
                case StoryGoalKind.Hybrids: return TankBuild.Bits(world.DiscoveredHybrids);
                case StoryGoalKind.Registered: return world.Registered.Count;
                default: return 0f;
            }
        }

        public static bool Done(World world, StoryGoal g) => Progress(world, g) >= Target(g) - 1e-4f;

        /// <summary>The goal in words with its progress: "Welcome 15 visitors (4/15)".</summary>
        public static string Describe(World world, StoryGoal g)
        {
            string text = g.Describe();
            if (g.Kind == StoryGoalKind.Step || g.Kind == StoryGoalKind.Contract) return text;
            var s = world.Story;
            if (g.Kind == StoryGoalKind.BeatRival && s != null)
                return text + " (you " + (world.Economy.Visitors - s.BaseVisitors) + ", Sheen Pets " + (int)s.Rival + ")";
            float p = Progress(world, g), t = Target(g);
            if (g.Kind == StoryGoalKind.HealthFor) return text + " (" + p.ToString("0.0") + "/" + t.ToString("0") + " min)";
            return text + " (" + (int)Math.Min(p, t) + "/" + (int)t + ")";
        }

        private static bool StepDone(World world, string id)
        {
            var s = world.Story;
            int k = Tutorial.IndexOf(id);
            if (k < 0) return true;
            if (!s.Counted) { s.Counts = TutorialCounts.Of(world); s.Counted = true; }
            return Tutorial.Steps[k].Done(world, s.Events, s.Counts);
        }

        /// <summary>Froglets and grown frogs that show the teeth mutation.</summary>
        public static int Toothed(World world)
        {
            var a = world.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
                if (a.IsLandFrog(i) && Mutations.Shows(a.Genes[i].Visible, Mutation.Teeth)) n++;
            return n;
        }

        /// <summary>Once a second: the rival counts visitors, the health goal holds, and finished beats move on.</summary>
        public static void Update(World world, float dt)
        {
            var s = world.Story;
            var beat = s?.Current;
            if (beat == null) return;
            if (beat.Id == "rival") s.Rival += RivalPerMinute / 60f * dt;
            foreach (var g in beat.Goals)
                if (g.Kind == StoryGoalKind.HealthFor)
                    s.Held = TankHealth.Compute(world).Score >= g.Amount ? s.Held + dt : 0f;
            if (beat.Card || beat.Choice != null || beat.Goals.Length == 0) return;
            foreach (var g in beat.Goals) if (!Done(world, g)) return;
            Finish(world);
        }

        /// <summary>Closes a card beat.</summary>
        public static bool Continue(World world)
        {
            var beat = world.Story?.Current;
            if (beat == null || !beat.Card) return false;
            Finish(world);
            return true;
        }

        /// <summary>Answers a story choice (0 or 1). Returns what happened, or "" if no choice is waiting.</summary>
        public static string Choose(World world, int option)
        {
            var s = world.Story;
            var beat = s?.Current;
            if (beat?.Choice == null || option < 0 || option > 1) return "";
            s.Marks[beat.Choice.Mark] = (byte)(option + 1);
            string said = "";
            var eco = world.Economy;
            switch (beat.Id)
            {
                case "partner":
                    if (option == 0)
                    {
                        eco.Earn(PartnerMoney);
                        said = "Brett grins and hands over " + Economy.Format(PartnerMoney) + ". \"Pleasure doing business, partner.\"";
                    }
                    else
                    {
                        eco.Reputation = Math.Min(100f, eco.Reputation + 5f);
                        said = "Brett's smile slips. \"Your funeral.\" Your regulars cheer. (+5 reputation)";
                    }
                    break;
                case "vell":
                    if (option == 0) said = "Ms. Vell smiles thinly. \"A pity. I'll be watching.\" The toothed line is your founding lineage.";
                    else
                    {
                        int sold = 0;
                        var a = world.Agents;
                        for (int i = a.Count - 1; i >= 0 && sold < 3; i--)
                        {
                            if (!a.IsLandFrog(i) || !Mutations.Shows(a.Genes[i].Visible, Mutation.Teeth)) continue;
                            if (a.Id[i] == s.PipId || a.Id[i] == s.MateId) continue;
                            a.RemoveAt(i);
                            eco.Sold++;
                            sold++;
                        }
                        eco.Earn(VellMoney);
                        said = "Ms. Vell pays " + Economy.Format(VellMoney) + " in crisp notes and leaves with " + sold + " toothed frogs. \"We'll meet again.\"";
                    }
                    break;
            }
            Finish(world);
            if (said.Length > 0) world.Announce(said);
            return said;
        }

        /// <summary>Skips a tutorial-like step of chapter 1 (for players who already know the game).</summary>
        public static bool Skip(World world)
        {
            var s = world.Story;
            var beat = s?.Current;
            if (beat == null || s.Chapter != 1 || beat.Card) return false;
            Finish(world);
            return true;
        }

        /// <summary>Ends the beat: its after-effects, then the next beat (or chapter) starts.</summary>
        public static void Finish(World world)
        {
            var s = world.Story;
            var beat = s?.Current;
            if (beat == null) return;
            switch (beat.Id)
            {
                case "end2":
                    long need = TankBuild.XpToReach(MasteryPoints) - world.Build.Xp;
                    if (need > 0) world.Build.AddXp(world, need);
                    break;
                case "end3":
                    world.MutationBoost = false;
                    break;
            }
            if (beat.Praise.Length > 0) world.Announce(Fill(world, beat.Praise));
            s.Beat++;
            if (s.Beat >= s.ChapterInfo.Beats.Length)
            {
                s.Chapter++;
                s.Beat = 0;
                if (ChapterOf(s.Chapter) == null) { s.Ended = true; return; }
            }
            StartBeat(world);
        }

        /// <summary>Starts the current beat: goals count from now, and its before-effects happen.</summary>
        private static void StartBeat(World world)
        {
            var s = world.Story;
            var eco = world.Economy;
            s.BaseVisitors = eco.Visitors;
            s.BaseContracts = eco.EarnedContracts;
            s.BaseResearch = TankBuild.Bits(eco.Researched);
            s.Held = 0f;
            s.Events = TutorialEvent.None;
            s.Counted = false;
            var beat = s.Current;
            if (beat == null) return;
            switch (beat.Id)
            {
                case "open":
                    if (!eco.Enabled) eco.StartMoneyMode();
                    break;
                case "rival":
                    s.Rival = s.Marks[MarkRival] == 1 ? RivalStartFriend : RivalStart;
                    break;
                case "eggs":
                    world.MutationBoost = true;
                    LayToothedClutch(world);
                    break;
            }
        }

        /// <summary>Pip's strange clutch: eggs with teeth in the deepest water (or young frogs on land if there is no pool).</summary>
        public static int LayToothedClutch(World world)
        {
            var s = world.Story;
            var a = world.Agents;
            int mother = a.IndexOf(s.PipId), father = a.IndexOf(s.MateId);
            var rng = world.Random.Get("Story");
            float bestX = 0f, bestZ = 0f, best = 0f;
            for (float x = -world.HalfSizeX; x <= world.HalfSizeX; x += 0.5f)
                for (float z = -world.HalfSizeZ; z <= world.HalfSizeZ; z += 0.5f)
                {
                    if (!world.Terrain.Contains(x, z)) continue;
                    float d = world.Terrain.WaterDepthAt(x, z);
                    if (d > best) { best = d; bestX = x; bestZ = z; }
                }
            var mg = mother >= 0 ? a.Genes[mother] : Genome.Wild(rng);
            var fg = father >= 0 ? a.Genes[father] : Genome.Wild(rng);
            byte species = mother >= 0 ? a.Species[mother] : (byte)0;
            int laid = 0;
            for (int k = 0; k < ToothedClutch && a.Count < World.MaxAgents; k++)
            {
                var sex = k % 2 == 0 ? Sex.Female : Sex.Male;
                int i;
                if (best > 0.02f) i = world.AddEgg(bestX + rng.Range(-0.2f, 0.2f), bestZ + rng.Range(-0.2f, 0.2f), species, sex, mg, fg);
                else
                {
                    world.FindDryGround(rng, -world.HalfSizeX * 0.5f, world.HalfSizeX * 0.5f, -world.HalfSizeZ * 0.5f, world.HalfSizeZ * 0.5f, out float x, out float z);
                    i = world.AddFrog(x, z, species, sex);
                }
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Teeth, 1);
                a.Genes[i] = g;
                if (mother >= 0) a.MotherId[i] = s.PipId;
                if (father >= 0) a.FatherId[i] = s.MateId;
                laid++;
            }
            return laid;
        }
    }

    /// <summary>Story mode once a second.</summary>
    public sealed class StorySystem : ISimSystem
    {
        public string Name => "Story";
        public int TicksPerSecond => 1;
        public void Tick(World world, float dt) => Story.Update(world, dt);
    }
}
