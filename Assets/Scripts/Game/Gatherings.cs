using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Shared by the part drawing, the frog drawing, the sound and the inspector: how each band and
    /// rec room game is doing this frame (worked out once per frame, see
    /// <see cref="Playground.SessionOf"/>, with the time since the last movement step added so it
    /// runs smoothly between steps), each band's song and each match's moves. Reads the
    /// simulation; never changes it.
    /// </summary>
    public static class Gatherings
    {
        private static int _frame = -1;
        private static double _simTime = -1.0;
        private static World _world;
        private static readonly Dictionary<int, Playground.SessionState> States = new Dictionary<int, Playground.SessionState>();
        private static readonly Dictionary<int, MatchScript> Matches = new Dictionary<int, MatchScript>();
        private static readonly Dictionary<uint, Song> Songs = new Dictionary<uint, Song>();

        private static bool _electric;

        private static void Refresh(World world)
        {
            // Worked out again once the simulation has moved on, even within the same frame.
            if (_frame == Time.frameCount && _world == world && _simTime == world.SimTime) return;
            if (_world != world) { Matches.Clear(); Songs.Clear(); }
            if (_electric != world.Tech.Electric) { _electric = world.Tech.Electric; Songs.Clear(); } // techno, once there is a dynamo
            _frame = Time.frameCount;
            _simTime = world.SimTime;
            _world = world;
            States.Clear();
        }

        /// <summary>How a gathering piece's band or game is doing (empty for a ghost being placed or any other part).</summary>
        public static Playground.SessionState State(World world, PlacedPart p)
        {
            if (world == null || p == null || p.Id == 0 || !Playground.IsGathering(p.Kind)) return default;
            Refresh(world);
            if (!States.TryGetValue(p.Id, out var s))
            {
                s = Playground.SessionOf(world, p);
                // Ride times only move on 30 times a second; add the time since the last step, so
                // beats, balls and paddles move smoothly every frame instead of in little jumps.
                if (s.Riders > 0) s.Time += RenderClock.SinceStep;
                States[p.Id] = s;
            }
            return s;
        }

        /// <summary>The band on a stage: how it is doing, from any instrument on it (not playing if it has none).</summary>
        public static Playground.SessionState StageState(World world, PlacedPart stage)
        {
            if (world == null || stage == null || stage.Id == 0) return default;
            foreach (var q in world.Parts.PlayPieces)
                if (q.OnPartId == stage.Id && Playground.InfoOf(q.Kind).Band) return State(world, q);
            return default;
        }

        /// <summary>The song a band plays (made the first time it is needed).</summary>
        public static Song SongFor(uint seed)
        {
            if (!Songs.TryGetValue(seed, out var song))
            {
                if (Songs.Count > 64) Songs.Clear();
                song = MusicSynth.Compose(seed, _electric);
                Songs[seed] = song;
            }
            return song;
        }

        /// <summary>The moves of the match being played at a table right now.</summary>
        public static MatchScript MatchFor(PlacedPart p, Playground.SessionState s)
        {
            if (!Matches.TryGetValue(p.Id, out var m))
            {
                if (Matches.Count > 64) Matches.Clear();
                m = new MatchScript();
                Matches[p.Id] = m;
            }
            m.Build(p.Kind, s.Seed, Playground.InfoOf(p.Kind).Session + 1f);
            return m;
        }

        /// <summary>
        /// The beat for a playing band: 1 right on a beat, fading to 0 before the next (0 when the
        /// band is not playing). Drives bobbing heads, speaker cones, cymbals and lights.
        /// </summary>
        public static float Pulse(Playground.SessionState s, out Song song, out int beat)
        {
            beat = 0;
            song = null;
            if (!s.Playing) return 0f;
            song = SongFor(s.Seed);
            float phase = MusicSynth.BeatPhase(song, s.Time, out beat);
            return Mathf.Exp(-phase * 6f);
        }

        /// <summary>The piece a frog is playing at, if it is a band instrument or a game, and how that is going.</summary>
        public static bool PlayingAt(World world, int i, out PlacedPart part, out Playground.SessionState state)
        {
            part = null;
            state = default;
            int ride = world.Agents.RidePart[i];
            if (ride == 0) return false;
            part = world.Parts.Find(ride);
            if (part == null || !Playground.IsGathering(part.Kind)) return false;
            state = State(world, part);
            return true;
        }
    }
}
