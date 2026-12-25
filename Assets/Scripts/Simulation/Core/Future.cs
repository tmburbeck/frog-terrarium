using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>A future the dream stone shows, for the player to bring about. Never renumber: saves store it.</summary>
    public enum Vision : byte
    {
        /// <summary>More frogs with a Spark from both parents.</summary>
        TwinSparks = 0,
        /// <summary>No feuds, and one more alliance.</summary>
        Peace = 1,
        /// <summary>The frogs make things.</summary>
        Making = 2,
        /// <summary>More frogs that walk upright.</summary>
        Upright = 3,
        /// <summary>The player learns words.</summary>
        Words = 4,
        /// <summary>A calm tank for a while.</summary>
        Calm = 5,
    }

    /// <summary>
    /// The far future (Alternative reality, stage 6): original lore, told by Ms. Vell. Opens when the
    /// thinking machine is built. Three things begin:
    ///
    /// * <b>The Hush.</b> Grown frogs with a Spark from both parents share one quiet mind: their stress
    ///   evens out towards the calmest of them, and none of them is ever lonely.
    /// * <b>Visions.</b> Once the frogs have built a dream stone it shows three futures. The player picks
    ///   one and has <see cref="VisionSeconds"/> to bring it about. Letting one fade costs nothing.
    /// * <b>The Line.</b> A long breeding plan: the player picks a faction and a mutation one of its frogs
    ///   carries. Its young get that mutation more often, until <see cref="LineTarget"/> of the faction show it.
    ///
    /// <see cref="VisionsToEnd"/> visions and one Line bring the last story card; the tank then goes on.
    /// All randomness comes from the "future" stream. Saved from version 71.
    /// </summary>
    public sealed class FutureState
    {
        public const int Visions = 6, OfferCount = 3, VisionsToEnd = 3;
        public const float VisionSeconds = 1200f, OfferGapMin = 240f, OfferGapMax = 420f, FirstOffer = 30f;
        public const float ExtraSeconds = 300f;
        public const float HushEvery = 10f, HushPull = 0.25f, CalmBelow = 0.2f;
        public const int LineTarget = 5, MaxLines = 24, VisionPoints = 3, LinePoints = 5;
        public const float LineChance = 0.5f, LabLineChance = 0.75f, VisionPay = 1.5f, LinePay = 3f;

        public static readonly string[] Names = { "Two sparks", "The quiet border", "Full hands", "Heads held high", "Every word", "Still water" };
        private static readonly string[] Dreams =
        {
            "More of them share one mind, and none of them sits alone.", "Two colours on one bank, and nobody counts the pebbles.",
            "The tank is full of things that weren't there yesterday.", "They stand at the glass, all in a row, and look you in the eye.",
            "They speak, and you simply understand.", "Not a ripple anywhere. Everyone breathes at the same time.",
        };
        private static readonly string[] Tasks =
        {
            "{0} more grown frogs with a Spark from both parents (one of each parent's).", "No feuds, and {0} more alliance.", "The frogs make {0} things.",
            "{0} more grown frogs that walk upright.", "Learn {0} words.", "Keep the frogs' average stress under 20% for {0} seconds.",
        };
        private static readonly int[] Targets = { 2, 1, 6, 2, 4, 180 };

        /// <summary>The futures on offer (empty while none are).</summary>
        public readonly List<Vision> Offers = new List<Vision>();
        /// <summary>The one being brought about: the vision + 1, or 0 for none.</summary>
        public byte Chosen;
        /// <summary>What was counted when it began, and calm seconds so far.</summary>
        public int StartCount;
        public float Calm, Left;
        public float NextOffer = FirstOffer;
        public int Fulfilled, Points;
        /// <summary>The Line being bred: a faction (0 for none) and a mutation.</summary>
        public int LineFaction;
        public Mutation LineMutation;
        /// <summary>The Lines finished so far, in words ("Teeth, kept by The Mossy Choir").</summary>
        public readonly List<string> Lines = new List<string>();
        /// <summary>The first time the Hush joined two frogs was announced.</summary>
        public bool HushFound;

        // Not saved.
        /// <summary>The frogs in the Hush, by id.</summary>
        public readonly List<int> Hush = new List<int>();
        private float _hushTimer;

        public static bool Active(World w) => w.Awakening.Doing(6);
        public bool Blank => Offers.Count == 0 && Chosen == 0 && Fulfilled == 0 && Points == 0 && LineFaction == 0 && Lines.Count == 0 && !HushFound && NextOffer == FirstOffer;

        public Vision? Current => Chosen > 0 ? (Vision?)(Vision)(Chosen - 1) : null;
        public static string Dream(Vision v) => Dreams[(int)v];
        public static string Task(Vision v) => string.Format(Tasks[(int)v], Targets[(int)v]);
        public static int Target(Vision v) => Targets[(int)v];

        // ------------------------------------------------------------------ once a second

        public void Step(World w, float dt)
        {
            if (!Active(w)) return;
            _hushTimer -= dt;
            if (_hushTimer <= 0f) { _hushTimer = HushEvery; StepHush(w); }
            StepLine(w);
            if (!w.Tech.Has(Invention.DreamStone)) return;
            if (Chosen > 0) { StepVision(w, dt); return; }
            if (Offers.Count > 0) return;
            NextOffer -= dt;
            if (NextOffer <= 0f) Offer(w);
        }

        // ------------------------------------------------------------------ the Hush

        /// <summary>Grown, with a Spark from both parents.</summary>
        public static bool InHush(AgentStore a, int i) =>
            a.Kind[i] == AgentKind.Frog && a.Stage[i] >= LifeStage.Juvenile && Mutations.Copies(a.Genes[i].Alleles, Mutation.Spark) >= 2;

        private void StepHush(World w)
        {
            var a = w.Agents;
            Hush.Clear();
            float sum = 0f, least = 1f;
            for (int i = 0; i < a.Count; i++)
            {
                if (!InHush(a, i)) continue;
                Hush.Add(a.Id[i]);
                sum += a.Stress[i];
                least = Math.Min(least, a.Stress[i]);
            }
            if (Hush.Count < 2) { Hush.Clear(); return; }
            // Towards the calmer half: good company never makes anyone more upset.
            float calm = 0.5f * (least + sum / Hush.Count);
            foreach (int id in Hush)
            {
                int i = a.IndexOf(id);
                if (a.Stress[i] > calm) a.Stress[i] += (calm - a.Stress[i]) * HushPull;
                a.Social[i] = 0f;
            }
            if (HushFound) return;
            HushFound = true;
            int first = a.IndexOf(Hush[0]);
            string text = SpeciesCatalog.FrogName(Hush[0]) + " and " + SpeciesCatalog.FrogName(Hush[1]) + " are thinking the same thing";
            w.NewsAt(text + ". Ms. Vell calls it the Hush.", a.PosX[first], a.PosZ[first]);
            w.Moments.Ping(w, HighlightKind.FarFuture, text, a.PosX[first], a.PosZ[first], Hush[0]);
        }

        // ------------------------------------------------------------------ visions

        /// <summary>What a vision counts, right now.</summary>
        private static int CountFor(World w, Vision v)
        {
            var a = w.Agents;
            int n = 0;
            switch (v)
            {
                case Vision.TwinSparks:
                    for (int i = 0; i < a.Count; i++) if (InHush(a, i)) n++;
                    return n;
                case Vision.Peace:
                    foreach (var b in w.Factions.Bonds) if (b.Allied) n++;
                    return n;
                case Vision.Making: return TechState.MadeSoFar(w);
                case Vision.Upright:
                    TechState.CountUpright(w, out _, out n);
                    return n;
                case Vision.Words: return w.Language.Learned;
                default: return 0;
            }
        }

        /// <summary>Whether a vision could come true in this tank as it is.</summary>
        private static bool Possible(World w, Vision v)
        {
            AwakeningState.CountSparked(w, out _, out int sparked);
            switch (v)
            {
                case Vision.TwinSparks: return w.BreedingEnabled && sparked >= 2;
                case Vision.Upright:
                    TechState.CountUpright(w, out int grown, out int upright);
                    return upright > 0 && (w.BreedingEnabled || grown - upright >= Targets[(int)Vision.Upright]);
                case Vision.Peace:
                    var known = w.Factions.Known;
                    return CountFor(w, v) < known.Count * (known.Count - 1) / 2;
                case Vision.Words: return w.Language.UnknownWords >= Targets[(int)Vision.Words];
                default: return true;
            }
        }

        private void Offer(World w)
        {
            var rng = w.Random.Get("future");
            var pool = new List<Vision>();
            for (int k = 0; k < Visions; k++) if (Possible(w, (Vision)k)) pool.Add((Vision)k);
            while (Offers.Count < OfferCount && pool.Count > 0)
            {
                int k = rng.Range(0, pool.Count);
                Offers.Add(pool[k]);
                pool.RemoveAt(k);
            }
            PlacedPart stone = null;
            foreach (var b in w.Tech.Built) { var p = w.Parts.Find(b.PartId); if (p != null && p.Kind == PartKind.DreamStone) stone = p; }
            const string text = "The dream stone shows what could be";
            w.NewsAt(text + ". Far future in Goals.", stone != null ? stone.X : 0f, stone != null ? stone.Z : 0f);
            if (stone != null) w.Moments.Ping(w, HighlightKind.FarFuture, text, stone.X, stone.Z);
        }

        /// <summary>The stone speaks up: futures to pick from right away, or <see cref="ExtraSeconds"/> more for the chosen one. True if it was for the chosen one.</summary>
        public bool Hum(World w)
        {
            if (Chosen > 0) { Left += ExtraSeconds; return true; }
            if (Offers.Count == 0) Offer(w);
            return false;
        }

        /// <summary>The player picks one of the futures on offer.</summary>
        public bool Choose(World w, Vision v)
        {
            if (!Active(w) || Chosen > 0 || !Offers.Contains(v)) return false;
            Offers.Clear();
            Chosen = (byte)((int)v + 1);
            StartCount = CountFor(w, v);
            Calm = 0f;
            Left = VisionSeconds;
            return true;
        }

        /// <summary>The player lets the vision go. Another set comes later.</summary>
        public void LetGo(World w)
        {
            if (Chosen > 0) EndVision(w);
        }

        /// <summary>How far the chosen vision has come, and out of what.</summary>
        public int VisionDone(World w)
        {
            if (Chosen == 0) return 0;
            var v = (Vision)(Chosen - 1);
            int n = v == Vision.Calm ? (int)Calm : Math.Max(0, CountFor(w, v) - StartCount);
            return Math.Min(n, Targets[(int)v]);
        }

        private void StepVision(World w, float dt)
        {
            var v = (Vision)(Chosen - 1);
            Left -= dt;
            if (v == Vision.Calm && AverageStress(w) < CalmBelow) Calm += dt;
            bool done = VisionDone(w) >= Targets[(int)v] && (v != Vision.Peace || !w.Factions.Bonds.Exists(b => b.Feud));
            if (done)
            {
                Fulfilled++;
                Points += VisionPoints;
                w.Goals.CountBonus(w);
                string text = "A vision came true: " + Names[(int)v];
                w.Announce(text + "." + Pay(w, VisionPay));
                w.Moments.Ping(w, HighlightKind.FarFuture, text, 0f, 0f);
                EndVision(w);
                CheckEnd(w);
            }
            else if (Left <= 0f)
            {
                w.Announce("The vision fades. The stone will show others.");
                EndVision(w);
            }
        }

        private void EndVision(World w)
        {
            Chosen = 0;
            NextOffer = w.Random.Get("future").Range(OfferGapMin, OfferGapMax);
        }

        private static float AverageStress(World w)
        {
            var a = w.Agents;
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) { sum += a.Stress[i]; n++; }
            return n > 0 ? sum / n : 1f;
        }

        /// <summary>Money for something great, in money mode only. Returns the words for it.</summary>
        private static string Pay(World w, float times)
        {
            if (!w.Economy.Enabled) return "";
            float money = RequestBoard.DailyReward(w) * times;
            w.Economy.Earn(money);
            return " +" + Economy.Format(money) + ".";
        }

        // ------------------------------------------------------------------ the Line

        /// <summary>The mutations a faction's frogs carry that a Line could be bred for.</summary>
        public static List<Mutation> LineChoices(World w, Faction f)
        {
            var list = new List<Mutation>();
            for (int m = 0; m < Mutations.Count; m++)
            {
                bool carried = false;
                foreach (var kv in w.Factions.FamilyOf)
                {
                    int i = kv.Value == f.Id ? w.Agents.IndexOf(kv.Key) : -1;
                    if (i >= 0 && Mutations.Copies(w.Agents.Genes[i].Alleles, (Mutation)m) > 0) { carried = true; break; }
                }
                if (carried && Showing(w, f.Id, (Mutation)m) < LineTarget) list.Add((Mutation)m);
            }
            return list;
        }

        /// <summary>Members of a faction, froglets and up, that show a mutation.</summary>
        public static int Showing(World w, int faction, Mutation m)
        {
            int n = 0;
            foreach (var kv in w.Factions.FamilyOf)
            {
                int i = kv.Value == faction ? w.Agents.IndexOf(kv.Key) : -1;
                if (i >= 0 && w.Agents.IsLandFrog(i) && Mutations.Shows(w.Agents.Genes[i].Visible, m)) n++;
            }
            return n;
        }

        public bool StartLine(World w, Faction f, Mutation m)
        {
            if (!Active(w) || f == null || !f.Known || !LineChoices(w, f).Contains(m)) return false;
            LineFaction = f.Id;
            LineMutation = m;
            return true;
        }

        public void StopLine() => LineFaction = 0;

        private void StepLine(World w)
        {
            if (LineFaction == 0) return;
            var f = w.Factions.Find(LineFaction);
            if (f == null || !f.Known) { LineFaction = 0; w.Announce("The faction that kept your Line is gone."); return; }
            if (Showing(w, f.Id, LineMutation) < LineTarget) return;
            LineFaction = 0;
            string line = Mutations.Info(LineMutation).Name + ", kept by " + f.Name;
            if (Lines.Count >= MaxLines) Lines.RemoveAt(0);
            Lines.Add(line);
            Points += LinePoints;
            w.Goals.CountBonus(w);
            w.NewsAt("The Line is complete: " + line + "." + Pay(w, LinePay), f.X, f.Z);
            w.Moments.Ping(w, HighlightKind.FarFuture, "The Line is complete: " + line, f.X, f.Z, f.Leader);
            w.Goals.Note(w, TankGoalKind.FinishLine);
            CheckEnd(w);
        }

        /// <summary>
        /// Called for a new egg: if a parent belongs to the Line's faction and carries its mutation, the
        /// egg may get a copy more than chance gave it.
        /// </summary>
        public void Guide(World w, int egg, int mother, int father)
        {
            if (LineFaction == 0 || !Active(w) || (!Keeper(w, mother) && !Keeper(w, father))) return;
            if (!w.Random.Get("future").Chance(w.Build.Awakened(w, BuildSchool.BreedersLab) ? LabLineChance : LineChance)) return;
            var g = w.Agents.Genes[egg];
            g.Alleles = Mutations.WithCopies(g.Alleles, LineMutation, Mutations.Copies(g.Alleles, LineMutation) + 1);
            w.Agents.Genes[egg] = g;
        }

        /// <summary>A frog (by place in the store) of the Line's faction that carries its mutation.</summary>
        private bool Keeper(World w, int i) =>
            i >= 0 && w.Factions.FamilyOf.TryGetValue(w.Agents.Id[i], out int family) && family == LineFaction
            && Mutations.Copies(w.Agents.Genes[i].Alleles, LineMutation) > 0;

        private void CheckEnd(World w)
        {
            if (Fulfilled >= VisionsToEnd && Lines.Count > 0) w.Awakening.Queue(AwakeningCard.Epilogue);
        }
    }

    /// <summary>Runs the far future once a second (only does anything in stage 6 of an awakened tank).</summary>
    public sealed class FutureSystem : ISimSystem
    {
        public string Name => "Future";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => world.Future.Step(world, dt);
    }
}
