using System.Collections;
using System.IO;
using FrogTerrarium.Game;
using FrogTerrarium.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FrogTerrarium.Tests
{
    public class SandboxPlayModeTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            // Remove everything the bootstrap created so tests do not affect each other.
            foreach (var name in new[] { "Test Bootstrap", "Simulation", "Tank Terrain", "Tank Visuals", "Sun", "Main Camera" })
            {
                GameObject go;
                while ((go = GameObject.Find(name)) != null) Object.DestroyImmediate(go);
            }
            _root = null;
        }

        private SandboxBootstrap Boot(int frogs = 10, int insects = 40)
        {
            _root = new GameObject("Test Bootstrap");
            _root.SetActive(false);
            var boot = _root.AddComponent<SandboxBootstrap>();
            boot.startingFrogs = frogs;
            boot.startingInsects = insects;
            _root.SetActive(true);
            return boot;
        }

        private static float SumOfX(World w)
        {
            float sum = 0f;
            for (int i = 0; i < w.Agents.Count; i++) sum += w.Agents.PosX[i];
            return sum;
        }

        [Test]
        public void Materials_LoadWithARealShader()
        {
            // Guards against the pink-everything bug: materials must be real assets with a working shader.
            foreach (var name in GameMaterials.Names)
            {
                var mat = GameMaterials.Load(name);
                Assert.IsNotNull(mat, name + " material missing");
                // A shader that failed to compile shows up as Hidden/InternalErrorShader here.
                Assert.AreEqual(GameMaterials.ExpectedShader(name), mat.shader.name, name + " uses the wrong shader");
                if (GameMaterials.NeedsInstancing(name))
                    Assert.IsTrue(mat.enableInstancing, name + " needs GPU instancing enabled");
            }
        }

        [UnityTest]
        public IEnumerator Sandbox_StartsWithVisuals()
        {
            var boot = Boot();
            yield return null;
            Assert.IsTrue(boot.Runner.VisualsReady, "frog and insect meshes or materials missing");
            var world = boot.Runner.Sim.World;
            Assert.AreEqual(world.Terrain.ChunksX * world.Terrain.ChunksZ, boot.Terrain.ChunkCount);
            var chunk = GameObject.Find("Tank Terrain/Chunk 0");
            Assert.IsNotNull(chunk);
            Assert.AreEqual("Terrain", chunk.GetComponent<Renderer>().sharedMaterial.name);
            Assert.IsNotNull(GameObject.Find("Tank Terrain/Water"));
            Assert.AreEqual(3, world.Devices.Count, "starter tank should have a heater, a mister and a feeder");
        }

        [UnityTest]
        public IEnumerator Terrain_RedrawsAfterSculpting()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            var mesh = GameObject.Find("Tank Terrain/Chunk 0").GetComponent<MeshFilter>().sharedMesh;
            float before = mesh.bounds.max.y;
            TerrainBrush.Apply(world.Terrain, BrushMode.Raise, world.Terrain.MinX + 2f, world.Terrain.MinZ + 2f, 1f, 2f, 1f);
            yield return null;
            Assert.Greater(mesh.bounds.max.y, before + 0.5f, "chunk mesh was not rebuilt after the edit");
        }

        [UnityTest]
        public IEnumerator Benchmark_TopsUpToFiveHundredAnimals_ThenPutsTheTankBack()
        {
            var boot = Boot();
            yield return null;
            var before = boot.Runner.Sim.World;
            int frogsBefore = before.Agents.CountOf(FrogTerrarium.Simulation.AgentKind.Frog);
            double moneyBefore = before.Economy.Money;
            // The on-screen Speed test button needs these, for laptops where F8 does something else.
            Assert.AreSame(boot.Benchmark, boot.Hud.benchmark);
            Assert.AreSame(boot.Overlay, boot.Hud.overlay);
            int partsBefore = before.Parts.Count, nightBefore = GameSettings.TankNight;
            var orbit = Camera.main.GetComponent<OrbitCamera>();
            orbit.distance = 5f;
            orbit.yaw = 123f;
            boot.Benchmark.Begin();
            Assert.AreNotSame(before, boot.Runner.Sim.World, "the test runs in its own standard tank");
            Assert.AreEqual(0f, orbit.yaw, "seen from the test's fixed spot");
            Assert.IsTrue(orbit.inputLocked);
            Assert.IsTrue(boot.Benchmark.Running);
            Assert.Greater(boot.Runner.Sim.World.Parts.Count, partsBefore + 50, "the speed test builds plenty of pieces");
            Assert.Greater(boot.Runner.Sim.World.Parts.Lights.Count, 0, "and lamps, lit at night");
            Assert.AreEqual(2, GameSettings.TankNight);
            Assert.GreaterOrEqual(boot.Runner.Sim.World.Agents.Count, 500);
            Assert.AreEqual(PerformanceBenchmark.TargetFrogs, boot.Runner.Sim.World.Agents.CountOf(FrogTerrarium.Simulation.AgentKind.Frog));
            // The test tank stays the same as new kinds of piece are added (results stay comparable).
            Assert.AreEqual(FrogTerrarium.Simulation.PartKind.Vine, FrogTerrarium.Simulation.Parts.All[PerformanceBenchmark.PieceKindsTested - 1].Kind);
            foreach (var p in boot.Runner.Sim.World.Parts.All)
                Assert.AreNotEqual(FrogTerrarium.Simulation.PartKind.FruitDish, p.Kind, "newer kinds are left out of the test");
            for (int i = 0; i < 5; i++) yield return null;
            StringAssert.Contains("Benchmark running", boot.Benchmark.Status);
            StringAssert.Contains("Benchmark running", boot.Overlay.BuildText());
            Assert.IsTrue(PerformanceBenchmark.AnyRunning, "playtest stats skip these minutes");
            Assert.GreaterOrEqual(FrameClock.ScriptMsOf(Time.frameCount - 1), 0.0, "the frame clock times the game's own code each frame");

            boot.Benchmark.EndNow();
            Assert.IsFalse(boot.Benchmark.Running);
            Assert.IsFalse(PerformanceBenchmark.AnyRunning);
            var after = boot.Runner.Sim.World;
            Assert.AreEqual(frogsBefore, after.Agents.CountOf(FrogTerrarium.Simulation.AgentKind.Frog), "the speed test's frogs go away again");
            Assert.AreEqual(moneyBefore, after.Economy.Money, 0.01, "and cost nothing");
            Assert.AreEqual(partsBefore, after.Parts.Count, "its pieces go away too");
            Assert.AreEqual(nightBefore, GameSettings.TankNight, "and the night setting is back as it was");
            Assert.AreEqual(5f, orbit.distance, 1e-4f, "the camera goes back where it was");
            Assert.AreEqual(123f, orbit.yaw, 1e-4f);
            Assert.IsFalse(orbit.inputLocked);
            StringAssert.Contains("back as it was", boot.Benchmark.Status);
            StringAssert.Contains("High detail", boot.Benchmark.Status, "the result says which costlier looks were on");
            StringAssert.Contains("Worst frame: ", boot.Benchmark.Status, "the result says what happened around the worst frame");
            StringAssert.Contains("Slowest frames: ", boot.Benchmark.Status, "and when the slowest frames came");
        }

        [UnityTest]
        public IEnumerator Benchmark_Breakdown_SwitchesThingsOffOneAtATime_ThenPutsThemBack()
        {
            var boot = Boot();
            yield return null;
            var cam = Camera.main;
            Assert.IsNotNull(cam);
            var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
            bool shadowsBefore = data.renderShadows, effectsBefore = data.renderPostProcessing;
            boot.Benchmark.Begin();
            // Past the unmeasured first second, and long enough for the frog brains to think a few
            // times, so there is a simulation time to report.
            float waited = 0f;
            while (waited < PerformanceBenchmark.WarmUp + 0.6f) { yield return null; waited += Time.unscaledDeltaTime; }
            boot.Benchmark.SkipToBreakdown();
            Assert.AreEqual(0, boot.Benchmark.Phase, "the breakdown starts with the shadows");
            Assert.IsTrue(data.renderShadows, "each step first measures again with everything on");
            Assert.AreEqual(shadowsBefore, data.renderShadows);
            StringAssert.Contains("measuring what costs most", boot.Benchmark.Status);
            for (int i = 0; i < 3; i++) yield return null;
            waited = 0f;
            while (waited < PerformanceBenchmark.PhaseSettle + PerformanceBenchmark.BaselineSeconds + 0.3f && data.renderShadows)
            { yield return null; waited += Time.unscaledDeltaTime; }
            Assert.IsFalse(data.renderShadows, "then shadows are off while they are measured");
            Assert.Greater(boot.Benchmark.PhaseBaseMs[0], 0.0, "with its own everything-on measurement to compare against");

            boot.Benchmark.EndNow();
            Assert.IsFalse(boot.Benchmark.Running);
            Assert.AreEqual(-1, boot.Benchmark.Phase);
            Assert.AreEqual(shadowsBefore, data.renderShadows, "shadows are back");
            Assert.AreEqual(effectsBefore, data.renderPostProcessing, "screen effects are back");
            Assert.IsFalse(NightLights.Off);
            Assert.IsFalse(RoomView.Plain);
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_FrogPlainGround"), "the ground has its detail back");
            Assert.IsTrue(boot.Runner.DrawAnimals);
            Assert.IsTrue(boot.PartView.enabled);
            StringAssert.Contains("sim ", boot.Benchmark.Status);
            StringAssert.DoesNotContain("sim 0.00 ms per tick", boot.Benchmark.Status, "the simulation time is read before the tank is put back");
        }

        [UnityTest]
        public IEnumerator Frogs_HaveBrains_InTheRealGameLoop()
        {
            var boot = Boot(6, 40);
            float until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until) yield return null;
            var a = boot.Runner.Sim.World.Agents;
            int thinking = 0;
            for (int i = 0; i < a.Count; i++) if (a.Goal[i] != Goal.Idle) thinking++;
            Assert.AreEqual(a.Count, thinking, "every agent should have picked a goal");
            Assert.IsNotNull(boot.Runner.Brain);
            StringAssert.Contains("Brain", boot.Overlay.BuildText());
        }

        [UnityTest]
        public IEnumerator EveryLifeStageAndSpecies_DrawsAndThinks()
        {
            // Phase 2: eggs, tadpoles and the new species go through the real game loop without errors.
            var boot = Boot(4, 20);
            yield return null;
            var world = boot.Runner.Sim.World;
            TerrainBrush.Apply(world.Terrain, BrushMode.Lower, 0f, 0f, 2f, 1f, 1f);
            var g = Genome.Default;
            int eggId = world.Agents.Id[world.AddEgg(0f, 0f, 1, Sex.Female, g, g)];
            int tadpole = world.AddEgg(0.3f, 0f, 2, Sex.Male, g, g);
            world.Agents.Growth[tadpole] = SpeciesCatalog.Frogs[2].HatchAt + 1f;
            world.Agents.Stage[tadpole] = LifeStage.Tadpole;
            for (byte sp = 0; sp < SpeciesCatalog.Frogs.Length; sp++) world.AddFrog(-3f + sp, 3f, sp, Sex.Male);
            boot.Tools.SelectedAgentId = eggId;
            float until = Time.realtimeSinceStartup + 1.0f;
            while (Time.realtimeSinceStartup < until) yield return null;
            boot.Tools.SelectedAgentId = world.Agents.Id[world.Agents.Count - 1];
            yield return null;
            Assert.AreEqual(LifeStage.Egg, world.Agents.Stage[world.Agents.IndexOf(eggId)], "eggs stay eggs for a minute");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MutantsAndHybrids_DrawAndShowInTheMenus()
        {
            // Phase 3: frogs with every mutation, a hybrid, the inspector and the species book all
            // go through the real game loop without errors.
            var boot = Boot(4, 20);
            yield return null;
            var world = boot.Runner.Sim.World;
            var a = world.Agents;
            for (int m = 0; m < Mutations.Count; m++)
            {
                int f = world.AddFrog(-4f + 0.8f * m, -2f, (byte)(m % SpeciesCatalog.Frogs.Length), m % 2 == 0 ? Sex.Male : Sex.Female);
                var g = a.Genes[f];
                g.Alleles = Mutations.WithCopies(0u, (Mutation)m, 2);
                g.Generation = 3;
                a.Genes[f] = g;
            }
            int hybrid = world.AddFrog(2f, 2f, 0, Sex.Male);
            var hg = a.Genes[hybrid];
            hg.HybridSpecies = 3;
            hg.HybridShare = 0.5f;
            a.Genes[hybrid] = hg;
            boot.Tools.SelectedAgentId = a.Id[hybrid];
            boot.Hud.ShowPopulation = true;
            boot.Hud.ShowSpeciesBook = true;
            float until = Time.realtimeSinceStartup + 1.0f;
            while (Time.realtimeSinceStartup < until) yield return null;
            // Every page of the species book draws (portraits included).
            for (int tab = 1; tab < 4; tab++)
            {
                boot.Hud.BookTab = tab;
                for (int f = 0; f < 3; f++) yield return null;
            }
            boot.Tools.SelectedAgentId = a.Id[0];
            yield return null;
            Assert.Greater(world.TypesReadyToRegister().Count, 0, "the bred-true mutants can be named");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BuildingParts_DrawAndTheBuildMenuWorks()
        {
            // Phase 3: every kind of part draws, the Build menu, part inspector, moving and
            // blueprint placing all go through the real game loop without errors.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            for (int k = 0; k < Parts.All.Length; k++)
            {
                var info = Parts.All[k];
                var p = new PlacedPart { Kind = info.Kind, X = -5f + 1.6f * (k % 6), Z = -3f + 2.5f * (k / 6), Scale = 1f, R = info.R, G = info.G, B = info.B };
                if (info.Kind >= PartKind.Stage)
                {
                    // The band and rec room pieces are bigger: find each a free spot.
                    bool placed = false;
                    for (float z = 4.5f; z > -5f && !placed; z -= 0.5f)
                        for (float x = -8.5f; x < 8.5f && !placed; x += 0.25f)
                        {
                            p.X = x; p.Z = z;
                            if (info.OnBackWall) PartStore.ToBackWall(p, world.Terrain); // climbing wall pieces hang on the back wall
                            placed = world.Parts.Place(p, world.Terrain, out _) != null;
                        }
                    Assert.IsTrue(placed, info.Name + " found a spot");
                    continue;
                }
                Assert.IsNotNull(world.Parts.Place(p, world.Terrain, out string why), info.Name + ": " + why);
            }
            boot.Hud.OpenBuildMenu(true);
            Assert.AreEqual(Tool.Build, boot.Tools.CurrentTool);
            boot.Tools.SelectedPartId = world.Parts.All[0].Id;
            yield return null;
            yield return null;
            Assert.Greater(boot.PartView.ShapesDrawn, Parts.All.Length - 1, "every part is drawn");

            boot.Tools.StartMovingPart();
            Assert.AreEqual(Tool.MovePart, boot.Tools.CurrentTool);
            yield return null;
            boot.Tools.StartPlacingBlueprint(Blueprint.FromParts(world.Parts, "Test build"));
            Assert.AreEqual(Tool.PlaceBlueprint, boot.Tools.CurrentTool);
            yield return null;
            boot.Hud.OpenBuildMenu(false);
            Assert.AreEqual(Tool.Select, boot.Tools.CurrentTool);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FirstPerson_WalksInTheTank_AimsAtParts_AndHandsBackToTheOrbitCamera()
        {
            // Infrastructure: first-person build mode goes in and out through the real game loop.
            var boot = Boot(2, 0);
            yield return null;
            var world = boot.Runner.Sim.World;
            var fp = boot.FirstPerson;
            Assert.IsNotNull(fp);
            var orbit = Camera.main.GetComponent<OrbitCamera>();
            world.Parts.Clear();

            fp.SetActive(true);
            Assert.IsTrue(FirstPersonCamera.Active);
            Assert.IsFalse(orbit.enabled, "the orbit camera rests while you walk");
            Assert.AreEqual(Tool.Build, boot.Tools.CurrentTool);
            Assert.AreEqual(fp.Hotbar[0], boot.Tools.BuildKind);

            // Find a dry, flat spot and stand there facing +Z, with a post one step ahead.
            float sx = 0f, sz = 0f;
            bool found = false;
            for (float z = -3f; z < 3f && !found; z += 0.5f)
                for (float x = -6f; x < 6f && !found; x += 0.5f)
                {
                    float h = world.Terrain.HeightAt(x, z);
                    if (world.Terrain.IsWater(x, z) || world.Terrain.IsWater(x, z + 1f)) continue;
                    if (Mathf.Abs(world.Terrain.HeightAt(x, z + 1f) - h) > 0.1f) continue;
                    sx = x; sz = z; found = true;
                }
            Assert.IsTrue(found, "the starter tank has some flat dry ground");
            var info = Parts.Info(PartKind.Pillar);
            var post = world.Parts.Place(new PlacedPart { Kind = PartKind.Pillar, X = sx, Z = sz + 1f, Scale = 1f, R = info.R, G = info.G, B = info.B },
                                         world.Terrain, out string why);
            Assert.IsNotNull(post, why);
            fp.Body.Place(world.Parts, world.Terrain, sx, sz);
            fp.Yaw = 0f;
            fp.Pitch = 0f;
            for (int i = 0; i < 4; i++) yield return null;

            var cam = Camera.main.transform.position;
            Assert.AreEqual(sx, cam.x, 0.05f);
            Assert.AreEqual(fp.Body.EyeY, cam.y, 0.05f, "the camera is at eye height");
            Assert.Less(Mathf.Abs(cam.x), world.Terrain.HalfSizeX, "inside the glass");
            Assert.AreEqual(post.Id, boot.Tools.LookPartId, "the crosshair is on the post");
            Assert.IsTrue(boot.Tools.HasCursor);

            fp.SetActive(false);
            Assert.IsFalse(FirstPersonCamera.Active);
            Assert.IsTrue(orbit.enabled);
            Assert.AreEqual(sx, orbit.target.x, 0.05f, "the orbit camera looks at where you stood");
            yield return null;
            Assert.AreEqual(0, boot.Tools.LookPartId, "no crosshair outside first person");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AlwaysNight_LightsGlow_TheTankDims_AndTheSimKnows()
        {
            // Infrastructure part 4: night comes from the clock or Settings, reaches the simulation and the lamps.
            int before = GameSettings.TankNight;
            try
            {
                GameSettings.TankNight = 2; // always night
                var boot = Boot(2, 10);
                yield return null;
                var world = boot.Runner.Sim.World;
                var info = Parts.Info(PartKind.LampPost);
                bool placed = false;
                for (float x = -5f; x < 5f && !placed; x += 0.5f)
                    placed = world.Parts.Place(new PlacedPart { Kind = PartKind.LampPost, X = x, Z = 0f, Scale = 1f, R = info.R, G = info.G, B = info.B },
                                               world.Terrain, out _) != null;
                Assert.IsTrue(placed);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.Greater(world.Night, 0.9f, "the simulation hears it is night");
                Assert.Greater(boot.Night.Night, 0.9f);
                Assert.Less(boot.Visuals.Dim, 0.6f, "the tank lamp dims at night");
                Assert.Less(boot.Visuals.Lamp.intensity, TankVisuals.LampIntensity);
                Assert.AreEqual(1, world.Parts.Lights.Count);

                GameSettings.TankNight = 1; // always day: fades back
                float until = Time.realtimeSinceStartup + 6f;
                while (world.Night > 0f && Time.realtimeSinceStartup < until) yield return null;
                Assert.AreEqual(0f, world.Night, 1e-3f);
                Assert.AreEqual(1f, boot.Visuals.Dim, 1e-3f);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                GameSettings.TankNight = before;
            }
        }

        [UnityTest]
        public IEnumerator MoneyMode_MenusAndSellingWork()
        {
            // Phase 3 part 3: a new game keeps track of money; the Money menu, the inspector's Sell and
            // order buttons, and selling all go through the real game loop without errors.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            var eco = world.Economy;
            Assert.IsTrue(eco.Enabled, "new games start in money mode");
            int frog = -1;
            for (int i = 0; i < world.Agents.Count; i++) if (world.Agents.IsLandFrog(i)) { frog = i; break; }
            Assert.GreaterOrEqual(frog, 0);
            eco.Contracts.Add(new Contract { Id = 99, Kind = ContractKind.Species, A = world.Agents.Species[frog], Needed = 2, Reward = 50f, Deadline = 1e6, Buyer = "A zoo" });
            int id = world.Agents.Id[frog];
            boot.Tools.SelectedAgentId = id;
            boot.Hud.OpenMoneyMenu(true);
            for (int k = 0; k < 5; k++) yield return null;
            double before = eco.Money;
            boot.Tools.SellFrog(id);
            Assert.Greater(eco.Money, before, "selling pays");
            Assert.AreEqual(-1, world.Agents.IndexOf(id));
            boot.Hud.OpenMoneyMenu(false);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MasteryWindow_TakesNodesAndShowsTheBadge()
        {
            // Phase 6 part 1: the Mastery window draws in the real game, and in money mode Mastery
            // from the game loop turns into points that can be spent.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            Assert.IsTrue(world.Economy.Enabled);
            world.Build.AddXp(world, TankBuild.XpToReach(2));
            Assert.AreEqual(2, world.Build.FreePoints(world));
            boot.Hud.OpenMastery(true);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsTrue(world.Build.Take(world, 20, out string why), why);
            Assert.IsTrue(world.Build.Take(world, 30, out why), why);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.AreEqual("Wild Funhouse", world.Build.Badge);
            boot.Hud.OpenMasteryWithCode(world.Build.Code);
            for (int k = 0; k < 5; k++) yield return null;
            boot.Hud.OpenMastery(false);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator GoalBoard_WorksInTheSandbox()
        {
            // Phase 9 part 1: the board fills by itself, a goal can be picked, and the panel and the small
            // list at the top left draw without errors.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            world.Goals.Refresh(world);
            Assert.IsTrue(world.Goals.NeedsPick);
            boot.Hud.OpenRequests(true);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsTrue(world.Goals.Pick(world, GoalSize.Long, 0));
            world.Goals.AddOwn("Build a castle");
            for (int k = 0; k < 5; k++) yield return null;
            boot.Hud.OpenRequests(false);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsNotNull(world.Goals.Active[2]);

            // Part 2: the commissions tab, with offers, a brief being worked on, an opening and a score.
            world.Commissions.Refresh(world);
            Assert.AreEqual(CommissionBoard.OffersAtOnce, world.Commissions.Offers.Count);
            boot.Hud.OpenGoals(GameHud.GoalTab.Commissions);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(world.Commissions.Take(world, 0));
            for (int k = 0; k < 3; k++) yield return null;
            world.Commissions.Active.LastScore = world.Commissions.Active.BestScore = 72;
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(world.Commissions.Finish(world));
            boot.Hud.OpenGoals(GameHud.GoalTab.Requests);
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.OpenRequests(false);
        }

        [UnityTest]
        public IEnumerator Expeditions_PanelGoesThroughAWholeTrip()
        {
            // Phase 9 part 3: planning, a stop, unpacking and building a find, through the real game loop.
            var boot = Boot(6, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            var board = world.Expeditions;
            boot.Hud.OpenGoals(GameHud.GoalTab.Expeditions);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(board.Leave(world, 4, FindKind.Curio, 0, out string why), why);
            for (int k = 0; k < 3; k++) yield return null;
            board.Update(world, 100f);
            Assert.IsTrue(board.Out.Waiting);
            for (int k = 0; k < 3; k++) yield return null;
            board.Out.Pack.Add(new Find { Kind = FindKind.Curio, Rarity = 1, Place = 4 });
            board.TurnBack();
            board.Update(world, 100f);
            Assert.IsNull(board.Out);
            for (int k = 0; k < 3; k++) yield return null;
            boot.Tools.ChooseBuildPart(PartKind.Geode);
            Assert.IsFalse(world.Economy.PartUnlocked(PartKind.Geode));
            Assert.IsTrue(board.Keep(world, 0, out _));
            Assert.IsTrue(world.Economy.PartUnlocked(PartKind.Geode));
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.OpenRequests(false);
        }

        [UnityTest]
        public IEnumerator Trouble_PanelGoesThroughAWarningAndAStorm()
        {
            // Phase 9 part 4: the warning, the storm itself (with the lights going down) and the result, through the real game loop.
            var boot = Boot(6, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            boot.Hud.OpenGoals(GameHud.GoalTab.Trouble);
            for (int k = 0; k < 3; k++) yield return null;
            world.Troubles.Warn(world, TroubleKind.Storm);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(world.Troubles.PickPlan(world, 1, out string why), why);
            world.Troubles.Begin(world);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(world.Troubles.PowerOut);
            Assert.Greater(world.Troubles.Dark, 0f);
            world.Troubles.Update(world, TroubleBoard.LastsSeconds);
            Assert.IsFalse(world.Troubles.Here);
            Assert.GreaterOrEqual(world.Troubles.LastScore, 0);
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.OpenRequests(false);
        }

        [UnityTest]
        public IEnumerator Derby_LaysACourseAndRunsARace()
        {
            // Phase 9 part 5: flags, a race with Sheen Pets' frogs drawn beside the tank's own, and the result, through the real game loop.
            var boot = Boot(6, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            var derby = world.Derby;
            boot.Hud.OpenGoals(GameHud.GoalTab.Derby);
            bool laid = false;
            string why = "";
            for (float x = -6f; x <= 6f && !laid; x += 2f)
                for (float z = -3f; z <= 3f && !laid; z += 1.5f) laid = derby.LayCourse(world, x, z, out why);
            Assert.IsTrue(laid, why);
            for (int k = 0; k < 3; k++) yield return null;
            int id = derby.Fastest(world, 1)[0].Key, i = world.Agents.IndexOf(id);
            world.Agents.MateId[i] = 0;
            world.Agents.RidePart[i] = 0;
            world.Agents.Hunger[i] = world.Agents.Thirst[i] = world.Agents.Stress[i] = 0f;
            Assert.IsTrue(derby.Enter(world, id, RaceTactic.Steady, false, out why), why);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsTrue(derby.On);
            Assert.AreEqual(DerbyBoard.RivalCount, derby.Rivals.Count);
            for (int k = 0; k < 1200 && derby.On; k++)
            {
                boot.Runner.Sim.Advance(0.25);
                if (k % 10 == 0) yield return null;
            }
            Assert.IsNotNull(derby.Last);
            Assert.AreEqual(1, derby.Races);
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.OpenRequests(false);
        }

        [UnityTest]
        public IEnumerator Culture_DrawsFrogArtAndOutfits()
        {
            // Alternative reality stage 2: dressed frogs, a frog-made piece and the Culture tab go through
            // the real game loop without errors.
            var boot = Boot(6, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            AwakeningState.Start(world);
            world.Awakening.Dismiss();
            world.Awakening.Leaps = 1;
            world.Awakening.Stage = 2;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 2);
                a.Genes[i] = g;
                world.Culture.Dressed[a.Id[i]] = new Outfit { Wear = (Wearable)(1 + i % CultureState.Wearables), Hue = 0.1f * (i % 10), R = 180, G = 120, B = 90 };
            }
            PlacedPart art = null;
            for (float x = -5f; x < 5f && art == null; x += 0.5f)
                art = world.Parts.Place(new PlacedPart { Kind = PartKind.PebbleSpiral, X = x, Z = 1f, R = 160, G = 150, B = 140 }, world.Terrain, out _);
            Assert.IsNotNull(art);
            world.Culture.Works.Add(new ArtWork { PartId = art.Id, Maker = 1, Species = 0, Hue = 0.4f });
            boot.Tools.SelectedPartId = art.Id;
            boot.Hud.OpenGoals(GameHud.GoalTab.Culture);
            for (int k = 0; k < 5; k++) yield return null;
            boot.Tools.CopySelectedPart();
            Assert.AreNotEqual(Tool.Build, boot.Tools.CurrentTool, "only frogs can make it");
            boot.Tools.RemovePart(art.Id);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsNull(world.Parts.Find(art.Id));
            boot.Hud.OpenRequests(false);
        }

        [UnityTest]
        public IEnumerator Factions_DrawTheirTabStripesAndBorders()
        {
            // Alternative reality stage 3: painted frogs, border stones, a meeting and the Factions tab go
            // through the real game loop without errors.
            var boot = Boot(14, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            AwakeningState.Start(world);
            world.Awakening.Dismiss();
            world.Awakening.Leaps = 1;
            world.Awakening.Stage = 3;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 2);
                a.Genes[i] = g;
                a.Stage[i] = LifeStage.Adult;
                a.Hunger[i] = a.Thirst[i] = a.Stress[i] = 0f;
            }
            world.Factions.Step(world, 1f);
            var known = world.Factions.Known;
            Assert.AreEqual(2, known.Count);
            Assert.IsTrue(world.Factions.StartTalks(world, known[0], known[1], TalkKind.NightWalk, out string why), why);
            boot.Hud.OpenGoals(GameHud.GoalTab.Factions);
            boot.Hud.OpenBond(known[0], known[1]);
            for (int k = 0; k < 5; k++) yield return null;
            boot.Tools.SelectedAgentId = known[0].Leader;
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsTrue(FactionState.Active(world));
            boot.Hud.OpenRequests(false);
        }

        [UnityTest]
        public IEnumerator LaterStages_DrawTheirTabsSubtitlesAndUprightFrogs()
        {
            // Alternative reality stages 4 to 6: subtitles, a building site, upright frogs, the Hush and the
            // three new tabs go through the real game loop without errors.
            var boot = Boot(14, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            AwakeningState.Start(world);
            world.Awakening.Dismiss();
            world.Awakening.Leaps = 1;
            world.Awakening.Stage = 6;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(Mutations.WithCopies(g.Alleles, Mutation.Spark, 2), Mutation.Upright, i % 2);
                a.Genes[i] = g;
                a.Stage[i] = LifeStage.Adult;
                a.Hunger[i] = a.Thirst[i] = a.Stress[i] = 0f;
            }
            world.Factions.Step(world, 1f);
            for (int k = 0; k < 600 && (world.Language.Speaking.Count == 0 || world.Language.Puzzle == null); k++) world.Language.Step(world, 1f);
            Assert.Greater(world.Language.Speaking.Count, 0);
            for (int k = 0; k < 300 && world.Tech.Project == null; k++) world.Tech.Step(world, 1f);
            Assert.IsNotNull(world.Tech.Project);
            world.Tech.Done[(int)world.Tech.Project.What] = 40f;
            var faction = world.Factions.Known[0];

            boot.Hud.OpenGoals(GameHud.GoalTab.Language);
            boot.Hud.OpenDictionary(faction);
            for (int k = 0; k < 5; k++) yield return null;
            boot.Hud.OpenGoals(GameHud.GoalTab.Inventions);
            for (int k = 0; k < 5; k++) yield return null;
            for (int k = 0; k < TechState.Inventions; k++) world.Tech.Invented |= (ushort)(1 << k);
            boot.Hud.OpenGoals(GameHud.GoalTab.Future);
            for (int k = 0; k < 60 && world.Future.Offers.Count == 0; k++) world.Future.Step(world, 1f);
            Assert.Greater(world.Future.Offers.Count, 0);
            Assert.Greater(world.Future.Hush.Count, 1);
            for (int k = 0; k < 5; k++) yield return null;
            world.Future.Choose(world, world.Future.Offers[0]);
            boot.Tools.SelectedAgentId = faction.Leader;
            for (int k = 0; k < 5; k++) yield return null;
            LogAssert.NoUnexpectedReceived();
            boot.Hud.OpenRequests(false);
        }

        [UnityTest]
        public IEnumerator RequestsPanel_ShowsTodaysRequests()
        {
            // Phase 6 part 2: the game tells the board today's date, requests arrive in money mode,
            // and the Requests panel (with a live wish and a swap) draws without errors.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            Assert.Greater(world.Requests.Today, 0, "the game sets today's date");
            world.Requests.Refresh(world);
            Assert.GreaterOrEqual(world.Requests.CountOpen, 3);
            world.Economy.VisitorsPerMinute = 5f;
            world.Requests.WishTimer = 0.1f;
            world.Requests.UpdateWishes(world, 1f);
            boot.Hud.OpenRequests(true);
            for (int k = 0; k < 5; k++) yield return null;
            var first = world.Requests.Open.Find(r => !r.Weekly && !r.Live);
            Assert.IsTrue(world.Requests.Reroll(world, first.Id, out string why), why);
            for (int k = 0; k < 5; k++) yield return null;
            boot.Hud.OpenRequests(false);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PlayMoments_DrawInTheGame()
        {
            // Phase 6 part 3: a highlight ping (watched through the HUD), a choice card that is
            // answered, a star frog in the inspector, a show, and every album page draw without errors.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            int frog = -1;
            for (int i = 0; i < world.Agents.Count; i++) if (world.Agents.IsLandFrog(i)) { frog = i; break; }
            Assert.GreaterOrEqual(frog, 0);
            for (int k = 0; k < 10; k++) world.Moments.NoteShowPlayed(world, frog);
            var star = world.Moments.Find(world.Agents.Id[frog]);
            Assert.IsTrue(star.IsStar);
            var ping = world.Moments.Ping(world, HighlightKind.Squabble, "Test squabble", 0f, 0f, star.Id);
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.WatchHighlight(world, ping);
            Assert.IsTrue(ping.Watched);
            for (int k = 0; k < 3; k++) yield return null;
            world.Moments.Pending = new Choice { Kind = ChoiceKind.TappingKid, Expires = world.SimTime + 100.0 };
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsNotEmpty(world.Moments.Answer(world, 1));
            world.Economy.Money = 500;
            world.Parts.Place(new PlacedPart { Kind = PartKind.Slide, X = 0f, Z = 0f, Scale = 1f, R = 200, G = 80, B = 60 }, world.Terrain, out _);
            boot.Hud.OpenRequests(true);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(world.Moments.StartShow(world, out string why), why);
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.OpenRequests(false);
            boot.Hud.OpenAlbum(true);
            for (int tab = 0; tab < 4; tab++)
            {
                boot.Hud.AlbumTab = tab;
                for (int k = 0; k < 3; k++) yield return null;
            }
            Assert.IsTrue(boot.Hud.ShowAlbum);
            boot.Hud.OpenAlbum(false);

            // The camera: the viewfinder draws, judges the view live, keeps clicks from building, and puts away.
            boot.Hud.OpenSnapMode(true);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsTrue(boot.Hud.IsPointerOverUi(Vector3.zero), "clicks take photos in camera mode");
            Assert.IsNotNull(boot.Hud.JudgeView());
            Assert.IsNotNull(boot.Hud.Journal);
            boot.Hud.OpenSnapMode(false);
            Assert.IsFalse(boot.Hud.SnapMode);

            // The Quit question draws, keeps clicks off the tank, and goes away again.
            boot.Hud.ShowGameMenu = true;
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.OpenQuit(true);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(boot.Hud.ShowQuit);
            Assert.IsFalse(boot.Hud.ShowGameMenu);
            Assert.IsTrue(boot.Hud.IsPointerOverUi(Vector3.zero), "clicks answer the question");
            boot.Hud.OpenQuit(false);
            Assert.IsFalse(boot.Hud.ShowQuit);

            // The title screen draws over the tank, keeps clicks off the tank, and closes.
            // Settings opens over it; pressing play flies the camera back to where it was and hands it back.
            var orbit = Camera.main != null ? Camera.main.GetComponent<OrbitCamera>() : null;
            float yawBefore = orbit != null ? orbit.yaw : 0f;
            boot.Hud.OpenTitle(true);
            for (int k = 0; k < 5; k++) yield return null;
            Assert.IsTrue(boot.Hud.IsPointerOverUi(Vector3.zero));
            if (orbit != null)
            {
                Assert.IsTrue(orbit.inputLocked, "the title flies the camera");
                Assert.AreNotEqual(0f, orbit.frameShift.x, "the tank sits to one side");
            }
            boot.Hud.OpenSettings(true);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(boot.Hud.ShowTitle && boot.Hud.ShowSettings);
            boot.Hud.OpenSettings(false);
            boot.Hud.LeaveTitle();
            Assert.IsTrue(boot.Hud.TitleLeaving);
            yield return new WaitForSecondsRealtime(TitleArt.FlyInSeconds + 0.4f);
            Assert.IsFalse(boot.Hud.ShowTitle, "the fly-in ends");
            if (orbit != null)
            {
                Assert.IsFalse(orbit.inputLocked);
                Assert.AreEqual(Vector2.zero, orbit.frameShift);
                Assert.AreEqual(yawBefore, orbit.yaw, 0.01f);
            }
            // The room has furniture round the table (when the nature shader runs, as it does for the back wall).
            var room = Object.FindFirstObjectByType<RoomView>();
            if (room != null && room.Kind == RoomKind.Home && room.BackWall != null)
                Assert.Greater(room.FurnitureCount, 0);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PictureBackWalls_LoadTheirPictures()
        {
            for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
            {
                string file = BackWallPictures.Resource(kind);
                if (file == null) continue;
                var picture = Resources.Load<Texture2D>(file);
                Assert.IsNotNull(picture, file);
                Assert.GreaterOrEqual(picture.width, 4096, file + " stays sharp");
                Assert.AreEqual(TextureWrapMode.Repeat, picture.wrapModeU, file + " repeats along a long wall");
                Assert.AreEqual(TextureWrapMode.Clamp, picture.wrapModeV, file);
                Assert.Greater(picture.mipmapCount, 1, file + " doesn't shimmer from far away");
            }
            var boot = Boot(4, 10);
            yield return null;
            var room = Object.FindFirstObjectByType<RoomView>();
            if (room == null || room.BackWall == null) yield break; // no graphics here
            var world = boot.Runner.Sim.World;
            world.BackWall = TankLooks.FirstPictureBackWall;
            yield return null;
            yield return null;
            Assert.IsNotNull(room.BackWall.sharedMaterial.GetTexture("_Picture"), "the ship is on the wall");
            world.BackWall = 0;
            yield return null;
            yield return null;
            Assert.IsNull(room.BackWall.sharedMaterial.GetTexture("_Picture"), "and off it again");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator StoryAndTips_DrawInTheGame()
        {
            // Phase 6 part 4: the story starts from the runner, its chapter card and story panel draw,
            // a choice is answered, and a tip (which moves on when its menu opens) and the ? list draw.
            var boot = Boot(4, 10);
            yield return null;
            boot.Runner.StartStory(42);
            var world = boot.Runner.Sim.World;
            Assert.IsNotNull(world.Story);
            Assert.AreEqual(2, world.FrogCount());
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(world.Story.Current.Card);
            Assert.IsTrue(Story.Continue(world));
            for (int k = 0; k < 3; k++) yield return null;
            Assert.AreEqual("look", world.Story.Current.Id);
            // (Drawing itself is not checked here: the batch test runner does not call OnGUI, so anchors stay empty.)
            for (int guard = 0; guard < 40 && world.Story.Current.Id != "partner"; guard++) Story.Finish(world);
            Assert.AreEqual("partner", world.Story.Current.Id);
            Assert.IsTrue(world.Economy.Enabled);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsNotEmpty(Story.Choose(world, 1));
            boot.Hud.StartGuide("research");
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsNotNull(boot.Hud.ActiveGuide);
            boot.Hud.OpenMoneyMenu(true);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.AreEqual(1, boot.Hud.ActiveGuideStep, "opening Money moves the tip on");
            boot.Hud.OpenMoneyMenu(false);
            // Part 5: the storm and the last choice, through the game.
            for (int guard = 0; guard < 60 && world.Story.Current != null && world.Story.Current.Id != "lid"; guard++)
            {
                if (world.Story.Current.Choice != null) Story.Choose(world, 1); else Story.Finish(world);
            }
            Assert.AreEqual("lid", world.Story.Current.Id);
            for (int k = 0; k < 3; k++) yield return null;
            Story.Choose(world, 1);
            Assert.IsTrue(world.Chaos);
            for (int k = 0; k < 3; k++) yield return null;
            Assert.IsTrue(Story.Continue(world));
            Assert.IsTrue(world.Story.Ended);
            boot.Hud.OpenHelp(true);
            for (int k = 0; k < 3; k++) yield return null;
            boot.Hud.OpenHelp(false);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AwakenThisTank_KeepsTheShop_AndTheFrogsStartToWake()
        {
            // Phase 7 part 1: the story's ending, then "Awaken this tank": the shop is kept in its own
            // save, this tank wakes up and plays on, and the kept shop opens again as it was.
            var boot = Boot(4, 10);
            yield return null;
            boot.Runner.StartStory(42);
            var world = boot.Runner.Sim.World;
            for (int guard = 0; guard < 200 && !world.Story.Ended; guard++)
            {
                var beat = world.Story.Current;
                if (beat.Choice != null) Story.Choose(world, 0);
                else if (beat.Card) Story.Continue(world);
                else Story.Finish(world);
            }
            Assert.IsTrue(world.Story.Ended);
            string kept = null;
            try
            {
                Assert.IsTrue(boot.Runner.AwakenThisTank());
                kept = boot.Runner.ShopSavePath;
                Assert.IsTrue(File.Exists(kept), "the shop is kept in its own save");
                Assert.IsTrue(world.Awakening.On);
                Assert.AreEqual(AwakeningCard.Prologue, world.Awakening.PendingCard.Id);
                boot.Hud.OpenMoneyMenu(true);
                for (int k = 0; k < 10; k++) yield return null;
                boot.Hud.OpenMoneyMenu(false);
                world.Awakening.Dismiss();
                world.Awakening.Charge = world.Awakening.NextLeap;
                for (int k = 0; k < 12; k++) boot.Runner.Sim.Advance(0.25); // the awakening runs once a second (the loop catches up at most 0.25 s a call)
                yield return null;
                Assert.GreaterOrEqual(world.Awakening.Leaps, 1, "a leap once its time comes");

                boot.Runner.LoadShopSave();
                Assert.IsFalse(boot.Runner.Sim.World.Awakening.On, "the kept shop is as it was");
                Assert.IsTrue(boot.Runner.Sim.World.Story.Ended);
                for (int k = 0; k < 3; k++) yield return null;
            }
            finally
            {
                if (kept != null && File.Exists(kept)) File.Delete(kept);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EachAwakenedTank_GoesBackToItsOwnCopy()
        {
            // Two tanks awakened one after the other: beginning again in the first opens the first one's copy.
            var boot = Boot(4, 10);
            yield return null;
            var runner = boot.Runner;
            string first = null, second = null;
            try
            {
                runner.NewWorld(501);
                Assert.IsTrue(runner.AwakenThisTank());
                Assert.IsFalse(runner.AwakenThisTank(), "only once");
                first = runner.ShopSavePath;
                byte[] awake = SaveSystem.ToBytes(runner.Sim.World);

                runner.NewWorld(502);
                Assert.IsTrue(runner.AwakenThisTank());
                second = runner.ShopSavePath;
                Assert.AreNotEqual(first, second);

                runner.Restore(SaveSystem.FromBytes(awake), 1f);
                Assert.IsTrue(runner.HasShopSave);
                runner.BeginAgain();
                Assert.AreEqual(501UL, runner.Sim.World.Seed);
                Assert.IsFalse(runner.Sim.World.Awakening.On);
                yield return null;
            }
            finally
            {
                if (first != null && File.Exists(first)) File.Delete(first);
                if (second != null && File.Exists(second)) File.Delete(second);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TheLastStage_DrawsFrogsOfLight_AndBeginsAgain()
        {
            // Alternative reality stage 7: the last card, the Beyond tab, a frog of light's card and
            // the light itself go through the real game loop; without a kept copy the tank turns ordinary.
            var boot = Boot(12, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            AwakeningState.Start(world);
            world.Awakening.KeptAs = 1; // a copy that is not there
            world.Awakening.Dismiss();
            world.Awakening.Leaps = 1;
            world.Awakening.Stage = 7;
            world.Beyond.Begin(world);
            boot.Hud.OpenGoals(GameHud.GoalTab.Beyond);
            for (int k = 0; k < 3; k++) yield return null;
            for (int k = 0; k < 2000 && world.Beyond.Light.Count < 3; k++) world.Beyond.Step(world, 1f);
            Assert.GreaterOrEqual(world.Beyond.Light.Count, 3);
            world.Awakening.Dismiss();
            foreach (int id in world.Beyond.Light) { boot.Tools.SelectedAgentId = id; break; }
            world.Beyond.Ask(world);
            for (int k = 0; k < 5; k++) yield return null;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Greater(boot.Runner.Frogs.Lights, 0, "the orbs are drawn");
                Assert.GreaterOrEqual(boot.Runner.Frogs.Beams, world.Beyond.Light.Count - 1, "and joined by beams");
            }
            for (int k = 0; k < 2000 && !world.Beyond.Free; k++) world.Beyond.Step(world, 1f);
            Assert.AreEqual(AwakeningCard.Free, world.Awakening.PendingCard.Id);
            for (int k = 0; k < 5; k++) yield return null;
            world.Awakening.Dismiss();
            boot.Hud.OpenMoneyMenu(true);
            for (int k = 0; k < 5; k++) yield return null;
            boot.Hud.OpenMoneyMenu(false);

            Assert.IsFalse(boot.Runner.HasShopSave);
            int frogs = world.FrogCount();
            boot.Runner.BeginAgain();
            Assert.AreSame(world, boot.Runner.Sim.World);
            Assert.IsFalse(world.Awakening.On);
            Assert.AreEqual(frogs, world.FrogCount());
            for (int k = 0; k < 5; k++) yield return null;
            Assert.AreEqual(0, boot.Runner.Frogs.Lights);
            boot.Hud.OpenRequests(false);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HealthScreenAndSmartDevices_WorkInTheGame()
        {
            // Phase 3 part 4: the tank health screen, a smart controller, and the device inspector for
            // each automation tier all draw through the real game loop without errors.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            world.Economy.Money = 5000;
            world.Economy.Researched = ~0u;
            var heater = world.Devices.Add(DeviceKind.Heater, 2f, 1f);
            var mister = world.Devices.Add(DeviceKind.Mister, -2f, 1f);
            var feeder = world.Devices.Add(DeviceKind.Feeder, 0f, -2f);
            var controller = world.Devices.Add(DeviceKind.Controller, 1f, -1f);
            world.Dirt = 70f;
            boot.Hud.OpenHealth(true);
            for (int k = 0; k < 5; k++) yield return null;
            boot.Tools.CleanTank();
            Assert.Less(world.Dirt, 1f, "Clean now works");
            boot.Tools.SetCleaning(DeviceMode.Smart);
            Assert.AreEqual(DeviceMode.Smart, world.Cleaning);
            foreach (var d in new[] { heater, mister, feeder, controller })
            {
                boot.Tools.SelectedDeviceId = d.Id;
                for (var m = DeviceMode.Basic; m <= DeviceMode.Smart; m++)
                {
                    if (!DeviceStore.HasMode(d.Kind, m)) continue;
                    boot.Tools.SetDeviceMode(d, m);
                    Assert.AreEqual(m, d.Mode);
                    yield return null;
                    yield return null;
                }
            }
            for (int k = 0; k < 40; k++) yield return null;
            boot.Hud.OpenHealth(false);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BiggerTankAndStyles_RedrawInTheGame()
        {
            // Phase 3 part 3b: upgrading the tank rebuilds the ground, and a style set recolours it.
            var boot = Boot(4, 10);
            yield return null;
            var world = boot.Runner.Sim.World;
            world.Economy.Money = 5000;
            int chunks = boot.Terrain.ChunkCount;
            Assert.IsTrue(TankLooks.Upgrade(world, out string why), why);
            yield return null;
            yield return null;
            Assert.Greater(boot.Terrain.ChunkCount, chunks, "the bigger ground is drawn");
            Assert.IsTrue(TankLooks.UseStyle(world, 4, out why), why);
            boot.Hud.OpenBuildMenu(true);
            // Every page of the Build menu draws: parts, tank, blueprints.
            for (int tab = 0; tab < 3; tab++)
            {
                boot.Hud.BuildTab = tab;
                for (int k = 0; k < 3; k++) yield return null;
            }
            boot.Hud.BuildTab = 1;
            for (int page = 0; page < 4; page++)
            {
                boot.Hud.TankPage = page;
                for (int k = 0; k < 3; k++) yield return null;
            }
            // And every theme of pieces.
            boot.Hud.BuildTab = 0;
            for (int theme = -1; theme < BuildThemes.All.Length; theme++)
            {
                boot.Hud.BuildThemeOpen = theme;
                yield return null;
            }
            boot.Hud.OpenBuildMenu(false);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HeatAndHumidityViews_Work()
        {
            var boot = Boot();
            yield return null;
            boot.Terrain.mode = TerrainViewMode.Temperature;
            yield return null;
            boot.Terrain.mode = TerrainViewMode.Humidity;
            yield return null;
            boot.Terrain.mode = TerrainViewMode.Normal;
            yield return null;
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Music_PlaysTheThemeOnTheTitle_ThenRestsWhenPlayStarts()
        {
            // Background music (music plan part 1): the title plays the theme at once, made on a
            // background thread; starting play fades it out and the tank's own music waits a moment.
            var boot = Boot(2, 0);
            yield return null;
            Assert.IsNotNull(boot.Music, "the game has music");
            Assert.IsNotNull(boot.Music.GetComponent<AudioSource>());
            Assert.IsNotNull(boot.Music.Director);
            Assert.IsFalse(boot.Music.Director.Playing, "no music the moment a tank opens");

            boot.Hud.OpenTitle(true);
            float waited = 0f;
            while (boot.Music.PiecesRendered == 0 && waited < 20f) { yield return null; waited += Time.unscaledDeltaTime; }
            Assert.AreEqual(MusicMood.Title, boot.Music.Director.Mood);
            Assert.AreEqual(1, boot.Music.PiecesRendered, "the theme was made");
            Assert.AreEqual("Time for Frog", boot.Music.NowPlaying.Title);

            boot.Hud.OpenTitle(false);
            yield return new WaitForSecondsRealtime(MusicDirector.FadeSeconds + 0.5f);
            Assert.IsFalse(boot.Music.Director.Playing, "fades out when play starts");
            Assert.Greater(boot.Music.Director.RestLeft, 0f);

            float before = GameSettings.Music;
            GameSettings.Music = 2f;
            Assert.AreEqual(1f, GameSettings.Music, "the Music slider stops at full");
            GameSettings.Music = before;
        }

        [UnityTest]
        public IEnumerator Music_GoesElectronicWhenTheTankAwakens_AndComesBackIfItsSourceStops()
        {
            var boot = Boot(2, 0);
            yield return null;
            var source = boot.Music.GetComponent<AudioSource>();
            if (source.isPlaying) // (a test machine may have no sound at all)
            {
                source.Stop(); // what Unity does to every sound when the headphones are unplugged
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.IsTrue(source.isPlaying, "the music's mixer starts again");
            }

            AwakeningState.Start(boot.Runner.Sim.World);
            float waited = 0f;
            while (boot.Music.PiecesRendered == 0 && waited < 30f) { yield return null; waited += Time.unscaledDeltaTime; }
            Assert.AreEqual(1, boot.Music.PiecesRendered, "a piece was made within seconds");
            Assert.AreEqual(MusicMood.Awakened, boot.Music.NowPlaying.Mood);
            Assert.AreEqual(ElectroStyle.DarkElectro, boot.Music.NowPlaying.Style);
        }

        [UnityTest]
        public IEnumerator Music_PlaysAStingForGoodNews()
        {
            // Music plan part 4: good news brings a short flourish, even between pieces.
            var boot = Boot(2, 0);
            yield return null;
            GameMusic.Cheer(Sting.Quest);
            float waited = 0f;
            while (boot.Music.StingsPlayed == 0 && waited < 15f) { yield return null; waited += Time.unscaledDeltaTime; }
            Assert.AreEqual(1, boot.Music.StingsPlayed, "the sting played");
            Assert.AreEqual(Sting.Quest, boot.Music.LastSting);
            Assert.IsFalse(boot.Music.Tense, "a fresh tank is not in trouble");
        }

        [UnityTest]
        public IEnumerator Sandbox_StartsAndTicks()
        {
            var boot = Boot();
            Assert.IsNotNull(boot.Runner);
            Assert.AreEqual(50, boot.Runner.Sim.World.Agents.Count);

            float until = Time.realtimeSinceStartup + 1.0f;
            while (Time.realtimeSinceStartup < until) yield return null;

            foreach (var e in boot.Runner.Sim.Systems)
                Assert.Greater(e.TotalTicks, 0, e.System.Name + " never ticked");
            Assert.Greater(boot.Runner.Sim.World.SimTime, 0.5);
        }

        [UnityTest]
        public IEnumerator DebugOverlay_ShowsTickTimeAgentCountAndFrameTime()
        {
            var boot = Boot();
            for (int i = 0; i < 10; i++) yield return null;
            string text = boot.Overlay.BuildText();
            StringAssert.Contains("Frame", text);
            StringAssert.Contains("Agents 50", text);
            StringAssert.Contains("ms/tick", text);
            StringAssert.Contains("Needs", text);
            StringAssert.Contains("Movement", text);
            StringAssert.Contains("Environment", text);
            Assert.Greater(boot.Overlay.SmoothedFrameMs, 0f);
        }

        [UnityTest]
        public IEnumerator QuickSaveAndLoad_RestoresTheTank()
        {
            var boot = Boot();
            for (int i = 0; i < 10; i++) yield return null;
            var runner = boot.Runner;
            string path = runner.QuickSavePath;
            string backup = path + ".testbackup";
            bool hadSave = File.Exists(path);
            if (hadSave) File.Copy(path, backup, true);
            try
            {
                runner.QuickSave();
                int count = runner.Sim.World.Agents.Count;
                float x0 = runner.Sim.World.Agents.PosX[0];
                float sum0 = SumOfX(runner.Sim.World);

                float until = Time.realtimeSinceStartup + 0.5f;
                while (Time.realtimeSinceStartup < until) yield return null;
                Assert.AreNotEqual(sum0, SumOfX(runner.Sim.World), "agents should have moved");

                runner.Sim.TimeScale = 0f;
                runner.QuickLoad();
                Assert.AreEqual(count, runner.Sim.World.Agents.Count);
                Assert.AreEqual(x0, runner.Sim.World.Agents.PosX[0]);
            }
            finally
            {
                if (hadSave) { File.Copy(backup, path, true); File.Delete(backup); }
                else if (File.Exists(path)) File.Delete(path);
            }
        }

        [UnityTest]
        public IEnumerator Autosave_KeepsTheTankBeforeAnotherOneReplacesIt_AndLeavesTheQuickSaveAlone()
        {
            string folder = Path.Combine(Application.temporaryCachePath, "autosave-test");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            int minutes = GameSettings.AutosaveMinutes;
            try
            {
                var boot = Boot();
                var runner = boot.Runner;
                Assert.IsFalse(runner.AutosaveOn, "automated runs never touch the player's autosaves");
                runner.Autosaves = new Autosaves(folder);
                runner.AutosaveOn = true;
                GameSettings.AutosaveMinutes = 5;
                for (int i = 0; i < 5; i++) yield return null;

                // At the title nothing is saved; in play the same tank is written over.
                runner.AtTitle = true;
                Assert.IsFalse(runner.KeepTank());
                runner.AtTitle = false;
                Assert.IsFalse(runner.SavesOnQuit, "a tank only just started isn't kept, and the Quit question says so");
                ulong firstSeed = runner.Sim.World.Seed;
                Assert.IsTrue(runner.KeepTank());
                for (int i = 0; i < 5; i++) yield return null;
                Assert.IsTrue(runner.KeepTank());
                runner.FinishWriting();
                Assert.IsTrue(File.Exists(runner.Autosaves.PathOf(0)));
                Assert.IsTrue(runner.SavesOnQuit, "a tank that has been autosaved is always kept");
                GameSettings.AutosaveMinutes = 0;
                Assert.IsFalse(runner.SavesOnQuit, "autosave is off");
                GameSettings.AutosaveMinutes = 5;
                Assert.IsFalse(File.Exists(runner.Autosaves.PathOf(1)));

                // A new tank: the first one moves down, and can be opened again.
                runner.NewWorld(firstSeed + 1);
                Assert.IsTrue(runner.KeepTank());
                runner.FinishWriting();
                Assert.AreEqual(firstSeed + 1, SaveSystem.ReadFile(runner.Autosaves.PathOf(0)).Seed);
                Assert.AreEqual(firstSeed, SaveSystem.ReadFile(runner.Autosaves.PathOf(1)).Seed);
                boot.Hud.OpenFiles(true);
                for (int i = 0; i < 5; i++) yield return null;
                boot.Hud.ShowFiles = false;
                runner.OpenSave(runner.Autosaves.PathOf(1));
                Assert.AreEqual(firstSeed, runner.Sim.World.Seed);

                // A broken file leaves the tank on screen alone.
                var world = runner.Sim.World;
                string broken = Path.Combine(folder, "broken.ftsv");
                File.WriteAllBytes(broken, new byte[] { 1, 2, 3 });
                runner.OpenSave(broken);
                Assert.AreSame(world, runner.Sim.World);

                GameSettings.AutosaveMinutes = 0;
                Assert.IsFalse(runner.KeepTank(), "off means off");
                runner.AutosaveOn = false;
            }
            finally
            {
                GameSettings.AutosaveMinutes = minutes;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Camera_ZoomsTowardThePointer_AndGlidesBackToTheWholeTank()
        {
            var boot = Boot();
            for (int i = 0; i < 3; i++) yield return null;
            var cam = Camera.main;
            var orbit = cam.GetComponent<OrbitCamera>();
            bool was = GameSettings.ZoomToPointer;
            try
            {
                GameSettings.ZoomToPointer = true;
                var pointer = new Vector3(cam.pixelWidth * 0.6f, cam.pixelHeight * 0.45f, 0f);
                Assert.IsTrue(orbit.PointAlong(cam.ScreenPointToRay(pointer), out var spot));
                float before = orbit.distance;
                for (int k = 0; k < 4; k++) { orbit.Zoom(0.85f, pointer); yield return null; }
                Assert.Less(orbit.distance, before);
                var at = cam.WorldToScreenPoint(spot);
                Assert.AreEqual(pointer.x, at.x, cam.pixelWidth * 0.02f, "the spot stays under the pointer");
                Assert.AreEqual(pointer.y, at.y, cam.pixelHeight * 0.02f);

                GameSettings.ZoomToPointer = false;
                var target = orbit.target;
                orbit.Zoom(0.85f, pointer);
                Assert.AreEqual(target, orbit.target, "with the setting off it zooms on the middle");

                orbit.GlideToWholeTank();
                yield return new WaitForSecondsRealtime(2f);
                Assert.AreEqual(18f, orbit.distance, 0.2f);
                Assert.AreEqual(0f, orbit.target.x, 0.1f);
            }
            finally { GameSettings.ZoomToPointer = was; }
        }

        [UnityTest]
        public IEnumerator NewGame_OnAGeneratedMap_RunsAndDrawsTheNewGround()
        {
            var boot = Boot();
            for (int i = 0; i < 5; i++) yield return null;
            var map = MapSettings.For(Biome.Islands, 4242);
            map.Size = 1;
            boot.Runner.NewWorld(map, false, 6, SandboxRules.NoDirt);
            var world = boot.Runner.Sim.World;
            Assert.AreEqual(Biome.Islands, world.Map.Biome);
            Assert.AreEqual(TankLooks.Sizes[1].HalfX, world.HalfSizeX);
            Assert.IsFalse(world.Economy.Enabled);
            Assert.IsTrue(world.Has(SandboxRules.NoDirt));
            boot.Hud.OpenNewGame(true);
            for (int i = 0; i < 10; i++) yield return null;
            boot.Hud.OpenNewGame(false);
            Assert.AreSame(world, boot.Runner.Sim.World);
            Assert.Greater(world.Agents.Count, 0);
        }

        [UnityTest]
        public IEnumerator Scenario_StartsAndShowsItsGoals()
        {
            var boot = Boot();
            for (int i = 0; i < 5; i++) yield return null;
            boot.Runner.StartScenario(Scenarios.Find(2));
            var world = boot.Runner.Sim.World;
            Assert.IsTrue(world.InScenario);
            Assert.AreEqual(Biome.Desert, world.Map.Biome);
            foreach (var d in world.Devices.All) Assert.IsFalse(d.Enabled, "the desert rescue starts with every device off");
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreSame(world, boot.Runner.Sim.World);
            Assert.IsTrue(world.InScenario);
        }

        [UnityTest]
        public IEnumerator FilesWindow_OpensAndASharedMapStartsAGame()
        {
            var boot = Boot();
            for (int i = 0; i < 5; i++) yield return null;
            var text = MapFile.FromWorld(boot.Runner.Sim.World, "Play mode test").ToText();
            boot.Hud.OpenFiles(true);
            for (int i = 0; i < 5; i++) yield return null;
            boot.Hud.OpenFiles(false);
            boot.Runner.NewWorld(MapFile.FromText(text), false);
            Assert.AreEqual(text, MapFile.FromWorld(boot.Runner.Sim.World, "Play mode test").ToText());
            for (int i = 0; i < 5; i++) yield return null;
            Assert.Greater(boot.Runner.Sim.World.Agents.Count, 0);
        }

        [UnityTest]
        public IEnumerator Frogs_HaveRealShapes_VoicesAndAThroatThatSwells()
        {
            var boot = Boot();
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsTrue(boot.Runner.VisualsReady);
            Assert.IsNotNull(boot.Audio, "the tank has sound");
            foreach (var sp in SpeciesCatalog.Frogs)
            {
                var takes = boot.Audio.CallTakesOf(sp);
                Assert.AreEqual(SoundSynth.CallTakes, takes.Length, sp.Name + " has a few takes of its call");
                foreach (var take in takes) Assert.Greater(take.length, 0.3f, sp.Name + " has a call");
                Assert.AreSame(takes, boot.Audio.CallTakesOf(sp), "made once, then reused");
                CollectionAssert.Contains(takes, boot.Audio.CallOf(sp), "a call is one of the takes");
                foreach (CallKind kind in System.Enum.GetValues(typeof(CallKind)))
                    Assert.Greater(boot.Audio.CallOf(sp, kind).length, 0.1f, sp.Name + " has a " + kind);
            }
            var a = boot.Runner.Sim.World.Agents;
            int male = -1;
            for (int i = 0; i < a.Count && male < 0; i++)
                if (a.IsLandFrog(i) && a.Sex[i] == Sex.Male) male = i;
            Assert.GreaterOrEqual(male, 0, "the starter tank has a male frog");
            int id = a.Id[male];
            boot.Audio.CallNow(male);
            float most = 0f;
            float until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until && most < 0.3f)
            {
                yield return null;
                most = Mathf.Max(most, boot.Audio.ThroatOf(id));
            }
            Assert.Greater(most, 0.3f, "the throat swells while he calls");
            Assert.Greater(boot.Audio.CallsStarted, 0);
        }

        [Test]
        public void SpeedTestBreakdown_LeavesOutOneOffHitches()
        {
            var steady = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 90; i++) steady.Add(i % 2 == 0 ? 30f : 32f);
            Assert.AreEqual(31.0, PerformanceBenchmark.SteadyMs(steady), 1e-6, "an even run is just its average");
            var hitch = new System.Collections.Generic.List<float>(steady) { 300f, 120f };
            Assert.AreEqual(31.0, PerformanceBenchmark.SteadyMs(hitch), 1e-6, "one-off hitches don't change a step's cost");
            var slower = new System.Collections.Generic.List<float>(steady);
            for (int i = 0; i < slower.Count; i++) slower[i] += 10f;
            Assert.AreEqual(41.0, PerformanceBenchmark.SteadyMs(slower), 1e-6, "but a step that is slower all along still shows");
            Assert.AreEqual(0.0, PerformanceBenchmark.SteadyMs(new System.Collections.Generic.List<float>()));
        }

        [UnityTest]
        public IEnumerator FrogCalls_AreWorkedOutInTheBackground_BeforeTheFrogsCall()
        {
            var boot = Boot();
            for (int i = 0; i < 3; i++) yield return null;
            var a = boot.Runner.Sim.World.Agents;
            var kinds = new System.Collections.Generic.HashSet<FrogSpecies>();
            for (int i = 0; i < a.Count; i++)
                if (a.Kind[i] != AgentKind.Insect && a.Stage[i] != LifeStage.Egg && a.Stage[i] != LifeStage.Tadpole) kinds.Add(SpeciesCatalog.FrogOf(a, i));
            Assert.Greater(kinds.Count, 0, "the starter tank has frogs");
            float until = Time.realtimeSinceStartup + 10f;
            bool done = false;
            while (!done && Time.realtimeSinceStartup < until)
            {
                done = true;
                foreach (var sp in kinds) done &= boot.Audio.VoiceWorkedOut(sp);
                if (!done) yield return null;
            }
            foreach (var sp in kinds) Assert.IsTrue(boot.Audio.VoiceStarted(sp), sp.Name + "'s calls are started once he is in the tank, before he calls");
            Assert.IsTrue(done, "the helper thread finishes every kind of call");
            foreach (var sp in kinds)
                foreach (CallKind kind in System.Enum.GetValues(typeof(CallKind)))
                    Assert.Greater(boot.Audio.CallOf(sp, kind).length, 0.1f, sp.Name + " has a " + kind);
        }

        [UnityTest]
        public IEnumerator CrashReports_AndPlaytestStats_AreWrittenOnThisComputer()
        {
            bool before = GameSettings.ShareStats;
            string report = null, stats = null;
            try
            {
                var boot = Boot();
                for (int i = 0; i < 3; i++) yield return null;
                var d = boot.Diagnostics;
                Assert.IsNotNull(d);
                report = d.WriteReport("TestException: only a test", "FrogTerrarium.Tests.Fake () (at Test.cs:1)");
                Assert.IsNotNull(report, "the report was written");
                string text = System.IO.File.ReadAllText(report);
                StringAssert.Contains("only a test", text);
                StringAssert.Contains("Game version", text);
                StringAssert.DoesNotContain(Application.persistentDataPath, text, "no folders (they can hold the player's name)");

                GameSettings.ShareStats = false;
                for (int i = 0; i < 5; i++) yield return null;
                Assert.AreEqual(0, d.PlaytestRows, "nothing is recorded unless the player switches it on");
                GameSettings.ShareStats = true;
                for (int i = 0; i < 5; i++) yield return null;
                Assert.Greater(d.PlaytestRows, 0, "a row straight away once it is on");
                stats = d.PlaytestFile;
                var lines = System.IO.File.ReadAllLines(stats);
                Assert.AreEqual(PlaytestLog.Header, lines[0]);
                Assert.AreEqual(PlaytestLog.Header.Split(',').Length, lines[1].Split(',').Length);
            }
            finally
            {
                GameSettings.ShareStats = before;
                if (report != null && System.IO.File.Exists(report)) System.IO.File.Delete(report);
                if (stats != null && System.IO.File.Exists(stats)) System.IO.File.Delete(stats);
            }
        }

        [UnityTest]
        public IEnumerator Tutorial_StartsByItself_AndMovesOnWhenTheTankIsSaved()
        {
            // Keep the player's own tutorial progress: tests use the same place on this computer.
            string before = PlayerPrefs.HasKey(GameHud.TutorialKey) ? PlayerPrefs.GetString(GameHud.TutorialKey) : null;
            PlayerPrefs.DeleteKey(GameHud.TutorialKey);
            try
            {
                var boot = Boot();
                for (int i = 0; i < 5; i++) yield return null;
                var t = boot.Hud.TutorialState;
                Assert.IsNotNull(t, "the tutorial starts on a first run");
                Assert.AreEqual("look", t.Current.Id);
                Assert.IsFalse(t.Hidden);

                t.Step = Tutorial.IndexOf("save");
                for (int i = 0; i < 3; i++) yield return null;
                boot.Runner.QuickSave();
                yield return new WaitForSecondsRealtime(TutorialProgress.PraiseSeconds + 0.5f);
                yield return null;
                Assert.AreEqual("eggs", t.Current.Id, "saving finished the save step");
                StringAssert.StartsWith("eggs;", PlayerPrefs.GetString(GameHud.TutorialKey), "progress is remembered");

                boot.Hud.RestartTutorial();
                Assert.AreEqual("look", t.Current.Id);
            }
            finally
            {
                if (before == null) PlayerPrefs.DeleteKey(GameHud.TutorialKey);
                else PlayerPrefs.SetString(GameHud.TutorialKey, before);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator SettingsWindow_OpensAndEveryOptionDraws()
        {
            // Keep the player's own settings: these tests use the same place on this computer.
            string[] keys = { "Keys", "UiScale", "OrbitSpeed", "ZoomSpeed", "PanSpeed", "InvertY", "ColourBlind", "HighContrast", "Volume", "Ambience", "ShareStats", "MenuStyle", "MenuSounds", "MenuMotion", "AltReality", "LabMenusWhenAwake" };
            bool IsFloat(int k) => (k >= 1 && k <= 4) || k == 8 || k == 9;
            var before = new string[keys.Length];
            for (int k = 0; k < keys.Length; k++)
            {
                string full = "FrogTerrarium.Settings." + keys[k];
                before[k] = !PlayerPrefs.HasKey(full) ? null
                    : k == 0 ? "s" + PlayerPrefs.GetString(full)
                    : IsFloat(k) ? "f" + PlayerPrefs.GetFloat(full).ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    : "i" + PlayerPrefs.GetInt(full);
            }
            try
            {
                var boot = Boot();
                for (int i = 0; i < 5; i++) yield return null;
                boot.Hud.OpenSettings(true);
                GameSettings.ColourBlind = true;
                GameSettings.HighContrast = true;
                GameSettings.UiScale = 1.5f;
                GameSettings.InvertY = true;
                GameSettings.MenuStyle = UiTheme.LabConsole;
                boot.Hud.terrainView.mode = TerrainViewMode.Temperature;
                for (int i = 0; i < 10; i++) yield return null;
                Assert.IsTrue(boot.Hud.ShowSettings);
                // Every page of Settings draws.
                for (int tab = 0; tab < 5; tab++)
                {
                    boot.Hud.SettingsTab = tab;
                    for (int i = 0; i < 3; i++) yield return null;
                }
                boot.Hud.OpenSettings(false);
                GameSettings.Reload();
                Assert.IsTrue(GameSettings.ColourBlind, "settings are remembered");
                Assert.AreEqual(1.5f, GameSettings.UiScale, 0.001f);
                Assert.AreEqual(UiTheme.LabConsole, GameSettings.MenuStyle, "the menu style is remembered");
                Assert.AreNotEqual(GameSettings.Good, GameSettings.Bad);
                for (int i = 0; i < 5; i++) yield return null;
                Assert.Greater(boot.Runner.Sim.World.Agents.Count, 0);
            }
            finally
            {
                for (int k = 0; k < keys.Length; k++)
                {
                    string full = "FrogTerrarium.Settings." + keys[k];
                    if (before[k] == null) PlayerPrefs.DeleteKey(full);
                    else if (before[k][0] == 's') PlayerPrefs.SetString(full, before[k].Substring(1));
                    else if (before[k][0] == 'f') PlayerPrefs.SetFloat(full, float.Parse(before[k].Substring(1), System.Globalization.CultureInfo.InvariantCulture));
                    else PlayerPrefs.SetInt(full, int.Parse(before[k].Substring(1)));
                }
                PlayerPrefs.Save();
                GameSettings.Reload();
            }
        }
    }
}
