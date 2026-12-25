using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What an expedition can bring home. Never reorder: saves store the number.</summary>
    public enum FindKind : byte
    {
        Frog = 0,
        Plant = 1,
        Curio = 2,
    }

    /// <summary>A place an expedition can go: who lives there, and what only grows or lies there.</summary>
    public sealed class ExpeditionPlace
    {
        public string Name, Description;
        /// <summary>The species that live there.</summary>
        public byte[] Species;
        /// <summary>The colour gene and the mutation its frogs are known for.</summary>
        public Morph Morph;
        public Mutation Mutation;
        /// <summary>The plant and the curio the shop never sells.</summary>
        public PartKind Plant, Curio;
        /// <summary>An easy way and a hard way on, for each kind of find.</summary>
        public string[] Easy, Hard;
        /// <summary>What goes wrong there.</summary>
        public string[] Mishaps;
    }

    /// <summary>One way on from a stop: what might be there and how likely it is to go well.</summary>
    public sealed class Trail
    {
        public FindKind Kind;
        /// <summary>0 ordinary, 1 rare, 2 the find of a lifetime.</summary>
        public byte Rarity;
    }

    /// <summary>Something in the pack, or on the table at home waiting for a decision.</summary>
    public sealed class Find
    {
        public FindKind Kind;
        public byte Rarity;
        /// <summary>Where it is from (an index into <see cref="ExpeditionBoard.Places"/>).</summary>
        public byte Place;
        /// <summary>For frogs.</summary>
        public byte Species;
        public Sex Sex;

        public ExpeditionPlace From => ExpeditionBoard.Places[Place];
        /// <summary>The building part it is, for a plant or curio worth keeping.</summary>
        public PartKind Part => Kind == FindKind.Plant ? From.Plant : From.Curio;

        /// <summary>"a female red-eyed tree frog carrying golden hidden".</summary>
        public string Describe()
        {
            if (Kind == FindKind.Frog)
            {
                string frog = (Sex == Sex.Female ? "a female " : "a male ") + SpeciesCatalog.FrogOf(Species).Name;
                string morph = Morphs.Info(From.Morph).Name.ToLowerInvariant();
                if (Rarity == 0) return frog + " with one copy of the " + morph + " gene";
                if (Rarity == 1) return frog + " with two copies of the " + morph + " gene";
                return frog + " with " + Mutations.Info(From.Mutation).Name.ToLowerInvariant() + " and one copy of the " + morph + " gene";
            }
            if (Rarity == 0) return Kind == FindKind.Plant ? "pressed leaves and seeds" : "small shells and stones";
            string name = Parts.Info(Part).Name.ToLowerInvariant();
            return (Rarity == 2 ? "a perfect " : "a ") + name;
        }
    }

    /// <summary>An expedition that is out.</summary>
    public sealed class Trip
    {
        public byte Place;
        public FindKind Look;
        /// <summary>How far it goes: 0 to 2 (see <see cref="ExpeditionBoard.Stops"/>).</summary>
        public byte Range;
        /// <summary>Stops done so far.</summary>
        public byte Stop;
        /// <summary>Seconds of walking left; at 0 the trip waits at a stop, or is home.</summary>
        public float Left;
        public bool Heading;
        /// <summary>What a museum pays is worked out from this, set when the trip left.</summary>
        public float Unit;
        /// <summary>What happened last.</summary>
        public string Note = "";
        /// <summary>The ways on, while it waits at a stop.</summary>
        public readonly List<Trail> Trails = new List<Trail>();
        public readonly List<Find> Pack = new List<Find>();

        public ExpeditionPlace To => ExpeditionBoard.Places[Place];
        public bool Waiting => Trails.Count > 0;
    }

    /// <summary>
    /// Expeditions (Phase 9, part 3). The player picks a place, what to look for and how far to go,
    /// then decides at every stop: the easy trail, the hard one with the better find, or home with
    /// what is in the pack. A trail that goes wrong costs the newest find, never anything in the tank.
    /// Finds are unpacked at home: wild frogs with the place's rare genes can move in, and a plant or
    /// curio the shop never sells can be built from then on; anything can go to the museum instead.
    ///
    /// A trip waits at a stop for as long as the player likes. It moves only while the game runs.
    /// Saved from version 67.
    /// </summary>
    public sealed class ExpeditionBoard
    {
        public const string Stream = "expeditions";
        public const PartKind FirstFind = PartKind.Bromeliad, LastFind = PartKind.Geode;
        public const float LegSeconds = 40f, HomeSeconds = 20f;
        public const int MaxTripsCounted = 9999, MaxNote = 300;
        /// <summary>Rank points for each new plant or curio.</summary>
        public const int PointsPerPart = 2;
        public const int XpPerPart = 60, XpPerTrip = 15;

        public static readonly string[] RangeNames = { "Near camp", "Up the valley", "Off the map" };
        /// <summary>Stops on a trip, by range.</summary>
        public static readonly int[] Stops = { 2, 3, 4 };
        private static readonly float[] PriceOf = { 2.5f, 4f, 6f };
        private static readonly float[] ChanceOf = { 0.92f, 0.74f, 0.55f };
        private static readonly float[] MuseumPays = { 0.5f, 1f, 1.6f };
        private static readonly int[] MuseumResearch = { 0, 1, 2 };
        public static readonly string[] RarityNames = { "Common", "Rare", "Once in a lifetime" };

        public static readonly ExpeditionPlace[] Places =
        {
            new ExpeditionPlace
            {
                Name = "Cloud forest", Description = "Dripping trees, and frogs calling from every one of them.",
                Species = new byte[] { 1, 4, 8, 9 }, Morph = Morph.Golden, Mutation = Mutation.GiantEyes, Plant = PartKind.Bromeliad, Curio = PartKind.Amber,
                Easy = new[] { "Follow the calls along the stream", "Look over the fallen branches", "Search the stream gravel" },
                Hard = new[] { "Climb into the canopy after dark", "Cross the rope bridge to the old trees", "Dig in the landslide" },
                Mishaps = new[] { "A cloudburst soaked the bags", "A monkey went through the bags" },
            },
            new ExpeditionPlace
            {
                Name = "Red desert", Description = "Dry for eleven months. The frogs know where the water is.",
                Species = new byte[] { 0, 3, 10, 11 }, Morph = Morph.Red, Mutation = Mutation.Claws, Plant = PartKind.LivingStones, Curio = PartKind.DesertRose,
                Easy = new[] { "Wait by the last waterhole", "Walk the gravel flats", "Look round the dunes" },
                Hard = new[] { "Dig for sleeping frogs in the dry riverbed", "Cross the salt pan at noon", "Climb down the old crater" },
                Mishaps = new[] { "A dust storm took it", "The truck got stuck and the load had to go" },
            },
            new ExpeditionPlace
            {
                Name = "Great river", Description = "Reeds, mud and slow brown water as far as you can see.",
                Species = new byte[] { 2, 5, 6, 7 }, Morph = Morph.Banded, Mutation = Mutation.LongLegs, Plant = PartKind.PitcherPlant, Curio = PartKind.Ammonite,
                Easy = new[] { "Listen in the reeds", "Wade along the bank", "Walk the shingle" },
                Hard = new[] { "Paddle into the flooded forest", "Cross the quaking bog", "Break rocks under the cliff" },
                Mishaps = new[] { "The canoe tipped over", "It went into the mud and stayed there" },
            },
            new ExpeditionPlace
            {
                Name = "Lost islands", Description = "A few frogs drifted here long ago and changed in their own way.",
                Species = new byte[] { 3, 1 }, Morph = Morph.Powder, Mutation = Mutation.Blue, Plant = PartKind.BeachOrchid, Curio = PartKind.ClamShell,
                Easy = new[] { "Check the pools behind the beach", "Walk the palm grove", "Comb the beach" },
                Hard = new[] { "Swim to the outer island", "Climb the sea cliff", "Dive on the reef" },
                Mishaps = new[] { "A big wave took it", "A coconut crab carried it off" },
            },
            new ExpeditionPlace
            {
                Name = "Sleeping volcano", Description = "Warm ground, steam, and caves nobody has mapped.",
                Species = new byte[] { 5, 2 }, Morph = Morph.Patternless, Mutation = Mutation.Melanistic, Plant = PartKind.GlowFungus, Curio = PartKind.Geode,
                Easy = new[] { "Look round the warm springs", "Search the edge of the ash", "Pick through the scree" },
                Hard = new[] { "Follow the calls into the lava tube", "Go down to the lowest cave", "Climb to the rim" },
                Mishaps = new[] { "The ground shook and it was dropped", "Steam filled the cave and it was left behind" },
            },
        };

        /// <summary>The trip that is out, or null.</summary>
        public Trip Out;
        /// <summary>Finds brought home and not decided on yet. The next trip leaves once this is empty.</summary>
        public readonly List<Find> Home = new List<Find>();
        /// <summary>Trips finished to each place.</summary>
        public readonly int[] Trips = new int[Places.Length];
        /// <summary>Finds brought home in all.</summary>
        public int FindsHome;

        public int TripsDone { get { int n = 0; foreach (int t in Trips) n += t; return n; } }
        public bool Blank => Out == null && Home.Count == 0 && TripsDone == 0 && FindsHome == 0;

        /// <summary>True for the plants and curios that only expeditions find.</summary>
        public static bool IsFind(PartKind kind) => kind >= FirstFind && kind <= LastFind;
        public static int PartsKnown(World w) => TankBuild.Bits(w.Economy.FoundParts);
        public static int Points(World w) => PartsKnown(w) * PointsPerPart;

        /// <summary>The place a plant or curio comes from.</summary>
        public static ExpeditionPlace PlaceOf(PartKind kind) => Array.Find(Places, p => p.Plant == kind || p.Curio == kind);

        // ------------------------------------------------------------------ leaving

        /// <summary>The money the prices are built on: a minute of visitors, or $30 in a quiet shop.</summary>
        public static float UnitNow(World w) => Math.Max(30f, w.Economy.VisitorsPerMinute * EconomySystem.VisitorPays(w));

        public static float Price(World w, int range) => (float)(5.0 * Math.Round(UnitNow(w) * PriceOf[range] / 5.0));

        public bool Leave(World w, int place, FindKind look, int range, out string why)
        {
            why = "";
            if (!GoalBoard.Available(w)) { why = "Not right now."; return false; }
            if (Out != null) { why = "One expedition at a time."; return false; }
            if (Home.Count > 0) { why = "Unpack the last trip first."; return false; }
            if (!w.Economy.Spend(Price(w, range), "an expedition", out why)) return false;
            Out = new Trip { Place = (byte)place, Look = look, Range = (byte)range, Left = LegSeconds, Unit = UnitNow(w) };
            return true;
        }

        // ------------------------------------------------------------------ on the way

        /// <summary>How likely a trail is to go well. Later stops are harder; knowing the place helps.</summary>
        public float Chance(Trail t)
        {
            float c = ChanceOf[t.Rarity] - 0.04f * Out.Stop + 0.03f * Math.Min(4, Trips[Out.Place]);
            return Math.Max(0.1f, Math.Min(0.95f, c));
        }

        /// <summary>The way on in words: "Dive on the reef".</summary>
        public string TrailName(int trail)
        {
            var t = Out.Trails[trail];
            return (trail == 0 ? Out.To.Easy : Out.To.Hard)[(int)t.Kind];
        }

        /// <summary>What a trail might lead to, without giving the frog away.</summary>
        public string TrailHint(World w, int trail)
        {
            var t = Out.Trails[trail];
            var to = Out.To;
            if (t.Kind == FindKind.Frog)
            {
                string morph = Morphs.Info(to.Morph).Name.ToLowerInvariant();
                return t.Rarity == 0 ? "a wild frog with one copy of the " + morph + " gene"
                    : t.Rarity == 1 ? "a wild frog with two copies of the " + morph + " gene"
                    : "a wild frog with " + Mutations.Info(to.Mutation).Name.ToLowerInvariant();
            }
            if (t.Rarity == 0) return t.Kind == FindKind.Plant ? "seeds and leaves for the museum" : "small things for the museum";
            var part = t.Kind == FindKind.Plant ? to.Plant : to.Curio;
            return Words.A(Parts.Info(part).Name.ToLowerInvariant()) + (w.Economy.PartUnlocked(part) ? " (you have this one)" : " (new!)");
        }

        private void MakeTrails(World w)
        {
            var rng = w.Random.Get(Stream);
            Out.Trails.Clear();
            int easy = Out.Stop >= 2 ? 1 : 0;
            // The hard way always leads to what the trip came for; the easy one now and then to something else.
            var other = (FindKind)(((int)Out.Look + rng.Range(1, 3)) % 3);
            Out.Trails.Add(new Trail { Kind = rng.Chance(0.35f) ? other : Out.Look, Rarity = (byte)easy });
            Out.Trails.Add(new Trail { Kind = Out.Look, Rarity = (byte)(easy + 1) });
        }

        /// <summary>Takes one of the ways on. Returns what happened.</summary>
        public string Take(World w, int trail)
        {
            if (Out == null || trail < 0 || trail >= Out.Trails.Count) return "";
            var rng = w.Random.Get(Stream);
            var t = Out.Trails[trail];
            if (rng.Chance(Chance(t)))
            {
                var find = new Find { Kind = t.Kind, Rarity = t.Rarity, Place = Out.Place };
                if (t.Kind == FindKind.Frog)
                {
                    find.Species = Out.To.Species[rng.Range(0, Out.To.Species.Length)];
                    find.Sex = rng.Chance(0.5f) ? Sex.Female : Sex.Male;
                }
                Out.Pack.Add(find);
                Out.Note = "Found: " + find.Describe() + ".";
            }
            else
            {
                string mishap = Out.To.Mishaps[rng.Range(0, Out.To.Mishaps.Length)];
                int last = Out.Pack.Count - 1;
                if (last < 0) Out.Note = "Nothing there but a long walk.";
                else
                {
                    Out.Note = mishap + ". Lost: " + Out.Pack[last].Describe() + ".";
                    Out.Pack.RemoveAt(last);
                }
            }
            Out.Stop++;
            Out.Trails.Clear();
            Out.Left = LegSeconds;
            if (Out.Stop >= Stops[Out.Range]) TurnBack();
            return Out.Note;
        }

        /// <summary>Heads home from a stop with what is in the pack.</summary>
        public void TurnBack()
        {
            if (Out == null || Out.Heading) return;
            Out.Trails.Clear();
            Out.Heading = true;
            Out.Left = HomeSeconds;
        }

        public void Update(World w, float dt)
        {
            if (Out == null || Out.Waiting) return;
            Out.Left -= dt;
            if (Out.Left > 0f) return;
            Out.Left = 0f;
            if (!Out.Heading)
            {
                MakeTrails(w);
                w.Announce("The expedition has stopped to ask which way to go. See Expeditions in Goals.");
                return;
            }
            var trip = Out;
            Out = null;
            Home.AddRange(trip.Pack);
            _unit = trip.Unit;
            FindsHome += trip.Pack.Count;
            if (Trips[trip.Place] < MaxTripsCounted) Trips[trip.Place]++;
            w.Build.AddXp(w, XpPerTrip);
            w.Announce(trip.Pack.Count == 0 ? "The expedition is back from the " + trip.To.Name.ToLowerInvariant() + " with empty hands and good stories."
                : "The expedition is back from the " + trip.To.Name.ToLowerInvariant() + " with " + trip.Pack.Count + (trip.Pack.Count == 1 ? " find" : " finds") + "! Unpack in Goals.");
        }

        // ------------------------------------------------------------------ unpacking

        private float _unit = 30f;
        /// <summary>What the museum's prices are built on for the finds at home.</summary>
        public float HomeUnit { get => _unit; set => _unit = value; }

        /// <summary>Whether a find can stay: a frog with room for it, or a plant or curio not known yet.</summary>
        public bool CanKeep(World w, Find f, out string why)
        {
            why = "";
            if (f.Kind == FindKind.Frog)
            {
                if (w.FrogCount() < w.FrogLimit) return true;
                why = "The tank is full of frogs. It can wait here until there is room.";
                return false;
            }
            if (f.Rarity == 0) { why = "One for the museum."; return false; }
            if (!w.Economy.PartUnlocked(f.Part)) return true;
            why = "You can build these already.";
            return false;
        }

        /// <summary>Lets a frog move in, or adds a plant or curio to the Build menu for good.</summary>
        public bool Keep(World w, int index, out string message)
        {
            message = "";
            if (index < 0 || index >= Home.Count) return false;
            var f = Home[index];
            if (!CanKeep(w, f, out message)) return false;
            Home.RemoveAt(index);
            if (f.Kind != FindKind.Frog)
            {
                w.Economy.LearnPart(f.Part);
                w.Goals.CountBonus(w);
                w.Build.AddXp(w, XpPerPart);
                message = "New in the Build menu: " + Parts.Info(f.Part).Name.ToLowerInvariant() + "!";
                return true;
            }
            var rng = w.Random.Get(Stream);
            w.FindDryGround(rng, -w.HalfSizeX * 0.3f, w.HalfSizeX * 0.3f, -w.HalfSizeZ * 0.3f, w.HalfSizeZ * 0.3f, out float x, out float z);
            int i = w.AddFrog(x, z, f.Species, f.Sex);
            var g = w.Agents.Genes[i];
            g.Morphs = Morphs.WithCopies(g.Morphs, f.From.Morph, f.Rarity == 1 ? 2 : 1);
            if (f.Rarity == 2) g.Alleles = Mutations.WithCopies(g.Alleles, f.From.Mutation, 2);
            w.Agents.Genes[i] = g;
            message = SpeciesCatalog.FrogName(w.Agents.Id[i]) + " has moved in from the " + f.From.Name.ToLowerInvariant() + ".";
            return true;
        }

        public float MuseumMoney(Find f) => (float)Math.Round(_unit * MuseumPays[f.Rarity]);

        /// <summary>What the museum gives for a find, in words ("" in the sandbox).</summary>
        public string MuseumText(World w, Find f)
        {
            if (!w.Economy.Enabled) return "";
            int r = MuseumResearch[f.Rarity];
            return Economy.Format(MuseumMoney(f)) + (r > 0 ? " and " + r + (r == 1 ? " research point" : " research points") : "");
        }

        public bool Donate(World w, int index, out string message)
        {
            message = "";
            if (index < 0 || index >= Home.Count) return false;
            var f = Home[index];
            string pay = MuseumText(w, f);
            Home.RemoveAt(index);
            w.Economy.Earn(MuseumMoney(f));
            w.Economy.AddResearchPoints(MuseumResearch[f.Rarity]);
            message = "The museum is delighted." + (pay.Length > 0 ? " +" + pay + "." : "");
            return true;
        }
    }

    /// <summary>Expeditions, once a second.</summary>
    public sealed class ExpeditionSystem : ISimSystem
    {
        public string Name => "Expeditions";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt)
        {
            if (GoalBoard.Available(world)) world.Expeditions.Update(world, dt);
        }
    }
}
