using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The frog card (click a frog) and the device cards (click a heater, mister, feeder or controller).
    /// The frog card has a portrait drawn from the frog's own skin that blinks and closes its eyes when it
    /// sleeps, little chips for what makes it special, need bars with pictures, and three tabs (Needs,
    /// Family, Mind) so it isn't one long list. Device cards have the device's picture and a coloured
    /// status chip at the top.
    /// </summary>
    public sealed partial class GameHud
    {
        private static readonly string[] FrogTabs = { "Needs", "Family", "Mind" };
        private static readonly string[] YoungTabs = { "About", "Family" };
        private int _frogTab;
        private GUIStyle _chipStyle, _cardActivity, _cardSmall;
        private int _cardStylesVersion = -1;

        // Portraits are drawn once per look and kept for a while (a frog's look only changes as it grows).
        private readonly Dictionary<long, Texture2D> _portraits = new Dictionary<long, Texture2D>();
        private readonly List<long> _portraitOrder = new List<long>();
        private const int PortraitSize = 128, PortraitsKept = 24;

        private static readonly Color ChipPlain = new Color(0.96f, 0.93f, 0.84f), ChipGene = new Color(1f, 0.85f, 0.55f),
            ChipGood = new Color(0.72f, 0.9f, 0.62f), ChipStar = new Color(1f, 0.9f, 0.45f), ChipHidden = new Color(0.85f, 0.85f, 0.85f);

        private void EnsureCardStyles()
        {
            if (_cardStylesVersion == HudSkin.Version && _chipStyle != null) return;
            _cardStylesVersion = HudSkin.Version;
            // Chips are pale whatever the menu style, so their writing is always the dark ink of the icons.
            _chipStyle = new GUIStyle(_smallStyle)
            {
                border = HudSkin.Pill != null ? HudSkin.Pill.border : new RectOffset(6, 6, 6, 6),
                padding = new RectOffset(8, 8, 2, 3),
                margin = new RectOffset(0, 4, 2, 2),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                font = HudSkin.BoldFont,
            };
            _chipStyle.normal.background = HudSkin.Pill != null ? HudSkin.Pill.normal.background : null;
            _chipStyle.normal.textColor = HudSkin.Colour(UiIcons.Ink);
            _cardActivity = new GUIStyle(_labelStyle) { wordWrap = true, font = HudSkin.BoldFont };
            _cardSmall = new GUIStyle(_smallStyle) { wordWrap = true };
        }

        // ------------------------------------------------------------------ frog card

        private void DrawFrogInspector(World world, int i, float w)
        {
            EnsureCardStyles();
            var a = world.Agents;
            if (world.Beyond.IsLight(a.Id[i])) { DrawLightInspector(world, i, w); return; }
            var sp = SpeciesCatalog.FrogOf(a, i);
            var genes = a.Genes[i];
            var stage = a.Stage[i];
            int id = a.Id[i];
            bool young = stage <= LifeStage.Tadpole;
            const float pw = FrogInspectorWidth;
            var record = world.Moments.Find(id);
            bool star = record != null && record.IsStar;
            string[] tabs = young ? YoungTabs : FrogTabs;
            int tab = Mathf.Clamp(_frogTab, 0, tabs.Length - 1);
            float body = young ? (tab == 0 ? 120f : 200f) : tab == 0 ? 250f : tab == 1 ? 250f + OddsHeight(world, i) : 230f;
            float ph = 210f + body + (young ? 0f : 18f) + (a.Growth[i] < sp.AdultAt ? 24f : 0f) + (world.Economy.Enabled ? 30f + 26f * MatchingContracts(world, i) : 0f) + (star ? 70f : 0f);
            float top = TopRightY(w - pw - 12f);
            ph = FitHeight("frog" + (young ? "young" : "") + tab, ph, CardRoom(top), out var fit);
            var r = Panel(new Rect(w - pw - 12f, top, pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            if (TitleRow(SpeciesCatalog.FrogName(id))) tools.SelectedAgentId = 0;

            // Portrait and the basics beside it.
            GUILayout.BeginHorizontal();
            var frame = GUILayoutUtility.GetRect(92f, 92f, GUILayout.Width(92f), GUILayout.Height(92f));
            if (Event.current.type == EventType.Repaint)
            {
                if (_chipStyle.normal.background != null)
                {
                    var oldBg = GUI.backgroundColor;
                    GUI.backgroundColor = ChipPlain;
                    _chipStyle.Draw(frame, GUIContent.none, false, false, false, false);
                    GUI.backgroundColor = oldBg;
                }
                bool asleep = !young && a.Goal[i] == Goal.Sleep;
                bool blink = !young && ((Time.unscaledTime + (id % 97) * 0.37f) % 4.2f) < 0.13f;
                GUI.DrawTexture(new Rect(frame.x + 2f, frame.y + 2f, frame.width - 4f, frame.height - 4f),
                    PortraitOf(a, i, sp, genes, asleep || blink), ScaleMode.ScaleToFit);
            }
            GUILayout.Space(6f);
            GUILayout.BeginVertical();
            var registered = world.RegisteredFor(i);
            if (registered != null) GUILayout.Label(registered.Name + " (your registered species)", _cardSmall);
            GUILayout.Label(genes.IsHybrid
                ? string.Format("{0} ({1} × {2})", sp.Name, sp.LatinName, SpeciesCatalog.FrogOf(genes.HybridSpecies).LatinName)
                : string.Format("{0} ({1})", sp.Name, sp.LatinName), _cardSmall);
            GUILayout.Label(string.Format("{0} min old", Mathf.FloorToInt(a.Age[i] / 60f)), _cardSmall);
            GUILayout.Label(Activity(world, i), _cardActivity);
            string bodyLine = BodyLine(world, i);
            if (a.Kind[i] == AgentKind.Frog && a.Stage[i] > LifeStage.Tadpole && a.Tame[i] >= 0.05f)
                bodyLine = (bodyLine != null ? bodyLine + " " : "") + string.Format("Used to you: {0}%.", Mathf.RoundToInt(a.Tame[i] * 100f));
            if (bodyLine != null) GUILayout.Label(bodyLine, _cardSmall);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            if (a.Growth[i] < sp.AdultAt)
                Bar("Growing", a.Growth[i] / sp.AdultAt, false, Mathf.RoundToInt(100f * a.Growth[i] / sp.AdultAt) + "% grown");

            DrawFrogChips(world, i, r.width - 26f, star);
            GUILayout.Space(4f);
            tab = GUILayout.Toolbar(tab, tabs);
            _frogTab = tab;
            GUILayout.Space(4f);
            BeginBody(fit);

            if (young)
            {
                if (tab == 0)
                    GUILayout.Label(stage == LifeStage.Egg
                        ? "Eggs need to stay in water. They hatch faster in warm water."
                        : "Tadpoles live in the water and graze. They leave it as froglets.", _cardSmall);
                else DrawFrogFamily(world, i);
            }
            else if (tab == 0) DrawFrogNeeds(world, i, sp, genes);
            else if (tab == 1) DrawFrogFamily(world, i);
            else DrawFrogMind(world, i);

            if (star) DrawStarLine(world, record);
            EndBody(fit);
            GUILayout.BeginHorizontal();
            var orbit = Orbit;
            if (orbit != null)
            {
                orbit.following = GUILayout.Toggle(orbit.following, " Follow", GUILayout.Width(80f));
                if (orbit.following) orbit.followPoint = RenderClock.PositionOf(a, i);
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Rehome", GUILayout.Width(80f))) tools.RehomeFrog(id);
            GUILayout.EndHorizontal();
            if (world.Economy.Enabled) DrawFrogSales(world, i, id);
            EndFit(fit, 16f);
            if (GUI.tooltip.Length > 0) _tip = GUI.tooltip;
            GUILayout.EndArea();
        }

        /// <summary>How high a card at the top right may be before it reaches the tool bar.</summary>
        private float CardRoom(float top) => Mathf.Max(300f, _buildBarTop - 8f - top);

        /// <summary>Small labels for what makes this frog itself: sex, age, hybrid, mutations, territory, star.</summary>
        private void DrawFrogChips(World world, int i, float width, bool star)
        {
            var a = world.Agents;
            var genes = a.Genes[i];
            var chips = new List<KeyValuePair<string, Color>>();
            var tips = new List<string>();
            void Add(string text, Color c, string tip) { chips.Add(new KeyValuePair<string, Color>(text, c)); tips.Add(tip); }

            if (a.Stage[i] > LifeStage.Tadpole) Add(a.Sex[i] == Sex.Female ? "Female" : "Male", ChipPlain, "");
            Add(SpeciesCatalog.StageName(a.Stage[i]), ChipPlain, "");
            if (genes.IsHybrid)
                Add(string.Format("Hybrid: {0:0}% {1}", genes.HybridShare * 100f, SpeciesCatalog.FrogOf(genes.HybridSpecies).ShortName), ChipGene,
                    "Hybrid\nA mix of two species. Its young may look like either parent, or something new.");
            ushort muts = genes.Visible;
            for (int m = 0; m < Mutations.Count; m++)
                if ((muts & (1 << m)) != 0) Add(Mutations.All[m].Name, ChipGene, "Mutation: " + Mutations.All[m].Name + "\n" + Mutations.All[m].Effect);
            string hidden = Mutations.Hidden(genes.Alleles);
            if (hidden.Length > 0) Add("Carries: " + hidden, ChipHidden, "Hidden genes\nIt carries a hidden copy of " + hidden + ", which could show up in its young.");
            if (Lineage.IsNewType(Lineage.TypeOf(a, i)) && genes.Generation > 0)
                Add("Bred true ×" + genes.Generation, ChipGood, "Breeding true\nIts family has looked the same for " + genes.Generation
                    + (genes.Generation == 1 ? " generation." : " generations."));
            if (a.HasHome[i]) Add("Territory", ChipGood, "Territory\nHolds a patch of the tank and chases off rival males.");
            if (a.MateId[i] != 0) Add("Carrying eggs", ChipGood, "");
            if (star) Add("Star", ChipStar, "");
            var faction = world.Factions.Of(a.Id[i]);
            if (faction != null)
            {
                var role = world.Factions.RoleOf(a.Id[i]);
                Add(role == FactionRole.Member ? faction.Name : role + " of " + faction.Name, FactionColour(faction),
                    faction.Name + "\nIts faction. They love " + FactionState.ValueNames[(int)faction.Value] + ". One stripe on the back is a member, two an elder, three the leader.");
            }
            if (world.Culture.Dressed.TryGetValue(a.Id[i], out var outfit))
                Add(CultureState.WearNames[(int)outfit.Wear], ChipStar, CultureState.WearNames[(int)outfit.Wear] + "\nMade by itself, in " + CultureState.ColourName(outfit.Hue).ToLowerInvariant() + ".");

            // Lay the chips out in rows, wrapping when the next one won't fit.
            float x = 0f;
            var oldBg = GUI.backgroundColor;
            GUILayout.BeginHorizontal();
            for (int k = 0; k < chips.Count; k++)
            {
                var content = new GUIContent(chips[k].Key, tips[k]);
                float cw = _chipStyle.CalcSize(content).x;
                if (x > 0f && x + cw > width)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    x = 0f;
                }
                GUI.backgroundColor = chips[k].Value;
                GUILayout.Label(content, _chipStyle, GUILayout.Width(cw));
                x += cw + _chipStyle.margin.right;
            }
            GUI.backgroundColor = oldBg;
            GUILayout.EndHorizontal();
        }

        private void DrawFrogNeeds(World world, int i, FrogSpecies sp, Genome genes)
        {
            var a = world.Agents;
            NeedRow(UiIcon.Crickets, "Hunger", a.Hunger[i], true, null);
            NeedRow(UiIcon.Humidity, "Thirst", a.Thirst[i], true, null);
            NeedRow(UiIcon.Sleep, "Tiredness", a.Fatigue[i], true, null);
            NeedRow(UiIcon.Health, "Comfort", a.Comfort[i], false, null);
            NeedRow(UiIcon.Stress, "Stress", a.Stress[i], true, null);
            if (sp.Sociability > 0f) NeedRow(UiIcon.Frogs, "Lonely", a.Social[i], true, null);
            if (world.Parts.PlayPieces.Count > 0 || a.Play[i] > 0f) NeedRow(UiIcon.Play, "Bored", a.Play[i], true, a.Fun[i] > 0.05f ? "had fun" : null);
            GUILayout.Space(2f);
            if (a.Retreat[i] > 0f && !a.HasHome[i]) GUILayout.Label("Just lost a squabble over territory.", _cardSmall);
            if (a.Stress[i] >= NeedsSystem.WarnStress)
            {
                var old = GUI.color;
                TintText(GameSettings.Bad);
                GUILayout.Label("Stressed: " + AlertSystem.ProblemWords(world, i) + ". If this goes on it will try to escape.", _smallStyle);
                EndTint(old);
            }
            MicroClimate.OfAgent(world, a, i, out float t, out float h);
            GUILayout.Label(string.Format("Here: {0:0.0} °C, {1:0}% humidity. Likes {2:0}–{3:0} °C, {4:0}–{5:0}%.", t, h,
                sp.MinTemperature + genes.HeatShift, sp.MaxTemperature + genes.HeatShift,
                sp.MinHumidity + genes.DampShift, sp.MaxHumidity + genes.DampShift), _cardSmall);
        }

        /// <summary>A need with its picture, a bar, and the amount (hover for what it means).</summary>
        private void NeedRow(UiIcon icon, string label, float value, bool fullIsBad, string text)
        {
            value = Mathf.Clamp01(value);
            GUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent(Icon(icon), label), GUIStyle.none, GUILayout.Width(20f), GUILayout.Height(20f));
            GUILayout.Label(label, _labelStyle, GUILayout.Width(74f));
            var rect = GUILayoutUtility.GetRect(120f, 20f, GUILayout.ExpandWidth(true));
            rect.y += 5f;
            rect.height = 11f;
            float good = fullIsBad ? 1f - value : value;
            HudSkin.DrawBar(rect, value, GameSettings.BarColour(good));
            GUILayout.Label(text ?? Mathf.RoundToInt(value * 100f) + "%", _smallStyle, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
        }

        private void DrawFrogFamily(World world, int i)
        {
            var a = world.Agents;
            var genes = a.Genes[i];
            GUILayout.Label("Genes: " + genes.Describe(), _cardSmall);
            ushort muts = genes.Visible;
            for (int m = 0; m < Mutations.Count; m++)
                if ((muts & (1 << m)) != 0)
                    GUILayout.Label(Mutations.All[m].Name + ": " + Mutations.All[m].Effect, _cardSmall);
            string morphs = Morphs.Describe(genes.Morphs);
            if (morphs.Length > 0) GUILayout.Label("Colour morph: " + morphs, _cardSmall);
            GUILayout.Label(FamilyLine(world, i), _cardSmall);
            if (a.MateId[i] != 0)
                GUILayout.Label("Carrying eggs (father: " + SpeciesCatalog.FrogName(a.MateId[i])
                    + (a.MateSpecies[i] != a.Species[i] ? ", " + Words.A(Words.InText(SpeciesCatalog.FrogOf(a.MateSpecies[i]).Name)) + ": they will be hybrids" : "") + ")", _cardSmall);
            GUILayout.BeginHorizontal();
            int mother = a.MotherId[i] != 0 ? a.IndexOf(a.MotherId[i]) : -1;
            int father = a.FatherId[i] != 0 ? a.IndexOf(a.FatherId[i]) : -1;
            GUI.enabled = mother >= 0;
            if (GUILayout.Button("Mother", GUILayout.Width(72f))) tools.SelectedAgentId = a.MotherId[i];
            GUI.enabled = father >= 0;
            if (GUILayout.Button("Father", GUILayout.Width(72f))) tools.SelectedAgentId = a.FatherId[i];
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            DrawBreedingOdds(world, i);
        }

        // The frog picked for breeding odds (Phase 8 part 5); 0 for none.
        private int _oddsFrogId;

        /// <summary>Extra room the family tab needs for the morph line and breeding odds.</summary>
        private float OddsHeight(World world, int i)
        {
            var a = world.Agents;
            float h = 30f + (a.Genes[i].Morphs != 0 ? 18f : 0f);
            int other = _oddsFrogId != 0 && _oddsFrogId != a.Id[i] ? a.IndexOf(_oddsFrogId) : -1;
            if (other < 0 || a.Sex[other] == a.Sex[i]) return h + 18f;
            int mother = a.Sex[i] == Sex.Female ? i : other, father = mother == i ? other : i;
            return h + 18f * (4 + System.Math.Max(1, BreedingOdds.Lines(a.Genes[mother], a.Genes[father]).Count));
        }

        /// <summary>
        /// Breeding odds: pick one frog, then open another of the other sex to see what their young
        /// could look like (see BreedingOdds).
        /// </summary>
        private void DrawBreedingOdds(World world, int i)
        {
            var a = world.Agents;
            if (a.Stage[i] <= LifeStage.Tadpole) return;
            int id = a.Id[i];
            int other = _oddsFrogId != 0 && _oddsFrogId != id ? a.IndexOf(_oddsFrogId) : -1;
            if (other < 0 && _oddsFrogId != id) _oddsFrogId = 0;
            GUILayout.BeginHorizontal();
            if (_oddsFrogId == id)
            {
                GUILayout.Label("Picked for breeding odds: now open a frog of the other sex.", _cardSmall);
                if (GUILayout.Button("Cancel", GUILayout.Width(60f))) _oddsFrogId = 0;
            }
            else if (GUILayout.Button(other >= 0 ? "Pick this one instead" : "Breeding odds…", GUILayout.Width(150f))) _oddsFrogId = id;
            GUILayout.EndHorizontal();
            if (other < 0) return;
            if (a.Sex[other] == a.Sex[i])
            {
                GUILayout.Label("Both are " + (a.Sex[i] == Sex.Male ? "males" : "females") + ": pick a male and a female.", _cardSmall);
                return;
            }
            int mother = a.Sex[i] == Sex.Female ? i : other, father = mother == i ? other : i;
            var lines = BreedingOdds.Lines(a.Genes[mother], a.Genes[father]);
            GUILayout.Label("Young with " + SpeciesCatalog.FrogName(a.Id[other]) + ":", _cardSmall);
            if (a.Species[mother] != a.Species[father]) GUILayout.Label("They are different species, so any young would be hybrids.", _cardSmall);
            if (lines.Count == 0) GUILayout.Label("No morphs or mutations to pass on: the young look like their species.", _cardSmall);
            foreach (var line in lines) GUILayout.Label(line, _cardSmall);
            GUILayout.Label("Spots, spot size and bands land somewhere between the two parents.", _cardSmall);
        }

        private readonly List<KeyValuePair<Goal, float>> _goalScores = new List<KeyValuePair<Goal, float>>();

        /// <summary>What the frog's brain is weighing up right now, as bars (the longest one wins).</summary>
        private void DrawFrogMind(World world, int i)
        {
            var brain = runner.Brain;
            if (brain == null) return;
            GUILayout.Label("What it feels like doing most right now. The top one wins.", _cardSmall);
            var ctx = brain.ContextFor(world, i);
            _goalScores.Clear();
            float best = 0f;
            foreach (var g in brain.FrogPicker.Goals)
            {
                float score = brain.FrogPicker.Score(ctx, g);
                if (score <= 0f) continue;
                _goalScores.Add(new KeyValuePair<Goal, float>(g, score));
                best = Mathf.Max(best, score);
            }
            _goalScores.Sort((x, y) => y.Value.CompareTo(x.Value));
            int shown = Mathf.Min(_goalScores.Count, 7);
            for (int k = 0; k < shown; k++)
            {
                var gs = _goalScores[k];
                GUILayout.BeginHorizontal();
                string word = GoalWord(gs.Key);
                GUILayout.Label(char.ToUpperInvariant(word[0]) + word.Substring(1), k == 0 ? _cardActivity : _labelStyle, GUILayout.Width(100f));
                var rect = GUILayoutUtility.GetRect(100f, 20f, GUILayout.ExpandWidth(true));
                rect.y += 5f;
                rect.height = 11f;
                HudSkin.DrawBar(rect, best > 0f ? gs.Value / best : 0f, k == 0 ? GameSettings.Good : GameSettings.Info);
                GUILayout.Label(gs.Value.ToString("0.00"), _smallStyle, GUILayout.Width(40f));
                GUILayout.EndHorizontal();
            }
            if (shown == 0) GUILayout.Label("Nothing much: it's content.", _cardSmall);
        }

        /// <summary>The frog's portrait, made from its skin, kept while it looks the same.</summary>
        private Texture2D PortraitOf(AgentStore a, int i, FrogSpecies sp, Genome genes, bool eyesShut)
        {
            var stage = a.Stage[i];
            // Froglets and juveniles share a face; adults and elders differ (elders fade a little).
            int look = stage <= LifeStage.Tadpole ? (int)stage : stage < LifeStage.Adult ? 2 : stage == LifeStage.Elder ? 4 : 3;
            long key = ((long)a.Id[i] << 20) ^ ((long)genes.Visible << 4) ^ ((long)look << 1) ^ (eyesShut ? 1L : 0L);
            if (_portraits.TryGetValue(key, out var tex) && tex != null) return tex;
            var skin = stage <= LifeStage.Tadpole ? FrogSkin.Tadpole(a.Id[i]) : FrogSkin.For(sp, genes, a.Id[i], stage == LifeStage.Elder);
            tex = HudSkin.Tex(FrogPortrait.Draw(skin, new PortraitPose { Stage = stage, EyesShut = eyesShut, Mutations = genes.Visible }, PortraitSize));
            _portraits[key] = tex;
            _portraitOrder.Add(key);
            while (_portraitOrder.Count > PortraitsKept)
            {
                long old = _portraitOrder[0];
                _portraitOrder.RemoveAt(0);
                if (_portraits.TryGetValue(old, out var gone) && gone != null) Destroy(gone);
                _portraits.Remove(old);
            }
            return tex;
        }

        // ------------------------------------------------------------------ device cards

        /// <summary>The device's picture and a coloured chip saying what it's doing.</summary>
        private void DeviceHeader(World world, Device d)
        {
            EnsureCardStyles();
            var status = DeviceStatus(world, d, out var colour);
            UiIcon icon = d.Kind == DeviceKind.Heater ? UiIcon.Heater : d.Kind == DeviceKind.Mister ? UiIcon.Mister
                : d.Kind == DeviceKind.Feeder ? UiIcon.Feeder : UiIcon.Controller;
            GUILayout.BeginHorizontal();
            GUILayout.Label(Icon(icon), GUIStyle.none, GUILayout.Width(40f), GUILayout.Height(40f));
            GUILayout.Space(6f);
            GUILayout.BeginVertical();
            GUILayout.Space(8f);
            var oldBg = GUI.backgroundColor;
            GUI.backgroundColor = colour;
            GUILayout.Label(status, _chipStyle, GUILayout.ExpandWidth(false));
            GUI.backgroundColor = oldBg;
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(2f);
        }

        private static readonly Color StatusWorking = new Color(0.72f, 0.9f, 0.62f), StatusResting = new Color(0.93f, 0.9f, 0.8f),
            StatusOff = new Color(0.82f, 0.82f, 0.82f), StatusProblem = new Color(1f, 0.7f, 0.6f);

        /// <summary>A few words on what a device is doing, and the chip's colour.</summary>
        private static string DeviceStatus(World world, Device d, out Color colour)
        {
            colour = StatusResting;
            if (!d.Enabled) { colour = StatusOff; return "Switched off"; }
            switch (d.Kind)
            {
                case DeviceKind.Heater:
                    if (d.Active) { colour = StatusWorking; return "Heating"; }
                    return "Warm enough, resting";
                case DeviceKind.Mister:
                    if (d.Active) { colour = StatusWorking; return "Spraying"; }
                    if (d.Mode == DeviceMode.Basic) return string.Format("Next spray in {0:0} s", d.Timer);
                    return string.Format("Damp enough ({0:0}%), resting",
                        EnvironmentSystem.AverageHumidity(world.Environment, d.X, d.Z, DeviceStore.SensorRadius));
                case DeviceKind.Feeder:
                    if (d.Supply < 1f) { colour = StatusProblem; return "Empty"; }
                    if (d.Supply < DeviceStore.FeederCapacity * 0.2f) colour = StatusProblem;
                    return d.Mode == DeviceMode.Basic ? string.Format("Next release in {0:0} s", d.Timer)
                        : string.Format("Checks the food in {0:0} s", d.Timer);
                default:
                    if (!world.SmartControl) { colour = StatusOff; return "Switched off"; }
                    colour = StatusWorking;
                    return "Looking after the tank";
            }
        }
    }
}
