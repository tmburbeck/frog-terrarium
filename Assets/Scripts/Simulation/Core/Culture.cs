using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What sparked frogs make. The part kind is <see cref="PartKind.PebbleStack"/> + this. Never renumber: saves store it.</summary>
    public enum ArtForm : byte
    {
        PebbleStack = 0,
        PebbleSpiral = 1,
        ShellRing = 2,
        LeafFan = 3,
        InsectDish = 4,
    }

    /// <summary>What a sparked frog can wear. Never renumber: saves store it.</summary>
    public enum Wearable : byte
    {
        None = 0,
        LeafHat = 1,
        MossScarf = 2,
        PetalCrown = 3,
        ShellPendant = 4,
    }

    /// <summary>What a fashion show is judged on. Never renumber: saves store it.</summary>
    public enum ShowTheme : byte
    {
        MatchingSet = 0,
        OneOfEach = 1,
        OneColour = 2,
        Rainbow = 3,
        AllCorners = 4,
        WildOnes = 5,
    }

    /// <summary>
    /// How one species' frogs like things made: its favourite forms, outfits and colour. Every piece
    /// is a copy of the style with small mistakes, so it wanders by itself, and the player nudges it.
    /// </summary>
    public sealed class ColonyStyle
    {
        /// <summary>False until the colony makes its first thing.</summary>
        public bool Known;
        /// <summary>Its colour round the colour wheel (0 to 1, wrapping), and how strongly it stains things (0 to 1).</summary>
        public float Hue, Richness;
        /// <summary>How much it likes each art form and each wearable (0 to 1).</summary>
        public readonly float[] Taste = new float[CultureState.Forms];
        public readonly float[] Dress = new float[CultureState.Wearables];
        /// <summary>Things made so far.</summary>
        public int Made;
        /// <summary>What the player encourages: an art form + 1 and a colour family + 1, or 0 for "as they like".</summary>
        public byte WantForm, WantColour;

        public ArtForm Favourite => (ArtForm)Top(Taste);
        public Wearable FavouriteDress => (Wearable)(Top(Dress) + 1);

        private static int Top(float[] v)
        {
            int best = 0;
            for (int k = 1; k < v.Length; k++) if (v[k] > v[best]) best = k;
            return best;
        }
    }

    /// <summary>One frog-made piece in the tank.</summary>
    public sealed class ArtWork
    {
        public int PartId;
        /// <summary>The frog that made it (it may be long gone) and its species.</summary>
        public int Maker;
        public byte Species;
        public float Hue;
        /// <summary>The player keeps it: the frogs never take it apart, and copy it from now on.</summary>
        public bool Kept;
    }

    /// <summary>What a frog wears.</summary>
    public struct Outfit
    {
        public Wearable Wear;
        public float Hue;
        public byte R, G, B;
    }

    /// <summary>Something the player asked the frogs to make: a piece of art at a spot, or an outfit for one frog.</summary>
    public sealed class ArtOrder
    {
        /// <summary>Outfit for this frog, or 0 for a piece of art.</summary>
        public int Frog;
        public Wearable Wear;
        public ArtForm Form;
        /// <summary>0 small, 1 large, 2 grand.</summary>
        public byte Size;
        /// <summary>A colour family + 1, or 0 for the colony's own colour.</summary>
        public byte Colour;
        public float X, Z;
    }

    /// <summary>What a frog is busy making right now.</summary>
    public sealed class ArtJob
    {
        public int Frog;
        /// <summary>None for a piece of art.</summary>
        public Wearable Wear;
        public ArtForm Form;
        public float Scale = 1f, Rotation;
        /// <summary>Where the piece goes, and where the frog stands to make it.</summary>
        public float X, Z, StandX, StandZ;
        /// <summary>Seconds of work done, and seconds left before it gives up.</summary>
        public float Done, Left;
        /// <summary>It is the player's order, and the colour family + 1 that was asked for (0 = their own).</summary>
        public bool Ordered;
        public byte Colour;

        public float Needs => Wear == Wearable.None ? CultureState.ArtSeconds : CultureState.DressSeconds;
    }

    /// <summary>One line of a fashion show's result.</summary>
    public struct ShowScore
    {
        /// <summary>Out of 60, 20 and 20.</summary>
        public int Theme, Looks, Walk;
        public int Total => Theme + Looks + Walk;
    }

    /// <summary>
    /// Culture (Alternative reality, stage 2). Sparked grown frogs make art out of pebbles, shells and
    /// leaves, lay out insect dishes and dress up. The pieces are ordinary building parts the frogs
    /// place themselves; each species has its own <see cref="ColonyStyle"/>, so no two tanks look alike.
    ///
    /// The player is their patron, and every bit of it is optional:
    /// * encourage a form or a colour, and the style leans that way piece by piece;
    /// * keep a piece (it stays, and the frogs copy it) or send it back (they drift away from it);
    /// * order a piece for a spot, or an outfit for one frog;
    /// * pick four frogs for a fashion show with a theme.
    ///
    /// The frogs tidy up after themselves: only <see cref="MaxLoose"/> pieces nobody kept stand at
    /// once, so there is nothing to clean. All randomness comes from the "culture" stream. Saved from
    /// version 65.
    /// </summary>
    public sealed class CultureState
    {
        public const int Forms = 5, Wearables = 4, Themes = 6;
        public const int MaxLoose = 8, MaxWorks = 48;
        /// <summary>Loose pieces that stand at once with a Wild Habitat build.</summary>
        public const int WildLoose = 14;
        public const float ArtSeconds = 20f, DressSeconds = 10f, GiveUpSeconds = 180f;
        /// <summary>Seconds between two things the frogs make by themselves.</summary>
        public const float GapMin = 100f, GapMax = 180f;
        /// <summary>This share of the sparked grown frogs dresses up without being asked.</summary>
        public const float DressedShare = 0.5f;
        public const int Models = 4;
        public const float ShowSeconds = 75f, WalkInSeconds = 25f, ShowCooldown = 600f, ModelGap = 0.4f;
        /// <summary>How far a style moves towards what is encouraged with each piece, and towards a kept piece.</summary>
        public const float EncouragePull = 0.18f, KeepPull = 0.25f;

        public static readonly string[] FormNames = { "Pebble stack", "Pebble spiral", "Shell ring", "Leaf fan", "Insect dish" };
        public static readonly string[] WearNames = { "Nothing", "Leaf hat", "Moss scarf", "Petal crown", "Shell pendant" };
        public static readonly string[] ColourNames = { "Clay red", "Amber", "Leaf green", "Pool blue", "Dusk violet", "Blossom pink" };
        private static readonly float[] ColourHues = { 0.02f, 0.11f, 0.3f, 0.55f, 0.73f, 0.92f };
        public static readonly string[] SizeNames = { "Small", "Large", "Grand" };
        public static readonly float[] SizeScale = { 0.8f, 1.25f, 1.8f };
        public static readonly float[] SizeCost = { 20f, 45f, 90f };
        public const float OutfitCost = 15f;

        public static readonly int[] StarsAt = { 50, 72, 88 };
        private static readonly float[] ShowPay = { 0f, 0.75f, 1.25f, 2f };
        private static readonly int[] ShowPoints = { 0, 1, 2, 4 };
        private static readonly int[] ShowXp = { 0, 20, 35, 60 };

        /// <summary>One style per species (by species number).</summary>
        public readonly ColonyStyle[] Styles = MakeStyles();
        public readonly List<ArtWork> Works = new List<ArtWork>();
        /// <summary>Who wears what, by frog id.</summary>
        public readonly SortedDictionary<int, Outfit> Dressed = new SortedDictionary<int, Outfit>();
        public ArtJob Job;
        public ArtOrder Order;
        /// <summary>Seconds until the frogs make something by themselves.</summary>
        public float NextMake = 20f;
        /// <summary>Firsts already announced: bits 0 to 4 the art forms, 5 to 8 the wearables.</summary>
        public ushort Firsts;

        /// <summary>The three themes on offer for the next show.</summary>
        public readonly byte[] Offers = { (byte)ShowTheme.MatchingSet, (byte)ShowTheme.OneColour, (byte)ShowTheme.OneOfEach };
        /// <summary>The show that is on: its models (empty when there is none), theme, spot and seconds left.</summary>
        public readonly List<int> Lineup = new List<int>();
        public ShowTheme Theme;
        public float ShowX, ShowZ, ShowLeft;
        /// <summary>Model-seconds spent in place since the walk-in ended.</summary>
        public float InPlace;
        public float Cooldown;
        public int Shows, ShowStars, Points;
        /// <summary>The last show's result (not saved), or null.</summary>
        public ShowScore? LastShow { get; private set; }

        private static ColonyStyle[] MakeStyles()
        {
            var s = new ColonyStyle[SpeciesCatalog.Frogs.Length];
            for (int k = 0; k < s.Length; k++) s[k] = new ColonyStyle();
            return s;
        }

        public static bool Active(World w) => w.Awakening.On && w.Awakening.Stage >= 2;
        public bool ShowOn => Lineup.Count > 0;

        /// <summary>True when there is nothing to save.</summary>
        public bool Blank
        {
            get
            {
                if (Works.Count > 0 || Dressed.Count > 0 || Job != null || Order != null || ShowOn || Shows > 0 || Firsts != 0) return false;
                foreach (var s in Styles) if (s.Known || s.WantForm != 0 || s.WantColour != 0) return false;
                return true;
            }
        }

        // ------------------------------------------------------------------ parts

        /// <summary>True for the parts only frogs can make.</summary>
        public static bool IsFrogMade(PartKind kind) => kind >= PartKind.PebbleStack && kind <= PartKind.InsectDish;
        public static PartKind KindOf(ArtForm f) => (PartKind)((int)PartKind.PebbleStack + (int)f);

        /// <summary>"leaf fans", "insect dishes".</summary>
        public static string Plural(ArtForm f) => FormNames[(int)f].ToLowerInvariant() + (f == ArtForm.InsectDish ? "es" : "s");

        /// <summary>The frogs' record of a piece, or null if frogs of this tank did not make it.</summary>
        public ArtWork WorkOf(int partId)
        {
            foreach (var a in Works) if (a.PartId == partId) return a;
            return null;
        }

        /// <summary>A piece the frogs may still take apart again (the player has not kept it).</summary>
        public bool IsLoose(int partId)
        {
            var a = WorkOf(partId);
            return a != null && !a.Kept;
        }

        // ------------------------------------------------------------------ the patron

        /// <summary>Keeps a piece for good: the colony copies it from now on.</summary>
        public void Keep(World w, int partId)
        {
            var a = WorkOf(partId);
            var p = w.Parts.Find(partId);
            if (a == null || a.Kept || p == null || !IsFrogMade(p.Kind)) return;
            a.Kept = true;
            var s = Styles[a.Species];
            Lean(s.Taste, (int)p.Kind - (int)PartKind.PebbleStack, KeepPull);
            s.Hue = Toward(s.Hue, a.Hue, KeepPull);
        }

        /// <summary>Has the frogs take a piece apart: the colony goes off that form a little.</summary>
        public void SendBack(World w, int partId)
        {
            var a = WorkOf(partId);
            var p = w.Parts.Find(partId);
            if (a == null || p == null) return;
            if (IsFrogMade(p.Kind)) Styles[a.Species].Taste[(int)p.Kind - (int)PartKind.PebbleStack] *= 0.7f;
            Works.Remove(a);
            w.Parts.Remove(partId);
        }

        /// <summary>Asks for a piece of art near a spot. In money mode it is paid for now.</summary>
        public bool OrderArt(World w, ArtForm form, int size, int colour, float x, float z, out string why)
        {
            if (!CanOrder(w, PriceOf(w, SizeCost[size]), "a " + FormNames[(int)form].ToLowerInvariant(), out why)) return false;
            var t = w.Terrain;
            Order = new ArtOrder { Form = form, Size = (byte)size, Colour = (byte)colour, X = TerrainGrid.Clamp(x, -t.HalfSizeX, t.HalfSizeX), Z = TerrainGrid.Clamp(z, -t.HalfSizeZ, t.HalfSizeZ) };
            return true;
        }

        /// <summary>Asks one sparked frog to make itself an outfit.</summary>
        public bool OrderOutfit(World w, int frogId, Wearable wear, int colour, out string why)
        {
            if (wear == Wearable.None || !CanWear(w, frogId)) { why = "Only grown frogs with the Spark dress up."; return false; }
            if (!CanOrder(w, PriceOf(w, OutfitCost), "an outfit", out why)) return false;
            Order = new ArtOrder { Frog = frogId, Wear = wear, Colour = (byte)colour };
            return true;
        }

        private bool CanOrder(World w, float cost, string what, out string why)
        {
            why = "";
            if (!Active(w)) { why = "The frogs don't make things yet."; return false; }
            if (Order != null) { why = "They are still busy with your last order."; return false; }
            return !w.Economy.Enabled || w.Economy.Spend(cost, what, out why);
        }

        /// <summary>Takes the order back. In money mode the money comes back too.</summary>
        public void CancelOrder(World w)
        {
            if (Order == null) return;
            w.Economy.RefundHalf(2f * PriceOf(w, OrderCost(Order))); // all of it
            if (Job != null && Job.Ordered) Job = null;
            Order = null;
        }

        /// <summary>What an order costs in this tank: half with a Clockwork build.</summary>
        public static float PriceOf(World w, float cost) => w.Build.Awakened(w, BuildSchool.Clockwork) ? 0.5f * cost : cost;

        private static float OrderCost(ArtOrder o) => o.Frog != 0 ? OutfitCost : SizeCost[o.Size];

        /// <summary>A grown frog with the Spark that is in the tank.</summary>
        public static bool CanWear(World w, int frogId)
        {
            int i = w.Agents.IndexOf(frogId);
            return i >= 0 && Skilled(w.Agents, i);
        }

        private static bool Skilled(AgentStore a, int i) =>
            a.Kind[i] == AgentKind.Frog && a.Stage[i] >= LifeStage.Juvenile && AwakeningState.HasSpark(a, i);

        // ------------------------------------------------------------------ once a second

        public void Step(World w, float dt)
        {
            if (!Active(w)) return;
            Forget(w);
            if (Cooldown > 0f) Cooldown -= dt;
            if (ShowOn) { StepShow(w, dt); return; } // everyone watches the show
            if (Job != null) { StepJob(w, dt); return; }
            NextMake -= dt;
            if (Order != null) { StartOrder(w); return; }
            if (NextMake > 0f) return;
            var rng = w.Random.Get("culture");
            NextMake = StartOwn(w, rng) ? rng.Range(GapMin, GapMax) * (w.Build.Awakened(w, BuildSchool.Funhouse) ? 0.6f : 1f) : 15f;
        }

        /// <summary>Forgets pieces the player removed, and the outfits of frogs that are gone.</summary>
        private void Forget(World w)
        {
            for (int k = Works.Count - 1; k >= 0; k--) if (w.Parts.Find(Works[k].PartId) == null) Works.RemoveAt(k);
            List<int> gone = null;
            foreach (var kv in Dressed) if (w.Agents.IndexOf(kv.Key) < 0) (gone ?? (gone = new List<int>())).Add(kv.Key);
            if (gone != null) foreach (int id in gone) Dressed.Remove(id);
        }

        /// <summary>Free sparked frogs that could make something now (-1 when there are none).</summary>
        private static int PickMaker(World w, SeededRandom rng, bool undressed, CultureState c)
        {
            var a = w.Agents;
            int n = 0, pick = -1;
            for (int i = 0; i < a.Count; i++)
            {
                if (!Skilled(a, i) || !Free(a, i) || (undressed && c.Dressed.ContainsKey(a.Id[i])) || w.CalledTo(a.Id[i], out _, out _, out _, out _)) continue;
                n++;
                if (rng.Range(0, n) == 0) pick = i;
            }
            return pick;
        }

        private static bool Free(AgentStore a, int i) =>
            a.Goal[i] == Goal.Wander && a.RidePart[i] == 0 && a.Hunger[i] < 0.6f && a.Thirst[i] < 0.6f && a.Stress[i] < 0.6f;

        private bool StartOwn(World w, SeededRandom rng)
        {
            AwakeningState.CountSparked(w, out _, out int sparked);
            bool dress = Dressed.Count < sparked * DressedShare && rng.Chance(0.5f);
            int i = PickMaker(w, rng, dress, this);
            if (i < 0) return false;
            var a = w.Agents;
            var style = StyleOf(w, a.Species[i], rng);
            if (dress)
            {
                Job = new ArtJob { Frog = a.Id[i], Wear = (Wearable)(Choose(style.Dress, rng) + 1), StandX = a.PosX[i], StandZ = a.PosZ[i], X = a.PosX[i], Z = a.PosZ[i], Left = GiveUpSeconds };
                return true;
            }
            var form = (ArtForm)Choose(w.Build.Awakened(w, BuildSchool.WildHabitat) ? EarthyTaste(style.Taste) : style.Taste, rng);
            return StartArt(w, rng, i, form, rng.Range(0.75f, 1.1f), a.PosX[i], a.PosZ[i], 1.5f, false);
        }

        /// <summary>A colony's likings with pebbles and leaves counting double (Wild Habitat builds).</summary>
        private static float[] EarthyTaste(float[] taste)
        {
            var t = (float[])taste.Clone();
            t[(int)ArtForm.PebbleStack] *= 2f;
            t[(int)ArtForm.PebbleSpiral] *= 2f;
            t[(int)ArtForm.LeafFan] *= 2f;
            return t;
        }

        private void StartOrder(World w)
        {
            var rng = w.Random.Get("culture");
            var a = w.Agents;
            if (Order.Frog != 0)
            {
                int i = a.IndexOf(Order.Frog);
                if (i < 0 || !Skilled(a, i)) { w.Announce("The frog you ordered an outfit for is gone. You get your money back."); CancelOrder(w); return; }
                if (!Free(a, i)) return; // when it has time
                Job = new ArtJob { Frog = a.Id[i], Wear = Order.Wear, StandX = a.PosX[i], StandZ = a.PosZ[i], X = a.PosX[i], Z = a.PosZ[i], Left = GiveUpSeconds, Ordered = true, Colour = Order.Colour };
                return;
            }
            int maker = PickMaker(w, rng, false, this);
            if (maker < 0) return;
            StartArt(w, rng, maker, Order.Form, SizeScale[Order.Size], Order.X, Order.Z, 2f, true);
            if (Job != null) Job.Colour = Order.Colour;
        }

        /// <summary>Finds a free dry spot near (x, z) and sends the frog there. False if there is no room.</summary>
        private bool StartArt(World w, SeededRandom rng, int maker, ArtForm form, float scale, float x, float z, float within, bool ordered)
        {
            var a = w.Agents;
            var t = w.Terrain;
            for (int tries = 0; tries < 24; tries++)
            {
                float ang = rng.Range(0f, 2f * (float)Math.PI), r = within * (tries / 24f) + (ordered ? 0f : 0.3f);
                var p = new PlacedPart
                {
                    Kind = KindOf(form), Scale = scale, Rotation = rng.Range(0f, 360f),
                    X = x + (float)Math.Cos(ang) * r, Z = z + (float)Math.Sin(ang) * r,
                };
                if (!SpotIsGood(w, p)) continue;
                // It stands on the near side of the piece, with a clear step between them.
                float dx = a.PosX[maker] - p.X, dz = a.PosZ[maker] - p.Z, len = (float)Math.Sqrt(dx * dx + dz * dz);
                if (len < 0.01f) { dx = 0f; dz = 1f; len = 1f; }
                float off = 0.5f * p.SizeX + 0.15f;
                float sx = p.X + dx / len * off, sz = p.Z + dz / len * off;
                if (Math.Abs(sx) > t.HalfSizeX - 0.05f || Math.Abs(sz) > t.HalfSizeZ - 0.05f || t.IsWater(sx, sz)) continue;
                Job = new ArtJob { Frog = a.Id[maker], Form = form, Scale = scale, Rotation = p.Rotation, X = p.X, Z = p.Z, StandX = sx, StandZ = sz, Left = GiveUpSeconds, Ordered = ordered };
                return true;
            }
            return false;
        }

        /// <summary>Dry ground inside the tank, not on a path, a device or another part.</summary>
        internal static bool SpotIsGood(World w, PlacedPart p)
        {
            float half = 0.5f * p.SizeX;
            for (int k = 0; k < 4; k++)
                if (w.Terrain.IsWater(p.X + (k % 2 == 0 ? half : -half), p.Z + (k < 2 ? half : -half))) return false;
            foreach (var d in w.Devices.All)
                if ((d.X - p.X) * (d.X - p.X) + (d.Z - p.Z) * (d.Z - p.Z) < (half + 0.3f) * (half + 0.3f)) return false;
            return w.Parts.Check(p, w.Terrain, out _);
        }

        private void StepJob(World w, float dt)
        {
            var a = w.Agents;
            int i = a.IndexOf(Job.Frog);
            Job.Left -= dt;
            if (i < 0 || Job.Left <= 0f) { Job = null; return; } // an order is simply started again
            float dx = a.PosX[i] - Job.StandX, dz = a.PosZ[i] - Job.StandZ;
            if (a.Goal[i] == Goal.Wander && dx * dx + dz * dz < 0.09f)
                Job.Done += (Job.Ordered && w.Build.Awakened(w, BuildSchool.Clockwork) ? 2f * dt : dt) * (w.Tech.Has(Invention.StoneTools) ? 1.5f : 1f);
            if (Job.Done < Job.Needs) return;
            var job = Job;
            Job = null;
            if (job.Wear != Wearable.None) FinishOutfit(w, job, i);
            else FinishArt(w, job, i);
        }

        private void FinishOutfit(World w, ArtJob job, int i)
        {
            var rng = w.Random.Get("culture");
            var style = StyleOf(w, w.Agents.Species[i], rng);
            Drift(w, style, rng);
            float hue = Wrap((job.Colour > 0 ? ColourHues[job.Colour - 1] : style.Hue) + rng.Range(-0.05f, 0.05f));
            var o = new Outfit { Wear = job.Wear, Hue = hue };
            WearColour(job.Wear, hue, style.Richness, out o.R, out o.G, out o.B);
            Dressed[job.Frog] = o;
            style.Made++;
            if (job.Ordered) { Order = null; Lean(style.Dress, (int)job.Wear - 1, 0.5f * KeepPull); }
            w.Requests.Note(w, RequestKind.FrogMade);
            string name = SpeciesCatalog.FrogName(job.Frog), what = WearNames[(int)job.Wear].ToLowerInvariant();
            if (First(Forms + (int)job.Wear - 1))
                w.Moments.Ping(w, HighlightKind.FrogMade, name + " made the first " + what, w.Agents.PosX[i], w.Agents.PosZ[i], job.Frog);
            if (job.Ordered) w.NewsAt(name + " is wearing the " + what + " you ordered.", w.Agents.PosX[i], w.Agents.PosZ[i]);
        }

        private void FinishArt(World w, ArtJob job, int i)
        {
            var rng = w.Random.Get("culture");
            if (!MakeRoom(w, job.Ordered)) { if (job.Ordered) { w.Announce("There is no room for more frog-made pieces. You get your money back."); CancelOrder(w); } return; }
            byte species = w.Agents.Species[i];
            var style = StyleOf(w, species, rng);
            Drift(w, style, rng);
            float hue = Wrap((job.Colour > 0 ? ColourHues[job.Colour - 1] : style.Hue) + rng.Range(-0.05f, 0.05f));
            var p = new PlacedPart { Kind = KindOf(job.Form), Scale = job.Scale, Rotation = job.Rotation, X = job.X, Z = job.Z };
            ArtColour(job.Form, hue, style.Richness, out p.R, out p.G, out p.B);
            var placed = SpotIsGood(w, p) ? w.Parts.Place(p, w.Terrain, out _) : null;
            if (placed == null) return; // something was built there meanwhile; an order starts again
            Works.Add(new ArtWork { PartId = placed.Id, Maker = job.Frog, Species = species, Hue = hue, Kept = job.Ordered });
            style.Made++;
            if (job.Ordered) { Order = null; Lean(style.Taste, (int)job.Form, 0.5f * KeepPull); }
            if (job.Form == ArtForm.InsectDish) ShareDish(w, placed);
            w.Requests.Note(w, RequestKind.FrogMade);
            string name = SpeciesCatalog.FrogName(job.Frog), what = FormNames[(int)job.Form].ToLowerInvariant();
            if (First((int)job.Form))
                w.Moments.Ping(w, HighlightKind.FrogMade, name + " made the first " + what, placed.X, placed.Z, job.Frog);
            if (job.Ordered) w.NewsAt(name + " finished the " + what + " you ordered.", placed.X, placed.Z);
        }

        /// <summary>Takes the oldest loose piece apart when there are enough. False when everything is kept and the list is full.</summary>
        private bool MakeRoom(World w, bool ordered)
        {
            int most = w.Build.Awakened(w, BuildSchool.WildHabitat) ? WildLoose : MaxLoose;
            while (true)
            {
                int loose = 0;
                ArtWork oldest = null;
                foreach (var a in Works) if (!a.Kept) { loose++; if (oldest == null) oldest = a; }
                bool full = Works.Count >= MaxWorks || w.Parts.Count >= PartStore.MaxParts;
                if (!full && (ordered || loose < most)) return true;
                if (oldest == null) return false;
                TakeApart(w, oldest);
            }
        }

        private void TakeApart(World w, ArtWork a)
        {
            Works.Remove(a);
            w.Parts.Remove(a.PartId);
        }

        /// <summary>The oldest piece nobody kept, or null.</summary>
        public ArtWork OldestLoose => Works.Find(a => !a.Kept);

        /// <summary>A collector takes a loose piece away. False if there is none.</summary>
        public bool SellLoose(World w)
        {
            var a = OldestLoose;
            if (a == null) return false;
            TakeApart(w, a);
            return true;
        }

        /// <summary>The whole town copies a colony's favourite outfit, so the colony goes off it.</summary>
        public void GoOffOutfit(byte species)
        {
            var s = Styles[species];
            if (s.Known) s.Dress[(int)s.FavouriteDress - 1] *= 0.3f;
        }

        /// <summary>Two colonies show each other what they make: each picks up some of what the other likes best.</summary>
        public void Swap(byte a, byte b)
        {
            ColonyStyle s = Styles[a], t = Styles[b];
            if (a == b || !s.Known || !t.Known) return;
            int form = (int)s.Favourite;
            Lean(s.Taste, (int)t.Favourite, 0.1f);
            Lean(t.Taste, form, 0.1f);
        }

        /// <summary>A present: a frog with nothing to wear gets a colony's favourite outfit in a colour. False if it is dressed or they make none.</summary>
        public bool Give(int frogId, byte species, float hue)
        {
            var s = Styles[species];
            if (!s.Known || Dressed.ContainsKey(frogId)) return false;
            var o = new Outfit { Wear = s.FavouriteDress, Hue = hue };
            WearColour(o.Wear, hue, 0.9f, out o.R, out o.G, out o.B);
            Dressed[frogId] = o;
            return true;
        }

        /// <summary>A meal laid out for everyone: up to four frogs nearby eat a little and relax.</summary>
        private static void ShareDish(World w, PlacedPart dish)
        {
            var a = w.Agents;
            int fed = 0;
            for (int i = 0; i < a.Count && fed < 4; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Froglet) continue;
                float dx = a.PosX[i] - dish.X, dz = a.PosZ[i] - dish.Z;
                if (dx * dx + dz * dz > 2.5f * 2.5f) continue;
                a.Hunger[i] = Math.Max(0f, a.Hunger[i] - 0.25f);
                a.Stress[i] = Math.Max(0f, a.Stress[i] - 0.1f);
                fed++;
            }
        }

        private bool First(int bit)
        {
            if ((Firsts & (1 << bit)) != 0) return false;
            Firsts |= (ushort)(1 << bit);
            return true;
        }

        // ------------------------------------------------------------------ style

        /// <summary>A colony's style, made up the first time it is needed: one clear favourite, and a colour of its own.</summary>
        public ColonyStyle StyleOf(World w, byte species, SeededRandom rng)
        {
            var s = Styles[species < Styles.Length ? species : 0];
            if (s.Known) return s;
            s.Known = true;
            s.Hue = rng.NextFloat();
            s.Richness = rng.Range(0.35f, 0.9f);
            for (int k = 0; k < Forms; k++) s.Taste[k] = rng.Range(0.05f, 0.35f);
            for (int k = 0; k < Wearables; k++) s.Dress[k] = rng.Range(0.05f, 0.35f);
            s.Taste[rng.Range(0, Forms)] = 1f;
            s.Dress[rng.Range(0, Wearables)] = 1f;
            return s;
        }

        /// <summary>Every new piece copies the last ones with small mistakes, leaning towards what is encouraged.</summary>
        private static void Drift(World w, ColonyStyle s, SeededRandom rng)
        {
            float wild = w.Build.Awakened(w, BuildSchool.Chaos) ? 3f : 1f;
            if (s.WantForm > 0) Lean(s.Taste, s.WantForm - 1, EncouragePull);
            if (s.WantColour > 0) s.Hue = Toward(s.Hue, ColourHues[s.WantColour - 1], EncouragePull);
            s.Hue = Wrap(s.Hue + wild * rng.Range(-0.02f, 0.02f));
            s.Richness = TerrainGrid.Clamp(s.Richness + wild * rng.Range(-0.05f, 0.05f), 0.2f, 1f);
            for (int k = 0; k < Forms; k++) s.Taste[k] = TerrainGrid.Clamp(s.Taste[k] + wild * rng.Range(-0.04f, 0.04f), 0.02f, 1f);
        }

        /// <summary>Moves one liking up and the others down.</summary>
        private static void Lean(float[] v, int to, float pull)
        {
            for (int k = 0; k < v.Length; k++) v[k] += ((k == to ? 1f : 0.05f) - v[k]) * pull;
        }

        private static int Choose(float[] v, SeededRandom rng)
        {
            float sum = 0f;
            foreach (float x in v) sum += x;
            float r = rng.NextFloat() * sum;
            for (int k = 0; k < v.Length; k++) { r -= v[k]; if (r < 0f) return k; }
            return v.Length - 1;
        }

        private static float Wrap(float h) => h - (float)Math.Floor(h);

        /// <summary>The short way round the colour wheel, -0.5 to 0.5.</summary>
        private static float HueStep(float from, float to)
        {
            float d = Wrap(to - from);
            return d > 0.5f ? d - 1f : d;
        }

        private static float Toward(float hue, float to, float pull) => Wrap(hue + HueStep(hue, to) * pull);

        /// <summary>The nearest colour name.</summary>
        public static string ColourName(float hue)
        {
            int best = 0;
            for (int k = 1; k < ColourHues.Length; k++)
                if (Math.Abs(HueStep(hue, ColourHues[k])) < Math.Abs(HueStep(hue, ColourHues[best]))) best = k;
            return ColourNames[best];
        }

        // What each thing is made of, before the colony stains it.
        private static readonly V3[] ArtBase =
        {
            new V3(0.62f, 0.6f, 0.57f), new V3(0.66f, 0.63f, 0.58f), new V3(0.9f, 0.85f, 0.76f), new V3(0.5f, 0.58f, 0.3f), new V3(0.55f, 0.44f, 0.3f),
        };
        private static readonly V3[] WearBase =
        {
            new V3(0.42f, 0.55f, 0.24f), new V3(0.36f, 0.48f, 0.2f), new V3(0.9f, 0.82f, 0.8f), new V3(0.92f, 0.87f, 0.78f),
        };

        public static void ArtColour(ArtForm f, float hue, float richness, out byte r, out byte g, out byte b) =>
            Stain(ArtBase[(int)f], hue, 0.2f + 0.35f * richness, out r, out g, out b);

        public static void WearColour(Wearable wear, float hue, float richness, out byte r, out byte g, out byte b) =>
            Stain(WearBase[(int)wear - 1], hue, 0.3f + 0.45f * richness, out r, out g, out b);

        /// <summary>Natural dye: the material's own colour mixed with a soft shade of the hue.</summary>
        private static void Stain(V3 raw, float hue, float much, out byte r, out byte g, out byte b)
        {
            float h = Wrap(hue) * 6f;
            V3 Pure(float n)
            {
                float Channel(float k) { float x = (n + k) % 6f; return TerrainGrid.Clamp(Math.Abs(x - 3f) - 1f, 0f, 1f); }
                return new V3(Channel(0f), Channel(4f), Channel(2f));
            }
            var pure = Pure(h);
            var dye = new V3(0.28f, 0.28f, 0.28f) + pure * 0.52f;
            var c = raw * (1f - much) + dye * much;
            byte B(float v) => (byte)Math.Round(255f * TerrainGrid.Clamp(v, 0f, 1f));
            r = B(c.X); g = B(c.Y); b = B(c.Z);
        }

        // ------------------------------------------------------------------ fashion shows

        public static string ThemeName(ShowTheme t)
        {
            switch (t)
            {
                case ShowTheme.MatchingSet: return "Matching set";
                case ShowTheme.OneOfEach: return "One of each";
                case ShowTheme.OneColour: return "One colour";
                case ShowTheme.Rainbow: return "Rainbow";
                case ShowTheme.AllCorners: return "From all corners";
                default: return "Wild ones";
            }
        }

        public static string ThemeText(ShowTheme t)
        {
            switch (t)
            {
                case ShowTheme.MatchingSet: return "All four wear the same kind of thing.";
                case ShowTheme.OneOfEach: return "Four different kinds of outfit.";
                case ShowTheme.OneColour: return "All four outfits in close to the same colour.";
                case ShowTheme.Rainbow: return "Four outfits as far apart in colour as you can find.";
                case ShowTheme.AllCorners: return "Four frogs of different species.";
                default: return "Frogs with a visible mutation, besides the Spark.";
            }
        }

        /// <summary>Why a frog can't be a model, or "" if it can.</summary>
        public string ModelProblem(World w, int frogId) =>
            !CanWear(w, frogId) ? "Only grown frogs with the Spark take part."
            : !Dressed.ContainsKey(frogId) ? "It has nothing to wear yet. Order it an outfit." : "";

        public bool StartShow(World w, ShowTheme theme, List<int> models, float x, float z, out string why)
        {
            why = "";
            if (!Active(w)) why = "The frogs don't dress up yet.";
            else if (ShowOn) why = "A show is already on.";
            else if (Cooldown > 0f) why = "The frogs need a rest after the last show.";
            else if (Array.IndexOf(Offers, (byte)theme) < 0) why = "That theme isn't on offer.";
            else if (models.Count != Models || new HashSet<int>(models).Count != Models) why = "Pick four frogs.";
            else foreach (int id in models) if ((why = ModelProblem(w, id)).Length > 0) break;
            if (why.Length > 0) return false;
            if (!FindStage(w, ref x, ref z)) { why = "There is no dry ground wide enough there. Look at another spot."; return false; }
            if (Job != null) Job = null;
            Lineup.AddRange(models);
            Theme = theme;
            ShowX = x; ShowZ = z;
            ShowLeft = ShowSeconds;
            InPlace = 0f;
            LastShow = null;
            w.Moments.Ping(w, HighlightKind.FashionShow, "A frog fashion show: " + ThemeName(theme).ToLowerInvariant(), x, z);
            return true;
        }

        /// <summary>The nearest spot to (x, z) where all four places in the row are dry and inside the tank.</summary>
        private static bool FindStage(World w, ref float x, ref float z)
        {
            var t = w.Terrain;
            for (int ring = 0; ring <= 12; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 12); k++)
                {
                    float ang = k * (float)Math.PI / 6f, r = ring * 0.4f;
                    float cx = x + (float)Math.Cos(ang) * r, cz = z + (float)Math.Sin(ang) * r;
                    bool ok = true;
                    for (int m = 0; m < Models && ok; m++)
                    {
                        float px = cx + PlaceOffset(m);
                        ok = Math.Abs(px) < t.HalfSizeX - 0.2f && Math.Abs(cz) < t.HalfSizeZ - 0.3f && !t.IsWater(px, cz);
                    }
                    if (!ok) continue;
                    x = cx; z = cz;
                    return true;
                }
            return false;
        }

        private static float PlaceOffset(int k) => (k - (Models - 1) * 0.5f) * ModelGap;

        private void StepShow(World w, float dt)
        {
            var a = w.Agents;
            ShowLeft -= dt;
            if (ShowLeft < ShowSeconds - WalkInSeconds)
                for (int k = 0; k < Lineup.Count; k++)
                {
                    int i = a.IndexOf(Lineup[k]);
                    if (i < 0) continue;
                    float dx = a.PosX[i] - ShowX - PlaceOffset(k), dz = a.PosZ[i] - ShowZ;
                    if (dx * dx + dz * dz < 0.09f) InPlace += dt;
                }
            if (ShowLeft <= 0f) EndShow(w);
        }

        /// <summary>What a line-up would score now, without the walk (out of 80).</summary>
        public ShowScore Judge(World w, ShowTheme theme, List<int> models)
        {
            var a = w.Agents;
            var hues = new List<float>();
            var kinds = new HashSet<Wearable>();
            var species = new HashSet<byte>();
            var count = new int[Wearables + 1];
            int wild = 0, rare = 0, most = 0;
            foreach (int id in models)
            {
                int i = a.IndexOf(id);
                if (i < 0 || !Dressed.TryGetValue(id, out var o)) continue;
                hues.Add(o.Hue);
                kinds.Add(o.Wear);
                most = Math.Max(most, ++count[(int)o.Wear]);
                species.Add(a.Species[i]);
                bool mutant = (a.Genes[i].Visible & ~(1 << (int)Mutation.Spark)) != 0;
                if (mutant) wild++;
                var record = w.Moments.Find(id);
                if (mutant || Morphs.ShowingCount(a.Genes[i].Morphs) > 0 || (record != null && record.IsStar)) rare++;
            }
            float share = 0f;
            if (hues.Count > 0)
                switch (theme)
                {
                    case ShowTheme.MatchingSet: share = (most - 1) / (Models - 1f); break;
                    case ShowTheme.OneOfEach: share = (kinds.Count - 1) / (Models - 1f); break;
                    case ShowTheme.AllCorners: share = (species.Count - 1) / (Models - 1f); break;
                    case ShowTheme.WildOnes: share = wild / (float)Models; break;
                    case ShowTheme.OneColour: share = 1f - TerrainGrid.Clamp((Spread(hues) - 0.1f) / 0.4f, 0f, 1f); break;
                    case ShowTheme.Rainbow: share = TerrainGrid.Clamp(Spread(hues) / 0.65f, 0f, 1f); break;
                }
            share *= hues.Count / (float)Models;
            return new ShowScore { Theme = (int)Math.Round(60f * share), Looks = Math.Min(20, 5 * rare + 2 * kinds.Count + 2 * species.Count) };
        }

        /// <summary>How much of the colour wheel the hues cover: 0 (all the same) to 0.75 (four spread evenly).</summary>
        private static float Spread(List<float> hues)
        {
            var h = new List<float>(hues);
            h.Sort();
            float gap = 1f - h[h.Count - 1] + h[0];
            for (int k = 1; k < h.Count; k++) gap = Math.Max(gap, h[k] - h[k - 1]);
            return 1f - gap;
        }

        public static int StarsFor(int score)
        {
            int stars = 0;
            while (stars < 3 && score >= StarsAt[stars]) stars++;
            return stars;
        }

        private void EndShow(World w)
        {
            var score = Judge(w, Theme, Lineup);
            score.Walk = (int)Math.Round(20f * TerrainGrid.Clamp(InPlace / (0.8f * Models * (ShowSeconds - WalkInSeconds)), 0f, 1f));
            LastShow = score;
            int stars = StarsFor(score.Total);
            Shows++;
            ShowStars += stars;
            Points += ShowPoints[stars];
            w.Goals.CountBonus(w);
            w.Goals.NoteShow(w, stars);
            if (stars >= RequestBoard.ShowStars) w.Requests.Note(w, RequestKind.FashionShow);
            // What wins is what everyone wants to wear next.
            if (stars > 0)
                foreach (int id in Lineup)
                {
                    int i = w.Agents.IndexOf(id);
                    if (i >= 0 && Dressed.TryGetValue(id, out var o)) Lean(StyleOf(w, w.Agents.Species[i], w.Random.Get("culture")).Dress, (int)o.Wear - 1, 0.12f);
                }
            string text = "The show is over: " + score.Total + " of 100, " + stars + (stars == 1 ? " star." : " stars.");
            if (stars > 0 && w.Economy.Enabled)
            {
                float money = RequestBoard.DailyReward(w) * ShowPay[stars] * (w.Build.Awakened(w, BuildSchool.Showroom) ? 1.5f : 1f);
                w.Economy.Earn(money);
                w.Economy.Reputation = Math.Min(100f, w.Economy.Reputation + stars);
                w.Build.AddXp(w, ShowXp[stars]);
                text += " +" + Economy.Format(money) + ".";
            }
            w.NewsAt(text, ShowX, ShowZ);
            Lineup.Clear();
            ShowLeft = 0f;
            Cooldown = ShowCooldown;
            if (w.Build.Awakened(w, BuildSchool.Funhouse))
            {
                Cooldown *= 0.5f;
                for (int i = 0; i < w.Agents.Count; i++) if (w.Agents.IsLandFrog(i)) w.Agents.Play[i] = Math.Max(w.Agents.Play[i], 0.9f);
            }
            NewThemes(w);
        }

        /// <summary>Three new themes, leaving out the ones this tank could not win.</summary>
        private void NewThemes(World w)
        {
            var a = w.Agents;
            var species = new HashSet<byte>();
            int wild = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (!Skilled(a, i)) continue;
                species.Add(a.Species[i]);
                if ((a.Genes[i].Visible & ~(1 << (int)Mutation.Spark)) != 0) wild++;
            }
            var pool = new List<byte>();
            for (byte t = 0; t < Themes; t++)
            {
                if (t == (byte)Theme) continue; // never the same one twice running
                if (t == (byte)ShowTheme.AllCorners && species.Count < 3) continue;
                if (t == (byte)ShowTheme.WildOnes && wild < 2) continue;
                pool.Add(t);
            }
            var rng = w.Random.Get("culture");
            for (int k = 0; k < Offers.Length; k++)
            {
                int n = rng.Range(0, pool.Count);
                Offers[k] = pool[n];
                pool.RemoveAt(n);
            }
        }

        // ------------------------------------------------------------------ where frogs should be

        /// <summary>Where a frog is wanted (making something, or in a show) and where it should look. False for everyone else.</summary>
        public bool PlaceFor(int frogId, out float x, out float z, out float lookX, out float lookZ)
        {
            x = z = lookX = lookZ = 0f;
            int k = Lineup.Count > 0 ? Lineup.IndexOf(frogId) : -1;
            if (k >= 0)
            {
                x = ShowX + PlaceOffset(k); z = ShowZ;
                lookX = x; lookZ = z - 5f; // towards the front glass
                return true;
            }
            if (Job == null || Job.Frog != frogId || Lineup.Count > 0) return false;
            x = Job.StandX; z = Job.StandZ;
            lookX = Job.X; lookZ = Job.Z;
            return true;
        }

        /// <summary>A little extra for visitors to look at (see <see cref="EconomySystem"/>).</summary>
        public float Appeal(World w)
        {
            float appeal = 0.75f * Math.Min(12, Dressed.Count) + (ShowOn ? 10f : 0f);
            if (Works.Count > 0 && w.Build.Awakened(w, BuildSchool.Showroom)) appeal += 1.5f * Math.Min(12, KeptCount);
            return appeal;
        }

        /// <summary>Pieces the player kept.</summary>
        public int KeptCount
        {
            get { int n = 0; foreach (var a in Works) if (a.Kept) n++; return n; }
        }

        /// <summary>How many different forms there are among the kept pieces.</summary>
        public int KeptForms(World w)
        {
            int bits = 0;
            foreach (var a in Works)
            {
                var p = a.Kept ? w.Parts.Find(a.PartId) : null;
                if (p != null && IsFrogMade(p.Kind)) bits |= 1 << ((int)p.Kind - (int)PartKind.PebbleStack);
            }
            return TankBuild.Bits((ulong)bits);
        }

        /// <summary>How close the pieces of a gallery stand to the one in the middle, in metres.</summary>
        public const float GalleryRadius = 4f;

        /// <summary>The most kept pieces standing together (within <see cref="GalleryRadius"/> of one of them).</summary>
        public int BiggestGallery(World w)
        {
            var kept = new List<PlacedPart>();
            foreach (var a in Works)
            {
                var p = a.Kept ? w.Parts.Find(a.PartId) : null;
                if (p != null) kept.Add(p);
            }
            int best = 0;
            foreach (var mid in kept)
            {
                int n = 0;
                foreach (var p in kept)
                    if ((p.X - mid.X) * (p.X - mid.X) + (p.Z - mid.Z) * (p.Z - mid.Z) <= GalleryRadius * GalleryRadius) n++;
                best = Math.Max(best, n);
            }
            return best;
        }

        /// <summary>Whether a frog in the tank wears this.</summary>
        public bool AnyoneWears(World w, Wearable wear)
        {
            foreach (var kv in Dressed) if (kv.Value.Wear == wear && w.Agents.IndexOf(kv.Key) >= 0) return true;
            return false;
        }

        /// <summary>Whether a frog-made piece of this form stands in the tank.</summary>
        public bool AnyPieceOf(World w, ArtForm form)
        {
            foreach (var a in Works) if (w.Parts.Find(a.PartId)?.Kind == KindOf(form)) return true;
            return false;
        }
    }

    /// <summary>Runs culture once a second (only does anything in stage 2 of an awakened tank).</summary>
    public sealed class CultureSystem : ISimSystem
    {
        public string Name => "Culture";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => world.Culture.Step(world, dt);
    }
}
