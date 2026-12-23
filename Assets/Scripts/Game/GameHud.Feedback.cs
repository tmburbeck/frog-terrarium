using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Little signs that something happened: short notes that pop up above the tool bar after an action
    /// ("Placed a heater", "Not enough money"), money that floats off the money counter, a soft slide as
    /// a menu opens, and quiet click sounds. None of it is saved; it only reads what the game already shows.
    /// </summary>
    public sealed partial class GameHud
    {
        private sealed class Toast
        {
            public string Text;
            public NoteKind Kind;
            public float Born;
        }

        private sealed class MoneyPop
        {
            public double Amount;
            public float Born;
        }

        /// <summary>How long a note stays up, and how long it takes to fade at the end.</summary>
        private const float ToastLife = 3.5f, ToastFade = 0.5f;
        /// <summary>A new note this soon after the last one replaces it, so a burst of actions doesn't stack up.</summary>
        private const float ToastMerge = 0.6f;
        private const int MaxToasts = 3;
        private const float ToastWidth = 520f;
        private const float PopLife = 1.4f;
        /// <summary>A menu slides this far, for this long, as it opens.</summary>
        private const float SlideTime = 0.14f, SlideDistance = 14f;

        private readonly List<Toast> _toasts = new List<Toast>();
        private readonly List<MoneyPop> _pops = new List<MoneyPop>();
        private float _seenActionTime = float.NegativeInfinity;
        private World _moneyWorld;
        private readonly MoneyTally _moneyTally = new MoneyTally();
        private int _lastCriticalCount;
        private GUIStyle _toastText, _popStyle;
        private int _feedbackStylesVersion = -1;

        private struct Slide { public float Start; public int LastFrame; }
        private readonly Dictionary<long, Slide> _slides = new Dictionary<long, Slide>();

        // ---------------------------------------------------------------- notes after an action

        /// <summary>Picks up a new action message from the tool controller and turns it into a note.</summary>
        private void CollectToasts()
        {
            float now = Time.unscaledTime;
            if (runner.TakeNote(out string note)) tools.LastAction = note;
            if (tools.LastActionTime != _seenActionTime)
            {
                _seenActionTime = tools.LastActionTime;
                string text = tools.LastAction;
                if (!string.IsNullOrEmpty(text))
                {
                    var kind = UiFeedback.Classify(text);
                    var newest = _toasts.Count > 0 ? _toasts[_toasts.Count - 1] : null;
                    if (newest != null && (newest.Text == text || now - newest.Born < ToastMerge))
                    {
                        bool changed = newest.Text != text;
                        newest.Text = text;
                        newest.Kind = kind;
                        newest.Born = now;
                        if (changed) PlayFor(kind, text);
                    }
                    else
                    {
                        _toasts.Add(new Toast { Text = text, Kind = kind, Born = now });
                        if (_toasts.Count > MaxToasts) _toasts.RemoveAt(0);
                        PlayFor(kind, text);
                    }
                }
            }
            for (int k = _toasts.Count - 1; k >= 0; k--)
                if (now - _toasts[k].Born > ToastLife) _toasts.RemoveAt(k);
        }

        private static void PlayFor(NoteKind kind, string text)
        {
            if (kind == NoteKind.Bad) UiAudio.Play(UiSound.Oops);
            else if (kind == NoteKind.Good && UiFeedback.IsMilestone(text)) { UiAudio.Play(UiSound.Done); GameMusic.Cheer(Sting.Milestone); }
        }

        private void EnsureFeedbackStyles()
        {
            if (_feedbackStylesVersion == HudSkin.Version && _toastText != null) return;
            _feedbackStylesVersion = HudSkin.Version;
            _toastText = new GUIStyle(_labelStyle) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            _popStyle = new GUIStyle(HudSkin.Pill ?? _labelStyle) { font = HudSkin.BoldFont, alignment = TextAnchor.MiddleCenter };
        }

        /// <summary>The notes, newest at the bottom, stacked just above the tool bar. They don't block clicks.</summary>
        private void DrawToasts(float w)
        {
            if (_toasts.Count == 0) return;
            EnsureFeedbackStyles();
            float now = Time.unscaledTime;
            float tw = Mathf.Min(ToastWidth, w - 24f);
            float y = _buildBarTop - 8f;
            var old = GUI.color;
            for (int k = _toasts.Count - 1; k >= 0; k--)
            {
                var t = _toasts[k];
                float age = now - t.Born;
                float alpha = Mathf.Clamp01((ToastLife - age) / ToastFade);
                // Pops up from a little lower as it appears.
                float rise = (1f - UiFeedback.Ease(Mathf.Clamp01(age / SlideTime))) * 10f;
                float textW = tw - 64f;
                float th = Mathf.Max(44f, _toastText.CalcHeight(new GUIContent(t.Text), textW) + 18f);
                y -= th;
                var r = new Rect((w - tw) * 0.5f, y + rise, tw, th);
                GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
                GUI.Box(r, GUIContent.none, _panelStyle);
                var stripe = t.Kind == NoteKind.Bad ? GameSettings.Bad : t.Kind == NoteKind.Good ? GameSettings.Good : GameSettings.Info;
                DrawStripe(new Rect(r.x + 6f, r.y + 8f, 4f, r.height - 16f), stripe, alpha);
                var icon = t.Kind == NoteKind.Bad ? UiIcon.Warning : t.Kind == NoteKind.Good ? UiIcon.Done : UiIcon.Info;
                GUI.DrawTexture(new Rect(r.x + 16f, r.y + (r.height - 30f) * 0.5f, 30f, 30f), Icon(icon), ScaleMode.ScaleToFit);
                GUI.Label(new Rect(r.x + 54f, r.y + 4f, textW, r.height - 8f), t.Text, _toastText);
                y -= 6f;
            }
            GUI.color = old;
        }

        /// <summary>A thin coloured bar down the left edge of a card, to say at a glance what kind it is.</summary>
        private static void DrawStripe(Rect r, Color c, float alpha = 1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, alpha * old.a);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        // ---------------------------------------------------------------- money that floats off the counter

        /// <summary>Notices the money changing and makes a little "+$25" or "−$120" by the counter.</summary>
        private void CollectMoneyPops(World world)
        {
            var eco = world.Economy;
            float now = Time.unscaledTime;
            if (!ReferenceEquals(world, _moneyWorld) || eco == null || !eco.Enabled)
            {
                // A different game (new or loaded): start from its money, without a pop for the jump.
                _moneyWorld = world;
                _moneyTally.Reset(eco != null ? eco.Money : 0.0);
                _pops.Clear();
            }
            else
            {
                double shown = _moneyTally.Update(eco.Money);
                if (shown != 0.0)
                {
                    if (shown >= MoneyTally.ChimeFrom) UiAudio.Play(UiSound.Coin);
                    _pops.Add(new MoneyPop { Amount = shown, Born = now });
                }
            }
            while (_pops.Count > 4) _pops.RemoveAt(0);
            for (int k = _pops.Count - 1; k >= 0; k--)
                if (now - _pops[k].Born > PopLife) _pops.RemoveAt(k);
        }

        private void DrawMoneyPops()
        {
            if (_pops.Count == 0) return;
            EnsureFeedbackStyles();
            float now = Time.unscaledTime;
            var old = GUI.color;
            var oldInk = _popStyle.normal.textColor;
            for (int k = 0; k < _pops.Count; k++)
            {
                var p = _pops[k];
                float t = Mathf.Clamp01((now - p.Born) / PopLife);
                float alpha = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                // Drifts down from just under the money, so it reads as coming out of the counter.
                float y = _topBarBottom + 2f + UiFeedback.Ease(t) * 26f + (_pops.Count - 1 - k) * 4f;
                string text = (p.Amount >= 0 ? "+" : "−") + Economy.Format(System.Math.Abs(p.Amount));
                var colour = p.Amount >= 0 ? GameSettings.Good : GameSettings.Bad;
                _popStyle.normal.textColor = HudSkin.LightPanels ? HudSkin.Ink(colour) : colour;
                GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
                var size = _popStyle.CalcSize(new GUIContent(text));
                GUI.Label(new Rect(30f, y, size.x + 16f, size.y + 4f), text, _popStyle);
            }
            _popStyle.normal.textColor = oldInk;
            GUI.color = old;
        }

        // ---------------------------------------------------------------- alerts and sounds

        /// <summary>A short warning sound when a new critical alert turns up.</summary>
        private void CollectAlertSound(World world)
        {
            int critical = 0;
            foreach (var al in world.Alerts.All) if (al.Level == AlertLevel.Critical) critical++;
            if (critical > _lastCriticalCount) UiAudio.Play(UiSound.Oops);
            _lastCriticalCount = critical;
        }

        private static UiIcon AlertIcon(AlertLevel level) =>
            level == AlertLevel.Critical ? UiIcon.Critical : level == AlertLevel.Warning ? UiIcon.Warning : UiIcon.Info;

        // ---------------------------------------------------------------- menus slide in as they open

        /// <summary>
        /// Where a panel should be drawn this frame: a menu that wasn't showing a moment ago starts a little
        /// lower and eases up into place. Panels are recognised by where they sit and how wide they are.
        /// </summary>
        private Rect SlideIn(Rect r)
        {
            if (!GameSettings.MenuMotion) return r;
            long key = ((long)Mathf.RoundToInt(r.x) << 40) ^ ((long)Mathf.RoundToInt(r.y) << 20) ^ Mathf.RoundToInt(r.width);
            int frame = Time.frameCount;
            float now = Time.unscaledTime;
            if (!_slides.TryGetValue(key, out var s) || s.LastFrame < frame - 1)
            {
                // Skip the very first frame of the game, so the bars are simply there when it starts.
                s.Start = frame <= 2 ? now - SlideTime : now;
            }
            s.LastFrame = frame;
            _slides[key] = s;
            if (_slides.Count > 96) ForgetOldSlides(frame);
            float t = (now - s.Start) / SlideTime;
            if (t >= 1f) return r;
            r.y += (1f - UiFeedback.Ease(Mathf.Clamp01(t))) * SlideDistance;
            return r;
        }

        private readonly List<long> _staleSlides = new List<long>();

        private void ForgetOldSlides(int frame)
        {
            _staleSlides.Clear();
            foreach (var kv in _slides) if (kv.Value.LastFrame < frame - 2) _staleSlides.Add(kv.Key);
            foreach (var k in _staleSlides) _slides.Remove(k);
        }
    }
}
