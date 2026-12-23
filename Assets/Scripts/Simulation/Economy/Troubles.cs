using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>How often trouble comes. Never reorder: saves store the number.</summary>
    public enum TroubleLevel : byte
    {
        Off = 0,
        Calm = 1,
        Normal = 2,
        Wild = 3,
    }

    /// <summary>The kinds of trouble. Never reorder: saves store the number.</summary>
    public enum TroubleKind : byte
    {
        Storm = 0,
        Heatwave = 1,
        BurstPipe = 2,
        RivalStunt = 3,
        Prowler = 4,
    }

    /// <summary>Something in the tank that helps against trouble. Never reorder: saves store the number.</summary>
    public enum TroubleCheck : byte
    {
        Shelter = 0,
        Lights = 1,
        Warmth = 2,
        Plants = 3,
        Shade = 4,
        Water = 5,
        HighSpots = 6,
        DryGround = 7,
        PlayKinds = 8,
        Stars = 9,
        RareFrogs = 10,
        Fences = 11,
    }

    /// <summary>One way to meet a piece of trouble.</summary>
    public sealed class TroublePlan
    {
        public string Name, Text;
        /// <summary>The price in minutes of visitors; 0 is free. A paid plan always earns full points.</summary>
        public float Price;
        /// <summary>What a free plan leans on: its points follow how well that is prepared.</summary>
        public TroubleCheck LeansOn;
        /// <summary>How much of the change in the room gets through.</summary>
        public float Softens = 1f;
        public bool KeepsPower;
        /// <summary>What happens to the number of visitors while it lasts.</summary>
        public float Visitors = 1f;
    }

    /// <summary>What a kind of trouble is, and what helps.</summary>
    public sealed class TroubleInfo
    {
        public string Name, Warning, Effect;
        /// <summary>What the room does while it lasts, in °C and points of humidity.</summary>
        public float Heat, Damp;
        public bool CutsPower;
        public float Visitors = 1f;
        /// <summary>How dark it gets, 0 to 1.</summary>
        public float Dark;
        /// <summary>How much it scares frogs that nobody prepared for it.</summary>
        public float Scare;
        /// <summary>What helps, best first; the first three the tank can do are asked for.</summary>
        public TroubleCheck[] Checks;
        public TroublePlan[] Plans;
        /// <summary>The Mastery school that helps with it.</summary>
        public BuildSchool School;
    }

    /// <summary>One thing to have ready, and how much of it.</summary>
    public struct TroubleNeed
    {
        public TroubleCheck Check;
        public int Target;
    }

    /// <summary>
    /// Trouble to prepare for (Phase 9, part 4). Now and then a storm, a heatwave, a burst pipe, a
    /// rival's stunt or a night prowler is on its way. The player gets a few minutes to build what
    /// helps and pick a plan, then it happens to the real tank for two minutes and is judged: about
    /// two thirds on being ready, one third on how the frogs felt.
    ///
    /// The rules: one at a time, always with a warning, and it can be sat out for free or switched
    /// off. It does no lasting harm: nothing dies, breaks or is lost, and frogs never climb out
    /// because of it (see <see cref="CapStress"/>). Doing badly only means no reward.
    /// Saved from version 68.
    /// </summary>
    public sealed class TroubleBoard
    {
        public const string Stream = "troubles";
        public const int Kinds = 5, NeedsEach = 3, PlansEach = 3, Checks = 12;
        public const float FirstWait = 900f, WarningSeconds = 300f, LastsSeconds = 120f, SettleSeconds = 240f;
        /// <summary>The fewest land frogs before trouble bothers to come.</summary>
        public const int MinFrogs = 4;
        public const int PrepPoints = 44, PlanPoints = 20, FrogPoints = 36, SchoolPoints = 10;
        /// <summary>Nodes in the right Mastery school that make it help.</summary>
        public const int SchoolNeeds = 3;

        public static readonly string[] LevelNames = { "Off", "Calm", "Normal", "Wild" };
        private static readonly float[] WaitMin = { 0f, 2100f, 1080f, 480f }, WaitMax = { 0f, 2700f, 1440f, 720f };
        private static readonly float[] Strength = { 0f, 0.7f, 1f, 1.35f }, PayTimes = { 0f, 1f, 1.25f, 1.5f };
        private static readonly int[] StarsAt = { 55, 72, 90 };
        private static readonly int[] Xp = { 0, 40, 80, 140 }, Research = { 0, 0, 1, 2 }, RankPoints = { 0, 1, 2, 4 };

        public static readonly TroubleInfo[] All =
        {
            new TroubleInfo
            {
                Name = "Storm", Warning = "A storm is coming", Effect = "The power goes out: no heaters, no misters. A cold draught gets into the room.",
                Heat = -6f, CutsPower = true, Dark = 0.75f, Visitors = 0.8f, School = BuildSchool.Clockwork,
                Checks = new[] { TroubleCheck.Shelter, TroubleCheck.Lights, TroubleCheck.Warmth, TroubleCheck.Plants },
                Plans = new[]
                {
                    new TroublePlan { Name = "Everyone under cover", Text = "Frogs sit it out in good hiding places.", LeansOn = TroubleCheck.Shelter },
                    new TroublePlan { Name = "Candlelight evening", Text = "With enough lights, visitors stay for the show.", LeansOn = TroubleCheck.Lights, Visitors = 1.6f },
                    new TroublePlan { Name = "Hire a generator", Text = "The heaters and misters keep running.", Price = 2f, KeepsPower = true },
                },
            },
            new TroubleInfo
            {
                Name = "Heatwave", Warning = "A heatwave is coming", Effect = "The room gets hot and dry.",
                Heat = 12f, Damp = -20f, School = BuildSchool.WildHabitat,
                Checks = new[] { TroubleCheck.Shade, TroubleCheck.Water, TroubleCheck.Plants },
                Plans = new[]
                {
                    new TroublePlan { Name = "Long siesta", Text = "Frogs sleep it off in the shade.", LeansOn = TroubleCheck.Shade },
                    new TroublePlan { Name = "Pool party", Text = "With enough water, people come to cool off too.", LeansOn = TroubleCheck.Water, Visitors = 1.4f },
                    new TroublePlan { Name = "Buy ice blocks", Text = "Half of the heat never gets in.", Price = 2f, Softens = 0.5f },
                },
            },
            new TroubleInfo
            {
                Name = "Burst pipe", Warning = "A pipe upstairs is about to burst", Effect = "The room fills with cold damp.",
                Heat = -2f, Damp = 45f, Visitors = 0.8f, School = BuildSchool.BreedersLab,
                Checks = new[] { TroubleCheck.HighSpots, TroubleCheck.DryGround, TroubleCheck.Plants },
                Plans = new[]
                {
                    new TroublePlan { Name = "To high ground", Text = "Frogs climb up and look down on it.", LeansOn = TroubleCheck.HighSpots },
                    new TroublePlan { Name = "Call it a monsoon", Text = "With enough plants it looks as if you meant it.", LeansOn = TroubleCheck.Plants, Visitors = 1.6f },
                    new TroublePlan { Name = "Call a plumber", Text = "Only half of the water gets through.", Price = 2f, Softens = 0.5f },
                },
            },
            new TroubleInfo
            {
                Name = "Rival stunt", Warning = "A rival shop is planning a big day", Effect = "Most visitors go there, unless your tank gives them a reason to come.",
                Visitors = 0.6f, School = BuildSchool.Showroom,
                Checks = new[] { TroubleCheck.PlayKinds, TroubleCheck.Stars, TroubleCheck.RareFrogs },
                Plans = new[]
                {
                    new TroublePlan { Name = "Games day", Text = "Show off every ride and game you have.", LeansOn = TroubleCheck.PlayKinds, Visitors = 1.3f },
                    new TroublePlan { Name = "Meet the stars", Text = "Star frogs bring their fans.", LeansOn = TroubleCheck.Stars, Visitors = 1.3f },
                    new TroublePlan { Name = "Free lemonade", Text = "It costs you, but the queue is at your door.", Price = 2f, Visitors = 1.6f },
                },
            },
            new TroubleInfo
            {
                Name = "Night prowler", Warning = "Something with paws has been at the bins", Effect = "It gets dark, and something walks round the tank. Frogs without a safe place get a fright.",
                Dark = 1f, Scare = 0.35f, School = BuildSchool.Funhouse,
                Checks = new[] { TroubleCheck.Fences, TroubleCheck.Lights, TroubleCheck.Shelter },
                Plans = new[]
                {
                    new TroublePlan { Name = "Fence it off", Text = "A good fence makes frogs feel safe.", LeansOn = TroubleCheck.Fences },
                    new TroublePlan { Name = "Leave the lights on", Text = "Prowlers don't like being looked at.", LeansOn = TroubleCheck.Lights },
                    new TroublePlan { Name = "Hire a night guard", Text = "A torch, a flask of tea and no nonsense.", Price = 2f, Softens = 0.3f },
                },
            },
        };

        public TroubleLevel Level { get; private set; } = TroubleLevel.Calm;
        /// <summary>Seconds until the next warning.</summary>
        public float Timer = FirstWait;
        /// <summary>True from the warning until it is over.</summary>
        public bool Here;
        /// <summary>True while it is happening.</summary>
        public bool Running;
        public TroubleKind Kind;
        /// <summary>Seconds until it starts, or until it is over.</summary>
        public float Left;
        /// <summary>The plan picked, 0 to 2. The paid one is paid for when it is picked.</summary>
        public byte Plan;
        public bool Paid;
        public readonly TroubleNeed[] Needs = new TroubleNeed[NeedsEach];
        /// <summary>Points for being ready (needs, plan and Mastery), fixed when it starts.</summary>
        public float Ready;
        /// <summary>The frogs' comfort added up while it runs, and over how many seconds.</summary>
        public float ComfortSum, Seconds;
        /// <summary>Seconds left in which frogs won't climb out while the room gets back to normal.</summary>
        public float Settling;

        /// <summary>How often each kind has been met, so the rarest comes next.</summary>
        public readonly int[] Met = new int[Kinds];
        public int Handled, Stars, Points;
        /// <summary>The last one's kind and score, or a score of -1.</summary>
        public TroubleKind LastKind;
        public int LastScore = -1;

        public TroubleInfo Info => All[(int)Kind];
        public TroublePlan Chosen => Info.Plans[Plan];
        public bool Warned => Here && !Running;

        /// <summary>True when there is nothing worth saving.</summary>
        public bool Blank => Level == TroubleLevel.Calm && Timer == FirstWait && !Here && Handled == 0 && LastScore < 0 && Settling <= 0f && Array.TrueForAll(Met, m => m == 0);

        // ------------------------------------------------------------------ what it does to the tank

        private float Push => Running ? Strength[(int)Level] * Chosen.Softens : 0f;
        /// <summary>How much warmer (or colder) and damper (or drier) the room is because of it.</summary>
        public float RoomHeat => Info.Heat * Push;
        public float RoomDamp => Info.Damp * Push;
        public bool PowerOut => Running && Info.CutsPower && !Chosen.KeepsPower;
        public float Dark => Running ? Info.Dark : 0f;
        public float VisitorTimes => Running ? Info.Visitors * Chosen.Visitors : 1f;

        /// <summary>
        /// Keeps a frog just calm enough to stay in while there is trouble, and until the room is back
        /// to normal. Frogs that were already past that point are left alone.
        /// </summary>
        public float CapStress(World w, float before, float after)
        {
            if (!Running && Settling <= 0f) return after;
            float cap = w.Build.EscapeAt - 0.1f;
            return after <= cap || after <= before ? after : Math.Max(before, cap);
        }

        // ------------------------------------------------------------------ settings and time

        public void SetLevel(World w, TroubleLevel level)
        {
            if (level == Level) return;
            if (Warned) SitOut(w);
            if (level == TroubleLevel.Off) { if (Running) End(); Level = level; return; }
            // Off to on, or to a livelier setting: not a whole old wait to go.
            Timer = Level == TroubleLevel.Off ? WaitMin[(int)level] : Math.Min(Timer, WaitMax[(int)level]);
            Level = level;
        }

        private void Rest(World w)
        {
            Timer = w.Random.Get(Stream).Range(WaitMin[(int)Level], WaitMax[(int)Level]) * (w.Chaos ? 0.5f : 1f);
        }

        private void End()
        {
            Here = Running = Paid = false;
            Plan = 0;
            Left = Ready = ComfortSum = Seconds = 0f;
            Settling = SettleSeconds;
        }

        public void Update(World w, float dt)
        {
            if (Settling > 0f) Settling = Math.Max(0f, Settling - dt);
            if (Level == TroubleLevel.Off) return;
            if (!Here)
            {
                Timer -= dt;
                if (Timer <= 0f && LandFrogs(w) >= MinFrogs) Warn(w, Pick(w));
                return;
            }
            Left -= dt;
            if (!Running)
            {
                if (Left <= 0f) Begin(w);
                return;
            }
            ComfortSum += Comfort(w) * dt;
            Seconds += dt;
            if (Left <= 0f) Finish(w);
        }

        private TroubleKind Pick(World w)
        {
            var kinds = new List<TroubleKind>();
            int least = int.MaxValue;
            for (int k = 0; k < Kinds; k++)
            {
                if (k == (int)TroubleKind.RivalStunt && !w.Economy.Enabled) continue; // no shop, no rival
                if (Met[k] < least) { least = Met[k]; kinds.Clear(); }
                if (Met[k] == least) kinds.Add((TroubleKind)k);
            }
            return kinds[w.Random.Get(Stream).Range(0, kinds.Count)];
        }

        /// <summary>The warning: works out what to have ready, a little more than the tank has now.</summary>
        public void Warn(World w, TroubleKind kind)
        {
            Kind = kind;
            Here = true;
            Running = Paid = false;
            Plan = 0;
            Left = WarningSeconds;
            Met[(int)kind]++;
            int n = 0;
            foreach (var check in Info.Checks)
            {
                if (n == NeedsEach) break;
                // Skip what can't be built yet, unless there is nothing left to ask for instead.
                if (Info.Checks.Length - Array.IndexOf(Info.Checks, check) > NeedsEach - n && !CanDo(w, check)) continue;
                Needs[n++] = new TroubleNeed { Check = check, Target = TargetFor(w, check) };
            }
            w.Announce(Info.Warning + "! You have " + (int)(WarningSeconds / 60f) + " minutes to get ready. See Trouble in Goals.");
        }

        /// <summary>Lets it come now instead of waiting.</summary>
        public void Begin(World w)
        {
            if (!Warned) return;
            Ready = ReadyPoints(w);
            Running = true;
            Left = LastsSeconds;
            ComfortSum = Seconds = 0f;
            if (Info.Scare > 0f)
            {
                float fright = Info.Scare * Chosen.Softens * Strength[(int)Level] * (1f - NeedShare(w));
                var a = w.Agents;
                for (int i = 0; i < a.Count; i++)
                    if (a.IsLandFrog(i) && !w.Has(SandboxRules.NoStress)) a.Stress[i] = CapStress(w, a.Stress[i], Math.Min(1f, a.Stress[i] + fright));
            }
            w.Announce(Info.Name + "! " + Info.Effect);
        }

        /// <summary>Leaves this one to somebody else: it passes by, and nothing is won or lost. A paid plan is refunded.</summary>
        public void SitOut(World w)
        {
            if (!Warned) return;
            if (Paid) w.Economy.Refund(_price);
            End();
            Settling = 0f;
            Rest(w);
        }

        private float _price;
        /// <summary>What was paid for the plan.</summary>
        public float PricePaid { get => _price; set => _price = value; }

        public static float PriceOf(World w, TroublePlan plan) =>
            plan.Price <= 0f ? 0f : (float)(5.0 * Math.Round(ExpeditionBoard.UnitNow(w) * plan.Price / 5.0));

        /// <summary>Picks a plan before it starts. Changing away from a paid one gives the money back.</summary>
        public bool PickPlan(World w, int plan, out string why)
        {
            why = "";
            if (!Warned || plan < 0 || plan >= PlansEach) return false;
            if (plan == Plan) return true;
            float price = PriceOf(w, Info.Plans[plan]);
            if (!w.Economy.Spend(price, Info.Plans[plan].Name.ToLowerInvariant(), out why)) return false;
            if (Paid) w.Economy.Refund(_price);
            Plan = (byte)plan;
            Paid = Info.Plans[plan].Price > 0f;
            _price = price;
            return true;
        }

        // ------------------------------------------------------------------ being ready

        public static string CheckText(TroubleNeed n)
        {
            int t = n.Target;
            switch (n.Check)
            {
                case TroubleCheck.Shelter: return t + " pieces frogs can hide under or in";
                case TroubleCheck.Lights: return t + (t == 1 ? " light" : " lights");
                case TroubleCheck.Warmth: return t == 1 ? "something that stays warm without power (a basking rock or a campfire)" : t + " things that stay warm without power";
                case TroubleCheck.Plants: return t + " plants";
                case TroubleCheck.Shade: return t + " pieces that give good shade";
                case TroubleCheck.Water: return "open water on " + t + "% of the ground";
                case TroubleCheck.HighSpots: return t + " pieces frogs can climb onto";
                case TroubleCheck.DryGround: return "sand or rock on " + t + "% of the ground";
                case TroubleCheck.PlayKinds: return t + " kinds of ride, game or instrument";
                case TroubleCheck.Stars: return t + (t == 1 ? " star frog" : " star frogs");
                case TroubleCheck.RareFrogs: return t + " frogs showing a mutation or a rare colour";
                default: return t + " pieces of fence or hedge";
            }
        }

        private static bool Fits(TroubleCheck check, PartInfo p)
        {
            switch (check)
            {
                case TroubleCheck.Shelter: return p.Cover;
                case TroubleCheck.Lights: return p.LightRange > 0f;
                case TroubleCheck.Warmth: return p.Warmth > 0f;
                case TroubleCheck.Plants: return PlantLife.IsPlant(p.Kind);
                case TroubleCheck.Shade: return p.Shade >= 0.3f;
                case TroubleCheck.HighSpots: return p.Perch;
                case TroubleCheck.Fences: return p.Fence;
                default: return false;
            }
        }

        private static bool IsPart(TroubleCheck c) => c <= TroubleCheck.Shade || c == TroubleCheck.HighSpots || c == TroubleCheck.Fences;

        /// <summary>Whether the player could do something about a check now.</summary>
        private static bool CanDo(World w, TroubleCheck check)
        {
            if (!IsPart(check) || Have(w, check) > 0) return true;
            foreach (var p in Parts.All) if (Fits(check, p) && !CultureState.IsFrogMade(p.Kind) && w.Economy.PartUnlocked(p.Kind)) return true;
            return false;
        }

        /// <summary>How much of it the tank has.</summary>
        public static int Have(World w, TroubleCheck check)
        {
            int n = 0;
            var a = w.Agents;
            switch (check)
            {
                case TroubleCheck.Water: return Percent(w.Environment.Water);
                case TroubleCheck.DryGround: return Percent(w.Environment.Dry);
                case TroubleCheck.PlayKinds: return GoalBoard.PlayKindsUsed(w);
                case TroubleCheck.Stars: return w.Moments.Stars(w).Count;
                case TroubleCheck.RareFrogs:
                    for (int i = 0; i < a.Count; i++)
                        if (a.IsLandFrog(i) && (a.Genes[i].Visible != 0 || Morphs.ShowingCount(a.Genes[i].Morphs) > 0)) n++;
                    return n;
                default:
                    foreach (var p in w.Parts.All) if (Fits(check, p.Info)) n++;
                    return n;
            }
        }

        private static int Percent(float[] cells)
        {
            float sum = 0f;
            foreach (float c in cells) sum += c;
            return cells.Length == 0 ? 0 : (int)Math.Round(100f * sum / cells.Length);
        }

        private static int TargetFor(World w, TroubleCheck check)
        {
            int have = Have(w, check);
            // A full tank is only asked to keep what it has.
            if (IsPart(check) && w.Parts.Count + 6 > PartStore.MaxParts) return Math.Max(1, have);
            switch (check)
            {
                case TroubleCheck.Warmth: return Math.Max(1, Math.Min(4, have));
                case TroubleCheck.Lights: return Between(3, have + 2, 16);
                case TroubleCheck.Plants: return Between(5, have + 2, 30);
                case TroubleCheck.Fences: return Between(6, have + 3, 30);
                case TroubleCheck.Water: return Between(4, have + 2, 15);
                case TroubleCheck.DryGround: return Between(8, have + 3, 25);
                case TroubleCheck.PlayKinds: return Between(3, have + 1, 12);
                case TroubleCheck.Stars: return Between(1, have, 5);
                case TroubleCheck.RareFrogs: return Between(2, have, 8);
                default: return Between(4, have + 2, 24);
            }
        }

        private static int Between(int least, int want, int most) => Math.Max(least, Math.Min(most, want));

        private static float Share(World w, TroubleNeed n) => Math.Min(1f, Have(w, n.Check) / (float)Math.Max(1, n.Target));

        /// <summary>How well the three needs are met, 0 to 1.</summary>
        public float NeedShare(World w)
        {
            float sum = 0f;
            foreach (var n in Needs) sum += Share(w, n);
            return sum / NeedsEach;
        }

        /// <summary>What a plan is worth now: all of it for a paid one, more the better prepared for a free one.</summary>
        public int PlanWorth(World w, int plan)
        {
            var p = Info.Plans[plan];
            if (p.Price > 0f) return PlanPoints;
            foreach (var n in Needs) if (n.Check == p.LeansOn) return (int)Math.Round(PlanPoints * (0.3f + 0.7f * Share(w, n)));
            return PlanPoints / 2;
        }

        /// <summary>Whether the tank's Mastery build helps with this kind.</summary>
        public bool SchoolHelps(World w) => w.Build.InSchool(Info.School) >= SchoolNeeds;

        public float ReadyPoints(World w) => PrepPoints * NeedShare(w) + PlanWorth(w, Plan) + (SchoolHelps(w) ? SchoolPoints : 0);

        // ------------------------------------------------------------------ how it went

        private static int LandFrogs(World w)
        {
            int n = 0;
            for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) n++;
            return n;
        }

        private static float Comfort(World w)
        {
            var a = w.Agents;
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) { sum += a.Comfort[i] * (1f - 0.5f * a.Stress[i]); n++; }
            return n > 0 ? sum / n : 0f;
        }

        /// <summary>Points for the frogs so far: none at a comfort of 30%, all at 80%.</summary>
        public float FrogScore => Seconds <= 0f ? 0f : FrogPoints * TerrainGrid.Clamp((ComfortSum / Seconds - 0.3f) / 0.5f, 0f, 1f);

        public static int StarsFor(int score)
        {
            int s = 0;
            while (s < StarsAt.Length && score >= StarsAt[s]) s++;
            return s;
        }

        /// <summary>What a number of stars pays at the level set now, in words.</summary>
        public string RewardText(World w, int stars)
        {
            string rank = RankPoints[stars] + (RankPoints[stars] == 1 ? " rank point" : " rank points");
            if (!w.Economy.Enabled) return rank;
            return Economy.Format(Money(w, stars)) + ", " + Xp[stars] + " Mastery, "
                + (Research[stars] > 0 ? Research[stars] + (Research[stars] == 1 ? " research point, " : " research points, ") : "") + rank;
        }

        private float Money(World w, int stars) => (float)Math.Round(RequestBoard.DailyReward(w) * stars * PayTimes[(int)Level]);

        private void Finish(World w)
        {
            int score = Math.Min(100, (int)Math.Round(Ready + FrogScore)), stars = StarsFor(score);
            LastKind = Kind;
            LastScore = score;
            string text = Info.Name + " over. " + score + " points";
            if (stars == 0) text += ". No harm done, better luck next time.";
            else
            {
                Handled++;
                Stars += stars;
                Points += RankPoints[stars];
                text += ", " + stars + (stars == 1 ? " star" : " stars") + "! +" + RewardText(w, stars) + ".";
                w.Economy.Earn(Money(w, stars));
                w.Economy.AddResearchPoints(Research[stars]);
                if (w.Economy.Enabled) w.Economy.Reputation = Math.Min(100f, w.Economy.Reputation + stars);
                w.Build.AddXp(w, Xp[stars]);
                w.Goals.CountBonus(w);
                w.Goals.NoteTrouble(w, stars);
            }
            End();
            Rest(w);
            w.Announce(text);
        }

        /// <summary>For reading saves.</summary>
        internal void Restore(TroubleLevel level) => Level = level;
    }

    /// <summary>Trouble, once a second.</summary>
    public sealed class TroubleSystem : ISimSystem
    {
        public string Name => "Troubles";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt)
        {
            if (GoalBoard.Available(world)) world.Troubles.Update(world, dt);
        }
    }
}
