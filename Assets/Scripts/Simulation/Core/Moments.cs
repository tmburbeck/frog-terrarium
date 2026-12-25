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
        /// <summary>Alternative reality: the first piece of its kind made by a frog.</summary>
        FrogMade,
        /// <summary>Alternative reality: a fashion show starts.</summary>
        FashionShow,
        /// <summary>Alternative reality: a family of frogs becomes a faction.</summary>
        NewFaction,
        /// <summary>Alternative reality: a faction has a new leader.</summary>
        NewLeader,
        /// <summary>Alternative reality: two factions meet.</summary>
        FactionMeeting,
        /// <summary>Alternative reality: a feud or an alliance starts or ends.</summary>
        FactionNews,
        /// <summary>Alternative reality: the player learned a first frog word.</summary>
        FirstWord,
        /// <summary>Alternative reality: the frogs invented something.</summary>
        Invention,
        /// <summary>Alternative reality: a frog started to walk upright.</summary>
        StoodUp,
        /// <summary>Alternative reality: visions, the Hush and Lines.</summary>
        FarFuture,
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
        // Phase 9 part 1 (saved from version 63).
        SchoolTrip = 6,
        YogaClass = 7,
        MysteryEggs = 8,
        TravellingBreeder = 9,
        LoudFrogs = 10,
        FilmCrew = 11,
        LeakyRoof = 12,
        Scientist = 13,
        MysteryCrate = 14,
        SnackSpill = 15,
        Influencer = 16,
        Busker = 17,
        // Alternative reality (from save version 66): only in an awakened tank.
        /// <summary>A sparked frog offers you its best pebble.</summary>
        FrogGift = 18,
        /// <summary>A colony (A) wants more room.</summary>
        MoreSpace = 19,
        /// <summary>A collector wants to buy a frog-made piece.</summary>
        ArtCollector = 20,
        /// <summary>A designer wants to copy what a colony (A) wears.</summary>
        FashionScout = 21,
        // Alternative reality, stages 3 to 6 (from save version 73): each only from its stage on.
        /// <summary>Two factions (First, Second) want the same bit of ground.</summary>
        BorderDispute = 22,
        /// <summary>A sign painter wants to paint a faction's (First) banner. Second is the one left out.</summary>
        BannerPainter = 23,
        /// <summary>A professor of languages asks about a faction's (First) words.</summary>
        Professor = 24,
        /// <summary>A faction (First) keeps saying something odd to visitors.</summary>
        OddPhrase = 25,
        /// <summary>A clerk wants to register the frogs' newest invention (First).</summary>
        PatentClerk = 26,
        /// <summary>A box of odds and ends the frogs would love to build with.</summary>
        SpareParts = 27,
        /// <summary>A philosopher moves in beside the tank.</summary>
        Philosopher = 28,
        /// <summary>The dream stone hums.</summary>
        StoneHums = 29,
    }

    /// <summary>A choice waiting for the player. Saved from version 18.</summary>
    public sealed class Choice
    {
        public ChoiceKind Kind;
        /// <summary>A detail: the stray frog's species.</summary>
        public byte A;
        /// <summary>When it goes away unanswered (simulation seconds).</summary>
        public double Expires;
        /// <summary>For cards of stages 3 to 6: the faction ids it is about, or the invention. Saved from version 73.</summary>
        public int First, Second;
        /// <summary>Their names as they are now (see <see cref="Look"/>). Not saved.</summary>
        public string FirstName { get; private set; } = "one faction";
        public string SecondName { get; private set; } = "another faction";

        /// <summary>True for the cards about factions, language, inventions and the far future.</summary>
        public bool OfLaterStage => Kind >= ChoiceKind.BorderDispute;

        /// <summary>Looks up the names it needs. False if what it is about is no longer there, so it should go away.</summary>
        public bool Look(World w)
        {
            switch (Kind)
            {
                case ChoiceKind.BorderDispute:
                case ChoiceKind.BannerPainter:
                    return FactionState.Active(w) && First != Second && Name(w, First, out string a) && Name(w, Second, out string b) && Named(a, b);
                case ChoiceKind.Professor:
                case ChoiceKind.OddPhrase:
                    return LanguageState.Active(w) && w.Language.Of(First) != null && Name(w, First, out string f) && Named(f, SecondName);
                case ChoiceKind.PatentClerk:
                    return TechState.Active(w) && First >= 0 && First < TechState.Inventions && w.Tech.Has((Invention)First)
                        && Named(TechState.Names[First].ToLowerInvariant(), SecondName);
                case ChoiceKind.SpareParts: return TechState.Active(w);
                case ChoiceKind.Philosopher: return FutureState.Active(w);
                case ChoiceKind.StoneHums: return FutureState.Active(w) && w.Tech.Has(Invention.DreamStone);
                default: return true;
            }
        }

        private static bool Name(World w, int faction, out string name)
        {
            var f = w.Factions.Find(faction);
            name = f != null && f.Known ? f.Name : "";
            return name.Length > 0;
        }

        private bool Named(string first, string second)
        {
            FirstName = first;
            SecondName = second;
            return true;
        }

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
                    case ChoiceKind.SchoolTrip: return "A school trip";
                    case ChoiceKind.YogaClass: return "Frog yoga";
                    case ChoiceKind.MysteryEggs: return "A jar on the doorstep";
                    case ChoiceKind.TravellingBreeder: return "A travelling breeder";
                    case ChoiceKind.LoudFrogs: return "A sleepy neighbour";
                    case ChoiceKind.FilmCrew: return "Lights, camera, frog";
                    case ChoiceKind.LeakyRoof: return "Drip, drip, drip";
                    case ChoiceKind.Scientist: return "A scientist with a clipboard";
                    case ChoiceKind.MysteryCrate: return "A crate with no label";
                    case ChoiceKind.SnackSpill: return "Crisps in the tank";
                    case ChoiceKind.Influencer: return "A famous selfie";
                    case ChoiceKind.Busker: return "A busker at the door";
                    case ChoiceKind.FrogGift: return "A pebble on the glass";
                    case ChoiceKind.MoreSpace: return "A line of pebbles";
                    case ChoiceKind.ArtCollector: return "A collector with a cheque book";
                    case ChoiceKind.FashionScout: return "A designer with a sketchbook";
                    case ChoiceKind.BorderDispute: return "The disputed puddle";
                    case ChoiceKind.BannerPainter: return "A sign painter";
                    case ChoiceKind.Professor: return "A professor with a tape recorder";
                    case ChoiceKind.OddPhrase: return "Lost in translation";
                    case ChoiceKind.PatentClerk: return "A clerk from the patent office";
                    case ChoiceKind.SpareParts: return "A box of odds and ends";
                    case ChoiceKind.Philosopher: return "A philosopher with a folding chair";
                    case ChoiceKind.StoneHums: return "The stone hums";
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
                    case ChoiceKind.SchoolTrip: return "Thirty children are at the door, and all of them want to see the frogs right now.";
                    case ChoiceKind.YogaClass: return "A yoga teacher says nothing is calmer than a frog, and wants to hold a class beside the tank.";
                    case ChoiceKind.MysteryEggs: return "Someone left a jar of " + SpeciesCatalog.FrogOf(A).Name.ToLowerInvariant() + " eggs with a note: \"They're special. Please help.\"";
                    case ChoiceKind.TravellingBreeder: return "A breeder with a van full of tanks has a young " + SpeciesCatalog.FrogOf(A).Name.ToLowerInvariant() + " with rare colour genes hidden inside.";
                    case ChoiceKind.LoudFrogs: return "The neighbour hasn't slept in a week. Apparently your frogs sing at three in the morning.";
                    case ChoiceKind.FilmCrew: return "A film crew needs a jungle by lunchtime, and yours is the only one in town.";
                    case ChoiceKind.LeakyRoof: return "It is raining, and the roof has started dripping straight into the tank. Some of the frogs look delighted.";
                    case ChoiceKind.Scientist: return "A frog scientist would love to weigh and measure everyone for a study.";
                    case ChoiceKind.MysteryCrate: return "A market trader has a sealed crate from an old pet shop. It might be treasure. It rattles.";
                    case ChoiceKind.SnackSpill: return "A visitor has dropped a whole bag of crisps into the tank, and is very sorry about it.";
                    case ChoiceKind.Influencer: return "Someone with two million followers wants a selfie with your frogs, flash and all.";
                    case ChoiceKind.Busker: return "A busker with a tiny ukulele offers to play for the frogs.";
                    case ChoiceKind.FrogGift: return "One of the sparked frogs has pushed its very best pebble up against the glass. It is looking straight at you.";
                    case ChoiceKind.MoreSpace:
                        return "The " + SpeciesCatalog.FrogOf(A).Name.ToLowerInvariant() + "s have laid a line of pebbles across the tank. Their side is this side, apparently, and they would like more of it.";
                    case ChoiceKind.ArtCollector: return "A collector has been staring at one of the frog-made pieces for an hour, and wants to take it home.";
                    case ChoiceKind.FashionScout:
                        return "A designer wants to put what the " + SpeciesCatalog.FrogOf(A).Name.ToLowerInvariant() + "s are wearing in every shop in town.";
                    case ChoiceKind.BorderDispute:
                        return FirstName + " and " + SecondName + " both say the puddle between them is theirs. Both leaders are looking at you.";
                    case ChoiceKind.BannerPainter:
                        return "A sign painter wants the banner of " + FirstName + " on the shop window. " + SecondName + " have noticed.";
                    case ChoiceKind.Professor: return "A professor has written four books on frog speech, and never met a frog that answered. " + FirstName + " are willing to talk.";
                    case ChoiceKind.OddPhrase: return FirstName + " have said the same two words to every visitor today. The visitors would like to know what they mean.";
                    case ChoiceKind.PatentClerk: return "Nobody has ever filed papers for something frogs invented (" + FirstName + "). The clerk would like to know whose name goes on the form.";
                    case ChoiceKind.SpareParts: return "An electrician left a box beside the tank: wire, screws and half a sandwich. The frogs are lined up along the glass.";
                    case ChoiceKind.Philosopher: return "A philosopher has sat by the tank since Tuesday. They say the frogs answered a question they had not asked out loud.";
                    case ChoiceKind.StoneHums: return "The dream stone has started to hum. Every phone in the shop shows the same picture: the shop, seen from inside the tank.";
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
                case ChoiceKind.SchoolTrip: return which == 0 ? "Let them all in" : "Small groups only";
                case ChoiceKind.YogaClass: return which == 0 ? "Rent them the floor" : "Keep it quiet for the frogs";
                case ChoiceKind.MysteryEggs: return which == 0 ? "Put them in the water" : "Give them to the science club";
                case ChoiceKind.TravellingBreeder: return which == 0 ? "Buy the frog (" + Economy.Format(MomentBoard.BreederCost) + ")" : "Swap breeding notes";
                case ChoiceKind.LoudFrogs: return which == 0 ? "Send a gift basket (" + Economy.Format(MomentBoard.BasketCost) + ")" : "Blame the crickets";
                case ChoiceKind.FilmCrew: return which == 0 ? "Bring in the big lights" : "Natural light only";
                case ChoiceKind.LeakyRoof: return which == 0 ? "Let it rain" : "Fetch a bucket";
                case ChoiceKind.Scientist: return which == 0 ? "Measure everyone" : "Look, don't touch";
                case ChoiceKind.MysteryCrate: return which == 0 ? "Buy it (" + Economy.Format(MomentBoard.CrateCost) + ")" : "Leave it alone";
                case ChoiceKind.SnackSpill: return which == 0 ? "Clean the tank (" + Economy.Format(MomentBoard.SpillCost) + ")" : "Laugh it off";
                case ChoiceKind.Influencer: return which == 0 ? "Say cheese" : "No flash, please";
                case ChoiceKind.Busker: return which == 0 ? "Tip them " + Economy.Format(MomentBoard.BuskerTip) : "Ask for a quick song outside";
                case ChoiceKind.FrogGift: return which == 0 ? "Put it on the counter" : "Give one back";
                case ChoiceKind.MoreSpace: return which == 0 ? "Give them a corner (" + Economy.Format(MomentBoard.CornerCost) + ")" : "Ask them to share";
                case ChoiceKind.ArtCollector: return which == 0 ? "Sell it" : "Not for sale";
                case ChoiceKind.FashionScout: return which == 0 ? "Let them copy it" : "Show them a real show";
                case ChoiceKind.BorderDispute: return which == 0 ? "Pick a side" : "Dig a second one (" + Economy.Format(MomentBoard.PuddleCost) + ")";
                case ChoiceKind.BannerPainter: return which == 0 ? "Paint the one" : "Paint both (" + Economy.Format(MomentBoard.BannerCost) + ")";
                case ChoiceKind.Professor: return which == 0 ? "Share your notes" : "Listen together";
                case ChoiceKind.OddPhrase: return which == 0 ? "Translate it politely" : "Translate it exactly";
                case ChoiceKind.PatentClerk: return which == 0 ? "The frogs' names" : "Sell the drawings";
                case ChoiceKind.SpareParts: return which == 0 ? "Let them have it" : "Give it back";
                case ChoiceKind.Philosopher: return which == 0 ? "Sell tickets to the next talk" : "Bring them a cup of tea";
                case ChoiceKind.StoneHums: return which == 0 ? "Listen to it" : "Put a blanket over it";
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
                case ChoiceKind.SchoolTrip: return which == 0 ? "$40 in tickets, but the frogs get stressed." : "+3 reputation.";
                case ChoiceKind.YogaClass: return which == 0 ? "$25 rent." : "Every frog calms down.";
                case ChoiceKind.MysteryEggs: return which == 0 ? "Three eggs, each with a hidden mutation. They need water and room." : "+1 research point.";
                case ChoiceKind.TravellingBreeder: return which == 0 ? "A grown frog hiding two colour genes, for you to breed out." : "+1 research point.";
                case ChoiceKind.LoudFrogs: return which == 0 ? "+4 reputation." : "-2 reputation, and it is still funny.";
                case ChoiceKind.FilmCrew: return which == 0 ? "$60, but the lights warm the tank by 2 °C." : "+3 reputation.";
                case ChoiceKind.LeakyRoof: return which == 0 ? "The air gets much damper, which some frogs love and others don't." : "Nothing happens.";
                case ChoiceKind.Scientist: return which == 0 ? "+2 research points, but nobody likes being weighed." : "+1 reputation.";
                case ChoiceKind.MysteryCrate: return which == 0 ? "Half the time it is worth three times that. Otherwise it is mostly packing straw." : "Nothing happens.";
                case ChoiceKind.SnackSpill: return which == 0 ? "The tank is spotless again." : "+2 reputation, but the tank gets dirtier.";
                case ChoiceKind.Influencer: return which == 0 ? "+6 reputation, but the frogs get stressed." : "+2 reputation.";
                case ChoiceKind.Busker: return which == 0 ? "The frogs calm down and feel like playing." : "+1 reputation.";
                case ChoiceKind.FrogGift: return which == 0 ? "Everyone who comes in hears the story. +3 reputation." : "The frogs calm down and feel like playing.";
                case ChoiceKind.MoreSpace: return which == 0 ? "The whole colony settles down. +2 reputation." : "Nobody is lonely for a while, but that colony gets a little stressed.";
                case ChoiceKind.ArtCollector: return which == 0 ? "$45, and the oldest piece you haven't kept goes with them." : "You keep it, and the colony makes more like it.";
                case ChoiceKind.FashionScout: return which == 0 ? "$35, but the colony goes off that look now that everyone has it." : "The frogs are ready for another fashion show right away.";
                case ChoiceKind.BorderDispute: return which == 0 ? FirstName + " calm down and get more ground, but the two get on worse." : "The two get on better.";
                case ChoiceKind.BannerPainter: return which == 0 ? "+5 reputation, but the two get on worse." : "+2 reputation, and the two get on better.";
                case ChoiceKind.Professor: return which == 0 ? "+2 research points." : "You learn one of their words.";
                case ChoiceKind.OddPhrase: return which == 0 ? "+3 reputation." : "-1 reputation, but they are delighted: they calm down and feel like playing.";
                case ChoiceKind.PatentClerk: return which == 0 ? "+2 reputation, and a little of the work on their next building is done." : "$50.";
                case ChoiceKind.SpareParts: return which == 0 ? "A quarter of the work on a building is done at once, but the tank gets dirtier." : "A $20 thank-you.";
                case ChoiceKind.Philosopher: return which == 0 ? "$45, but the frogs get a little stressed." : "The frogs calm down. +1 reputation.";
                case ChoiceKind.StoneHums: return which == 0 ? "It shows new futures right away, or gives the one you chose 5 more minutes." : "Everyone calms down. +2 reputation.";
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
    /// * Choice events: about every 10 minutes in money mode, a two-option card with real effects. The
    ///   whole pack comes up before any card is repeated.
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
        /// <summary>The same kind of highlight comes at most this often (see <see cref="GapOf"/> for everyday kinds).</summary>
        public const float SameKindGap = 30f;

        /// <summary>
        /// Seconds between two highlights of a kind. Everyday things in a busy tank (squabbles, rides,
        /// shows) wait much longer than real discoveries, so a ping stays worth looking at.
        /// </summary>
        public static float GapOf(HighlightKind kind)
        {
            switch (kind)
            {
                case HighlightKind.Squabble:
                case HighlightKind.FactionMeeting:
                case HighlightKind.Show: return 600f;
                case HighlightKind.FirstRide: return 240f;
                case HighlightKind.Escape:
                case HighlightKind.NewStar: return 180f;
                default: return SameKindGap;
            }
        }

        public const float ChoiceEveryMin = 540f, ChoiceEveryMax = 780f, ChoiceWaits = 180f;
        public const float BatteryCost = 40f, SpyPoster = 30f, KidTip = 15f;
        public const int DeliveryCrickets = 30;
        public const float BreederCost = 60f, BasketCost = 20f, CrateCost = 50f, SpillCost = 10f, BuskerTip = 10f, CornerCost = 20f, ArtPrice = 45f, LookPrice = 35f;
        public const float PuddleCost = 20f, BannerCost = 25f, PatentPrice = 50f, BoxThanks = 20f, TalkTickets = 45f;
        /// <summary>How much better or worse two factions get on after a card about them.</summary>
        public const float CardStanding = 10f;
        public const int ChoiceKinds = 30, JarEggs = 3;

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
        private readonly double[] _lastOfKind = MakeLast();

        private static double[] MakeLast()
        {
            var last = new double[Enum.GetValues(typeof(HighlightKind)).Length];
            for (int k = 0; k < last.Length; k++) last[k] = -1e9;
            return last;
        }

        private readonly HashSet<int> _riddenPieces = new HashSet<int>();
        private int _showsBefore;

        /// <summary>Adds a highlight ping, unless one of the same kind came very recently.</summary>
        public Highlight Ping(World world, HighlightKind kind, string text, float x, float z, int frogId = 0)
        {
            if (world.SimTime - _lastOfKind[(int)kind] < GapOf(kind)) return null;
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
        public readonly int[] Marks = new int[ChoiceKinds * 2];

        private int Answered(ChoiceKind kind) => MarkOf(kind, 0) + MarkOf(kind, 1);

        public int MarkOf(ChoiceKind kind, int option) => Marks[(int)kind * 2 + option];

        /// <summary>Counts down to the next choice and offers one (money mode only). Unanswered ones go away.</summary>
        public void UpdateChoices(World world, float dt)
        {
            if (Pending != null && (world.SimTime > Pending.Expires || !Pending.Look(world))) Pending = null;
            if (!world.Economy.Enabled || Pending != null) return;
            ChoiceTimer -= dt;
            if (ChoiceTimer > 0f) return;
            var rng = world.Random.Get("Moments");
            ChoiceTimer = rng.Range(ChoiceEveryMin, ChoiceEveryMax) * (world.Chaos ? 0.5f : 1f); // Chaos mode: twice as often
            var kinds = new List<ChoiceKind> { ChoiceKind.RivalSpy, ChoiceKind.PowerFlicker, ChoiceKind.TappingKid, ChoiceKind.WrongDelivery };
            if (world.FrogCount() < world.FrogLimit) kinds.Add(ChoiceKind.StrayFrog);
            if (Stars(world).Count > 0) kinds.Add(ChoiceKind.Journalist);
            for (var k = ChoiceKind.SchoolTrip; k <= ChoiceKind.Busker; k++)
            {
                if ((k == ChoiceKind.MysteryEggs || k == ChoiceKind.TravellingBreeder) && world.FrogCount() + JarEggs > world.FrogLimit) continue;
                if (k == ChoiceKind.MysteryEggs && !world.FindWater(rng, out _, out _)) continue;
                kinds.Add(k);
            }
            int colony = world.Awakening.On ? AwakeningState.LeadingColony(world) : -1;
            if (colony >= 0)
            {
                kinds.Add(ChoiceKind.FrogGift);
                kinds.Add(ChoiceKind.MoreSpace);
                if (world.Culture.OldestLoose != null) kinds.Add(ChoiceKind.ArtCollector);
                if (CultureState.Active(world) && world.Culture.Styles[colony].Known && world.Culture.Dressed.Count > 0) kinds.Add(ChoiceKind.FashionScout);
            }
            if (FactionState.Active(world) && world.Factions.Known.Count >= 2) { kinds.Add(ChoiceKind.BorderDispute); kinds.Add(ChoiceKind.BannerPainter); }
            var tongues = world.Language.Tongues;
            if (LanguageState.Active(world) && tongues.Count > 0)
            {
                kinds.Add(ChoiceKind.OddPhrase);
                if (world.Language.UnknownWords > 0) kinds.Add(ChoiceKind.Professor);
            }
            if (TechState.Active(world))
            {
                if (world.Tech.Newest.HasValue) kinds.Add(ChoiceKind.PatentClerk);
                if (world.Tech.CanBuildMore(world)) kinds.Add(ChoiceKind.SpareParts);
            }
            if (FutureState.Active(world))
            {
                if (world.Future.Hush.Count > 0) kinds.Add(ChoiceKind.Philosopher);
                if (world.Tech.Has(Invention.DreamStone) && world.Future.Offers.Count == 0) kinds.Add(ChoiceKind.StoneHums);
            }
            // Cards answered least come first, so the whole pack is seen before any card comes round again.
            int least = int.MaxValue;
            foreach (var k in kinds) least = Math.Min(least, Answered(k));
            kinds.RemoveAll(k => Answered(k) > least);
            var c = new Choice { Kind = kinds[rng.Range(0, kinds.Count)], Expires = world.SimTime + ChoiceWaits };
            if (c.Kind == ChoiceKind.StrayFrog || c.Kind == ChoiceKind.MysteryEggs || c.Kind == ChoiceKind.TravellingBreeder)
            {
                var open = new List<byte>();
                for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) if (world.Economy.SpeciesUnlocked((byte)s)) open.Add((byte)s);
                c.A = open[rng.Range(0, open.Count)];
            }
            else if (c.Kind == ChoiceKind.MoreSpace || c.Kind == ChoiceKind.FashionScout) c.A = (byte)colony;
            else if (c.OfLaterStage) About(world, c, rng);
            if (!c.Look(world)) { ChoiceTimer = 15f; return; } // what it was about just went: ask again soon
            Pending = c;
        }

        /// <summary>Picks the factions or the invention a card of stages 3 to 6 is about.</summary>
        private static void About(World world, Choice c, SeededRandom rng)
        {
            var known = world.Factions.Known;
            switch (c.Kind)
            {
                case ChoiceKind.BorderDispute:
                    var worst = world.Factions.WorstPair();
                    bool swap = rng.Chance(0.5f);
                    c.First = swap ? worst.B : worst.A;
                    c.Second = swap ? worst.A : worst.B;
                    break;
                case ChoiceKind.BannerPainter:
                    int k = rng.Range(0, known.Count);
                    c.First = known[k].Id;
                    c.Second = known[(k + rng.Range(1, known.Count)) % known.Count].Id;
                    break;
                case ChoiceKind.Professor:
                case ChoiceKind.OddPhrase:
                    var tongues = c.Kind == ChoiceKind.OddPhrase ? world.Language.Tongues : world.Language.Tongues.FindAll(t => t.KnownCount < LanguageState.Meanings);
                    c.First = tongues[rng.Range(0, tongues.Count)].Faction;
                    break;
                case ChoiceKind.PatentClerk: c.First = (int)world.Tech.Newest.Value; break;
            }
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
            if (!c.Look(world)) return "By the time you had made up your mind, it had sorted itself out.";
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
                case ChoiceKind.SchoolTrip:
                    if (option == 1) { Reputation(world, 3f); return "Everyone got a proper look, and a sticker. (+3 reputation)"; }
                    eco.Earn(40f * pay);
                    Rattle(world, 0.15f);
                    return "It was loud. (+" + Economy.Format(40f * pay) + ")";
                case ChoiceKind.YogaClass:
                    if (option == 0) { eco.Earn(25f * pay); return "Namaste. (+" + Economy.Format(25f * pay) + ")"; }
                    Rattle(world, -0.3f);
                    return "Peace and quiet. The frogs have calmed down.";
                case ChoiceKind.MysteryEggs:
                {
                    if (option == 1) { eco.AddResearchPoints(1); return "The science club is thrilled. (+1 research point)"; }
                    if (!world.FindWater(rng, out float ex, out float ez)) { Unanswer(c, option); return "The eggs need water. Dig a pool first."; }
                    for (int n = 0; n < JarEggs; n++)
                    {
                        var parent = Genome.Default;
                        parent.Alleles = Mutations.WithCopies(0, (Mutation)rng.Range(0, Mutations.RandomCount), 2);
                        world.AddEgg(ex, ez, c.A, rng.Chance(0.5f) ? Sex.Female : Sex.Male, parent, Genome.Default);
                    }
                    return "The eggs are in the water. Now we wait.";
                }
                case ChoiceKind.TravellingBreeder:
                {
                    if (option == 1) { eco.AddResearchPoints(1); return "You both learned something. (+1 research point)"; }
                    if (!eco.Spend(BreederCost, "the breeder's frog", out string why)) { Unanswer(c, option); return why; }
                    world.FindDryGround(rng, -world.HalfSizeX * 0.3f, world.HalfSizeX * 0.3f, -world.HalfSizeZ * 0.3f, world.HalfSizeZ * 0.3f, out float x, out float z);
                    int i = world.AddFrog(x, z, c.A, rng.Chance(0.5f) ? Sex.Female : Sex.Male);
                    var g = world.Agents.Genes[i];
                    int first = rng.Range(0, Morphs.Count), second = (first + rng.Range(1, Morphs.Count)) % Morphs.Count;
                    g.Morphs = Morphs.WithCopies(Morphs.WithCopies(g.Morphs, (Morph)first, 1), (Morph)second, 1);
                    world.Agents.Genes[i] = g;
                    return SpeciesCatalog.FrogName(world.Agents.Id[i]) + " has moved in, carrying " + Morphs.Info((Morph)first).Name.ToLowerInvariant()
                        + " and " + Morphs.Info((Morph)second).Name.ToLowerInvariant() + " genes.";
                }
                case ChoiceKind.LoudFrogs:
                    if (option == 1) { Reputation(world, -2f); return "The crickets have no comment. (-2 reputation)"; }
                    if (!eco.Spend(BasketCost, "a gift basket", out string noBasket)) { Unanswer(c, option); return noBasket; }
                    Reputation(world, 4f);
                    return "Earplugs, tea and a frog badge. You have a new regular. (+4 reputation)";
                case ChoiceKind.FilmCrew:
                    if (option == 1) { Reputation(world, 3f); return "The director calls it \"moody\". (+3 reputation)"; }
                    eco.Earn(60f * pay);
                    var warm = world.Environment;
                    for (int k = 0; k < warm.Temperature.Length; k++) warm.Temperature[k] += 2f;
                    return "And cut! The tank will cool down again soon. (+" + Economy.Format(60f * pay) + ")";
                case ChoiceKind.LeakyRoof:
                    if (option == 1) return "The bucket is doing a great job.";
                    var damp = world.Environment;
                    for (int k = 0; k < damp.Humidity.Length; k++) damp.Humidity[k] = Math.Min(100f, damp.Humidity[k] + 15f);
                    return "It is raining in the tank.";
                case ChoiceKind.Scientist:
                    if (option == 1) { Reputation(world, 1f); return "They sketched every frog instead. (+1 reputation)"; }
                    eco.AddResearchPoints(2);
                    Rattle(world, 0.15f);
                    return "The study says your frogs are \"above averagely round\". (+2 research points)";
                case ChoiceKind.MysteryCrate:
                    if (option == 1) return "It rattles away down the street.";
                    if (!eco.Spend(CrateCost, "the crate", out string noCrate)) { Unanswer(c, option); return noCrate; }
                    if (rng.Chance(0.5f)) { eco.Earn(CrateCost * 3f); return "Antique frog figurines! A collector pays " + Economy.Format(CrateCost * 3f) + " for them."; }
                    eco.Earn(10f);
                    return "Packing straw, and one very nice spoon. (+" + Economy.Format(10f) + ")";
                case ChoiceKind.SnackSpill:
                    if (option == 1) { Reputation(world, 2f); world.Dirt = Math.Min(100f, world.Dirt + 15f); return "The cleanup crew has never been happier. (+2 reputation)"; }
                    if (!eco.Spend(SpillCost, "cleaning up", out string noClean)) { Unanswer(c, option); return noClean; }
                    world.Dirt = 0f;
                    return "Not a crumb left.";
                case ChoiceKind.Influencer:
                    if (option == 1) { Reputation(world, 2f); return "They post a very tasteful one. (+2 reputation)"; }
                    Reputation(world, 6f);
                    Rattle(world, 0.2f);
                    return "Your frogs are trending. They'd rather be asleep. (+6 reputation)";
                case ChoiceKind.Busker:
                    if (option == 1) { Reputation(world, 1f); return "The whole street hums along. (+1 reputation)"; }
                    if (!eco.Spend(BuskerTip, "the busker", out string noTip)) { Unanswer(c, option); return noTip; }
                    Rattle(world, -0.2f);
                    for (int i = 0; i < world.Agents.Count; i++) if (world.Agents.IsLandFrog(i)) world.Agents.Play[i] = Math.Max(world.Agents.Play[i], 0.9f);
                    return "Toes are tapping. Every last one of them.";
                case ChoiceKind.FrogGift:
                    if (option == 0) { Reputation(world, 3f); return "It has its own little cushion now. (+3 reputation)"; }
                    Rattle(world, -0.2f);
                    for (int i = 0; i < world.Agents.Count; i++) if (world.Agents.IsLandFrog(i)) world.Agents.Play[i] = Math.Max(world.Agents.Play[i], 0.9f);
                    return "A nod. You are fairly sure that was a nod.";
                case ChoiceKind.MoreSpace:
                {
                    if (option == 0 && !eco.Spend(CornerCost, "a corner of their own", out string noCorner)) { Unanswer(c, option); return noCorner; }
                    var g = world.Agents;
                    for (int i = 0; i < g.Count; i++)
                    {
                        if (!g.IsLandFrog(i)) continue;
                        if (option == 1) g.Social[i] = 0f;
                        if (g.Species[i] == c.A) g.Stress[i] = Math.Max(0f, Math.Min(1f, g.Stress[i] + (option == 0 ? -0.4f : 0.1f)));
                    }
                    if (option == 1) return "They have moved the line. By one pebble.";
                    Reputation(world, 2f);
                    return "They have moved in already, and put up a gate. (+2 reputation)";
                }
                case ChoiceKind.ArtCollector:
                {
                    var piece = world.Culture.OldestLoose;
                    if (piece == null) return "The frogs had already taken it apart, so the collector went home.";
                    if (option == 1) { world.Culture.Keep(world, piece.PartId); return "It stays. The frogs look very pleased with themselves."; }
                    world.Culture.SellLoose(world);
                    eco.Earn(ArtPrice * pay);
                    return "It left in a velvet box. (+" + Economy.Format(ArtPrice * pay) + ")";
                }
                case ChoiceKind.FashionScout:
                    if (option == 1) { world.Culture.Cooldown = 0f; return "The front row is taken. Hold a show whenever you like."; }
                    world.Culture.GoOffOutfit(c.A);
                    eco.Earn(LookPrice * pay);
                    return "By Friday the whole street is wearing it. The frogs have moved on. (+" + Economy.Format(LookPrice * pay) + ")";
                case ChoiceKind.BorderDispute:
                case ChoiceKind.BannerPainter:
                {
                    Faction first = world.Factions.Find(c.First), second = world.Factions.Find(c.Second);
                    bool puddle = c.Kind == ChoiceKind.BorderDispute;
                    if (option == 1 && !eco.Spend(puddle ? PuddleCost : BannerCost, puddle ? "a second puddle" : "two banners", out string noMoney)) { Unanswer(c, option); return noMoney; }
                    if (puddle && option == 0) { FactionState.ShiftGround(first, second, 0.1f); world.Factions.Calm(world, first, 0.3f); }
                    if (!puddle) Reputation(world, option == 0 ? 5f : 2f);
                    world.Factions.Nudge(world, first, second, option == 0 ? -CardStanding : CardStanding);
                    if (puddle) return option == 0 ? first.Name + " have moved in already. " + second.Name + " are not speaking to you." : "It is the same size to the millimetre. They checked.";
                    return option == 0 ? "It looks wonderful. " + second.Name + " have turned their backs to it. (+5 reputation)" : "Side by side, and the same height. (+2 reputation)";
                }
                case ChoiceKind.Professor:
                {
                    if (option == 0) { eco.AddResearchPoints(2); return "Book five will be a lot shorter. (+2 research points)"; }
                    string word = world.Language.TeachOne(world, c.First);
                    return word != null ? "You both got it at the same moment: " + word + "." : "You already knew every word of it. The professor took notes.";
                }
                case ChoiceKind.OddPhrase:
                    if (option == 0) { Reputation(world, 3f); return "\"They say welcome,\" you say. It is close enough. (+3 reputation)"; }
                    Reputation(world, -1f);
                    world.Factions.Calm(world, world.Factions.Find(c.First), 0.3f);
                    foreach (var kv in world.Factions.FamilyOf)
                    {
                        int i = kv.Value == c.First ? world.Agents.IndexOf(kv.Key) : -1;
                        if (i >= 0 && world.Agents.IsLandFrog(i)) world.Agents.Play[i] = Math.Max(world.Agents.Play[i], 0.9f);
                    }
                    return "\"Big. Small feet.\" The frogs fall about. (-1 reputation)";
                case ChoiceKind.PatentClerk:
                    if (option == 1) { eco.Earn(PatentPrice * pay); return "The frogs had already thought of a better one. (+" + Economy.Format(PatentPrice * pay) + ")"; }
                    Reputation(world, 2f);
                    world.Tech.Boost(world, 0.15f);
                    return "Signed with one wet foot, in triplicate. (+2 reputation)";
                case ChoiceKind.SpareParts:
                {
                    if (option == 1) { eco.Earn(BoxThanks * pay); return "The electrician only wanted the sandwich. (+" + Economy.Format(BoxThanks * pay) + ")"; }
                    var into = world.Tech.Boost(world, TechState.HandShare);
                    if (!into.HasValue) return "They sorted it by colour and gave it back. There is nothing left to build.";
                    world.Dirt = Math.Min(100f, world.Dirt + 10f);
                    return "It is all in the " + TechState.Names[(int)into.Value].ToLowerInvariant() + " now, sandwich included.";
                }
                case ChoiceKind.Philosopher:
                    if (option == 0) { eco.Earn(TalkTickets * pay); Rattle(world, 0.1f); return "A full house, and an hour of silence. (+" + Economy.Format(TalkTickets * pay) + ")"; }
                    Rattle(world, -0.3f);
                    Reputation(world, 1f);
                    return "Nobody says anything for a long time. It is very nice. (+1 reputation)";
                case ChoiceKind.StoneHums:
                    if (option == 0) return world.Future.Hum(world) ? "The picture gets sharper. You have 5 more minutes to make it come true." : "The pictures change. See Future in Goals.";
                    Rattle(world, -0.3f);
                    Reputation(world, 2f);
                    return "It hums a little lower now, like a cat. (+2 reputation)";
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

        /// <summary>Puts a choice back on the table when its answer could not be paid for or done.</summary>
        private void Unanswer(Choice c, int option)
        {
            Pending = c;
            Marks[(int)c.Kind * 2 + option]--;
        }

        /// <summary>Stresses every frog a little, or calms them (a negative amount).</summary>
        private static void Rattle(World world, float amount)
        {
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) a.Stress[i] = Math.Max(0f, Math.Min(1f, a.Stress[i] + amount));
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
