using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Factions tab of the Goals panel (Alternative reality, stage 3): who the factions are, how
    /// they get on and why, and the talks the player can set up between two of them.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _factionMessage = "", _factionName = "";
        /// <summary>The faction being renamed (0 = none), and the two whose bond is open.</summary>
        private int _renaming, _bondA, _bondB;

        /// <summary>A faction's colour, for its frogs' stripes, its border stones and the menus.</summary>
        public static Color FactionColour(Faction f) => Color.HSVToRGB(Mathf.Repeat(f.Hue, 1f), 0.78f, 0.92f);

        /// <summary>Opens one pair's reasons and talks in the Factions tab.</summary>
        public void OpenBond(Faction a, Faction b)
        {
            _bondA = a.Id;
            _bondB = b.Id;
        }

        private void DrawFactions(World world)
        {
            var s = world.Factions;
            var known = s.Known;
            GUILayout.Label("Your sparked frogs live in families with ground of their own. Every time two factions meet, they grow closer or further apart. You can change why.", _smallStyle);
            DrawFactionNow(world, s);
            if (_factionMessage.Length > 0) GUILayout.Label(_factionMessage, _smallStyle);
            GUILayout.Space(6f);
            foreach (var f in known) DrawFaction(world, s, f);
            GameSettings.FactionBorders = GUILayout.Toggle(GameSettings.FactionBorders, " Show border stones round each faction's ground");
            GUILayout.Space(6f);
            GUILayout.Label("How they get on", _labelStyle);
            if (known.Count < 2) GUILayout.Label("There is only one faction, so there is nobody to get on with. A family splits in two when it has " + FactionState.SplitSize + " grown frogs.", _smallStyle);
            for (int a = 0; a < known.Count; a++)
                for (int b = a + 1; b < known.Count; b++) DrawBond(world, s, known[a], known[b]);
            GUILayout.Space(4f);
            GUILayout.Label("Meetings: " + s.Meetings + ". Feuds you settled: " + s.Settled + ". Rank points: " + s.Points + ".", _smallStyle);
        }

        private void DrawFactionNow(World world, FactionState s)
        {
            var m = s.Meeting;
            if (m != null)
            {
                string what = m.Kind == MeetingKind.StandOff ? "a stand-off" : m.Kind == MeetingKind.Talks ? FactionState.TalkNames[(int)m.Talk].ToLowerInvariant() : m.Kind == MeetingKind.Feast ? "a shared meal" : "a trade";
                GUILayout.BeginHorizontal();
                GUILayout.Label("Now: " + what + ", " + s.Find(m.A).Name + " and " + s.Find(m.B).Name + (m.Done <= 0f ? ". They are on their way." : "."), _smallStyle, GUILayout.Width(330f));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Watch", GUILayout.Width(70f))) LookAtGround(world, m.X, m.Z);
                GUILayout.EndHorizontal();
            }
            if (s.LastMeeting.Length > 0) GUILayout.Label("Last meeting: " + s.LastMeeting, _smallStyle);
        }

        private void DrawFaction(World world, FactionState s, Faction f)
        {
            GUILayout.BeginHorizontal();
            var dot = GUILayoutUtility.GetRect(14f, 14f, GUILayout.Width(14f), GUILayout.Height(18f));
            var old = GUI.color;
            GUI.color = FactionColour(f);
            GUI.DrawTexture(new Rect(dot.x, dot.y + 5f, 12f, 12f), Texture2D.whiteTexture);
            GUI.color = old;
            if (_renaming == f.Id)
            {
                _factionName = GUILayout.TextField(_factionName, FactionState.MaxNameLength, GUILayout.Width(230f));
                if (GUILayout.Button("Save", GUILayout.Width(60f)))
                {
                    if (FactionState.Rename(f, _factionName)) _renaming = 0;
                    else _factionMessage = "Give them a name with at least one letter.";
                }
                if (GUILayout.Button("Cancel", GUILayout.Width(70f))) _renaming = 0;
            }
            else GUILayout.Label(f.Name, _labelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            string text = "Led by " + SpeciesCatalog.FrogName(f.Leader) + ". " + f.Size + " grown, " + f.Everyone + " in all. They love " + FactionState.ValueNames[(int)f.Value] + ".";
            if (f.Elders.Count > 0)
            {
                text += f.Elders.Count == 1 ? " Elder: " : " Elders: ";
                for (int k = 0; k < f.Elders.Count; k++) text += (k > 0 ? " and " : "") + SpeciesCatalog.FrogName(f.Elders[k]);
                text += ".";
            }
            GUILayout.Label(text, _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Show", GUILayout.Width(60f))) LookAtGround(world, f.X, f.Z);
            if (GUILayout.Button(new GUIContent("Settle here", "Move their ground to the middle of your view."), GUILayout.Width(100f)))
            {
                var at = LookingAt();
                _factionMessage = s.MoveGround(world, f, at.x, at.z, out string why) ? f.Name + " will settle in the middle of your view." : why;
            }
            if (GUILayout.Button("Colour", GUILayout.Width(70f))) s.NextColour(f);
            if (GUILayout.Button("Rename", GUILayout.Width(75f))) { _renaming = f.Id; _factionName = f.Name; _factionMessage = ""; }
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        /// <summary>One pair: a line, and when it is open the reasons and the talks.</summary>
        private void DrawBond(World world, FactionState s, Faction a, Faction b)
        {
            var bond = s.Bond(a.Id, b.Id);
            bool open = _bondA == a.Id && _bondB == b.Id;
            GUILayout.BeginHorizontal();
            var old = GUI.color;
            if (bond.Feud) TintText(GameSettings.Bad);
            else if (bond.Allied) TintText(GameSettings.Good);
            GUILayout.Label(a.Name + " and " + b.Name + ": " + FactionState.StandingName(bond).ToLowerInvariant() + " (" + Signed(bond.Standing) + ")", _smallStyle, GUILayout.Width(330f));
            EndTint(old);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(open ? "Close" : "Why?", GUILayout.Width(70f)))
            {
                _bondA = open ? 0 : a.Id;
                _bondB = open ? 0 : b.Id;
            }
            GUILayout.EndHorizontal();
            if (!open) return;

            GUILayout.Label("Each time they meet:", _smallStyle);
            foreach (var r in s.Reasons(world, a, b)) GUILayout.Label("  " + Signed(r.Value) + "  " + r.Text, _smallStyle);
            GUILayout.Label("  and up to 4 either way, by luck. They feud at " + FactionState.FeudAt + " and become allies at " + FactionState.AllyAt + ".", _smallStyle);
            GUILayout.Label("Bring them together:", _smallStyle);
            for (int k = 0; k < FactionState.TalkNames.Length; k++)
            {
                if (k % 2 == 0) GUILayout.BeginHorizontal();
                var talk = (TalkKind)k;
                string problem = s.TalkProblem(world, talk);
                string label = FactionState.TalkNames[k] + " (" + Signed(FactionState.TalkGain(a, b, talk)) + ")";
                if (talk == TalkKind.SharedFeast && world.Economy.Enabled) label += " " + Economy.Format(FactionState.FeastCost);
                GUI.enabled = problem.Length == 0;
                if (GUILayout.Button(label, GUILayout.Width(200f)))
                    _factionMessage = s.StartTalks(world, a, b, talk, out string why) ? "They are on their way." : why;
                GUI.enabled = true;
                if (k % 2 == 1) GUILayout.EndHorizontal();
            }
            // Why the buttons are off: something in general, or only the art swap's own needs.
            string wait = s.TalkProblem(world, TalkKind.NightWalk);
            if (wait.Length == 0) wait = s.TalkProblem(world, TalkKind.ArtSwap);
            else if (s.Meeting == null && s.TalkTimer > 0f) wait += " Ready in " + Minutes(s.TalkTimer) + ".";
            if (wait.Length > 0) GUILayout.Label(wait, _smallStyle);
            GUILayout.Space(6f);
        }

        private static string Signed(float v)
        {
            int n = Mathf.RoundToInt(v);
            return n > 0 ? "+" + n : n.ToString();
        }

        private void LookAtGround(World world, float x, float z)
        {
            var orbit = Orbit;
            if (orbit == null) return;
            tools.SelectedAgentId = 0;
            orbit.following = false;
            orbit.Focus(new Vector3(x, world.Terrain.HeightAt(x, z), z));
        }

        /// <summary>What the Era meter says about the next stage while the frogs are still only families.</summary>
        private static string FamiliesLine(World world)
        {
            var sizes = new List<int>();
            foreach (var f in world.Factions.All) sizes.Add(f.Size);
            sizes.Sort((a, b) => b.CompareTo(a));
            int first = sizes.Count > 0 ? sizes[0] : 0, second = sizes.Count > 1 ? sizes[1] : 0;
            return "Next: two sparked families of " + FactionState.FullSize + " grown frogs, or one of " + FactionState.SplitSize + " that splits (now " + first + " and " + second + ")";
        }
    }
}
