using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The agents' decision making, 10 times per second. For every agent:
    /// 1. the utility picker chooses a goal (eat, drink, sleep, find a comfier spot, wander, flee);
    /// 2. that goal's behaviour tree decides what to do this tick, usually by setting a velocity
    ///    that MovementSystem then follows.
    ///
    /// Frogs are sit-and-wait hunters: they hop toward insects they can sense, then creep the last
    /// stretch slowly, because crickets only notice a frog that moves fast. Crickets wander and run
    /// from fast-moving frogs.
    ///
    /// Females carrying eggs head for water to lay them. Juveniles move away from crowded spots to
    /// find room of their own. A frog whose stress reaches breaking point heads for the nearest tank
    /// wall and tries to climb out; if its stress falls again before it makes it, it gives up.
    /// Tadpoles swim about in the water; eggs just sit there.
    ///
    /// Social life: frogs of sociable species that feel lonely go and find their own kind. Adult
    /// males of territorial species potter about inside their own patch and chase off rival males
    /// of their species; the two wrestle, and the loser backs off for a few seconds. Froglets and
    /// juveniles keep clear of big frogs of other species, which might eat them.
    ///
    /// Play: a bored frog walks to a playground piece (a slide, staircase, tunnel, lift or teleporter) and
    /// rides it. Bold frogs are keener; shy ones skip pieces that are busy. While a frog rides, its
    /// brain rests and MovementSystem carries it along the piece (see Playground).
    ///
    /// Weather and body: frogs and crickets are cold-blooded, so they move, aim and hunt more slowly
    /// when cold; a frog far too cold for its species goes torpid and sits still, and one that is
    /// overheating goes to soak in water. In its resting hours (daytime for a night frog, night for
    /// fire-bellied toads) a frog naps much of the time; crickets hide in cover by day (see Physiology).
    ///
    /// To save time in a big tank, agents far from where the player is looking only think on one
    /// tick in three (they keep doing what they were doing in between).
    /// </summary>
    public sealed class BrainSystem : ISimSystem
    {
        public const int Rate = 10;
        /// <summary>A frog moving slower than this does not scare crickets.</summary>
        public const float StealthSpeed = 0.4f;
        /// <summary>Frogs creep within this distance of their prey.</summary>
        public const float CreepDistance = 1.4f;
        public const float StrikeSuccess = 0.75f;
        /// <summary>Seconds a frog spends at the wall before each attempt to climb out.</summary>
        public const float ClimbSeconds = 8f;
        /// <summary>Chance that each climbing attempt succeeds.</summary>
        public const float ClimbSuccess = 0.35f;
        /// <summary>An escaping frog gives up once its stress has fallen to this.</summary>
        public const float CalmDownStress = 0.8f;
        /// <summary>A lonely frog looks for its own kind within this distance (metres).</summary>
        public const float CompanySearchRadius = 8f;
        /// <summary>A territory owner notices a rival within this distance of himself.</summary>
        public const float RivalSightRadius = 3f;
        /// <summary>Seconds a frog that lost a dispute keeps away.</summary>
        public const float RetreatSeconds = 6f;
        /// <summary>Stress a frog gains from losing a dispute.</summary>
        public const float DefeatStress = 0.1f;
        /// <summary>Young frogs keep away from big frogs of other species within this distance.</summary>
        public const float BigFrogFear = 1f;
        /// <summary>A frog this cold for its species just sits still (torpor); this score beats everything but escaping.</summary>
        public const float TorporScore = 1.2f;
        /// <summary>An overheating frog wants to soak in water at least this much.</summary>
        public const float CoolOffScore = 1f;
        /// <summary>A wandering frog stays where it is rather than walk to a spot this much less comfortable (see MicroClimate).</summary>
        public const float StayInGoodPocket = 0.12f;
        /// <summary>In its resting hours, a frog this tired settles down for a nap...</summary>
        public const float RestNapFrom = 0.12f;
        /// <summary>...with this much keenness (at full rest time)...</summary>
        public const float RestNapScore = 0.35f;
        /// <summary>...and dozes on for up to this many seconds after it is rested.</summary>
        public const float NapSeconds = 45f;
        /// <summary>A fully stressed frog looking for a better spot counts cover as worth this much extra comfort.</summary>
        public const float HideWhenStressed = 0.2f;
        /// <summary>Far from where the player is looking, agents think on only one brain tick in this many.</summary>
        public const int FarThinkEvery = 3;

        public string Name => "Brain";
        public int TicksPerSecond => Rate;

        public SpatialHash Hash { get; } = new SpatialHash();
        public UtilityGoalPicker FrogPicker { get; }
        public UtilityGoalPicker InsectPicker { get; }
        public UtilityGoalPicker TadpolePicker { get; }

        private readonly Dictionary<Goal, BtNode> _frogTrees = new Dictionary<Goal, BtNode>();
        private readonly Dictionary<Goal, BtNode> _insectTrees = new Dictionary<Goal, BtNode>();
        private readonly Dictionary<Goal, BtNode> _tadpoleTrees = new Dictionary<Goal, BtNode>();
        private readonly AgentContext _ctx = new AgentContext();
        private readonly Dictionary<int, int> _indexOfId = new Dictionary<int, int>();
        private readonly List<float> _waterX = new List<float>(), _waterZ = new List<float>();
        private int _waterTerrainVersion = -1, _waterPartsVersion = -1;
        private World _waterWorld;
        private bool[] _removed = new bool[0];

        /// <summary>Insects eaten since the simulation started (handy for tests and the overlay).</summary>
        public int InsectsEaten { get; private set; }
        /// <summary>Snaps at fruit flies that caught some, since the simulation started (Phase 8 part 7).</summary>
        public int FlySnaps { get; private set; }
        /// <summary>A frog's target id while it hunts a swarm of fruit flies (see <see cref="FruitFlies"/>).</summary>
        public const int FlyPatch = -5;
        /// <summary>A cricket tucked into cover by day is only noticed this close (metres).</summary>
        public const float HiddenSense = 0.5f;
        private float _hunterX, _hunterZ;
        private Func<AgentStore, int, bool> _seenPrey;
        /// <summary>Frogs that climbed out since the simulation started.</summary>
        public int Escapes { get; private set; }
        /// <summary>Territorial disputes since the simulation started.</summary>
        public int Disputes { get; private set; }
        /// <summary>Disputes the intruder won, taking over the territory.</summary>
        public int Takeovers { get; private set; }
        /// <summary>Agents that skipped thinking on the last tick because they were far from the player's view.</summary>
        public int FarAgents { get; private set; }

        private int _tick;
        private readonly Func<AgentStore, int, bool> _rival, _company, _bigOtherFrog;
        private byte _wantSpecies;
        private float _wantBiggerThan;

        public BrainSystem()
        {
            _ctx.IndexOfId = id => _indexOfId.TryGetValue(id, out int idx) ? idx : -1;
            _ctx.WaterPointsX = _waterX;
            _ctx.WaterPointsZ = _waterZ;
            _rival = (s, j) => s.Stage[j] == LifeStage.Adult && s.Sex[j] == Sex.Male && s.Species[j] == _wantSpecies && s.Retreat[j] <= 0f
                && s.RidePart[j] == 0; // a frog busy playing (in the band, at a table, on a slide) is left alone
            _company = (s, j) => s.Stage[j] >= LifeStage.Froglet && s.Species[j] == _wantSpecies;
            _seenPrey = (s, j) => !HiddenInCover(s, j)
                || (s.PosX[j] - _hunterX) * (s.PosX[j] - _hunterX) + (s.PosZ[j] - _hunterZ) * (s.PosZ[j] - _hunterZ) <= HiddenSense * HiddenSense;
            _bigOtherFrog = (s, j) => s.Stage[j] >= LifeStage.Adult && s.Species[j] != _wantSpecies && BodySize(s, j) > _wantBiggerThan;

            FrogPicker = new UtilityGoalPicker()
                .Add(Goal.Eat, ScoreEat)
                .Add(Goal.Drink, ScoreDrink)
                .Add(Goal.Sleep, ScoreSleep)
                .Add(Goal.SeekComfort, ScoreComfort)
                .Add(Goal.LayEggs, ScoreLayEggs)
                .Add(Goal.Disperse, ScoreDisperse)
                .Add(Goal.Escape, ScoreEscape)
                .Add(Goal.Socialise, ScoreSocialise)
                .Add(Goal.Defend, ScoreDefend)
                .Add(Goal.Retreat, ScoreRetreat)
                .Add(Goal.Flee, ScoreFrogFlee)
                .Add(Goal.Play, ScorePlay)
                .Add(Goal.Hide, ScoreHide)
                .Add(Goal.Wander, ScoreWander);
            InsectPicker = new UtilityGoalPicker { MinCommitSeconds = 0.5f }
                .Add(Goal.Flee, ScoreFlee)
                .Add(Goal.Wander, c => 0.2f);
            TadpolePicker = new UtilityGoalPicker()
                .Add(Goal.Wander, c => 0.2f);
            BuildTrees();
        }

        /// <summary>Prepares the context for one agent outside a tick (used by the inspector to show scores).</summary>
        public AgentContext ContextFor(World world, int index)
        {
            _ctx.World = world;
            _ctx.Agents = world.Agents;
            _ctx.Index = index;
            _ctx.Dt = 1f / Rate;
            _ctx.Hash = Hash;
            if (_removed.Length < world.Agents.Count) _removed = new bool[world.Agents.Capacity];
            _ctx.Removed = _removed;
            return _ctx;
        }

        public void Tick(World world, float dt)
        {
            var a = world.Agents;
            Hash.Build(a, world.HalfSizeX, world.HalfSizeZ);
            _indexOfId.Clear();
            for (int i = 0; i < a.Count; i++) _indexOfId[a.Id[i]] = i;
            RefreshWaterPoints(world);
            if (_removed.Length < a.Capacity) _removed = new bool[a.Capacity];
            Array.Clear(_removed, 0, a.Count);

            _ctx.World = world;
            _ctx.Agents = a;
            _ctx.Dt = dt;
            _ctx.Random = world.Random.Get(Name);
            _ctx.Hash = Hash;
            _ctx.Removed = _removed;

            CountRiders(world);
            PlanNightCircle(world);
            StartleFrogs(world);
            News.Update(world);
            _tick++;
            bool lod = world.HasFocus;
            float fx = world.FocusX, fz = world.FocusZ, fr2 = world.FocusRadius * world.FocusRadius;
            int far = 0;

            int count = a.Count, racing = world.Derby.RacingId;
            for (int i = 0; i < count; i++)
            {
                if (_removed[i]) continue;
                if (racing != 0 && a.Id[i] == racing) continue; // in a race: the derby moves it
                _ctx.Index = i;
                if (a.Cooldown[i] > 0f) a.Cooldown[i] -= dt;
                if (a.Timer[i] > 0f) a.Timer[i] -= dt;
                if (a.Retreat[i] > 0f) a.Retreat[i] -= dt;
                if (a.Alarm[i] > 0f) a.Alarm[i] -= dt;
                if (a.RidePart[i] != 0)
                {
                    // On a playground ride: nothing to decide until it lands.
                    a.GoalTime[i] += dt;
                    continue;
                }

                if (lod && (_tick + a.Id[i]) % FarThinkEvery != 0)
                {
                    float dx = a.PosX[i] - fx, dz = a.PosZ[i] - fz;
                    if (dx * dx + dz * dz > fr2)
                    {
                        // Out of view: keep doing the same thing and think again on a later tick.
                        far++;
                        a.GoalTime[i] += dt;
                        StopIfArriving(a, i, dt);
                        continue;
                    }
                }

                if (a.Kind[i] == AgentKind.Frog && a.Stage[i] == LifeStage.Egg)
                {
                    a.Goal[i] = Goal.Idle;
                    a.VelX[i] = 0f; a.VelZ[i] = 0f;
                    continue;
                }
                var picker = PickerFor(a, i);
                bool light = a.Kind[i] == AgentKind.Frog && world.Beyond.IsLight(a.Id[i]);
                var goal = light ? Goal.Wander : picker.Pick(_ctx); // a frog of light only drifts about
                if (goal != a.Goal[i])
                {
                    a.Goal[i] = goal;
                    a.GoalTime[i] = 0f;
                    a.TargetId[i] = 0;
                    a.Timer[i] = 0f;
                }
                a.GoalTime[i] += dt;
                var trees = picker == FrogPicker ? _frogTrees : picker == TadpolePicker ? _tadpoleTrees : _insectTrees;
                // Cold-blooded: how warm the animal is sets how fast it can go (see Physiology).
                _pace = PaceOf(world, a, i);
                if (trees.TryGetValue(goal, out var tree)) tree.Tick(_ctx);
                else Stop(a, i);
                _pace = 1f;
            }

            for (int i = count - 1; i >= 0; i--)
                if (_removed[i]) a.RemoveAt(i);
            FarAgents = far;
        }

        /// <summary>
        /// For an agent that is skipping a think: stops it at its target instead of walking past,
        /// since nothing will steer it until it next thinks.
        /// </summary>
        private static void StopIfArriving(AgentStore a, int i, float dt)
        {
            float v2 = a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i];
            if (v2 < 1e-6f) return;
            float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
            float step = (float)Math.Sqrt(v2) * dt;
            if (dx * dx + dz * dz <= step * step) Stop(a, i);
        }

        /// <summary>The goal picker that applies to this agent (frog, tadpole or insect).</summary>
        public UtilityGoalPicker PickerFor(AgentStore a, int i)
        {
            if (a.Kind[i] == AgentKind.Insect) return InsectPicker;
            return a.Stage[i] <= LifeStage.Tadpole ? TadpolePicker : FrogPicker;
        }

        private void RefreshWaterPoints(World world)
        {
            if (world == _waterWorld && world.Terrain.Version == _waterTerrainVersion && world.Parts.Version == _waterPartsVersion) return;
            _waterWorld = world;
            _waterTerrainVersion = world.Terrain.Version;
            _waterPartsVersion = world.Parts.Version;
            _waterX.Clear();
            _waterZ.Clear();
            var t = world.Terrain;
            // Sample every other terrain point: plenty for finding the nearest pool. Prefer spots a
            // little way in from the shore, so a frog that stops just short still ends up in the water.
            // Water under a bridge or boardwalk is out of reach from the deck, so it only counts (the last
            // two passes) when there is no other water.
            for (int pass = 0; pass < 4 && _waterX.Count == 0; pass++)
            {
                float minDepth = pass % 2 == 0 ? 0.1f : 0.02f;
                _ctx.AllWaterCovered = pass >= 2;
                for (int pz = 0; pz <= t.CellsZ; pz += 2)
                    for (int px = 0; px <= t.CellsX; px += 2)
                    {
                        float x = t.PointX(px), z = t.PointZ(pz);
                        if (t.WaterDepthAt(x, z) > minDepth && (pass >= 2 || MovementSystem.InWater(world, x, z))) { _waterX.Add(x); _waterZ.Add(z); }
                    }
            }
        }

        // ---------------------------------------------------------------- scores

        private static float Curve(float need, float threshold, float weight)
        {
            if (need < threshold) return 0f;
            return weight * (float)Math.Pow(need, 1.3);
        }

        private static float ScoreEat(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            float s = Curve(a.Hunger[i], 0.2f, 1.1f);
            // In the rain frogs go on a feeding spree, even when only a little hungry.
            if (a.Hunger[i] > 0.15f && s < Rain.HuntScore)
            {
                float rain = Rain.At(c.World, a.PosX[i], a.PosZ[i]);
                if (rain > 0.5f && Rain.HuntScore * rain > s) s = Rain.HuntScore * rain;
            }
            // Keep eating until properly full, not just until the urge drops.
            if (a.Goal[i] == Goal.Eat && a.Hunger[i] > 0.1f && s < 0.4f) s = 0.4f;
            // A stressed frog goes off its food (stress hormones suppress feeding).
            return s * StressAppetite(a.Stress[i]);
        }

        private static float ScoreDrink(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            float s = Curve(a.Thirst[i], 0.2f, 1.2f);
            // Overheating: frogs can't sweat or pant, so they go and soak in water to cool down.
            if (s < CoolOffScore && c.WaterPointsX.Count > 0 && IsOverheated(c.World, a, i)) s = CoolOffScore;
            if (a.Goal[i] == Goal.Drink && a.Thirst[i] > 0.05f && s < 0.4f) s = 0.4f;
            return s;
        }

        /// <summary>Nothing better to do; a frog that is making something, in a fashion show or at a faction meeting wants to get on with it.</summary>
        private static float ScoreWander(AgentContext c) =>
            c.World.CalledTo(c.Agents.Id[c.Index], out _, out _, out _, out _) ? CalledScore : 0.15f;

        /// <summary>Beats play, company and a nap, but not real hunger, thirst or fright.</summary>
        public const float CalledScore = 0.62f;

        private static float ScoreSleep(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            var sp = Sp(c);
            // Too cold to do anything: the frog shuts down where it is until it warms up.
            if (IsTorpid(c.World, a, i)) return TorporScore;
            float f = a.Fatigue[i];
            float rest = Physiology.RestTime(c.World, sp);
            // Rain brings frogs out, even in their resting hours.
            if (rest > 0f) rest *= 1f - Rain.Wakes * Rain.At(c.World, a.PosX[i], a.PosZ[i]);
            if (a.Goal[i] == Goal.Sleep)
            {
                if (f > 0.02f) return 0.6f; // stay asleep unless something is urgent
                // In its resting hours it dozes on for a while, unless it is getting hungry or thirsty.
                if (rest > 0.5f && a.GoalTime[i] < NapSeconds * rest && a.Hunger[i] < 0.6f && a.Thirst[i] < 0.6f) return 0.6f;
            }
            // Its resting hours make it keen to settle down for a nap.
            if (rest > 0.5f && f > RestNapFrom) return RestNapScore * rest + 1.3f * f * f;
            return f < 0.3f ? 0f : 1.3f * f * f;
        }

        /// <summary>Share of its usual keenness to eat left to a frog this stressed: all of it up to 0.3 stress, down to 30% at full stress.</summary>
        public static float StressAppetite(float stress) =>
            stress <= StressOffFood ? 1f : 1f - 0.7f * Math.Min(1f, (stress - StressOffFood) / (1f - StressOffFood));

        /// <summary>Above this stress a frog starts to go off its food.</summary>
        public const float StressOffFood = 0.3f;

        /// <summary>A startled frog freezes (beating every need but escaping), then keeps to its refuge a while.</summary>
        private static float ScoreHide(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Alarm[i] > 0f) return 1.6f;
            if (a.Goal[i] == Goal.Hide && a.GoalTime[i] < Alarm.HideSeconds) return 0.5f;
            return 0f;
        }

        // ---------------------------------------------------------------- habitat (part 4)

        /// <summary>The pieces put in lately, which curious frogs come to look at.</summary>
        public NewPieces News { get; } = new NewPieces();
        /// <summary>Times a frog went to look at a new piece since the simulation started.</summary>
        public int Investigations { get; private set; }
        /// <summary>Favourite spots given up because the keeper rebuilt them since the simulation started.</summary>
        public int SpotsLost { get; private set; }
        /// <summary>A wandering frog's target id while it goes to look at a new piece.</summary>
        public const int Exploring = -4;
        /// <summary>How keen a frog of middling boldness is to go and look at a new piece nearby, each time it picks somewhere to wander.</summary>
        public const float CuriousChance = 0.6f;

        /// <summary>True if the frog should walk to its favourite spot before it dozes. Forgets a spot that is no longer any good.</summary>
        private bool WantsHaunt(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (!a.HasHaunt[i] || a.GoalTime[i] > Haunts.WalkSeconds || a.Fatigue[i] > 0.95f || IsTorpid(c.World, a, i)) return false;
            float d2 = Haunts.DistanceSq(a, i);
            if (d2 <= Haunts.AtSpot * Haunts.AtSpot || d2 > Haunts.ReturnRange * Haunts.ReturnRange) return false;
            if (d2 < 1f && !Haunts.GoodRetreat(c.World, Sp(c), a.HauntX[i], a.HauntZ[i]))
            {
                // Its old retreat has gone (rebuilt, dug out or flooded): it gives up on it and settles here.
                a.HasHaunt[i] = false;
                SpotsLost++;
                return false;
            }
            return true;
        }

        private static BtStatus GoToHaunt(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            MoveToward(a, i, a.HauntX[i], a.HauntZ[i], Sp(c).TravelSpeed * Small(c));
            return BtStatus.Running;
        }

        /// <summary>Sleeps where it is. After a good nap on a good retreat, the frog makes this its favourite spot.</summary>
        private static BtStatus Doze(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            Stop(a, i);
            if (a.GoalTime[i] >= Haunts.AdoptAfter && a.Stage[i] >= LifeStage.Juvenile
                && (!a.HasHaunt[i] || Haunts.DistanceSq(a, i) > Haunts.ReturnRange * Haunts.ReturnRange)
                && Haunts.GoodRetreat(c.World, Sp(c), a.PosX[i], a.PosZ[i]))
            {
                a.HasHaunt[i] = true;
                a.HauntX[i] = a.PosX[i];
                a.HauntZ[i] = a.PosZ[i];
            }
            return BtStatus.Running;
        }

        /// <summary>
        /// Each time a wandering frog picks somewhere to go, it may go and look at a new piece nearby
        /// instead: bold frogs often, shy ones seldom. Only asks the dice when there is something new.
        /// </summary>
        private void MaybeInvestigate(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Timer[i] > 0f) return;
            if (a.TargetId[i] == Exploring) a.TargetId[i] = 0;
            if (News.Recent.Count == 0) return;
            int k = News.Nearest(a.PosX[i], a.PosZ[i], Haunts.NoticeRange);
            if (k < 0) return;
            var piece = News.Recent[k];
            float dx = piece.X - a.PosX[i], dz = piece.Z - a.PosZ[i];
            if (dx * dx + dz * dz < 0.7f * 0.7f) return; // already right by it
            if (!c.Random.Chance(CuriousChance * (0.2f + 1.6f * a.Genes[i].Boldness) * 0.5f)) return;
            var t = c.World.Terrain;
            float ang = c.Random.Range(0f, 2f * (float)Math.PI), r = c.Random.Range(0.3f, 0.55f);
            a.TargetX[i] = piece.X + (float)Math.Cos(ang) * r;
            a.TargetZ[i] = piece.Z + (float)Math.Sin(ang) * r;
            t.KeepInside(ref a.TargetX[i], ref a.TargetZ[i], 0.2f);
            a.Timer[i] = c.Random.Range(5f, 9f);
            a.TargetId[i] = Exploring;
            Investigations++;
        }

        /// <summary>Scares that startled a frog since the simulation started.</summary>
        public int Startles { get; private set; }

        /// <summary>Times a frog climbed up to walk along a wall since the simulation started.</summary>
        public int WallClimbs { get; private set; }
        private readonly WallPath _tryWall = new WallPath();

        /// <summary>A frog on its way to climb a wall: goes to the foot of the climb and starts up. False if it is not.</summary>
        private bool GoUpWall(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.TargetId[i] <= 0) return false;
            var wall = a.Timer[i] > 0f ? c.World.Parts.Find(a.TargetId[i]) : null;
            if (wall == null || !WallWalks.Takes(wall.Kind)) { a.TargetId[i] = 0; a.Timer[i] = 0f; return false; }
            if (DistanceToTargetSq(c) > WallWalks.StartDistance * WallWalks.StartDistance)
            {
                MoveToward(a, i, a.TargetX[i], a.TargetZ[i], Sp(c).WanderSpeed * Small(c));
                return true;
            }
            // Someone else just went up here, or the wall changed: never mind.
            if (Riders(wall.Id) > 0 || !_tryWall.Build(c.World, i, wall, a.TargetX[i], a.TargetZ[i])) { a.TargetId[i] = 0; a.Timer[i] = 0f; return false; }
            WallWalks.Start(c.World, i, wall);
            _riders[wall.Id] = 1;
            WallClimbs++;
            return true;
        }

        /// <summary>
        /// Each time a wandering frog picks somewhere to go, it may go and walk along the top of a wall
        /// nearby instead: tree frogs often, others now and then and only on walls low enough to jump
        /// onto. Only asks the dice when there is such a wall, so tanks without walls play as before.
        /// </summary>
        private bool MaybeWalkWall(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Timer[i] > 0f || a.TargetId[i] != 0 || a.Stage[i] < LifeStage.Juvenile || !a.IsLandFrog(i) || c.World.Beyond.IsLight(a.Id[i])) return false;
            int n = 0;
            foreach (var p in c.World.Parts.All) if (WallInReach(a, i, p)) n++;
            if (n == 0 || !c.Random.Chance(Playground.HasStickyFeet(a, i) ? WallWalks.ClimberLiking : WallWalks.Liking)) return false;
            int k = c.Random.Range(0, n);
            PlacedPart wall = null;
            foreach (var p in c.World.Parts.All) if (WallInReach(a, i, p) && k-- == 0) { wall = p; break; }
            if (wall == null || !WallWalks.Foot(c.World, wall, a.PosX[i], a.PosZ[i], out float x, out float z)
                || !_tryWall.Build(c.World, i, wall, x, z)) return false;
            float dx = x - a.PosX[i], dz = z - a.PosZ[i], speed = Sp(c).WanderSpeed * Small(c);
            a.TargetId[i] = wall.Id;
            a.TargetX[i] = x; a.TargetZ[i] = z;
            a.Timer[i] = 3f + 1.5f * (float)Math.Sqrt(dx * dx + dz * dz) / Math.Max(0.05f, speed);
            return GoUpWall(c);
        }

        private static bool WallInReach(AgentStore a, int i, PlacedPart p)
        {
            if (!WallWalks.Takes(p.Kind) || WallWalks.WalkHeight(p) > WallWalks.Reach(a, i)) return false;
            float dx = p.X - a.PosX[i], dz = p.Z - a.PosZ[i];
            return dx * dx + dz * dz <= WallWalks.NoticeRange * WallWalks.NoticeRange;
        }

        private readonly List<Disturbance> _spread = new List<Disturbance>();

        /// <summary>
        /// Looks at the sudden movements since the last tick (the keeper's tools and hand, and frogs
        /// bolting nearby) and startles the frogs they scare: they freeze, then hide (see <see cref="Alarm"/>).
        /// </summary>
        private void StartleFrogs(World world)
        {
            var list = world.Disturbances;
            if (list.Count == 0 && _spread.Count == 0) return;
            list.AddRange(_spread);
            _spread.Clear();
            var a = world.Agents;
            bool noStress = world.Has(SandboxRules.NoStress);
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i) || a.RidePart[i] != 0) continue;
                float worst = 0f;
                bool direct = false;
                foreach (var d in list)
                {
                    float e;
                    if (d.FrogId != 0) e = d.FrogId == a.Id[i] ? Alarm.Effect(a, i, d.Strength, 0f, d.Radius) : 0f;
                    else if (d.SpreadSpecies != 0 && d.SpreadSpecies != a.Species[i] + 1) e = 0f;
                    else
                    {
                        float dx = a.PosX[i] - d.X, dz = a.PosZ[i] - d.Z;
                        e = Alarm.Effect(a, i, d.Strength, (float)Math.Sqrt(dx * dx + dz * dz), d.Radius);
                    }
                    if (e > worst) { worst = e; direct = d.SpreadSpecies == 0; }
                }
                if (worst < Alarm.StartleAbove) continue;
                if (worst > 1f) worst = 1f;
                float freeze = Alarm.FreezeSeconds + Alarm.FreezeExtra * worst;
                if (SpeciesCatalog.FrogOf(a, i).Defence == Defence.PlayDead) freeze *= Alarm.PlayDeadLonger;
                if (a.Alarm[i] < freeze) a.Alarm[i] = freeze;
                if (a.Goal[i] == Goal.Hide && a.GoalTime[i] < Alarm.HideSeconds) continue; // already hiding: just freezes again
                a.Goal[i] = Goal.Hide;
                a.GoalTime[i] = 0f;
                a.TargetId[i] = 0;
                a.Timer[i] = 0f;
                Stop(a, i);
                if (!noStress) a.Stress[i] = Math.Min(1f, a.Stress[i] + Alarm.StartleStress * worst);
                a.Tame[i] = Math.Min(1f, a.Tame[i] + Alarm.Habituation * worst); // nothing bad came of it: a little more used to it
                Startles++;
                if (direct && worst > 0.5f && _spread.Count < 32)
                    _spread.Add(new Disturbance { X = a.PosX[i], Z = a.PosZ[i], Radius = Alarm.SpreadRadius, Strength = Alarm.SpreadStrength, SpreadSpecies = a.Species[i] + 1 });
            }
            list.Clear();
        }

        /// <summary>
        /// A startled frog: frozen still while the alarm lasts, then off to a refuge. Bombina toads
        /// dive into water if there is some close by; horned frogs stand their ground; other frogs slip
        /// under cover; with neither, it stays crouched where it is.
        /// </summary>
        private static BtStatus HideAway(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Alarm[i] > 0f) { Stop(a, i); return BtStatus.Running; }
            if (a.TargetId[i] == 0)
            {
                bool found = Alarm.ShowsBelly(Sp(c)) && NearestWater(c, 4f);
                if (!found) found = Sp(c).Defence != Defence.PuffUp && FindCover(c, 3f);
                a.TargetId[i] = found ? InCover : NoRefuge;
            }
            if (a.TargetId[i] != InCover) { Stop(a, i); return BtStatus.Running; }
            float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
            if (dx * dx + dz * dz < 0.01f) Stop(a, i);
            else MoveToward(a, i, a.TargetX[i], a.TargetZ[i], Sp(c).TravelSpeed * Small(c));
            return BtStatus.Running;
        }

        /// <summary>Sets the target to the nearest water within reach (or here, if already in it). True if found.</summary>
        private static bool NearestWater(AgentContext c, float reach)
        {
            var a = c.Agents; int i = c.Index;
            if (InWater(c)) { a.TargetX[i] = a.PosX[i]; a.TargetZ[i] = a.PosZ[i]; return true; }
            float best = reach * reach;
            bool found = false;
            for (int k = 0; k < c.WaterPointsX.Count; k++)
            {
                float dx = c.WaterPointsX[k] - a.PosX[i], dz = c.WaterPointsZ[k] - a.PosZ[i];
                float d2 = dx * dx + dz * dz;
                if (d2 < best) { best = d2; found = true; a.TargetX[i] = c.WaterPointsX[k]; a.TargetZ[i] = c.WaterPointsZ[k]; }
            }
            return found;
        }

        /// <summary>True when the spot the frog is on is so cold for it that it goes torpid.</summary>
        public static bool IsTorpid(World world, AgentStore a, int i)
        {
            if (world.Has(SandboxRules.PerfectClimate) || a.Kind[i] != AgentKind.Frog || a.Stage[i] <= LifeStage.Tadpole) return false;
            return Physiology.Torpid(SpeciesCatalog.FrogOf(a, i), a.Genes[i], MicroClimate.TemperatureOf(world, a, i));
        }

        /// <summary>True when the spot the frog is on is hot enough that it wants to cool off in water.</summary>
        public static bool IsOverheated(World world, AgentStore a, int i)
        {
            if (world.Has(SandboxRules.PerfectClimate) || a.Kind[i] != AgentKind.Frog || a.Stage[i] <= LifeStage.Tadpole) return false;
            return Physiology.Overheated(SpeciesCatalog.FrogOf(a, i), a.Genes[i], MicroClimate.TemperatureOf(world, a, i));
        }

        private static float ScoreComfort(AgentContext c)
        {
            float comfort = c.Agents.Comfort[c.Index];
            return comfort >= 0.85f ? 0f : (1f - comfort) * 0.9f;
        }

        private static float ScoreLayEggs(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            return a.MateId[i] != 0 ? 0.7f : 0f;
        }

        private static float ScoreEscape(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Stress[i] >= c.World.Build.EscapeAt) return 2f;
            if (a.Goal[i] == Goal.Escape && a.Stress[i] > System.Math.Min(CalmDownStress, c.World.Build.EscapeAt - 0.2f)) return 2f;
            return 0f;
        }

        private static float ScoreDisperse(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Stage[i] != LifeStage.Juvenile) return 0f;
            if (a.Goal[i] == Goal.Disperse && a.Timer[i] > 0f) return 0.3f; // keep going to the spot it picked
            int near = c.Hash.CountWithin(a, a.PosX[i], a.PosZ[i], 1.5f, AgentKind.Frog, i, SpatialHash.LandFrogs);
            return near >= 2 ? 0.3f : 0f;
        }

        private static float ScoreSocialise(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            float s = a.Social[i];
            if (a.Goal[i] == Goal.Socialise && s > 0.2f) return 0.25f; // keep going until properly settled in company
            return s > 0.5f ? 0.25f + 0.4f * (s - 0.5f) : 0f;
        }

        private float ScoreDefend(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (!a.HasHome[i] || a.Retreat[i] > 0f) return 0f;
            return FindRival(c) >= 0 ? 0.9f : 0f;
        }

        private static float ScoreRetreat(AgentContext c) => c.Agents.Retreat[c.Index] > 0f ? 1.5f : 0f;

        private float ScoreFrogFlee(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Stage[i] != LifeStage.Froglet && a.Stage[i] != LifeStage.Juvenile) return 0f;
            if (a.Goal[i] == Goal.Flee && a.GoalTime[i] < 1.5f) return 0.8f;
            return BigFrogNearby(c, BigFrogFear) >= 0 ? 1f : 0f;
        }

        /// <summary>
        /// A rival male of this frog's species inside his territory and close enough to notice, or -1.
        /// Keeps chasing the rival he already picked while it is still in the territory.
        /// </summary>
        private int FindRival(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            float radius = Sp(c).TerritoryRadius;
            if (a.Goal[i] == Goal.Defend && a.TargetId[i] > 0)
            {
                int t = c.IndexOfId(a.TargetId[i]);
                if (t >= 0 && !c.Removed[t] && a.Retreat[t] <= 0f && a.RidePart[t] == 0 && InTerritory(a, i, t, radius + 0.3f) && !BehindFence(c, i, t)) return t;
            }
            _wantSpecies = a.Species[i];
            int r = c.Hash.FindNearest(a, a.PosX[i], a.PosZ[i], RivalSightRadius, AgentKind.Frog, i, c.Removed, _rival);
            return r >= 0 && InTerritory(a, i, r, radius) && !BehindFence(c, i, r) ? r : -1;
        }

        /// <summary>A fence, hedge or wall between the owner's home and the other frog: that frog is next door, not an intruder.</summary>
        private static bool BehindFence(AgentContext c, int owner, int other)
        {
            var a = c.Agents;
            return c.World.Parts.FenceBetween(a.HomeX[owner], a.HomeZ[owner], a.PosX[other], a.PosZ[other]);
        }

        private static bool InTerritory(AgentStore a, int owner, int other, float radius)
        {
            float dx = a.PosX[other] - a.HomeX[owner], dz = a.PosZ[other] - a.HomeZ[owner];
            return dx * dx + dz * dz < radius * radius;
        }

        /// <summary>A grown frog of another species, bigger than this young frog, within the distance, or -1.</summary>
        private int BigFrogNearby(AgentContext c, float distance)
        {
            var a = c.Agents; int i = c.Index;
            _wantSpecies = a.Species[i];
            _wantBiggerThan = BodySize(a, i) * 1.3f;
            return c.Hash.FindNearest(a, a.PosX[i], a.PosZ[i], distance, AgentKind.Frog, i, c.Removed, _bigOtherFrog);
        }

        /// <summary>A frog's body length in metres, from its species, growth and size gene.</summary>
        public static float BodySize(AgentStore a, int i)
        {
            var sp = SpeciesCatalog.FrogOf(a, i);
            return sp.AdultSize * sp.SizeFraction(a.Growth[i]) * a.Genes[i].Size;
        }

        private static float ScoreFlee(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Goal[i] == Goal.Flee && a.GoalTime[i] < 1.5f) return 0.8f;
            return ThreateningFrog(c) >= 0 ? 1f : 0f;
        }

        /// <summary>Index of a fast-moving frog close enough to scare this insect, or -1.</summary>
        private static int ThreateningFrog(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            var sp = SpeciesCatalog.Insect;
            int f = c.Hash.FindNearest(a, a.PosX[i], a.PosZ[i], sp.FleeRadius, AgentKind.Frog, -1, null, SpatialHash.LandFrogs);
            if (f < 0) return -1;
            float v2 = a.VelX[f] * a.VelX[f] + a.VelZ[f] * a.VelZ[f];
            return v2 > StealthSpeed * StealthSpeed ? f : -1;
        }

        // ---------------------------------------------------------------- play

        private readonly Dictionary<int, int> _riders = new Dictionary<int, int>();
        private readonly Func<AgentStore, int, bool> _onLand = (s, j) => s.Stage[j] >= LifeStage.Froglet && s.RidePart[j] == 0;

        private void CountRiders(World world)
        {
            _riders.Clear();
            if (world.Parts.PlayPieces.Count == 0) return;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
                if (a.RidePart[i] != 0) _riders[a.RidePart[i]] = Riders(a.RidePart[i]) + 1;
        }

        private int Riders(int partId) => _riders.TryGetValue(partId, out int n) ? n : 0;

        private float ScorePlay(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (c.World.Parts.PlayPieces.Count == 0) return 0f;
            float bored = a.Play[i];
            bool going = a.Goal[i] == Goal.Play;
            if (bored < Playground.PlayAbove && !(going && bored > 0.1f))
            {
                // Not bored enough to look for a ride, but happy to join a band that is forming
                // or to give a waiting frog a game (enough to stop wandering about, not more).
                if (bored < Playground.JoinAbove || !AnyPiece(c, true)) return 0f;
                return 0.3f;
            }
            if (!AnyPiece(c, false)) return 0f;
            // Low priority: never more urgent than real needs. Bold frogs are keener.
            float s = 0.16f + 0.3f * Math.Max(0f, bored - Playground.PlayAbove) / (1f - Playground.PlayAbove);
            s *= 0.7f + 0.6f * a.Genes[i].Boldness;
            return going && s < 0.2f ? 0.2f : s;
        }

        /// <summary>
        /// The playground piece this frog wants to ride: the one it is already heading for, or else the
        /// best nearby piece with room. Each frog has its own favourites, and shy frogs skip busy pieces.
        /// </summary>
        /// <param name="onlyForming">Only bands that are forming and games with a frog waiting for an opponent.</param>
        private PlacedPart FindPiece(AgentContext c, bool onlyForming = false) => FindPiece(c, onlyForming, false);

        /// <summary>
        /// True if <see cref="FindPiece(AgentContext, bool)"/> would find a piece. Scoring only needs to
        /// know that, so it stops at the first piece that would do instead of weighing them all (most
        /// bored frogs end up doing something else, and they ask again every tick).
        /// </summary>
        private bool AnyPiece(AgentContext c, bool onlyForming) => FindPiece(c, onlyForming, true) != null;

        private PlacedPart FindPiece(AgentContext c, bool onlyForming, bool firstFound)
        {
            var a = c.Agents; int i = c.Index;
            var parts = c.World.Parts;
            if (a.Goal[i] == Goal.Play && a.TargetId[i] != 0)
            {
                var current = parts.Find(a.TargetId[i]);
                if (current != null && Playground.IsPiece(current.Kind) && Playground.Usable(parts, current)
                    && !(Playground.IsGathering(current.Kind) && Riders(current.Id) >= Playground.InfoOf(current.Kind).Capacity))
                    return current;
            }
            bool shy = a.Genes[i].Boldness < Playground.ShyBelow;
            PlacedPart best = null;
            float bestCost = float.MaxValue;
            float px = a.PosX[i], pz = a.PosZ[i];
            foreach (var p in parts.PlayPieces)
            {
                var info = Playground.InfoOf(p.Kind);
                if (onlyForming && !info.Gathering) continue;
                // Too far for even the furthest entry or spot of this piece: skip the exact sums.
                float reach = Playground.SearchRadius + Playground.EntryReach(p.Kind) * p.Scale;
                float cx = p.X - px, cz = p.Z - pz;
                if (cx * cx + cz * cz > reach * reach) continue;
                int riders = Riders(p.Id);
                if (riders >= info.Capacity || !Playground.Usable(parts, p)) continue;
                Playground.EntryFor(c.World, p, px, pz, riders, out float ex, out float ez);
                float dx = ex - a.PosX[i], dz = ez - a.PosZ[i];
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > Playground.SearchRadius) continue;
                if (shy && (riders > 0 || c.Hash.CountWithin(a, ex, ez, 1f, AgentKind.Frog, i, _onLand) >= 2)) continue;
                if (firstFound && !onlyForming) return p;
                float cost = d + Favourite(a.Id[i], p.Id) + 1.5f * riders;
                if (info.Gathering)
                {
                    // A band that is forming, or a frog waiting for an opponent, draws others in.
                    int waiting = GroupWaiting(parts, p);
                    if (onlyForming && waiting == 0) continue;
                    cost -= Playground.FormingPull * waiting + 1.5f * riders;
                }
                if (firstFound) return p;
                if (cost < bestCost) { bestCost = cost; best = p; }
            }
            return best;
        }

        /// <summary>Frogs already waiting in a gathering piece's group (the band on its stage, or the game).</summary>
        private int GroupWaiting(PartStore parts, PlacedPart p)
        {
            int stage = Playground.StageOf(parts, p);
            if (stage == 0) return Riders(p.Id);
            int n = 0;
            foreach (var q in parts.PlayPieces)
                if (q.OnPartId == stage && Playground.InfoOf(q.Kind).Band) n += Riders(q.Id);
            return n;
        }

        /// <summary>How much a frog likes a piece, as extra metres it would walk (0 to 3). Fixed for each frog and piece.</summary>
        public static float Favourite(int frogId, int partId)
        {
            uint h = (uint)frogId * 2654435761u ^ (uint)partId * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return 3f * (h % 1000u) / 1000f;
        }

        /// <summary>Walks to the chosen piece's entry and gets on when there is room; otherwise waits a turn.</summary>
        private BtStatus GoPlay(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            var p = FindPiece(c);
            if (p == null) { Stop(a, i); return BtStatus.Failure; }
            a.TargetId[i] = p.Id;
            Playground.EntryFor(c.World, p, a.PosX[i], a.PosZ[i], out float ex, out float ez);
            a.TargetX[i] = ex; a.TargetZ[i] = ez;
            if (!Playground.CanBoard(c.World.Parts, p, ex, ez, a.PosX[i], a.PosZ[i]))
            {
                MoveToward(a, i, ex, ez, Sp(c).TravelSpeed * Small(c));
                return BtStatus.Running;
            }
            bool liftAway = Playground.InfoOf(p.Kind).Elevator && !Playground.DoorsOpen(Playground.ElevatorPhase(c.World, p));
            if (!liftAway && Riders(p.Id) < Playground.InfoOf(p.Kind).Capacity)
            {
                Playground.StartRide(c.World, i, p);
                _riders[p.Id] = Riders(p.Id) + 1;
            }
            else Face(a, i, p.X, p.Z); // waiting for a turn (or for the lift to come back down)
            return BtStatus.Running;
        }

        // ---------------------------------------------------------------- Alternative reality: clever sparked frogs

        /// <summary>A night circle needs at least this many sparked grown frogs.</summary>
        public const int CircleMin = 3;
        /// <summary>How far ahead a sparked frog looks for crickets when none are in sight, in metres.</summary>
        public const float ThinkAhead = 5f;
        private bool _circle, _circleWas;
        private float _circleX, _circleZ, _circleR;
        private int _circleLeader, _circleCount;
        private readonly Dictionary<int, int> _circleSlot = new Dictionary<int, int>();

        /// <summary>
        /// At night in an awakened tank, the sparked grown frogs that are free gather in a ring, facing
        /// the first frog to wake (or the middle of the group). Worked out once per tick, so each frog
        /// only looks up its place. Uses no random numbers.
        /// </summary>
        private void PlanNightCircle(World world)
        {
            _circle = false;
            _circleSlot.Clear();
            var aw = world.Awakening;
            if (!aw.On || world.Night < NightFrom) { _circleWas = false; return; }
            var a = world.Agents;
            float sx = 0f, sz = 0f;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] < LifeStage.Juvenile || a.RidePart[i] != 0 || !AwakeningState.HasSpark(a, i)) continue;
                _circleSlot[a.Id[i]] = n++;
                sx += a.PosX[i]; sz += a.PosZ[i];
            }
            if (n < CircleMin) { _circleSlot.Clear(); _circleWas = false; return; }
            _circleLeader = 0;
            if (aw.FirstFrog != 0 && _circleSlot.ContainsKey(aw.FirstFrog) && _indexOfId.TryGetValue(aw.FirstFrog, out int lead))
            {
                _circleLeader = aw.FirstFrog;
                _circleX = a.PosX[lead]; _circleZ = a.PosZ[lead];
            }
            else { _circleX = sx / n; _circleZ = sz / n; }
            _circleCount = _circleLeader != 0 ? n - 1 : n;
            _circleR = Math.Min(1.2f, 0.25f + 0.05f * n);
            var t = world.Terrain;
            t.KeepInside(ref _circleX, ref _circleZ, _circleR + 0.2f);
            _circle = true;
            if (!_circleWas) world.Moments.Ping(world, HighlightKind.NightCircle, "The sparked frogs are gathering in a circle", _circleX, _circleZ, _circleLeader);
            _circleWas = true;
        }

        /// <summary>Exploring, or at night, taking a place in the circle (sparked frogs in an awakened tank).</summary>
        private BtStatus WanderOrCircle(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (c.World.CalledTo(a.Id[i], out float px, out float pz, out float lookX, out float lookZ))
            {
                // Making something, in a fashion show or at a faction meeting: go there and stand facing it.
                a.TargetX[i] = px; a.TargetZ[i] = pz;
                float ex = px - a.PosX[i], ez = pz - a.PosZ[i];
                if (ex * ex + ez * ez < 0.0025f) { Stop(a, i); Face(a, i, lookX, lookZ); }
                else MoveToward(a, i, px, pz, Sp(c).WanderSpeed * Small(c));
                return BtStatus.Running;
            }
            if (!_circle || !_circleSlot.TryGetValue(a.Id[i], out int slot))
            {
                if (GoUpWall(c)) return BtStatus.Running;
                MaybeInvestigate(c);
                if (MaybeWalkWall(c)) return BtStatus.Running;
                return Wander(c, Sp(c).WanderSpeed * Small(c), 0.45f, stayHome: true);
            }
            float tx = _circleX, tz = _circleZ;
            bool leader = a.Id[i] == _circleLeader;
            if (!leader)
            {
                int k = slot, m = Math.Max(1, _circleCount);
                if (_circleLeader != 0 && slot > _circleSlot[_circleLeader]) k--;
                float ang = 2f * (float)Math.PI * k / m;
                tx += (float)Math.Cos(ang) * _circleR;
                tz += (float)Math.Sin(ang) * _circleR;
            }
            a.TargetX[i] = tx; a.TargetZ[i] = tz;
            float dx = tx - a.PosX[i], dz = tz - a.PosZ[i];
            if (dx * dx + dz * dz < 0.0025f)
            {
                Stop(a, i);
                if (!leader) Face(a, i, _circleX, _circleZ);
                return BtStatus.Running;
            }
            MoveToward(a, i, tx, tz, Sp(c).WanderSpeed * Small(c));
            return BtStatus.Running;
        }

        /// <summary>True for the frogs in tonight's circle (for tests and the renderer's debug view).</summary>
        public bool InCircle(int frogId) => _circle && _circleSlot.ContainsKey(frogId);

        /// <summary>
        /// No insect in sight. An ordinary frog wanders about hoping to find some; a sparked frog in an
        /// awakened tank thinks first: it checks eight directions a few metres away and heads for the one
        /// with the most crickets. If there are none, it rides an elevator to look out over the tank, and
        /// then knows where to go. Uses no random numbers.
        /// </summary>
        private BtStatus SearchForInsects(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (c.World.Awakening.On && AwakeningState.HasSpark(a, i))
            {
                float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
                if (a.Timer[i] <= 0f || dx * dx + dz * dz < 0.04f)
                {
                    var t = c.World.Terrain;
                    int best = 0;
                    float bx = 0f, bz = 0f;
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = (float)Math.PI * 0.25f * k;
                        float x = a.PosX[i] + (float)Math.Cos(ang) * ThinkAhead;
                        float z = a.PosZ[i] + (float)Math.Sin(ang) * ThinkAhead;
                        t.KeepInside(ref x, ref z, 0.2f);
                        int n = c.Hash.CountWithin(a, x, z, 1.5f, AgentKind.Insect);
                        if (n > best) { best = n; bx = x; bz = z; }
                    }
                    if (best > 0)
                    {
                        a.TargetX[i] = bx; a.TargetZ[i] = bz;
                        a.Timer[i] = 4f;
                    }
                    else if (LookOut(c)) return BtStatus.Running;
                }
            }
            return Wander(c, Sp(c).TravelSpeed * Small(c), 0.1f);
        }

        /// <summary>How far a sparked frog sees from the top of an elevator, and how far it walks to one, in metres.</summary>
        public const float LookOutSight = 14f, LookOutWalk = 8f;
        /// <summary>The view stays in its mind for as long as the ride is still this much fun (about half a minute).</summary>
        private const float LookOutFresh = 0.6f;

        /// <summary>
        /// A hungry sparked frog with nothing in sight uses the elevator on purpose, as a lookout. Fresh
        /// from a ride it heads for the nearest cricket it saw from up there. True while it stands
        /// waiting for the doors or gets on; walking there is left to the usual search.
        /// </summary>
        private bool LookOut(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Fun[i] > LookOutFresh)
            {
                int prey = c.Hash.FindNearest(a, a.PosX[i], a.PosZ[i], LookOutSight, AgentKind.Insect, i, c.Removed);
                if (prey < 0) return false;
                a.TargetX[i] = a.PosX[prey]; a.TargetZ[i] = a.PosZ[prey];
                a.Timer[i] = 8f;
                return false;
            }
            var parts = c.World.Parts;
            PlacedPart lift = null;
            float best = LookOutWalk * LookOutWalk, ex = 0f, ez = 0f;
            foreach (var p in parts.PlayPieces)
            {
                var info = Playground.InfoOf(p.Kind);
                if (!info.Elevator || Riders(p.Id) >= info.Capacity) continue;
                Playground.EntryFor(c.World, p, a.PosX[i], a.PosZ[i], out float x, out float z);
                float d2 = (x - a.PosX[i]) * (x - a.PosX[i]) + (z - a.PosZ[i]) * (z - a.PosZ[i]);
                if (d2 < best) { best = d2; lift = p; ex = x; ez = z; }
            }
            if (lift == null) return false;
            if (!Playground.CanBoard(parts, lift, ex, ez, a.PosX[i], a.PosZ[i]))
            {
                a.TargetX[i] = ex; a.TargetZ[i] = ez;
                a.Timer[i] = 8f;
                return false;
            }
            if (Playground.DoorsOpen(Playground.ElevatorPhase(c.World, lift)))
            {
                Playground.StartRide(c.World, i, lift);
                _riders[lift.Id] = Riders(lift.Id) + 1;
            }
            else { Stop(a, i); Face(a, i, lift.X, lift.Z); }
            return true;
        }

        // ---------------------------------------------------------------- trees

        private void BuildTrees()
        {
            _frogTrees[Goal.Eat] = BtNode.Selector("Eat",
                BtNode.Sequence("Hunt",
                    BtNode.Condition("Has prey", AcquirePrey),
                    BtNode.Selector("Catch",
                        BtNode.Sequence("Strike",
                            BtNode.Condition("In tongue reach", InTongueReach),
                            BtNode.Action("Flick tongue", Strike)),
                        BtNode.Action("Stalk", Stalk))),
                BtNode.Sequence("Snap at flies",
                    BtNode.Condition("Sees a fly swarm", FindFlies),
                    BtNode.Selector("Catch flies",
                        BtNode.Sequence("Snap",
                            BtNode.Condition("In the swarm", InSwarm),
                            BtNode.Action("Snap at flies", SnapFlies)),
                        BtNode.Action("Go to the swarm", c => { MoveToward(c.Agents, c.Index, c.Agents.TargetX[c.Index], c.Agents.TargetZ[c.Index], Sp(c).HuntSpeed * Small(c)); return BtStatus.Running; }))),
                BtNode.Action("Search for insects", SearchForInsects));

            _frogTrees[Goal.Drink] = BtNode.Selector("Drink",
                BtNode.Sequence("Soak",
                    BtNode.Condition("In water or at a basin", AtDrink),
                    BtNode.Action("Sit and soak", SitStill)),
                BtNode.Sequence("Go to water",
                    BtNode.Condition("Knows where to drink", FindDrink),
                    BtNode.Action("Hop to water", c => GoToTarget(c, Sp(c).TravelSpeed * Small(c), 0.02f))),
                BtNode.Action("Search for water", c => Wander(c, Sp(c).TravelSpeed * Small(c), 0.1f)));

            _frogTrees[Goal.LayEggs] = BtNode.Selector("Lay eggs",
                BtNode.Sequence("Lay",
                    BtNode.Condition("In water", InWater),
                    BtNode.Action("Lay eggs here", SitStill)),
                BtNode.Sequence("Go to water",
                    BtNode.Condition("Knows where water is", FindWater),
                    BtNode.Action("Hop to water", c => GoToTarget(c, Sp(c).TravelSpeed, 0.02f))),
                BtNode.Action("Search for water", c => Wander(c, Sp(c).TravelSpeed, 0.1f)));

            _frogTrees[Goal.Sleep] = BtNode.Selector("Rest",
                BtNode.Sequence("Go back to favourite spot",
                    BtNode.Condition("Favourite spot nearby", WantsHaunt),
                    BtNode.Action("Hop over", GoToHaunt)),
                BtNode.Action("Doze", Doze));

            _frogTrees[Goal.SeekComfort] = BtNode.Selector("Seek comfort",
                BtNode.Sequence("Move somewhere better",
                    BtNode.Condition("Found a comfier spot", FindComfierSpot),
                    BtNode.Action("Go there", c => GoToTarget(c, Sp(c).TravelSpeed * Small(c), 0.3f))),
                BtNode.Action("Sit tight", SitStill));

            _frogTrees[Goal.Disperse] = BtNode.Selector("Find own space",
                BtNode.Sequence("Move somewhere roomier",
                    BtNode.Condition("Found a roomier spot", FindRoomierSpot),
                    BtNode.Action("Go there", c => GoToTarget(c, Sp(c).TravelSpeed * Small(c), 0.3f))),
                BtNode.Action("Wander off", c => Wander(c, Sp(c).WanderSpeed * Small(c), 0.1f)));

            _frogTrees[Goal.Escape] = BtNode.Action("Climb out", TryToEscape);

            _frogTrees[Goal.Socialise] = BtNode.Selector("Find company",
                BtNode.Sequence("Join others",
                    BtNode.Condition("Knows where others are", FindCompany),
                    BtNode.Action("Hop over", c => GoToTarget(c, Sp(c).TravelSpeed * Small(c), 0.8f))),
                BtNode.Action("Look around", c => Wander(c, Sp(c).TravelSpeed * Small(c), 0.1f)));

            _frogTrees[Goal.Defend] = BtNode.Selector("Defend territory",
                BtNode.Sequence("Chase off rival",
                    BtNode.Condition("Rival in territory", c => { int r = FindRival(c); c.Agents.TargetId[c.Index] = r >= 0 ? c.Agents.Id[r] : 0; return r >= 0; }),
                    BtNode.Selector("Confront",
                        BtNode.Sequence("Wrestle",
                            BtNode.Condition("Face to face", RivalInReach),
                            BtNode.Action("Push", Contest)),
                        BtNode.Action("Charge", ChargeRival))),
                BtNode.Action("Stand guard", SitStill));

            _frogTrees[Goal.Retreat] = BtNode.Selector("Back off",
                BtNode.Sequence("Move away",
                    BtNode.Condition("Still close", c => DistanceToTargetSq(c) > 0.04f),
                    BtNode.Action("Hop away", c => GoToTarget(c, Sp(c).TravelSpeed * Small(c), 0.2f))),
                BtNode.Action("Keep low", SitStill));

            _frogTrees[Goal.Flee] = BtNode.Action("Keep clear of big frog", FrogFlee);

            _frogTrees[Goal.Play] = BtNode.Selector("Play",
                BtNode.Action("Go and ride a piece", GoPlay),
                BtNode.Action("Look around", c => Wander(c, Sp(c).WanderSpeed * Small(c), 0.3f)));

            _frogTrees[Goal.Wander] = BtNode.Action("Explore", WanderOrCircle);

            _frogTrees[Goal.Hide] = BtNode.Action("Freeze, then hide", HideAway);

            _tadpoleTrees[Goal.Wander] = BtNode.Action("Swim", Swim);

            _insectTrees[Goal.Flee] = BtNode.Action("Run away", Flee);
            _insectTrees[Goal.Wander] = BtNode.Action("Wander", CricketWander);
        }

        /// <summary>
        /// Crickets wander about. They are night animals: by day they sit still much more and creep
        /// into cover (under hides, logs and plants) when there is some nearby, and come out at night.
        /// </summary>
        private static BtStatus CricketWander(AgentContext c)
        {
            var sp = SpeciesCatalog.Insect;
            float rest = Physiology.RestTime(c.World, sp.Nocturnal);
            var a = c.Agents; int i = c.Index;
            float speed = sp.WanderSpeed * (1f - 0.4f * rest);
            // Crickets scuttle out of the mister's spray.
            var spray = c.World.Devices.All.Count > 0 ? Rain.SprayOver(c.World, a.PosX[i], a.PosZ[i]) : null;
            if (spray != null)
            {
                float dx = a.PosX[i] - spray.X, dz = a.PosZ[i] - spray.Z;
                float len = (float)Math.Sqrt(dx * dx + dz * dz);
                if (len < 1e-3f) { dx = 1f; dz = 0f; len = 1f; }
                float d = DeviceStore.MisterRadius * Rain.SprayReach + 0.5f;
                var t = c.World.Terrain;
                a.TargetX[i] = spray.X + dx / len * d;
                a.TargetZ[i] = spray.Z + dz / len * d;
                t.KeepInside(ref a.TargetX[i], ref a.TargetZ[i], 0.2f);
                if (a.TargetId[i] == InCover) a.TargetId[i] = 0;
                a.Timer[i] = 1f;
                MoveToward(a, i, a.TargetX[i], a.TargetZ[i], sp.WanderSpeed);
                return BtStatus.Running;
            }
            if (rest > 0.5f)
            {
                if (a.TargetId[i] != InCover && a.Timer[i] <= 0f && c.World.Parts.Count > 0 && c.Random.Chance(sp.DayCoverChance) && FindCover(c, 1.5f))
                {
                    a.TargetId[i] = InCover;
                    a.Timer[i] = c.Random.Range(8f, 20f);
                }
                if (a.TargetId[i] == InCover && a.Timer[i] > 0f)
                {
                    // Creep into the cover and stay put there for a while.
                    float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
                    if (dx * dx + dz * dz < 0.01f) Stop(a, i);
                    else MoveToward(a, i, a.TargetX[i], a.TargetZ[i], speed);
                    return BtStatus.Running;
                }
            }
            if (a.TargetId[i] == InCover) a.TargetId[i] = 0;
            return Wander(c, speed, 0.4f + 0.4f * rest, toLights: true);
        }

        /// <summary>A cricket's (or hiding frog's) target id while it is heading for, or sitting in, cover by day.</summary>
        private const int InCover = -2;
        /// <summary>A hiding frog's target id when there is no refuge in reach: it stays crouched.</summary>
        private const int NoRefuge = -3;

        /// <summary>Looks for a covered spot within reach and sets it as the target. True if found (or already under cover).</summary>
        private static bool FindCover(AgentContext c, float reach)
        {
            var a = c.Agents; int i = c.Index;
            var w = c.World;
            if (w.Parts.CoverAt(a.PosX[i], a.PosZ[i], w.HalfSizeX, w.HalfSizeZ)) { a.TargetX[i] = a.PosX[i]; a.TargetZ[i] = a.PosZ[i]; return true; }
            // Look in rings, nearest first, so it takes the closest cover it can find.
            float start = c.Random.Range(0f, 2f * (float)Math.PI);
            int rings = Math.Max(1, (int)Math.Ceiling(reach / 0.5f));
            for (int ring = 1; ring <= rings; ring++)
            {
                float r = reach * ring / rings;
                for (int k = 0; k < 8; k++)
                {
                    float ang = start + (k + 0.5f * ring) * (float)Math.PI / 4f;
                    float x = a.PosX[i] + (float)Math.Cos(ang) * r, z = a.PosZ[i] + (float)Math.Sin(ang) * r;
                    if (!w.Terrain.Contains(x, z) || w.Terrain.IsWater(x, z)) continue;
                    if (w.Parts.CoverAt(x, z, w.HalfSizeX, w.HalfSizeZ)) { a.TargetX[i] = x; a.TargetZ[i] = z; return true; }
                }
            }
            return false;
        }

        /// <summary>The species of the agent being thought about.</summary>
        private static FrogSpecies Sp(AgentContext c) => SpeciesCatalog.FrogOf(c.Agents, c.Index);

        /// <summary>Small young frogs move more slowly: half speed as a froglet, full speed when grown.</summary>
        private static float Small(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            return 0.5f + 0.5f * Sp(c).SizeFraction(a.Growth[i]);
        }

        private static bool InWater(AgentContext c)
        {
            float x = c.Agents.PosX[c.Index], z = c.Agents.PosZ[c.Index];
            return c.AllWaterCovered ? c.World.Terrain.IsWater(x, z) : MovementSystem.InWater(c.World, x, z);
        }

        private static BtStatus SitStill(AgentContext c)
        {
            Stop(c.Agents, c.Index);
            return BtStatus.Running;
        }

        /// <summary>
        /// Heads for the nearest tank wall and tries to climb out: after a few seconds at the wall,
        /// each attempt may succeed. A frog that gets out is remembered in World.Escaped.
        /// </summary>
        private BtStatus TryToEscape(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            NearestWallPoint(c.World, a.PosX[i], a.PosZ[i], out float wx, out float wz);
            float dx = wx - a.PosX[i], dz = wz - a.PosZ[i];
            if (dx * dx + dz * dz > 0.3f * 0.3f)
            {
                MoveToward(a, i, wx, wz, Sp(c).TravelSpeed * Small(c));
                a.Timer[i] = ClimbSeconds;
                return BtStatus.Running;
            }
            Face(a, i, wx, wz); // standing at the wall, trying to climb
            if (a.Timer[i] > 0f) return BtStatus.Running;
            if (c.Random.Chance(ClimbSuccess * Sp(c).ClimbSkill * (c.World.Chaos ? 2f : 1f) * TankLooks.ClimbOutFactor(c.World))) // claws make it much easier; Chaos mode doubles it
            {
                c.World.Escape(i, AlertSystem.ProblemWords(c.World, i));
                c.Removed[i] = true;
                Escapes++;
                return BtStatus.Success;
            }
            a.Timer[i] = ClimbSeconds * 0.5f; // slipped back down; try again
            return BtStatus.Running;
        }

        /// <summary>The closest point just inside the tank wall.</summary>
        public static void NearestWallPoint(World world, float x, float z, out float wx, out float wz)
        {
            const float inset = 0.1f;
            if (world.Round)
            {
                // Straight outwards from the middle.
                float r = (float)Math.Sqrt(x * x + z * z), to = world.HalfSizeX - inset;
                wx = r < 1e-3f ? to : x / r * to;
                wz = r < 1e-3f ? 0f : z / r * to;
                return;
            }
            float toLeft = x + world.HalfSizeX, toRight = world.HalfSizeX - x;
            float toBack = z + world.HalfSizeZ, toFront = world.HalfSizeZ - z;
            float best = toLeft; wx = -world.HalfSizeX + inset; wz = z;
            if (toRight < best) { best = toRight; wx = world.HalfSizeX - inset; wz = z; }
            if (toBack < best) { best = toBack; wx = x; wz = -world.HalfSizeZ + inset; }
            if (toFront < best) { wx = x; wz = world.HalfSizeZ - inset; }
        }

        /// <summary>Picks a nearby dry spot with as few other frogs around as possible.</summary>
        private static bool FindRoomierSpot(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Timer[i] > 0f && a.TargetId[i] == -1) return true; // still heading to the spot found earlier
            var world = c.World;
            int here = c.Hash.CountWithin(a, a.PosX[i], a.PosZ[i], 1.5f, AgentKind.Frog, i, SpatialHash.LandFrogs);
            int best = here;
            bool found = false;
            float start = c.Random.Range(0f, 2f * (float)Math.PI);
            for (int k = 0; k < 10; k++)
            {
                float ang = start + k * (float)Math.PI / 5f, r = 3f + (k % 3);
                float x = a.PosX[i] + (float)Math.Cos(ang) * r, z = a.PosZ[i] + (float)Math.Sin(ang) * r;
                if (!world.Terrain.Contains(x, z) || world.Terrain.IsWater(x, z)) continue;
                int n = c.Hash.CountWithin(a, x, z, 1.5f, AgentKind.Frog, i, SpatialHash.LandFrogs);
                if (n < best) { best = n; found = true; a.TargetX[i] = x; a.TargetZ[i] = z; }
            }
            a.TargetId[i] = found ? -1 : 0;
            a.Timer[i] = found ? 10f : 3f;
            return found;
        }

        /// <summary>Picks the nearest frog of the same species as somewhere to go.</summary>
        private bool FindCompany(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            _wantSpecies = a.Species[i];
            int f = c.Hash.FindNearest(a, a.PosX[i], a.PosZ[i], CompanySearchRadius, AgentKind.Frog, i, c.Removed, _company);
            if (f < 0) return false;
            a.TargetX[i] = a.PosX[f];
            a.TargetZ[i] = a.PosZ[f];
            return true;
        }

        private static bool RivalInReach(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            int t = c.IndexOfId(a.TargetId[i]);
            return t >= 0 && DistanceSq(a, i, t) <= 0.3f * 0.3f;
        }

        private static BtStatus ChargeRival(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            int t = c.IndexOfId(a.TargetId[i]);
            if (t < 0) return BtStatus.Failure;
            MoveToward(a, i, a.PosX[t], a.PosZ[t], Sp(c).HuntSpeed);
            return BtStatus.Running;
        }

        /// <summary>
        /// The owner and the intruder wrestle. Bigger, bolder frogs usually win, and the owner has
        /// an edge on his own patch, but anything can happen. The loser backs off, a bit stressed;
        /// if the owner loses, the winner takes over the territory.
        /// </summary>
        private BtStatus Contest(AgentContext c)
        {
            var a = c.Agents; int owner = c.Index;
            int rival = c.IndexOfId(a.TargetId[owner]);
            if (rival < 0) return BtStatus.Failure;
            var rng = c.Random;
            float ownerStrength = Strength(a, owner) * 1.25f * rng.Range(0.75f, 1.25f);
            float rivalStrength = Strength(a, rival) * rng.Range(0.75f, 1.25f);
            Disputes++;
            float hx = a.HomeX[owner], hz = a.HomeZ[owner];
            if (ownerStrength >= rivalStrength)
            {
                c.World.Moments.NoteSquabble(c.World, owner, rival);
                Defeat(c, rival, hx, hz);
            }
            else
            {
                Takeovers++;
                c.World.Moments.NoteSquabble(c.World, rival, owner);
                a.HasHome[rival] = true;
                a.HomeX[rival] = hx; a.HomeZ[rival] = hz;
                a.HasHome[owner] = false;
                Defeat(c, owner, hx, hz);
            }
            Stop(a, owner);
            a.TargetId[owner] = 0;
            return BtStatus.Success;
        }

        /// <summary>How hard a frog pushes in a dispute: size and boldness, plus teeth and claws.</summary>
        private static float Strength(AgentStore a, int i) =>
            a.Genes[i].Size * (0.6f + a.Genes[i].Boldness) * (1f + SpeciesCatalog.FrogOf(a, i).FightBonus);

        /// <summary>Sends the loser of a dispute away from the territory for a few seconds.</summary>
        private void Defeat(AgentContext c, int loser, float hx, float hz)
        {
            var a = c.Agents;
            var sp = SpeciesCatalog.FrogOf(a, loser);
            a.Retreat[loser] = RetreatSeconds;
            a.Stress[loser] = Math.Min(1f, a.Stress[loser] + DefeatStress);
            float dx = a.PosX[loser] - hx, dz = a.PosZ[loser] - hz;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-3f) { float ang = c.Random.Range(0f, 2f * (float)Math.PI); dx = (float)Math.Cos(ang); dz = (float)Math.Sin(ang); len = 1f; }
            float d = sp.TerritoryRadius + 0.8f;
            var t = c.World.Terrain;
            a.TargetX[loser] = hx + dx / len * d;
            a.TargetZ[loser] = hz + dz / len * d;
            t.KeepInside(ref a.TargetX[loser], ref a.TargetZ[loser], 0.2f);
            // Switch straight to backing off, keeping the spot picked above.
            a.Goal[loser] = Goal.Retreat;
            a.GoalTime[loser] = 0f;
            a.TargetId[loser] = 0;
            a.Timer[loser] = 0f;
        }

        private static float DistanceToTargetSq(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
            return dx * dx + dz * dz;
        }

        /// <summary>A young frog hops away from a big frog of another species.</summary>
        private BtStatus FrogFlee(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            int f = BigFrogNearby(c, BigFrogFear * 2f);
            if (f < 0) { Stop(a, i); return BtStatus.Failure; }
            float dx = a.PosX[i] - a.PosX[f], dz = a.PosZ[i] - a.PosZ[f];
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-4f) { dx = 1f; dz = 0f; len = 1f; }
            var t = c.World.Terrain;
            float x = a.PosX[i] + dx / len;
            float z = a.PosZ[i] + dz / len;
            t.KeepInside(ref x, ref z, 0.2f);
            a.TargetX[i] = x; a.TargetZ[i] = z;
            MoveToward(a, i, x, z, Sp(c).TravelSpeed * Small(c));
            return BtStatus.Running;
        }

        /// <summary>Tadpoles swim to random nearby spots that are still in the water.</summary>
        private static BtStatus Swim(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            var t = c.World.Terrain;
            float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
            if (a.Timer[i] <= 0f || dx * dx + dz * dz < 0.01f)
            {
                var rng = c.Random;
                a.TargetX[i] = a.PosX[i];
                a.TargetZ[i] = a.PosZ[i];
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    float ang = rng.Range(0f, 2f * (float)Math.PI), dist = rng.Range(0.3f, 1.2f);
                    float x = a.PosX[i] + (float)Math.Cos(ang) * dist, z = a.PosZ[i] + (float)Math.Sin(ang) * dist;
                    if (t.Contains(x, z) && t.IsWater(x, z)) { a.TargetX[i] = x; a.TargetZ[i] = z; break; }
                }
                a.Timer[i] = rng.Range(1.5f, 4f);
            }
            dx = a.TargetX[i] - a.PosX[i]; dz = a.TargetZ[i] - a.PosZ[i];
            if (dx * dx + dz * dz < 0.01f) Stop(a, i);
            else MoveToward(a, i, a.TargetX[i], a.TargetZ[i], 0.25f);
            return BtStatus.Running;
        }

        private bool AcquirePrey(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            var sp = Sp(c);
            // Froglets (and dart frogs) are too small for most crickets: where there are flies about they go for those.
            if ((a.Stage[i] == LifeStage.Froglet || sp.LikesFlies) && c.World.Environment.AnyFlies && FindFlies(c)) return false;
            if (a.TargetId[i] != 0)
            {
                int t = c.IndexOfId(a.TargetId[i]);
                if (t >= 0 && !c.Removed[t] && DistanceSq(a, i, t) < sp.SenseRadius * sp.SenseRadius * 1.7f) return true;
                a.TargetId[i] = 0;
            }
            // A cricket tucked into leaf litter or under bark by day is only seen up close.
            _hunterX = a.PosX[i]; _hunterZ = a.PosZ[i];
            int prey = c.Hash.FindNearest(a, a.PosX[i], a.PosZ[i], sp.SenseRadius, AgentKind.Insect, i, c.Removed, _seenPrey);
            if (prey < 0) return false;
            a.TargetId[i] = a.Id[prey];
            return true;
        }

        /// <summary>True for a cricket sitting still in its daytime cover (see CricketWander).</summary>
        public static bool HiddenInCover(AgentStore a, int j)
        {
            if (a.Kind[j] != AgentKind.Insect || a.TargetId[j] != InCover || a.Timer[j] <= 0f) return false;
            float dx = a.TargetX[j] - a.PosX[j], dz = a.TargetZ[j] - a.PosZ[j];
            return dx * dx + dz * dz < 0.01f;
        }

        /// <summary>Picks (or keeps) a swarm of fruit flies within sight to hunt. False if there is none.</summary>
        private static bool FindFlies(AgentContext c)
        {
            var w = c.World;
            if (!w.Environment.AnyFlies) return false;
            var a = c.Agents; int i = c.Index;
            if (a.TargetId[i] == FlyPatch && FruitFlies.At(w, a.TargetX[i], a.TargetZ[i]) >= FruitFlies.Swarm) return true;
            if (!FruitFlies.FindSwarm(w, a.PosX[i], a.PosZ[i], Sp(c).SenseRadius, out float sx, out float sz)) return false;
            a.TargetId[i] = FlyPatch;
            a.TargetX[i] = sx;
            a.TargetZ[i] = sz;
            return true;
        }

        private static bool InSwarm(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
            return dx * dx + dz * dz <= 0.2f * 0.2f;
        }

        /// <summary>Sits in the swarm snapping flies out of the air, one tongue flick at a time.</summary>
        private BtStatus SnapFlies(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            Stop(a, i);
            if (a.Cooldown[i] > 0f) return BtStatus.Running;
            var sp = Sp(c);
            a.Cooldown[i] = sp.StrikeCooldown;
            // Turn to a fly somewhere round the dish.
            float ang = c.Random.Range(0f, 2f * (float)Math.PI);
            Face(a, i, a.PosX[i] + (float)Math.Cos(ang), a.PosZ[i] + (float)Math.Sin(ang));
            float aim = 0.55f + 0.45f * PaceOf(c.World, a, i);
            if (!c.Random.Chance(StrikeSuccess * aim)) return BtStatus.Running;
            if (!FruitFlies.Snap(c.World, a.TargetX[i], a.TargetZ[i])) { a.TargetId[i] = 0; return BtStatus.Failure; }
            a.Hunger[i] = Math.Max(0f, a.Hunger[i] - sp.MealSize * FruitFlies.Meal / NeedsSystem.AppetiteFor(a.Stage[i]));
            FlySnaps++;
            return BtStatus.Running;
        }

        private static bool InTongueReach(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            int t = c.IndexOfId(a.TargetId[i]);
            float reach = Sp(c).TongueReach;
            return t >= 0 && a.Cooldown[i] <= 0f && DistanceSq(a, i, t) <= reach * reach;
        }

        private BtStatus Strike(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            int t = c.IndexOfId(a.TargetId[i]);
            Stop(a, i);
            a.Cooldown[i] = Sp(c).StrikeCooldown;
            if (t < 0) return BtStatus.Failure;
            Face(a, i, a.PosX[t], a.PosZ[t]);
            // A cold frog is slower and clumsier with its tongue.
            float aim = 0.55f + 0.45f * PaceOf(c.World, a, i);
            if (!c.Random.Chance(StrikeSuccess * aim)) return BtStatus.Running; // missed; try again after the cooldown
            c.Removed[t] = true;
            a.Hunger[i] = Math.Max(0f, a.Hunger[i] - Sp(c).MealSize / NeedsSystem.AppetiteFor(a.Stage[i]));
            a.TargetId[i] = 0;
            InsectsEaten++;
            return BtStatus.Success;
        }

        /// <summary>An ambusher sits tight for insects within this many metres...</summary>
        public const float AmbushRange = 2f;
        /// <summary>...until it is this hungry.</summary>
        public const float AmbushPatience = 0.6f;

        /// <summary>True when a frog of this kind would keep still and wait for prey this far away.</summary>
        public static bool Waiting(FrogSpecies sp, float hunger, float distance) =>
            sp.Ambush && hunger < AmbushPatience && distance < AmbushRange;

        private static BtStatus Stalk(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            int t = c.IndexOfId(a.TargetId[i]);
            if (t < 0) return BtStatus.Failure;
            float d = (float)Math.Sqrt(DistanceSq(a, i, t));
            var sp = Sp(c);
            // An ambusher turns to face it and lets it come, until it is too hungry to wait.
            if (Waiting(sp, a.Hunger[i], d))
            {
                Stop(a, i);
                Face(a, i, a.PosX[t], a.PosZ[t]);
                return BtStatus.Running;
            }
            // Hop closer while far away, then creep slowly so the cricket does not notice.
            float speed = d > CreepDistance ? sp.HuntSpeed * Small(c) : StealthSpeed * 0.75f;
            if (a.Cooldown[i] > 0f && d <= sp.TongueReach) speed = 0f;
            MoveToward(a, i, a.PosX[t], a.PosZ[t], speed);
            return BtStatus.Running;
        }

        private static bool AtDrink(AgentContext c)
        {
            var w = c.World;
            float x = c.Agents.PosX[c.Index], z = c.Agents.PosZ[c.Index];
            return InWater(c) || w.Parts.DrinkAt(x, z, w.HalfSizeX, w.HalfSizeZ);
        }

        private static readonly List<float> DrinkX = new List<float>(), DrinkZ = new List<float>();

        /// <summary>Like <see cref="FindWater"/>, but a wall waterfall's basin will do too (for a drink, not for eggs).</summary>
        private static bool FindDrink(AgentContext c)
        {
            DrinkX.Clear(); DrinkZ.Clear();
            c.World.Parts.DrinkSpots(DrinkX, DrinkZ);
            if (DrinkX.Count == 0) return FindWater(c);
            var a = c.Agents; int i = c.Index;
            if (a.Timer[i] > 0f) return true; // keep the spot picked recently
            bool found = FindWater(c);
            float best = found ? Dist2(a.TargetX[i] - a.PosX[i], a.TargetZ[i] - a.PosZ[i]) : float.MaxValue;
            for (int k = 0; k < DrinkX.Count; k++)
            {
                float d2 = Dist2(DrinkX[k] - a.PosX[i], DrinkZ[k] - a.PosZ[i]);
                if (d2 < best) { best = d2; a.TargetX[i] = DrinkX[k]; a.TargetZ[i] = DrinkZ[k]; }
            }
            a.Timer[i] = 5f;
            return true;
        }

        private static float Dist2(float dx, float dz) => dx * dx + dz * dz;

        private static bool FindWater(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (c.WaterPointsX.Count == 0) return false;
            if (a.Timer[i] > 0f) return true; // keep the water spot picked recently
            float best = float.MaxValue;
            for (int k = 0; k < c.WaterPointsX.Count; k++)
            {
                float dx = c.WaterPointsX[k] - a.PosX[i], dz = c.WaterPointsZ[k] - a.PosZ[i];
                float d2 = dx * dx + dz * dz;
                if (d2 < best) { best = d2; a.TargetX[i] = c.WaterPointsX[k]; a.TargetZ[i] = c.WaterPointsZ[k]; }
            }
            a.Timer[i] = 5f;
            return true;
        }

        private static bool FindComfierSpot(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            if (a.Timer[i] > 0f && a.TargetId[i] == -1) return true; // still heading to the spot found earlier
            var world = c.World;
            var sp = Sp(c);
            var genes = a.Genes[i];
            // Count crowding as well as climate, or every frog heads for the same perfect spot and they all end up crammed together.
            float here = ComfortAt(world, sp, genes, a.PosX[i], a.PosZ[i]) - CrowdingAt(c, a.PosX[i], a.PosZ[i]) + PartsBonus(world, sp, a.PosX[i], a.PosZ[i]);
            // A stressed frog wants to be under cover.
            float coverWish = HideWhenStressed * a.Stress[i];
            if (coverWish > 0f && world.Parts.Count > 0 && world.Parts.CoverAt(a.PosX[i], a.PosZ[i], world.HalfSizeX, world.HalfSizeZ)) here += coverWish;
            float bestScore = here + 0.05f;
            bool found = false;
            for (int ring = 1; ring <= 3; ring++)
            {
                float r = 1.5f * ring;
                for (int k = 0; k < 12; k++)
                {
                    float ang = (k + 0.5f * ring) * (float)Math.PI / 6f;
                    float x = a.PosX[i] + (float)Math.Cos(ang) * r, z = a.PosZ[i] + (float)Math.Sin(ang) * r;
                    if (!world.Terrain.Contains(x, z) || world.Terrain.IsWater(x, z)) continue;
                    float score = ComfortAt(world, sp, genes, x, z) - CrowdingAt(c, x, z) + PartsBonus(world, sp, x, z) - 0.01f * r; // prefer closer spots
                    if (coverWish > 0f && world.Parts.Count > 0 && world.Parts.CoverAt(x, z, world.HalfSizeX, world.HalfSizeZ)) score += coverWish;
                    if (score > bestScore) { bestScore = score; found = true; a.TargetX[i] = x; a.TargetZ[i] = z; }
                }
            }
            // The rings can step right over a small cool pocket or warm perch, so also try the
            // shady and perching parts nearby: a frog that is too warm finds the fern, a cold tree
            // frog climbs the branch under the lamp (see MicroClimate).
            if (world.Parts.Count > 0)
            {
                const float near = 4.5f;
                foreach (var p in world.Parts.All)
                {
                    var info = p.Info;
                    if (info.Shade < MicroClimate.ShadedFrom && !(info.Perch && sp.LikesPerches)) continue;
                    float dx = p.X - a.PosX[i], dz = p.Z - a.PosZ[i];
                    float d2 = dx * dx + dz * dz;
                    if (d2 > near * near || d2 < 0.04f) continue;
                    if (!world.Terrain.Contains(p.X, p.Z) || world.Terrain.IsWater(p.X, p.Z)) continue;
                    float r = (float)Math.Sqrt(d2);
                    float score = ComfortAt(world, sp, genes, p.X, p.Z) - CrowdingAt(c, p.X, p.Z) + PartsBonus(world, sp, p.X, p.Z) - 0.01f * r;
                    if (coverWish > 0f && world.Parts.CoverAt(p.X, p.Z, world.HalfSizeX, world.HalfSizeZ)) score += coverWish;
                    if (score > bestScore) { bestScore = score; found = true; a.TargetX[i] = p.X; a.TargetZ[i] = p.Z; }
                }
            }
            a.TargetId[i] = found ? -1 : 0;
            a.Timer[i] = found ? 8f : 3f;
            return found;
        }

        /// <summary>How much cover and perches would add to this frog's comfort at a spot (see NeedsSystem).</summary>
        private static float PartsBonus(World world, FrogSpecies sp, float x, float z)
        {
            if (world.Parts.Count == 0) return 0f;
            float bonus = 0f;
            if (world.Parts.CoverAt(x, z, world.HalfSizeX, world.HalfSizeZ)) bonus += NeedsSystem.CoverBonus;
            if (sp.LikesPerches && world.Parts.PerchAt(x, z, world.HalfSizeX, world.HalfSizeZ)) bonus += NeedsSystem.PerchBonus * TankLooks.PerchFactor(world);
            return bonus;
        }

        /// <summary>How much crowding would cost this frog's comfort at a spot (see NeedsSystem).</summary>
        private static float CrowdingAt(AgentContext c, float x, float z)
        {
            int n = c.Hash.CountWithin(c.Agents, x, z, NeedsSystem.CrowdRadius, AgentKind.Frog, c.Index, SpatialHash.LandFrogs);
            return n > 2 ? NeedsSystem.CrowdPenalty * (n - 2) : 0f;
        }

        /// <summary>How comfortable this species would be at a spot, from the small-scale climate there (see MicroClimate).</summary>
        public static float ComfortAt(World world, FrogSpecies sp, float x, float z)
        {
            MicroClimate.At(world, MicroClimate.BestZone(world, sp, Genome.Default, x, z), x, z, out float t, out float h);
            return sp.ComfortFor(t, h);
        }

        public static float ComfortAt(World world, FrogSpecies sp, in Genome genes, float x, float z)
        {
            MicroClimate.At(world, MicroClimate.BestZone(world, sp, genes, x, z), x, z, out float t, out float h);
            return sp.ComfortFor(t, h, genes);
        }

        private static BtStatus GoToTarget(AgentContext c, float speed, float arriveDistance)
        {
            var a = c.Agents; int i = c.Index;
            float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
            if (dx * dx + dz * dz <= arriveDistance * arriveDistance)
            {
                Stop(a, i);
                a.Timer[i] = 0f;
                return BtStatus.Success;
            }
            MoveToward(a, i, a.TargetX[i], a.TargetZ[i], speed);
            return BtStatus.Running;
        }

        /// <summary>Walks to random nearby spots, pausing now and then.</summary>
        /// <summary>How often an exploring frog with a path in reach picks a spot on it to walk to.</summary>
        public const float PathLiking = 0.45f;
        /// <summary>How often a frog already on a path picks another spot along the paths, so it ambles along them.</summary>
        public const float PathStaying = 0.8f;

        /// <summary>How many path pieces are within reach of a point.</summary>
        private static int PathsNear(PartStore parts, float x, float z, float reach)
        {
            int n = 0;
            foreach (var p in parts.All)
            {
                if (!p.Info.Path) continue;
                float dx = p.X - x, dz = p.Z - z;
                if (dx * dx + dz * dz <= reach * reach) n++;
            }
            return n;
        }

        /// <summary>The k-th path piece within reach (in the order <see cref="PathsNear"/> counts them).</summary>
        private static PlacedPart PathNear(PartStore parts, float x, float z, float reach, int k)
        {
            PlacedPart last = null;
            foreach (var p in parts.All)
            {
                if (!p.Info.Path) continue;
                float dx = p.X - x, dz = p.Z - z;
                if (dx * dx + dz * dz > reach * reach) continue;
                last = p;
                if (k-- == 0) return p;
            }
            return last;
        }

        /// <summary>At night an insect near a light heads for it this often when it picks a new spot.</summary>
        public const float LightPull = 0.75f;
        /// <summary>The room counts as night (lights glow, insects gather) from this darkness up.</summary>
        public const float NightFrom = 0.5f;
        /// <summary>How far beyond a light's glow insects still notice it, in metres.</summary>
        public const float LightNotice = 1.5f;

        private static BtStatus Wander(AgentContext c, float speed, float pauseChance, bool stayHome = false, bool toLights = false)
        {
            var a = c.Agents; int i = c.Index;
            var t = c.World.Terrain;
            float dx = a.TargetX[i] - a.PosX[i], dz = a.TargetZ[i] - a.PosZ[i];
            bool arrived = dx * dx + dz * dz < 0.04f;
            bool moving = a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i] > 1e-4f;
            if (a.Timer[i] <= 0f || (arrived && moving))
            {
                var rng = c.Random;
                // At night insects flutter round the lights. Only asks the dice when a light is near and
                // it is dark, so tanks without lights (and daytime) play exactly as before.
                var light = toLights && c.World.Night >= NightFrom ? c.World.Parts.LightNear(a.PosX[i], a.PosZ[i], LightNotice) : null;
                if (light != null && rng.Chance(LightPull))
                {
                    float r = Math.Min(0.6f, 0.4f * light.Info.LightRange * light.Scale);
                    float ang = rng.Range(0f, 2f * (float)Math.PI), dist = rng.Range(0.12f, Math.Max(0.15f, r));
                    a.TargetX[i] = light.X + (float)Math.Cos(ang) * dist;
                    a.TargetZ[i] = light.Z + (float)Math.Sin(ang) * dist;
                    t.KeepInside(ref a.TargetX[i], ref a.TargetZ[i], 0.2f);
                }
                else if (rng.Chance(pauseChance))
                {
                    a.TargetX[i] = a.PosX[i];
                    a.TargetZ[i] = a.PosZ[i];
                }
                else
                {
                    // A frog with a territory potters about inside it.
                    bool home = stayHome && a.HasHome[i];
                    float cx = home ? a.HomeX[i] : a.PosX[i], cz = home ? a.HomeZ[i] : a.PosZ[i];
                    float minDist = home ? 0f : 0.8f, maxDist = home ? Sp(c).TerritoryRadius : 3f;
                    // One without its own patch mostly keeps to its faction's ground (Alternative reality,
                    // stage 3). Only asks the dice when it has a faction, so other tanks play as before.
                    var faction = stayHome && !home && a.Kind[i] == AgentKind.Frog && FactionState.Active(c.World) ? c.World.Factions.Of(a.Id[i]) : null;
                    if (faction != null && rng.Chance(FactionState.StaysHome))
                    {
                        home = true;
                        cx = faction.X; cz = faction.Z;
                        minDist = 0f; maxDist = FactionState.Radius(c.World, faction);
                    }
                    // Exploring frogs like a path: often they head for one nearby and amble along it.
                    // Only asks the dice when there is a path in reach, so tanks without paths play as before.
                    // A frog with a territory will step a little outside it for a path.
                    float reach = home ? maxDist + 1.5f : maxDist;
                    int paths = stayHome ? PathsNear(c.World.Parts, cx, cz, reach) : 0;
                    if (paths > 0 && rng.Chance(PathsNear(c.World.Parts, a.PosX[i], a.PosZ[i], 0.45f) > 0 ? PathStaying : PathLiking))
                    {
                        var path = PathNear(c.World.Parts, cx, cz, reach, rng.Range(0, paths));
                        Parts.ToWorld(path, 0f, rng.Range(-0.45f, 0.45f) * path.Info.SizeZ, out float px, out float pz);
                        a.TargetX[i] = px;
                        a.TargetZ[i] = pz;
                        t.KeepInside(ref a.TargetX[i], ref a.TargetZ[i], 0.2f);
                    }
                    else for (int attempt = 0; attempt < 4; attempt++)
                    {
                        float ang = rng.Range(0f, 2f * (float)Math.PI), dist = rng.Range(minDist, maxDist);
                        float x = cx + (float)Math.Cos(ang) * dist, z = cz + (float)Math.Sin(ang) * dist;
                        t.KeepInside(ref x, ref z, 0.2f);
                        a.TargetX[i] = x;
                        a.TargetZ[i] = z;
                        if (!t.IsWater(x, z)) break;
                    }
                    // Thermoregulating: a frog that has found a good pocket (the cool under a fern on a hot
                    // day, a warm perch on a cool one) does not stroll off into much worse air. It stays put.
                    if (a.Kind[i] == AgentKind.Frog && a.Stage[i] > LifeStage.Tadpole && !c.World.Has(SandboxRules.PerfectClimate))
                    {
                        var sp = Sp(c);
                        float here = ComfortAt(c.World, sp, a.Genes[i], a.PosX[i], a.PosZ[i]);
                        if (ComfortAt(c.World, sp, a.Genes[i], a.TargetX[i], a.TargetZ[i]) < here - StayInGoodPocket)
                        {
                            a.TargetX[i] = a.PosX[i];
                            a.TargetZ[i] = a.PosZ[i];
                        }
                    }
                }
                a.Timer[i] = rng.Range(2f, 6f);
            }
            dx = a.TargetX[i] - a.PosX[i]; dz = a.TargetZ[i] - a.PosZ[i];
            if (dx * dx + dz * dz < 0.04f) Stop(a, i);
            else MoveToward(a, i, a.TargetX[i], a.TargetZ[i], speed);
            return BtStatus.Running;
        }

        private static BtStatus Flee(AgentContext c)
        {
            var a = c.Agents; int i = c.Index;
            var sp = SpeciesCatalog.Insect;
            int f = c.Hash.FindNearest(a, a.PosX[i], a.PosZ[i], sp.FleeRadius * 2f, AgentKind.Frog, -1, null, SpatialHash.LandFrogs);
            if (f < 0) { Stop(a, i); return BtStatus.Failure; }
            float dx = a.PosX[i] - a.PosX[f], dz = a.PosZ[i] - a.PosZ[f];
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-4f) { dx = 1f; dz = 0f; len = 1f; }
            // Run away with a little zig-zag, which also scatters a group of crickets.
            float jitter = c.Random.Range(-0.6f, 0.6f);
            float ux = dx / len, uz = dz / len;
            float rx = ux - uz * jitter, rz = uz + ux * jitter;
            float rl = (float)Math.Sqrt(rx * rx + rz * rz);
            a.VelX[i] = rx / rl * sp.FleeSpeed;
            a.VelZ[i] = rz / rl * sp.FleeSpeed;
            a.TargetX[i] = a.PosX[i] + a.VelX[i];
            a.TargetZ[i] = a.PosZ[i] + a.VelZ[i];
            return BtStatus.Running;
        }

        // ---------------------------------------------------------------- helpers

        private static float DistanceSq(AgentStore a, int i, int j)
        {
            float dx = a.PosX[j] - a.PosX[i], dz = a.PosZ[j] - a.PosZ[i];
            return dx * dx + dz * dz;
        }

        /// <summary>
        /// Share of its normal speed the agent being thought about can manage, from how warm it is.
        /// Set around each behaviour tree tick; <see cref="MoveToward"/> applies it.
        /// </summary>
        [ThreadStatic] private static float _pace;

        /// <summary>How fast an agent can move right now, as a share of normal, from the temperature where it is.</summary>
        public static float PaceOf(World world, AgentStore a, int i)
        {
            if (world.Has(SandboxRules.PerfectClimate)) return 1f;
            float temp = MicroClimate.TemperatureOf(world, a, i);
            if (a.Kind[i] == AgentKind.Insect) return Physiology.CricketPerformance(temp);
            if (a.Stage[i] <= LifeStage.Tadpole) return 1f;
            return Physiology.Performance(SpeciesCatalog.FrogOf(a, i), a.Genes[i], temp);
        }

        private static void MoveToward(AgentStore a, int i, float x, float z, float speed)
        {
            if (_pace > 0f) speed *= _pace;
            float dx = x - a.PosX[i], dz = z - a.PosZ[i];
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-4f || speed <= 0f) { Stop(a, i); return; }
            // Do not overshoot: arrive within one movement tick.
            float maxSpeed = len * MovementSystem.Rate;
            if (speed > maxSpeed) speed = maxSpeed;
            a.VelX[i] = dx / len * speed;
            a.VelZ[i] = dz / len * speed;
        }

        /// <summary>Stands still. A tiny velocity is kept so the agent still faces the same way.</summary>
        private static void Stop(AgentStore a, int i)
        {
            float len = (float)Math.Sqrt(a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i]);
            if (len < 1e-6f) return;
            a.VelX[i] = a.VelX[i] / len * 1e-4f;
            a.VelZ[i] = a.VelZ[i] / len * 1e-4f;
        }

        private static void Face(AgentStore a, int i, float x, float z)
        {
            float dx = x - a.PosX[i], dz = z - a.PosZ[i];
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-6f) return;
            a.VelX[i] = dx / len * 1e-4f;
            a.VelZ[i] = dz / len * 1e-4f;
        }
    }
}
