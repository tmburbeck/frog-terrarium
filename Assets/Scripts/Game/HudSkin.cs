using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The look of every menu: rounded panels, buttons that light up under the mouse, check boxes,
    /// sliders, scroll bars and text boxes, in the style picked in Settings (moss glass, field
    /// journal or lab console), and the game's own fonts. All the pictures are made in code by
    /// <see cref="UiShapes"/>, so nothing needs licensing, and they are tiny, so they cost nothing on
    /// slow graphics chips. Call <see cref="Apply"/> at the start of each OnGUI.
    /// </summary>
    public static class HudSkin
    {
        public const string FontFolder = "FrogTerrarium/Fonts/";

        private static GUISkin _skin, _defaultSkin;
        private static UiTheme _theme;
        /// <summary>The tank on screen is awake (Alternative reality): the menus switch to the Lab console look.</summary>
        public static bool AwakeTank;
        private static bool _contrast;
        private static Font _body, _bold, _title, _logo;
        private static bool _fontsLoaded;

        /// <summary>Goes up by one each time the skin is rebuilt (the style or high contrast changed), so cached styles know to remake themselves.</summary>
        public static int Version { get; private set; }

        /// <summary>The colours of the style in use.</summary>
        public static UiPalette Palette { get; private set; }

        /// <summary>A bold window title (round display font, or the bold body font for the lab console).</summary>
        public static GUIStyle Title { get; private set; }
        /// <summary>The small round ✕ that closes a window.</summary>
        public static GUIStyle Close { get; private set; }
        /// <summary>A thin line between groups.</summary>
        public static Texture2D Line { get; private set; }
        /// <summary>A rounded pill for progress bars (tint it with GUI.color).</summary>
        public static GUIStyle Pill { get; private set; }

        public static Font BodyFont => _body;
        public static Font BoldFont => _bold != null ? _bold : _body;
        public static Font TitleFont => _title != null ? _title : BoldFont;
        /// <summary>The chunky display font for the game's name on the title screen (Lilita One).</summary>
        public static Font LogoFont { get { LoadFonts(); return _logo != null ? _logo : TitleFont; } }

        public static Color Colour(Rgba c) => new Color(c.R, c.G, c.B, c.A);

        /// <summary>True for styles with pale panels and dark writing (Field journal).</summary>
        public static bool LightPanels => Palette != null && Palette.Text.R + Palette.Text.G + Palette.Text.B < 1.5f;

        /// <summary>A colour made dark and strong enough to read as ink on pale paper (for warnings, good news and so on).</summary>
        public static Color Ink(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var ink = Color.HSVToRGB(h, Mathf.Max(s, 0.75f), Mathf.Min(v, 0.55f));
            ink.a = 1f;
            return ink;
        }

        /// <summary>Makes the menu skin (again, if the style changed) and switches GUI drawing to it.</summary>
        public static GUISkin Apply()
        {
            var theme = AwakeTank && GameSettings.LabMenusWhenAwake ? UiTheme.LabConsole : GameSettings.MenuStyle;
            bool contrast = GameSettings.HighContrast;
            if (_skin == null || theme != _theme || contrast != _contrast) Build(theme, contrast);
            GUI.skin = _skin;
            return _skin;
        }

        private static void LoadFonts()
        {
            if (_fontsLoaded) return;
            _fontsLoaded = true;
            // If a font is missing (it shouldn't be), Unity's own font is used instead.
            _body = Resources.Load<Font>(FontFolder + "Nunito-Medium");
            _bold = Resources.Load<Font>(FontFolder + "Nunito-ExtraBold");
            _title = Resources.Load<Font>(FontFolder + "Fredoka-SemiBold");
            _logo = Resources.Load<Font>(FontFolder + "LilitaOne-Regular");
        }

        private static void Build(UiTheme theme, bool contrast)
        {
            LoadFonts();
            _theme = theme;
            _contrast = contrast;
            var old = _skin;
            // Start from Unity's own skin so every style exists, then restyle the ones the game uses.
            // (The old skin is left alone: something may still be drawing with it this frame.)
            if (_defaultSkin == null && GUI.skin != old) _defaultSkin = GUI.skin;
            _skin = Object.Instantiate(_defaultSkin != null ? _defaultSkin : GUI.skin);
            _skin.hideFlags = HideFlags.HideAndDontSave;
            var p = UiPalette.For(theme, contrast);
            Palette = p;
            Version++;

            Font body = contrast && _bold != null ? _bold : _body;
            if (body != null) _skin.font = body;
            Color text = Colour(p.Text), onText = Colour(p.OnText);

            // Panels (GUI.Box) and plain boxes.
            var panel = Sliced(UiShapes.Box(UiShapes.PanelLook(p)), out var panelBorder, out var panelOut);
            Restyle(_skin.box, panel, null, null, null, null, null, panelBorder, panelOut, text, text);
            _skin.box.padding = new RectOffset(8, 8, 6, 6);
            _skin.window.normal.background = _skin.window.onNormal.background = panel;
            _skin.window.border = panelBorder;
            _skin.window.overflow = panelOut;
            SetText(_skin.window, Colour(p.Title));

            // Buttons: resting, under the mouse, pressed; and the same when switched on (toggles drawn as buttons).
            bool lip = p.ButtonLipHeight > 0f;
            var bNormal = Sliced(UiShapes.Box(UiShapes.ButtonLook(p, p.Button, p.ButtonBottom, p.ButtonEdge, lip)), out var bBorder, out var bOut);
            var bHover = Sliced(UiShapes.Box(UiShapes.ButtonLook(p, p.ButtonHover, p.ButtonHover, p.ButtonEdge, lip)), out _, out _);
            var bPress = Sliced(UiShapes.Box(UiShapes.ButtonLook(p, p.ButtonPressed, p.ButtonPressed, p.ButtonEdge, false)), out _, out _);
            var oNormal = Sliced(UiShapes.Box(UiShapes.ButtonLook(p, p.OnTop, p.OnBottom, p.OnEdge, lip)), out _, out _);
            var oHover = Sliced(UiShapes.Box(UiShapes.ButtonLook(p, p.OnHover, p.OnBottom, p.OnEdge, lip)), out _, out _);
            var oPress = Sliced(UiShapes.Box(UiShapes.ButtonLook(p, p.OnBottom, p.OnBottom, p.OnEdge, false)), out _, out _);
            foreach (var name in new[] { "button", "ButtonLeft", "ButtonMid", "ButtonRight" })
            {
                var s = name == "button" ? _skin.button : _skin.FindStyle(name);
                if (s == null) continue;
                Restyle(s, bNormal, bHover, bPress, oNormal, oHover, oPress, bBorder, bOut, text, onText);
                s.fontStyle = FontStyle.Normal;
                s.fontSize = 13;
                // Unity's own sizes, so every row of buttons stays as tall as before (the lip borrows from the bottom margin).
                s.padding = new RectOffset(6, 6, 3, 3);
                s.margin = new RectOffset(4, 4, 4 - Mathf.Min(2, Mathf.CeilToInt(p.ButtonLipHeight) / 2), 4);
                s.overflow = new RectOffset(0, 0, 0, Mathf.CeilToInt(p.ButtonLipHeight));
            }

            // Labels and text boxes, at the size Unity's own font had, so everything still fits.
            SetText(_skin.label, text);
            foreach (var s in new[] { _skin.label, _skin.toggle, _skin.textField, _skin.textArea, _skin.box, _skin.window })
                if (s.fontSize == 0) s.fontSize = 13;
            var field = Sliced(UiShapes.Box(new BoxLook
            {
                Top = p.Field, Bottom = p.Field, Edge = p.FieldEdge, Radius = Mathf.Max(3f, p.ButtonRadius - 2f), EdgeWidth = 1f,
            }), out var fBorder, out var fOut);
            var fieldFocus = Sliced(UiShapes.Box(new BoxLook
            {
                Top = p.Field, Bottom = p.Field, Edge = p.OnTop, Radius = Mathf.Max(3f, p.ButtonRadius - 2f), EdgeWidth = 2f,
            }), out _, out _);
            foreach (var s in new[] { _skin.textField, _skin.textArea })
            {
                Restyle(s, field, field, null, field, field, null, fBorder, fOut, text, text);
                s.focused.background = s.onFocused.background = fieldFocus;
                s.focused.textColor = s.onFocused.textColor = text;
                s.padding = new RectOffset(6, 6, 4, 4);
            }
            _skin.settings.cursorColor = Colour(p.Text);
            _skin.settings.selectionColor = Colour(p.OnTop.WithAlpha(0.45f));

            // Check boxes: a small rounded box at the left, ticked when on.
            const int box = 18;
            var tick = UiShapes.Tick(box, p.OnText);
            var cOff = CheckBox(p, box, false, false, null);
            var cOffHover = CheckBox(p, box, false, true, null);
            var cOn = CheckBox(p, box, true, false, tick);
            var cOnHover = CheckBox(p, box, true, true, tick);
            var t = _skin.toggle;
            t.normal.background = cOff; t.hover.background = cOffHover; t.active.background = cOffHover; t.focused.background = cOff;
            t.onNormal.background = cOn; t.onHover.background = cOnHover; t.onActive.background = cOnHover; t.onFocused.background = cOn;
            SetText(t, text);
            // The picture keeps its size at the top left; the rest of the toggle is its words.
            t.border = new RectOffset(box, 0, box, 0);
            t.overflow = new RectOffset(0, 0, -1, 0);
            t.padding = new RectOffset(box + 4, 0, 1, 0);
            t.contentOffset = Vector2.zero;

            // Sliders: a pill track and a round knob.
            const int sliderH = 18;
            var track = Sliced(UiShapes.Track(sliderH, 6f, p.Track, p.FieldEdge.WithAlpha(p.FieldEdge.A * 0.6f)), out var trackBorder, out _);
            Restyle(_skin.horizontalSlider, track, null, null, null, null, null, trackBorder, new RectOffset(), text, text);
            _skin.horizontalSlider.fixedHeight = sliderH;
            _skin.horizontalSlider.padding = new RectOffset();
            _skin.horizontalSlider.margin = new RectOffset(4, 4, 3, 3);
            var knob = Tex(UiShapes.Knob(sliderH, p.Knob, p.OnEdge.WithAlpha(0.9f), new Rgba(0f, 0f, 0f, 0.45f)));
            var knobHot = Tex(UiShapes.Knob(sliderH, p.OnTop.WithAlpha(1f), p.OnEdge, new Rgba(0f, 0f, 0f, 0.45f)));
            var thumb = _skin.horizontalSliderThumb;
            thumb.normal.background = thumb.focused.background = knob;
            thumb.hover.background = thumb.active.background = knobHot;
            thumb.border = new RectOffset();
            thumb.overflow = new RectOffset();
            thumb.padding = new RectOffset();
            thumb.fixedWidth = sliderH;
            thumb.fixedHeight = sliderH;

            // Scroll bars: a faint track and a pill to drag.
            var sTrack = Sliced(UiShapes.Box(new BoxLook { Top = p.Track, Bottom = p.Track, Radius = 5f }), out var stBorder, out _);
            var sThumb = Sliced(UiShapes.Box(new BoxLook { Top = p.Knob.WithAlpha(0.55f), Bottom = p.Knob.WithAlpha(0.45f), Radius = 4f }), out var sthBorder, out _);
            var sThumbHot = Sliced(UiShapes.Box(new BoxLook { Top = p.Knob.WithAlpha(0.85f), Bottom = p.Knob.WithAlpha(0.75f), Radius = 4f }), out _, out _);
            foreach (var bar in new[] { _skin.verticalScrollbar, _skin.horizontalScrollbar })
            {
                Restyle(bar, sTrack, null, null, null, null, null, stBorder, new RectOffset(), text, text);
                bar.padding = new RectOffset(1, 1, 1, 1);
            }
            _skin.verticalScrollbar.fixedWidth = 11f;
            _skin.horizontalScrollbar.fixedHeight = 11f;
            foreach (var th in new[] { _skin.verticalScrollbarThumb, _skin.horizontalScrollbarThumb })
            {
                Restyle(th, sThumb, sThumbHot, sThumbHot, null, null, null, sthBorder, new RectOffset(), text, text);
                th.padding = new RectOffset(4, 4, 4, 4);
            }
            _skin.verticalScrollbarThumb.fixedWidth = 9f;
            _skin.horizontalScrollbarThumb.fixedHeight = 9f;

            // Window titles and the close cross.
            Title = new GUIStyle(_skin.label)
            {
                font = p.RoundTitles ? TitleFont : BoldFont,
                fontSize = p.RoundTitles ? 19 : 15,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(2, 2, 0, 0),
            };
            SetText(Title, Colour(p.Title));
            var crossTex = Tex(UiShapes.Cross(22, p.Text, 2.2f));
            var crossHot = Tex(UiShapes.Cross(22, p.OnText, 2.4f));
            Close = new GUIStyle(_skin.button)
            {
                fixedWidth = 24f, fixedHeight = 24f, padding = new RectOffset(1, 1, 1, 1),
                margin = new RectOffset(4, 0, 0, 0), imagePosition = ImagePosition.ImageOnly,
            };
            Close.hover.background = oHover;
            Close.active.background = oPress;
            _closeImage = crossTex;
            _closeImageHot = crossHot;

            Line = Solid(p.Separator);
            var pill = Sliced(UiShapes.Box(new BoxLook { Top = new Rgba(1f, 1f, 1f), Bottom = new Rgba(0.86f, 0.86f, 0.86f), Radius = 5f }), out var pillBorder, out _);
            Pill = new GUIStyle { border = pillBorder };
            Pill.normal.background = pill;
        }

        private static Texture2D _closeImage, _closeImageHot;

        /// <summary>A close button (✕) for a window title row. True when clicked.</summary>
        public static bool CloseButton()
        {
            var r = GUILayoutUtility.GetRect(24f, 24f, Close, GUILayout.Width(24f), GUILayout.Height(24f));
            bool hot = r.Contains(Event.current.mousePosition);
            bool clicked = GUI.Button(r, GUIContent.none, Close);
            if (Event.current.type == EventType.Repaint)
            {
                var img = hot ? _closeImageHot : _closeImage;
                if (img != null) GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, 22f, 22f), img);
            }
            return clicked;
        }

        /// <summary>A rounded bar filled to <paramref name="value"/> (0 to 1) in <paramref name="fill"/>, on a dark track.</summary>
        public static void DrawBar(Rect rect, float value, Color fill)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = Colour(Palette.Track);
            Pill.Draw(rect, false, false, false, false);
            value = Mathf.Clamp01(value);
            if (value > 0f)
            {
                GUI.color = fill;
                // Keep at least the rounded ends, so a nearly empty bar still reads as a little blob.
                float wFill = Mathf.Max(rect.height, rect.width * value);
                if (value * rect.width < rect.height) GUI.color = new Color(fill.r, fill.g, fill.b, fill.a * Mathf.Clamp01(value * rect.width / rect.height));
                Pill.Draw(new Rect(rect.x, rect.y, wFill, rect.height), false, false, false, false);
            }
            GUI.color = old;
        }

        /// <summary>A thin line across the layout, between groups.</summary>
        public static void Separator()
        {
            var r = GUILayoutUtility.GetRect(1f, 7f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(r.x, r.y + 3f, r.width, 1f), Line);
        }

        private static Texture2D CheckBox(UiPalette p, int size, bool on, bool hover, UiImage tick)
        {
            var look = new BoxLook
            {
                Top = on ? (hover ? p.OnHover : p.OnTop) : (hover ? p.ButtonHover : p.Field),
                Bottom = on ? p.OnBottom : (hover ? p.ButtonHover : p.Field),
                Edge = on ? p.OnEdge : p.FieldEdge, Radius = Mathf.Max(3f, p.ButtonRadius - 3f), EdgeWidth = 1.2f,
            };
            var img = UiShapes.Box(look);
            // The box picture is a nine-slice with a stretchy middle; check boxes are drawn at one fixed size, so make a fixed one.
            var fixedImg = new UiImage(size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int sx = x < size / 2 ? Mathf.Min(x, img.Width - 1) : img.Width - (size - x);
                int sy = y < size / 2 ? Mathf.Min(y, img.Height - 1) : img.Height - (size - y);
                var c = img.Get(Mathf.Clamp(sx, 0, img.Width - 1), Mathf.Clamp(sy, 0, img.Height - 1));
                if (tick != null) c = Rgba.Over(tick.Get(x, y), c);
                fixedImg.Set(x, y, c);
            }
            return Tex(fixedImg);
        }

        private static Texture2D Sliced(UiImage img, out RectOffset border, out RectOffset overflow)
        {
            border = new RectOffset(img.Left, img.Right, img.Top, img.Bottom);
            overflow = new RectOffset(img.OutLeft, img.OutRight, img.OutTop, img.OutBottom);
            return Tex(img);
        }

        /// <summary>Turns a picture made in code into a texture (rows are flipped: Unity counts from the bottom).</summary>
        public static Texture2D Tex(UiImage img)
        {
            var tex = new Texture2D(img.Width, img.Height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[img.Width * img.Height];
            for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                var c = img.Get(x, y);
                px[(img.Height - 1 - y) * img.Width + x] = new Color(c.R, c.G, c.B, c.A);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D Solid(Rgba c)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixel(0, 0, Colour(c));
            tex.Apply(false, true);
            return tex;
        }

        private static void Restyle(GUIStyle s, Texture2D normal, Texture2D hover, Texture2D active, Texture2D onNormal, Texture2D onHover,
                                    Texture2D onActive, RectOffset border, RectOffset overflow, Color text, Color onText)
        {
#if UNITY_EDITOR
            // The editor's own skin can carry sharper copies of its pictures for high-DPI screens; drop them so ours show.
            // (This setting only exists in the editor; built games never use those copies.)
            foreach (var st in new[] { s.normal, s.hover, s.active, s.focused, s.onNormal, s.onHover, s.onActive, s.onFocused })
                st.scaledBackgrounds = new Texture2D[0];
#endif
            s.normal.background = normal;
            s.hover.background = hover ?? normal;
            s.active.background = active ?? hover ?? normal;
            s.focused.background = normal;
            s.onNormal.background = onNormal ?? normal;
            s.onHover.background = onHover ?? onNormal ?? hover ?? normal;
            s.onActive.background = onActive ?? onHover ?? onNormal ?? normal;
            s.onFocused.background = onNormal ?? normal;
            s.border = border;
            s.overflow = overflow;
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = text;
            s.onNormal.textColor = s.onHover.textColor = s.onActive.textColor = s.onFocused.textColor = onText;
        }

        private static void SetText(GUIStyle s, Color c)
        {
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = c;
            s.onNormal.textColor = s.onHover.textColor = s.onActive.textColor = s.onFocused.textColor = c;
        }
    }
}
