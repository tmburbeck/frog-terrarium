using System.Collections.Generic;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Keeps words inside the menus. Panels measure what they drew and take that height the next frame,
    /// and get a scroll bar when the screen has no room for it. Buttons in a row wrap long names onto a
    /// second line. (Heights guessed in code cut words off as soon as a sentence or font changed.)
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>What one panel measured the last time it was drawn.</summary>
        private sealed class PanelFit
        {
            /// <summary>The height the whole panel needs, or below 0 before it was ever drawn.</summary>
            public float Needs = -1f;
            /// <summary>True while the middle of the panel scrolls, because the screen is too short for all of it.</summary>
            public bool Scrolls;
            public Vector2 Scroll;
            public float BodyTop, BodyHeight, FooterTop;
        }

        private readonly Dictionary<string, PanelFit> _fits = new Dictionary<string, PanelFit>();

        /// <summary>
        /// The height for a panel with this much room: what it needed last time (or the guess, the first time).
        /// Call <see cref="BeginBody"/> and <see cref="EndBody"/> round the part that may scroll, and
        /// <see cref="EndFit"/> just before the area ends.
        /// </summary>
        private float FitHeight(string id, float guess, float room, out PanelFit fit)
        {
            if (!_fits.TryGetValue(id, out fit)) _fits[id] = fit = new PanelFit();
            float needs = fit.Needs > 0f ? fit.Needs : guess;
            fit.Scrolls = needs > room + 1f;
            return Mathf.Min(needs, room);
        }

        private void BeginBody(PanelFit fit)
        {
            if (Event.current.type == EventType.Repaint) fit.BodyTop = GUILayoutUtility.GetLastRect().yMax;
            if (fit.Scrolls) fit.Scroll = GUILayout.BeginScrollView(fit.Scroll);
        }

        private void EndBody(PanelFit fit)
        {
            bool measure = Event.current.type == EventType.Repaint;
            if (measure) fit.BodyHeight = GUILayoutUtility.GetLastRect().yMax - (fit.Scrolls ? 0f : fit.BodyTop);
            if (fit.Scrolls) GUILayout.EndScrollView();
            else GUILayout.FlexibleSpace();
            if (measure) fit.FooterTop = GUILayoutUtility.GetLastRect().yMax;
        }

        /// <summary>Works out what the panel needs. <paramref name="edges"/> is the space between the panel and its area, top and bottom.</summary>
        private void EndFit(PanelFit fit, float edges)
        {
            if (Event.current.type != EventType.Repaint) return;
            float footer = Mathf.Max(0f, GUILayoutUtility.GetLastRect().yMax - fit.FooterTop);
            fit.Needs = Mathf.Ceil(fit.BodyTop + fit.BodyHeight + footer + edges + 10f);
        }

        private GUIStyle _wrapButton, _wrapToggle;
        private int _wrapStylesVersion = -1;

        private void EnsureWrapStyles()
        {
            if (_wrapButton != null && _wrapStylesVersion == HudSkin.Version) return;
            _wrapStylesVersion = HudSkin.Version;
            _wrapButton = new GUIStyle(GUI.skin.button) { wordWrap = true };
            _wrapToggle = new GUIStyle(GUI.skin.toggle) { wordWrap = true };
        }

        /// <summary>How high a row of buttons this wide must be for the longest of these labels.</summary>
        private float RowHeight(float width, params string[] labels)
        {
            EnsureWrapStyles();
            float h = 0f;
            foreach (var l in labels) if (l != null) h = Mathf.Max(h, _wrapButton.CalcHeight(new GUIContent(l), width));
            return h;
        }

        /// <summary>An on/off button whose name wraps onto a second line when it is too long for the width.</summary>
        private bool WrapToggle(bool on, string label, float width, float height)
        {
            EnsureWrapStyles();
            return GUILayout.Toggle(on, label, _wrapButton, GUILayout.Width(width), GUILayout.Height(height));
        }

        private bool WrapButton(string label, float width) => WrapButton(label, width, RowHeight(width, label));

        private bool WrapButton(string label, float width, float height)
        {
            EnsureWrapStyles();
            return GUILayout.Button(label, _wrapButton, GUILayout.Width(width), GUILayout.Height(height));
        }

        /// <summary>A tick box whose words wrap instead of running off the panel.</summary>
        private bool WrapTick(bool on, string label)
        {
            EnsureWrapStyles();
            return GUILayout.Toggle(on, label, _wrapToggle);
        }

        /// <summary>
        /// A window that covers the middle of the tank is open. Tips and the tutorial wait until it is closed,
        /// so they never lie over its words.
        /// </summary>
        private bool BigWindowOpen => ShowNewGame || ShowFiles || ShowSettings || ShowHelp || ShowAlbum || ShowMastery || ShowSpeciesBook;

        /// <summary>A card is waiting for the player to read or answer it.</summary>
        private bool CardOpen(Simulation.World world)
        {
            if (world.Awakening.On && world.Awakening.PendingCard != null) return true;
            if (world.Moments.Pending != null) return true;
            var story = world.Story;
            return story != null && story.Active && story.Current != null && (story.Current.Card || story.Current.Choice != null);
        }
    }
}
