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
        public void BackWalls_AreSoundForEveryStyleAndSize()
        {
            for (int style = 0; style < TankLooks.Styles.Length; style++)
            {
                foreach (var size in TankLooks.Sizes)
                {
                    float width = size.HalfX * 2f;
                    var m = BackWallShapes.Build(style, width, 5f);
                    string name = TankLooks.Styles[style].Name + " " + size.Name;
                    Assert.Greater(m.TriangleCount, 100, name);
                    Assert.Less(m.Positions.Length, 65000, name + " fits Unity's 16-bit index meshes");
                    Assert.AreEqual(m.Positions.Length, m.Normals.Length, name);
                    Assert.AreEqual(m.Positions.Length * 4, m.Extras.Length, name);
                    foreach (int t in m.Triangles) Assert.That(t, Is.InRange(0, m.Positions.Length - 1), name);
                    m.Bounds(out var min, out var max);
                    Assert.AreEqual(-width * 0.5f, min.X, 0.06f, name);
                    Assert.AreEqual(width * 0.5f, max.X, 0.06f, name);
                    Assert.GreaterOrEqual(min.Z, 0f, name + " never pokes through the glass into the tank");
                    Assert.LessOrEqual(max.Y, 5f + 1e-4f, name + " stays below the top of the glass");
                }
                Assert.IsNotEmpty(BackWallShapes.Name(style));
            }
        }

        [Test]
        public void BackWalls_HaveRealDepth()
        {
            for (int style = 0; style < TankLooks.Styles.Length; style++)
            {
                float lo = 1f, hi = 0f;
                for (float x = -9f; x < 9f; x += 0.37f)
                    for (float y = 0.6f; y < 5f; y += 0.29f)
                    {
                        BackWallShapes.Relief(style, 7919 + style * 131, x, y, out float r, out float shade);
                        lo = System.Math.Min(lo, r);
                        hi = System.Math.Max(hi, r);
                        Assert.That(shade, Is.InRange(0.3f, 1.6f));
                    }
                Assert.Greater(hi - lo, 0.35f, TankLooks.Styles[style].Name + " should be shaped, not flat");
            }
        }
    }
}
