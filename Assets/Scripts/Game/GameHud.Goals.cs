using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The goal board on screen (Phase 9, part 1): the goals at the top of the Goals panel (picked
    /// ones with their progress, and three offers for every empty place), the player's own goals, and
    /// the small list of picked goals at the top left while no menu is open.
    /// </summary>
    public sealed partial class GameHud
    {
        private const float GoalListWidth = 340f;
        private const string GoalListKey = "FrogTerrarium.GoalList";
        private string _ownGoal = "";
        private int _goalListOpen = -1; // -1 = not read from the player's settings yet
        /// <summary>Whether the goal list shows this frame, so the alerts can keep out of its way.</summary>
        private bool _goalListShown;

        private bool GoalListOpen
        {
            get
            {
                if (_goalListOpen < 0) _goalListOpen = PlayerPrefs.GetInt(GoalListKey, 1);
                return _goalListOpen == 1;
            }
            set
            {
                _goalListOpen = value ? 1 : 0;
                PlayerPrefs.SetInt(GoalListKey, _goalListOpen);
            }
        }

        /// <summary>Whether the goal list belongs on screen: nothing else is using that corner or the middle.</summary>
        private bool WantsGoalList(World world)
        {
            if (LeftPanelOpen || ShowSpeciesBook || ShowMastery || ShowAlbum || ShowNewGame || ShowFiles || ShowSettings || ShowHelp) return false;
            if (!GoalBoard.Available(world) || (world.Scenario != null && world.Scenario.Info != null)) return false;
            return !world.Goals.Blank || world.Commissions.Active != null || ExpeditionLine(world) != null || world.Troubles.Here || DerbyLine(world) != null;
        }

        /// <summary>The goals part of the Goals panel.</summary>
        private void DrawGoalBoard(World world)
        {
            var board = world.Goals;
            if (world.InScenario)
            {
                GUILayout.Label("This scenario has goals of its own. The goal board comes back when it is over.", _smallStyle);
                return;
            }
            if (!GoalBoard.Available(world)) return; // early in the story, Mo is the one with the plan

            string next = board.ToNextRank > 0 ? " (" + board.ToNextRank + (board.ToNextRank == 1 ? " point" : " points") + " to the next rank)" : "";
            GUILayout.Label("Keeper rank: " + board.Rank + next, _labelStyle);
            GUILayout.Label("Goals have no time limit, and skipping them costs nothing. Finished so far: " + board.FinishedTotal + ".", _smallStyle);
            GUILayout.Space(4f);
            for (int s = 0; s < GoalBoard.Sizes; s++)
            {
                var size = (GoalSize)s;
                var goal = board.Active[s];
                GUILayout.Label(GoalBoard.SizeName(size) + (goal == null ? ": pick one" : ""), _labelStyle);
                if (goal != null) DrawPickedGoal(world, goal);
                else DrawOffers(world, size);
                GUILayout.Label("Gives " + GoalBoard.RewardText(world, size) + ".", _smallStyle);
                GUILayout.Space(8f);
            }
            DrawOwnGoals(board);
        }

        private void DrawPickedGoal(World world, TankGoal goal)
        {
            GUILayout.Label(goal.Describe(world) + ".", _smallStyle);
            string hint = goal.Hint();
            if (hint.Length > 0) GUILayout.Label("Tip: " + hint, _smallStyle);
            GUILayout.BeginHorizontal();
            Bar("Progress", goal.Share, false, GoalCount(goal));
            if (GUILayout.Button("Put aside", GUILayout.Width(80f))) world.Goals.PutAside(world, goal.Size);
            GUILayout.EndHorizontal();
        }

        private void DrawOffers(World world, GoalSize size)
        {
            var offers = world.Goals.Offers[(int)size];
            if (offers.Count == 0) GUILayout.Label("Nothing to suggest right now. New ideas come as your tank changes.", _smallStyle);
            for (int k = 0; k < offers.Count; k++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("• " + offers[k].Describe(world), _smallStyle, GUILayout.Width(340f));
                GUILayout.FlexibleSpace();
                bool pick = GUILayout.Button("Pick", GUILayout.Width(56f));
                GUILayout.EndHorizontal();
                if (!pick) continue;
                world.Goals.Pick(world, size, k);
                break; // the other offers are gone now
            }
        }

        private void DrawOwnGoals(GoalBoard board)
        {
            GUILayout.Label("Your own goals", _labelStyle);
            bool full = board.Own.Count >= GoalBoard.MaxOwn; // before Done can make room: IMGUI needs the same controls all through a click
            for (int k = 0; k < board.Own.Count; k++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("• " + board.Own[k], _smallStyle, GUILayout.Width(330f));
                GUILayout.FlexibleSpace();
                bool done = GUILayout.Button("Done", GUILayout.Width(56f));
                GUILayout.EndHorizontal();
                if (!done) continue;
                board.RemoveOwn(k);
                UiAudio.Play(UiSound.Done);
                break;
            }
            if (full) return;
            GUILayout.BeginHorizontal();
            _ownGoal = GUILayout.TextField(_ownGoal, GoalBoard.MaxOwnLength, GUILayout.Width(330f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Add", GUILayout.Width(56f)) && board.AddOwn(_ownGoal))
            {
                _ownGoal = "";
                GUIUtility.keyboardControl = 0;
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>"3 / 5", or minutes for goals that ask for time.</summary>
        private static string GoalCount(TankGoal goal)
        {
            int now = Mathf.Min(Mathf.FloorToInt(goal.Progress), goal.Target);
            return now + " / " + goal.Target + (goal.Kind == TankGoalKind.HappyMix || goal.Kind == TankGoalKind.LongPeace ? " min" : "");
        }

        /// <summary>The picked goals, small, at the top left. It can be folded away.</summary>
        private void DrawGoalList(World world)
        {
            if (!_goalListShown) return;
            var board = world.Goals;
            float textWidth = GoalListWidth - 20f, height = 36f;
            var lines = new System.Collections.Generic.List<string>();
            if (GoalListOpen)
            {
                foreach (var goal in board.Active)
                    if (goal != null) lines.Add("• " + goal.Describe(world) + "  (" + GoalCount(goal) + ")");
                string commission = CommissionLine(world);
                if (commission != null) lines.Add(commission);
                string expedition = ExpeditionLine(world);
                if (expedition != null) lines.Add(expedition);
                string trouble = TroubleLine(world);
                if (trouble != null) lines.Add(trouble);
                string derby = DerbyLine(world);
                if (derby != null) lines.Add(derby);
                foreach (string own in board.Own) lines.Add("• " + own);
                if (board.NeedsPick) lines.Add(lines.Count == 0 ? "Pick something to aim for in Goals." : "There is room for another goal.");
                foreach (string line in lines) height += _smallStyle.CalcHeight(new GUIContent(line), textWidth) + 4f;
            }
            var r = Panel(new Rect(12f, BelowTopBar, GoalListWidth, height));
            GUI.Label(new Rect(r.x + 10f, r.y + 7f, 150f, 22f), "Goals", _labelStyle);
            if (GUI.Button(new Rect(r.xMax - 126f, r.y + 6f, 56f, 22f), "Open")) OpenRequests(true);
            if (GUI.Button(new Rect(r.xMax - 64f, r.y + 6f, 56f, 22f), GoalListOpen ? "Hide" : "Show")) GoalListOpen = !GoalListOpen;
            float y = r.y + 33f;
            foreach (string line in lines)
            {
                float lh = _smallStyle.CalcHeight(new GUIContent(line), textWidth);
                GUI.Label(new Rect(r.x + 10f, y, textWidth, lh), line, _smallStyle);
                y += lh + 4f;
            }
        }
    }
}
