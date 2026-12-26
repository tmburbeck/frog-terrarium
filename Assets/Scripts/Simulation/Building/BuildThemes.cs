using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>One theme in the Build menu: a name and the pieces that go together.</summary>
    public sealed class BuildTheme
    {
        public string Name;
        public PartKind[] Parts;
        /// <summary>True for the landmark sets, which the menu lists under their own heading.</summary>
        public bool Landmark;
    }

    /// <summary>
    /// How the Build menu sorts its pieces: everyday themes first (nature, walls, lights, games...), then
    /// one theme per landmark set (see <see cref="ThemeSets"/>). Every piece the player can build is in
    /// exactly one theme. Nothing here is saved, so themes can be renamed and reordered freely.
    /// </summary>
    public static class BuildThemes
    {
        public static readonly BuildTheme[] All = Make();

        private static BuildTheme[] Make()
        {
            var list = new List<BuildTheme>
            {
                new BuildTheme { Name = "Rocks, logs & hides", Parts = new[] {
                    PartKind.Rock, PartKind.Log, PartKind.Branch, PartKind.CorkBark, PartKind.Hide } },
                new BuildTheme { Name = "Plants & food", Parts = new[] {
                    PartKind.Plant, PartKind.Fern, PartKind.MossPad, PartKind.Vine, PartKind.LeafLitter, PartKind.FruitDish } },
                new BuildTheme { Name = "Walls & bricks", Parts = new[] {
                    PartKind.Wall, PartKind.TallWall, PartKind.RetainingWall, PartKind.ArchedWall, PartKind.RuinedWall,
                    PartKind.Brick, PartKind.Slab, PartKind.Pillar, PartKind.Column } },
                new BuildTheme { Name = "Decks & buildings", Parts = new[] {
                    PartKind.Platform, PartKind.Ramp, PartKind.Steps, PartKind.Roof, PartKind.Bridge, PartKind.RopeBridge, PartKind.Archway,
                    PartKind.Well, PartKind.Gazebo, PartKind.Tower } },
                new BuildTheme { Name = "Paths & fences", Parts = new[] {
                    PartKind.SteppingStones, PartKind.GravelPath, PartKind.PavedPath, PartKind.Boardwalk,
                    PartKind.PicketFence, PartKind.RailFence, PartKind.WattleFence, PartKind.BambooFence, PartKind.IronFence, PartKind.Hedge, PartKind.Gate } },
                new BuildTheme { Name = "Lights", Parts = new[] {
                    PartKind.LampPost, PartKind.PathLight, PartKind.StringLights, PartKind.MushroomLamp } },
                new BuildTheme { Name = "Playground", Parts = new[] {
                    PartKind.Slide, PartKind.SpiralStairs, PartKind.AirTunnel, PartKind.Elevator, PartKind.Teleporter } },
                new BuildTheme { Name = "Frog band", Parts = new[] {
                    PartKind.Stage, PartKind.Microphone, PartKind.Guitar, PartKind.BassGuitar, PartKind.DrumKit } },
                new BuildTheme { Name = "Games & racing", Parts = new[] {
                    PartKind.AirHockey, PartKind.Foosball, PartKind.PingPong, PartKind.CupPong, PartKind.SkeeBall, PartKind.RaceFlag } },
                new BuildTheme { Name = "On the back wall", Parts = new[] {
                    PartKind.WallLedge, PartKind.VineNet, PartKind.WallPlanter, PartKind.WallWaterfall, PartKind.WallCave,
                    PartKind.BaskingRock, PartKind.CricketColony } },
                new BuildTheme { Name = "Expedition finds", Parts = new[] {
                    PartKind.Bromeliad, PartKind.PitcherPlant, PartKind.BeachOrchid, PartKind.LivingStones, PartKind.GlowFungus,
                    PartKind.Amber, PartKind.DesertRose, PartKind.Ammonite, PartKind.ClamShell, PartKind.Geode } },
            };
            foreach (var set in ThemeSets.All) list.Add(new BuildTheme { Name = set.Name, Parts = set.Parts, Landmark = true });
            return list.ToArray();
        }

        /// <summary>The theme a piece is in, or -1 for the ones only frogs make.</summary>
        public static int Of(PartKind kind)
        {
            for (int t = 0; t < All.Length; t++)
                if (Array.IndexOf(All[t].Parts, kind) >= 0) return t;
            return -1;
        }

        /// <summary>How many of a theme's pieces the tank has unlocked.</summary>
        public static int UnlockedIn(World w, int theme)
        {
            int n = 0;
            foreach (var kind in All[theme].Parts) if (w.Economy.PartUnlocked(kind)) n++;
            return n;
        }

        /// <summary>
        /// The pieces that fit what the player typed, best first: those with it in their name, then those
        /// with it in their theme's name or description. With several words, all of them must fit.
        /// </summary>
        public static List<PartKind> Find(string typed)
        {
            var named = new List<PartKind>();
            var words = (typed ?? "").ToLowerInvariant().Split(new[] { ' ', '-', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return named;
            // "bridges" should find a bridge too.
            for (int k = 0; k < words.Length; k++)
                if (words[k].Length > 3 && words[k].EndsWith("s", StringComparison.Ordinal)) words[k] = words[k].Substring(0, words[k].Length - 1);
            var others = new List<PartKind>();
            foreach (var theme in All)
                foreach (var kind in theme.Parts)
                {
                    var info = Parts.Info(kind);
                    string name = info.Name.ToLowerInvariant();
                    string about = (" " + name + " " + theme.Name + " " + info.Description).ToLowerInvariant().Replace('-', ' ');
                    if (Array.TrueForAll(words, x => name.Contains(x))) named.Add(kind);
                    else if (Array.TrueForAll(words, x => x.Length > 2 && about.Contains(" " + x))) others.Add(kind);
                }
            named.AddRange(others);
            return named;
        }
    }
}
