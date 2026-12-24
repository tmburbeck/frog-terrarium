using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What a racer is good at. Never reorder: saves store the number.</summary>
    public enum RaceSkill : byte
    {
        Sprint = 0,
        Swim = 1,
        Climb = 2,
        /// <summary>Quick off the line, and fast past anything loud and colourful.</summary>
        Nerve = 3,
        Stamina = 4,
    }

    /// <summary>How a racer spreads its strength over a race.</summary>
    public enum RaceTactic : byte
    {
        FastStart = 0,
        Steady = 1,
        LateSprint = 2,
    }

    /// <summary>One of Sheen Pets' cups: what the course has to have, and how good their racers are.</summary>
    public sealed class DerbyCup
    {
        public string Name, Text;
        public float Length, Water, Climb;
        public int PlayKinds;
        /// <summary>How good the rivals are, in skill points.</summary>
        public float Level;
    }

    /// <summary>A frog the player has trained or raced.</summary>
    public sealed class DerbyFrog
    {
        public int Id;
        /// <summary>What it is training now, or -1.</summary>
        public int Focus = -1;
        /// <summary>Skill points learnt so far, per <see cref="RaceSkill"/>.</summary>
        public readonly float[] Learnt = new float[DerbyBoard.Skills];
        public int Races, Wins;

        public float Total
        {
            get
            {
                float t = 0f;
                foreach (float s in Learnt) t += s;
                return t;
            }
        }
    }

    /// <summary>One frog in a race.</summary>
    public sealed class DerbyRunner
    {
        public string Name;
        /// <summary>The player's frog, or 0 for one of the rivals.</summary>
        public int FrogId;
        /// <summary>For a rival: its place in <see cref="DerbyBoard.Rivals"/>.</summary>
        public int Index;
        public readonly float[] Skill = new float[DerbyBoard.Skills];
        public RaceTactic Tactic;
        /// <summary>Metres along the course.</summary>
        public float Along;
        /// <summary>1 fresh, 0 worn out.</summary>
        public float Energy = 1f;
        public float Pushing;
        public int PushesLeft = DerbyBoard.Pushes;
        /// <summary>How well it feels today, about 1.</summary>
        public float Form = 1f;
        /// <summary>Seconds before it notices the start.</summary>
        public float Reaction;
        /// <summary>For a rival: how far round it spends its next push, 0 to 1.</summary>
        public float NextPush = 1f;
        /// <summary>Metres to the side of the line it runs on.</summary>
        public float Lane;
        /// <summary>Its time in seconds, or 0 while it is still going.</summary>
        public float Finished;
        /// <summary>Seconds spent on each kind of ground.</summary>
        public readonly float[] Split = new float[4];
    }

    /// <summary>How the last race went.</summary>
    public sealed class DerbyResult
    {
        public string Title, Reward = "";
        /// <summary>The runners, first to last.</summary>
        public readonly List<DerbyRunner> Order = new List<DerbyRunner>();
        /// <summary>The player's place, from 1.</summary>
        public int Place;
        public bool Practice;
        public float Length;
        /// <summary>The kind of ground that cost the player's frog the most time against the best rival, or -1.</summary>
        public int Weakest = -1;
    }

    /// <summary>
    /// The frog derby (Phase 9, part 5). The player lays out a course with race flags in the real
    /// tank, picks a racer, trains it and races it against Sheen Pets' frogs for six cups, then for as
    /// many grudge matches as they like. What a frog is good at comes from its species, genes and
    /// mutations, so breeding makes racers; the course is the player's own, so it can be built to suit them.
    ///
    /// The rules: nothing is on a clock, entering is free, and losing costs nothing. Each cup pays
    /// once, and grudge matches get harder with every win, so there is no easy race to repeat.
    /// Saved from version 69 (a race that is on is not: the frogs just go home).
    /// </summary>
    public sealed class DerbyBoard
    {
        public const string Stream = "derby";
        public const int Skills = 5, RivalCount = 3, Pushes = 2, MaxTraining = 3;
        /// <summary>The most skill points one frog can learn, over all skills together.</summary>
        public const float MaxLearnt = 30f;
        public const float WalkLimit = 20f, CountdownSeconds = 3f, PushSeconds = 3f, WaitForRest = 15f, LongestRace = 240f;
        private const float PushSpeed = 1.35f, PushCost = 0.16f, LaneWidth = 0.32f;

        public static readonly string[] SkillNames = { "Sprint", "Swim", "Climb", "Nerve", "Stamina" };
        public static readonly string[] TacticNames = { "Fast start", "Steady", "Late sprint" };
        public static readonly string[] TacticTexts =
        {
            "Goes hard for the first third. Good on short courses.",
            "Wastes the least strength. Good on long courses.",
            "Holds back, then goes for it in the last third. Needs something left to do it with.",
        };

        public static readonly DerbyCup[] Cups =
        {
            new DerbyCup { Name = "Backyard Dash", Text = "Any course will do.", Level = 30f, Length = 10f },
            new DerbyCup { Name = "Splash Cup", Text = "Their frogs have a pool at home.", Level = 39f, Length = 12f, Water = 0.2f },
            new DerbyCup { Name = "Boulder Scramble", Text = "Rocks, logs, ramps and hills.", Level = 41f, Length = 12f, Climb = 0.15f },
            new DerbyCup { Name = "Funhouse Rally", Text = "Past the slides and the noise.", Level = 42f, Length = 15f, PlayKinds = 2 },
            new DerbyCup { Name = "The Long Hop", Text = "Strength counts more than speed.", Level = 46f, Length = 30f },
            new DerbyCup { Name = "Sheen Invitational", Text = "A bit of everything, against their best.", Level = 50f, Length = 20f, Water = 0.1f, Climb = 0.1f, PlayKinds = 1 },
        };

        private static readonly string[] RivalNames =
        {
            "Buffed Betty", "Chrome Hopper", "Gloss Boss", "Mirror Max", "Polished Pete", "Shiny Sid",
            "Sir Sparkle", "Slick Nick", "Sterling", "Triple Coat", "Turbo Wax", "Varnish Vera",
        };

        // ------------------------------------------------------------------ saved

        /// <summary>Cups won so far; they come in order.</summary>
        public int CupsWon;
        /// <summary>Grudge matches won: each makes the next one harder.</summary>
        public int GrudgesWon;
        public int Races, Points;
        public readonly List<DerbyFrog> Frogs = new List<DerbyFrog>();

        public bool Blank => CupsWon == 0 && GrudgesWon == 0 && Races == 0 && Points == 0 && Frogs.Count == 0;

        // ------------------------------------------------------------------ the race that is on (not saved)

        /// <summary>The runners, or an empty list when no race is on. The player's frog comes first.</summary>
        public readonly List<DerbyRunner> Runners = new List<DerbyRunner>();
        /// <summary>Sheen Pets' frogs, for drawing: they are guests, never part of the tank.</summary>
        public readonly AgentStore Rivals = new AgentStore(RivalCount);
        public DerbyCourse Track { get; private set; }
        public bool Practice { get; private set; }
        /// <summary>Seconds until the start once everyone is lined up.</summary>
        public float Countdown { get; private set; }
        /// <summary>True while the player's frog is still on its way to the start.</summary>
        public bool Walking { get; private set; }
        /// <summary>Seconds since the start.</summary>
        public float Clock { get; private set; }
        public DerbyResult Last { get; private set; }
        private float _walked;

        public bool On => Runners.Count > 0;
        public bool Started => On && !Walking && Countdown <= 0f;
        public DerbyRunner Mine => On ? Runners[0] : null;
        /// <summary>The frog that is racing (its brain has the day off), or 0.</summary>
        public int RacingId => On ? Runners[0].FrogId : 0;

        // ------------------------------------------------------------------ the course

        private DerbyCourse _course;
        private int _partsSeen = -1, _groundSeen = -1;

        /// <summary>The course as the tank is now. Looked at again only when a piece or the ground changes.</summary>
        public DerbyCourse Course(World w)
        {
            if (_course == null || _partsSeen != w.Parts.Version || _groundSeen != w.Terrain.Version)
            {
                _course = DerbyCourse.Of(w);
                _partsSeen = w.Parts.Version;
                _groundSeen = w.Terrain.Version;
            }
            return _course;
        }

        public bool Grudge => CupsWon >= Cups.Length;
        /// <summary>The cup to race for next, or null when only grudge matches are left.</summary>
        public DerbyCup NextCup => Grudge ? null : Cups[CupsWon];
        public string NextTitle => Grudge ? "Grudge match " + (GrudgesWon + 1) : NextCup.Name;
        /// <summary>How good the rivals in the next race are.</summary>
        public float NextLevel => Grudge ? Math.Min(100f, Cups[Cups.Length - 1].Level + 3f + 2f * GrudgesWon) : NextCup.Level;

        /// <summary>What the next cup asks of the course, one line each, and whether it is there.</summary>
        public List<KeyValuePair<string, bool>> CourseNeeds(World w)
        {
            var list = new List<KeyValuePair<string, bool>>();
            var cup = NextCup;
            if (cup == null) return list;
            var c = Course(w);
            void Need(string text, bool met) => list.Add(new KeyValuePair<string, bool>(text, c.Ready && met));
            Need("At least " + (int)cup.Length + " m long", c.Length >= cup.Length);
            if (cup.Water > 0f) Need("At least " + Percent(cup.Water) + " through water", c.Share[(int)CourseGround.Water] >= cup.Water);
            if (cup.Climb > 0f) Need("At least " + Percent(cup.Climb) + " climbing (steep ground, or low pieces to hop over)", c.Share[(int)CourseGround.Climb] >= cup.Climb);
            if (cup.PlayKinds > 0)
                Need("Goes right past " + (cup.PlayKinds == 1 ? "a playground, band or games piece" : cup.PlayKinds + " kinds of playground, band or games piece"), c.PlayKinds >= cup.PlayKinds);
            return list;
        }

        private static string Percent(float share) => (int)Math.Round(share * 100f) + "%";

        /// <summary>
        /// Puts down a simple course of five flags round a spot, for a player who doesn't want to start
        /// from nothing. Pays for the flags. False (and why) if there is no room or no money for it.
        /// </summary>
        public bool LayCourse(World w, float x, float z, out string why)
        {
            why = "";
            const int n = 5;
            var info = Parts.Info(PartKind.RaceFlag);
            if (Course(w).Flags.Count > 0) { why = "There are flags down already."; return false; }
            if (!w.Economy.CanAfford(n * Economy.PartCost(PartKind.RaceFlag, 1f))) { w.Economy.Spend(n * Economy.PartCost(PartKind.RaceFlag, 1f), "a set of flags", out why); return false; }
            float rx = Math.Min(4f, w.HalfSizeX - 0.6f), rz = Math.Min(3f, w.HalfSizeZ - 0.6f);
            x = TerrainGrid.Clamp(x, rx + 0.5f - w.HalfSizeX, w.HalfSizeX - rx - 0.5f);
            z = TerrainGrid.Clamp(z, rz + 0.5f - w.HalfSizeZ, w.HalfSizeZ - rz - 0.5f);
            for (int turn = 0; turn < 12; turn++)
            {
                var placed = new List<PlacedPart>();
                for (int k = 0; k < n; k++)
                {
                    PlacedPart flag = null;
                    for (int pull = 0; pull < 4 && flag == null; pull++)
                    {
                        double a = (turn * 30 + k * 62) * Math.PI / 180.0;
                        float r = 1f - 0.12f * pull;
                        flag = w.Parts.Place(new PlacedPart
                        {
                            Kind = PartKind.RaceFlag, X = x + rx * r * (float)Math.Cos(a), Z = z + rz * r * (float)Math.Sin(a),
                            R = info.R, G = info.G, B = info.B,
                        }, w.Terrain, out _);
                    }
                    if (flag != null) placed.Add(flag);
                }
                if (placed.Count == n && Course(w).Ready)
                {
                    w.Economy.Spend(n * Economy.PartCost(PartKind.RaceFlag, 1f), "a set of flags", out _);
                    return true;
                }
                foreach (var p in placed) w.Parts.Remove(p.Id);
            }
            why = "There is no clear way round here. Look at a more open spot, or place the flags yourself.";
            return false;
        }

        // ------------------------------------------------------------------ racers

        public DerbyFrog Find(int frogId) => Frogs.Find(f => f.Id == frogId);

        private DerbyFrog FrogFor(int id)
        {
            var f = Find(id);
            if (f == null) Frogs.Add(f = new DerbyFrog { Id = id });
            return f;
        }

        /// <summary>Whether it is a frog that is out of the water and past the froglet stage.</summary>
        public static bool CanEverRace(World w, int frogId)
        {
            int i = w.Agents.IndexOf(frogId);
            return i >= 0 && w.Agents.IsLandFrog(i) && w.Agents.Stage[i] >= LifeStage.Juvenile;
        }

        /// <summary>Why this frog can't race now, or an empty string.</summary>
        public static string RacerProblem(World w, int frogId)
        {
            var a = w.Agents;
            int i = a.IndexOf(frogId);
            if (i < 0 || !a.IsLandFrog(i)) return "Pick a frog.";
            if (a.Stage[i] < LifeStage.Juvenile) return "It is too young to race.";
            if (a.MateId[i] != 0) return "She is carrying eggs.";
            if (a.RidePart[i] != 0) return "It is busy playing. Wait until it is done.";
            if (a.Hunger[i] > 0.75f) return "It is too hungry to race.";
            if (a.Thirst[i] > 0.75f) return "It is too thirsty to race.";
            if (a.Stress[i] > 0.7f) return "It is too stressed to race.";
            if (w.CalledTo(frogId, out _, out _, out _, out _)) return "It is busy with something it is making, a show or a meeting.";
            return "";
        }

        /// <summary>What a frog is born with, 5 to 70: its species, genes and mutations.</summary>
        public static float Talent(World w, int i, RaceSkill skill)
        {
            var a = w.Agents;
            var sp = SpeciesCatalog.FrogOf(a, i);
            var g = a.Genes[i];
            ushort seen = g.Visible;
            bool stubby = Mutations.Shows(seen, Mutation.StubbyLegs);
            float s;
            switch (skill)
            {
                case RaceSkill.Sprint:
                    s = 38f + (sp.TravelSpeed - 0.7f) * 110f + (g.Size - 1f) * 20f;
                    break;
                case RaceSkill.Swim:
                    s = 32f + (0.5f * (sp.MinHumidity + sp.MaxHumidity) - 65f) * 0.6f + (g.Size - 1f) * 60f + (sp.LikesPerches ? 0f : 14f)
                        + (Mutations.Shows(seen, Mutation.LongLegs) ? 8f : 0f);
                    break;
                case RaceSkill.Climb:
                    s = 32f + (sp.LikesPerches ? 10f : -6f) - (g.Size - 1f) * 70f + (sp.ClimbSkill - 1f) * 12f + (stubby ? 8f : 0f);
                    break;
                case RaceSkill.Nerve:
                    s = 12f + 48f * g.Boldness + (Mutations.Shows(seen, Mutation.Teeth) ? 7f : 0f) + (Mutations.Shows(seen, Mutation.GiantEyes) ? 7f : 0f)
                        + (Mutations.Shows(seen, Mutation.LoudCall) ? 7f : 0f);
                    break;
                default:
                    s = 36f + (g.Longevity - 1f) * 70f + (stubby ? 14f : 0f);
                    break;
            }
            return TerrainGrid.Clamp(s, 5f, 70f);
        }

        /// <summary>How good a frog is today, 5 to 100: born with, learnt, and how it is doing.</summary>
        public float SkillOf(World w, int frogId, RaceSkill skill)
        {
            int i = w.Agents.IndexOf(frogId);
            return i < 0 ? 0f : SkillAt(w, i, skill);
        }

        private float SkillAt(World w, int i, RaceSkill skill)
        {
            int frogId = w.Agents.Id[i];
            float s = Talent(w, i, skill);
            var f = Find(frogId);
            if (f != null) s += f.Learnt[(int)skill];
            var a = w.Agents;
            if (skill == RaceSkill.Nerve)
            {
                s += 6f * a.Tame[i];
                var record = w.Moments.Find(frogId);
                if (record != null && record.IsStar) s += 8f; // used to a crowd
            }
            if (skill == RaceSkill.Stamina)
            {
                if (a.Stage[i] == LifeStage.Elder) s -= 12f;
                s += 14f * (a.Comfort[i] - 0.7f) - 12f * Math.Max(a.Hunger[i], a.Thirst[i]);
            }
            if (skill == RaceSkill.Sprint && a.Stage[i] == LifeStage.Juvenile) s -= 8f;
            return TerrainGrid.Clamp(s, 5f, 100f);
        }

        /// <summary>
        /// The frogs that would go round the course fastest as it is now, best first, with a rough guess
        /// of their time in seconds. With no course yet, a plain 20 m on the flat.
        /// </summary>
        public List<KeyValuePair<int, float>> Fastest(World w, int most)
        {
            var list = new List<KeyValuePair<int, float>>();
            var a = w.Agents;
            var c = Course(w);
            var r = new DerbyRunner();
            float length = c.Ready ? c.Length : 20f;
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i) || a.Stage[i] < LifeStage.Juvenile) continue;
                for (int k = 0; k < Skills; k++) r.Skill[k] = SkillAt(w, i, (RaceSkill)k);
                float seconds = ReactionOf(r);
                if (!c.Ready) seconds += length / Pace(r, CourseGround.Flat);
                else for (int g = 0; g < 4; g++) seconds += c.Share[g] * length / Pace(r, (CourseGround)g);
                // Whoever runs out of strength before the end does the rest at about three quarters of the speed.
                float lasts = 0.85f / CostPerMetre(r.Skill[(int)RaceSkill.Stamina]);
                if (lasts < length) seconds *= 1f + 0.35f * (length - lasts) / length;
                list.Add(new KeyValuePair<int, float>(a.Id[i], seconds));
            }
            list.Sort((p, q) => p.Value != q.Value ? p.Value.CompareTo(q.Value) : p.Key.CompareTo(q.Key));
            if (list.Count > most) list.RemoveRange(most, list.Count - most);
            return list;
        }

        private static float CostPerMetre(float stamina) => 0.044f - 0.0003f * stamina;

        /// <summary>
        /// Sets what a frog trains (-1 to stop). It then learns by itself while it lives its life, up to
        /// <see cref="MaxLearnt"/> points in all, so what matters is where they go.
        /// </summary>
        public bool Train(World w, int frogId, int skill, out string why)
        {
            why = "";
            int i = w.Agents.IndexOf(frogId);
            if (i < 0 || !w.Agents.IsLandFrog(i)) { why = "Pick a frog."; return false; }
            if (skill < 0) { var had = Find(frogId); if (had != null) had.Focus = -1; return true; }
            var f = Find(frogId);
            if (f != null && f.Total >= MaxLearnt) { why = "It has learnt all it can."; return false; }
            if (f == null || f.Focus < 0)
            {
                int busy = 0;
                foreach (var other in Frogs) if (other.Focus >= 0) busy++;
                if (busy >= MaxTraining) { why = "You can train " + MaxTraining + " frogs at a time."; return false; }
            }
            FrogFor(frogId).Focus = Math.Min(Skills - 1, skill);
            return true;
        }

        /// <summary>Points a minute, from 3 with no course to 12 on a course that has a lot of what it is learning.</summary>
        public float TrainingRate(World w, RaceSkill skill)
        {
            var c = Course(w);
            float suits = 0f;
            if (c.Ready)
            {
                switch (skill)
                {
                    case RaceSkill.Sprint: suits = c.Share[(int)CourseGround.Flat] * 1.25f; break;
                    case RaceSkill.Swim: suits = c.Share[(int)CourseGround.Water] * 3f; break;
                    case RaceSkill.Climb: suits = c.Share[(int)CourseGround.Climb] * 3f; break;
                    case RaceSkill.Nerve: suits = c.Share[(int)CourseGround.Fun] * 3f; break;
                    default: suits = c.Length / 30f; break;
                }
            }
            return 3f + 9f * Math.Min(1f, suits);
        }

        /// <summary>Training, once a second. Frogs that are gone are forgotten.</summary>
        internal void Learn(World w, float dt)
        {
            for (int k = Frogs.Count - 1; k >= 0; k--)
            {
                var f = Frogs[k];
                if (w.Agents.IndexOf(f.Id) < 0) { Frogs.RemoveAt(k); continue; }
                if (f.Focus < 0) continue;
                float room = MaxLearnt - f.Total;
                f.Learnt[f.Focus] += Math.Min(room, TrainingRate(w, (RaceSkill)f.Focus) * dt / 60f);
                if (f.Total < MaxLearnt - 0.001f) continue;
                f.Focus = -1;
                w.Announce(SpeciesCatalog.FrogName(f.Id) + " has learnt all it can. Time to race!");
            }
        }

        // ------------------------------------------------------------------ racing

        /// <summary>Enters a frog: for the next cup or grudge match, or alone for practice.</summary>
        public bool Enter(World w, int frogId, RaceTactic tactic, bool practice, out string why)
        {
            why = "";
            if (!GoalBoard.Available(w)) { why = "Not right now."; return false; }
            if (On) { why = "A race is on already."; return false; }
            var course = Course(w);
            if (!course.Ready) { why = course.Problem; return false; }
            if ((why = RacerProblem(w, frogId)).Length > 0) return false;
            if (!practice)
                foreach (var need in CourseNeeds(w))
                    if (!need.Value) { why = "The course isn't right for this cup yet: " + char.ToLowerInvariant(need.Key[0]) + need.Key.Substring(1) + "."; return false; }

            var rng = w.Random.Get(Stream);
            Practice = practice;
            Track = course;
            var mine = new DerbyRunner { Name = SpeciesCatalog.FrogName(frogId), FrogId = frogId, Tactic = tactic, Form = rng.Range(0.98f, 1.02f) };
            for (int k = 0; k < Skills; k++) mine.Skill[k] = SkillOf(w, frogId, (RaceSkill)k);
            Runners.Add(mine);
            if (!practice) AddRivals(w, rng);
            for (int k = 0; k < Runners.Count; k++)
            {
                Runners[k].Lane = (k - (Runners.Count - 1) * 0.5f) * LaneWidth;
                Runners[k].Reaction = ReactionOf(Runners[k]);
            }
            Walking = true;
            Countdown = CountdownSeconds;
            _walked = Clock = 0f;
            Last = null;
            int i = w.Agents.IndexOf(frogId);
            w.Agents.Goal[i] = Goal.Wander;
            w.Agents.TargetId[i] = 0;
            w.Agents.Alarm[i] = 0f;
            for (int k = 1; k < Runners.Count; k++) Put(w, Runners[k], 0f, 0f, 0f);
            Rivals.RememberPositions();
            return true;
        }

        private static float ReactionOf(DerbyRunner r) => 0.9f * (1f - r.Skill[(int)RaceSkill.Nerve] / 100f);

        private void AddRivals(World w, SeededRandom rng)
        {
            Rivals.Clear();
            var names = new List<string>(RivalNames);
            float level = NextLevel;
            for (int k = 0; k < RivalCount; k++)
            {
                int n = rng.Range(0, names.Count);
                var r = new DerbyRunner
                {
                    Name = names[n], Index = k, Tactic = (RaceTactic)rng.Range(0, 3), Form = rng.Range(0.98f, 1.02f), NextPush = rng.Range(0.15f, 0.5f),
                };
                names.RemoveAt(n);
                // The first is their best; the others are a little behind it. Each is strong at one thing and weak at another.
                int strong = rng.Range(0, Skills), weak = (strong + rng.Range(1, Skills)) % Skills;
                for (int s = 0; s < Skills; s++)
                    r.Skill[s] = TerrainGrid.Clamp(level - 3f * k + rng.Range(-4f, 4f) + (s == strong ? 8f : s == weak ? -8f : 0f), 5f, 100f);
                Runners.Add(r);

                int i = Rivals.Add(AgentKind.Frog, 0f, 0f, 0f);
                Rivals.Id[i] = 100000000 + k; // never the id of a frog in the tank
                Rivals.Species[i] = (byte)rng.Range(0, SpeciesCatalog.Frogs.Length);
                var genes = Genome.Wild(rng);
                genes.Hue = rng.Range(0.6f, 1f); // everything from Sheen Pets is a bit too bright
                if (strong == (int)RaceSkill.Sprint && level > 40f) genes.Alleles = Mutations.WithCopies(genes.Alleles, Mutation.LongLegs, 2);
                if (strong == (int)RaceSkill.Climb && level > 40f) genes.Alleles = Mutations.WithCopies(genes.Alleles, Mutation.Claws, 2);
                Rivals.Genes[i] = genes;
                Rivals.Growth[i] = 1e6f;
                Rivals.Goal[i] = Goal.Wander;
            }
        }

        /// <summary>Tells the player's frog to give it everything for a few seconds. It has two of these in it.</summary>
        public bool Push()
        {
            var r = Mine;
            if (r == null || !Started || r.Finished > 0f || r.Pushing > 0f || r.PushesLeft == 0) return false;
            r.PushesLeft--;
            r.Pushing = PushSeconds;
            return true;
        }

        /// <summary>Stops the race: nothing is won or lost.</summary>
        public void CallOff(World w)
        {
            if (!On) return;
            int i = w.Agents.IndexOf(RacingId);
            if (i >= 0) { w.Agents.VelX[i] = 0f; w.Agents.VelZ[i] = 0f; w.Agents.PosY[i] = MovementSystem.SurfaceHeight(w, w.Agents.PosX[i], w.Agents.PosZ[i]); }
            Runners.Clear();
            Rivals.Clear();
            Track = null;
            Walking = false;
        }

        /// <summary>How fast a runner goes on this ground when fresh, in metres a second.</summary>
        public static float Pace(DerbyRunner r, CourseGround ground)
        {
            switch (ground)
            {
                case CourseGround.Water: return 0.3f + 0.009f * r.Skill[(int)RaceSkill.Swim];
                case CourseGround.Climb: return 0.3f + 0.008f * r.Skill[(int)RaceSkill.Climb];
                case CourseGround.Fun: return 0.4f + 0.013f * r.Skill[(int)RaceSkill.Nerve];
                default: return 0.6f + 0.01f * r.Skill[(int)RaceSkill.Sprint];
            }
        }

        private static float Effort(RaceTactic tactic, float share)
        {
            switch (tactic)
            {
                case RaceTactic.FastStart: return share < 0.34f ? 1.1f : 0.98f;
                case RaceTactic.LateSprint: return share < 0.66f ? 0.96f : 1.12f;
                default: return 1f;
            }
        }

        /// <summary>Moves a race on by one step (30 a second, just after everything else has moved).</summary>
        internal void Step(World w, float dt)
        {
            if (!On) return;
            var a = w.Agents;
            Rivals.RememberPositions();
            int i = a.IndexOf(RacingId);
            if (i < 0)
            {
                CallOff(w);
                w.Announce("The race is off: your racer has gone.");
                return;
            }
            if (Walking) { WalkToStart(w, i, dt); return; }
            if (Countdown > 0f)
            {
                Countdown -= dt;
                foreach (var r in Runners) Put(w, r, 0f, 0f, dt);
                return;
            }
            Clock += dt;
            bool allIn = true;
            foreach (var r in Runners)
            {
                if (r.Finished > 0f) { Put(w, r, Track.Length, 0f, dt); continue; }
                Run(w, r, dt);
                allIn &= r.Finished > 0f;
            }
            var mine = Mine;
            if (allIn || Clock > LongestRace || (mine.Finished > 0f && Clock > mine.Finished + WaitForRest)) Finish(w);
        }

        private void WalkToStart(World w, int i, float dt)
        {
            var a = w.Agents;
            _walked += dt;
            SpotOf(Runners[0], 0f, out float x, out float z);
            float dx = x - a.PosX[i], dz = z - a.PosZ[i], far = (float)Math.Sqrt(dx * dx + dz * dz);
            // It hurries, and gets a lift if it is still a long way off after a while.
            float step = Math.Max(1.4f, far / Math.Max(0.5f, WalkLimit - _walked)) * dt;
            if (far <= step)
            {
                Walking = false;
                Put(w, Runners[0], 0f, 0f, dt);
                return;
            }
            a.PosX[i] += dx / far * step;
            a.PosZ[i] += dz / far * step;
            a.PosY[i] = MovementSystem.SurfaceHeight(w, a.PosX[i], a.PosZ[i]);
            a.VelX[i] = dx / far * step / dt;
            a.VelZ[i] = dz / far * step / dt;
        }

        private void Run(World w, DerbyRunner r, float dt)
        {
            if (Clock < r.Reaction) { Put(w, r, r.Along, 0f, dt); return; }
            float share = r.Along / Track.Length;
            if (r.FrogId == 0 && r.PushesLeft > 0 && r.Pushing <= 0f && share >= r.NextPush)
            {
                r.PushesLeft--;
                r.Pushing = PushSeconds;
                r.NextPush = Math.Max(0.6f, share + 0.2f);
            }
            var ground = Track.GroundAt(r.Along);
            float effort = Effort(r.Tactic, share) * (r.Pushing > 0f ? PushSpeed : 1f);
            float speed = Pace(r, ground) * effort * r.Form * (0.6f + 0.4f * Math.Min(1f, r.Energy / 0.2f));
            // Going faster than its natural pace costs much more; stamina decides how long that lasts.
            float cost = CostPerMetre(r.Skill[(int)RaceSkill.Stamina]) * Effort(r.Tactic, share) * Effort(r.Tactic, share)
                * (r.Tactic == RaceTactic.Steady ? 0.88f : 1f) * (ground == CourseGround.Climb ? 1.4f : ground == CourseGround.Water ? 1.15f : 1f);
            r.Energy = Math.Max(0f, r.Energy - cost * speed * dt - (r.Pushing > 0f ? PushCost * dt / PushSeconds : 0f));
            r.Pushing = Math.Max(0f, r.Pushing - dt);
            r.Split[(int)ground] += dt;
            r.Along += speed * dt;
            if (r.Along >= Track.Length)
            {
                r.Finished = Clock - (r.Along - Track.Length) / speed;
                r.Along = Track.Length;
            }
            Put(w, r, r.Along, speed, dt);
        }

        private void SpotOf(DerbyRunner r, float along, out float x, out float z)
        {
            Track.PointAt(along, out float px, out float pz, out float dx, out float dz);
            x = px + dz * r.Lane;
            z = pz - dx * r.Lane;
        }

        /// <summary>Stands a runner on the course, facing along it.</summary>
        private void Put(World w, DerbyRunner r, float along, float speed, float dt)
        {
            var a = r.FrogId != 0 ? w.Agents : Rivals;
            int i = r.FrogId != 0 ? a.IndexOf(r.FrogId) : r.Index;
            Track.PointAt(along, out _, out _, out float dx, out float dz);
            SpotOf(r, along, out float x, out float z);
            x = TerrainGrid.Clamp(x, -w.HalfSizeX, w.HalfSizeX);
            z = TerrainGrid.Clamp(z, -w.HalfSizeZ, w.HalfSizeZ);
            // Round a corner a frog runs across to its new lane instead of jumping there.
            float mx = x - a.PosX[i], mz = z - a.PosZ[i], move = (float)Math.Sqrt(mx * mx + mz * mz), most = Math.Max(speed * 1.6f, 0.8f) * dt;
            if (dt > 0f && move > most) { x = a.PosX[i] + mx / move * most; z = a.PosZ[i] + mz / move * most; }
            a.PosX[i] = x;
            a.PosZ[i] = z;
            a.PosY[i] = Math.Max(MovementSystem.SurfaceHeight(w, x, z), Track.HeightAt(along));
            float v = Math.Max(speed, 1e-4f); // standing still, it keeps facing the same way
            a.VelX[i] = dx * v;
            a.VelZ[i] = dz * v;
        }

        /// <summary>The runners as they stand now, first to last.</summary>
        public List<DerbyRunner> Standings()
        {
            var order = new List<DerbyRunner>(Runners);
            order.Sort((p, q) =>
            {
                if (p.Finished > 0f || q.Finished > 0f)
                    return (p.Finished > 0f ? p.Finished : float.MaxValue).CompareTo(q.Finished > 0f ? q.Finished : float.MaxValue);
                return q.Along.CompareTo(p.Along);
            });
            return order;
        }

        private void Finish(World w)
        {
            var mine = Mine;
            var result = new DerbyResult { Title = Practice ? "Practice run" : NextTitle, Practice = Practice, Length = Track.Length };
            result.Order.AddRange(Standings());
            result.Place = result.Order.IndexOf(mine) + 1;
            Last = result;
            var frog = FrogFor(mine.FrogId);
            if (Practice)
            {
                CallOff(w);
                w.Announce(mine.Name + (mine.Finished > 0f ? " ran the course in " + mine.Finished.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " seconds." : " gave up on the course."));
                return;
            }
            DerbyRunner best = null;
            foreach (var r in result.Order) if (r != mine) { best = r; break; }
            float worst = 0.3f;
            for (int g = 0; g < 4; g++)
                if (mine.Split[g] - best.Split[g] > worst) { worst = mine.Split[g] - best.Split[g]; result.Weakest = g; }

            Races++;
            frog.Races++;
            int racer = w.Agents.IndexOf(mine.FrogId);
            bool homebred = w.Agents.MotherId[racer] != 0;
            string text = mine.Name + " came " + Place(result.Place) + " in the " + result.Title + ".";
            if (result.Place == 1)
            {
                frog.Wins++;
                text = mine.Name + " won the " + result.Title + "!";
                float money = MoneyFor(w);
                int xp = XpNow, research = ResearchNow, points = PointsNow;
                result.Reward = RewardText(w);
                if (Grudge) GrudgesWon++;
                else CupsWon++;
                Points += points;
                w.Economy.Earn(money);
                w.Economy.AddResearchPoints(research);
                w.Build.AddXp(w, xp);
                w.Goals.CountBonus(w);
                w.Moments.NoteShowPlayed(w, racer);
                text += " +" + result.Reward + ".";
            }
            w.Goals.NoteDerby(w, result.Place == 1, homebred);
            CallOff(w);
            w.Announce(text);
        }

        public static string Place(int place) => place == 1 ? "first" : place == 2 ? "second" : place == 3 ? "third" : "last";

        private float MoneyFor(World w) => (float)Math.Round(ExpeditionBoard.UnitNow(w) * (Grudge ? 3f : 2f + CupsWon));
        private int XpNow => Grudge ? 60 : 40 + 15 * CupsWon;
        private int ResearchNow => Grudge ? 1 : (CupsWon + 1) / 2;
        private int PointsNow => Grudge ? 1 : 2 + CupsWon / 2;

        /// <summary>What winning the next race pays, in words.</summary>
        public string RewardText(World w)
        {
            string rank = PointsNow + (PointsNow == 1 ? " rank point" : " rank points");
            if (!w.Economy.Enabled) return rank;
            return Economy.Format(MoneyFor(w)) + ", " + XpNow + " Mastery, "
                + (ResearchNow > 0 ? ResearchNow + (ResearchNow == 1 ? " research point, " : " research points, ") : "") + rank;
        }
    }

    /// <summary>The frog derby: moves a race on with everything else that moves, and trains once a second.</summary>
    public sealed class DerbySystem : ISimSystem
    {
        public string Name => "Derby";
        public int TicksPerSecond => MovementSystem.Rate;
        private float _sinceLearn;

        public void Tick(World world, float dt)
        {
            if (!GoalBoard.Available(world)) return;
            world.Derby.Step(world, dt);
            _sinceLearn += dt;
            if (_sinceLearn < 1f) return;
            world.Derby.Learn(world, _sinceLearn);
            _sinceLearn = 0f;
        }
    }
}
