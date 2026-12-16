using System;
using System.Collections.Generic;
using System.Text;

namespace FrogTerrarium.Simulation
{
    /// <summary>What a highlight ping is about.</summary>
    public enum HighlightKind : byte
    {
        FirstRide,
        Show,
        NewMutation,
        NewHybrid,
        Squabble,
        Escape,
        NewStar,
        /// <summary>Alternative reality: a frog got the Spark.</summary>
        Leap,
        /// <summary>Alternative reality: sparked frogs gathering in a circle at night.</summary>
        NightCircle,
    }

    /// <summary>A rare moment worth flying the camera to. Lasts a minute; not saved.</summary>
    public sealed class Highlight
    {
        public int Id;
        public HighlightKind Kind;
        public string Text = "";
        public float X, Z;
        /// <summary>The frog it is about (0 for none), so the camera can follow it.</summary>
        public int FrogId;
        public double Time;
        public bool Watched;
    }

    /// <summary>The two-option events that turn up now and then. Never reorder: saves store the number.</summary>
    public enum ChoiceKind : byte
    {
        StrayFrog = 0,
        RivalSpy = 1,
        PowerFlicker = 2,
        TappingKid = 3,
        WrongDelivery = 4,
        Journalist = 5,
    }

    /// <summary>A choice waiting for the player. Saved from version 18.</summary>
    public sealed class Choice
    {
        public ChoiceKind Kind;
        /// <summary>A detail: the stray frog's species.</summary>
        public byte A;
        /// <summary>When it goes away unanswered (simulation seconds).</summary>
        public double Expires;

        public string Title
        {
            get
            {
                switch (Kind)
                {
                    case ChoiceKind.StrayFrog: return "A frog at the glass";
                    case ChoiceKind.RivalSpy: return "A spy from the rival chain";
                    case ChoiceKind.PowerFlicker: return "The lights flicker";
                    case ChoiceKind.TappingKid: return "A kid tapping on the glass";
                    case ChoiceKind.WrongDelivery: return "A wrong delivery";
                    default: return "The local paper";
                }
            }
        }

        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case ChoiceKind.StrayFrog: return "A stray " + SpeciesCatalog.FrogOf(A).Name.ToLowerInvariant() + " is pressed against the glass from outside. Nobody knows where it came from.";
                    case ChoiceKind.RivalSpy: return "Someone in a shiny rival-chain jacket is taking notes on your tank.";
                    case ChoiceKind.PowerFlicker: return "The power flickers. It might go out for a bit and let the tank cool down.";
                    case ChoiceKind.TappingKid: return "A delighted kid is tapping on the glass. The parents look ready to tip.";
                    case ChoiceKind.WrongDelivery: return "A van dropped off " + MomentBoard.DeliveryCrickets + " crickets meant for another shop.";
                    default: return "A reporter wants a photo of your star frog for the front page.";
                }
            }
        }

        /// <summary>The two buttons.</summary>
        public string Option(int which)
        {
            switch (Kind)
            {
                case ChoiceKind.StrayFrog: return which == 0 ? "Let it in" : "Take it to a shelter";
                case ChoiceKind.RivalSpy: return which == 0 ? "Chase them off" : "Give them a tour";
                case ChoiceKind.PowerFlicker: return which == 0 ? "Buy a battery (" + Economy.Format(MomentBoard.BatteryCost) + ")" : "Risk it";
                case ChoiceKind.TappingKid: return which == 0 ? "Let them watch" : "Ask them to stop";
                case ChoiceKind.WrongDelivery: return which == 0 ? "Keep them" : "Send them back";
                default: return which == 0 ? "Pose the star" : "Not today";
            }
        }

        /// <summary>What an option does, in plain words.</summary>
        public string Hint(int which)
        {
            switch (Kind)
            {
                case ChoiceKind.StrayFrog: return which == 0 ? "A free grown frog. It might carry a hidden mutation." : "+2 reputation.";
                case ChoiceKind.RivalSpy: return which == 0 ? "+2 reputation with your regulars." : "They buy a poster ($30), then post a sneaky review (-3 reputation).";
                case ChoiceKind.PowerFlicker: return which == 0 ? "Nothing happens." : "Half the time the tank cools by 3 °C.";
                case ChoiceKind.TappingKid: return which == 0 ? "A $15 tip, but the frogs get a little stressed." : "+1 reputation.";
                case ChoiceKind.WrongDelivery: return which == 0 ? "Free crickets for the frogs." : "+2 reputation.";
                default: return which == 0 ? "+5 reputation, but the star gets stressed." : "Nothing happens.";
            }
        }
    }

    /// <summary>What one frog has done, for named star frogs. Saved from version 18.</summary>
    public sealed class FrogRecord
    {
        public int Id;
        public int Rides, Shows, Children, Discoveries, Wins, Escapes;
        /// <summary>When it became a star (simulation seconds), or a negative number if it is not one.</summary>
        public double StarSince = -1.0;

        public bool IsStar => StarSince >= 0.0;

        /// <summary>How notable it is: a star at <see cref="MomentBoard.StarScore"/>.</summary>
        public int Score => Rides + 3 * Shows + 2 * Children + 10 * Discoveries + 2 * Wins + 3 * Escapes;

        /// <summary>A title from what it does most: "the Slide Champion".</summary>
        public string Title
        {
            get
            {
                int best = Rides, which = 0;
                if (3 * Shows > best) { best = 3 * Shows; which = 1; }
                if (2 * Children > best) { best = 2 * Children; which = 2; }
                if (10 * Discoveries > best) { best = 10 * Discoveries; which = 3; }
                if (2 * Wins > best) { best = 2 * Wins; which = 4; }
                if (3 * Escapes > best) { which = 5; }
                switch (which)
                {
                    case 0: return "the Thrill Seeker";
                    case 1: return "the Rock Star";
                    case 2: return "the Proud Parent";
                    case 3: return "the Mutant Marvel";
                    case 4: return "the Turf Boss";
                    default: return "the Escape Artist";
                }
            }
        }

        /// <summary>A short life log: "rode the playground 12 times, played 4 shows, raised 9 froglets".</summary>
        public string Log
        {
            get
            {
                var parts = new List<string>();
                if (Rides > 0) parts.Add("rode the playground " + Times(Rides));
                if (Shows > 0) parts.Add("played " + Shows + (Shows == 1 ? " show" : " shows"));
                if (Children > 0) parts.Add("raised " + Children + (Children == 1 ? " froglet" : " froglets"));
                if (Discoveries > 0) parts.Add("was born with a brand-new mutation");
                if (Wins > 0) parts.Add("won " + Wins + (Wins == 1 ? " territory fight" : " territory fights"));
                if (Escapes > 0) parts.Add("escaped " + Times(Escapes));
                return parts.Count == 0 ? "has not done much yet" : string.Join(", ", parts);
            }
        }

        private static string Times(int n) => n == 1 ? "once" : n == 2 ? "twice" : n + " times";
    }

    /// <summary>
    /// Play moments (Phase 6, part 3): short, optional things that are fun on their own and pay a
    /// little. None of them is needed to keep frogs alive.
    ///
    /// * Highlight pings: rare moments (a first ride, a show, a new mutation, a squabble, an escape,
    ///   a new star) offer to fly the camera there; watching gives a little Mastery.
    /// * Choice events: about every 10 minutes in money mode, a two-option card with real effects.
    ///   Every answer is remembered (<see cref="Marks"/>) for the story to come.
    /// * Named star frogs: frogs that do notable things become stars with a title and a life log.
    ///   The player can pick a favourite, and visitors come to see it.
    /// * Shows: put on a show (playground race or band gig) for a few minutes; visitors pay extra,
    ///   more with the Funhouse school.
    /// * The photo album's collection page reads <see cref="SpeciesSeen"/>.
    ///
    /// Saved from version 18, except highlights.
    /// </summary>
    public sealed class MomentBoard
    {
        public const float HighlightSeconds = 60f;
        public const int MaxHighlights = 5;
        public const int XpPerWatch = 5;
        /// <summary>The same kind of highlight comes at most this often.</summary>
        public const float SameKindGap = 30f;

        public const float ChoiceEveryMin = 540f, ChoiceEveryMax = 780f, ChoiceWaits = 180f;
        public const float BatteryCost = 40f, SpyPoster = 30f, KidTip = 15f;
        public const int DeliveryCrickets = 30;

        public const int StarScore = 30;
        public const int MaxHallOfFame = 12;
        /// <summary>Extra visitors while the player's favourite frog is in the tank.</summary>
        public const float FavouriteVisitors = 0.05f;

        public const float ShowSeconds = 180f, ShowCooldown = 600f, ShowCost = 20f;
        /// <summary>Extra visitors and extra pay per visitor during a show (before the Funhouse bonus).</summary>
        public const float ShowVisitors = 0.5f, ShowTicket = 0.5f;

        // ---------------------------------------------------------------- highlights (not saved)

        public readonly List<Highlight> Highlights = new List<Highlight>();
        private int _nextHighlight = 1;
        private readonly double[] _lastOfKind = { -1e9, -1e9, -1e9, -1e9, -1e9, -1e9, -1e9, -1e9, -1e9 };
        private readonly HashSet<int> _riddenPieces = new HashSet<int>();
        private int _showsBefore;

        /// <summary>Adds a highlight ping, unless one of the same kind came very recently.</summary>
        public Highlight Ping(World world, HighlightKind kind, string text, float x, float z, int frogId = 0)
        {
            if (world.SimTime - _lastOfKind[(int)kind] < SameKindGap) return null;
            _lastOfKind[(int)kind] = world.SimTime;
            var h = new Highlight { Id = _nextHighlight++, Kind = kind, Text = text, X = x, Z = z, FrogId = frogId, Time = world.SimTime };
            Highlights.Add(h);
            while (Highlights.Count > MaxHighlights) Highlights.RemoveAt(0);
            return h;
        }

        /// <summary>The player flew the camera to a highlight: a little Mastery, once.</summary>
        public bool Watch(World world, int id)
        {
            var h = Highlights.Find(x => x.Id == id);
            if (h == null || h.Watched) return false;
            h.Watched = true;
            world.Build.AddXp(world, XpPerWatch);
            return true;
        }

        public void Dismiss(int id) => Highlights.RemoveAll(x => x.Id == id);

        /// <summary>A frog finished a ride: counts for its record, and the first ride on each piece is a highlight.</summary>
        public void NoteRide(World world, int i, PlacedPart p)
        {
            var a = world.Agents;
            RecordOf(world, a.Id[i]).Rides++;
            if (_riddenPieces.Add(p.Id) && Playground.InfoOf(p.Kind)?.Spots == null)
                Ping(world, HighlightKind.FirstRide, SpeciesCatalog.FrogName(a.Id[i]) + " took the first ride on the " + p.Info.Name.ToLowerInvariant() + "!",
                     p.X, p.Z, a.Id[i]);
            CheckStar(world, a.Id[i], a.PosX[i], a.PosZ[i]);
        }

        /// <summary>A frog played in a band or a match that just finished.</summary>
        public void NoteShowPlayed(World world, int i)
        {
            var a = world.Agents;
            RecordOf(world, a.Id[i]).Shows++;
            CheckStar(world, a.Id[i], a.PosX[i], a.PosZ[i]);
        }

        /// <summary>Called with the shows going on (x, z pairs): a highlight when one starts.</summary>
        public void NoteShowsOn(World world, List<float> shows)
        {
            int n = shows.Count / 2;
            if (n > _showsBefore) Ping(world, HighlightKind.Show, "A show has started: a band is playing or a match is on!", shows[0], shows[1]);
            _showsBefore = n;
        }

        /// <summary>A froglet left the water: counts for both parents.</summary>
        public void NoteFroglet(World world, int i)
        {
            var a = world.Agents;
            foreach (int parent in new[] { a.MotherId[i], a.FatherId[i] })
            {
                if (parent == 0) continue;
                int p = a.IndexOf(parent);
                if (p < 0) continue;
                RecordOf(world, parent).Children++;
                CheckStar(world, parent, a.PosX[p], a.PosZ[p]);
            }
        }

        /// <summary>A frog was born with a new mutation or as a new hybrid.</summary>
        public void NoteDiscovery(World world, int i, bool hybrid, string text)
        {
            var a = world.Agents;
            RecordOf(world, a.Id[i]).Discoveries++;
            Ping(world, hybrid ? HighlightKind.NewHybrid : HighlightKind.NewMutation, text, a.PosX[i], a.PosZ[i], a.Id[i]);
            CheckStar(world, a.Id[i], a.PosX[i], a.PosZ[i]);
        }

        /// <summary>Two frogs fought over a territory.</summary>
        public void NoteSquabble(World world, int winner, int loser)
        {
            var a = world.Agents;
            RecordOf(world, a.Id[winner]).Wins++;
            Ping(world, HighlightKind.Squabble, SpeciesCatalog.FrogName(a.Id[winner]) + " and " + SpeciesCatalog.FrogName(a.Id[loser])
                 + " are wrestling over a territory!", a.PosX[winner], a.PosZ[winner], a.Id[winner]);
            CheckStar(world, a.Id[winner], a.PosX[winner], a.PosZ[winner]);
        }

        /// <summary>A frog climbed out.</summary>
        public void NoteEscape(World world, int i)
        {
            var a = world.Agents;
            RecordOf(world, a.Id[i]).Escapes++;
            Ping(world, HighlightKind.Escape, SpeciesCatalog.FrogName(a.Id[i]) + " climbed out of the tank!", a.PosX[i], a.PosZ[i]);
        }

        // ---------------------------------------------------------------- star frogs (saved)

        public readonly Dictionary<int, FrogRecord> Records = new Dictionary<int, FrogRecord>();
        /// <summary>The player's favourite frog (0 for none). Saved.</summary>
        public int Favourite;
        /// <summary>Stars that have left the tank: "Bubbles the Rock Star: played 9 shows". Saved, newest last.</summary>
        public readonly List<string> HallOfFame = new List<string>();

        public FrogRecord RecordOf(World world, int id)
        {
            if (!Records.TryGetValue(id, out var r)) { r = new FrogRecord { Id = id }; Records[id] = r; }
            return r;
        }

        /// <summary>The record of a frog, or null if it has done nothing notable yet.</summary>
        public FrogRecord Find(int id) => Records.TryGetValue(id, out var r) ? r : null;

        /// <summary>"Bubbles the Rock Star".</summary>
        public static string StarName(FrogRecord r) => SpeciesCatalog.FrogName(r.Id) + " " + r.Title;

        private void CheckStar(World world, int id, float x, float z)
        {
            var r = RecordOf(world, id);
            if (r.IsStar || r.Score < StarScore) return;
            r.StarSince = world.SimTime;
            world.Announce(StarName(r) + " is a star! (" + r.Log + ")");
            Ping(world, HighlightKind.NewStar, StarName(r) + " is a star!", x, z, id);
        }

        /// <summary>The stars in the tank now, best first.</summary>
        public List<FrogRecord> Stars(World world)
        {
            var list = new List<FrogRecord>();
            foreach (var r in Records.Values) if (r.IsStar && world.Agents.IndexOf(r.Id) >= 0) list.Add(r);
            list.Sort((p, q) => q.Score != p.Score ? q.Score.CompareTo(p.Score) : p.Id.CompareTo(q.Id));
            return list;
        }

        /// <summary>Makes a star the favourite (or clears it with 0). Only stars in the tank can be picked.</summary>
        public bool SetFavourite(World world, int id, out string why)
        {
            why = "";
            if (id == 0) { Favourite = 0; return true; }
            var r = Find(id);
            if (r == null || !r.IsStar) { why = "Only star frogs can be your favourite."; return false; }
            if (world.Agents.IndexOf(id) < 0) { why = "That frog is not in the tank."; return false; }
            Favourite = id;
            return true;
        }

        /// <summary>True if the favourite is in the tank (visitors come to see it).</summary>
        public bool FavouriteHere(World world) => Favourite != 0 && world.Agents.IndexOf(Favourite) >= 0;

        /// <summary>
        /// Tidies records of frogs that are gone (not in the tank and not escaped): stars go into the
        /// hall of fame, the rest are forgotten.
        /// </summary>
        public void Tidy(World world)
        {
            List<int> gone = null;
            foreach (var r in Records.Values)
            {
                if (world.Agents.IndexOf(r.Id) >= 0 || world.Escaped.Exists(e => e.Id == r.Id)) continue;
                (gone ??= new List<int>()).Add(r.Id);
            }
            if (gone == null) return;
            foreach (int id in gone)
            {
                var r = Records[id];
                Records.Remove(id);
                if (!r.IsStar) continue;
                HallOfFame.Add(StarName(r) + ": " + r.Log);
                while (HallOfFame.Count > MaxHallOfFame) HallOfFame.RemoveAt(0);
                if (Favourite == id) Favourite = 0;
            }
        }

        // ---------------------------------------------------------------- choice events (saved)

        /// <summary>The choice waiting for an answer, or null.</summary>
        public Choice Pending;
        /// <summary>Seconds until the next choice may come.</summary>
        public float ChoiceTimer = 300f;
        /// <summary>How often each answer was given: index = kind × 2 + option. Saved, for the story.</summary>
        public readonly int[] Marks = new int[12];

        public int MarkOf(ChoiceKind kind, int option) => Marks[(int)kind * 2 + option];

        /// <summary>Counts down to the next choice and offers one (money mode only). Unanswered ones go away.</summary>
        public void UpdateChoices(World world, float dt)
        {
            if (Pending != null && world.SimTime > Pending.Expires) Pending = null;
            if (!world.Economy.Enabled || Pending != null) return;
            ChoiceTimer -= dt;
            if (ChoiceTimer > 0f) return;
            var rng = world.Random.Get("Moments");
            ChoiceTimer = rng.Range(ChoiceEveryMin, ChoiceEveryMax) * (world.Chaos ? 0.5f : 1f); // Chaos mode: twice as often
            var kinds = new List<ChoiceKind> { ChoiceKind.RivalSpy, ChoiceKind.PowerFlicker, ChoiceKind.TappingKid, ChoiceKind.WrongDelivery };
            if (world.FrogCount() < world.FrogLimit) kinds.Add(ChoiceKind.StrayFrog);
            if (Stars(world).Count > 0) kinds.Add(ChoiceKind.Journalist);
            var c = new Choice { Kind = kinds[rng.Range(0, kinds.Count)], Expires = world.SimTime + ChoiceWaits };
            if (c.Kind == ChoiceKind.StrayFrog)
            {
                var open = new List<byte>();
                for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) if (world.Economy.SpeciesUnlocked((byte)s)) open.Add((byte)s);
                c.A = open[rng.Range(0, open.Count)];
            }
            Pending = c;
        }

        /// <summary>Answers the waiting choice (0 = first button, 1 = second). Returns what happened, or "" if there was no choice.</summary>
        public string Answer(World world, int option)
        {
            var c = Pending;
            if (c == null || option < 0 || option > 1) return "";
            Pending = null;
            Marks[(int)c.Kind * 2 + option]++;
            var eco = world.Economy;
            var rng = world.Random.Get("Moments");
            float pay = world.Chaos ? 2f : 1f; // Chaos mode: events pay double
            switch (c.Kind)
            {
                case ChoiceKind.StrayFrog:
                    if (option == 1) { Reputation(world, 2f); return "The shelter thanks you. (+2 reputation)"; }
                    else
                    {
                        world.FindDryGround(rng, -world.HalfSizeX * 0.3f, world.HalfSizeX * 0.3f, -world.HalfSizeZ * 0.3f, world.HalfSizeZ * 0.3f, out float x, out float z);
                        int i = world.AddFrog(x, z, c.A, rng.Chance(0.5f) ? Sex.Female : Sex.Male);
                        world.Agents.Stress[i] = 0.3f;
                        string extra = "";
                        if (rng.Chance(0.3f))
                        {
                            var g = world.Agents.Genes[i];
                            g.Alleles = Mutations.WithCopies(g.Alleles, (Mutation)rng.Range(0, Mutations.RandomCount), 1);
                            world.Agents.Genes[i] = g;
                            extra = " It looks like it might carry something unusual.";
                        }
                        return SpeciesCatalog.FrogName(world.Agents.Id[i]) + " the stray has moved in." + extra;
                    }
                case ChoiceKind.RivalSpy:
                    if (option == 0) { Reputation(world, 2f); return "Your regulars cheer as the spy leaves. (+2 reputation)"; }
                    eco.Earn(SpyPoster * pay);
                    Reputation(world, -3f);
                    return "They bought a poster and then posted a sneaky review. (+" + Economy.Format(SpyPoster * pay) + ", -3 reputation)";
                case ChoiceKind.PowerFlicker:
                    if (option == 0)
                    {
                        if (!eco.Spend(BatteryCost, "a backup battery", out string why)) { Pending = c; Marks[(int)c.Kind * 2]--; return why; }
                        return "The battery kept everything running.";
                    }
                    if (!rng.Chance(0.5f)) return "Phew: the power held.";
                    var env = world.Environment;
                    for (int k = 0; k < env.Temperature.Length; k++) env.Temperature[k] -= 3f;
                    return "The power went out for a while and the tank cooled by 3 °C. The heaters will catch up.";
                case ChoiceKind.TappingKid:
                    if (option == 1) { Reputation(world, 1f); return "The kid waves goodbye. (+1 reputation)"; }
                    eco.Earn(KidTip * pay);
                    var a = world.Agents;
                    for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) a.Stress[i] = Math.Min(1f, a.Stress[i] + 0.1f);
                    return "The family tipped " + Economy.Format(KidTip * pay) + ", but the frogs are a bit rattled.";
                case ChoiceKind.WrongDelivery:
                    if (option == 1) { Reputation(world, 2f); return "The other shop is very grateful. (+2 reputation)"; }
                    else
                    {
                        int n = 0;
                        for (; n < DeliveryCrickets && world.Agents.Count < World.MaxAgents; n++)
                        {
                            world.FindDryGround(rng, -world.HalfSizeX, world.HalfSizeX, -world.HalfSizeZ, world.HalfSizeZ, out float x, out float z);
                            int i = world.AddInsect(x, z, rng);
                            world.Agents.Age[i] = SpeciesCatalog.Insect.AdultAge;
                        }
                        return n + " free crickets are hopping around the tank.";
                    }
                default:
                    if (option == 1) return "Maybe next time.";
                    var stars = Stars(world);
                    if (stars.Count == 0) return "The star frog is gone, so the reporter left.";
                    int s = world.Agents.IndexOf(stars[0].Id);
                    world.Agents.Stress[s] = Math.Min(1f, world.Agents.Stress[s] + 0.2f);
                    Reputation(world, 5f);
                    return StarName(stars[0]) + " is on the front page! (+5 reputation)";
            }
        }

        private static void Reputation(World world, float change) =>
            world.Economy.Reputation = Math.Max(0f, Math.Min(100f, world.Economy.Reputation + change));

        // ---------------------------------------------------------------- shows (saved)

        /// <summary>When the current show ends and when the next can start (simulation seconds). Saved.</summary>
        public double ShowUntil = -1.0, NextShowAt = -1.0;

        public bool ShowOn(World world) => world.SimTime < ShowUntil;

        /// <summary>Puts on a show: frogs rush to the playground and band, and visitors pay extra for a few minutes.</summary>
        public bool StartShow(World world, out string why)
        {
            why = "";
            if (world.Parts.PlayPieces.Count == 0) { why = "A show needs playground pieces, a band or rec room games."; return false; }
            if (ShowOn(world)) { why = "A show is already on."; return false; }
            if (world.SimTime < NextShowAt)
            {
                why = "The frogs need a rest: the next show can start in " + Math.Ceiling((NextShowAt - world.SimTime) / 60.0) + " min.";
                return false;
            }
            if (!world.Economy.Spend(ShowCost, "putting on a show", out why)) return false;
            ShowUntil = world.SimTime + ShowSeconds;
            NextShowAt = world.SimTime + ShowCooldown;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) a.Play[i] = Math.Max(a.Play[i], 0.9f); // everyone wants to play
            world.Announce("Showtime! Visitors pay extra for the next " + (int)(ShowSeconds / 60f) + " minutes.");
            return true;
        }

        /// <summary>Extra visitors during a show, bigger with Funhouse nodes (0 when no show is on).</summary>
        public float ShowCrowd(World world) => ShowOn(world) ? ShowVisitors * world.Build.Times(BuildStat.PlayAppeal) : 0f;

        // ---------------------------------------------------------------- collection

        /// <summary>Species ever seen grown in this tank, one bit each. Saved.</summary>
        public uint SpeciesSeen;

        public void NoteSpecies(World world)
        {
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) SpeciesSeen |= 1u << a.Species[i];
        }
    }

    /// <summary>Play moments, once a second: highlights age, choices come and go, records are tidied, the collection grows.</summary>
    public sealed class MomentSystem : ISimSystem
    {
        public string Name => "Moments";
        public int TicksPerSecond => 1;

        private float _tidyTimer;

        public void Tick(World world, float dt)
        {
            var m = world.Moments;
            m.Highlights.RemoveAll(h => world.SimTime - h.Time > MomentBoard.HighlightSeconds);
            m.UpdateChoices(world, dt);
            _tidyTimer -= dt;
            if (_tidyTimer <= 0f)
            {
                _tidyTimer = 30f;
                m.Tidy(world);
                m.NoteSpecies(world);
                if (m.Favourite != 0 && world.Agents.IndexOf(m.Favourite) < 0 && !world.Escaped.Exists(e => e.Id == m.Favourite)) m.Favourite = 0;
            }
        }
    }
}
