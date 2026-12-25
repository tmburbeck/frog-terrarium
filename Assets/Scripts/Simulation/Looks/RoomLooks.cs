using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>Which room the tank stands in, seen softly out of focus through the glass.</summary>
    public enum RoomKind
    {
        /// <summary>A living room: a big window, curtains, a bookshelf, a sofa and a lamp.</summary>
        Home = 0,
        /// <summary>A frog shop: shelves of glowing tanks, a counter, a shop window and customers.</summary>
        Shop = 1,
        /// <summary>A school classroom: a chalkboard, a clock, children's frog drawings and a nature shelf.</summary>
        Classroom = 2,
        /// <summary>A science lab: shelves of glowing flasks, a fume hood, charts and a microscope bench.</summary>
        Lab = 3,
        /// <summary>A natural history museum: a frog skeleton, glass cases, framed prints and visitors.</summary>
        Museum = 4,
        /// <summary>A log cabin: a stone fireplace, a window on the woods, a braided rug.</summary>
        Cabin = 5,
        /// <summary>A beach house: a wide window on the sea, pale boards, shells and a fan.</summary>
        BeachHouse = 6,
        /// <summary>The Frog Fair tent: striped canvas, prize ribbons, other show tanks and string lights.</summary>
        FairTent = 7,
        /// <summary>A greenhouse: glass walls onto the garden, benches of seedlings, hanging baskets.</summary>
        Greenhouse = 8,
        /// <summary>An old library: books to the ceiling, a rolling ladder, green lamps, a globe.</summary>
        Library = 9,
        /// <summary>The captain's cabin of a sailing ship: stern windows on a rolling sea, a chart, a hammock.</summary>
        ShipCabin = 10,
        /// <summary>A concert hall: a red curtain, a grand piano in the spotlight, gilded boxes and rows of seats.</summary>
        ConcertHall = 11,
        /// <summary>A 1950s diner: a neon frog, red booths, a jukebox and a counter with stools.</summary>
        Diner = 12,
        /// <summary>A space station: a big window on the Earth, blinking panels, a plant rack and an airlock.</summary>
        SpaceStation = 13,
    }

    public enum Season { Winter = 0, Spring = 1, Summer = 2, Autumn = 3 }

    /// <summary>Decorations that go up for part of the year (if the player keeps them switched on).</summary>
    public enum Holiday
    {
        None = 0,
        /// <summary>1 December to 6 January: a tree and strings of coloured lights.</summary>
        WinterLights = 1,
        /// <summary>15 to 31 October: glowing pumpkins and orange and purple lights.</summary>
        Halloween = 2,
    }

    /// <summary>Everything the room behind the glass needs to know to draw itself.</summary>
    public struct RoomLook
    {
        public RoomKind Kind;
        public Season Season;
        public Holiday Holiday;
        /// <summary>How light it is outside the windows: 0 at night, 1 in the middle of the day.</summary>
        public float Daylight;
        /// <summary>How brightly the room's own lamps shine: high in the evening, low in the day.</summary>
        public float Lamps;
        /// <summary>The sky through the windows (0 to 1 colour, sRGB).</summary>
        public V3 Sky;
        /// <summary>The ground and trees outside: snow, spring green, summer green or autumn orange.</summary>
        public V3 Ground;
        public V3 Trees;
        /// <summary>How busy the room is: how many people wander past (0 to 1).</summary>
        public float Busy;
    }

    /// <summary>
    /// The room around the tank and the wall panel behind it. The room follows the real calendar
    /// and clock of the player's computer: snow outside in winter, autumn leaves in autumn, the
    /// window dark at night with the lamps on, and the shop busiest in opening hours.
    /// Drawing only: nothing here changes the simulation or the save file.
    /// </summary>
    public static class RoomLooks
    {
        /// <summary>
        /// Half the room's width and depth in tank units, centred on the tank. Must match ROOM_X and
        /// ROOM_Z in Shaders/RoomBackdrop.hlsl. The biggest tank's table has to fit well inside.
        /// </summary>
        public const float RoomHalfX = 60f, RoomHalfZ = 52f;

        /// <summary>The choices for the room behind the glass (<see cref="World.Room"/>): see <see cref="KindFor"/>.</summary>
        public static readonly string[] RoomNames =
        {
            "Automatic", "Home", "Shop", "Plain", "Classroom", "Lab", "Museum", "Cabin", "Beach house", "Frog Fair tent",
            "Greenhouse", "Library", "Ship's cabin", "Concert hall", "Diner", "Space station",
        };

        /// <summary>The season in the northern half of the world (where most players are).</summary>
        public static Season SeasonOf(int month)
        {
            if (month == 12 || month <= 2) return Season.Winter;
            if (month <= 5) return Season.Spring;
            if (month <= 8) return Season.Summer;
            return Season.Autumn;
        }

        public static Holiday HolidayOf(int month, int day)
        {
            if (month == 12 || (month == 1 && day <= 6)) return Holiday.WinterLights;
            if (month == 10 && day >= 15) return Holiday.Halloween;
            return Holiday.None;
        }

        /// <summary>
        /// Daylight from the hour (0 to 24, with minutes as a fraction): dark until about 6, light by
        /// 8, dusk from about 17 to 20. Winter days are a little shorter and summer days longer.
        /// </summary>
        public static float DaylightAt(float hour, Season season)
        {
            float shift = season == Season.Winter ? 1f : season == Season.Summer ? -1f : 0f;
            float rise = Smooth(5.5f + shift, 7.5f + shift, hour);
            float set = 1f - Smooth(17f - shift, 19.5f - shift, hour);
            return Math.Max(0f, Math.Min(1f, Math.Min(rise, set)));
        }

        /// <summary>The look of the room for a date and time.</summary>
        public static RoomLook For(RoomKind kind, int month, int day, float hour, bool decorations)
        {
            var season = SeasonOf(month);
            float light = DaylightAt(hour, season);
            var look = new RoomLook
            {
                Kind = kind,
                Season = season,
                Holiday = decorations ? HolidayOf(month, day) : Holiday.None,
                Daylight = light,
                Lamps = 0.3f + 0.7f * (1f - light),
            };

            // The sky: blue by day, deep blue at night, warm orange around dusk and dawn.
            var day0 = season == Season.Winter ? new V3(0.72f, 0.8f, 0.88f) : new V3(0.55f, 0.74f, 0.95f);
            var night = new V3(0.03f, 0.05f, 0.12f);
            var dusk = new V3(0.95f, 0.55f, 0.32f);
            float duskAmount = light > 0f && light < 1f ? (float)Math.Sin(light * Math.PI) * 0.8f : 0f;
            look.Sky = Mix(Mix(night, day0, light), dusk, duskAmount);

            switch (season)
            {
                case Season.Winter: look.Ground = new V3(0.86f, 0.89f, 0.93f); look.Trees = new V3(0.36f, 0.3f, 0.27f); break;
                case Season.Spring: look.Ground = new V3(0.45f, 0.66f, 0.32f); look.Trees = new V3(0.92f, 0.7f, 0.78f); break;
                case Season.Summer: look.Ground = new V3(0.3f, 0.55f, 0.22f); look.Trees = new V3(0.18f, 0.42f, 0.16f); break;
                default: look.Ground = new V3(0.5f, 0.42f, 0.22f); look.Trees = new V3(0.86f, 0.45f, 0.14f); break;
            }
            float dim = 0.12f + 0.88f * light;
            look.Ground = look.Ground * dim;
            look.Trees = look.Trees * dim;

            // People: a shop is busy in opening hours (9 to 18) and quiet otherwise; at home someone
            // wanders through now and then while people are up.
            float open = Smooth(8.5f, 9.5f, hour) * (1f - Smooth(17.5f, 18.5f, hour));
            float awake = Smooth(6.5f, 8f, hour) * (1f - Smooth(22.5f, 23.5f, hour));
            look.Busy = IsHomely(kind) ? 0.35f * awake : 0.15f + 0.85f * open;
            return look;
        }

        /// <summary>The first room added with save version 76 (a <see cref="World.Room"/> choice, not a <see cref="RoomKind"/>).</summary>
        public const int FirstSecondSetRoom = 10;

        /// <summary>
        /// Rooms people live in or potter about in (quiet, someone up and about now and then); the rest
        /// keep opening hours. Must match "homely" in tools/RoomPreview/render.js.
        /// </summary>
        public static bool IsHomely(RoomKind kind) => kind == RoomKind.Home || kind == RoomKind.Cabin || kind == RoomKind.BeachHouse
            || kind == RoomKind.Greenhouse || kind == RoomKind.ShipCabin;

        /// <summary>Rooms with real furniture standing round the tank (see <see cref="RoomProps"/>).</summary>
        public static bool IsFurnished(RoomKind kind) => IsHomely(kind) || kind == RoomKind.Library;

        /// <summary>The colour of the room's walls (0 to 1, sRGB). Must match wallColours in tools/RoomPreview/render.js.</summary>
        public static V3 WallColour(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Shop: return new V3(0.8f, 0.86f, 0.83f);
                case RoomKind.Classroom: return new V3(0.86f, 0.82f, 0.62f);
                case RoomKind.Lab: return new V3(0.88f, 0.9f, 0.92f);
                case RoomKind.Museum: return new V3(0.62f, 0.22f, 0.2f);
                case RoomKind.Cabin: return new V3(0.55f, 0.38f, 0.24f);
                case RoomKind.BeachHouse: return new V3(0.62f, 0.8f, 0.84f);
                case RoomKind.FairTent: return new V3(0.9f, 0.86f, 0.8f);
                case RoomKind.Greenhouse: return new V3(0.72f, 0.42f, 0.32f);
                case RoomKind.Library: return new V3(0.36f, 0.22f, 0.13f);
                case RoomKind.ShipCabin: return new V3(0.46f, 0.3f, 0.18f);
                case RoomKind.ConcertHall: return new V3(0.5f, 0.12f, 0.14f);
                case RoomKind.Diner: return new V3(0.55f, 0.82f, 0.78f);
                case RoomKind.SpaceStation: return new V3(0.78f, 0.81f, 0.86f);
                default: return new V3(0.8f, 0.72f, 0.6f);
            }
        }

        /// <summary>
        /// The room for the tank's "Room behind the glass" choice: 0 picks itself (the shop in money mode,
        /// home otherwise), 1 home, 2 shop. 3 (plain) has no room and returns null. From 4 on they are
        /// the other rooms, in the order of <see cref="RoomKind"/>.
        /// </summary>
        public static RoomKind? KindFor(int setting, bool moneyMode)
        {
            if (setting >= 4 && setting < RoomNames.Length) return (RoomKind)(setting - 2);
            switch (setting)
            {
                case 1: return RoomKind.Home;
                case 2: return RoomKind.Shop;
                case 3: return null;
                default: return moneyMode ? RoomKind.Shop : RoomKind.Home;
            }
        }

        /// <summary>
        /// How much of the wall panel behind the tank to draw (1 = all of it, 0 = none) for a camera
        /// at (x, z): it fades out as the camera swings round behind the tank, so you can always see
        /// in through the back glass, and comes back as you swing round to the front again.
        /// </summary>
        public static float BackWallFade(float cameraZ, float backGlassZ)
        {
            // Fully there until the camera is level with the back third of the tank, gone once it
            // reaches the back glass.
            float start = backGlassZ * 0.35f;
            return 1f - Smooth(start, backGlassZ - 0.2f, cameraZ);
        }

        private static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        private static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;
    }
}
