using System;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Play moments on screen (Phase 6, part 3): highlight pings above the build bar that fly the
    /// camera to a rare moment, the two-option choice card, the star line in the frog inspector,
    /// and the Put on a show button.
    /// </summary>
    public sealed partial class GameHud
    {
        private string _choiceResult = "";
        private float _choiceResultTime = -100f;

        private bool LeftPanelOpen => ShowMoney || ShowRequests || ShowHealth || ShowBuild || ShowPopulation;

        private void DrawMoments(World world, float w, float h)
        {
            var m = world.Moments;
            if (ShowNewGame || ShowFiles || ShowSettings || ShowMastery || ShowAlbum) return;

            // The choice card, near the top in the middle.
            if (m.Pending != null) DrawChoice(world, m.Pending, w);
            else if (_choiceResult.Length > 0 && Time.unscaledTime - _choiceResultTime < 8f)
            {
                const float pw = 520f;
                float th = _smallStyle.CalcHeight(new GUIContent(_choiceResult), pw - 24f);
                var r = Panel(new Rect((w - pw) * 0.5f, 130f, pw, th + 20f));
                GUI.Label(new Rect(r.x + 12f, r.y + 10f, r.width - 24f, th), _choiceResult, _smallStyle);
            }

            // Highlight pings, bottom left above the build bar (out of the way of the side panels).
            if (LeftPanelOpen || m.Highlights.Count == 0) return;
            const float hw = 470f, rowH = 30f;
            int n = m.Highlights.Count;
            var box = Panel(new Rect(12f, _highlightsBottom - n * rowH - 8f, hw, n * rowH + 8f));
            GUILayout.BeginArea(new Rect(box.x + 6f, box.y + 4f, box.width - 12f, box.height - 6f));
            foreach (var hl in m.Highlights.ToArray())
            {
                GUILayout.BeginHorizontal(GUILayout.Height(rowH - 4f));
                var old = GUI.color;
                if (!hl.Watched) TintText(GameSettings.Info);
                GUILayout.Label("● " + hl.Text, _smallStyle, GUILayout.Width(hw - 110f));
                EndTint(old);
                if (GUILayout.Button("Watch", GUILayout.Width(56f))) WatchHighlight(world, hl);
                if (GUILayout.Button("x", GUILayout.Width(24f))) m.Dismiss(hl.Id);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }

        /// <summary>Flies the camera to a highlight (following its frog if it has one) and gives a little Mastery the first time.</summary>
        public void WatchHighlight(World world, Highlight hl)
        {
            world.Moments.Watch(world, hl.Id);
            var orbit = Orbit;
            if (orbit == null) return;
            int i = hl.FrogId != 0 ? world.Agents.IndexOf(hl.FrogId) : -1;
            if (i >= 0)
            {
                tools.SelectedAgentId = hl.FrogId;
                orbit.Focus(RenderClock.PositionOf(world.Agents, i));
                orbit.following = true;
            }
            else
            {
                orbit.following = false;
                orbit.Focus(new Vector3(hl.X, world.Terrain.HeightAt(hl.X, hl.Z), hl.Z));
            }
        }

        private void DrawChoice(World world, Choice c, float w)
        {
            const float pw = 560f, ph = 166f;
            var r = Panel(new Rect((w - pw) * 0.5f, 130f, pw, ph));
            GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 8f, r.width - 24f, r.height - 14f));
            GUILayout.BeginHorizontal();
            GUILayout.Label(c.Title, _headerStyle);
            GUILayout.FlexibleSpace();
            float left = (float)Math.Max(0.0, c.Expires - world.SimTime);
            GUILayout.Label(string.Format("{0}:{1:00}", (int)(left / 60f), (int)(left % 60f)), _smallStyle);
            GUILayout.EndHorizontal();
            GUILayout.Label(c.Text, _smallStyle);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            for (int k = 0; k < 2; k++)
            {
                GUILayout.BeginVertical(GUILayout.Width(260f));
                if (GUILayout.Button(c.Option(k)))
                {
                    _choiceResult = world.Moments.Answer(world, k);
                    _choiceResultTime = Time.unscaledTime;
                }
                GUILayout.Label(c.Hint(k), _smallStyle);
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>The frog inspector's star line: title, life log and the favourite button.</summary>
        private void DrawStarLine(World world, FrogRecord record)
        {
            var old = GUI.color;
            TintText(GameSettings.Warn);
            GUILayout.Label("★ " + MomentBoard.StarName(record), _labelStyle);
            EndTint(old);
            GUILayout.Label("This frog " + record.Log + ".", _smallStyle);
            var m = world.Moments;
            bool fav = m.Favourite == record.Id;
            bool want = GUILayout.Toggle(fav, " My favourite (visitors come to see it)");
            if (want != fav) m.SetFavourite(world, want ? record.Id : 0, out _);
        }

        /// <summary>The Put on a show button and its status, for the Goals panel.</summary>
        private void DrawShowButton(World world)
        {
            var m = world.Moments;
            GUILayout.BeginHorizontal();
            if (m.ShowOn(world))
                GUILayout.Label("Show on! " + Math.Ceiling((m.ShowUntil - world.SimTime) / 60.0) + " min left: visitors pay extra.", _labelStyle);
            else
            {
                GUILayout.Label("Put on a show: frogs rush to the playground and band, and visitors pay extra for "
                    + (int)(MomentBoard.ShowSeconds / 60f) + " minutes.", _smallStyle, GUILayout.Width(300f));
                if (GUILayout.Button("Show (" + Economy.Format(MomentBoard.ShowCost) + ")", GUILayout.Width(100f)))
                    _requestsMessage = m.StartShow(world, out string why) ? "Showtime!" : why;
            }
            GUILayout.EndHorizontal();
        }
    }
}
