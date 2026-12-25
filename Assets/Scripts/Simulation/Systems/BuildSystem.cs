namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The tank build, once a second (Phase 6): Mastery for every minute the tank stays healthy,
    /// picking the star of the show (Star frog keystone), and escaped frogs coming home by
    /// themselves (Open lid keystone). Other build effects live in the systems they change.
    /// </summary>
    public sealed class BuildSystem : ISimSystem
    {
        public string Name => "Build";
        public int TicksPerSecond => 1;

        private long _minute = long.MinValue;
        private float _starTimer;

        public void Tick(World world, float dt)
        {
            var build = world.Build;

            // A healthy tank earns Mastery each minute, more the longer the streak.
            long minute = (long)(world.SimTime / 60.0);
            if (_minute == long.MinValue) _minute = minute; // just started or loaded: start counting from here
            if (minute != _minute)
            {
                _minute = minute;
                if (world.Economy.Enabled) HealthyMinute(world);
            }

            _starTimer -= dt;
            if (_starTimer <= 0f)
            {
                _starTimer = 10f;
                build.StarId = build.Has(TankBuild.StarFrog) ? EconomySystem.FindStar(world) : 0;
            }

            // A keystone unlocks its school's reward table for good.
            if (world.Economy.Enabled && build.Nodes != 0)
            {
                var unlocked = TankLooks.UnlockRewardTables(world);
                if (unlocked != null)
                    foreach (var name in unlocked)
                        world.Announce("Keystone reward: the " + name.ToLowerInvariant() + " is unlocked (Build menu, Tank tab, Table page).");
            }

            if (build.Has(TankBuild.OpenLid))
            {
                for (int k = world.Escaped.Count - 1; k >= 0; k--)
                {
                    var e = world.Escaped[k];
                    if (world.SimTime - e.Time < TankBuild.OpenLidReturnSeconds) continue;
                    string name = SpeciesCatalog.FrogName(e.Id);
                    if (world.BringBack(k)) world.Announce(name + " came home by itself, with a little gift.");
                }
            }
        }

        /// <summary>One minute's check: a healthy tank adds to the streak and earns Mastery; otherwise the streak ends.</summary>
        public static void HealthyMinute(World world)
        {
            var build = world.Build;
            var report = TankHealth.Compute(world);
            if (report.Frogs > 0 && report.Score >= TankBuild.HealthyScore)
            {
                build.HealthyMinutes++;
                build.AddXp(world, TankBuild.XpPerHealthyMinute + System.Math.Min(4, build.HealthyMinutes / 10));
            }
            else build.HealthyMinutes = 0;
        }
    }
}
