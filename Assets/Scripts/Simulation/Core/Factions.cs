using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// What a faction cares about most. The one two steps round the list is the one it gets on with
    /// least. Never renumber: saves store it.
    /// </summary>
    public enum FactionValue : byte
    {
        Making = 0,
        Feasting = 1,
        Wandering = 2,
        Strength = 3,
    }

    /// <summary>
    /// How the player can bring two factions together. Each is what the <see cref="FactionValue"/> of
    /// the same number loves. Never renumber: saves store it.
    /// </summary>
    public enum TalkKind : byte
    {
        ArtSwap = 0,
        SharedFeast = 1,
        NightWalk = 2,
        Games = 3,
    }

    /// <summary>What happens when two factions meet. Never renumber: saves store it.</summary>
    public enum MeetingKind : byte
    {
        Trade = 0,
        Feast = 1,
        StandOff = 2,
        /// <summary>Set up by the player.</summary>
        Talks = 3,
    }

    public enum FactionRole : byte { None, Member, Elder, Leader }

    /// <summary>
    /// A family of sparked frogs. It is only a lineage (unnamed, with no ground) until the tank reaches
    /// stage 3 and it has <see cref="FactionState.FullSize"/> grown members; then it becomes a faction.
    /// </summary>
    public sealed class Faction
    {
        /// <summary>1 and up; never used twice in a tank.</summary>
        public int Id;
        /// <summary>The species of the frog that started it (hybrids and newcomers can join).</summary>
        public byte Species;
        /// <summary>True once it is a faction with a name, a colour, a leader and ground of its own.</summary>
        public bool Known;
        public string Name = "";
        /// <summary>Its colour round the colour wheel (0 to 1).</summary>
        public float Hue;
        public FactionValue Value;
        /// <summary>The middle of its ground.</summary>
        public float X, Z;
        /// <summary>How much ground it holds compared to others its size: stand-offs win and lose a little.</summary>
        public float Reach = 1f;
        /// <summary>The leader's frog id (0 for none).</summary>
        public int Leader;

        // Counted again every second, not saved.
        /// <summary>Grown members, and everyone including the young.</summary>
        public int Size, Everyone;
        /// <summary>The oldest grown members after the leader (at most two, in a faction of four or more).</summary>
        public readonly List<int> Elders = new List<int>();
        /// <summary>Average stress of the grown members, 0 to 1.</summary>
        public float Stress;
    }

    /// <summary>How two factions get on. <see cref="A"/> is always the lower id.</summary>
    public sealed class FactionBond
    {
        public int A, B;
        /// <summary>-100 (hate) to 100 (the best of friends).</summary>
        public float Standing;
        /// <summary>Feuding or allied right now. Each starts at one mark and only ends at another, so it doesn't flicker.</summary>
        public bool Feud, Allied;
        /// <summary>They have been allies before (the first time earns rank points).</summary>
        public bool WereAllies;
        /// <summary>Meetings so far.</summary>
        public int Met;
    }

    /// <summary>Two factions' delegates coming together at a spot.</summary>
    public sealed class FactionMeeting
    {
        public MeetingKind Kind;
        /// <summary>For talks: what the player set up, and what was paid for it.</summary>
        public TalkKind Talk;
        public float Paid;
        public int A, B;
        /// <summary>The frogs each side sends: the leader first.</summary>
        public readonly List<int> FromA = new List<int>(), FromB = new List<int>();
        /// <summary>The middle of the meeting place.</summary>
        public float X, Z;
        /// <summary>Seconds both sides have been there, and seconds left before everyone goes home.</summary>
        public float Done, Left;
    }

    /// <summary>One reason why two factions grow closer or further apart each time they meet.</summary>
    public struct BondReason
    {
        public string Text;
        public float Value;
    }

    /// <summary>
    /// Identity and factions (Alternative reality, stage 3). Sparked frogs belong to a family: a young
    /// frog joins its mother's (or else its father's), and a newcomer joins the biggest one of its own
    /// species. Stage 3 opens when two families have <see cref="FullSize"/> grown frogs each. A family
    /// that is alone in the tank splits in two when it has <see cref="SplitSize"/>.
    ///
    /// Each faction has a name, a colour, something it values, a leader, elders, and ground it likes to
    /// stay on. Now and then delegates of two factions meet, and every meeting brings them closer or
    /// drives them apart. <see cref="Reasons"/> says why, and nearly all of it is in the player's hands:
    /// how far apart their grounds are, fences between them, young with a parent on each side, calm
    /// frogs, a cool-headed leader. The player can also set up talks. Nobody is ever hurt: the loser of
    /// a stand-off gets a little stressed (never enough to climb out) and gives up a little ground.
    ///
    /// Families are kept from stage 2 on, so the Era meter can show how close stage 3 is. All
    /// randomness comes from the "factions" stream. Saved from version 70.
    /// </summary>
    public sealed class FactionState
    {
        public const int FullSize = 6, SplitSize = 2 * FullSize, MaxFactions = 8;
        public const int DelegatesEach = 3, MaxElders = 2, EldersFrom = 4;
        public const int MaxNameLength = 28;
        /// <summary>Seconds between two meetings the frogs arrange themselves.</summary>
        public const float GapMin = 120f, GapMax = 200f;
        /// <summary>Seconds both sides must be there, and seconds before they give up.</summary>
        public const float MeetSeconds = 20f, MeetGiveUp = 120f;
        /// <summary>Where a feud starts and ends, and where an alliance starts and ends.</summary>
        public const float FeudAt = -40f, FeudEnds = -15f, AllyAt = 60f, AllyEnds = 40f;
        /// <summary>From here two factions share a meal when they meet, instead of trading.</summary>
        public const float FriendsAt = 20f;
        public const float TalkRest = 240f, FeastCost = 30f;
        public const float TalkBase = 14f, TalkLoved = 8f, TalkDisliked = 7f;
        /// <summary>A stand-off never pushes a frog's stress past this.</summary>
        public const float StressCap = 0.55f;
        /// <summary>The least and the most a faction's <see cref="Faction.Reach"/> can be.</summary>
        public const float ReachLeast = 0.7f, ReachMost = 1.3f;
        public const int SettlePoints = 2, AllyPoints = 3;
        /// <summary>Every this many words two factions share, they get on a point better each time they meet.</summary>
        public const int WordsForBond = 3;
        /// <summary>How often a frog out for a wander stays on its faction's ground.</summary>
        public const float StaysHome = 0.7f;

        public static readonly string[] ValueNames = { "making things", "feasting", "wandering", "strength" };
        public static readonly string[] TalkNames = { "Art swap", "Shared feast", "Night walk", "Friendly games" };
        /// <summary>The colours factions pick from.</summary>
        private static readonly float[] Hues = { 0f, 0.55f, 0.14f, 0.78f, 0.4f, 0.9f, 0.66f, 0.07f };

        public readonly List<Faction> All = new List<Faction>();
        /// <summary>Which family each sparked frog in the tank belongs to, by frog id.</summary>
        public readonly SortedDictionary<int, int> FamilyOf = new SortedDictionary<int, int>();
        public readonly List<FactionBond> Bonds = new List<FactionBond>();
        public FactionMeeting Meeting;
        public int NextId = 1;
        /// <summary>Seconds until the next meeting, and until the player can set up talks again.</summary>
        public float NextMeeting = 60f, TalkTimer;
        /// <summary>Meetings that took place, feuds the player settled with talks, and rank points earned.</summary>
        public int Meetings, Settled, Points;
        /// <summary>How the last meeting went, in words (not saved).</summary>
        public string LastMeeting { get; private set; } = "";

        public static bool Active(World w) => w.Awakening.Doing(3);
        /// <summary>True when there is nothing to save.</summary>
        public bool Blank => All.Count == 0 && NextId == 1;

        // ------------------------------------------------------------------ looking things up

        public Faction Find(int id)
        {
            foreach (var f in All) if (f.Id == id) return f;
            return null;
        }

        /// <summary>The faction a frog belongs to, or null (also while its family is only a lineage).</summary>
        public Faction Of(int frogId)
        {
            if (!FamilyOf.TryGetValue(frogId, out int id)) return null;
            var f = Find(id);
            return f != null && f.Known ? f : null;
        }

        public FactionRole RoleOf(int frogId)
        {
            var f = Of(frogId);
            return f == null ? FactionRole.None : f.Leader == frogId ? FactionRole.Leader : f.Elders.Contains(frogId) ? FactionRole.Elder : FactionRole.Member;
        }

        /// <summary>The factions with a name, in the order they were founded.</summary>
        public List<Faction> Known => All.FindAll(f => f.Known);

        /// <summary>How two factions get on (made the first time it is asked for).</summary>
        public FactionBond Bond(int a, int b)
        {
            if (a > b) { int t = a; a = b; b = t; }
            foreach (var x in Bonds) if (x.A == a && x.B == b) return x;
            var made = new FactionBond { A = a, B = b };
            Bonds.Add(made);
            return made;
        }

        public static string StandingName(FactionBond b) =>
            b.Feud ? "Feuding" : b.Allied ? "Allies" : b.Standing >= FriendsAt ? "Friendly" : b.Standing <= -FriendsAt ? "Tense" : "Polite";

        /// <summary>How far a faction's ground reaches from its middle, in metres.</summary>
        public static float Radius(World w, Faction f)
        {
            float r = (1.2f + 0.12f * f.Size) * f.Reach;
            return Math.Min(r, 0.45f * Math.Min(w.HalfSizeX, w.HalfSizeZ));
        }

        private static bool Opposed(FactionValue a, FactionValue b) => ((int)a + 2) % 4 == (int)b;

        /// <summary>
        /// How close stage 3 is, 0 to 1: the second biggest family against <see cref="FullSize"/>, or a
        /// family on its own against <see cref="SplitSize"/>.
        /// </summary>
        public float Progress()
        {
            int first = 0, second = 0;
            foreach (var f in All)
                if (f.Size > first) { second = first; first = f.Size; }
                else if (f.Size > second) second = f.Size;
            return Math.Min(1f, Math.Max(second / (float)FullSize, second >= FullSize ? 1f : first / (float)SplitSize));
        }

        // ------------------------------------------------------------------ once a second

        public void Step(World w, float dt)
        {
            if (!CultureState.Active(w)) return;
            Sort(w);
            Recount(w);
            Split(w);
            if (!Active(w)) return;
            foreach (var f in All)
            {
                if (!f.Known) { if (f.Size >= FullSize) Found(w, f); }
                else Elect(w, f);
            }
            if (TalkTimer > 0f) TalkTimer -= dt;
            if (Meeting != null) { StepMeeting(w, dt); return; }
            if (w.Culture.ShowOn) return; // everyone is watching the show
            NextMeeting -= dt;
            if (NextMeeting > 0f) return;
            var rng = w.Random.Get("factions");
            NextMeeting = StartOwn(w, rng) ? rng.Range(GapMin, GapMax) * (w.Build.Awakened(w, BuildSchool.Chaos) ? 0.5f : 1f) : 15f;
        }

        /// <summary>Gives every sparked frog a family, and forgets frogs and families that are gone.</summary>
        private void Sort(World w)
        {
            var a = w.Agents;
            List<int> gone = null;
            foreach (var kv in FamilyOf)
            {
                int i = a.IndexOf(kv.Key);
                if (i < 0 || !AwakeningState.HasSpark(a, i)) (gone ?? (gone = new List<int>())).Add(kv.Key);
            }
            if (gone != null) foreach (int id in gone) FamilyOf.Remove(id);

            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || FamilyOf.ContainsKey(a.Id[i]) || !AwakeningState.HasSpark(a, i)) continue;
                if (!FamilyOf.TryGetValue(a.MotherId[i], out int family) && !FamilyOf.TryGetValue(a.FatherId[i], out family)) family = JoinFor(a.Species[i]);
                FamilyOf[a.Id[i]] = family;
            }

            for (int k = All.Count - 1; k >= 0; k--)
            {
                var f = All[k];
                bool any = false;
                foreach (var kv in FamilyOf) if (kv.Value == f.Id) { any = true; break; }
                if (any) continue;
                All.RemoveAt(k);
                Bonds.RemoveAll(b => b.A == f.Id || b.B == f.Id);
                if (Meeting != null && (Meeting.A == f.Id || Meeting.B == f.Id)) CallOff(w);
                if (f.Known) w.Announce("The last frog of " + f.Name + " is gone.");
            }
        }

        /// <summary>The family a frog without family here joins: the biggest of its species, else a new one.</summary>
        private int JoinFor(byte species)
        {
            Faction best = null, any = null;
            foreach (var f in All)
            {
                if (any == null || f.Size > any.Size) any = f;
                if (f.Species == species && (best == null || f.Size > best.Size)) best = f;
            }
            if (best != null) return best.Id;
            if (All.Count >= MaxFactions) return any.Id;
            var made = new Faction { Id = NextId++, Species = species };
            All.Add(made);
            return made.Id;
        }

        /// <summary>Counts every family again: sizes, elders and stress. Also run after loading.</summary>
        public void Recount(World w)
        {
            var a = w.Agents;
            foreach (var f in All) { f.Size = 0; f.Everyone = 0; f.Stress = 0f; f.Elders.Clear(); }
            foreach (var kv in FamilyOf)
            {
                var f = Find(kv.Value);
                int i = a.IndexOf(kv.Key);
                if (f == null || i < 0) continue;
                f.Everyone++;
                if (!Grown(a, i)) continue;
                f.Size++;
                f.Stress += a.Stress[i];
                if (kv.Key == f.Leader) continue;
                // The oldest two, oldest first.
                int at = 0;
                while (at < f.Elders.Count && a.Age[a.IndexOf(f.Elders[at])] >= a.Age[i]) at++;
                if (at >= MaxElders) continue;
                f.Elders.Insert(at, kv.Key);
                if (f.Elders.Count > MaxElders) f.Elders.RemoveAt(MaxElders);
            }
            foreach (var f in All)
            {
                if (f.Size > 0) f.Stress /= f.Size;
                if (f.Size < EldersFrom) f.Elders.Clear();
            }
        }

        private static bool Grown(AgentStore a, int i) => a.Kind[i] == AgentKind.Frog && a.Stage[i] >= LifeStage.Juvenile;

        /// <summary>The grown members of a family, by id.</summary>
        private List<int> GrownOf(World w, int family)
        {
            var list = new List<int>();
            foreach (var kv in FamilyOf)
            {
                int i = kv.Value == family ? w.Agents.IndexOf(kv.Key) : -1;
                if (i >= 0 && Grown(w.Agents, i)) list.Add(kv.Key);
            }
            return list;
        }

        /// <summary>Who the others look up to: bold, big and well known, with a double Spark counting extra.</summary>
        private static float Prestige(World w, int frogId)
        {
            var a = w.Agents;
            int i = a.IndexOf(frogId);
            if (i < 0) return -1f;
            var g = a.Genes[i];
            var record = w.Moments.Find(frogId);
            return g.Boldness + g.Size + 0.2f * Mutations.Copies(g.Alleles, Mutation.Spark) + (record != null && record.IsStar ? 0.5f : 0f);
        }

        private static int Foremost(World w, List<int> frogs, int but = 0)
        {
            int best = 0;
            float most = -1f;
            foreach (int id in frogs)
            {
                float p = id == but ? -1f : Prestige(w, id);
                if (p > most) { most = p; best = id; }
            }
            return best;
        }

        // ------------------------------------------------------------------ splitting, founding, leading

        /// <summary>
        /// A family with no other big one to deal with falls out with itself at <see cref="SplitSize"/>:
        /// half follow a second frog. A Chaos build makes every family that size split.
        /// </summary>
        private void Split(World w)
        {
            if (All.Count >= MaxFactions) return;
            Faction big = null;
            int full = 0;
            foreach (var f in All)
            {
                if (f.Size >= FullSize) full++;
                if (big == null || f.Size > big.Size) big = f;
            }
            if (big == null || big.Size < SplitSize || (full > 1 && !w.Build.Awakened(w, BuildSchool.Chaos))) return;

            var a = w.Agents;
            var members = GrownOf(w, big.Id);
            int leader = big.Leader != 0 && members.Contains(big.Leader) ? big.Leader : Foremost(w, members);
            int rebel = Foremost(w, members, leader);
            var pull = new Dictionary<int, float>();
            foreach (int id in members)
                pull[id] = id == rebel ? 100f : id == leader ? -100f : Closeness(a, id, rebel) - Closeness(a, id, leader);
            members.Sort((p, q) => pull[p] != pull[q] ? pull[q].CompareTo(pull[p]) : p.CompareTo(q));

            var made = new Faction { Id = NextId++, Species = a.Species[a.IndexOf(rebel)] };
            All.Add(made);
            for (int k = 0; k < members.Count / 2; k++) FamilyOf[members[k]] = made.Id;
            // The young go with their mother, or else their father.
            var young = new List<int>();
            foreach (var kv in FamilyOf) if (kv.Value == big.Id && !Grown(a, a.IndexOf(kv.Key))) young.Add(kv.Key);
            foreach (int id in young)
            {
                int i = a.IndexOf(id);
                if (FamilyOf.TryGetValue(a.MotherId[i], out int home) || FamilyOf.TryGetValue(a.FatherId[i], out home)) FamilyOf[id] = home;
            }
            Recount(w);
            w.Announce(SpeciesCatalog.FrogName(rebel) + " and " + SpeciesCatalog.FrogName(leader) + " have fallen out. Half the family went with each.");
        }

        /// <summary>How close two frogs are: family first, then looking alike.</summary>
        private static float Closeness(AgentStore a, int frog, int other)
        {
            int i = a.IndexOf(frog), j = a.IndexOf(other);
            float c = -0.5f * Math.Abs(a.Genes[i].Hue - a.Genes[j].Hue);
            if (a.MotherId[i] == other || a.FatherId[i] == other || a.MotherId[j] == frog || a.FatherId[j] == frog) c += 2f;
            if (a.MotherId[i] != 0 && a.MotherId[i] == a.MotherId[j]) c += 1f;
            if (a.FatherId[i] != 0 && a.FatherId[i] == a.FatherId[j]) c += 1f;
            return c;
        }

        /// <summary>A family becomes a faction: it gets a name, a colour, a value, a leader and ground.</summary>
        private void Found(World w, Faction f)
        {
            var rng = w.Random.Get("factions");
            f.Known = true;
            f.Leader = Foremost(w, GrownOf(w, f.Id));
            f.Value = (FactionValue)rng.Range(0, 4);
            f.Hue = FreeHue(rng.Range(0, Hues.Length));
            f.Name = NewName(rng, SpeciesCatalog.FrogName(f.Leader));
            FindGround(w, f, rng);
            Recount(w);
            string text = f.Name + " is a faction now, led by " + SpeciesCatalog.FrogName(f.Leader);
            w.NewsAt(text + ".", f.X, f.Z);
            w.Moments.Ping(w, HighlightKind.NewFaction, text, f.X, f.Z, f.Leader);
        }

        /// <summary>The next colour from <paramref name="from"/> on that no other faction has.</summary>
        private float FreeHue(int from)
        {
            for (int k = 0; k < Hues.Length; k++)
            {
                float hue = Hues[(from + k) % Hues.Length];
                if (!All.Exists(f => f.Known && Math.Abs(f.Hue - hue) < 0.01f)) return hue;
            }
            return Hues[from % Hues.Length];
        }

        /// <summary>The player gives a faction the next free colour.</summary>
        public void NextColour(Faction f)
        {
            int at = 0;
            for (int k = 0; k < Hues.Length; k++) if (Math.Abs(Hues[k] - f.Hue) < 0.01f) at = k;
            float old = f.Hue;
            f.Hue = FreeHue(at + 1);
            if (All.Exists(o => o != f && o.Known && Math.Abs(o.Hue - f.Hue) < 0.01f)) f.Hue = old;
        }

        private static readonly string[] NameWords =
        {
            "Mossy", "Amber", "Quiet", "Moonlit", "Speckled", "Drizzle", "Velvet", "Hidden",
            "Muddy", "Golden", "Restless", "Silver", "Thunder", "Sleepy", "Crooked", "Emerald",
        };
        private static readonly string[] NameGroups =
        {
            "Circle", "Croakers", "Order", "Court", "Hollow", "Choir", "League", "Lanterns",
            "Puddlers", "Guild", "Wanderers", "Council", "Reeds", "Hoppers", "Company", "Garden",
        };
        private static readonly string[] NamePlaces = { "the Deep Pool", "the Long Reeds", "the Warm Stone", "the Far Glass", "the First Rain", "the Old Log", "the Tall Fern", "the Low Fog" };

        private string NewName(SeededRandom rng, string leader)
        {
            string name = "";
            for (int tries = 0; tries < 20; tries++)
            {
                switch (rng.Range(0, 4))
                {
                    case 0: name = leader + "'s " + NameGroups[rng.Range(0, NameGroups.Length)]; break;
                    case 1: name = NameGroups[rng.Range(0, NameGroups.Length)] + " of " + NamePlaces[rng.Range(0, NamePlaces.Length)]; break;
                    default: name = "The " + NameWords[rng.Range(0, NameWords.Length)] + " " + NameGroups[rng.Range(0, NameGroups.Length)]; break;
                }
                if (name.Length <= MaxNameLength && !All.Exists(f => f.Name == name)) return name;
            }
            return name.Length <= MaxNameLength ? name : name.Substring(0, MaxNameLength);
        }

        /// <summary>The player renames a faction. False if there is nothing left of the name once it is tidied.</summary>
        public static bool Rename(Faction f, string name)
        {
            name = (name ?? "").Replace("\n", " ").Trim();
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength).Trim();
            if (name.Length == 0) return false;
            f.Name = name;
            return true;
        }

        /// <summary>Picks dry ground close to where the members are and away from the other factions.</summary>
        private void FindGround(World w, Faction f, SeededRandom rng)
        {
            var a = w.Agents;
            float mx = 0f, mz = 0f;
            var members = GrownOf(w, f.Id);
            foreach (int id in members) { int i = a.IndexOf(id); mx += a.PosX[i] / members.Count; mz += a.PosZ[i] / members.Count; }
            f.X = mx; f.Z = mz;
            float best = float.NegativeInfinity;
            for (int tries = 0; tries < 48; tries++)
            {
                float x = rng.Range(-0.85f, 0.85f) * w.HalfSizeX, z = rng.Range(-0.8f, 0.8f) * w.HalfSizeZ;
                if (w.Terrain.IsWater(x, z) || !w.Terrain.Inside(x, z, 0.1f * w.HalfSizeZ)) continue;
                float score = -0.3f * Distance(x, z, mx, mz);
                foreach (var o in All)
                    if (o != f && o.Known) score -= 2f * Math.Max(0f, Radius(w, f) + Radius(w, o) + 0.5f - Distance(x, z, o.X, o.Z));
                if (score > best) { best = score; f.X = x; f.Z = z; }
            }
        }

        private static float Distance(float x0, float z0, float x1, float z1) =>
            (float)Math.Sqrt((x0 - x1) * (x0 - x1) + (z0 - z1) * (z0 - z1));

        /// <summary>The player gives a faction other ground.</summary>
        public bool MoveGround(World w, Faction f, float x, float z, out string why)
        {
            why = "";
            x = TerrainGrid.Clamp(x, -0.9f * w.HalfSizeX, 0.9f * w.HalfSizeX);
            z = TerrainGrid.Clamp(z, -0.9f * w.HalfSizeZ, 0.9f * w.HalfSizeZ);
            if (w.Round) w.Terrain.KeepInside(ref x, ref z, 0.1f * w.HalfSizeX);
            if (w.Terrain.IsWater(x, z)) { why = "They want dry ground. Look at another spot."; return false; }
            f.X = x; f.Z = z;
            return true;
        }

        /// <summary>A faction whose leader is gone picks a new one.</summary>
        private void Elect(World w, Faction f)
        {
            if (f.Leader != 0 && FamilyOf.TryGetValue(f.Leader, out int family) && family == f.Id) return;
            bool had = f.Leader != 0;
            f.Leader = Foremost(w, GrownOf(w, f.Id));
            if (f.Leader == 0 || !had) return;
            f.Elders.Remove(f.Leader);
            string text = SpeciesCatalog.FrogName(f.Leader) + " leads " + f.Name + " now";
            int i = w.Agents.IndexOf(f.Leader);
            w.NewsAt(text + ".", w.Agents.PosX[i], w.Agents.PosZ[i]);
            w.Moments.Ping(w, HighlightKind.NewLeader, text, w.Agents.PosX[i], w.Agents.PosZ[i], f.Leader);
        }

        // ------------------------------------------------------------------ getting on

        /// <summary>Why these two grow closer (plus) or further apart (minus) each time they meet, besides luck.</summary>
        public List<BondReason> Reasons(World w, Faction a, Faction b)
        {
            var list = new List<BondReason>();
            void Add(string text, float value) => list.Add(new BondReason { Text = text, Value = value });
            var bond = Bond(a.Id, b.Id);

            float reach = Radius(w, a) + Radius(w, b), over = reach - Distance(a.X, a.Z, b.X, b.Z);
            if (over <= 0f) Add("Room between their grounds", 3f);
            else
            {
                float push = -(2f + 8f * over / reach);
                if (bond.Allied) Add("Their grounds overlap, but allies share", 0.25f * push);
                else if (w.Parts.FenceBetween(a.X, a.Z, b.X, b.Z)) Add("Their grounds overlap, but there is a fence between them", 0.25f * push);
                else Add("Their grounds overlap", push);
            }
            if (a.Value == b.Value) Add("Both love " + ValueNames[(int)a.Value], 4f);
            else if (Opposed(a.Value, b.Value)) Add("One loves " + ValueNames[(int)a.Value] + ", the other " + ValueNames[(int)b.Value], -4f);
            int kin = Kin(w, a.Id, b.Id);
            if (kin > 0) Add(kin + (kin == 1 ? " frog has" : " frogs have") + " a parent on each side", Math.Min(4, kin));
            if (a.Elders.Count > 0 && b.Elders.Count > 0) Add("Elders on both sides keep the peace", 2f);
            foreach (var f in new[] { a, b })
            {
                int i = w.Agents.IndexOf(f.Leader);
                if (i >= 0 && w.Agents.Genes[i].Boldness > 0.65f) Add(SpeciesCatalog.FrogName(f.Leader) + " is a hot-headed leader", -2f);
                if (f.Stress > 0.45f) Add(f.Name + ": stressed frogs, short tempers", -3f);
            }
            int words = w.Language.Shared(a.Id, b.Id);
            if (words >= WordsForBond) Add("They share " + words + " words", Math.Min(4, words / WordsForBond));
            if (Math.Abs(bond.Standing) >= 10f) Add(bond.Standing > 0f ? "Good times fade" : "Old grudges fade", -0.05f * bond.Standing);
            return list;
        }

        /// <summary>Frogs with one parent in each of two families (both parents still in the tank).</summary>
        private int Kin(World w, int a, int b)
        {
            var s = w.Agents;
            int n = 0;
            foreach (var kv in FamilyOf)
            {
                int i = s.IndexOf(kv.Key);
                if (i < 0 || !FamilyOf.TryGetValue(s.MotherId[i], out int m) || !FamilyOf.TryGetValue(s.FatherId[i], out int f)) continue;
                if ((m == a && f == b) || (m == b && f == a)) n++;
            }
            return n;
        }

        /// <summary>What talks of a kind are worth to two factions, besides luck.</summary>
        public static float TalkGain(Faction a, Faction b, TalkKind talk)
        {
            float gain = TalkBase;
            foreach (var f in new[] { a, b })
            {
                if ((int)f.Value == (int)talk) gain += TalkLoved;
                else if (Opposed(f.Value, (FactionValue)talk)) gain -= TalkDisliked;
            }
            return gain;
        }

        /// <summary>Why the player can't set up these talks now, or "" if they can.</summary>
        public string TalkProblem(World w, TalkKind talk)
        {
            if (!Active(w)) return "There are no factions yet.";
            if (Meeting != null) return "A meeting is already on.";
            if (w.Culture.ShowOn) return "Everyone is at the fashion show.";
            if (TalkTimer > 0f) return "They need time to think about the last talks.";
            if (talk == TalkKind.ArtSwap && w.Culture.Works.Count < 2) return "An art swap needs two frog-made pieces in the tank.";
            return "";
        }

        /// <summary>Brings two factions together. In money mode a feast is paid for now (and paid back if nobody comes).</summary>
        public bool StartTalks(World w, Faction a, Faction b, TalkKind talk, out string why)
        {
            why = a == b ? "Pick two factions." : TalkProblem(w, talk);
            if (why.Length > 0) return false;
            var m = Gather(w, a, b);
            if (m == null) { why = "They can't meet right now: one side has nobody with time to spare."; return false; }
            m.Kind = MeetingKind.Talks;
            m.Talk = talk;
            if (talk == TalkKind.SharedFeast && w.Economy.Enabled)
            {
                if (!w.Economy.Spend(FeastCost, "a feast for two factions", out why)) return false;
                m.Paid = FeastCost;
            }
            TalkTimer = TalkRest;
            Begin(w, m, a, b);
            return true;
        }

        // ------------------------------------------------------------------ meetings

        private bool StartOwn(World w, SeededRandom rng)
        {
            var known = Known;
            known.RemoveAll(f => f.Size == 0);
            if (known.Count < 2) return false;
            int k = rng.Range(0, known.Count), n = (k + rng.Range(1, known.Count)) % known.Count;
            Faction a = known[k], b = known[n];
            var m = Gather(w, a, b);
            if (m == null) return false;
            var bond = Bond(a.Id, b.Id);
            m.Kind = bond.Feud ? MeetingKind.StandOff : bond.Standing >= FriendsAt ? MeetingKind.Feast : MeetingKind.Trade;
            Begin(w, m, a, b);
            return true;
        }

        /// <summary>Finds a spot between two factions and frogs to send. Null when that isn't possible now.</summary>
        private FactionMeeting Gather(World w, Faction a, Faction b)
        {
            var m = new FactionMeeting { A = a.Id, B = b.Id, Left = MeetGiveUp };
            if (!FindPlace(w, 0.5f * (a.X + b.X), 0.5f * (a.Z + b.Z), m)) return null;
            Delegates(w, a, m, m.FromA);
            Delegates(w, b, m, m.FromB);
            return m.FromA.Count > 0 && m.FromB.Count > 0 ? m : null;
        }

        /// <summary>The leader, then the elders, then whoever is closest, of those with time to spare.</summary>
        private void Delegates(World w, Faction f, FactionMeeting m, List<int> into)
        {
            var s = w.Agents;
            var rest = GrownOf(w, f.Id);
            rest.RemoveAll(id => !Free(w, s.IndexOf(id)));
            var far = new Dictionary<int, float>();
            foreach (int id in rest)
            {
                int i = s.IndexOf(id);
                float d = Distance(s.PosX[i], s.PosZ[i], m.X, m.Z);
                far[id] = id == f.Leader ? -2f : f.Elders.Contains(id) ? -1f : d;
            }
            rest.Sort((p, q) => far[p] != far[q] ? far[p].CompareTo(far[q]) : p.CompareTo(q));
            for (int k = 0; k < rest.Count && k < DelegatesEach; k++) into.Add(rest[k]);
        }

        private static bool Free(World w, int i)
        {
            var a = w.Agents;
            return a.RidePart[i] == 0 && a.Hunger[i] < 0.6f && a.Thirst[i] < 0.6f && a.Stress[i] < 0.6f && a.Id[i] != w.Derby.RacingId
                && !w.CalledTo(a.Id[i], out _, out _, out _, out _);
        }

        /// <summary>Where delegate <paramref name="k"/> of a side stands: two rows facing each other.</summary>
        private static void Stand(FactionMeeting m, bool sideA, int k, out float x, out float z)
        {
            x = m.X + (k == 0 ? 0f : k == 1 ? -0.4f : 0.4f);
            z = m.Z + (sideA ? -0.3f : 0.3f);
        }

        private static bool FindPlace(World w, float x, float z, FactionMeeting m)
        {
            for (int ring = 0; ring <= 12; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 12); k++)
                {
                    float ang = k * (float)Math.PI / 6f;
                    m.X = x + (float)Math.Cos(ang) * ring * 0.5f;
                    m.Z = z + (float)Math.Sin(ang) * ring * 0.5f;
                    bool ok = true;
                    for (int s = 0; s < 2 * DelegatesEach && ok; s++)
                    {
                        Stand(m, s < DelegatesEach, s % DelegatesEach, out float px, out float pz);
                        ok = w.Terrain.Inside(px, pz, 0.2f) && !w.Terrain.IsWater(px, pz);
                    }
                    if (ok) return true;
                }
            return false;
        }

        private void Begin(World w, FactionMeeting m, Faction a, Faction b)
        {
            Meeting = m;
            string text = m.Kind == MeetingKind.StandOff ? "A stand-off: " + a.Name + " and " + b.Name
                : m.Kind == MeetingKind.Talks ? TalkNames[(int)m.Talk] + ": " + a.Name + " and " + b.Name
                : a.Name + " and " + b.Name + " are meeting";
            w.Moments.Ping(w, HighlightKind.FactionMeeting, text, m.X, m.Z);
        }

        private void StepMeeting(World w, float dt)
        {
            var m = Meeting;
            m.Left -= dt;
            if (Here(w, m.FromA, true) > 0 && Here(w, m.FromB, false) > 0) m.Done += dt;
            if (m.Done >= MeetSeconds) { Meeting = null; Finish(w, m); }
            else if (m.Left <= 0f)
            {
                CallOff(w);
                LastMeeting = "One side never turned up, so nothing came of it.";
            }
        }

        /// <summary>How many of a side's delegates are in their places.</summary>
        private int Here(World w, List<int> side, bool sideA)
        {
            var a = w.Agents;
            int n = 0;
            for (int k = 0; k < side.Count; k++)
            {
                int i = a.IndexOf(side[k]);
                if (i < 0) continue;
                Stand(Meeting, sideA, k, out float x, out float z);
                if (Distance(a.PosX[i], a.PosZ[i], x, z) < 0.3f) n++;
            }
            return n;
        }

        /// <summary>Ends a meeting that came to nothing. What the player paid comes back, and they can try again.</summary>
        private void CallOff(World w)
        {
            if (Meeting.Kind == MeetingKind.Talks)
            {
                TalkTimer = 0f;
                if (Meeting.Paid > 0f) w.Economy.RefundHalf(2f * Meeting.Paid); // all of it
            }
            Meeting = null;
        }

        private void Finish(World w, FactionMeeting m)
        {
            Faction a = Find(m.A), b = Find(m.B);
            if (a == null || b == null) return;
            var rng = w.Random.Get("factions");
            var bond = Bond(a.Id, b.Id);
            Meetings++;
            bond.Met++;
            float change;
            string what;
            if (m.Kind == MeetingKind.Talks)
            {
                change = TalkGain(a, b, m.Talk) + rng.Range(-3f, 3f);
                what = TalkNames[(int)m.Talk];
            }
            else
            {
                change = rng.Range(-4f, 4f);
                foreach (var r in Reasons(w, a, b)) change += r.Value;
                if (w.Build.Awakened(w, BuildSchool.Chaos)) change *= 1.5f;
                what = m.Kind == MeetingKind.StandOff ? "Stand-off" : m.Kind == MeetingKind.Feast ? "Shared meal" : "Trade";
            }

            string extra = "";
            if (m.Kind == MeetingKind.StandOff) extra = StandOff(w, m, a, b, rng);
            else if (m.Kind == MeetingKind.Feast || (m.Kind == MeetingKind.Talks && m.Talk == TalkKind.SharedFeast)) Comfort(w, m, 0.3f, 0.15f);
            else
            {
                Comfort(w, m, 0f, 0.1f);
                if (m.Kind == MeetingKind.Trade || m.Talk == TalkKind.ArtSwap)
                {
                    w.Culture.Swap(a.Species, b.Species);
                    if (Gift(w, m.FromA, b) || Gift(w, m.FromB, a)) extra = " Someone went home with a present.";
                }
            }
            if (m.Kind != MeetingKind.StandOff && bond.Standing >= FriendsAt) w.Language.Borrow(w, a.Id, b.Id);
            int shown = (int)Math.Round(change);
            LastMeeting = what + ", " + a.Name + " and " + b.Name + ": " + (shown > 0 ? "+" : "") + shown + "." + extra;
            Shift(w, bond, a, b, change, m);
            if (m.Kind == MeetingKind.Talks) w.Goals.Note(w, TankGoalKind.HoldTalks);
        }

        /// <summary>The two factions that get on worst, or null when there are fewer than two.</summary>
        public FactionBond WorstPair()
        {
            var known = Known;
            FactionBond worst = null;
            for (int i = 0; i < known.Count; i++)
                for (int k = i + 1; k < known.Count; k++)
                {
                    var bond = Bond(known[i].Id, known[k].Id);
                    if (worst == null || bond.Standing < worst.Standing) worst = bond;
                }
            return worst;
        }

        /// <summary>One faction gets a bit of another's ground.</summary>
        public static void ShiftGround(Faction to, Faction from, float share)
        {
            to.Reach = Math.Min(ReachMost, to.Reach + share);
            from.Reach = Math.Max(ReachLeast, from.Reach - share);
        }

        /// <summary>Calms everyone in a faction (or upsets them, never past <see cref="StressCap"/>).</summary>
        public void Calm(World w, Faction f, float amount)
        {
            var a = w.Agents;
            foreach (var kv in FamilyOf)
            {
                int i = kv.Value == f.Id ? a.IndexOf(kv.Key) : -1;
                if (i < 0) continue;
                float most = Math.Max(a.Stress[i], StressCap);
                a.Stress[i] = Math.Max(0f, Math.Min(most, a.Stress[i] - amount));
            }
        }

        /// <summary>Moves how two factions get on, and announces a feud or an alliance that starts or ends.</summary>
        private void Shift(World w, FactionBond bond, Faction a, Faction b, float change, FactionMeeting m)
        {
            bond.Standing = TerrainGrid.Clamp(bond.Standing + change, -100f, 100f);
            string pair = a.Name + " and " + b.Name;
            string news = "";
            if (!bond.Feud && bond.Standing <= FeudAt) { bond.Feud = true; news = pair + " are feuding. Factions in Goals says why."; }
            else if (bond.Feud && bond.Standing >= FeudEnds)
            {
                bond.Feud = false;
                news = pair + " have made up.";
                if (m.Kind == MeetingKind.Talks)
                {
                    Settled++;
                    Points += SettlePoints;
                    w.Requests.Note(w, RequestKind.SettleFeud);
                    news = "You settled the feud between " + pair + ".";
                    if (w.Economy.Enabled)
                    {
                        float money = RequestBoard.DailyReward(w);
                        w.Economy.Earn(money);
                        w.Economy.Reputation = Math.Min(100f, w.Economy.Reputation + 2f);
                        news += " +" + Economy.Format(money) + ".";
                    }
                }
            }
            if (!bond.Allied && bond.Standing >= AllyAt)
            {
                bond.Allied = true;
                news = pair + " are allies now.";
                if (!bond.WereAllies) { bond.WereAllies = true; Points += AllyPoints; }
            }
            else if (bond.Allied && bond.Standing < AllyEnds) { bond.Allied = false; news = pair + " are no longer allies."; }
            if (news.Length == 0) return;
            w.Goals.CountBonus(w);
            w.NewsAt(news, m.X, m.Z);
            w.Moments.Ping(w, HighlightKind.FactionNews, news.TrimEnd('.'), m.X, m.Z);
        }

        /// <summary>The player talks one faction round about another (see <see cref="LanguageState.Say"/>). Settling a feud this way counts like talks.</summary>
        public void Nudge(World w, Faction f, Faction other, float change) =>
            Shift(w, Bond(f.Id, other.Id), f, other, change, new FactionMeeting { Kind = MeetingKind.Talks, X = f.X, Z = f.Z });

        /// <summary>Two rows of frogs puffing themselves up. The losers get a bit stressed and give up a little ground.</summary>
        private string StandOff(World w, FactionMeeting m, Faction a, Faction b, SeededRandom rng)
        {
            float sa = Nerve(w, m.FromA) * rng.Range(0.7f, 1.3f), sb = Nerve(w, m.FromB) * rng.Range(0.7f, 1.3f);
            var winner = sa >= sb ? a : b;
            var loser = sa >= sb ? b : a;
            ShiftGround(winner, loser, 0.06f);
            foreach (int id in loser == a ? m.FromA : m.FromB)
            {
                int i = w.Agents.IndexOf(id);
                if (i >= 0 && w.Agents.Stress[i] < StressCap) w.Agents.Stress[i] = Math.Min(StressCap, w.Agents.Stress[i] + 0.12f);
            }
            return " " + winner.Name + " took a little ground.";
        }

        private static float Nerve(World w, List<int> side)
        {
            float sum = 0f;
            foreach (int id in side)
            {
                int i = w.Agents.IndexOf(id);
                if (i >= 0) sum += w.Agents.Genes[i].Size * (0.6f + w.Agents.Genes[i].Boldness);
            }
            return sum;
        }

        /// <summary>Good company: the delegates relax, are no longer lonely, and eat if there is food.</summary>
        private static void Comfort(World w, FactionMeeting m, float food, float calm)
        {
            var a = w.Agents;
            foreach (var side in new[] { m.FromA, m.FromB })
                foreach (int id in side)
                {
                    int i = a.IndexOf(id);
                    if (i < 0) continue;
                    a.Hunger[i] = Math.Max(0f, a.Hunger[i] - food);
                    a.Stress[i] = Math.Max(0f, a.Stress[i] - calm);
                    a.Social[i] = 0f;
                }
        }

        /// <summary>A delegate with nothing to wear gets something in the other faction's colour.</summary>
        private static bool Gift(World w, List<int> side, Faction from)
        {
            foreach (int id in side) if (w.Agents.IndexOf(id) >= 0 && w.Culture.Give(id, from.Species, from.Hue)) return true;
            return false;
        }

        /// <summary>Where a delegate should stand and what it should look at. False for everyone else.</summary>
        public bool PlaceFor(int frogId, out float x, out float z, out float lookX, out float lookZ)
        {
            x = z = lookX = lookZ = 0f;
            var m = Meeting;
            if (m == null) return false;
            int k = m.FromA.IndexOf(frogId);
            bool sideA = k >= 0;
            if (!sideA) k = m.FromB.IndexOf(frogId);
            if (k < 0) return false;
            Stand(m, sideA, k, out x, out z);
            Stand(m, !sideA, k, out lookX, out lookZ);
            return true;
        }
    }

    /// <summary>Runs families and factions once a second (only does anything from stage 2 of an awakened tank).</summary>
    public sealed class FactionSystem : ISimSystem
    {
        public string Name => "Factions";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => world.Factions.Step(world, dt);
    }
}
