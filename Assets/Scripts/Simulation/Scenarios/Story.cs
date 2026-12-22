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
        /// <summary>Have at least this many building and decoration parts.</summary>
        Decorations = 11,
        /// <summary>Have grown frogs of at least this many species.</summary>
        Species = 12,
        /// <summary>Have at least this many playground, band or rec room pieces.</summary>
        PlayPieces = 13,
        /// <summary>Put on a show since the beat started.</summary>
        Show = 14,
        /// <summary>Take a keystone in the Mastery tree.</summary>
        Keystone = 15,
        /// <summary>Every escaped frog is back in the tank.</summary>
        AllHome = 16,
        /// <summary>Every device is switched on again.</summary>
        PowerBack = 17,
        /// <summary>Place a smart controller.</summary>
        Controller = 18,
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
                case StoryGoalKind.Decorations: return "Place " + n + " building and decoration parts";
                case StoryGoalKind.Species: return "Keep " + n + " different species";
                case StoryGoalKind.PlayPieces: return "Have " + n + " playground, band or games pieces";
                case StoryGoalKind.Show: return "Put on a show";
                case StoryGoalKind.Keystone: return "Take a keystone in Mastery";
                case StoryGoalKind.AllHome: return "Bring every escaped frog back";
                case StoryGoalKind.PowerBack: return "Switch every device back on";
                case StoryGoalKind.Controller: return "Place a smart controller";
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
        /// <summary>Only played when story mark <see cref="OnlyMark"/> is <see cref="OnlyValue"/> (-1: always).</summary>
        public int OnlyMark = -1;
        public byte OnlyValue;
    }

    public sealed class StoryChapter
    {
        public int Number;
        public string Title = "";
        public StoryBeat[] Beats = new StoryBeat[0];
    }

    /// <summary>Where the player is in the story. Saved from version 20.</summary>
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
        /// <summary>Simulation time when the beat started (saved from version 21).</summary>
        public double BaseTime;
        /// <summary>Your Frog Fair score (saved from version 21).</summary>
        public int Score;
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
        /// <summary>Keystones open in chapter 4, the Frog Fair.</summary>
        public bool KeystonesOpen => Ended || Chapter >= 4;

        public void Note(TutorialEvent e) => Events |= e;
    }

    /// <summary>
    /// Story mode (Phase 6, part 4): "You inherit a failing frog shop." Chapters are chains of
    /// beats built on the systems that already exist. Chapters 1 to 5 are written; the epilogue unlocks Alternative reality (see <see cref="AwakeningState"/>).
    /// </summary>
    public static class Story
    {
        public const string Mo = "Mo", Brett = "Brett Sheen", Vell = "Ms. Vell", Narrator = "";
        public const int MarkRival = 0, MarkLineage = 1, MarkSabotage = 2, MarkFair = 3, MarkEnding = 4;
        /// <summary>Sheen Pets' score at the Frog Fair, and less if Brett was reported.</summary>
        public const int BrettScore = 21, BrettReported = 6;
        public const int FairMastery = 6, StormEscapes = 3;
        public const float StormCooling = 4f;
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
                        Hint = "Visitors love variety and decorations. Requests and shows (both in Goals, under Requests) bring extra.",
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
                            + "I think we're going.",
                    },
                },
            },
            new StoryChapter
            {
                Number = 4, Title = "The Frog Fair",
                Beats = new[]
                {
                    new StoryBeat
                    {
                        Id = "fair", Card = true, Speaker = Narrator,
                        Text = "The regional Frog Fair is in three weeks. The judges don't care how big a tank is: they score looks, fun and originality.\n\n"
                            + "The entry list is pinned up at the town hall. Right under your name: SHEEN PETS (PLATINUM SPONSOR).",
                    },
                    new StoryBeat
                    {
                        Id = "tip", Card = true, Speaker = Brett, OnlyMark = MarkRival, OnlyValue = 1,
                        Text = "Psst. Partner. Between you and me, the head judge goes weak at the knees for a tank with a show on. "
                            + "And a bit of character. Don't tell anyone I told you. Especially not me.",
                    },
                    new StoryBeat
                    {
                        Id = "sabotage", Speaker = Mo, OnlyMark = MarkRival, OnlyValue = 2,
                        Text = "Somebody left the back door open last night, and there are Sheen Pets crickets all over the floor. "
                            + "Brett was seen leaving with an empty box and a very big grin.",
                        Choice = new StoryChoice
                        {
                            Mark = MarkSabotage,
                            Options = new[] { "Report him to the judges", "Beat him fair and square" },
                            Hints = new[] { "Sheen Pets loses points at the fair. Brett will not forget it.", "+5 reputation. The town loves a good sport." },
                        },
                    },
                    new StoryBeat
                    {
                        Id = "looks", Text = "Looks first. The judges want a tank that's lovely to stand in front of: plenty of decoration and more than one kind of frog.",
                        Goals = new[] { G(StoryGoalKind.Decorations, 12f), G(StoryGoalKind.Species, 2f) },
                        Hint = "Plants, rocks, logs and walls all count. Buy a new species in the Money menu.", Praise = "Gorgeous. Even the crickets look impressed.",
                    },
                    new StoryBeat
                    {
                        Id = "fun", Text = "Now fun. A fair tank has things going on. Give the frogs a few rides and put on a show for the town.",
                        Goals = new[] { G(StoryGoalKind.PlayPieces, 2f), G(StoryGoalKind.Show) },
                        Hint = "Playground pieces need the Frog playground research. The Show button is in Goals, under Requests.", Praise = "The crowd went wild. Well, three people clapped.",
                    },
                    new StoryBeat
                    {
                        Id = "keystone", Text = "Last, originality. Ferris's old notebook has a few more pages about Mastery: here are some points. "
                            + "Put five into one school and its keystone opens. Pick the one that says who this tank is.",
                        Goals = new[] { G(StoryGoalKind.Keystone) },
                        Hint = "Open Mastery at the top. Keystones are the big nodes at the end of each school.",
                    },
                    new StoryBeat
                    {
                        Id = "toothed4", Card = true, OnlyMark = MarkLineage, OnlyValue = 1,
                        Text = "Fair morning. The judges stop dead at our tank. One of them drops her clipboard.\n\n\"Are those... teeth?\" "
                            + "Our founding lineage is the talk of the fair. That's originality points in the bag.",
                    },
                    new StoryBeat
                    {
                        Id = "vell4", Card = true, Speaker = Vell, OnlyMark = MarkLineage, OnlyValue = 2,
                        Text = "Fair morning. Two stalls down, Ms. Vell is showing a tank of toothed frogs under a sign that says THE VELL COLLECTION.\n\n"
                            + "\"Lovely to see you again. Do you like my frogs? I bred them myself.\" She did not breed them herself.",
                    },
                    new StoryBeat
                    {
                        Id = "judging", Card = true, Speaker = Narrator,
                        Text = "The judges walk the hall, scribbling. Then the head judge taps the microphone.\n\n{fair}",
                    },
                    new StoryBeat
                    {
                        Id = "end4", Card = true,
                        Text = "{trophy}\n\nOn the way home the sky goes a strange colour. Ferris used to say storms in this town come all at once. Let's check the windows.",
                    },
                },
            },
            new StoryChapter
            {
                Number = 5, Title = "Breakout",
                Beats = new[]
                {
                    new StoryBeat
                    {
                        Id = "storm", Card = true, Speaker = Narrator,
                        Text = "Midnight. Thunder. The lights flicker once, twice, and go out.\n\n"
                            + "In the dark, the heaters go cold, the misters stop, and the lid rattles in the wind. Somewhere on the shop floor, something goes \"ribbit\".",
                    },
                    new StoryBeat
                    {
                        Id = "roundup", Text = "The power's back but the shop's a mess! Some of them got out. Round them up, then get every device running again.",
                        Goals = new[] { G(StoryGoalKind.AllHome), G(StoryGoalKind.PowerBack) },
                        Hint = "Escaped frogs show at the top with a Bring back button. Click a device to switch it on.",
                    },
                    new StoryBeat
                    {
                        Id = "recover", Text = "They're cold and frightened. Let's get the tank comfortable again.",
                        Goals = new[] { G(StoryGoalKind.HealthFor, 60f, 2f) },
                        Hint = "The Health screen says what's wrong. Warmth and water first.", Praise = "Everyone's calm again. Mostly.",
                    },
                    new StoryBeat
                    {
                        Id = "automate", Text = "Never again. Ferris always meant to buy a smart controller: it runs the heaters, misters and lights by itself and keeps the tank steady. Let's finally get one.",
                        Goals = new[] { G(StoryGoalKind.Controller) },
                        Hint = "Research Automation, then Smart controller, in the Money menu. Then place it from Build.",
                    },
                    new StoryBeat
                    {
                        Id = "lid", Text = "You know... during the storm, with the lid off, they had the time of their lives. Hopping on the counter, riding the till. "
                            + "We could keep things tidy. Or we could let them run a little wild.",
                        Choice = new StoryChoice
                        {
                            Mark = MarkEnding,
                            Options = new[] { "Restore order", "Let it ride (Chaos mode)" },
                            Hints = new[] { "Everything stays calm. You can still turn on Chaos mode later in the Money menu.",
                                "Chaos mode: twice the events, three times the mutations, more escapes, and events pay double." },
                        },
                    },
                    new StoryBeat
                    {
                        Id = "epilogue", Card = true, Speaker = Narrator,
                        Text = "Weeks later. The shop is full, the bank letters have stopped, and there's a trophy on the counter where the pickle jar used to be.\n\n"
                            + "You lean in to say goodnight to {pip}. {pip} turns, slowly, and looks straight at you. Then it winks.\n\n"
                            + "Mo: \"Did that frog just... wink?\"\n\nThe end, for now. Something is changing in the frogs. Alternative reality is unlocked: press \"Awaken this tank\" to follow it (your shop is kept just as it is in its own save). "
                            + "Or keep playing, and your shop carries on as an open game with everything you've built.",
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
            text = text.Replace("{pip}", SpeciesCatalog.FrogName(s.PipId)).Replace("{mate}", SpeciesCatalog.FrogName(s.MateId));
            if (text.Contains("{fair}")) text = text.Replace("{fair}", FairText(world));
            if (text.Contains("{trophy}")) text = text.Replace("{trophy}", s.Marks[MarkFair] == 1
                ? "A gold trophy! Ferris's shop, champion of the regional Frog Fair. It's going right on the counter."
                : "Second place and a silver trophy. Not bad for a shop that was a pickle jar a few months ago. Next year, Brett.");
            return text;
        }

        /// <summary>The fair's three scores (0 to 10 each), from the tank as it is.</summary>
        public static void FairScores(World world, out int looks, out int fun, out int original)
        {
            var s = world.Story;
            looks = Math.Min(10, world.Parts.Count / 2 + Scenarios.SpeciesCount(world));
            fun = Math.Min(10, world.Parts.PlayPieces.Count * 2 + (s != null && world.Moments.ShowUntil > 0 ? 3 : 0) + world.Moments.Stars(world).Count);
            original = Math.Min(10, TankBuild.Bits(world.DiscoveredMutations) + TankBuild.Bits(world.DiscoveredHybrids) + 2 * world.Registered.Count
                + (HasKeystone(world) ? 2 : 0) + (s != null && s.Marks[MarkLineage] == 1 ? 3 : 0));
        }

        public static int BrettFinal(World world)
        {
            var s = world.Story;
            return BrettScore - (s != null && s.Marks[MarkSabotage] == 1 ? BrettReported : 0);
        }

        /// <summary>What the head judge says, with the scores kept when judging started.</summary>
        public static string FairText(World world)
        {
            var s = world.Story;
            FairScores(world, out int looks, out int fun, out int original);
            string brett = s.Marks[MarkSabotage] == 1 ? " (after a " + BrettReported + "-point penalty for \"cricket-related misconduct\")" : "";
            string vell = s.Marks[MarkLineage] == 2 ? " The Vell Collection gets a special mention, which Ms. Vell accepts without blinking." : "";
            return "\"Looks " + looks + ", fun " + fun + ", originality " + original + ": " + s.Score + " points for Ferris's frog shop. "
                + "Sheen Pets: " + BrettFinal(world) + brett + ".\"" + vell + "\n\n"
                + (s.Marks[MarkFair] == 1 ? "\"The gold trophy goes to... Ferris's frog shop!\"" : "\"The gold trophy goes to... Sheen Pets. Silver to Ferris's frog shop!\"");
        }

        public static bool HasKeystone(World world)
        {
            foreach (var n in TankBuild.All) if (n.Keystone && world.Build.Has(n.Index)) return true;
            return false;
        }

        public static bool AllDevicesOn(World world)
        {
            foreach (var d in world.Devices.All) if (!d.Enabled) return false;
            return true;
        }

        public static bool HasController(World world)
        {
            foreach (var d in world.Devices.All) if (d.Kind == DeviceKind.Controller) return true;
            return false;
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
                case StoryGoalKind.Decorations: return world.Parts.Count;
                case StoryGoalKind.Species: return Scenarios.SpeciesCount(world);
                case StoryGoalKind.PlayPieces: return world.Parts.PlayPieces.Count;
                case StoryGoalKind.Show: return world.Moments.ShowUntil > s.BaseTime ? 1f : 0f;
                case StoryGoalKind.Keystone: return HasKeystone(world) ? 1f : 0f;
                case StoryGoalKind.AllHome: return world.Escaped.Count == 0 ? 1f : 0f;
                case StoryGoalKind.PowerBack: return AllDevicesOn(world) ? 1f : 0f;
                case StoryGoalKind.Controller: return HasController(world) ? 1f : 0f;
                default: return 0f;
            }
        }

        public static bool Done(World world, StoryGoal g) => Progress(world, g) >= Target(g) - 1e-4f;

        /// <summary>The goal in words with its progress: "Welcome 15 visitors (4/15)".</summary>
        public static string Describe(World world, StoryGoal g)
        {
            string text = g.Describe();
            if (Target(g) <= 1f && g.Kind != StoryGoalKind.Toothed && g.Kind != StoryGoalKind.Mutations && g.Kind != StoryGoalKind.Visitors
                && g.Kind != StoryGoalKind.BeatRival && g.Kind != StoryGoalKind.HealthFor) return text;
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
                case "sabotage":
                    if (option == 0) said = "The judges take a very serious note. Brett takes a very long look at you.";
                    else
                    {
                        eco.Reputation = Math.Min(100f, eco.Reputation + 5f);
                        said = "You sweep up the crickets and say nothing. Word gets round anyway. (+5 reputation)";
                    }
                    break;
                case "lid":
                    world.Chaos = option == 1;
                    said = option == 1 ? "Chaos mode is on. The frogs seem delighted. Mo seems worried." : "The lid goes back on. Calm, tidy, sensible. The frogs look a little disappointed.";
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
            if (Advance(s)) StartBeat(world);
        }

        /// <summary>Moves to the next beat or chapter. False once the story is over.</summary>
        private static bool Advance(StoryState s)
        {
            s.Beat++;
            if (s.Beat < s.ChapterInfo.Beats.Length) return true;
            s.Chapter++;
            s.Beat = 0;
            if (ChapterOf(s.Chapter) != null) return true;
            s.Ended = true;
            return false;
        }

        /// <summary>The storm: every device goes off, the tank cools, and a few frogs get out (never Pip).</summary>
        public static int Storm(World world)
        {
            var s = world.Story;
            foreach (var d in world.Devices.All) d.Enabled = false;
            var env = world.Environment;
            for (int k = 0; k < env.Temperature.Length; k++) env.Temperature[k] -= StormCooling;
            var a = world.Agents;
            int out_ = 0;
            for (int i = a.Count - 1; i >= 0 && out_ < StormEscapes; i--)
            {
                if (!a.IsLandFrog(i) || a.Id[i] == s.PipId) continue;
                world.Escape(i, "the storm");
                a.RemoveAt(i);
                out_++;
            }
            return out_;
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
            s.BaseTime = world.SimTime;
            s.Events = TutorialEvent.None;
            s.Counted = false;
            var beat = s.Current;
            // Beats that belong to the other answer of an earlier choice are passed over.
            while (beat != null && beat.OnlyMark >= 0 && s.Marks[beat.OnlyMark] != beat.OnlyValue)
            {
                if (!Advance(s)) return;
                beat = s.Current;
            }
            if (beat == null) return;
            switch (beat.Id)
            {
                case "keystone":
                    long need = TankBuild.XpToReach(FairMastery) - world.Build.Xp;
                    if (need > 0) world.Build.AddXp(world, need);
                    break;
                case "judging":
                    FairScores(world, out int looks, out int fun, out int original);
                    s.Score = looks + fun + original;
                    s.Marks[MarkFair] = (byte)(s.Score >= BrettFinal(world) ? 1 : 2);
                    break;
                case "roundup":
                    Storm(world);
                    break;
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
