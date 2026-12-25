using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>How big a goal is: the board always has room for one of each. Never reorder: saves store the number.</summary>
    public enum GoalSize : byte
    {
        /// <summary>A few minutes.</summary>
        Quick = 0,
        /// <summary>Something for this sitting.</summary>
        Session = 1,
        /// <summary>A project over several sittings.</summary>
        Long = 2,
    }

    /// <summary>What a goal on the board asks for. Never reorder: saves store the number.</summary>
    public enum TankGoalKind : byte
    {
        /// <summary>Quick: a photo with 2 stars or more of a frog doing something (A is a <see cref="ShotMoment"/>).</summary>
        Photo = 0,
        /// <summary>Quick: this many pieces of a landmark set (A).</summary>
        ThemeCorner = 1,
        /// <summary>Quick: this many different kinds of building part.</summary>
        PartKinds = 2,
        /// <summary>Quick: this many different building materials in use.</summary>
        Materials = 3,
        /// <summary>Quick: this many different kinds of playground, band or games piece.</summary>
        PlayKinds = 4,
        /// <summary>Quick: this many frogs riding or playing at the same time.</summary>
        Crowd = 5,
        /// <summary>Session: breed a frog showing a colour morph (A).</summary>
        BreedMorph = 6,
        /// <summary>Session: breed a frog showing a mutation (A).</summary>
        BreedMutation = 7,
        /// <summary>Session: breed a hybrid of two species (A and B).</summary>
        BreedHybrid = 8,
        /// <summary>Session: have this many star frogs in the tank.</summary>
        Stars = 9,
        /// <summary>Session: keep A species and good tank health together for this many minutes in a row.</summary>
        HappyMix = 10,
        /// <summary>Session: every different piece of a landmark set (A).</summary>
        WholeTheme = 11,
        /// <summary>Session: raise this many froglets from eggs laid after the goal was picked.</summary>
        Family = 12,
        /// <summary>Long: a family line that breeds true for this many generations.</summary>
        Lineage = 13,
        /// <summary>Long: breed one frog showing two colour morphs (A and B) at once.</summary>
        DoubleMorph = 14,
        /// <summary>Long: find this many different mutations in all.</summary>
        MutationsFound = 15,
        /// <summary>Long: register this many new species in all.</summary>
        Register = 16,
        /// <summary>Long: a colony of this many frogs of a registered species (Type).</summary>
        Colony = 17,
        /// <summary>Long: this many whole landmark sets in the tank at once.</summary>
        WholeThemes = 18,
        // Alternative reality (from save version 66): only offered in an awakened tank.
        /// <summary>Quick: keep frog-made pieces of this many different forms.</summary>
        KeepForms = 19,
        /// <summary>Quick: a photo with 2 stars or more of something only awakened frogs do (A is an <see cref="AwakeShot"/>).</summary>
        AwakePhoto = 20,
        /// <summary>Session: get a colony (species A) to like an art form (B) best.</summary>
        TeachStyle = 21,
        /// <summary>Session: a fashion show with this many stars.</summary>
        ShowStars = 22,
        /// <summary>Session: raise this many froglets with the Spark from new eggs.</summary>
        SparkedFamily = 23,
        /// <summary>Long: this many kept frog-made pieces standing together.</summary>
        Gallery = 24,
        /// <summary>Long: sparked grown frogs of this many species.</summary>
        SparkedKinds = 25,
        // Expeditions (from save version 67).
        /// <summary>Session: bring this many finds home from expeditions.</summary>
        BringHome = 26,
        /// <summary>Long: find this many of the plants and curios only expeditions find.</summary>
        Explorer = 27,
        /// <summary>Session: come through a piece of trouble with this many stars (from save version 68).</summary>
        Trouble = 28,
        // The frog derby (from save version 69).
        /// <summary>Session: win this many derby races against Sheen Pets.</summary>
        DerbyWin = 29,
        /// <summary>Session: win a derby race with a frog bred in the tank.</summary>
        HomebredWin = 30,
        /// <summary>Long: win all of Sheen Pets' cups.</summary>
        AllCups = 31,
        // Alternative reality, stages 3 to 6 (from save version 73): each only from its stage on.
        /// <summary>Quick: hold this many talks between two factions.</summary>
        HoldTalks = 32,
        /// <summary>Session: this many alliances between factions at once.</summary>
        Allies = 33,
        /// <summary>Long: this many minutes in a row with A factions or more, an alliance and no feud.</summary>
        LongPeace = 34,
        /// <summary>Quick: learn this many words of frog.</summary>
        LearnWords = 35,
        /// <summary>Quick: say this many things to a faction in its own words.</summary>
        SpeakUp = 36,
        /// <summary>Session: work out this many words from what the frogs are doing.</summary>
        WorkOutWords = 37,
        /// <summary>Long: know this many words of one faction's language.</summary>
        Fluent = 38,
        /// <summary>Quick: help this many times with what the frogs are building.</summary>
        LendHand = 39,
        /// <summary>Session: this many new inventions.</summary>
        Invent = 40,
        /// <summary>Session: this many grown frogs that walk upright.</summary>
        WalkUpright = 41,
        /// <summary>Long: this many things built by frogs standing in the tank at once.</summary>
        Village = 42,
        /// <summary>Quick: this many frogs of the Hush close together.</summary>
        HushCircle = 43,
        /// <summary>Session: this many frogs in the Hush.</summary>
        JoinHush = 44,
        /// <summary>Session: make this many of the dream stone's visions come true.</summary>
        Visions = 45,
        /// <summary>Long: finish this many Lines.</summary>
        FinishLine = 46,
    }

    /// <summary>One goal: on offer, or picked. Saved from version 63.</summary>
    public sealed class TankGoal
    {
        public TankGoalKind Kind;
        /// <summary>Details, depending on the kind.</summary>
        public byte A, B;
        /// <summary>The type of frog wanted (Colony).</summary>
        public int Type;
        public int Target;
        /// <summary>
        /// The next frog id when the goal was picked: only frogs laid after that count as newly bred.
        /// For kinds that count something else from then on (see <see cref="GoalBoard.CountSoFar"/>), what was counted before it.
        /// </summary>
        public int SinceId;
        public float Progress;

        public GoalSize Size => SizeOf(Kind);
        public float Share => Target <= 0 ? 1f : Math.Max(0f, Math.Min(1f, Progress / Target));
        public bool Done => Progress >= Target;

        /// <summary>Whether A and B name things that exist (for reading saves).</summary>
        public bool DetailsFit
        {
            get
            {
                switch (Kind)
                {
                    case TankGoalKind.Photo: return A <= (byte)ShotMoment.NightLights;
                    case TankGoalKind.AwakePhoto: return A < AwakeShots.Count;
                    case TankGoalKind.TeachStyle: return A < SpeciesCatalog.Frogs.Length && B < CultureState.Forms;
                    case TankGoalKind.ThemeCorner:
                    case TankGoalKind.WholeTheme: return A < ThemeSets.Count;
                    case TankGoalKind.BreedMorph: return A < Morphs.Count;
                    case TankGoalKind.DoubleMorph: return A < Morphs.Count && B < Morphs.Count;
                    case TankGoalKind.BreedMutation: return A < Mutations.RandomCount;
                    case TankGoalKind.LongPeace: return A >= 2 && A <= FactionState.MaxFactions;
                    case TankGoalKind.BreedHybrid: return A < SpeciesCatalog.Frogs.Length && B < SpeciesCatalog.Frogs.Length;
                    default: return true;
                }
            }
        }

        public static GoalSize SizeOf(TankGoalKind kind)
        {
            switch (kind)
            {
                case TankGoalKind.HoldTalks:
                case TankGoalKind.LearnWords:
                case TankGoalKind.SpeakUp:
                case TankGoalKind.LendHand:
                case TankGoalKind.HushCircle: return GoalSize.Quick;
                case TankGoalKind.LongPeace:
                case TankGoalKind.Fluent:
                case TankGoalKind.Village:
                case TankGoalKind.FinishLine: return GoalSize.Long;
            }
            if (kind >= TankGoalKind.BringHome) return kind == TankGoalKind.Explorer || kind == TankGoalKind.AllCups ? GoalSize.Long : GoalSize.Session;
            if (kind >= TankGoalKind.KeepForms)
                return kind <= TankGoalKind.AwakePhoto ? GoalSize.Quick : kind <= TankGoalKind.SparkedFamily ? GoalSize.Session : GoalSize.Long;
            return kind <= TankGoalKind.Crowd ? GoalSize.Quick : kind <= TankGoalKind.Family ? GoalSize.Session : GoalSize.Long;
        }

        /// <summary>True for goals only an awakened tank gets.</summary>
        public bool NeedsAwakening => (Kind >= TankGoalKind.KeepForms && Kind <= TankGoalKind.SparkedKinds) || Kind >= TankGoalKind.HoldTalks;

        /// <summary>What it asks, in plain words.</summary>
        public string Describe(World w)
        {
            switch (Kind)
            {
                case TankGoalKind.Photo: return "Take a 2-star photo of " + PhotoOf((ShotMoment)A);
                case TankGoalKind.ThemeCorner: return "Build a corner of the " + ThemeSets.All[A].Name + ": " + Target + " of its pieces";
                case TankGoalKind.PartKinds: return "Use " + Target + " different kinds of building part";
                case TankGoalKind.Materials: return "Build with " + Target + " different materials";
                case TankGoalKind.PlayKinds: return "Have " + Target + (Target == 1 ? " kind" : " different kinds") + " of playground, band or games piece";
                case TankGoalKind.Crowd: return "Get " + Target + " frogs playing at the same time";
                case TankGoalKind.BreedMorph: return "Breed a " + MorphName(A) + " frog";
                case TankGoalKind.BreedMutation: return "Breed a new frog with " + Mutations.Info((Mutation)A).Name.ToLowerInvariant();
                case TankGoalKind.BreedHybrid: return "Breed a " + SpeciesCatalog.FrogOf(A).ShortName + " × " + SpeciesCatalog.FrogOf(B).ShortName + " hybrid";
                case TankGoalKind.Stars: return "Have " + Target + (Target == 1 ? " star frog" : " star frogs") + " in the tank";
                case TankGoalKind.HappyMix: return "Keep " + A + " species and tank health at " + GoalBoard.HappyScore + " or more for " + Target + " minutes in a row";
                case TankGoalKind.WholeTheme: return "Build every kind of piece in the " + ThemeSets.All[A].Name;
                case TankGoalKind.Family: return "Raise a new family: " + Target + " froglets from new eggs";
                case TankGoalKind.Lineage: return "Keep one family line breeding true for " + Target + " generations";
                case TankGoalKind.DoubleMorph: return "Breed one frog that is both " + MorphName(A) + " and " + MorphName(B);
                case TankGoalKind.MutationsFound: return "Find " + Target + " different mutations in all";
                case TankGoalKind.Register: return Target == 1 ? "Register a species of your own" : "Register " + Target + " species of your own";
                case TankGoalKind.Colony: return "Grow a colony of " + Target + " " + ColonyName(w);
                case TankGoalKind.KeepForms: return "Keep " + Target + " different kinds of frog-made piece";
                case TankGoalKind.AwakePhoto: return "Take a 2-star photo of " + AwakeShots.Wanted((AwakeShot)A);
                case TankGoalKind.TeachStyle:
                    return "Teach your " + SpeciesCatalog.FrogOf(A).Name.ToLowerInvariant() + "s to like " + CultureState.Plural((ArtForm)B) + " best";
                case TankGoalKind.ShowStars: return "Win " + Target + (Target == 1 ? " star" : " stars") + " at one fashion show";
                case TankGoalKind.SparkedFamily: return "Raise " + Target + (Target == 1 ? " froglet" : " froglets") + " with the Spark from new eggs";
                case TankGoalKind.Gallery: return "Build a gallery: " + Target + " frog-made pieces you keep, all within " + CultureState.GalleryRadius + " m of the middle one";
                case TankGoalKind.SparkedKinds: return "Have grown frogs with the Spark in " + Target + " different species";
                case TankGoalKind.BringHome: return "Bring home " + Target + " finds from expeditions";
                case TankGoalKind.Trouble: return "Come through a storm or other trouble with " + Target + " stars or more";
                case TankGoalKind.DerbyWin: return Target == 1 ? "Win a frog derby race against Sheen Pets" : "Win " + Target + " frog derby races against Sheen Pets";
                case TankGoalKind.HomebredWin: return "Win a frog derby race with a frog bred in your own tank";
                case TankGoalKind.AllCups: return "Win all " + Target + " of Sheen Pets' derby cups";
                case TankGoalKind.HoldTalks: return Target == 1 ? "Bring two factions together for talks" : "Bring factions together for talks " + Target + " times";
                case TankGoalKind.Allies: return Target == 1 ? "Turn two factions into allies" : "Have " + Target + " alliances between your factions at once";
                case TankGoalKind.LongPeace: return "Keep " + A + " factions or more at peace, with an alliance and no feud, for " + Target + " minutes in a row";
                case TankGoalKind.LearnWords: return "Learn " + Target + " more words of frog";
                case TankGoalKind.SpeakUp: return Target == 1 ? "Say something to a faction in its own words" : "Say " + Target + " things to your factions in their own words";
                case TankGoalKind.WorkOutWords: return "Work out what " + Target + " words mean from what the frogs are doing";
                case TankGoalKind.Fluent: return "Know " + Target + " of the " + LanguageState.Meanings + " words of one faction's language";
                case TankGoalKind.LendHand: return Target == 1 ? "Lend the frogs a hand with something they are building" : "Lend the frogs a hand with their building " + Target + " times";
                case TankGoalKind.Invent: return "See your frogs invent " + (Target == 1 ? "something new" : Target + " new things");
                case TankGoalKind.WalkUpright: return "Have " + Target + " grown frogs that walk upright";
                case TankGoalKind.Village: return "Have a village: " + Target + " things built by your frogs in the tank at once";
                case TankGoalKind.HushCircle: return "Bring " + Target + " frogs of the Hush together, within " + GoalBoard.CircleRadius + " m of one of them";
                case TankGoalKind.JoinHush: return "Have " + Target + " frogs in the Hush";
                case TankGoalKind.Visions: return Target == 1 ? "Make one of the dream stone's visions come true" : "Make " + Target + " of the dream stone's visions come true";
                case TankGoalKind.FinishLine: return Target == 1 ? "Finish a Line: a trait one faction is known for" : "Finish " + Target + " Lines";
                case TankGoalKind.Explorer: return "Discover " + Target + " of the plants and curios only expeditions find";
                default: return "Have " + Target + (Target == 1 ? " whole landmark set" : " whole landmark sets") + " in the tank at once";
            }
        }

        /// <summary>A nudge in the right direction.</summary>
        public string Hint()
        {
            switch (Kind)
            {
                case TankGoalKind.Photo: return "Get close, and wait for the moment.";
                case TankGoalKind.Materials: return "Pick a material when you place walls, floors and bricks.";
                case TankGoalKind.Crowd: return "Put pieces close together, or put on a show.";
                case TankGoalKind.BreedMorph:
                case TankGoalKind.DoubleMorph: return "Frog cards show the colour genes each frog carries, hidden ones too.";
                case TankGoalKind.BreedMutation: return "Pair up frogs that carry it. Two copies are needed for hidden ones.";
                case TankGoalKind.BreedHybrid: return "A female only pairs with the other species when no male of her own kind is near.";
                case TankGoalKind.Stars: return "Frogs become stars by riding, performing, raising young and winning fights.";
                case TankGoalKind.Lineage: return "Keep frogs of the same kind together, and give them room.";
                case TankGoalKind.Register: return "A new kind must breed true for " + Simulation.Lineage.GenerationsToRegister + " generations.";
                case TankGoalKind.KeepForms: return "Click a frog-made piece to keep it. What you order in Culture is kept too.";
                case TankGoalKind.AwakePhoto: return AwakeShots.Hint((AwakeShot)A);
                case TankGoalKind.TeachStyle: return "In Culture, encourage it and order it. Keep the ones you like, and send the others back.";
                case TankGoalKind.ShowStars: return "Order outfits that fit the theme before you start.";
                case TankGoalKind.SparkedFamily: return "Only one parent needs the Spark, but two make it likelier.";
                case TankGoalKind.Gallery: return "Look at a spot and order pieces there, in Culture.";
                case TankGoalKind.BringHome: return "Turning back early keeps what is in the pack.";
                case TankGoalKind.Trouble: return "When a warning comes, build what helps and pick a plan in Trouble.";
                case TankGoalKind.DerbyWin: return "Build the course to suit your racer, in Derby.";
                case TankGoalKind.HomebredWin: return "Long legs sprint, claws climb, big frogs swim, bold frogs keep their nerve.";
                case TankGoalKind.AllCups: return "Each cup asks for something else. More than one racer helps.";
                case TankGoalKind.Explorer: return "Look for plants or curios, and take the hard trail.";
                case TankGoalKind.HoldTalks: return "Pick two of them in Factions, and something both would enjoy.";
                case TankGoalKind.Allies: return "Factions lists why two of them get on or don't. Room between their grounds helps.";
                case TankGoalKind.LongPeace: return "Settle trouble early: hold talks while two factions are only tense.";
                case TankGoalKind.LearnWords: return "Answer the word questions in Language, or just keep listening.";
                case TankGoalKind.SpeakUp: return "Language shows what you can say, and which words you still need.";
                case TankGoalKind.WorkOutWords: return "The clue is what the frog was doing when it said it.";
                case TankGoalKind.Fluent: return "Some words only come up in the rain, at night or after a fright.";
                case TankGoalKind.LendHand: return "Look in Inventions while they are building something.";
                case TankGoalKind.Invent: return "Pick what comes next in Inventions, and give them dry, open ground.";
                case TankGoalKind.WalkUpright: return "The young of an upright frog may walk upright too.";
                case TankGoalKind.Village: return "Let them build more of what they know, in Inventions, and leave them room.";
                case TankGoalKind.HushCircle: return "Say \"Come here\" in Language, or wait for a circle at night.";
                case TankGoalKind.JoinHush: return "Frogs with a Spark from both parents share the Hush once they are grown.";
                case TankGoalKind.Visions: return "Choose one in Future. Letting one go costs nothing.";
                case TankGoalKind.FinishLine: return "Pick a faction and a trait in Future, and give them room to breed.";
                case TankGoalKind.SparkedKinds: return "Leaps strike any species. A hybrid can carry the Spark across.";
                default: return "";
            }
        }

        private static string MorphName(byte m) => Morphs.Info((Morph)m).Name.ToLowerInvariant();

        private string ColonyName(World w)
        {
            foreach (var r in w.Registered) if (r.Type == Type) return r.Name;
            return "frogs of your own species";
        }

        private static string PhotoOf(ShotMoment m)
        {
            switch (m)
            {
                case ShotMoment.Eating: return "a frog catching its dinner";
                case ShotMoment.Leaping: return "a frog in mid-leap";
                case ShotMoment.Sleeping: return "a sleeping frog";
                case ShotMoment.Swimming: return "a frog having a swim";
                case ShotMoment.Playing: return "a frog at play";
                default: return "a frog";
            }
        }
    }

    /// <summary>
    /// The goal board (Phase 9, part 1): something to aim for, always. There is room for one quick
    /// goal, one for this sitting and one long project. An empty place offers three to pick from; a
    /// finished goal pays out and offers three more. Goals never run out, have no time limit and cost
    /// nothing to put aside, and nothing bad happens to a player who ignores them. They ask for a
    /// design, a decision or a discovery, never for upkeep.
    ///
    /// Unlike daily requests they also work in the sandbox, where they count toward the keeper rank
    /// only. The player can write goals of their own as well. Saved from version 63.
    /// </summary>
    public sealed class GoalBoard
    {
        public const int Sizes = 3, OffersEach = 3;
        public const int HappyScore = 80;
        /// <summary>The fewest stars a goal photo needs.</summary>
        public const int PhotoStars = 2;
        public const int MaxOwn = 6, MaxOwnLength = 60;
        /// <summary>How close frogs of the Hush must sit to one of them for a circle, in metres.</summary>
        public const int CircleRadius = 2;

        /// <summary>What a finished goal is worth, by size: Mastery, research points, and how many times a daily request's money.</summary>
        public static readonly int[] Xp = { 30, 120, 400 }, Research = { 0, 1, 4 }, Pay = { 1, 3, 10 };
        /// <summary>Points toward the keeper rank, by size.</summary>
        public static readonly int[] RankPoints = { 1, 3, 8 };

        private static readonly int[] RankAt = { 0, 5, 15, 35, 70, 120, 200 };
        private static readonly string[] RankNames =
        {
            "New keeper", "Frog friend", "Pond tender", "Tank artist", "Master keeper", "Frog whisperer", "Living legend",
        };

        /// <summary>The picked goal of each size, or null.</summary>
        public readonly TankGoal[] Active = new TankGoal[Sizes];
        /// <summary>What each empty place offers.</summary>
        public readonly List<TankGoal>[] Offers = { new List<TankGoal>(), new List<TankGoal>(), new List<TankGoal>() };
        /// <summary>Goals finished so far, by size.</summary>
        public readonly int[] Finished = new int[Sizes];
        /// <summary>The player's own goals, in their words.</summary>
        public readonly List<string> Own = new List<string>();

        public int FinishedTotal => Finished[0] + Finished[1] + Finished[2];
        public int Points => Finished[0] * RankPoints[0] + Finished[1] * RankPoints[1] + Finished[2] * RankPoints[2] + BonusPoints;
        /// <summary>Rank points won elsewhere: commissions, fashion shows, expedition finds and trouble, which save them.</summary>
        public int BonusPoints { get; private set; }

        /// <summary>Adds up the rank points won elsewhere again.</summary>
        public void CountBonus(World w) => BonusPoints = w.Commissions.Points + w.Culture.Points + w.Factions.Points + w.Language.Points + w.Tech.Points + w.Future.Points + ExpeditionBoard.Points(w) + w.Troubles.Points + w.Derby.Points;

        /// <summary>True when there is nothing on it to save.</summary>
        public bool Blank
        {
            get
            {
                if (FinishedTotal > 0 || Own.Count > 0) return false;
                for (int s = 0; s < Sizes; s++) if (Active[s] != null || Offers[s].Count > 0) return false;
                return true;
            }
        }

        private int RankIndex
        {
            get
            {
                int k = 0;
                while (k + 1 < RankAt.Length && Points >= RankAt[k + 1]) k++;
                return k;
            }
        }

        /// <summary>The keeper rank the finished goals add up to.</summary>
        public string Rank => RankNames[RankIndex];
        /// <summary>Points still needed for the next rank (0 at the top).</summary>
        public int ToNextRank => RankIndex + 1 < RankAt.Length ? RankAt[RankIndex + 1] - Points : 0;

        /// <summary>
        /// Whether the board is in use: not during a scenario (it has its own goals), and in the story
        /// only once Mastery is open, so the first two chapters are not crowded.
        /// </summary>
        public static bool Available(World w) => !w.InScenario && (w.Story == null || w.Story.MasteryOpen);

        /// <summary>True if a place is empty and has goals to pick from.</summary>
        public bool NeedsPick
        {
            get
            {
                for (int s = 0; s < Sizes; s++) if (Active[s] == null && Offers[s].Count > 0) return true;
                return false;
            }
        }

        public static string SizeName(GoalSize size) =>
            size == GoalSize.Quick ? "Quick goal" : size == GoalSize.Session ? "Goal for today" : "Long project";

        /// <summary>What finishing a goal of this size gives, in plain words.</summary>
        public static string RewardText(World w, GoalSize size)
        {
            int s = (int)size;
            string rank = RankPoints[s] + (RankPoints[s] == 1 ? " rank point" : " rank points");
            if (!w.Economy.Enabled) return rank;
            return Economy.Format(Money(w, size)) + ", " + Xp[s] + " Mastery, "
                + (Research[s] > 0 ? Research[s] + (Research[s] == 1 ? " research point, " : " research points, ") : "") + rank;
        }

        private static float Money(World w, GoalSize size) => RequestBoard.DailyReward(w) * Pay[(int)size];

        // ------------------------------------------------------------------ offering and picking

        /// <summary>Fills empty places with offers, and swaps out offers that have come true or can't be done any more.</summary>
        public void Refresh(World w)
        {
            if (!Available(w)) return;
            for (int s = 0; s < Sizes; s++)
            {
                if (Active[s] != null) continue;
                if (Offers[s].Count == 0 || Offers[s].Exists(g => !StillGood(w, g))) MakeOffers(w, (GoalSize)s);
            }
        }

        private static bool StillGood(World w, TankGoal g)
        {
            if (IsBreeding(g.Kind) && !CanBreed(w)) return false;
            if (g.Kind == TankGoalKind.Colony && !w.IsRegistered(g.Type)) return false;
            if (g.Kind == TankGoalKind.Trouble && w.Troubles.Level == TroubleLevel.Off) return false;
            if (g.Kind == TankGoalKind.TeachStyle && !ColonyHere(w, g.A)) return false;
            if (g.Kind >= TankGoalKind.HoldTalks && !StageAllows(w, g)) return false;
            return CountsFromPick(g.Kind) || Measure(w, g) < g.Target;
        }

        /// <summary>Kinds whose progress starts when the goal is picked; the others look at the tank as it is.</summary>
        private static bool CountsFromPick(TankGoalKind k) =>
            k == TankGoalKind.DerbyWin || k == TankGoalKind.HomebredWin || k == TankGoalKind.Trouble || k == TankGoalKind.BringHome || k == TankGoalKind.AwakePhoto || k == TankGoalKind.ShowStars || k == TankGoalKind.SparkedFamily
            || k == TankGoalKind.Photo || k == TankGoalKind.Crowd || k == TankGoalKind.HappyMix || k == TankGoalKind.Family
            || k == TankGoalKind.BreedMorph || k == TankGoalKind.BreedMutation || k == TankGoalKind.BreedHybrid || k == TankGoalKind.DoubleMorph
            || k == TankGoalKind.HoldTalks || k == TankGoalKind.LongPeace || k == TankGoalKind.LearnWords || k == TankGoalKind.SpeakUp || k == TankGoalKind.WorkOutWords
            || k == TankGoalKind.LendHand || k == TankGoalKind.Invent || k == TankGoalKind.Visions || k == TankGoalKind.FinishLine;

        /// <summary>What a kind that counts from the pick has counted so far in this tank; its progress is what is added to that.</summary>
        internal static int CountSoFar(World w, TankGoalKind k)
        {
            switch (k)
            {
                case TankGoalKind.BringHome: return w.Expeditions.FindsHome;
                case TankGoalKind.LearnWords: return w.Language.Learned;
                case TankGoalKind.WorkOutWords: return w.Language.WorkedOut;
                case TankGoalKind.Invent: return TankBuild.Bits(w.Tech.Invented);
                case TankGoalKind.Visions: return w.Future.Fulfilled;
                default: return w.Agents.NextId;
            }
        }

        private static bool IsBreeding(TankGoalKind k) =>
            k == TankGoalKind.SparkedFamily || (k >= TankGoalKind.BreedMorph && k <= TankGoalKind.BreedHybrid) || (k >= TankGoalKind.Family && k <= TankGoalKind.Colony);

        private static bool CanBreed(World w) => w.BreedingEnabled && w.FrogCount() >= 2;

        /// <summary>Three different goals for a place (fewer if the tank can't do that many).</summary>
        public void MakeOffers(World w, GoalSize size)
        {
            var had = new List<TankGoalKind>();
            foreach (var g in Offers[(int)size]) had.Add(g.Kind);
            Offers[(int)size].Clear();
            var rng = w.Random.Get("Goals");
            var pool = Possible(w, size, rng);
            // In an awakened tank one of the three is always about that, if there is one.
            var awake = pool.FindAll(g => g.NeedsAwakening && !had.Contains(g.Kind));
            if (awake.Count > 0)
            {
                var first = awake[rng.Range(0, awake.Count)];
                Offers[(int)size].Add(first);
                pool.Remove(first);
            }
            // Something new first: kinds that were just on offer only come back when there is nothing else.
            for (int pass = 0; pass < 2; pass++)
            {
                var fresh = pool.FindAll(g => pass == 1 || !had.Contains(g.Kind));
                while (fresh.Count > 0 && Offers[(int)size].Count < OffersEach)
                {
                    int k = rng.Range(0, fresh.Count);
                    Offers[(int)size].Add(fresh[k]);
                    pool.Remove(fresh[k]);
                    fresh.RemoveAt(k);
                }
            }
        }

        /// <summary>Picks one of the offers for a place. The other two go.</summary>
        public bool Pick(World w, GoalSize size, int offer)
        {
            int s = (int)size;
            if (Active[s] != null || offer < 0 || offer >= Offers[s].Count) return false;
            var g = Offers[s][offer];
            Offers[s].Clear();
            g.SinceId = CountSoFar(w, g.Kind);
            g.Progress = CountsFromPick(g.Kind) ? 0f : Measure(w, g);
            Active[s] = g;
            return true;
        }

        /// <summary>Puts the picked goal of a size aside, free, and offers three others.</summary>
        public void PutAside(World w, GoalSize size)
        {
            int s = (int)size;
            if (Active[s] == null) return;
            Offers[s].Clear();
            Offers[s].Add(Active[s]); // so the same kind isn't offered straight back
            Active[s] = null;
            MakeOffers(w, size);
        }

        /// <summary>One goal of every kind of this size that the tank could do from here.</summary>
        public static List<TankGoal> Possible(World w, GoalSize size, SeededRandom rng)
        {
            var list = new List<TankGoal>();
            void Add(TankGoalKind kind, int target, int a = 0, int b = 0, int type = 0) =>
                list.Add(new TankGoal { Kind = kind, Target = target, A = (byte)a, B = (byte)b, Type = type });
            bool room = w.Parts.Count + 6 <= PartStore.MaxParts;
            bool breed = CanBreed(w);
            if (w.Awakening.On)
            {
                AddAwakened(w, size, rng, Add);
                AddLaterStages(w, size, rng, list);
            }
            var sets = ThemeSets.Unlocked(w);
            int pieces = w.Parts.PlayPieces.Count;

            if (size == GoalSize.Quick)
            {
                var shots = new List<ShotMoment> { ShotMoment.Eating, ShotMoment.Leaping, ShotMoment.Sleeping, ShotMoment.Swimming };
                if (pieces > 0) shots.Add(ShotMoment.Playing);
                Add(TankGoalKind.Photo, 1, (int)shots[rng.Range(0, shots.Count)]);
                if (room)
                {
                    if (sets.Count > 0)
                    {
                        int set = sets[rng.Range(0, sets.Count)];
                        Add(TankGoalKind.ThemeCorner, ThemeSets.CountIn(w, set) + 3, set);
                    }
                    int kinds = PartKindsUsed(w), canUse = 0, playKinds = 0;
                    foreach (var info in Parts.All)
                    {
                        if (Parts.FrogsOnly(info.Kind) || !w.Economy.PartUnlocked(info.Kind)) continue;
                        canUse++;
                        if (Playground.IsPiece(info.Kind)) playKinds++;
                    }
                    if (kinds + 3 <= canUse) Add(TankGoalKind.PartKinds, kinds + 3);
                    int materials = MaterialsUsed(w);
                    if (materials + 2 <= PartMaterials.All.Length) Add(TankGoalKind.Materials, materials + 2);
                    int play = PlayKindsUsed(w);
                    if (play < playKinds) Add(TankGoalKind.PlayKinds, Math.Min(playKinds, play + 2));
                }
                if (pieces >= 4 && LandFrogs(w) >= 8) Add(TankGoalKind.Crowd, rng.Range(3, 6));
                return list;
            }

            if (size == GoalSize.Session)
            {
                Add(TankGoalKind.BringHome, rng.Range(3, 6));
                if (w.Troubles.Level != TroubleLevel.Off) Add(TankGoalKind.Trouble, 2);
                Add(TankGoalKind.DerbyWin, rng.Range(1, 3));
                if (breed) Add(TankGoalKind.HomebredWin, 1);
                if (breed)
                {
                    // Only what the tank's own genes can show within a generation or so: one copy of a
                    // dominant gene, or two of a hidden one.
                    var morphs = new List<int>();
                    for (int m = 0; m < Morphs.Count; m++) if (CopiesAbout(w, (Morph)m) >= (Morphs.Info((Morph)m).Dominance == Dominance.Dominant ? 1 : 2)) morphs.Add(m);
                    if (morphs.Count > 0) Add(TankGoalKind.BreedMorph, 1, morphs[rng.Range(0, morphs.Count)]);
                    var muts = new List<int>();
                    for (int m = 0; m < Mutations.RandomCount; m++) if (CopiesAbout(w, (Mutation)m) >= (Mutations.Info((Mutation)m).Dominant ? 1 : 2)) muts.Add(m);
                    if (muts.Count > 0) Add(TankGoalKind.BreedMutation, 1, muts[rng.Range(0, muts.Count)]);
                    var pairs = new List<int>();
                    for (int x = 0; x < SpeciesCatalog.Frogs.Length; x++)
                        for (int y = x + 1; y < SpeciesCatalog.Frogs.Length; y++)
                            if (SpeciesCatalog.CanInterbreed((byte)x, (byte)y) && w.Economy.SpeciesUnlocked((byte)x) && w.Economy.SpeciesUnlocked((byte)y))
                                pairs.Add(x * 8 + y);
                    if (pairs.Count > 0)
                    {
                        int p = pairs[rng.Range(0, pairs.Count)];
                        Add(TankGoalKind.BreedHybrid, 1, p / 8, p % 8);
                    }
                    Add(TankGoalKind.Family, rng.Range(4, 9));
                }
                int stars = w.Moments.Stars(w).Count;
                if (stars < 12) Add(TankGoalKind.Stars, stars + (stars == 0 ? 1 : 2));
                int species = RequestBoard.SpeciesPresent(w), open = RequestBoard.UnlockedSpecies(w);
                Add(TankGoalKind.HappyMix, 10, Math.Max(1, Math.Min(open, species + 1)));
                if (room)
                {
                    var unfinished = sets.FindAll(s => !IsWhole(w, s));
                    if (unfinished.Count > 0)
                    {
                        int set = unfinished[rng.Range(0, unfinished.Count)];
                        Add(TankGoalKind.WholeTheme, ThemeSets.All[set].Parts.Length, set);
                    }
                }
                return list;
            }

            int known = ExpeditionBoard.PartsKnown(w), all = 2 * ExpeditionBoard.Places.Length;
            if (known < all) Add(TankGoalKind.Explorer, Math.Min(all, known + 3));
            Add(TankGoalKind.AllCups, DerbyBoard.Cups.Length);
            if (breed)
            {
                int gen = LongestLine(w);
                if (gen < 100) Add(TankGoalKind.Lineage, Math.Max(5, gen + 3));
                int m1 = rng.Range(0, Morphs.Count), m2 = (m1 + rng.Range(1, Morphs.Count)) % Morphs.Count;
                Add(TankGoalKind.DoubleMorph, 1, m1, m2);
                int found = TankBuild.Bits(w.DiscoveredMutations & ((1u << Mutations.RandomCount) - 1));
                if (found < Mutations.RandomCount) Add(TankGoalKind.MutationsFound, Math.Min(Mutations.RandomCount, found + 3));
                Add(TankGoalKind.Register, w.Registered.Count + 1);
                if (w.Registered.Count > 0)
                {
                    int type = w.Registered[rng.Range(0, w.Registered.Count)].Type;
                    int now = w.CountOfType(type);
                    if (now + 5 <= w.FrogLimit) Add(TankGoalKind.Colony, Math.Max(10, now + 5), type: type);
                }
            }
            int whole = WholeSets(w);
            if (room && whole < sets.Count) Add(TankGoalKind.WholeThemes, Math.Min(sets.Count, whole + 2));
            return list;
        }

        private delegate void AddGoal(TankGoalKind kind, int target, int a = 0, int b = 0, int type = 0);

        /// <summary>The goals about what awakened frogs do (Alternative reality).</summary>
        private static void AddAwakened(World w, GoalSize size, SeededRandom rng, AddGoal add)
        {
            var c = w.Culture;
            bool culture = CultureState.Active(w);
            AwakeningState.CountSparked(w, out _, out int sparked);
            if (size == GoalSize.Quick)
            {
                if (!culture) return;
                int forms = c.KeptForms(w);
                if (forms < CultureState.Forms) add(TankGoalKind.KeepForms, Math.Min(CultureState.Forms, forms + 2));
                add(TankGoalKind.AwakePhoto, 1, rng.Range(0, AwakeShots.CountIn(w)));
            }
            else if (size == GoalSize.Session)
            {
                if (sparked > 0 && CanBreed(w)) add(TankGoalKind.SparkedFamily, rng.Range(3, 6));
                if (!culture) return;
                if (c.Dressed.Count >= CultureState.Models) add(TankGoalKind.ShowStars, c.ShowStars >= 3 ? 3 : 2);
                var colonies = new List<int>();
                for (int s = 0; s < c.Styles.Length; s++) if (c.Styles[s].Known && ColonyHere(w, s)) colonies.Add(s);
                if (colonies.Count == 0) return;
                int species = colonies[rng.Range(0, colonies.Count)];
                int form = ((int)c.Styles[species].Favourite + rng.Range(1, CultureState.Forms)) % CultureState.Forms;
                add(TankGoalKind.TeachStyle, 1, species, form);
            }
            else
            {
                int gallery = c.BiggestGallery(w);
                if (culture && gallery + 4 <= CultureState.MaxWorks) add(TankGoalKind.Gallery, Math.Max(8, gallery + 4));
                int kinds = SparkedSpecies(w), most = RequestBoard.UnlockedSpecies(w);
                if (sparked > 0 && kinds < most) add(TankGoalKind.SparkedKinds, Math.Min(most, kinds + 2));
            }
        }

        /// <summary>The goals about factions, language, inventions and the far future, each from its stage on.</summary>
        private static void AddLaterStages(World w, GoalSize size, SeededRandom rng, List<TankGoal> list)
        {
            if (!FactionState.Active(w)) return;
            void Add(TankGoalKind kind, int target, int a = 0)
            {
                var g = new TankGoal { Kind = kind, Target = target, A = (byte)a };
                if (StillGood(w, g)) list.Add(g);
            }
            if (size == GoalSize.Quick)
            {
                Add(TankGoalKind.HoldTalks, 1);
                Add(TankGoalKind.LearnWords, rng.Range(2, 5));
                Add(TankGoalKind.SpeakUp, rng.Range(1, 3));
                Add(TankGoalKind.LendHand, rng.Range(1, 3));
                Add(TankGoalKind.HushCircle, Math.Max(3, HushTogether(w) + 1));
            }
            else if (size == GoalSize.Session)
            {
                Add(TankGoalKind.Allies, Alliances(w) + 1);
                Add(TankGoalKind.WorkOutWords, rng.Range(4, 7));
                Add(TankGoalKind.Invent, Math.Min(2, Math.Max(1, LeftToInvent(w))));
                TechState.CountUpright(w, out _, out int upright);
                Add(TankGoalKind.WalkUpright, upright + 2);
                Add(TankGoalKind.JoinHush, InHush(w) + 3);
                Add(TankGoalKind.Visions, rng.Range(1, 3));
            }
            else
            {
                Add(TankGoalKind.LongPeace, 20, Math.Max(2, Math.Min(3, w.Factions.Known.Count)));
                Add(TankGoalKind.Fluent, BestKnown(w) < 18 ? 18 : LanguageState.Meanings);
                int built = w.Tech.Built.Count;
                Add(TankGoalKind.Village, built < 8 ? 12 : Math.Min(TechState.VillageMost, built + 4));
                Add(TankGoalKind.FinishLine, 1);
            }
        }

        /// <summary>Whether a goal of stages 3 to 6 can still be done: its stage is open, and what it needs is there.</summary>
        private static bool StageAllows(World w, TankGoal g)
        {
            int known = w.Factions.Known.Count;
            switch (g.Kind)
            {
                case TankGoalKind.HoldTalks: return FactionState.Active(w) && known >= 2;
                case TankGoalKind.Allies: return FactionState.Active(w) && g.Target <= known * (known - 1) / 2;
                case TankGoalKind.LongPeace: return FactionState.Active(w) && known >= g.A;
                case TankGoalKind.LearnWords:
                case TankGoalKind.WorkOutWords: return LanguageState.Active(w) && w.Language.UnknownWords >= g.Target;
                case TankGoalKind.SpeakUp: return LanguageState.Active(w) && w.Language.CanSaySomething(w);
                case TankGoalKind.Fluent: return LanguageState.Active(w) && w.Language.Tongues.Count > 0;
                case TankGoalKind.LendHand: return TechState.Active(w) && w.Tech.CanBuildMore(w);
                case TankGoalKind.Invent: return TechState.Active(w) && LeftToInvent(w) >= g.Target;
                case TankGoalKind.WalkUpright:
                    TechState.CountUpright(w, out _, out int upright);
                    return TechState.Active(w) && upright > 0 && CanBreed(w);
                case TankGoalKind.Village:
                    return TechState.Active(w) && w.Tech.Copies && g.Target <= TechState.VillageMost && w.Parts.Count + g.Target - w.Tech.Built.Count <= PartStore.MaxParts;
                case TankGoalKind.HushCircle: return FutureState.Active(w) && InHush(w) >= g.Target;
                case TankGoalKind.JoinHush:
                    AwakeningState.CountSparked(w, out _, out int sparked);
                    return FutureState.Active(w) && sparked >= 2 && CanBreed(w);
                case TankGoalKind.Visions: return FutureState.Active(w) && w.Tech.Has(Invention.DreamStone);
                case TankGoalKind.FinishLine:
                    return FutureState.Active(w) && CanBreed(w)
                        && (w.Future.LineFaction != 0 || w.Factions.Known.Exists(f => FutureState.LineChoices(w, f).Count > 0));
                default: return true;
            }
        }

        private static int Alliances(World w)
        {
            int n = 0;
            foreach (var b in w.Factions.Bonds) if (b.Allied) n++;
            return n;
        }

        private static bool AtPeace(World w, int factions) =>
            FactionState.Active(w) && w.Factions.Known.Count >= factions && Alliances(w) > 0 && !w.Factions.Bonds.Exists(b => b.Feud);

        /// <summary>What the frogs have yet to invent (the dream stone only counts in the far future).</summary>
        private static int LeftToInvent(World w) =>
            TechState.Inventions - TankBuild.Bits(w.Tech.Invented) - (FutureState.Active(w) || w.Tech.Has(Invention.DreamStone) ? 0 : 1);

        /// <summary>Words known in the language the player knows best.</summary>
        private static int BestKnown(World w)
        {
            int best = 0;
            foreach (var t in w.Language.Tongues) best = Math.Max(best, t.KnownCount);
            return best;
        }

        private static int InHush(World w)
        {
            int n = 0;
            for (int i = 0; i < w.Agents.Count; i++) if (FutureState.InHush(w.Agents, i)) n++;
            return n;
        }

        /// <summary>The most frogs of the Hush sitting close to one of them, that one included.</summary>
        private static int HushTogether(World w)
        {
            var a = w.Agents;
            var hush = new List<int>();
            for (int i = 0; i < a.Count; i++) if (FutureState.InHush(a, i)) hush.Add(i);
            int best = 0;
            foreach (int i in hush)
            {
                int n = 0;
                foreach (int j in hush)
                {
                    float dx = a.PosX[i] - a.PosX[j], dz = a.PosZ[i] - a.PosZ[j];
                    if (dx * dx + dz * dz <= CircleRadius * CircleRadius) n++;
                }
                best = Math.Max(best, n);
            }
            return best;
        }

        /// <summary>Whether a species has a grown frog with the Spark, to learn from its patron.</summary>
        private static bool ColonyHere(World w, int species)
        {
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
                if (a.Kind[i] == AgentKind.Frog && a.Species[i] == species && a.Stage[i] >= LifeStage.Juvenile && AwakeningState.HasSpark(a, i)) return true;
            return false;
        }

        private static int SparkedSpecies(World w)
        {
            int n = 0;
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) if (ColonyHere(w, s)) n++;
            return n;
        }

        // ------------------------------------------------------------------ progress

        /// <summary>Checks the picked goals (once a second) and pays the ones that are done.</summary>
        public void Update(World w, float dt)
        {
            if (!Available(w)) return;
            for (int s = 0; s < Sizes; s++)
            {
                var g = Active[s];
                if (g == null) continue;
                if (g.Kind == TankGoalKind.HappyMix)
                {
                    // Tank health looks at every frog, so it is only worked out when the species are there.
                    bool happy = RequestBoard.SpeciesPresent(w) >= g.A && TankHealth.Compute(w).Score >= HappyScore;
                    g.Progress = happy ? g.Progress + dt / 60f : 0f;
                }
                else if (g.Kind == TankGoalKind.LongPeace) g.Progress = AtPeace(w, g.A) ? g.Progress + dt / 60f : 0f;
                else if (g.Kind == TankGoalKind.Photo || g.Kind == TankGoalKind.AwakePhoto || g.Kind == TankGoalKind.ShowStars || g.Kind == TankGoalKind.Trouble
                    || g.Kind == TankGoalKind.DerbyWin || g.Kind == TankGoalKind.HomebredWin) { } // the camera and the judge tell the board
                else if (CountsFromPick(g.Kind)) g.Progress = Math.Max(g.Progress, Measure(w, g)); // a frog that moves on still counts
                else g.Progress = Measure(w, g);
                if (g.Done) Finish(w, g);
            }
        }

        /// <summary>The game took a photo: counts if it is good enough and shows what a goal asks for.</summary>
        /// <param name="awake">What the frog did that only awakened frogs do (one bit per <see cref="AwakeShot"/>).</param>
        public void NotePhoto(World w, ShotMoment doing, int stars, byte awake = 0)
        {
            var g = Active[(int)GoalSize.Quick];
            if (g == null || stars < PhotoStars || !Available(w)) return;
            bool wanted = g.Kind == TankGoalKind.Photo ? (ShotMoment)g.A == doing : g.Kind == TankGoalKind.AwakePhoto && (awake & (1 << g.A)) != 0;
            if (!wanted) return;
            g.Progress = g.Target;
            Finish(w, g);
        }

        /// <summary>A fashion show just ended.</summary>
        public void NoteShow(World w, int stars) => NoteStars(w, TankGoalKind.ShowStars, stars);

        /// <summary>A piece of trouble is over.</summary>
        public void NoteTrouble(World w, int stars) => NoteStars(w, TankGoalKind.Trouble, stars);

        /// <summary>Something a goal counts just happened: talks were held, the player spoke or helped, a Line was finished.</summary>
        public void Note(World w, TankGoalKind kind)
        {
            var g = Active[(int)TankGoal.SizeOf(kind)];
            if (g == null || g.Kind != kind || !Available(w)) return;
            g.Progress++;
            if (g.Done) Finish(w, g);
        }

        /// <summary>A derby race against Sheen Pets is over.</summary>
        public void NoteDerby(World w, bool won, bool homebred)
        {
            var g = Active[(int)GoalSize.Session];
            if (g == null || !won || !Available(w)) return;
            if (g.Kind != TankGoalKind.DerbyWin && !(g.Kind == TankGoalKind.HomebredWin && homebred)) return;
            g.Progress++;
            if (g.Done) Finish(w, g);
        }

        private void NoteStars(World w, TankGoalKind kind, int stars)
        {
            var g = Active[(int)GoalSize.Session];
            if (g == null || g.Kind != kind || !Available(w)) return;
            g.Progress = Math.Max(g.Progress, stars);
            if (g.Done) Finish(w, g);
        }

        private void Finish(World w, TankGoal g)
        {
            int s = (int)g.Size;
            Active[s] = null;
            string before = Rank;
            Finished[s]++;
            string text = "Goal done: " + g.Describe(w) + "!";
            if (w.Economy.Enabled)
            {
                float money = Money(w, g.Size);
                w.Economy.Earn(money);
                w.Economy.AddResearchPoints(Research[s]);
                w.Build.AddXp(w, Xp[s]);
                text += " +" + Economy.Format(money) + ".";
            }
            if (Rank != before) text += " You are now a " + Rank.ToLowerInvariant() + "!";
            w.Announce(text + " Pick your next one in Goals.");
            Offers[s].Clear();
            Offers[s].Add(g); // so the same kind isn't offered straight back
            MakeOffers(w, g.Size);
        }

        /// <summary>How far along a goal is right now.</summary>
        public static float Measure(World w, TankGoal g)
        {
            switch (g.Kind)
            {
                case TankGoalKind.ThemeCorner: return ThemeSets.CountIn(w, g.A);
                case TankGoalKind.PartKinds: return PartKindsUsed(w);
                case TankGoalKind.Materials: return MaterialsUsed(w);
                case TankGoalKind.PlayKinds: return PlayKindsUsed(w);
                case TankGoalKind.Crowd: return EconomySystem.Riders(w);
                case TankGoalKind.BreedMorph: return NewlyBred(w, g, i => Morphs.Strength(w.Agents.Genes[i].Morphs, (Morph)g.A) >= 1f);
                case TankGoalKind.BreedMutation: return NewlyBred(w, g, i => Mutations.Shows(w.Agents.Genes[i].Visible, (Mutation)g.A));
                case TankGoalKind.BreedHybrid: return NewlyBred(w, g, i => IsCross(w.Agents, i, g.A, g.B));
                case TankGoalKind.Stars: return w.Moments.Stars(w).Count;
                case TankGoalKind.WholeTheme: return KindsOfSet(w, g.A);
                case TankGoalKind.Family: return NewlyBred(w, g, i => true);
                case TankGoalKind.Lineage: return LongestLine(w);
                case TankGoalKind.DoubleMorph:
                    return NewlyBred(w, g, i => Morphs.Strength(w.Agents.Genes[i].Morphs, (Morph)g.A) >= 1f && Morphs.Strength(w.Agents.Genes[i].Morphs, (Morph)g.B) >= 1f);
                case TankGoalKind.MutationsFound: return TankBuild.Bits(w.DiscoveredMutations & ((1u << Mutations.RandomCount) - 1));
                case TankGoalKind.Register: return w.Registered.Count;
                case TankGoalKind.Colony: return w.CountOfType(g.Type);
                case TankGoalKind.WholeThemes: return WholeSets(w);
                case TankGoalKind.KeepForms: return w.Culture.KeptForms(w);
                case TankGoalKind.TeachStyle: return w.Culture.Styles[g.A].Known && (byte)w.Culture.Styles[g.A].Favourite == g.B ? 1f : 0f;
                case TankGoalKind.SparkedFamily: return NewlyBred(w, g, i => AwakeningState.HasSpark(w.Agents, i));
                case TankGoalKind.Gallery: return w.Culture.BiggestGallery(w);
                case TankGoalKind.SparkedKinds: return SparkedSpecies(w);
                case TankGoalKind.BringHome:
                case TankGoalKind.LearnWords:
                case TankGoalKind.WorkOutWords:
                case TankGoalKind.Invent:
                case TankGoalKind.Visions: return CountSoFar(w, g.Kind) - g.SinceId;
                case TankGoalKind.Allies: return Alliances(w);
                case TankGoalKind.Fluent: return BestKnown(w);
                case TankGoalKind.WalkUpright:
                    TechState.CountUpright(w, out _, out int upright);
                    return upright;
                case TankGoalKind.Village: return w.Tech.Built.Count;
                case TankGoalKind.HushCircle: return HushTogether(w);
                case TankGoalKind.JoinHush: return InHush(w);
                case TankGoalKind.AllCups: return w.Derby.CupsWon;
                case TankGoalKind.Explorer: return ExpeditionBoard.PartsKnown(w);
                default: return g.Progress;
            }
        }

        // ------------------------------------------------------------------ the player's own goals

        /// <summary>Adds a goal in the player's own words. False if it is empty or the list is full.</summary>
        public bool AddOwn(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || Own.Count >= MaxOwn) return false;
            if (text.Length > MaxOwnLength) text = text.Substring(0, MaxOwnLength);
            Own.Add(text);
            return true;
        }

        public void RemoveOwn(int index)
        {
            if (index >= 0 && index < Own.Count) Own.RemoveAt(index);
        }

        // ------------------------------------------------------------------ helpers

        private static int LandFrogs(World w)
        {
            int n = 0;
            for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) n++;
            return n;
        }

        /// <summary>Froglets and older, with a mother in this tank, laid after the goal was picked.</summary>
        private static int NewlyBred(World w, TankGoal g, Func<int, bool> fits)
        {
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
                if (a.IsLandFrog(i) && a.Id[i] >= g.SinceId && a.MotherId[i] != 0 && fits(i)) n++;
            return n;
        }

        private static bool IsCross(AgentStore a, int i, byte x, byte y)
        {
            var g = a.Genes[i];
            return g.IsHybrid && ((a.Species[i] == x && g.HybridSpecies == y) || (a.Species[i] == y && g.HybridSpecies == x));
        }

        private static int CopiesAbout(World w, Morph m)
        {
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Frog) n += Morphs.Copies(a.Genes[i].Morphs, m);
            return n;
        }

        private static int CopiesAbout(World w, Mutation m)
        {
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Frog) n += Mutations.Copies(a.Genes[i].Alleles, m);
            return n;
        }

        private static int LongestLine(World w)
        {
            var a = w.Agents;
            int best = 0;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) best = Math.Max(best, a.Genes[i].Generation);
            return best;
        }

        private static int PartKindsUsed(World w)
        {
            var kinds = new HashSet<PartKind>();
            foreach (var p in w.Parts.All) if (!Parts.FrogsOnly(p.Kind)) kinds.Add(p.Kind);
            return kinds.Count;
        }

        internal static int PlayKindsUsed(World w)
        {
            var kinds = new HashSet<PartKind>();
            foreach (var p in w.Parts.All) if (Playground.IsPiece(p.Kind)) kinds.Add(p.Kind);
            return kinds.Count;
        }

        private static int MaterialsUsed(World w)
        {
            var used = new HashSet<PartMaterial>();
            foreach (var p in w.Parts.All) if (PartMaterials.Takes(p.Kind)) used.Add(p.Material);
            return used.Count;
        }

        /// <summary>How many different kinds of a landmark set's pieces are in the tank.</summary>
        private static int KindsOfSet(World w, int set)
        {
            var kinds = new HashSet<PartKind>();
            foreach (var p in w.Parts.All) if (Array.IndexOf(ThemeSets.All[set].Parts, p.Kind) >= 0) kinds.Add(p.Kind);
            return kinds.Count;
        }

        private static bool IsWhole(World w, int set) => KindsOfSet(w, set) >= ThemeSets.All[set].Parts.Length;

        private static int WholeSets(World w)
        {
            int n = 0;
            for (int s = 0; s < ThemeSets.Count; s++) if (IsWhole(w, s)) n++;
            return n;
        }
    }

    /// <summary>The goal board, once a second: offers for empty places, and progress on picked goals.</summary>
    public sealed class GoalSystem : ISimSystem
    {
        public string Name => "Goals";
        public int TicksPerSecond => 1;

        private int _wait;

        public void Tick(World world, float dt)
        {
            world.Goals.Update(world, dt);
            if (_wait-- > 0) return;
            _wait = 4; // offers change slowly
            world.Goals.Refresh(world);
        }
    }
}
