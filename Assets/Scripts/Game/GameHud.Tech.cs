using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Inventions tab of the Goals panel (Alternative reality, stage 5): the age the frogs live in,
    /// what they are building, what comes next and where, and everything they have invented.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _techMessage = "";

        /// <summary>"Built by The Mossy Choir." for a part the frogs built.</summary>
        private static string BuiltBy(World world, int partId)
        {
            foreach (var b in world.Tech.Built)
            {
                if (b.PartId != partId) continue;
                var f = world.Factions.Find(b.Faction);
                return "Built by " + (f != null && f.Known ? f.Name : "frogs of a family that is gone") + ".";
            }
            return "Built by frogs.";
        }

        private void DrawTech(World world)
        {
            var s = world.Tech;
            var old = GUI.color;
            TintText(GameSettings.Info);
            GUILayout.Label(TechState.AgeNames[(int)s.Age], _labelStyle);
            EndTint(old);
            GUILayout.Label("The frogs invent things by themselves, two to an age. You can choose what comes next and where, or help.", _smallStyle);
            GUILayout.Space(4f);
            DrawProject(world, s);
            if (_techMessage.Length > 0) GUILayout.Label(_techMessage, _smallStyle);
            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();
            GUILayout.Label(s.SpotSet ? "Next building: at the spot you picked." : "Next building: wherever they like.", _smallStyle, GUILayout.Width(250f));
            GUILayout.FlexibleSpace();
            if (s.SpotSet)
            {
                if (GUILayout.Button("Let them pick", GUILayout.Width(110f))) { s.SpotSet = false; _techMessage = ""; }
            }
            else if (GUILayout.Button(new GUIContent("Build here", "The next thing goes near the middle of your view."), GUILayout.Width(110f)))
            {
                var at = LookingAt();
                _techMessage = s.PickSpot(world, at.x, at.z, out string why) ? "They'll build the next thing near there." : why;
            }
            GUILayout.EndHorizontal();
            s.Copies = GUILayout.Toggle(s.Copies, " They may build more of what they already know");
            GUILayout.Space(4f);

            for (int k = 0; k < TechState.Inventions; k++) DrawInvention(world, s, (Invention)k);
            TechState.CountUpright(world, out int grown, out int upright);
            if (upright > 0) GUILayout.Label("Walking upright: " + upright + " of " + grown + " grown sparked frogs. They build half as fast again.", _smallStyle);
            GUILayout.Label("Rank points: " + s.Points + ".", _smallStyle);
        }

        private void DrawProject(World world, TechState s)
        {
            var p = s.Project;
            if (p == null)
            {
                GUILayout.Label(s.NoRoom ? "They can't find a clear, dry spot to build on. Can you make some room?" : s.CanBuildMore(world) ? "They are thinking about what to build next." : "They have built everything they can for now.", _smallStyle);
                return;
            }
            var f = world.Factions.Find(p.Faction);
            GUILayout.Label((f != null ? f.Name + " are" : "They are") + " working on: " + TechState.Names[(int)p.What].ToLowerInvariant(), _smallStyle);
            GUILayout.BeginHorizontal();
            float share = s.ShareDone(p.What);
            Bar("Done", share, false, Mathf.RoundToInt(share * 100f) + "%");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Watch", GUILayout.Width(80f))) LookAtGround(world, p.X, p.Z);
            GUI.enabled = s.HandTimer <= 0f;
            string price = world.Economy.Enabled ? " (" + Economy.Format(s.HandPrice) + ")" : "";
            if (GUILayout.Button(new GUIContent("Lend a hand" + price, "Does a quarter of the work at once."), GUILayout.Width(170f)))
                _techMessage = s.LendHand(world, out string why) ? "You hold the heavy bit. They look very pleased." : why;
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawInvention(World world, TechState s, Invention v)
        {
            int k = (int)v;
            bool known = s.Has(v);
            // Only the ages they have reached: the rest stays a surprise.
            if (!known && TechState.AgeOf(v) > s.Age) return;
            if (k % 2 == 0) GUILayout.Label(TechState.AgeNames[(int)TechState.AgeOf(v)], _smallStyle);
            GUILayout.BeginHorizontal();
            string text = TechState.Names[k];
            if (known)
            {
                int n = s.CountOf(world, v);
                text += n > 1 ? " (" + n + ")" : n == 0 ? " (none left)" : "";
            }
            else text += s.Done[k] > 0f ? " (" + Mathf.RoundToInt(100f * s.ShareDone(v)) + "%)" : " (not yet)";
            var old = GUI.color;
            if (known) TintText(GameSettings.Good);
            GUILayout.Label(text, _labelStyle, GUILayout.Width(280f));
            EndTint(old);
            GUILayout.FlexibleSpace();
            bool wanted = s.Want == k + 1;
            GUI.enabled = wanted || s.CanWorkOn(world, v);
            if (GUILayout.Button(wanted ? "Chosen" : "Next", GUILayout.Width(80f))) s.Ask(world, wanted ? (Invention?)null : v);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label(TechState.Effects[k] + (known && s.Inventor[k] > 0 ? " Invented by " + SpeciesCatalog.FrogName(s.Inventor[k]) + "." : ""), _smallStyle);
        }
    }
}
