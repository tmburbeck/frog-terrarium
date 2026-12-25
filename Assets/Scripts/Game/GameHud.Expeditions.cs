using System;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Expeditions tab of the Goals panel (Phase 9, part 3): plan a trip, decide at each stop,
    /// and unpack what came home. See <see cref="ExpeditionBoard"/>.
    /// </summary>
    public sealed partial class GameHud
    {
        private static readonly string[] LookNames = { "Wild frogs", "Plants", "Curios" };
        private string _expeditionMessage = "";
        private int _tripPlace, _tripLook, _tripRange;

        private void DrawExpeditions(World world)
        {
            if (world.InScenario)
            {
                GUILayout.Label("Expeditions wait during a scenario.", _smallStyle);
                return;
            }
            if (!GoalBoard.Available(world))
            {
                GUILayout.Label("Expeditions start once the shop has a name, a little later in the story.", _smallStyle);
                return;
            }
            var board = world.Expeditions;
            // What a button does waits until everything is drawn, so nothing changes half way through.
            Action act = null;
            if (board.Out != null) DrawTrip(world, board, ref act);
            else if (board.Home.Count > 0) DrawUnpacking(world, board, ref act);
            else DrawPlanning(world, board, ref act);
            if (_expeditionMessage.Length > 0) GUILayout.Label(_expeditionMessage, _smallStyle);
            DrawDiscoveries(world);
            act?.Invoke();
        }

        private void DrawPlanning(World world, ExpeditionBoard board, ref Action act)
        {
            GUILayout.Label("Send an expedition for wild frogs with rare genes, or plants and curios no shop sells. It stops along the way to ask you what to do.", _smallStyle);
            GUILayout.Space(4f);
            GUILayout.Label("Where to", _labelStyle);
            var names = PlaceNames;
            _tripPlace = GUILayout.SelectionGrid(_tripPlace, names, 3);
            var place = ExpeditionBoard.Places[_tripPlace];
            GUILayout.Label(place.Description, _smallStyle);
            string species = "";
            for (int k = 0; k < place.Species.Length; k++)
                species += (k == 0 ? "" : k == place.Species.Length - 1 ? " and " : ", ") + SpeciesCatalog.FrogOf(place.Species[k]).ShortName;
            GUILayout.Label("Frogs: " + species + ". Known for " + Morphs.Info(place.Morph).Name.ToLowerInvariant() + " genes and "
                + Mutations.Info(place.Mutation).Name.ToLowerInvariant() + ".", _smallStyle);
            int trips = board.Trips[_tripPlace];
            if (trips > 0)
                GUILayout.Label("You have been here " + trips + (trips == 1 ? " time" : " times") + ". Knowing the way makes every trail " + 3 * Math.Min(4, trips) + "% safer.", _smallStyle);
            GUILayout.Space(4f);
            GUILayout.Label("Look for", _labelStyle);
            _tripLook = GUILayout.Toolbar(_tripLook, LookNames);
            GUILayout.Space(4f);
            GUILayout.Label("How far", _labelStyle);
            _tripRange = GUILayout.Toolbar(_tripRange, ExpeditionBoard.RangeNames);
            GUILayout.Label(ExpeditionBoard.Stops[_tripRange] + " stops. " + (_tripRange == 0 ? "Common and rare finds." : "From the third stop on the finds get better, and there is more to lose."), _smallStyle);
            GUILayout.Space(4f);
            string price = world.Economy.Enabled ? " (" + Economy.Format(ExpeditionBoard.Price(world, _tripRange)) + ")" : "";
            if (GUILayout.Button("Set off" + price, GUILayout.Width(200f)))
                act = () => _expeditionMessage = board.Leave(world, _tripPlace, (FindKind)_tripLook, _tripRange, out string why) ? "" : why;
        }

        private static readonly string[] PlaceNames = Array.ConvertAll(ExpeditionBoard.Places, p => p.Name);

        private void DrawTrip(World world, ExpeditionBoard board, ref Action act)
        {
            var trip = board.Out;
            int stops = ExpeditionBoard.Stops[trip.Range];
            GUILayout.Label(trip.To.Name + ", looking for " + LookNames[(int)trip.Look].ToLowerInvariant(), _labelStyle);
            if (trip.Note.Length > 0) GUILayout.Label(trip.Note, _smallStyle);
            GUILayout.Space(4f);
            GUILayout.Label(trip.Pack.Count == 0 ? "The pack is empty." : "In the pack:", _smallStyle);
            for (int k = 0; k < trip.Pack.Count; k++)
                GUILayout.Label("• " + trip.Pack[k].Describe() + (k == trip.Pack.Count - 1 && trip.Waiting ? "  (lost if a trail goes wrong)" : ""), _smallStyle);
            GUILayout.Space(6f);
            if (!trip.Waiting)
            {
                int left = (int)Math.Ceiling(trip.Left);
                GUILayout.Label(trip.Heading ? "Heading home. Back in " + left + " s." : "Walking to stop " + (trip.Stop + 1) + " of " + stops + ". There in " + left + " s.", _labelStyle);
                return;
            }
            GUILayout.Label("Stop " + (trip.Stop + 1) + " of " + stops + ". Which way? Take as long as you like.", _labelStyle);
            for (int k = 0; k < trip.Trails.Count; k++)
            {
                int trail = k;
                GUILayout.Label(board.TrailName(k), _labelStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Label("For " + board.TrailHint(world, k) + ". Goes well " + Mathf.RoundToInt(100f * board.Chance(trip.Trails[k])) + "% of the time.", _smallStyle, GUILayout.Width(330f));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Go", GUILayout.Width(70f))) act = () => board.Take(world, trail);
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);
            }
            if (GUILayout.Button(trip.Pack.Count > 0 ? "Turn back with what we have" : "Turn back", GUILayout.Width(220f))) act = board.TurnBack;
        }

        private void DrawUnpacking(World world, ExpeditionBoard board, ref Action act)
        {
            GUILayout.Label("Back home. What happens to each find?", _labelStyle);
            for (int k = 0; k < board.Home.Count; k++)
            {
                int index = k;
                var f = board.Home[k];
                string what = f.Describe();
                GUILayout.Space(4f);
                GUILayout.Label(char.ToUpperInvariant(what[0]) + what.Substring(1), _labelStyle);
                bool can = board.CanKeep(world, f, out string why);
                if (!can) GUILayout.Label(why, _smallStyle);
                string pay = board.MuseumText(world, f);
                GUILayout.BeginHorizontal();
                GUI.enabled = can;
                if (GUILayout.Button(f.Kind == FindKind.Frog ? "Let it move in" : "Add to Build menu", GUILayout.Width(150f)))
                    act = () => { board.Keep(world, index, out _expeditionMessage); };
                GUI.enabled = true;
                if (GUILayout.Button("Give to the museum" + (pay.Length > 0 ? " (" + pay + ")" : "")))
                    act = () => { board.Donate(world, index, out _expeditionMessage); };
                GUILayout.EndHorizontal();
            }
        }

        private void DrawDiscoveries(World world)
        {
            GUILayout.Space(10f);
            GUILayout.Label("Plants and curios found: " + ExpeditionBoard.PartsKnown(world) + " of " + 2 * ExpeditionBoard.Places.Length, _labelStyle);
            foreach (var p in ExpeditionBoard.Places)
                GUILayout.Label("• " + p.Name + ": " + FoundName(world, p.Plant) + ", " + FoundName(world, p.Curio), _smallStyle);
        }

        private static string FoundName(World world, PartKind kind) =>
            world.Economy.PartUnlocked(kind) ? Parts.Info(kind).Name.ToLowerInvariant() : kind == ExpeditionBoard.PlaceOf(kind).Plant ? "a plant to find" : "a curio to find";

        /// <summary>The expedition's line in the small list at the top left, or null.</summary>
        private static string ExpeditionLine(World world)
        {
            var board = world.Expeditions;
            if (board.Out != null)
                return "• Expedition to the " + board.Out.To.Name.ToLowerInvariant() + ": "
                    + (board.Out.Waiting ? "which way?" : board.Out.Heading ? "heading home" : "walking to stop " + (board.Out.Stop + 1));
            return board.Home.Count > 0 ? "• Unpack the expedition's finds (" + board.Home.Count + ")" : null;
        }

        /// <summary>True when an expedition wants the player's decision.</summary>
        private static bool ExpeditionAsks(World world) =>
            world.Expeditions.Home.Count > 0 || (world.Expeditions.Out != null && world.Expeditions.Out.Waiting);
    }
}
