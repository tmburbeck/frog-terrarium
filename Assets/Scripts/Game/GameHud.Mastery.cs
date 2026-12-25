using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The Mastery window (Phase 6, part 1): the tank's Mastery level and build points, the six
    /// schools of the build tree side by side, the selected node's details with Take and Give back
    /// buttons, and the build code and badge to share.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the Mastery window is showing.</summary>
        public bool ShowMastery;
        private int _masteryNode = -1;
        private string _buildCodeText = "";
        private string _masteryMessage = "";
        private bool _resetArmed;

        public void OpenMastery(bool open)
        {
            ShowMastery = open;
            if (!open) return;
            if (ShowFiles) OpenFiles(false);
            if (ShowSettings) OpenSettings(false);
            if (ShowNewGame) OpenNewGame(false);
            _masteryMessage = "";
            _resetArmed = false;
        }

        /// <summary>Opens the Mastery window with a build code ready to apply (from the Files window's paste).</summary>
        public void OpenMasteryWithCode(string code)
        {
            OpenMastery(true);
            _buildCodeText = code;
            _masteryMessage = "Press Apply to use this build code.";
        }

        /// <summary>The Mastery button's label: "Mastery", or with the points waiting to be spent.</summary>
        private static string MasteryLabel(World world)
        {
            int free = world.Build.FreePoints(world);
            return world.Economy.Enabled && free > 0 ? "Mastery (" + free + ")" : "Mastery";
        }

        private void DrawMastery(World world, float w, float h)
        {
            var build = world.Build;
            var eco = world.Economy;
            const float pw = 1120f;
            float ph = Mathf.Min(world.Awakening.On ? 750f : 700f, h - 120f);
            var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(BelowTopBar, (h - ph) * 0.5f - 30f), pw, ph));
            FitHeight("mastery", ph, ph, out var fit);
            AnchorRect("panel:mastery", r);
            GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 10f, r.width - 24f, r.height - 20f));

            GUILayout.BeginHorizontal();
            GUILayout.Label("Tank build: " + build.Badge, _headerStyle);
            GUILayout.FlexibleSpace();
            if (HudSkin.CloseButton()) ShowMastery = false;
            GUILayout.EndHorizontal();
            BeginBody(fit); // scrolls on a short screen

            // Level and points.
            if (eco.Enabled)
            {
                int level = build.Level;
                long into = build.Xp - TankBuild.XpToReach(level);
                long need = TankBuild.XpForLevel(level + 1);
                string next = level >= TankBuild.MaxLevel ? "top level" : into + " / " + need + " to level " + (level + 1);
                Bar("Mastery level " + level, level >= TankBuild.MaxLevel ? 1f : (float)into / need, false, next);
                GUILayout.Label(string.Format("{0} build point{1} to spend ({2} spent). Mastery comes from visitors, new mutations and hybrids, "
                    + "registering species, finished orders, playground rides and shows, and every minute the tank health stays at {3} or more.",
                    build.FreePoints(world), build.FreePoints(world) == 1 ? "" : "s", build.Spent, TankBuild.HealthyScore), _smallStyle);
                if (build.HealthyMinutes > 0)
                    GUILayout.Label("Healthy streak: " + build.HealthyMinutes + " minutes in a row.", _smallStyle);
            }
            else
            {
                GUILayout.Label("Sandbox: all " + TankBuild.NodeCount + " points are free, so try any build. "
                    + "In money mode the tank earns them one Mastery level at a time.", _labelStyle);
                GUILayout.Label(build.FreePoints(world) + " points left to spend.", _smallStyle);
            }
            GUILayout.Label("Click a node to see what it does. Points go into six schools; each school's keystone (★) changes a rule "
                + "of the game and needs " + TankBuild.KeystoneNeeds + " other nodes of its school first. The badge is named from your top two schools.", _smallStyle);
            if (world.Awakening.On)
                GUILayout.Label("This tank is awake, so " + TankBuild.AwakenedNeeds + " nodes in a school also change how the frogs' culture grows. "
                    + "Point at the line under a school's name to read what it does.", _smallStyle);
            GUILayout.Space(4f);

            // The six schools side by side.
            GUILayout.BeginHorizontal();
            for (int s = 0; s < TankBuild.SchoolCount; s++) DrawSchool(world, (BuildSchool)s);
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            DrawSelectedNode(world);
            if (_masteryNode >= 0 && GUI.tooltip.Length > 0) _tip = GUI.tooltip; // the selected node has the usual place
            EndBody(fit);

            // Build code, paste, reset.
            GUILayout.BeginHorizontal();
            GUILayout.Label("Build code", _labelStyle, GUILayout.Width(80f));
            GUILayout.TextField(build.Code, GUILayout.Width(230f));
            if (GUILayout.Button("Copy", GUILayout.Width(56f)))
            {
                GUIUtility.systemCopyBuffer = build.Code;
                _masteryMessage = "Copied " + build.Code + " (" + build.Badge + "). Shared maps carry the build too.";
            }
            GUILayout.Space(12f);
            GUILayout.Label("Use a code", _smallStyle, GUILayout.Width(70f));
            _buildCodeText = GUILayout.TextField(_buildCodeText ?? "", 40, GUILayout.Width(230f));
            if (GUILayout.Button("Paste", GUILayout.Width(56f))) _buildCodeText = (GUIUtility.systemCopyBuffer ?? "").Trim();
            if (GUILayout.Button("Apply", GUILayout.Width(60f))) ApplyBuildCode(world);
            GUILayout.FlexibleSpace();
            float resetCost = TankBuild.RespecCost(world, build.Spent);
            GUI.enabled = build.Spent > 0;
            string resetLabel = _resetArmed ? "Sure?" : resetCost > 0f ? "Reset (" + Economy.Format(resetCost) + ")" : "Reset";
            if (GUILayout.Button(resetLabel, GUILayout.Width(110f)))
            {
                if (!_resetArmed) _resetArmed = true;
                else
                {
                    _resetArmed = false;
                    _masteryMessage = build.Reset(world, out string why) ? "Every point is back to spend again." : why;
                    _masteryNode = -1;
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (_masteryMessage.Length > 0) GUILayout.Label(_masteryMessage, _smallStyle);
            EndFit(fit, 20f);
            GUILayout.EndArea();
        }

        private void DrawSchool(World world, BuildSchool school)
        {
            var build = world.Build;
            var info = TankBuild.SchoolOf(school);
            GUILayout.BeginVertical(GUILayout.Width(176f));
            GUILayout.Label(info.Name + " (" + build.InSchool(school) + ")", _labelStyle);
            GUILayout.Label(info.PlaysLike, _smallStyle);
            if (world.Awakening.On)
            {
                // Alternative reality: what the build does to the civilisation that is growing.
                var was = GUI.color;
                if (build.Awakened(world, school)) TintText(GameSettings.Good);
                GUILayout.Label(new GUIContent(info.AwakeName + (build.Awakened(world, school) ? ": on" : ": " + build.InSchool(school) + " of " + TankBuild.AwakenedNeeds),
                    info.AwakeName + ": " + info.AwakeText), _smallStyle);
                EndTint(was);
            }
            for (int k = 0; k < TankBuild.NodesPerSchool; k++)
            {
                int index = (int)school * TankBuild.NodesPerSchool + k;
                var node = TankBuild.Node(index);
                bool taken = build.Has(index);
                bool open = !taken && TankBuild.RequirementsMet(build.Nodes, index);
                string label = (node.Keystone ? "★ " : new string(' ', 2 * Depth(node))) + node.Name;
                var old = GUI.color;
                if (taken) GUI.color = GameSettings.Good;
                else if (!open) GUI.color = new Color(1f, 1f, 1f, 0.45f);
                bool selected = _masteryNode == index;
                if (GUILayout.Toggle(selected, new GUIContent(label, node.Description), GUI.skin.button, GUILayout.Width(170f)) && !selected)
                {
                    _masteryNode = index;
                    _resetArmed = false;
                }
                GUI.color = old;
            }
            GUILayout.EndVertical();
        }

        /// <summary>How many parents a node has, for indenting it under them.</summary>
        private static int Depth(BuildNode node)
        {
            int d = 0;
            while (node.Parent >= 0 && d < 9) { node = TankBuild.Node(node.Parent); d++; }
            return d;
        }

        private void DrawSelectedNode(World world)
        {
            var build = world.Build;
            if (_masteryNode < 0)
            {
                GUILayout.Label(GUI.tooltip.Length > 0 ? GUI.tooltip : "Pick a node above.", _smallStyle, GUILayout.Height(54f));
                return;
            }
            var node = TankBuild.Node(_masteryNode);
            GUILayout.BeginHorizontal(GUILayout.Height(54f));
            GUILayout.BeginVertical(GUILayout.Width(820f));
            GUILayout.Label((node.Keystone ? "Keystone: " : "") + node.Name + "  (" + TankBuild.SchoolOf(node.School).Name + ")", _labelStyle);
            GUILayout.Label(node.Description, _smallStyle);
            string needs = node.Keystone ? "Needs " + TankBuild.KeystoneNeeds + " other " + TankBuild.SchoolOf(node.School).Name + " nodes."
                         : node.Parent >= 0 ? "Needs " + TankBuild.Node(node.Parent).Name + "." : "A starting node.";
            GUILayout.Label(needs, _smallStyle);
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            if (build.Has(_masteryNode))
            {
                float cost = TankBuild.RespecCost(world, 1);
                if (GUILayout.Button(cost > 0f ? "Give back (" + Economy.Format(cost) + ")" : "Give back", GUILayout.Width(150f)))
                    _masteryMessage = build.Refund(world, _masteryNode, out string why) ? "Gave back " + node.Name + "." : why;
            }
            else if (GUILayout.Button("Take (1 point)", GUILayout.Width(150f)))
                _masteryMessage = build.Take(world, _masteryNode, out string why) ? "Took " + node.Name + "! Build: " + build.Badge + "." : why;
            GUILayout.EndHorizontal();
        }

        private void ApplyBuildCode(World world)
        {
            if (!TankBuild.TryParseCode(_buildCodeText, out ulong nodes, out string why)) { _masteryMessage = why; return; }
            var build = world.Build;
            int givenBack = TankBuild.Bits(build.Nodes & ~nodes);
            _masteryMessage = build.Apply(world, nodes, out why)
                ? "Applied: " + TankBuild.Summary(nodes) + (givenBack > 0 && world.Economy.Enabled ? " (" + givenBack + " given back)." : ".")
                : why;
        }
    }
}
