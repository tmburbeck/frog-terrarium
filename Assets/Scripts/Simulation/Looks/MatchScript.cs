using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>The little sounds a rec room game makes (made by <see cref="SoundSynth"/>).</summary>
    public enum GameSound : byte
    {
        None,
        /// <summary>A ping pong ball on the table or a paddle.</summary>
        Tick,
        /// <summary>A puck or a foosball being whacked.</summary>
        Clack,
        /// <summary>A ball dropping into a cup.</summary>
        Plop,
        /// <summary>Nothing but net.</summary>
        Swish,
        /// <summary>A goal, or a skee-ball ball bouncing off a rim.</summary>
        Clank,
        /// <summary>The skee-ball button (and the ball rolling up the lane).</summary>
        Click,
    }

    /// <summary>
    /// How a rec room match looks: where the ball (or puck) goes, when it makes a sound, who scores
    /// and which cups are knocked out, as a list of moves ("legs") worked out from the match's seed.
    /// The same two frogs at the same table always play the same way, and a match picks up where it
    /// was after loading, because everything is worked out from the seed and the time into the match
    /// (<see cref="Playground.SessionOf"/>).
    ///
    /// This is presentation, like <see cref="SoundSynth"/>: it has its own little random numbers and
    /// never touches World.Random, so it cannot change what happens in the tank. Positions are in
    /// the table's own space at scale 1 (+Z is the far end; player 0 stands at the -Z end).
    /// </summary>
    public sealed class MatchScript
    {
        /// <summary>One move of the ball.</summary>
        public struct Leg
        {
            public V3 From, To;
            /// <summary>How high the ball arcs above the straight line, in metres.</summary>
            public float Arc;
            public float Start, Duration;
            /// <summary>The ball is out of sight (between points, or while the skee-ball button is pressed).</summary>
            public bool Hidden;
            /// <summary>The sound when the leg ends.</summary>
            public GameSound Sound;
            /// <summary>Who scores when the leg ends (0 or 1, -1 nobody) and how many points.</summary>
            public sbyte Scorer;
            public byte Points;
            /// <summary>The cup knocked out when the leg ends (0-5 at the near end, 6-11 at the far end, -1 none).</summary>
            public sbyte Cup;
        }

        /// <summary>A moment of the match.</summary>
        public struct Moment
        {
            public V3 Ball;
            public bool BallShown;
            /// <summary>Legs finished so far, and the sound the last one made (the game plays it when this goes up).</summary>
            public int Events;
            public GameSound LastSound;
            public int Score0, Score1;
            /// <summary>Cups knocked out, one bit each (see <see cref="Leg.Cup"/>).</summary>
            public int CupsGone;
            /// <summary>The leg under way, and how far through it (0 to 1).</summary>
            public int Leg;
            public float Along;
            /// <summary>Skee-ball: how far the button is pressed (0 to 1), and the score light (0 to 1).</summary>
            public float Button, Light;
        }

        public readonly List<Leg> Legs = new List<Leg>();
        public PartKind Kind { get; private set; }
        public uint Seed { get; private set; }

        private uint _rng;

        private float Next()
        {
            // xorshift: small and fast, its own numbers (never World.Random).
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / (float)0x1000000;
        }

        private float Range(float a, float b) => a + (b - a) * Next();

        private float _t;

        private void Add(V3 from, V3 to, float duration, float arc, GameSound sound, int scorer = -1, int points = 1, int cup = -1, bool hidden = false)
        {
            Legs.Add(new Leg
            {
                From = from, To = to, Arc = arc, Start = _t, Duration = duration, Hidden = hidden,
                Sound = sound, Scorer = (sbyte)scorer, Points = (byte)points, Cup = (sbyte)cup,
            });
            _t += duration;
        }

        private void Pause(V3 at, float duration, GameSound sound = GameSound.None) => Add(at, at, duration, 0f, sound, hidden: true);

        /// <summary>Works out a match of the given length (seconds) for a kind of table and a seed. Reuses its lists, so it makes no garbage once warmed up.</summary>
        public void Build(PartKind kind, uint seed, float length)
        {
            if (kind == Kind && seed == Seed && Legs.Count > 0 && _t >= length) return;
            Kind = kind;
            Seed = seed;
            Legs.Clear();
            _t = 0f;
            _rng = seed * 2654435761u ^ 0x5bd1e995u;
            if (_rng == 0) _rng = 1;
            for (int k = 0; k < 4; k++) Next();
            switch (kind)
            {
                case PartKind.PingPong: PingPong(length); break;
                case PartKind.AirHockey: AirHockey(length); break;
                case PartKind.Foosball: Foosball(length); break;
                case PartKind.CupPong: CupPong(length); break;
                case PartKind.SkeeBall: SkeeBall(length); break;
                case PartKind.BallCourt: BallGame(length); break;
                default: Pause(new V3(0f, 0f, 0f), length); break;
            }
        }

        private static int PlayerAt(int end) => end < 0 ? 0 : 1;

        private void PingPong(float length)
        {
            float top = MadeShapes.PingPongTop + 0.01f, hand = MadeShapes.PingPongTop + 0.07f, reach = 0.62f;
            int server = Next() < 0.5f ? -1 : 1, points = 0;
            while (_t < length)
            {
                int from = server;
                float x = Range(-0.12f, 0.12f);
                int shots = 2 + (int)(Next() * 9f);
                Pause(new V3(x, hand, from * reach), 0.5f);
                for (int s = 0; s < shots; s++)
                {
                    int to = -from;
                    float bx = Range(-0.24f, 0.24f);
                    float speed = Range(0.85f, 1.15f);
                    Add(new V3(x, hand, from * reach), new V3(bx, top, to * Range(0.2f, 0.5f)), 0.42f * speed, 0.07f, GameSound.Tick);
                    var bounce = Legs[Legs.Count - 1].To;
                    if (s == shots - 1)
                    {
                        // Missed: past the other frog and off the end.
                        Add(bounce, new V3(bx * 1.6f, 0.02f, to * 1.0f), 0.45f, 0.06f, GameSound.None, PlayerAt(from));
                        Pause(new V3(0f, 0f, 0f), 0.9f);
                        break;
                    }
                    float nx = Range(-0.16f, 0.16f);
                    Add(bounce, new V3(nx, hand, to * reach), 0.3f * speed, 0.05f, GameSound.Tick);
                    x = nx;
                    from = to;
                }
                if (++points % 2 == 0) server = -server;
            }
        }

        private void AirHockey(float length)
        {
            float y = MadeShapes.AirHockeySurface, end = 0.45f, wall = 0.255f;
            var centre = new V3(0f, y, 0f);
            while (_t < length)
            {
                Pause(centre, 0.7f);
                int at = Next() < 0.5f ? -1 : 1;
                var pos = new V3(Range(-0.15f, 0.15f), y, at * end);
                Add(centre, pos, 0.6f, 0f, GameSound.Clack);
                while (_t < length)
                {
                    int to = -at;
                    if (Next() < 0.55f)
                    {
                        // A bank shot off a side rail.
                        float side = Next() < 0.5f ? -wall : wall;
                        var bank = new V3(side, y, Range(-0.25f, 0.25f));
                        Add(pos, bank, 0.18f, 0f, GameSound.Clack);
                        pos = bank;
                    }
                    if (Next() < 0.18f)
                    {
                        Add(pos, new V3(Range(-0.05f, 0.05f), y, to * 0.54f), 0.22f, 0f, GameSound.Clank, PlayerAt(at));
                        break;
                    }
                    var next = new V3(Range(-0.18f, 0.18f), y, to * end);
                    Add(pos, next, 0.22f, 0f, GameSound.Clack);
                    pos = next;
                    at = to;
                }
            }
        }

        private void Foosball(float length)
        {
            float y = MadeShapes.FoosballField + 0.011f;
            var centre = new V3(0f, y, 0f);
            while (_t < length)
            {
                Pause(centre, 0.8f);
                var pos = centre;
                for (int kick = 0; _t < length; kick++)
                {
                    var rod = MadeShapes.FoosballRods[(int)(Next() * MadeShapes.FoosballRods.Length) % MadeShapes.FoosballRods.Length];
                    int shootsTo = rod.Team == 0 ? 1 : -1;
                    if (kick > 1 && Next() < 0.14f)
                    {
                        Add(pos, new V3(Range(-0.05f, 0.05f), y, shootsTo * 0.47f), 0.3f, 0f, GameSound.Clank, rod.Team);
                        break;
                    }
                    // The ball runs to a player on that rod, who kicks it on (the clack).
                    var next = new V3(Range(-0.2f, 0.2f), y, rod.Z - shootsTo * 0.03f);
                    float d = (next - pos).Length;
                    Add(pos, next, Math.Max(0.15f, d / Range(0.9f, 1.6f)), 0f, GameSound.Clack);
                    pos = next;
                }
            }
        }

        private void CupPong(float length)
        {
            float top = MadeShapes.CupPongTop, hand = top + 0.13f;
            int gone = 0, thrower = -1;
            while (_t < length)
            {
                int target = -thrower;
                int baseBit = target > 0 ? 6 : 0;
                int standing = 0;
                for (int k = 0; k < 6; k++) if ((gone & (1 << (baseBit + k))) == 0) standing++;
                if (standing == 0) { Pause(new V3(0f, 0f, 0f), length - _t + 1f); break; } // game over
                int pick = (int)(Next() * standing), cup = -1;
                for (int k = 0; k < 6; k++)
                    if ((gone & (1 << (baseBit + k))) == 0 && pick-- == 0) cup = k;
                var at = MadeShapes.CupAt(target, cup);
                var from = new V3(Range(-0.06f, 0.06f), hand, thrower * 0.62f);
                Pause(from, 0.9f);
                if (Next() < 0.4f)
                {
                    Add(from, at + new V3(0f, 0.03f, 0f), 0.75f, 0.2f, GameSound.Plop, PlayerAt(thrower), 1, baseBit + cup);
                    gone |= 1 << (baseBit + cup);
                    Pause(new V3(0f, 0f, 0f), 0.6f);
                }
                else
                {
                    // Off a rim, onto the table and away.
                    var rim = new V3(at.X + Range(-0.05f, 0.05f), top + 0.01f, at.Z + target * Range(-0.08f, 0.06f));
                    Add(from, rim, 0.75f, 0.2f, GameSound.Tick);
                    Add(rim, new V3(rim.X + Range(-0.3f, 0.3f), 0.02f, target * 0.85f), 0.4f, 0.07f, GameSound.None);
                    Pause(new V3(0f, 0f, 0f), 0.4f);
                }
                thrower = -thrower;
            }
        }

        private void SkeeBall(float length)
        {
            var start = MadeShapes.SkeeLaneStart + new V3(0f, 0.022f, 0f);
            var end = MadeShapes.SkeeLaneEnd + new V3(0f, 0.03f, 0.02f);
            while (_t < length)
            {
                Pause(start, 0.45f, GameSound.Click);              // the frog presses the button...
                Add(start, end, 1.0f, 0f, GameSound.None);          // ...and the ball rolls up the lane
                int hoop = (int)(Next() * 3f) % 3;
                var h = MadeShapes.SkeeHoops[hoop];
                if (Next() < 0.55f)
                {
                    Add(end, h + new V3(0f, 0.01f, 0f), 0.42f, 0.1f, GameSound.Swish, 0, hoop == 2 ? 50 : 20);
                    Add(h, new V3(h.X, 0.24f, 0.5f), 0.25f, 0f, GameSound.None);
                }
                else
                {
                    var rim = h + new V3(Range(-1f, 1f) * MadeShapes.SkeeHoopRadius, 0.012f, -MadeShapes.SkeeHoopRadius);
                    Add(end, rim, 0.42f, 0.1f, GameSound.Clank);
                    Add(rim, new V3(rim.X * 0.5f, 0.24f, 0.46f), 0.3f, 0.04f, GameSound.None, 0, 10);
                }
                Pause(new V3(0f, 0.24f, 0.5f), 0.7f);
            }
        }

        /// <summary>
        /// The ball game: the frogs bump a rubber ball with their hips from end to end, often off the
        /// sloping banks. A miss gives the other frog the point; once in a while one sends the ball
        /// through a stone ring, which is worth three.
        /// </summary>
        private void BallGame(float length)
        {
            float rest = MadeShapes.CourtFloor + MadeShapes.CourtBall, hip = rest + 0.06f, reach = 0.66f;
            int from = Next() < 0.5f ? -1 : 1;
            while (_t < length)
            {
                float x = Range(-0.08f, 0.08f);
                Pause(new V3(x, hip, from * reach), 0.6f);
                int shots = 2 + (int)(Next() * 8f);
                for (int s = 0; ; s++)
                {
                    int to = -from;
                    var at = new V3(x, hip, from * reach);
                    if (s > 1 && Next() < 0.1f)
                    {
                        // Up through a ring, and down on the far side.
                        int side = Next() < 0.5f ? -1 : 1;
                        var ring = new V3(side * MadeShapes.CourtRingX, MadeShapes.CourtRingY, 0f);
                        Add(at, ring, 0.75f, 0.12f, GameSound.Swish, PlayerAt(from), 3);
                        Add(ring, new V3(ring.X * 0.6f, rest, to * 0.4f), 0.4f, 0.04f, GameSound.Tick);
                        Pause(new V3(0f, rest, 0f), 1f);
                        break;
                    }
                    if (s == shots)
                    {
                        // Missed: it rolls past the other frog into the end wall.
                        Add(at, new V3(Range(-0.2f, 0.2f), rest, to * 0.84f), 0.6f, 0.05f, GameSound.Clank, PlayerAt(from));
                        Pause(new V3(0f, rest, 0f), 0.8f);
                        break;
                    }
                    float nx = Range(-0.1f, 0.1f);
                    var next = new V3(nx, hip, to * reach);
                    if (Next() < 0.6f)
                    {
                        // Off a bank on the way.
                        int side = Next() < 0.5f ? -1 : 1;
                        var bank = new V3(side * Range(0.22f, 0.28f), Range(0.1f, 0.2f), Range(-0.25f, 0.25f));
                        Add(at, bank, 0.35f, 0.05f, GameSound.Clack);
                        Add(bank, next, 0.35f, 0.05f, GameSound.Clack);
                    }
                    else Add(at, next, 0.55f, 0.1f, GameSound.Clack);
                    x = nx;
                    from = to;
                }
                from = -from;
            }
        }

        /// <summary>Where everything is at a time into the match.</summary>
        public Moment At(float t)
        {
            var m = new Moment { Leg = -1 };
            if (t < 0f) t = 0f;
            for (int k = 0; k < Legs.Count; k++)
            {
                var leg = Legs[k];
                if (t < leg.Start + leg.Duration)
                {
                    m.Leg = k;
                    m.Along = leg.Duration > 0f ? (t - leg.Start) / leg.Duration : 1f;
                    float f = m.Along;
                    m.Ball = leg.From + (leg.To - leg.From) * f + new V3(0f, leg.Arc * 4f * f * (1f - f), 0f);
                    m.BallShown = !leg.Hidden;
                    if (Kind == PartKind.SkeeBall && leg.Hidden && leg.Sound == GameSound.Click)
                        m.Button = (float)Math.Sin(Math.PI * Math.Min(1f, f * 1.3f));
                    break;
                }
                m.Events++;
                m.LastSound = leg.Sound;
                if (leg.Scorer == 0) m.Score0 += leg.Points;
                else if (leg.Scorer == 1) m.Score1 += leg.Points;
                if (leg.Cup >= 0) m.CupsGone |= 1 << leg.Cup;
                if (leg.Sound == GameSound.Swish) m.Light = 1f - Math.Min(1f, (t - leg.Start - leg.Duration) / 0.8f);
                else if (leg.Sound != GameSound.None) m.Light = Math.Max(0f, m.Light - 0.5f);
            }
            if (m.Leg < 0 && Legs.Count > 0)
            {
                var last = Legs[Legs.Count - 1];
                m.Ball = last.To;
            }
            if (m.Light < 0f) m.Light = 0f;
            return m;
        }

        /// <summary>The score in words, for the frog inspector ("7 to 4", "120 points").</summary>
        public string ScoreText(float t)
        {
            var m = At(t);
            if (Kind == PartKind.SkeeBall) return m.Score0 + " points";
            return m.Score0 + " to " + m.Score1;
        }
    }
}
