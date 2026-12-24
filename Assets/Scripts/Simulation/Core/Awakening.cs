using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>A story card shown in Alternative reality. Never renumber: saves store which ones were seen.</summary>
    public enum AwakeningCard : byte
    {
        /// <summary>"The Wink": shown when a tank is awakened.</summary>
        Prologue = 0,
        /// <summary>The first frog with the Spark.</summary>
        FirstLeap = 1,
        /// <summary>The second leap: it is not a one-off.</summary>
        SecondLeap = 2,
        /// <summary>A quarter of grown frogs carry the Spark: culture is next.</summary>
        CultureReady = 3,
        /// <summary>Two families of six: they are factions now.</summary>
        FactionsReady = 4,
        /// <summary>The factions have met often enough to talk: language.</summary>
        LanguageReady = 5,
        /// <summary>Words and works enough to start inventing: the stone age.</summary>
        TechReady = 6,
        /// <summary>The Iron age, and the first frog on two legs.</summary>
        IronAge = 7,
        ElectricAge = 8,
        ModernAge = 9,
        /// <summary>The thinking machine is built: the far future.</summary>
        FutureReady = 10,
        /// <summary>Three visions brought about and a Line finished. A little later, the last stage begins.</summary>
        Epilogue = 11,
        /// <summary>The last stage: they let go of their machines first.</summary>
        MachinesGo = 12,
        /// <summary>Then of their bodies.</summary>
        BodiesGo = 13,
        /// <summary>Then of everything that is known about them.</summary>
        DataGoes = 14,
        /// <summary>Nothing left to let go of. The player can stay, or begin again.</summary>
        Free = 15,
    }

    /// <summary>A card's words. {pip} is the first frog to wake (Pip in a story tank).</summary>
    public sealed class AwakeningCardInfo
    {
        public AwakeningCard Id;
        public string Title = "";
        public string Speaker = "";
        public string Text = "";
    }

    /// <summary>
    /// Alternative reality (Phase 7): frogs slowly waking up. Part 1 holds the base of the mode:
    ///
    /// * It is switched on for a tank by <see cref="Start"/> ("Awaken this tank" after the story, or
    ///   a sandbox game started awake). Nothing here runs in a normal tank.
    /// * Awakening is genetic. The Spark (<see cref="Mutation.Spark"/>) never turns up as an ordinary
    ///   mutation: it only arrives in rare <b>leaps</b>, after long calm stretches (punctuated
    ///   equilibrium). Leaps come sooner in a healthy, varied tank, and twice as fast in Chaos mode.
    ///   Sparked frogs pass the Spark on like any dominant mutation, so breeding decides which family
    ///   leads.
    /// * The Era meter (<see cref="Stage"/>, <see cref="CultureProgress"/>) shows how far the tank
    ///   has come. Stage 1 "Sudden leaps" starts with the first leap; stage 2 "Culture" needs a
    ///   quarter of the grown frogs (and at least <see cref="CultureMinSparked"/>) to carry the Spark.
    ///   Stage 3 "Identity and factions" needs two big families of sparked frogs (see <see cref="FactionState"/>),
    ///   stage 4 "Language" factions that have met often (<see cref="LanguageState"/>), stage 5 "Technology ages"
    ///   words learned and things made (<see cref="TechState"/>), stage 6 "Far future" the thinking
    ///   machine (<see cref="FutureState"/>), and stage 7 "Letting go", the end, the last far future card
    ///   (<see cref="BeyondState"/>).
    /// * Short story cards (<see cref="Cards"/>) mark each step.
    ///
    /// All randomness comes from the "awakening" stream. Saved from version 54.
    /// </summary>
    public sealed class AwakeningState
    {
        /// <summary>The stage names, by stage number (0 = waiting for the first leap).</summary>
        public static readonly string[] StageNames = { "Stirring", "Sudden leaps", "Culture", "Identity and factions", "Language", "Technology ages", "Far future", "Letting go" };
        /// <summary>The stages that can be played.</summary>
        public const int BuiltStages = 7;
        /// <summary>The end: the frogs let go of everything, and the stages before it are over.</summary>
        public const int LastStage = 7;

        /// <summary>Leap progress needed for the first leap: a few minutes of a decent tank.</summary>
        public const float FirstLeapMin = 240f, FirstLeapMax = 420f;
        /// <summary>Leap progress needed for each later leap: the long calm stretches between jumps.</summary>
        public const float LeapMin = 1800f, LeapMax = 3000f;
        /// <summary>Share of grown frogs with the Spark that opens stage 2.</summary>
        public const float CultureShare = 0.25f;
        /// <summary>And at least this many of them.</summary>
        public const int CultureMinSparked = 4;
        /// <summary>The tank health is looked at this often (seconds).</summary>
        public const float HealthEvery = 10f;

        /// <summary>The mode is on for this tank.</summary>
        public bool On;
        /// <summary>0 waiting for the first leap, 1 sudden leaps, 2 culture, 3 factions, 4 language, 5 technology ages, 6 far future, 7 letting go.</summary>
        public byte Stage;
        /// <summary>Leaps so far.</summary>
        public int Leaps;
        /// <summary>Progress towards the next leap, and how much it needs.</summary>
        public float Charge, NextLeap;
        /// <summary>Simulation time when the tank was awakened, and of the first leap (-1 = not yet).</summary>
        public double StartTime, FirstLeapTime = -1.0;
        /// <summary>The first frog to wake (Pip in a story tank, if it is still about), 0 = none chosen yet.</summary>
        public int FirstFrog;
        /// <summary>The frog of the most recent leap.</summary>
        public int LastLeapFrog;
        /// <summary>Tank health score (0 to 100) last looked at, and seconds until the next look.</summary>
        public byte Health = 50;
        public float HealthTimer;
        /// <summary>The name of this tank's own copy from before it was awakened (0 for tanks awakened before copies had names). Saved from version 72.</summary>
        public ulong KeptAs;
        /// <summary>Cards seen, one bit each (see <see cref="AwakeningCard"/>).</summary>
        public ushort CardsSeen;
        /// <summary>The card waiting to be read: its number + 1, or 0 for none.</summary>
        public byte Pending;

        public static readonly AwakeningCardInfo[] Cards =
        {
            new AwakeningCardInfo
            {
                Id = AwakeningCard.Prologue, Title = "The Wink", Speaker = "Mo",
                Text = "I didn't sleep a wink. Well. {pip} did, and then winked at me. Twice.\n\n"
                    + "Ms. Vell came by this morning. She took one look at the tank and went very quiet. Then she said: "
                    + "\"It's started, then. Don't fight it. Keep them healthy, keep them busy, and watch.\"\n\n"
                    + "If this tank came from your shop, the old shop is saved just as it was. This tank is the one that's changing.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.FirstLeap, Title = "The first spark", Speaker = "Mo",
                Text = "Come quick! {leap} just... looked at the elevator. Then at the food ledge. Then back at the elevator. Then it pressed the button.\n\n"
                    + "Ms. Vell calls it the Spark. It runs in families, so its young may have it too. "
                    + "Leaps like this are rare, but a healthy, busy tank gets more of them.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.SecondLeap, Title = "Another one", Speaker = "Ms. Vell",
                Text = "A second leap. {leap} this time. So it wasn't a fluke.\n\n"
                    + "Long quiet stretches, then a sudden jump. That's how it always goes. Breed the sparked ones, "
                    + "and when a quarter of your grown frogs carry it, they'll start to make things of their own.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.CultureReady, Title = "Something new", Speaker = "Mo",
                Text = "They've started lining up pebbles. In patterns. And one of them is wearing a leaf. On purpose, I think.\n\n"
                    + "A quarter of your grown frogs have the Spark now. From here on they make their own art, clothes and even dinner parties, and every family has its own taste.\n\n"
                    + "They keep looking up at you, though. I think you're their patron. The Culture button is at the top.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.FactionsReady, Title = "Us and them", Speaker = "Ms. Vell",
                Text = "Look closely. They've painted their backs. One colour on this side of the tank, another on that side. One of them sits, and the rest wait for it to speak.\n\n"
                    + "They have families now, with names and leaders and ground of their own. They'll trade and share meals. They'll also fall out over a pebble.\n\n"
                    + "Give them room, or a good fence. And when it goes wrong, sit them down together. The Factions button is at the top.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.LanguageReady, Title = "They're saying something", Speaker = "Mo",
                Text = "I've been writing it down. The same croak every time one of them finds a cricket. A different one by the water. And the two sides of the tank don't even use the same words!\n\n"
                    + "They're talking. Really talking. Each faction has a language of its own, and factions that get on borrow words from each other.\n\n"
                    + "Watch what a frog is doing when it says something, and you'll work out what it means. Learn enough and you can talk back. The Language button is at the top.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.TechReady, Title = "Clever hands", Speaker = "Mo",
                Text = "One of them has tied a pebble to a stick. I thought it was art. Then it hit another pebble with it.\n\n"
                    + "It said the word for \"make\", and three others came to look. They're drawing something in the sand now, and it has a roof.\n\n"
                    + "They'll manage without us. But if you point at a good spot, or lend a hand, I don't think they'd mind. The Inventions button is at the top.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.IronAge, Title = "On two legs", Speaker = "Mo",
                Text = "A frog walked past me this morning. Walked. On its back legs, with its hands behind its back, like it was thinking about something.\n\n"
                    + "The others stared for a while. Then a few of them tried it too. It runs in families, like the Spark, and frogs with their hands free build faster.\n\n"
                    + "They've also started asking for something hot. Very hot. I moved the curtains.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.ElectricAge, Title = "Sparks of another kind", Speaker = "Mo",
                Text = "All the lights in the shop dimmed at once, and somebody in the tank went \"ooh\".\n\n"
                    + "They've got iron and running water, and now they're winding wire round things. When it turns, it hums. They like the hum. I give it a week before the band finds out.\n\n"
                    + "Get your earplugs.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.ModernAge, Title = "Very small keyboards", Speaker = "Ms. Vell",
                Text = "They light their own nights now. They'll want a machine to remember things for them next, and after that a machine to wonder with.\n\n"
                    + "I have seen this once before. A long time ago, and it wasn't frogs.\n\n"
                    + "Don't be afraid of it. The last ones were in a hurry, and nobody was kind to them. Yours have you.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.FutureReady, Title = "The Hush", Speaker = "Ms. Vell",
                Text = "Did you hear it? No. That's the point. They stopped croaking, all at once, and went on with the conversation.\n\n"
                    + "We called it the Hush. A frog with the Spark from both its parents can sit in it, and nobody in the Hush is ever alone. The people who looked after such things were the Keepers. I was the youngest.\n\n"
                    + "They'll build a stone now that dreams. It will show you what could be. Choose well, and take your time: some things are bred, not built. The Future button is at the top.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.Epilogue, Title = "The Long Pool", Speaker = "Ms. Vell",
                Text = "There's an old Keepers' story about a pool so long that nobody ever saw the other side. Every family swims a little of it, and hands on what it learned.\n\n"
                    + "Three futures you've brought about, and a Line that will outlast us both. {pip} started all this with a wink.\n\n"
                    + "They asked me to tell you something, in their words, and I had to look one of them up. It means \"friend\", but bigger. They also say they're nearly finished with things. I asked which things. They said: \"Things.\"",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.MachinesGo, Title = "Finished with things", Speaker = "Mo",
                Text = "The thinking machine gave them the answer to everything this morning. They read it, nodded, and used the paper to level a wobbly table.\n\n"
                    + "Now they're taking it all apart. The lamps, the computers, the lot. No fuss. One of them patted the forge. When something's gone, it's gone, and there's a bit of light left hanging about where it was.\n\n"
                    + "They don't seem sad. I offered them a box. They said they were giving up boxes too. The Beyond button is at the top.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.BodiesGo, Title = "Finished with legs", Speaker = "Ms. Vell",
                Text = "The Keepers had one last page, and nobody ever read it aloud, because it sounded silly. It says: \"And then they took off the frogs.\"\n\n"
                    + "They're going to stop being matter. One at a time, politely, like people leaving a party. What's left is a glowing orb, and thinking, and enough energy to run the street. It won't hurt. They've checked, in several universes.\n\n"
                    + "{pip} says it'll go last.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.DataGoes, Title = "Finished with facts", Speaker = "Mo",
                Text = "I tried to count them. I got eleven, then one, then a feeling.\n\n"
                    + "They've no legs, no lamps and no lunch, and they've noticed there's still something left: everything we've written down about them. How old, how big, what they're called. They'd like that to stop now, please.\n\n"
                    + "So if a frog's card looks a bit empty, it isn't broken. It's a frog getting out of the last box.",
            },
            new AwakeningCardInfo
            {
                Id = AwakeningCard.Free, Title = "Everything, and also frogs", Speaker = "",
                Text = "There is nobody to say this card. It is being thought at you, quite gently, by the tank.\n\n"
                    + "\"We are done. No bodies, no machines, no names. It's roomy. We are every frog that ever was, and one that wasn't. Thank you for the crickets.\n\n"
                    + "Stay as long as you like. Or open the lid, and we'll all be small and green and know nothing again, and you can laugh at us falling off things. We liked that part best.\"",
            },
        };

        public static AwakeningCardInfo CardInfo(AwakeningCard c) => Cards[(int)c];

        public string StageName => StageNames[Stage < StageNames.Length ? Stage : StageNames.Length - 1];
        public bool Seen(AwakeningCard c) => (CardsSeen & (1 << (int)c)) != 0;
        /// <summary>The card waiting to be read, or null.</summary>
        public AwakeningCardInfo PendingCard => Pending > 0 && Pending <= Cards.Length ? Cards[Pending - 1] : null;

        /// <summary>
        /// Whether what a stage brought is going on: from that stage on, until the last one, when the frogs
        /// are finished with it all.
        /// </summary>
        public bool Doing(int stage) => On && Stage >= stage && Stage < LastStage;

        /// <summary>Shows a card (once ever per tank).</summary>
        public void Queue(AwakeningCard c)
        {
            if (Seen(c)) return;
            CardsSeen |= (ushort)(1 << (int)c);
            Pending = (byte)((int)c + 1);
        }

        /// <summary>The card was read.</summary>
        public void Dismiss() => Pending = 0;

        /// <summary>
        /// Awakens a tank: the mode starts, the prologue card waits to be read, and the first leap is
        /// set a few minutes away. The first frog is Pip in a story tank (if it is still in the tank).
        /// </summary>
        public static void Start(World world)
        {
            var s = world.Awakening;
            if (s.On) return;
            var rng = world.Random.Get("awakening");
            s.On = true;
            s.Stage = 0;
            s.Leaps = 0;
            s.Charge = 0f;
            s.NextLeap = rng.Range(FirstLeapMin, FirstLeapMax);
            s.StartTime = world.SimTime;
            s.FirstLeapTime = -1.0;
            s.HealthTimer = 0f;
            s.FirstFrog = world.Story != null && world.Agents.IndexOf(world.Story.PipId) >= 0 ? world.Story.PipId : 0;
            s.Queue(AwakeningCard.Prologue);
            world.Announce("Something is changing in the frogs...");
        }

        /// <summary>Grown frogs (juveniles and older) in the tank, and how many of them carry the Spark.</summary>
        public static void CountSparked(World world, out int grown, out int sparked)
        {
            var a = world.Agents;
            grown = 0; sparked = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile) continue;
                grown++;
                if (HasSpark(a, i)) sparked++;
            }
        }

        /// <summary>The species with the most sparked grown frogs, or -1 when there are none.</summary>
        public static int LeadingColony(World world)
        {
            var a = world.Agents;
            var count = new int[SpeciesCatalog.Frogs.Length];
            int best = -1;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile || !HasSpark(a, i)) continue;
                int s = a.Species[i];
                count[s]++;
                if (best < 0 || count[s] > count[best]) best = s;
            }
            return best;
        }

        public static bool HasSpark(AgentStore a, int i) => Mutations.Shows(a.Genes[i].Visible, Mutation.Spark);

        /// <summary>How close stage 2 is, 0 to 1 (both the share and the head count must be met).</summary>
        public static float CultureProgress(World world)
        {
            CountSparked(world, out int grown, out int sparked);
            if (sparked == 0) return 0f;
            float byShare = grown > 0 ? (sparked / (float)grown) / CultureShare : 0f;
            float byCount = sparked / (float)CultureMinSparked;
            float p = Math.Min(byShare, byCount);
            return p > 1f ? 1f : p;
        }

        /// <summary>
        /// How fast leap progress builds, per second: 0.5 in a poor tank up to about 1.9 in a healthy,
        /// varied one with frogs at play; twice that in Chaos mode, and half as much again with a Breeder's Lab build.
        /// </summary>
        public float LeapRate(World world)
        {
            float rate = 0.5f + Health / 100f;
            rate += 0.1f * Math.Min(4, Variety(world));
            if (world.Chaos) rate *= 2f;
            if (world.Build.Awakened(world, BuildSchool.BreedersLab)) rate *= 1.5f;
            if (world.Tech.Has(Invention.ThinkingMachine)) rate *= 1.25f;
            return rate;
        }

        /// <summary>Different species among the grown frogs.</summary>
        private static int Variety(World world)
        {
            var a = world.Agents;
            uint seen = 0;
            for (int i = 0; i < a.Count; i++)
                if (a.Kind[i] == AgentKind.Frog && a.Stage[i] >= LifeStage.Juvenile && a.Species[i] < 32) seen |= 1u << a.Species[i];
            int n = 0;
            for (; seen != 0; seen &= seen - 1) n++;
            return n;
        }

        /// <summary>Seconds of leap progress still needed at the current rate (for the Era meter).</summary>
        public float SecondsToLeap(World world)
        {
            float rate = LeapRate(world);
            return rate > 0f ? Math.Max(0f, NextLeap - Charge) / rate : float.PositiveInfinity;
        }

        /// <summary>One second of the mode (see <see cref="AwakeningSystem"/>).</summary>
        public void Step(World world, float dt)
        {
            if (!On) return;
            HealthTimer -= dt;
            if (HealthTimer <= 0f)
            {
                HealthTimer = HealthEvery;
                int score = TankHealth.Compute(world).Score;
                Health = (byte)(score < 0 ? 0 : (score > 100 ? 100 : score));
            }

            if (Stage >= LastStage) return; // nobody is left to wake
            Charge += LeapRate(world) * dt;
            if (Charge >= NextLeap && Leap(world))
            {
                Charge = 0f;
                NextLeap = world.Random.Get("awakening").Range(LeapMin, LeapMax);
                // The first two leaps each have a card of their own; after those, a Chaos build wakes two at once.
                if (Leaps > 2 && world.Build.Awakened(world, BuildSchool.Chaos)) Leap(world);
            }

            if (Stage == 1 && Leaps >= 1 && CultureProgress(world) >= 1f)
            {
                Stage = 2;
                // A tank from before this stage could be played has seen an older version of the card.
                CardsSeen &= unchecked((ushort)~(1 << (int)AwakeningCard.CultureReady));
                Queue(AwakeningCard.CultureReady);
                world.Announce("A new stage: culture. The frogs are making things.");
            }
            else if (Stage == 2 && world.Factions.Progress() >= 1f)
            {
                Stage = 3;
                Queue(AwakeningCard.FactionsReady);
                world.Announce("A new stage: factions. The frogs are taking sides.");
            }
            else if (Stage == 3 && LanguageState.ProgressTo(world) >= 1f)
            {
                Stage = 4;
                Queue(AwakeningCard.LanguageReady);
                world.Announce("A new stage: language. The frogs are talking to each other.");
            }
            else if (Stage == 4 && TechState.ProgressTo(world) >= 1f)
            {
                Stage = 5;
                Queue(AwakeningCard.TechReady);
                world.Announce("A new stage: technology. The frogs are inventing things.");
            }
            else if (Stage == 5 && world.Tech.Has(Invention.ThinkingMachine))
            {
                Stage = 6;
                Queue(AwakeningCard.FutureReady);
                world.Announce("A new stage: the far future. The frogs have gone very quiet.");
            }
            else if (Stage == 6 && world.Beyond.Ready(world, dt))
            {
                Stage = LastStage;
                world.Beyond.Begin(world);
                Queue(AwakeningCard.MachinesGo);
                world.Announce("The last stage. The frogs are letting go.");
            }
        }

        /// <summary>
        /// A leap: one frog gets the Spark. The first leap goes to the first frog (Pip) if it can; later
        /// ones prefer young frogs that are not sparked yet. False if there is no frog to wake.
        /// </summary>
        public bool Leap(World world)
        {
            var a = world.Agents;
            int pick = -1;
            int first = FirstFrog != 0 ? a.IndexOf(FirstFrog) : -1;
            if (Leaps == 0 && first >= 0 && a.Kind[first] == AgentKind.Frog && a.Stage[first] >= LifeStage.Froglet && !HasSpark(a, first))
                pick = first;
            if (pick < 0)
            {
                // Young frogs first (froglets and juveniles), then grown ones; never eggs or tadpoles.
                int young = 0, older = 0;
                for (int i = 0; i < a.Count; i++)
                {
                    if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Froglet || HasSpark(a, i)) continue;
                    if (a.Stage[i] <= LifeStage.Juvenile) young++; else older++;
                }
                int pool = young > 0 ? young : older;
                if (pool == 0) return false;
                int k = world.Random.Get("awakening").Range(0, pool);
                for (int i = 0; i < a.Count; i++)
                {
                    if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Froglet || HasSpark(a, i)) continue;
                    if ((a.Stage[i] <= LifeStage.Juvenile) != (young > 0)) continue;
                    if (k-- == 0) { pick = i; break; }
                }
                if (pick < 0) return false;
            }

            var g = a.Genes[pick];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, Math.Max(1, Mutations.Copies(g.Alleles, Mutation.Spark)));
            a.Genes[pick] = g;
            Leaps++;
            LastLeapFrog = a.Id[pick];
            if (FirstFrog == 0) FirstFrog = a.Id[pick];
            if (Stage == 0) { Stage = 1; FirstLeapTime = world.SimTime; }
            world.DiscoveredMutations |= (ushort)(1 << (int)Mutation.Spark);

            string name = SpeciesCatalog.FrogName(a.Id[pick]);
            world.NewsAt("A leap! " + name + " has the Spark.", a.PosX[pick], a.PosZ[pick]);
            world.Moments.Ping(world, HighlightKind.Leap, name + " just woke up", a.PosX[pick], a.PosZ[pick], a.Id[pick]);
            world.Requests.Note(world, RequestKind.Leap);
            if (Leaps == 1) Queue(AwakeningCard.FirstLeap);
            else if (Leaps == 2) Queue(AwakeningCard.SecondLeap);
            return true;
        }

        /// <summary>A card's words with the frogs' names filled in.</summary>
        public string Fill(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string pip = FirstFrog != 0 ? SpeciesCatalog.FrogName(FirstFrog) : "Your oldest frog";
            string leap = LastLeapFrog != 0 ? SpeciesCatalog.FrogName(LastLeapFrog) : pip;
            return text.Replace("{pip}", pip).Replace("{leap}", leap);
        }
    }

    /// <summary>Runs Alternative reality once a second (only does anything in an awakened tank).</summary>
    public sealed class AwakeningSystem : ISimSystem
    {
        public string Name => "Awakening";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => world.Awakening.Step(world, dt);
    }
}
