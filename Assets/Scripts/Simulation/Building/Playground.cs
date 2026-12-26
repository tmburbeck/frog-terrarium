using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>One point on a ride, in the piece's own space (before turning and sizing).</summary>
    public struct RidePoint
    {
        public float X, Y, Z;
        /// <summary>How fast the frog travels from the previous point to this one, in metres per second. Infinity = in no time at all (a teleport).</summary>
        public float Speed;
        /// <summary>Seconds the frog sits here after arriving (at the top of a slide, say).</summary>
        public float Wait;

        public RidePoint(float x, float y, float z, float speed, float wait = 0f)
        {
            X = x; Y = y; Z = z; Speed = speed; Wait = wait;
        }
    }

    /// <summary>How a frog rides a piece. Some traits change it (see <see cref="Playground.StyleFor"/>).</summary>
    public enum RideStyle : byte
    {
        Normal,
        /// <summary>Long legs: bounds up the ladder or the stairs in a couple of leaps.</summary>
        BigJump,
        /// <summary>Sticky toe pads (tree frogs) or claws: climbs back up the slide the wrong way for another go.</summary>
        Sticky,
    }

    /// <summary>What a playground piece does: the route a frog takes on it and how much fun that is.</summary>
    public sealed class PlayInfo
    {
        public PartKind Kind;
        /// <summary>How many frogs can ride it at once. Others wait their turn at the entry.</summary>
        public int Capacity;
        /// <summary>How much boredom one ride takes away (0 to 1).</summary>
        public float Relief;
        /// <summary>Uses power while a frog rides it (money mode), and whirrs: shy frogs nearby dislike the noise.</summary>
        public bool Powered;
        /// <summary>The route, from the entry (first point, on the piece's base) to where the frog lands.</summary>
        public RidePoint[] Route;
        /// <summary>The route for a big jumper, or null to use <see cref="Route"/>.</summary>
        public RidePoint[] JumpRoute;
        /// <summary>The route for a sticky-footed frog, or null to use <see cref="Route"/>.</summary>
        public RidePoint[] StickyRoute;
        /// <summary>For teleporter pads: the route on the partner pad, after the jump.</summary>
        public RidePoint[] ExitRoute;
        /// <summary>A lift whose car runs on its own timetable (see <see cref="Playground.ElevatorPhase"/>).</summary>
        public bool Elevator;
        /// <summary>Words for the frog inspector ("sliding down the slide").</summary>
        public string Doing;

        /// <summary>
        /// Gathering pieces (band instruments and rec room games): where each frog stands (or sits)
        /// and which way it faces, in the piece's own space. Null for rides. Frogs on a gathering
        /// piece stay put and wait until every spot of the group is filled, then play together
        /// for <see cref="Session"/> seconds (see <see cref="Playground.SessionOf"/>).
        /// </summary>
        public Socket[] Spots;
        /// <summary>How long a song or a match lasts once everyone is there, in seconds.</summary>
        public float Session;
        /// <summary>A band instrument: it plays together with every other instrument on the same stage.</summary>
        public bool Band;
        /// <summary>Words for the frog inspector while it waits for the others.</summary>
        public string Waiting;

        public bool Gathering => Spots != null;

        public RidePoint[] RouteFor(RideStyle style) =>
            style == RideStyle.BigJump && JumpRoute != null ? JumpRoute
            : style == RideStyle.Sticky && StickyRoute != null ? StickyRoute
            : Route;
    }

    /// <summary>
    /// The frog playground (Phase 5): slides, spiral staircases, air tunnels, elevators and
    /// teleporter pads that frogs ride by themselves when they are bored. Pieces are ordinary
    /// building parts, so they snap, stack, save and travel in blueprints like any other part.
    ///
    /// How it works:
    /// * While a tank has at least one playground piece, every land frog slowly gets bored
    ///   (<see cref="AgentStore.Play"/>): faster for young and bold frogs, slower for elders.
    /// * A bored frog may pick the Play goal (see BrainSystem). It walks to a piece's entry and, if
    ///   there is room, starts a ride (<see cref="StartRide"/>).
    /// * During a ride the frog follows the piece's route (<see cref="Advance"/>, called by
    ///   MovementSystem 30 times a second) instead of walking. Its brain rests until it lands.
    /// * Traits change the ride: long-legged frogs bound up in big leaps, and frogs with sticky toe
    ///   pads (tree frogs) or claws may climb back up a slide the wrong way for another go.
    /// * Landing takes boredom away and leaves a short glow of fun that adds comfort. If the frog
    ///   lands at the entry of another piece and is still a little bored, it goes straight on: pieces
    ///   snapped end to end become chains (tunnel into slide into pool).
    ///
    /// No upkeep: pieces never break or need refilling. Powered pieces (tunnels, elevators and
    /// teleporters) use a little power while a frog rides, and their whirring bothers shy frogs close by.
    ///
    /// Gathering pieces (the frog band's instruments and the rec room games) work differently: a frog
    /// stays at its spot and waits for the others (every instrument on the same stage, or an
    /// opponent at the other end of the table). Once everyone is there the band plays a song or the
    /// match runs for the piece's session time, then they all finish together; frogs nearby enjoy the
    /// show. A frog left waiting too long gives up. A forming band or a waiting player draws in frogs
    /// that are only a little bored. See <see cref="SessionOf"/>.
    /// </summary>
    public static class Playground
    {
        /// <summary>Boredom per second for an average adult (about four minutes from 0 to 1).</summary>
        public const float BoredomPerSecond = 1f / 240f;
        /// <summary>A frog thinks about playing once its boredom passes this.</summary>
        public const float PlayAbove = 0.35f;
        /// <summary>How quickly the glow of fun fades, per second.</summary>
        public const float FunFade = 1f / 90f;
        /// <summary>Comfort added right after a ride, fading with the fun.</summary>
        public const float FunComfort = 0.06f;
        /// <summary>Frogs only go to pieces within this distance, in metres.</summary>
        public const float SearchRadius = 12f;
        /// <summary>A frog this close to a piece's entry can get on, in metres.</summary>
        public const float BoardDistance = 0.3f;
        /// <summary>A frog landing this close to another piece's entry (times the piece's size) carries straight on.</summary>
        public const float ChainRadius = 0.75f;
        /// <summary>Speed of the little hop up onto a raised piece and the drop off a raised exit, in m/s.</summary>
        public const float HopSpeed = 2f;
        /// <summary>Frogs below this boldness are shy: they skip pieces that are busy and dislike noisy ones.</summary>
        public const float ShyBelow = 0.35f;
        /// <summary>Power used while a frog rides a powered piece, in money per second.</summary>
        public const float RidePower = 0.02f;
        /// <summary>Shy frogs this close to a powered piece in use (metres) lose some comfort to the noise.</summary>
        public const float NoiseRadius = 1.5f;
        public const float NoisePenalty = 0.1f;
        /// <summary>Stress every rider gets when a third frog squeezes into a lift.</summary>
        public const float SquabbleStress = 0.02f;

        /// <summary>Seconds a frog on a gathering piece waits for bandmates or an opponent before it gives up.</summary>
        public const float Patience = 40f;
        /// <summary>
        /// A frog only this bored (well below <see cref="PlayAbove"/>) still joins a band that is
        /// forming or a game where someone is waiting for an opponent nearby.
        /// </summary>
        public const float JoinAbove = 0.12f;
        /// <summary>A forming band or a waiting player pulls frogs in: it counts as this many metres closer per frog waiting.</summary>
        public const float FormingPull = 3f;
        /// <summary>Frogs within this distance of a band playing or a match going on enjoy watching, in metres.</summary>
        public const float AudienceRadius = 2.5f;
        /// <summary>How much fun watching gives (it adds comfort, like a ride) and how fast it takes boredom away, per second.</summary>
        public const float AudienceFun = 0.5f, AudienceRelief = 1f / 120f;
        /// <summary>Part of the usual boredom relief a frog gets when it gives up waiting.</summary>
        public const float GaveUpShare = 0.3f;

        /// <summary>Seconds of one skee-ball game: about nine balls, like a real lane.</summary>
        public const float SkeeBallGame = 25f;

        /// <summary>The elevator's timetable, in seconds: doors open at the bottom, going up, at the top, coming down.</summary>
        public const float LiftBottom = 3f, LiftUp = 3.5f, LiftTop = 4f, LiftDown = 3.5f;
        public const float LiftCycle = LiftBottom + LiftUp + LiftTop + LiftDown;
        /// <summary>How high the car rises, at normal size, in metres.</summary>
        public const float LiftRise = 1.4f;

        private static readonly RidePoint Instantly = new RidePoint(0f, 0f, 0f, float.PositiveInfinity);

        public static readonly PlayInfo[] All =
        {
            new PlayInfo
            {
                Kind = PartKind.Slide, Capacity = 2, Relief = 0.3f, Doing = "Sliding down the slide",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -1f, 0f),
                    new RidePoint(0f, 1f, -0.9f, 0.35f),          // up the ladder
                    new RidePoint(0f, 1f, -0.7f, 0.3f, 1f),       // a look round at the top
                    new RidePoint(0f, 0.15f, 0.85f, 1.8f),        // wheee
                    new RidePoint(0f, 0f, 1.25f, 1.6f),           // shot off the end
                },
                JumpRoute = new[]
                {
                    new RidePoint(0f, 0f, -1f, 0f),
                    new RidePoint(0f, 1.25f, -0.95f, 3f),         // one big bound...
                    new RidePoint(0f, 1f, -0.7f, 2f, 0.6f),       // ...and onto the top
                    new RidePoint(0f, 0.15f, 0.85f, 1.8f),
                    new RidePoint(0f, 0f, 1.25f, 1.6f),
                },
                StickyRoute = new[]
                {
                    new RidePoint(0f, 0f, -1f, 0f),
                    new RidePoint(0f, 1f, -0.9f, 0.35f),
                    new RidePoint(0f, 1f, -0.7f, 0.3f, 1f),
                    new RidePoint(0f, 0.15f, 0.85f, 1.8f, 0.4f),
                    new RidePoint(0f, 1f, -0.7f, 0.3f, 0.6f),     // sticky toes: back up the chute the wrong way
                    new RidePoint(0f, 0.15f, 0.85f, 1.8f),        // and again!
                    new RidePoint(0f, 0f, 1.25f, 1.6f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.SpiralStairs, Capacity = 2, Relief = 0.25f, Doing = "Climbing the spiral staircase",
                Route = Spiral(),
                JumpRoute = new[]
                {
                    new RidePoint(0f, 0f, -0.45f, 0f),
                    new RidePoint(0f, 0.8f, -0.2f, 3f, 0.3f),     // never mind the steps
                    new RidePoint(0f, 1.4f, 0.3f, 3f, 1.5f),
                    new RidePoint(0f, 1.55f, 0.55f, 2f),
                    new RidePoint(0f, 0.9f, 0.95f, 2.5f),
                    new RidePoint(0f, 0f, 1.15f, 2.5f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.AirTunnel, Capacity = 1, Relief = 0.35f, Powered = true, Doing = "Whooshing through the air tunnel",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -1.2f, 0f),
                    new RidePoint(0f, 0.1f, -1f, 0.6f),
                    new RidePoint(0f, 0.12f, -0.9f, 0.5f, 0.4f),  // the fan takes hold
                    new RidePoint(0f, 0.12f, 1.2f, 5f),           // whoosh
                    new RidePoint(0f, 0.35f, 1.45f, 2.5f),        // tumbling out
                    new RidePoint(0f, 0f, 1.8f, 2f),
                },
            },
            new PlayInfo
            {
                // The route only gives the entry and the landing: the car carries the frogs (see Advance).
                Kind = PartKind.Elevator, Capacity = 3, Relief = 0.3f, Powered = true, Elevator = true, Doing = "Riding the elevator",
                Route = new[] { new RidePoint(0f, 0f, -0.35f, 0f), new RidePoint(0f, 0f, 0.6f, HopSpeed) },
            },
            new PlayInfo
            {
                Kind = PartKind.Teleporter, Capacity = 1, Relief = 0.35f, Powered = true, Doing = "Teleporting",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.35f, 0f),
                    new RidePoint(0f, 0.1f, 0f, 0.6f, 1.2f),      // charging up...
                },
                ExitRoute = new[]
                {
                    new RidePoint(0f, 0.1f, 0f, float.PositiveInfinity, 0.6f), // ...pop! out of the partner pad
                    new RidePoint(0f, 0.3f, 0.4f, 1.5f),
                    new RidePoint(0f, 0f, 0.75f, 1.5f),
                },
            },

            // The climbing wall: pieces hanging on the back wall (the wall is behind them, at +Z).
            new PlayInfo
            {
                Kind = PartKind.WallLedge, Capacity = 2, Relief = 0.3f, Doing = "Climbing up to the wall ledge",
                Route = new[]
                {
                    new RidePoint(-0.32f, 0f, -0.75f, 0f),
                    new RidePoint(-0.32f, 0.05f, 0.12f, 0f),          // to the foot of the vine
                    new RidePoint(-0.32f, 1f, 0.14f, 0.3f),           // hand over hand up the vine
                    new RidePoint(-0.3f, 1.96f, 0.12f, 0.3f),
                    new RidePoint(0f, 1.97f, 0.1f, 0.3f),             // onto the shelf
                    new RidePoint(0.05f, 1.97f, 0f, 0.2f, 5f),        // turn round and look out over the tank
                    new RidePoint(0.1f, 1.3f, -0.6f, 2.5f),           // leap
                    new RidePoint(0.15f, 0f, -0.95f, 2.5f),
                },
                JumpRoute = new[]
                {
                    new RidePoint(0f, 0f, -0.75f, 0f),
                    new RidePoint(0f, 2.3f, -0.3f, 3f),               // who needs a vine?
                    new RidePoint(0.05f, 1.97f, 0f, 2f, 4f),
                    new RidePoint(0.1f, 1.3f, -0.6f, 2.5f),
                    new RidePoint(0.15f, 0f, -0.95f, 2.5f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.VineNet, Capacity = 2, Relief = 0.3f, Doing = "Clambering across the vine net",
                Route = new[]
                {
                    new RidePoint(-0.85f, 0f, -0.6f, 0f),
                    new RidePoint(-0.85f, 0.05f, 0f, 0f),
                    new RidePoint(-0.85f, 1.4f, 0f, 0.3f),            // up the left side
                    new RidePoint(-0.4f, 1.5f, 0f, 0.35f),            // across the top
                    new RidePoint(0f, 1.45f, 0f, 0.35f, 1.5f),
                    new RidePoint(0.45f, 1.55f, 0f, 0.35f),
                    new RidePoint(0.85f, 1.4f, 0f, 0.35f),
                    new RidePoint(0.85f, 0.1f, 0f, 0.4f),             // down the right side
                    new RidePoint(0.85f, 0f, -0.5f, 0f),
                },
                StickyRoute = new[]
                {
                    new RidePoint(-0.85f, 0f, -0.6f, 0f),
                    new RidePoint(-0.85f, 0.05f, 0f, 0f),
                    new RidePoint(-0.85f, 1.4f, 0f, 0.3f),
                    new RidePoint(0.85f, 1.5f, 0f, 0.35f),            // sticky toes: all the way across...
                    new RidePoint(-0.6f, 0.8f, 0f, 0.35f, 1f),        // ...back again lower down...
                    new RidePoint(0.85f, 1.4f, 0f, 0.35f),            // ...and across once more
                    new RidePoint(0.85f, 0.1f, 0f, 0.4f),
                    new RidePoint(0.85f, 0f, -0.5f, 0f),
                },
                JumpRoute = new[]
                {
                    new RidePoint(0f, 0f, -0.6f, 0f),
                    new RidePoint(0f, 1.2f, -0.1f, 3f),               // a bound into the middle of the net
                    new RidePoint(0f, 1.45f, 0f, 2f, 1f),
                    new RidePoint(0.45f, 1.55f, 0f, 0.35f),
                    new RidePoint(0.85f, 1.4f, 0f, 0.35f),
                    new RidePoint(0.85f, 0.1f, 0f, 0.4f),
                    new RidePoint(0.85f, 0f, -0.5f, 0f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.WallPlanter, Capacity = 1, Relief = 0.25f, Doing = "Resting in the wall planter",
                Route = new[]
                {
                    new RidePoint(-0.3f, 0f, -0.6f, 0f),
                    new RidePoint(-0.3f, 0.05f, 0.05f, 0f),
                    new RidePoint(-0.3f, 1.45f, 0.05f, 0.3f),         // up the twig ladder
                    new RidePoint(0.05f, 1.42f, 0.1f, 0.3f),          // into the pocket
                    new RidePoint(0.05f, 1.42f, 0.02f, 0.2f, 8f),     // a rest among the ferns, peeking out
                    new RidePoint(0.1f, 0.9f, -0.6f, 2.5f),
                    new RidePoint(0.12f, 0f, -0.85f, 2.5f),
                },
            },

            // Wall features (buildable backdrop part 4), also on the back wall.
            new PlayInfo
            {
                Kind = PartKind.WallWaterfall, Capacity = 2, Relief = 0.3f, Doing = "Sitting under the wall waterfall",
                Route = new[]
                {
                    new RidePoint(0.35f, 0f, -0.65f, 0f),
                    new RidePoint(0.25f, MadeShapes.BasinWater, -0.15f, 0.8f),   // a hop over the rim of the basin
                    new RidePoint(0.04f, MadeShapes.BasinWater, 0.03f, 0.3f, 6f), // sit in the spray
                    new RidePoint(-0.2f, MadeShapes.BasinWater, -0.2f, 0.4f),
                    new RidePoint(-0.3f, 0f, -0.75f, 1.5f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.WallCave, Capacity = 2, Relief = 0.25f, Doing = "Hiding in the wall cave",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.8f, 0f),
                    new RidePoint(0f, 0f, -0.35f, 0.3f),
                    new RidePoint(0.05f, MadeShapes.CaveBed, 0.12f, 0.3f),         // up onto the mossy bed inside
                    new RidePoint(0.06f, MadeShapes.CaveBed, 0.14f, 0.1f, 10f),    // curl up out of sight
                    new RidePoint(0.02f, 0f, -0.4f, 0.4f),
                    new RidePoint(0.1f, 0f, -0.85f, 0.4f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.BaskingRock, Capacity = 2, Relief = 0.25f, Doing = "Basking on the warm rock",
                Route = new[]
                {
                    new RidePoint(-0.36f, 0f, -0.6f, 0f),
                    new RidePoint(-0.36f, 0.34f, -0.12f, 1.2f),                    // up the steps
                    new RidePoint(-0.32f, 0.7f, 0f, 1.2f),
                    new RidePoint(-0.05f, MadeShapes.BaskTop, 0.02f, 1f),
                    new RidePoint(0.1f, MadeShapes.BaskTop, -0.04f, 0.2f, 8f),     // bask
                    new RidePoint(0.2f, 0.6f, -0.5f, 2.5f),                         // and hop down
                    new RidePoint(0.25f, 0f, -0.8f, 2.5f),
                },
            },

            // Landmarks (themed landmarks part 1): frogs climb them, sit on top and come back down.
            new PlayInfo
            {
                Kind = PartKind.Pyramid, Capacity = 3, Relief = 0.4f, Doing = "Climbing the pyramid",
                Route = new[]
                {
                    new RidePoint(0.12f, 0f, -1.2f, 0f),
                    new RidePoint(0.1f, PyramidY(0.1f, -1.15f), -1.15f, 0.6f),
                    new RidePoint(0.06f, PyramidY(0.06f, -0.6f), -0.6f, 0.35f),     // the long climb up the front face
                    new RidePoint(0f, PyramidY(0f, -0.15f), -0.15f, 0.3f, 8f),       // sit by the capstone and look out
                    new RidePoint(0.3f, PyramidY(0.3f, 0f), 0f, 0.6f),
                    new RidePoint(1.15f, PyramidY(1.15f, 0f), 0f, 2.6f),             // and slide down the side
                    new RidePoint(1.4f, 0f, 0f, 2f),
                },
                StickyRoute = new[]
                {
                    new RidePoint(0.12f, 0f, -1.2f, 0f),
                    new RidePoint(0.1f, PyramidY(0.1f, -1.15f), -1.15f, 0.6f),
                    new RidePoint(0.06f, PyramidY(0.06f, -0.6f), -0.6f, 0.5f),
                    new RidePoint(0f, PyramidY(0f, -0.15f), -0.15f, 0.4f, 4f),
                    new RidePoint(0f, PyramidY(0f, 0f) + 0.15f, 0f, 0.4f, 6f),        // sticky toes: right up onto the capstone
                    new RidePoint(0.3f, PyramidY(0.3f, 0f), 0f, 0.6f),
                    new RidePoint(1.15f, PyramidY(1.15f, 0f), 0f, 2.6f),
                    new RidePoint(1.4f, 0f, 0f, 2f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.FrogSphinx, Capacity = 2, Relief = 0.3f, Doing = "Sitting on the frog sphinx",
                Route = new[]
                {
                    new RidePoint(0.28f, 0f, -0.65f, 0f),
                    new RidePoint(0.28f, MadeShapes.SphinxPlinth, -0.45f, 0.8f),     // a hop onto the plinth beside a paw
                    new RidePoint(0.28f, MadeShapes.SphinxPlinth, 0.25f, 0.3f),      // along to the back leg
                    new RidePoint(0.08f, MadeShapes.SphinxBack, 0.2f, 0.5f),         // and up it
                    new RidePoint(0f, MadeShapes.SphinxBack, 0.05f, 0.2f, 8f),       // sit on its back
                    new RidePoint(0.15f, MadeShapes.SphinxPaws, -0.45f, 1.5f),        // hop down onto a paw
                    new RidePoint(0.2f, 0f, -0.85f, 1.5f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.SteppedTemple, Capacity = 3, Relief = 0.4f, Doing = "Climbing the temple stair",
                Route = TempleRoute(false),
                JumpRoute = TempleRoute(true),
            },

            // Landmarks part 2: the Japanese garden.
            new PlayInfo
            {
                Kind = PartKind.Pagoda, Capacity = 2, Relief = 0.45f, Doing = "Hopping up the pagoda",
                Route = PagodaRoute(),
            },
            new PlayInfo
            {
                Kind = PartKind.TeaHouse, Capacity = 3, Relief = 0.25f, Doing = "Sitting on the tea house veranda",
                Route = new[]
                {
                    new RidePoint(0.35f, 0f, -0.5f, 0f),
                    new RidePoint(0.35f, MadeShapes.TeaFloor, -0.36f, 0.8f),   // a hop up onto the veranda
                    new RidePoint(0.05f, MadeShapes.TeaFloor, -0.34f, 0.3f, 10f), // sit and watch the garden
                    new RidePoint(-0.3f, MadeShapes.TeaFloor, -0.34f, 0.3f),
                    new RidePoint(-0.36f, 0f, -0.62f, 1.5f),
                },
            },

            new PlayInfo
            {
                Kind = PartKind.Gazebo, Capacity = 3, Relief = 0.25f, Doing = "Sitting in the gazebo",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.85f, 0f),
                    new RidePoint(0f, MadeShapes.GazeboFloor, -0.55f, 0.8f),           // up the steps
                    new RidePoint(0f, MadeShapes.GazeboFloor, 0.3f, 0.3f),
                    new RidePoint(0f, MadeShapes.GazeboBench + 0.01f, 0.56f, 0.6f, 10f), // a hop onto the back bench, in the shade
                    new RidePoint(0f, MadeShapes.GazeboFloor, 0.25f, 0.6f),
                    new RidePoint(0f, MadeShapes.GazeboFloor, -0.55f, 0.3f),
                    new RidePoint(0f, 0f, -1.05f, 1.5f),
                },
            },

            // Landmarks part 3: the Chinese garden.
            new PlayInfo
            {
                Kind = PartKind.Pavilion, Capacity = 3, Relief = 0.25f, Doing = "Sitting in the garden pavilion",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.6f, 0f),
                    new RidePoint(0f, MadeShapes.PavilionFloor, -0.38f, 0.8f),          // up the steps
                    new RidePoint(0f, MadeShapes.PavilionFloor, 0.25f, 0.3f),
                    new RidePoint(0f, MadeShapes.PavilionBench + 0.01f, 0.4f, 0.6f, 10f), // a hop onto the back bench, in the shade
                    new RidePoint(0f, MadeShapes.PavilionFloor, 0.2f, 0.6f),
                    new RidePoint(0f, MadeShapes.PavilionFloor, -0.38f, 0.3f),
                    new RidePoint(0f, 0f, -0.72f, 1.5f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.Watchtower, Capacity = 2, Relief = 0.4f, Doing = "Climbing the watchtower",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.35f, 0f),
                    new RidePoint(0f, MadeShapes.WatchtowerDeck + 0.06f, -0.37f, 0.25f),       // up the front, clinging to the bricks
                    new RidePoint(0f, MadeShapes.WatchtowerDeck + 0.01f, -0.22f, 0.6f),        // over the battlements
                    new RidePoint(-0.12f, MadeShapes.WatchtowerDeck + 0.01f, -0.12f, 0.3f, 10f), // look out over the tank
                    new RidePoint(0f, MadeShapes.WatchtowerDeck + 0.12f, -0.42f, 2f),          // and leap off
                    new RidePoint(0f, 0f, -0.8f, 3f),
                },
            },

            // Landmarks part 4: old churches.
            new PlayInfo
            {
                Kind = PartKind.GothicChapel, Capacity = 2, Relief = 0.4f, Doing = "Sitting on the chapel roof",
                Route = new[]
                {
                    new RidePoint(0.47f, 0f, -0.9f, 0f),
                    new RidePoint(0.47f, 0f, -0.38f, 1f),                                  // along the side to a buttress
                    new RidePoint(0.46f, MadeShapes.ChapelWall - 0.05f, -0.38f, 0.3f),     // up it
                    new RidePoint(0.42f, 0.64f, -0.3f, 0.6f),                              // onto the eaves
                    new RidePoint(0f, MadeShapes.ChapelRidge + 0.03f, -0.2f, 0.4f),        // up the slates to the ridge
                    new RidePoint(0f, MadeShapes.ChapelRidge + 0.03f, 0.3f, 0.3f, 9f),     // sit along the ridge
                    new RidePoint(0.43f, 0.63f, 0.5f, 2f),                                 // slide down the roof
                    new RidePoint(0.62f, 0f, 0.6f, 2f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.BellTower, Capacity = 2, Relief = 0.4f, Doing = "Sitting by the bell",
                Route = new[]
                {
                    new RidePoint(0.15f, 0f, -0.3f, 0f),
                    new RidePoint(0.15f, MadeShapes.BelfryFloor + 0.04f, -0.31f, 0.25f),     // up the front, clinging to the stones
                    new RidePoint(0.14f, MadeShapes.BelfryFloor + 0.03f, -0.12f, 0.6f, 10f), // in through an arch, next to the bell
                    new RidePoint(0f, MadeShapes.BelfryFloor + 0.1f, -0.42f, 2f),            // and leap out
                    new RidePoint(0f, 0f, -0.75f, 3f),
                },
            },

            // Landmarks part 5: famous landmarks.
            new PlayInfo
            {
                Kind = PartKind.LeaningTower, Capacity = 2, Relief = 0.45f, Doing = "Walking round the leaning tower",
                Route = LeaningRoute(),
            },
            new PlayInfo
            {
                Kind = PartKind.LatticeTower, Capacity = 2, Relief = 0.4f, Doing = "Climbing the lattice tower",
                Route = LatticeRoute(),
            },
            new PlayInfo
            {
                Kind = PartKind.StandingStones, Capacity = 3, Relief = 0.25f, Doing = "Sitting on the altar stone",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -1f, 0f),
                    new RidePoint(0f, 0f, -0.55f, 0.8f),                                // in through the gap
                    new RidePoint(0.05f, MadeShapes.AltarTop + 0.01f, 0f, 0.8f, 9f),   // a hop up onto the altar stone
                    new RidePoint(-0.15f, 0f, -0.3f, 1f),
                    new RidePoint(0f, 0f, -1.1f, 1f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.ArenaRuin, Capacity = 3, Relief = 0.45f, Doing = "Running laps of the arena",
                Route = ArenaRoute(),
            },

            // Landmarks part 6, world tour: the Nordic lands.
            new PlayInfo
            {
                Kind = PartKind.Longhouse, Capacity = 3, Relief = 0.3f, Doing = "Sitting on the turf roof",
                Route = new[]
                {
                    new RidePoint(0.2f, 0f, -0.9f, 0f),
                    new RidePoint(0.2f, 0.3f, -0.92f, 0.3f),                               // up the end wall
                    new RidePoint(0.05f, MadeShapes.LonghouseRidge + 0.03f, -0.82f, 0.4f), // onto the turf
                    new RidePoint(0f, MadeShapes.LonghouseRidge + 0.03f, 0.2f, 0.5f, 9f),  // along the ridge, then sit
                    new RidePoint(0.38f, 0.3f, 0.35f, 1.5f),                               // down the grassy slope
                    new RidePoint(0.58f, 0f, 0.4f, 1.5f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.Longship, Capacity = 4, Relief = 0.3f, Doing = "Sailing in the longship",
                Route = new[]
                {
                    new RidePoint(0.3f, 0f, -0.9f, 0f),
                    new RidePoint(0.3f, 0f, -0.25f, 1f),                                   // along the side
                    new RidePoint(0.2f, 0.22f, -0.2f, 0.6f),                               // up over the shields
                    new RidePoint(0.05f, MadeShapes.LongshipDeck + 0.01f, 0.1f, 0.5f, 10f), // a seat on the deck
                    new RidePoint(0.24f, 0.22f, 0.25f, 0.8f),
                    new RidePoint(0.45f, 0f, 0.3f, 1.5f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.FishingCabin, Capacity = 3, Relief = 0.25f, Doing = "Fishing off the cabin deck",
                Route = new[]
                {
                    new RidePoint(0.3f, 0f, -0.5f, 0f),
                    new RidePoint(0.3f, MadeShapes.CabinDeck + 0.01f, -0.38f, 0.8f),      // a hop up onto the deck
                    new RidePoint(0.3f, MadeShapes.CabinDeck + 0.01f, -0.44f, 0.3f, 10f), // sit at the edge, watching the water
                    new RidePoint(0.3f, 0f, -0.68f, 1.5f),
                },
            },

            // Landmarks part 7, world tour: the Middle East and North Africa.
            new PlayInfo
            {
                Kind = PartKind.Minaret, Capacity = 2, Relief = 0.4f, Doing = "Walking round the minaret balcony",
                Route = MinaretRoute(),
            },
            new PlayInfo
            {
                Kind = PartKind.CourtyardFountain, Capacity = 3, Relief = 0.25f, Doing = "Sitting on the fountain's rim",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.7f, 0f),
                    new RidePoint(0f, 0f, -0.42f, 0.8f),
                    new RidePoint(0f, MadeShapes.FountainRim + 0.01f, -0.33f, 0.6f, 9f),  // a hop up onto the rim, by the water
                    new RidePoint(0.22f, 0f, -0.5f, 1f),
                    new RidePoint(0.22f, 0f, -0.82f, 1f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.SoukStall, Capacity = 1, Relief = 0.25f, Doing = "Sitting among the spices",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.3f, 0f),
                    new RidePoint(0f, MadeShapes.SoukCounter + 0.01f, -0.17f, 0.8f, 10f),
                    new RidePoint(0f, 0f, -0.45f, 1.2f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.DesertTent, Capacity = 3, Relief = 0.25f, Doing = "Lounging on a cushion in the tent",
                Route = new[]
                {
                    new RidePoint(0.1f, 0f, -0.45f, 0f),
                    new RidePoint(0.05f, MadeShapes.TentRug + 0.01f, -0.05f, 0.6f),
                    new RidePoint(0f, MadeShapes.TentCushion, 0.24f, 0.5f, 12f),           // flop onto a cushion
                    new RidePoint(-0.1f, MadeShapes.TentRug + 0.01f, -0.1f, 0.6f),
                    new RidePoint(-0.1f, 0f, -0.6f, 1f),
                },
            },

            // Landmarks part 8, world tour: Mexico and Latin America.
            new PlayInfo
            {
                Kind = PartKind.Hacienda, Capacity = 3, Relief = 0.25f, Doing = "Sitting on the hacienda fountain",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.65f, 0f),
                    new RidePoint(0f, 0f, -0.34f, 0.8f),
                    new RidePoint(0f, MadeShapes.HaciendaRim + 0.01f, -0.24f, 0.6f, 9f),  // a hop up onto the tiled rim
                    new RidePoint(0.22f, 0f, -0.36f, 1f),
                    new RidePoint(0.22f, 0f, -0.75f, 1f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.AndeanTerraces, Capacity = 2, Relief = 0.35f, Doing = "Climbing the Andean terraces",
                Route = TerraceRoute(),
            },

            // Landmarks part 9, world tour: Africa.
            new PlayInfo
            {
                Kind = PartKind.StoneEnclosure, Capacity = 3, Relief = 0.3f, Doing = "Sitting in the stone enclosure",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.8f, 0f),
                    new RidePoint(0f, 0f, -0.5f, 0.8f),                                         // in through the opening
                    new RidePoint(MadeShapes.EnclosurePlatformAt.X, 0f, MadeShapes.EnclosurePlatformAt.Z - 0.2f, 0.8f),
                    new RidePoint(MadeShapes.EnclosurePlatformAt.X, MadeShapes.EnclosurePlatform + 0.01f, MadeShapes.EnclosurePlatformAt.Z, 0.6f, 10f),
                    new RidePoint(0.05f, 0f, -0.45f, 0.9f),
                    new RidePoint(0.05f, 0f, -0.95f, 1f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.BaobabTreeHouse, Capacity = 2, Relief = 0.4f, Doing = "Up in the baobab tree house",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.6f, 0f),
                    new RidePoint(0f, 0.02f, -0.56f, 0.5f),                                     // onto the rope ladder
                    new RidePoint(0f, MadeShapes.BaobabDeck + 0.02f, -0.52f, 0.22f),            // up rung by rung
                    new RidePoint(0f, MadeShapes.BaobabDeck + 0.01f, -0.38f, 0.5f, 10f),        // a sit on the deck
                    new RidePoint(-0.3f, MadeShapes.BaobabDeck + 0.01f, -0.28f, 0.5f, 3f),
                    new RidePoint(-0.35f, MadeShapes.BaobabDeck + 0.12f, -0.5f, 1.2f),          // a leap off the deck
                    new RidePoint(-0.4f, 0f, -0.75f, 2.5f),
                },
            },

            // Landmarks part 10, world tour: South and Southeast Asia.
            new PlayInfo
            {
                Kind = PartKind.ChhatriPalace, Capacity = 3, Relief = 0.35f, Doing = "Up on the palace roof terrace",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.65f, 0f),
                    new RidePoint(0f, MadeShapes.PalaceTerrace + 0.01f, -0.42f, 0.3f),         // up the front stair
                    new RidePoint(0.3f, MadeShapes.PalaceTerrace + 0.01f, -0.05f, 0.5f, 10f),  // a sit by a chhatri
                    new RidePoint(0f, MadeShapes.PalaceTerrace + 0.01f, -0.42f, 0.5f),
                    new RidePoint(0f, 0f, -0.72f, 0.4f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.Stepwell, Capacity = 3, Relief = 0.3f, Doing = "Hopping down the stepwell steps",
                Route = StepwellRoute(),
            },
            new PlayInfo
            {
                Kind = PartKind.StiltHouse, Capacity = 2, Relief = 0.3f, Doing = "Sitting on the stilt house veranda",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.5f, 0f),
                    new RidePoint(0f, 0.02f, -0.49f, 0.5f),                                     // onto the ladder
                    new RidePoint(0f, MadeShapes.StiltFloor + 0.01f, -0.4f, 0.25f),
                    new RidePoint(0.15f, MadeShapes.StiltFloor + 0.01f, -0.35f, 0.5f, 10f),
                    new RidePoint(0f, MadeShapes.StiltFloor + 0.01f, -0.42f, 0.5f),
                    new RidePoint(0f, 0.02f, -0.49f, 0.4f),
                    new RidePoint(0f, 0f, -0.6f, 0.6f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.TempleTower, Capacity = 3, Relief = 0.35f, Doing = "Climbing the temple stair",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.7f, 0f),
                    new RidePoint(0f, MadeShapes.TempleTerraces * MadeShapes.TempleTerraceRise + 0.01f, -0.38f, 0.25f),
                    new RidePoint(0.2f, MadeShapes.TempleTerraces * MadeShapes.TempleTerraceRise + 0.01f, -0.3f, 0.5f, 10f),
                    new RidePoint(0f, MadeShapes.TempleTerraces * MadeShapes.TempleTerraceRise + 0.01f, -0.38f, 0.5f),
                    new RidePoint(0f, 0f, -0.75f, 0.4f),
                },
            },

            // Landmarks part 11, world tour: Europe and the Pacific.
            new PlayInfo
            {
                Kind = PartKind.DutchWindmill, Capacity = 2, Relief = 0.4f, Doing = "Walking round the windmill gallery",
                Route = MillRoute(),
            },
            new PlayInfo
            {
                Kind = PartKind.SwissChalet, Capacity = 2, Relief = 0.3f, Doing = "Sitting on the chalet balcony among the flowers",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.5f, 0f),
                    new RidePoint(0.48f, 0f, -0.2f, 0.8f),                                      // round to the foot of the stair
                    new RidePoint(0.48f, MadeShapes.ChaletBalcony + 0.01f, -0.45f, 0.3f),       // up the stair
                    new RidePoint(0.1f, MadeShapes.ChaletBalcony + 0.01f, -0.45f, 0.5f, 10f),   // a sit among the flowers
                    new RidePoint(0.1f, MadeShapes.ChaletBalcony + 0.1f, -0.58f, 1.2f),         // a hop off the balcony
                    new RidePoint(0.1f, 0f, -0.7f, 2f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.MoaiHeads, Capacity = 3, Relief = 0.3f, Doing = "Sitting at the feet of the moai",
                Route = new[]
                {
                    new RidePoint(0.3f, 0f, -0.225f, 0f),
                    new RidePoint(0.3f, MadeShapes.AhuTop + 0.01f, -0.12f, 0.6f, 12f),
                    new RidePoint(0.3f, 0f, -0.4f, 0.8f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.OverwaterHut, Capacity = 2, Relief = 0.3f, Doing = "Sitting on the deck of the overwater hut",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.45f, 0f),
                    new RidePoint(0f, 0.02f, -0.5f, 0.5f),                                      // onto the ladder
                    new RidePoint(0f, MadeShapes.OverwaterDeck + 0.01f, -0.38f, 0.25f),
                    new RidePoint(0.22f, MadeShapes.OverwaterDeck + 0.01f, -0.36f, 0.5f, 10f),  // a sit at the deck's edge
                    new RidePoint(0.22f, MadeShapes.OverwaterDeck + 0.1f, -0.52f, 1.2f),        // a leap into the water
                    new RidePoint(0.25f, 0f, -0.7f, 2f),
                },
            },

            // Landmarks part 12: a Western frontier town.
            new PlayInfo
            {
                Kind = PartKind.Saloon, Capacity = 2, Relief = 0.3f, Doing = "Up on the saloon balcony",
                Route = new[]
                {
                    new RidePoint(0f, 0f, -0.5f, 0f),
                    new RidePoint(0.56f, 0f, -0.45f, 0.8f),
                    new RidePoint(0.56f, 0f, 0.18f, 0.8f),                                      // round to the foot of the stair
                    new RidePoint(0.56f, MadeShapes.SaloonBalcony + 0.01f, -0.18f, 0.3f),       // up the side stair
                    new RidePoint(0.2f, MadeShapes.SaloonBalcony + 0.01f, -0.32f, 0.5f, 10f),   // a sit on the balcony
                    new RidePoint(0.2f, MadeShapes.SaloonBalcony + 0.1f, -0.48f, 1.2f),         // a leap off the balcony
                    new RidePoint(0.2f, 0f, -0.62f, 2f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.GeneralStore, Capacity = 1, Relief = 0.25f, Doing = "Sitting on a barrel outside the store",
                Route = new[]
                {
                    new RidePoint(-0.67f, 0f, -0.45f, 0f),
                    new RidePoint(-0.67f, MadeShapes.BarrelTop + 0.01f, -0.27f, 0.6f, 10f),
                    new RidePoint(-0.67f, 0f, -0.55f, 0.8f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.WaterTower, Capacity = 2, Relief = 0.4f, Doing = "Walking round the water tower",
                Route = TowerWalkRoute(),
            },

            // Landmarks part 13: the wild West out on the open range.
            new PlayInfo
            {
                Kind = PartKind.CoveredWagon, Capacity = 2, Relief = 0.3f, Doing = "Riding in the covered wagon",
                Route = new[]
                {
                    new RidePoint(0.3f, 0f, -0.275f, 0f),
                    new RidePoint(0.5f, 0f, -0.05f, 0.6f),                                       // round to the back
                    new RidePoint(0.33f, MadeShapes.WagonFloor + 0.01f, 0f, 0.4f),              // hop up into the wagon
                    new RidePoint(0.02f, MadeShapes.WagonFloor + 0.01f, 0.05f, 0.6f, 10f),      // a ride under the canvas
                    new RidePoint(0.33f, MadeShapes.WagonFloor + 0.01f, 0f, 0.6f),
                    new RidePoint(0.5f, 0f, 0.05f, 0.4f),                                       // hop down at the back
                    new RidePoint(0.3f, 0f, -0.33f, 0.8f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.MineEntrance, Capacity = 1, Relief = 0.3f, Doing = "Sitting in the mine cart",
                Route = new[]
                {
                    new RidePoint(0.12f, 0f, -0.45f, 0f),
                    new RidePoint(0f, MadeShapes.CartTop + 0.01f, MadeShapes.CartZ, 0.5f, 8f),  // hop into the ore cart
                    new RidePoint(-0.12f, 0f, -0.2f, 0.5f),                                     // hop out by the tunnel
                    new RidePoint(0f, 0f, -0.05f, 0.6f, 3f),                                    // a peek into the mine
                    new RidePoint(0.1f, 0f, -0.48f, 1.2f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.LogCabin, Capacity = 1, Relief = 0.25f, Doing = "Sitting on the woodpile",
                Route = new[]
                {
                    new RidePoint(-0.3f, 0f, -0.45f, 0f),
                    new RidePoint(-0.52f, 0f, -0.12f, 0.8f),
                    new RidePoint(-0.46f, MadeShapes.WoodpileTop + 0.01f, 0.02f, 0.4f, 10f),     // up onto the logs
                    new RidePoint(-0.53f, 0f, -0.15f, 0.5f),
                    new RidePoint(-0.3f, 0f, -0.48f, 0.8f),
                },
            },
            new PlayInfo
            {
                Kind = PartKind.Campfire, Capacity = 2, Relief = 0.3f, Doing = "Warming up by the campfire",
                Route = new[]
                {
                    new RidePoint(0.05f, 0f, -0.35f, 0f),
                    new RidePoint(0.05f, MadeShapes.CampSeat + 0.005f, -0.25f, 0.4f, 12f),      // a sit on the log by the fire
                    new RidePoint(-0.05f, 0f, -0.4f, 0.5f),
                },
            },

            // The frog band: each instrument has one frog. Instruments on the same stage play together.
            Gather(PartKind.Microphone, 0.5f, 36f, true, true, "Singing with the band", "Waiting at the microphone for the rest of the band",
                new Socket(0f, 0f, -0.1f, 0f, 1f)),
            Gather(PartKind.Guitar, 0.5f, 36f, true, true, "Playing guitar in the band", "Tuning the guitar while the band gathers",
                new Socket(-0.04f, 0f, -0.06f, 0f, 1f)),
            Gather(PartKind.BassGuitar, 0.5f, 36f, true, true, "Playing bass in the band", "Tuning the bass while the band gathers",
                new Socket(-0.04f, 0f, -0.06f, 0f, 1f)),
            Gather(PartKind.DrumKit, 0.5f, 36f, true, false, "Playing the drums in the band", "Tapping the drumsticks, waiting for the band",
                new Socket(0f, 0.1f, -0.24f, 0f, 1f)),

            // Rec room games: two frogs face each other (skee-ball is for one).
            Gather(PartKind.AirHockey, 0.4f, 30f, false, true, "Playing air hockey", "Waiting at the air hockey table for someone to play",
                new Socket(0f, 0.08f, -0.68f, 0f, 1f), new Socket(0f, 0.08f, 0.68f, 0f, -1f)),
            Gather(PartKind.Foosball, 0.4f, 30f, false, false, "Playing foosball", "Waiting at the foosball table for someone to play",
                new Socket(0f, 0.12f, -0.62f, 0f, 1f), new Socket(0f, 0.12f, 0.62f, 0f, -1f)),
            Gather(PartKind.PingPong, 0.4f, 30f, false, false, "Playing ping pong", "Waiting at the ping pong table for someone to play",
                new Socket(0f, 0.06f, -0.82f, 0f, 1f), new Socket(0f, 0.06f, 0.82f, 0f, -1f)),
            Gather(PartKind.CupPong, 0.4f, 30f, false, false, "Playing cup pong", "Waiting at the cup pong table for someone to play",
                new Socket(0f, 0.06f, -0.72f, 0f, 1f), new Socket(0f, 0.06f, 0.72f, 0f, -1f)),
            Gather(PartKind.SkeeBall, 0.3f, SkeeBallGame, false, true, "Playing skee-ball", "Playing skee-ball",
                new Socket(0f, 0.04f, -0.72f, 0f, 1f)),
            Gather(PartKind.BallCourt, 0.4f, 30f, false, false, "Playing the ball game", "Waiting at the ball court for someone to play",
                new Socket(0f, MadeShapes.CourtFloor, -0.74f, 0f, 1f), new Socket(0f, MadeShapes.CourtFloor, 0.74f, 0f, -1f)),
        };

        /// <summary>
        /// Up the pagoda from roof to roof, round it a side at a time (front, right, back, left,
        /// front), a long sit on the top roof, then one big leap off the front to the ground.
        /// </summary>
        private static RidePoint[] PagodaRoute()
        {
            var i = Parts.Info(PartKind.Pagoda);
            var route = new List<RidePoint> { new RidePoint(0f, 0f, -0.5f * i.SizeZ, 0f) };
            for (int k = 0; k < MadeShapes.PagodaStoreys; k++)
            {
                MadeShapes.PagodaPerch(i.SizeX, i.SizeY, k, 0.45f, out float d, out float y);
                double a = Math.PI * 0.5 * k; // front, right, back, left, front
                float x = (float)Math.Sin(a) * d, z = -(float)Math.Cos(a) * d;
                route.Add(new RidePoint(x, y + 0.01f, z, 1.6f, k == MadeShapes.PagodaStoreys - 1 ? 9f : 0.6f));
            }
            route.Add(new RidePoint(0f, 0.9f, -0.85f, 3f));   // the leap
            route.Add(new RidePoint(0f, 0f, -1.05f, 3f));
            return route.ToArray();
        }

        /// <summary>Up the front of the leaning tower to its third gallery, once round it, a rest at the back, then a leap.</summary>
        private static RidePoint[] LeaningRoute()
        {
            var i = Parts.Info(PartKind.LeaningTower);
            float s = i.SizeZ;
            var route = new List<RidePoint> { new RidePoint(0f, 0f, -0.5f * i.SizeZ, 0f) };
            var outside = MadeShapes.TowerGalleryPoint(s, i.SizeY, 2, 0, true);
            route.Add(new RidePoint(outside.X, outside.Y, outside.Z, 0.25f));         // up the marble
            for (int k = 0; k <= 6; k++)
            {
                var p = MadeShapes.TowerGalleryPoint(s, i.SizeY, 2, k * 60.0);
                route.Add(new RidePoint(p.X, p.Y + 0.01f, p.Z, 0.5f, k == 3 ? 6f : 0f)); // round the gallery, a rest at the back
            }
            route.Add(new RidePoint(outside.X, outside.Y + 0.08f, outside.Z - 0.1f, 2f)); // the leap
            route.Add(new RidePoint(0f, 0f, -0.75f, 3f));
            return route.ToArray();
        }

        /// <summary>Up the front left leg of the lattice tower to its first deck, a long look round, then a leap.</summary>
        private static RidePoint[] LatticeRoute()
        {
            var i = Parts.Info(PartKind.LatticeTower);
            float Half(float y) => MadeShapes.LatticeHalf(i.SizeX, i.SizeY, y) + 0.02f;
            float d = MadeShapes.LatticeDeck1;
            return new[]
            {
                new RidePoint(0f, 0f, -0.5f * i.SizeZ, 0f),
                new RidePoint(-Half(0f), 0f, -Half(0f), 1f),
                new RidePoint(-Half(0.25f), 0.25f, -Half(0.25f), 0.3f),
                new RidePoint(-Half(d), d + 0.02f, -Half(d), 0.3f),
                new RidePoint(-0.12f, d + 0.01f, -0.12f, 0.5f, 10f),
                new RidePoint(0f, d + 0.1f, -Half(d) - 0.1f, 2f),
                new RidePoint(0f, 0f, -0.8f, 3f),
            };
        }

        /// <summary>Over the crumbled front wall, down the seats, two laps of the sandy floor and out again.</summary>
        private static RidePoint[] ArenaRoute()
        {
            var i = Parts.Info(PartKind.ArenaRuin);
            float hz = 0.5f * i.SizeZ, squash = i.SizeZ / i.SizeX, rx = 0.28f * i.SizeX;
            var route = new List<RidePoint>
            {
                new RidePoint(0f, 0f, -hz, 0f),
                new RidePoint(0f, 0.34f, -hz + 0.08f, 0.6f),                  // a scramble over the broken wall
                new RidePoint(0f, MadeShapes.ArenaFloor, -rx * squash, 1f),  // down the seats
            };
            for (int k = 1; k <= 16; k++)
            {
                double a = Math.PI * 2 * k / 8;
                route.Add(new RidePoint(-(float)Math.Sin(a) * rx, MadeShapes.ArenaFloor, -(float)Math.Cos(a) * rx * squash, 1.6f));
            }
            route.Add(new RidePoint(0f, 0.34f, -hz + 0.08f, 1f));
            route.Add(new RidePoint(0f, 0f, -hz - 0.15f, 1.5f));
            return route.ToArray();
        }

        /// <summary>Up the minaret to its lower balcony, once round it, a rest at the back, then a leap.</summary>
        private static RidePoint[] MinaretRoute()
        {
            var i = Parts.Info(PartKind.Minaret);
            float y = MadeShapes.MinaretBalcony + 0.01f, half = 0.5f * i.SizeZ, ring = i.SizeX * 0.3f + 0.035f;
            var route = new List<RidePoint>
            {
                new RidePoint(0f, 0f, -half, 0f),
                new RidePoint(0f, 0.4f, -half - 0.01f, 0.3f),                                  // up the base
                new RidePoint(0f, MadeShapes.MinaretBalcony - 0.06f, -ring - 0.04f, 0.25f),   // up the shaft
            };
            for (int k = 0; k <= 6; k++)
            {
                double a = Math.PI * 2 * k / 6;
                route.Add(new RidePoint((float)Math.Sin(a) * ring, y, -(float)Math.Cos(a) * ring, 0.5f, k == 3 ? 6f : 0f));
            }
            route.Add(new RidePoint(0f, y + 0.08f, -ring - 0.15f, 2f));
            route.Add(new RidePoint(0f, 0f, -0.6f, 3f));
            return route.ToArray();
        }

        /// <summary>Up the terrace stair step by step, a sit on the top terrace, then back down.</summary>
        private static RidePoint[] TerraceRoute()
        {
            var i = Parts.Info(PartKind.AndeanTerraces);
            var route = new List<RidePoint> { new RidePoint(0f, 0f, -0.5f * i.SizeZ, 0f) };
            var down = new List<RidePoint>();
            for (int k = 0; k < MadeShapes.TerraceSteps; k++)
            {
                MadeShapes.TerraceAt(i.SizeZ, k, out float top, out float front);
                var step = new RidePoint(0f, top - 0.5f * MadeShapes.TerraceRise + 0.01f, front - 0.05f, 0.35f);
                var level = new RidePoint(0f, top + 0.01f, front + 0.05f, 0.35f, k == MadeShapes.TerraceSteps - 1 ? 8f : 0f);
                route.Add(step);
                route.Add(level);
                down.Insert(0, new RidePoint(step.X + 0.05f, step.Y, step.Z, 0.45f));
            }
            route.AddRange(down);
            route.Add(new RidePoint(0.05f, 0f, -0.5f * i.SizeZ - 0.1f, 0.6f));
            return route.ToArray();
        }

        /// <summary>Up onto the stepwell's rim, down the steps to the water for a drink, then back up and out.</summary>
        private static RidePoint[] StepwellRoute()
        {
            var i = Parts.Info(PartKind.Stepwell);
            float half = i.SizeZ * 0.5f - 0.1f;
            var route = new List<RidePoint>
            {
                new RidePoint(0f, 0f, -0.5f * i.SizeZ, 0f),
                new RidePoint(0f, MadeShapes.StepwellRim + 0.01f, -half - 0.04f, 0.4f),      // a hop up onto the rim
            };
            var up = new List<RidePoint>();
            float lastInset = 0f;
            for (int k = 0; k < MadeShapes.StepwellFlights; k++)
            {
                MadeShapes.StepwellStep(i.SizeZ, k, out float top, out float inset);
                var step = new RidePoint(0f, top + 0.01f, -(half - inset) - 0.03f, 0.4f);
                route.Add(step);
                up.Insert(0, new RidePoint(0.04f, step.Y, step.Z, 0.45f));
                lastInset = inset;
            }
            route.Add(new RidePoint(0f, MadeShapes.StepwellWater + 0.01f, -(half - lastInset) + 0.06f, 0.4f, 8f)); // a drink at the water
            route.AddRange(up);
            route.Add(new RidePoint(0.04f, MadeShapes.StepwellRim + 0.01f, -half - 0.04f, 0.45f));
            route.Add(new RidePoint(0.04f, 0f, -0.5f * i.SizeZ - 0.1f, 0.6f));
            return route.ToArray();
        }

        /// <summary>Up the windmill's ladder to the gallery, once round it, a rest at the back, then down again.</summary>
        private static RidePoint[] MillRoute()
        {
            var i = Parts.Info(PartKind.DutchWindmill);
            float y = MadeShapes.MillGallery + 0.01f, ring = 0.36f;
            var route = new List<RidePoint>
            {
                new RidePoint(0f, 0f, -0.5f * i.SizeZ, 0f),
                new RidePoint(0f, 0.02f, -0.45f, 0.5f),                                         // onto the ladder
                new RidePoint(0f, y, -ring - 0.03f, 0.25f),                                     // up to the gallery
            };
            for (int k = 0; k <= 8; k++)
            {
                double a = Math.PI * 2 * k / 8;
                route.Add(new RidePoint((float)Math.Sin(a) * ring, y, -(float)Math.Cos(a) * ring, 0.45f, k == 4 ? 6f : 0f));
            }
            route.Add(new RidePoint(0f, 0.02f, -0.45f, 0.35f));
            route.Add(new RidePoint(0f, 0f, -0.6f, 0.6f));
            return route.ToArray();
        }

        /// <summary>Up the water tower's ladder to the walkway, once round the tank, then down again.</summary>
        private static RidePoint[] TowerWalkRoute()
        {
            var i = Parts.Info(PartKind.WaterTower);
            float y = MadeShapes.TankWalk + 0.01f, ring = i.SizeX * 0.5f - 0.06f;
            var route = new List<RidePoint>
            {
                new RidePoint(0f, 0f, -0.5f * i.SizeZ, 0f),
                new RidePoint(0f, 0.02f, -0.28f, 0.5f),                                         // onto the ladder
                new RidePoint(0f, y, -ring, 0.25f),                                             // up to the walkway
            };
            for (int k = 0; k <= 8; k++)
            {
                double a = Math.PI * 2 * k / 8;
                route.Add(new RidePoint((float)Math.Sin(a) * ring, y, -(float)Math.Cos(a) * ring, 0.45f, k == 4 ? 6f : 0f));
            }
            route.Add(new RidePoint(0f, 0.02f, -0.28f, 0.35f));
            route.Add(new RidePoint(0f, 0f, -0.45f, 0.6f));
            return route.ToArray();
        }

        private static float PyramidY(float x, float z)
        {
            var i = Parts.Info(PartKind.Pyramid);
            return MadeShapes.PyramidSurface(i.SizeX, i.SizeY, x, z) + 0.01f;
        }

        /// <summary>Up the temple stair (a big jumper takes it in three leaps), a rest in the shrine door, and back down.</summary>
        private static RidePoint[] TempleRoute(bool leaps)
        {
            var i = Parts.Info(PartKind.SteppedTemple);
            MadeShapes.TempleStair(i.SizeX, i.SizeY, out float foot, out float top, out float topY);
            var route = new List<RidePoint> { new RidePoint(0f, 0f, foot, 0f) };
            int legs = leaps ? 3 : 6;
            for (int k = 1; k <= legs; k++)
            {
                float t = k / (float)legs;
                route.Add(new RidePoint(0f, topY * t + 0.01f, foot + (top - foot) * t, leaps ? 1.4f : 0.3f, leaps && k < legs ? 0.3f : 0f));
            }
            route.Add(new RidePoint(0f, topY, top + 0.17f, 0.3f, 10f));      // rest in the shrine doorway
            route.Add(new RidePoint(0.06f, topY, top, 0.3f));
            route.Add(new RidePoint(0.1f, topY * 0.5f + 0.01f, (foot + top) * 0.5f, 0.6f)); // back down, carefully
            route.Add(new RidePoint(0.12f, 0.01f, foot, 0.6f));
            route.Add(new RidePoint(0.2f, 0f, foot - 0.3f, 0.6f));
            return route.ToArray();
        }

        private static PlayInfo Gather(PartKind kind, float relief, float session, bool band, bool powered, string doing, string waiting, params Socket[] spots) =>
            new PlayInfo
            {
                Kind = kind, Capacity = spots.Length, Relief = relief, Session = session, Band = band, Powered = powered,
                Doing = doing, Waiting = waiting, Spots = spots,
                // The route is only where the frog gets on (its first spot); it stays at its spot, see RideSpot.
                Route = new[] { new RidePoint(spots[0].X, 0f, spots[0].Z, 0f) },
            };

        /// <summary>One and a half turns round the post, slowly, then a leap off the front.</summary>
        private static RidePoint[] Spiral()
        {
            var route = new List<RidePoint> { new RidePoint(0f, 0f, -0.45f, 0f) };
            const int steps = 12;
            const float radius = 0.3f, top = 1.4f;
            for (int k = 0; k <= steps; k++)
            {
                // Clockwise from the back (180°) through one and a half turns to the front.
                double angle = (180.0 + 540.0 * k / steps) * Math.PI / 180.0;
                float y = 0.05f + (top - 0.05f) * k / steps;
                route.Add(new RidePoint(radius * (float)Math.Sin(angle), y, radius * (float)Math.Cos(angle), 0.35f, k == steps ? 1.5f : 0f));
            }
            route.Add(new RidePoint(0f, top + 0.15f, 0.55f, 2f));   // leap
            route.Add(new RidePoint(0f, 0.9f, 0.95f, 2.5f));
            route.Add(new RidePoint(0f, 0f, 1.15f, 2.5f));          // land
            return route.ToArray();
        }

        public static bool IsPiece(PartKind kind) => InfoOf(kind) != null;

        /// <summary>True for band instruments and rec room games, where frogs gather and play together.</summary>
        public static bool IsGathering(PartKind kind) => InfoOf(kind)?.Spots != null;

        /// <summary>The playground details of a kind of part, or null if it is not a playground piece.</summary>
        public static PlayInfo InfoOf(PartKind kind) => (_byKind ?? BuildTables())[(int)kind];

        // Looked up by kind in a table, since the frog brains ask thousands of times a tick.
        private static PlayInfo[] _byKind;
        private static float[] _reach;

        private static PlayInfo[] BuildTables()
        {
            var table = new PlayInfo[256];
            var reach = new float[256];
            foreach (var info in All)
            {
                int k = (int)info.Kind;
                if (table[k] != null) continue;
                table[k] = info;
                float r = 0f;
                if (info.Route != null && info.Route.Length > 0) r = (float)Math.Sqrt(info.Route[0].X * info.Route[0].X + info.Route[0].Z * info.Route[0].Z);
                if (info.Spots != null)
                    foreach (var spot in info.Spots) r = Math.Max(r, (float)Math.Sqrt(spot.X * spot.X + spot.Z * spot.Z));
                reach[k] = r;
            }
            _reach = reach;
            _byKind = table;
            return table;
        }

        /// <summary>
        /// How far from a piece's centre its entry or any of its spots can be, in metres at normal
        /// size. A frog further than this plus the search radius from the centre cannot reach it, so
        /// the brain can skip it without working out the exact entry.
        /// </summary>
        public static float EntryReach(PartKind kind)
        {
            if (_byKind == null) BuildTables();
            return _reach[(int)kind];
        }

        /// <summary>Where a frog gets on a piece, on the ground.</summary>
        public static void Entry(PlacedPart p, out float x, out float z)
        {
            var first = InfoOf(p.Kind).Route[0];
            Parts.ToWorld(p, first.X, first.Z, out x, out z);
        }

        /// <summary>Where a frog lands after riding a piece, on the ground (for a teleporter pad: by its partner).</summary>
        public static void Landing(PartStore parts, PlacedPart p, out float x, out float z)
        {
            var info = InfoOf(p.Kind);
            var exitPart = p;
            var route = info.Route;
            if (info.ExitRoute != null)
            {
                exitPart = PartnerOf(parts, p) ?? p;
                route = info.ExitRoute;
            }
            var last = route[route.Length - 1];
            Parts.ToWorld(exitPart, last.X, last.Z, out x, out z);
        }

        /// <summary>
        /// The other pad of a teleporter pair, or null. Pads pair up in the order they were placed:
        /// first with second, third with fourth, and so on.
        /// </summary>
        public static PlacedPart PartnerOf(PartStore parts, PlacedPart pad)
        {
            if (pad == null || pad.Kind != PartKind.Teleporter) return null;
            return parts.TeleportPartner(pad);
        }

        /// <summary>Works out a pad's partner from scratch (the store keeps the answers until parts change).</summary>
        internal static PlacedPart FindPartner(PartStore parts, PlacedPart pad)
        {
            int k = 0;
            PlacedPart previous = null;
            var list = parts.PlayPieces;
            for (int n = 0; n < list.Count; n++)
            {
                var q = list[n];
                if (q.Kind != PartKind.Teleporter) continue;
                if (k % 2 == 1 && q == pad) return previous;
                if (k % 2 == 0 && q == pad)
                {
                    for (int m = n + 1; m < list.Count; m++) if (list[m].Kind == PartKind.Teleporter) return list[m];
                    return null;
                }
                previous = q;
                k++;
            }
            return null;
        }

        /// <summary>Teleporter pads without a partner (0 or 1).</summary>
        public static int UnpairedTeleporters(PartStore parts)
        {
            int n = 0;
            foreach (var p in parts.PlayPieces) if (p.Kind == PartKind.Teleporter) n++;
            return n % 2;
        }

        /// <summary>True if frogs can use this piece right now (a teleporter pad needs a partner).</summary>
        public static bool Usable(PartStore parts, PlacedPart p) => p.Kind != PartKind.Teleporter || PartnerOf(parts, p) != null;

        // ------------------------------------------------------------------ elevator

        /// <summary>Where an elevator's car is in its timetable, 0 to <see cref="LiftCycle"/> seconds. Each lift keeps its own time.</summary>
        public static float ElevatorPhase(World world, PlacedPart p)
        {
            double t = world.SimTime + p.Id * 2.3;
            return (float)(t - Math.Floor(t / LiftCycle) * LiftCycle);
        }

        /// <summary>True while the car is at the bottom with its doors open (with a moment to spare before it leaves).</summary>
        public static bool DoorsOpen(float phase) => phase < LiftBottom - 0.4f;

        /// <summary>How high the car floor is above the elevator's base, in metres.</summary>
        public static float CarHeight(float phase, float scale)
        {
            float rise = LiftRise * scale, f;
            if (phase < LiftBottom) f = 0f;
            else if (phase < LiftBottom + LiftUp) f = Smooth((phase - LiftBottom) / LiftUp);
            else if (phase < LiftBottom + LiftUp + LiftTop) f = 1f;
            else f = 1f - Smooth((phase - LiftBottom - LiftUp - LiftTop) / LiftDown);
            return rise * f;
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        // ------------------------------------------------------------------ riding

        /// <summary>How many frogs are riding a piece right now.</summary>
        public static int RidersOn(AgentStore a, int partId)
        {
            int n = 0;
            for (int i = 0; i < a.Count; i++) if (a.RidePart[i] == partId) n++;
            return n;
        }

        /// <summary>True if a piece has room for another rider.</summary>
        public static bool HasRoom(AgentStore a, PlacedPart p) => RidersOn(a, p.Id) < InfoOf(p.Kind).Capacity;

        /// <summary>How fast a frog gets bored, per second. Young and bold frogs get bored sooner.</summary>
        public static float BoredomRate(AgentStore a, int i)
        {
            float stage;
            switch (a.Stage[i])
            {
                case LifeStage.Froglet: stage = 1.4f; break;
                case LifeStage.Juvenile: stage = 1.6f; break;
                case LifeStage.Elder: stage = 0.6f; break;
                default: stage = 1f; break;
            }
            return BoredomPerSecond * stage * (0.7f + 0.6f * a.Genes[i].Boldness);
        }

        /// <summary>True for frogs with long legs: they bound up instead of climbing.</summary>
        public static bool IsBigJumper(AgentStore a, int i) => Mutations.Shows(a.Genes[i].Visible, Mutation.LongLegs);

        /// <summary>True for frogs with sticky toe pads (tree frogs) or claws: they can climb a slide the wrong way.</summary>
        public static bool HasStickyFeet(AgentStore a, int i) =>
            SpeciesCatalog.FrogOf(a, i).LikesPerches || Mutations.Shows(a.Genes[i].Visible, Mutation.Claws);

        /// <summary>
        /// How this frog rides this piece. Big jumpers always leap. A sticky-footed frog has its own
        /// habit for each slide: about half of them like to climb back up for another go.
        /// </summary>
        public static RideStyle StyleFor(AgentStore a, int i, PlacedPart p)
        {
            if (IsBigJumper(a, i)) return RideStyle.BigJump;
            if (HasStickyFeet(a, i) && BrainSystem.Favourite(a.Id[i], p.Id) < 1.5f) return RideStyle.Sticky;
            return RideStyle.Normal;
        }

        /// <summary>Puts a frog on a piece. It follows the route from its next movement step.</summary>
        public static void StartRide(World world, int i, PlacedPart p)
        {
            var a = world.Agents;
            if (InfoOf(p.Kind).Elevator)
            {
                // A squeeze: a third frog in the car makes everyone a bit cross.
                int aboard = RidersOn(a, p.Id);
                if (aboard >= 2)
                {
                    for (int j = 0; j < a.Count; j++)
                        if (a.RidePart[j] == p.Id) a.Stress[j] = Math.Min(1f, a.Stress[j] + SquabbleStress);
                    a.Stress[i] = Math.Min(1f, a.Stress[i] + SquabbleStress);
                    world.PlaySquabbles++;
                }
            }
            a.RidePart[i] = p.Id;
            a.RideTime[i] = 0f;
            a.TargetId[i] = p.Id;
            if (a.Goal[i] != Goal.Play)
            {
                a.Goal[i] = Goal.Play;
                a.GoalTime[i] = 0f;
            }
            a.VelX[i] = 0f; a.VelZ[i] = 0f;
            if (InfoOf(p.Kind).Spots != null) SpotOf(world, i, p);
        }

        /// <summary>
        /// Moves a riding frog along its piece's route. Called by MovementSystem instead of normal
        /// walking. Ends the ride when the frog lands (or straight away if the piece was taken away).
        /// </summary>
        public static void Advance(World world, int i, float dt, RidePath path)
        {
            var a = world.Agents;
            var p = world.Parts.Find(a.RidePart[i]);
            if (p == null || !IsPiece(p.Kind) || !Usable(world.Parts, p))
            {
                // The piece was removed or changed under the frog: it hops down where it is.
                StopRiding(world, i);
                return;
            }
            a.RideTime[i] += dt;
            var info = InfoOf(p.Kind);
            if (info.Elevator)
            {
                RideElevator(world, i, p);
                return;
            }
            if (info.Spots != null)
            {
                RideSpot(world, i, p, dt);
                return;
            }
            path.Build(world, p, StyleFor(a, i, p));
            if (a.RideTime[i] >= path.Duration)
            {
                path.Sample(path.Duration, out float lx, out _, out float lz, out _, out _, out _);
                a.PosX[i] = Clamp(lx, -world.HalfSizeX, world.HalfSizeX);
                a.PosZ[i] = Clamp(lz, -world.HalfSizeZ, world.HalfSizeZ);
                Land(world, i, p);
                return;
            }
            path.Sample(a.RideTime[i], out float x, out float y, out float z, out float dx, out float dz, out float speed);
            a.PosX[i] = Clamp(x, -world.HalfSizeX, world.HalfSizeX);
            a.PosZ[i] = Clamp(z, -world.HalfSizeZ, world.HalfSizeZ);
            a.PosY[i] = y;
            // The velocity only points the frog the right way for drawing; MovementSystem leaves riders alone.
            float s = speed > 0.01f ? speed : 0.01f;
            a.VelX[i] = dx * s;
            a.VelZ[i] = dz * s;
        }

        /// <summary>
        /// A frog in the elevator stands in the car, wherever the car is on its timetable. It gets off
        /// once it has been up and the doors open at the bottom again.
        /// </summary>
        private static void RideElevator(World world, int i, PlacedPart p)
        {
            var a = world.Agents;
            float phase = ElevatorPhase(world, p);
            if (a.RideTime[i] > LiftCycle * 0.5f && DoorsOpen(phase))
            {
                Landing(world.Parts, p, out float lx, out float lz);
                a.PosX[i] = Clamp(lx, -world.HalfSizeX, world.HalfSizeX);
                a.PosZ[i] = Clamp(lz, -world.HalfSizeZ, world.HalfSizeZ);
                Land(world, i, p);
                return;
            }
            // Each frog has its own spot in the car.
            float f = BrainSystem.Favourite(a.Id[i], p.Id) / 3f;
            float ox = (f - 0.5f) * 0.3f, oz = ((f * 7f) % 1f - 0.5f) * 0.3f;
            Parts.ToWorld(p, ox, oz, out float x, out float z);
            a.PosX[i] = x;
            a.PosZ[i] = z;
            a.PosY[i] = world.Parts.BaseHeight(p, world.Terrain) + CarHeight(phase, p.Scale) + 0.05f;
            Parts.DirToWorld(p.Rotation, 0f, 1f, out float fx, out float fz);
            a.VelX[i] = fx * 0.01f;
            a.VelZ[i] = fz * 0.01f;
        }

        /// <summary>The end of a ride: less bored, a glow of fun, and maybe straight on to the next piece.</summary>
        /// <param name="share">1 for a whole ride; less for a frog that gave up waiting for its band or opponent.</param>
        private static void Land(World world, int i, PlacedPart p, float share = 1f)
        {
            var a = world.Agents;
            var info = InfoOf(p.Kind);
            a.Play[i] = Math.Max(0f, a.Play[i] - info.Relief * share);
            a.Fun[i] = Math.Max(a.Fun[i], share);
            world.PlayRides[(int)p.Kind]++;
            if (share >= 1f)
            {
                world.Moments.NoteRide(world, i, p);
                world.Build.AddXp(world, TankBuild.XpPerRide);
                world.Requests.Note(world, RequestKind.Rides);
            }
            StopRiding(world, i);
            if (a.Play[i] <= 0f || info.Spots != null) return;

            // Chains: landing at the entry of another piece carries straight on.
            float reach = ChainRadius * p.Scale;
            PlacedPart next = null;
            float best = reach * reach;
            foreach (var q in world.Parts.PlayPieces)
            {
                if (q.Id == p.Id || !Usable(world.Parts, q) || InfoOf(q.Kind).Spots != null) continue;
                if (InfoOf(q.Kind).Elevator && !DoorsOpen(ElevatorPhase(world, q))) continue;
                Entry(q, out float ex, out float ez);
                float d2 = (ex - a.PosX[i]) * (ex - a.PosX[i]) + (ez - a.PosZ[i]) * (ez - a.PosZ[i]);
                if (d2 < best && HasRoom(a, q)) { best = d2; next = q; }
            }
            if (next != null)
            {
                StartRide(world, i, next);
                world.PlayChains++;
            }
        }

        /// <summary>Takes a frog off its piece and puts it back on the ground.</summary>
        public static void StopRiding(World world, int i)
        {
            var a = world.Agents;
            a.RidePart[i] = 0;
            a.RideTime[i] = 0f;
            a.TargetId[i] = 0;
            a.VelX[i] = 0f; a.VelZ[i] = 0f;
            a.PosY[i] = MovementSystem.SurfaceHeight(world, a.PosX[i], a.PosZ[i]);
        }

        // ------------------------------------------------------------------ gathering (band and rec room)

        /// <summary>How a gathering piece's group is doing right now.</summary>
        public struct SessionState
        {
            /// <summary>Every spot in the group has a frog: the band is playing or the match is on.</summary>
            public bool Playing;
            /// <summary>Seconds since the last frog arrived (while playing: how far into the song or match).</summary>
            public float Time;
            /// <summary>Frogs at the group's spots, and how many spots it has.</summary>
            public int Riders, Spots;
            /// <summary>The stage the band stands on, or the piece itself.</summary>
            public int GroupId;
            /// <summary>Made from the frogs in it: the same band always plays its own song, and the same two frogs have their own style of match.</summary>
            public uint Seed;
        }

        /// <summary>The stage a band instrument stands on, or 0 (a lone instrument, or not an instrument).</summary>
        public static int StageOf(PartStore parts, PlacedPart p)
        {
            var info = InfoOf(p.Kind);
            if (info == null || !info.Band || p.OnPartId == 0) return 0;
            var below = parts.Find(p.OnPartId);
            return below != null && below.Kind == PartKind.Stage ? below.Id : 0;
        }

        /// <summary>True if q plays together with p: the same piece, or instruments on the same stage (stage = StageOf p).</summary>
        private static bool SameGroup(PlacedPart p, int stage, PlacedPart q) =>
            q.Id == p.Id || (stage != 0 && q.OnPartId == stage && (InfoOf(q.Kind)?.Band ?? false));

        /// <summary>
        /// Whether a gathering piece's group is playing: a band plays once every instrument on its
        /// stage has a frog (a lone instrument plays on its own), a game once both ends are taken.
        /// Worked out from the riders alone (their ride times are saved), so nothing extra is stored.
        /// </summary>
        public static SessionState SessionOf(World world, PlacedPart p)
        {
            var parts = world.Parts;
            var a = world.Agents;
            int stage = StageOf(parts, p);
            var s = new SessionState { GroupId = stage != 0 ? stage : p.Id, Time = float.MaxValue };
            foreach (var q in parts.PlayPieces)
                if (SameGroup(p, stage, q)) s.Spots += InfoOf(q.Kind).Spots?.Length ?? 0;
            uint seed = (uint)s.GroupId * 2654435761u + 17u;
            for (int i = 0; i < a.Count; i++)
            {
                int ride = a.RidePart[i];
                if (ride == 0) continue;
                if (ride != p.Id)
                {
                    if (stage == 0) continue;
                    var q = parts.Find(ride);
                    if (q == null || !SameGroup(p, stage, q)) continue;
                }
                s.Riders++;
                if (a.RideTime[i] < s.Time) s.Time = a.RideTime[i];
                uint h = (uint)a.Id[i] * 0x9E3779B1u;
                h ^= h >> 16; h *= 0x85EBCA6Bu; h ^= h >> 13;
                seed ^= h;
            }
            if (s.Riders == 0) s.Time = 0f;
            s.Playing = s.Riders > 0 && s.Riders >= s.Spots;
            s.Seed = seed;
            return s;
        }

        /// <summary>Where a gathering piece's group is centred (the stage, or the piece): where the audience gathers.</summary>
        public static void GroupCentre(PartStore parts, PlacedPart p, out float x, out float z)
        {
            int stage = StageOf(parts, p);
            var g = stage != 0 ? parts.Find(stage) : p;
            x = g.X; z = g.Z;
        }

        /// <summary>
        /// True if a frog here can get on a piece: close to its entry, or, for an instrument on a
        /// stage, anywhere on the stage (it hops up at the edge and crosses to its instrument).
        /// </summary>
        public static bool CanBoard(PartStore parts, PlacedPart p, float entryX, float entryZ, float x, float z)
        {
            float dx = entryX - x, dz = entryZ - z;
            if (dx * dx + dz * dz <= BoardDistance * BoardDistance) return true;
            int stage = StageOf(parts, p);
            return stage != 0 && Parts.Contains(parts.Find(stage), x, z, 0.05f);
        }

        /// <summary>Where a spot is in the tank, on the ground.</summary>
        public static void SpotPosition(PlacedPart p, int k, out float x, out float z)
        {
            var spot = InfoOf(p.Kind).Spots[k];
            Parts.ToWorld(p, spot.X, spot.Z, out x, out z);
        }

        private const float SameSpot = 0.03f;

        /// <summary>True if another frog on the piece stands at spot k.</summary>
        private static bool SpotTaken(World world, PlacedPart p, int k, int except)
        {
            var a = world.Agents;
            SpotPosition(p, k, out float x, out float z);
            for (int j = 0; j < a.Count; j++)
            {
                if (j == except || a.RidePart[j] != p.Id) continue;
                if (Math.Abs(a.TargetX[j] - x) < SameSpot && Math.Abs(a.TargetZ[j] - z) < SameSpot) return true;
            }
            return false;
        }

        /// <summary>
        /// Where a frog should go to get on a piece: for a game, the free end nearest to it; for
        /// anything else, the entry.
        /// </summary>
        public static void EntryFor(World world, PlacedPart p, float fromX, float fromZ, out float x, out float z) =>
            EntryFor(world, p, fromX, fromZ, -1, out x, out z);

        /// <summary>
        /// As above, when the caller already knows how many frogs ride the piece (-1 = not known).
        /// With no riders every spot is free, which saves looking through every animal in the tank.
        /// </summary>
        public static void EntryFor(World world, PlacedPart p, float fromX, float fromZ, int riders, out float x, out float z)
        {
            var info = InfoOf(p.Kind);
            if (info.Spots == null || info.Spots.Length == 1) { Entry(p, out x, out z); return; }
            int best = NearestFreeSpot(world, p, fromX, fromZ, -1, riders == 0);
            SpotPosition(p, best < 0 ? 0 : best, out x, out z);
        }

        private static int NearestFreeSpot(World world, PlacedPart p, float fromX, float fromZ, int except, bool allFree = false)
        {
            int best = -1;
            float bestD = float.MaxValue;
            var spots = InfoOf(p.Kind).Spots;
            for (int k = 0; k < spots.Length; k++)
            {
                if (!allFree && SpotTaken(world, p, k, except)) continue;
                SpotPosition(p, k, out float x, out float z);
                float d = (x - fromX) * (x - fromX) + (z - fromZ) * (z - fromZ);
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        /// <summary>
        /// The spot a frog on a gathering piece stands at. The frog's target position (saved, and
        /// unused while riding) remembers it; a frog without one (or whose piece moved) takes the
        /// free spot nearest to it.
        /// </summary>
        public static int SpotOf(World world, int i, PlacedPart p)
        {
            var a = world.Agents;
            var spots = InfoOf(p.Kind).Spots;
            for (int k = 0; k < spots.Length; k++)
            {
                SpotPosition(p, k, out float x, out float z);
                if (Math.Abs(a.TargetX[i] - x) < SameSpot && Math.Abs(a.TargetZ[i] - z) < SameSpot && !SpotTaken(world, p, k, i)) return k;
            }
            int best = NearestFreeSpot(world, p, a.PosX[i], a.PosZ[i], i);
            if (best < 0) best = 0;
            SpotPosition(p, best, out float bx, out float bz);
            a.TargetX[i] = bx;
            a.TargetZ[i] = bz;
            return best;
        }

        /// <summary>
        /// A frog at a band instrument or a game stays at its spot, facing its instrument or its
        /// opponent. When everyone is there the song or match runs for the piece's session time,
        /// then the whole group finishes together. A frog left waiting too long gives up.
        /// </summary>
        private static void RideSpot(World world, int i, PlacedPart p, float dt)
        {
            var a = world.Agents;
            var info = InfoOf(p.Kind);
            int k = SpotOf(world, i, p);
            var spot = info.Spots[k];
            Parts.ToWorld(p, spot.X, spot.Z, out float x, out float z);
            x = Clamp(x, -world.HalfSizeX, world.HalfSizeX);
            z = Clamp(z, -world.HalfSizeZ, world.HalfSizeZ);
            a.PosY[i] = world.Parts.BaseHeight(p, world.Terrain) + spot.Y * p.Scale;
            float dx = x - a.PosX[i], dz = z - a.PosZ[i];
            float d = (float)Math.Sqrt(dx * dx + dz * dz), step = HopSpeed * dt;
            if (d > step)
            {
                // Hopped up at the edge of the stage (or the table): cross over to its spot first.
                a.PosX[i] += dx / d * step;
                a.PosZ[i] += dz / d * step;
                a.VelX[i] = dx / d * HopSpeed;
                a.VelZ[i] = dz / d * HopSpeed;
                return;
            }
            a.PosX[i] = x;
            a.PosZ[i] = z;
            Parts.DirToWorld(p.Rotation, spot.DirX, spot.DirZ, out float fx, out float fz);
            a.VelX[i] = fx * 0.01f;
            a.VelZ[i] = fz * 0.01f;

            var session = SessionOf(world, p);
            if (session.Playing)
            {
                if (session.Time < info.Session) return;
                // The end of the song or match: everyone in the group finishes together.
                int stage = StageOf(world.Parts, p);
                for (int j = 0; j < a.Count; j++)
                {
                    if (a.RidePart[j] == 0) continue;
                    var q = a.RidePart[j] == p.Id ? p : world.Parts.Find(a.RidePart[j]);
                    if (q == null || !SameGroup(p, stage, q)) continue;
                    world.Moments.NoteShowPlayed(world, j);
                    Land(world, j, q);
                }
                world.PlaySessions++;
                // The audience tips (Funhouse nodes), and the tank learns from the show.
                world.Economy.Earn(world.Build.Stat(BuildStat.GigTips));
                world.Build.AddXp(world, TankBuild.XpPerShow);
                world.Requests.Note(world, RequestKind.Shows);
            }
            else if (a.RideTime[i] > Patience) Land(world, i, p, GaveUpShare);
        }

        /// <summary>True if a band is playing or a match is on anywhere in the tank.</summary>
        public static bool AnyShowOn(World world)
        {
            var pieces = world.Parts.PlayPieces;
            if (pieces.Count == 0) return false;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.RidePart[i] == 0) continue;
                var p = world.Parts.Find(a.RidePart[i]);
                if (p != null && InfoOf(p.Kind)?.Spots != null && SessionOf(world, p).Playing) return true;
            }
            return false;
        }

        /// <summary>
        /// The bands playing and matches going on right now, by where they are (for the audience).
        /// Fills <paramref name="into"/> with x, z pairs.
        /// </summary>
        public static void FindShows(World world, List<float> into)
        {
            into.Clear();
            var pieces = world.Parts.PlayPieces;
            var a = world.Agents;
            for (int n = 0; n < pieces.Count; n++)
            {
                var p = pieces[n];
                if (InfoOf(p.Kind).Spots == null) continue;
                bool ridden = false;
                for (int i = 0; i < a.Count && !ridden; i++) ridden = a.RidePart[i] == p.Id;
                if (!ridden) continue;
                if (!SessionOf(world, p).Playing) continue;
                GroupCentre(world.Parts, p, out float x, out float z);
                bool seen = false;
                for (int k = 0; k < into.Count; k += 2) if (into[k] == x && into[k + 1] == z) seen = true;
                if (!seen) { into.Add(x); into.Add(z); }
            }
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }

    /// <summary>
    /// A ride route turned into tank space for one placed piece: a hop up from the ground to the
    /// piece's base, the piece's own route, and a drop to the ground at the end if the piece stands
    /// on something. A teleporter's route carries on at its partner pad. Reused between frogs, so
    /// riding makes no garbage. (Elevators are not routes: their car carries the frogs.)
    /// </summary>
    public sealed class RidePath
    {
        private const int Max = 40;
        private readonly float[] _x = new float[Max], _y = new float[Max], _z = new float[Max];
        /// <summary>Seconds to travel to each point from the previous one, and to wait there.</summary>
        private readonly float[] _move = new float[Max], _wait = new float[Max];
        private int _count;

        /// <summary>How long the whole ride takes, in seconds.</summary>
        public float Duration { get; private set; }
        public int Count => _count;

        public void Build(World world, PlacedPart p, RideStyle style = RideStyle.Normal)
        {
            var info = Playground.InfoOf(p.Kind);
            var route = info.RouteFor(style);
            _count = 0;
            Duration = 0f;
            Parts.ToWorld(p, route[0].X, route[0].Z, out float ex, out float ez);
            Add(ex, MovementSystem.SurfaceHeight(world.Terrain, ex, ez), ez, 0f, 0f);
            AddRoute(world, p, route);
            if (info.ExitRoute != null)
            {
                var partner = Playground.PartnerOf(world.Parts, p);
                if (partner != null) AddRoute(world, partner, info.ExitRoute);
            }
            float lx = _x[_count - 1], lz = _z[_count - 1];
            Add(lx, MovementSystem.SurfaceHeight(world.Terrain, lx, lz), lz, Playground.HopSpeed, 0f);
        }

        private void AddRoute(World world, PlacedPart p, RidePoint[] route)
        {
            float baseY = world.Parts.BaseHeight(p, world.Terrain);
            foreach (var pt in route)
            {
                Parts.ToWorld(p, pt.X, pt.Z, out float wx, out float wz);
                Add(wx, baseY + pt.Y * p.Scale, wz, pt.Speed > 0f ? pt.Speed : Playground.HopSpeed, pt.Wait);
            }
        }

        private void Add(float x, float y, float z, float speed, float wait)
        {
            if (_count == Max) return;
            int k = _count++;
            _x[k] = x; _y[k] = y; _z[k] = z;
            float move = 0f;
            if (k > 0 && !float.IsPositiveInfinity(speed))
            {
                float dx = x - _x[k - 1], dy = y - _y[k - 1], dz = z - _z[k - 1];
                move = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) / speed;
            }
            _move[k] = move;
            _wait[k] = wait;
            Duration += move + wait;
        }

        /// <summary>Where the frog is at a time into the ride, which way it is heading on the ground and how fast.</summary>
        public void Sample(float t, out float x, out float y, out float z, out float dirX, out float dirZ, out float speed)
        {
            dirX = 0f; dirZ = 1f; speed = 0f;
            for (int k = 1; k < _count; k++)
            {
                float hx = _x[k] - _x[k - 1], hz = _z[k] - _z[k - 1];
                float flat = (float)Math.Sqrt(hx * hx + hz * hz);
                if (_move[k] > 0f && flat > 1e-4f) { dirX = hx / flat; dirZ = hz / flat; }
                if (t < _move[k])
                {
                    float f = t / _move[k];
                    x = _x[k - 1] + (_x[k] - _x[k - 1]) * f;
                    y = _y[k - 1] + (_y[k] - _y[k - 1]) * f;
                    z = _z[k - 1] + (_z[k] - _z[k - 1]) * f;
                    float dy = _y[k] - _y[k - 1];
                    speed = (float)Math.Sqrt(flat * flat + dy * dy) / _move[k];
                    return;
                }
                t -= _move[k];
                if (t < _wait[k])
                {
                    x = _x[k]; y = _y[k]; z = _z[k];
                    return;
                }
                t -= _wait[k];
            }
            x = _x[_count - 1]; y = _y[_count - 1]; z = _z[_count - 1];
        }

        /// <summary>A point of the path (for tests and drawing).</summary>
        public void Point(int k, out float x, out float y, out float z)
        {
            x = _x[k]; y = _y[k]; z = _z[k];
        }
    }
}
