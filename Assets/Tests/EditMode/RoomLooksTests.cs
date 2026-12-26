using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Graphics part 6: the room behind the glass and the wall panel behind the tank.</summary>
    public class RoomLooksTests
    {
        [Test]
        public void Seasons_FollowTheCalendar()
        {
            Assert.AreEqual(Season.Winter, RoomLooks.SeasonOf(12));
            Assert.AreEqual(Season.Winter, RoomLooks.SeasonOf(1));
            Assert.AreEqual(Season.Spring, RoomLooks.SeasonOf(4));
            Assert.AreEqual(Season.Summer, RoomLooks.SeasonOf(7));
            Assert.AreEqual(Season.Autumn, RoomLooks.SeasonOf(10));
        }

        [Test]
        public void Decorations_GoUpAtTheRightTimes()
        {
            Assert.AreEqual(Holiday.WinterLights, RoomLooks.HolidayOf(12, 10));
            Assert.AreEqual(Holiday.WinterLights, RoomLooks.HolidayOf(1, 6));
            Assert.AreEqual(Holiday.None, RoomLooks.HolidayOf(1, 7));
            Assert.AreEqual(Holiday.Halloween, RoomLooks.HolidayOf(10, 31));
            Assert.AreEqual(Holiday.None, RoomLooks.HolidayOf(10, 14));
            Assert.AreEqual(Holiday.None, RoomLooks.HolidayOf(6, 1));
            Assert.AreEqual(Holiday.None, RoomLooks.For(RoomKind.Home, 12, 24, 12f, false).Holiday, "decorations can be switched off");
        }

        [Test]
        public void Daylight_IsDarkAtNightAndLightAtNoon()
        {
            foreach (Season s in new[] { Season.Winter, Season.Spring, Season.Summer, Season.Autumn })
            {
                Assert.AreEqual(0f, RoomLooks.DaylightAt(2f, s), 1e-6f, s.ToString());
                Assert.AreEqual(1f, RoomLooks.DaylightAt(12f, s), 1e-6f, s.ToString());
                Assert.AreEqual(0f, RoomLooks.DaylightAt(23f, s), 1e-6f, s.ToString());
            }
            Assert.Less(RoomLooks.DaylightAt(18f, Season.Winter), RoomLooks.DaylightAt(18f, Season.Summer), "summer evenings are lighter");
        }

        [Test]
        public void Lamps_ComeOnInTheEvening()
        {
            var noon = RoomLooks.For(RoomKind.Home, 6, 1, 12f, true);
            var night = RoomLooks.For(RoomKind.Home, 6, 1, 22f, true);
            Assert.Greater(night.Lamps, noon.Lamps);
            Assert.Greater(noon.Sky.X + noon.Sky.Y + noon.Sky.Z, night.Sky.X + night.Sky.Y + night.Sky.Z, "the sky is brighter at noon");
        }

        [Test]
        public void Shop_IsBusyInOpeningHours()
        {
            Assert.Greater(RoomLooks.For(RoomKind.Shop, 5, 3, 13f, true).Busy, 0.9f);
            Assert.Less(RoomLooks.For(RoomKind.Shop, 5, 3, 23f, true).Busy, 0.2f);
            Assert.Less(RoomLooks.For(RoomKind.Home, 5, 3, 13f, true).Busy, RoomLooks.For(RoomKind.Shop, 5, 3, 13f, true).Busy);
        }

        [Test]
        public void Winter_HasSnowOnTheGround()
        {
            var winter = RoomLooks.For(RoomKind.Home, 1, 20, 12f, true).Ground;
            var summer = RoomLooks.For(RoomKind.Home, 7, 20, 12f, true).Ground;
            Assert.Greater(winter.X + winter.Y + winter.Z, 2.4f, "snow is white");
            Assert.Greater(summer.Y, summer.X, "summer grass is green");
        }

        [Test]
        public void RoomSetting_PicksTheShopInMoneyMode()
        {
            Assert.AreEqual(RoomKind.Shop, RoomLooks.KindFor(0, true));
            Assert.AreEqual(RoomKind.Home, RoomLooks.KindFor(0, false));
            Assert.AreEqual(RoomKind.Home, RoomLooks.KindFor(1, true));
            Assert.AreEqual(RoomKind.Shop, RoomLooks.KindFor(2, false));
            Assert.IsNull(RoomLooks.KindFor(3, false), "plain has no room");
            Assert.AreEqual(RoomKind.Classroom, RoomLooks.KindFor(4, true));
            Assert.AreEqual(RoomKind.FairTent, RoomLooks.KindFor(9, false));
            Assert.AreEqual(RoomKind.Greenhouse, RoomLooks.KindFor(RoomLooks.FirstSecondSetRoom, false));
            Assert.AreEqual(RoomKind.SpaceStation, RoomLooks.KindFor(15, true));
            Assert.AreEqual(RoomKind.Home, RoomLooks.KindFor(200, false), "an unknown choice picks itself");
        }

        [Test]
        public void NewRooms_EachHaveANameAWallColourAndTheirOwnHours()
        {
            Assert.AreEqual(16, RoomLooks.RoomNames.Length);
            var colours = new System.Collections.Generic.HashSet<(float, float, float)>();
            for (int setting = 4; setting < RoomLooks.RoomNames.Length; setting++)
            {
                var kind = RoomLooks.KindFor(setting, false).Value;
                var c = RoomLooks.WallColour(kind);
                Assert.IsTrue(colours.Add((c.X, c.Y, c.Z)), RoomLooks.RoomNames[setting] + " has its own wall colour");
            }
            // The museum keeps opening hours; the cabin is lived in.
            Assert.Greater(RoomLooks.For(RoomKind.Museum, 5, 3, 13f, true).Busy, 0.9f);
            Assert.Less(RoomLooks.For(RoomKind.Museum, 5, 3, 23f, true).Busy, 0.2f);
            Assert.Less(RoomLooks.For(RoomKind.Cabin, 5, 3, 13f, true).Busy, 0.4f);
            Assert.Greater(RoomLooks.For(RoomKind.Diner, 5, 3, 13f, true).Busy, 0.9f);
            Assert.Less(RoomLooks.For(RoomKind.ShipCabin, 5, 3, 13f, true).Busy, 0.4f);
        }

        [Test]
        public void BackWall_FadesAsTheCameraGoesBehindTheTank()
        {
            const float back = 6.03f;
            Assert.AreEqual(1f, RoomLooks.BackWallFade(-18f, back), 1e-6f, "seen from the front");
            Assert.AreEqual(1f, RoomLooks.BackWallFade(0f, back), 1e-6f, "seen from straight above");
            Assert.AreEqual(0f, RoomLooks.BackWallFade(back, back), 1e-6f, "level with the back glass");
            Assert.AreEqual(0f, RoomLooks.BackWallFade(20f, back), 1e-6f, "seen from behind");
            float mid = RoomLooks.BackWallFade(4f, back);
            Assert.That(mid, Is.InRange(0.01f, 0.99f), "it fades gradually, not all at once");
        }

        [Test]
        public void BackWalls_AreSoundForEveryKindSizeAndHeight()
        {
            for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
            {
                foreach (var size in TankLooks.Sizes)
                    foreach (float height in new[] { 5f, 2f })
                    foreach (bool living in new[] { false, true })
                    {
                        float width = size.HalfX * 2f;
                        var m = BackWallShapes.Build(kind, 0, width, height, living, living);
                        string name = BackWallShapes.Name(kind) + " " + size.Name + " " + height + (living ? " deep and living" : "");
                        Assert.Greater(m.TriangleCount, 100, name);
                        Assert.Less(m.Positions.Length, 65000, name + " fits Unity's 16-bit index meshes");
                        Assert.AreEqual(m.Positions.Length, m.Normals.Length, name);
                        Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name);
                        // Counted first and checked once: a check for every corner takes minutes in Unity.
                        int badCorners = 0, badNormals = 0;
                        foreach (int t in m.Triangles) if (t < 0 || t >= m.Positions.Length) badCorners++;
                        foreach (var n in m.Normals) if (float.IsNaN(n.X + n.Y + n.Z)) badNormals++;
                        Assert.AreEqual(0, badCorners, name + ": every triangle uses real corners");
                        Assert.AreEqual(0, badNormals, name + ": no broken normals");
                        m.Bounds(out var min, out var max);
                        Assert.AreEqual(-width * 0.5f, min.X, 0.06f, name);
                        Assert.AreEqual(width * 0.5f, max.X, 0.06f, name);
                        Assert.GreaterOrEqual(min.Z, 0f, name + " never pokes through the glass into the tank");
                        Assert.LessOrEqual(max.Y, height + 1e-4f, name + " stays below its height");
                    }
                Assert.IsNotEmpty(BackWallShapes.Name(kind));
            }
        }

        [Test]
        public void BackWalls_HaveRealDepth()
        {
            for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
            {
                float lo = 1f, hi = 0f;
                for (float x = -9f; x < 9f; x += 0.37f)
                    for (float y = 0.6f; y < 5f; y += 0.29f)
                    {
                        BackWallShapes.Relief(kind, 7919 + kind * 131, x, y, out float r, out float shade);
                        lo = System.Math.Min(lo, r);
                        hi = System.Math.Max(hi, r);
                        Assert.That(shade, Is.InRange(0.3f, 1.6f));
                    }
                Assert.Greater(hi - lo, 0.35f, BackWallShapes.Name(kind) + " should be shaped, not flat");
            }
        }

        [Test]
        public void EveryStyle_HasItsOwnPanel_AndTheNewKindsAddDetail()
        {
            Assert.AreEqual(BackWallShapes.RockFace, BackWallShapes.ForStyle(0));
            Assert.AreEqual(BackWallShapes.CorkBark, BackWallShapes.ForStyle(1));
            Assert.AreEqual(BackWallShapes.RockFace, BackWallShapes.ForStyle(5), "moonlit has the rock face");
            int plain = BackWallShapes.Build(BackWallShapes.RockFace, 0, 20f, 5f).Positions.Length;
            foreach (int kind in new[] { BackWallShapes.JungleRoots, BackWallShapes.MushroomCave, BackWallShapes.WaterfallRock })
                Assert.Greater(BackWallShapes.Build(kind, 0, 20f, 5f).Positions.Length, plain + 200, BackWallShapes.Name(kind) + " has roots, mushrooms or water in front");
        }

        [Test]
        public void PaintedScenes_StandInLayers_InFrontOfTheirPanel()
        {
            for (int kind = 0; kind < BackWallShapes.KindCount; kind++)
            {
                Assert.AreEqual(kind >= TankLooks.FirstSceneBackWall - 1, BackWallShapes.IsScene(kind), BackWallShapes.Name(kind));
                if (!BackWallShapes.IsScene(kind)) continue;
                string name = BackWallShapes.Name(kind);
                int panel = BackWallShapes.Build(BackWallShapes.RockFace, 0, 20f, 5f).Positions.Length; // every panel has the same corners; the pieces come after
                foreach (bool deep in new[] { false, true })
                {
                    float depth = deep ? BackWallShapes.DeepDepth : BackWallShapes.Depth;
                    var m = BackWallShapes.Build(kind, 0, 20f, 5f, deep);
                    Assert.Greater(m.Positions.Length, panel + 1000, name + " has plenty to look at");
                    int outside = 0, painted = 0;
                    var layers = new System.Collections.Generic.HashSet<int>();
                    for (int k = panel; k < m.Positions.Length; k++)
                    {
                        if (m.Positions[k].Z < 0f || m.Positions[k].Z > depth * 0.62f) outside++;
                        if (m.Paint[k] != 0f) painted++;
                        layers.Add((int)(m.Positions[k].Z / depth * 20f));
                    }
                    Assert.AreEqual(0, outside, name + ": pieces stand between the glass and the panel");
                    Assert.AreEqual(0, painted, name + " has its own colours, whatever the style");
                    Assert.Greater(layers.Count, 6, name + " is built up in layers");
                }
                // Another style changes nothing but the plain edges; another section gets another picture.
                var a = BackWallShapes.Build(kind, 0, 8f, 5f, false, false, 1);
                var b = BackWallShapes.Build(kind, 0, 8f, 5f, false, false, 2);
                bool same = a.Positions.Length == b.Positions.Length;
                for (int k = 0; same && k < a.Positions.Length; k++) same = Math.Abs(a.Positions[k].X - b.Positions[k].X) < 0.001f && Math.Abs(a.Positions[k].Z - b.Positions[k].Z) < 0.001f;
                Assert.IsFalse(same, name + ": two sections never look copied");
            }
        }
    }
}
