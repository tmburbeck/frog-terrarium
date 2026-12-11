using System;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Money mode on screen: the money bar at the top left, the Money menu (totals, orders from
    /// buyers, research), and the Sell and contract buttons in the frog inspector.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the Money menu is showing.</summary>
        public bool ShowMoney;
        private const float MoneyBarWidth = 1080f;
        /// <summary>The bar's width when it is folded into two rows on a narrow screen.</summary>
        private const float FoldedBarWidth = 640f;
        // Panel widths, shared so the top bar and the alerts can keep out of their way.
        private const float DeviceInspectorWidth = 320f, FrogInspectorWidth = 320f, PartInspectorWidth = 380f;
        /// <summary>The widest menu on the left (Health and Requests).</summary>
        private const float LeftMenuWidth = 460f;
        /// <summary>Room kept beside the one-row bar for the widest panel at the top right (the part inspector).</summary>
        private const float TopRightPanelRoom = PartInspectorWidth + 32f;
        private Vector2 _moneyScroll;

        // Where the top bar is this frame. Worked out before anything is drawn, so other panels can keep clear of it.
        private bool _topBarFolded;
        private float _topBarWidth = MoneyBarWidth, _topBarBottom = 46f;

        /// <summary>The top edge for panels that sit under the top bar.</summary>
        private float BelowTopBar => _topBarBottom + 8f;

        /// <summary>
        /// On a wide screen the bar is one long row. When the screen (after "Menu and text size") is too narrow for
        /// that and a panel at the top right, the bar folds into two shorter rows so it doesn't cover that panel.
        /// </summary>
        private void LayoutTopBar(float w)
        {
            _topBarFolded = w < 12f + MoneyBarWidth + TopRightPanelRoom;
            _topBarWidth = _topBarFolded ? Mathf.Min(FoldedBarWidth, w - 24f) : MoneyBarWidth;
            _topBarBottom = 10f + (_topBarFolded ? 66f : 36f);
        }

        /// <summary>The top edge for a panel at the top right that starts at x: beside the bar if it fits, otherwise under it.</summary>
        private float TopRightY(float x) => x >= 12f + _topBarWidth + 8f ? 12f : BelowTopBar;

        public void OpenMoneyMenu(bool open)
        {
            ShowMoney = open;
            if (!open) return;
            ShowPopulation = false;
            ShowHealth = false;
            ShowRequests = false;
            if (ShowBuild) OpenBuildMenu(false);
        }

        private void DrawMoneyBar(World world)
        {
            var eco = world.Economy;
            var r = Panel(new Rect(12f, 10f, _topBarWidth, _topBarBottom - 10f));
            GUILayout.BeginArea(new Rect(r.x + 8f, r.y + 5f, r.width - 16f, r.height - 8f));
            _anchorOrigin = new Vector2(r.x + 8f, r.y + 5f);
            GUILayout.BeginHorizontal();
            if (eco.Enabled)
            {
                var old = GUI.color;
                if (eco.Money < 0) GUI.color = GameSettings.Bad;
                GUILayout.Label(Economy.Format(eco.Money), _headerStyle, GUILayout.Width(90f));
                GUI.color = old;
                GUILayout.Label(string.Format("Reputation {0:0}   {1:0.0} visitors/min   costs {2}/min   {3} research pts",
                    eco.Reputation, eco.VisitorsPerMinute, Economy.Format(eco.CostPerMinute), eco.ResearchPoints), _smallStyle, GUILayout.Width(380f));
            }
            else
            {
                GUILayout.Label(world.Story != null && world.Story.Active ? "Uncle Ferris's frog shop (closed for now)" : "Sandbox: everything is free", _labelStyle, GUILayout.Width(470f));
            }
            if (_topBarFolded) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            else GUILayout.FlexibleSpace();
            // Game speed, also on keys (1, 2, 3 and P unless changed in Settings).
            SpeedButton("||", 0f);
            SpeedButton("1x", 1f);
            SpeedButton("2x", 2f);
            SpeedButton("4x", 4f);
            Anchor("speed");
            GUILayout.Space(8f);
            if (GUILayout.Toggle(ShowHelp, "?", GUI.skin.button, GUILayout.Width(26f)) != ShowHelp) OpenHelp(!ShowHelp);
            Anchor("help");
            bool album = GUILayout.Toggle(ShowAlbum, "Album", GUI.skin.button, GUILayout.Width(70f));
            if (album != ShowAlbum) OpenAlbum(album);
            Anchor("album");
            bool requests = GUILayout.Toggle(ShowRequests, RequestsLabel(world), GUI.skin.button, GUILayout.Width(116f));
            if (requests != ShowRequests) OpenRequests(requests);
            Anchor("requests");
            if (world.Story == null || world.Story.MasteryOpen)
            {
                bool mastery = GUILayout.Toggle(ShowMastery, MasteryLabel(world), GUI.skin.button, GUILayout.Width(104f));
                if (mastery != ShowMastery) OpenMastery(mastery);
                Anchor("mastery");
            }
            else GUILayout.Space(108f); // the story opens Mastery at the end of chapter 2
            string label = eco.Contracts.Count > 0 && eco.Enabled ? "Money (" + eco.Contracts.Count + ")" : "Money";
            bool show = GUILayout.Toggle(ShowMoney, label, GUI.skin.button, GUILayout.Width(84f));
            if (show != ShowMoney) OpenMoneyMenu(show);
            Anchor("money");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void SpeedButton(string label, float scale)
        {
            bool on = Mathf.Approximately(runner.Sim.TimeScale, scale);
            if (GUILayout.Toggle(on, label, GUI.skin.button, GUILayout.Width(34f)) && !on) runner.Sim.TimeScale = scale;
        }

        private void DrawMoneyPanel(World world, float h)
        {
            var eco = world.Economy;
            const float pw = 420f;
            float ph = Mathf.Min(720f, _highlightsBottom - BelowTopBar);
            var r = Panel(new Rect(12f, BelowTopBar, pw, ph));
            AnchorRect("panel:money", r);
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            GUILayout.Label("Money", _headerStyle);

            bool storyRunning = world.Story != null && world.Story.Active;
            GUI.enabled = !world.InScenario && !storyRunning; // a scenario or the story decides whether money counts
            bool on = GUILayout.Toggle(eco.Enabled, " Money mode (off is the sandbox: everything free and unlocked)");
            GUI.enabled = true;
            if (on != eco.Enabled)
            {
                if (on && eco.Money == 0 && eco.Visitors == 0 && eco.Researched == 0) eco.StartMoneyMode();
                else eco.Enabled = on;
            }
            GUI.enabled = !storyRunning; // the story's last choice can turn it on; after that it is yours
            world.Chaos = GUILayout.Toggle(world.Chaos, " Chaos mode");
            GUI.enabled = true;
            if (world.Chaos) GUILayout.Label("Twice the events, three times the mutations, more escapes, and events pay double.", _smallStyle);
            _moneyScroll = GUILayout.BeginScrollView(_moneyScroll);
            if (!eco.Enabled)
            {
                GUILayout.Label("Switch money mode on to earn money from visitors, sales and buyers' orders, "
                    + "and to research new species and parts.", _smallStyle);
                DrawSandboxRules(world);
            }
            else
            {
                GUILayout.Label(string.Format("{0} in the bank. {1} visitors so far, {2} frogs sold.",
                    Economy.Format(eco.Money), eco.Visitors, eco.Sold), _labelStyle);
                Bar("Reputation", eco.Reputation / 100f, false, eco.Reputation.ToString("0"));
                GUILayout.Label(string.Format("Appeal {0:0}: {1:0.0} visitors a minute, each paying about {2}.",
                    eco.Appeal, eco.VisitorsPerMinute, Economy.Format(EconomySystem.VisitorPays(world))), _smallStyle);
                GUILayout.Label("Visitors like many species, hybrids, mutations and new species, plenty of frogs, "
                    + "and lots of different decorations and colours. Stressed frogs put them off; escapes hurt your reputation.", _smallStyle);
                GUILayout.Label(string.Format("Earned: visitors {0}, sales {1}, orders {2}{6}.   Spent: shop {3}, power {4}, upkeep {5}.",
                    Economy.Format(eco.EarnedVisitors), Economy.Format(eco.EarnedSales), Economy.Format(eco.EarnedContracts),
                    Economy.Format(eco.SpentShop), Economy.Format(eco.SpentPower), Economy.Format(eco.SpentUpkeep),
                    eco.EarnedBonus > 0 ? ", build bonuses " + Economy.Format(eco.EarnedBonus) : ""), _smallStyle);
                GUILayout.Space(8f);

                GUILayout.Label("Orders from buyers", _labelStyle);
                if (eco.Contracts.Count == 0) GUILayout.Label("None right now. New orders come every few minutes.", _smallStyle);
                foreach (var c in eco.Contracts)
                {
                    float minutes = (float)Math.Max(0.0, (c.Deadline - world.SimTime) / 60.0);
                    GUILayout.Label(string.Format("• {0} wants {1}{2}. Pays {3}. {4:0} min left.", c.Buyer, c.Describe(world),
                        c.Delivered > 0 ? " (" + c.Delivered + " given)" : "", Economy.Format(world.ContractPay(c)), Math.Ceiling(minutes)), _smallStyle);
                }
                if (eco.Contracts.Count > 0)
                    GUILayout.Label("Click a frog that fits and use its order button to hand it over.", _smallStyle);
                GUILayout.Space(8f);

                GUILayout.Label("Research (" + eco.ResearchPoints + " points)", _labelStyle);
                GUILayout.Label("Points come from new mutations and hybrids (2), registering a species (4), finished orders (1) "
                    + "and every " + EconomySystem.VisitorsPerPoint + " visitors (1).", _smallStyle);
                foreach (var info in Economy.AllResearch)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(info.Name + ": " + info.Description, _smallStyle, GUILayout.Width(250f));
                    if (eco.Has(info.Id)) GUILayout.Label("Done", _smallStyle, GUILayout.Width(110f));
                    else
                    {
                        GUI.enabled = eco.ResearchPoints >= info.Points && eco.Money >= info.Money;
                        if (GUILayout.Button(info.Points + " pts + " + Economy.Format(info.Money), GUILayout.Width(110f)))
                            tools.LastAction = eco.DoResearch(info.Id, out string why) ? "Researched " + info.Name + "!" : why;
                        GUI.enabled = true;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(tools.LastAction) && Time.unscaledTime - tools.LastActionTime < 8f) GUILayout.Label(tools.LastAction, _smallStyle);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", GUILayout.Width(60f))) ShowMoney = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static int MatchingContracts(World world, int i)
        {
            int n = 0;
            foreach (var c in world.Economy.Contracts) if (c.Matches(world, i)) n++;
            return n;
        }

        /// <summary>The inspector's Sell button and a button for each order this frog would fill.</summary>
        private void DrawFrogSales(World world, int i, int id)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Worth about " + Economy.Format(Economy.SaleValue(world, i)), _smallStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Sell", GUILayout.Width(60f))) tools.SellFrog(id);
            GUILayout.EndHorizontal();
            foreach (var c in world.Economy.Contracts.ToArray())
            {
                if (!c.Matches(world, i)) continue;
                if (GUILayout.Button(string.Format("Give to {0}'s order ({1}/{2}, pays {3})", c.Buyer.Replace("A ", "the "), c.Delivered + 1, c.Needed, Economy.Format(world.ContractPay(c)))))
                    tools.DeliverFrog(c.Id, id);
            }
        }
    }
}
