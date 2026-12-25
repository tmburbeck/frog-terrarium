using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>The things frogs have words for. Never renumber: saves store words in this order.</summary>
    public enum Meaning : byte
    {
        Water = 0, Food = 1, Frog = 2, Friend = 3, Rival = 4, Rain = 5, Night = 6, Sun = 7,
        Sleep = 8, Play = 9, Make = 10, Home = 11, Come = 12, Good = 13, Bad = 14, Big = 15,
        Small = 16, You = 17, Young = 18, Song = 19, Stone = 20, Leaf = 21, Leader = 22, Fear = 23,
    }

    /// <summary>What a frog is talking about: the clue to what its words mean. Never renumber: saves store it.</summary>
    public enum Topic : byte
    {
        Hunting = 0, Drinking = 1, Resting = 2, Playing = 3, Guarding = 4, Scared = 5, Meeting = 6, StandOff = 7,
        Making = 8, Raining = 9, NightTime = 10, DayTime = 11, Watching = 12, Lonely = 13, Family = 14,
    }

    /// <summary>What the player can say back. Each needs two words of the faction's language. Never renumber.</summary>
    public enum Saying : byte
    {
        /// <summary>Up to five of them come to where you are looking.</summary>
        Gather = 0,
        /// <summary>They all calm down a little.</summary>
        AllIsWell = 1,
        /// <summary>They think better of the faction they like least.</summary>
        MakePeace = 2,
        /// <summary>The frogs make something next, without the usual wait.</summary>
        MakeSomething = 3,
    }

    /// <summary>One faction's language: a made-up word for each <see cref="Meaning"/>, and which ones the player can read.</summary>
    public sealed class Tongue
    {
        /// <summary>The faction that speaks it.</summary>
        public int Faction;
        public readonly string[] Words = new string[LanguageState.Meanings];
        /// <summary>How often each word was said since the faction began to talk (stops at <see cref="LanguageState.HearsToLearn"/>).</summary>
        public readonly byte[] Heard = new byte[LanguageState.Meanings];
        /// <summary>The words the player knows, one bit each.</summary>
        public uint Known;

        public bool Knows(Meaning m) => (Known & (1u << (int)m)) != 0;
        public int KnownCount => TankBuild.Bits(Known);
    }

    /// <summary>Something a frog is saying right now. Not saved.</summary>
    public sealed class Utterance
    {
        public int Id, Frog, Faction;
        public Topic Topic;
        public Meaning First, Second;
        public float Left;
    }

    /// <summary>"What does this word mean?": one word, when it was said, and three answers to pick from.</summary>
    public sealed class WordPuzzle
    {
        public int Faction;
        public Meaning Word;
        public Topic Topic;
        public readonly Meaning[] Options = new Meaning[3];
    }

    /// <summary>
    /// Language (Alternative reality, stage 4). Opens once factions have met <see cref="MeetingsNeeded"/> times.
    /// Each faction has its own words, made of croaky syllables. Frogs say two words at a time about what
    /// they are really doing, and the game shows it as a subtitle: words the player knows in English,
    /// the rest in frog. Words are learned by hearing them often, or at once by working out what one
    /// means from what the frog was doing. Knowing words lets the player talk back (<see cref="Say"/>).
    ///
    /// The languages live: a faction that starts beside one of its own species speaks a dialect of it, and
    /// friendly factions borrow words from each other, which also makes them get on better.
    ///
    /// All randomness comes from the "language" stream. Saved from version 71.
    /// </summary>
    public sealed class LanguageState
    {
        public const int Meanings = 24, MeetingsNeeded = 10;
        /// <summary>Hearing a word this often teaches it without any effort.</summary>
        public const int HearsToLearn = 24;
        /// <summary>A word can be asked about once it has been heard this often.</summary>
        public const int HearsToAsk = 2;
        public const float SpeakGapMin = 5f, SpeakGapMax = 10f, SpeakSeconds = 5f;
        public const int MaxSpeaking = 3;
        /// <summary>Seconds to the next word question after a right and after a wrong answer.</summary>
        public const float AskSoon = 20f, AskLater = 60f;
        public const float SayRest = 120f, GatherSeconds = 45f;
        public const int GatherMost = 5;
        /// <summary>Every this many words learned is worth a rank point.</summary>
        public const int WordsPerPoint = 4;
        public const float PeaceGain = 6f, CalmGain = 0.15f;

        public static readonly string[] MeaningNames =
        {
            "water", "food", "frog", "friend", "rival", "rain", "night", "sun", "sleep", "play", "make", "home",
            "come", "good", "bad", "big", "small", "you", "young", "song", "stone", "leaf", "leader", "fear",
        };

        // What a frog says about each topic: one of the first, then one of the second.
        private static readonly Meaning[][] Firsts =
        {
            new[] { Meaning.Food }, new[] { Meaning.Water }, new[] { Meaning.Sleep }, new[] { Meaning.Play }, new[] { Meaning.Rival },
            new[] { Meaning.Fear }, new[] { Meaning.Friend, Meaning.Leader }, new[] { Meaning.Rival, Meaning.Leader }, new[] { Meaning.Make },
            new[] { Meaning.Rain }, new[] { Meaning.Night, Meaning.Song }, new[] { Meaning.Sun }, new[] { Meaning.You }, new[] { Meaning.Frog }, new[] { Meaning.Young },
        };
        private static readonly Meaning[][] Seconds =
        {
            new[] { Meaning.Small, Meaning.Come }, new[] { Meaning.Good, Meaning.Come }, new[] { Meaning.Home, Meaning.Good }, new[] { Meaning.Good, Meaning.Big },
            new[] { Meaning.Home, Meaning.Bad }, new[] { Meaning.Bad, Meaning.Big }, new[] { Meaning.Good, Meaning.Come }, new[] { Meaning.Bad, Meaning.Home },
            new[] { Meaning.Stone, Meaning.Leaf }, new[] { Meaning.Good, Meaning.Water }, new[] { Meaning.Song, Meaning.Frog }, new[] { Meaning.Leaf, Meaning.Stone },
            new[] { Meaning.Big, Meaning.Good }, new[] { Meaning.Come, Meaning.Friend }, new[] { Meaning.Small, Meaning.Frog },
        };
        private static readonly string[] Clues =
        {
            "while hunting", "by the water", "while resting", "while playing", "to a rival on its patch", "after a fright", "at a meeting", "at a stand-off",
            "while making something", "in the rain", "at night", "by day", "while looking at you", "when it was lonely", "near its young",
        };

        public static readonly string[] SayingNames = { "Come here", "All is well", "Make peace", "Make something" };
        public static readonly string[] SayingTexts =
        {
            "Up to five of them come to the middle of your view.", "They all calm down a little.",
            "They think better of the faction they like least.", "The frogs make something next, without the usual wait.",
        };
        private static readonly Meaning[][] SayingWords =
        {
            new[] { Meaning.Come, Meaning.Frog }, new[] { Meaning.Good, Meaning.Home }, new[] { Meaning.Good, Meaning.Rival }, new[] { Meaning.Make, Meaning.Good },
        };

        public readonly List<Tongue> Tongues = new List<Tongue>();
        /// <summary>Words learned in all, also in languages nobody speaks any more.</summary>
        public int Learned;
        /// <summary>Words the player worked out rather than just heard, and rank points earned.</summary>
        public int WorkedOut, Points;
        /// <summary>The question that is open, or null, and seconds until the next one.</summary>
        public WordPuzzle Puzzle;
        public float PuzzleTimer = 30f;
        /// <summary>Seconds until a frog speaks again, and until the player can.</summary>
        public float SpeakTimer = 5f, SayTimer;

        // Not saved.
        public readonly List<Utterance> Speaking = new List<Utterance>();
        private int _nextUtterance = 1;
        private int _gatherFaction;
        private readonly List<int> _gather = new List<int>();
        private float _gatherX, _gatherZ, _gatherLeft;

        public static bool Active(World w) => w.Awakening.Doing(4);
        public bool Blank => Tongues.Count == 0 && Learned == 0;

        /// <summary>How close stage 4 is, 0 to 1.</summary>
        public static float ProgressTo(World w) => Math.Min(1f, w.Factions.Meetings / (float)MeetingsNeeded);

        /// <summary>Words the player has yet to learn, over all the languages.</summary>
        public int UnknownWords
        {
            get { int n = 0; foreach (var t in Tongues) n += Meanings - t.KnownCount; return n; }
        }

        public Tongue Of(int faction)
        {
            foreach (var t in Tongues) if (t.Faction == faction) return t;
            return null;
        }

        public static string Clue(Topic t) => Clues[(int)t];
        public static Meaning[] WordsFor(Saying s) => SayingWords[(int)s];

        /// <summary>How a word is shown to the player: in English in capitals if they know it, else as the frogs say it.</summary>
        public static string Shown(Tongue t, Meaning m) => t.Knows(m) ? MeaningNames[(int)m].ToUpperInvariant() : t.Words[(int)m];

        public static string Subtitle(Tongue t, Utterance u) => Shown(t, u.First) + " " + Shown(t, u.Second);

        /// <summary>What this frog is saying, or null.</summary>
        public Utterance SaidBy(int frogId)
        {
            foreach (var u in Speaking) if (u.Frog == frogId) return u;
            return null;
        }

        // ------------------------------------------------------------------ making words

        // Picked so that no two of them can meet in a rude word.
        private static readonly string[] Starts = { "kr", "gr", "br", "bl", "gl", "w", "r", "m", "pl", "tr", "qu", "y" };
        private static readonly string[] Middles = { "o", "a", "e", "oo", "ee", "i" };
        private static readonly string[] Ends = { "rk", "rp", "mm", "lk", "bbit", "", "", "ll" };

        /// <summary>The sounds one faction uses: a few of each kind, so its words belong together.</summary>
        private static string MakeWord(SeededRandom rng, uint sounds)
        {
            string Pick(string[] from, int shift, int few) => from[(int)(((sounds >> shift) + 5u * (uint)rng.Range(0, few)) % (uint)from.Length)];
            string word = Pick(Starts, 0, 5) + Pick(Middles, 8, 3) + Pick(Ends, 16, 3);
            if (word.Length < 4 || rng.Chance(0.25f)) word += Pick(Starts, 0, 5) + Pick(Middles, 8, 3);
            return word;
        }

        private static void NewWord(Tongue t, int m, SeededRandom rng, uint sounds)
        {
            for (int tries = 0; ; tries++)
            {
                string word = MakeWord(rng, sounds);
                if (tries > 20) word += Middles[rng.Range(0, Middles.Length)] + "mm";
                if (Array.IndexOf(t.Words, word) >= 0) continue;
                t.Words[m] = word;
                return;
            }
        }

        private Tongue Begin(World w, Faction f, SeededRandom rng)
        {
            uint sounds = (uint)rng.Range(0, 1 << 24);
            var t = new Tongue { Faction = f.Id };
            // Beside another faction of its own kind it speaks a dialect: two words in three are the same.
            Tongue kin = null;
            foreach (var o in Tongues)
            {
                var of = w.Factions.Find(o.Faction);
                if (of != null && of.Species == f.Species) { kin = o; break; }
            }
            for (int m = 0; m < Meanings; m++)
            {
                if (kin != null && rng.Chance(0.66f) && Array.IndexOf(t.Words, kin.Words[m]) < 0)
                {
                    t.Words[m] = kin.Words[m];
                    if (kin.Knows((Meaning)m)) t.Known |= 1u << m; // you can already read this one
                }
                else NewWord(t, m, rng, sounds);
            }
            Tongues.Add(t);
            return t;
        }

        /// <summary>Everyone stops talking, and nobody is asked anything (the last stage begins).</summary>
        public void FallSilent()
        {
            Speaking.Clear();
            Puzzle = null;
            _gather.Clear();
        }

        // ------------------------------------------------------------------ once a second

        public void Step(World w, float dt)
        {
            if (!Active(w)) return;
            var rng = w.Random.Get("language");
            for (int k = Tongues.Count - 1; k >= 0; k--)
            {
                var f = w.Factions.Find(Tongues[k].Faction);
                if (f != null && f.Known) continue;
                if (Puzzle != null && Puzzle.Faction == Tongues[k].Faction) Puzzle = null;
                Tongues.RemoveAt(k);
            }
            foreach (var f in w.Factions.All) if (f.Known && Of(f.Id) == null) Begin(w, f, rng);

            if (SayTimer > 0f) SayTimer -= dt;
            if (_gatherLeft > 0f && (_gatherLeft -= dt) <= 0f) _gather.Clear();
            for (int k = Speaking.Count - 1; k >= 0; k--)
            {
                Speaking[k].Left -= dt;
                if (Speaking[k].Left <= 0f || Of(Speaking[k].Faction) == null || w.Agents.IndexOf(Speaking[k].Frog) < 0) Speaking.RemoveAt(k);
            }

            SpeakTimer -= dt;
            if (SpeakTimer <= 0f)
            {
                SpeakTimer = rng.Range(SpeakGapMin, SpeakGapMax);
                if (Speaking.Count < MaxSpeaking) Speak(w, rng);
            }
            if (Puzzle != null) return;
            PuzzleTimer -= dt;
            if (PuzzleTimer <= 0f && !Ask(rng)) PuzzleTimer = 10f;
        }

        /// <summary>One frog says something about what it is doing.</summary>
        private void Speak(World w, SeededRandom rng)
        {
            var a = w.Agents;
            int n = 0, pick = -1;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile || Of(FactionOf(w, a.Id[i])) == null || SaidBy(a.Id[i]) != null) continue;
                n++;
                if (rng.Range(0, n) == 0) pick = i;
            }
            if (pick < 0) return;
            var topic = TopicOf(w, pick, rng);
            var firsts = Firsts[(int)topic];
            var seconds = Seconds[(int)topic];
            var u = new Utterance
            {
                Id = _nextUtterance++, Frog = a.Id[pick], Faction = FactionOf(w, a.Id[pick]), Topic = topic, Left = SpeakSeconds,
                First = firsts[rng.Range(0, firsts.Length)], Second = seconds[rng.Range(0, seconds.Length)],
            };
            if (u.Second == u.First) u.Second = Meaning.Frog; // "song song" at night
            Speaking.Add(u);
            Hear(w, Of(u.Faction), u.First);
            Hear(w, Of(u.Faction), u.Second);
        }

        private static int FactionOf(World w, int frogId)
        {
            var f = w.Factions.Of(frogId);
            return f != null ? f.Id : 0;
        }

        /// <summary>What a frog has on its mind.</summary>
        private static Topic TopicOf(World w, int i, SeededRandom rng)
        {
            var a = w.Agents;
            int id = a.Id[i];
            if (a.Alarm[i] > 0f) return Topic.Scared;
            if (w.Factions.PlaceFor(id, out _, out _, out _, out _)) return w.Factions.Meeting.Kind == MeetingKind.StandOff ? Topic.StandOff : Topic.Meeting;
            if (w.Culture.PlaceFor(id, out _, out _, out _, out _) || w.Tech.PlaceFor(id, out _, out _, out _, out _)) return Topic.Making;
            switch (a.Goal[i])
            {
                case Goal.Eat: return Topic.Hunting;
                case Goal.Drink: case Goal.LayEggs: return Topic.Drinking;
                case Goal.Sleep: return Topic.Resting;
                case Goal.Play: return Topic.Playing;
                case Goal.Defend: case Goal.Retreat: return Topic.Guarding;
                case Goal.Flee: case Goal.Hide: case Goal.Escape: return Topic.Scared;
                case Goal.Socialise: return Topic.Lonely;
            }
            if (Rain.At(w, a.PosX[i], a.PosZ[i]) > 0.5f) return Topic.Raining;
            float roll = rng.NextFloat();
            if (roll < 0.25f) return Topic.Watching;
            if (roll < 0.5f && HasYoung(a, id)) return Topic.Family;
            return w.Night > 0.5f ? Topic.NightTime : Topic.DayTime;
        }

        private static bool HasYoung(AgentStore a, int id)
        {
            for (int i = 0; i < a.Count; i++)
                if (a.Kind[i] == AgentKind.Frog && a.Stage[i] < LifeStage.Adult && (a.MotherId[i] == id || a.FatherId[i] == id)) return true;
            return false;
        }

        // ------------------------------------------------------------------ learning

        private void Hear(World w, Tongue t, Meaning m)
        {
            if (t.Knows(m)) return;
            int heard = t.Heard[(int)m] + (w.Tech.Has(Invention.Computer) ? 2 : 1); // their computers print it out for you
            t.Heard[(int)m] = (byte)Math.Min(HearsToLearn, heard);
            if (heard >= HearsToLearn) Learn(w, t, m);
        }

        private void Learn(World w, Tongue t, Meaning m)
        {
            if (t.Knows(m)) return;
            t.Known |= 1u << (int)m;
            Learned++;
            if (Learned % WordsPerPoint == 0) { Points++; w.Goals.CountBonus(w); }
            if (Puzzle != null && Puzzle.Faction == t.Faction && Puzzle.Word == m) { Puzzle = null; PuzzleTimer = AskSoon; }
            w.Requests.Note(w, RequestKind.LearnWords);
            string text = "\"" + t.Words[(int)m] + "\" means " + MeaningNames[(int)m];
            w.Announce("You learned a word: " + text + ".");
            var f = w.Factions.Find(t.Faction);
            if (Learned == 1 && f != null) w.Moments.Ping(w, HighlightKind.FirstWord, "Your first frog word: " + text, f.X, f.Z, f.Leader);
        }

        /// <summary>Picks a word the player has heard but does not know, and two wrong answers the clue rules out.</summary>
        private bool Ask(SeededRandom rng)
        {
            int n = 0;
            Tongue tongue = null;
            var word = Meaning.Water;
            foreach (var t in Tongues)
                for (int m = 0; m < Meanings; m++)
                {
                    if (t.Knows((Meaning)m) || t.Heard[m] < HearsToAsk) continue;
                    n++;
                    if (rng.Range(0, n) == 0) { tongue = t; word = (Meaning)m; }
                }
            if (tongue == null) return false;

            var topics = new List<Topic>();
            for (int k = 0; k < Firsts.Length; k++) if (Array.IndexOf(Firsts[k], word) >= 0) topics.Add((Topic)k);
            if (topics.Count == 0) for (int k = 0; k < Seconds.Length; k++) if (Array.IndexOf(Seconds[k], word) >= 0) topics.Add((Topic)k);
            var topic = topics[rng.Range(0, topics.Count)];
            var wrong = new List<Meaning>();
            for (int m = 0; m < Meanings; m++)
                if (Array.IndexOf(Firsts[(int)topic], (Meaning)m) < 0 && Array.IndexOf(Seconds[(int)topic], (Meaning)m) < 0) wrong.Add((Meaning)m);
            Puzzle = new WordPuzzle { Faction = tongue.Faction, Word = word, Topic = topic };
            int right = rng.Range(0, 3);
            for (int k = 0; k < 3; k++)
            {
                if (k == right) { Puzzle.Options[k] = word; continue; }
                int pick = rng.Range(0, wrong.Count);
                Puzzle.Options[k] = wrong[pick];
                wrong.RemoveAt(pick);
            }
            return true;
        }

        /// <summary>The player answers the open question. Right: the word is learned at once. Wrong: another question later.</summary>
        public bool Answer(World w, int option, out string text)
        {
            text = "";
            var p = Puzzle;
            var t = p != null ? Of(p.Faction) : null;
            if (t == null || option < 0 || option >= p.Options.Length) return false;
            string word = "\"" + t.Words[(int)p.Word] + "\"";
            bool right = p.Options[option] == p.Word;
            Puzzle = null;
            PuzzleTimer = right ? AskSoon : AskLater;
            if (!right)
            {
                text = word + " does not mean " + MeaningNames[(int)p.Options[option]] + ". Keep listening.";
                return false;
            }
            WorkedOut++;
            Learn(w, t, p.Word);
            text = "Yes! " + word + " means " + MeaningNames[(int)p.Word] + ".";
            return true;
        }

        // ------------------------------------------------------------------ words between factions

        /// <summary>How many words two factions have in common.</summary>
        public int Shared(int a, int b)
        {
            Tongue s = Of(a), t = Of(b);
            if (s == null || t == null) return 0;
            int n = 0;
            for (int m = 0; m < Meanings; m++) if (s.Words[m] == t.Words[m]) n++;
            return n;
        }

        /// <summary>After a good meeting one side picks up a word from the other.</summary>
        public void Borrow(World w, int from, int to)
        {
            Tongue s = Of(from), t = Of(to);
            if (!Active(w) || s == null || t == null) return;
            var rng = w.Random.Get("language");
            int start = rng.Range(0, Meanings);
            for (int k = 0; k < Meanings; k++)
            {
                int m = (start + k) % Meanings;
                if (Array.IndexOf(t.Words, s.Words[m]) >= 0) continue;
                t.Words[m] = s.Words[m];
                if (s.Knows((Meaning)m)) t.Known |= 1u << m;
                else if (t.Knows((Meaning)m)) s.Known |= 1u << m; // you knew what they meant by it, so now you know both
                return;
            }
        }

        // ------------------------------------------------------------------ talking back

        /// <summary>Why the player can't say this to a faction now, or "" if they can.</summary>
        public string SayProblem(World w, Faction f, Saying s)
        {
            var t = f != null ? Of(f.Id) : null;
            if (!Active(w) || t == null) return "They don't talk yet.";
            string need = "";
            foreach (var m in SayingWords[(int)s])
                if (!t.Knows(m)) need += (need.Length > 0 ? " and " : "") + "\"" + MeaningNames[(int)m] + "\"";
            if (need.Length > 0) return "You still need their word for " + need + ".";
            if (SayTimer > 0f) return "Give them a moment to get over the last thing you said.";
            if (s == Saying.MakePeace && LeastLiked(w, f) == null) return "There is no other faction.";
            return "";
        }

        /// <summary>The player speaks to a faction in its own words. (x, z) is where they are looking.</summary>
        public bool Say(World w, Faction f, Saying s, float x, float z, out string text)
        {
            text = SayProblem(w, f, s);
            if (text.Length > 0) return false;
            var a = w.Agents;
            switch (s)
            {
                case Saying.Gather:
                    if (!Gather(w, f, x, z)) { text = "Nobody can come right now, or there is no dry ground there."; return false; }
                    text = _gather.Count + (_gather.Count == 1 ? " frog is" : " frogs are") + " on the way.";
                    break;
                case Saying.AllIsWell:
                    for (int i = 0; i < a.Count; i++)
                        if (a.Kind[i] == AgentKind.Frog && FactionOf(w, a.Id[i]) == f.Id) a.Stress[i] = Math.Max(0f, a.Stress[i] - CalmGain);
                    text = "You can almost hear them breathe out.";
                    break;
                case Saying.MakePeace:
                    var other = LeastLiked(w, f);
                    w.Factions.Nudge(w, f, other, PeaceGain);
                    text = f.Name + " think a little better of " + other.Name + ".";
                    break;
                default:
                    w.Culture.NextMake = 0f;
                    text = "Heads go up. Somebody has an idea.";
                    break;
            }
            SayTimer = SayRest;
            w.Goals.Note(w, TankGoalKind.SpeakUp);
            return true;
        }

        /// <summary>Whether the player knows enough words to say anything at all to some faction.</summary>
        public bool CanSaySomething(World w)
        {
            foreach (var t in Tongues)
                for (int s = 0; s < SayingWords.Length; s++)
                    if (Array.TrueForAll(SayingWords[s], t.Knows) && ((Saying)s != Saying.MakePeace || w.Factions.Known.Count >= 2)) return true;
            return false;
        }

        /// <summary>Teaches the player one word of a faction's language, one they have heard if there is one. Returns it in words, or null if there is nothing left to learn.</summary>
        public string TeachOne(World w, int faction)
        {
            var t = Of(faction);
            if (t == null || t.KnownCount >= Meanings) return null;
            var rng = w.Random.Get("language");
            int n = 0, pick = -1;
            bool heard = false;
            for (int m = 0; m < Meanings; m++)
            {
                if (t.Knows((Meaning)m) || (heard && t.Heard[m] == 0)) continue;
                if (!heard && t.Heard[m] > 0) { heard = true; n = 0; }
                n++;
                if (rng.Range(0, n) == 0) pick = m;
            }
            Learn(w, t, (Meaning)pick);
            return "\"" + t.Words[pick] + "\" means " + MeaningNames[pick];
        }

        private static Faction LeastLiked(World w, Faction f)
        {
            Faction worst = null;
            foreach (var o in w.Factions.All)
                if (o != f && o.Known && (worst == null || w.Factions.Bond(f.Id, o.Id).Standing < w.Factions.Bond(f.Id, worst.Id).Standing)) worst = o;
            return worst;
        }

        private bool Gather(World w, Faction f, float x, float z)
        {
            var a = w.Agents;
            _gatherX = TerrainGrid.Clamp(x, -w.HalfSizeX + 1f, w.HalfSizeX - 1f);
            _gatherZ = TerrainGrid.Clamp(z, -w.HalfSizeZ + 1f, w.HalfSizeZ - 1f);
            _gather.Clear();
            for (int k = 0; k < GatherMost; k++)
            {
                GatherSpot(k, out float sx, out float sz);
                if (w.Terrain.IsWater(sx, sz)) return false;
            }
            var near = new List<KeyValuePair<float, int>>();
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile || FactionOf(w, a.Id[i]) != f.Id || !TimeToSpare(w, i)) continue;
                float dx = a.PosX[i] - _gatherX, dz = a.PosZ[i] - _gatherZ;
                near.Add(new KeyValuePair<float, int>(dx * dx + dz * dz, a.Id[i]));
            }
            near.Sort((p, q) => p.Key != q.Key ? p.Key.CompareTo(q.Key) : p.Value.CompareTo(q.Value));
            for (int k = 0; k < near.Count && k < GatherMost; k++) _gather.Add(near[k].Value);
            _gatherFaction = f.Id;
            _gatherLeft = _gather.Count > 0 ? GatherSeconds : 0f;
            return _gather.Count > 0;
        }

        /// <summary>A frog that is not riding, racing, in need, upset or wanted somewhere else.</summary>
        public static bool TimeToSpare(World w, int i)
        {
            var a = w.Agents;
            return a.RidePart[i] == 0 && a.Hunger[i] < 0.6f && a.Thirst[i] < 0.6f && a.Stress[i] < 0.6f && a.Id[i] != w.Derby.RacingId
                && !w.CalledTo(a.Id[i], out _, out _, out _, out _);
        }

        private void GatherSpot(int k, out float x, out float z)
        {
            double ang = 2.0 * Math.PI * k / GatherMost;
            x = _gatherX + 0.5f * (float)Math.Sin(ang);
            z = _gatherZ + 0.5f * (float)Math.Cos(ang);
        }

        /// <summary>Where a frog the player called should sit, looking out at the front glass. False for everyone else.</summary>
        public bool PlaceFor(int frogId, out float x, out float z, out float lookX, out float lookZ)
        {
            x = z = lookX = lookZ = 0f;
            int k = _gather.Count > 0 ? _gather.IndexOf(frogId) : -1;
            if (k < 0) return false;
            GatherSpot(k, out x, out z);
            lookX = x; lookZ = z - 5f;
            return true;
        }
    }

    /// <summary>Runs the frogs' languages once a second (only does anything from stage 4 of an awakened tank).</summary>
    public sealed class LanguageSystem : ISimSystem
    {
        public string Name => "Language";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => world.Language.Step(world, dt);
    }
}
