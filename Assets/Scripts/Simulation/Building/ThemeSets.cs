using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// One themed landmark set (the pyramids, the Japanese garden, the frontier town...): its pieces,
    /// the research that unlocks them, and the ground and back wall that go with it.
    /// </summary>
    public sealed class ThemeSet
    {
        public string Name;
        /// <summary>Where a frog is when it is at one of these pieces: "in the Japanese garden".</summary>
        public string Place;
        public Research Research;
        public PartKind[] Parts;
        /// <summary>The style set (ground colours) that goes with it (see <see cref="TankLooks.Styles"/>).</summary>
        public int Style;
        /// <summary>The back wall that goes with it (see <see cref="TankLooks.BackWalls"/>).</summary>
        public int BackWall;
        /// <summary>What the music leans toward when the tank is full of it, in plain words.</summary>
        public string Music;
    }

    /// <summary>
    /// Themed landmarks part 14: theme sets. Each landmark set comes with a matching ground and back
    /// wall, put on in one click (bought in money mode if not owned yet), and the background music
    /// leans toward whichever set has the most pieces in the tank. Daily requests can ask for a
    /// corner of a set, and a photo of a frog at a landmark fills that set's postcard page in the
    /// photo journal.
    /// </summary>
    public static class ThemeSets
    {
        // Back wall choices (see TankLooks.BackWalls).
        private const int RockFace = 1, Sandstone = 3, RiverStones = 4, JungleRoots = 6, TempleRuins = 7;

        /// <summary>The sets, in the order they were added. Never reorder: requests save the number.</summary>
        public static readonly ThemeSet[] All =
        {
            new ThemeSet { Name = "Ancient wonders", Place = "among the ancient wonders", Research = Research.AncientWonders, Style = TankLooks.DesertStyle, BackWall = TempleRuins,
                Music = "flutes and hand drums in an old desert mode",
                Parts = new[] { PartKind.Pyramid, PartKind.Obelisk, PartKind.FrogSphinx, PartKind.SteppedTemple, PartKind.BallCourt } },
            new ThemeSet { Name = "Japanese garden", Place = "in the Japanese garden", Research = Research.JapaneseGarden, Style = TankLooks.ZenStyle, BackWall = RiverStones,
                Music = "flute and plucked strings on a five-note scale",
                Parts = new[] { PartKind.Pagoda, PartKind.ToriiGate, PartKind.MoonBridge, PartKind.StoneLantern, PartKind.TeaHouse } },
            new ThemeSet { Name = "Chinese garden", Place = "in the Chinese garden", Research = Research.ChineseGarden, Style = TankLooks.ZenStyle, BackWall = RockFace,
                Music = "flute, harp and bells on a five-note scale",
                Parts = new[] { PartKind.Pavilion, PartKind.MoonGate, PartKind.ZigzagBridge, PartKind.GreatWall, PartKind.Watchtower } },
            new ThemeSet { Name = "Old churches", Place = "by the old churches", Research = Research.OldChurches, Style = TankLooks.MeadowStyle, BackWall = TempleRuins,
                Music = "strings, cello and bells in an old church mode",
                Parts = new[] { PartKind.GothicChapel, PartKind.OnionChurch, PartKind.BellTower, PartKind.Cloister } },
            new ThemeSet { Name = "Famous landmarks", Place = "among the famous landmarks", Research = Research.FamousLandmarks, Style = TankLooks.MeadowStyle, BackWall = Sandstone,
                Music = "clarinet and pizzicato, like a grand tour",
                Parts = new[] { PartKind.LeaningTower, PartKind.LatticeTower, PartKind.ClockTower, PartKind.StandingStones, PartKind.ArenaRuin } },
            new ThemeSet { Name = "Nordic lands", Place = "in the Nordic lands", Research = Research.NordicLands, Style = TankLooks.RiverbankStyle, BackWall = RockFace,
                Music = "flute, harp and cello in a northern folk mode",
                Parts = new[] { PartKind.StaveChurch, PartKind.Longhouse, PartKind.Longship, PartKind.RuneStone, PartKind.FishingCabin } },
            new ThemeSet { Name = "Middle East & North Africa", Place = "in the old city", Research = Research.MiddleEast, Style = TankLooks.DesertStyle, BackWall = Sandstone,
                Music = "clarinet, plucked guitar and hand drums in an old desert mode",
                Parts = new[] { PartKind.DomedPalace, PartKind.Minaret, PartKind.CourtyardFountain, PartKind.SoukStall, PartKind.DesertTent, PartKind.Windcatcher } },
            new ThemeSet { Name = "Mexico & Latin America", Place = "in the plaza", Research = Research.LatinAmerica, Style = TankLooks.RedRockStyle, BackWall = Sandstone,
                Music = "guitar, marimba and shaker",
                Parts = new[] { PartKind.MissionChurch, PartKind.Hacienda, PartKind.PapelPicado, PartKind.AndeanTerraces } },
            new ThemeSet { Name = "Africa", Place = "on the savanna", Research = Research.Africa, Style = TankLooks.SavannaStyle, BackWall = RockFace,
                Music = "kalimba, marimba and hand drums",
                Parts = new[] { PartKind.StoneEnclosure, PartKind.ThatchedHut, PartKind.PaintedWall, PartKind.BaobabTreeHouse } },
            new ThemeSet { Name = "South & Southeast Asia", Place = "by the temple", Research = Research.SouthAsia, Style = TankLooks.RainforestStyle, BackWall = JungleRoots,
                Music = "flute and harp over a drone, with hand drums",
                Parts = new[] { PartKind.ChhatriPalace, PartKind.Stepwell, PartKind.StiltHouse, PartKind.TempleTower } },
            new ThemeSet { Name = "Europe & the Pacific", Place = "on a grand tour", Research = Research.EuropePacific, Style = TankLooks.MeadowStyle, BackWall = RiverStones,
                Music = "clarinet, harp and pizzicato",
                Parts = new[] { PartKind.DutchWindmill, PartKind.SwissChalet, PartKind.GreekChapel, PartKind.VenetianBridge, PartKind.MoaiHeads, PartKind.OverwaterHut } },
            new ThemeSet { Name = "Frontier town", Place = "in the frontier town", Research = Research.FrontierTown, Style = TankLooks.RedRockStyle, BackWall = Sandstone,
                Music = "a jaunty saloon piano and double bass",
                Parts = new[] { PartKind.Saloon, PartKind.GeneralStore, PartKind.WaterTower, PartKind.HitchingRail, PartKind.FrontierChapel } },
            new ThemeSet { Name = "The open range", Place = "out on the open range", Research = Research.OpenRange, Style = TankLooks.RedRockStyle, BackWall = RockFace,
                Music = "campfire guitar and clip-clopping wood blocks",
                Parts = new[] { PartKind.Saguaro, PartKind.Tumbleweeds, PartKind.CoveredWagon, PartKind.MineEntrance, PartKind.WindPump, PartKind.LogCabin, PartKind.Campfire } },
        };

        public static int Count => All.Length;

        /// <summary>How many pieces of one set the tank needs before the music leans toward it.</summary>
        public const int MusicPieces = 3;

        /// <summary>How close (metres, past a piece's edge) a frog must be to count as at a landmark in a photo.</summary>
        public const float PhotoReach = 0.3f;

        /// <summary>The set a part belongs to, or -1 if it is in none.</summary>
        public static int Of(PartKind kind)
        {
            for (int s = 0; s < All.Length; s++)
                if (Array.IndexOf(All[s].Parts, kind) >= 0) return s;
            return -1;
        }

        /// <summary>How many pieces of a set are in the tank.</summary>
        public static int CountIn(World w, int set)
        {
            if (set < 0 || set >= All.Length) return 0;
            int n = 0;
            foreach (var p in w.Parts.All) if (Array.IndexOf(All[set].Parts, p.Kind) >= 0) n++;
            return n;
        }

        /// <summary>The set with the most pieces in the tank (at least <see cref="MusicPieces"/>), or -1. Ties go to the earlier set.</summary>
        public static int Dominant(World w)
        {
            if (w.Parts.Count < MusicPieces) return -1;
            var counts = new int[All.Length];
            foreach (var p in w.Parts.All)
            {
                int s = Of(p.Kind);
                if (s >= 0) counts[s]++;
            }
            int best = -1;
            for (int s = 0; s < counts.Length; s++)
                if (counts[s] >= MusicPieces && (best < 0 || counts[s] > counts[best])) best = s;
            return best;
        }

        /// <summary>The set of the landmark a frog at (x, z) is on or right next to, or -1. A piece it is riding wins.</summary>
        public static int SetAt(World w, float x, float z, int ridingPart)
        {
            if (ridingPart != 0)
            {
                var rp = w.Parts.Find(ridingPart);
                if (rp != null && Of(rp.Kind) >= 0) return Of(rp.Kind);
            }
            foreach (var p in w.Parts.All)
            {
                int s = Of(p.Kind);
                if (s >= 0 && Parts.Contains(p, x, z, PhotoReach)) return s;
            }
            return -1;
        }

        /// <summary>What it costs to put on a set's ground and back wall now (the parts not owned yet).</summary>
        public static float Cost(World w, int set)
        {
            if (set < 0 || set >= All.Length || !w.Economy.Enabled) return 0f;
            var t = All[set];
            float cost = 0f;
            if (!TankLooks.StyleOwned(w, t.Style)) cost += TankLooks.Styles[t.Style].Cost;
            if (!TankLooks.BackWallOwned(w, t.BackWall)) cost += TankLooks.BackWalls[t.BackWall].Cost;
            return cost;
        }

        /// <summary>True if the tank already wears a set's ground and back wall (every section).</summary>
        public static bool IsOn(World w, int set)
        {
            if (set < 0 || set >= All.Length) return false;
            var t = All[set];
            if (w.Style != t.Style) return false;
            for (int k = 0; k < TankLooks.SectionCount(w); k++) if (w.SectionWalls[k] != t.BackWall) return false;
            return true;
        }

        /// <summary>
        /// Puts on a set's ground and back wall (every section of it) in one go, buying what isn't owned
        /// yet in money mode. Nothing changes if it can't be afforded. The landmarks themselves still need
        /// their research.
        /// </summary>
        public static bool Apply(World w, int set, out string why)
        {
            why = "";
            if (set < 0 || set >= All.Length) { why = "No such theme set."; return false; }
            var t = All[set];
            float cost = Cost(w, set);
            if (!w.Economy.CanAfford(cost)) { why = "The " + t.Name + " theme costs " + Economy.Format(cost) + "."; return false; }
            if (!TankLooks.UseStyle(w, t.Style, out why)) return false;
            for (int k = 0; k < TankLooks.MaxWallSections; k++)
                if (!TankLooks.UseBackWall(w, k, t.BackWall, out why)) return false;
            return true;
        }

        /// <summary>The sets whose pieces the tank has unlocked (every set outside money mode).</summary>
        public static List<int> Unlocked(World w)
        {
            var list = new List<int>();
            for (int s = 0; s < All.Length; s++) if (w.Economy.Has(All[s].Research)) list.Add(s);
            return list;
        }
    }
}
