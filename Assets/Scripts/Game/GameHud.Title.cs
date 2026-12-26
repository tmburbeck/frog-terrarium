using System;
using System.IO;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The title screen. The camera stands back in the room, with the tank up to the right on its
    /// table and the furniture round it (in front, behind and out of focus), swaying slowly. On the
    /// left, over a soft dark fade: the "Time for Frog" logo (a ribbon, chunky outlined letters, a
    /// lily pad clock for the O and a frog sitting on the G), a funny line under it, and a plain
    /// text menu (no icons): Continue, New game, Play this tank, Settings, Quit. The mouse or the
    /// arrow keys and Enter choose. Dust drifts in the lamp light and a frog fact sits in the
    /// corner. Pressing play flies the camera down into the tank while the menu slides away.
    /// Settings and New game open over the title. The tank behind it is one of the finished
    /// <see cref="Showcase"/> tanks, a different one each run, which "Play this tank" opens to play. It shows once when the game starts (not when tests
    /// run in batch mode) and is only drawn: nothing is saved but a count of runs (for the line).
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the title screen is up (also true while the camera flies in).</summary>
        public bool ShowTitle;
        /// <summary>True while the camera flies from the title into the tank.</summary>
        public bool TitleLeaving => ShowTitle && _titleLeaving;
        private static bool _titleShownThisRun;
        private GUIStyle _logoStyle, _ribbonText, _taglineStyle, _titleItem, _titleSub, _factStyle, _factTab, _versionStyle;
        private int _titleStylesVersion = -1;
        private float _titleOpenedAt, _titleLeftAt;
        private bool _titleLeaving;
        private Action _afterTitle;
        private Texture2D _clockTex, _ribbonTex, _speckTex, _scrimTex, _titleFrog, _titleFrogBlink;
        private string _tagline;
        private int _titleFocus;
        private readonly float[] _titleHover = new float[5];
        // The camera as it was before the title took it, so the fly-in can land there.
        private float _homeYaw, _homePitch = 45f, _homeDistance = 18f;
        private Vector3 _homeTarget = new Vector3(0f, 1f, 0f);
        // Where the fly-in starts.
        private float _fromYaw, _fromPitch, _fromDistance;
        private Vector2 _fromShift;
        private Vector3 _fromTarget;

        private const string TitleRunsKey = "TitleRuns";

        private void Start()
        {
            // Once per run, and never in automated test runs (they have no one to press Play).
            if (_titleShownThisRun || Application.isBatchMode) return;
            runner.ShowTitleTank(Showcase.ForRun(PlayerPrefs.GetInt(TitleRunsKey, 0)));
            OpenTitle(true);
        }

        /// <summary>Opens the title at once, or closes it at once (no fly-in; see <see cref="LeaveTitle"/>).</summary>
        public void OpenTitle(bool open)
        {
            var orbit = Orbit;
            if (open && !ShowTitle)
            {
                _titleShownThisRun = true;
                _titleOpenedAt = Time.unscaledTime;
                _titleLeaving = false;
                ShowGameMenu = false;
                int runs = PlayerPrefs.GetInt(TitleRunsKey, 0);
                _tagline = TitleArt.Tagline(runs);
                PlayerPrefs.SetInt(TitleRunsKey, runs + 1);
                _titleFocus = runner != null && runner.NewestSavePath != null ? 0 : 1;
                if (orbit != null)
                {
                    _homeYaw = orbit.yaw;
                    _homePitch = orbit.pitch;
                    _homeDistance = orbit.distance;
                    _homeTarget = orbit.target;
                    orbit.inputLocked = true;
                    orbit.following = false;
                }
            }
            else if (!open && ShowTitle)
            {
                if (orbit != null)
                {
                    orbit.inputLocked = false;
                    orbit.frameShift = Vector2.zero;
                    orbit.yaw = _homeYaw;
                    orbit.pitch = _homePitch;
                    orbit.distance = _homeDistance;
                    orbit.target = _homeTarget;
                }
                _titleLeaving = false;
            }
            ShowTitle = open;
            if (runner != null) runner.AtTitle = open;
        }

        /// <summary>Flies the camera into the tank and closes the title, then does <paramref name="then"/>.</summary>
        public void LeaveTitle(Action then = null)
        {
            if (!ShowTitle || _titleLeaving) return;
            _titleLeaving = true;
            _titleLeftAt = Time.unscaledTime;
            _afterTitle = then;
            if (ShowSettings) OpenSettings(false);
            var orbit = Orbit;
            if (orbit != null)
            {
                _fromYaw = orbit.yaw;
                _fromPitch = orbit.pitch;
                _fromDistance = orbit.distance;
                _fromShift = orbit.frameShift;
                _fromTarget = orbit.target;
                // Land where all of the tank fits, whatever its size and shape (a save may be a big or tall one).
                var world = runner.Sim.World;
                float glass = TankLooks.GlassHeight(world);
                _homeDistance = CameraMoves.WholeTankDistance(world.HalfSizeX, world.HalfSizeZ, glass);
                _homeTarget = new Vector3(0f, CameraMoves.WholeTankHeight(glass), 0f);
            }
            UiAudio.Play(UiSound.Done);
        }

        private void EnsureTitleStyles()
        {
            if (_titleStylesVersion == HudSkin.Version && _logoStyle != null) return;
            _titleStylesVersion = HudSkin.Version;
            var logoFont = HudSkin.LogoFont;
            _logoStyle = new GUIStyle(_labelStyle) { font = logoFont, fontSize = 204, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow, richText = false };
            _ribbonText = new GUIStyle(_logoStyle) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
            _taglineStyle = new GUIStyle(_labelStyle) { font = HudSkin.BoldFont, fontSize = 28, alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
            _titleItem = new GUIStyle(_labelStyle) { font = logoFont, fontSize = 34, alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
            _titleSub = new GUIStyle(_labelStyle) { font = HudSkin.BoldFont, fontSize = 16, alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
            _factStyle = new GUIStyle(_labelStyle) { font = HudSkin.BodyFont, fontSize = 18, alignment = TextAnchor.UpperLeft, wordWrap = true, richText = false };
            _factTab = new GUIStyle(_labelStyle) { font = logoFont, fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = false, richText = false };
            _versionStyle = new GUIStyle(_labelStyle) { font = HudSkin.BoldFont, fontSize = 15, alignment = TextAnchor.LowerLeft, wordWrap = false, richText = false };
            foreach (var s in new[] { _logoStyle, _ribbonText, _taglineStyle, _titleItem, _titleSub, _factStyle, _factTab, _versionStyle })
                s.normal.textColor = Color.white; // coloured per draw with GUI.contentColor
            if (_clockTex == null) _clockTex = HudSkin.Tex(TitleArt.LilyPadClock(256));
            if (_ribbonTex == null) _ribbonTex = HudSkin.Tex(TitleArt.Ribbon(400, 88));
            if (_speckTex == null) _speckTex = HudSkin.Tex(TitleArt.Speck(32));
            if (_scrimTex == null) { _scrimTex = HudSkin.Tex(TitleArt.Scrim(256)); _scrimTex.wrapMode = TextureWrapMode.Clamp; }
            if (_titleFrog == null)
            {
                var sp = SpeciesCatalog.FrogFor(0, new Genome());
                var look = FrogSkin.For(sp, new Genome(), 11, false);
                _titleFrog = HudSkin.Tex(FrogPortrait.Draw(look, new PortraitPose { Stage = LifeStage.Adult }, 160));
                _titleFrogBlink = HudSkin.Tex(FrogPortrait.Draw(look, new PortraitPose { Stage = LifeStage.Adult, EyesShut = true }, 160));
            }
        }

        private static Color C(Rgba c, float alpha = 1f) => new Color(c.R, c.G, c.B, c.A * alpha);

        // ---------------------------------------------------------------- the camera

        private void UpdateTitleCamera(World world)
        {
            var orbit = Orbit;
            if (orbit == null) return;
            var shot = TitleArt.ShotFor(world.HalfSizeX, world.HalfSizeZ, TankLooks.GlassHeight(world));
            if (!_titleLeaving)
            {
                TitleArt.Drift(Time.unscaledTime - _titleOpenedAt, out float dy, out float dp);
                orbit.inputLocked = true;
                orbit.following = false;
                orbit.yaw = shot.Yaw + dy;
                orbit.pitch = shot.Pitch + dp;
                orbit.distance = shot.Distance;
                orbit.frameShift = new Vector2(shot.ShiftX, shot.ShiftY);
                orbit.target = new Vector3(0f, shot.TargetY, 0f);
                return;
            }
            float t = (Time.unscaledTime - _titleLeftAt) / TitleArt.FlyInSeconds;
            float e = TitleArt.EaseInOut(t);
            orbit.yaw = TitleArt.LerpAngle(_fromYaw, _homeYaw, e);
            orbit.pitch = Mathf.Lerp(_fromPitch, _homePitch, e);
            orbit.distance = Mathf.Lerp(_fromDistance, _homeDistance, e);
            orbit.frameShift = Vector2.Lerp(_fromShift, Vector2.zero, e);
            orbit.target = Vector3.Lerp(_fromTarget, _homeTarget, e);
            if (t >= 1f)
            {
                var then = _afterTitle;
                _afterTitle = null;
                OpenTitle(false);
                then?.Invoke();
            }
        }

        // ---------------------------------------------------------------- drawing

        private void DrawTitle(World world, float w, float h)
        {
            EnsureTitleStyles();

            float now = Time.unscaledTime;
            float fadeIn = Mathf.Clamp01((now - _titleOpenedAt) / 0.8f);
            float leave = _titleLeaving ? Mathf.Clamp01((now - _titleLeftAt) / (TitleArt.FlyInSeconds * 0.45f)) : 0f;
            var oldColour = GUI.color;
            var oldContent = GUI.contentColor;

            // Each part slides left and fades as the camera flies in, the logo first, the menu a moment later.
            float Show(int order) => fadeIn * (1f - TitleArt.EaseInOut(Mathf.Clamp01(leave * 1.4f - order * 0.12f)));
            float Slide(int order) => -70f * TitleArt.EaseInOut(Mathf.Clamp01(leave * 1.4f - order * 0.12f));

            // The fade behind the menu, and dust in the light.
            GUI.color = new Color(1f, 1f, 1f, Show(0));
            GUI.DrawTexture(new Rect(0f, 0f, w * 0.62f, h), _scrimTex, ScaleMode.StretchToFill);
            DrawDust(w, h, Show(0));

            float lx = Mathf.Round(w * 0.065f);
            float logoBottom = DrawLogo(lx + Slide(0), Mathf.Round(h * 0.1f), Show(0), now);
            // The line under the name.
            GUI.color = new Color(1f, 1f, 1f, Show(1));
            ShadowText(new Rect(lx + 6f + Slide(1), logoBottom + 6f, 900f, 40f), _tagline, _taglineStyle, C(TitleArt.Cream), 3f);

            DrawTitleMenu(lx + Slide(2), Mathf.Max(logoBottom + 70f, h * 0.5f), Show(2));

            // The corners: the version at the bottom left, a frog fact at the bottom right.
            GUI.color = new Color(1f, 1f, 1f, Show(3));
            GUI.contentColor = C(TitleArt.Cream, 0.6f);
            GUI.Label(new Rect(lx, h - 44f, 600f, 24f), "Time for Frog  ·  version " + Application.version + "  ·  early build", _versionStyle);
            DrawFrogFact(w, h, Show(3), now);

            GUI.color = oldColour;
            GUI.contentColor = oldContent;
        }

        /// <summary>Text with a hard ink shadow below it (no blur: crisp, like a sticker).</summary>
        private static void ShadowText(Rect r, string text, GUIStyle style, Color colour, float drop)
        {
            var old = GUI.contentColor;
            GUI.contentColor = C(UiIcons.Ink, colour.a);
            GUI.Label(new Rect(r.x, r.y + drop, r.width, r.height), text, style);
            GUI.contentColor = colour;
            GUI.Label(r, text, style);
            GUI.contentColor = old;
        }

        // Directions round a circle, for drawing outlines by stamping the text all round.
        private static readonly Vector2[] Ring = MakeRing(16);
        private static Vector2[] MakeRing(int n)
        {
            var v = new Vector2[n];
            for (int k = 0; k < n; k++) v[k] = new Vector2(Mathf.Cos(k * 2f * Mathf.PI / n), Mathf.Sin(k * 2f * Mathf.PI / n));
            return v;
        }

        /// <summary>
        /// The logo, top left at (x, y): the "TIME FOR" ribbon over chunky "FR", the lily pad clock and
        /// "G", each with a hard dark green drop, a cream edge and an ink line round it, lit lime on top
        /// and darker below; a frog sits on the G and blinks. Returns the bottom of the letters.
        /// </summary>
        private float DrawLogo(float x, float y, float alpha, float now)
        {
            GUI.color = new Color(1f, 1f, 1f, alpha);
            const float size = 204f;
            float lineH = size * 1.2f;
            var ribbon = new Rect(x - 14f, y, 370f, 84f);
            float lettersY = ribbon.yMax - 34f;
            // How wide each piece is.
            float fr = _logoStyle.CalcSize(new GUIContent("FR")).x, g = _logoStyle.CalcSize(new GUIContent("G")).x;
            float clock = size * 0.86f;
            float clockX = x + fr + 2f, gX = clockX + clock + 2f;
            // The caps sit a little below the middle of the line box.
            float capMid = lettersY + lineH * 0.55f;

            // The frog behind the G's top, peeking over it.
            bool blink = (now % 4.3f) < 0.14f;
            var frogRect = new Rect(gX + g * 0.5f - 66f, capMid - size * 0.36f - 112f, 132f, 132f);
            GUI.DrawTexture(frogRect, blink ? _titleFrogBlink : _titleFrog, ScaleMode.ScaleToFit);

            // Layer by layer, so every outline sits under every fill.
            var pieces = new (string text, float px)[] { ("FR", x), ("G", gX) };
            var clockRect = new Rect(clockX, capMid - clock * 0.5f, clock, clock);
            float wobble = Mathf.Sin(now * 1.3f) * 4f;
            // 1. The hard drop shadow.
            GUI.contentColor = C(TitleArt.DeepGreen, alpha);
            foreach (var (text, px) in pieces)
                foreach (var d in Ring) GUI.Label(new Rect(px + d.x * 11f, lettersY + 11f + d.y * 11f, 600f, lineH), text, _logoStyle);
            var oldColour = GUI.color;
            GUI.color = C(TitleArt.DeepGreen, alpha);
            DrawRotated(Grow(clockRect, 11f, 0f, 11f), _clockTex, wobble);
            // 2. The cream edge.
            GUI.contentColor = C(TitleArt.Cream, alpha);
            foreach (var (text, px) in pieces)
                foreach (var d in Ring) GUI.Label(new Rect(px + d.x * 10f, lettersY + d.y * 10f, 600f, lineH), text, _logoStyle);
            GUI.color = C(TitleArt.Cream, alpha);
            DrawRotated(Grow(clockRect, 9f, 0f, 0f), _clockTex, wobble);
            // 3. The ink line.
            GUI.contentColor = C(UiIcons.Ink, alpha);
            foreach (var (text, px) in pieces)
                foreach (var d in Ring) GUI.Label(new Rect(px + d.x * 5f, lettersY + d.y * 5f, 600f, lineH), text, _logoStyle);
            // 4. The fill: lime, lighter at the top, darker at the bottom (clipped bands of the same letters).
            GUI.color = oldColour;
            foreach (var (text, px) in pieces)
            {
                var r = new Rect(px, lettersY, 600f, lineH);
                GUI.contentColor = C(TitleArt.Lime, alpha);
                GUI.Label(r, text, _logoStyle);
                Band(r, text, capMid - size * 0.36f, capMid - size * 0.12f, C(TitleArt.LightLime, alpha));
                Band(r, text, capMid + size * 0.14f, capMid + size * 0.5f, C(TitleArt.Green, alpha));
            }
            DrawRotated(clockRect, _clockTex, wobble);

            // The ribbon, tilted a touch, over the top of the letters.
            GUI.color = new Color(1f, 1f, 1f, alpha);
            var pivot = ribbon.center;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-3f, pivot);
            GUI.DrawTexture(ribbon, _ribbonTex, ScaleMode.StretchToFill);
            ShadowText(new Rect(ribbon.x, ribbon.y + 2f, ribbon.width, ribbon.height * 0.84f), "TIME FOR", _ribbonText, C(TitleArt.Cream, alpha), 3f);
            GUI.matrix = m;
            GUI.contentColor = Color.white;
            return capMid + size * 0.42f + 12f;
        }

        private static Rect Grow(Rect r, float by, float dx, float dy) => new Rect(r.x - by + dx, r.y - by + dy, r.width + by * 2f, r.height + by * 2f);

        /// <summary>Draws the part of the letters between two heights, in another colour (a clipped copy on top).</summary>
        private void Band(Rect r, string text, float top, float bottom, Color colour)
        {
            GUI.BeginGroup(new Rect(r.x, top, r.width, bottom - top));
            GUI.contentColor = colour;
            GUI.Label(new Rect(0f, r.y - top, r.width, r.height), text, _logoStyle);
            GUI.EndGroup();
        }

        private static void DrawRotated(Rect r, Texture tex, float degrees)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(degrees, r.center);
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
            GUI.matrix = m;
        }

        /// <summary>Specks of dust drifting slowly up through the lamp light on the right.</summary>
        private void DrawDust(float w, float h, float alpha)
        {
            if (!GameSettings.MenuMotion) return;
            float t = Time.unscaledTime;
            for (int k = 0; k < 40; k++)
            {
                float hx = Hash01(k, 1), hy = Hash01(k, 2), hs = Hash01(k, 3), hp = Hash01(k, 4);
                float speed = 6f + 10f * hs;
                float x = w * (0.42f + 0.58f * hx) + Mathf.Sin(t * 0.3f + hp * 6.3f) * 18f;
                float y = Mathf.Repeat(h * hy - t * speed, h * 0.9f);
                float s = 3f + 6f * hs * hs;
                float twinkle = 0.55f + 0.45f * Mathf.Sin(t * (0.8f + hp) + k);
                GUI.color = new Color(1f, 0.93f, 0.76f, alpha * (0.12f + 0.3f * hs) * twinkle);
                GUI.DrawTexture(new Rect(x - s * 0.5f, y - s * 0.5f, s, s), _speckTex);
            }
            GUI.color = new Color(1f, 1f, 1f, alpha);
        }

        private static float Hash01(int a, int b)
        {
            uint x = (uint)(a * 374761393 + b * 668265263);
            x = (x ^ (x >> 13)) * 1274126177u;
            return (x ^ (x >> 16)) / 4294967296f;
        }

        /// <summary>The text menu: a lime bar and a soft band mark the chosen line, which nudges right.</summary>
        private void DrawTitleMenu(float x, float y, float alpha)
        {
            string newest = runner != null ? runner.NewestSavePath : null;
            bool canContinue = newest != null;
            string saved = canContinue ? SavedAgo(File.GetLastWriteTime(newest)) : "No saved tank yet";
            var items = new (string label, string sub, bool on)[]
            {
                ("Continue", saved, canContinue),
                ("New game", null, true),
                ("Play this tank", null, true),
                ("Settings", null, true),
                ("Quit", null, true),
            };
            var ev = Event.current;
            bool live = !_titleLeaving && !ShowSettings && !ShowNewGame && alpha > 0.5f;

            // Keys: up and down move, Enter or Space picks.
            if (live && ev.type == EventType.KeyDown)
            {
                int step = ev.keyCode == KeyCode.DownArrow || ev.keyCode == KeyCode.S ? 1 : ev.keyCode == KeyCode.UpArrow || ev.keyCode == KeyCode.W ? -1 : 0;
                if (step != 0)
                {
                    int f = _titleFocus;
                    for (int k = 0; k < items.Length; k++)
                    {
                        f = (f + step + items.Length) % items.Length;
                        if (items[f].on) break;
                    }
                    _titleFocus = f;
                    ev.Use();
                }
                else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter || ev.keyCode == KeyCode.Space)
                {
                    ev.Use();
                    ChooseTitle(_titleFocus);
                    return;
                }
            }

            const float width = 400f;
            float row = y;
            for (int i = 0; i < items.Length; i++)
            {
                var (label, sub, on) = items[i];
                float height = sub != null ? 74f : 58f;
                var r = new Rect(x - 18f, row, width, height);
                if (live && on && r.Contains(ev.mousePosition) && (ev.type == EventType.MouseMove || ev.type == EventType.MouseDrag || ev.type == EventType.Repaint))
                    _titleFocus = i;
                bool focus = _titleFocus == i && on;
                if (ev.type == EventType.Repaint)
                    _titleHover[i] = Mathf.MoveTowards(_titleHover[i], focus ? 1f : 0f, Time.unscaledDeltaTime * 7f);
                float hv = TitleArt.EaseInOut(_titleHover[i]);
                if (hv > 0.001f)
                {
                    // A soft cream band fading to the right, and a sharp lime bar at the left.
                    GUI.color = new Color(1f, 0.96f, 0.86f, alpha * 0.16f * hv);
                    GUI.DrawTexture(new Rect(r.x, r.y + 4f, r.width * (0.4f + 0.6f * hv), r.height - 8f), Texture2D.whiteTexture);
                    GUI.color = C(TitleArt.Lime, alpha * hv);
                    GUI.DrawTexture(new Rect(r.x, r.y + 10f, 6f, r.height - 20f), Texture2D.whiteTexture);
                }
                GUI.color = new Color(1f, 1f, 1f, alpha * (on ? 1f : 0.45f));
                float tx = x + 14f * hv;
                var text = Color.Lerp(C(TitleArt.Cream), C(TitleArt.LightLime), hv);
                ShadowText(new Rect(tx, row + 6f, width, 46f), label, _titleItem, text, 3f);
                if (sub != null)
                {
                    GUI.contentColor = C(TitleArt.Cream, 0.7f);
                    GUI.Label(new Rect(tx + 2f, row + 47f, width, 25f), sub, _titleSub);
                    GUI.contentColor = Color.white;
                }
                if (live && on && ev.type == EventType.MouseDown && ev.button == 0 && r.Contains(ev.mousePosition))
                {
                    ev.Use();
                    ChooseTitle(i);
                    return;
                }
                row += height;
            }
            GUI.color = new Color(1f, 1f, 1f, alpha);
        }

        private void ChooseTitle(int item)
        {
            switch (item)
            {
                case 0:
                    string newest = runner != null ? runner.NewestSavePath : null; // the quick save or an autosave
                    if (newest == null) return;
                    runner.OpenSave(newest);
                    tools.LastAction = runner.LastMessage;
                    LeaveTitle();
                    break;
                case 1: OpenNewGame(true); break; // over the title; starting a game flies in
                case 2: LeaveTitle(); break;
                case 3: OpenSettings(true); break; // over the title; closing it comes back here
                default: Application.Quit(); break;
            }
        }

        /// <summary>"Saved just now", "Saved 5 minutes ago", "Saved 2 hours ago", "Saved 3 days ago".</summary>
        public static string SavedAgo(DateTime when) => SavedAgo(DateTime.Now - when);

        public static string SavedAgo(TimeSpan ago)
        {
            if (ago.TotalMinutes < 1.5) return "Saved just now";
            if (ago.TotalHours < 1.0) return "Saved " + (int)Math.Round(ago.TotalMinutes) + " minutes ago";
            if (ago.TotalHours < 1.5) return "Saved an hour ago";
            if (ago.TotalDays < 1.0) return "Saved " + (int)Math.Round(ago.TotalHours) + " hours ago";
            if (ago.TotalDays < 1.5) return "Saved yesterday";
            return "Saved " + (int)Math.Round(ago.TotalDays) + " days ago";
        }

        /// <summary>A small cream card in the bottom right with a true frog fact, changing every few seconds.</summary>
        private void DrawFrogFact(float w, float h, float alpha, float now)
        {
            const float cw = 420f, ch = 112f, every = 9f;
            float since = now - _titleOpenedAt;
            int index = (int)(since / every) % TitleArt.FrogFacts.Length;
            float phase = since % every;
            float a = alpha * Mathf.Clamp01(Mathf.Min(phase / 0.5f, (every - phase) / 0.5f));
            var card = new Rect(w - cw - 40f, h - ch - 40f, cw, ch);
            // A sharp-cornered paper card with an ink edge and a hard shadow.
            GUI.color = C(UiIcons.Ink, a * 0.85f);
            GUI.DrawTexture(new Rect(card.x + 6f, card.y + 6f, card.width, card.height), Texture2D.whiteTexture);
            GUI.color = C(UiIcons.Ink, a);
            GUI.DrawTexture(Grow(card, 2.5f, 0f, 0f), Texture2D.whiteTexture);
            GUI.color = C(TitleArt.Cream, a);
            GUI.DrawTexture(card, Texture2D.whiteTexture);
            // The tab.
            var tab = new Rect(card.x + 16f, card.y - 16f, 124f, 30f);
            GUI.color = C(UiIcons.Ink, a);
            GUI.DrawTexture(Grow(tab, 2.5f, 0f, 0f), Texture2D.whiteTexture);
            GUI.color = C(TitleArt.Green, a);
            GUI.DrawTexture(tab, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.contentColor = C(TitleArt.Cream);
            GUI.Label(tab, "FROG FACT", _factTab);
            GUI.DrawTexture(new Rect(card.x + 12f, card.y + 22f, 76f, 76f), _titleFrog, ScaleMode.ScaleToFit);
            GUI.contentColor = C(UiIcons.Ink);
            GUI.Label(new Rect(card.x + 98f, card.y + 24f, card.width - 112f, card.height - 30f), TitleArt.FrogFacts[index], _factStyle);
            GUI.contentColor = Color.white;
            GUI.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
