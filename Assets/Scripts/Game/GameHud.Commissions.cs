using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Commissions tab of the Goals panel (Phase 9, part 2): three clients to pick from, or the
    /// brief being worked on with what is done, the judge's notes so far and the opening night.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _commissionMessage = "";
        /// <summary>The commission whose "drop it" was pressed once, waiting for a second press.</summary>
        private Commission _dropping;

        private void DrawCommissions(World world)
        {
            var board = world.Commissions;
            if (world.InScenario)
            {
                GUILayout.Label("Clients wait outside during a scenario.", _smallStyle);
                return;
            }
            if (!GoalBoard.Available(world))
            {
                GUILayout.Label("Clients come once the shop has a name, a little later in the story.", _smallStyle);
                return;
            }
            var active = board.Active;
            if (active != null) DrawBrief(world, active);
            else DrawClients(world);

            if (_commissionMessage.Length > 0) GUILayout.Label(_commissionMessage, _smallStyle);
            if (board.Finished > 0)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Past work: " + board.Finished + " finished, " + board.Stars + (board.Stars == 1 ? " star" : " stars"), _labelStyle);
                for (int k = board.Past.Count - 1; k >= 0 && k >= board.Past.Count - 8; k--)
                {
                    var past = board.Past[k];
                    var client = CommissionBoard.Clients[past.Client];
                    GUILayout.Label("• " + client.Title + ", for " + client.Name + ": " + StarText(past.Stars), _smallStyle);
                }
            }
        }

        private void DrawClients(World world)
        {
            var board = world.Commissions;
            GUILayout.Label("A client brings a brief. You build a new exhibit for it anywhere in the tank, raise the frogs, then hold an opening night for the judge. "
                + "There is no time limit, and dropping one is free.", _smallStyle);
            GUILayout.Space(4f);
            for (int k = 0; k < board.Offers.Count; k++)
            {
                var c = board.Offers[k];
                GUILayout.Label(c.Info.Title, _labelStyle);
                GUILayout.Label(c.SizeName + " commission from " + FromWho(c) + ".", _smallStyle);
                GUILayout.Label("\"" + c.Info.Text + "\"", _smallStyle);
                foreach (var line in c.Brief) GUILayout.Label("• " + line.Describe(), _smallStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Three stars: " + CommissionBoard.RewardText(world, c.Size, 3) + ".", _smallStyle, GUILayout.Width(330f));
                GUILayout.FlexibleSpace();
                bool take = GUILayout.Button("Take it", GUILayout.Width(70f));
                GUILayout.EndHorizontal();
                GUILayout.Space(8f);
                if (!take) continue;
                board.Take(world, k);
                _commissionMessage = "";
                break; // the other offers are gone now
            }
            if (GUILayout.Button("Ask for other clients", GUILayout.Width(180f))) board.MakeOffers(world);
        }

        /// <summary>The client in the middle of a sentence: "the zoo", "an architect".</summary>
        private static string FromWho(Commission c) => char.ToLowerInvariant(c.Info.Name[0]) + c.Info.Name.Substring(1);

        private void DrawBrief(World world, Commission c)
        {
            var board = world.Commissions;
            var report = board.Report ?? board.Look(world);
            GUILayout.Label(c.Info.Title, _labelStyle);
            GUILayout.Label(c.SizeName + " commission from " + FromWho(c) + ". \"" + c.Info.Text + "\"", _smallStyle);
            GUILayout.Space(4f);
            for (int k = 0; k < c.Brief.Count; k++)
            {
                var line = c.Brief[k];
                bool done = report.Have[k] >= line.Target;
                var old = GUI.color;
                if (done) TintText(GameSettings.Good);
                GUILayout.Label((done ? "[done] " : "[  ] ") + line.Describe() + (done || line.Need == BriefNeed.Water ? "" : "   (" + report.Have[k] + " / " + line.Target + ")"), _smallStyle);
                EndTint(old);
            }
            GUILayout.Label("Only pieces placed since you took this count, and they must be within " + CommissionBoard.ExhibitRadius.ToString("0") + " m of the exhibit's middle.", _smallStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("In the exhibit: " + report.Pieces + (report.Pieces == 1 ? " piece" : " pieces") + (report.Outside > 0 ? ". Too far away to count: " + report.Outside : "") + ".", _smallStyle, GUILayout.Width(330f));
            GUILayout.FlexibleSpace();
            GUI.enabled = report.Pieces > 0;
            if (GUILayout.Button("Look at it", GUILayout.Width(80f))) LookAtExhibit(world, report);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);

            if (c.IsOpen)
            {
                float left = (float)Math.Max(0.0, c.OpenUntil - world.SimTime);
                GUILayout.Label(string.Format("Opening night! {0}:{1:00} left.", (int)(left / 60f), (int)(left % 60f)), _labelStyle);
                GUILayout.Label(CommissionBoard.ActName(c.Act) + ". The judge is counting the frogs at the exhibit: about "
                    + Mathf.CeilToInt(CommissionBoard.GuestsWanted(world)) + " at a time is plenty.", _smallStyle);
                return;
            }

            bool judged = c.LastScore >= 0;
            GUILayout.Label("The judge's notes so far: " + report.Points + " of 80", _labelStyle);
            DrawNotes(report.Notes);
            GUILayout.Label("The opening night adds up to 20 more. Stars at " + CommissionBoard.StarsAt[0] + ", " + CommissionBoard.StarsAt[1] + " and " + CommissionBoard.StarsAt[2] + ".", _smallStyle);
            GUILayout.Space(6f);

            if (judged)
            {
                int stars = CommissionBoard.StarsFor(c.BestScore);
                GUILayout.Label("Last opening: " + c.LastScore + " of 100. Best: " + c.BestScore + ".", _labelStyle);
                if (board.LastNight != null)
                    foreach (var note in board.LastNight)
                        if (note.Tip.Length > 0 && !report.Notes.Exists(n => n.Name == note.Name)) GUILayout.Label("• " + note.Name + " " + note.Points + " / " + note.Most + ". " + note.Tip, _smallStyle);
                if (stars > 0)
                {
                    GUILayout.Label("Hand it over now for " + stars + (stars == 1 ? " star: " : " stars: ") + CommissionBoard.RewardText(world, c.Size, stars) + ". Or improve it and open again.", _smallStyle);
                    if (GUILayout.Button("Hand it over", GUILayout.Width(120f)) && board.Finish(world))
                    {
                        _commissionMessage = "";
                        UiAudio.Play(UiSound.Done);
                    }
                }
                GUILayout.Space(6f);
            }

            GUILayout.Label("Open the exhibit with:", _labelStyle);
            for (int k = 0; k < 3; k++)
            {
                var act = (OpeningAct)k;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(CommissionBoard.ActName(act), GUILayout.Width(120f)))
                {
                    _commissionMessage = board.Open(world, act, out string why) ? "" : why;
                    if (_commissionMessage.Length == 0 && board.Report != null) LookAtExhibit(world, board.Report);
                }
                GUILayout.Label(CommissionBoard.ActText(act), _smallStyle);
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(6f);
            if (GUILayout.Button(_dropping == c ? "Sure? Press again to drop it" : "Drop this commission", GUILayout.Width(210f)))
            {
                if (_dropping == c) { board.Drop(world); _dropping = null; _commissionMessage = "Dropped. What you built is still yours."; }
                else _dropping = c;
            }
        }

        private void DrawNotes(List<JudgeNote> notes)
        {
            foreach (var note in notes)
                GUILayout.Label("• " + note.Name + " " + note.Points + " / " + note.Most + (note.Tip.Length > 0 ? ". " + note.Tip : ""), _smallStyle);
        }

        /// <summary>Flies the camera to the middle of the exhibit.</summary>
        private void LookAtExhibit(World world, ExhibitReport report)
        {
            var orbit = Orbit;
            if (orbit == null) return;
            tools.SelectedAgentId = 0;
            orbit.following = false;
            orbit.Focus(new Vector3(report.X, world.Terrain.HeightAt(report.X, report.Z), report.Z));
        }

        /// <summary>The commission's line in the small goal list, or null.</summary>
        private static string CommissionLine(World world)
        {
            var c = world.Commissions.Active;
            if (c == null) return null;
            if (c.IsOpen)
            {
                int left = (int)Math.Max(0.0, c.OpenUntil - world.SimTime);
                return string.Format("• Opening night: {0}  ({1}:{2:00} left)", c.Info.Title, left / 60, left % 60);
            }
            var report = world.Commissions.Report;
            return "• " + c.Info.Title + " for " + c.Info.Name + (report == null ? "" : "  (" + report.LinesMet + " / " + c.Brief.Count + " of the brief)");
        }
    }
}
