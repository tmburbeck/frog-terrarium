using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What the frogs can invent, in order. The part kind is <see cref="PartKind.FrogToolStone"/> + this. Never renumber: saves store it.</summary>
    public enum Invention : byte
    {
        StoneTools = 0,
        Hut = 1,
        Forge = 2,
        Well = 3,
        Dynamo = 4,
        Lamp = 5,
        Computer = 6,
        ThinkingMachine = 7,
        /// <summary>Only in the far future (stage 6).</summary>
        DreamStone = 8,
    }

    public enum TechAge : byte { Stone = 0, Iron = 1, Electricity = 2, Modern = 3, FarFuture = 4 }

    /// <summary>Something frogs built that stands in the tank.</summary>
    public struct FrogBuilding
    {
        public int PartId;
        /// <summary>The faction that built it (it may be long gone).</summary>
        public int Faction;
    }

    /// <summary>What a few frogs of one faction are building right now.</summary>
    public sealed class TechProject
    {
        public Invention What;
        public int Faction;
        /// <summary>The builders, by frog id: up to <see cref="TechState.BuildersMost"/>.</summary>
        public readonly List<int> Builders = new List<int>();
        public float X, Z, Rotation;
        /// <summary>Seconds left before they give up (the work done so far is kept).</summary>
        public float Left;
    }

    /// <summary>
    /// Technology ages (Alternative reality, stage 5). Opens once the player knows
    /// <see cref="WordsNeeded"/> words and the frogs have made <see cref="WorksNeeded"/> things. A few
    /// frogs of a faction gather round a spot and work on an invention; what they finish stands in the
    /// tank as an ordinary part. Two inventions make an age: stone, iron, electricity, modern. Each one
    /// does something: huts are cover, wells are drinking water, lamps are light, tools make art quicker,
    /// the dynamo gives the frog band techno and drum and bass, and computers teach words twice as fast.
    ///
    /// The frogs manage without help. The player can pick what comes next and where, and lend a hand.
    /// Work on an invention is never lost. When the Iron age starts a first frog walks upright (a new
    /// mutation that is passed on), and upright frogs build faster.
    ///
    /// All randomness comes from the "tech" stream. Saved from version 71.
    /// </summary>
    public sealed class TechState
    {
        public const int Inventions = 9, Ages = 5;
        public const int WordsNeeded = 12, WorksNeeded = 15;
        public const int BuildersMost = 3;
        public const float GiveUpSeconds = 240f, FirstProject = 20f, GapMin = 90f, GapMax = 150f;
        /// <summary>Copies of what they already know take this share of the work.</summary>
        public const float CopyWork = 0.5f;
        public const float HandShare = 0.25f, HandRest = 120f, HandCost = 40f;
        public const float UprightMin = 900f, UprightMax = 1500f, UprightShare = 0.25f;
        /// <summary>How much faster upright frogs build, how much faster everyone does with a forge, and a faction that loves making things.</summary>
        public const float UprightWork = 1.5f, ForgeWork = 1.25f, MakerWork = 1.25f, ClockworkWork = 1.5f;
        public const int InventionPoints = 2, AgePoints = 3;

        public static readonly string[] Names = { "Stone tools", "Hut", "Forge", "Well", "Dynamo", "Lamp", "Computer", "Thinking machine", "Dream stone" };
        public static readonly string[] AgeNames = { "Stone age", "Iron age", "Electricity age", "Modern age", "Far future" };
        public static readonly string[] Effects =
        {
            "They make art and clothes half as fast again.", "A roof to feel safe under.", "Everything after it is built a quarter faster.", "Drinking water on dry land.",
            "The frog band can play techno and drum & bass.", "Light at night, and insects come to it.", "You learn their words twice as fast.",
            "Leaps come a quarter sooner. It also points to what is next.", "Shows the frogs what could be: visions.",
        };
        /// <summary>Frog-seconds of work, and how many may stand at once.</summary>
        private static readonly float[] Works = { 90f, 120f, 180f, 180f, 240f, 200f, 300f, 420f, 480f };
        private static readonly int[] Most = { 1, 4, 1, 2, 1, 6, 2, 1, 1 };
        /// <summary>The most of their buildings that can stand at once before the far future.</summary>
        public const int VillageMost = 18;

        /// <summary>What they know how to build, one bit each.</summary>
        public ushort Invented;
        /// <summary>Work done on each one that is not finished, in frog-seconds.</summary>
        public readonly float[] Done = new float[Inventions];
        /// <summary>The frog that led the work on each invention (0 = not invented).</summary>
        public readonly int[] Inventor = new int[Inventions];
        public readonly List<FrogBuilding> Built = new List<FrogBuilding>();
        public TechProject Project;
        /// <summary>What the player wants next: an invention + 1, or 0 for "as they like".</summary>
        public byte Want;
        /// <summary>The spot the player picked for the next one.</summary>
        public bool SpotSet;
        public float SpotX, SpotZ;
        /// <summary>They may build more of what they know (huts, wells, lamps, computers).</summary>
        public bool Copies = true;
        public float NextProject = FirstProject, HandTimer, UprightTimer = UprightMin;
        public int Points;
        /// <summary>The last time they looked, there was no clear dry spot to build on. Not saved.</summary>
        public bool NoRoom;

        public static bool Active(World w) => w.Awakening.Doing(5);
        public bool Blank => Invented == 0 && Project == null && Want == 0 && !SpotSet && Copies && Points == 0 && Done[0] <= 0f && Done[1] <= 0f && NextProject == FirstProject;

        public bool Has(Invention v) => (Invented & (1 << (int)v)) != 0;
        /// <summary>The band has power: techno and drum and bass.</summary>
        public bool Electric => Has(Invention.Dynamo);

        public static bool IsFrogBuilt(PartKind kind) => kind >= PartKind.FrogToolStone && kind <= PartKind.DreamStone;
        public static PartKind KindOf(Invention v) => (PartKind)((int)PartKind.FrogToolStone + (int)v);
        public static Invention InventionOf(PartKind kind) => (Invention)((int)kind - (int)PartKind.FrogToolStone);
        public static TechAge AgeOf(Invention v) => (TechAge)((int)v / 2);

        /// <summary>The age they live in: the first one with something left to invent.</summary>
        public TechAge Age
        {
            get
            {
                for (int k = 0; k < Inventions; k++) if (!Has((Invention)k)) return AgeOf((Invention)k);
                return TechAge.FarFuture;
            }
        }

        /// <summary>How close stage 5 is, 0 to 1.</summary>
        public static float ProgressTo(World w) =>
            Math.Min(1f, Math.Min(w.Language.Learned / (float)WordsNeeded, MadeSoFar(w) / (float)WorksNeeded));

        /// <summary>Things the frogs have made in all.</summary>
        public static int MadeSoFar(World w)
        {
            int n = 0;
            foreach (var s in w.Culture.Styles) n += s.Made;
            return n;
        }

        public int CountOf(World w, Invention v)
        {
            int n = 0;
            foreach (var b in Built) if (w.Parts.Find(b.PartId)?.Kind == KindOf(v)) n++;
            return n;
        }

        /// <summary>Whether they can work on this now: something new of their age, or another of what they know.</summary>
        public bool CanWorkOn(World w, Invention v)
        {
            if (CountOf(w, v) >= Most[(int)v]) return false;
            if (Has(v)) return true;
            return AgeOf(v) == Age && (v != Invention.DreamStone || FutureState.Active(w));
        }

        /// <summary>Whether there is anything left they could build now.</summary>
        public bool CanBuildMore(World w)
        {
            for (int k = 0; k < Inventions; k++) if (CanWorkOn(w, (Invention)k) && (Copies || !Has((Invention)k))) return true;
            return false;
        }

        public float WorkFor(Invention v) => Works[(int)v] * (Has(v) ? CopyWork : 1f);
        public float ShareDone(Invention v) => Math.Min(1f, Done[(int)v] / WorkFor(v));

        // ------------------------------------------------------------------ the player

        /// <summary>Asks for something next (null: as they like).</summary>
        public void Ask(World w, Invention? v) => Want = v.HasValue && CanWorkOn(w, v.Value) ? (byte)((int)v.Value + 1) : (byte)0;

        /// <summary>Picks the spot for the next building.</summary>
        public bool PickSpot(World w, float x, float z, out string why)
        {
            why = "";
            x = TerrainGrid.Clamp(x, -0.9f * w.HalfSizeX, 0.9f * w.HalfSizeX);
            z = TerrainGrid.Clamp(z, -0.9f * w.HalfSizeZ, 0.9f * w.HalfSizeZ);
            if (w.Round) w.Terrain.KeepInside(ref x, ref z, 0.1f * w.HalfSizeX);
            if (w.Terrain.IsWater(x, z)) { why = "They build on dry ground. Look at another spot."; return false; }
            SpotSet = true; SpotX = x; SpotZ = z;
            return true;
        }

        /// <summary>What lending a hand costs in money mode.</summary>
        public float HandPrice => Project == null ? 0f : HandCost * (1 + (int)AgeOf(Project.What));

        /// <summary>The player helps with what is being built: a quarter of the work at once.</summary>
        public bool LendHand(World w, out string why)
        {
            why = Project == null ? "They aren't building anything right now." : HandTimer > 0f ? "Let them get on with it for a moment." : "";
            if (why.Length > 0) return false;
            if (w.Economy.Enabled && !w.Economy.Spend(HandPrice, "helping the frogs build", out why)) return false;
            HandTimer = HandRest;
            Done[(int)Project.What] += HandShare * WorkFor(Project.What);
            w.Goals.Note(w, TankGoalKind.LendHand);
            return true;
        }

        /// <summary>
        /// Does a share of the work at once on what they are building, or else on what they would do next.
        /// Returns what it went into, or null if there is nothing left to build.
        /// </summary>
        public Invention? Boost(World w, float share)
        {
            Invention? into = Project?.What;
            if (into == null && Want > 0 && CanWorkOn(w, (Invention)(Want - 1))) into = (Invention)(Want - 1);
            for (int k = 0; k < Inventions && into == null; k++) if (!Has((Invention)k) && CanWorkOn(w, (Invention)k)) into = (Invention)k;
            for (int k = 0; k < Inventions && into == null; k++) if (Copies && CanWorkOn(w, (Invention)k)) into = (Invention)k;
            if (into.HasValue) Done[(int)into.Value] += share * WorkFor(into.Value);
            return into;
        }

        /// <summary>The newest thing they invented, or null.</summary>
        public Invention? Newest
        {
            get
            {
                for (int k = Inventions - 1; k >= 0; k--) if (Has((Invention)k)) return (Invention)k;
                return null;
            }
        }

        // ------------------------------------------------------------------ once a second

        public void Step(World w, float dt)
        {
            if (!Active(w)) return;
            for (int k = Built.Count - 1; k >= 0; k--) if (w.Parts.Find(Built[k].PartId) == null) Built.RemoveAt(k);
            if (HandTimer > 0f) HandTimer -= dt;
            var rng = w.Random.Get("tech");
            if (Age >= TechAge.Iron && (UprightTimer -= dt) <= 0f)
            {
                UprightTimer = rng.Range(UprightMin, UprightMax);
                CountUpright(w, out int grown, out int upright);
                if (upright < UprightShare * grown) StandUp(w, rng);
            }
            if (Project != null) { StepProject(w, dt, rng); return; }
            if (w.Culture.ShowOn) return; // everyone is watching the show
            NextProject -= dt;
            if (NextProject > 0f) return;
            NextProject = StartProject(w, rng) ? 0f : 15f;
        }

        /// <summary>Something they can do now: the player's wish, else mostly new things, else more of the old.</summary>
        private bool Choose(World w, SeededRandom rng, out Invention what)
        {
            what = Invention.StoneTools;
            if (Want > 0)
            {
                what = (Invention)(Want - 1);
                if (CanWorkOn(w, what)) return true;
                Want = 0;
            }
            var fresh = new List<Invention>();
            var more = new List<Invention>();
            for (int k = 0; k < Inventions; k++)
                if (CanWorkOn(w, (Invention)k)) (Has((Invention)k) ? more : fresh).Add((Invention)k);
            if (!Copies) more.RemoveAll(v => CountOf(w, v) > 0);
            var from = fresh.Count > 0 && (more.Count == 0 || rng.Chance(0.75f)) ? fresh : more;
            if (from.Count == 0) return false;
            // What is furthest along comes first, so nothing is left lying half done.
            what = from[rng.Range(0, from.Count)];
            foreach (var v in from) if (Done[(int)v] > Done[(int)what]) what = v;
            return true;
        }

        private bool StartProject(World w, SeededRandom rng)
        {
            if (w.Parts.Count >= PartStore.MaxParts || !Choose(w, rng, out var what)) return false;
            var teams = w.Factions.Known;
            teams.RemoveAll(f => f.Size == 0);
            if (teams.Count == 0) return false;
            var team = teams[rng.Range(0, teams.Count)];
            var p = new TechProject { What = what, Faction = team.Id, Left = GiveUpSeconds };
            float x = SpotSet ? SpotX : team.X, z = SpotSet ? SpotZ : team.Z;
            if (!FindSite(w, rng, p, x, z, SpotSet ? 2.5f : FactionState.Radius(w, team) + 1f))
            {
                NoRoom = !SpotSet;
                if (SpotSet) { SpotSet = false; w.Announce("The frogs can't build where you wanted. They'll pick a spot of their own."); }
                return false;
            }
            NoRoom = false;
            var a = w.Agents;
            var near = new List<KeyValuePair<float, int>>();
            foreach (var kv in w.Factions.FamilyOf)
            {
                int i = kv.Value == team.Id ? a.IndexOf(kv.Key) : -1;
                if (i < 0 || a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile || !LanguageState.TimeToSpare(w, i)) continue;
                float dx = a.PosX[i] - p.X, dz = a.PosZ[i] - p.Z;
                near.Add(new KeyValuePair<float, int>(dx * dx + dz * dz, kv.Key));
            }
            if (near.Count == 0) return false;
            near.Sort((q, r) => q.Key != r.Key ? q.Key.CompareTo(r.Key) : q.Value.CompareTo(r.Value));
            for (int k = 0; k < near.Count && k < BuildersMost; k++) p.Builders.Add(near[k].Value);
            Project = p;
            return true;
        }

        private static PlacedPart PartFor(TechProject p)
        {
            var info = Parts.Info(KindOf(p.What));
            return new PlacedPart { Kind = info.Kind, X = p.X, Z = p.Z, Rotation = p.Rotation, R = info.R, G = info.G, B = info.B };
        }

        /// <summary>A free dry spot near (x, z), or else anywhere, with room for the builders round it.</summary>
        private bool FindSite(World w, SeededRandom rng, TechProject p, float x, float z, float within)
        {
            for (int tries = 0; tries < (SpotSet ? 40 : 80); tries++)
            {
                float ang = rng.Range(0f, 2f * (float)Math.PI), r = within * tries / 40f;
                p.X = x + (float)Math.Cos(ang) * r;
                p.Z = z + (float)Math.Sin(ang) * r;
                if (tries >= 40)
                {
                    // Their own ground is full: anywhere in the tank will do.
                    p.X = rng.Range(-w.HalfSizeX, w.HalfSizeX);
                    p.Z = rng.Range(-w.HalfSizeZ, w.HalfSizeZ);
                }
                p.Rotation = Parts.NormaliseAngle(rng.Range(-40f, 40f)); // its front towards the glass, more or less
                if (!CultureState.SpotIsGood(w, PartFor(p))) continue;
                bool ok = true;
                for (int k = 0; k < BuildersMost && ok; k++)
                {
                    Stand(p, k, out float sx, out float sz);
                    ok = w.Terrain.Inside(sx, sz, 0.1f) && !w.Terrain.IsWater(sx, sz);
                }
                if (ok) return true;
            }
            return false;
        }

        /// <summary>Where builder <paramref name="k"/> stands: round the site, clear of it.</summary>
        private static void Stand(TechProject p, int k, out float x, out float z)
        {
            var info = Parts.Info(KindOf(p.What));
            double ang = 2.0 * Math.PI * k / BuildersMost + 0.5;
            float r = 0.71f * Math.Max(info.SizeX, info.SizeZ) + 0.12f;
            x = p.X + r * (float)Math.Sin(ang);
            z = p.Z + r * (float)Math.Cos(ang);
        }

        private void StepProject(World w, float dt, SeededRandom rng)
        {
            var p = Project;
            var a = w.Agents;
            p.Left -= dt;
            float work = 0f;
            bool any = false;
            for (int k = 0; k < p.Builders.Count; k++)
            {
                int i = a.IndexOf(p.Builders[k]);
                if (i < 0) continue;
                any = true;
                Stand(p, k, out float x, out float z);
                float dx = a.PosX[i] - x, dz = a.PosZ[i] - z;
                if (a.Goal[i] != Goal.Wander || dx * dx + dz * dz > 0.09f) continue;
                work += Mutations.Shows(a.Genes[i].Visible, Mutation.Upright) ? UprightWork : 1f;
            }
            if (Has(Invention.Forge)) work *= ForgeWork;
            if (w.Build.Awakened(w, BuildSchool.Clockwork)) work *= ClockworkWork;
            if (w.Factions.Find(p.Faction)?.Value == FactionValue.Making) work *= MakerWork;
            Done[(int)p.What] += work * dt;
            if (Done[(int)p.What] >= WorkFor(p.What)) { Project = null; Rest(w, rng); Finish(w, p); }
            else if (!any || p.Left <= 0f) { Project = null; NextProject = 15f; } // someone else goes on with it
        }

        private void Rest(World w, SeededRandom rng) =>
            NextProject = rng.Range(GapMin, GapMax) * (w.Build.Awakened(w, BuildSchool.Clockwork) ? 0.5f : 1f);

        private void Finish(World w, TechProject p)
        {
            var part = PartFor(p);
            var placed = CultureState.SpotIsGood(w, part) ? w.Parts.Place(part, w.Terrain, out _) : null;
            if (placed == null) { NextProject = 5f; return; } // something was built there meanwhile; the work is kept
            Done[(int)p.What] = 0f;
            Built.Add(new FrogBuilding { PartId = placed.Id, Faction = p.Faction });
            if (Want == (int)p.What + 1) Want = 0;
            SpotSet = false;
            w.Requests.Note(w, RequestKind.FrogBuilt);
            var team = w.Factions.Find(p.Faction);
            string who = team != null ? team.Name : "The frogs", name = Names[(int)p.What];
            if (Has(p.What))
            {
                w.NewsAt(who + " built another " + name.ToLowerInvariant() + ".", p.X, p.Z);
                return;
            }
            var before = Age;
            Invented |= (ushort)(1 << (int)p.What);
            Inventor[(int)p.What] = p.Builders[0];
            Points += InventionPoints;
            string text = who + " invented " + (p.What == Invention.StoneTools ? "stone tools" : "the " + name.ToLowerInvariant());
            w.NewsAt(text + ". " + Effects[(int)p.What], p.X, p.Z);
            w.Moments.Ping(w, HighlightKind.Invention, text, p.X, p.Z);
            if (Age != before) Points += AgePoints;
            w.Goals.CountBonus(w);
            if (Age == before) return;
            switch (Age)
            {
                case TechAge.Iron:
                    UprightTimer = w.Random.Get("tech").Range(UprightMin, UprightMax);
                    StandUp(w, w.Random.Get("tech"));
                    w.Awakening.Queue(AwakeningCard.IronAge);
                    break;
                case TechAge.Electricity: w.Awakening.Queue(AwakeningCard.ElectricAge); break;
                case TechAge.Modern: w.Awakening.Queue(AwakeningCard.ModernAge); break;
            }
        }

        // ------------------------------------------------------------------ walking upright

        /// <summary>Grown sparked frogs, and how many of them walk upright.</summary>
        public static void CountUpright(World w, out int grown, out int upright)
        {
            var a = w.Agents;
            grown = 0; upright = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile || !AwakeningState.HasSpark(a, i)) continue;
                grown++;
                if (Mutations.Shows(a.Genes[i].Visible, Mutation.Upright)) upright++;
            }
        }

        /// <summary>One sparked grown frog gets up on its back legs, and its young may too.</summary>
        public bool StandUp(World w, SeededRandom rng)
        {
            var a = w.Agents;
            int n = 0, pick = -1;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile || a.Stage[i] > LifeStage.Adult || !AwakeningState.HasSpark(a, i)
                    || Mutations.Shows(a.Genes[i].Visible, Mutation.Upright)) continue;
                n++;
                if (rng.Range(0, n) == 0) pick = i;
            }
            if (pick < 0) return false;
            var g = a.Genes[pick];
            g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Upright, 1);
            a.Genes[pick] = g;
            w.DiscoveredMutations |= (ushort)(1 << (int)Mutation.Upright);
            string name = SpeciesCatalog.FrogName(a.Id[pick]);
            w.Moments.Ping(w, HighlightKind.StoodUp, name + " stood up and walked", a.PosX[pick], a.PosZ[pick], a.Id[pick]);
            return true;
        }

        // ------------------------------------------------------------------ where frogs should be

        /// <summary>Where a builder should stand and what it should look at. False for everyone else.</summary>
        public bool PlaceFor(int frogId, out float x, out float z, out float lookX, out float lookZ)
        {
            x = z = lookX = lookZ = 0f;
            int k = Project != null ? Project.Builders.IndexOf(frogId) : -1;
            if (k < 0) return false;
            Stand(Project, k, out x, out z);
            lookX = Project.X; lookZ = Project.Z;
            return true;
        }
    }

    /// <summary>Runs the frogs' inventions once a second (only does anything from stage 5 of an awakened tank).</summary>
    public sealed class TechSystem : ISimSystem
    {
        public string Name => "Tech";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => world.Tech.Step(world, dt);
    }
}
