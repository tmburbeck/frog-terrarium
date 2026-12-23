namespace FrogTerrarium.Simulation
{
    /// <summary>A short musical flourish for something good that just happened.</summary>
    public enum Sting : byte
    {
        /// <summary>A new mutation or hybrid seen for the first time: a rising sparkle of wonder.</summary>
        Discovery = 0,
        /// <summary>A step of the story done, or a daily request finished: a bright "ta-da".</summary>
        Quest = 1,
        /// <summary>A story chapter finished: a fuller fanfare.</summary>
        Chapter = 2,
        /// <summary>Research done, a contract done, the tank upgraded: a small bell chime.</summary>
        Milestone = 3,
    }

    /// <summary>
    /// Notices the moments the music reacts to by watching the game's own counters (so nothing in
    /// the simulation has to know about music): story steps and chapters, finished daily requests,
    /// new mutations and hybrids. Also says when the tank is in trouble (a critical alert), which
    /// brings in a quiet tension layer. The first look at a tank only remembers where things are,
    /// so loading a game is not a fanfare.
    /// </summary>
    public sealed class MusicMoments
    {
        private bool _primed;
        private int _requests, _chapter, _beat;
        private bool _ended;
        private ushort _mutations;
        private ulong _hybrids;

        /// <summary>The biggest new moment since the last look, if any.</summary>
        public Sting? Check(World world)
        {
            var story = world.Story;
            int chapter = story != null ? story.Chapter : 0, beat = story != null ? story.Beat : 0;
            bool ended = story != null && story.Ended;
            int requests = world.Requests.Completed + world.Goals.FinishedTotal + world.Commissions.Finished;
            ushort mutations = world.DiscoveredMutations;
            ulong hybrids = world.DiscoveredHybrids;
            Sting? found = null;
            if (_primed)
            {
                if ((mutations & ~_mutations) != 0 || (hybrids & ~_hybrids) != 0) found = Sting.Discovery;
                if (requests > _requests || (story != null && beat != _beat && chapter == _chapter)) found = Sting.Quest;
                if (story != null && (chapter > _chapter || (ended && !_ended))) found = Sting.Chapter;
            }
            _primed = true;
            _requests = requests;
            _chapter = chapter;
            _beat = beat;
            _ended = ended;
            _mutations = mutations;
            _hybrids = hybrids;
            return found;
        }

        /// <summary>Forget the last tank (a new game or a load).</summary>
        public void Reset() => _primed = false;

        /// <summary>The tank is in trouble: a storm or the like is on, or at least one critical alert is up.</summary>
        public static bool Trouble(World world)
        {
            if (world.Troubles.Running) return true;
            foreach (var al in world.Alerts.All) if (al.Level == AlertLevel.Critical) return true;
            return false;
        }
    }
}
