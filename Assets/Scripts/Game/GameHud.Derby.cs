using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Derby tab of the Goals panel (Phase 9, part 5): the course, the racer and its training, and
    /// how the last race went; plus the small panel shown while a race is on, and the dots that show
    /// the course in the tank. See <see cref="DerbyBoard"/>.
    /// </summary>
    public sealed partial class GameHud
    {
        private const int DerbyListed = 12;
        private static readonly string[] GroundNames = { "open ground", "water", "climbing", "playground" };
        private static readonly Color[] GroundColours =
        {
            new Color(1f, 0.95f, 0.75f), new Color(0.35f, 0.7f, 1f), new Color(1f, 0.6f, 0.25f), new Color(1f, 0.45f, 0.85f),
        };

        private string _derbyMessage = "";
        private int _derbyFrog;
        private int _derbyTactic = (int)RaceTactic.Steady;
        private List<KeyValuePair<int, float>> _derbyList = new List<KeyValuePair<int, float>>();
        private World _derbyWorld;
        private float _derbyListedAt = -1f;
        private bool _raceShown;

        private void DrawDerby(World world)
        {
            if (!GoalBoard.Available(world))
            {
                GUILayout.Label(world.InScenario ? "There is no derby during a scenario." : "The derby starts once the shop has a name, a little later in the story.", _smallStyle);
                return;
            }
            var board = world.Derby;
            ListRacers(world, board);
            // What a button does waits until everything is drawn, so nothing changes half way through.
            Action act = null;
            GUILayout.Label("Race your frogs against Sheen Pets on a course you lay out yourself. Entering is free, and losing costs nothing.", _smallStyle);
            GUILayout.Space(4f);
            DrawDerbyCup(world, board);
            GUILayout.Space(6f);
            if (board.On) GUILayout.Label("A race is on!", _labelStyle);
            else
            {
                DrawDerbyCourse(world, board, ref act);
                GUILayout.Space(6f);
                DrawDerbyRacer(world, board, ref act);
            }
            if (_derbyMessage.Length > 0) GUILayout.Label(_derbyMessage, _smallStyle);
            if (board.Last != null) DrawDerbyResult(board.Last);
            act?.Invoke();
        }

        /// <summary>Works out who would be fastest once a second, not several times a frame.</summary>
        private void ListRacers(World world, DerbyBoard board)
        {
            if (Event.current.type != EventType.Layout) return;
            if (_derbyWorld == world && Time.unscaledTime < _derbyListedAt + 1f && Time.unscaledTime >= _derbyListedAt) return;
            if (_derbyWorld != world) { _derbyFrog = 0; _derbyMessage = ""; }
            _derbyWorld = world;
            _derbyListedAt = Time.unscaledTime;
            _derbyList = board.Fastest(world, DerbyListed);
            if (world.Agents.IndexOf(_derbyFrog) < 0) _derbyFrog = _derbyList.Count > 0 ? _derbyList[0].Key : 0;
        }

        private void DrawDerbyCup(World world, DerbyBoard board)
        {
            GUILayout.Label("Next: " + board.NextTitle + (board.Grudge ? "" : "  (cup " + (board.CupsWon + 1) + " of " + DerbyBoard.Cups.Length + ")"), _labelStyle);
            GUILayout.Label(board.Grudge ? "You have all their cups, and they want them back. Every one you win makes them train harder." : board.NextCup.Text, _smallStyle);
            foreach (var need in board.CourseNeeds(world)) GUILayout.Label((need.Value ? "✓ " : "• ") + need.Key, _smallStyle);
            GUILayout.Label("Their frogs have about " + Mathf.RoundToInt(board.NextLevel) + " in each skill. Winning gives " + board.RewardText(world) + ".", _smallStyle);
        }

        private void DrawDerbyCourse(World world, DerbyBoard board, ref Action act)
        {
            var course = board.Course(world);
            GUILayout.Label("Your course", _labelStyle);
            if (course.Ready)
            {
                string line = course.Length.ToString("0") + " m, " + course.Flags.Count + " flags: ";
                bool first = true;
                for (int g = 0; g < 4; g++)
                {
                    int share = Mathf.RoundToInt(course.Share[g] * 100f);
                    if (share == 0) continue;
                    line += (first ? "" : ", ") + share + "% " + GroundNames[g];
                    first = false;
                }
                GUILayout.Label(line + ". The dots in the tank show it.", _smallStyle);
            }
            else GUILayout.Label(course.Problem, _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Place flags", GUILayout.Width(110f)))
                act = () => { OpenBuildMenu(true); tools.ChooseBuildPart(PartKind.RaceFlag); ShowPiece(PartKind.RaceFlag); };
            if (course.Flags.Count == 0 && GUILayout.Button(new GUIContent("Lay a simple one here", "Five flags round the middle of your view. Move them as you like."), GUILayout.Width(170f)))
            {
                var at = LookingAt();
                act = () => _derbyMessage = board.LayCourse(world, at.x, at.z, out string why) ? "" : why;
            }
            GUILayout.EndHorizontal();
        }

        private void DrawDerbyRacer(World world, DerbyBoard board, ref Action act)
        {
            GUILayout.Label("Your racer", _labelStyle);
            if (_derbyList.Count == 0) { GUILayout.Label("You need a frog that has left the water and grown a little.", _smallStyle); return; }
            GUILayout.Label("Fastest on this course first, with a rough guess at the time.", _smallStyle);
            for (int k = 0; k < _derbyList.Count; k += 3)
            {
                GUILayout.BeginHorizontal();
                for (int j = k; j < k + 3 && j < _derbyList.Count; j++)
                {
                    int id = _derbyList[j].Key;
                    if (GUILayout.Toggle(_derbyFrog == id, SpeciesCatalog.FrogName(id) + "  " + _derbyList[j].Value.ToString("0") + " s", GUI.skin.button, GUILayout.Width(134f)) && _derbyFrog != id)
                        act = () => { _derbyFrog = id; _derbyMessage = ""; };
                }
                GUILayout.EndHorizontal();
            }
            int picked = tools.SelectedAgentId;
            if (picked != 0 && picked != _derbyFrog && DerbyBoard.CanEverRace(world, picked)
                && GUILayout.Button("Use the frog I clicked, " + SpeciesCatalog.FrogName(picked), GUILayout.Width(300f)))
                act = () => { _derbyFrog = picked; _derbyMessage = ""; };

            int frog = _derbyFrog, i = world.Agents.IndexOf(frog);
            if (i < 0) return;
            var trained = board.Find(frog);
            GUILayout.Space(4f);
            string record = trained != null && trained.Races > 0 ? "  (" + trained.Wins + " won of " + trained.Races + ")" : "";
            GUILayout.Label(SpeciesCatalog.FrogName(frog) + ", " + Words.InText(SpeciesCatalog.FrogOf(world.Agents, i).Name) + record, _labelStyle);
            for (int s = 0; s < DerbyBoard.Skills; s++)
            {
                float skill = board.SkillOf(world, frog, (RaceSkill)s), learnt = trained != null ? trained.Learnt[s] : 0f;
                Bar(DerbyBoard.SkillNames[s], skill / 100f, false, Mathf.RoundToInt(skill) + (learnt >= 0.5f ? " (+" + Mathf.RoundToInt(learnt) + ")" : ""));
            }

            float total = trained != null ? trained.Total : 0f;
            int focus = trained != null ? trained.Focus : -1;
            GUILayout.Label("Training: " + Mathf.RoundToInt(total) + " of " + (int)DerbyBoard.MaxLearnt + " points learnt. It trains by itself, so choose where they go.", _smallStyle);
            GUILayout.BeginHorizontal();
            for (int s = -1; s < DerbyBoard.Skills; s++)
            {
                int skill = s;
                if (GUILayout.Toggle(focus == s, s < 0 ? "Rest" : DerbyBoard.SkillNames[s], GUI.skin.button) && focus != s)
                    act = () => _derbyMessage = board.Train(world, frog, skill, out string why) ? "" : why;
            }
            GUILayout.EndHorizontal();
            if (focus >= 0)
                GUILayout.Label("Learning " + board.TrainingRate(world, (RaceSkill)focus).ToString("0") + " points a minute. A course with plenty of what it is learning makes that faster, up to 12.", _smallStyle);

            GUILayout.Label("Tactic", _labelStyle);
            int tactic = GUILayout.Toolbar(_derbyTactic, DerbyBoard.TacticNames);
            if (tactic != _derbyTactic) act = () => _derbyTactic = tactic;
            GUILayout.Label(DerbyBoard.TacticTexts[_derbyTactic], _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Race: " + board.NextTitle, GUILayout.Width(210f))) act = () => EnterDerby(world, board, frog, false);
            if (GUILayout.Button(new GUIContent("Practice run", "Round the course alone, to see its time."), GUILayout.Width(110f))) act = () => EnterDerby(world, board, frog, true);
            GUILayout.EndHorizontal();
        }

        private void EnterDerby(World world, DerbyBoard board, int frog, bool practice)
        {
            if (!board.Enter(world, frog, (RaceTactic)_derbyTactic, practice, out string why)) { _derbyMessage = why; return; }
            _derbyMessage = "";
            WatchRacer(world);
        }

        /// <summary>Has the camera follow the player's racer.</summary>
        private void WatchRacer(World world)
        {
            int i = world.Agents.IndexOf(world.Derby.RacingId);
            var orbit = Orbit;
            if (i < 0 || orbit == null) return;
            tools.SelectedAgentId = world.Derby.RacingId;
            orbit.Focus(RenderClock.PositionOf(world.Agents, i));
            orbit.following = true;
        }

        private void DrawDerbyResult(DerbyResult result)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Last race: " + result.Title + ", " + result.Length.ToString("0") + " m", _labelStyle);
            for (int k = 0; k < result.Order.Count; k++)
            {
                var r = result.Order[k];
                GUILayout.Label((k + 1) + ". " + r.Name + (r.FrogId != 0 ? " (yours)" : "") + "  " + (r.Finished > 0f ? r.Finished.ToString("0.0") + " s" : "did not finish"), _smallStyle);
            }
            var mine = result.Order[result.Place - 1];
            string split = "";
            for (int g = 0; g < 4; g++)
                if (mine.Split[g] >= 0.05f) split += (split.Length > 0 ? ", " : "") + mine.Split[g].ToString("0.0") + " s on " + GroundNames[g];
            GUILayout.Label("Where the time went: " + split + ".", _smallStyle);
            if (result.Practice) return;
            if (result.Place == 1) GUILayout.Label("Won " + result.Reward + ".", _smallStyle);
            else if (mine.Energy <= 0f) GUILayout.Label("It ran out of strength. Train stamina, go steady, or save the pushes for the end.", _smallStyle);
            else if (result.Weakest >= 0) GUILayout.Label("It lost the most time on " + GroundNames[result.Weakest] + ". Train for that, or build a course with less of it.", _smallStyle);
        }

        /// <summary>While a race is on: who is where, and the push button. Above the tool bar, whatever else is open.</summary>
        private void DrawRace(World world, float w, float h)
        {
            var board = world.Derby;
            // Only from the next layout on: a race that starts half way through a click has no places laid out yet.
            if (Event.current.type == EventType.Layout) _raceShown = board.On;
            if (!_raceShown || !board.On) return;
            var order = board.Standings();
            const float pw = 430f;
            float ph = 74f + 20f * order.Count;
            var r = Panel(new Rect((w - pw) * 0.5f, h - BuildBarSpace - ph - 8f, pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 8f, r.width - 24f, r.height - 14f));
            string now = board.Walking ? "On the way to the start" : !board.Started ? "Ready... " + Mathf.CeilToInt(board.Countdown) : board.Clock.ToString("0.0") + " s";
            GUILayout.Label((board.Practice ? "Practice run" : board.NextTitle) + ": " + now, _labelStyle);
            foreach (var runner in order)
            {
                var row = GUILayoutUtility.GetRect(pw - 24f, 20f);
                GUI.Label(new Rect(row.x, row.y, 130f, 20f), runner.Name, runner.FrogId != 0 ? _labelStyle : _smallStyle);
                HudSkin.DrawBar(new Rect(row.x + 134f, row.y + 5f, 200f, 10f), runner.Along / board.Track.Length, runner.FrogId != 0 ? GameSettings.BarColour(1f) : GroundColours[0]);
                GUI.Label(new Rect(row.x + 342f, row.y, 64f, 20f), runner.Finished > 0f ? runner.Finished.ToString("0.0") + " s" : Mathf.RoundToInt(runner.Energy * 100f) + "%", _smallStyle);
            }
            var mine = board.Mine;
            Action act = null;
            GUILayout.BeginHorizontal();
            GUI.enabled = board.Started && mine.Finished <= 0f && mine.Pushing <= 0f && mine.PushesLeft > 0;
            string push = mine.Pushing > 0f ? "Pushing!" : "Push! (" + mine.PushesLeft + " left)";
            if (GUILayout.Button(new GUIContent(push, "Everything it has, for three seconds. It costs strength (the %), so save some for the end."), GUILayout.Width(130f))) act = () => board.Push();
            GUI.enabled = true;
            if (GUILayout.Button("Watch", GUILayout.Width(80f))) act = () => WatchRacer(world);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Call it off", GUILayout.Width(90f))) act = () => board.CallOff(world);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            act?.Invoke();
        }

        /// <summary>
        /// Dots along the course, coloured by what the ground is, and a number at every flag, while the
        /// Derby tab is open or flags are being placed. Drawn first, so every panel covers them.
        /// </summary>
        private void DrawCourseDots(World world)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool placing = tools.CurrentTool == Tool.Build && tools.BuildKind == PartKind.RaceFlag;
            if (!placing && !(ShowRequests && _goalTab == GoalTab.Derby)) return;
            var cam = Camera.main;
            if (cam == null || !GoalBoard.Available(world)) return;
            var course = world.Derby.Course(world);
            var old = GUI.color;
            if (course.Ready)
                for (int k = 0; k < course.Ground.Length; k += 2)
                {
                    course.PointAt(k * DerbyCourse.Step, out float x, out float z, out _, out _);
                    if (!OnScreen(cam, new Vector3(x, course.Height[k] + 0.05f, z), out var at)) continue;
                    GUI.color = GroundColours[(int)course.Ground[k]];
                    GUI.DrawTexture(new Rect(at.x - 3f, at.y - 3f, 6f, 6f), Texture2D.whiteTexture);
                }
            GUI.color = old;
            for (int k = 0; k < course.Flags.Count; k++)
            {
                var f = course.Flags[k];
                if (!OnScreen(cam, new Vector3(f.X, world.Parts.BaseHeight(f, world.Terrain) + f.SizeY + 0.1f, f.Z), out var at)) continue;
                string text = k == 0 ? "1 Start" : k == course.Flags.Count - 1 && k >= DerbyCourse.MinFlags - 1 ? (k + 1) + " Finish" : (k + 1).ToString();
                var size = _smallStyle.CalcSize(new GUIContent(text));
                var box = new Rect(at.x - size.x * 0.5f - 4f, at.y - size.y, size.x + 8f, size.y);
                GUI.Box(box, GUIContent.none, _panelStyle);
                GUI.Label(new Rect(box.x + 4f, box.y, size.x + 2f, size.y), text, _smallStyle);
            }
        }

        /// <summary>Where a point in the tank is on the menu's own grid. False if it is behind the camera.</summary>
        private bool OnScreen(Camera cam, Vector3 point, out Vector2 at)
        {
            var p = cam.WorldToScreenPoint(point);
            at = new Vector2(p.x / _scale, (Screen.height - p.y) / _scale);
            return p.z > 0f;
        }

        /// <summary>The derby's line in the small list at the top left, or null.</summary>
        private static string DerbyLine(World world)
        {
            int training = 0;
            foreach (var f in world.Derby.Frogs) if (f.Focus >= 0) training++;
            if (training == 0 || world.Derby.On) return null;
            return "• " + world.Derby.NextTitle + "  (" + training + (training == 1 ? " frog" : " frogs") + " in training)";
        }
    }
}
