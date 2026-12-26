using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>A tank size the player can upgrade to.</summary>
    public sealed class TankSize
    {
        public string Name;
        /// <summary>Half the width and depth in metres (the tank runs from -HalfX to +HalfX).</summary>
        public float HalfX, HalfZ;
        /// <summary>Half the width of the round tank of this size: about the same floor, and as wide as the rectangle is long in the smaller ones.</summary>
        public float Radius;
        /// <summary>Price in money mode.</summary>
        public float Cost;
        public string Size => (2f * HalfX).ToString("0") + " × " + (2f * HalfZ).ToString("0") + " m";
        public string RoundSize => (2f * Radius).ToString("0") + " m across";
    }

    /// <summary>
    /// A style set: the colours of the ground (soil, moss, sand, rock), the backdrop behind the tank,
    /// and a matching palette offered when colouring parts. Purely looks: it never changes how
    /// the tank works.
    /// </summary>
    public sealed class TankStyle
    {
        public string Name;
        public string Description;
        public float Cost;
        /// <summary>Soil, moss, sand and rock colours, as red, green, blue bytes (12 values).</summary>
        public byte[] Ground;
        /// <summary>The backdrop colour behind the tank.</summary>
        public byte BackR, BackG, BackB;
        /// <summary>Six part colours that go with the style (18 values).</summary>
        public byte[] Palette;
    }

    /// <summary>
    /// A table (stand) the tank can sit on. Purely looks: it never changes how the tank works.
    /// See <see cref="TableShapes"/> for how each one is drawn.
    /// </summary>
    public sealed class TankTable
    {
        public string Name;
        public string Description;
        /// <summary>Price in money mode.</summary>
        public float Cost;
        /// <summary>
        /// For a reward table: the Mastery keystone (see <see cref="TankBuild"/>) that unlocks it, free.
        /// -1 for a table that is bought.
        /// </summary>
        public int Keystone = -1;
    }

    /// <summary>
    /// A choice for the panel behind the back glass: "match the style set" or one of the panel
    /// kinds (see <see cref="BackWallShapes"/>). Purely looks.
    /// </summary>
    public sealed class BackWallTheme
    {
        public string Name;
        public string Description;
        /// <summary>Price in money mode.</summary>
        public float Cost;
        /// <summary>The panel kind (see <see cref="BackWallShapes"/>), or -1 for "match the style set".</summary>
        public int Kind;
    }

    public static class TankLooks
    {
        /// <summary>The sizes, smallest first. A new tank is the first one.</summary>
        public static readonly TankSize[] Sizes =
        {
            new TankSize { Name = "Standard", HalfX = 10f, HalfZ = 6f, Radius = 10f, Cost = 0f },
            new TankSize { Name = "Large", HalfX = 13f, HalfZ = 8f, Radius = 13f, Cost = 500f },
            new TankSize { Name = "Huge", HalfX = 16f, HalfZ = 10f, Radius = 16f, Cost = 1200f },
            // Room upgrades, bigger tanks 1: tanks that fill more of the room (about 2 m and 2.9 m long).
            new TankSize { Name = "Grand", HalfX = 22f, HalfZ = 12f, Radius = 20f, Cost = 2500f },
            new TankSize { Name = "Wall-length", HalfX = 32f, HalfZ = 14f, Radius = 25f, Cost = 5000f },
            // Room upgrades, the room tank: about 3.6 m long, as big as the room allows with space to walk round.
            new TankSize { Name = "Room tank", HalfX = 40f, HalfZ = 18f, Radius = 30f, Cost = 10000f },
        };

        /// <summary>The style sets. Never reorder: saves store the number. Add new ones to the end.</summary>
        public static readonly TankStyle[] Styles =
        {
            new TankStyle { Name = "Classic", Cost = 0f, Description = "Brown soil, green moss, pale sand and grey stone.",
                Ground = new byte[] { 84, 61, 41, 64, 102, 36, 189, 168, 122, 117, 115, 110 }, BackR = 31, BackG = 41, BackB = 36,
                Palette = new byte[] { 130, 125, 118, 110, 75, 45, 60, 130, 55, 196, 170, 120, 80, 78, 74, 150, 190, 70 } },
            new TankStyle { Name = "Rainforest", Cost = 150f, Description = "Dark rich earth, vivid moss and mossy stone in a deep green gloom.",
                Ground = new byte[] { 52, 36, 24, 46, 128, 40, 150, 120, 80, 86, 104, 80 }, BackR = 14, BackG = 38, BackB = 22,
                Palette = new byte[] { 40, 110, 45, 90, 160, 60, 70, 45, 30, 200, 60, 50, 240, 180, 40, 110, 70, 150 } },
            new TankStyle { Name = "Desert", Cost = 150f, Description = "Orange earth, dry olive moss, pale sand and red rock.",
                Ground = new byte[] { 160, 92, 48, 120, 120, 60, 226, 200, 150, 168, 78, 52 }, BackR = 92, BackG = 70, BackB = 50,
                Palette = new byte[] { 200, 120, 70, 230, 205, 160, 150, 60, 40, 120, 130, 70, 90, 70, 55, 240, 230, 210 } },
            new TankStyle { Name = "Riverbank", Cost = 150f, Description = "Grey silt, bright moss, pebbles and blue-grey stone.",
                Ground = new byte[] { 96, 88, 76, 70, 140, 60, 170, 166, 150, 104, 116, 128 }, BackR = 40, BackG = 54, BackB = 66,
                Palette = new byte[] { 120, 130, 140, 170, 165, 150, 80, 100, 70, 60, 90, 120, 140, 110, 80, 220, 220, 210 } },
            new TankStyle { Name = "Volcanic", Cost = 200f, Description = "Black earth, lime moss, grey ash and dark red rock.",
                Ground = new byte[] { 30, 28, 28, 120, 170, 40, 110, 108, 104, 100, 36, 30 }, BackR = 28, BackG = 16, BackB = 14,
                Palette = new byte[] { 40, 38, 38, 140, 40, 30, 230, 110, 30, 120, 170, 40, 90, 90, 90, 250, 200, 60 } },
            new TankStyle { Name = "Moonlit", Cost = 200f, Description = "Blue-black earth, teal moss, silver sand and slate, under night blue.",
                Ground = new byte[] { 40, 44, 62, 40, 110, 100, 170, 178, 190, 84, 92, 110 }, BackR = 10, BackG = 14, BackB = 34,
                Palette = new byte[] { 70, 80, 120, 40, 120, 110, 190, 195, 210, 120, 90, 170, 30, 34, 50, 230, 230, 170 } },
            // Themed landmarks part 14: grounds for the theme sets (see ThemeSets).
            new TankStyle { Name = "Zen garden", Cost = 150f, Description = "Dark soil, deep green moss, white raked gravel and grey stone.",
                Ground = new byte[] { 58, 46, 38, 52, 96, 48, 214, 210, 198, 110, 112, 112 }, BackR = 26, BackG = 34, BackB = 30,
                Palette = new byte[] { 176, 48, 38, 70, 52, 40, 150, 150, 146, 80, 120, 60, 236, 232, 222, 40, 40, 42 } },
            new TankStyle { Name = "Meadow", Cost = 150f, Description = "Brown loam, bright grass, pale sand and old grey stone.",
                Ground = new byte[] { 92, 70, 48, 88, 150, 56, 200, 188, 150, 140, 138, 128 }, BackR = 40, BackG = 60, BackB = 40,
                Palette = new byte[] { 226, 216, 196, 180, 96, 64, 90, 110, 140, 90, 150, 60, 240, 240, 236, 80, 60, 44 } },
            new TankStyle { Name = "Red rock", Cost = 150f, Description = "Rust-red earth, sage scrub, warm sand and red sandstone.",
                Ground = new byte[] { 150, 72, 42, 128, 136, 92, 220, 180, 130, 160, 70, 48 }, BackR = 110, BackG = 62, BackB = 40,
                Palette = new byte[] { 168, 132, 98, 210, 160, 120, 60, 150, 150, 130, 140, 95, 160, 60, 40, 236, 226, 206 } },
            new TankStyle { Name = "Savanna", Cost = 150f, Description = "Ochre earth, dry golden grass, pale sand and weathered stone.",
                Ground = new byte[] { 140, 96, 56, 168, 150, 72, 222, 196, 146, 126, 110, 92 }, BackR = 96, BackG = 74, BackB = 46,
                Palette = new byte[] { 196, 140, 60, 170, 90, 60, 200, 170, 110, 60, 44, 34, 236, 230, 214, 60, 90, 140 } },
            // The grounds that came with the new biomes (see Biomes).
            new TankStyle { Name = "Cloud forest", Cost = 200f, Description = "Black leaf mould, blue-green moss, pale clay and wet grey rock, in the mist.",
                Ground = new byte[] { 46, 40, 34, 58, 112, 72, 176, 172, 158, 96, 106, 104 }, BackR = 58, BackG = 74, BackB = 74,
                Palette = new byte[] { 60, 110, 80, 110, 90, 66, 196, 90, 130, 226, 190, 90, 150, 160, 158, 236, 238, 232 } },
            new TankStyle { Name = "Mangrove", Cost = 200f, Description = "Dark tidal mud, olive moss, grey silt and barnacled stone.",
                Ground = new byte[] { 62, 50, 40, 92, 116, 44, 138, 128, 110, 100, 96, 88 }, BackR = 30, BackG = 44, BackB = 38,
                Palette = new byte[] { 104, 74, 50, 70, 100, 50, 178, 84, 50, 66, 110, 116, 150, 140, 120, 230, 222, 196 } },
            new TankStyle { Name = "Snowy peaks", Cost = 200f, Description = "Dark peat, cool green moss, white snow and slate-blue rock.",
                Ground = new byte[] { 70, 60, 52, 82, 116, 70, 234, 240, 246, 104, 112, 124 }, BackR = 74, BackG = 90, BackB = 108,
                Palette = new byte[] { 238, 242, 248, 110, 120, 134, 130, 84, 54, 176, 50, 44, 60, 90, 70, 90, 140, 180 } },
            new TankStyle { Name = "Cavern", Cost = 200f, Description = "Dark clay, bright green moss, pale limestone and black rock.",
                Ground = new byte[] { 58, 50, 50, 56, 168, 116, 164, 156, 144, 66, 64, 74 }, BackR = 10, BackG = 11, BackB = 16,
                Palette = new byte[] { 80, 76, 88, 170, 160, 146, 60, 180, 130, 90, 120, 210, 170, 90, 190, 236, 206, 120 } },
        };

        /// <summary>Style numbers the theme sets and the biomes use.</summary>
        public const int RainforestStyle = 1, DesertStyle = 2, RiverbankStyle = 3, ZenStyle = 6, MeadowStyle = 7, RedRockStyle = 8, SavannaStyle = 9,
            CloudForestStyle = 10, MangroveStyle = 11, SnowyPeaksStyle = 12, CavernStyle = 13;

        /// <summary>The first style added with the theme sets (version 53): older saves only hold 0 to 5.</summary>
        public const int FirstThemeStyle = 6;

        /// <summary>The first style added with the new biomes (version 74): older saves only hold 0 to 9.</summary>
        public const int FirstBiomeStyle = CloudForestStyle;

        /// <summary>The tables the tank can stand on. Never reorder: saves store the number. Add new ones to the end.</summary>
        public static readonly TankTable[] Tables =
        {
            new TankTable { Name = "Basic table", Cost = 0f, Description = "A plain wooden table. It gets longer, with more legs, as the tank grows." },
            new TankTable { Name = "Aquarium cabinet", Cost = 150f, Description = "A closed dark wood cabinet with doors, steel handles and a little blue filter light." },
            new TankTable { Name = "Rustic log table", Cost = 150f, Description = "Thick rough planks on legs cut from whole logs, bark and all." },
            // Room upgrades, tables 2.
            new TankTable { Name = "Modern white table", Cost = 200f, Description = "A glossy white slab on thin black steel legs, with a shelf underneath." },
            new TankTable { Name = "Stack of books", Cost = 120f, Description = "A board laid across piles of old books. Very scholarly." },
            // Mastery rewards: one per school, unlocked for good by taking that school's keystone.
            new TankTable { Name = "Museum plinth", Keystone = TankBuild.StarFrog, Description = "A marble plinth with a stepped base and a brass plaque. For a tank worth showing off." },
            new TankTable { Name = "Lab bench", Keystone = TankBuild.WildGenes, Description = "A black-topped bench with steel drawers and a rack of glowing test tubes." },
            new TankTable { Name = "Tree stump", Keystone = TankBuild.SelfFeeding, Description = "A thick slab on mossy old stumps with their roots still on." },
            new TankTable { Name = "Arcade cabinet", Keystone = TankBuild.PartyTank, Description = "Joysticks, glowing buttons and coin slots. Insert frog to play." },
            new TankTable { Name = "Gear stand", Keystone = TankBuild.LightsOut, Description = "A brass top on an iron frame, with big gears on both sides." },
            new TankTable { Name = "Frog statue", Keystone = TankBuild.OpenLid, Description = "Stone frogs hold up the tank. Their eyes glow. Nobody knows why." },
            // More rooms and tables (save version 76).
            new TankTable { Name = "Potting bench", Cost = 140f, Description = "A slatted garden bench with clay pots, seedlings and a watering can on the shelf." },
            new TankTable { Name = "Travel trunks", Cost = 180f, Description = "Old trunks piled up, with brass corners and stickers from far-off ponds." },
            new TankTable { Name = "Treasure barrels", Cost = 200f, Description = "Deck planks on ship's barrels, round an open chest of gold. Do not feed to frogs." },
            new TankTable { Name = "Grand piano", Cost = 350f, Description = "Black lacquer, brass pedals and real rows of keys. Only plays in the key of croak." },
            new TankTable { Name = "Giant toadstools", Cost = 220f, Description = "A mossy slab on spotted toadstools, with little glowing ones round their feet." },
            new TankTable { Name = "Diner counter", Cost = 250f, Description = "Red padding, chrome, neon and a jukebox. Today's special is crickets." },
        };

        /// <summary>The first reward table: older saves can't hold these.</summary>
        public const int FirstRewardTable = 5;

        /// <summary>The first table of the third set (after the reward tables): saves before version 76 can't hold these.</summary>
        public const int FirstThirdSetTable = 11;

        public static bool IsRewardTable(int table) => table >= 0 && table < Tables.Length && Tables[table].Keystone >= 0;

        /// <summary>What a locked reward table needs, for the Build menu.</summary>
        public static string RewardNeeds(int table)
        {
            var node = TankBuild.All[Tables[table].Keystone];
            return "Unlocked by the " + node.Name + " keystone (" + TankBuild.SchoolOf(node.School).Name + ").";
        }

        /// <summary>
        /// Unlocks for good every reward table whose keystone this tank has taken (money mode), so it
        /// stays after a respec. Returns the newly unlocked tables' names, or null if none.
        /// </summary>
        public static List<string> UnlockRewardTables(World w)
        {
            List<string> names = null;
            for (int t = 0; t < Tables.Length; t++)
            {
                if (Tables[t].Keystone < 0 || (w.Economy.TablesOwned & (1u << t)) != 0 || !w.Build.Has(Tables[t].Keystone)) continue;
                w.Economy.TablesOwned |= 1u << t;
                (names ??= new List<string>()).Add(Tables[t].Name);
            }
            return names;
        }

        /// <summary>Gives the table a finish (see <see cref="TableShapes.Finishes"/>). Free: it is only paint.</summary>
        public static bool SetTableFinish(World w, int finish)
        {
            if (finish < 0 || finish >= TableShapes.Finishes.Length) return false;
            w.TableFinish = (byte)finish;
            return true;
        }

        /// <summary>Puts an add-on on the table top beside the tank, or takes it off (see <see cref="TableShapes.AddOnNames"/>). Free.</summary>
        public static bool SetTableAddOn(World w, int addOn, bool on)
        {
            if (addOn < 0 || addOn >= TableShapes.AddOnCount) return false;
            int bits = on ? w.TableAddOns | (1 << addOn) : w.TableAddOns & ~(1 << addOn);
            w.TableAddOns = (byte)bits;
            return true;
        }

        public static bool TableOwned(World w, int table) =>
            table == 0 || !w.Economy.Enabled || (w.Economy.TablesOwned & (1u << table)) != 0
            || (Tables[table].Keystone >= 0 && w.Build.Has(Tables[table].Keystone));

        /// <summary>Puts the tank on another table, buying it first in money mode if needed.</summary>
        public static bool UseTable(World w, int table, out string why)
        {
            why = "";
            if (table < 0 || table >= Tables.Length) { why = "No such table."; return false; }
            if (!TableOwned(w, table))
            {
                if (IsRewardTable(table)) { why = Tables[table].Name + ": " + RewardNeeds(table); return false; }
                if (!w.Economy.Spend(Tables[table].Cost, "The " + Tables[table].Name.ToLowerInvariant(), out why)) return false;
                w.Economy.TablesOwned |= 1u << table;
            }
            w.Table = (byte)table;
            return true;
        }

        /// <summary>
        /// The back wall choices. Never reorder: saves store the number. Add new ones to the end.
        /// The first follows the style set; the next five are the style sets' own panels (free);
        /// the rest are bought in money mode.
        /// </summary>
        public static readonly BackWallTheme[] BackWalls =
        {
            new BackWallTheme { Name = "Match the style", Kind = -1, Description = "The panel that goes with the style set." },
            new BackWallTheme { Name = "Rock face", Kind = BackWallShapes.RockFace, Description = "Broad lumps of rock broken into ledges." },
            new BackWallTheme { Name = "Cork bark", Kind = BackWallShapes.CorkBark, Description = "Upright slabs of cork bark with moss low down." },
            new BackWallTheme { Name = "Sandstone layers", Kind = BackWallShapes.Sandstone, Description = "Warm layers of sandstone with soft ledges." },
            new BackWallTheme { Name = "River stones", Kind = BackWallShapes.RiverStones, Description = "Rounded river stones packed together." },
            new BackWallTheme { Name = "Lava rock", Kind = BackWallShapes.LavaRock, Description = "Sharp black ridges and deep holes." },
            new BackWallTheme { Name = "Jungle roots", Kind = BackWallShapes.JungleRoots, Cost = 120f, Description = "Mossy roots hanging down over dark earth." },
            new BackWallTheme { Name = "Temple ruins", Kind = BackWallShapes.TempleRuins, Cost = 150f, Description = "Old stone blocks and pillars, with a carved frog face." },
            new BackWallTheme { Name = "Mushroom cave", Kind = BackWallShapes.MushroomCave, Cost = 150f, Description = "A dark cave wall with glowing mushrooms." },
            new BackWallTheme { Name = "Waterfall rock", Kind = BackWallShapes.WaterfallRock, Cost = 150f, Description = "Rock with waterfalls running down worn channels." },
            // Realistic pictures on a raised panel (save version 77).
            new BackWallTheme { Name = "Sunken ship", Kind = BackWallShapes.SunkenShip, Cost = 200f, Description = "An old wooden wreck on the sea floor, with sunlight falling through the water." },
            new BackWallTheme { Name = "City skyline", Kind = BackWallShapes.CitySkyline, Cost = 180f, Description = "Towers across a river at dusk. Their windows glow at night." },
            new BackWallTheme { Name = "Outer space", Kind = BackWallShapes.OuterSpace, Cost = 200f, Description = "A ringed planet, a blue world and the Milky Way, seen from the surface of a moon." },
        };

        /// <summary>The first picture (sunken ship): saves before version 77 can't hold these.</summary>
        public const int FirstPictureBackWall = 10;

        /// <summary>The back wall's height choices, in percent of the glass.</summary>
        public const int MinBackWallHeight = 40, MaxBackWallHeight = 100;

        /// <summary>The panel kind the tank's back wall (its first section) shows now.</summary>
        public static int BackWallKind(World w) => BackWallKind(w, 0);

        /// <summary>The panel kind a back wall section shows now.</summary>
        public static int BackWallKind(World w, int section)
        {
            byte choice = w.SectionWalls[Math.Max(0, Math.Min(MaxWallSections - 1, section))];
            var theme = BackWalls[choice < BackWalls.Length ? choice : 0];
            return theme.Kind >= 0 ? theme.Kind : BackWallShapes.ForStyle(w.Style);
        }

        /// <summary>The most sections a back wall can be split into.</summary>
        public const int MaxWallSections = 4;
        /// <summary>What splitting the back wall into sections costs in money mode (once; then any number from 1 to 4).</summary>
        public const float WallSectionsCost = 250f;

        public static bool WallSectionsOwned(World w) => !w.Economy.Enabled || w.Economy.WallSectionsOwned;

        /// <summary>How many sections the back wall has now (1 to <see cref="MaxWallSections"/>).</summary>
        public static int SectionCount(World w) => Math.Max(1, Math.Min(MaxWallSections, (int)w.BackWallSections));

        /// <summary>
        /// Splits the back wall into <paramref name="count"/> sections of equal width (1 joins it back into
        /// one), buying sections first in money mode. A new section starts as a copy of the one to its
        /// left, so nothing changes until a theme or height is picked for it.
        /// </summary>
        public static bool SetWallSections(World w, int count, out string why)
        {
            why = "";
            if (count < 1 || count > MaxWallSections) { why = "A back wall has 1 to " + MaxWallSections + " sections."; return false; }
            if (count > 1 && !WallSectionsOwned(w))
            {
                if (!w.Economy.Spend(WallSectionsCost, "Back wall sections", out why)) return false;
                w.Economy.WallSectionsOwned = true;
            }
            for (int i = SectionCount(w); i < count; i++)
            {
                w.SectionWalls[i] = w.SectionWalls[i - 1];
                w.SectionHeights[i] = w.SectionHeights[i - 1];
            }
            w.BackWallSections = (byte)count;
            return true;
        }

        /// <summary>Side wall bits (see <see cref="World.SideWalls"/>).</summary>
        public const byte SideWallLeft = 1, SideWallRight = 2, SideWallBoth = 3;
        /// <summary>What side walls cost in money mode, once (then any side, or both).</summary>
        public const float SideWallsCost = 150f;
        /// <summary>The side wall choices for the menus, in bit order (0 none, 1 left, 2 right, 3 both).</summary>
        public static readonly string[] SideWallNames = { "None", "Left", "Right", "Both" };

        public static bool SideWallsOwned(World w) => !w.Economy.Enabled || w.Economy.SideWallsOwned;

        /// <summary>Puts wall panels behind the side glasses (0 none, 1 left, 2 right, 3 both), buying them first in money mode if needed.</summary>
        public static bool SetSideWalls(World w, int sides, out string why)
        {
            why = "";
            if (sides < 0 || sides > SideWallBoth) { why = "No such side wall choice."; return false; }
            if (sides != 0 && !SideWallsOwned(w))
            {
                if (!w.Economy.Spend(SideWallsCost, "Side walls", out why)) return false;
                w.Economy.SideWallsOwned = true;
            }
            w.SideWalls = (byte)sides;
            return true;
        }

        /// <summary>The front glass choices for the menus (see <see cref="World.Bowfront"/>).</summary>
        public static readonly string[] BowNames = { "Flat", "Bowfront", "Deep bow" };
        /// <summary>What curved front glass costs in money mode, once (then either curve).</summary>
        public const float BowfrontCost = 300f;

        public static bool BowfrontOwned(World w) => !w.Economy.Enabled || w.Economy.BowfrontOwned;

        /// <summary>Curves the front glass (0 flat, 1 bowfront, 2 deep bow), buying it first in money mode if needed.</summary>
        public static bool SetBowfront(World w, int bow, out string why)
        {
            why = "";
            if (bow < 0 || bow >= BowNames.Length) { why = "No such front glass."; return false; }
            if (bow != 0 && !BowfrontOwned(w))
            {
                if (!w.Economy.Spend(BowfrontCost, "Bowfront glass", out why)) return false;
                w.Economy.BowfrontOwned = true;
            }
            w.Bowfront = (byte)bow;
            return true;
        }

        /// <summary>The tank shapes for the menus (see <see cref="World.Round"/>).</summary>
        public static readonly string[] ShapeNames = { "Rectangle", "Round" };
        /// <summary>What a round tank costs in money mode, once (then the tank can change back and forth, at every size).</summary>
        public const float RoundCost = 600f;

        public static bool RoundOwned(World w) => !w.Economy.Enabled || w.Economy.RoundOwned;

        /// <summary>
        /// Makes the tank round, or a rectangle again, at the size it is now (see <see cref="TankSize.Radius"/>),
        /// buying the round glass first in money mode if needed. False (and why) if pieces near the glass
        /// would not fit, or there is not enough money; nothing changes then.
        /// </summary>
        public static bool SetRound(World w, bool round, out string why)
        {
            why = "";
            if (round == w.Round) return true;
            if (round && !RoundOwned(w) && !w.Economy.CanAfford(RoundCost)) return w.Economy.Spend(RoundCost, "A round tank", out why);
            var size = Sizes[SizeIndex(w)];
            if (!w.Reshape(round ? size.Radius : size.HalfX, round ? size.Radius : size.HalfZ, round, out why)) return false;
            if (round && !RoundOwned(w))
            {
                w.Economy.Spend(RoundCost, "A round tank", out _);
                w.Economy.RoundOwned = true;
            }
            return true;
        }

        /// <summary>The glass height choices for the menus (see <see cref="World.Glass"/>), and how tall each is in units.</summary>
        public static readonly string[] GlassNames = { "Normal", "Tall", "Extra tall" };
        public static readonly float[] GlassHeights = { 5.2f, 7.8f, 10.4f };
        /// <summary>What tall glass costs in money mode, once (then either height).</summary>
        public const float TallGlassCost = 350f;

        public static bool TallGlassOwned(World w) => !w.Economy.Enabled || w.Economy.TallGlassOwned;

        /// <summary>The height of the tank's glass above the bottom of the tank.</summary>
        public static float GlassHeight(World w) => GlassHeights[w.Glass < GlassHeights.Length ? w.Glass : 0];

        /// <summary>Changes how tall the glass is (0 normal, 1 tall, 2 extra tall), buying tall glass first in money mode if needed.</summary>
        public static bool SetGlass(World w, int glass, out string why)
        {
            why = "";
            if (glass < 0 || glass >= GlassNames.Length) { why = "No such glass."; return false; }
            if (glass != 0 && !TallGlassOwned(w))
            {
                if (!w.Economy.Spend(TallGlassCost, "Tall glass", out why)) return false;
                w.Economy.TallGlassOwned = true;
            }
            w.Glass = (byte)glass;
            return true;
        }

        /// <summary>How likely a climb out of the tank is compared to normal glass: taller glass is harder to get over.</summary>
        public static float ClimbOutFactor(World w) => w.Glass == 0 ? 1f : w.Glass == 1 ? 0.5f : 0.25f;

        /// <summary>How much climbing frogs enjoy a perch compared to a normal tank: more with room above their heads.</summary>
        public static float PerchFactor(World w) => w.Glass == 0 ? 1f : w.Glass == 1 ? 1.25f : 1.5f;

        /// <summary>The back wall section a side wall matches: the left-most for the left side, the right-most for the right.</summary>
        public static int SideWallSection(World w, bool right) => right ? SectionCount(w) - 1 : 0;

        /// <summary>What the wall brush (sculpting the back wall) costs in money mode, once.</summary>
        public const float WallSculptCost = 200f;

        public static bool WallSculptOwned(World w) => !w.Economy.Enabled || w.Economy.WallSculptOwned;

        /// <summary>Buys the wall brush in money mode (free in the sandbox, and once bought). Returns false and why if there is not enough money.</summary>
        public static bool BuyWallSculpt(World w, out string why)
        {
            why = "";
            if (WallSculptOwned(w)) return true;
            if (!w.Economy.Spend(WallSculptCost, "The wall brush", out why)) return false;
            w.Economy.WallSculptOwned = true;
            return true;
        }

        /// <summary>What a section is called in the menus ("Left", "Middle", "Right"...), for a wall of <paramref name="count"/> sections.</summary>
        public static string SectionName(int count, int section)
        {
            switch (count)
            {
                case 2: return section == 0 ? "Left" : "Right";
                case 3: return section == 0 ? "Left" : section == 1 ? "Middle" : "Right";
                case 4: return section == 0 ? "Far left" : section == 1 ? "Left middle" : section == 2 ? "Right middle" : "Far right";
                default: return "Whole wall";
            }
        }

        /// <summary>
        /// Where a section sits along a back wall <paramref name="width"/> wide: its middle (0 is the
        /// middle of the wall) and its width. Sections are equal, side by side, left to right.
        /// </summary>
        public static void SectionSpan(int count, int section, float width, out float middle, out float sectionWidth)
        {
            count = Math.Max(1, Math.Min(MaxWallSections, count));
            sectionWidth = width / count;
            middle = -width * 0.5f + sectionWidth * (section + 0.5f);
        }

        public static bool BackWallOwned(World w, int theme) =>
            theme >= 0 && theme < BackWalls.Length && (BackWalls[theme].Cost <= 0f || !w.Economy.Enabled || (w.Economy.BackWallsOwned & (1u << theme)) != 0);

        /// <summary>Changes the back wall (its first section), buying it first in money mode if needed.</summary>
        public static bool UseBackWall(World w, int theme, out string why) => UseBackWall(w, 0, theme, out why);

        /// <summary>Changes one section of the back wall, buying the theme first in money mode if needed.</summary>
        public static bool UseBackWall(World w, int section, int theme, out string why)
        {
            why = "";
            if (theme < 0 || theme >= BackWalls.Length) { why = "No such back wall."; return false; }
            if (section < 0 || section >= MaxWallSections) { why = "No such section of the back wall."; return false; }
            if (!BackWallOwned(w, theme))
            {
                if (!w.Economy.Spend(BackWalls[theme].Cost, "The " + BackWalls[theme].Name.ToLowerInvariant() + " back wall", out why)) return false;
                w.Economy.BackWallsOwned |= 1u << theme;
            }
            w.SectionWalls[section] = (byte)theme;
            return true;
        }

        /// <summary>What deep relief for the back wall costs in money mode (once; then it can be switched on and off).</summary>
        public const float DeepReliefCost = 200f;

        public static bool DeepReliefOwned(World w) => !w.Economy.Enabled || w.Economy.DeepReliefOwned;

        /// <summary>Switches deep relief on or off, buying it first in money mode if needed.</summary>
        public static bool UseDeepRelief(World w, bool on, out string why)
        {
            why = "";
            if (on && !DeepReliefOwned(w))
            {
                if (!w.Economy.Spend(DeepReliefCost, "Deep relief for the back wall", out why)) return false;
                w.Economy.DeepReliefOwned = true;
            }
            w.BackWallDeep = on;
            return true;
        }

        /// <summary>What the living wall (plants growing on the back wall) costs in money mode, once.</summary>
        public const float LivingWallCost = 300f;

        public static bool LivingWallOwned(World w) => !w.Economy.Enabled || w.Economy.LivingWallOwned;

        /// <summary>Switches the living wall on or off, buying it first in money mode if needed.</summary>
        public static bool UseLivingWall(World w, bool on, out string why)
        {
            why = "";
            if (on && !LivingWallOwned(w))
            {
                if (!w.Economy.Spend(LivingWallCost, "A living back wall", out why)) return false;
                w.Economy.LivingWallOwned = true;
            }
            w.BackWallLiving = on;
            return true;
        }

        /// <summary>Sets how tall the back wall is, in percent of the glass (rounded to tens, 40 to 100).</summary>
        public static void SetBackWallHeight(World w, int percent) => SetBackWallHeight(w, 0, percent);

        /// <summary>Sets how tall one section of the back wall is, in percent of the glass (rounded to tens, 40 to 100).</summary>
        public static void SetBackWallHeight(World w, int section, int percent)
        {
            if (section < 0 || section >= MaxWallSections) return;
            percent = (int)Math.Round(percent / 10.0) * 10;
            w.SectionHeights[section] = (byte)Math.Max(MinBackWallHeight, Math.Min(MaxBackWallHeight, percent));
        }

        /// <summary>The biggest listed size the tank already is (0 for smaller tanks).</summary>
        public static int SizeIndex(World w)
        {
            int best = 0;
            for (int k = 0; k < Sizes.Length; k++)
                if (w.Round ? w.HalfSizeX >= Sizes[k].Radius - 1e-3f : w.HalfSizeX >= Sizes[k].HalfX - 1e-3f && w.HalfSizeZ >= Sizes[k].HalfZ - 1e-3f) best = k;
            return best;
        }

        /// <summary>The next bigger size, or null if the tank is already the biggest.</summary>
        public static TankSize NextSize(World w)
        {
            foreach (var s in Sizes)
                if (w.Round ? s.Radius > w.HalfSizeX + 1e-3f : s.HalfX > w.HalfSizeX + 1e-3f && s.HalfZ > w.HalfSizeZ + 1e-3f) return s;
            return null;
        }

        /// <summary>
        /// Upgrades the tank to the next size, paying in money mode. The old tank sits in the middle of
        /// the new one, so nothing moves; the new ground around it is flat soil. Returns false and why
        /// if it is already the biggest or there is not enough money.
        /// </summary>
        public static bool Upgrade(World w, out string why)
        {
            why = "";
            var next = NextSize(w);
            if (next == null) { why = "This is already the biggest tank."; return false; }
            if (!w.Economy.Spend(next.Cost, "A " + next.Name.ToLowerInvariant() + " tank", out why)) return false;
            if (w.Round) w.ResizeTank(next.Radius, next.Radius);
            else w.ResizeTank(next.HalfX, next.HalfZ);
            return true;
        }

        public static bool StyleOwned(World w, int style) =>
            style == 0 || !w.Economy.Enabled || (w.Economy.StylesOwned & (1u << style)) != 0;

        /// <summary>Switches to a style set, buying it first in money mode if needed.</summary>
        public static bool UseStyle(World w, int style, out string why)
        {
            why = "";
            if (style < 0 || style >= Styles.Length) { why = "No such style."; return false; }
            if (!StyleOwned(w, style))
            {
                if (!w.Economy.Spend(Styles[style].Cost, "The " + Styles[style].Name + " style", out why)) return false;
                w.Economy.StylesOwned |= 1u << style;
            }
            w.Style = (byte)style;
            return true;
        }
    }
}
