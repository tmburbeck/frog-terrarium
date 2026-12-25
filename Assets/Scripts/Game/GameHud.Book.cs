using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The species book, as pages of cards with portraits: the real species (how many are in the tank and
    /// what they like), the hybrids (found ones with both parents' faces, the rest as "?"), the mutations
    /// (found ones on a frog that has them) and your own species, with any new type waiting for a name.
    /// </summary>
    public sealed partial class GameHud
    {
        private int _bookTab;
        /// <summary>Which page of the species book is open (0 species, 1 hybrids, 2 mutations, 3 your species).</summary>
        public int BookTab { get => _bookTab; set => _bookTab = value; }
        private GUIStyle _bookCard, _bookTitle, _bookSmall;
        private int _bookStylesVersion = -1;
        private readonly Dictionary<long, Texture2D> _bookPortraits = new Dictionary<long, Texture2D>();

        private const float BookCardWidth = 262f, BookFace = 64f;

        private void EnsureBookStyles()
        {
            EnsureCardStyles();
            if (_bookStylesVersion == HudSkin.Version && _bookCard != null) return;
            _bookStylesVersion = HudSkin.Version;
            // Cards are pale paper whatever the menu style, so their writing is the icons' dark ink.
            _bookCard = new GUIStyle(_chipStyle) { padding = new RectOffset(6, 8, 6, 6), margin = new RectOffset(0, 8, 0, 8), alignment = TextAnchor.UpperLeft };
            _bookTitle = new GUIStyle(_chipStyle) { normal = { background = null, textColor = HudSkin.Colour(UiIcons.Ink) }, padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 1), alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 0 };
            _bookSmall = new GUIStyle(_smallStyle) { wordWrap = true, normal = { textColor = HudSkin.Colour(UiIcons.Ink.WithAlpha(0.75f)) },
                padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
        }

        private void DrawSpeciesBook(World world, float w, float h)
        {
            EnsureBookStyles();
            const float pw = 584f;
            float ph = Mathf.Min(660f, h - 116f - BelowTopBar);
            var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(BelowTopBar, (h - ph) * 0.5f - 40f), pw, ph));
            AnchorRect("panel:species", r);
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            if (TitleRow("Species book")) ShowSpeciesBook = false;

            var ready = world.TypesReadyToRegister();
            int hybridsFound = TankBuild.Bits(world.DiscoveredHybrids);
            int mutationsFound = TankBuild.Bits((ulong)world.DiscoveredMutations);
            string yours = "Yours" + (ready.Count > 0 ? " (" + ready.Count + " to name)" : world.Registered.Count > 0 ? " (" + world.Registered.Count + ")" : "");
            var tabs = new[] { "Species", "Hybrids (" + hybridsFound + ")", "Mutations (" + mutationsFound + "/" + Mutations.Count + ")", yours };
            _bookTab = GUILayout.Toolbar(Mathf.Clamp(_bookTab, 0, tabs.Length - 1), tabs);
            GUILayout.Space(6f);
            _bookScroll = GUILayout.BeginScrollView(_bookScroll);
            if (_bookTab == 0) DrawBookSpecies(world);
            else if (_bookTab == 1) DrawBookHybrids(world);
            else if (_bookTab == 2) DrawBookMutations(world);
            else DrawBookYours(world, ready);
            GUILayout.EndScrollView();
            if (GUI.tooltip.Length > 0) _tip = GUI.tooltip;
            GUILayout.EndArea();
        }

        private void DrawBookSpecies(World world)
        {
            var a = world.Agents;
            var counts = new int[SpeciesCatalog.Frogs.Length];
            for (int i = 0; i < a.Count; i++) if (a.Kind[i] == AgentKind.Frog) counts[a.Species[i]]++;
            var frogs = SpeciesCatalog.Frogs;
            for (int k = 0; k < frogs.Length; k += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 2 && j < frogs.Length; j++)
                {
                    var sp = frogs[j];
                    BookCard(SpeciesFace(sp.Id, 0, 0f, 0), sp.Name, sp.LatinName,
                        string.Format("{0} in the tank\nLikes {1:0}–{2:0} °C, {3:0}–{4:0}%", counts[sp.Id], sp.MinTemperature, sp.MaxTemperature, sp.MinHumidity, sp.MaxHumidity),
                        sp.Name + "\nGenus " + sp.Genus + ". It can make hybrids with others of its genus.",
                        () => { tools.ChooseFrogSpecies(sp.Id); ShowSpeciesBook = false; }, !world.Economy.SpeciesUnlocked(sp.Id));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Species in the same genus can make hybrids: White's with White-lipped, red-eyed with Morelet's, "
                + "fire-bellied with yellow-bellied, yellow-banded with blue dart, mossy with pied warty, and ornate horned with Cranwell's. A female only pairs with another species when none of her own kind is about.", _smallStyle);
        }

        private void DrawBookHybrids(World world)
        {
            var frogs = SpeciesCatalog.Frogs;
            int shown = 0;
            GUILayout.BeginHorizontal();
            for (int x = 0; x < frogs.Length; x++)
            for (int y = x + 1; y < frogs.Length; y++)
            {
                if (frogs[x].Genus != frogs[y].Genus) continue;
                bool found = (world.DiscoveredHybrids & (1UL << Lineage.HybridBit(frogs[x].Id, frogs[y].Id))) != 0UL;
                if (shown > 0 && shown % 2 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                shown++;
                if (found)
                    BookCard(SpeciesFace(frogs[x].Id, frogs[y].Id, 0.5f, 0), frogs[x].ShortName + " × " + frogs[y].ShortName, "Hybrid, " + frogs[x].Genus,
                        "Found in this tank.\nIts young can look like either parent.", "");
                else
                    BookCard(UnknownFace(), "??? × ???", "Not found yet", "Two " + frogs[x].Genus + " species could make one.",
                        "How to find it\nPut a female with a male of a related species, and no male of her own kind.");
            }
            GUILayout.EndHorizontal();
        }

        private void DrawBookMutations(World world)
        {
            GUILayout.Label("About 1 egg in 100 has a new mutation; more if the mother is stressed or the parents are hybrids. "
                + "Dominant ones show with one copy; recessive ones need a copy from each parent.", _smallStyle);
            GUILayout.Space(4f);
            for (int m = 0; m < Mutations.Count; m += 2)
            {
                GUILayout.BeginHorizontal();
                for (int k = m; k < m + 2 && k < Mutations.Count; k++)
                {
                    var info = Mutations.All[k];
                    bool found = (world.DiscoveredMutations & (1 << k)) != 0;
                    if (found)
                        BookCard(SpeciesFace(0, 0, 0f, (ushort)(1 << k)), info.Name, info.Dominant ? "Dominant: one copy shows" : "Recessive: needs two copies",
                            info.Effect, "");
                    else
                        BookCard(UnknownFace(), "???", "Not found yet", "Keep breeding and watch the eggs.", "");
                }
                GUILayout.EndHorizontal();
            }
        }

        private void DrawBookYours(World world, List<int> ready)
        {
            if (ready.Count > 0)
            {
                GUILayout.Label("Ready to name", _labelStyle);
                GUILayout.Label("These new kinds of frog have bred true for " + Lineage.GenerationsToRegister
                    + " generations. Give one a name to register it as a new species.", _smallStyle);
                foreach (int type in ready)
                {
                    GUILayout.BeginHorizontal();
                    BookCard(TypeFace(type), Lineage.Describe(type), world.CountOfType(type) + " in the tank", "", "");
                    GUILayout.BeginVertical();
                    GUILayout.Space(10f);
                    if (!_pendingNames.TryGetValue(type, out string name)) name = SuggestName(type);
                    name = GUILayout.TextField(name, World.MaxSpeciesNameLength, GUILayout.Width(250f));
                    _pendingNames[type] = name;
                    if (GUILayout.Button("Register", GUILayout.Width(100f)))
                    {
                        tools.LastAction = world.Register(type, name)
                            ? "Registered " + name.Trim() + "!"
                            : "That name is empty or already taken. Try another.";
                    }
                    GUILayout.EndVertical();
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(8f);
            }
            if (world.Registered.Count > 0)
            {
                GUILayout.Label("Your new species", _labelStyle);
                for (int k = 0; k < world.Registered.Count; k += 2)
                {
                    GUILayout.BeginHorizontal();
                    for (int j = k; j < k + 2 && j < world.Registered.Count; j++)
                    {
                        var reg = world.Registered[j];
                        BookCard(TypeFace(reg.Type), reg.Name, Lineage.Describe(reg.Type), world.CountOfType(reg.Type) + " in the tank", "");
                    }
                    GUILayout.EndHorizontal();
                }
            }
            if (ready.Count == 0 && world.Registered.Count == 0)
                GUILayout.Label("None yet. When a hybrid or a mutation breeds true for " + Lineage.GenerationsToRegister
                    + " generations, it shows up here and you can give it a name.", _smallStyle);
        }

        /// <summary>
        /// A pale card with a face on the left and a few lines beside it. Hover for <paramref name="tip"/>.
        /// With <paramref name="add"/>, it has an "Add to tank" button (greyed out if <paramref name="locked"/>).
        /// </summary>
        private void BookCard(Texture2D face, string title, string line1, string line2, string tip, System.Action add = null, bool locked = false)
        {
            GUILayout.BeginHorizontal(new GUIContent("", tip), _bookCard, GUILayout.Width(BookCardWidth), GUILayout.MinHeight(BookFace + 12f));
            GUILayout.Label(face, GUIStyle.none, GUILayout.Width(BookFace), GUILayout.Height(BookFace));
            GUILayout.Space(6f);
            GUILayout.BeginVertical();
            GUILayout.Label(title, _bookTitle);
            if (line1.Length > 0) GUILayout.Label(line1, _bookSmall);
            if (line2.Length > 0) GUILayout.Label(line2, _bookSmall);
            if (add != null)
            {
                bool was = GUI.enabled;
                GUI.enabled = was && !locked;
                if (GUILayout.Button(locked ? "Needs research" : "Add to tank", GUILayout.Width(130f))) add();
                GUI.enabled = was;
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        /// <summary>A grown frog of a species (or a half-and-half hybrid, or with some mutations), the same face every time.</summary>
        private Texture2D SpeciesFace(byte species, byte other, float share, ushort mutations)
        {
            long key = species | ((long)other << 8) | ((long)(share * 8f) << 16) | ((long)mutations << 24);
            if (_bookPortraits.TryGetValue(key, out var tex) && tex != null) return tex;
            var g = new Genome { HybridSpecies = other, HybridShare = share };
            for (int m = 0; m < Mutations.Count; m++)
                if ((mutations & (1 << m)) != 0) g.Alleles |= 3u << (2 * m);
            var sp = SpeciesCatalog.FrogFor(species, g);
            var look = FrogSkin.For(sp, g, 11 + species * 7 + other * 3, false);
            tex = HudSkin.Tex(FrogPortrait.Draw(look, new PortraitPose { Stage = LifeStage.Adult, Mutations = g.Visible }, 128));
            _bookPortraits[key] = tex;
            return tex;
        }

        private Texture2D TypeFace(int type)
        {
            int quarters = Lineage.QuartersOfType(type);
            return SpeciesFace(Lineage.SpeciesOfType(type), quarters > 0 ? Lineage.OtherOfType(type) : (byte)0, quarters * 0.25f, Lineage.MutationsOfType(type));
        }

        /// <summary>A grey frog shape with its eyes shut, for what hasn't been found yet.</summary>
        private Texture2D UnknownFace()
        {
            const long key = -1L;
            if (_bookPortraits.TryGetValue(key, out var tex) && tex != null) return tex;
            var grey = new Rgb(0.72f, 0.72f, 0.7f);
            var look = new SkinLook { Back = grey, Mark = grey, Belly = new Rgb(0.82f, 0.82f, 0.8f), Toe = grey, Iris = grey };
            tex = HudSkin.Tex(FrogPortrait.Draw(look, new PortraitPose { Stage = LifeStage.Adult, EyesShut = true }, 128));
            _bookPortraits[key] = tex;
            return tex;
        }
    }
}
