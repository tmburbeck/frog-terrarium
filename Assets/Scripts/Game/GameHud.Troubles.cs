using System;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Trouble tab of the Goals panel (Phase 9, part 4): how often it comes, what to have ready,
    /// the plan, and how the last one went. See <see cref="TroubleBoard"/>.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _troubleMessage = "";
        private TroubleNeed[] _troubleSeen;
        private readonly int[] _troubleHave = new int[TroubleBoard.NeedsEach];
        private float _troubleCheckedAt = -1f;

        private void DrawTroubles(World world)
        {
            if (world.InScenario)
            {
                GUILayout.Label("No extra trouble comes during a scenario.", _smallStyle);
                return;
            }
            if (!GoalBoard.Available(world))
            {
                GUILayout.Label("Ordinary trouble starts once the shop has a name, a little later in the story.", _smallStyle);
                return;
            }
            var board = world.Troubles;
            // What a button does waits until everything is drawn, so nothing changes half way through.
            Action act = null;
            GUILayout.Label("How often", _labelStyle);
            int level = GUILayout.Toolbar((int)board.Level, TroubleBoard.LevelNames);
            if (level != (int)board.Level) act = () => { board.SetLevel(world, (TroubleLevel)level); _troubleMessage = ""; };
            GUILayout.Label(LevelText(board.Level) + " It never does lasting harm: no frog dies or gets out because of it, and you can sit any of it out.", _smallStyle);
            GUILayout.Space(6f);
            if (board.Warned) DrawWarning(world, board, ref act);
            else if (board.Running) DrawRunning(board);
            else if (board.Level != TroubleLevel.Off) GUILayout.Label("All quiet. You will get a warning before anything happens.", _labelStyle);
            if (_troubleMessage.Length > 0) GUILayout.Label(_troubleMessage, _smallStyle);
            if (board.LastScore >= 0)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Last time: " + TroubleBoard.All[(int)board.LastKind].Name.ToLowerInvariant() + ", " + board.LastScore + " points, "
                    + StarText(TroubleBoard.StarsFor(board.LastScore)), _smallStyle);
                GUILayout.Label("Handled so far: " + board.Handled + ", with " + board.Stars + (board.Stars == 1 ? " star." : " stars."), _smallStyle);
            }
            act?.Invoke();
        }

        private static string LevelText(TroubleLevel level)
        {
            switch (level)
            {
                case TroubleLevel.Off: return "Nothing comes.";
                case TroubleLevel.Calm: return "Mild trouble, about every 40 minutes.";
                case TroubleLevel.Normal: return "Real weather, about every 20 minutes. Pays a quarter more.";
                default: return "Rough, about every 10 minutes. Pays half as much again.";
            }
        }

        private void DrawWarning(World world, TroubleBoard board, ref Action act)
        {
            var info = board.Info;
            GUILayout.Label(info.Warning + ", in " + Clock(board.Left), _labelStyle);
            GUILayout.Label(info.Effect, _smallStyle);
            GUILayout.Space(4f);
            GUILayout.Label("What helps", _labelStyle);
            CountTroubleNeeds(world, board);
            for (int k = 0; k < board.Needs.Length; k++)
            {
                var need = board.Needs[k];
                bool ready = _troubleHave[k] >= need.Target;
                GUILayout.Label((ready ? "✓ " : "• ") + char.ToUpperInvariant(TroubleBoard.CheckText(need)[0]) + TroubleBoard.CheckText(need).Substring(1)
                    + (ready ? "" : "  (" + _troubleHave[k] + " now)"), _smallStyle);
            }
            GUILayout.Label((board.SchoolHelps(world) ? "✓ Your " : "• A ") + TankBuild.Schools[(int)info.School].Name + " build "
                + (board.SchoolHelps(world) ? "helps with this." : "would help with this (" + TroubleBoard.SchoolNeeds + " nodes in Mastery)."), _smallStyle);
            GUILayout.Space(4f);
            GUILayout.Label("The plan", _labelStyle);
            for (int k = 0; k < info.Plans.Length; k++)
            {
                int plan = k;
                var p = info.Plans[k];
                float price = TroubleBoard.PriceOf(world, p);
                string cost = p.Price > 0f && world.Economy.Enabled ? " (" + Economy.Format(price) + ")" : "";
                if (GUILayout.Toggle(board.Plan == k, p.Name + cost, GUI.skin.button) && board.Plan != k)
                    act = () => _troubleMessage = board.PickPlan(world, plan, out string why) ? "" : why;
                GUILayout.Label(p.Text + " Worth " + board.PlanWorth(world, k) + " of " + TroubleBoard.PlanPoints + " points now.", _smallStyle);
            }
            GUILayout.Space(4f);
            GUILayout.Label("Ready: " + Mathf.RoundToInt(board.ReadyPoints(world)) + " points. How the frogs feel while it lasts adds up to " + TroubleBoard.FrogPoints + " more.", _labelStyle);
            GUILayout.Label("Three stars: " + board.RewardText(world, 3) + ".", _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ready, let it come", GUILayout.Width(160f))) act = () => board.Begin(world);
            if (GUILayout.Button("Sit this one out", GUILayout.Width(140f))) act = () => { board.SitOut(world); _troubleMessage = "It passed by."; };
            GUILayout.EndHorizontal();
        }

        /// <summary>Counts the tank's pieces twice a second, not several times a frame.</summary>
        private void CountTroubleNeeds(World world, TroubleBoard board)
        {
            if (Event.current.type != EventType.Layout) return;
            if (_troubleSeen == board.Needs && Time.unscaledTime < _troubleCheckedAt + 0.5f && Time.unscaledTime >= _troubleCheckedAt) return;
            _troubleSeen = board.Needs;
            _troubleCheckedAt = Time.unscaledTime;
            for (int k = 0; k < _troubleHave.Length; k++) _troubleHave[k] = TroubleBoard.Have(world, board.Needs[k].Check);
        }

        private void DrawRunning(TroubleBoard board)
        {
            GUILayout.Label(board.Info.Name + "! Over in " + Clock(board.Left), _labelStyle);
            GUILayout.Label(board.Info.Effect, _smallStyle);
            GUILayout.Label("Plan: " + board.Chosen.Name + ".", _smallStyle);
            GUILayout.Label("Being ready: " + Mathf.RoundToInt(board.Ready) + " points.", _smallStyle);
            GUILayout.Label("The frogs so far: " + Mathf.RoundToInt(board.FrogScore) + " of " + TroubleBoard.FrogPoints + " points. You can still help them.", _smallStyle);
        }

        private static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return string.Format("{0}:{1:00}", s / 60, s % 60);
        }

        /// <summary>Trouble's line in the small list at the top left, or null.</summary>
        private static string TroubleLine(World world)
        {
            var b = world.Troubles;
            if (!b.Here) return null;
            return b.Running ? "• " + b.Info.Name + "!  (" + Clock(b.Left) + " left)" : "• " + b.Info.Warning + "  (" + Clock(b.Left) + ")";
        }
    }
}
