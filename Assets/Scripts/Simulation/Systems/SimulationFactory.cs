namespace FrogTerrarium.Simulation
{
    /// <summary>Builds a simulation with the standard set of systems in the standard order.</summary>
    public static class SimulationFactory
    {
        public static SimulationLoop CreateDefault(World world)
        {
            var sim = new SimulationLoop(world);
            sim.AddSystem(new EnvironmentSystem());
            sim.AddSystem(new NeedsSystem());
            sim.AddSystem(new BrainSystem());
            // The ground gives under the frogs before they are stood on it (see Substrate).
            sim.AddSystem(new SubstrateSystem());
            sim.AddSystem(new MovementSystem());
            sim.AddSystem(new LifecycleSystem());
            sim.AddSystem(new FeederSystem());
            sim.AddSystem(new CricketColonySystem());
            sim.AddSystem(new AutomationSystem());
            sim.AddSystem(new EconomySystem());
            sim.AddSystem(new BuildSystem());
            sim.AddSystem(new AgeingSystem());
            sim.AddSystem(new PlantSystem());
            sim.AddSystem(new SoilSystem());
            sim.AddSystem(new FruitFlySystem());
            sim.AddSystem(new RequestSystem());
            sim.AddSystem(new MomentSystem());
            sim.AddSystem(new GoalSystem());
            sim.AddSystem(new CommissionSystem());
            sim.AddSystem(new AlertSystem());
            sim.AddSystem(new ScenarioSystem());
            sim.AddSystem(new StorySystem());
            sim.AddSystem(new AwakeningSystem());
            sim.AddSystem(new CultureSystem());
            sim.AddSystem(new FactionSystem());
            sim.AddSystem(new LanguageSystem());
            sim.AddSystem(new TechSystem());
            sim.AddSystem(new FutureSystem());
            sim.AddSystem(new BeyondSystem());
            sim.AddSystem(new ExpeditionSystem());
            sim.AddSystem(new TroubleSystem());
            sim.AddSystem(new DerbySystem());
            return sim;
        }
    }
}
