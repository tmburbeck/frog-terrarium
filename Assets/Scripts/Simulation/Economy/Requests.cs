using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What a request asks for. Never reorder: saves store the number.</summary>
    public enum RequestKind : byte
    {
        /// <summary>Welcome this many visitors.</summary>
        Visitors = 0,
        /// <summary>Frogs finish this many playground rides.</summary>
        Rides = 1,
        /// <summary>Have this many frogs riding at the same time.</summary>
        Crowd = 2,
        /// <summary>Bands and rec room games finish this many songs or matches.</summary>
        Shows = 3,
        /// <summary>Raise this many froglets (eggs that hatch and leave the water).</summary>
        Froglets = 4,
        /// <summary>Raise a frog showing a mutation (A) to adulthood.</summary>
        Mutant = 5,
        /// <summary>Finish this many buyers' orders.</summary>
        Orders = 6,
        /// <summary>Keep tank health at 80 or more for this many minutes in a row.</summary>
        Healthy = 7,
        /// <summary>Have this many building parts in the tank.</summary>
        Decorate = 8,
        /// <summary>Keep this many different species in the tank.</summary>
        Variety = 9,
        /// <summary>A passing visitor wants to see a species (A below 100), a mutation (A - 100), or in an awakened tank an outfit or a frog-made piece.</summary>
        Wish = 10,
        /// <summary>Have this many pieces of a landmark theme set (A, see <see cref="ThemeSets"/>) in the tank.</summary>
        Landmarks = 11,
        // Alternative reality (from save version 66): only asked in an awakened tank.
        /// <summary>See a frog leap.</summary>
        Leap = 12,
        /// <summary>Raise this many froglets with the Spark.</summary>
        SparkedFroglet = 13,
        /// <summary>The frogs make this many things, art or clothes.</summary>
        FrogMade = 14,
        /// <summary>Hold a fashion show that wins <see cref="RequestBoard.ShowStars"/> stars.</summary>
        FashionShow = 15,
        // From save version 71: the later stages of Alternative reality.
        /// <summary>Settle a feud between two factions.</summary>
        SettleFeud = 16,
        /// <summary>Learn this many words of the frogs' languages.</summary>
        LearnWords = 17,
        /// <summary>The frogs finish this many buildings.</summary>
        FrogBuilt = 18,
    }

    /// <summary>One request: what is asked, how far along it is, and what it pays. Saved from version 17.</summary>
    public sealed class Request
    {
        public int Id;
        public RequestKind Kind;
        /// <summary>A species, mutation or other detail, depending on the kind.</summary>
        public byte A;
        public int Target;
        public float Progress;
        /// <summary>The real day it was asked (days since 1 January 2000).</summary>
        public int Day;
        /// <summary>The week's big request.</summary>
        public bool Weekly;
        /// <summary>A live visitor wish, which ends at <see cref="Deadline"/> (simulation seconds).</summary>
        public bool Live;
        public double Deadline;
        public float Reward;
        public int Xp;
        public byte Research;
        /// <summary>Who is asking ("Grandpa Joe").</summary>
        public string Giver = "";

        public float Share => Target <= 0 ? 1f : Math.Min(1f, Progress / Target);

        /// <summary>Whether A names something that exists (for reading saves).</summary>
        public bool DetailsFit
        {
            get
            {
                switch (Kind)
                {
                    case RequestKind.Mutant: return A < Mutations.Count;
                    case RequestKind.Landmarks: return A < ThemeSets.Count;
                    case RequestKind.Wish:
                        if (A >= RequestBoard.WishArt) return A - RequestBoard.WishArt < CultureState.Forms;
                        if (A >= RequestBoard.WishOutfit) return A - RequestBoard.WishOutfit < CultureState.Wearables;
                        return A >= 100 ? A - 100 < Mutations.Count : A < SpeciesCatalog.Frogs.Length;
                    default: return true;
                }
            }
        }

        /// <summary>True for requests only an awakened tank gets.</summary>
        public bool NeedsAwakening => Kind >= RequestKind.Leap || (Kind == RequestKind.Wish && A >= RequestBoard.WishOutfit);

        /// <summary>What it asks, in plain words.</summary>
        public string Describe()
        {
            switch (Kind)
            {
                case RequestKind.Visitors: return "Welcome " + Target + " visitors";
                case RequestKind.Rides: return "Frogs finish " + Target + " playground rides";
                case RequestKind.Crowd: return "Have " + Target + " frogs on playground pieces at the same time";
                case RequestKind.Shows: return "Bands and games finish " + Target + (Target == 1 ? " song or match" : " songs or matches");
                case RequestKind.Froglets: return "Raise " + Target + " froglets (eggs that hatch and leave the water)";
                case RequestKind.Mutant: return "Raise a frog with " + Mutations.Info((Mutation)A).Name.ToLowerInvariant() + " to adulthood";
                case RequestKind.Orders: return "Finish " + Target + (Target == 1 ? " buyer's order" : " buyers' orders");
                case RequestKind.Healthy: return "Keep tank health at " + RequestBoard.HealthyScore + " or more for " + Target + " minutes in a row";
                case RequestKind.Decorate: return "Have " + Target + " building parts in the tank";
                case RequestKind.Variety: return "Keep " + Target + " different species in the tank";
                case RequestKind.Wish: return "wants to see " + RequestBoard.WishName(A);
                case RequestKind.Landmarks:
                    return "Build a corner of the " + (A < ThemeSets.Count ? ThemeSets.All[A].Name : "landmarks") + ": have " + Target + " of its pieces in the tank";
                case RequestKind.Leap: return "See a frog leap and get the Spark";
                case RequestKind.SparkedFroglet: return "Raise " + (Target == 1 ? "a froglet" : Target + " froglets") + " with the Spark";
                case RequestKind.FrogMade: return "Have your frogs make " + Target + " things, art or clothes";
                case RequestKind.FashionShow: return "Hold a frog fashion show that wins " + RequestBoard.ShowStars + " stars";
                case RequestKind.SettleFeud: return "Settle a feud between two frog factions";
                case RequestKind.LearnWords: return "Learn " + Target + " words of frog";
                case RequestKind.FrogBuilt: return "Have your frogs finish " + (Target == 1 ? "a building of their own" : Target + " buildings of their own");
                default: return "Something odd";
            }
        }

        /// <summary>What it pays, in plain words ("$40, 40 Mastery, 1 research point").</summary>
        public string RewardText()
        {
            string s = Economy.Format(Reward) + ", " + Xp + " Mastery";
            if (Research > 0) s += ", " + Research + (Research == 1 ? " research point" : " research points");
            if (Live) s += ", reputation";
            return s;
        }
    }

    /// <summary>
    /// Daily requests (Phase 6, part 2): bonus money without chores. Three small requests arrive
    /// each real day, asked by regulars, visitors and buyers. They are made on this computer from
    /// the save (its "Requests" random stream), always pick from what the tank has unlocked, and
    /// lean toward the tank's build. Unfinished ones stay for 3 days, so a player who skips a few
    /// days loses nothing. One free reroll a day. One bigger request a week. Now and then a passing
    /// visitor makes a live wish ("a blue frog!") that lasts a few minutes and pays a tip.
    ///
    /// Requests only come in money mode; rewards are money, Mastery and sometimes research. The
    /// game tells the board today's date (<see cref="Today"/>); the simulation never reads the
    /// clock itself. Saved from version 17.
    /// </summary>
    public sealed class RequestBoard
    {
        public const int PerDay = 3;
        /// <summary>Requests stay this many days.</summary>
        public const int StackDays = 3;
        public const int HealthyScore = 80;
        public const int XpPerRequest = 40, XpPerWeekly = 150, XpPerWish = 15;
        /// <summary>A live wish lasts this long (simulation seconds), and a new one comes this often.</summary>
        public const float WishSeconds = 300f, WishEveryMin = 480f, WishEveryMax = 900f;
        public const float WishReputation = 2f;
        /// <summary>Wishes from here on ask for a frog in an outfit (+ the outfit - 1), and then for a frog-made piece (+ its form).</summary>
        public const byte WishOutfit = 200, WishArt = 210;
        /// <summary>How often a wish in the culture stage is a researcher's.</summary>
        public const float ResearcherShare = 0.6f;
        /// <summary>The stars a requested fashion show needs.</summary>
        public const int ShowStars = 2;

        public readonly List<Request> Open = new List<Request>();
        /// <summary>The last day requests were handed out for (0 = never). Saved.</summary>
        public int LastDay;
        /// <summary>The day the free reroll was last used. Saved.</summary>
        public int RerollDay;
        /// <summary>The week the weekly request belongs to. Saved.</summary>
        public int Week;
        public int NextId = 1;
        /// <summary>Seconds until the next live wish may come. Saved.</summary>
        public float WishTimer = 240f;
        /// <summary>Requests finished so far. Saved.</summary>
        public int Completed;

        /// <summary>Today's date (days since 1 January 2000), set by the game. 0 = not known yet, so nothing new is handed out. Not saved.</summary>
        public int Today;

        /// <summary>Days since 1 January 2000 for a date.</summary>
        public static int DayNumber(DateTime date) => (int)(date.Date - new DateTime(2000, 1, 1)).TotalDays;

        public static readonly string[] Givers =
        {
            "Grandpa Joe", "The school science club", "Your neighbour Priya", "A frog vlogger", "The pet shop next door",
            "Mrs Okafor", "A nature photographer", "Little Sam", "The garden centre", "A retired zookeeper",
        };

        public bool RerollUsedToday => Today > 0 && RerollDay == Today;
        public Request LiveWish => Open.Find(r => r.Live);
        public Request WeeklyRequest => Open.Find(r => r.Weekly);
        public int CountOpen => Open.Count;

        // ------------------------------------------------------------------ handing out

        /// <summary>
        /// Hands out the requests due since the last visit (three a day, for up to 3 days back) and
        /// the week's big one, and drops requests older than 3 days. Does nothing in the sandbox or
        /// before the game has told the board the date.
        /// </summary>
        public void Refresh(World world)
        {
            if (!world.Economy.Enabled || Today <= 0) return;
            Open.RemoveAll(r => !r.Live && !r.Weekly && r.Day + StackDays <= Today);
            if (Today > LastDay)
            {
                // A new game (or one from before requests) starts with today's; after a break, up to 3 days' worth.
                int first = LastDay == 0 ? Today : Math.Max(Today - StackDays + 1, LastDay + 1);
                var rng = world.Random.Get("Requests");
                for (int day = first; day <= Today; day++)
                    for (int k = 0; k < PerDay; k++)
                    {
                        var r = Make(world, rng, day, false, RequestKind.Wish);
                        if (r != null) Open.Add(r);
                    }
                LastDay = Today;
            }
            int week = Today / 7;
            if (week != Week)
            {
                Open.RemoveAll(r => r.Weekly);
                var r = Make(world, world.Random.Get("Requests"), Today, true, RequestKind.Wish);
                if (r != null) Open.Add(r);
                Week = week;
            }
        }

        /// <summary>Swaps a daily request for a different one, once a day. Returns false and why if it cannot.</summary>
        public bool Reroll(World world, int id, out string why)
        {
            why = "";
            var old = Open.Find(r => r.Id == id);
            if (old == null || old.Live) { why = "That request is gone."; return false; }
            if (old.Weekly) { why = "The weekly request can't be swapped."; return false; }
            if (Today <= 0) { why = "The date is not known yet."; return false; }
            if (RerollUsedToday) { why = "You've used today's free swap. You get another tomorrow."; return false; }
            var fresh = Make(world, world.Random.Get("Requests"), old.Day, false, old.Kind);
            if (fresh == null) { why = "There's nothing else to ask for right now."; return false; }
            Open[Open.IndexOf(old)] = fresh;
            RerollDay = Today;
            return true;
        }

        /// <summary>The kinds this tank can be asked for now.</summary>
        public static List<RequestKind> Possible(World world, bool weekly)
        {
            var list = new List<RequestKind> { RequestKind.Visitors, RequestKind.Orders, RequestKind.Healthy };
            var pieces = world.Parts.PlayPieces;
            if (pieces.Count > 0) list.Add(RequestKind.Rides);
            bool shows = false;
            foreach (var p in pieces) if (Playground.InfoOf(p.Kind)?.Spots != null) shows = true;
            if (shows) list.Add(RequestKind.Shows);
            if (world.BreedingEnabled && world.FrogCount() >= 2) list.Add(RequestKind.Froglets);
            if (weekly) return list;
            if (world.Awakening.On)
            {
                AwakeningState.CountSparked(world, out int grown, out int sparked);
                if (sparked < grown) list.Add(RequestKind.Leap);
                if (sparked > 0 && world.BreedingEnabled && world.FrogCount() >= 2) list.Add(RequestKind.SparkedFroglet);
                if (CultureState.Active(world)) list.Add(RequestKind.FrogMade);
                if (CultureState.Active(world) && world.Culture.Dressed.Count >= CultureState.Models) list.Add(RequestKind.FashionShow);
                if (FactionState.Active(world) && world.Factions.Bonds.Exists(b => b.Feud)) list.Add(RequestKind.SettleFeud);
                if (LanguageState.Active(world) && world.Language.UnknownWords >= 8) list.Add(RequestKind.LearnWords);
                if (TechState.Active(world) && world.Tech.CanBuildMore(world)) list.Add(RequestKind.FrogBuilt);
            }
            if (pieces.Count >= 2) list.Add(RequestKind.Crowd);
            if (world.DiscoveredMutations != 0) list.Add(RequestKind.Mutant);
            if (world.Parts.Count + 3 <= PartStore.MaxParts) list.Add(RequestKind.Decorate);
            if (SpeciesPresent(world) < UnlockedSpecies(world)) list.Add(RequestKind.Variety);
            if (world.Parts.Count + 2 <= PartStore.MaxParts && LandmarkSets(world).Count > 0) list.Add(RequestKind.Landmarks);
            return list;
        }

        /// <summary>The kinds each school likes to be asked for: requests lean toward the tank's build.</summary>
        private static readonly RequestKind[][] SchoolKinds =
        {
            new[] { RequestKind.Visitors, RequestKind.Decorate, RequestKind.Variety, RequestKind.Landmarks, RequestKind.FashionShow, RequestKind.SettleFeud }, // Showroom
            new[] { RequestKind.Mutant, RequestKind.Froglets, RequestKind.Variety, RequestKind.SparkedFroglet }, // Breeder's Lab
            new[] { RequestKind.Healthy, RequestKind.Froglets, RequestKind.FrogMade, RequestKind.LearnWords }, // Wild Habitat
            new[] { RequestKind.Rides, RequestKind.Crowd, RequestKind.Shows, RequestKind.FashionShow, RequestKind.FrogMade }, // Funhouse
            new[] { RequestKind.Healthy, RequestKind.Orders, RequestKind.FrogMade, RequestKind.FrogBuilt }, // Clockwork
            new[] { RequestKind.Mutant, RequestKind.Orders, RequestKind.Visitors, RequestKind.Leap }, // Chaos
        };

        /// <summary>How likely a kind is for this tank: 2, plus 3 for its main school and 1 for its second.</summary>
        public static int Weight(World world, RequestKind kind)
        {
            int first = -1, second = -1, firstN = 0, secondN = 0;
            for (int s = 0; s < TankBuild.SchoolCount; s++)
            {
                int c = world.Build.InSchool((BuildSchool)s);
                if (c > firstN) { second = first; secondN = firstN; first = s; firstN = c; }
                else if (c > secondN) { second = s; secondN = c; }
            }
            int w = 2;
            if (first >= 0 && Array.IndexOf(SchoolKinds[first], kind) >= 0) w += 3;
            if (second >= 0 && Array.IndexOf(SchoolKinds[second], kind) >= 0) w += 1;
            return w;
        }

        /// <summary>Money a daily request pays: about three minutes of visitor income, at least $25.</summary>
        public static float DailyReward(World world)
        {
            float perMinute = world.Economy.VisitorsPerMinute * EconomySystem.VisitorPays(world);
            return Math.Max(25f, RoundTo5(3f * perMinute));
        }

        private static float RoundTo5(float v) => (float)(5.0 * Math.Round(v / 5.0));

        /// <summary>A new request for a day (null if nothing fits). Avoids <paramref name="avoid"/> and kinds already asked that day when it can.</summary>
        private Request Make(World world, SeededRandom rng, int day, bool weekly, RequestKind avoid)
        {
            var kinds = Possible(world, weekly);
            var taken = new List<RequestKind>();
            foreach (var o in Open) if (o.Day == day && !o.Live && o.Weekly == weekly) taken.Add(o.Kind);
            var choices = kinds.FindAll(k => k != avoid && !taken.Contains(k));
            if (choices.Count == 0) choices = kinds.FindAll(k => k != avoid);
            if (choices.Count == 0) return null;
            int total = 0;
            foreach (var k in choices) total += Weight(world, k);
            int pick = rng.Range(0, total);
            var kind = choices[choices.Count - 1];
            foreach (var k in choices)
            {
                pick -= Weight(world, k);
                if (pick < 0) { kind = k; break; }
            }

            var r = new Request { Id = NextId++, Kind = kind, Day = day, Weekly = weekly, Giver = Givers[rng.Range(0, Givers.Length)] };
            int scale = weekly ? 4 : 1;
            switch (kind)
            {
                case RequestKind.Visitors:
                    r.Target = Clamp((int)Math.Round(world.Economy.VisitorsPerMinute * 12f), 10, 150) * scale;
                    break;
                case RequestKind.Rides: r.Target = rng.Range(5, 16) * scale; break;
                case RequestKind.Crowd: r.Target = rng.Range(2, 4); break;
                case RequestKind.Shows: r.Target = rng.Range(2, 5) * scale; break;
                case RequestKind.Froglets: r.Target = rng.Range(3, 9) * scale; break;
                case RequestKind.Mutant:
                {
                    var found = new List<byte>();
                    for (int m = 0; m < Mutations.Count; m++) if ((world.DiscoveredMutations & (1 << m)) != 0) found.Add((byte)m);
                    r.A = found[rng.Range(0, found.Count)];
                    r.Target = 1;
                    break;
                }
                case RequestKind.Orders: r.Target = weekly ? 3 : rng.Range(1, 3); break;
                case RequestKind.Healthy: r.Target = weekly ? 30 : 10; break;
                case RequestKind.Decorate: r.Target = Math.Min(PartStore.MaxParts, world.Parts.Count + rng.Range(3, 7)); break;
                case RequestKind.Variety: r.Target = SpeciesPresent(world) + 1; break;
                case RequestKind.Landmarks:
                {
                    var sets = LandmarkSets(world);
                    r.A = (byte)sets[rng.Range(0, sets.Count)];
                    r.Target = Math.Min(PartStore.MaxParts, Math.Max(3, ThemeSets.CountIn(world, r.A) + rng.Range(2, 4)));
                    break;
                }
                case RequestKind.SparkedFroglet: r.Target = rng.Range(1, 4); break;
                case RequestKind.FrogMade: r.Target = rng.Range(3, 7); break;
                case RequestKind.LearnWords: r.Target = rng.Range(3, 6); break;
                case RequestKind.FrogBuilt:
                case RequestKind.SettleFeud:
                case RequestKind.Leap:
                case RequestKind.FashionShow: r.Target = 1; break;
            }
            float money = DailyReward(world);
            r.Reward = weekly ? 5f * money : money;
            r.Xp = weekly ? XpPerWeekly : XpPerRequest;
            r.Research = (byte)(weekly ? 2 : kind == RequestKind.Mutant || kind == RequestKind.Froglets || kind == RequestKind.Variety
                || kind == RequestKind.Leap || kind == RequestKind.SparkedFroglet
                || kind == RequestKind.LearnWords || kind == RequestKind.SettleFeud ? 1 : 0);
            return r;
        }

        // ------------------------------------------------------------------ live visitor wishes

        /// <summary>The name of what a wish asks for: "a red-eyed tree frog" or "a frog with teeth".</summary>
        public static string WishName(byte a)
        {
            if (a >= WishArt) return "a frog-made " + CultureState.FormNames[a - WishArt].ToLowerInvariant();
            if (a >= WishOutfit) return "a frog in a " + CultureState.WearNames[a - WishOutfit + 1].ToLowerInvariant();
            if (a >= 100) return "a frog with " + Mutations.Info((Mutation)(a - 100)).Name.ToLowerInvariant();
            return "a " + SpeciesCatalog.FrogOf(a).Name.ToLowerInvariant();
        }

        /// <summary>
        /// Counts down to the next live wish and makes one from things the tank does not show right
        /// now but could (a species it can buy, or a mutation it has seen). Ends wishes that run out.
        /// </summary>
        public void UpdateWishes(World world, float dt)
        {
            var live = LiveWish;
            if (live != null && world.SimTime > live.Deadline) Open.Remove(live);
            if (!world.Economy.Enabled || LiveWish != null) return;
            WishTimer -= dt;
            if (WishTimer > 0f) return;
            var rng = world.Random.Get("Requests");
            WishTimer = rng.Range(WishEveryMin, WishEveryMax);
            if (world.Economy.VisitorsPerMinute <= 0f) return; // nobody is visiting

            var options = new List<byte>();
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++)
                if (world.Economy.SpeciesUnlocked((byte)s) && !WishMet(world, (byte)s)) options.Add((byte)s);
            for (int m = 0; m < Mutations.Count; m++)
                if ((world.DiscoveredMutations & (1 << m)) != 0 && !WishMet(world, (byte)(100 + m))) options.Add((byte)(100 + m));
            // Word gets round about a tank with a culture: many visitors are researchers, with odder wishes.
            bool researcher = false;
            if (CultureState.Active(world) && rng.Chance(ResearcherShare))
            {
                var odd = new List<byte>();
                for (byte k = 0; k < CultureState.Wearables; k++) if (!WishMet(world, (byte)(WishOutfit + k))) odd.Add((byte)(WishOutfit + k));
                for (byte k = 0; k < CultureState.Forms; k++) if (!WishMet(world, (byte)(WishArt + k))) odd.Add((byte)(WishArt + k));
                if (odd.Count > 0) { options = odd; researcher = true; }
            }
            if (options.Count == 0) return;
            var r = new Request
            {
                Id = NextId++, Kind = RequestKind.Wish, A = options[rng.Range(0, options.Count)], Target = 1, Day = Today, Live = true,
                Deadline = world.SimTime + WishSeconds, Giver = researcher ? "A researcher" : "A visitor",
                Reward = Math.Max(10f, RoundTo5(DailyReward(world) * (researcher ? 0.6f : 0.4f))), Xp = XpPerWish,
            };
            Open.Add(r);
            world.Announce(r.Giver + " wants to see " + WishName(r.A) + "! Show one within 5 minutes for a tip (Requests).");
        }

        /// <summary>True if a grown-enough frog (froglet or older) in the tank fits a wish.</summary>
        public static bool WishMet(World world, byte a)
        {
            if (a >= WishArt) return world.Culture.AnyPieceOf(world, (ArtForm)(a - WishArt));
            if (a >= WishOutfit) return world.Culture.AnyoneWears(world, (Wearable)(a - WishOutfit + 1));
            var ag = world.Agents;
            for (int i = 0; i < ag.Count; i++)
            {
                if (!ag.IsLandFrog(i)) continue;
                if (a >= 100 ? Mutations.Shows(ag.Genes[i].Visible, (Mutation)(a - 100)) : ag.Species[i] == a) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ progress

        /// <summary>Counts something that happened toward every open request of that kind.</summary>
        public void Note(World world, RequestKind kind, float amount = 1f)
        {
            if (Open.Count == 0 || !world.Economy.Enabled) return;
            for (int k = Open.Count - 1; k >= 0; k--)
            {
                var r = Open[k];
                if (r.Kind != kind) continue;
                r.Progress += amount;
                if (r.Progress >= r.Target) Complete(world, r);
            }
        }

        /// <summary>A frog just grew up: counts for requests to raise a frog with a mutation.</summary>
        public void NoteGrownUp(World world, int i)
        {
            if (Open.Count == 0 || !world.Economy.Enabled) return;
            ushort shows = world.Agents.Genes[i].Visible;
            for (int k = Open.Count - 1; k >= 0; k--)
            {
                var r = Open[k];
                if (r.Kind == RequestKind.Mutant && Mutations.Shows(shows, (Mutation)r.A)) { r.Progress = r.Target; Complete(world, r); }
            }
        }

        /// <summary>Checks the requests that depend on how the tank is right now (once a second).</summary>
        public void CheckConditions(World world)
        {
            if (Open.Count == 0 || !world.Economy.Enabled) return;
            int riders = -1, species = -1;
            for (int k = Open.Count - 1; k >= 0; k--)
            {
                var r = Open[k];
                switch (r.Kind)
                {
                    case RequestKind.Crowd:
                        if (riders < 0) riders = EconomySystem.Riders(world);
                        r.Progress = Math.Max(r.Progress, riders);
                        break;
                    case RequestKind.Decorate: r.Progress = world.Parts.Count; break;
                    case RequestKind.Variety:
                        if (species < 0) species = SpeciesPresent(world);
                        r.Progress = species;
                        break;
                    case RequestKind.Wish: r.Progress = WishMet(world, r.A) ? 1f : 0f; break;
                    case RequestKind.Landmarks: r.Progress = ThemeSets.CountIn(world, r.A); break;
                    default: continue;
                }
                if (r.Progress >= r.Target) Complete(world, r);
            }
        }

        /// <summary>One minute's health check for "keep the tank healthy" requests.</summary>
        public void HealthMinute(World world, int score)
        {
            for (int k = Open.Count - 1; k >= 0; k--)
            {
                var r = Open[k];
                if (r.Kind != RequestKind.Healthy) continue;
                r.Progress = score >= HealthyScore ? r.Progress + 1f : 0f;
                if (r.Progress >= r.Target) Complete(world, r);
            }
        }

        public bool HasOpen(RequestKind kind) => Open.Exists(r => r.Kind == kind);

        /// <summary>Pays a finished request and takes it off the board.</summary>
        public void Complete(World world, Request r)
        {
            if (!Open.Remove(r)) return;
            Completed++;
            world.Economy.Earn(r.Reward);
            world.Economy.AddResearchPoints(r.Research);
            if (r.Live) world.Economy.Reputation = Math.Min(100f, world.Economy.Reputation + WishReputation);
            world.Build.AddXp(world, r.Xp);
            string what = r.Live ? "The" + r.Giver.Substring(1) + " loved " + WishName(r.A).Substring(2) : (r.Weekly ? "Weekly request done: " : "Request done: ") + r.Describe();
            world.Announce(what + "! " + r.Giver + " gave you " + Economy.Format(r.Reward) + ".");
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>The landmark sets a request may ask for: those whose research is done.</summary>
        public static List<int> LandmarkSets(World world)
        {
            var list = new List<int>();
            for (int s = 0; s < ThemeSets.Count; s++)
                if (world.Economy.Enabled && world.Economy.Has(ThemeSets.All[s].Research)) list.Add(s);
            return list;
        }

        /// <summary>How many species have a froglet or older in the tank.</summary>
        public static int SpeciesPresent(World world)
        {
            var a = world.Agents;
            int bits = 0;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) bits |= 1 << a.Species[i];
            return TankBuild.Bits((ulong)bits);
        }

        public static int UnlockedSpecies(World world)
        {
            int n = 0;
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) if (world.Economy.SpeciesUnlocked((byte)s)) n++;
            return n;
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }

    /// <summary>
    /// Requests, once a second: hands out new ones when the day changes, checks the ones that
    /// depend on how the tank is right now, counts healthy minutes, and runs live visitor wishes.
    /// </summary>
    public sealed class RequestSystem : ISimSystem
    {
        public string Name => "Requests";
        public int TicksPerSecond => 1;

        private long _minute = long.MinValue;

        public void Tick(World world, float dt)
        {
            var board = world.Requests;
            board.Refresh(world);
            board.UpdateWishes(world, dt);
            board.CheckConditions(world);
            long minute = (long)(world.SimTime / 60.0);
            if (_minute == long.MinValue) _minute = minute;
            if (minute != _minute)
            {
                _minute = minute;
                if (board.HasOpen(RequestKind.Healthy) && world.Economy.Enabled) board.HealthMinute(world, TankHealth.Compute(world).Score);
            }
        }
    }
}
