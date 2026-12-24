using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Future tab of the Goals panel (Alternative reality, stage 6): the Hush, the dream stone's
    /// visions, and the Line the player is breeding.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _futureMessage = "";
        /// <summary>The faction whose traits are listed for a new Line (0 = none).</summary>
        private int _lineOpen;

        private void DrawFuture(World world)
        {
            var s = world.Future;
            GUILayout.Label("The Hush", _labelStyle);
            GUILayout.Label("Frogs with a Spark from both parents share one quiet mind. None of them is lonely, and the calm ones calm the rest.", _smallStyle);
            GUILayout.Label(s.Hush.Count == 0 ? "Nobody is in it yet. It takes two." : s.Hush.Count + " frogs are in it now.", _smallStyle);
            GameSettings.ShowHush = GUILayout.Toggle(GameSettings.ShowHush, " Show the glow between them");
            GUILayout.Space(6f);

            GUILayout.Label("Visions", _labelStyle);
            DrawVisions(world, s);
            GUILayout.Space(6f);
            GUILayout.Label("The Line", _labelStyle);
            DrawLine(world, s);
            if (_futureMessage.Length > 0) GUILayout.Label(_futureMessage, _smallStyle);
            GUILayout.Space(4f);
            GUILayout.Label("Visions brought about: " + s.Fulfilled + ". Lines finished: " + s.Lines.Count + ". Rank points: " + s.Points + ".", _smallStyle);
        }

        private void DrawVisions(World world, FutureState s)
        {
            if (!world.Tech.Has(Invention.DreamStone))
            {
                GUILayout.Label("The frogs need a dream stone first. You can ask for one in Inventions.", _smallStyle);
                return;
            }
            var current = s.Current;
            if (current.HasValue)
            {
                var v = current.Value;
                GUILayout.Label(FutureState.Names[(int)v] + ": " + FutureState.Task(v), _smallStyle);
                int done = s.VisionDone(world), target = FutureState.Target(v);
                GUILayout.BeginHorizontal();
                Bar("So far", done / (float)target, false, done + " / " + target);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("Fades in " + Minutes(s.Left) + ".", _smallStyle);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Let it go", GUILayout.Width(90f))) s.LetGo(world);
                GUILayout.EndHorizontal();
                return;
            }
            if (s.Offers.Count == 0)
            {
                GUILayout.Label("The dream stone is dark. It will show something in " + Minutes(s.NextOffer) + ".", _smallStyle);
                return;
            }
            GUILayout.Label("The stone shows these futures. Pick one to bring about. If it fades, nothing is lost.", _smallStyle);
            foreach (var v in s.Offers.ToArray())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(FutureState.Names[(int)v], _labelStyle, GUILayout.Width(300f));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Choose", GUILayout.Width(80f))) { s.Choose(world, v); _futureMessage = ""; }
                GUILayout.EndHorizontal();
                GUILayout.Label("\"" + FutureState.Dream(v) + "\"\n" + FutureState.Task(v), _smallStyle);
            }
        }

        private void DrawLine(World world, FutureState s)
        {
            var kept = s.LineFaction != 0 ? world.Factions.Find(s.LineFaction) : null;
            if (kept != null)
            {
                int showing = FutureState.Showing(world, kept.Id, s.LineMutation);
                GUILayout.Label(kept.Name + " are breeding for: " + Mutations.Info(s.LineMutation).Name.ToLowerInvariant() + ".", _smallStyle);
                GUILayout.BeginHorizontal();
                Bar("Show it", showing / (float)FutureState.LineTarget, false, showing + " / " + FutureState.LineTarget);
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Stop this Line", GUILayout.Width(130f))) s.StopLine();
            }
            else
            {
                GUILayout.Label("Pick a faction and a trait one of its frogs carries. Its young get that trait more often, until " + FutureState.LineTarget + " of them show it.", _smallStyle);
                foreach (var f in world.Factions.Known) DrawLineChoices(world, s, f);
            }
            foreach (string line in s.Lines) GUILayout.Label("• " + line, _smallStyle);
        }

        private void DrawLineChoices(World world, FutureState s, Faction f)
        {
            bool open = _lineOpen == f.Id;
            GUILayout.BeginHorizontal();
            FactionDot(f);
            GUILayout.Label(f.Name, _smallStyle, GUILayout.Width(300f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(open ? "Close" : "Traits", GUILayout.Width(80f))) _lineOpen = open ? 0 : f.Id;
            GUILayout.EndHorizontal();
            if (!open) return;
            var choices = FutureState.LineChoices(world, f);
            if (choices.Count == 0) GUILayout.Label("Nobody here carries a trait that isn't common already.", _smallStyle);
            for (int k = 0; k < choices.Count; k++)
            {
                if (k % 2 == 0) GUILayout.BeginHorizontal();
                if (GUILayout.Button(Mutations.Info(choices[k]).Name, GUILayout.Width(200f)) && s.StartLine(world, f, choices[k]))
                    _futureMessage = "The Line has begun. It takes a few generations.";
                if (k % 2 == 1 || k == choices.Count - 1) GUILayout.EndHorizontal();
            }
        }
    }
}
