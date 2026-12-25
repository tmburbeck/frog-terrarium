using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Culture tab of the Goals panel (Alternative reality, stage 2). The player is the frogs'
    /// patron: what each species likes to make and what to encourage, ordering a piece or an outfit,
    /// and the fashion show. Also the lines about a frog-made piece in the part inspector.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _cultureMessage = "";
        // The order being put together: art form, size, outfit, and a colour family + 1 (0 = their own).
        private int _orderForm, _orderSize, _orderColour, _orderWear;
        private int _themePick;
        private readonly List<int> _models = new List<int>();

        private void DrawCulture(World world)
        {
            var c = world.Culture;
            GUILayout.Label("Your sparked frogs make art and clothes by themselves. You are their patron: what you encourage and keep is what they copy.", _smallStyle);
            DrawMakingNow(world, c);
            DrawBuildEffects(world);
            if (_cultureMessage.Length > 0) GUILayout.Label(_cultureMessage, _smallStyle);
            GUILayout.Space(6f);
            DrawColonies(world, c);
            GUILayout.Space(6f);
            DrawOrders(world, c);
            GUILayout.Space(6f);
            DrawFashionShow(world, c);
        }

        private void DrawMakingNow(World world, CultureState c)
        {
            string line;
            if (c.ShowOn) line = "Everyone is at the fashion show.";
            else if (c.Job != null)
                line = SpeciesCatalog.FrogName(c.Job.Frog) + " is making a " + (c.Job.Wear != Wearable.None ? CultureState.WearNames[(int)c.Job.Wear] : CultureState.FormNames[(int)c.Job.Form]).ToLowerInvariant() + ".";
            else if (c.NextMake <= 15f || c.Order != null) line = "Waiting for a sparked frog with time to spare. They create when they are awake, fed, comfortable and calm.";
            else line = "Between ideas.";
            GUILayout.Label("Now: " + line, _smallStyle);
        }

        /// <summary>What the tank build does to the culture (see <see cref="TankBuild.Awakened"/>).</summary>
        private void DrawBuildEffects(World world)
        {
            bool any = false;
            foreach (var school in TankBuild.Schools)
            {
                if (!world.Build.Awakened(world, school.Id)) continue;
                any = true;
                GUILayout.Label(school.AwakeName + " (" + school.Name + "): " + school.AwakeText, _smallStyle);
            }
            if (!any) GUILayout.Label("Your tank build matters here too: " + TankBuild.AwakenedNeeds + " nodes in one school in Mastery change how the culture grows.", _smallStyle);
        }

        private void DrawColonies(World world, CultureState c)
        {
            GUILayout.Label("Styles", _labelStyle);
            bool any = false;
            for (int k = 0; k < c.Styles.Length; k++)
            {
                var s = c.Styles[k];
                if (!s.Known) continue;
                any = true;
                GUILayout.Label(SpeciesCatalog.FrogOf((byte)k).Name + ": likes " + CultureState.Plural(s.Favourite) + ", " + CultureState.WearNames[(int)s.FavouriteDress].ToLowerInvariant() + "s and "
                    + CultureState.ColourName(s.Hue).ToLowerInvariant() + ". Made " + s.Made + ".", _smallStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Encourage", _smallStyle, GUILayout.Width(74f));
                if (GUILayout.Button(s.WantForm == 0 ? "What they like" : CultureState.FormNames[s.WantForm - 1], GUILayout.Width(150f)))
                    s.WantForm = (byte)((s.WantForm + 1) % (CultureState.Forms + 1));
                if (GUILayout.Button(ColourChoice(s.WantColour), GUILayout.Width(150f)))
                    s.WantColour = (byte)((s.WantColour + 1) % (CultureState.ColourNames.Length + 1));
                GUILayout.EndHorizontal();
            }
            if (!any) GUILayout.Label("Nobody has made anything yet. The first piece won't be long.", _smallStyle);
            else GUILayout.Label("A style changes a little with every piece. Click a piece in the tank to keep it or send it back.", _smallStyle);
        }

        private static string ColourChoice(int pick) => pick == 0 ? "Their own colour" : CultureState.ColourNames[pick - 1];

        private void DrawOrders(World world, CultureState c)
        {
            GUILayout.Label("Order something", _labelStyle);
            if (c.Order != null)
            {
                var o = c.Order;
                GUILayout.BeginHorizontal();
                GUILayout.Label("Ordered: " + (o.Frog != 0
                    ? CultureState.WearNames[(int)o.Wear].ToLowerInvariant() + " for " + SpeciesCatalog.FrogName(o.Frog)
                    : CultureState.SizeNames[o.Size].ToLowerInvariant() + " " + CultureState.FormNames[(int)o.Form].ToLowerInvariant()) + ".", _smallStyle, GUILayout.Width(300f));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Cancel", GUILayout.Width(70f))) c.CancelOrder(world);
                GUILayout.EndHorizontal();
                return;
            }
            bool money = world.Economy.Enabled;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Colour", _smallStyle, GUILayout.Width(74f));
            if (GUILayout.Button(ColourChoice(_orderColour), GUILayout.Width(150f))) _orderColour = (_orderColour + 1) % (CultureState.ColourNames.Length + 1);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("A piece", _smallStyle, GUILayout.Width(74f));
            if (GUILayout.Button(CultureState.FormNames[_orderForm], GUILayout.Width(120f))) _orderForm = (_orderForm + 1) % CultureState.Forms;
            if (GUILayout.Button(CultureState.SizeNames[_orderSize], GUILayout.Width(70f))) _orderSize = (_orderSize + 1) % CultureState.SizeNames.Length;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Order" + (money ? " " + Economy.Format(CultureState.PriceOf(world, CultureState.SizeCost[_orderSize])) : ""), GUILayout.Width(100f)))
            {
                var at = LookingAt();
                _cultureMessage = c.OrderArt(world, (ArtForm)_orderForm, _orderSize, _orderColour, at.x, at.z, out string why)
                    ? "Ordered. It goes in the middle of your view." : why;
            }
            GUILayout.EndHorizontal();

            int frog = tools.SelectedAgentId;
            if (frog == 0 || !CultureState.CanWear(world, frog))
            {
                GUILayout.Label("Click a grown frog with the Spark to order an outfit for it.", _smallStyle);
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("For " + SpeciesCatalog.FrogName(frog), _smallStyle, GUILayout.Width(150f));
            if (GUILayout.Button(CultureState.WearNames[_orderWear + 1], GUILayout.Width(120f))) _orderWear = (_orderWear + 1) % CultureState.Wearables;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Order" + (money ? " " + Economy.Format(CultureState.PriceOf(world, CultureState.OutfitCost)) : ""), GUILayout.Width(100f)))
                _cultureMessage = c.OrderOutfit(world, frog, (Wearable)(_orderWear + 1), _orderColour, out string why) ? "Ordered. It will make it when it has a moment." : why;
            GUILayout.EndHorizontal();
        }

        /// <summary>The middle of the view on the ground.</summary>
        private Vector3 LookingAt() => Orbit != null ? Orbit.target : Vector3.zero;

        private void DrawFashionShow(World world, CultureState c)
        {
            GUILayout.Label("Fashion show" + (c.Shows > 0 ? "  (" + c.Shows + " held, " + c.ShowStars + (c.ShowStars == 1 ? " star)" : " stars)") : ""), _labelStyle);
            if (c.ShowOn)
            {
                GUILayout.Label(CultureState.ThemeName(c.Theme) + ": " + Mathf.CeilToInt(c.ShowLeft) + " seconds left. The models are walking to their places.", _smallStyle);
                if (GUILayout.Button("Watch", GUILayout.Width(80f))) LookAtShow(world, c);
                return;
            }
            if (c.LastShow != null)
            {
                var s = c.LastShow.Value;
                int stars = CultureState.StarsFor(s.Total);
                GUILayout.Label("Last show: " + s.Total + " of 100" + (stars > 0 ? ", " + StarText((byte)stars) : "") + ". Theme " + s.Theme + " / 60, looks " + s.Looks + " / 20, the walk " + s.Walk + " / 20.", _smallStyle);
            }
            if (c.Cooldown > 0f)
            {
                GUILayout.Label("The frogs are ready for another one in " + Minutes(c.Cooldown) + ". The next themes:", _smallStyle);
                foreach (byte t in c.Offers) GUILayout.Label("• " + CultureState.ThemeName((ShowTheme)t) + ". " + CultureState.ThemeText((ShowTheme)t), _smallStyle);
                return;
            }
            GUILayout.Label("Pick a theme and four dressed-up frogs. If nobody fits, order outfits first. There is no rush.", _smallStyle);
            _themePick = Mathf.Clamp(_themePick, 0, c.Offers.Length - 1);
            GUILayout.BeginHorizontal();
            for (int k = 0; k < c.Offers.Length; k++)
                if (GUILayout.Toggle(_themePick == k, CultureState.ThemeName((ShowTheme)c.Offers[k]), GUI.skin.button)) _themePick = k;
            GUILayout.EndHorizontal();
            var theme = (ShowTheme)c.Offers[_themePick];
            GUILayout.Label(CultureState.ThemeText(theme), _smallStyle);

            _models.RemoveAll(id => c.ModelProblem(world, id).Length > 0);
            if (c.Dressed.Count == 0) GUILayout.Label("Nobody has anything to wear yet.", _smallStyle);
            int shown = 0;
            foreach (var kv in c.Dressed)
            {
                if (c.ModelProblem(world, kv.Key).Length > 0) continue;
                if (++shown > 24) break;
                bool on = _models.Contains(kv.Key);
                string species = SpeciesCatalog.FrogOf(world.Agents, world.Agents.IndexOf(kv.Key)).ShortName;
                string label = SpeciesCatalog.FrogName(kv.Key) + " (" + species + "): " + CultureState.WearNames[(int)kv.Value.Wear].ToLowerInvariant() + ", " + CultureState.ColourName(kv.Value.Hue).ToLowerInvariant();
                bool now = GUILayout.Toggle(on, " " + label);
                if (now == on) continue;
                if (!now) _models.Remove(kv.Key);
                else if (_models.Count < CultureState.Models) _models.Add(kv.Key);
                else _cultureMessage = "Four models are enough. Take one out first.";
            }
            var score = c.Judge(world, theme, _models);
            GUILayout.BeginHorizontal();
            GUILayout.Label(_models.Count + " of " + CultureState.Models + " picked. This line-up: " + score.Total + " of 80, plus up to 20 for the walk.", _smallStyle, GUILayout.Width(310f));
            GUILayout.FlexibleSpace();
            GUI.enabled = _models.Count == CultureState.Models;
            if (GUILayout.Button("Start the show", GUILayout.Width(110f)))
            {
                var at = LookingAt();
                if (c.StartShow(world, theme, _models, at.x, at.z, out string why)) { _cultureMessage = ""; LookAtShow(world, c); }
                else _cultureMessage = why;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Stars at " + CultureState.StarsAt[0] + ", " + CultureState.StarsAt[1] + " and " + CultureState.StarsAt[2] + ". The winning looks catch on.", _smallStyle);
        }

        private void LookAtShow(World world, CultureState c)
        {
            var orbit = Orbit;
            if (orbit == null) return;
            tools.SelectedAgentId = 0;
            orbit.following = false;
            orbit.Focus(new Vector3(c.ShowX, world.Terrain.HeightAt(c.ShowX, c.ShowZ), c.ShowZ));
        }

        /// <summary>In the part inspector: who made a piece, and whether to keep it.</summary>
        private void DrawFrogArt(World world, PlacedPart p)
        {
            var work = world.Culture.WorkOf(p.Id);
            if (work == null) { GUILayout.Label("A copy of something frogs once made.", _smallStyle); return; }
            GUILayout.Label("Made by " + SpeciesCatalog.FrogName(work.Maker) + ", " + Words.A(Words.InText(SpeciesCatalog.FrogOf(work.Species).Name)) + ", in " + CultureState.ColourName(work.Hue).ToLowerInvariant() + ".", _smallStyle);
            GUILayout.BeginHorizontal();
            if (work.Kept) GUILayout.Label("Kept. The colony copies it.", _smallStyle);
            else if (GUILayout.Button(new GUIContent("Keep it", "It stays for good, and the colony makes more like it."), GUILayout.Width(80f))) world.Culture.Keep(world, p.Id);
            if (GUILayout.Button(new GUIContent("Send it back", "They take it apart, and go off that kind a little."), GUILayout.Width(110f)))
            {
                world.Culture.SendBack(world, p.Id);
                tools.SelectedPartId = 0;
            }
            GUILayout.EndHorizontal();
        }
    }
}
