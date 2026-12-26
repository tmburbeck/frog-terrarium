using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>The title screen's pictures, words and camera, and the room's furniture.</summary>
    public class TitleScreenTests
    {
        [Test]
        public void FirstRun_ShowsTheNoMoreTearsLine_ThenTheLinesTakeTurns()
        {
            Assert.AreEqual("No more tears, only frog now.", TitleArt.Tagline(0));
            Assert.AreNotEqual(TitleArt.Tagline(0), TitleArt.Tagline(1));
            Assert.AreEqual(TitleArt.Tagline(0), TitleArt.Tagline(TitleArt.Taglines.Length));
        }

        [Test]
        public void Pictures_HaveTheRightSize_AndSomethingDrawn()
        {
            foreach (var img in new[] { TitleArt.LilyPadClock(64), TitleArt.Ribbon(200, 44), TitleArt.Speck(16) })
            {
                float ink = 0f;
                for (int y = 0; y < img.Height; y++)
                    for (int x = 0; x < img.Width; x++) ink += img.Get(x, y).A;
                Assert.Greater(ink, img.Width * img.Height * 0.05f);
            }
            var ribbon = TitleArt.Ribbon(200, 44);
            Assert.AreEqual(200, ribbon.Width);
            Assert.AreEqual(44, ribbon.Height);
            // The clock face is cream in the middle, and the pad leaves the corners clear.
            var clock = TitleArt.LilyPadClock(64);
            Assert.Less(clock.Get(1, 1).A, 0.01f);
            Assert.Greater(clock.Get(26, 40).R, 0.9f);
        }

        [Test]
        public void Scrim_IsDarkAtTheLeft_AndClearAtTheRight()
        {
            var s = TitleArt.Scrim(64);
            Assert.Greater(s.Get(0, 0).A, 0.6f);
            Assert.Less(s.Get(63, 0).A, 0.02f);
        }

        [Test]
        public void TitleCamera_StaysInsideTheRoom_ForEveryTankSize()
        {
            foreach (var size in TankLooks.Sizes)
            foreach (float glass in TankLooks.GlassHeights)
            foreach (bool round in new[] { false, true })
            {
                float halfX = round ? size.Radius : size.HalfX, halfZ = round ? size.Radius : size.HalfZ;
                var shot = TitleArt.ShotFor(halfX, halfZ, glass);
                Assert.LessOrEqual(shot.Distance, TitleArt.MaxDistance);
                Assert.GreaterOrEqual(shot.Distance, 25f);
                // Even with the sideways slide, the camera stays well inside the walls.
                Assert.Less(shot.Distance * 1.1f, RoomLooks.RoomHalfZ);
            }
        }

        [Test]
        public void TitleCamera_KeepsTheTankOnScreen_ForEveryShape_UpToHuge()
        {
            // The three longest tanks were always wider than the title can show; the rest fit whole.
            for (int k = 0; k < 3; k++)
            foreach (float glass in TankLooks.GlassHeights)
            foreach (bool round in new[] { false, true })
            {
                var size = TankLooks.Sizes[k];
                float halfX = round ? size.Radius : size.HalfX, halfZ = round ? size.Radius : size.HalfZ;
                var shot = TitleArt.ShotFor(halfX, halfZ, glass);
                for (int corner = 0; corner < 16; corner++)
                {
                    double a = corner * System.Math.PI / 8;
                    float x = round ? halfX * (float)System.Math.Cos(a) : (corner & 1) == 0 ? halfX : -halfX;
                    float z = round ? halfZ * (float)System.Math.Sin(a) : (corner & 2) == 0 ? halfZ : -halfZ;
                    foreach (float y in new[] { 0f, glass })
                    {
                        OnScreen(shot, x, y, z, out float sx, out float sy);
                        string what = size.Name + (round ? " round" : "") + " glass " + glass + " corner at " + sx + ", " + sy;
                        Assert.That(sx, Is.InRange(-0.35f, 1f), what); // right of the menu
                        Assert.That(sy, Is.InRange(-1f, 1f), what);
                    }
                }
            }
        }

        /// <summary>Where a point is on a 16:9 screen (-1 to 1 each way) through the title camera, 60 degrees high.</summary>
        private static void OnScreen(TitleArt.Shot s, float x, float y, float z, out float sx, out float sy)
        {
            double yaw = s.Yaw * System.Math.PI / 180, pitch = s.Pitch * System.Math.PI / 180, half = System.Math.Tan(System.Math.PI / 6);
            double fx = System.Math.Sin(yaw) * System.Math.Cos(pitch), fy = -System.Math.Sin(pitch), fz = System.Math.Cos(yaw) * System.Math.Cos(pitch);
            double rx = System.Math.Cos(yaw), rz = -System.Math.Sin(yaw);
            double ux = fy * rz, uy = fz * rx - fx * rz, uz = -fy * rx;
            double py = y - s.TargetY, deep = s.Distance + x * fx + py * fy + z * fz;
            sx = (float)((x * rx + z * rz - s.ShiftX * s.Distance) / (deep * half * 16 / 9));
            sy = (float)((x * ux + py * uy + z * uz - s.ShiftY * s.Distance) / (deep * half));
        }

        [Test]
        public void Words_FitTheirPlaces()
        {
            foreach (string line in TitleArt.Taglines) Assert.LessOrEqual(line.Length, 42, line);
            foreach (string fact in TitleArt.FrogFacts) Assert.LessOrEqual(fact.Length, 80, fact);
        }

        [Test]
        public void FlyIn_EasesFromStartToFinish_AndTurnsTheShortWay()
        {
            Assert.AreEqual(0f, TitleArt.EaseInOut(0f), 1e-6f);
            Assert.AreEqual(1f, TitleArt.EaseInOut(1f), 1e-6f);
            Assert.AreEqual(0.5f, TitleArt.EaseInOut(0.5f), 1e-6f);
            Assert.AreEqual(-10f, TitleArt.LerpAngle(-40f, 350f, 1f) - 0f, 1e-4f);
            Assert.AreEqual(-25f, TitleArt.LerpAngle(-40f, 350f, 0.5f), 1e-4f);
        }

        [Test]
        public void Furniture_StandsRoundTheTable_InFurnishedRoomsOnly()
        {
            TableShapes.TopHalf(10.03f, 6.03f, out float tx, out float tz);
            var home = RoomProps.Build(RoomKind.Home, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre);
            Assert.AreEqual(6, home.Count);
            Assert.AreEqual(0, RoomProps.Build(RoomKind.Shop, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre).Count);
            Assert.AreEqual(6, RoomProps.Build(RoomKind.Cabin, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre).Count);
            Assert.AreEqual(0, RoomProps.Build(RoomKind.Diner, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre).Count);
            Assert.AreEqual(6, RoomProps.Build(RoomKind.Library, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre).Count);
            var greenhouse = RoomProps.Build(RoomKind.Greenhouse, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre);
            Assert.AreEqual(4, greenhouse.Count);
            Assert.IsFalse(greenhouse.Exists(p => p.Name == "Rug"));
            home.AddRange(greenhouse);
            foreach (var p in home)
            {
                Assert.Greater(p.Mesh.Triangles.Length, 0, p.Name);
                foreach (var v in p.Mesh.Positions)
                {
                    Assert.GreaterOrEqual(v.Y, -0.005f, p.Name + " is under the floor"); // a slanted leg's rim dips a hair
                    Assert.Less(System.Math.Abs(v.X), RoomProps.RoomX, p.Name + " is through a wall");
                    Assert.Less(System.Math.Abs(v.Z), RoomProps.RoomZ, p.Name + " is through a wall");
                }
                // Nothing but the rug stands under the table top.
                if (p.Name == "Rug") continue;
                foreach (var v in p.Mesh.Positions)
                    Assert.IsFalse(System.Math.Abs(v.X) < tx / TableShapes.UnitsPerMetre - 0.05f && System.Math.Abs(v.Z) < tz / TableShapes.UnitsPerMetre - 0.05f,
                        p.Name + " stands under the table");
            }
        }

        [Test]
        public void Furniture_ThatWouldNotFit_IsLeftOut_ForTheRoomTank()
        {
            var big = TankLooks.Sizes[TankLooks.Sizes.Length - 1];
            TableShapes.TopHalf(big.HalfX + 0.03f, big.HalfZ + 0.03f, out float tx, out float tz);
            var props = RoomProps.Build(RoomKind.Home, tx / TableShapes.UnitsPerMetre, tz / TableShapes.UnitsPerMetre);
            Assert.Less(props.Count, 6);
            foreach (var p in props)
                foreach (var v in p.Mesh.Positions)
                    Assert.Less(System.Math.Abs(v.X), RoomProps.RoomX, p.Name);
        }
    }
}
