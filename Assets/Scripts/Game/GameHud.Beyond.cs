using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The end of Alternative reality on screen (stage 7): the Beyond tab of the Goals panel, what the Era
    /// meter says, the card of a frog that has turned to light, and "Begin again", which gives the
    /// player the ordinary tank back.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>The player pressed Begin again and is being asked whether they mean it.</summary>
        private bool _askBeginAgain;
        private World _askedIn;

        private static string BeyondLine(World world)
        {
            var s = world.Beyond;
            switch (s.Now)
            {
                case LettingGo.Machines: return "Letting go of machines: " + BeyondState.MachinesLeft(world) + " still standing" + (s.Hold ? "\nThey are waiting for you." : "");
                case LettingGo.Bodies: return "Letting go of bodies: " + s.Light.Count + " of " + BeyondState.LandFrogs(world) + " are orbs now" + (s.Hold ? "\nThey are waiting for you." : "");
                case LettingGo.Data: return "Letting go of " + (s.Forgotten < BeyondState.Sheds ? BeyondState.Shed[s.Forgotten] : "everything") + (s.Hold ? "\nThey are waiting for you." : "");
                default: return "Nothing left to let go of. Orbs: " + s.Light.Count + ", or one.";
            }
        }

        private void DrawBeyond(World world)
        {
            var s = world.Beyond;
            GUILayout.Label("Letting go", _labelStyle);
            GUILayout.Label("The frogs are finished with things. They let go of their machines first, then of their bodies, and last of everything that is known about them.", _smallStyle);
            GUILayout.Space(4f);
            BeyondRow("Machines", s.Now > LettingGo.Machines, s.Now == LettingGo.Machines, s.Progress(world), s.Machines + " gone");
            BeyondRow("Bodies", s.Now > LettingGo.Bodies, s.Now == LettingGo.Bodies, s.Progress(world), s.Light.Count + " orbs");
            BeyondRow("Data", s.Now > LettingGo.Data, s.Now == LettingGo.Data, s.Progress(world), s.Forgotten + " of " + BeyondState.Sheds);
            if (!s.Free)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(s.Hold ? "Carry on" : "Wait a moment", GUILayout.Width(140f))) s.Hold = !s.Hold;
                if (GUILayout.Button("Don't wait", GUILayout.Width(140f))) s.GoOn();
                GUILayout.EndHorizontal();
                GUILayout.Label(s.Hold ? "They are waiting. They have all the time there is." : "Ask them to wait if you want a last look round.", _smallStyle);
            }
            if (s.Light.Count > 0)
            {
                GUILayout.Space(6f);
                GUILayout.Label("Energy", _labelStyle);
                int paid = Mathf.RoundToInt(100f * (1f - s.PowerShare(world)));
                GUILayout.Label("The orbs give off energy. It covers " + paid + "% of the power bill. The meter has started to purr.", _smallStyle);
                GUILayout.Space(6f);
                GUILayout.Label("Oneness", _labelStyle);
                GUILayout.Label("Every orb is joined to every other, like stars in a constellation. What one of them knows, they all know.", _smallStyle);
                GameSettings.ShowHush = GUILayout.Toggle(GameSettings.ShowHush, " Show the beams between them");
                GUILayout.Space(6f);
                GUILayout.Label("Think at them", _labelStyle);
                if (GUILayout.Button("What is it like?", GUILayout.Width(140f))) s.Ask(world);
                GUILayout.Label(s.Answer.Length > 0 ? s.Answer : "You don't have to say it out loud.", _smallStyle);
            }
            GUILayout.Space(8f);
            GUILayout.Label("Begin again", _labelStyle);
            GUILayout.Label("The frogs stay like this for as long as you like. When you want small green frogs that fall off things again, begin again.", _smallStyle);
            DrawBeginAgain("Begin again");
        }

        private void BeyondRow(string name, bool done, bool now, float progress, string text)
        {
            GUILayout.BeginHorizontal();
            Bar(name, done ? 1f : now ? progress : 0f, false, done ? "gone" : now ? text : "not yet");
            GUILayout.EndHorizontal();
        }

        /// <summary>The button back to an ordinary tank. It asks once before it does anything.</summary>
        private void DrawBeginAgain(string label)
        {
            var world = runner.Sim.World;
            if (_askedIn != world) { _askBeginAgain = false; _askedIn = world; } // another tank was opened
            if (!_askBeginAgain)
            {
                if (GUILayout.Button(label)) _askBeginAgain = true;
                return;
            }
            string text = runner.HasShopSave
                ? "This opens your tank exactly as it was before it was awakened, with its frogs, money and everything in it."
                : "There is no copy of this tank from before it was awakened. Instead, this tank becomes an ordinary one: the frogs stay but forget it all, what they made is gone, and the rest stays as it is.";
            text += runner.AutosaveOn && GameSettings.AutosaveMinutes != 0
                ? " The tank as it is now goes in your autosaves."
                : " Autosave is off, so quick-save first if you want to keep the tank as it is now.";
            GUILayout.Label(text, _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Yes, begin again", GUILayout.Width(160f)))
            {
                _askBeginAgain = false;
                tools.SelectedAgentId = 0;
                tools.SelectedPartId = 0;
                runner.BeginAgain();
                tools.LastAction = runner.LastMessage;
            }
            if (GUILayout.Button("Not yet", GUILayout.Width(100f))) _askBeginAgain = false;
            GUILayout.EndHorizontal();
        }

        private static readonly string[] LightDoing =
        {
            "Being here. Also over there, until you looked.", "Thinking what you are thinking, slightly earlier.", "Humming in a colour.",
            "Not hopping, very well.", "Remembering tomorrow.", "Holding hands with a Tuesday.",
        };

        /// <summary>The card of a frog that has turned to light. What it says wears away as they let go of their data.</summary>
        private void DrawLightInspector(World world, int i, float w)
        {
            var a = world.Agents;
            var s = world.Beyond;
            int id = a.Id[i];
            const float pw = FrogInspectorWidth;
            var r = Panel(new Rect(w - pw - 12f, TopRightY(w - pw - 12f), pw, 232f));
            GUILayout.BeginArea(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f));
            if (TitleRow(s.Blur(SpeciesCatalog.FrogName(id)))) tools.SelectedAgentId = 0;
            GUILayout.Label(s.Blur("Used to be: " + SpeciesCatalog.FrogOf(a, i).Name.ToLowerInvariant()), _cardSmall);
            GUILayout.Label(s.Blur("Age: " + Mathf.FloorToInt(a.Age[i] / 60f) + " min, and then it stopped counting"), _cardSmall);
            GUILayout.Label(s.Blur("Weight: 0 g"), _cardSmall);
            GUILayout.Label(s.Blur("Needs: none"), _cardSmall);
            GUILayout.Space(4f);
            // It has all the time there is, so it does each thing for a good while.
            int doing = (int)(((uint)id * 7u + (uint)(world.SimTime / 12.0)) % (uint)LightDoing.Length);
            GUILayout.Label(LightDoing[doing], _cardActivity);
            GUILayout.FlexibleSpace();
            GUILayout.Label(s.Free ? "There is nothing written here any more." : "This one is an orb now.", _cardSmall);
            GUILayout.EndArea();
        }
    }
}
