using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Beginner guidance (Phase 6, part 4): the first time a feature matters, a mini tutorial of
    /// 2 to 4 steps shows. Each step dims the screen a little around the button or panel it talks
    /// about and outlines it. Doing the thing (opening that menu) or clicking Next moves on.
    /// Seen tips are kept on this computer; the ? button replays any of them, and Settings can turn
    /// them off. In story mode Mo says them.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Where the list of seen tips is kept (not under the Settings prefix).</summary>
        public const string GuidesKey = "FrogTerrarium.GuidesSeen";

        /// <summary>No tip for this long after the game starts, and this long between tips (real seconds).</summary>
        private const float GuideStartDelay = 20f, GuideGap = 40f;

        /// <summary>Whether the tips list (the ? button) is showing.</summary>
        public bool ShowHelp;

        /// <summary>The tip showing now, or null.</summary>
        public Guide ActiveGuide { get; private set; }
        public int ActiveGuideStep { get; private set; }

        private readonly Dictionary<string, Rect> _anchors = new Dictionary<string, Rect>();
        private readonly Dictionary<string, int> _anchorFrames = new Dictionary<string, int>();
        private Vector2 _anchorOrigin;
        private HashSet<string> _guidesSeen;
        private float _nextGuideTime = GuideStartDelay;
        private Texture2D _white;

        /// <summary>Remembers where the last GUILayout control was drawn, so a tip can point at it.</summary>
        private void Anchor(string id)
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = GUILayoutUtility.GetLastRect();
            AnchorRect(id, new Rect(r.x + _anchorOrigin.x, r.y + _anchorOrigin.y, r.width, r.height));
        }

        /// <summary>Remembers a rectangle on screen (in HUD units) under a name.</summary>
        private void AnchorRect(string id, Rect r)
        {
            // Panels know their rectangle before layout, so Layout counts too (some test runs never repaint).
            var e = Event.current.type;
            if (e != EventType.Repaint && e != EventType.Layout) return;
            _anchors[id] = r;
            _anchorFrames[id] = Time.frameCount;
        }

        /// <summary>Where a named button or panel was drawn in the last couple of frames.</summary>
        public bool TryGetAnchor(string id, out Rect r)
        {
            r = default;
            if (string.IsNullOrEmpty(id) || !_anchors.TryGetValue(id, out r)) return false;
            return Time.frameCount - _anchorFrames[id] <= 2;
        }

        private void LoadGuides()
        {
            if (_guidesSeen == null) _guidesSeen = Guides.Split(PlayerPrefs.GetString(GuidesKey, ""));
        }

        private void MarkGuideSeen(string id)
        {
            LoadGuides();
            if (!_guidesSeen.Add(id)) return;
            PlayerPrefs.SetString(GuidesKey, Guides.Join(_guidesSeen));
            PlayerPrefs.Save();
        }

        /// <summary>Forgets every seen tip, so they show again (Settings).</summary>
        public void ForgetGuides()
        {
            _guidesSeen = new HashSet<string>();
            PlayerPrefs.DeleteKey(GuidesKey);
            PlayerPrefs.Save();
        }

        /// <summary>Shows a tip now (the ? list, or tests), even if it was seen before.</summary>
        public void StartGuide(string id)
        {
            var g = Guides.Find(id);
            if (g == null) return;
            ActiveGuide = g;
            ActiveGuideStep = 0;
            MarkGuideSeen(id);
        }

        public void OpenHelp(bool open)
        {
            ShowHelp = open;
        }

        /// <summary>Starts a tip when its moment comes, and moves on when the player does what it says.</summary>
        private void UpdateGuides(World world)
        {
            if (ActiveGuide != null)
            {
                var step = ActiveGuide.Steps[ActiveGuideStep];
                if (AnchorOpened(step.Anchor)) NextGuideStep();
                return;
            }
            if (!GameSettings.Tips || Time.unscaledTime < _nextGuideTime) return;
            if (BigWindowOpen || CardOpen(world)) return;
            LoadGuides();
            var due = Guides.Due(world, _guidesSeen.Contains);
            if (due != null) StartGuide(due.Id);
        }

        /// <summary>True when the thing a step points at is open, so doing it counts as Next.</summary>
        private bool AnchorOpened(string anchor)
        {
            switch (anchor)
            {
                case "money": return ShowMoney;
                case "build": return ShowBuild;
                case "health": return ShowHealth;
                case "frogs": return ShowPopulation;
                case "species": return ShowSpeciesBook;
                case "mastery": return ShowMastery;
                case "requests": return ShowRequests;
                case "album": return ShowAlbum;
                case "culture": return ShowRequests && _goalTab == GoalTab.Culture;
                case "factions": return ShowRequests && _goalTab == GoalTab.Factions;
                case "language": return ShowRequests && _goalTab == GoalTab.Language;
                case "tech": return ShowRequests && _goalTab == GoalTab.Inventions;
                case "future": return ShowRequests && _goalTab == GoalTab.Future;
                case "beyond": return ShowRequests && _goalTab == GoalTab.Beyond;
                default: return false;
            }
        }

        private void NextGuideStep()
        {
            if (ActiveGuide == null) return;
            ActiveGuideStep++;
            if (ActiveGuideStep < ActiveGuide.Steps.Length) return;
            EndGuide();
        }

        private void EndGuide()
        {
            ActiveGuide = null;
            ActiveGuideStep = 0;
            _nextGuideTime = Time.unscaledTime + GuideGap;
        }

        private void DrawGuide(World world, float w, float h)
        {
            var g = ActiveGuide;
            if (g == null) return;
            var step = g.Steps[ActiveGuideStep];
            // Wait while a card or window is being read, unless the tip is about that very window.
            if ((BigWindowOpen || CardOpen(world)) && !step.Anchor.StartsWith("panel:", System.StringComparison.Ordinal)) return;
            if (_white == null) _white = Texture2D.whiteTexture;
            bool story = world.Story != null && world.Story.Active;
            string who = story ? Story.Mo : "Tip";
            string text = WithKeys(step.Text);

            bool spot = TryGetAnchor(step.Anchor, out var a);
            if (spot)
            {
                // Dim everything except the spotlight, then draw a soft pulsing outline round it.
                a = new Rect(a.x - 4f, a.y - 4f, a.width + 8f, a.height + 8f);
                var dim = new Color(0f, 0f, 0f, 0.35f);
                var old = GUI.color;
                GUI.color = dim;
                GUI.DrawTexture(new Rect(0f, 0f, w, a.yMin), _white);
                GUI.DrawTexture(new Rect(0f, a.yMax, w, h - a.yMax), _white);
                GUI.DrawTexture(new Rect(0f, a.yMin, a.xMin, a.height), _white);
                GUI.DrawTexture(new Rect(a.xMax, a.yMin, w - a.xMax, a.height), _white);
                float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
                var glow = GameSettings.Info;
                glow.a = pulse;
                GUI.color = glow;
                const float t = 3f;
                GUI.DrawTexture(new Rect(a.xMin, a.yMin, a.width, t), _white);
                GUI.DrawTexture(new Rect(a.xMin, a.yMax - t, a.width, t), _white);
                GUI.DrawTexture(new Rect(a.xMin, a.yMin, t, a.height), _white);
                GUI.DrawTexture(new Rect(a.xMax - t, a.yMin, t, a.height), _white);
                GUI.color = old;
            }

            // The speech bubble: under the spotlight if it is in the top half, above it otherwise.
            const float bw = 380f, inner = bw - 24f;
            float bh = 16f + 22f + _smallStyle.CalcHeight(new GUIContent(text), inner) + 36f;
            Rect b;
            if (!spot) b = new Rect((w - bw) * 0.5f, h * 0.3f, bw, bh);
            else
            {
                float x = Mathf.Clamp(a.center.x - bw * 0.5f, 8f, w - bw - 8f);
                float y = a.center.y < h * 0.5f ? a.yMax + 10f : a.yMin - bh - 10f;
                b = new Rect(x, Mathf.Clamp(y, 8f, h - bh - 8f), bw, bh);
            }
            var r = Panel(b);
            GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 8f, r.width - 24f, r.height - 14f));
            GUILayout.BeginHorizontal();
            var c = GUI.color;
            TintText(GameSettings.Info);
            GUILayout.Label(who + ": " + g.Title, _labelStyle);
            EndTint(c);
            GUILayout.FlexibleSpace();
            GUILayout.Label((ActiveGuideStep + 1) + "/" + g.Steps.Length, _smallStyle);
            GUILayout.EndHorizontal();
            GUILayout.Label(text, _smallStyle);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("No more tips", GUILayout.Width(100f)))
            {
                GameSettings.Tips = false;
                GameSettings.Save();
                EndGuide();
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(ActiveGuideStep == g.Steps.Length - 1 ? "Got it" : "Next", GUILayout.Width(70f))) NextGuideStep();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>The ? window: every tip, to replay any of them.</summary>
        private void DrawHelp(World world, float w, float h)
        {
            const float pw = 420f;
            float ph = 90f + 28f * Guides.All.Length;
            var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(BelowTopBar, (h - ph) * 0.4f), pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 10f, r.width - 24f, r.height - 20f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Tips", _headerStyle);
            GUILayout.FlexibleSpace();
            if (HudSkin.CloseButton()) OpenHelp(false);
            GUILayout.EndHorizontal();
            GUILayout.Label("Click one to see it again.", _smallStyle);
            LoadGuides();
            foreach (var g in Guides.All)
            {
                bool seen = _guidesSeen.Contains(g.Id);
                if (GUILayout.Button((seen ? "✓ " : "· ") + g.Title))
                {
                    OpenHelp(false);
                    StartGuide(g.Id);
                }
            }
            GUILayout.EndArea();
        }
    }
}
