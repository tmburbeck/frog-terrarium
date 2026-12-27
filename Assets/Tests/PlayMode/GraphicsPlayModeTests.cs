using System.Linq;
using System.Collections;
using FrogTerrarium.Game;
using FrogTerrarium.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace FrogTerrarium.Tests
{
    /// <summary>The modern rendering set-up: URP, the camera effects, the room and the glass tank.</summary>
    public class GraphicsPlayModeTests
    {
        [TearDown]
        public void TearDown()
        {
            foreach (var name in new[] { "Test Bootstrap", "Simulation", "Tank Terrain", "Tank Visuals", "Main Camera" })
            {
                GameObject go;
                while ((go = GameObject.Find(name)) != null) Object.DestroyImmediate(go);
            }
            GameSettings.DepthOfField = true;
            GameSettings.Decorations = true;
            GameSettings.Lens = LensMode.Normal;
            GameSettings.HighDetail = true;
            GraphicsSafety.Level = GraphicsSafety.Full;
        }

        private static SandboxBootstrap Boot()
        {
            var root = new GameObject("Test Bootstrap");
            root.SetActive(false);
            var boot = root.AddComponent<SandboxBootstrap>();
            boot.startingFrogs = 4;
            boot.startingInsects = 10;
            root.SetActive(true);
            return boot;
        }

        [Test]
        public void EveryPartKind_IsBelowTheMovingBitIds()
        {
            // Part bodies are looked up by kind and moving bits by id from FirstBitId up, in one table.
            // A kind at or above it would be drawn as a fan blade or a ball instead of its own shape.
            int highest = Parts.All.Max(i => (int)i.Kind);
            Assert.Less(highest, PartView.FirstBitId, "part kinds must stay below the moving bits' ids");
        }

        [Test]
        public void Project_UsesTheUniversalRenderPipeline()
        {
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.defaultRenderPipeline,
                "the project should draw with URP (see Editor/RenderPipelineSetup)");
            Assert.AreEqual(ColorSpace.Linear, QualitySettings.activeColorSpace, "modern lighting needs linear colour");
        }

        [UnityTest]
        public IEnumerator Tank_HasGlassFrameAndStand()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            // 4 glass walls, 4 bottom rails, 4 top rails and 4 corner posts (the table is drawn on its own).
            Assert.AreEqual(16, boot.Visuals.TankPieces);
            Assert.AreEqual(0, boot.Visuals.BuiltTable, "a new tank stands on the basic table");
            Assert.IsNotNull(GameObject.Find("Table"), "the table is drawn");
            var front = GameObject.Find("Glass front");
            Assert.IsNotNull(front);
            Assert.AreEqual("Glass", front.GetComponent<Renderer>().sharedMaterial.name);
            Assert.AreEqual(ShadowCastingMode.Off, front.GetComponent<Renderer>().shadowCastingMode, "glass should not cast shadows");
            float halfX = boot.Runner.Sim.World.HalfSizeX;
            Assert.AreEqual(halfX + TankVisuals.GlassGap, front.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x, 1e-3f);
        }

        [UnityTest]
        public IEnumerator Tank_GlassGrowsWithABiggerTank()
        {
            var boot = Boot();
            yield return null;
            Assert.IsTrue(boot.Runner.Sim.World.ResizeTank(13f, 8f));
            yield return null;
            yield return null;
            var right = GameObject.Find("Glass right");
            Assert.IsNotNull(right);
            Assert.AreEqual(8f + TankVisuals.GlassGap, right.GetComponent<MeshFilter>().sharedMesh.bounds.extents.z, 1e-3f);
            Assert.AreEqual(16, boot.Visuals.TankPieces, "the old glass should be gone");
        }

        [UnityTest]
        public IEnumerator Table_ChangesWhenAnotherIsChosen_AndGrowsWithTheTank()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            var first = boot.Visuals.TableMesh;
            Assert.IsNotNull(first, "the nature shader draws the table");
            float width = first.bounds.size.x;

            Assert.IsTrue(TankLooks.UseTable(world, 1, out string why), why);
            yield return null;
            Assert.AreEqual(1, boot.Visuals.BuiltTable);
            Assert.AreEqual(1, GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Count(r => r.gameObject.name == "Table"), "the old table is gone");

            Assert.IsTrue(world.ResizeTank(16f, 10f));
            yield return null;
            Assert.Greater(boot.Visuals.TableMesh.bounds.size.x, width, "a bigger tank gets a longer table");

            // Tables 2: the stack of books, a finish, and a desk lamp standing up beside the tank.
            world.Economy.Money += 1000; // a new game here may be in money mode
            Assert.IsTrue(TankLooks.UseTable(world, 4, out why), why);
            yield return null;
            Assert.AreEqual(4, boot.Visuals.BuiltTable);
            int plainCorners = boot.Visuals.TableMesh.vertexCount;
            TankLooks.SetTableFinish(world, 4);
            TankLooks.SetTableAddOn(world, 0, true);
            yield return null;
            Assert.Greater(boot.Visuals.TableMesh.vertexCount, plainCorners, "the lamp was added");
            Assert.Greater(boot.Visuals.TableMesh.bounds.max.y, 0.1f, "and stands up above the table top");

            // A Mastery reward table: the frog statue, once the Chaos keystone is taken.
            world.Build.Nodes |= 1UL << TankBuild.OpenLid;
            Assert.IsTrue(TankLooks.UseTable(world, 10, out why), why);
            yield return null;
            Assert.AreEqual(10, boot.Visuals.BuiltTable, "the frog statue is drawn");
        }

        [UnityTest]
        public IEnumerator Camera_HasEffects_AndTheNormalLensNeverBlurs()
        {
            var boot = Boot();
            yield return null;
            var cam = Camera.main;
            Assert.IsTrue(cam.GetUniversalAdditionalCameraData().renderPostProcessing);
            Assert.AreEqual(CameraClearFlags.Skybox, cam.clearFlags);
            Assert.AreEqual("Backdrop", RenderSettings.skybox.name);
            var profile = boot.Visuals.Effects.sharedProfile;
            Assert.IsTrue(profile.TryGet<Tonemapping>(out _));
            Assert.IsTrue(profile.TryGet<Bloom>(out _));
            Assert.IsTrue(profile.TryGet<DepthOfField>(out var focus));

            var orbit = cam.GetComponent<OrbitCamera>();
            foreach (float distance in new[] { 1f, 3f, 18f, 40f })
            {
                orbit.distance = distance;
                yield return null;
                Assert.IsFalse(focus.active, "the whole tank is sharp from " + distance);
            }

            GameSettings.Lens = LensMode.Macro;
            orbit.distance = 3f;
            yield return null;
            Assert.IsTrue(focus.active, "the macro lens blurs");
            Assert.AreEqual(3f, focus.focusDistance.value, 1e-3f, "and focuses on what the camera looks at");

            GameSettings.DepthOfField = false;
            yield return null;
            Assert.IsFalse(focus.active, "the Settings switch turns the focus blur off");
        }

        [UnityTest]
        public IEnumerator MacroLens_Blurs_AndHighDetailOffUsesTheCheapBlur()
        {
            var boot = Boot();
            GameSettings.HighDetail = true;
            yield return null;
            var cam = Camera.main;
            Assert.IsTrue(boot.Visuals.Effects.sharedProfile.TryGet<DepthOfField>(out var focus));
            cam.GetComponent<OrbitCamera>().distance = 2f;
            GameSettings.Lens = LensMode.Macro;
            yield return null;
            Assert.AreEqual(DepthOfFieldMode.Bokeh, focus.mode.value);
            Assert.AreEqual(MacroLens.FocalLength(LensMode.Macro), focus.focalLength.value, 1e-4f);
            Assert.AreEqual(MacroLens.Aperture(LensMode.Macro, 2f), focus.aperture.value, 1e-4f);
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_FrogGlassBend"), "High detail glass");
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_FrogCheapPieces"), "full piece detail");

            GameSettings.HighDetail = false;
            yield return null;
            Assert.AreEqual(DepthOfFieldMode.Gaussian, focus.mode.value, "cheap blur without High detail");
            Assert.Greater(focus.gaussianStart.value, 2f, "what you look at stays sharp");
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_FrogGlassBend"), "no glass bending without High detail");
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_FrogCheapPieces"), "cheaper piece shading without High detail");
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_FrogCaustics"), "no light patterns under water without High detail");
        }

        [UnityTest]
        public IEnumerator Room_IsAHomeInSandboxAndAShopInMoneyMode()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var room = boot.Visuals.Room;
            var sky = RenderSettings.skybox;
            // A new game starts in money mode; switch it off to see the sandbox room.
            boot.Runner.Sim.World.Economy.Enabled = false;
            yield return null;
            Assert.AreEqual(RoomKind.Home, room.Kind);
            Assert.AreEqual(1f, sky.GetFloat("_RoomOn"));
            Assert.AreEqual(0f, sky.GetFloat("_Kind"));

            boot.Runner.Sim.World.Economy.Enabled = true;
            yield return null;
            Assert.AreEqual(RoomKind.Shop, room.Kind, "money mode moves the tank into the frog shop");
            Assert.AreEqual(1f, sky.GetFloat("_Kind"));

            boot.Runner.Sim.World.Room = 6;
            yield return null;
            Assert.AreEqual(RoomKind.Museum, room.Kind, "the museum is one of the new rooms");
            Assert.AreEqual(4f, sky.GetFloat("_Kind"));

            boot.Runner.Sim.World.Room = 15;
            yield return null;
            Assert.AreEqual(RoomKind.SpaceStation, room.Kind);
            Assert.AreEqual(13f, sky.GetFloat("_Kind"));

            boot.Runner.Sim.World.Room = 3;
            yield return null;
            Assert.IsNull(room.Kind);
            Assert.AreEqual(0f, sky.GetFloat("_RoomOn"), "Plain goes back to the soft gradient");
        }

        [UnityTest]
        public IEnumerator BackWall_StandsBehindTheGlassAndFadesFromBehind()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var wall = boot.Visuals.Room.BackWall;
            Assert.IsNotNull(wall, "the back wall panel is on by default");
            Assert.AreEqual("FrogTerrarium/Nature", wall.sharedMaterial.shader.name);
            Assert.IsTrue(wall.sharedMaterial.IsKeywordEnabled(RoomView.FadesKeyword), "the wall can fade");
            Assert.IsFalse(GameMaterials.Load("Nature").IsKeywordEnabled(RoomView.FadesKeyword), "the pieces can't, which keeps them quick to draw");
            Assert.IsFalse(GameMaterials.Load("Leaves").IsKeywordEnabled(RoomView.FadesKeyword));
            var bounds = wall.bounds;
            float glass = boot.Runner.Sim.World.HalfSizeZ + TankVisuals.GlassGap;
            Assert.GreaterOrEqual(bounds.min.z, glass, "the panel stays outside the tank");
            Assert.Less(bounds.max.y, TankLooks.GlassHeights[0]);

            var orbit = Camera.main.GetComponent<OrbitCamera>();
            orbit.yaw = 0f;
            yield return null;
            yield return null;
            Assert.AreEqual(1f, boot.Visuals.Room.BackWallFade, 1e-3f, "seen from the front");
            Assert.IsTrue(wall.enabled);
            orbit.yaw = 180f;
            yield return null;
            yield return null;
            Assert.AreEqual(0f, boot.Visuals.Room.BackWallFade, 1e-3f, "seen from behind");
            Assert.IsFalse(wall.enabled, "you can look in through the back glass");

            boot.Runner.Sim.World.BackWallHidden = true;
            yield return null;
            Assert.IsNull(boot.Visuals.Room.BackWall, "the tank's No back wall choice takes the panel away");
        }

        [UnityTest]
        public IEnumerator BackWall_ChangesKindAndHeight()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            var wall = boot.Visuals.Room.BackWall;
            float fullHeight = wall.bounds.size.y;
            Assert.IsTrue(TankLooks.UseBackWall(world, 9, out string why), why); // waterfall rock
            TankLooks.SetBackWallHeight(world, 50);
            yield return null;
            var mesh = wall.GetComponent<MeshFilter>().sharedMesh;
            StringAssert.Contains("Waterfall rock", mesh.name);
            Assert.Less(wall.bounds.size.y, fullHeight * 0.6f, "half height");

            float flatDepth = wall.bounds.size.z;
            world.Economy.Money += 1000; // a new game here may be in money mode
            Assert.IsTrue(TankLooks.UseDeepRelief(world, true, out why), why);
            yield return null;
            Assert.Greater(wall.bounds.size.z, flatDepth + 0.4f, "deep relief reaches further back");

            int bareCorners = wall.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            Assert.IsTrue(TankLooks.UseLivingWall(world, true, out why), why);
            yield return null;
            Assert.Greater(wall.GetComponent<MeshFilter>().sharedMesh.vertexCount, bareCorners + 1000, "the living wall grows plants");
        }

        [UnityTest]
        public IEnumerator BackWall_SplitsIntoSections_EachWithItsOwnThemeAndHeight()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            var room = boot.Visuals.Room;
            Assert.AreEqual(1, room.SectionCount);
            float fullHeight = room.BackWall.bounds.size.y;
            world.Economy.Money += 2000; // a new game here may be in money mode
            Assert.IsTrue(TankLooks.SetWallSections(world, 3, out string why), why);
            Assert.IsTrue(TankLooks.UseBackWall(world, 1, 7, out why), why); // temple ruins in the middle
            Assert.IsTrue(TankLooks.UseBackWall(world, 2, 6, out why), why); // jungle roots on the right
            TankLooks.SetBackWallHeight(world, 2, 50);
            yield return null;
            Assert.AreEqual(3, room.SectionCount);
            StringAssert.Contains("Temple ruins", room.Section(1).GetComponent<MeshFilter>().sharedMesh.name);
            StringAssert.Contains("Jungle roots", room.Section(2).GetComponent<MeshFilter>().sharedMesh.name);
            Assert.Less(room.Section(2).bounds.size.y, fullHeight * 0.6f, "the right section is half height");
            Assert.Greater(room.Section(0).bounds.size.y, fullHeight * 0.9f, "the left one is still full height");
            Assert.Less(room.Section(0).bounds.center.x, room.Section(1).bounds.center.x, "left to right");
            Assert.Less(room.Section(1).bounds.center.x, room.Section(2).bounds.center.x, "left to right");
            float glass = world.HalfSizeX + TankVisuals.GlassGap;
            Assert.AreEqual(-glass, room.Section(0).bounds.min.x, 0.05f, "the sections fill the whole back glass");
            Assert.AreEqual(glass, room.Section(2).bounds.max.x, 0.05f);

            Assert.IsTrue(TankLooks.SetWallSections(world, 1, out why), why);
            yield return null;
            Assert.AreEqual(1, room.SectionCount);
            Assert.IsNull(room.Section(1), "joined back into one panel");
        }

        [UnityTest]
        public IEnumerator TheWallBrush_ReshapesTheBackWall()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            var room = boot.Visuals.Room;
            float flatDepth = room.BackWall.bounds.size.z;
            int builds = room.WallBuilds;

            // A ray from in front of the tank hits the back wall's plane.
            Assert.IsTrue(ToolController.WallPoint(world, new Vector3(1f, 2f, -30f), Vector3.forward, out var spot));
            Assert.AreEqual(1f, spot.x, 1e-4f);
            Assert.AreEqual(2f, spot.y, 1e-4f);
            Assert.IsFalse(ToolController.WallPoint(world, new Vector3(1f, 2f, -30f), Vector3.back, out _), "looking away");

            for (int k = 0; k < 10; k++) world.WallSculpt.Apply(WallBrush.Carve, spot.x, spot.y, 1.5f, 1f, 0.5f);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return null;
            Assert.Greater(room.WallBuilds, builds, "the wall is rebuilt after shaping");
            Assert.Greater(room.BackWall.bounds.size.z, flatDepth + 0.3f, "the carving reaches further back");
            Assert.GreaterOrEqual(room.BackWall.bounds.min.z, world.HalfSizeZ + TankVisuals.GlassGap, "still outside the tank");

            world.WallSculpt.Clear();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return null;
            Assert.AreEqual(flatDepth, room.BackWall.bounds.size.z, 0.02f, "cleared back to the theme's shape");
        }

        [UnityTest]
        public IEnumerator SideWalls_StandOutsideTheSideGlass_AndFadeFromThatSide()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            var room = boot.Visuals.Room;
            Assert.IsNull(room.SideWall(false));
            Assert.IsNull(room.SideWall(true));
            world.Economy.Money += 1000; // a new game here may be in money mode
            Assert.IsTrue(TankLooks.SetSideWalls(world, TankLooks.SideWallBoth, out string why), why);
            yield return null;
            var left = room.SideWall(false);
            var right = room.SideWall(true);
            Assert.IsNotNull(left);
            Assert.IsNotNull(right);
            float glass = world.HalfSizeX + TankVisuals.GlassGap;
            Assert.LessOrEqual(left.bounds.max.x, -glass, "the left panel stays outside the tank");
            Assert.GreaterOrEqual(right.bounds.min.x, glass, "the right panel stays outside the tank");
            Assert.AreEqual((world.HalfSizeZ + TankVisuals.GlassGap) * 2f, right.bounds.size.z, 0.1f, "as deep as the tank");

            var orbit = Camera.main.GetComponent<OrbitCamera>();
            orbit.yaw = 0f;
            yield return null;
            yield return null;
            Assert.AreEqual(1f, room.SideWallFade(true), 1e-3f, "seen from the front");
            orbit.yaw = -90f;
            yield return null;
            yield return null;
            float fromOneSide = room.SideWallFade(true), fromOtherSide = room.SideWallFade(false);
            Assert.IsTrue(fromOneSide < 0.01f || fromOtherSide < 0.01f, "looking in through a side glass, that side's panel is gone");
            Assert.IsTrue(fromOneSide > 0.99f || fromOtherSide > 0.99f, "and the far one stays");

            world.BackWallHidden = true;
            yield return null;
            Assert.IsNull(room.SideWall(true), "No back wall takes the side walls away too");
        }

        [UnityTest]
        public IEnumerator Bowfront_CurvesTheFrontGlassOut_WithASandBankBehindIt()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            float gz = world.HalfSizeZ + TankVisuals.GlassGap;
            Assert.AreEqual(0f, boot.Visuals.BowDepth);
            Assert.AreEqual(0f, boot.Terrain.BowSandDepth);
            world.Economy.Money += 1000; // a new game here may be in money mode
            Assert.IsTrue(TankLooks.SetBowfront(world, 2, out string why), why);
            yield return null;
            yield return null;
            float depth = BowShapes.Depth(world.HalfSizeX + TankVisuals.GlassGap, 2);
            Assert.AreEqual(depth, boot.Visuals.BowDepth, 1e-4f);
            Assert.AreEqual(16, boot.Visuals.TankPieces, "the curved glass and rails replace the straight ones");
            var front = GameObject.Find("Glass front").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(-gz - depth, front.bounds.min.z, 1e-3f, "the middle bows out");
            Assert.AreEqual(-gz, front.bounds.max.z, 1e-3f, "and the ends meet the corner posts");
            Assert.AreEqual(world.HalfSizeX + TankVisuals.GlassGap, front.bounds.extents.x, 1e-3f);
            Assert.AreEqual(depth, boot.Terrain.BowSandDepth, 1e-4f, "a sand bank fills the curve");
            var sand = GameObject.Find("Bowfront Sand").GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(sand.vertexCount, 0);
            Assert.GreaterOrEqual(sand.bounds.min.z, -gz - depth - 1e-3f, "the bank stays inside the glass");

            Assert.IsTrue(TankLooks.SetBowfront(world, 0, out why), why);
            yield return null;
            yield return null;
            front = GameObject.Find("Glass front").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(-gz, front.bounds.center.z, 1e-3f, "flat again");
            Assert.AreEqual(0, GameObject.Find("Bowfront Sand").GetComponent<MeshFilter>().sharedMesh.vertexCount);
        }

        [UnityTest]
        public IEnumerator RoundTallTank_HasRoundGlassAndGround_AndCanGoBack()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var world = boot.Runner.Sim.World;
            world.Economy.Money += 5000; // a new game here may be in money mode
            foreach (var p in world.Parts.All.ToArray()) world.Parts.Remove(p.Id); // (pieces in the corners would be in the way)
            Assert.IsTrue(TankLooks.SetRound(world, true, out string why), why);
            Assert.IsTrue(TankLooks.SetGlass(world, 2, out why), why);
            yield return null;
            yield return null;
            Assert.AreEqual(6, boot.Visuals.TankPieces, "four quarters of glass and two rings");
            float radius = world.HalfSizeX + TankVisuals.GlassGap;
            var front = GameObject.Find("Glass front").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(-radius, front.bounds.min.z, 1e-3f);
            Assert.AreEqual(TankLooks.GlassHeights[2], front.bounds.max.y, 1e-3f);

            float furthest = 0f;
            foreach (var filter in boot.Terrain.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                var at = filter.transform.position;
                var verts = filter.sharedMesh.vertices;
                foreach (int k in filter.sharedMesh.triangles)
                    furthest = Mathf.Max(furthest, new Vector2(verts[k].x + at.x, verts[k].z + at.z).magnitude);
            }
            Assert.LessOrEqual(furthest, radius, "the ground and water stay inside the glass");
            Assert.Greater(furthest, world.HalfSizeX - 0.01f, "and reach it");

            Assert.IsTrue(TankLooks.SetRound(world, false, out why), why);
            yield return null;
            yield return null;
            Assert.AreEqual(16, boot.Visuals.TankPieces, "a rectangle again");
        }

        [UnityTest]
        public IEnumerator ClimbingWallPieces_HangOnTheBackWall_WithTheirMadeShapes()
        {
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            int placed = 0;
            float x = -world.HalfSizeX + 1.5f;
            foreach (var kind in new[] { PartKind.WallLedge, PartKind.VineNet, PartKind.WallPlanter })
            {
                for (; x < world.HalfSizeX - 1.5f; x += 0.5f)
                {
                    var ghost = new PlacedPart { Kind = kind, X = x, Z = 0f, Scale = 1f, R = 120, G = 100, B = 80 };
                    world.Parts.Snap(ghost, world.Terrain, true);
                    if (world.Parts.Place(ghost, world.Terrain, out _) == null) continue;
                    placed++;
                    x += 2.5f;
                    break;
                }
            }
            Assert.AreEqual(3, placed, "room along the back wall for all three");
            yield return null;
            yield return null;
            Assert.GreaterOrEqual(boot.PartView.MadeDrawn, 3, "the climbing wall pieces get their made shapes");
        }

        [UnityTest]
        public IEnumerator Frogs_ArePaintedWithTheSkinAndEyeShaders()
        {
            var skin = GameMaterials.Load("FrogSkin");
            var eye = GameMaterials.Load("FrogEye");
            Assert.AreEqual("FrogTerrarium/FrogSkin", skin.shader.name);
            Assert.AreEqual("FrogTerrarium/FrogEye", eye.shader.name);
            Assert.IsTrue(skin.enableInstancing && eye.enableInstancing, "one draw call for many frogs needs instancing");
            Assert.IsTrue(skin.shader.isSupported && eye.shader.isSupported);

            // Full detail wherever the camera happens to be (far frogs are drawn simpler, tested below).
            ViewCulling.SimplerFarAway = false;
            try
            {
                var boot = Boot();
                yield return null;
                yield return null;
                yield return null;
                var frogs = boot.Runner.Frogs;
                Assert.IsTrue(frogs.Detailed, "frogs should use the skin and eye shaders, not plain colours");
                // 4 frogs: a body, 4 legs and 2 eyes each at the very least.
                Assert.GreaterOrEqual(frogs.LastInstanceCount, 4 * 7);
                Assert.AreEqual(0, frogs.Simpler);
            }
            finally { ViewCulling.SimplerFarAway = true; }
        }

        [UnityTest]
        public IEnumerator NaturalParts_UseRealShapesAndTheNatureShader()
        {
            foreach (var name in new[] { "Nature", "Leaves" })
            {
                var mat = GameMaterials.Load(name);
                Assert.AreEqual("FrogTerrarium/Nature", mat.shader.name, name);
                Assert.IsTrue(mat.enableInstancing, name + " needs instancing");
                Assert.IsTrue(mat.shader.isSupported, name);
            }
            Assert.AreEqual(0f, GameMaterials.Load("Leaves").GetFloat("_Cull"), "leaves are drawn from both sides");

            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            var kinds = new[] { PartKind.Rock, PartKind.Slab, PartKind.Log, PartKind.Branch, PartKind.Hide, PartKind.Plant, PartKind.Fern, PartKind.MossPad, PartKind.Wall };
            foreach (var kind in kinds)
            {
                // The same spots the building test uses for each kind, known to be free.
                int k = (int)kind;
                var info = Parts.Info(kind);
                var p = new PlacedPart { Kind = info.Kind, X = -5f + 1.6f * (k % 6), Z = -3f + 2.5f * (k / 6), Scale = 1f, R = info.R, G = info.G, B = info.B };
                Assert.IsNotNull(world.Parts.Place(p, world.Terrain, out string why), info.Name + ": " + why);
            }
            yield return null;
            yield return null;
            Assert.IsTrue(boot.PartView.NatureReady);
            Assert.AreEqual(8, boot.PartView.NaturalDrawn, "the 8 natural parts get real shapes; the wall stays a built piece");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PiecesInOtherMaterials_UseTheirOwnShapes()
        {
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            var looks = new[]
            {
                (PartKind.Wall, PartMaterial.Brick, PartPattern.Herringbone),
                (PartKind.Pillar, PartMaterial.Slate, PartPattern.Stacked),
                (PartKind.Slab, PartMaterial.Cobble, PartPattern.Basket),
                (PartKind.Ramp, PartMaterial.Brick, PartPattern.Running),
                (PartKind.SteppingStones, PartMaterial.Classic, PartPattern.Running),
                (PartKind.GravelPath, PartMaterial.Classic, PartPattern.Running),
                (PartKind.PavedPath, PartMaterial.Slate, PartPattern.Basket),
                (PartKind.Boardwalk, PartMaterial.Classic, PartPattern.Running),
            };
            for (int k = 0; k < looks.Length; k++)
            {
                var (kind, material, pattern) = looks[k];
                var info = Parts.Info(kind);
                // Find a free spot (the starting tank has plants and rocks of its own).
                PlacedPart placed = null;
                for (float z = -4f; z <= 4f && placed == null; z += 0.5f)
                    for (float x = -8f; x <= 8f && placed == null; x += 0.5f)
                        placed = world.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = info.R, G = info.G, B = info.B, Material = material, Pattern = pattern },
                            world.Terrain, out _);
                Assert.IsNotNull(placed, info.Name + " found no free spot");
            }
            yield return null;
            yield return null;
            Assert.GreaterOrEqual(boot.PartView.MadeDrawn, looks.Length, "walls, posts, slabs and ramps in other materials, and the path pieces, get their own shapes");
        }

        [UnityTest]
        public IEnumerator PlaygroundPiecesDevicesAndCrickets_UseMadeShapes()
        {
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            var kinds = new[] { PartKind.Wall, PartKind.Platform, PartKind.Slide, PartKind.AirTunnel, PartKind.Elevator, PartKind.Teleporter };
            foreach (var kind in kinds)
            {
                // The same spots the building test uses for each kind, known to be free.
                int k = (int)kind;
                var info = Parts.Info(kind);
                var p = new PlacedPart { Kind = info.Kind, X = -5f + 1.6f * (k % 6), Z = -3f + 2.5f * (k / 6), Scale = 1f, R = info.R, G = info.G, B = info.B };
                Assert.IsNotNull(world.Parts.Place(p, world.Terrain, out string why), info.Name + ": " + why);
            }
            world.Devices.Add(DeviceKind.Heater, 2f, 1f);
            world.Devices.Add(DeviceKind.Mister, -2f, 1f);
            world.Devices.Add(DeviceKind.Feeder, 0f, -2f);
            world.Devices.Add(DeviceKind.Controller, 1f, -2f);
            yield return null;
            yield return null;

            Assert.AreEqual(kinds.Length, boot.PartView.MadeDrawn, "build and playground pieces get their made shapes");
            // The fan, the elevator car and its pulley, and the teleporter's light (the cable only shows when the car is low).
            Assert.GreaterOrEqual(boot.PartView.MovingBitsDrawn, 4);

            var devices = boot.GetComponent<DeviceView>();
            Assert.IsTrue(devices.ShapesReady);
            // Heater + element, mister, feeder + lid, controller + lights.
            Assert.GreaterOrEqual(devices.ShapesDrawn, 7);

            var insects = boot.Runner.Insects;
            Assert.IsNotNull(insects);
            Assert.IsTrue(insects.Ready, "crickets are painted by the nature shader");
            insects.Draw(world.Agents, 1f, false);
            Assert.AreEqual(world.Agents.CountOf(AgentKind.Insect), insects.Drawn, "every cricket gets a body and legs");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BandAndRecRoom_DrawTheirMovingBits_AndTheBandPlaysMusic()
        {
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            world.Parts.Clear();
            PlacedPart Put(PartKind kind, float x, float z, int on = 0)
            {
                var info = Parts.Info(kind);
                var placed = world.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, Scale = 1f, R = info.R, G = info.G, B = info.B, OnPartId = on }, world.Terrain, out string why);
                Assert.IsNotNull(placed, info.Name + ": " + why);
                return placed;
            }
            var stage = Put(PartKind.Stage, -3f, 2f);
            var band = new[]
            {
                Put(PartKind.Microphone, -3f, 2.4f, stage.Id), Put(PartKind.Guitar, -3.7f, 2.2f, stage.Id),
                Put(PartKind.BassGuitar, -2.3f, 2.2f, stage.Id), Put(PartKind.DrumKit, -3f, 1.65f, stage.Id),
            };
            Put(PartKind.PingPong, 3f, 2f);
            Put(PartKind.SkeeBall, 5f, 2f);
            var a = world.Agents;
            int k = 0;
            for (int i = 0; i < a.Count && k < band.Length; i++)
                if (a.IsLandFrog(i)) Playground.StartRide(world, i, band[k++]);
            Assert.AreEqual(4, k, "four frogs for the four instruments");
            Assert.IsTrue(Playground.SessionOf(world, band[0]).Playing, "the band is complete");
            yield return null;
            yield return null;
            yield return null;

            Assert.AreEqual(7, boot.PartView.MadeDrawn, "the stage, four instruments and two games get made shapes");
            // 4 speaker cones, 5 lamps, 2 guitars, 3 cymbals, 2 paddles, a ball, the skee-ball's ball, button and light.
            Assert.GreaterOrEqual(boot.PartView.MovingBitsDrawn, 20);
            Assert.AreEqual(1, boot.Audio.GigsPlaying, "the band is heard");
            // Guitar, bass and drums are played on recorded instruments, made on another thread (music plan part 5).
            float waited = 0f;
            while (boot.Audio.StemsMade < 4 && waited < 15f) { yield return null; waited += Time.unscaledDeltaTime; }
            Assert.AreEqual(4, boot.Audio.StemsMade, "drums, bass, guitar and vocals");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Agents_AreDrawnBetweenMovementSteps()
        {
            var boot = Boot();
            for (int k = 0; k < 20; k++) yield return null;
            float alpha = RenderClock.Alpha;
            Assert.That(alpha, Is.InRange(0f, 1f));
            var a = boot.Runner.Sim.World.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                var drawn = RenderClock.PositionOf(a, i);
                var from = new Vector3(a.PrevX[i], a.PrevY[i], a.PrevZ[i]);
                var to = new Vector3(a.PosX[i], a.PosY[i], a.PosZ[i]);
                if ((to - from).magnitude > SmoothMotion.SnapDistance) continue;
                Assert.Less((drawn - Vector3.Lerp(from, to, alpha)).magnitude, 1e-4f, "agent " + i + " should be drawn between its last two steps");
            }
        }

        [UnityTest]
        public IEnumerator Ground_TellsTheShaderWhichLayerEachCornerIs()
        {
            var boot = Boot();
            yield return null;
            yield return null;
            var chunk = boot.Terrain.transform.Find("Chunk 0").GetComponent<MeshFilter>().sharedMesh;
            var layers = new System.Collections.Generic.List<Vector4>();
            chunk.GetUVs(0, layers);
            Assert.AreEqual(chunk.vertexCount, layers.Count, "every ground corner has its layer");
            foreach (var l in layers) Assert.AreEqual(0f, l.w, "w = 0 means ground (not a map or the tank side)");

            boot.Terrain.mode = TerrainViewMode.Temperature;
            yield return null;
            chunk.GetUVs(0, layers);
            Assert.AreEqual(1f, layers[0].w, "maps keep their colours readable");
            boot.Terrain.mode = TerrainViewMode.Normal;

            var sides = boot.Terrain.transform.Find("Tank Sides").GetComponent<MeshFilter>().sharedMesh;
            sides.GetUVs(0, layers);
            Assert.AreEqual(2f, layers[0].w, "the tank's sides show the soil layers");
        }

        [UnityTest]
        public IEnumerator SimpleGraphics_TurnsTheHeavyEffectsOff_AndFullTurnsThemBack()
        {
            Boot();
            yield return null;
            var cam = Camera.main;
            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            GraphicsSafety.Level = GraphicsSafety.NoMsaa;
            Assert.AreEqual(1, urp.msaaSampleCount, "level 1 turns off edge smoothing");
            Assert.IsTrue(urp.supportsHDR);
            GraphicsSafety.Level = GraphicsSafety.Simple;
            Assert.IsFalse(cam.GetUniversalAdditionalCameraData().renderPostProcessing);
            Assert.IsFalse(urp.supportsHDR);
            Assert.IsFalse(cam.allowMSAA);
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_FrogSimple"), "the ground and plants leave out their finest detail");
            GraphicsSafety.Level = GraphicsSafety.Full;
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_FrogSimple"));
            Assert.IsTrue(cam.GetUniversalAdditionalCameraData().renderPostProcessing);
            Assert.AreEqual(4, urp.msaaSampleCount);
            Assert.IsTrue(urp.supportsHDR && cam.allowHDR && cam.allowMSAA);
        }

        [UnityTest]
        public IEnumerator WithoutHighDetail_EdgesAndShadowsAreLighter()
        {
            Boot();
            yield return null;
            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            GameSettings.HighDetail = false;
            GraphicsSafety.Apply(Camera.main);
            Assert.AreEqual(2, urp.msaaSampleCount, "2x edge smoothing on slower chips");
            Assert.AreEqual(2, urp.shadowCascadeCount, "pieces drawn into the shadow map twice, not four times");
            GameSettings.HighDetail = true;
            GraphicsSafety.Apply(Camera.main);
            Assert.AreEqual(4, urp.msaaSampleCount);
            Assert.AreEqual(4, urp.shadowCascadeCount);
        }

        [Test]
        public void AmbientOcclusion_CanBeWorkedOutAtHalfSize()
        {
            // The game's renderer only gets this feature when the game is built (RenderPipelineSetup), so make
            // one here. Its class and settings are private to URP: this fails if a Unity update moves them.
            var type = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            Assert.IsNotNull(type, "URP still has its ambient occlusion feature");
            var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
            try
            {
                Assert.IsTrue(GraphicsSafety.SetHalfSize(feature, true), "the half-size switch was found");
                StringAssert.Contains("\"Downsample\":true", JsonUtility.ToJson(feature));
                Assert.IsTrue(GraphicsSafety.SetHalfSize(feature, false));
                StringAssert.Contains("\"Downsample\":false", JsonUtility.ToJson(feature));
            }
            finally { Object.DestroyImmediate(feature); }
        }

        [Test]
        public void RoomReflection_HasTheCeilingUpAndALampPatch()
        {
            Assert.AreEqual(Vector3.up, TankVisuals.FaceDirection(CubemapFace.PositiveY, 0f, 0f));
            Assert.AreEqual(Vector3.down, TankVisuals.FaceDirection(CubemapFace.NegativeY, 0f, 0f));
            Assert.AreEqual(Vector3.forward, TankVisuals.FaceDirection(CubemapFace.PositiveZ, 0f, 0f));
            Assert.AreEqual(Vector3.right, TankVisuals.FaceDirection(CubemapFace.PositiveX, 0f, 0f));
            var cube = TankVisuals.MakeRoomReflection(Color.white, Color.grey, Color.black, Vector3.up);
            Assert.Greater(cube.mipmapCount, 4, "rough surfaces need the blurrier mip levels");
            Object.DestroyImmediate(cube);
        }

        [UnityTest]
        public IEnumerator StillParts_AreKeptBetweenFrames_AndRedrawnWhenTheyChange()
        {
            // Stability pass part 2: parts that never move are worked out once, not every frame.
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            world.Parts.Clear();
            var rock = world.Parts.Place(new PlacedPart { Kind = PartKind.Rock, X = -4f, Z = 0f, Scale = 1f, R = 120, G = 120, B = 120 }, world.Terrain, out string why);
            Assert.IsNotNull(rock, why);
            var tunnel = world.Parts.Place(new PlacedPart { Kind = PartKind.AirTunnel, X = 3f, Z = 0f, Scale = 1f, R = 90, G = 170, B = 200 }, world.Terrain, out why);
            Assert.IsNotNull(tunnel, why);
            yield return null;
            int shapes = boot.PartView.ShapesDrawn, made = boot.PartView.MadeDrawn;
            Assert.Greater(boot.PartView.MovingBitsDrawn, 0, "the fan turns");
            yield return null;
            yield return null;
            Assert.AreEqual(shapes, boot.PartView.ShapesDrawn, "kept parts are not counted twice");
            Assert.AreEqual(made, boot.PartView.MadeDrawn);

            var wall = world.Parts.Place(new PlacedPart { Kind = PartKind.Wall, X = 0f, Z = 3f, Scale = 1f, R = 200, G = 180, B = 140 }, world.Terrain, out why);
            Assert.IsNotNull(wall, why);
            yield return null;
            Assert.Greater(boot.PartView.ShapesDrawn, shapes, "a new part shows straight away");
            Assert.IsTrue(world.Parts.Remove(wall.Id));
            yield return null;
            Assert.AreEqual(shapes, boot.PartView.ShapesDrawn, "a removed part goes straight away");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EveryPartWithMovingBits_IsMarkedAsMoving()
        {
            // A part with moving bits that was not marked would be drawn once and then freeze.
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            var missed = new System.Collections.Generic.List<string>();
            foreach (var info in Parts.All)
            {
                if (PartView.Animated(info.Kind)) continue;
                world.Parts.Clear();
                var p = world.Parts.Place(new PlacedPart { Kind = info.Kind, X = 0f, Z = 0f, Scale = 1f, R = info.R, G = info.G, B = info.B }, world.Terrain, out _);
                if (p == null) continue; // a wall-only piece and the like; the moving ones all stand on the floor
                yield return null;
                if (boot.PartView.MovingBitsDrawn > 0) missed.Add(info.Name);
            }
            Assert.IsEmpty(missed, "these have moving bits: add them to PartView.Animated");
        }

        [UnityTest]
        public IEnumerator PiecesAndFrogs_OffScreen_AreNotDrawn_ButStillCounted()
        {
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            world.Parts.Clear();
            Assert.IsNotNull(world.Parts.Place(new PlacedPart { Kind = PartKind.Rock, X = -3f, Z = 0f, Scale = 1f, R = 120, G = 120, B = 120 }, world.Terrain, out string why), why);
            Assert.IsNotNull(world.Parts.Place(new PlacedPart { Kind = PartKind.AirTunnel, X = 3f, Z = 0f, Scale = 1f, R = 90, G = 170, B = 200 }, world.Terrain, out why), why);
            yield return null;
            yield return null;
            Assert.AreEqual(0, boot.PartView.PartsSkipped, "the camera sees the whole tank");
            int shapes = boot.PartView.ShapesDrawn;

            // Look straight up at the ceiling: nothing in the tank is on screen.
            var cam = Camera.main;
            var orbit = cam.GetComponent<OrbitCamera>();
            if (orbit != null) orbit.enabled = false;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 30f, 0f), Quaternion.LookRotation(Vector3.up));
            yield return null;
            yield return null;
            Assert.AreEqual(2, boot.PartView.PartsSkipped, "both pieces are off screen");
            Assert.AreEqual(shapes, boot.PartView.ShapesDrawn, "they are still worked out and counted");
            Assert.IsFalse(ViewCulling.Visible(new Vector3(0f, 0f, 0f), 0.5f));

            if (orbit != null) orbit.enabled = true;
            yield return null;
            yield return null;
            Assert.AreEqual(0, boot.PartView.PartsSkipped, "back on screen, back in the picture");
        }

        [UnityTest]
        public IEnumerator FarAwayFrogsAndCrickets_AreDrawnSimpler_CloseOnesInFull()
        {
            var boot = Boot();
            yield return null;
            var world = boot.Runner.Sim.World;
            boot.Runner.Sim.TimeScale = 0f; // hold still, so the frog stays in front of the camera
            var cam = Camera.main;
            var orbit = cam.GetComponent<OrbitCamera>();
            if (orbit != null) orbit.enabled = false;
            var a = world.Agents;
            int frog = -1;
            for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Frog && a.Stage[i] == LifeStage.Adult) { frog = i; break; }
            Assume.That(frog >= 0, "the starter tank has a grown frog");
            var at = new Vector3(a.PosX[frog], a.PosY[frog], a.PosZ[frog]);

            // Far away (but still looking at the tank): every frog is a few pixels, drawn simpler.
            cam.transform.SetPositionAndRotation(at + new Vector3(0f, 40f, -200f), Quaternion.LookRotation(new Vector3(0f, -40f, 200f)));
            yield return null;
            yield return null;
            var frogs = boot.Runner.Frogs;
            int grown = 0;
            for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Frog && a.Stage[i] != LifeStage.Egg && a.Stage[i] != LifeStage.Tadpole) grown++;
            Assert.AreEqual(0, frogs.Skipped, "the whole tank is in view");
            Assert.AreEqual(grown, frogs.Simpler, "every grown frog is far away");
            int farCorners = frogs.LastCornerCount;
            Assert.Less(ViewCulling.PixelsAcross(at, 0.3f), FrogRenderer.TinyBelowPixels);
            var insects = boot.Runner.Insects;
            if (insects != null && insects.Ready) Assert.AreEqual(insects.Drawn, insects.Simpler, "far crickets lose their legs");

            // Right up close: drawn in full again.
            cam.transform.SetPositionAndRotation(at + new Vector3(0f, 0.4f, -0.8f), Quaternion.LookRotation(new Vector3(0f, -0.4f, 0.8f)));
            yield return null;
            yield return null;
            Assert.Less(frogs.Simpler, grown, "the frog in front of the camera is drawn in full");
            Assert.Greater(ViewCulling.PixelsAcross(at, 0.3f), FrogRenderer.SimplerBelowPixels);
            Assert.Greater(frogs.LastCornerCount, farCorners, "a close frog alone has more corners than all the far ones");
            if (orbit != null) orbit.enabled = true;
            boot.Runner.Sim.TimeScale = 1f;
        }

        [UnityTest]
        public IEnumerator AutoSharpness_DrawsAtFullQuality_WhenSwitchedOffOrMeasuring()
        {
            var boot = Boot();
            yield return null;
            Assert.IsNotNull(boot.GetComponent<AutoSharpness>());
            bool before = GameSettings.AutoSharpness;
            GameSettings.AutoSharpness = false;
            yield return null;
            Assert.AreEqual(0, AutoSharpness.Step);
            Assert.AreEqual(1f, AutoSharpness.Scale);
            Assert.IsFalse(AutoSharpness.EffectsOff);
            GameSettings.AutoSharpness = before;
        }
    }
}
