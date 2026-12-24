using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>One step of a mini tutorial: a line of text and the button or panel it points at.</summary>
    public sealed class GuideStep
    {
        /// <summary>The on-screen thing to spotlight (see <see cref="Guides"/> for the names), or "" for none.</summary>
        public string Anchor = "";
        public string Text = "";
    }

    /// <summary>A short tutorial (2 to 4 steps) that shows the first time something unlocks.</summary>
    public sealed class Guide
    {
        public string Id = "";
        public string Title = "";
        public Func<World, bool> When = w => false;
        public GuideStep[] Steps = new GuideStep[0];
    }

    /// <summary>
    /// Beginner guidance (Phase 6, part 4): mini tutorials that show the first time a feature
    /// matters, with a spotlight on the button they talk about. In story mode Mo says them.
    /// Which guides were seen is kept on the player's computer by the game, not in saves.
    ///
    /// Anchors the game knows: money, build, health, frogs, species, mastery, requests, album, culture, factions, language, tech, future, speed, save,
    /// and panel:money, panel:build, panel:mastery, panel:requests, panel:frogs, panel:species, panel:album, panel:culture, panel:factions, panel:language, panel:tech, panel:future.
    /// </summary>
    public static class Guides
    {
        private static GuideStep S(string anchor, string text) => new GuideStep { Anchor = anchor, Text = text };

        public static readonly Guide[] All =
        {
            new Guide
            {
                Id = "orders", Title = "Buyers' orders",
                When = w => w.Economy.Enabled && w.Economy.Contracts.Count > 0,
                Steps = new[]
                {
                    S("money", "A buyer wants some frogs. Orders live in the Money menu."),
                    S("panel:money", "Click a frog that matches the order, then Deliver. Orders pay well and give a research point."),
                },
            },
            new Guide
            {
                Id = "research", Title = "Research",
                When = w => w.Economy.Enabled && w.Economy.ResearchPoints > 0,
                Steps = new[]
                {
                    S("money", "You have a research point to spend. Open Money."),
                    S("panel:money", "Research unlocks new species, building parts, devices and the playground. Pick whatever sounds fun."),
                },
            },
            new Guide
            {
                Id = "requests", Title = "Daily requests",
                When = w => w.Economy.Enabled && w.Requests.CountOpen > 0,
                Steps = new[]
                {
                    S("requests", "Three small requests come every day, from visitors, buyers and friends. They pay a bonus."),
                    S("panel:requests", "Open the Requests tab to see them. Unfinished requests wait for up to three days, and you can swap one for free each day. No pressure."),
                },
            },
            new Guide
            {
                Id = "goals", Title = "The goal board",
                When = w => GoalBoard.Available(w) && w.SimTime > 60.0 && w.Goals.NeedsPick,
                Steps = new[]
                {
                    S("requests", "Not sure what to do next? Goals always has ideas: a quick one, one for today and a long project."),
                    S("panel:requests", "Pick whichever sounds fun, or write your own. There is no time limit, and skipping them costs nothing."),
                },
            },
            new Guide
            {
                Id = "culture", Title = "The frogs' patron",
                When = w => CultureState.Active(w) && w.Culture.Works.Count > 0,
                Steps = new[]
                {
                    S("culture", "The frogs are making art. Each species has its own taste. Open Culture to see it."),
                    S("panel:culture", "Encourage a style, order a piece, dress a frog or hold a fashion show. Click a frog-made piece in the tank to keep it: they copy what you keep."),
                },
            },
            new Guide
            {
                Id = "factions", Title = "Us and them",
                When = w => FactionState.Active(w) && w.Factions.Known.Count > 1,
                Steps = new[]
                {
                    S("factions", "The frogs have taken sides. The stripes on their backs show whose they are: one for a member, two for an elder, three for the leader. Open Factions to meet them."),
                    S("panel:factions", "Press Why? to see what makes two of them friends or enemies. Give them room, put up a fence, or bring them together for talks."),
                },
            },
            new Guide
            {
                Id = "language", Title = "Learning to croak",
                When = w => LanguageState.Active(w) && w.Language.Puzzle != null,
                Steps = new[]
                {
                    S("language", "The frogs are talking. What they say shows above them. Open Language to start learning it."),
                    S("panel:language", "Look at what the frog was doing and pick what the word means. Words you know turn into English above the frogs, and some of them let you talk back."),
                },
            },
            new Guide
            {
                Id = "tech", Title = "Small inventors",
                When = w => TechState.Active(w) && w.Tech.Project != null,
                Steps = new[]
                {
                    S("tech", "The frogs are building something. Open Inventions to see what."),
                    S("panel:tech", "They manage by themselves, but you can pick what comes next, look at a spot and choose it for them, or lend a hand."),
                },
            },
            new Guide
            {
                Id = "future", Title = "What could be",
                When = w => FutureState.Active(w) && (w.Future.Offers.Count > 0 || w.Future.HushFound),
                Steps = new[]
                {
                    S("future", "The frogs share one quiet mind now, and dream of what could be. Open Future."),
                    S("panel:future", "Bring about a vision the dream stone shows, or start a Line: pick a faction and a trait, and it is bred into the family over time."),
                },
            },
            new Guide
            {
                Id = "beyond", Title = "Letting go",
                When = w => BeyondState.Active(w) && w.Beyond.Now == LettingGo.Machines,
                Steps = new[]
                {
                    S("beyond", "This is the last stage. The frogs are letting go of everything: first their machines, then their bodies, then everything known about them. Open Beyond."),
                    S("panel:beyond", "Ask them to wait if you want a last look round, or to go on without a pause. When you've had enough, Begin again gives you the ordinary tank back."),
                },
            },
            new Guide
            {
                Id = "commissions", Title = "Commissions",
                When = w => w.Commissions.Active == null && w.Commissions.Offers.Count > 0 && w.SimTime > 900.0,
                Steps = new[]
                {
                    S("requests", "Word is getting round: clients want exhibits built. Open Goals to meet them."),
                    S("panel:requests", "In the Commissions tab, take a brief you like. Build something new for it, raise the frogs, then hold an opening night for the judge."),
                },
            },
            new Guide
            {
                Id = "expeditions", Title = "Expeditions",
                When = w => GoalBoard.Available(w) && w.Expeditions.Blank && w.SimTime > 1500.0,
                Steps = new[]
                {
                    S("requests", "There are frogs out there no shop has ever sold. Open Goals to send an expedition."),
                    S("panel:requests", "In the Expeditions tab, pick a place, what to look for and how far to go. At each stop you choose: the easy trail, the hard one, or home with what you have."),
                },
            },
            new Guide
            {
                Id = "trouble", Title = "Trouble",
                When = w => GoalBoard.Available(w) && w.Troubles.Warned,
                Steps = new[]
                {
                    S("requests", "Trouble is on its way, and you have a few minutes. Open Goals to see what."),
                    S("panel:requests", "The Trouble tab lists what helps. Build some of it, pick a plan, and let it come. You can also sit it out, or choose how often trouble comes."),
                },
            },
            new Guide
            {
                Id = "derby", Title = "The frog derby",
                When = w => GoalBoard.Available(w) && w.Derby.Blank && w.SimTime > 2700.0,
                Steps = new[]
                {
                    S("requests", "Sheen Pets says its frogs are the fastest in town. Open Goals to prove them wrong."),
                    S("panel:requests", "In the Derby tab, lay out a course with race flags, pick a racer and choose what it trains. The course is yours, so build it to suit your frog."),
                },
            },
            new Guide
            {
                Id = "playground", Title = "The playground",
                When = w => w.Economy.Enabled ? w.Economy.Has(Research.Playground) : w.Parts.PlayPieces.Count > 0,
                Steps = new[]
                {
                    S("build", "Slides, stairs and air tunnels are in Build. Bored frogs ride them all by themselves."),
                    S("panel:build", "Snap pieces end to end and frogs ride the whole chain."),
                    S("requests", "Once you have a few, put on a show from the Requests tab in Goals: visitors pay extra to watch."),
                },
            },
            new Guide
            {
                Id = "band", Title = "Frog band and rec room",
                When = w => w.Economy.Enabled && (w.Economy.Has(Research.FrogBand) || w.Economy.Has(Research.RecRoom)),
                Steps = new[]
                {
                    S("build", "The stage, instruments and table games are in Build."),
                    S("panel:build", "Put instruments on a stage to make a band. A game or gig starts once every spot has a frog, so place them where frogs hang out."),
                },
            },
            new Guide
            {
                Id = "genetics", Title = "Mutations",
                When = w => w.DiscoveredMutations != 0,
                Steps = new[]
                {
                    S("frogs", "A frog was born with a mutation! Frogs lists everyone in the tank. Click one to see its genes."),
                    S("species", "Frogs that pass a trait on to all their young can become a new species. Species shows how close they are."),
                },
            },
            new Guide
            {
                Id = "mastery", Title = "Mastery",
                When = w => w.Economy.Enabled && w.Build.FreePoints(w) > 0 && (w.Story == null || w.Story.MasteryOpen),
                Steps = new[]
                {
                    S("mastery", "This tank earned a Mastery point. Open Mastery to choose what kind of tank it becomes."),
                    S("panel:mastery", "Points go into six schools. Keystones at the end change the rules. Changing your mind costs a little money."),
                },
            },
            new Guide
            {
                Id = "automation", Title = "Automation",
                When = w => w.Economy.Enabled && w.Economy.Has(Research.Automation),
                Steps = new[]
                {
                    S("build", "Devices are in Build. Click a placed device to give it a timer or a target to keep."),
                    S("health", "The Health screen shows how well the devices keep up, so you can stop fiddling."),
                },
            },
            new Guide
            {
                Id = "album", Title = "Star frogs and photos",
                When = w => w.Moments.Stars(w).Count > 0,
                Steps = new[]
                {
                    S("album", "A frog became a star! The Album keeps your stars, your collection and your photos."),
                    S("", "Press {key:Photo} any time to get the camera out. Each photo gets stars and fills the photo journal."),
                },
            },
        };

        public static Guide Find(string id)
        {
            foreach (var g in All) if (g.Id == id) return g;
            return null;
        }

        /// <summary>The first guide whose moment has come and that was not seen yet, or null.</summary>
        public static Guide Due(World world, Func<string, bool> seen)
        {
            foreach (var g in All)
            {
                if (seen(g.Id)) continue;
                bool due;
                try { due = g.When(world); }
                catch (Exception) { due = false; }
                if (due) return g;
            }
            return null;
        }

        /// <summary>The seen list as text ("orders,research"), for the game to keep.</summary>
        public static string Join(System.Collections.Generic.IEnumerable<string> ids) => string.Join(",", ids);

        public static System.Collections.Generic.HashSet<string> Split(string text)
        {
            var set = new System.Collections.Generic.HashSet<string>();
            if (string.IsNullOrEmpty(text)) return set;
            foreach (var part in text.Split(',')) if (part.Trim().Length > 0) set.Add(part.Trim());
            return set;
        }
    }
}
