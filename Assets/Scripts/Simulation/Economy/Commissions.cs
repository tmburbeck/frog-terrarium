using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>One thing a client asks for. Never reorder: saves store the number.</summary>
    public enum BriefNeed : byte
    {
        /// <summary>Pieces of a landmark set (A).</summary>
        Landmarks = 0,
        Plants = 1,
        Lights = 2,
        /// <summary>Playground, band or games pieces.</summary>
        Play = 3,
        Paths = 4,
        /// <summary>Pieces made of a material (A).</summary>
        Material = 5,
        /// <summary>Pieces of a colour (A is a <see cref="BriefColour"/>).</summary>
        Colour = 6,
        /// <summary>Hides, plants and other cover frogs feel safe under.</summary>
        Hides = 7,
        /// <summary>Water within the exhibit: a pool, or a piece frogs can drink from.</summary>
        Water = 8,
        /// <summary>Grown frogs of a species (A) that hatched in this tank.</summary>
        RaisedFrogs = 9,
        /// <summary>Frogs that hatched in this tank and show a colour morph (A).</summary>
        MorphFrogs = 10,
        // Alternative reality (from save version 66): only asked in the culture stage.
        /// <summary>Pieces the frogs made and the player keeps.</summary>
        FrogArt = 11,
        /// <summary>Frogs with the Spark that hatched in this tank.</summary>
        SparkFrogs = 12,
        /// <summary>Frogs wearing something they made.</summary>
        DressedFrogs = 13,
    }

    /// <summary>The colours clients ask for. Never reorder: saves store the number.</summary>
    public enum BriefColour : byte { Red = 0, Gold = 1, Green = 2, Blue = 3, Purple = 4, White = 5 }

    /// <summary>What happens during an opening night. Never reorder: saves store the number.</summary>
    public enum OpeningAct : byte
    {
        /// <summary>Every frog feels like playing.</summary>
        Show = 0,
        /// <summary>Crickets are let out in the exhibit, and frogs come to hunt.</summary>
        Feeding = 1,
        /// <summary>Soft music: every frog calms down.</summary>
        QuietEvening = 2,
    }

    /// <summary>One line of a brief.</summary>
    public struct BriefLine
    {
        public BriefNeed Need;
        public byte A;
        public int Target;

        public string Describe()
        {
            string n = Target + " ";
            switch (Need)
            {
                case BriefNeed.Landmarks: return n + "pieces from the " + ThemeSets.All[A].Name;
                case BriefNeed.Plants: return n + "plants";
                case BriefNeed.Lights: return n + "lights";
                case BriefNeed.Play: return n + "playground, band or games pieces";
                case BriefNeed.Paths: return n + "path pieces";
                case BriefNeed.Material: return n + "pieces made of " + PartMaterials.Info((PartMaterial)A).Name.ToLowerInvariant();
                case BriefNeed.Colour: return n + ColourName() + " pieces";
                case BriefNeed.Hides: return n + "pieces frogs can hide under";
                case BriefNeed.Water: return "Water in the exhibit";
                case BriefNeed.FrogArt: return n + "frog-made pieces that you keep";
                case BriefNeed.SparkFrogs: return n + (Target == 1 ? "frog" : "frogs") + " with the Spark, raised in your tank";
                case BriefNeed.DressedFrogs: return n + "dressed-up " + (Target == 1 ? "frog" : "frogs");
                case BriefNeed.RaisedFrogs:
                    return n + Words.InText(SpeciesCatalog.FrogOf(A).Name) + (Target == 1 ? "" : "s") + " raised in your tank";
                default: return n + Morphs.Info((Morph)A).Name.ToLowerInvariant() + (Target == 1 ? " frog" : " frogs") + " raised in your tank";
            }
        }

        private string ColourName() => ((BriefColour)A).ToString().ToLowerInvariant();

        /// <summary>Frogs count wherever they are in the tank; everything else has to be in the exhibit.</summary>
        public bool IsFrogs => Need >= BriefNeed.RaisedFrogs && Need != BriefNeed.FrogArt;

        /// <summary>Whether A names something that exists (for reading saves).</summary>
        public bool Fits
        {
            get
            {
                if (Target < 1) return false;
                switch (Need)
                {
                    case BriefNeed.Landmarks: return A < ThemeSets.Count;
                    case BriefNeed.Material: return A < PartMaterials.All.Length;
                    case BriefNeed.Colour: return A <= (byte)BriefColour.White;
                    case BriefNeed.RaisedFrogs: return A < SpeciesCatalog.Frogs.Length;
                    case BriefNeed.MorphFrogs: return A < Morphs.Count;
                    default: return Need <= BriefNeed.DressedFrogs;
                }
            }
        }
    }

    /// <summary>A kind of client: who they are, what they want and which act suits them.</summary>
    public sealed class ClientInfo
    {
        public string Name, Title, Text;
        public OpeningAct Likes;
        /// <summary>Only comes to a tank whose frogs have a culture (Alternative reality).</summary>
        public bool Awake;
        /// <summary>What they ask for at the smallest size, with the numbers for a first commission.</summary>
        public BriefNeed[] Needs;
        public int[] Counts;
    }

    /// <summary>A client's commission: on offer, or taken. Saved from version 64.</summary>
    public sealed class Commission
    {
        /// <summary>Index in <see cref="CommissionBoard.Clients"/>.</summary>
        public byte Client;
        /// <summary>0 small, 1 medium, 2 grand.</summary>
        public byte Size;
        public readonly List<BriefLine> Brief = new List<BriefLine>();

        /// <summary>The next part id when it was taken: only pieces placed after that are part of the exhibit.</summary>
        public int SincePart;
        /// <summary>The result of the last opening night, 0 to 100 (-1 = none yet), and the best one.</summary>
        public int LastScore = -1, BestScore = -1;
        /// <summary>When the opening night that is on now ends (negative = none), and when the next may start.</summary>
        public double OpenUntil = -1.0, NextOpening = -1.0;
        public OpeningAct Act;
        /// <summary>Added up over the opening: frogs at the exhibit each second, and the seconds.</summary>
        public float Guests, Seconds;

        public ClientInfo Info => CommissionBoard.Clients[Client];
        public bool IsOpen => OpenUntil >= 0.0;
        public string SizeName => Size == 0 ? "Small" : Size == 1 ? "Medium" : "Grand";
    }

    /// <summary>One line of the judge's notes.</summary>
    public struct JudgeNote
    {
        public string Name;
        public int Points, Most;
        /// <summary>How to do better, or empty.</summary>
        public string Tip;
    }

    /// <summary>What the exhibit looks like right now: where it is, how much of the brief it meets, and the notes so far.</summary>
    public sealed class ExhibitReport
    {
        /// <summary>The middle of the exhibit, and how many new pieces are in it and outside it.</summary>
        public float X, Z;
        public int Pieces, Outside;
        /// <summary>How much of each line of the brief is there.</summary>
        public int[] Have = new int[0];
        public int LinesMet;
        /// <summary>Everything except the opening night itself.</summary>
        public readonly List<JudgeNote> Notes = new List<JudgeNote>();

        public int Points
        {
            get { int n = 0; foreach (var k in Notes) n += k.Points; return n; }
        }
    }

    /// <summary>A finished commission, for the list of past work.</summary>
    public struct PastCommission
    {
        public byte Client, Size, Stars;
    }

    /// <summary>
    /// Commissions (Phase 9, part 2). A client brings a brief: things to build, and frogs to raise. The
    /// player takes it, plans and builds a new exhibit anywhere in the tank, breeds the frogs, then
    /// picks an act and holds an opening night, which a judge scores out of 100. The result can be
    /// taken, or the exhibit improved and shown again.
    ///
    /// Only pieces placed after taking the commission count, and only those within
    /// <see cref="ExhibitRadius"/> of the exhibit's middle, so each one is a new piece of design.
    /// There is no time limit and dropping one is free. Works in the sandbox for keeper rank points.
    /// </summary>
    public sealed class CommissionBoard
    {
        public const int OffersAtOnce = 3;
        public const float ExhibitRadius = 5f;
        public const float OpeningSeconds = 120f, OpeningCooldown = 180f;
        public const int FeedingCrickets = 12;
        /// <summary>
        /// The score out of 100 for one, two and three stars. A brief with a third missing can reach 87 at
        /// most, so three stars always take the breeding as well as the building.
        /// </summary>
        public static readonly int[] StarsAt = { 55, 80, 92 };
        /// <summary>By stars (0 to 3): times a daily request's money, research points, Mastery and rank points. A bigger commission pays more on top.</summary>
        public static readonly int[] Pay = { 0, 4, 7, 12 }, Research = { 0, 2, 3, 5 }, Xp = { 0, 150, 300, 500 }, RankPoints = { 0, 2, 4, 7 };
        /// <summary>The finished commissions kept in the list of past work.</summary>
        public const int MaxPast = 30;
        /// <summary>Stars won before clients bring medium and grand commissions.</summary>
        public const int MediumAt = 2, GrandAt = 8;

        public static readonly ClientInfo[] Clients =
        {
            new ClientInfo { Name = "The city museum", Title = "A night garden", Likes = OpeningAct.QuietEvening,
                Text = "We want visitors to whisper. Soft light, plenty of green, and frogs worth crossing town for.",
                Needs = new[] { BriefNeed.Lights, BriefNeed.Plants, BriefNeed.MorphFrogs }, Counts = new[] { 3, 5, 1 } },
            new ClientInfo { Name = "The primary school", Title = "The best playground ever", Likes = OpeningAct.Show,
                Text = "The children drew you a plan. It is mostly slides. They would like to see frogs using them.",
                Needs = new[] { BriefNeed.Play, BriefNeed.Colour, BriefNeed.RaisedFrogs }, Counts = new[] { 3, 4, 2 } },
            new ClientInfo { Name = "The botanic garden", Title = "A living corner", Likes = OpeningAct.Feeding,
                Text = "It should look as if nobody built it. Water, leaves, and something eating something else.",
                Needs = new[] { BriefNeed.Plants, BriefNeed.Water, BriefNeed.Hides, BriefNeed.RaisedFrogs }, Counts = new[] { 6, 1, 3, 2 } },
            new ClientInfo { Name = "A film studio", Title = "A set for the big scene", Likes = OpeningAct.Show,
                Text = "The hero is a frog. The set has to say where we are in one look. We need action!",
                Needs = new[] { BriefNeed.Landmarks, BriefNeed.Lights, BriefNeed.MorphFrogs }, Counts = new[] { 3, 2, 1 } },
            new ClientInfo { Name = "A travel agent", Title = "Wish you were here", Likes = OpeningAct.QuietEvening,
                Text = "I sell holidays. Build me one, with a nice walk through it, and keep it restful.",
                Needs = new[] { BriefNeed.Landmarks, BriefNeed.Paths, BriefNeed.Plants }, Counts = new[] { 3, 4, 3 } },
            new ClientInfo { Name = "An architect", Title = "One material, used well", Likes = OpeningAct.QuietEvening,
                Text = "Everyone mixes everything these days. Pick up one material and make it sing. Quietly.",
                Needs = new[] { BriefNeed.Material, BriefNeed.Lights, BriefNeed.RaisedFrogs }, Counts = new[] { 8, 2, 2 } },
            new ClientInfo { Name = "A happy couple", Title = "A garden wedding", Likes = OpeningAct.Show,
                Text = "We met beside a pond. We'd like the whole day in one colour, and dancing afterwards.",
                Needs = new[] { BriefNeed.Colour, BriefNeed.Paths, BriefNeed.Plants, BriefNeed.Water }, Counts = new[] { 5, 3, 3, 1 } },
            new ClientInfo { Name = "The zoo", Title = "A home for rare frogs", Likes = OpeningAct.Feeding,
                Text = "Our visitors never see the frogs, because they hide. Give them hides anyway, and dinner on time.",
                Needs = new[] { BriefNeed.Hides, BriefNeed.Water, BriefNeed.MorphFrogs }, Counts = new[] { 4, 1, 1 } },
            new ClientInfo { Name = "A festival organiser", Title = "The smallest festival in the world", Likes = OpeningAct.Show,
                Text = "Lights, music, a crowd. If nobody is dancing by nine o'clock, I am not paying.",
                Needs = new[] { BriefNeed.Play, BriefNeed.Lights, BriefNeed.Colour }, Counts = new[] { 3, 4, 4 } },
            new ClientInfo { Name = "A nature documentary", Title = "Life at the water's edge", Likes = OpeningAct.Feeding,
                Text = "Three years of filming and not one good catch. Please make something happen near some water.",
                Needs = new[] { BriefNeed.Water, BriefNeed.Plants, BriefNeed.RaisedFrogs }, Counts = new[] { 1, 6, 3 } },
            new ClientInfo { Name = "Ms. Vell", Title = "The first gallery", Likes = OpeningAct.QuietEvening, Awake = true,
                Text = "I have collected rare things all my life, and not one of them ever made something. Hang the lights low. Let them speak.",
                Needs = new[] { BriefNeed.FrogArt, BriefNeed.Lights, BriefNeed.SparkFrogs }, Counts = new[] { 3, 3, 2 } },
            new ClientInfo { Name = "A fashion house", Title = "A runway in the leaves", Likes = OpeningAct.Show, Awake = true,
                Text = "Leaf hats are everywhere this season and nobody knows who started it. We do. Build them a proper runway.",
                Needs = new[] { BriefNeed.DressedFrogs, BriefNeed.Paths, BriefNeed.Colour }, Counts = new[] { 3, 4, 4 } },
            new ClientInfo { Name = "The university", Title = "A window on the Spark", Likes = OpeningAct.Feeding, Awake = true,
                Text = "Forty professors, one question: what are they thinking? Give them something to hide behind, so they don't notice us.",
                Needs = new[] { BriefNeed.SparkFrogs, BriefNeed.Hides, BriefNeed.FrogArt }, Counts = new[] { 3, 3, 2 } },
        };

        public readonly List<Commission> Offers = new List<Commission>();
        /// <summary>The commission being worked on, or null.</summary>
        public Commission Active;
        /// <summary>Past work, oldest first.</summary>
        public readonly List<PastCommission> Past = new List<PastCommission>();
        /// <summary>Commissions finished and stars won in all.</summary>
        public int Finished, Stars;
        /// <summary>Keeper rank points won with commissions.</summary>
        public int Points;

        /// <summary>The exhibit as it was when last looked at (about once a second), or null. Not saved.</summary>
        public ExhibitReport Report { get; private set; }

        public bool Blank => Offers.Count == 0 && Active == null && Past.Count == 0 && Finished == 0;

        public static int StarsFor(int score)
        {
            int s = 0;
            while (s < 3 && score >= StarsAt[s]) s++;
            return s;
        }

        // ------------------------------------------------------------------ offers

        /// <summary>The biggest size clients trust the player with.</summary>
        public int TopSize => Stars >= GrandAt ? 2 : Stars >= MediumAt ? 1 : 0;

        /// <summary>Fills the list of offers when it is empty and nothing is being worked on.</summary>
        public void Refresh(World w)
        {
            if (!GoalBoard.Available(w) || Active != null || Offers.Count > 0) return;
            MakeOffers(w);
        }

        /// <summary>Three new clients. The player may ask for others as often as they like.</summary>
        public void MakeOffers(World w)
        {
            var rng = w.Random.Get("Commissions");
            var had = new HashSet<byte>();
            foreach (var c in Offers) had.Add(c.Client);
            if (Past.Count > 0) had.Add(Past[Past.Count - 1].Client);
            Offers.Clear();
            var pool = new List<byte>();
            for (byte c = 0; c < Clients.Length; c++) if (!had.Contains(c) && (!Clients[c].Awake || CultureState.Active(w))) pool.Add(c);
            while (pool.Count > 0 && Offers.Count < OffersAtOnce)
            {
                int k = rng.Range(0, pool.Count);
                // One offer of the biggest size, the others anything up to it.
                int size = Offers.Count == 0 ? TopSize : rng.Range(0, TopSize + 1);
                var made = Make(w, pool[k], size, rng);
                if (made != null) Offers.Add(made);
                pool.RemoveAt(k);
            }
        }

        /// <summary>A brief from one client that this tank can do, or null.</summary>
        public static Commission Make(World w, byte client, int size, SeededRandom rng)
        {
            var info = Clients[client];
            var c = new Commission { Client = client, Size = (byte)size };
            for (int k = 0; k < info.Needs.Length; k++)
            {
                var line = new BriefLine { Need = info.Needs[k], Target = info.Counts[k] };
                if (line.IsFrogs) line.Target += size;
                else if (line.Need != BriefNeed.Water) line.Target = (int)Math.Ceiling(line.Target * (1f + 0.5f * size));
                switch (line.Need)
                {
                    case BriefNeed.Landmarks:
                    {
                        var sets = ThemeSets.Unlocked(w);
                        if (sets.Count == 0) return null;
                        line.A = (byte)sets[rng.Range(0, sets.Count)];
                        break;
                    }
                    case BriefNeed.Material: line.A = (byte)rng.Range(1, PartMaterials.All.Length); break; // not Classic: that is no choice at all
                    case BriefNeed.Colour: line.A = (byte)rng.Range(0, (int)BriefColour.White + 1); break;
                    case BriefNeed.RaisedFrogs:
                    case BriefNeed.MorphFrogs:
                        if (!PickFrogs(w, ref line, rng)) continue; // the exhibit alone will do
                        break;
                    case BriefNeed.SparkFrogs:
                        if (!w.BreedingEnabled) continue;
                        break;
                    case BriefNeed.Water:
                    case BriefNeed.FrogArt:
                    case BriefNeed.DressedFrogs: break;
                    default:
                        if (!CanBuild(w, line.Need)) return null;
                        break;
                }
                c.Brief.Add(line);
            }
            return c.Brief.Count >= 2 ? c : null;
        }

        /// <summary>Chooses frogs the tank could raise. A morph nobody carries turns into a plain species.</summary>
        private static bool PickFrogs(World w, ref BriefLine line, SeededRandom rng)
        {
            if (!w.BreedingEnabled) return false;
            var a = w.Agents;
            if (line.Need == BriefNeed.MorphFrogs)
            {
                var morphs = new List<byte>();
                for (byte m = 0; m < Morphs.Count; m++)
                {
                    int copies = 0;
                    for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Frog) copies += Morphs.Copies(a.Genes[i].Morphs, (Morph)m);
                    if (copies >= 2) morphs.Add(m);
                }
                if (morphs.Count > 0) { line.A = morphs[rng.Range(0, morphs.Count)]; return true; }
                line.Need = BriefNeed.RaisedFrogs;
                line.Target += 1;
            }
            var species = new List<byte>();
            for (byte s = 0; s < SpeciesCatalog.Frogs.Length; s++)
            {
                if (!w.Economy.SpeciesUnlocked(s)) continue; // shop frogs can start a family
                species.Add(s);
            }
            if (species.Count == 0) return false;
            line.A = species[rng.Range(0, species.Count)];
            return true;
        }

        private static bool CanBuild(World w, BriefNeed need)
        {
            foreach (var info in Parts.All)
                if (Fits(need, info.Kind) && !TechState.IsFrogBuilt(info.Kind) && w.Economy.PartUnlocked(info.Kind)) return true;
            return false;
        }

        /// <summary>Whether a kind of part counts for a line of a brief (the lines that only look at the kind).</summary>
        public static bool Fits(BriefNeed need, PartKind kind)
        {
            switch (need)
            {
                case BriefNeed.Plants: return PlantLife.IsPlant(kind);
                case BriefNeed.Lights: return Parts.Info(kind).LightRange > 0f;
                case BriefNeed.Play: return Playground.IsPiece(kind);
                case BriefNeed.Paths: return Parts.Info(kind).Path;
                case BriefNeed.Hides: return Parts.Info(kind).Cover;
                case BriefNeed.FrogArt: return CultureState.IsFrogMade(kind);
                default: return false;
            }
        }

        // ------------------------------------------------------------------ taking and dropping

        public bool Take(World w, int offer)
        {
            if (Active != null || offer < 0 || offer >= Offers.Count) return false;
            Active = Offers[offer];
            Active.SincePart = w.Parts.NextId;
            Offers.Clear();
            Report = null;
            Look(w);
            return true;
        }

        /// <summary>Drops the commission, free. The pieces stay.</summary>
        public void Drop(World w)
        {
            if (Active == null || Active.IsOpen) return;
            Active = null;
            Report = null;
            MakeOffers(w);
        }

        // ------------------------------------------------------------------ the exhibit

        /// <summary>The colour a piece counts as, or -1 for greys and browns nobody asks for.</summary>
        public static int ColourOf(byte r, byte g, byte b)
        {
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            if (d < 40) return min >= 170 ? (int)BriefColour.White : -1;
            float hue = max == r ? 60f * (g - b) / d : max == g ? 120f + 60f * (b - r) / d : 240f + 60f * (r - g) / d;
            if (hue < 0f) hue += 360f;
            if (hue < 18f || hue >= 335f) return (int)BriefColour.Red;
            if (hue < 68f) return max >= 170 ? (int)BriefColour.Gold : -1; // darker ones are brown
            if (hue < 165f) return (int)BriefColour.Green;
            if (hue < 255f) return (int)BriefColour.Blue;
            return (int)BriefColour.Purple;
        }

        private static bool Counts(in BriefLine line, PlacedPart p)
        {
            switch (line.Need)
            {
                case BriefNeed.Landmarks: return ThemeSets.Of(p.Kind) == line.A;
                case BriefNeed.Material: return PartMaterials.Takes(p.Kind) && (byte)p.Material == line.A;
                case BriefNeed.Colour: return ColourOf(p.R, p.G, p.B) == line.A;
                default: return Fits(line.Need, p.Kind);
            }
        }

        /// <summary>Looks at the exhibit again. The system does this about once a second.</summary>
        public ExhibitReport Look(World w)
        {
            Report = Active == null ? null : Examine(w, Active);
            return Report;
        }

        /// <summary>Finds the exhibit among the pieces placed since the commission was taken, and judges everything but the night itself.</summary>
        public static ExhibitReport Examine(World w, Commission c)
        {
            var fresh = new List<PlacedPart>();
            foreach (var p in w.Parts.All)
                if (p.Id >= c.SincePart && !w.Culture.IsLoose(p.Id) && !TechState.IsFrogBuilt(p.Kind)) fresh.Add(p); // frog-made pieces count once the player keeps them
            var near = new List<PlacedPart>();
            var report = new ExhibitReport { Have = new int[c.Brief.Count] };

            // The middle is the piece with the most other new pieces around it (the oldest wins a tie).
            const float reach2 = ExhibitRadius * ExhibitRadius;
            int best = -1;
            foreach (var mid in fresh)
            {
                int n = 0;
                foreach (var p in fresh) if (Near2(mid, p) <= reach2) n++;
                if (n > best) { best = n; report.X = mid.X; report.Z = mid.Z; }
            }
            foreach (var p in fresh)
                if ((p.X - report.X) * (p.X - report.X) + (p.Z - report.Z) * (p.Z - report.Z) <= reach2) near.Add(p);
            report.Pieces = near.Count;
            report.Outside = fresh.Count - near.Count;

            // The brief.
            float share = 0f;
            int wanted = 0;
            for (int k = 0; k < c.Brief.Count; k++)
            {
                var line = c.Brief[k];
                int have = 0;
                if (line.IsFrogs) have = FrogsFor(w, line);
                else if (line.Need == BriefNeed.Water) have = near.Count > 0 && HasWater(w, near, report.X, report.Z) ? 1 : 0;
                else
                {
                    foreach (var p in near) if (Counts(line, p)) have++;
                    wanted += line.Target;
                }
                report.Have[k] = have;
                if (have >= line.Target) report.LinesMet++;
                share += Math.Min(1f, have / (float)line.Target);
            }
            share /= Math.Max(1, c.Brief.Count);
            Note(report, "The brief", 40, share, "Finish what " + LowerFirst(c.Info.Name) + " asked for.");

            // The design: more than the least that was asked, in different shapes, on more than one level.
            var kinds = new HashSet<PartKind>();
            var looks = new HashSet<int>();
            int raised = 0;
            foreach (var p in near)
            {
                kinds.Add(p.Kind);
                int colour = ColourOf(p.R, p.G, p.B);
                if (colour >= 0) looks.Add(colour);
                if (p.OnPartId != 0) raised++;
            }
            Note(report, "Detail", 10, near.Count / (wanted * 1.4f + 2f), "Add a few pieces of your own.");
            Note(report, "Variety", 10, kinds.Count / (6f + 2f * c.Size), "Use more different kinds of piece.");
            Note(report, "Height", 5, raised / 3f, "Stack a few pieces on platforms or slabs.");
            // One to four colours look planned; more look like a jumble sale.
            Note(report, "Colours", 5, near.Count < 4 || looks.Count == 0 ? 0f : looks.Count <= 4 ? 1f : 0.4f,
                looks.Count > 4 ? "Too many colours. Four at most look planned." : "Give the pieces some colour.");

            Note(report, "Happy frogs", 10, w.FrogCount() == 0 ? 0f : (TankHealth.Compute(w).Score - 40) / 50f, "Raise the tank's health.");
            return report;
        }

        private static float Near2(PlacedPart a, PlacedPart b) => (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z);

        private static string LowerFirst(string s) => char.ToLowerInvariant(s[0]) + s.Substring(1);

        private static void Note(ExhibitReport r, string name, int most, float share, string tip)
        {
            int points = (int)Math.Round(most * Math.Max(0f, Math.Min(1f, share)));
            r.Notes.Add(new JudgeNote { Name = name, Points = points, Most = most, Tip = points >= most ? "" : tip });
        }

        private static bool HasWater(World w, List<PlacedPart> near, float x, float z)
        {
            foreach (var p in near) if (p.Info.Drink) return true;
            for (float dx = -ExhibitRadius; dx <= ExhibitRadius; dx += 0.5f)
                for (float dz = -ExhibitRadius; dz <= ExhibitRadius; dz += 0.5f)
                {
                    if (dx * dx + dz * dz > ExhibitRadius * ExhibitRadius) continue;
                    if (Math.Abs(x + dx) < w.HalfSizeX && Math.Abs(z + dz) < w.HalfSizeZ && w.Terrain.Contains(x + dx, z + dz) && w.Terrain.IsWater(x + dx, z + dz)) return true;
                }
            return false;
        }

        private static int FrogsFor(World w, in BriefLine line)
        {
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i)) continue;
                if (line.Need == BriefNeed.DressedFrogs) { if (w.Culture.Dressed.ContainsKey(a.Id[i])) n++; continue; }
                if (a.MotherId[i] == 0) continue;
                if (line.Need == BriefNeed.SparkFrogs) { if (AwakeningState.HasSpark(a, i)) n++; continue; }
                if (line.Need == BriefNeed.MorphFrogs ? Morphs.Strength(a.Genes[i].Morphs, (Morph)line.A) >= 1f
                                                      : a.Species[i] == line.A && a.Stage[i] != LifeStage.Froglet) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ opening night

        public static string ActName(OpeningAct act) =>
            act == OpeningAct.Show ? "Frog show" : act == OpeningAct.Feeding ? "Feeding time" : "Quiet evening";

        public static string ActText(OpeningAct act) =>
            act == OpeningAct.Show ? "Every frog feels like playing. Best with playground pieces in the exhibit."
            : act == OpeningAct.Feeding ? "Crickets are let out in the exhibit, and hungry frogs come to hunt."
            : "Soft music calms every frog down. Best with hides and perches in the exhibit.";

        /// <summary>Opens the exhibit for two minutes. At least half of the brief must be there.</summary>
        public bool Open(World w, OpeningAct act, out string why)
        {
            why = "";
            var c = Active;
            if (c == null) { why = "Take a commission first."; return false; }
            if (c.IsOpen) { why = "The doors are open already."; return false; }
            if (w.SimTime < c.NextOpening)
            {
                why = "The judge is still writing. The next opening can start in " + Math.Ceiling((c.NextOpening - w.SimTime) / 60.0) + " min.";
                return false;
            }
            var report = Look(w);
            if (report.Pieces == 0) { why = "Build the exhibit first."; return false; }
            if (report.LinesMet * 2 < c.Brief.Count) { why = "Not yet: at least half of the brief should be done before you open."; return false; }
            c.Act = act;
            c.OpenUntil = w.SimTime + OpeningSeconds;
            c.Guests = c.Seconds = 0f;
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i)) continue;
                if (act == OpeningAct.Show) a.Play[i] = Math.Max(a.Play[i], 0.9f);
                else if (act == OpeningAct.QuietEvening) a.Stress[i] = Math.Max(0f, a.Stress[i] - 0.3f);
            }
            if (act == OpeningAct.Feeding)
            {
                var rng = w.Random.Get("Commissions");
                for (int k = 0; k < FeedingCrickets; k++)
                {
                    w.FindDryGround(rng, report.X - 2.5f, report.X + 2.5f, report.Z - 2.5f, report.Z + 2.5f, out float x, out float z);
                    w.AddInsect(x, z, rng);
                }
            }
            w.Announce("Opening night: " + c.Info.Title + "! The judge is here for two minutes.");
            return true;
        }

        /// <summary>Frogs that make an exhibit look lively: six in ten of the tank's, between 3 and 12.</summary>
        public static float GuestsWanted(World w)
        {
            int n = 0;
            for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) n++;
            return Math.Max(3f, Math.Min(12f, n * 0.6f));
        }

        private static int FrogsAt(World w, float x, float z)
        {
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i)) continue;
                float dx = a.PosX[i] - x, dz = a.PosZ[i] - z;
                if (dx * dx + dz * dz <= ExhibitRadius * ExhibitRadius) n++;
            }
            return n;
        }

        /// <summary>The notes about the night itself.</summary>
        public static void NightNotes(World w, Commission c, ExhibitReport report)
        {
            float guests = c.Seconds > 0f ? c.Guests / c.Seconds : 0f;
            Note(report, "Frogs on stage", 15, guests / GuestsWanted(w), "More frogs should be at the exhibit. Hides, perches, water and play pieces draw them.");
            Note(report, "The evening", 5, c.Act == c.Info.Likes ? 1f : 0.2f, "Read the brief again: another act would suit this client better.");
        }

        /// <summary>Once a second: looks at the exhibit, counts frogs during an opening and closes it when it is over.</summary>
        public void Update(World w, float dt)
        {
            var c = Active;
            if (c == null) return;
            var report = Look(w);
            if (!c.IsOpen) return;
            c.Guests += FrogsAt(w, report.X, report.Z) * dt;
            c.Seconds += dt;
            if (w.SimTime < c.OpenUntil) return;

            NightNotes(w, c, report);
            c.OpenUntil = -1.0;
            c.NextOpening = w.SimTime + OpeningCooldown;
            c.LastScore = report.Points;
            c.BestScore = Math.Max(c.BestScore, c.LastScore);
            LastNight = new List<JudgeNote>(report.Notes);
            int stars = StarsFor(c.LastScore);
            w.Announce(stars == 0
                ? "The judge gave " + c.Info.Title + " " + c.LastScore + " out of 100. Not enough for a star yet, but you can improve it and open again."
                : "The judge gave " + c.Info.Title + " " + c.LastScore + " out of 100: " + stars + (stars == 1 ? " star!" : " stars!") + " See the notes in Goals.");
        }

        /// <summary>The judge's notes from the last opening, or null (not saved: the score is).</summary>
        public List<JudgeNote> LastNight { get; private set; }

        /// <summary>Hands the exhibit over for the best score so far. Needs at least one star.</summary>
        public bool Finish(World w)
        {
            var c = Active;
            if (c == null || c.IsOpen) return false;
            int stars = StarsFor(c.BestScore);
            if (stars == 0) return false;
            string before = w.Goals.Rank;
            Finished++;
            Stars += stars;
            Points += RankPoints[stars] + c.Size;
            w.Goals.CountBonus(w);
            Past.Add(new PastCommission { Client = c.Client, Size = c.Size, Stars = (byte)stars });
            if (Past.Count > MaxPast) Past.RemoveAt(0);
            string text = c.Info.Name + " loves it: " + c.Info.Title + " is finished!";
            if (w.Economy.Enabled)
            {
                float money = Money(w, c.Size, stars);
                w.Economy.Earn(money);
                w.Economy.AddResearchPoints(Research[stars]);
                w.Build.AddXp(w, Xp[stars]);
                text += " +" + Economy.Format(money) + ".";
            }
            if (w.Goals.Rank != before) text += " You are now a " + w.Goals.Rank.ToLowerInvariant() + "!";
            w.Announce(text);
            Active = null;
            Report = null;
            LastNight = null;
            MakeOffers(w);
            return true;
        }

        public static float Money(World w, int size, int stars) => RequestBoard.DailyReward(w) * Pay[stars] * (1f + 0.5f * size);

        /// <summary>What a commission gives for a number of stars, in plain words.</summary>
        public static string RewardText(World w, int size, int stars)
        {
            string rank = (RankPoints[stars] + size) + " rank points";
            return w.Economy.Enabled
                ? Economy.Format(Money(w, size, stars)) + ", " + Research[stars] + " research points, " + Xp[stars] + " Mastery, " + rank
                : rank;
        }
    }

    /// <summary>Commissions, once a second.</summary>
    public sealed class CommissionSystem : ISimSystem
    {
        public string Name => "Commissions";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt)
        {
            if (!GoalBoard.Available(world)) return;
            world.Commissions.Refresh(world);
            world.Commissions.Update(world, dt);
        }
    }
}
