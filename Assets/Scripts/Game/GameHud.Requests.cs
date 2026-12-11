using System;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Requests panel (Phase 6, part 2): today's requests from regulars and buyers, the
    /// week's big request and any live visitor wish, each with its progress and reward, and the
    /// once-a-day free swap.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the Requests panel is showing.</summary>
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

        /// <summary>The Requests button's label, with how many are open.</summary>
        private static string RequestsLabel(World world)
        {
            var board = world.Requests;
            if (!world.Economy.Enabled || board.CountOpen == 0) return "Requests";
            return (board.LiveWish != null ? "Requests! (" : "Requests (") + board.CountOpen + ")";
        }

        private void DrawRequests(World world, float h)
        {
            var board = world.Requests;
            const float pw = 460f;
            float ph = Mathf.Min(640f, _highlightsBottom - BelowTopBar);
            var r = Panel(new Rect(12f, BelowTopBar, pw, ph));
            AnchorRect("panel:requests", r);
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            GUILayout.Label("Requests", _headerStyle);
            if (!world.Economy.Enabled)
            {
                GUILayout.Label("Requests come in money mode: small jobs from regulars, visitors and buyers that pay a bonus.", _smallStyle);
            }
            else
            {
                GUILayout.Label("Three new requests arrive each day and stay for " + RequestBoard.StackDays + " days, so missing a day costs nothing. "
                    + "They finish by themselves as you play and pay a bonus. Finished so far: " + board.Completed + ".", _smallStyle);
                DrawShowButton(world);
                GUILayout.Space(4f);
                _requestsScroll = GUILayout.BeginScrollView(_requestsScroll);
                var live = board.LiveWish;
                if (live != null)
                {
                    float left = (float)Math.Max(0.0, live.Deadline - world.SimTime);
                    GUILayout.Label("Visitor wish", _labelStyle);
                    var old = GUI.color;
                    GUI.color = GameSettings.Warn;
                    GUILayout.Label(live.Giver + " " + live.Describe() + "!", _labelStyle);
                    GUI.color = old;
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
                GUILayout.EndScrollView();
                GUILayout.Label(board.RerollUsedToday ? "Today's free swap is used." : "You can swap one request a day for free.", _smallStyle);
            }
            if (_requestsMessage.Length > 0) GUILayout.Label(_requestsMessage, _smallStyle);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", GUILayout.Width(60f))) ShowRequests = false;
            GUILayout.EndHorizontal();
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
