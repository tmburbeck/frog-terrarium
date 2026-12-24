using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What the frogs are letting go of. Never renumber: saves store it.</summary>
    public enum LettingGo : byte { Machines = 0, Bodies = 1, Data = 2, Nothing = 3 }

    /// <summary>Something that came apart into light a moment ago (for drawing only).</summary>
    public struct Fading
    {
        public float X, Z;
        public double Time;
    }

    /// <summary>
    /// The end of Alternative reality (stage 7, the last one). Some time after "The Long Pool" the frogs
    /// decide they are finished with things, and let go of them in order:
    ///
    /// * <b>Machines.</b> Everything they built comes apart, one piece at a time.
    /// * <b>Bodies.</b> One by one they turn into light. The first frog that woke goes last. A frog of
    ///   light needs nothing, never ages, has no young and gives off energy, so power costs less.
    /// * <b>Data.</b> Ages, names, sizes, counting: <see cref="Sheds"/> things the game can no longer
    ///   say about them.
    ///
    /// Then there is <see cref="LettingGo.Nothing"/> left. The tank stays like that for good, unless the
    /// player begins again: the game opens the tank as it was before it was awakened, or, without a copy
    /// of it, <see cref="World.EndAwakening"/> turns this one back into an ordinary tank.
    ///
    /// From here on the earlier stages are over (see <see cref="AwakeningState.Doing"/>). The player can ask
    /// the frogs to wait, or to go on without a pause. All randomness comes from the "beyond" stream.
    /// Saved from version 72.
    /// </summary>
    public sealed class BeyondState
    {
        /// <summary>Quiet seconds between the last far future card and this stage.</summary>
        public const float QuietSeconds = 90f;
        /// <summary>The machines and the bodies each take about this long in all, with a sensible gap between two.</summary>
        public const float MachineSeconds = 180f, BodySeconds = 240f, GapMin = 4f, GapMax = 20f, ShedGap = 25f;
        /// <summary>In the end, a frog that is new to the tank turns to light this soon after the last one did.</summary>
        public const float NewcomerGap = 8f;
        public const double FadeSeconds = 3.0;

        private static readonly string[] MachineLines =
        {
            "The stone tools were thanked, and put back where the stones live.", "A hut was folded up very small and forgotten on purpose.",
            "Somebody told the forge a joke, and it went out laughing.", "A well was given back to the rain.",
            "The dynamo stopped. The hum carried on without it.", "A lamp was switched off. They can see perfectly well by the dark.",
            "A computer was asked what it wanted to be. It is a pebble now.", "The thinking machine worked it all out, said \"oh\", and left.",
            "The dream stone woke up.",
        };
        private static readonly string[] BodyLines =
        {
            "{0} took off being a frog and hung it up by the pond.", "{0} is no longer matter. {0} says it doesn't matter.",
            "{0} stepped on the scales, and the scales apologised.", "{0} went looking for its legs and found it was everywhere instead.",
            "{0} is now a small amount of light with strong opinions about crickets.", "{0} blinked, and only the blink stayed.",
            "{0} hopped, and hasn't come down. There is no longer a down.",
        };
        private static readonly string[] ShedLines =
        {
            "The frogs have let go of their ages. They are all roughly a Tuesday.", "The frogs have let go of their sizes. One of them is bigger than the shop, and very polite about it.",
            "The frogs have let go of left and right. Nobody got lost.", "The frogs have let go of their names. Call one, and all of them come, from every direction.",
            "The frogs have let go of counting. There is one frog, or there are all of them.", "The last file on the frogs is empty. It hums a little.",
        };
        public static readonly string[] Shed = { "age", "size", "left and right", "names", "counting", "being written down" };
        public static int Sheds => ShedLines.Length;
        private static readonly string[] Answers =
        {
            "\"It's like being wet, but without the water, or the you.\"", "\"We were going to tell you the meaning of it all, but it is mostly crickets.\"",
            "\"We are in all places at once. The one by the heater is still the best.\"", "\"Time is a pond. You are standing in it with your shoes on.\"",
            "\"We forgave the heron. The heron doesn't know. It is a very good joke.\"", "\"You are thinking about lunch. So are we, now. Thank you.\"",
            "\"There is no glass. There never was. Please keep cleaning it.\"", "\"We looked for the edge of everything. It has moss on it.\"",
            "\"Yes.\"", "\"We know what you were going to ask. It's a lovely question. Don't ask it.\"",
            "\"We kept one thing. It is the sound of you tapping on the lid.\"", "\"Being nothing is easy. Being nothing on a Monday takes practice.\"",
        };

        public LettingGo Now;
        /// <summary>Quiet seconds left before the stage begins, and seconds until the next thing goes.</summary>
        public float Quiet = QuietSeconds, Timer = GapMax;
        /// <summary>The player asked them to wait.</summary>
        public bool Hold;
        /// <summary>Machines that came apart, and kinds of data let go of.</summary>
        public int Machines;
        public byte Forgotten;
        /// <summary>The frogs that are light, by id.</summary>
        public readonly SortedSet<int> Light = new SortedSet<int>();

        // Not saved.
        public readonly List<Fading> Fades = new List<Fading>();
        /// <summary>When each frog turned to light, for the ones that did since the tank was opened.</summary>
        private readonly Dictionary<int, double> _turned = new Dictionary<int, double>();
        /// <summary>What they last said to the player.</summary>
        public string Answer { get; private set; } = "";
        private int _lastAnswer = -1;

        public static bool Active(World w) => w.Awakening.On && w.Awakening.Stage >= AwakeningState.LastStage;
        public bool Blank => Now == LettingGo.Machines && Quiet == QuietSeconds && Light.Count == 0 && Machines == 0 && Forgotten == 0 && !Hold && Timer == GapMax;
        /// <summary>Everything has been let go of.</summary>
        public bool Free => Now == LettingGo.Nothing;
        public bool IsLight(int frogId) => Light.Count > 0 && Light.Contains(frogId);

        /// <summary>Seconds since a frog turned to light (a long time if it was before the tank was opened).</summary>
        public float SinceLight(World w, int frogId) => _turned.TryGetValue(frogId, out double t) ? (float)(w.SimTime - t) : 1000f;

        /// <summary>How much of the power bill is still to pay: frogs of light give off energy.</summary>
        public float PowerShare(World w)
        {
            if (Light.Count == 0) return 1f;
            if (Free) return 0f;
            int land = LandFrogs(w);
            return land == 0 ? 0f : 1f - Math.Min(1f, Light.Count / (float)land);
        }

        public static int LandFrogs(World w)
        {
            var a = w.Agents;
            int n = 0;
            for (int i = 0; i < a.Count; i++) if (a.IsLandFrog(i)) n++;
            return n;
        }

        public static int MachinesLeft(World w)
        {
            int n = 0;
            foreach (var p in w.Parts.All) if (TechState.IsFrogBuilt(p.Kind)) n++;
            return n;
        }

        /// <summary>How far along they are with what they are letting go of now, 0 to 1.</summary>
        public float Progress(World w)
        {
            switch (Now)
            {
                case LettingGo.Machines:
                    int left = MachinesLeft(w);
                    return left == 0 ? 1f : Machines / (float)(Machines + left);
                case LettingGo.Bodies: return 1f - PowerShare(w);
                case LettingGo.Data: return Forgotten / (float)Sheds;
                default: return 1f;
            }
        }

        /// <summary>Words about a frog with the letters that have been let go of rubbed out. The same words always lose the same letters first.</summary>
        public string Blur(string text)
        {
            if (Forgotten == 0) return text;
            var c = text.ToCharArray();
            for (int k = 0; k < c.Length; k++)
            {
                if (!char.IsLetterOrDigit(c[k])) continue;
                uint h = (uint)(k * 2654435761u + c[k] * 40503u);
                h ^= h >> 15;
                if (h % (uint)Sheds < Forgotten) c[k] = '\u00B7';
            }
            return new string(c);
        }

        // ------------------------------------------------------------------ the player

        /// <summary>Goes on with the next thing at once.</summary>
        public void GoOn()
        {
            Hold = false;
            Timer = 0f;
        }

        /// <summary>The player asks the frogs of light something. They always answer.</summary>
        public string Ask(World w)
        {
            if (Light.Count == 0) return Answer = "";
            int k = w.Random.Get("beyond").Range(0, Answers.Length - (_lastAnswer < 0 ? 0 : 1));
            if (_lastAnswer >= 0 && k >= _lastAnswer) k++; // never the same twice running
            _lastAnswer = k;
            return Answer = Answers[k];
        }

        // ------------------------------------------------------------------ once a second

        /// <summary>Whether it is time for the last stage: the far future's last card was read, and it has been quiet for a while.</summary>
        public bool Ready(World w, float dt)
        {
            if (!w.Awakening.Seen(AwakeningCard.Epilogue) || w.Awakening.Pending != 0) return false;
            Quiet -= dt;
            return Quiet <= 0f;
        }

        /// <summary>The stage begins: whatever the frogs were in the middle of no longer matters.</summary>
        public void Begin(World w)
        {
            Quiet = 0f;
            Timer = GapMax;
            w.Culture.Job = null;
            w.Culture.Order = null;
            w.Culture.Lineup.Clear();
            w.Factions.Meeting = null;
            foreach (var b in w.Factions.Bonds) b.Feud = false; // nobody can remember what it was about
            w.Language.FallSilent();
            w.Tech.Project = null;
            w.Future.Offers.Clear();
            w.Future.Chosen = 0;
            w.Future.LineFaction = 0;
            w.DropAwakeAsks();
        }

        public void Step(World w, float dt)
        {
            if (!Active(w)) return;
            Fades.RemoveAll(f => w.SimTime - f.Time > FadeSeconds);
            Light.RemoveWhere(id => w.Agents.IndexOf(id) < 0);
            if (Hold && !Free) return;
            Timer -= dt;
            if (Timer > 0f) return;
            var rng = w.Random.Get("beyond");
            switch (Now)
            {
                case LettingGo.Machines: NextMachine(w, rng); break;
                case LettingGo.Bodies: NextBody(w, rng); break;
                case LettingGo.Data: NextShed(w); break;
                default:
                    Timer = NewcomerGap;
                    int i = PickBody(w, rng, out _, out _);
                    if (i >= 0) Turn(w, i);
                    break;
            }
        }

        private static float Gap(float total, int count) => Math.Max(GapMin, Math.Min(GapMax, total / Math.Max(1, count)));

        private void MoveOn(LettingGo to, float gap)
        {
            Now = to;
            Timer = gap;
        }

        private void NextMachine(World w, SeededRandom rng)
        {
            PlacedPart pick = null;
            int n = 0;
            foreach (var p in w.Parts.All)
            {
                if (!TechState.IsFrogBuilt(p.Kind)) continue;
                n++;
                if (rng.Range(0, n) == 0) pick = p;
            }
            if (pick == null)
            {
                MoveOn(LettingGo.Bodies, GapMax);
                w.Awakening.Queue(AwakeningCard.BodiesGo);
                return;
            }
            Timer = Gap(MachineSeconds, Machines + n);
            Machines++;
            Fades.Add(new Fading { X = pick.X, Z = pick.Z, Time = w.SimTime });
            w.NewsAt(MachineLines[(int)TechState.InventionOf(pick.Kind)], pick.X, pick.Z);
            w.Parts.Remove(pick.Id);
        }

        /// <summary>
        /// The next frog to turn to light: frogs with the Spark first, and the first frog that woke last of
        /// all. Frogs on a ride or in a race are left to finish. -1 if there is none right now.
        /// </summary>
        private int PickBody(World w, SeededRandom rng, out int left, out bool busy)
        {
            var a = w.Agents;
            int pick = -1, best = -1, n = 0;
            left = 0; busy = false;
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i) || Light.Contains(a.Id[i])) continue;
                left++;
                if (a.RidePart[i] != 0 || a.Id[i] == w.Derby.RacingId) { busy = true; continue; }
                int rank = a.Id[i] == w.Awakening.FirstFrog ? 0 : AwakeningState.HasSpark(a, i) ? 2 : 1;
                if (rank < best) continue;
                if (rank > best) { best = rank; n = 0; }
                n++;
                if (rng.Range(0, n) == 0) pick = i;
            }
            // The first frog waits for the ones that are still busy, too.
            return best == 0 && left > 1 ? -1 : pick;
        }

        private void NextBody(World w, SeededRandom rng)
        {
            int i = PickBody(w, rng, out int left, out bool busy);
            if (i < 0)
            {
                if (busy) { Timer = GapMin; return; }
                MoveOn(LettingGo.Data, GapMax);
                w.Awakening.Queue(AwakeningCard.DataGoes);
                return;
            }
            var a = w.Agents;
            Timer = Gap(BodySeconds, left + Light.Count);
            string name = SpeciesCatalog.FrogName(a.Id[i]);
            string text = left == 1 ? name + " went last. Somebody had to hold the door."
                : string.Format(BodyLines[Light.Count % BodyLines.Length], name);
            w.NewsAt(text, a.PosX[i], a.PosZ[i]);
            if (Light.Count == 0 || left == 1)
                w.Moments.Ping(w, HighlightKind.FarFuture, left == 1 ? name + " turned to light, last of all" : name + " turned to light", a.PosX[i], a.PosZ[i], a.Id[i]);
            Turn(w, i);
        }

        private void Turn(World w, int i)
        {
            var a = w.Agents;
            int id = a.Id[i];
            Light.Add(id);
            _turned[id] = w.SimTime;
            Fades.Add(new Fading { X = a.PosX[i], Z = a.PosZ[i], Time = w.SimTime });
            w.Culture.Dressed.Remove(id); // the hat stays where it was, briefly
            a.MateId[i] = 0; a.Gravid[i] = 0f;
            a.HasHome[i] = false;
            a.Goal[i] = Goal.Wander; a.GoalTime[i] = 0f; a.TargetId[i] = 0; a.Timer[i] = 0f; a.Retreat[i] = 0f; a.Alarm[i] = 0f;
            Ease(a, i);
        }

        /// <summary>A frog of light needs nothing.</summary>
        public static void Ease(AgentStore a, int i)
        {
            a.Hunger[i] = a.Thirst[i] = a.Fatigue[i] = a.Stress[i] = a.Social[i] = a.Play[i] = 0f;
            a.Comfort[i] = 1f;
        }

        private void NextShed(World w)
        {
            w.Announce(ShedLines[Forgotten]);
            Forgotten++;
            Timer = ShedGap;
            if (Forgotten < Sheds) return;
            MoveOn(LettingGo.Nothing, NewcomerGap);
            w.Awakening.Queue(AwakeningCard.Free);
            w.Moments.Ping(w, HighlightKind.FarFuture, "The frogs are free", 0f, 0f);
        }
    }

    /// <summary>Runs the last stage once a second (only does anything in stage 7 of an awakened tank).</summary>
    public sealed class BeyondSystem : ISimSystem
    {
        public string Name => "Beyond";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => world.Beyond.Step(world, dt);
    }
}
