using System;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Goals panel: the goal board (see GameHud.Goals.cs), commissions (GameHud.Commissions.cs)
    /// and, in money mode, the requests (Phase 6, part 2): today's requests from regulars and buyers, the
    /// week's big request and any live visitor wish, each with its progress and reward, and the
    /// once-a-day free swap.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the Goals panel is showing.</summary>
        public bool ShowRequests;
        private Vector2 _requestsScroll;
        private string _requestsMessage = "";

        public void OpenRequests(bool open)
        {
            ShowRequests = open;
            if (!open) return;
            ShowMoney = false;
            ShowHealth = false;
            ShowPopulation = false;
            if (ShowBuild) OpenBuildMenu(false);
            _requestsMessage = "";
        }

        /// <summary>The Goals button's label, with how many goals and requests are open.</summary>
        private static string RequestsLabel(World world)
        {
            var board = world.Requests;
            int open = world.Economy.Enabled ? board.CountOpen : 0;
            if (GoalBoard.Available(world))
            {
                foreach (var goal in world.Goals.Active) if (goal != null) open++;
                if (world.Commissions.Active != null) open++;
                if (ExpeditionAsks(world)) open++;
                if (world.Troubles.Here) open++;
            }
            if (open == 0) return "Goals";
            return (board.LiveWish != null ? "Goals! (" : "Goals (") + open + ")";
        }

        /// <summary>The Goals panel's tabs.</summary>
        public enum GoalTab { Goals, Commissions, Requests, Culture, Expeditions, Trouble, Derby, Factions, Language, Inventions, Future, Beyond }

        private GoalTab _goalTab;

        /// <summary>Opens the Goals panel at one of its tabs.</summary>
        public void OpenGoals(GoalTab tab)
        {
            _goalTab = tab;
            _requestsScroll = Vector2.zero;
            OpenRequests(true);
        }

        private void DrawGoalTabs(World world)
        {
            GUILayout.BeginHorizontal();
            TabButton(GoalTab.Goals, "Goals");
            TabButton(GoalTab.Commissions, "Commissions");
            int open = world.Economy.Enabled ? world.Requests.CountOpen : 0;
            TabButton(GoalTab.Requests, open > 0 ? "Requests (" + open + ")" : "Requests");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            TabButton(GoalTab.Expeditions, GoalBoard.Available(world) && ExpeditionAsks(world) ? "Expeditions (!)" : "Expeditions");
            TabButton(GoalTab.Trouble, GoalBoard.Available(world) && world.Troubles.Here ? "Trouble (!)" : "Trouble");
            TabButton(GoalTab.Derby, "Derby");
            bool factions = FactionState.Active(world);
            if (factions)
            {
                // An awakened tank's own tabs get a row of their own once there are two.
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
            }
            if (CultureState.Active(world)) TabButton(GoalTab.Culture, "Culture");
            else if (_goalTab == GoalTab.Culture) _goalTab = GoalTab.Goals; // another tank was opened
            if (factions) TabButton(GoalTab.Factions, "Factions");
            else if (_goalTab == GoalTab.Factions) _goalTab = GoalTab.Goals;
            if (LanguageState.Active(world)) TabButton(GoalTab.Language, world.Language.Puzzle != null ? "Language (?)" : "Language");
            else if (_goalTab == GoalTab.Language) _goalTab = GoalTab.Goals;
            bool tech = TechState.Active(world), future = FutureState.Active(world);
            if (tech)
            {
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                TabButton(GoalTab.Inventions, "Inventions");
            }
            else if (_goalTab == GoalTab.Inventions) _goalTab = GoalTab.Goals;
            if (future) TabButton(GoalTab.Future, world.Future.Offers.Count > 0 ? "Future (!)" : "Future");
            else if (_goalTab == GoalTab.Future) _goalTab = GoalTab.Goals;
            if (BeyondState.Active(world)) TabButton(GoalTab.Beyond, "Beyond");
            else if (_goalTab == GoalTab.Beyond) _goalTab = GoalTab.Goals;
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        private void TabButton(GoalTab tab, string label)
        {
            if (!GUILayout.Toggle(_goalTab == tab, label, GUI.skin.button) || _goalTab == tab) return;
            _goalTab = tab;
            _requestsScroll = Vector2.zero;
            _requestsMessage = "";
        }

        /// <summary>The name the mini tutorials know a tab's panel by.</summary>
        private static string GoalPanelAnchor(GoalTab tab)
        {
            switch (tab)
            {
                case GoalTab.Culture: return "panel:culture";
                case GoalTab.Factions: return "panel:factions";
                case GoalTab.Language: return "panel:language";
                case GoalTab.Inventions: return "panel:tech";
                case GoalTab.Future: return "panel:future";
                case GoalTab.Beyond: return "panel:beyond";
                default: return "panel:requests";
            }
        }

        private void DrawRequests(World world, float h)
        {
            var board = world.Requests;
            const float pw = 460f;
            float ph = Mathf.Min(640f, _highlightsBottom - BelowTopBar);
            var r = Panel(new Rect(12f, BelowTopBar, pw, ph));
            AnchorRect(GoalPanelAnchor(_goalTab), r);
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            if (TitleRow("Goals")) ShowRequests = false;
            DrawGoalTabs(world);
            _requestsScroll = GUILayout.BeginScrollView(_requestsScroll);
            if (_goalTab == GoalTab.Goals) DrawGoalBoard(world);
            else if (_goalTab == GoalTab.Commissions) DrawCommissions(world);
            else if (_goalTab == GoalTab.Culture) DrawCulture(world);
            else if (_goalTab == GoalTab.Factions) DrawFactions(world);
            else if (_goalTab == GoalTab.Language) DrawLanguage(world);
            else if (_goalTab == GoalTab.Inventions) DrawTech(world);
            else if (_goalTab == GoalTab.Future) DrawFuture(world);
            else if (_goalTab == GoalTab.Beyond) DrawBeyond(world);
            else if (_goalTab == GoalTab.Expeditions) DrawExpeditions(world);
            else if (_goalTab == GoalTab.Trouble) DrawTroubles(world);
            else if (_goalTab == GoalTab.Derby) DrawDerby(world);
            else if (!world.Economy.Enabled)
                GUILayout.Label("Requests come in money mode: small jobs from regulars, visitors and buyers that pay a bonus.", _smallStyle);
            else
            {
                GUILayout.Label("Three new requests arrive each day and stay for " + RequestBoard.StackDays + " days, so missing a day costs nothing. "
                    + "They finish by themselves as you play and pay a bonus. Finished so far: " + board.Completed + ".", _smallStyle);
                DrawShowButton(world);
                GUILayout.Space(4f);
                var live = board.LiveWish;
                if (live != null)
                {
                    float left = (float)Math.Max(0.0, live.Deadline - world.SimTime);
                    GUILayout.Label("Visitor wish", _labelStyle);
                    var old = GUI.color;
                    TintText(GameSettings.Warn);
                    GUILayout.Label(live.Giver + " " + live.Describe() + "!", _labelStyle);
                    EndTint(old);
                    if (live.A >= RequestBoard.WishOutfit && CultureState.Active(world))
                        GUILayout.Label("Nobody has one right now. You can order it in Culture.", _smallStyle);
                    GUILayout.Label(string.Format("{0}:{1:00} left. Pays {2}.", (int)(left / 60f), (int)(left % 60f), live.RewardText()), _smallStyle);
                    GUILayout.Space(6f);
                }
                var weekly = board.WeeklyRequest;
                if (weekly != null)
                {
                    GUILayout.Label("This week's big request", _labelStyle);
                    DrawRequest(world, weekly);
                    GUILayout.Space(6f);
                }
                GUILayout.Label("Daily requests", _labelStyle);
                int dailies = 0;
                foreach (var q in board.Open.ToArray())
                {
                    if (q.Live || q.Weekly) continue;
                    dailies++;
                    DrawRequest(world, q);
                }
                if (dailies == 0) GUILayout.Label("All done! New requests arrive tomorrow.", _smallStyle);
                GUILayout.Label(board.RerollUsedToday ? "Today's free swap is used." : "You can swap one request a day for free.", _smallStyle);
            }
            GUILayout.EndScrollView();
            if (_requestsMessage.Length > 0) GUILayout.Label(_requestsMessage, _smallStyle);
            GUILayout.EndArea();
        }

        private void DrawRequest(World world, Request q)
        {
            var board = world.Requests;
            GUILayout.Label(q.Giver + ": " + q.Describe() + ".", _smallStyle);
            GUILayout.BeginHorizontal();
            Bar(q.Weekly ? "Week" : AgeWord(board, q), q.Share, false, Mathf.Min(q.Progress, q.Target).ToString("0") + " / " + q.Target);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Pays " + q.RewardText(), _smallStyle);
            GUILayout.FlexibleSpace();
            if (!q.Weekly)
            {
                GUI.enabled = !board.RerollUsedToday;
                if (GUILayout.Button("Swap", GUILayout.Width(56f)))
                    _requestsMessage = board.Reroll(world, q.Id, out string why) ? "Swapped for something new." : why;
                GUI.enabled = true;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        /// <summary>"Today", "Yesterday" or "2 days ago", for how old a daily request is.</summary>
        private static string AgeWord(RequestBoard board, Request q)
        {
            int age = board.Today - q.Day;
            return age <= 0 ? "Today" : age == 1 ? "Yesterday" : age + " days ago";
        }
    }
}
